"""itch.io page banner (1280x300) from an in-game screenshot, title lettered as on the cover.
Usage: python banner.py <screenshot> <out.png> [focus 0..1 = vertical crop position]"""
import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
src, out = sys.argv[1], sys.argv[2]
focus = float(sys.argv[3]) if len(sys.argv) > 3 else 0.5
FONT = r"D:/Unity Projects/Others/Solitarius/Solitarius/Assets/TextMesh Pro/Fonts/LiberationSans.ttf"
W, H, K = 1280, 300, 2
BG = (22, 25, 29)  # the page column colour, so the banner's bottom edge melts into it
im = Image.open(src).convert("RGB")
w, h = im.size; ch = int(w * H / W)
y0 = int((h - ch) * focus)
im = im.crop((0, y0, w, y0 + ch)).resize((W * K, H * K), Image.LANCZOS)
# darken the left side for the title and the bottom edge into the page
shade = Image.new("L", (W * K, H * K))
px = shade.load()
for x in range(W * K):
    left = max(0.0, 1 - x / (W * K * 0.55)) ** 1.5 * 0.75
    for y in range(H * K):
        bottom = max(0.0, (y / (H * K) - 0.55) / 0.45) ** 2
        px[x, y] = int(255 * min(1.0, max(left, bottom)))
im = Image.composite(Image.new("RGB", im.size, BG), im, shade)
d = ImageDraw.Draw(im)
font = ImageFont.truetype(FONT, 64 * K)
title, spacing = "SOLITARIUS", 10 * K
x, y = 56 * K, H * K - 132 * K
shadow = Image.new("L", im.size, 0); sd = ImageDraw.Draw(shadow); cx = x
for c in title:
    sd.text((cx, y + 3 * K), c, font=font, fill=200, stroke_width=2 * K, stroke_fill=200); cx += d.textlength(c, font=font) + spacing
im = Image.composite(Image.new("RGB", im.size, (0, 0, 0)), im, shadow.filter(ImageFilter.GaussianBlur(6 * K)))
d = ImageDraw.Draw(im); cx = x
for c in title:
    d.text((cx, y), c, font=font, fill=(240, 242, 245), stroke_width=int(1.5 * K), stroke_fill=(240, 242, 245)); cx += d.textlength(c, font=font) + spacing
im.resize((W, H), Image.LANCZOS).save(out)
