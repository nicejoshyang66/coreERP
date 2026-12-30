@echo off
REM 2026-12-14 22:15 created: delete files that can be regenerated, run this BEFORE copying the project
REM Restore them later with setup.bat

REM Use UTF-8 so Chinese messages display correctly
chcp 65001 >nul

REM Always work in the folder where this .bat file lives
cd /d "%~dp0"

echo ==========================================
echo   coreERP 清理工具 clean.bat
echo ==========================================
echo.
echo 將刪除下列可自動重新產生的項目:
echo   node_modules\     npm 套件
echo   bin\              .NET 編譯輸出
echo   obj\              .NET 編譯暫存
echo   wwwroot\build\    Vite 打包後的前端檔案
echo   wwwroot\hot       Vite 開發伺服器標記檔
echo   .vs\              Visual Studio 暫存
echo.
echo 不會刪除: 原始碼、package.json、package-lock.json、appsettings*.json
echo.
echo 請先關閉 Visual Studio、VS Code 與正在執行的 dotnet run / npm run dev
echo.

REM Ask the user to confirm before deleting anything
set ANSWER=
set /p ANSWER=確定要刪除嗎? (Y/N):
if /i not "%ANSWER%"=="Y" (
    echo.
    echo 已取消，沒有刪除任何檔案。
    pause
    exit /b 0
)

echo.

REM Delete each folder by calling the RemoveFolder sub-routine below
call :RemoveFolder "node_modules"
call :RemoveFolder "bin"
call :RemoveFolder "obj"
call :RemoveFolder "wwwroot\build"
call :RemoveFolder ".vs"

REM wwwroot\hot is a single file, not a folder
if exist "wwwroot\hot" (
    echo 刪除 wwwroot\hot ...
    del /q "wwwroot\hot"
)

echo.
echo ==========================================
echo   清理完成，現在可以拷貝整個資料夾了。
echo   到另一台電腦後請執行 setup.bat
echo ==========================================
pause
exit /b 0


REM ------------------------------------------
REM Sub-routine: delete one folder if it exists
REM %~1 = folder name, without quotes
REM ------------------------------------------
:RemoveFolder
if exist "%~1\" (
    echo 刪除 %~1 ...
    rmdir /s /q "%~1"
    if exist "%~1\" echo   [警告] %~1 無法完全刪除，可能有程式正在使用，請關閉後再執行一次。
) else (
    echo 略過 %~1 ^(不存在^)
)
exit /b 0
