@echo off
setlocal
cd /d "%~dp0"

set "PROJECT=DynamicCompoundCalculator.Android\DynamicCompoundCalculator.Android.csproj"
set "TEST_PROJECT=DynamicCompoundCalculator.Android.Tests\DynamicCompoundCalculator.Android.Tests.csproj"
set "BUILD_ROOT=%LOCALAPPDATA%\DccAndroidBuild"
set "SIGNED_APK=%BUILD_ROOT%\bin\Release\net10.0-android\publish\com.dynamiccompoundcalculator.app-Signed.apk"
set "ANDROID_SDK=%LOCALAPPDATA%\Android\Sdk"

echo [1/4] Restoring packages...
dotnet restore "%PROJECT%"
if errorlevel 1 goto :failed

echo [2/4] Running automated tests...
dotnet test "%TEST_PROJECT%" -c Release
if errorlevel 1 goto :failed

echo [3/4] Publishing Android Release APK...
dotnet publish "%PROJECT%" -c Release -f net10.0-android -p:AndroidPackageFormat=apk -p:AndroidSdkDirectory="%ANDROID_SDK%"
if errorlevel 1 goto :failed

echo [4/4] Copying APK...
if not exist "artifacts" mkdir "artifacts"
copy /y "%SIGNED_APK%" "artifacts\DynamicCompoundCalculator-Android.apk" >nul
if errorlevel 1 goto :failed

echo.
echo SUCCESS: %CD%\artifacts\DynamicCompoundCalculator-Android.apk
exit /b 0

:failed
echo.
echo BUILD FAILED. Review the errors above.
exit /b 1
