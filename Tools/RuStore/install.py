"""Run with Unity closed. Installs only the selected native SDKs, without changing defines."""
import argparse
import json
from pathlib import Path
import tarfile

here = Path(__file__).resolve().parent
root = here.parents[1]
parser = argparse.ArgumentParser()
parser.add_argument("--pay", action="store_true")
parser.add_argument("--ads", action="store_true")
args = parser.parse_args()
if not (args.ads or args.pay):
    parser.error("select --pay and/or --ads")

files = {}
def stage(name, data):
    dest = (root / name).resolve()
    if not any(parent in dest.parents for parent in [root / "Assets", root / "Packages"]):
        raise ValueError(name)
    if dest.exists() and dest.read_bytes() != data:
        raise FileExistsError(dest)
    files[dest] = data

asm = root / "Assets/Game/TrashEmpire.Game.asmdef"
game = json.loads(asm.read_text(encoding="utf-8-sig"))
refs = game["references"]
with tarfile.open(here / "ru.rustore.core-10.6.0.tgz") as core:
    for entry in core:
        if not entry.isfile():
            continue
        prefix = "package/Samples~/External Dependency Manager/"
        if entry.name.startswith(prefix):
            stage("Assets/ExternalDependencyManager/" + entry.name[len(prefix):], core.extractfile(entry).read())

if args.pay:
    for package in ("ru.rustore.core-10.6.0.tgz", "ru.rustore.pay-11.3.0.tgz"):
        stage("Packages/" + package, (here / package).read_bytes())
    manifest = root / "Packages/manifest.json"
    config = json.loads(manifest.read_text(encoding="utf-8-sig"))
    config["dependencies"].update({
        "ru.rustore.core": "file:ru.rustore.core-10.6.0.tgz",
        "ru.rustore.pay": "file:ru.rustore.pay-11.3.0.tgz"
    })
    refs.extend(["RuStoreCore", "RuStorePay"])

def stage_ads(package):
    with tarfile.open(here / package) as ads:
        members = {m.name.removeprefix("./"): ads.extractfile(m).read() for m in ads if m.isfile()}
    for key, value in members.items():
        if not key.endswith("/pathname"):
            continue
        name = value.decode().strip()
        if name == "Assets":
            continue
        guid = key.split("/")[0]
        for part, suffix in [("asset", ""), ("asset.meta", ".meta")]:
            data = members.get(guid + "/" + part)
            if data is not None:
                stage(name + suffix, data)

if args.ads:
    stage_ads("yandex-mobileads-lite-8.8.0.unitypackage")
    stage_ads("mobileads-mytarget-mediation-8.8.0.unitypackage")
    if not any(path.name == "MobileadsMytargetMediationDependencies.xml" for path in files):
        raise ValueError("Missing VK mediation dependencies")
    if not any(path.name == "YandexMobileAds.asmdef" for path in files):
        raise ValueError("Missing YandexMobileAds assembly")
    refs.append("YandexMobileAds")

for target, data in files.items():
    target.parent.mkdir(parents=True, exist_ok=True)
    if not target.exists():
        target.write_bytes(data)
if args.pay:
    manifest.write_text(json.dumps(config, indent=2) + "\n", encoding="utf-8")
game["references"] = list(dict.fromkeys(refs))
asm.write_text(json.dumps(game, indent=2) + "\n", encoding="utf-8")
print("SDK files installed. Configure Unity settings, resolve dependencies and select providers.")
