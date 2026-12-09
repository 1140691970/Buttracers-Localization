using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ButtracersLocalization
{
    /// <summary>
    /// 赛道 HUD / 结算明细等动态拼接文本的本地化模板集合。
    /// 通过各语言 JSON 的 "hud" 节点配置，新增语言无需修改 C# 代码。
    /// </summary>
    internal class HudPatterns
    {
        public string PlaceFormat = "第 {0} 名";
        public string PosSuffixFormat = "名 / {0}";
        public string LapFormat = "第 {0} 圈";
        public string BestPrefix = "BEST ";
        public string RecPrefix = "   REC ";
        public string GasPrefix = "GAS  ";
        public string GuardingSuffix = "  ·  GUARDING";
        public string GoText = "GO";
        public string OvertakesPrefix = "OVERTAKES ×";
        public string DirectHitsPrefix = "DIRECT HITS ×";
        public string ApocalypticFartsPrefix = "APOCALYPTIC FARTS ×";
    }

    /// <summary>
    /// 单个语言包模型，负责加载并解析 languages/&lt;code&gt;.json。
    /// 采用纯 C# 手写流式解析，避免 Unity JsonUtility 对 Dictionary / 私有嵌套类的限制。
    /// </summary>
    internal class LanguagePack
    {
        public string Code = string.Empty;
        public string DisplayName = string.Empty;
        public string FontGroup = "sc";
        public readonly List<string> SteamAliases = new List<string>();
        public readonly HudPatterns Hud = new HudPatterns();
        public readonly Dictionary<string, string> ExactMap = new Dictionary<string, string>(StringComparer.Ordinal);
        public readonly Dictionary<string, string> IgnoreCaseMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static LanguagePack LoadFromFile(string jsonPath)
        {
            if (!File.Exists(jsonPath))
                return null;

            string json = File.ReadAllText(jsonPath, Encoding.UTF8);
            LanguagePack pack = new LanguagePack();
            ParseJson(json, pack);

            if (string.IsNullOrEmpty(pack.Code))
                pack.Code = Path.GetFileNameWithoutExtension(jsonPath);
            if (string.IsNullOrEmpty(pack.DisplayName))
                pack.DisplayName = pack.Code;

            return pack;
        }

        public string Translate(string english)
        {
            if (string.IsNullOrEmpty(english))
                return english;

            string val;
            if (ExactMap.TryGetValue(english, out val))
                return val;

            string trimmed = english.Trim();
            if (ExactMap.TryGetValue(trimmed, out val))
                return val;

            if (IgnoreCaseMap.TryGetValue(trimmed, out val))
                return val;

            if (trimmed.StartsWith("OVERTAKES ×", StringComparison.Ordinal))
                return Hud.OvertakesPrefix + trimmed.Substring("OVERTAKES ×".Length);
            if (trimmed.StartsWith("DIRECT HITS ×", StringComparison.Ordinal))
                return Hud.DirectHitsPrefix + trimmed.Substring("DIRECT HITS ×".Length);
            if (trimmed.StartsWith("APOCALYPTIC FARTS ×", StringComparison.Ordinal))
                return Hud.ApocalypticFartsPrefix + trimmed.Substring("APOCALYPTIC FARTS ×".Length);

            return english;
        }

        private static void ParseJson(string json, LanguagePack pack)
        {
            int pos = 0;
            SkipWhitespace(json, ref pos);
            if (pos >= json.Length || json[pos] != '{')
                return;

            pos++; // skip '{'
            while (pos < json.Length)
            {
                SkipWhitespace(json, ref pos);
                if (pos >= json.Length) break;
                if (json[pos] == '}') { pos++; break; }
                if (json[pos] == ',') { pos++; continue; }
                if (json[pos] != '"') { pos++; continue; }

                string prop = ReadJsonString(json, ref pos);
                SkipWhitespace(json, ref pos);
                if (pos >= json.Length || json[pos] != ':') continue;
                pos++; // skip ':'
                SkipWhitespace(json, ref pos);
                if (pos >= json.Length) break;

                if (prop == "code" && json[pos] == '"')
                    pack.Code = ReadJsonString(json, ref pos);
                else if (prop == "language" && json[pos] == '"')
                    pack.DisplayName = ReadJsonString(json, ref pos);
                else if (prop == "fontGroup" && json[pos] == '"')
                    pack.FontGroup = ReadJsonString(json, ref pos);
                else if (prop == "steam" && json[pos] == '[')
                    ReadStringArray(json, ref pos, pack.SteamAliases);
                else if (prop == "hud" && json[pos] == '{')
                    ReadHudObject(json, ref pos, pack.Hud);
                else if (prop == "entries" && json[pos] == '[')
                    ReadEntriesArray(json, ref pos, pack);
                else
                    SkipJsonValue(json, ref pos);
            }
        }

        private static void ReadStringArray(string json, ref int pos, List<string> target)
        {
            pos++; // skip '['
            while (pos < json.Length)
            {
                SkipWhitespace(json, ref pos);
                if (pos >= json.Length) break;
                if (json[pos] == ']') { pos++; break; }
                if (json[pos] == ',') { pos++; continue; }
                if (json[pos] == '"')
                {
                    string v = ReadJsonString(json, ref pos);
                    if (!string.IsNullOrEmpty(v))
                        target.Add(v.ToLowerInvariant());
                }
                else
                {
                    SkipJsonValue(json, ref pos);
                }
            }
        }

        private static void ReadHudObject(string json, ref int pos, HudPatterns hud)
        {
            pos++; // skip '{'
            while (pos < json.Length)
            {
                SkipWhitespace(json, ref pos);
                if (pos >= json.Length) break;
                if (json[pos] == '}') { pos++; break; }
                if (json[pos] == ',') { pos++; continue; }
                if (json[pos] != '"') { pos++; continue; }

                string k = ReadJsonString(json, ref pos);
                SkipWhitespace(json, ref pos);
                if (pos >= json.Length || json[pos] != ':') continue;
                pos++;
                SkipWhitespace(json, ref pos);
                if (pos < json.Length && json[pos] == '"')
                {
                    string v = ReadJsonString(json, ref pos);
                    if (k == "placeFormat") hud.PlaceFormat = v;
                    else if (k == "posSuffixFormat") hud.PosSuffixFormat = v;
                    else if (k == "lapFormat") hud.LapFormat = v;
                    else if (k == "bestPrefix") hud.BestPrefix = v;
                    else if (k == "recPrefix") hud.RecPrefix = v;
                    else if (k == "gasPrefix") hud.GasPrefix = v;
                    else if (k == "guardingSuffix") hud.GuardingSuffix = v;
                    else if (k == "goText") hud.GoText = v;
                    else if (k == "overtakesPrefix") hud.OvertakesPrefix = v;
                    else if (k == "directHitsPrefix") hud.DirectHitsPrefix = v;
                    else if (k == "apocalypticFartsPrefix") hud.ApocalypticFartsPrefix = v;
                }
                else
                {
                    SkipJsonValue(json, ref pos);
                }
            }
        }

        private static void ReadEntriesArray(string json, ref int pos, LanguagePack pack)
        {
            pos++; // skip '['
            while (pos < json.Length)
            {
                SkipWhitespace(json, ref pos);
                if (pos >= json.Length) break;
                if (json[pos] == ']') { pos++; break; }
                if (json[pos] == ',') { pos++; continue; }
                if (json[pos] == '{')
                {
                    pos++;
                    string entryKey = null;
                    string entryVal = null;
                    while (pos < json.Length)
                    {
                        SkipWhitespace(json, ref pos);
                        if (pos >= json.Length) break;
                        if (json[pos] == '}') { pos++; break; }
                        if (json[pos] == ',') { pos++; continue; }
                        if (json[pos] != '"') { pos++; continue; }

                        string fk = ReadJsonString(json, ref pos);
                        SkipWhitespace(json, ref pos);
                        if (pos >= json.Length || json[pos] != ':') continue;
                        pos++;
                        SkipWhitespace(json, ref pos);
                        if (pos < json.Length && json[pos] == '"')
                        {
                            string fv = ReadJsonString(json, ref pos);
                            if (fk == "key") entryKey = fv;
                            else if (fk == "value") entryVal = fv;
                        }
                        else
                        {
                            SkipJsonValue(json, ref pos);
                        }
                    }

                    if (!string.IsNullOrEmpty(entryKey) && !string.IsNullOrEmpty(entryVal))
                    {
                        pack.ExactMap[entryKey] = entryVal;
                        if (!pack.IgnoreCaseMap.ContainsKey(entryKey))
                            pack.IgnoreCaseMap[entryKey] = entryVal;
                    }
                }
                else
                {
                    SkipJsonValue(json, ref pos);
                }
            }
        }

        private static void SkipJsonValue(string json, ref int pos)
        {
            SkipWhitespace(json, ref pos);
            if (pos >= json.Length) return;

            char c = json[pos];
            if (c == '"')
            {
                ReadJsonString(json, ref pos);
                return;
            }
            if (c == '{' || c == '[')
            {
                char open = c;
                char close = (c == '{') ? '}' : ']';
                int depth = 0;
                while (pos < json.Length)
                {
                    char ch = json[pos];
                    if (ch == '"')
                        ReadJsonString(json, ref pos);
                    else if (ch == open) { depth++; pos++; }
                    else if (ch == close) { depth--; pos++; if (depth <= 0) break; }
                    else pos++;
                }
                return;
            }

            while (pos < json.Length && json[pos] != ',' && json[pos] != '}' && json[pos] != ']')
                pos++;
        }

        private static void SkipWhitespace(string s, ref int pos)
        {
            while (pos < s.Length && char.IsWhiteSpace(s[pos]))
                pos++;
        }

        private static string ReadJsonString(string s, ref int pos)
        {
            pos++; // skip opening '"'
            StringBuilder sb = new StringBuilder();
            while (pos < s.Length)
            {
                char c = s[pos++];
                if (c == '"')
                    break;
                if (c == '\\' && pos < s.Length)
                {
                    char esc = s[pos++];
                    switch (esc)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (pos + 4 <= s.Length)
                            {
                                int code = Convert.ToInt32(s.Substring(pos, 4), 16);
                                sb.Append((char)code);
                                pos += 4;
                            }
                            break;
                        default: sb.Append(esc); break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }
    }
}
