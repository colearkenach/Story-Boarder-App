"""
Draws the app icon at every size the Windows (MSIX) package and the Microsoft Store listing need:

    python store/graphics/source/make_windows_images.py

- StoryBoarder.Desktop/Package/Images/: tiles, Start menu and taskbar icons, and the store logo, which go inside
  the package. build-store.ps1 indexes them with makepri, so Windows picks the right size and scale.
- store/graphics/windows/: box art and app tile icons for the Microsoft Store listing (uploaded in Partner Center).
  The poster and hero art there come from render.ps1 instead.

The icon is drawn from shapes rather than scaled from a picture, so every size is sharp. Its layout copies
store/graphics/icon-512.png (the Google Play icon); the rounded purple square copies StoryBoarder.ico. Sizes
the .ico has itself (16 to 256) are taken from it, so the taskbar shows the same picture as the .exe's icon.
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
PACKAGE_IMAGES = ROOT / 'StoryBoarder.Desktop' / 'Package' / 'Images'
APP_ICON = ROOT / 'StoryBoarder.Core' / 'Assets' / 'StoryBoarder.ico'
STORE_ART = ROOT / 'store' / 'graphics' / 'windows'

PURPLE = (112, 72, 232, 255)   # #7048E8
WHITE = (255, 255, 255, 255)
YELLOW = (255, 217, 61, 255)   # #FFD93D
FOLD = (224, 168, 0, 255)      # #E0A800

SUPERSAMPLE = 8  # draw this many times bigger, then shrink, for smooth edges


def draw_icon(size, plate):
    """The icon on a transparent size x size canvas. plate is the purple square's share of the canvas (0..1):
    1 fills it edge to edge with square corners, like the Play icon; less leaves a margin and rounds the corners."""
    s = size * SUPERSAMPLE
    img = Image.new('RGBA', (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    side = s * plate
    x0 = (s - side) / 2
    if plate >= 1:
        d.rectangle([0, 0, s, s], fill=PURPLE)
    else:
        d.rounded_rectangle([x0, x0, x0 + side, x0 + side], radius=side * 0.17, fill=PURPLE)

    def box(left, top, right, bottom):  # the Play icon's 512-pixel coordinates, placed on the plate
        k = side / 512
        return [x0 + left * k, x0 + top * k, x0 + right * k, x0 + bottom * k]

    r = side * 16 / 512
    d.rounded_rectangle(box(86, 120, 238, 238), radius=r, fill=WHITE)
    d.rounded_rectangle(box(275, 120, 427, 238), radius=r, fill=WHITE)
    d.rounded_rectangle(box(86, 275, 238, 393), radius=r, fill=WHITE)
    # The sticky note, with its bottom-right corner folded up.
    k = side / 512
    pt = lambda x, y: (x0 + x * k, x0 + y * k)
    d.polygon([pt(275, 275), pt(427, 275), pt(427, 343), pt(377, 393), pt(275, 393)], fill=YELLOW)
    d.polygon([pt(377, 343), pt(427, 343), pt(377, 393)], fill=FOLD)
    return img.resize((size, size), Image.LANCZOS)


def app_icon(size):
    """The .ico's own picture at this size if it has one, else the drawn icon."""
    with Image.open(APP_ICON) as ico:
        if (size, size) in ico.info.get('sizes', set()):
            return ico.ico.getimage((size, size)).convert('RGBA')
    return draw_icon(size, 0.93)


def on_canvas(width, height, icon_size, plate):
    """The icon centred on a transparent width x height canvas (for tiles, which Windows pads themselves)."""
    canvas = Image.new('RGBA', (width, height), (0, 0, 0, 0))
    icon = draw_icon(icon_size, plate)
    canvas.paste(icon, ((width - icon_size) // 2, (height - icon_size) // 2), icon)
    return canvas


def save(img, folder, name):
    folder.mkdir(parents=True, exist_ok=True)
    img.save(folder / name, optimize=True)


def main():
    if PACKAGE_IMAGES.exists():
        for old in PACKAGE_IMAGES.glob('*.png'):
            old.unlink()

    # Square44x44Logo: the Start menu's app list, the taskbar, Alt+Tab, File Explorer and file icons. The
    # "unplated" sizes are shown as they are (no colored plate behind them); the light ones for the light theme.
    for size in (16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256):
        icon = app_icon(size)
        for form in ('altform-unplated', 'altform-lightunplated'):
            save(icon, PACKAGE_IMAGES, f'Square44x44Logo.targetsize-{size}_{form}.png')
        save(icon, PACKAGE_IMAGES, f'Square44x44Logo.targetsize-{size}.png')
    for scale in (100, 125, 150, 200, 400):
        n = round(44 * scale / 100)
        save(draw_icon(n, 0.93), PACKAGE_IMAGES, f'Square44x44Logo.scale-{scale}.png')

    # Start menu tiles (Windows 10) and the pinned icon (Windows 11): the icon in the middle two-thirds.
    tiles = {'Square150x150Logo': (150, 150), 'Square71x71Logo': (71, 71), 'Wide310x150Logo': (310, 150),
             'Square310x310Logo': (310, 310)}
    for name, (w, h) in tiles.items():
        for scale in (100, 125, 150, 200, 400):
            cw, ch = round(w * scale / 100), round(h * scale / 100)
            icon_size = round(min(w, h) * (0.5 if name == 'Wide310x150Logo' else 0.66) * scale / 100)
            save(on_canvas(cw, ch, icon_size, 0.93), PACKAGE_IMAGES, f'{name}.scale-{scale}.png')

    # The package logo (Settings > Apps, the installer), 50x50 at 100%.
    for scale in (100, 125, 150, 200, 400):
        n = round(50 * scale / 100)
        save(draw_icon(n, 0.93), PACKAGE_IMAGES, f'StoreLogo.scale-{scale}.png')

    # Microsoft Store listing art: 1:1 box art, edge to edge like the Play icon (the Store rounds the corners).
    STORE_ART.mkdir(parents=True, exist_ok=True)
    save(draw_icon(1080, 1).convert('RGB'), STORE_ART, 'box-art-1080.png')
    save(draw_icon(2160, 1).convert('RGB'), STORE_ART, 'box-art-2160.png')
    # Microsoft Store listing: the app tile icons (Store logos > 1:1 app tile icon, 300x300, and the 150x150 and
    # 71x71 tiles). Shown on the Store's pages in place of the package's icon, so the same rounded icon.
    for size in (300, 150, 71):
        save(draw_icon(size, 0.93), STORE_ART, f'app-tile-icon-{size}.png')
    print(f'Saved {len(list(PACKAGE_IMAGES.glob("*.png")))} package images to {PACKAGE_IMAGES}')
    print(f'Saved the box art to {STORE_ART}')


if __name__ == '__main__':
    main()
