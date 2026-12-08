"""
Check Localization/eng/descriptions.json against the game's own ids and
report which ids have no description yet. Reads the game's pck (read only).

Usage:
    python scripts/check_descriptions.py [--missing]
"""
import json
import os
import sys

from extract_game_locale import find_pck, parse_directory

# Description key prefix to the game localization table that owns its ids.
ID_TABLES = {
    "character": "characters",
    "monster": "monsters",
    "ancient": "ancients",
    "event": "events",
    "act": "acts",
    "arena": "encounters",
    "encounter": "encounters",
}
# Prefixes whose ids are defined by the mod itself.
FIXED = {
    "npc": {"merchant", "fake_merchant"},
    "room": {"merchant", "treasure", "rest_site"},
    "node": {"unknown", "shop", "treasure", "rest_site", "monster", "elite", "boss", "ancient"},
    "world": {"map", "main_menu"},
}


def game_ids():
    """Map of prefix to the set of ids found in the game's English tables."""
    pck = find_pck()
    if not pck:
        raise SystemExit("Could not find SlayTheSpire2.pck. Set STS2_PCK.")
    index = {path: (offset, size) for path, offset, size in parse_directory(pck)[1]}
    ids = {}
    with open(pck, "rb") as f:
        for prefix, table in ID_TABLES.items():
            offset, size = index[f"localization/eng/{table}.json"]
            f.seek(offset)
            keys = json.loads(f.read(size))
            ids[prefix] = {k.split(".")[0] for k in keys if k.endswith((".title", ".name"))}
    return ids


def main():
    """Print unknown keys (failure) and, with --missing, ids lacking text."""
    path = os.path.join(os.path.dirname(__file__), "..", "Localization", "eng", "descriptions.json")
    with open(path, encoding="utf-8") as f:
        entries = json.load(f)
    ids = {**game_ids(), **FIXED}
    unknown = []
    for key in entries:
        parts = key.split(".")
        if len(parts) < 2 or parts[1] not in ids.get(parts[0], set()):
            unknown.append(key)
    print(f"{len(entries)} descriptions, {len(unknown)} unknown keys")
    for key in unknown:
        print("  unknown:", key)
    described = {".".join(k.split(".")[:2]) for k in entries}
    for prefix, known in ids.items():
        missing = sorted(i for i in known if f"{prefix}.{i}" not in described)
        print(f"{prefix}: {len(missing)} of {len(known)} without a description")
        if "--missing" in sys.argv:
            print("  " + ", ".join(missing))
    return 1 if unknown else 0


if __name__ == "__main__":
    sys.exit(main())
