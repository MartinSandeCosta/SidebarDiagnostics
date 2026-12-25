@echo off
setlocal EnableExtensions DisableDelayedExpansion
rem Keep the SDK and development state in the checkout for this process tree only.
pushd "%~dp0.." || exit /b 1
set "mode=%~1"
call :main
set "result=%errorlevel%"
popd
exit /b %result%

:main
if /i not "%PROCESSOR_ARCHITECTURE%"=="AMD64" (
    echo Use a native x64 console on Windows 11 for this checkpoint. 1>&2
    exit /b 1
)
if not defined mode set "mode=start"
for %%M in (start verify core presentation desktop run info) do if /i "%mode%"=="%%M" goto setup
echo Usage: dev\windows.cmd [start^|verify^|core^|presentation^|desktop^|run^|info] 1>&2
exit /b 2

:setup
rem Pinned from Microsoft's 10.0 release metadata. Use the ZIP, never the installer.
set "SB_VERSION=10.0.405"
set "SB_HASH=0f6f74b00a3a610520f722ae54ef00fdd5039df797eae23f42ed705a0d7d156759ca4aedbf888f5039d60d75e9a547e330e03e3f73a567a06c519fb09237c282"
set "SB_DIR=%CD%\dev\.local\windows"
set "DOTNET_ROOT=%SB_DIR%\sdk-%SB_VERSION%"
set "DOTNET_ROOT_X64=%DOTNET_ROOT%"
set "DOTNET_HOST_PATH=%DOTNET_ROOT%\dotnet.exe"
set "DOTNET_CLI_HOME=%SB_DIR%\home"
set "USERPROFILE=%DOTNET_CLI_HOME%"
set "HOME=%USERPROFILE%"
set "APPDATA=%USERPROFILE%\AppData\Roaming"
set "LOCALAPPDATA=%USERPROFILE%\AppData\Local"
set "TEMP=%SB_DIR%\tmp"
set "TMP=%TEMP%"
set "NUGET_PACKAGES=%SB_DIR%\packages"
set "NUGET_HTTP_CACHE_PATH=%SB_DIR%\http"
set "NUGET_SCRATCH=%TEMP%\NuGetScratch"
set "NUGET_PLUGINS_CACHE_PATH=%SB_DIR%\plugins"
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true"
set "DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false"
set "DOTNET_GENERATE_ASPNET_CERTIFICATE=false"
set "DOTNET_NOLOGO=1"
set "MSBUILDDISABLENODEREUSE=1"
set "MSBuildUserExtensionsPath=%LOCALAPPDATA%\Microsoft\MSBuild"
set "DOTNET_CLI_USE_MSBUILD_SERVER=0"
set "UseSharedCompilation=false"
set "PATH=%DOTNET_ROOT%;%PATH%"
for %%D in ("%APPDATA%" "%LOCALAPPDATA%" "%TEMP%") do (
    if not exist "%%~D\" (
        mkdir "%%~D" || exit /b 1
    )
)

if /i "%mode%"=="run" goto replay
if not exist "%DOTNET_HOST_PATH%" (
    call :acquire || exit /b 1
)
if not exist "%DOTNET_ROOT%\sdk\%SB_VERSION%\dotnet.dll" goto incomplete
if not exist "%DOTNET_ROOT%\shared\Microsoft.WindowsDesktop.App\10.0.16\PresentationFramework.dll" goto incomplete
"%DOTNET_HOST_PATH%" --version || exit /b 1
if /i "%mode%"=="info" goto info
for %%S in (Core Presentation Desktop) do (
    if /i "%mode%"=="%%S" (
        call :suite %%S || exit /b 1
        exit /b 0
    )
)
call :suite Core || exit /b 1
call :suite Presentation || exit /b 1
call :suite Desktop || exit /b 1
if /i "%mode%"=="verify" exit /b 0

:replay
set "SB_APP=src\Sidebar.Desktop\bin\Release\net10.0-windows10.0.26100.0\SidebarDiagnostics4.dll"
if not exist "%DOTNET_HOST_PATH%" goto unbuilt
if not exist "%SB_APP%" goto unbuilt
"%DOTNET_HOST_PATH%" "%SB_APP%"
exit /b %errorlevel%

:info
"%DOTNET_HOST_PATH%" --info
exit /b %errorlevel%

:suite
set "SB_PROJECT=tests\Sidebar.%~1.Tests\Sidebar.%~1.Tests.csproj"
echo Checking Sidebar.%~1.Tests
"%DOTNET_HOST_PATH%" restore "%SB_PROJECT%" --configfile dev\windows.nuget.config --disable-build-servers || exit /b 1
"%DOTNET_HOST_PATH%" test "%SB_PROJECT%" -c Release --no-restore --disable-build-servers
exit /b %errorlevel%

:acquire
if exist "%DOTNET_ROOT%\" goto incomplete
set "SB_STAGE=%SB_DIR%\incoming-%RANDOM%-%RANDOM%"
mkdir "%SB_STAGE%" || exit /b 1
set "SB_ZIP=%SB_STAGE%\sdk.zip"
echo Downloading the portable .NET %SB_VERSION% x64 SDK into dev\.local\windows
"%SystemRoot%\System32\curl.exe" -q --fail --location --proto "=https" --proto-redir "=https" --retry 2 --output "%SB_ZIP%" "https://builds.dotnet.microsoft.com/dotnet/Sdk/%SB_VERSION%/dotnet-sdk-%SB_VERSION%-win-x64.zip" || goto failed
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -NonInteractive -Command "$ErrorActionPreference = 'Stop'; if ((Get-FileHash -LiteralPath $env:SB_ZIP -Algorithm SHA512).Hash -ne $env:SB_HASH) { throw 'SDK checksum mismatch.' }" || goto failed
"%SystemRoot%\System32\tar.exe" -xf "%SB_ZIP%" -C "%SB_STAGE%" || goto failed
del "%SB_ZIP%" || goto failed
if not exist "%SB_STAGE%\dotnet.exe" goto failed
if not exist "%SB_STAGE%\sdk\%SB_VERSION%\dotnet.dll" goto failed
if not exist "%SB_STAGE%\shared\Microsoft.WindowsDesktop.App\10.0.16\PresentationFramework.dll" goto failed
ren "%SB_STAGE%" "sdk-%SB_VERSION%" || goto failed
exit /b 0

:failed
echo SDK setup failed. The staging folder is "%SB_STAGE%". No installer was run. 1>&2
exit /b 1

:incomplete
echo Incomplete local SDK at "%DOTNET_ROOT%". Move the incomplete folder aside and retry. 1>&2
exit /b 1

:unbuilt
echo Run dev\windows.cmd verify first to prepare the local SDK and replay. 1>&2
exit /b 1
