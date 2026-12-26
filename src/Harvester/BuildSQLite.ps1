param([Parameter(Mandatory)][string]$OutputDirectory)

$ErrorActionPreference = 'Stop'
$env:PSModulePath = "$PSHOME\Modules"
$source = 'sqlite-amalgamation-3550000'
$hash   = 'c3408626159420e3096ff78825648787eb92e3e1250ecbae1ea096cfeb1fd782'

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$install = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (!$install) {
    throw 'Install the Visual Studio C++ x64 build tools to compile SQLite.'
}

$vcvars = Join-Path $install 'VC\Auxiliary\Build\vcvars64.bat'
$directory = New-Item -ItemType Directory -Force -Path $OutputDirectory
Set-Location -LiteralPath $directory.FullName

if (!(Test-Path "$source.zip")) {
    Invoke-WebRequest "https://sqlite.org/2026/$source.zip" -UseBasicParsing -OutFile "$source.zip"
}

if ((Get-FileHash "$source.zip" -Algorithm SHA256).Hash -ne $hash) {
    throw "Invalid SQLite archive. Remove $directory\$source.zip and rebuild."
}

Expand-Archive "$source.zip" -DestinationPath . -Force
& cmd.exe /d /c "call `"$vcvars`" && cl /nologo /O2 /MT /LD /DSQLITE_MAX_COLUMN=32767 /DSQLITE_API=__declspec(dllexport) $source\sqlite3.c /Fe:e_sqlite3.dll"
exit $LASTEXITCODE
