import os, re, json, glob
from collections import Counter

ROOT = r"E:\Games\Overlink"
CATALOG = os.path.join(ROOT, r"Assets\Resources\Cards\CardCatalog.asset")

guid_to_path = {}
for meta in glob.glob(os.path.join(ROOT, "Assets", "**", "*.asset.meta"), recursive=True):
    try:
        with open(meta, "r", encoding="utf-8", errors="ignore") as f:
            for line in f:
                m = re.match(r"guid:\s*([0-9a-f]{32})", line.strip())
                if m:
                    guid_to_path[m.group(1)] = meta[:-5]
                    break
    except Exception:
        pass

with open(CATALOG, "r", encoding="utf-8", errors="ignore") as f:
    order = re.findall(r"guid:\s*([0-9a-f]{32})", f.read())

KEYWORD = ["Piercing","FirstStrike","Lifesteal","Draw","AoE","CannotBlock","Activate",
           "Deploy","Fast","Shield","Heal","SummoningDelay","Persistent","Exhaust","Repair","Counter"]
EFFECT = ["DealDamage","DealAoEDamage","Heal","Draw","GainNP","Buff","Debuff","GrantShield",
          "Destroy","Summon","Move","Exhaust","AddKeyword","SwitchPosition","PreventBlock","Repair"]
TARGET = ["Self","Commander","EnemyCommander","AlliedActive","EnemyActive","AllAlliedActive",
          "AllEnemyActive","Node","EnemyNode","Deck","Discard","Hand"]
FACTION = ["fsti","frti","fpb"]
RARITY = ["common","rare","epic","legendary"]
CTYPE = ["Unit","Ability","Relay","Protocol"]


def hex_to_ints(hexstr):
    hexstr = hexstr.strip()
    if not hexstr:
        return []
    b = bytes.fromhex(hexstr)
    return [int.from_bytes(b[i:i + 4], "little") for i in range(0, len(b), 4)]


def unquote(val):
    val = val.strip()
    if val.startswith("'") and val.endswith("'") and len(val) >= 2:
        return val[1:-1].replace("''", "'")
    return val


def parse_card(path):
    with open(path, "r", encoding="utf-8", errors="ignore") as f:
        raw_lines = f.read().splitlines()

    # Fold YAML multi-line scalars (quoted and plain) into one logical line.
    TEXT_FIELDS = {"abilityText", "flavourText", "designNote", "cardName"}
    lines = []
    i = 0
    while i < len(raw_lines):
        line = raw_lines[i]
        m = re.match(r"^(\s*(?:- )?)([a-zA-Z][a-zA-Z0-9]*):\s*(.*)$", line)
        if m:
            key, value = m.group(2), m.group(3)
            quoted_open = value.startswith("'") and not (
                len(value) >= 2 and value.endswith("'") and not value.endswith("''"))
            if quoted_open or (key in TEXT_FIELDS and value and not value.startswith("'")):
                parts = [value]
                i += 1
                while i < len(raw_lines):
                    nxt_raw = raw_lines[i]
                    if not nxt_raw.strip():
                        i += 1
                        continue
                    # Quoted scalars continue until the closing quote; plain scalars
                    # continue only while indented past the field's two spaces.
                    if not quoted_open and not nxt_raw.startswith("    "):
                        break
                    nxt = nxt_raw.strip()
                    parts.append(nxt)
                    i += 1
                    if quoted_open and nxt.endswith("'"):
                        break
                lines.append(f"{m.group(1)}{key}: {' '.join(parts)}")
                continue
        lines.append(line)
        i += 1

    d, effects, cur, mode = {}, [], None, None
    for raw in lines:
        m = re.match(r"^  - ([a-zA-Z][a-zA-Z0-9]*):\s?(.*)$", raw)
        if m and mode == "effects":
            cur = {m.group(1): m.group(2).strip()}
            effects.append(cur)
            continue

        m = re.match(r"^    ([a-zA-Z][a-zA-Z0-9]*):\s?(.*)$", raw)
        if m and mode == "effects" and cur is not None:
            cur[m.group(1)] = m.group(2).strip()
            continue

        m = re.match(r"^  ([a-zA-Z][a-zA-Z0-9]*):\s?(.*)$", raw)
        if m:
            key, val = m.group(1), m.group(2).strip()
            if key == "effects":
                mode = "effects"
                d["effects"] = []
                continue
            mode = None
            d[key] = val

    return {
        "id": d.get("id", ""),
        "name": unquote(d.get("cardName", "")),
        "faction": FACTION[int(d.get("faction", "0") or 0)],
        "rarity": RARITY[int(d.get("rarity", "0") or 0)],
        "type": CTYPE[int(d.get("type", "0") or 0)],
        "cost": int(d.get("cost", "0") or 0),
        "atk": int(d.get("atk", "0") or 0),
        "hp": int(d.get("hp", "0") or 0),
        "shield": int(d.get("shield", "0") or 0),
        "keywords": [KEYWORD[k] for k in hex_to_ints(d.get("keywords", ""))],
        "abilityText": unquote(d.get("abilityText", "")),
        "flavourText": unquote(d.get("flavourText", "")),
        "effects": [
            {
                "type": EFFECT[int(e.get("type", "0") or 0)],
                "target": TARGET[int(e.get("target", "0") or 0)],
                "amount": int(e.get("amount", "0") or 0),
                "amount2": int(e.get("amount2", "0") or 0),
                "duration": int(e.get("duration", "0") or 0),
                "referenceId": e.get("referenceId", "").strip(),
                "fast": bool(int(e.get("fast", "0") or 0)),
            }
            for e in effects
        ],
    }


cards, seen = [], set()
for g in order:
    p = guid_to_path.get(g)
    if not p or not os.path.exists(p):
        continue
    c = parse_card(p)
    if not c["id"] or c["id"] in seen:
        continue
    seen.add(c["id"])
    cards.append(c)

print("cards:", len(cards))
print("faction:", dict(Counter(c["faction"] for c in cards)))
print("type:", dict(Counter(c["type"] for c in cards)))
print("rarity:", dict(Counter(c["rarity"] for c in cards)))
kw = Counter(k for c in cards for k in c["keywords"])
print("keywords:", dict(kw))

# Check for truncated text
bad = [c for c in cards if c["abilityText"] and not c["abilityText"].endswith(".")]
print("suspicious abilityText:", len(bad))
for c in bad[:5]:
    print("  ", c["id"], repr(c["abilityText"]))

out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "cards_en.json")
with open(out, "w", encoding="utf-8") as f:
    json.dump(cards, f, indent=2, ensure_ascii=False)
print("wrote", out)
