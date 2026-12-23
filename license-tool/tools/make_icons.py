#!/usr/bin/env python3
"""Launcher icons of Jet License: the shop badge (assets/icons_base/*, copied from the Honda app) with a small amber KEY badge in the
bottom-right corner so the two apps can be told apart on the home screen. Run once after changing this file; the PNGs are committed."""
from pathlib import Path
from PIL import Image, ImageDraw

R = Path(__file__).resolve().parent.parent
res = R / 'android' / 'app' / 'src' / 'main' / 'res'


def key_badge(px):
    k = 8; S = px * k
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse((0, 0, S - 1, S - 1), fill=(6, 11, 22, 255))                                   # dark rim
    r = round(S * 0.47); c = S // 2
    d.ellipse((c - r, c - r, c + r, c + r), fill=(255, 184, 0, 255))                       # amber disc
    navy = (6, 11, 22, 255); w = max(2, round(S * 0.075))
    hx, hy, hr = round(S * 0.34), round(S * 0.40), round(S * 0.13)                          # key head (ring)
    d.ellipse((hx - hr, hy - hr, hx + hr, hy + hr), outline=navy, width=w)
    x0, y0 = hx + hr - w // 2, hy + round(hr * 0.35)                                        # shaft going down-right
    x1, y1 = round(S * 0.76), round(S * 0.78)
    d.line((x0, y0, x1, y1), fill=navy, width=w)
    for t in (0.62, 0.86):                                                                  # two teeth
        tx, ty = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
        d.line((tx, ty, tx - round(S * 0.10), ty + round(S * 0.10)), fill=navy, width=w)
    return im.resize((px, px), Image.LANCZOS)


for dn, legacy, adaptive in (('mdpi', 48, 108), ('hdpi', 72, 162), ('xhdpi', 96, 216), ('xxhdpi', 144, 324), ('xxxhdpi', 192, 432)):
    for kind, size, frac, off in (('legacy', legacy, 0.36, 0.31), ('fg', adaptive, 0.26, 0.20)):
        base = Image.open(R / 'assets' / 'icons_base' / f'{dn}_{kind}.png').convert('RGBA')
        b = key_badge(round(size * frac)); cx = cy = round(size / 2 + size * off)
        base.alpha_composite(b, (cx - b.width // 2, cy - b.height // 2))
        out = res / f'mipmap-{dn}' / ('ic_launcher.png' if kind == 'legacy' else 'ic_launcher_fg.png')
        base.save(out, optimize=True); print(out.relative_to(R))
