# Buttracers 多语言本地化 Mod（Buttracers-Localization）

[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](./LICENSE)
[![Platform](https://img.shields.io/badge/Platform-Windows%20x64-blue.svg)](#)
[![Engine](https://img.shields.io/badge/Unity-6000.5.4f1%20Mono-lightgrey.svg)](#)

- **作者**：**kk**
- **开源仓库**：[https://github.com/1140691970/Buttracers-Localization](https://github.com/1140691970/Buttracers-Localization)

为 Steam 欢乐搞笑竞速游戏 **《Buttracers》** 打造的开源非侵入式**可扩展多语言本地化 Mod**，内置**简体中文（`zh-CN`）**与**繁體中文（`zh-TW`）**，并附带支持一键安装/卸载的**单文件绿色桌面端程序**。

---

## 支持语言与扩展机制

| 语言代码 | 游戏内显示名称 | 字体方案（自动适配） | 状态 |
| --- | --- | --- | --- |
| `en` | `English` | 原版自带字体 | 原版内置 |
| `zh-CN` | `简体中文` | 微软雅黑（`msyh.ttc` / `msyhbd.ttc`）动态 SDF | 已内置（604 条） |
| `zh-TW` | `繁體中文` | 微軟正黑體（`msjh.ttc` / `msjhbd.ttc`）动态 SDF | 已内置（604 条） |
| 更多语言 | 自定义 | 按语言包 `fontGroup` 自动匹配 | **零代码扩展**：放入 `languages/<code>.json` 即可 |

---

## 核心特性

- **桌面端一键安装 / 一键卸载（含作者与开源地址入口）**：
  - 自动读取 Steam 注册表与 `libraryfolders.vdf` 探测游戏安装目录（支持重新扫描与手动浏览）。
  - 安装器支持选择**首次启动默认语言**（简体中文 / 繁體中文 / 自动跟随 Steam），并自动兼容清理旧版 `ButtracersZhCN`。
  - 不修改游戏任何原版文件；卸载时若无其他 BepInEx 插件，会自动彻底还原为纯净游戏目录且不触碰存档。
- **游戏内自由切换多语种**：
  - 首次进入游戏自动切换为选定语言；之后可在游戏内 **「选项 → 游戏 → 语言」**（或 **「選項 → 遊戲 → 語言」**）随时在 `简体中文`、`繁體中文`、`English` 之间切换并持久化保存。
- **可扩展的数据驱动架构**：
  - 全部语言词典、Steam 语言代码映射、字体分组（`fontGroup`）及赛中 HUD 动态前缀/后缀模板均外置在 `mod/languages/*.json` 中，后续增加日语、韩语或其他语言无需改动 C# 代码。
- **全量文本汉化与绕过修复**：
  - 全量翻译菜单、赛事（快速比赛 / 锦标赛 / 计时赛 / 联机大厅 / 排行榜）、6 大赛道、8 位车手、精洗车间、衣橱装扮、30 个成就与操作教程（共 **604 条**），并补全了赛中 HUD、道具名、赛道卡片、车手属性等未接入 `Loc.T` 的界面文本。

---

## 玩家使用指南

1. 前往 GitHub [**Releases**](https://github.com/1140691970/Buttracers-Localization/releases) 下载最新单文件程序 `Buttracers多语言汉化安装器_v*.exe`。
2. 双击运行安装器：
   - 程序会自动识别 Steam 游戏目录；如未找到可点击 **「浏览...」** 选择包含 `BUTTRACERS.exe` 的文件夹。
   - 在下拉框选择期望的**首次启动默认语言**（默认为简体中文）。
   - 点击 **「一键安装多语言 Mod」**，完成后点击 **「启动游戏」** 即可体验。
3. 如需还原原版，关闭游戏后打开安装器点击 **「一键卸载 Mod」** 即可。

---

## 仓库目录结构

```text
Buttracers-Localization/
├── build.ps1                      # 一键统一构建入口（-Mode dev 测试包 / -Mode release 生产包）
├── mod/                           # BepInEx 5 多语言插件源码与外置语言包
│   ├── Plugin.cs                  # 插件入口、配置管理与 Harmony 初始化
│   ├── LanguagePack.cs            # 纯 C# 语言包 JSON 解析与 HUD 模板模型
│   ├── LanguageRegistry.cs        # 自动扫描并注册 languages/*.json 的多语言注册表
│   ├── LocPatches.cs              # Buttracers.Loc 与硬编码界面的通用多语言补丁
│   ├── FontPatches.cs             # 按 fontGroup 自动生成并切换 SDF 动态回退字体
│   ├── build_mod.ps1              # Mod 独立编译脚本
│   └── languages/                 # 外置多语言 JSON 包（新增语种只需在此加文件）
│       ├── zh-CN.json             # 简体中文语言包（604 条）
│       └── zh-TW.json             # 繁體中文语言包（604 条）
├── installer/                     # Windows 桌面端单文件安装器源码（WinForms）
│   ├── Program.cs                 # 入口（支持 GUI 与 --detect/--install/--uninstall CLI）
│   ├── InstallerForm.cs           # 深色高 DPI 界面（含作者 kk 与 GitHub 仓库链接）
│   ├── SteamDetector.cs           # Steam 安装库自动探测
│   ├── ModManager.cs              # 离线资源释放、旧版清理、manifest 与安全卸载
│   └── build_installer.ps1        # 安装器独立打包脚本
├── tools/                         # 维护与自动化工具
│   ├── resolve_game_dir.ps1       # 自动定位本地游戏目录
│   ├── fetch_bepinex.ps1          # 自动下载官方 BepInEx 5 win_x64 到 vendor/
│   ├── extract_all.ps1            # 游戏更新后提取 Buttracers.dll 全量文本
│   ├── entries_base.py            # 基础词条源码表
│   ├── build_languages.py         # 自动生成 zh-CN.json 与 zh-TW.json
│   └── validate_languages.py      # 多语言校验：JSON 格式、占位符、词条对齐与合规检查
└── docs/
    └── BUILD_AND_RELEASE.md       # 开发调试、新增语种、打测试包与打生产包完整指南
```

---

## 快速构建（开发者）

> 前提：Windows 环境已安装 Steam 版《Buttracers》（编译期引用 `Managed/*.dll`）及 Python 3；无需额外安装 Visual Studio 或 .NET SDK（直接调用系统自带 `.NET Framework 4.x csc.exe`）。

```powershell
# 1. 打本地测试包并自动部署到游戏目录（开启 DEBUG 符号）
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Mode dev -Deploy

# 2. 打生产发布包（输出到 dist\，含单文件安装器、手动解压包与 SHA256SUMS.txt）
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Mode release -Version 1.1.0
```

详细维护、测试、新增语言与发版步骤见：**[docs/BUILD_AND_RELEASE.md](./docs/BUILD_AND_RELEASE.md)**。

---

## 开源协议与免责声明

- 本项目由 **kk** 发起，基于 [MIT License](./LICENSE) 开源。
- 本项目为非官方社区爱好者制作，与《Buttracers》官方及 Steam 平台无任何关联；仓库内不含任何游戏本体文件，所有软件按“现状”提供且严禁用于商业售卖。完整条款请阅读 **[DISCLAIMER.md](./DISCLAIMER.md)**。
