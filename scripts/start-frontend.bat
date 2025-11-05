@echo off
REM Quick frontend starter batch file
REM Can be run from anywhere

echo Starting Frontend Development Server...

REM Get the frontend path from environment variable
for /f "tokens=2*" %%a in ('reg query "HKCU\Environment" /v FRONTEND_PATH 2^>nul') do set FRONTEND_PATH=%%b

if "%FRONTEND_PATH%"=="" (
    echo Error: FRONTEND_PATH environment variable not set.
    echo Setting it now...
    set FRONTEND_PATH=C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\delivery-automation-frontend
    setx FRONTEND_PATH "%FRONTEND_PATH%"
    echo Environment variable set. Please restart your terminal.
    pause
    exit /b 1
)

echo Frontend path: %FRONTEND_PATH%

REM Check if directory exists
if not exist "%FRONTEND_PATH%" (
    echo Error: Frontend directory not found at: %FRONTEND_PATH%
    pause
    exit /b 1
)

REM Change to frontend directory and start server
cd /d "%FRONTEND_PATH%"
echo Starting npm run dev...
npm run dev

pause