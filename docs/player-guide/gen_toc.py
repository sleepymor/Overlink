"""Replace the plain Markdown TOC with a branded HTML list in both books."""

import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))

BOOKS = {
    "guidebook_en.md": ("Contents", [
        "What Is Overlink", "The Three Factions", "Card Types and Rarity", "The Board",
        "Setting Up: The Lineup", "The Turn", "The NP Economy", "Combat", "Damage",
        "Keywords", "Effects and Targets", "Nodes", "Victory and Defeat",
        "Card Catalogue", "Glossary",
    ]),
    "guidebook_id.md": ("Daftar Isi", [
        "Apa Itu Overlink", "Tiga Faksi", "Jenis Kartu dan Kelangkaan", "Papan Permainan",
        "Persiapan: Lineup Pembuka", "Giliran", "Ekonomi NP", "Pertarungan", "Kerusakan",
        "Kata Kunci", "Efek dan Target", "Node", "Kemenangan dan Kekalahan",
        "Katalog Kartu", "Glosarium",
    ]),
}

for filename, (heading, items) in BOOKS.items():
    path = os.path.join(HERE, filename)
    with open(path, "r", encoding="utf-8") as f:
        text = f.read()

    entries = "\n".join(f"<li><span>{item}</span></li>" for item in items)
    block = (
        '<div class="toc">\n'
        f"<h1>{heading}</h1>\n"
        f"<ol>\n{entries}\n</ol>\n"
        "</div>"
    )

    # Replace from the "# Contents" / "# Daftar Isi" heading through the last numbered item.
    pattern = re.compile(
        rf"^# {re.escape(heading)}\n\n(?:\d+\. .*\n)+",
        re.MULTILINE,
    )
    new_text, count = pattern.subn(block + "\n\n", text)
    if count == 0:
        print(f"{filename}: TOC not matched")
        continue
    with open(path, "w", encoding="utf-8") as f:
        f.write(new_text)
    print(f"{filename}: TOC replaced")
