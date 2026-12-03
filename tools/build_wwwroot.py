#!/usr/bin/env python3
"""Zip src/wwwroot into src/shell-dotnet/wwwroot.zip for embedding into the exe."""
import pathlib
import zipfile

ROOT = pathlib.Path(__file__).resolve().parents[1]
WWW = ROOT / "src" / "wwwroot"
OUT = ROOT / "src" / "shell-dotnet" / "wwwroot.zip"


def main():
    if OUT.exists():
        OUT.unlink()
    with zipfile.ZipFile(OUT, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as zf:
        for path in sorted(WWW.rglob("*")):
            if path.is_file():
                zf.write(path, path.relative_to(WWW).as_posix())
    total = sum(p.stat().st_size for p in WWW.rglob("*") if p.is_file())
    print(f"wrote {OUT} ({OUT.stat().st_size/1024/1024:.2f} MB from {total/1024/1024:.2f} MB)")


if __name__ == "__main__":
    main()
