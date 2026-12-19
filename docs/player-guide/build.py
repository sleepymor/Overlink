"""Build the Overlink player guidebook PDFs.

Converts the Markdown sources to styled HTML, then prints them to PDF with
headless Edge. Run from anywhere:

    python docs/player-guide/build.py
"""

import os
import re
import subprocess
import sys
import tempfile

import markdown

HERE = os.path.dirname(os.path.abspath(__file__))
CSS = os.path.join(HERE, "style.css")
OUT_DIR = os.path.join(HERE, "out")

EDGE_CANDIDATES = [
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
]

BOOKS = [
    ("guidebook_en.md", "Overlink - Player Guidebook (EN)", "guidebook_en.pdf"),
    ("guidebook_id.md", "Overlink - Buku Panduan Pemain (ID)", "guidebook_id.pdf"),
]

TEMPLATE = """<!doctype html>
<html lang="{lang}">
<head>
<meta charset="utf-8">
<title>{title}</title>
<link rel="stylesheet" href="style.css">
</head>
<body>
{body}
</body>
</html>
"""


def find_edge():
    for path in EDGE_CANDIDATES:
        if os.path.exists(path):
            return path
    raise SystemExit("Edge not found; cannot print to PDF.")


def convert(name):
    src = os.path.join(HERE, name)
    with open(src, "r", encoding="utf-8") as f:
        text = f.read()

    html = markdown.markdown(
        text,
        extensions=["tables", "fenced_code", "attr_list", "md_in_html", "sane_lists"],
        output_format="html5",
    )

    # Markdown wraps raw <svg> blocks in <p>; unwrap so the diagram scales.
    html = re.sub(r"<p>\s*(<svg[\s\S]*?</svg>)\s*</p>", r"\1", html)

    lang = "id" if name.endswith("_id.md") else "en"
    title = dict((b[0], b[1]) for b in BOOKS)[name]

    out_html = os.path.join(HERE, name.replace(".md", ".html"))
    with open(out_html, "w", encoding="utf-8") as f:
        f.write(TEMPLATE.format(lang=lang, title=title, body=html))
    return out_html


def print_pdf(edge, html_path, pdf_path):
    url = "file:///" + html_path.replace("\\", "/")
    with tempfile.TemporaryDirectory() as profile:
        cmd = [
            edge,
            "--headless=new",
            "--disable-gpu",
            "--no-first-run",
            "--disable-extensions",
            f"--user-data-dir={profile}",
            "--no-pdf-header-footer",
            f"--print-to-pdf={pdf_path}",
            url,
        ]
        result = subprocess.run(cmd, capture_output=True, text=True, timeout=240)
    if not os.path.exists(pdf_path):
        sys.stderr.write(result.stdout + "\n" + result.stderr + "\n")
        raise SystemExit(f"PDF was not produced: {pdf_path}")
    return os.path.getsize(pdf_path)


def main():
    edge = find_edge()
    os.makedirs(OUT_DIR, exist_ok=True)

    for name, _title, pdf_name in BOOKS:
        html_path = convert(name)
        pdf_path = os.path.join(OUT_DIR, pdf_name)
        size = print_pdf(edge, html_path, pdf_path)
        print(f"{pdf_name}: {size/1024:.0f} KB")


if __name__ == "__main__":
    main()
