$ErrorActionPreference="Stop"
New-Item -ItemType Directory -Path "$PSScriptRoot\bin" -Force | Out-Null
Set-Location -LiteralPath $PSScriptRoot
$f="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$r=Get-ChildItem $env:WINDIR\System32\WinMetadata\*.winmd | ForEach-Object { "/r:"+$_.FullName }
& "$f\csc.exe" /nologo /platform:x64 /unsafe /r:System.Runtime.InteropServices.WindowsRuntime.dll /r:System.Threading.Tasks.dll /r:System.Collections.dll /r:System.Runtime.dll /r:System.Runtime.WindowsRuntime.dll /r:System.Web.Extensions.dll $r /target:winexe /out:bin\G19Studio.exe Studio.cs Device.cs Version.cs

if($LASTEXITCODE){throw "Studio build failed"}
& "$f\csc.exe" /nologo /platform:x64 /target:winexe /resource:bin\G19Studio.exe,G19Studio.exe /resource:Guide.txt,Guide.txt /resource:LICENSE,LICENSE /resource:PRIVACY.md,PRIVACY.md /r:System.Web.Extensions.dll /out:bin\G19Studio-Setup.exe Installer.cs Device.cs Driver.cs Version.cs
if($LASTEXITCODE){throw "Setup build failed"}
Get-FileHash bin\G19Studio-Setup.exe

foreach($file in "G19Studio.exe","G19Studio-Setup.exe"){
    $info=(Get-Item "bin\$file").VersionInfo
    if($info.ProductName -ne "G19 Studio" -or $info.ProductVersion -ne "1.0.1.0" -or $info.CompanyName -ne "Weathered Orchid"){throw "Invalid version metadata on $file"}
}
$setup=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path bin\G19Studio-Setup.exe).Path))
foreach($file in "G19Studio.exe","Guide.txt","PRIVACY.md","LICENSE"){
    $stream=$setup.GetManifestResourceStream($file)
    if(!$stream){throw "Missing resource $file"}
    try{
        $source=if($file -eq "G19Studio.exe"){"bin\$file"}else{$file}
        if((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash $source).Hash){throw "Embedded data differs for $file"}
    }finally{$stream.Dispose()}
}
((Get-FileHash bin\G19Studio-Setup.exe).Hash+"  G19Studio-Setup.exe") | Set-Content bin\SHA256SUMS.txt -Encoding ascii
