using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace ShopUnlockerPatcher
{
    class Program
    {
        static void Main(string[] args)
        {
            string gameDir = Environment.CurrentDirectory;
            string dllPath = Path.Combine(gameDir, "wtl_Data", "Managed", "Assembly-CSharp.dll");
            string backupPath = dllPath + ".bak";

            Console.WriteLine("=== while True: learn() Shop Unlocker Patch (Aggressive UI Bypass) ===");
            
            if (!File.Exists(dllPath))
            {
                Console.WriteLine($"[ERROR] Could not find Assembly-CSharp.dll at {dllPath}");
                Console.WriteLine("Make sure this patcher is running from the main game directory.");
                return;
            }

            try
            {
                // Create backup if one doesn't exist
                if (!File.Exists(backupPath))
                {
                    Console.WriteLine("[INFO] Creating backup of Assembly-CSharp.dll...");
                    File.Copy(dllPath, backupPath);
                }
                else
                {
                    Console.WriteLine("[INFO] Restoring from existing backup before patching...");
                    File.Copy(backupPath, dllPath, true);
                }

                Console.WriteLine("[INFO] Loading Assembly...");
                var resolver = new DefaultAssemblyResolver();
                resolver.AddSearchDirectory(Path.GetDirectoryName(dllPath));
                
                var parameters = new ReaderParameters { ReadWrite = true, AssemblyResolver = resolver };
                using (var assembly = AssemblyDefinition.ReadAssembly(dllPath, parameters))
                {
                    var module = assembly.MainModule;

                    // Force hardware and nodes to be buyable for $1, and strip UI lock checks
                    PatchShopItems(module);

                    Console.WriteLine("[INFO] Saving patched Assembly...");
                    assembly.Write();
                }

                Console.WriteLine("[SUCCESS] Patch applied successfully! You can now launch the game.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] An error occurred while patching:\n{ex}");
            }
        }

        static void PatchShopItems(ModuleDefinition module)
        {
            var buyBlockType = module.Types.FirstOrDefault(t => t.Name == "BuyBlock");
            if (buyBlockType == null) return;

            // Target all methods in BuyBlock to catch all Init overloads and other UI checks
            var targetMethods = buyBlockType.Methods.Where(m => m.HasBody).ToList();

            foreach (var method in targetMethods)
            {
                var il = method.Body.GetILProcessor();
                
                // 1. Strip IsUnlocked checks and replace with true
                var callInstructions = method.Body.Instructions
                    .Where(i => i.OpCode == OpCodes.Call && i.Operand is MethodReference mr && 
                                mr.DeclaringType.Name == "UnlockGroup" && mr.Name == "IsUnlocked")
                    .ToList();

                foreach (var call in callInstructions)
                {
                    var mr = (MethodReference)call.Operand;
                    int argCount = mr.Parameters.Count;
                    
                    // Insert pops for each argument the method expects
                    for (int i = 0; i < argCount; i++) {
                        il.InsertBefore(call, il.Create(OpCodes.Pop));
                    }
                    
                    // If it's an instance method, pop the 'this' reference too
                    if (mr.HasThis) {
                        il.InsertBefore(call, il.Create(OpCodes.Pop));
                    }
                    
                    // Insert true (1) to simulate IsUnlocked returning true
                    il.InsertBefore(call, il.Create(OpCodes.Ldc_I4_1));
                    
                    // Remove the actual call
                    il.Remove(call);
                }
                
                if (callInstructions.Count > 0)
                {
                    Console.WriteLine($"[INFO] Stripped {callInstructions.Count} unlock check(s) from BuyBlock.{method.Name}.");
                }

                // 2. Inject Price and CanBuy overrides at the start of Init methods
                if (method.Name == "Init" && method.Parameters.Count == 1)
                {
                    var paramType = method.Parameters[0].ParameterType.Resolve();
                    if (paramType == null) continue;

                    var canBuyField = paramType.Fields.FirstOrDefault(f => f.Name == "CanBuy");
                    var costField = paramType.Fields.FirstOrDefault(f => f.Name == "MoneyCost");

                    if (canBuyField != null || costField != null)
                    {
                        var first = method.Body.Instructions[0];

                        // Inject: item.CanBuy = true;
                        if (canBuyField != null)
                        {
                            il.InsertBefore(first, il.Create(OpCodes.Ldarg_1));
                            il.InsertBefore(first, il.Create(OpCodes.Ldc_I4_1));
                            il.InsertBefore(first, il.Create(OpCodes.Stfld, module.ImportReference(canBuyField)));
                        }

                        // Inject: item.MoneyCost = 1;
                        if (costField != null)
                        {
                            il.InsertBefore(first, il.Create(OpCodes.Ldarg_1));
                            il.InsertBefore(first, il.Create(OpCodes.Ldc_I4_1));
                            il.InsertBefore(first, il.Create(OpCodes.Stfld, module.ImportReference(costField)));
                        }

                        Console.WriteLine($"[INFO] Patched BuyBlock.Init for {paramType.Name} to cost $1 and be buyable.");
                    }
                }
            }
        }
    }
}
