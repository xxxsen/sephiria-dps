"""Package only the mod DLL and its two release resources; never copy game DLLs."""
import argparse
import json
import re
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DLL_NAME = "bin/Sendev.SephiriaDps.dll"


def manifest(data, tag):
    meta = json.loads(data.decode("utf-8-sig"))
    mod = meta["mod"]
    if not re.fullmatch(r"v[0-9]+\.[0-9]+\.[0-9]+", tag) or tag != "v" + mod["version"]:
        raise ValueError("Release tag does not match metadata.json")
    if meta["info"]["preview"] != "thumbnail.png":
        raise ValueError("Unexpected preview path")
    if len(mod["modules"]) != 1 or mod["modules"][0]["path"] != DLL_NAME:
        raise ValueError("Unexpected DLL entry path")
    return data


def check_dll(data):
    off = int.from_bytes(data[60:64], "little")
    if len(data) < 512 or data[:2] != b"MZ" or data[off:off + 4] != b"PE\0\0":
        raise ValueError("Not a Windows PE assembly")


def verify(path, expected):
    with zipfile.ZipFile(path) as package:
        if package.namelist() != list(expected) or package.testzip() is not None:
            raise ValueError("Unexpected or corrupt ZIP contents")
        for name, contents in expected.items():
            current = package.read(name)
            if contents is not None and current != contents:
                raise ValueError(f"ZIP does not match bound input: {name}")
            if name.endswith(".dll"):
                check_dll(current)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--tag", required=True)
    parser.add_argument("--zip", type=Path, required=True)
    parser.add_argument("--dll", type=Path)
    parser.add_argument("--verify", action="store_true")
    args = parser.parse_args()
    metadata = manifest((ROOT / "metadata.json").read_bytes(), args.tag)
    entries = {
        "SephiriaDps/metadata.json": metadata,
        "SephiriaDps/thumbnail.png": (ROOT / "assets" / "thumbnail.png").read_bytes(),
        "SephiriaDps/" + DLL_NAME: args.dll.read_bytes() if args.dll else None,
    }
    if not args.verify:
        payload = entries["SephiriaDps/" + DLL_NAME]
        if payload is None:
            parser.error("--dll is required when creating the ZIP")
        check_dll(payload)
        with zipfile.ZipFile(args.zip, "x") as package:
            for name, data in entries.items():
                item = zipfile.ZipInfo(name, date_time=(2000, 1, 1, 0, 0, 0))
                item.create_system = 3
                item.external_attr = 0o100644 << 16
                package.writestr(item, data, compress_type=zipfile.ZIP_DEFLATED)
    verify(args.zip, entries)
    print(f"Verified {args.zip}")


if __name__ == "__main__":
    main()
