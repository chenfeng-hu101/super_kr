#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Super KR - Equipment & Module Assembly Pseudo-Resource Sync Tool
----------------------------------------------------------------
Extracts (or loads) Super KR's assembly pseudo-resource recipes
(tank_production, artillery_production, engine_production, air_production, shipyard_capital)
into tools/assembly_cost_recipes.json, and re-applies them cleanly onto the latest
upstream files in priority order:
    krai (3743040566) -> Kaiserreich (1521695605) -> Vanilla HOI4

Usage:
    python tools/sync_equipment_assembly_costs.py
"""

import json
import os
import re
import sys

PSEUDO_KEYS = (
    "tank_production",
    "air_production",
    "engine_production",
    "artillery_production",
    "shipyard_capital",
)

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
SK_ROOT = os.path.dirname(SCRIPT_DIR)
RECIPE_PATH = os.path.join(SCRIPT_DIR, "assembly_cost_recipes.json")

STEAM_ROOT = os.path.dirname(os.path.dirname(SK_ROOT))  # E:\SteamLibrary
KR_ROOT = os.path.join(STEAM_ROOT, "steamapps", "workshop", "content", "394360", "1521695605")
KRAI_ROOT = os.path.join(STEAM_ROOT, "steamapps", "workshop", "content", "394360", "3743040566")
VAN_ROOT = os.path.join(STEAM_ROOT, "steamapps", "common", "Hearts of Iron IV")


def strip_comment(line: str) -> str:
    idx = line.find("#")
    return line[:idx] if idx >= 0 else line


def find_top_entries(text: str):
    """
    Finds every depth-1 entry block `entry_name = { ... }` inside the top-level
    `equipments = { ... }` or `equipment_modules = { ... }` container.
    Returns list of (entry_name, body_start_idx, body_end_idx) where text[body_start_idx:body_end_idx]
    is inside the entry's `{ ... }`.
    """
    entries = []
    # Locate outer container `{`
    m_outer = re.search(r"\b(?:equipments|equipment_modules)\s*=\s*\{", text)
    if not m_outer:
        return entries

    i = m_outer.end()
    n = len(text)
    depth = 1
    while i < n and depth > 0:
        # Skip comments
        if text[i] == "#":
            nl = text.find("\n", i)
            i = n if nl < 0 else nl + 1
            continue
        if text[i].isspace():
            i += 1
            continue
        if text[i] == "}":
            depth -= 1
            i += 1
            continue
        if depth == 1:
            m_key = re.match(r"([A-Za-z0-9_.\-]+)\s*=\s*\{", text[i:])
            if m_key:
                key = m_key.group(1)
                b_start = i + m_key.end()
                j = b_start
                sub_d = 1
                while j < n and sub_d > 0:
                    if text[j] == "#":
                        nl = text.find("\n", j)
                        j = n if nl < 0 else nl + 1
                        continue
                    elif text[j] == '"':
                        j += 1
                        while j < n and text[j] != '"':
                            if text[j] == "\\":
                                j += 1
                            j += 1
                        j += 1
                        continue
                    elif text[j] == "{":
                        sub_d += 1
                    elif text[j] == "}":
                        sub_d -= 1
                    j += 1
                b_end = j - 1
                entries.append((key, b_start, b_end))
                i = j
                continue
        # Advance token/line
        if text[i] == "{":
            depth += 1
        i += 1
    return entries


def find_subblock(body: str, block_name: str):
    """
    Finds a direct child block `block_name = { ... }` at depth 0 within `body`.
    Returns (block_open_brace_after_idx, block_close_brace_idx) or None.
    """
    i = 0
    n = len(body)
    depth = 0
    while i < n:
        ch = body[i]
        if ch == "#":
            nl = body.find("\n", i)
            i = n if nl < 0 else nl + 1
            continue
        if ch == '"':
            i += 1
            while i < n and body[i] != '"':
                if body[i] == "\\":
                    i += 1
                i += 1
            i += 1
            continue
        if depth == 0:
            m = re.match(rf"\b{re.escape(block_name)}\s*=\s*\{{", body[i:])
            if m and (i == 0 or not (body[i - 1].isalnum() or body[i - 1] == "_")):
                s = i + m.end()
                j = s
                d = 1
                while j < n and d > 0:
                    if body[j] == "#":
                        nl = body.find("\n", j)
                        j = n if nl < 0 else nl + 1
                        continue
                    elif body[j] == "{":
                        d += 1
                    elif body[j] == "}":
                        d -= 1
                    j += 1
                return (s, j - 1)
        if ch == "{":
            depth += 1
        elif ch == "}":
            depth -= 1
        i += 1
    return None


def parse_resource_kv(res_body: str):
    """Returns ordered list of (key, int_or_str_val) ignoring comments."""
    out = []
    for ln in res_body.splitlines():
        clean = strip_comment(ln)
        for m in re.finditer(r"\b([A-Za-z0-9_]+)\s*=\s*([\-0-9.]+)", clean):
            out.append((m.group(1), m.group(2)))
    return out


def extract_recipes_from_sk():
    recipes = {}
    eq_root = os.path.join(SK_ROOT, "common", "units", "equipment")
    for dp, _, fns in os.walk(eq_root):
        for fn in sorted(fns):
            if not fn.endswith(".txt"):
                continue
            full = os.path.join(dp, fn)
            rel = os.path.relpath(full, SK_ROOT).replace("\\", "/")
            txt = open(full, encoding="utf-8-sig").read()
            is_module = "/modules/" in rel
            res_block_key = "build_cost_resources" if is_module else "resources"
            file_rec = {}
            for ename, bs, be in find_top_entries(txt):
                body = txt[bs:be]
                sb = find_subblock(body, res_block_key)
                if not sb:
                    continue
                kvs = parse_resource_kv(body[sb[0]:sb[1]])
                pseudo = {k: int(v) if v.isdigit() else v for k, v in kvs if k in PSEUDO_KEYS}
                if pseudo:
                    all_res = {k: int(v) if v.isdigit() else v for k, v in kvs}
                    file_rec[ename] = {
                        "block": res_block_key,
                        "pseudo": pseudo,
                        "full_fallback": all_res,
                    }
            if file_rec:
                recipes[rel] = file_rec
    return recipes


def resolve_upstream(rel: str, use_krai: bool = True):
    candidates = []
    if use_krai:
        candidates.append(("krai", os.path.join(KRAI_ROOT, rel)))
    candidates.append(("KR", os.path.join(KR_ROOT, rel)))
    candidates.append(("Vanilla", os.path.join(VAN_ROOT, rel)))
    for label, p in candidates:
        if os.path.isfile(p):
            return label, p
    raise FileNotFoundError(f"No upstream base found for {rel}")


def inject_into_text(text: str, file_rec: dict) -> tuple:
    entries = find_top_entries(text)
    edits = []
    matched = 0
    for ename, bs, be in entries:
        if ename not in file_rec:
            continue
        matched += 1
        spec = file_rec[ename]
        bname = spec["block"]
        pseudo = spec["pseudo"]
        body = text[bs:be]
        sb = find_subblock(body, bname)

        if sb is not None:
            rb_start, rb_end = sb
            rb_text = body[rb_start:rb_end]
            existing = {k for k, _ in parse_resource_kv(rb_text)}
            to_add = [(k, v) for k, v in pseudo.items() if k not in existing]
            if not to_add:
                continue

            # Detect indentation inside resource block
            m_ind = re.search(r"\n([ \t]+)[A-Za-z0-9_#]", rb_text)
            indent = m_ind.group(1) if m_ind else "\t\t\t"
            m_close_ind = re.search(r"([ \t]*)$", rb_text)
            close_indent = m_close_ind.group(1) if m_close_ind else "\t\t"

            trimmed = rb_text.rstrip(" \t\r\n")
            add_lines = "".join(f"\n{indent}{k} = {v}" for k, v in to_add)
            new_rb = f"{trimmed}{add_lines}\n{close_indent}"
            new_body = body[:rb_start] + new_rb + body[rb_end:]
            edits.append((bs, be, new_body))
        else:
            # Entry didn't have its own resources / build_cost_resources block: create one using full_fallback
            m_ind = re.search(r"\n([ \t]+)[A-Za-z0-9_]", body)
            prop_indent = m_ind.group(1) if m_ind else "\t\t"
            inner_indent = prop_indent + "\t"
            m_close_ind = re.search(r"([ \t]*)$", body)
            entry_close_indent = m_close_ind.group(1) if m_close_ind else "\t"

            res_map = spec["full_fallback"] if bname == "resources" else pseudo
            lines = "\n".join(f"{inner_indent}{k} = {v}" for k, v in res_map.items())
            block_str = f"\n{prop_indent}{bname} = {{\n{lines}\n{prop_indent}}}"
            trimmed = body.rstrip(" \t\r\n")
            new_body = f"{trimmed}{block_str}\n{entry_close_indent}"
            edits.append((bs, be, new_body))

    # Apply from bottom to top so indices remain valid
    out = text
    for bs, be, nb in reversed(edits):
        out = out[:bs] + nb + out[be:]
    return out, matched


def check_braces(text: str) -> int:
    bal = 0
    for ln in text.splitlines():
        s = strip_comment(ln)
        bal += s.count("{") - s.count("}")
    return bal


def main():
    use_krai = "--no-krai" not in sys.argv
    if os.path.isfile(RECIPE_PATH) and "--reextract" not in sys.argv:
        recipes = json.load(open(RECIPE_PATH, encoding="utf-8"))
        print(f"Loaded existing recipes from {RECIPE_PATH} ({len(recipes)} files)")
    else:
        recipes = extract_recipes_from_sk()
        with open(RECIPE_PATH, "w", encoding="utf-8") as f:
            json.dump(recipes, f, indent=2, ensure_ascii=False, sort_keys=True)
        print(f"Extracted recipes from Super KR to {RECIPE_PATH} ({len(recipes)} files)")

    total_entries = 0
    for rel, file_rec in sorted(recipes.items()):
        src_label, src_path = resolve_upstream(rel, use_krai=use_krai)
        base_txt = open(src_path, encoding="utf-8-sig").read()
        merged_txt, matched = inject_into_text(base_txt, file_rec)
        bal = check_braces(merged_txt)
        if bal != 0:
            raise RuntimeError(f"Brace imbalance ({bal}) after merging {rel} from {src_label}!")
        if matched != len(file_rec):
            missing = sorted(set(file_rec) - {e[0] for e in find_top_entries(merged_txt)})
            raise RuntimeError(f"Missing {len(file_rec) - matched} recipe entries in {rel} ({src_label}): {missing}")

        dst_path = os.path.join(SK_ROOT, rel)
        with open(dst_path, "w", encoding="utf-8", newline="\n") as f:
            f.write(merged_txt)
        total_entries += matched
        print(f"  [OK] {rel:<52} <- {src_label:<7} ({matched}/{len(file_rec)} entries injected, braces=0)")

    print(f"\nDONE: Synchronized {len(recipes)} files ({total_entries} equipment/module entries) cleanly.")


if __name__ == "__main__":
    main()
