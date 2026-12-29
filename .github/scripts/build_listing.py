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
title = "LumaRig: free Unity stage lighting package for VRChat worlds"
about = "LumaRig is a free Unity package for VRChat world creators: volumetric stage lights, moving heads, lasers, trusses and a synced lighting desk, with AudioLink support."
pictures = [("stage", "Festival stage in VRChat with volumetric lights, lasers and blinders"), ("venue-club", "VRChat club with stage lights and a mirror ball"),
            ("venue-arena", "VRChat concert stage with video wall and follow spots"), ("venue-warehouse", "VRChat warehouse with rows of beam lights"),
            ("venue-theatre", "VRChat theater with warm and cool front light"), ("console", "Synced lighting desk with faders and live screens")]
show = "".join(f'<img class="shot" src="{name}.jpg" alt="{alt}" width="1600" height="{900 if name == "console" else 850}" loading="lazy">' for name, alt in pictures)
newest = max((p for v in versions.values() for p in v["versions"].values()), key=lambda p: [int(x) if x.isdigit() else 0 for x in p["version"].split(".")])["version"]
facts = json.dumps({"@context": "https://schema.org", "@type": "SoftwareApplication", "name": "LumaRig", "description": about, "applicationCategory": "DeveloperApplication",
                    "operatingSystem": "Windows", "softwareVersion": newest, "url": f"{base}/", "image": f"{base}/stage.jpg", "author": {"@type": "Person", "name": "Grimwald"},
                    "sameAs": f"https://github.com/{owner}/{repo}",
                    "offers": {"@type": "Offer", "price": "0", "priceCurrency": "USD"}})
(out / "index.html").write_text(f"""<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>{title}</title><meta name="description" content="{about}"><link rel="canonical" href="{base}/">
<meta property="og:title" content="{title}"><meta property="og:description" content="{about}"><meta property="og:image" content="{base}/stage.jpg"><meta property="og:url" content="{base}/"><meta property="og:type" content="website"><meta name="twitter:card" content="summary_large_image">
<script type="application/ld+json">{facts}</script>
<style>body{{background:#0c0e16;color:#e8ecf8;font:18px/1.6 system-ui,sans-serif;max-width:60rem;margin:8vh auto;padding:0 1.5rem;text-align:center}}
.logo{{max-width:26rem;width:100%}}h1{{font-size:1.7rem;margin:1.5rem 0 .5rem}}h2{{font-size:1.2rem;margin-top:3rem}}p,ul{{max-width:40rem;margin:1rem auto}}ul{{text-align:left}}a{{color:#1fd6ff}}
.add{{display:inline-block;background:#7a35f2;color:#fff;padding:.8rem 2rem;border-radius:.6rem;font-weight:700;text-decoration:none;margin:1rem}}
.shot{{width:100%;height:auto;border-radius:.6rem;margin:.6rem 0}}small{{color:#9aa3bd}}
code{{background:#1a1e2c;padding:.3rem .6rem;border-radius:.3rem;font-size:.8em;word-break:break-all}}</style></head><body>
<img class="logo" src="logo.svg" alt="LumaRig"><h1>Free stage lighting for VRChat worlds</h1><p>{about}</p>
<a class="add" href="{add}">Add to VCC</a>
<p>Nothing happens? In the Creator Companion, open Settings, then Packages, and add this address:<br><code>{base}/index.json</code></p>
<h2>What is LumaRig?</h2>
<p>LumaRig is a tool for people who build VRChat worlds. You add it to your Unity project through the Creator Companion and hang stage lights in your own club, concert hall or theater. It is not a world itself. Worlds such as <a href="https://vrchat.com/home/world/wrld_16e3e928-f311-4530-872b-b3e9a7979230">LumaRig - Arena Demo Stage</a> are demos, where you can try the lights and the desk before you install anything.</p>
<h2>What is in it</h2>
<ul><li>65 stage lights: moving heads, spots, blinders, strobes, pixel bars, scanners, lasers and mirror balls</li>
<li>Beams that stop at walls and light up avatars</li><li>Truss builder for stages, towers, rings and roofs</li>
<li>Lighting desk with a touch screen, synced for everyone, with keys sized for VR hands</li><li>Lights that follow AudioLink, the video screen, or the performer on stage</li>
<li>Finished venues to start from: festival, club, warehouse, arena and theater</li></ul>
{show}
<p><small>Preview renders made with the package's own models and shaders.</small></p>
<p><a href="https://github.com/{owner}/{repo}">Manual, license and source on GitHub</a> · <a href="https://github.com/{owner}/{repo}/wiki">Wiki</a></p></body></html>""", encoding="utf-8")
(out / "sitemap.xml").write_text(f'<?xml version="1.0" encoding="UTF-8"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"><url><loc>{base}/</loc></url></urlset>')
print("versions:", ", ".join(v for p in versions.values() for v in p["versions"]))
