"""Verify the catalog's public CLI contract using synthetic rows only."""
import json
import subprocess
import sys


def search(*args, expected=0):
    result = subprocess.run(
        [sys.argv[1], sys.argv[2], "search", *args],
        capture_output=True, timeout=20, check=False)
    if result.returncode != expected or result.stderr or (expected and result.stdout):
        raise ValueError("Unexpected search exit code or output")
    if not expected:
        return json.loads(result.stdout)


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
