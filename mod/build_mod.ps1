<#
.SYNOPSIS
编译 BepInEx 5 多语言本地化插件 ButtracersLocalization.dll。
用法：powershell -ExecutionPolicy Bypass -File mod\build_mod.ps1 [-Mode dev|release] [-GameDir "..."]
#>
param(
    [ValidateSet("dev", "release")]
    [string]$Mode = "release",
    [string]$GameDir = ""
)

$ErrorActionPreference = "Stop"

$modDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Split-Path -Parent $modDir
$toolsDir = Join-Path $repoRoot "tools"

$resolvedGameDir = & (Join-Path $toolsDir "resolve_game_dir.ps1") -GameDir $GameDir
& (Join-Path $toolsDir "fetch_bepinex.ps1") | Out-Null

$managed = Join-Path $resolvedGameDir "BUTTRACERS_Data\Managed"
$bepCore = Join-Path $repoRoot "vendor\bepinex\BepInEx\core"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw "未找到 .NET Framework 4.x 编译器：$csc" }

$outDir = Join-Path $modDir "out"
if (Test-Path $outDir) { Remove-Item -Recurse -Force $outDir }
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$outDll = Join-Path $outDir "ButtracersLocalization.dll"

$refs = @(
    (Join-Path $managed "mscorlib.dll"),
    (Join-Path $managed "netstandard.dll"),
    (Join-Path $managed "System.dll"),
    (Join-Path $managed "System.Core.dll"),
    (Join-Path $managed "Buttracers.dll"),
    (Join-Path $managed "UnityEngine.dll"),
    (Join-Path $managed "UnityEngine.CoreModule.dll"),
    (Join-Path $managed "UnityEngine.TextRenderingModule.dll"),
    (Join-Path $managed "UnityEngine.TextCoreFontEngineModule.dll"),
    (Join-Path $managed "UnityEngine.TextCoreTextEngineModule.dll"),
    (Join-Path $managed "UnityEngine.JSONSerializeModule.dll"),
    (Join-Path $managed "UnityEngine.UI.dll"),
    (Join-Path $managed "Unity.TextMeshPro.dll"),
    (Join-Path $bepCore "BepInEx.dll"),
    (Join-Path $bepCore "0Harmony.dll")
)

$argsList = @(
    "/nologo",
    "/noconfig",
    "/target:library",
    "/nostdlib",
    "/out:$outDll"
)

if ($Mode -eq "dev") {
    $argsList += "/debug+"
    $argsList += "/define:DEBUG"
} else {
    $argsList += "/optimize+"
}

foreach ($r in $refs) {
    if (-not (Test-Path $r)) { throw "缺少引用程序集：$r" }
    $argsList += "/r:$r"
}

$argsList += (Join-Path $modDir "LanguagePack.cs")
$argsList += (Join-Path $modDir "LanguageRegistry.cs")
$argsList += (Join-Path $modDir "Plugin.cs")
$argsList += (Join-Path $modDir "LocPatches.cs")
$argsList += (Join-Path $modDir "FontPatches.cs")

Write-Output "[build_mod] 模式=$Mode, 引用游戏目录=$resolvedGameDir"
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "csc.exe 编译 ButtracersLocalization.dll 失败（退出码 $LASTEXITCODE）"
}

$langOut = Join-Path $outDir "languages"
New-Item -ItemType Directory -Force -Path $langOut | Out-Null
Copy-Item -Force (Join-Path $modDir "languages\*.json") $langOut
Write-Output "[build_mod] 构建成功：$outDll ($((Get-Item $outDll).Length) bytes)"
Get-ChildItem $langOut | ForEach-Object { Write-Output "[build_mod] 语言包：$($_.Name) ($($_.Length) bytes)" }
