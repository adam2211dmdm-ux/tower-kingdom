#!/usr/bin/env python3
"""Loading screen mock-up, 1920x1080, built only from the game's own assets.

Every colour, size and spacing below is the kit spec Kesho's instruction names, so the
mock-up and the runtime screen can be read against the same numbers.
"""
import numpy as np
from PIL import Image, ImageDraw, ImageFont

W, H = 1920, 1080
TEX = "/workspace/tk/Assets/Resources/Textures/"
FONTS = "/workspace/tk/Assets/Resources/Fonts/"

# ---- kit palette (GameBootstrap.cs, section 1) ----
NAVY_TOP, NAVY_MID, NAVY_BOT = (0x32, 0x43, 0x69), (0x1E, 0x2A, 0x47), (0x10, 0x16, 0x28)
RIM = (0x92, 0x6C, 0x36)
KEY = (0x08, 0x06, 0x05)
RIM_IN = (0x5A, 0x3F, 0x1C)
GOLD_HI, GOLD_DEEP = (0xF2, 0xD0, 0x89), (0x8F, 0x5F, 0x22)
GOLD, GOLD_D = (0xEE, 0xCA, 0x84), (0xA8, 0x78, 0x30)
TEXT, TEXT_DIM, INK = (0xF0, 0xE8, 0xD6), (0xB0, 0xA8, 0x98), (0x0A, 0x08, 0x05)
NAVY_HI, NAVY_LO = (0x2E, 0x3E, 0x62), (0x0E, 0x14, 0x24)


def cover(path, w, h):
    """Scale to cover and centre-crop: the art keeps its aspect, nothing is stretched."""
    im = Image.open(path).convert("RGB")
    s = max(w / im.width, h / im.height)
    im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    left = (im.width - w) // 2
    top = (im.height - h) // 2
    return im.crop((left, top, left + w, top + h))


def vignette(im, strength=0.35):
    """Edges lose `strength` of their light, the centre keeps all of it."""
    w, h = im.size
    yy, xx = np.mgrid[0:h, 0:w]
    cx, cy = (w - 1) / 2.0, (h - 1) / 2.0
    r = np.sqrt(((xx - cx) / cx) ** 2 + ((yy - cy) / cy) ** 2) / np.sqrt(2.0)
    mask = np.clip((r - 0.35) / 0.65, 0, 1) ** 1.6
    a = np.asarray(im).astype(np.float32)
    a *= (1.0 - strength * mask)[..., None]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def gradient_panel(w, h, top, mid, bot):
    """The kit's three-stop vertical gradient, drawn as its own layer."""
    col = np.zeros((h, w, 3), np.float32)
    t = np.linspace(0.0, 1.0, h)[:, None]
    for i in range(3):
        a, m, b = float(top[i]), float(mid[i]), float(bot[i])
        v = np.where(t < 0.5, a + (m - a) * (t / 0.5), m + (b - m) * ((t - 0.5) / 0.5))
        col[:, :, i] = np.repeat(v, w, axis=1)
    return Image.fromarray(col.astype(np.uint8))


def rounded_mask(w, h, radius):
    m = Image.new("L", (w, h), 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, w - 1, h - 1], radius=radius, fill=255)
    return m


