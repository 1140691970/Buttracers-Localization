<#
.SYNOPSIS
Buttracers 多语言本地化 Mod 一键统一构建脚本（支持测试包 dev 与生产发布包 release）。
.EXAMPLE
  .\build.ps1 -Mode dev -Deploy
  .\build.ps1 -Mode release -Version 1.1.0
#>
param(
    [ValidateSet("dev", "release")]
    [string]$Mode = "dev",
    [string]$Version = "1.1.0",
    [string]$GameDir = "",
    [switch]$Deploy
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$toolsDir = Join-Path $repoRoot "tools"
$modDir = Join-Path $repoRoot "mod"
$instDir = Join-Path $repoRoot "installer"

Write-Output "=========================================================="
Write-Output " Buttracers-Localization 构建 | Mode=$Mode | Version=$Version"
Write-Output "=========================================================="

# 1. 校验全部多语言包（UTF-8 / 占位符 / 跨语言对齐 / 合规词汇）
Write-Output "`n[1/4] 校验 mod/languages/*.json..."
python (Join-Path $toolsDir "validate_languages.py")
if ($LASTEXITCODE -ne 0) { throw "多语言包校验失败！" }

# 2. 解析游戏目录并检查 BepInEx
Write-Output "`n[2/4] 检查游戏目录与 BepInEx 5 x64..."
$resolvedGameDir = & (Join-Path $toolsDir "resolve_game_dir.ps1") -GameDir $GameDir
Write-Output "目标游戏目录：$resolvedGameDir"
& (Join-Path $toolsDir "fetch_bepinex.ps1")

# 3. 编译多语言 Mod DLL
Write-Output "`n[3/4] 编译 ButtracersLocalization.dll ($Mode)..."
& (Join-Path $modDir "build_mod.ps1") -Mode $Mode -GameDir $resolvedGameDir

# 4. 打包输出产物
Write-Output "`n[4/4] 打包桌面端安装器 ($Mode)..."
$distDir = Join-Path $repoRoot "dist"
if ($Mode -eq "release") {
    if (Test-Path $distDir) { Remove-Item -Recurse -Force $distDir }
    New-Item -ItemType Directory -Force -Path $distDir | Out-Null

    $releaseExe = Join-Path $distDir "Buttracers多语言汉化安装器_v$Version.exe"
    & (Join-Path $instDir "build_installer.ps1") -Mode release -Version $Version -OutExe $releaseExe

    # 生成手动解压包（供高级用户或已有 BepInEx 的玩家使用）
    $manualStage = Join-Path $distDir "_manual_stage\BepInEx\plugins\ButtracersLocalization"
    $manualLangs = Join-Path $manualStage "languages"
    New-Item -ItemType Directory -Force -Path $manualLangs | Out-Null
    Copy-Item -Force (Join-Path $modDir "out\ButtracersLocalization.dll") $manualStage
    Copy-Item -Force (Join-Path $modDir "out\languages\*.json") $manualLangs
    Copy-Item -Force (Join-Path $repoRoot "README.md") (Join-Path $distDir "_manual_stage\README.md")
    Copy-Item -Force (Join-Path $repoRoot "DISCLAIMER.md") (Join-Path $distDir "_manual_stage\DISCLAIMER.md")

    $manualZip = Join-Path $distDir "ButtracersLocalization_v$Version`_Manual.zip"
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory((Join-Path $distDir "_manual_stage"), $manualZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
    Remove-Item -Recurse -Force (Join-Path $distDir "_manual_stage")

    # 生成 SHA256 校验文件
    $hashes = @()
    foreach ($f in @($releaseExe, $manualZip)) {
        $h = (Get-FileHash -Path $f -Algorithm SHA256).Hash.ToLowerInvariant()
        $hashes += "$h  $(Split-Path -Leaf $f)"
    }
    $sumFile = Join-Path $distDir "SHA256SUMS.txt"
    $hashes | Set-Content -Path $sumFile -Encoding UTF8

    Write-Output "`n生产发布包已输出至 $distDir："
    Get-ChildItem $distDir | Select-Object Name, Length | Format-Table -AutoSize
} else {
    $devExe = Join-Path $instDir "out\Buttracers多语言汉化安装器.exe"
    & (Join-Path $instDir "build_installer.ps1") -Mode dev -Version $Version -OutExe $devExe

    if ($Deploy) {
        Write-Output "`n[Deploy] 正在使用测试版安装器部署到 $resolvedGameDir..."
        $p = Start-Process -FilePath $devExe -ArgumentList @("--install", "`"$resolvedGameDir`"") -Wait -PassThru -NoNewWindow
        if ($p.ExitCode -ne 0) { throw "测试部署失败（退出码 $($p.ExitCode)），请确认游戏未处于运行状态。" }
    }
}

Write-Output "`n构建完成！"
