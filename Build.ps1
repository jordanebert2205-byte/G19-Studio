$ErrorActionPreference="Stop"
New-Item -ItemType Directory -Path "$PSScriptRoot\bin" -Force | Out-Null
Set-Location -LiteralPath $PSScriptRoot
$f="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$r=Get-ChildItem $env:WINDIR\System32\WinMetadata\*.winmd | ForEach-Object { "/r:"+$_.FullName }
& "$f\csc.exe" /nologo /platform:x64 /unsafe /r:System.Runtime.InteropServices.WindowsRuntime.dll /r:System.Threading.Tasks.dll /r:System.Collections.dll /r:System.Runtime.dll /r:System.Runtime.WindowsRuntime.dll /r:System.Web.Extensions.dll $r /target:winexe /out:bin\G19Studio.exe Studio.cs Device.cs

if($LASTEXITCODE){throw "Studio build failed"}
& "$f\csc.exe" /nologo /platform:x64 /target:winexe /resource:bin\G19Studio.exe,G19Studio.exe /resource:Guide.txt,Guide.txt /out:bin\G19Studio-Setup.exe Installer.cs Device.cs Driver.cs
if($LASTEXITCODE){throw "Setup build failed"}
Get-FileHash bin\G19Studio-Setup.exe
