import json, os
from collections import OrderedDict

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), "cards_en.json")
cards = json.load(open(SRC, encoding="utf-8"))

# Indonesian translations for every distinct abilityText in the pool.
ID = {
    "Activate: Draw 1 card and gain 1 NP.":
        "Aktifkan: Ambil 1 kartu dan dapatkan 1 NP.",
    "Activate: Draw 1 card.":
        "Aktifkan: Ambil 1 kartu.",
    "Activate: Draw 1 card. Gain 1 NP.":
        "Aktifkan: Ambil 1 kartu. Dapatkan 1 NP.",
    "Activate: Draw 2 cards.":
        "Aktifkan: Ambil 2 kartu.",
    "Activate: Gain 1 NP.":
        "Aktifkan: Dapatkan 1 NP.",
    "Activate: Gain 2 NP.":
        "Aktifkan: Dapatkan 2 NP.",
    "Activate: Give all allied active units +2 ATK permanently.":
        "Aktifkan: Beri semua unit aktif sekutu +2 ATK secara permanen.",
    "Activate: Give all allied active units +2 ATK this turn.":
        "Aktifkan: Beri semua unit aktif sekutu +2 ATK pada giliran ini.",
    "Activate: Give all allied active units +3 ATK permanently and deal 2 damage to all enemy active units.":
        "Aktifkan: Beri semua unit aktif sekutu +3 ATK secara permanen dan berikan 2 kerusakan kepada semua unit aktif musuh.",
    "Activate: Give an allied active unit +1 ATK permanently.":
        "Aktifkan: Beri satu unit aktif sekutu +1 ATK secara permanen.",
    "Activate: Grant all allied active units 2 Shield.":
        "Aktifkan: Berikan 2 Perisai kepada semua unit aktif sekutu.",
    "Activate: Grant an allied active unit 1 Shield.":
        "Aktifkan: Berikan 1 Perisai kepada satu unit aktif sekutu.",
    "Activate: Heal all allied active units for 2 HP.":
        "Aktifkan: Pulihkan 2 HP kepada semua unit aktif sekutu.",
    "Activate: Heal all allied active units for 3 HP. Repair self for 3 Shield.":
        "Aktifkan: Pulihkan 3 HP kepada semua unit aktif sekutu. Perbaiki diri sendiri sebesar 3 Perisai.",
    "Activate: Heal an allied active unit for 2 HP.":
        "Aktifkan: Pulihkan 2 HP kepada satu unit aktif sekutu.",
    "Activate: Repair self for 2 Shield.":
        "Aktifkan: Perbaiki diri sendiri sebesar 2 Perisai.",
    "CannotBlock. High ATK but cannot defend.":
        "TidakBisaMenahan. ATK tinggi tetapi tidak bisa bertahan.",
    "Deal 2 damage to all enemy active units.":
        "Berikan 2 kerusakan kepada semua unit aktif musuh.",
    "Deal 3 damage to all enemy active units.":
        "Berikan 3 kerusakan kepada semua unit aktif musuh.",
    "Deal 3 damage to an enemy active unit.":
        "Berikan 3 kerusakan kepada satu unit aktif musuh.",
    "Deal 4 damage to all enemy active units.":
        "Berikan 4 kerusakan kepada semua unit aktif musuh.",
    "Deal 4 damage to an enemy active unit.":
        "Berikan 4 kerusakan kepada satu unit aktif musuh.",
    "Deal 5 damage to an enemy active unit.":
        "Berikan 5 kerusakan kepada satu unit aktif musuh.",
    "Deal 6 damage to all enemy active units.":
        "Berikan 6 kerusakan kepada semua unit aktif musuh.",
    "Debuff all enemy active units -1 ATK this turn.":
        "Lemahkan semua unit aktif musuh -1 ATK pada giliran ini.",
    "Deploy: Buff an allied active unit +1 ATK this turn.":
        "Deploy: Perkuat satu unit aktif sekutu +1 ATK pada giliran ini.",
    "Deploy: Deal 2 damage to all enemy active units.":
        "Deploy: Berikan 2 kerusakan kepada semua unit aktif musuh.",
    "Deploy: Deal 2 damage to an enemy active unit.":
        "Deploy: Berikan 2 kerusakan kepada satu unit aktif musuh.",
    "Deploy: Deal 3 damage to all enemy active units.":
        "Deploy: Berikan 3 kerusakan kepada semua unit aktif musuh.",
    "Deploy: Deal 3 damage to an enemy active unit.":
        "Deploy: Berikan 3 kerusakan kepada satu unit aktif musuh.",
    "Deploy: Debuff an enemy active unit -2 ATK this turn.":
        "Deploy: Lemahkan satu unit aktif musuh -2 ATK pada giliran ini.",
    "Deploy: Destroy an enemy active unit.":
        "Deploy: Hancurkan satu unit aktif musuh.",
    "Deploy: Draw 1 card and grant an allied active unit 1 Shield.":
        "Deploy: Ambil 1 kartu dan berikan 1 Perisai kepada satu unit aktif sekutu.",
    "Deploy: Draw 1 card.":
        "Deploy: Ambil 1 kartu.",
    "Deploy: Draw 1 card. Gain 1 NP.":
        "Deploy: Ambil 1 kartu. Dapatkan 1 NP.",
    "Deploy: Draw 2 cards.":
        "Deploy: Ambil 2 kartu.",
    "Deploy: Draw 3 cards and gain 2 NP.":
        "Deploy: Ambil 3 kartu dan dapatkan 2 NP.",
    "Deploy: Draw 3 cards and gain 3 NP. Activate: Draw 1 card.":
        "Deploy: Ambil 3 kartu dan dapatkan 3 NP. Aktifkan: Ambil 1 kartu.",
    "Deploy: Exhaust all enemy active units.":
        "Deploy: Buat semua unit aktif musuh Kelelahan.",
    "Deploy: Exhaust an enemy active unit.":
        "Deploy: Buat satu unit aktif musuh Kelelahan.",
    "Deploy: Gain 1 NP.":
        "Deploy: Dapatkan 1 NP.",
    "Deploy: Gain 2 NP.":
        "Deploy: Dapatkan 2 NP.",
    "Deploy: Give all allied active units +1 ATK this turn.":
        "Deploy: Beri semua unit aktif sekutu +1 ATK pada giliran ini.",
    "Deploy: Give all allied active units +2 ATK permanently.":
        "Deploy: Beri semua unit aktif sekutu +2 ATK secara permanen.",
    "Deploy: Give an allied active unit +1 ATK this turn.":
        "Deploy: Beri satu unit aktif sekutu +1 ATK pada giliran ini.",
    "Deploy: Give an allied active unit +2 ATK permanently.":
        "Deploy: Beri satu unit aktif sekutu +2 ATK secara permanen.",
    "Deploy: Grant all allied active units 2 Shield.":
        "Deploy: Berikan 2 Perisai kepada semua unit aktif sekutu.",
    "Deploy: Grant all allied active units 3 Shield.":
        "Deploy: Berikan 3 Perisai kepada semua unit aktif sekutu.",
    "Deploy: Grant an allied active unit 2 Shield.":
        "Deploy: Berikan 2 Perisai kepada satu unit aktif sekutu.",
    "Deploy: Grant an allied active unit 3 Shield.":
        "Deploy: Berikan 3 Perisai kepada satu unit aktif sekutu.",
    "Deploy: Heal an allied active unit for 2 HP.":
        "Deploy: Pulihkan 2 HP kepada satu unit aktif sekutu.",
    "Deploy: Prevent an enemy active unit from blocking this turn.":
        "Deploy: Cegah satu unit aktif musuh untuk menahan pada giliran ini.",
    "Deploy: Repair self for 2 Shield.":
        "Deploy: Perbaiki diri sendiri sebesar 2 Perisai.",
    "Deploy: Repair self for 3 Shield.":
        "Deploy: Perbaiki diri sendiri sebesar 3 Perisai.",
    "Destroy an enemy active unit.":
        "Hancurkan satu unit aktif musuh.",
    "Destroy an enemy active unit. Grant all allied active units 1 Shield.":
        "Hancurkan satu unit aktif musuh. Berikan 1 Perisai kepada semua unit aktif sekutu.",
    "Draw 1 card.":
        "Ambil 1 kartu.",
    "Draw 2 cards.":
        "Ambil 2 kartu.",
    "Draw 3 cards.":
        "Ambil 3 kartu.",
    "Draw 4 cards. Gain 2 NP.":
        "Ambil 4 kartu. Dapatkan 2 NP.",
    "Exhaust all enemy active units and prevent them from blocking this turn.":
        "Buat semua unit aktif musuh Kelelahan dan cegah mereka untuk menahan pada giliran ini.",
    "Fast: Draw 1 card.":
        "Cepat: Ambil 1 kartu.",
    "Fast: Give an allied active unit +2 ATK this turn.":
        "Cepat: Beri satu unit aktif sekutu +2 ATK pada giliran ini.",
    "Fast: Give an allied active unit +3 ATK this turn and grant it 2 Shield.":
        "Cepat: Beri satu unit aktif sekutu +3 ATK pada giliran ini dan berikan 2 Perisai padanya.",
    "Fast: Give an allied active unit +3 ATK this turn.":
        "Cepat: Beri satu unit aktif sekutu +3 ATK pada giliran ini.",
    "Fast: Grant an allied active unit 3 Shield.":
        "Cepat: Berikan 3 Perisai kepada satu unit aktif sekutu.",
    "FirstStrike.":
        "SeranganPertama.",
    "FirstStrike. CannotBlock.":
        "SeranganPertama. TidakBisaMenahan.",
    "Gain 1 NP.":
        "Dapatkan 1 NP.",
    "Give an allied active unit +1 ATK permanently.":
        "Beri satu unit aktif sekutu +1 ATK secara permanen.",
    "Give an allied active unit +2 ATK this turn.":
        "Beri satu unit aktif sekutu +2 ATK pada giliran ini.",
    "Give an allied active unit +3 ATK this turn.":
        "Beri satu unit aktif sekutu +3 ATK pada giliran ini.",
    "Grant all allied active units 1 Shield.":
        "Berikan 1 Perisai kepada semua unit aktif sekutu.",
    "Grant all allied active units 3 Shield.":
        "Berikan 3 Perisai kepada semua unit aktif sekutu.",
    "Grant an allied active unit 2 Shield.":
        "Berikan 2 Perisai kepada satu unit aktif sekutu.",
    "Heal all allied active units for 2 HP.":
        "Pulihkan 2 HP kepada semua unit aktif sekutu.",
    "Heal all allied active units for 4 HP.":
        "Pulihkan 4 HP kepada semua unit aktif sekutu.",
    "Heal all allied active units for 5 HP. Grant all allied active units 2 Shield.":
        "Pulihkan 5 HP kepada semua unit aktif sekutu. Berikan 2 Perisai kepada semua unit aktif sekutu.",
    "Heal all allied active units for 6 HP. Grant all allied active units 4 Shield. Draw 2 cards.":
        "Pulihkan 6 HP kepada semua unit aktif sekutu. Berikan 4 Perisai kepada semua unit aktif sekutu. Ambil 2 kartu.",
    "Heal an allied active unit for 1 HP.":
        "Pulihkan 1 HP kepada satu unit aktif sekutu.",
    "Heal an allied active unit for 3 HP.":
        "Pulihkan 3 HP kepada satu unit aktif sekutu.",
    "Persistent: Deal 1 damage to all enemy active units at the start of each turn.":
        "Persisten: Berikan 1 kerusakan kepada semua unit aktif musuh pada awal setiap giliran.",
    "Persistent: Draw 1 card at the start of each turn.":
        "Persisten: Ambil 1 kartu pada awal setiap giliran.",
    "Persistent: Draw 2 cards and gain 2 NP at the start of each turn.":
        "Persisten: Ambil 2 kartu dan dapatkan 2 NP pada awal setiap giliran.",
    "Persistent: Draw 2 cards at the start of each turn.":
        "Persisten: Ambil 2 kartu pada awal setiap giliran.",
    "Persistent: Draw 3 cards, gain 3 NP, and give all allied active units +1 ATK at the start of each turn.":
        "Persisten: Ambil 3 kartu, dapatkan 3 NP, dan beri semua unit aktif sekutu +1 ATK pada awal setiap giliran.",
    "Persistent: Gain 1 NP at the start of each turn.":
        "Persisten: Dapatkan 1 NP pada awal setiap giliran.",
    "Persistent: Give all allied active units +1 ATK at the start of each turn.":
        "Persisten: Beri semua unit aktif sekutu +1 ATK pada awal setiap giliran.",
    "Persistent: Give all allied active units +1 ATK permanently at the start of each turn.":
        "Persisten: Beri semua unit aktif sekutu +1 ATK secara permanen pada awal setiap giliran.",
    "Persistent: Grant all allied active units 1 Shield at the start of each turn.":
        "Persisten: Berikan 1 Perisai kepada semua unit aktif sekutu pada awal setiap giliran.",
    "Persistent: Grant all allied active units 2 Shield at the start of each turn.":
        "Persisten: Berikan 2 Perisai kepada semua unit aktif sekutu pada awal setiap giliran.",
    "Persistent: Heal all allied active units for 1 HP at the start of each turn.":
        "Persisten: Pulihkan 1 HP kepada semua unit aktif sekutu pada awal setiap giliran.",
    "Persistent: Heal all allied active units for 2 HP at the start of each turn.":
        "Persisten: Pulihkan 2 HP kepada semua unit aktif sekutu pada awal setiap giliran.",
    "Persistent: Heal all allied active units for 3 HP and grant them 2 Shield at the start of each turn.":
        "Persisten: Pulihkan 3 HP kepada semua unit aktif sekutu dan berikan 2 Perisai pada awal setiap giliran.",
    "Persistent: Heal all allied active units for 4 HP and grant them 3 Shield at the start of each turn.":
        "Persisten: Pulihkan 4 HP kepada semua unit aktif sekutu dan berikan 3 Perisai pada awal setiap giliran.",
    "Piercing.":
        "Tusuk.",
    "Piercing. Deploy: Debuff all enemy active units -2 ATK this turn.":
        "Tusuk. Deploy: Lemahkan semua unit aktif musuh -2 ATK pada giliran ini.",
    "Piercing. FirstStrike. Deploy: Deal 3 damage to all enemy active units.":
        "Tusuk. SeranganPertama. Deploy: Berikan 3 kerusakan kepada semua unit aktif musuh.",
    "Shield 1.":
        "Perisai 1.",
    "Shield 1. Deploy: Heal an allied active unit for 2 HP.":
        "Perisai 1. Deploy: Pulihkan 2 HP kepada satu unit aktif sekutu.",
    "Shield 2.":
        "Perisai 2.",
    "Shield 2. Deploy: Heal all allied active units for 3 HP.":
        "Perisai 2. Deploy: Pulihkan 3 HP kepada semua unit aktif sekutu.",
    "Shield 3. Deploy: Heal all allied active units for 3 HP.":
        "Perisai 3. Deploy: Pulihkan 3 HP kepada semua unit aktif sekutu.",
    "Shield 3. Deploy: Heal all allied active units for 4 HP. Activate: Repair self for 3 Shield.":
        "Perisai 3. Deploy: Pulihkan 4 HP kepada semua unit aktif sekutu. Aktifkan: Perbaiki diri sendiri sebesar 3 Perisai.",
}

missing = sorted({c["abilityText"] for c in cards if c["abilityText"] and c["abilityText"] not in ID})
if missing:
    print("MISSING TRANSLATIONS:")
    for m in missing:
        print("  ", repr(m))

for c in cards:
    c["abilityTextId"] = ID.get(c["abilityText"], "")

out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "cards.json")
json.dump(cards, open(out, "w", encoding="utf-8"), indent=2, ensure_ascii=False)
print("wrote", out, "| translated", sum(1 for c in cards if c["abilityTextId"]), "of", sum(1 for c in cards if c["abilityText"]))
