<#
.SYNOPSIS
确保 vendor/bepinex 下存在官方 BepInEx 5 (win_x64)；若缺失则自动从 GitHub Releases 拉取。
#>
param(
    [switch]$Force
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$vendorDir = Join-Path $repoRoot "vendor"
$bepDir = Join-Path $vendorDir "bepinex"
$coreDll = Join-Path $bepDir "BepInEx\core\BepInEx.dll"
$harmonyDll = Join-Path $bepDir "BepInEx\core\0Harmony.dll"
$winhttp = Join-Path $bepDir "winhttp.dll"

if (-not $Force -and (Test-Path $coreDll) -and (Test-Path $harmonyDll) -and (Test-Path $winhttp)) {
    Write-Output "[fetch_bepinex] 已就绪: $bepDir"
    return
}

New-Item -ItemType Directory -Force -Path $vendorDir | Out-Null
New-Item -ItemType Directory -Force -Path $bepDir | Out-Null

[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$headers = @{ "User-Agent" = "Buttracers_zh-Builder" }
Write-Output "[fetch_bepinex] 正在查询 BepInEx 官方最新 5.4.x win_x64 发布版本..."
$rel = Invoke-RestMethod -Uri "https://api.github.com/repos/BepInEx/BepInEx/releases/latest" -Headers $headers
$asset = $rel.assets | Where-Object { $_.name -match "^BepInEx_win_x64_5\.4\..*\.zip$" } | Select-Object -First 1
if (-not $asset) {
    $asset = $rel.assets | Where-Object { $_.name -match "win_x64.*\.zip$" } | Select-Object -First 1
}
if (-not $asset) { throw "未找到 BepInEx win_x64 发布包。" }

$zipPath = Join-Path $vendorDir "BepInEx_win_x64.zip"
Write-Output "[fetch_bepinex] 正在下载 $($asset.name)..."
Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zipPath -Headers $headers
Expand-Archive -Path $zipPath -DestinationPath $bepDir -Force
Write-Output "[fetch_bepinex] 下载并解压完成 ($($rel.tag_name))。"
