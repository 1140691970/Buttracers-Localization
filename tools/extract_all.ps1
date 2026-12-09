<#
.SYNOPSIS
从游戏的 Buttracers.dll 中提取所有 Loc.T / Loc.F 调用和 UI 字符串，供版本更新后补全翻译使用。
用法：powershell -ExecutionPolicy Bypass -File tools\extract_all.ps1 [-GameDir "..."]
#>
param(
    [string]$GameDir = ""
)

$ErrorActionPreference = "Stop"
$toolsDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$resolvedGameDir = & (Join-Path $toolsDir "resolve_game_dir.ps1") -GameDir $GameDir
$m = Join-Path $resolvedGameDir "BUTTRACERS_Data\Managed"
$outDir = Join-Path $toolsDir "extracted"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$handler = [System.ResolveEventHandler]{
    param($s, $e)
    $name = ($e.Name -split ',')[0] + ".dll"
    $p = Join-Path $m $name
    if (Test-Path $p) { return [System.Reflection.Assembly]::ReflectionOnlyLoadFrom($p) }
    return $null
}
[System.AppDomain]::CurrentDomain.add_ReflectionOnlyAssemblyResolve($handler)
$asm = [System.Reflection.Assembly]::ReflectionOnlyLoadFrom((Join-Path $m "Buttracers.dll"))
$mod = $asm.ManifestModule
$flags = [System.Reflection.BindingFlags]"Public,NonPublic,Instance,Static,DeclaredOnly"

try { $types = $asm.GetTypes() } catch [System.Reflection.ReflectionTypeLoadException] { $types = $_.Exception.Types | Where-Object { $_ -ne $null } }
$btTypes = $types | Where-Object { $_.FullName -notlike "System.*" -and $_.FullName -notlike "Microsoft.*" -and -not $_.IsInterface }

$locCalls = @()
$allMethodStrings = [ordered]@{}

foreach ($t in ($btTypes | Sort-Object FullName)) {
    $methods = @()
    try { $methods += $t.GetMethods($flags) } catch {}
    try { $methods += $t.GetConstructors($flags) } catch {}

    foreach ($mt in $methods) {
        if ($mt.IsAbstract) { continue }
        $body = $null
        try { $body = $mt.GetMethodBody() } catch { continue }
        if (-not $body) { continue }
        $il = $body.GetILAsByteArray()

        $methodStrs = New-Object System.Collections.Generic.List[string]
        $callsLoc = $false
        $callsTMP = $false
        $recentStrs = New-Object System.Collections.Generic.List[string]

        for ($i = 0; $i -lt $il.Length; $i++) {
            $op = $il[$i]
            if ($op -eq 0x72 -and ($i + 4) -lt $il.Length) {
                $tok = [BitConverter]::ToInt32($il, $i + 1)
                try {
                    $s = $mod.ResolveString($tok)
                    $methodStrs.Add($s)
                    $recentStrs.Add($s)
                    if ($recentStrs.Count -gt 8) { $recentStrs.RemoveAt(0) }
                } catch {}
                $i += 4
            } elseif (($op -eq 0x28 -or $op -eq 0x6F -or $op -eq 0x73) -and ($i + 4) -lt $il.Length) {
                $tok = [BitConverter]::ToInt32($il, $i + 1)
                try {
                    $mem = $mod.ResolveMember($tok)
                    $dt = if ($mem.DeclaringType) { $mem.DeclaringType.Name } else { "" }
                    if ($dt -eq "Loc" -and ($mem.Name -eq "T" -or $mem.Name -eq "F")) {
                        $callsLoc = $true
                        $prev = if ($recentStrs.Count -gt 0) { $recentStrs[$recentStrs.Count - 1] } else { "<DYNAMIC>" }
                        $locCalls += [PSCustomObject]@{
                            Caller = "$($t.FullName).$($mt.Name)"
                            Method = "Loc.$($mem.Name)"
                            LastStr = $prev
                            Recent = ($recentStrs -join " | ")
                        }
                    }
                    if (($dt -eq "UIKit" -or $dt -eq "UIFactory" -or $dt -eq "TMP_Text" -or $dt -eq "TextMeshProUGUI") -and ($mem.Name -eq "Text" -or $mem.Name -eq "FillText" -or $mem.Name -eq "set_text" -or $mem.Name -eq "SetText")) {
                        $callsTMP = $true
                    }
                } catch {}
                $i += 4
            } elseif ($op -eq 0x7D -and ($i + 4) -lt $il.Length) {
                $i += 4
            } elseif ($op -eq 0xFE) {
                $i += 1
            }
        }

        if ($methodStrs.Count -gt 0 -and ($callsLoc -or $callsTMP -or $t.Name -match "Screen|Menu|HUD|Dialog|Prompt|Banner|Panel|View|Badge|Tags|TV|Cell|Overlay|Venue|Championship|Racer|Cosmetic|Achievement|Tutorial|Tip|Splash")) {
            $allMethodStrings["$($t.FullName).$($mt.Name) [Loc=$callsLoc,TMP=$callsTMP]"] = $methodStrs.ToArray()
        }
    }
}

$locCalls | Export-Csv -Path (Join-Path $outDir "loc_calls.csv") -NoTypeInformation -Encoding UTF8
$allMethodStrings | ConvertTo-Json -Depth 4 | Set-Content -Path (Join-Path $outDir "ui_method_strings.json") -Encoding UTF8
Write-Output "Extracted $($locCalls.Count) Loc calls and $($allMethodStrings.Count) UI methods to $outDir"
