using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using HarmonyLib;
using Buttracers;
using TMPro;
using UnityEngine;

namespace ButtracersLocalization
{
    /// <summary>
    /// 通用多语言文本本地化补丁：
    /// 1. 将 LanguageRegistry 中加载的所有语言动态注入 Buttracers.Loc；
    /// 2. 支持首次启动自动切换语言（优先匹配 Steam 语言，其次使用配置的 DefaultLanguage），同时保留游戏内切回英文的自由；
    /// 3. 补全原版未接入 Loc.T 的硬编码界面（赛道卡片、车手信息、道具名、赛中 HUD、结算表头等）。
    /// </summary>
    internal static class LocPatches
    {
        private static readonly FieldInfo s_LocMapField = AccessTools.Field(typeof(Loc), "s_Map");
        private static readonly FieldInfo s_LocLangField = AccessTools.Field(typeof(Loc), "<Language>k__BackingField");
        private static readonly FieldInfo s_LocOnChangedField = AccessTools.Field(typeof(Loc), "OnChanged");

        private static readonly FieldInfo s_TrackNameField = AccessTools.Field(typeof(TrackSelectScreen), "m_Name");
        private static readonly FieldInfo s_TrackTagField = AccessTools.Field(typeof(TrackSelectScreen), "m_Tag");

        private static readonly FieldInfo s_RacerSlotsField = AccessTools.Field(typeof(RacerSelectScreen), "m_Slots");
        private static readonly FieldInfo s_RacerRosterField = AccessTools.Field(typeof(RacerSelectScreen), "m_Roster");

        private static readonly FieldInfo s_HudPositionSuffixField = AccessTools.Field(typeof(RaceHUD), "m_PositionSuffix");
        private static readonly FieldInfo s_HudLapField = AccessTools.Field(typeof(RaceHUD), "m_Lap");
        private static readonly FieldInfo s_HudBestField = AccessTools.Field(typeof(RaceHUD), "m_Best");
        private static readonly FieldInfo s_HudGasLabelField = AccessTools.Field(typeof(RaceHUD), "m_GasLabel");
        private static readonly FieldInfo s_HudMessageField = AccessTools.Field(typeof(RaceHUD), "m_Message");
        private static readonly FieldInfo s_HudCountdownField = AccessTools.Field(typeof(RaceHUD), "m_Countdown");
        private static readonly FieldInfo s_HudWrongWayField = AccessTools.Field(typeof(RaceHUD), "m_WrongWay");
        private static readonly FieldInfo s_HudStrapTextField = AccessTools.Field(typeof(RaceHUD), "m_StrapText");
        private static readonly FieldInfo s_HudContentField = AccessTools.Field(typeof(RaceHUD), "m_Content");

        private static readonly Regex s_PlaceRegex = new Regex(@"^(\d+)(?:ST|ND|RD|TH) PLACE$", RegexOptions.Compiled);
        private static readonly Regex s_HudPosSuffixRegex = new Regex(@"^(?:ST|ND|RD|TH)\s*/\s*(\d+)$", RegexOptions.Compiled);
        private static readonly Regex s_HudLapRegex = new Regex(@"^LAP\s+(\d+/\d+)$", RegexOptions.Compiled);

        private static LanguagePack Active()
        {
            return LanguageRegistry.ActivePack;
        }

        private static string TranslateText(string english)
        {
            LanguagePack pack = Active();
            if (pack == null || string.IsNullOrEmpty(english))
                return english;

            string translated = pack.Translate(english);
            if (!string.Equals(translated, english, StringComparison.Ordinal))
                return translated;

            Match mPlace = s_PlaceRegex.Match(english.Trim());
            if (mPlace.Success)
                return string.Format(pack.Hud.PlaceFormat, mPlace.Groups[1].Value);

            return english;
        }

        private static void TranslateTmp(TMP_Text tmp)
        {
            if (tmp == null || string.IsNullOrEmpty(tmp.text))
                return;

            string t = tmp.text;
            string tr = TranslateText(t);
            if (!string.Equals(tr, t, StringComparison.Ordinal))
                tmp.text = tr;
        }

