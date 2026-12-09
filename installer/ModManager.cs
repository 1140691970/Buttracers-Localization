using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;

namespace ButtracersInstaller
{
    internal class ModStatus
    {
        public bool IsValidGameDir;
        public bool IsModInstalled;
        public bool IsBepInExPresent;
        public bool HasOtherMods;
        public bool IsGameRunning;
        public string InstalledVersion = string.Empty;
        public int LanguageCount;
    }

    internal static class ModManager
    {
        public const string ModVersion = "1.1.1";
        public const string RepoUrl = "https://github.com/1140691970/Buttracers-Localization";
        private const string PayloadResourceName = "ButtracersInstaller.payload.zip";

        private const string ModFolderRel = @"BepInEx\plugins\ButtracersLocalization";
        private const string ModDllRel = @"BepInEx\plugins\ButtracersLocalization\ButtracersLocalization.dll";
        private const string ModLangDirRel = @"BepInEx\plugins\ButtracersLocalization\languages";
        private const string ModCfgRel = @"BepInEx\config\com.kk.buttracers.localization.cfg";
        private const string ManifestRel = @"BepInEx\plugins\ButtracersLocalization\install_manifest.json";

        // v1.0.0 旧版插件路径（升级或卸载时一并清理，避免重复加载）
        private const string LegacyModFolderRel = @"BepInEx\plugins\ButtracersZhCN";
        private const string LegacyModCfgRel = @"BepInEx\config\com.buttracers.zhcn.cfg";

        public static ModStatus GetStatus(string gameDir)
        {
            ModStatus status = new ModStatus();
            status.IsGameRunning = IsGameRunning();
            status.IsValidGameDir = SteamDetector.IsValidGameDir(gameDir);
            if (!status.IsValidGameDir)
                return status;

            string modDll = Path.Combine(gameDir, ModDllRel);
            string langDir = Path.Combine(gameDir, ModLangDirRel);
            int langCount = Directory.Exists(langDir) ? Directory.GetFiles(langDir, "*.json").Length : 0;

            status.LanguageCount = langCount;
            status.IsModInstalled = File.Exists(modDll) && langCount > 0;
            status.IsBepInExPresent = Directory.Exists(Path.Combine(gameDir, "BepInEx")) &&
                                      File.Exists(Path.Combine(gameDir, "winhttp.dll"));
            status.HasOtherMods = DetectOtherBepInExMods(gameDir);

            if (status.IsModInstalled)
            {
                try
                {
                    FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(modDll);
                    status.InstalledVersion = !string.IsNullOrEmpty(fvi.FileVersion) ? fvi.FileVersion : ModVersion;
                }
                catch
                {
                    status.InstalledVersion = ModVersion;
                }
            }
            return status;
        }

        public static bool IsGameRunning()
        {
            try
            {
                return Process.GetProcessesByName("BUTTRACERS").Length > 0;
            }
            catch
            {
                return false;
            }
        }

        public static bool Install(string gameDir, string defaultLang, Action<string> log)
        {
            if (!SteamDetector.IsValidGameDir(gameDir))
            {
                log("错误：无效的游戏目录，未找到 BUTTRACERS.exe。");
                return false;
            }
            if (IsGameRunning())
            {
                log("错误：检测到 BUTTRACERS.exe 正在运行，请先关闭游戏再安装！");
                return false;
            }

            try
            {
                CleanupLegacyPlugin(gameDir, log);

                Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(PayloadResourceName);
                if (stream == null)
                {
                    log("错误：未找到内嵌的多语言资源包 (" + PayloadResourceName + ")。");
                    return false;
                }

                List<string> installedFiles = new List<string>();
                using (stream)
                using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    log(string.Format("正在向目录释放多语言 Mod 文件：{0}", gameDir));
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        if (string.IsNullOrEmpty(entry.Name))
                            continue;

                        string relPath = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                        string targetPath = Path.Combine(gameDir, relPath);
                        string parent = Path.GetDirectoryName(targetPath);
                        if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent))
                            Directory.CreateDirectory(parent);

