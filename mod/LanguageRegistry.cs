using System;
using System.Collections.Generic;
using System.IO;

namespace ButtracersLocalization
{
    /// <summary>
    /// 多语言注册表：自动扫描 languages/*.json，并维护当前激活的语言包。
    /// 后续新增语言只需在 languages/ 目录放置新的 &lt;code&gt;.json，无需改动 C# 代码。
    /// </summary>
    internal static class LanguageRegistry
    {
        public static readonly List<LanguagePack> AllPacks = new List<LanguagePack>();
        private static readonly Dictionary<string, LanguagePack> s_ByCode = new Dictionary<string, LanguagePack>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, LanguagePack> s_BySteam = new Dictionary<string, LanguagePack>(StringComparer.OrdinalIgnoreCase);

        public static LanguagePack ActivePack;

        public static void LoadAll(string languagesDir)
        {
            AllPacks.Clear();
            s_ByCode.Clear();
            s_BySteam.Clear();
            ActivePack = null;

            if (!Directory.Exists(languagesDir))
            {
                Plugin.LogSource.LogWarning("Languages directory not found: " + languagesDir);
                return;
            }

            string[] files = Directory.GetFiles(languagesDir, "*.json", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < files.Length; i++)
            {
                try
                {
                    LanguagePack pack = LanguagePack.LoadFromFile(files[i]);
                    if (pack == null || pack.ExactMap.Count == 0)
                        continue;

                    AllPacks.Add(pack);
                    s_ByCode[pack.Code] = pack;

                    for (int s = 0; s < pack.SteamAliases.Count; s++)
                    {
                        string alias = pack.SteamAliases[s];
                        if (!string.IsNullOrEmpty(alias) && !s_BySteam.ContainsKey(alias))
                            s_BySteam[alias] = pack;
                    }

                    Plugin.LogSource.LogInfo(string.Format(
                        "Loaded language pack '{0}' ({1}) - {2} entries, fontGroup={3}.",
                        pack.Code, pack.DisplayName, pack.ExactMap.Count, pack.FontGroup));
                }
                catch (Exception ex)
                {
                    Plugin.LogSource.LogError(string.Format("Failed to load language pack {0}: {1}", files[i], ex.Message));
                }
            }
        }

        public static LanguagePack GetByCode(string code)
        {
            if (string.IsNullOrEmpty(code))
                return null;
            LanguagePack pack;
            return s_ByCode.TryGetValue(code, out pack) ? pack : null;
        }

        public static LanguagePack ResolveSteamLanguage(string steamLanguage)
        {
            if (string.IsNullOrEmpty(steamLanguage))
                return null;

            LanguagePack pack;
            if (s_BySteam.TryGetValue(steamLanguage.Trim(), out pack))
                return pack;
            if (s_ByCode.TryGetValue(steamLanguage.Trim(), out pack))
                return pack;
            return null;
        }
    }
}
