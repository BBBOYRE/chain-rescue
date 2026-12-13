param([switch]$Test)

$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    New-Item -ItemType Directory -Force -Path 'dist' | Out-Null
    $options = @(
        '/nologo', '/codepage:65001', '/optimize+', '/platform:x64',
        "/lib:$framework\WPF", '/r:System.Web.Extensions.dll', '/r:System.Xaml.dll',
        '/r:WindowsBase.dll', '/r:PresentationCore.dll', '/r:PresentationFramework.dll',
        '/resource:merge.js,merge.js', '/resource:windows\merge-request.js,merge-request.js',
        '/resource:windows\Review.xaml,Review.xaml', '/win32icon:windows\ChainRescue.ico',
        'windows\MergeEngine.cs', 'windows\Batch.cs', 'windows\Review.cs', 'windows\TrayApp.cs'
    )
    if ($Test) {
        & $compiler /target:exe /main:WindowsTests /out:dist\WindowsTests.exe @options test\WindowsTests.cs
        if ($LASTEXITCODE -ne 0) { throw 'Test build failed' }
        & '.\dist\WindowsTests.exe'
        if ($LASTEXITCODE -ne 0) { throw 'Windows tests failed' }
    }
    & $compiler /target:winexe /out:dist\ChainRescue.exe @options
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
    Get-Item -LiteralPath 'dist\ChainRescue.exe' | Select-Object FullName,Length
}
finally {
    Pop-Location
}
