#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Ekstrakcja tekstu z PDFow tekstowych.
Wymaga: pip install pdfplumber tqdm
"""

import os
import sys
import json
import argparse
import hashlib
import re
from datetime import datetime

try:
    import pdfplumber
except ImportError:
    print("[BLAD] Brak pdfplumber. Zainstaluj: pip install pdfplumber tqdm")
    sys.exit(1)

try:
    from tqdm import tqdm
except ImportError:
    print("[BLAD] Brak tqdm. Zainstaluj: pip install pdfplumber tqdm")
    sys.exit(1)


def normalize_text(text):
    if not text:
        return ""
    text = re.sub(r"[ \t]+", " ", text)
    text = re.sub(r"\n{3,}", "\n\n", text)
    return text.strip()


def extract_pdf_text(pdf_path, max_chars=500000):
    pages_text = []
    try:
        with pdfplumber.open(pdf_path) as pdf:
            for page in pdf.pages:
                try:
                    t = page.extract_text() or ""
                    pages_text.append(t)
                except Exception:
                    pages_text.append("")
    except Exception as e:
        return None, str(e)
    text = normalize_text("\n\n".join(pages_text))
    if len(text) > max_chars:
        text = text[:max_chars]
    return text, None


def main():
    parser = argparse.ArgumentParser(description="Ekstrakcja tekstu z PDFow")
    parser.add_argument("--root", default=".")
    parser.add_argument("--output", default=".\\content.js")
    parser.add_argument("--max-chars", type=int, default=500000)
    parser.add_argument("--cache-dir", default=".text_cache")
    parser.add_argument("--min-chars-warning", type=int, default=50)
    args = parser.parse_args()

    root = os.path.abspath(args.root)
    if not os.path.isdir(root):
        print(f"[BLAD] Nie znaleziono folderu: {root}")
        sys.exit(1)

    os.makedirs(args.cache_dir, exist_ok=True)

    print(f"Skanowanie folderu {args.root}...")
    pdf_files = []
    for r, _, fs in os.walk(root):
        for f in fs:
            if f.lower().endswith(".pdf"):
                pdf_files.append(os.path.join(r, f))
    pdf_files.sort()

    print(f"Znaleziono {len(pdf_files)} plikow PDF")
    print("")
    if not pdf_files:
        sys.exit(0)

    root_name = os.path.basename(root.rstrip("\\/"))
    results = {}
    stats = {"ok": 0, "errors": 0, "suspicious": 0, "cached": 0, "total_chars": 0}
    error_list = []
    suspicious_list = []

    for pdf_path in tqdm(pdf_files, desc="Ekstrakcja", unit="pdf"):
        rel = os.path.relpath(pdf_path, root).replace("\\", "/")
        key = f"{root_name}/{rel}"

        key_hash = hashlib.md5(key.encode("utf-8")).hexdigest()
        cache_file = os.path.join(args.cache_dir, f"{key_hash}.txt")

        text = None
        if os.path.exists(cache_file):
            try:
                with open(cache_file, "r", encoding="utf-8") as cf:
                    text = cf.read()
                stats["cached"] += 1
            except Exception:
                text = None

        if text is None:
            text, err = extract_pdf_text(pdf_path, args.max_chars)
            if err:
                stats["errors"] += 1
                error_list.append((rel, err))
                text = ""
            else:
                try:
                    with open(cache_file, "w", encoding="utf-8") as cf:
                        cf.write(text)
                except Exception:
                    pass

        if text and len(text) >= args.min_chars_warning:
            stats["ok"] += 1
        elif text:
            stats["suspicious"] += 1
            suspicious_list.append((rel, len(text)))

        stats["total_chars"] += len(text)
        results[key] = text

    print("")
    print("=" * 60)
    print("Podsumowanie:")
    print(f"  Sukces:            {stats['ok']}")
    print(f"  Podejrzane:        {stats['suspicious']}")
    print(f"  Bledy:             {stats['errors']}")
    print(f"  Z cache:           {stats['cached']}")
    print(f"  Suma znakow:       {stats['total_chars']:,}")
    print("=" * 60)

    if suspicious_list:
        print("")
        print("Podejrzane pliki (moga byc skanami bez warstwy tekstowej):")
        for rel, n in suspicious_list[:20]:
            print(f"  [{n:>5} zn.] {rel}")
        if len(suspicious_list) > 20:
            print(f"  ... i {len(suspicious_list) - 20} wiecej")

    if error_list:
        print("")
        print("Bledy odczytu:")
        for rel, err in error_list[:20]:
            print(f"  {rel}: {err}")

    print("")
    print(f"Zapisywanie {args.output}...")
    header = (
        "// Ekstrakcja tekstu z PDFow\n"
        f"// Wygenerowano: {datetime.now().strftime('%Y-%m-%d %H:%M')}\n"
        f"// Dokumenty: {len(results)}, Suma znakow: {stats['total_chars']:,}\n"
        "const documentsContent = "
    )
    json_str = json.dumps(results, ensure_ascii=False)
    with open(args.output, "w", encoding="utf-8-sig") as f:
        f.write(header)
        f.write(json_str)
        f.write(";\n")

    size_mb = os.path.getsize(args.output) / (1024 * 1024)
    print(f"[OK] {args.output} ({size_mb:.1f} MB)")


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        print("\n[PRZERWANO]")
        sys.exit(130)