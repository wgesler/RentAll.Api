"""Writes the User Guide page access rules for the API (Services/DocsSite.cs).

Each page can limit who sees it in its front matter:
    roles: [Admin, OfficeAdmin]          the user needs one of these roles
    features: [Accounting]               the organization needs all of these features
    featureExemptRoles: [Admin, ITAdmin] these roles skip the feature check
    hideForPartner: true                 hidden for Partner admins and Partner organizations
A page also follows the rules of the pages above it (accounting.md applies to accounting/...).

Usage: python build_access.py <pages folder> <output json>
"""
import json
import os
import re
import sys

KEYS = ("roles", "features", "featureExemptRoles", "hideForPartner")


def read_rules(path):
    with open(path, encoding="utf-8") as f:
        text = f.read().replace("\r\n", "\n")
    match = re.match(r"---\n(.*?)\n---\n", text, re.S)
    if not match:
        return None
    rules = {}
    for line in match.group(1).split("\n"):
        if ":" not in line:
            continue
        key, value = (part.strip() for part in line.split(":", 1))
        if key not in KEYS:
            continue
        if key == "hideForPartner":
            rules[key] = value.lower() == "true"
        else:
            rules[key] = [item.strip() for item in value.strip("[]").split(",") if item.strip()]
    return rules or None


def main(pages_root, output_path):
    pages = {}
    for folder, _, files in os.walk(pages_root):
        for name in files:
            if not name.endswith(".md"):
                continue
            relative = os.path.relpath(os.path.join(folder, name), pages_root).replace(os.sep, "/")
            pages[relative[:-3]] = read_rules(os.path.join(folder, name))

    access = {}
    for page in sorted(pages):
        parts = page.split("/")
        chain = ["/".join(parts[:i]) for i in range(1, len(parts) + 1)]
        rules = [pages[p] for p in chain if pages.get(p)]
        if rules:
            access[page + "/"] = rules

    with open(output_path, "w", encoding="utf-8") as f:
        json.dump({"pages": access}, f, indent=1)
    print(f"Wrote access rules for {len(access)} pages to {output_path}")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
