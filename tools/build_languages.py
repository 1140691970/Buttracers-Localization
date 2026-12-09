# -*- coding: utf-8 -*-
"""
生成多语言包：mod/languages/zh-CN.json 与 mod/languages/zh-TW.json。
用法：python tools/build_languages.py
"""
import ctypes
import json
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
REPO_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, ".."))
LANG_DIR = os.path.join(REPO_ROOT, "mod", "languages")

# 从 entries_base.py 读取简体中文主词表
sys.path.insert(0, SCRIPT_DIR)
import entries_base as _src  # noqa: E402

RAW_ENTRIES = _src.ENTRIES

# 去重保持顺序
seen = set()
DEDUPED = []
for k, v in RAW_ENTRIES:
    if k not in seen:
        seen.add(k)
        DEDUPED.append((k, v))

# Windows kernel32 简转繁基础映射
_k32 = ctypes.WinDLL("kernel32", use_last_error=True)
LCMAP_TRADITIONAL_CHINESE = 0x04000000


def _lcmap_sc2tc(text):
    if not text:
        return text
    n = _k32.LCMapStringEx("zh-CN", LCMAP_TRADITIONAL_CHINESE, text, len(text), None, 0, None, None, 0)
    if n <= 0:
        return text
    buf = ctypes.create_unicode_buffer(n)
    _k32.LCMapStringEx("zh-CN", LCMAP_TRADITIONAL_CHINESE, text, len(text), buf, n, None, None, 0)
    return buf.value


# 繁體中文（zh-TW）词组级精准校对表（按长度降序应用，修补一对多简繁字及港台习惯用语）
TC_PHRASE_MAP = [
    # 词组与习惯用语（优先替换，避免被单字规则覆盖）
    ("简体中文", "繁體中文"),
    ("干干净净", "乾乾淨淨"),
    ("干净", "乾淨"),
    ("头发", "頭髮"),
    ("发型", "髮型"),
    ("轻松", "輕鬆"),
    ("松手", "鬆手"),
    ("松弛", "鬆弛"),
    ("宽松", "寬鬆"),
    ("莫西干", "莫霍克"),
    ("布局", "佈局"),
    ("连接", "連線"),
    ("冲线", "衝線"),
    ("冲水", "沖水"),
    ("冲洗", "沖洗"),
    ("冲！", "衝！"),
    ("向后", "向後"),
    ("之后", "之後"),
    ("以后", "以後"),
    ("后方", "後方"),
    ("后投掷", "後投擲"),
    ("几场后", "幾場後"),
    ("场后", "場後"),
    ("秒后", "秒後"),
    ("先油后洗", "先油後洗"),
    ("最后", "最後"),
    ("然后", "然後"),
    ("这里", "這裡"),
    ("那里", "那裡"),
    ("哪里", "哪裡"),
    ("手里", "手裡"),
    ("公里", "公里"),
    ("克罗地亚", "克羅埃西亞"),
    ("澳大利亚", "澳洲"),
    ("新西兰", "紐西蘭"),
    ("意大利", "義大利"),
    ("菜单", "選單"),
    ("联机", "連線"),
    ("手柄", "控制器"),
    ("分辨率", "解析度"),
    ("界面", "介面"),
    ("设置", "設定"),
    ("质量", "品質"),
    ("画质", "畫質"),
    ("预设", "預設"),
    ("默认", "預設"),
    ("加载中", "載入中"),
    ("刷新", "重新整理"),
    ("信息", "資訊"),
    ("数据", "資料"),
    ("软件", "軟體"),
    ("硬件", "硬體"),
    ("帧率", "幀率"),
    ("秒表", "碼錶"),
    ("迈速表", "時速錶"),
    ("出厂", "出廠"),
    ("原厂", "原廠"),
    ("云", "雲"),
    ("乌云", "烏雲"),
    ("里", "裡"),
    ("发出", "發出"),
    ("发车", "發車"),
    ("双发", "雙發"),
    ("百发百中", "百發百中"),
    ("发现", "發現"),
    ("发送", "發送"),
    ("展示台", "展示台"),
    ("领奖台", "頒獎台"),
    ("跳台", "跳台"),
    ("气象台", "氣象台"),
    ("后台", "後台"),
    ("尽", "盡"),
    ("脏兮兮", "髒兮兮"),
    ("面粉", "麵粉"),
    ("一尘不染", "一塵不染"),
    ("复古老炮", "復古老將"),
    ("复", "復"),
    ("制", "製"),
    ("着", "著"),
    ("只", "只"),
    ("只有你", "只有你"),
    ("么", "麼"),
    ("怎么", "怎麼"),
    ("什么", "什麼"),
    ("为什么", "為什麼"),
    ("并", "並"),
    ("准", "準"),
    ("够", "夠"),
    ("丰", "豐"),
    ("标配", "標配"),
    ("晒", "曬"),
    ("卷纸", "捲筒衛生紙"),
    ("马桶刷", "馬桶刷"),
    ("瓜皮帽", "竹蜻蜓帽"),
    ("折", "折"),
    ("斗", "鬥"),
    ("大乱斗", "大亂鬥"),
    ("占", "佔"),
    ("板", "板"),
    ("回", "回"),
    ("钟", "鐘"),
    ("才", "才"),
    ("划", "劃"),
    ("升", "升"),
    ("谷", "谷"),
    ("历", "歷"),
    ("苏", "蘇"),
    ("游", "遊"),
    ("游乐", "遊樂"),
    ("游泳圈", "游泳圈"),
    ("游戏", "遊戲"),
    ("游玩", "遊玩"),
    ("纪念", "紀念"),
    ("系", "系"),
    ("范", "範"),
    ("名媛范", "名媛風"),
    ("历", "歷"),
    ("余", "餘"),
    ("别", "別"),
    ("吓", "嚇"),
    ("坛", "壇"),
    ("声", "聲"),
    ("表", "表"),
    ("里", "裡"),
]


