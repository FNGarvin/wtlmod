@echo off
echo ==============================================
echo Building and running the Shop Unlocker Patch
echo ==============================================

:: Check if dotnet is installed
dotnet --version >nul 2>&1
if %errorlevel% neq 0 (
    echo [ERROR] .NET SDK is not installed or not in PATH.
    echo To install it automatically, run the following command in PowerShell or CMD:
    echo winget install Microsoft.DotNet.SDK.8
    echo.
    pause
    exit /b 1
)

:: Run the patcher project
echo [INFO] Running patcher...
dotnet run --project ShopUnlockerPatcher.csproj

echo.
echo If the patch was successful, you can now launch the game!
pause