                        using (Stream inStream = entry.Open())
                        using (FileStream outStream = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            inStream.CopyTo(outStream);
                        }
                        installedFiles.Add(relPath);
                    }
                }

                // 写入初始语言配置（确保首次启动自动切为指定语言，之后玩家可在游戏内自由切换）
                string chosenLang = string.IsNullOrEmpty(defaultLang) ? "auto" : defaultLang;
                WriteInitialConfig(gameDir, chosenLang);
                log("已配置首次启动语言策略：" + chosenLang);

                // 写入安装清单
                string manifestPath = Path.Combine(gameDir, ManifestRel);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("{");
                sb.AppendLine(string.Format("  \"version\": \"{0}\",", ModVersion));
                sb.AppendLine("  \"author\": \"kk\",");
                sb.AppendLine(string.Format("  \"repo\": \"{0}\",", RepoUrl));
                sb.AppendLine(string.Format("  \"installedAt\": \"{0}\",", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
                sb.AppendLine("  \"files\": [");
                for (int i = 0; i < installedFiles.Count; i++)
                {
                    string escaped = installedFiles[i].Replace("\\", "\\\\").Replace("\"", "\\\"");
                    string comma = (i < installedFiles.Count - 1) ? "," : "";
                    sb.AppendLine(string.Format("    \"{0}\"{1}", escaped, comma));
                }
                sb.AppendLine("  ]");
                sb.AppendLine("}");
                File.WriteAllText(manifestPath, sb.ToString(), new UTF8Encoding(false));

                log(string.Format("安装完成！共写入 {0} 个文件。", installedFiles.Count));
                log("提示：游戏内可在「选项 -> 游戏 -> 语言」自由切换 简体中文 / 繁體中文 / English。");
                return true;
            }
            catch (Exception ex)
            {
                log("安装失败：" + ex.Message);
                return false;
            }
        }

        private static void WriteInitialConfig(string gameDir, string defaultLang)
        {
            string cfgPath = Path.Combine(gameDir, ModCfgRel);
            string cfgDir = Path.GetDirectoryName(cfgPath);
            if (!Directory.Exists(cfgDir))
                Directory.CreateDirectory(cfgDir);

            StringBuilder cfg = new StringBuilder();
            cfg.AppendLine("## Buttracers Localization configuration (generated by installer)");
            cfg.AppendLine("[Debug]");
            cfg.AppendLine("DumpMissingKeys = false");
            cfg.AppendLine();
            cfg.AppendLine("[General]");
            cfg.AppendLine("AutoSelectLanguageOnFirstRun = true");
            cfg.AppendLine("DefaultLanguage = " + defaultLang);
            cfg.AppendLine("HasAppliedInitialLanguage = false");
            File.WriteAllText(cfgPath, cfg.ToString(), new UTF8Encoding(false));
        }

        private static void CleanupLegacyPlugin(string gameDir, Action<string> log)
        {
            string legacyDir = Path.Combine(gameDir, LegacyModFolderRel);
            if (Directory.Exists(legacyDir))
            {
                Directory.Delete(legacyDir, true);
                log("已清理旧版汉化插件目录：BepInEx\\plugins\\ButtracersZhCN");
            }
            string legacyCfg = Path.Combine(gameDir, LegacyModCfgRel);
            if (File.Exists(legacyCfg))
            {
                File.Delete(legacyCfg);
                log("已清理旧版插件配置文件。");
            }
        }

        public static bool Uninstall(string gameDir, Action<string> log)
        {
            if (!SteamDetector.IsValidGameDir(gameDir))
            {
                log("错误：无效的游戏目录，未找到 BUTTRACERS.exe。");
                return false;
            }
            if (IsGameRunning())
            {
                log("错误：检测到 BUTTRACERS.exe 正在运行，请先关闭游戏再卸载！");
                return false;
            }

            try
            {
                CleanupLegacyPlugin(gameDir, log);

                string modFolder = Path.Combine(gameDir, ModFolderRel);
                if (Directory.Exists(modFolder))
                {
                    Directory.Delete(modFolder, true);
                    log("已移除多语言插件目录：BepInEx\\plugins\\ButtracersLocalization");
                }

                string cfgPath = Path.Combine(gameDir, ModCfgRel);
                if (File.Exists(cfgPath))
                {
                    File.Delete(cfgPath);
                    log("已移除插件配置文件。");
                }

                if (DetectOtherBepInExMods(gameDir))
                {
                    log("检测到游戏内还安装了其他 BepInEx 插件，已为你保留 BepInEx 框架，仅卸载了本多语言 Mod。");
                    return true;
                }

                string bepDir = Path.Combine(gameDir, "BepInEx");
                if (Directory.Exists(bepDir))
                {
                    Directory.Delete(bepDir, true);
                    log("已移除 BepInEx 目录。");
                }

                string[] rootFiles = new string[] { "winhttp.dll", "doorstop_config.ini", ".doorstop_version", "changelog.txt" };
                for (int i = 0; i < rootFiles.Length; i++)
                {
                    string p = Path.Combine(gameDir, rootFiles[i]);
                    if (File.Exists(p))
                    {
                        if (rootFiles[i] == "changelog.txt")
                        {
                            string head = File.ReadAllText(p);
                            if (head.IndexOf("BepInEx", StringComparison.OrdinalIgnoreCase) < 0)
                                continue;
                        }
                        File.Delete(p);
                        log("已移除：" + rootFiles[i]);
                    }
                }

                log("卸载完成！游戏目录已恢复为纯净原版状态。");
                return true;
            }
            catch (Exception ex)
            {
                log("卸载失败：" + ex.Message);
                return false;
            }
        }

        private static bool DetectOtherBepInExMods(string gameDir)
        {
            string pluginsDir = Path.Combine(gameDir, "BepInEx", "plugins");
            if (Directory.Exists(pluginsDir))
            {
                string[] files = Directory.GetFiles(pluginsDir);
                if (files.Length > 0)
                    return true;

                string[] dirs = Directory.GetDirectories(pluginsDir);
                for (int i = 0; i < dirs.Length; i++)
                {
                    string name = Path.GetFileName(dirs[i]);
                    if (!string.Equals(name, "ButtracersLocalization", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(name, "ButtracersZhCN", StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }

            string patchersDir = Path.Combine(gameDir, "BepInEx", "patchers");
            if (Directory.Exists(patchersDir))
            {
                if (Directory.GetFiles(patchersDir).Length > 0 || Directory.GetDirectories(patchersDir).Length > 0)
                    return true;
            }

            return false;
        }
    }
}
