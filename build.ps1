$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path (Join-Path $framework 'csc.exe'))) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Path 'dist' -Force | Out-Null
    $options = @('/nologo','/target:winexe','/optimize+','/platform:anycpu','/codepage:65001','/utf8output',
        '/out:dist\SCIpower.exe','/win32icon:src\orbit.ico','/win32manifest:src\app.manifest',
        '/resource:src\theme.xaml,theme','/resource:src\curriculum.txt,curriculum','/resource:src\research.txt,research',
        '/resource:src\mathematics.txt,mathematics','/resource:src\bridges.txt,bridges',
        '/resource:src\textbooks.txt,textbooks','/resource:src\book-sources.txt,book-sources',
        '/resource:src\physics.txt,physics','/resource:src\physics-links.txt,physics-links')
    foreach ($dll in 'PresentationCore','PresentationFramework','WindowsBase') {
        $options += '/reference:' + (Join-Path $framework "WPF\$dll.dll")
    }
    $options += '/reference:System.Xaml.dll','/reference:System.Xml.Linq.dll','/reference:System.Core.dll','/reference:System.Net.Http.dll','/reference:System.Web.Extensions.dll'
    $sources = Get-ChildItem -LiteralPath src -Filter '*.cs' | ForEach-Object FullName
    & (Join-Path $framework 'csc.exe') @options @sources
    if ($LASTEXITCODE -ne 0) { throw '编译失败' }
    Get-Item -LiteralPath 'dist\SCIpower.exe' | Select-Object FullName,Length
} finally { Pop-Location }