def to_tc(sc_text):
    if not sc_text:
        return sc_text
    # 先保护不应替换的“公里”（以免“里”变成“裡”）
    s = sc_text.replace("公里", "__KM_TOKEN__")
    # 按长度降序应用词组规则（优先在简体原文上匹配词组，再把其余字通过 LCMapStringEx 转繁）
    # 为了不让后续 LCMapStringEx 二次破坏，先用占位符标记已手动替换的繁体词组
    tokens = []
    sorted_rules = sorted(TC_PHRASE_MAP, key=lambda x: len(x[0]), reverse=True)
    for sc_pat, tc_rep in sorted_rules:
        if sc_pat in s:
            tok = f"__TC{len(tokens)}__"
            tokens.append((tok, tc_rep))
            s = s.replace(sc_pat, tok)

    s = _lcmap_sc2tc(s)
    s = s.replace("__KM_TOKEN__", "公里")
    for tok, tc_rep in reversed(tokens):
        s = s.replace(tok, tc_rep)
    return s


def write_pack(filename, code, language, steam, font_group, hud, entries):
    os.makedirs(LANG_DIR, exist_ok=True)
    out_path = os.path.join(LANG_DIR, filename)
    payload = {
        "code": code,
        "language": language,
        "steam": steam,
        "fontGroup": font_group,
        "hud": hud,
        "entries": [{"key": k, "value": v} for k, v in entries],
    }
    with open(out_path, "w", encoding="utf-8") as f:
        json.dump(payload, f, ensure_ascii=False, indent=2)
    print(f"Generated {out_path} ({len(entries)} entries)")


def main():
    sc_hud = {
        "placeFormat": "第 {0} 名",
        "posSuffixFormat": "名 / {0}",
        "lapFormat": "第 {0} 圈",
        "bestPrefix": "最佳 ",
        "recPrefix": "   纪录 ",
        "gasPrefix": "气量 ",
        "guardingSuffix": "  ·  护体中",
        "goText": "冲！",
        "overtakesPrefix": "超车 ×",
        "directHitsPrefix": "精准命中 ×",
        "apocalypticFartsPrefix": "灭世大喷射 ×",
    }
    tc_hud = {
        "placeFormat": "第 {0} 名",
        "posSuffixFormat": "名 / {0}",
        "lapFormat": "第 {0} 圈",
        "bestPrefix": "最佳 ",
        "recPrefix": "   紀錄 ",
        "gasPrefix": "氣量 ",
        "guardingSuffix": "  ·  護體中",
        "goText": "衝！",
        "overtakesPrefix": "超車 ×",
        "directHitsPrefix": "精準命中 ×",
        "apocalypticFartsPrefix": "滅世大噴射 ×",
    }

    write_pack(
        "zh-CN.json",
        "zh-CN",
        "简体中文",
        ["schinese", "chinese", "zh-cn", "zh_cn"],
        "sc",
        sc_hud,
        DEDUPED,
    )

    tc_entries = [(k, to_tc(v)) for k, v in DEDUPED]
    write_pack(
        "zh-TW.json",
        "zh-TW",
        "繁體中文",
        ["tchinese", "zh-tw", "zh_tw", "zh-hk", "zh_hk"],
        "tc",
        tc_hud,
        tc_entries,
    )


if __name__ == "__main__":
    main()