def kit_panel(canvas, box, radius=14, shadow=(0, -6), alpha=255):
    """Kit panel: gradient body, rim at 210/255, a 5A3F1C inner line, soft shadow."""
    x0, y0, x1, y1 = box
    w, h = x1 - x0, y1 - y0
    mask = rounded_mask(w, h, radius).point(lambda v: v * alpha // 255)
    body = gradient_panel(w, h, NAVY_TOP, NAVY_MID, NAVY_BOT).convert("RGBA")
    body.putalpha(mask)
    if shadow:
        sh = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
        sm = rounded_mask(w, h, radius)
        layer = Image.new("RGBA", (w, h), (0, 0, 0, 150 * alpha // 255))
        sh.paste(layer, (x0 + shadow[0], y0 - shadow[1]), sm)
        canvas.alpha_composite(sh)
    canvas.alpha_composite(body, (x0, y0))
    edge = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    de = ImageDraw.Draw(edge)
    a = lambda v: v * alpha // 255
    de.rounded_rectangle([x0, y0, x1 - 1, y1 - 1], radius=radius, outline=RIM + (a(210),), width=2)
    de.rounded_rectangle([x0 + 2, y0 + 2, x1 - 3, y1 - 3], radius=max(1, radius - 2),
                         outline=RIM_IN + (a(255),), width=1)
    de.rounded_rectangle([x0 + 3, y0 + 3, x1 - 4, y1 - 4], radius=max(1, radius - 3),
                         outline=KEY + (a(210),), width=2)
    canvas.alpha_composite(edge)


def tracked_text(draw, xy, text, font, fill, tracking):
    """Letter-spaced caps, the way the logo is set."""
    x, y = xy
    for ch in text:
        draw.text((x, y), ch, font=font, fill=fill)
        x += draw.textlength(ch, font=font) + tracking
    return x


def centred_tracked(canvas, cy, text, font, fill, tracking):
    d = ImageDraw.Draw(canvas)
    width = sum(d.textlength(c, font=font) for c in text) + tracking * (len(text) - 1)
    x = (canvas.width - width) / 2.0
    asc, desc = font.getmetrics()
    tracked_text(d, (x, cy - (asc + desc) / 2.0), text, font, fill, tracking)


canvas = vignette(cover(TEX + "TK_bg_menu_2048x932.png", W, H)).convert("RGBA")
scrim = Image.new("RGBA", (W, H), (0, 0, 0, 0))
sd = ImageDraw.Draw(scrim)
for i, y in enumerate(range(620, H)):
    a = int(200 * ((y - 620) / (H - 620)) ** 1.25)
    sd.line([(0, y), (W, y)], fill=(4, 6, 12, a))
canvas.alpha_composite(scrim)

bold = ImageFont.truetype(FONTS + "TK-Bold.ttf", 64)
regular30 = ImageFont.truetype(FONTS + "TK-Regular.ttf", 30)
regular28 = ImageFont.truetype(FONTS + "TK-Regular.ttf", 28)
bold30 = ImageFont.truetype(FONTS + "TK-Bold.ttf", 30)

# ---- logo: kit panel, top edge 90 px from the top ----
logo_w, logo_h = 700, 132
kit_panel(canvas, ((W - logo_w) // 2, 90, (W + logo_w) // 2, 90 + logo_h), radius=16)
centred_tracked(canvas, 90 + logo_h / 2, "TOWER KINGDOM", bold, GOLD, 10)

# ---- tagline under the logo ----
d = ImageDraw.Draw(canvas)
tag = "Light against dark. Build your castle and destroy the enemy town hall."
tw = d.textlength(tag, font=regular30)
d.text(((W - tw) / 2 + 1, 90 + logo_h + 19), tag, font=regular30, fill=(0, 0, 0, 160))
d.text(((W - tw) / 2, 90 + logo_h + 18), tag, font=regular30, fill=TEXT)

# ---- bar: 1088 x 42, bottom edge 112 px from the bottom, 16 px frame all round ----
BAR_W, BAR_H, PAD = 1088, 42, 16
bar_bottom = H - 112
bar_top = bar_bottom - BAR_H
bx0 = (W - BAR_W) // 2
kit_panel(canvas, (bx0 - PAD, bar_top - PAD, bx0 + BAR_W + PAD, bar_bottom + PAD), radius=12)

# track: 2E3E62 with a 0E1424 inner line
track = Image.new("RGBA", (BAR_W, BAR_H), NAVY_HI + (255,))
track.putalpha(rounded_mask(BAR_W, BAR_H, 8))
canvas.alpha_composite(track, (bx0, bar_top))
d = ImageDraw.Draw(canvas)
d.rounded_rectangle([bx0, bar_top, bx0 + BAR_W - 1, bar_top + BAR_H - 1], radius=8,
                    outline=NAVY_LO + (255,), width=2)

# fill: EECA84 left -> A87830 right, with a 1 px F0E8D6 hairline at 40% on the top edge
fill_w = int(BAR_W * 0.42)
fill = np.zeros((BAR_H, fill_w, 3), np.float32)
t = np.linspace(0, 1, fill_w)[None, :]
for i in range(3):
    fill[:, :, i] = GOLD_HI[i] + (GOLD_DEEP[i] - GOLD_HI[i]) * t
fill_im = Image.fromarray(fill.astype(np.uint8)).convert("RGBA")

# a soft vertical sheen across the top of the fill, so the gold reads as metal
sheen = np.zeros((BAR_H, fill_w, 4), np.uint8)
for y in range(BAR_H):
    a = int(64 * max(0.0, 1.0 - y / (BAR_H * 0.55)))
    sheen[y, :, :] = (255, 255, 255, a)
sheen_im = Image.fromarray(sheen, "RGBA")
fill_im = Image.alpha_composite(fill_im, sheen_im)

# --- 4) the leading edge fades over its last 6 px instead of ending in a hard block ---
mask = np.asarray(rounded_mask(fill_w, BAR_H, 8)).astype(np.float32)
for x in range(fill_w - 6, fill_w):
    mask[:, x] *= (fill_w - 1 - x) / 6.0
fill_im.putalpha(Image.fromarray(mask.astype(np.uint8)))
canvas.alpha_composite(fill_im, (bx0, bar_top))
d = ImageDraw.Draw(canvas)
d.line([bx0 + 6, bar_top + 1, bx0 + fill_w - 6, bar_top + 1], fill=TEXT + (102,), width=1)

# percent: inside the track, on the right, 24 px from its edge
pct = "42%"
pw = d.textlength(pct, font=bold30)
asc, desc = bold30.getmetrics()
d.text((bx0 + BAR_W - 24 - pw, bar_top + (BAR_H - (asc + desc)) / 2.0), pct, font=bold30, fill=TEXT)

# ---- tip: 40 px above the bar ----
tip = "Building the castles and walls"
tw = d.textlength(tip, font=regular28)
tip_y = bar_top - PAD - 40 - 34
asc28, desc28 = regular28.getmetrics()
tip_h = asc28 + desc28 + 16
tip_w = tw + 44
tx0 = (W - tip_w) / 2
kit_panel(canvas, (int(tx0), int(tip_y - 8), int(tx0 + tip_w), int(tip_y - 8 + tip_h)),
          radius=8, shadow=None, alpha=200)
d = ImageDraw.Draw(canvas)
d.text(((W - tw) / 2, tip_y), tip, font=regular28, fill=TEXT_DIM)

out = "/downloads/loading-mockup-1920x1080.png"
canvas.convert("RGB").save(out, quality=95)
print("wrote", out, canvas.size)
