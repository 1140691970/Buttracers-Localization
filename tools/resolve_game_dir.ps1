<#
.SYNOPSIS
自动解析 Buttracers 游戏安装目录（支持手动传入、环境变量、Steam 注册表与常见盘符扫描）。
#>
param(
    [string]$GameDir = ""
)

$ErrorActionPreference = "Stop"

function Test-ButtracersDir([string]$Dir) {
    if ([string]::IsNullOrWhiteSpace($Dir)) { return $false }
    $exe = Join-Path $Dir "BUTTRACERS.exe"
    $dll = Join-Path $Dir "BUTTRACERS_Data\Managed\Buttracers.dll"
    return (Test-Path $exe) -and (Test-Path $dll)
}

if (Test-ButtracersDir $GameDir) {
    return (Resolve-Path $GameDir).Path
}

if ($env:BUTTRACERS_DIR -and (Test-ButtracersDir $env:BUTTRACERS_DIR)) {
    return (Resolve-Path $env:BUTTRACERS_DIR).Path
}

$candidates = New-Object System.Collections.Generic.List[string]
$steamRoots = New-Object System.Collections.Generic.List[string]

$regPaths = @(
    @{ Path = "HKCU:\Software\Valve\Steam"; Name = "SteamPath" },
    @{ Path = "HKLM:\SOFTWARE\WOW6432Node\Valve\Steam"; Name = "InstallPath" },
    @{ Path = "HKLM:\SOFTWARE\Valve\Steam"; Name = "InstallPath" }
)

foreach ($rp in $regPaths) {
    try {
        $val = (Get-ItemProperty -Path $rp.Path -ErrorAction SilentlyContinue).($rp.Name)
        if ($val) {
            $norm = $val -replace "/", "\"
            if (Test-Path $norm) { $steamRoots.Add($norm) }
        }
    } catch {}
}

foreach ($sr in ($steamRoots | Select-Object -Unique)) {
    $candidates.Add((Join-Path $sr "steamapps\common\Buttracers"))
    $vdf = Join-Path $sr "steamapps\libraryfolders.vdf"
    if (Test-Path $vdf) {
        $content = Get-Content $vdf -Raw
        $matches = [regex]::Matches($content, '"path"\s+"([^"]+)"', [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
        foreach ($m in $matches) {
            $lib = $m.Groups[1].Value -replace "\\\\", "\"
            $candidates.Add((Join-Path $lib "steamapps\common\Buttracers"))
        }
    }
}

foreach ($d in [System.IO.DriveInfo]::GetDrives()) {
    if ($d.IsReady -and $d.DriveType -eq [System.IO.DriveType]::Fixed) {
        $root = $d.RootDirectory.FullName
        $candidates.Add((Join-Path $root "SteamLibrary\steamapps\common\Buttracers"))
        $candidates.Add((Join-Path $root "Program Files (x86)\Steam\steamapps\common\Buttracers"))
        $candidates.Add((Join-Path $root "Games\Buttracers"))
    }
}

foreach ($c in ($candidates | Select-Object -Unique)) {
    if (Test-ButtracersDir $c) {
        return (Resolve-Path $c).Path
    }
}

throw "未能自动找到 Buttracers 游戏目录，请通过 -GameDir <路径> 或设置环境变量 BUTTRACERS_DIR 指定游戏根目录（包含 BUTTRACERS.exe）。"
