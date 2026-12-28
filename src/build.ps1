param([switch]$Test, [string]$OutDir = "$PSScriptRoot\..\bin")
$ErrorActionPreference="Stop"
$cc=Get-ChildItem 'C:\Program Files\Microsoft Visual Studio\2022\*\MSBuild\Current\Bin\Roslyn\csc.exe' -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName
if(!$cc){$cc=Get-ChildItem 'C:\Program Files*\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe' -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName}
if(!$cc){throw 'Visual Studio 2022+ C# compiler (Roslyn csc.exe) required'}
$fx="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
New-Item -Force -Path $OutDir -ItemType Directory|Out-Null
$a=@('/nologo','/codepage:65001','/optimize+','/langversion:7.3','/platform:anycpu',"/r:$fx\WPF\WindowsBase.dll","/r:$fx\WPF\PresentationCore.dll","/r:$fx\WPF\PresentationFramework.dll",'/r:System.Xaml.dll','/r:System.Web.Extensions.dll','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll')
if($Test){$a+=@('/define:QA','/target:exe',"/out:$OutDir\Check.exe")}
else{
    $a+=@('/target:winexe',"/out:$OutDir\健康自律日记本.exe")
    if(Test-Path "$PSScriptRoot\Art\Diary.ico"){$a+="/win32icon:$PSScriptRoot\Art\Diary.ico"}
}
Get-ChildItem -LiteralPath "$PSScriptRoot\src" -ErrorAction SilentlyContinue | Out-Null
Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' -File | ForEach-Object { $a+=$_.FullName }
& $cc @a
if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
