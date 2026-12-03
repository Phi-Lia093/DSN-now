#!/usr/bin/env python3
"""Package the Lively Wallpaper zip.

Structure (zip root):
  LivelyInfo.json
  LivelyProperties.json
  index.html
  css/ js/ assets/
  thumbnail.jpg
"""
import pathlib
import shutil
import zipfile

from PIL import Image

ROOT = pathlib.Path(__file__).resolve().parents[1]
WWW = ROOT / "src" / "wwwroot"
LIVELY = ROOT / "src" / "lively"
DIST = ROOT / "dist"
STAGE = DIST / "DSN-Wallpaper"
ZIP = DIST / "DSN-Wallpaper.zip"
SHOT = ROOT / "docs" / "images" / "wallpaper-dashboard.png"


def main():
    if STAGE.exists():
        shutil.rmtree(STAGE)
    STAGE.mkdir(parents=True)

    shutil.copytree(WWW, STAGE, dirs_exist_ok=True)
    for name in ("LivelyInfo.json", "LivelyProperties.json", "ATTRIBUTION.txt"):
        shutil.copy2(LIVELY / name, STAGE / name)
    shutil.copy2(ROOT / "LICENSE", STAGE / "LICENSE")

    if SHOT.exists():
        im = Image.open(SHOT).convert("RGB")
        im = im.resize((1280, 720), Image.LANCZOS)
        im.save(STAGE / "thumbnail.jpg", quality=88, optimize=True)
    else:
        # minimal placeholder so Lively still installs
        Image.new("RGB", (1280, 720), (5, 7, 10)).save(STAGE / "thumbnail.jpg")

    if ZIP.exists():
        ZIP.unlink()
    with zipfile.ZipFile(ZIP, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as zf:
        for path in sorted(STAGE.rglob("*")):
            if path.is_file():
                zf.write(path, path.relative_to(STAGE).as_posix())

    total = sum(p.stat().st_size for p in STAGE.rglob("*") if p.is_file())
    print(f"staged {STAGE}")
    print(f"  files: {sum(1 for p in STAGE.rglob('*') if p.is_file())}, "
          f"uncompressed: {total/1024/1024:.2f} MB")
    print(f"  zip:  {ZIP} ({ZIP.stat().st_size/1024/1024:.2f} MB)")


if __name__ == "__main__":
    main()
