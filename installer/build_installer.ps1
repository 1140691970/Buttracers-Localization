<#
.SYNOPSIS
打包并编译单文件绿色桌面端安装器 Buttracers多语言汉化安装器.exe。
用法：powershell -ExecutionPolicy Bypass -File installer\build_installer.ps1 [-Mode dev|release] [-Version 1.1.0] [-OutExe "..."]
#>
param(
    [ValidateSet("dev", "release")]
    [string]$Mode = "release",
    [string]$Version = "1.1.1",
    [string]$OutExe = ""
)

$ErrorActionPreference = "Stop"

$instDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Split-Path -Parent $instDir
$toolsDir = Join-Path $repoRoot "tools"

& (Join-Path $toolsDir "fetch_bepinex.ps1") | Out-Null

$bepDir = Join-Path $repoRoot "vendor\bepinex"
$modOut = Join-Path $repoRoot "mod\out"
if (-not (Test-Path (Join-Path $modOut "ButtracersLocalization.dll"))) {
    throw "未找到 mod\out\ButtracersLocalization.dll，请先运行 mod\build_mod.ps1。"
}

$outDir = Join-Path $instDir "out"
$stageDir = Join-Path $outDir "stage"
if (Test-Path $stageDir) { Remove-Item -Recurse -Force $stageDir }
New-Item -ItemType Directory -Force -Path $stageDir | Out-Null

# 组装内嵌资源包（BepInEx 5 x64 + 多语言插件 + languages/*.json）
Copy-Item -Recurse -Force (Join-Path $bepDir "*") $stageDir
Get-ChildItem -Path $stageDir -Filter "*.xml" -Recurse -File | Remove-Item -Force

# 关键修复：Steam 启动环境可能会携带 DOORSTOP_DISABLE，强制忽略该环境变量以确保 Steam 启动时正常注入 BepInEx
$doorstopIni = Join-Path $stageDir "doorstop_config.ini"
if (Test-Path $doorstopIni) {
    $iniText = Get-Content $doorstopIni -Raw
    $iniText = $iniText -replace "ignore_disable_switch\s*=\s*false", "ignore_disable_switch = true"
    Set-Content -Path $doorstopIni -Value $iniText -Encoding UTF8
}

$pluginStage = Join-Path $stageDir "BepInEx\plugins\ButtracersLocalization"
$langStage = Join-Path $pluginStage "languages"
New-Item -ItemType Directory -Force -Path $langStage | Out-Null
Copy-Item -Force (Join-Path $modOut "ButtracersLocalization.dll") (Join-Path $pluginStage "ButtracersLocalization.dll")
Copy-Item -Force (Join-Path $modOut "languages\*.json") $langStage

$payloadZip = Join-Path $outDir "payload.zip"
if (Test-Path $payloadZip) { Remove-Item -Force $payloadZip }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($stageDir, $payloadZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not $OutExe) {
    $OutExe = Join-Path $outDir "Buttracers多语言汉化安装器.exe"
}
$outExeParent = Split-Path -Parent $OutExe
New-Item -ItemType Directory -Force -Path $outExeParent | Out-Null

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/out:$OutExe",
    "/resource:$payloadZip,ButtracersInstaller.payload.zip",
    "/r:System.Windows.Forms.dll",
    "/r:System.Drawing.dll",
    "/r:System.IO.Compression.dll",
    "/r:System.IO.Compression.FileSystem.dll"
)

if ($Mode -eq "dev") {
    $argsList += "/debug+"
    $argsList += "/define:DEBUG"
} else {
    $argsList += "/optimize+"
}

$argsList += (Join-Path $instDir "SteamDetector.cs")
$argsList += (Join-Path $instDir "ModManager.cs")
$argsList += (Join-Path $instDir "InstallerForm.cs")
$argsList += (Join-Path $instDir "Program.cs")

Write-Output "[build_installer] 模式=$Mode, 版本=$Version"
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "csc.exe 编译安装器失败（退出码 $LASTEXITCODE）"
}

Write-Output "[build_installer] 构建成功：$OutExe ($((Get-Item $OutExe).Length) bytes)"