        [HarmonyPatch(typeof(Loc), "Available")]
        [HarmonyPostfix]
        private static void AvailablePostfix(ref List<ValueTuple<string, string>> __result)
        {
            if (__result == null)
                return;

            for (int p = 0; p < LanguageRegistry.AllPacks.Count; p++)
            {
                LanguagePack pack = LanguageRegistry.AllPacks[p];
                bool exists = false;
                for (int i = 0; i < __result.Count; i++)
                {
                    if (string.Equals(__result[i].Item1, pack.Code, StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                    __result.Add(new ValueTuple<string, string>(pack.Code, pack.DisplayName));
            }
        }

        [HarmonyPatch(typeof(Loc), "FromSteam")]
        [HarmonyPostfix]
        private static void FromSteamPostfix(string steamLanguage, ref string __result)
        {
            LanguagePack pack = LanguageRegistry.ResolveSteamLanguage(steamLanguage);
            if (pack != null)
                __result = pack.Code;
        }

        [HarmonyPatch(typeof(Loc), "Set")]
        [HarmonyPrefix]
        private static bool SetPrefix(string code)
        {
            LanguagePack pack = LanguageRegistry.GetByCode(code);
            if (pack == null)
            {
                LanguageRegistry.ActivePack = null;
                return true;
            }

            try
            {
                LanguageRegistry.ActivePack = pack;

                if (s_LocMapField != null)
                {
                    Dictionary<string, string> map = s_LocMapField.GetValue(null) as Dictionary<string, string>;
                    if (map == null)
                    {
                        map = new Dictionary<string, string>(StringComparer.Ordinal);
                        s_LocMapField.SetValue(null, map);
                    }
                    else
                    {
                        map.Clear();
                    }

                    foreach (KeyValuePair<string, string> kv in pack.ExactMap)
                        map[kv.Key] = kv.Value;
                }

                if (s_LocLangField != null)
                    s_LocLangField.SetValue(null, pack.Code);

                FontPatches.ApplyActiveFontGroup(pack.FontGroup);

                if (s_LocOnChangedField != null)
                {
                    Action onChanged = s_LocOnChangedField.GetValue(null) as Action;
                    if (onChanged != null)
                        onChanged.Invoke();
                }

                Plugin.LogSource.LogInfo(string.Format("Active language switched to {0} ({1}).", pack.DisplayName, pack.Code));
                return false;
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError("Loc.Set failed: " + ex);
                return true;
            }
        }

        [HarmonyPatch(typeof(Loc), "T")]
        [HarmonyPostfix]
        private static void TPostfix(string english, ref string __result)
        {
            if (Active() == null || string.IsNullOrEmpty(english))
                return;

            if (string.Equals(__result, english, StringComparison.Ordinal))
            {
                string translated = TranslateText(english);
                if (!string.Equals(translated, english, StringComparison.Ordinal))
                    __result = translated;
                else
                    Plugin.RecordMissingKey(english);
            }
        }

        [HarmonyPatch(typeof(SettingsApplier), "ApplyAll")]
        [HarmonyPostfix]
        private static void ApplyAllPostfix()
        {
            try
            {
                if (Plugin.AutoSelectLanguageOnFirstRun.Value && !Plugin.HasAppliedInitialLanguage.Value)
                {
                    LanguagePack target = null;

                    // 优先根据配置的默认语言或当前已选语言匹配；若配置为 auto 则优先跟随 Steam
                    string configured = Plugin.DefaultLanguage.Value;
                    if (string.Equals(configured, "auto", StringComparison.OrdinalIgnoreCase))
                    {
                        target = LanguageRegistry.GetByCode(Loc.Language);
                    }
                    else
                    {
                        target = LanguageRegistry.GetByCode(configured);
                    }

                    if (target == null)
                        target = LanguageRegistry.GetByCode(Loc.Language);
                    if (target == null && LanguageRegistry.AllPacks.Count > 0)
                        target = LanguageRegistry.AllPacks[0];

                    if (target != null)
                    {
                        Loc.Set(target.Code);
                        if (SaveSystem.Data != null && SaveSystem.Data.settings != null)
                        {
                            SaveSystem.Data.settings.language = target.Code;
                            SaveSystem.TouchSettings();
                        }
                        Plugin.LogSource.LogInfo(string.Format("Auto-selected {0} ({1}) on first run.", target.DisplayName, target.Code));
                    }

                    Plugin.HasAppliedInitialLanguage.Value = true;
                    Plugin.Instance.Config.Save();
                }

                string group = Active() != null ? Active().FontGroup : "sc";
                FontPatches.WarmupFonts(group);
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogError("ApplyAllPostfix error: " + ex);
            }
        }

        // === 补丁：原版未走 Loc.T 的硬编码界面文本 ===

        [HarmonyPatch(typeof(Items), "Name")]
        [HarmonyPostfix]
        private static void ItemsNamePostfix(ref string __result)
        {
            if (Active() != null && !string.IsNullOrEmpty(__result))
                __result = TranslateText(__result);
        }

        [HarmonyPatch(typeof(TrackSelectScreen), "Show")]
        [HarmonyPostfix]
        private static void TrackSelectShowPostfix(TrackSelectScreen __instance)
        {
            if (Active() == null || __instance == null)
                return;

            TranslateTmp(s_TrackNameField != null ? s_TrackNameField.GetValue(__instance) as TMP_Text : null);
            TranslateTmp(s_TrackTagField != null ? s_TrackTagField.GetValue(__instance) as TMP_Text : null);
        }

        [HarmonyPatch(typeof(TrackSelectScreen), "VenueRow")]
        [HarmonyPostfix]
        private static void TrackSelectVenueRowPostfix(UIButton b)
        {
            if (Active() == null || b == null)
                return;

            TMP_Text[] texts = b.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].gameObject.name == "Venue")
                    TranslateTmp(texts[i]);
            }
        }

