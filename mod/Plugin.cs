using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace ButtracersLocalization
{
    /// <summary>
    /// BepInEx 5 多语言插件入口（作者：kk）：
    /// 自动扫描 languages/*.json 语言包并挂载 Harmony 文本与动态字体补丁。
    /// 仓库地址：https://github.com/1140691970/Buttracers-Localization
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.kk.buttracers.localization";
        public const string PluginName = "Buttracers Localization";
        public const string PluginVersion = "1.1.1";

        public static Plugin Instance;
        public static ManualLogSource LogSource;

        public static ConfigEntry<bool> AutoSelectLanguageOnFirstRun;
        public static ConfigEntry<string> DefaultLanguage;
        public static ConfigEntry<bool> HasAppliedInitialLanguage;
        public static ConfigEntry<bool> DumpMissingKeys;

        private static readonly HashSet<string> s_LoggedMissing = new HashSet<string>(StringComparer.Ordinal);
        private static string s_MissingLogPath;
        private Harmony _harmony;

        private void Awake()
        {
            Instance = this;
            LogSource = Logger;

            AutoSelectLanguageOnFirstRun = Config.Bind(
                "General",
                "AutoSelectLanguageOnFirstRun",
                true,
                "Automatically switch to a localized language on the first launch with this mod installed.");

            DefaultLanguage = Config.Bind(
                "General",
                "DefaultLanguage",
                "zh-CN",
                "Default language code (e.g. zh-CN or zh-TW) used on first run if Steam language is not matched.");

            HasAppliedInitialLanguage = Config.Bind(
                "General",
                "HasAppliedInitialLanguage",
                false,
                "Internal flag tracking whether initial automatic language switch was already applied.");

            DumpMissingKeys = Config.Bind(
                "Debug",
                "DumpMissingKeys",
                false,
                "Log untranslated Loc.T strings to missing_keys.txt for localization QA.");

            string pluginDir = Path.GetDirectoryName(Info.Location);
            s_MissingLogPath = Path.Combine(pluginDir, "missing_keys.txt");

            LanguageRegistry.LoadAll(Path.Combine(pluginDir, "languages"));

            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll(typeof(LocPatches));
            _harmony.PatchAll(typeof(FontPatches));

            LogSource.LogInfo(string.Format("{0} v{1} by kk initialized ({2} language pack(s)).",
                PluginName, PluginVersion, LanguageRegistry.AllPacks.Count));
        }

        public static void RecordMissingKey(string key)
        {
            if (!DumpMissingKeys.Value || string.IsNullOrEmpty(key))
                return;

            if (s_LoggedMissing.Add(key))
            {
                try
                {
                    File.AppendAllText(s_MissingLogPath, key.Replace("\n", "\\n") + Environment.NewLine, System.Text.Encoding.UTF8);
                }
                catch { }
            }
        }
    }
}
