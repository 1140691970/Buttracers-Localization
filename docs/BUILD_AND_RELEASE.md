# 开发维护、新增语种、打包测试与生产发布指南

本文档面向仓库维护者与贡献者（作者：**kk**，仓库：[Buttracers-Localization](https://github.com/1140691970/Buttracers-Localization)），说明如何在本地**维护词典、零代码新增其他语言、编译测试包**以及**打生产发布包（Release）**。

---

## 一、环境准备

| 工具 | 要求 | 说明 |
| --- | --- | --- |
| 操作系统 | Windows 10 / 11 (x64) | 需内置 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`（Windows 自带，无需安装 VS/.NET SDK） |
| PowerShell | Windows PowerShell 5.1+ | 执行 `.ps1` 构建脚本 |
| Python | Python 3.8+ | 运行 `tools/build_languages.py` 与 `tools/validate_languages.py` |
| 游戏本体 | Steam 正版《Buttracers》 | 仅用于编译插件时引用 `BUTTRACERS_Data\Managed\*.dll`；脚本会自动通过 Steam 注册表探测路径 |

> **提示**：如游戏不在默认探测路径，可通过 `-GameDir "你的路径"` 或环境变量 `$env:BUTTRACERS_DIR` 指定。

> **代码语法注意**：由于脚本调用 `.NET Framework 4.0` 的 `csc.exe`（**C# 5 编译器**），修改 `mod/*.cs` 与 `installer/*.cs` 时请严格保持 **C# 5 语法**（使用 `string.Format` 替代 `$""`，不使用 `?.`、`=>` 成员体、`nameof()`、`out var` 或元组字面量）。

---

## 二、如何新增一门语言（零代码扩展指南）

本架构采用纯数据驱动，`mod/Plugin.cs` 会自动扫描 `languages/*.json`。若未来要新增日语（`ja-JP`）、韩语（`ko-KR`）等语言，**无需修改任何 C# 代码**，只需按以下步骤操作：

1. 复制 `mod/languages/zh-CN.json` 为 `mod/languages/<语言代码>.json`（例如 `ja-JP.json`）。
2. 修改文件顶部的元信息与 HUD 模板：
   ```json
   {
     "code": "ja-JP",
     "language": "日本語",
     "steam": ["japanese", "ja", "ja-jp"],
     "fontGroup": "jp",
     "hud": {
       "placeFormat": "{0}位",
       "posSuffixFormat": "位 / {0}",
       "lapFormat": "LAP {0}",
       "bestPrefix": "BEST ",
       "recPrefix": "   REC ",
       "gasPrefix": "GAS  ",
       "guardingSuffix": "  ·  ガード中",
       "goText": "GO!",
       "overtakesPrefix": "追い抜き ×",
       "directHitsPrefix": "直撃 ×",
       "apocalypticFartsPrefix": "究極ブースト ×"
     },
     "entries": [ ... ]
   }
   ```
   - `fontGroup` 目前支持：`"sc"`（微软雅黑）、`"tc"`（微軟正黑體）、`"jp"`（Yu Gothic）、`"default"`；如需新字体，可在 `mod/FontPatches.cs` 的 `GetCandidates()` 中补充一行路径即可。
3. 翻译 `entries` 中所有词条（保持 `{0}`、`{1}` 占位符与原文一致）。
4. 运行全语言校验脚本，确认所有语言包词条数对齐、格式正确：
   ```powershell
   python tools\validate_languages.py
   ```
5. 重新打包即可生效（游戏内 **「选项 → 游戏 → 语言」** 会自动出现新加的语言选项）。

---

## 三、日常更新简/繁词典与提取新文本

### 1. 修改或增补简繁词条
- 编辑 `tools/entries_base.py` 中的 `ENTRIES`（如需微调繁體词组映射，可同步修改 `tools/build_languages.py` 中的 `TC_PHRASE_MAP`），然后一键重新生成简繁两份语言包并校验：
  ```powershell
  python tools\build_languages.py
  python tools\validate_languages.py
  ```

### 2. 游戏版本更新后提取新英文
1. 静态扫描新版 `Buttracers.dll`：
   ```powershell
   powershell -ExecutionPolicy Bypass -File tools\extract_all.ps1
   ```
   输出保存在 `tools\extracted\`（已被 `.gitignore` 忽略）。
2. 运行时漏翻采集：将 `<游戏目录>\BepInEx\config\com.kk.buttracers.localization.cfg` 中的 `DumpMissingKeys` 改为 `true`，游玩后未命中文本会记录到 `BepInEx\plugins\ButtracersLocalization\missing_keys.txt`。

---

## 四、打包测试与本地验证（Dev Mode）

### 1. 仅编译测试包
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Mode dev
```
- 启用 `/debug+ /define:DEBUG` 编译 `mod\out\ButtracersLocalization.dll`。
- 生成测试版桌面端安装器：`installer\out\Buttracers多语言汉化安装器.exe`。

### 2. 编译测试包并一键部署到本机游戏目录
确保游戏已关闭后执行：
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Mode dev -Deploy
```

### 3. CLI 自动化回归测试
```powershell
$exe = ".\installer\out\Buttracers多语言汉化安装器.exe"

# 自动探测游戏目录
Start-Process $exe "--detect" -Wait -PassThru -NoNewWindow

# 一键安装（测试默认设为繁體中文可用 --lang zh-TW）
Start-Process $exe "--install" -Wait -PassThru -NoNewWindow

# 查询安装状态
Start-Process $exe "--status" -Wait -PassThru -NoNewWindow

# 一键卸载并校验目录干净还原
Start-Process $exe "--uninstall" -Wait -PassThru -NoNewWindow
```

### 4. 游戏启动日志检查
启动游戏后检查 `<游戏目录>\BepInEx\LogOutput.log`，确认无 `Error` 且包含：
- `Loaded language pack 'zh-CN' (简体中文) - 604 entries, fontGroup=sc.`
- `Loaded language pack 'zh-TW' (繁體中文) - 604 entries, fontGroup=tc.`
- `Buttracers Localization v1.1.0 by kk initialized (2 language pack(s)).`
- `Created dynamic SDF font 'ButtracersLoc_sc_Regular' ...` / `'ButtracersLoc_tc_Regular' ...`

---

## 五、打生产发布包（Production Release）

1. **同步版本号**：确认 `mod/Plugin.cs`（`PluginVersion`）、`installer/ModManager.cs`（`ModVersion`）与构建参数 `-Version` 一致（例如 `1.1.0`）。
2. **生成生产包**：
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\build.ps1 -Mode release -Version 1.1.0
   ```
3. **检查 `dist\` 产物**：
   - `Buttracers多语言汉化安装器_v1.1.0.exe` — 主推单文件绿色桌面端（已开启 `/optimize+`）
   - `ButtracersLocalization_v1.1.0_Manual.zip` — 手动解压包
   - `SHA256SUMS.txt` — SHA-256 校验文件
4. **发布前冒烟测试与 GitHub 推送**：
   - 双击 `dist\Buttracers多语言汉化安装器_v1.1.0.exe` 验证 GUI 路径探测、作者链接跳转、语言下拉框、一键安装、游戏内简/繁/英三语切换与一键卸载均正常。
   - 推送源码与 Tag 至 GitHub（`vendor/`、`dist/`、`mod/out/`、`installer/out/` 均已忽略，不入库）：
     ```bash
     git add .
     git commit -m "release: v1.1.0"
     git push origin main
     git tag v1.1.0
     git push origin v1.1.0
     ```
   - 在 GitHub Releases 上传 `dist\` 下的 3 个发行文件并附 `SHA256SUMS.txt` 与 [免责声明](../DISCLAIMER.md) 链接。
