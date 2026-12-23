"""Builds the Creator Companion listing (index.json) and a small web page from release zips.

usage: build_listing.py ZIPS OUT OWNER REPO
ZIPS holds one folder per release tag with the package zip inside.
"""
import hashlib, html, json, pathlib, sys, zipfile

zips, out, owner, repo = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2]), sys.argv[3], sys.argv[4]
base = f"https://{owner.lower()}.github.io/{repo}"
versions = {}
for path in sorted(zips.glob("*/*.zip")):
    with zipfile.ZipFile(path) as z:
        if "package.json" not in z.namelist():
            continue
        package = json.loads(z.read("package.json"))
    package["url"] = f"https://github.com/{owner}/{repo}/releases/download/{path.parent.name}/{path.name}"
    package["zipSHA256"] = hashlib.sha256(path.read_bytes()).hexdigest()
    versions.setdefault(package["name"], {"versions": {}})["versions"][package["version"]] = package
if not versions:
    sys.exit("no package zips found")

listing = {"name": "LumaRig", "id": "com.lumarig.listing", "url": f"{base}/index.json", "author": "Grimwald", "packages": versions}
out.mkdir(parents=True, exist_ok=True)
(out / "index.json").write_text(json.dumps(listing, indent=2))

add = html.escape(f"vcc://vpm/addRepo?url={base}/index.json")
(out / "index.html").write_text(f"""<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>LumaRig for VRChat</title>
<style>body{{background:#0c0e16;color:#e8ecf8;font:18px/1.5 system-ui,sans-serif;max-width:40rem;margin:10vh auto;padding:0 1.5rem;text-align:center}}
img{{max-width:26rem;width:100%}}a{{color:#1fd6ff}}.add{{display:inline-block;background:#7a35f2;color:#fff;padding:.8rem 2rem;border-radius:.6rem;font-weight:700;text-decoration:none;margin:1.5rem}}
code{{background:#1a1e2c;padding:.3rem .6rem;border-radius:.3rem;font-size:.8em;word-break:break-all}}</style>
<img src="logo.svg" alt="LumaRig"><p>Free stage lighting for VRChat worlds.</p>
<a class="add" href="{add}">Add to VCC</a>
<p>Nothing happens? In the Creator Companion, open Settings, then Packages, and add this address:<br><code>{base}/index.json</code></p>
<p><a href="https://github.com/{owner}/{repo}">Pictures, manual and source on GitHub</a></p></html>""")
print("versions:", ", ".join(v for p in versions.values() for v in p["versions"]))
