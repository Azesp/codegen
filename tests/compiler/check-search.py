"""Verify the catalog's public CLI contract using synthetic rows only."""
import json
import subprocess
import sys


def invoke(*args, expected=0):
    result = subprocess.run(
        [sys.argv[1], sys.argv[2], *args],
        capture_output=True, timeout=20, check=False)
    if result.returncode != expected or result.stderr or (expected and result.stdout):
        raise ValueError("Unexpected search exit code or output")
    if not expected:
        return json.loads(result.stdout)


def search(*args, expected=0):
    return invoke("search", *args, expected=expected)


page = [{"id": "01900000-0000-7000-8000-00000000000" + n, "name": "Linen scarf"}
        for n in "34"]
if search("linen", "id,name", "0", "2") != page:
    raise ValueError("Unstable projection or order")
if search("linen", "name", "2", "2") != [{"name": "Linen shirt"}]:
    raise ValueError("Incorrect final page")
for word in ("Draft", "Other tenant", "%", "*"):
    if search(word, "name", "0", "50") != []:
        raise ValueError("Unexpected product visibility")
for fields, offset, limit in (("cost", "0", "1"), ("id,PublicId", "0", "2"),
                              ("name", "1", "51"), ("id", "-1", "1"), ("name", "bad", "1")):
    search("linen", fields, offset, limit, expected=2)
print("11 catalog CLI probes passed")

shirts = "01900000-0000-7000-8000-000000000011"
scarves = "01900000-0000-7000-8000-000000000012"
hidden = "01900000-0000-7000-8000-000000000013"
categories = [{"id": scarves, "name": "Scarves", "count": 2},
              {"id": shirts, "name": "Shirts", "count": 1}]
if invoke("categories", "0", "50") != categories or invoke("categories", "1", "1") != categories[1:]:
    raise ValueError("Incorrect category visibility, count or pagination")
if invoke("category", scarves, "id,name", "1", "1") != page[1:]:
    raise ValueError("Unstable category product order")
if invoke("category", shirts, "DisplayName", "0", "1") != [{"name": "Linen shirt"}]:
    raise ValueError("Unexpected category projection")
if invoke("category", hidden, "name", "0", "50") != []:
    raise ValueError("Hidden category disclosed")
invoke("categories", "0", "51", expected=2)
invoke("category", "bad", "id", "0", "1", expected=2)
invoke("category", shirts, "cost", "0", "1", expected=2)
print("8 category CLI probes passed")
