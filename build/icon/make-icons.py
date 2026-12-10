"""Regenerates every app icon file from build/icon/tandem.svg.

Writes:
  src/Tandem.App/Assets/Tandem.ico   Windows exe icon and window icon (16, 24, 32, 48, 64, 128, 256)
  build/icon/icon_1024.png           master raster
  build/Tandem.icns                  macOS bundle icon (16 … 1024, with @2x)
  src/Tandem.App/Assets/Console.ico  SSH console window icon, from build/icon/console.svg (16, 32, 48, 256)

Each size is rendered from the vector source, not scaled down from a big bitmap, so small sizes stay sharp.
Needs: python3 -m pip install resvg-py Pillow
Usage: python3 build/icon/make-icons.py
"""

import io
from pathlib import Path

import resvg_py
from PIL import Image

ICON_DIR = Path(__file__).resolve().parent
REPO = ICON_DIR.parent.parent
SOURCE = ICON_DIR / "tandem.svg"
ICO = REPO / "src" / "Tandem.App" / "Assets" / "Tandem.ico"
PNG = ICON_DIR / "icon_1024.png"
ICNS = REPO / "build" / "Tandem.icns"

CONSOLE_SOURCE = ICON_DIR / "console.svg"
CONSOLE_ICO = REPO / "src" / "Tandem.App" / "Assets" / "Console.ico"

ICO_SIZES = [16, 24, 32, 48, 64, 128, 256]
ICNS_SIZES = [16, 32, 64, 128, 256, 512, 1024]
CONSOLE_ICO_SIZES = [16, 32, 48, 256]


def render(size: int, source: Path = SOURCE) -> Image.Image:
    data = resvg_py.svg_to_bytes(svg_path=str(source), width=size, height=size)
    return Image.open(io.BytesIO(bytes(data))).convert("RGBA")


def make_console_ico() -> None:
    """Значок окна SSH-консоли (Windows): отдельная кнопка на панели задач."""
    renders = [render(s, CONSOLE_SOURCE) for s in CONSOLE_ICO_SIZES]
    renders[-1].save(CONSOLE_ICO, format="ICO", sizes=[(s, s) for s in CONSOLE_ICO_SIZES],
                     append_images=renders[:-1])
    print(f"Wrote {CONSOLE_ICO.relative_to(REPO)}")


def main() -> None:
    renders = {size: render(size) for size in sorted(set(ICO_SIZES + ICNS_SIZES))}

    renders[1024].save(PNG)

    ICO.parent.mkdir(parents=True, exist_ok=True)
    largest = renders[ICO_SIZES[-1]]
    largest.save(ICO, format="ICO", sizes=[(s, s) for s in ICO_SIZES],
                 append_images=[renders[s] for s in ICO_SIZES[:-1]])

    renders[1024].save(ICNS, format="ICNS", append_images=[renders[s] for s in ICNS_SIZES[:-1]])

    for path in (ICO, PNG, ICNS):
        print(f"Wrote {path.relative_to(REPO)}")

    make_console_ico()


if __name__ == "__main__":
    main()
