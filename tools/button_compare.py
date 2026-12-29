#!/usr/bin/env python3
"""Button comparison: the flat kit button the game draws today, beside the approved wooden
9-slice, at the same size, so the two can be judged side by side and nothing else."""
import numpy as np
from PIL import Image, ImageDraw, ImageFont

W, H = 1600, 640
FONTS = "/workspace/tk/Assets/Resources/Fonts/"
BTN = "/tmp/bt1/buttons-v1/buttons/"

BG = (15, 18, 23)          # the battle HUD's charcoal
CARD = (23, 26, 33)        # FlatCardFill #171A21
RIM = (184, 148, 71)       # FlatGoldRim 0.72,0.58,0.28
TEXT = (235, 209, 140)     # FlatPaleGold
DIM = (176, 168, 152)

canvas = Image.new("RGB", (W, H), BG)
d = ImageDraw.Draw(canvas)
bold = ImageFont.truetype(FONTS + "TK-Bold.ttf", 34)
small = ImageFont.truetype(FONTS + "TK-Regular.ttf", 24)
tiny = ImageFont.truetype(FONTS + "TK-Regular.ttf", 20)

BW, BH = 440, 96          # the card button size the game uses


def flat_button(w, h, radius=14):
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    dd = ImageDraw.Draw(im)
    dd.rounded_rectangle([0, 0, w - 1, h - 1], radius=radius, fill=CARD + (250,),
                         outline=RIM + (255,), width=2)
    return im


def nine_slice(path, w, h, lr=72, tb=54):
    src = Image.open(path).convert("RGBA")
    sx, sy = w / src.width, h / src.height
    l, r, t, b = int(lr * sx), int(lr * sx), int(tb * sy), int(tb * sy)
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    # corners
    out.paste(src.crop((0, 0, lr, tb)).resize((l, t), Image.LANCZOS), (0, 0))
    out.paste(src.crop((src.width - lr, 0, src.width, tb)).resize((r, t), Image.LANCZOS), (w - r, 0))
    out.paste(src.crop((0, src.height - tb, lr, src.height)).resize((l, b), Image.LANCZOS), (0, h - b))
    out.paste(src.crop((src.width - lr, src.height - tb, src.width, src.height)).resize((r, b), Image.LANCZOS),
              (w - r, h - b))
    # edges
    out.paste(src.crop((lr, 0, src.width - lr, tb)).resize((w - l - r, t), Image.LANCZOS), (l, 0))
    out.paste(src.crop((lr, src.height - tb, src.width - lr, src.height)).resize((w - l - r, b), Image.LANCZOS), (l, h - b))
    out.paste(src.crop((0, tb, lr, src.height - tb)).resize((l, h - t - b), Image.LANCZOS), (0, t))
    out.paste(src.crop((src.width - lr, tb, src.width, src.height - tb)).resize((r, h - t - b), Image.LANCZOS),
              (w - r, t))
    # centre
    out.paste(src.crop((lr, tb, src.width - lr, src.height - tb)).resize((w - l - r, h - t - b), Image.LANCZOS),
              (l, t))
    return out


def label(im, text, colour=TEXT):
    dd = ImageDraw.Draw(im)
    tw = dd.textlength(text, font=bold)
    asc, desc = bold.getmetrics()
    dd.text(((im.width - tw) / 2, (im.height - (asc + desc)) / 2 - 2), text, font=bold, fill=colour)


def caption(x, y, text, font=small, colour=DIM):
    d.text((x, y), text, font=font, fill=colour)


# ---- titles ----
title = "TODAY'S FLAT KIT BUTTON      x      WOODEN 9-SLICE      same size 440 x 96"
d.text((W / 2 - d.textlength(title, font=small) / 2, 34), title, font=small, fill=TEXT)

# ---- left: what the game draws today ----
lx, ly = 120, 150
cur = flat_button(BW, BH)
label(cur, "Build")
canvas.paste(cur, (lx, ly), cur)
caption(lx, ly + BH + 16, "drawn in code: fill #171A21, rim #B89447 at 1.5 px, radius 14")

# ---- right: the wooden 9-slice ----
rx, ry = 1040, 150
wood = nine_slice(BTN + "button_normal.png", BW, BH)
label(wood, "Build")
canvas.paste(wood, (rx, ry), wood)
cap2 = "approved art: 512x192, borders 72/54, sliced to 440x96"
d.text((W - 60 - d.textlength(cap2, font=small), ry + BH + 16), cap2, font=small, fill=DIM)

# ---- the three wooden states, small, for reference ----
states = ["button_normal.png", "button_hover.png", "button_pressed.png"]
names = ["normal", "hover", "pressed"]
sw, sh = 260, 58
for i, (f, n) in enumerate(zip(states, names)):
    x = 120 + i * (sw + 40)
    y = 430
    im = nine_slice(BTN + f, sw, sh)
    canvas.paste(im, (x, y), im)
    caption(x, y + sh + 8, n, font=tiny)

note = "all three wooden states share the same borders, so the skin swaps without any extra drawing"
d.text((120, 560), note, font=tiny, fill=DIM)

out = "/downloads/button-compare-1600x640.png"
canvas.save(out)
print("wrote", out, canvas.size)
