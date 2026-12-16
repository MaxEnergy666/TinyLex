[CmdletBinding()]
param(
    [switch] $Installer,
    [switch] $Test,
    [switch] $RenderAll,
    [switch] $Demo,
    [string] $IsccPath
)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (-not (Test-Path -LiteralPath $compiler)) {
        $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
    }
    if (-not (Test-Path -LiteralPath $compiler)) {
        throw 'Install .NET Framework 4.8 on Windows, then run this script again.'
    }
    foreach ($path in 'build','dist') {
        [void][IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot $path))
    }
    $common = @('/nologo','/platform:anycpu','/optimize+','/codepage:65001','/r:Accessibility.dll',
        '/win32manifest:src\TinyLex.manifest','/win32icon:src\TinyLex.ico',
        '/resource:vocabulary\VOCAB-NOTICE.txt,VOCAB-NOTICE.txt')
    foreach ($name in 'cet4','cet6','ielts','tem8') {
        $raw = [IO.File]::ReadAllBytes((Join-Path $PSScriptRoot "vocabulary\$name.txt"))
        $file = [IO.File]::Create((Join-Path $PSScriptRoot "build\$name.gz"))
        try {
            $stream = New-Object IO.Compression.GZipStream($file,[IO.Compression.CompressionMode]::Compress)
            try { $stream.Write($raw,0,$raw.Length) } finally { $stream.Dispose() }
        } finally { $file.Dispose() }
        $common += "/resource:build\$name.gz,$name.gz"
    }
    $sources = @(Get-ChildItem -LiteralPath .\src -Filter '*.cs' -File | ForEach-Object FullName)
    & $compiler @common /target:winexe /main:TinyLex.Program /out:dist\TinyLex.exe @sources
    if ($LASTEXITCODE -ne 0) { throw 'App build failed.' }
    if ($Test -or $RenderAll) {
        & $compiler @common /target:exe /main:TinyLex.Test13 /out:build\TinyLex.Tests.exe @sources tests\Test13.cs
        if ($LASTEXITCODE -ne 0) { throw 'Test build failed.' }
        $testArgs = @('complete')
        if ($RenderAll) { $testArgs += 'render' }
        & .\build\TinyLex.Tests.exe @testArgs
        if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
    }
    if ($Demo) {
        $wpf = Join-Path (Split-Path -LiteralPath $compiler) 'WPF'
        & $compiler @common /r:System.Xaml.dll "/r:$wpf\WindowsBase.dll" "/r:$wpf\PresentationCore.dll" /target:exe /main:TinyLex.Demo /out:build\Demo.exe @sources tools\Demo.cs
        if ($LASTEXITCODE -ne 0) { throw 'Demo build failed.' }
        & .\build\Demo.exe
        if ($LASTEXITCODE -ne 0) { throw 'Rendering failed.' }
    }
    $assets = @('TinyLex.exe')
    if ($Installer) {
        if (-not $IsccPath) { $IsccPath = $env:ISCC_PATH }
        if (-not $IsccPath) {
            $iscc = Get-Command ISCC.exe -ErrorAction SilentlyContinue
            if ($iscc) { $IsccPath = $iscc.Source }
        }
        if (-not $IsccPath) {
            foreach ($folder in @($env:ProgramFiles,[Environment]::GetFolderPath('ProgramFilesX86'),"$env:LOCALAPPDATA\Programs")) {
                if (-not $folder) { continue }
                $candidate = Join-Path $folder 'Inno Setup 7\ISCC.exe'
                if (Test-Path -LiteralPath $candidate) { $IsccPath = $candidate; break }
            }
        }
        if (-not $IsccPath) { throw 'Inno Setup 7 required. Pass -IsccPath pointing to ISCC.exe.' }
        & $IsccPath /Qp .\installer\TinyLex.iss
        if ($LASTEXITCODE -ne 0) { throw 'Installer build failed.' }
        $assets += 'TinyLex-Setup.exe'
    }
    $hashes = foreach ($name in $assets) {
        $hash = (Get-FileHash -LiteralPath (Join-Path 'dist' $name) -Algorithm SHA256).Hash
        $hash.ToLowerInvariant() + "  " + $name
    }
    [IO.File]::WriteAllLines((Join-Path $PSScriptRoot 'dist\SHA256SUMS.txt'),[string[]]$hashes,[Text.Encoding]::ASCII)
    $hashes
} finally {
    Pop-Location
}
