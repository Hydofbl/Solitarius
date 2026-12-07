"""itch.io cover (630x500) from an in-game screenshot: title as on the title screen.
Usage: python cover.py <screenshot> <out.png> [focus 0..1 = horizontal crop position]"""
import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
src, out = sys.argv[1], sys.argv[2]
focus = float(sys.argv[3]) if len(sys.argv) > 3 else 0.5
FONT = r"D:/Unity Projects/Others/Solitarius/Solitarius/Assets/TextMesh Pro/Fonts/LiberationSans.ttf"
W, H, K = 630, 500, 3
im = Image.open(src).convert("RGB")
w, h = im.size; cw = int(h * W / H)
x0 = int((w - cw) * focus)
im = im.crop((x0, 0, x0 + cw, h)).resize((W * K, H * K), Image.LANCZOS)
# darken towards the bottom so the title reads on any frame
shade = Image.new("L", (1, H * K))
for y in range(H * K):
    t = max(0.0, (y / (H * K) - 0.45) / 0.55); shade.putpixel((0, y), int(255 * min(1, t ** 1.4) * 0.85))
im = Image.composite(Image.new("RGB", im.size, (6, 9, 14)), im, shade.resize(im.size))
d = ImageDraw.Draw(im)
font = ImageFont.truetype(FONT, 58 * K)
title, spacing = "SOLITARIUS", 9 * K
x, y = 34 * K, H * K - 96 * K
def text_width():
    return sum(d.textlength(c, font=font) for c in title) + spacing * (len(title) - 1)
tw = text_width()
if x + tw > (W - 30) * K:  # keep it inside the frame
    font = ImageFont.truetype(FONT, int(58 * K * ((W - 64) * K) / tw)); tw = text_width()
# soft shadow, then the letters (stroke gives the title screen's bold weight)
shadow = Image.new("L", im.size, 0); sd = ImageDraw.Draw(shadow); cx = x
for c in title:
    sd.text((cx, y + 3 * K), c, font=font, fill=200, stroke_width=2 * K, stroke_fill=200); cx += d.textlength(c, font=font) + spacing
im = Image.composite(Image.new("RGB", im.size, (0, 0, 0)), im, shadow.filter(ImageFilter.GaussianBlur(6 * K)))
d = ImageDraw.Draw(im); cx = x
for c in title:
    d.text((cx, y), c, font=font, fill=(240, 242, 245), stroke_width=int(1.5 * K), stroke_fill=(240, 242, 245)); cx += d.textlength(c, font=font) + spacing
# accent rule above the title, in the menu's light blue
d.rectangle([x, y - 20 * K, x + 64 * K, y - 17 * K], fill=(191, 230, 255))
im.resize((W, H), Image.LANCZOS).save(out)
