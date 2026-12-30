@echo off
REM 2026-12-14 22:15 created: rebuild all generated files, run this AFTER copying the project to another computer
REM It restores what clean.bat deleted: node_modules, bin, obj, wwwroot\build

REM Use UTF-8 so Chinese messages display correctly
chcp 65001 >nul

REM Always work in the folder where this .bat file lives
cd /d "%~dp0"

echo ==========================================
echo   coreERP 環境建置 setup.bat
echo ==========================================
echo.

REM ---------- Step 0: check required programs ----------
echo [檢查] .NET SDK
where dotnet >nul 2>nul
if errorlevel 1 (
    echo [錯誤] 找不到 dotnet，請先安裝 .NET 10 SDK
    echo        下載: https://dotnet.microsoft.com/download
    pause
    exit /b 1
)
dotnet --version

echo [檢查] Node.js / npm
where npm >nul 2>nul
if errorlevel 1 (
    echo [錯誤] 找不到 npm，請先安裝 Node.js LTS 版
    echo        下載: https://nodejs.org/
    pause
    exit /b 1
)
node --version
REM npm is a .cmd file, so it must be started with "call" or this script would stop here
call npm --version

REM The connection string file is not generated automatically, so warn if it is missing
if not exist "appsettings.Development.json" (
    echo.
    echo [提醒] 找不到 appsettings.Development.json，請從原電腦拷貝過來，否則無法連線資料庫。
)
echo.

REM ---------- Step 1: restore dotnet tools listed in dotnet-tools.json ----------
echo [1/5] 還原 dotnet 工具 ^(dotnet tool restore^)
dotnet tool restore
if errorlevel 1 (
    echo [警告] dotnet 工具還原失敗，不影響網站執行，繼續下一步。
)
echo.

REM ---------- Step 2: download NuGet packages ----------
echo [2/5] 還原 NuGet 套件 ^(dotnet restore^)
dotnet restore
if errorlevel 1 goto :FAIL
echo.

REM ---------- Step 3: install npm packages (creates node_modules) ----------
REM "npm ci" installs exactly the versions in package-lock.json
REM If it fails (for example the lock file is out of date) fall back to "npm install"
echo [3/5] 安裝 npm 套件 ^(npm ci^)
call npm ci
if errorlevel 1 (
    echo [提醒] npm ci 失敗，改用 npm install
    call npm install
)
if errorlevel 1 goto :FAIL
echo.

REM ---------- Step 4: build the Vue front end (creates wwwroot\build) ----------
echo [4/5] 打包前端 ^(npm run build^)
call npm run build
if errorlevel 1 goto :FAIL
echo.

REM ---------- Step 5: compile the .NET project (creates bin and obj) ----------
echo [5/5] 編譯專案 ^(dotnet build^)
dotnet build
if errorlevel 1 goto :FAIL
echo.

echo ==========================================
echo   建置完成!
echo   啟動網站: dotnet run
echo   開發前端時另開視窗執行: npm run dev
echo ==========================================
pause
exit /b 0


REM ---------- Any step failed ----------
:FAIL
echo.
echo ==========================================
echo   [錯誤] 建置失敗，請看上方的錯誤訊息。
echo   常見原因: 沒有網路、SDK 版本不符、檔案被其他程式鎖住
echo ==========================================
pause
exit /b 1
