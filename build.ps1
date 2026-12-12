# PineDock build: src\*.cs -> PineDock.exe   (usage: powershell -File build.ps1 [-Out path])
param([string]$Out = '')
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
if ($Out -eq '') { $Out = "$root\PineDock.exe" }
New-Item -ItemType Directory -Force (Split-Path $Out -Parent) | Out-Null
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $wpf = "$fw\WPF"
$args2 = @('/nologo', '/target:winexe', '/optimize+', '/nowarn:618', "/out:$Out",
  "/r:$wpf\PresentationCore.dll", "/r:$wpf\PresentationFramework.dll", "/r:$wpf\WindowsBase.dll",
  '/r:System.Xaml.dll', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:Microsoft.VisualBasic.dll', '/r:Microsoft.CSharp.dll', '/r:System.Core.dll')
if (Test-Path "$root\assets\PineDock.ico") { $args2 += "/win32icon:$root\assets\PineDock.ico" }
$args2 += (Get-ChildItem "$root\src\*.cs" | ForEach-Object { $_.FullName })
& "$fw\csc.exe" @args2
exit $LASTEXITCODE
