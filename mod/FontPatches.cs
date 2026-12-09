using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Buttracers;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ButtracersLocalization
{
    /// <summary>
    /// 多语言动态 SDF 字体回退补丁：
    /// 按语言包的 fontGroup（sc=微软雅黑、tc=微软正黑体、jp=YuGothic 等）按需创建动态多图集字体，
    /// 并在切换语言时自动把当前语言对应的字体排到回退表首位，确保简/繁字形与未来多语种正确显示。
    /// </summary>
    internal static class FontPatches
    {
        private class FontPair
        {
            public TMP_FontAsset Regular;
            public TMP_FontAsset Bold;
        }

        private static readonly Dictionary<string, FontPair> s_GroupFonts = new Dictionary<string, FontPair>(StringComparer.OrdinalIgnoreCase);
        private static readonly FieldInfo s_ThemeFontsField = AccessTools.Field(typeof(UITheme), "s_Fonts");
        private static string s_CurrentGroup = "sc";

        private static string[] GetCandidates(string group, bool bold)
        {
            string g = string.IsNullOrEmpty(group) ? "sc" : group.ToLowerInvariant();
            if (g == "tc")
            {
                return bold
                    ? new string[] { @"C:\Windows\Fonts\msjhbd.ttc", @"C:\Windows\Fonts\msjh.ttc", @"C:\Windows\Fonts\msyhbd.ttc", @"C:\Windows\Fonts\simhei.ttf" }
                    : new string[] { @"C:\Windows\Fonts\msjh.ttc", @"C:\Windows\Fonts\msyh.ttc", @"C:\Windows\Fonts\simhei.ttf" };
            }
            if (g == "jp")
            {
                return bold
                    ? new string[] { @"C:\Windows\Fonts\YuGothB.ttc", @"C:\Windows\Fonts\msyhbd.ttc" }
                    : new string[] { @"C:\Windows\Fonts\YuGothR.ttc", @"C:\Windows\Fonts\msyh.ttc" };
            }
            // 默认 sc / cjk：微软雅黑 -> 等线 -> 黑体
            return bold
                ? new string[] { @"C:\Windows\Fonts\msyhbd.ttc", @"C:\Windows\Fonts\Dengb.ttf", @"C:\Windows\Fonts\simhei.ttf", @"C:\Windows\Fonts\msyh.ttc" }
                : new string[] { @"C:\Windows\Fonts\msyh.ttc", @"C:\Windows\Fonts\Deng.ttf", @"C:\Windows\Fonts\simhei.ttf" };
        }

        private static TMP_FontAsset CreateDynamicFont(string[] candidates, string label)
        {
            for (int i = 0; i < candidates.Length; i++)
            {
                string path = candidates[i];
                if (!File.Exists(path))
                    continue;

                try
                {
                    TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(
                        path,
                        0,
                        90,
                        9,
                        GlyphRenderMode.SDFAA,
                        1024,
                        1024);

                    if (fa != null)
                    {
                        fa.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                        fa.isMultiAtlasTexturesEnabled = true;
                        fa.name = "ButtracersLoc_" + label;
                        fa.hideFlags = HideFlags.HideAndDontSave;
                        if (fa.material != null)
                            fa.material.hideFlags = HideFlags.HideAndDontSave;

                        Plugin.LogSource.LogInfo(string.Format("Created dynamic SDF font '{0}' from {1}.", fa.name, path));
                        return fa;
                    }
                }
                catch (Exception ex)
                {
                    Plugin.LogSource.LogWarning(string.Format("Failed creating font from {0}: {1}", path, ex.Message));
                }
            }
            return null;
        }

        private static FontPair EnsureGroupCreated(string group)
        {
            string key = string.IsNullOrEmpty(group) ? "sc" : group.ToLowerInvariant();
            FontPair pair;
            if (s_GroupFonts.TryGetValue(key, out pair))
                return pair;

            pair = new FontPair();
            pair.Regular = CreateDynamicFont(GetCandidates(key, false), key + "_Regular");
            pair.Bold = CreateDynamicFont(GetCandidates(key, true), key + "_Bold");
            if (pair.Bold == null) pair.Bold = pair.Regular;
            if (pair.Regular == null) pair.Regular = pair.Bold;

            s_GroupFonts[key] = pair;

            try
            {
                List<TMP_FontAsset> global = TMP_Settings.fallbackFontAssets;
                if (global == null)
                {
                    global = new List<TMP_FontAsset>();
                    TMP_Settings.fallbackFontAssets = global;
                }
                if (pair.Regular != null && !global.Contains(pair.Regular))
                    global.Add(pair.Regular);
                if (pair.Bold != null && !global.Contains(pair.Bold))
                    global.Add(pair.Bold);
            }
            catch { }

            return pair;
        }

        public static void WarmupFonts(string group)
        {
            EnsureGroupCreated(group);
        }

        public static void ApplyActiveFontGroup(string group)
        {
            if (string.IsNullOrEmpty(group))
                group = "sc";

            s_CurrentGroup = group;
            FontPair pair = EnsureGroupCreated(group);
            if (pair == null)
                return;

            // 将当前激活语言的字体置于 TMP_Settings 全局回退表前端
            try
            {
                List<TMP_FontAsset> global = TMP_Settings.fallbackFontAssets;
                if (global != null)
                {
                    PrioritizeInList(global, pair.Bold, false);
                    PrioritizeInList(global, pair.Regular, false);
                }
            }
            catch { }

            // 同步更新已缓存的 UITheme 字体回退顺序
            try
            {
                if (s_ThemeFontsField != null)
                {
                    Dictionary<string, TMP_FontAsset> cached = s_ThemeFontsField.GetValue(null) as Dictionary<string, TMP_FontAsset>;
                    if (cached != null)
                    {
                        foreach (KeyValuePair<string, TMP_FontAsset> kv in cached)
                        {
                            if (kv.Value != null)
                                AttachFallback(kv.Key, kv.Value, group);
                        }
                    }
                }
            }
            catch { }
        }

        private static void PrioritizeInList(List<TMP_FontAsset> list, TMP_FontAsset font, bool appendIfMissing)
        {
            if (list == null || font == null)
                return;

            int idx = list.IndexOf(font);
            if (idx > 0)
            {
                list.RemoveAt(idx);
                list.Insert(0, font);
            }
            else if (idx < 0 && appendIfMissing)
            {
                list.Insert(0, font);
            }
            else if (idx < 0)
            {
                list.Add(font);
            }
        }

        private static void AttachFallback(string fontName, TMP_FontAsset target, string group)
        {
            if (target == null)
                return;

            FontPair pair = EnsureGroupCreated(group);
            if (pair == null)
                return;

            bool useBold = fontName == "Display" || fontName == "DisplayBlack" || fontName == "BodyBold" || fontName == "CondensedSemi";
            TMP_FontAsset primary = useBold ? pair.Bold : pair.Regular;
            TMP_FontAsset secondary = useBold ? pair.Regular : pair.Bold;

            if (target.fallbackFontAssetTable == null)
                target.fallbackFontAssetTable = new List<TMP_FontAsset>();

            if (secondary != null && secondary != primary)
                PrioritizeInList(target.fallbackFontAssetTable, secondary, true);
            if (primary != null)
                PrioritizeInList(target.fallbackFontAssetTable, primary, true);
        }

        [HarmonyPatch(typeof(UITheme), "Font")]
        [HarmonyPostfix]
        private static void FontPostfix(string name, ref TMP_FontAsset __result)
        {
            if (__result == null)
                return;

            string group = LanguageRegistry.ActivePack != null ? LanguageRegistry.ActivePack.FontGroup : s_CurrentGroup;
            AttachFallback(name, __result, group);
        }
    }
}
