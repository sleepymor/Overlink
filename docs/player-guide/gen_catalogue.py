"""Generate the bilingual card catalogue and inject it into both guidebooks."""

import html
import json
import os

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "cards.json")

cards = json.load(open(SRC, encoding="utf-8"))

FACTION_ORDER = ["fsti", "frti", "fpb"]
FACTION_NAME = {
    "fsti": ("Frontier Science and Technology Institute", "FSTI"),
    "frti": ("Frontier Research and Technology Institute", "FRTI"),
    "fpb": ("Frontier Planning Bureau", "FPB"),
}
RARITY_ORDER = {"common": 0, "rare": 1, "epic": 2, "legendary": 3}
RARITY_LABEL = {"common": "Common", "rare": "Rare", "epic": "Epic", "legendary": "Legendary"}

T = {
    "en": {
        "num": "#", "name": "Card", "cost": "Cost", "stats": "A / H / S",
        "keywords": "Keywords", "ability": "Ability",
        "unit": "Unit", "ability_type": "Ability", "relay": "Relay", "protocol": "Protocol",
        "count": "cards",
    },
    "id": {
        "num": "#", "name": "Kartu", "cost": "Biaya", "stats": "A / H / P",
        "keywords": "Kata Kunci", "ability": "Kemampuan",
        "unit": "Unit", "ability_type": "Kemampuan", "relay": "Relay", "protocol": "Protokol",
        "count": "kartu",
    },
}

TYPE_LABEL = {
    "en": {"Unit": "Unit", "Ability": "Ability", "Relay": "Relay", "Protocol": "Protocol"},
    "id": {"Unit": "Unit", "Ability": "Kemampuan", "Relay": "Relay", "Protocol": "Protokol"},
}

# Keyword display names per language (internal enum name -> label).
KW = {
    "en": {"Piercing": "Piercing", "FirstStrike": "FirstStrike", "Lifesteal": "Lifesteal",
           "Draw": "Draw", "AoE": "AoE", "CannotBlock": "CannotBlock", "Activate": "Activate",
           "Deploy": "Deploy", "Fast": "Fast", "Shield": "Shield", "Heal": "Heal",
           "SummoningDelay": "SummoningDelay", "Persistent": "Persistent", "Exhaust": "Exhaust",
           "Repair": "Repair", "Counter": "Counter"},
    "id": {"Piercing": "Tusuk", "FirstStrike": "SeranganPertama", "Lifesteal": "Lifesteal",
           "Draw": "Ambil", "AoE": "AoE", "CannotBlock": "TidakBisaMenahan", "Activate": "Aktifkan",
           "Deploy": "Deploy", "Fast": "Cepat", "Shield": "Perisai", "Heal": "Pulihkan",
           "SummoningDelay": "TundaPanggilan", "Persistent": "Persisten", "Exhaust": "Kelelahan",
           "Repair": "Perbaiki", "Counter": "SeranganBalasan"},
}


def esc(text):
    return html.escape(text or "", quote=False)


def build(lang):
    t = T[lang]
    out = []

    for faction in FACTION_ORDER:
        rows = sorted(
            [c for c in cards if c["faction"] == faction],
            key=lambda c: (RARITY_ORDER[c["rarity"]], c["cost"], c["atk"], c["id"]),
        )
        full, token = FACTION_NAME[faction]
        out.append(f'<h2 class="faction-head {faction}">{token} — {esc(full)}</h2>')
        out.append(f'<p class="small">{len(rows)} {t["count"]} · '
                   f'{esc(full)}</p>')

        out.append('<table class="card-table">')
        out.append(
            "<thead><tr>"
            f"<th style='width:4%'>{t['num']}</th>"
            f"<th style='width:27%'>{t['name']}</th>"
            f"<th style='width:7%'>{t['cost']}</th>"
            f"<th style='width:11%'>{t['stats']}</th>"
            f"<th style='width:51%'>{t['ability']}</th>"
            "</tr></thead><tbody>"
        )

        for i, c in enumerate(rows, start=1):
            number = c["id"].split("_")[-1]
            name = esc(c["name"])
            type_label = TYPE_LABEL[lang][c["type"]]
            rarity = RARITY_LABEL[c["rarity"]]

            stats = "—"
            if c["type"] == "Unit":
                stats = f'{c["atk"]} / {c["hp"]} / {c["shield"]}'

            kws = [KW[lang][k] for k in c["keywords"]]
            kw_line = " · ".join(kws) if kws else ""

            ability_en = esc(c["abilityText"]) if c["abilityText"] else ""
            ability_id = esc(c["abilityTextId"]) if c["abilityTextId"] else ""

            if lang == "en":
                ability_cell = ability_en or "<span class='small'>—</span>"
                if ability_id:
                    ability_cell += f'<div class="id">{ability_id}</div>'
            else:
                ability_cell = ability_id or "<span class='small'>—</span>"
                if ability_en:
                    ability_cell += f'<div class="id">{ability_en}</div>'

            meta = f'<span class="small">{type_label} · {rarity}</span>'
            if kw_line:
                meta += f'<div class="kw">{kw_line}</div>'

            out.append(
                "<tr>"
                f'<td class="small">{number}</td>'
                f'<td><span class="name">{name}</span><br>{meta}</td>'
                f'<td class="cost">{c["cost"]}</td>'
                f'<td class="stats">{stats}</td>'
                f"<td>{ability_cell}</td>"
                "</tr>"
            )

        out.append("</tbody></table>")

    return "\n".join(out)


for lang, filename in (("en", "guidebook_en.md"), ("id", "guidebook_id.md")):
    path = os.path.join(HERE, filename)
    with open(path, "r", encoding="utf-8") as f:
        text = f.read()
    if "<!--CARD_CATALOGUE-->" not in text:
        print(f"{filename}: placeholder already replaced, skipping")
        continue
    text = text.replace("<!--CARD_CATALOGUE-->", build(lang))
    with open(path, "w", encoding="utf-8") as f:
        f.write(text)
    print(f"{filename}: catalogue injected")
