#!/usr/bin/env python3
"""Package the published native exe + wwwroot into dist/DSN-Wallpaper-Windows.zip."""
import pathlib
import shutil
import zipfile

ROOT = pathlib.Path(__file__).resolve().parents[1]
PUBLISH = ROOT / "src" / "shell-dotnet" / "bin" / "Release" / "net8.0-windows" / "win-x64" / "publish"
SHELL = ROOT / "src" / "shell-dotnet"
DIST = ROOT / "dist"
STAGE = DIST / "DSN-Wallpaper-Windows"
ZIP = DIST / "DSN-Wallpaper-Windows.zip"


def main():
    if not (PUBLISH / "DSNWallpaper.exe").exists():
        raise SystemExit(f"publish output not found: {PUBLISH}")

    if STAGE.exists():
        shutil.rmtree(STAGE)
    STAGE.mkdir(parents=True)

    shutil.copy2(PUBLISH / "DSNWallpaper.exe", STAGE / "DSNWallpaper.exe")
    shutil.copy2(ROOT / "LICENSE", STAGE / "LICENSE")
    shutil.copy2(SHELL / "PACKAGE-README.txt", STAGE / "README.txt")
    shutil.copy2(ROOT / "src" / "lively" / "ATTRIBUTION.txt", STAGE / "ATTRIBUTION.txt")

    if ZIP.exists():
        ZIP.unlink()
    with zipfile.ZipFile(ZIP, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as zf:
        for path in sorted(STAGE.rglob("*")):
            if path.is_file():
                zf.write(path, path.relative_to(STAGE).as_posix())

    total = sum(p.stat().st_size for p in STAGE.rglob("*") if p.is_file())
    print(f"staged {STAGE}")
    print(f"  files: {sum(1 for p in STAGE.rglob('*') if p.is_file())}, "
          f"uncompressed: {total/1024/1024:.1f} MB")
    print(f"  zip: {ZIP} ({ZIP.stat().st_size/1024/1024:.1f} MB)")


if __name__ == "__main__":
    main()
