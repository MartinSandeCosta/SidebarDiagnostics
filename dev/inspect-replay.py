"""Inspect a disposable cross-publish from the checkout root. Requires Python 3.9+."""

import hashlib
import json
from pathlib import Path
import struct
import sys
import xml.etree.ElementTree as ET


def require(condition, reason):
    if not condition:
        raise SystemExit(reason)


def verify_x64(path):
    with path.open("rb") as binary:
        require(binary.read(2) == b"MZ", f"Missing DOS header in {path.name}")
        binary.seek(60)
        binary.seek(struct.unpack("<I", binary.read(4))[0])
        require(binary.read(6) == b"PE\0\0\x64\x86", f"Expected x64 PE in {path.name}")


def inspect(folder, reports):
    for name in ("SidebarDiagnostics4.exe", "coreclr.dll", "wpfgfx_cor3.dll"):
        verify_x64(folder / name)
    manifest = json.loads((folder / "SidebarDiagnostics4.deps.json").read_bytes())
    require(manifest["runtimeTarget"]["name"].endswith("/win-x64"), "Wrong runtime target")
    require((folder / "session.json").read_bytes() == Path("docs/fixtures/session.json").read_bytes(),
            "Replay sample differs from source")
    paths = sorted(p.relative_to(folder).as_posix() for p in folder.rglob("*") if p.is_file())
    for name in paths + list(manifest["libraries"]):
        require(not name.lower().endswith((".sys", ".resx", ".tests.dll")) and
                not any(term in name.lower() for term in
                        ("librehardwaremonitor", "winring0", "pawnio", "squirrel", "updater",
                         "sensors.json", "cases.json")), f"Unexpected dependency or test artifact {name}")

    inventory = ["Unsigned replay only. Review notices before any public build.",
                 "Application source license in repository LICENSE.md (GPLv3)",
                 "Libraries declared in the publish manifest"]
    require("GNU GENERAL PUBLIC LICENSE" in Path("LICENSE.md").read_text(), "Missing application license")
    inventory.extend(sorted(manifest["libraries"]))
    bundled = [p for p in paths if "license" in p.lower() or "notice" in p.lower()]
    inventory.append("License and notice files included by publish")
    inventory.extend(bundled or ["None found. Release review required."])

    # Use exact restore versions. Old versions may coexist in the same NuGet cache.
    assets = json.loads(Path("src/Sidebar.Desktop/obj/project.assets.json").read_bytes())
    framework, = assets["project"]["frameworks"].values()
    packs = {item["name"]: item["version"].strip("[]").split(",")[0]
             for item in framework["downloadDependencies"]}
    inventory.append("Local NuGet pack evidence for the runtime, WPF and Windows SDK")
    for package in ("Microsoft.NETCore.App.Runtime.win-x64", "Microsoft.WindowsDesktop.App.Runtime.win-x64",
                    "Microsoft.Windows.SDK.NET.Ref"):
        version = packs[package]
        require(f"runtimepack.{package}/{version}" in manifest["libraries"], f"Runtime version drift for {package}")
        root = Path("dev/.local/home/packages") / package.lower() / version
        metadata = ET.parse(root / (package.lower() + ".nuspec"))
        license_info = metadata.findtext(".//{*}license") or metadata.findtext(".//{*}licenseUrl")
        require(license_info, f"No license metadata for {package}")
        inventory.append(f"{package} {version}  {license_info}")
        inventory.extend(f"  {p.name}" for p in sorted(root.iterdir())
                         if "license" in p.name.lower() or "notice" in p.name.lower())
    (reports / "license-inventory.txt").write_text("\n".join(inventory) + "\n")
    (reports / "file-list.txt").write_text("\n".join(paths) + "\n")
    with (reports / "checksums.sha256").open("w") as checksums:
        for path in paths:
            digest = hashlib.sha256((folder / path).read_bytes()).hexdigest()
            checksums.write(f"{digest}  {path}\n")
    print(f"Checked {len(paths)} files, x64 runtime, WPF and byte-identical sample.")
    print("Bundled license or notice files", len(bundled))


if __name__ == "__main__":
    inspect(Path(sys.argv[1]), Path(sys.argv[2]))