        [HarmonyPatch(typeof(ChampionshipScreen), "CupCard")]
        [HarmonyPostfix]
        private static void CupCardPostfix(UIButton b, CupDef cup)
        {
            if (Active() == null || b == null)
                return;

            TMP_Text[] texts = b.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                string goName = texts[i].gameObject.name;
                if (goName == "Venues" && !string.IsNullOrEmpty(texts[i].text))
                {
                    string[] lines = texts[i].text.Split('\n');
                    for (int l = 0; l < lines.Length; l++)
                    {
                        int idx = lines[l].IndexOf("  ", StringComparison.Ordinal);
                        if (idx > 0 && idx + 2 < lines[l].Length)
                        {
                            string num = lines[l].Substring(0, idx);
                            string venueName = lines[l].Substring(idx + 2).Trim();
                            lines[l] = num + "  " + TranslateText(venueName);
                        }
                    }
                    texts[i].text = string.Join("\n", lines);
                }
                else if (goName == "Text")
                {
                    TranslateTmp(texts[i]);
                }
            }
        }

        [HarmonyPatch(typeof(RacerSelectScreen), "Refresh")]
        [HarmonyPostfix]
        private static void RacerSelectRefreshPostfix(RacerSelectScreen __instance)
        {
            if (Active() == null || __instance == null)
                return;

            Array slots = s_RacerSlotsField != null ? s_RacerSlotsField.GetValue(__instance) as Array : null;
            RacerDefinition[] roster = s_RacerRosterField != null ? s_RacerRosterField.GetValue(__instance) as RacerDefinition[] : null;
            if (slots == null || roster == null)
                return;

            for (int i = 0; i < slots.Length; i++)
            {
                object slot = slots.GetValue(i);
                if (slot == null)
                    continue;

                Type st = slot.GetType();
                int idx = (int)AccessTools.Field(st, "index").GetValue(slot);
                if (idx < 0 || idx >= roster.Length || roster[idx] == null)
                    continue;

                RacerDefinition def = roster[idx];
                TMP_Text nameT = AccessTools.Field(st, "name").GetValue(slot) as TMP_Text;
                TMP_Text bodyT = AccessTools.Field(st, "body").GetValue(slot) as TMP_Text;
                TMP_Text cNameT = AccessTools.Field(st, "cName").GetValue(slot) as TMP_Text;
                TMP_Text cBodyT = AccessTools.Field(st, "cBody").GetValue(slot) as TMP_Text;

                string trName = TranslateText(def.racerName);
                string trBody = TranslateText(def.bodyLabel) + "  ·  " + TranslateText(def.specialty);

                if (nameT != null) nameT.text = trName;
                if (cNameT != null) cNameT.text = trName;
                if (bodyT != null) bodyT.text = trBody;
                if (cBodyT != null) cBodyT.text = trBody;
            }
        }

        [HarmonyPatch(typeof(RaceScreens), "ResultsTable")]
        [HarmonyPostfix]
        private static void ResultsTablePostfix(RectTransform layer)
        {
            if (Active() == null || layer == null)
                return;

            TMP_Text[] texts = layer.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
                TranslateTmp(texts[i]);
        }

