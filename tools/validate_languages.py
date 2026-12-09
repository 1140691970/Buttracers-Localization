# -*- coding: utf-8 -*-
"""
校验 mod/languages/*.json 下所有语言包的格式、占位符、词条对齐度与内容合规性。
用法：python tools/validate_languages.py
"""
import glob
import json
import os
import re
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
LANG_DIR = os.path.abspath(os.path.join(SCRIPT_DIR, "..", "mod", "languages"))

files = sorted(glob.glob(os.path.join(LANG_DIR, "*.json")))
if not files:
    print(f"ERROR: No language JSON files found in {LANG_DIR}")
    sys.exit(1)

ph_re = re.compile(r"\{(\d+)(?::[^}]*)?\}")
banned = ["鸡巴", "雞巴", "操你", "傻逼", "肏", "肉棒", "阴茎", "陰莖", "阴道", "陰道", "色情", "做爱", "做愛"]
required_hud_keys = {
    "placeFormat", "posSuffixFormat", "lapFormat", "bestPrefix", "recPrefix",
    "gasPrefix", "guardingSuffix", "goText", "overtakesPrefix",
    "directHitsPrefix", "apocalypticFartsPrefix"
}

errors = []
all_key_sets = {}

for path in files:
    name = os.path.basename(path)
    try:
        with open(path, "r", encoding="utf-8") as f:
            data = json.load(f)
    except Exception as ex:
        errors.append(f"[{name}] Invalid UTF-8 JSON: {ex}")
        continue

    for field in ("code", "language", "fontGroup", "steam", "hud", "entries"):
        if field not in data:
            errors.append(f"[{name}] Missing top-level field '{field}'")

    hud = data.get("hud") or {}
    missing_hud = required_hud_keys - set(hud.keys())
    if missing_hud:
        errors.append(f"[{name}] Missing hud fields: {sorted(missing_hud)}")

    entries = data.get("entries") or []
    if len(entries) < 200:
        errors.append(f"[{name}] Too few entries: {len(entries)}")

    keys = set()
    for idx, e in enumerate(entries):
        k = e.get("key")
        v = e.get("value")
        if not k or not v:
            errors.append(f"[{name}][{idx}] Empty key or value: {e}")
            continue
        if k in keys:
            errors.append(f"[{name}][{idx}] Duplicate key: {k!r}")
        keys.add(k)

        k_ph = sorted(ph_re.findall(k))
        v_ph = sorted(ph_re.findall(v))
        if k_ph != v_ph:
            errors.append(f"[{name}][{idx}] Placeholder mismatch for {k!r}: key={k_ph}, val={v_ph}")

        for b in banned:
            if b in v:
                errors.append(f"[{name}][{idx}] Banned word {b!r} in {v!r}")

    all_key_sets[name] = keys
    print(f"Checked {name}: code={data.get('code')!r}, display={data.get('language')!r}, fontGroup={data.get('fontGroup')!r}, entries={len(entries)}")

# 跨语言词条对齐校验
base_name = sorted(all_key_sets.keys())[0]
base_keys = all_key_sets[base_name]
for name, keys in all_key_sets.items():
    if name == base_name:
        continue
    missing_from_base = base_keys - keys
    extra_vs_base = keys - base_keys
    if missing_from_base:
        errors.append(f"[{name}] Missing {len(missing_from_base)} keys compared to {base_name}: {sorted(list(missing_from_base))[:5]}")
    if extra_vs_base:
        errors.append(f"[{name}] Has {len(extra_vs_base)} extra keys compared to {base_name}: {sorted(list(extra_vs_base))[:5]}")

if errors:
    print("\nVALIDATION FAILED:")
    for err in errors:
        print(" ", err)
    sys.exit(1)

print(f"\nALL {len(files)} LANGUAGE PACKS PASSED VALIDATION (0 errors).")
