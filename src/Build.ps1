param([string]$Destination = (Join-Path $PSScriptRoot 'PulseIsland.exe'))
$ErrorActionPreference = 'Stop'
$fx = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
$win = Join-Path $env:SystemRoot 'System32\WinMetadata'
$compiler = Join-Path $fx 'csc.exe'
$flags = @(
    '/nologo', '/target:winexe', '/platform:x64', '/optimize+', '/utf8output', '/codepage:65001',
    "/win32manifest:$PSScriptRoot\app.manifest", "/win32icon:$PSScriptRoot\Pulse.ico", "/out:$Destination",
    "/r:$fx\System.Runtime.dll", "/r:$fx\System.Threading.Tasks.dll", "/r:$fx\System.IO.dll",
    "/r:$fx\System.Runtime.WindowsRuntime.dll", "/r:$fx\System.Runtime.InteropServices.WindowsRuntime.dll",
    "/r:$win\Windows.Foundation.winmd", "/r:$win\Windows.Storage.winmd", "/r:$win\Windows.Media.winmd", "/r:$win\Windows.Globalization.winmd",
    "/r:$fx\WPF\PresentationFramework.dll", "/r:$fx\WPF\PresentationCore.dll", "/r:$fx\WPF\WindowsBase.dll",
    '/r:System.Xaml.dll', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll',
    '/r:System.Net.Http.dll', '/r:System.Web.Extensions.dll', '/r:System.IO.Compression.dll'
)
$sources = Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | ForEach-Object FullName
& $compiler $flags $sources
if ($LASTEXITCODE -ne 0) { throw 'Could not build Pulse Island.' }
Write-Output "Built $Destination"
