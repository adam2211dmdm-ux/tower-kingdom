#!/usr/bin/env python3
"""Small-button proof: the same approved art with two border settings, so the small-size
question is settled by pixels instead of by a rule of thumb."""
import numpy as np
from PIL import Image, ImageDraw, ImageFont

W, H = 1600, 700
FONTS = "/workspace/tk/Assets/Resources/Fonts/"
BTN = "/tmp/bt1/buttons-v1/buttons/"
BG, DIM, TEXT = (15, 18, 23), (176, 168, 152), (235, 209, 140)

canvas = Image.new("RGB", (W, H), BG)
d = ImageDraw.Draw(canvas)
bold = ImageFont.truetype(FONTS + "TK-Bold.ttf", 26)
small = ImageFont.truetype(FONTS + "TK-Regular.ttf", 22)
tiny = ImageFont.truetype(FONTS + "TK-Regular.ttf", 19)


def nine_slice(path, w, h, lr, tb):
    """Same 512x192 art, borders given in SOURCE pixels, sliced to w x h."""
    src = Image.open(path).convert("RGBA")
    sx, sy = w / src.width, h / src.height
    l, r, t, b = max(1, int(lr * sx)), max(1, int(lr * sx)), max(1, int(tb * sy)), max(1, int(tb * sy))
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.paste(src.crop((0, 0, lr, tb)).resize((l, t), Image.LANCZOS), (0, 0))
    out.paste(src.crop((src.width - lr, 0, src.width, tb)).resize((r, t), Image.LANCZOS), (w - r, 0))
    out.paste(src.crop((0, src.height - tb, lr, src.height)).resize((l, b), Image.LANCZOS), (0, h - b))
    out.paste(src.crop((src.width - lr, src.height - tb, src.width, src.height)).resize((r, b), Image.LANCZOS),
              (w - r, h - b))
    out.paste(src.crop((lr, 0, src.width - lr, tb)).resize((w - l - r, t), Image.LANCZOS), (l, 0))
    out.paste(src.crop((lr, src.height - tb, src.width - lr, src.height)).resize((w - l - r, b), Image.LANCZOS),
              (l, h - b))
    out.paste(src.crop((0, tb, lr, src.height - tb)).resize((l, h - t - b), Image.LANCZOS), (0, t))
    out.paste(src.crop((src.width - lr, tb, src.width, src.height - tb)).resize((r, h - t - b), Image.LANCZOS),
              (w - r, t))
    out.paste(src.crop((lr, tb, src.width - lr, src.height - tb)).resize((w - l - r, h - t - b), Image.LANCZOS),
              (l, t))
    return out


def label(im, text, font, colour=TEXT):
    dd = ImageDraw.Draw(im)
    tw = dd.textlength(text, font=font)
    asc, desc = font.getmetrics()
    dd.text(((im.width - tw) / 2, (im.height - (asc + desc)) / 2 - 1), text, font=font, fill=colour)


title = "SAME WOODEN ART, TWO BORDER SETTINGS - small buttons 160 x 56"
d.text((W / 2 - d.textlength(title, font=small) / 2, 30), title, font=small, fill=TEXT)

rows = [
    ("borders 72 / 54  (the large setting)", 72, 54),
    ("borders 36 / 24  (the small setting)", 36, 24),
]
sizes = [(160, 56), (240, 72), (440, 96)]

y = 110
for caption, lr, tb in rows:
    d.text((90, y - 34), caption, font=small, fill=DIM)
    x = 90
    for (bw, bh) in sizes:
        im = nine_slice(BTN + "button_normal.png", bw, bh, lr, tb)
        canvas.paste(im, (x, y), im)
        f = bold if bw >= 240 else ImageFont.truetype(FONTS + "TK-Bold.ttf", 20)
        label(im, "Build", f)
        canvas.paste(im, (x, y), im)
        d.text((x, y + bh + 6), f"{bw} x {bh}", font=tiny, fill=DIM)
        x += bw + 60
    y += 150

note1 = "72/54 at 160 x 56 leaves 16 px of height for the label - the frame eats the text."
note2 = "36/24 at the same size leaves 32 px, and the corner bolts still read at 160 wide."
d.text((90, 420), note1, font=tiny, fill=DIM)
d.text((90, 448), note2, font=tiny, fill=DIM)

d.text((90, 500), "PROPOSED RULE", font=small, fill=TEXT)
d.text((90, 534), "large borders 72/54 for any button 200 x 80 or bigger (cards, primary actions, build menu)",
       font=tiny, fill=DIM)
d.text((90, 560), "small borders 36/24 below that (HUD keys, tabs, +/- steppers, dialog buttons)", font=tiny, fill=DIM)
d.text((90, 586), "one PNG, one sprite, two border settings - no second asset and no second look", font=tiny, fill=DIM)

out = "/downloads/button-small-borders-1600x700.png"
canvas.save(out)
print("wrote", out, canvas.size)