        [HarmonyPatch(typeof(RebindCell), "Create")]
        [HarmonyPostfix]
        private static void RebindCellCreatePostfix(RebindCell __result)
        {
            if (Active() == null || __result == null)
                return;

            TMP_Text[] texts = __result.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
                TranslateTmp(texts[i]);
        }

        [HarmonyPatch(typeof(RaceHUD), "Build")]
        [HarmonyPostfix]
        private static void RaceHudBuildPostfix(RaceHUD __instance)
        {
            if (Active() == null || __instance == null)
                return;

            TranslateTmp(s_HudWrongWayField != null ? s_HudWrongWayField.GetValue(__instance) as TMP_Text : null);

            RectTransform content = s_HudContentField != null ? s_HudContentField.GetValue(__instance) as RectTransform : null;
            if (content != null)
            {
                TMP_Text[] texts = content.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    string n = texts[i].gameObject.name;
                    if (n == "Stage" || n == "GasLabel" || n == "WrongWay")
                        TranslateTmp(texts[i]);
                }
            }
        }

        [HarmonyPatch(typeof(RaceHUD), "Announce")]
        [HarmonyPostfix]
        private static void RaceHudAnnouncePostfix(RaceHUD __instance)
        {
            if (Active() == null || __instance == null)
                return;

            TranslateTmp(s_HudStrapTextField != null ? s_HudStrapTextField.GetValue(__instance) as TMP_Text : null);
        }

        [HarmonyPatch(typeof(RaceHUD), "Update")]
        [HarmonyPostfix]
        private static void RaceHudUpdatePostfix(RaceHUD __instance)
        {
            LanguagePack pack = Active();
            if (pack == null || __instance == null)
                return;

            HudPatterns hud = pack.Hud;

            TMP_Text posSuffix = s_HudPositionSuffixField != null ? s_HudPositionSuffixField.GetValue(__instance) as TMP_Text : null;
            if (posSuffix != null && !string.IsNullOrEmpty(posSuffix.text))
            {
                Match m = s_HudPosSuffixRegex.Match(posSuffix.text.Trim());
                if (m.Success)
                    posSuffix.text = string.Format(hud.PosSuffixFormat, m.Groups[1].Value);
            }

            TMP_Text lap = s_HudLapField != null ? s_HudLapField.GetValue(__instance) as TMP_Text : null;
            if (lap != null && !string.IsNullOrEmpty(lap.text))
            {
                Match m = s_HudLapRegex.Match(lap.text.Trim());
                if (m.Success)
                    lap.text = string.Format(hud.LapFormat, m.Groups[1].Value);
            }

            TMP_Text best = s_HudBestField != null ? s_HudBestField.GetValue(__instance) as TMP_Text : null;
            if (best != null && !string.IsNullOrEmpty(best.text))
            {
                string b = best.text;
                if (b.StartsWith("BEST ", StringComparison.Ordinal))
                    best.text = b.Replace("BEST ", hud.BestPrefix).Replace("   REC ", hud.RecPrefix);
            }

            TMP_Text gas = s_HudGasLabelField != null ? s_HudGasLabelField.GetValue(__instance) as TMP_Text : null;
            if (gas != null && !string.IsNullOrEmpty(gas.text))
            {
                if (gas.text.StartsWith("GAS  ", StringComparison.Ordinal))
                    gas.text = hud.GasPrefix + gas.text.Substring(5);
                else
                    TranslateTmp(gas);
            }

            TMP_Text msg = s_HudMessageField != null ? s_HudMessageField.GetValue(__instance) as TMP_Text : null;
            if (msg != null && !string.IsNullOrEmpty(msg.text))
            {
                string mt = msg.text;
                if (mt.EndsWith("  ·  GUARDING", StringComparison.Ordinal))
                {
                    string itemPart = mt.Substring(0, mt.Length - "  ·  GUARDING".Length);
                    msg.text = TranslateText(itemPart) + hud.GuardingSuffix;
                }
                else
                {
                    TranslateTmp(msg);
                }
            }

            TMP_Text cd = s_HudCountdownField != null ? s_HudCountdownField.GetValue(__instance) as TMP_Text : null;
            if (cd != null && cd.text == "GO")
                cd.text = hud.GoText;

            TMP_Text ww = s_HudWrongWayField != null ? s_HudWrongWayField.GetValue(__instance) as TMP_Text : null;
            TranslateTmp(ww);
        }
    }
}
