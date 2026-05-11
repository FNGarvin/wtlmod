@echo off
echo ==============================================
echo Reverting the Shop Unlocker Patch
echo ==============================================

set "dllPath=wtl_Data\Managed\Assembly-CSharp.dll"
set "backupPath=%dllPath%.bak"

if exist "%backupPath%" (
    echo [INFO] Backup found! Restoring original Assembly-CSharp.dll...
    copy /y "%backupPath%" "%dllPath%" >nul
    echo [SUCCESS] Game has been restored to its original state.
) else (
    echo [WARNING] No backup found at %backupPath%.
    echo You may need to use Steam's "Verify integrity of game files" option.
)

echo.
pause
