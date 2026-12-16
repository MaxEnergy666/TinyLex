# Launch the portable app from an interactive Windows desktop after a local build or update.
[CmdletBinding()]
param(
    [string] $Path = (Join-Path $PSScriptRoot '..\dist\TinyLex.exe')
)

$ErrorActionPreference = 'Stop'
$app = Get-Item -LiteralPath $Path
if ($app.Extension -ne '.exe' -or $app.VersionInfo.ProductName -ne '拾词 TinyLex') {
    throw '请指定拾词的主程序。'
}

$session = [Diagnostics.Process]::GetCurrentProcess().SessionId
function Get-TinyLexSession {
    Get-Process -Name $app.BaseName,'TinyLex','拾词' -ErrorAction SilentlyContinue |
        Where-Object { $_.SessionId -eq $session -and $_.Path -and $_.Product -eq '拾词 TinyLex' } |
        Select-Object -First 1
}

# A second launch would reveal a deliberately hidden instance.
$running = Get-TinyLexSession
if ($running) {
    Write-Output "拾词已在运行，保留当前状态。PID $($running.Id)"
    return
}

# Let the desktop open the executable. A build host can close its entire process group.
$desktop = Join-Path ([Environment]::GetFolderPath('Windows')) 'explorer.exe'
Start-Process -FilePath $desktop -ArgumentList ('"' + $app.FullName + '"') -WindowStyle Hidden
for ($i = 0; $i -lt 40; $i++) {
    Start-Sleep -Milliseconds 200
    $running = Get-TinyLexSession
    if ($running -and $running.Path -eq $app.FullName) {
        Write-Output "拾词已由 Windows 桌面启动。PID $($running.Id)"
        return
    }
}
throw '未检测到拾词启动。请从 Windows 桌面打开拾词，确认当前用户可以运行此程序。'
