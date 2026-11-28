"""Generates LayoutFix icons: a key cap showing "A" and "א" with a swap arrow."""
import sys
from PIL import Image, ImageDraw, ImageFont

SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]
S = 1024
FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"


def icon(bg, fg, small=False):
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([40, 40, S - 40, S - 40], radius=200, fill=bg)
    d.rounded_rectangle([110, 90, S - 110, S - 170], radius=150, fill=tuple(min(255, c + 22) for c in bg[:3]) + (255,))
    f = ImageFont.truetype(FONT, 470 if small else 400)
    if small:
        d.text((S / 2, S / 2 - 40), "א", font=f, fill=fg, anchor="mm")
    else:
        d.text((320, 400), "A", font=f, fill=fg, anchor="mm")
        d.text((700, 560), "א", font=f, fill=fg, anchor="mm")
    return img


def save(img, path):
    img.save(path, format="ICO", sizes=[(s, s) for s in SIZES])


out = sys.argv[1]
app = icon((37, 99, 235, 255), (255, 255, 255, 255))
save(app, f"{out}/layoutfix.ico")
app.resize((256, 256), Image.LANCZOS).save(f"{out}/layoutfix-256.png")
save(icon((37, 99, 235, 255), (255, 255, 255, 255), small=True), f"{out}/tray.ico")
save(icon((120, 128, 140, 255), (235, 235, 235, 255), small=True), f"{out}/tray-paused.ico")
