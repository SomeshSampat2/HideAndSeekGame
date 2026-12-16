#!/usr/bin/env python3
"""Generates the painted/illustrated texture set used by the Toymaker's Workshop.

Run with a Python that has numpy and Pillow:
    python3 make_workshop_textures.py
Outputs PNG files into Assets/Resources/Generated.
"""
import math
import os
import random

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "ChromaHide", "Assets", "Resources", "Generated")
FONTS = os.path.join(ROOT, "ChromaHide", "Assets", "Resources", "Fonts")


def hexrgb(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)], dtype=np.float32)


def as_col(c):
    return c if isinstance(c, np.ndarray) else hexrgb(c)


def rgb255(c):
    return tuple(int(max(0, min(255, round(v * 255)))) for v in c)


def save_rgb(arr, name):
    arr = np.clip(arr, 0.0, 1.0)
    img = Image.fromarray((arr * 255.0 + 0.5).astype(np.uint8), "RGB")
    img.save(os.path.join(OUT, name))
    print("wrote", name)


def save_rgba(arr, name):
    arr = np.clip(arr, 0.0, 1.0)
    img = Image.fromarray((arr * 255.0 + 0.5).astype(np.uint8), "RGBA")
    img.save(os.path.join(OUT, name))
    print("wrote", name)


def font(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name), size)


def periodic_noise(size, cells, seed):
    """Tileable smooth value noise in [0,1]. size may be int or (h, w)."""
    if isinstance(size, tuple):
        h, w = size
    else:
        h = w = size
    rng = np.random.default_rng(seed)
    grid = rng.random((cells, cells)).astype(np.float32)
    grid = np.vstack([grid, grid[:1]])
    grid = np.hstack([grid, grid[:, :1]])
    ys = np.linspace(0, cells, h, endpoint=False)
    xs = np.linspace(0, cells, w, endpoint=False)
    y0 = np.floor(ys).astype(int)
    x0 = np.floor(xs).astype(int)
    ty = ys - y0
    tx = xs - x0
    ty = ty * ty * (3 - 2 * ty)
    tx = tx * tx * (3 - 2 * tx)
    gy0 = grid[y0]
    gy1 = grid[y0 + 1]
    r0 = gy0[:, x0] * (1 - tx)[None, :] + gy0[:, x0 + 1] * tx[None, :]
    r1 = gy1[:, x0] * (1 - tx)[None, :] + gy1[:, x0 + 1] * tx[None, :]
    return r0 * (1 - ty)[:, None] + r1 * ty[:, None]


def fractal_noise(size, seed, base_cells=4, octaves=4, persistence=0.55):
    h, w = size if isinstance(size, tuple) else (size, size)
    total = np.zeros((h, w), dtype=np.float32)
    amp = 1.0
    norm = 0.0
    cells = base_cells
    for o in range(octaves):
        total += periodic_noise(size, cells, seed + o * 17) * amp
        norm += amp
        amp *= persistence
        cells *= 2
    return total / norm


def gaussian(arr, radius):
    if radius <= 0:
        return arr
    img = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8), "L")
    img = img.filter(ImageFilter.GaussianBlur(radius))
    return np.asarray(img, dtype=np.float32) / 255.0


def normal_from_height(height, strength=2.0):
    """Tangent-space normal map matching TextureFactory.NormalFromHeight."""
    h = height.astype(np.float32)
    hl = np.roll(h, 1, axis=1)
    hr = np.roll(h, -1, axis=1)
    hu = np.roll(h, -1, axis=0)
    hd = np.roll(h, 1, axis=0)
    nx = (hl - hr) * strength
    ny = (hd - hu) * strength
    nz = np.ones_like(h)
    length = np.sqrt(nx * nx + ny * ny + nz * nz)
    n = np.stack([nx / length, ny / length, nz / length], axis=-1)
    return n * 0.5 + 0.5


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a + 1e-9), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def soft_shade(img_arr, noise, amount=0.05):
    return img_arr * (1.0 + (noise - 0.5) * 2.0 * amount)[..., None]


def paste_rgba(base_rgb, overlay_rgba, blur=0.0):
    if blur > 0:
        overlay_rgba = overlay_rgba.filter(ImageFilter.GaussianBlur(blur))
    base = Image.fromarray((np.clip(base_rgb, 0, 1) * 255).astype(np.uint8), "RGB").convert("RGBA")
    base.alpha_composite(overlay_rgba)
    return np.asarray(base.convert("RGB"), dtype=np.float32) / 255.0


# ---------------------------------------------------------------------------
# Fabric patterns used inside quilt patches
# ---------------------------------------------------------------------------

def fabric_patch(size, color, kind, seed):
    rng = np.random.default_rng(seed)
    col = color.copy()
    arr = np.zeros((size, size, 3), dtype=np.float32)
    arr[:] = col
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    u = xx / size
    v = yy / size
    if kind == "gingham":
        bands = 7
        bx = (np.floor(u * bands) % 2).astype(bool)
        by = (np.floor(v * bands) % 2).astype(bool)
        dark = np.where(bx ^ by, 0.22, 0.0) + np.where(bx & by, 0.32, 0.0)
        arr = arr * (1.0 - dark[..., None]) + np.array([1.0, 0.96, 0.88])[None, None, :] * dark[..., None] * 0.65
    elif kind == "dots":
        cells = 5
        cu = (u * cells) % 1.0 - 0.5
        cv = (v * cells) % 1.0 - 0.5
        shift = np.floor(u * cells) % 2
        cv = (v * cells + shift * 0.5) % 1.0 - 0.5
        d = np.sqrt(cu * cu + cv * cv)
        mask = smoothstep(0.24, 0.17, d)
        arr = arr * (1 - mask[..., None]) + hexrgb("#F6EAD2")[None, None, :] * mask[..., None]
    elif kind == "stripes":
        bands = 8
        m = ((np.floor((u + v * 0.08) * bands) % 2) == 0).astype(np.float32)
        arr = arr * (1 - 0.35 * m[..., None]) + hexrgb("#F6EAD2")[None, None, :] * 0.35 * m[..., None]
    elif kind == "stars":
        cells = 4
        cu = (u * cells) % 1.0 - 0.5
        cv = (v * cells) % 1.0 - 0.5
        d = np.sqrt(np.abs(cu) * 1.7 + np.abs(cv) * 1.7)
        mask = smoothstep(0.30, 0.10, d)
        arr = arr * (1 - mask[..., None]) + hexrgb("#F2D68A")[None, None, :] * mask[..., None]
    elif kind == "cross":
        lines = np.abs(((u + v) * 5) % 1.0 - 0.5) + np.abs(((u - v) * 5) % 1.0 - 0.5)
        mask = smoothstep(0.12, 0.05, lines)
        arr = arr * (1 - 0.5 * mask[..., None]) + hexrgb("#F6EAD2")[None, None, :] * 0.5 * mask[..., None]
    elif kind == "floral":
        cells = 3
        cu = (u * cells) % 1.0 - 0.5
        cv = (v * cells) % 1.0 - 0.5
        r = np.sqrt(cu * cu + cv * cv)
        ang = np.arctan2(cv, cu)
        petals = 0.24 + 0.10 * np.cos(ang * 5)
        mask = smoothstep(petals, petals - 0.07, r)
        arr = arr * (1 - mask[..., None]) + hexrgb("#F8EDD8")[None, None, :] * mask[..., None]
        core = smoothstep(0.10, 0.05, r)
        arr = arr * (1 - core[..., None]) + hexrgb("#E3B04A")[None, None, :] * core[..., None]
    # woven cloth grain
    weave = (np.sin(xx * 1.9) * 0.5 + np.sin(yy * 1.7) * 0.5) * 0.012
    grain = (rng.random((size, size)).astype(np.float32) - 0.5) * 0.035
    arr = arr * (1.0 + weave + grain)[..., None]
    return np.clip(arr, 0, 1)


def quilt_star(size, palette, seed, blocks=4, pattern_kinds=None):
    rng = random.Random(seed)
    field, star, center, accent, dark, light = palette
    kinds = pattern_kinds or ["solid", "gingham", "dots", "stripes", "stars", "cross", "floral"]
    border = int(size * 0.055)
    inner = size - border * 2
    cell = inner / blocks
    canvas = np.zeros((size, size, 3), dtype=np.float32)
    canvas[:] = field

    # 8-point star blocks
    star_cols = [star, accent, center, dark, light]
    for by in range(blocks):
        for bx in range(blocks):
            x0 = border + int(bx * cell)
            y0 = border + int(by * cell)
            cs = int(round(cell))
            bg_col = as_col(rng.choice([light, field, accent]))
            bg_kind = rng.choice(["solid", "gingham", "dots", "stripes"])
            bg = fabric_patch(cs, bg_col, bg_kind, seed * 100 + by * blocks + bx)
            canvas[y0:y0 + cs, x0:x0 + cs] = bg
            yy, xx = np.mgrid[0:cs, 0:cs].astype(np.float32)
            cx = (cs - 1) * 0.5
            dx = (xx - cx) / (cs * 0.5)
            dy = (yy - cx) / (cs * 0.5)
            # 8-point star: union of axis square and diamond
            square = (np.abs(dx) < 0.70) & (np.abs(dy) < 0.70)
            diamond = (np.abs(dx) + np.abs(dy)) < 0.95
            star_mask = square | diamond
            sc = as_col(rng.choice(star_cols))
            skind = rng.choice(["solid", "solid", "gingham", "dots"])
            star_tex = fabric_patch(cs, sc, skind, seed * 1000 + by * 31 + bx * 7)
            # soft outline for appliqué look
            edge = np.abs(square.astype(np.float32) - 0.0) + np.abs(diamond.astype(np.float32) - 0.0)
            canvas[y0:y0 + cs, x0:x0 + cs][star_mask] = star_tex[star_mask]
            # center square accent
            c_mask = (np.abs(dx) < 0.27) & (np.abs(dy) < 0.27)
            cc = as_col(rng.choice([center, accent, light, dark]))
            canvas[y0:y0 + cs, x0:x0 + cs][c_mask] = fabric_patch(cs, cc, rng.choice(["solid", "dots"]), seed + by + bx * 13)[c_mask]

    # border binding
    bcol = as_col(dark)
    canvas[:border] = bcol
    canvas[-border:] = bcol
    canvas[:, :border] = bcol
    canvas[:, -border:] = bcol
    inset = border - int(border * 0.42)
    canvas[inset:border - 2, border:-border] = as_col(accent) * 0.9
    canvas[-border + 2:-inset, border:-border] = as_col(accent) * 0.9
    canvas[border:-border, inset:border - 2] = as_col(accent) * 0.9
    canvas[border:-border, -border + 2:-inset] = as_col(accent) * 0.9

    # stitched seams (supersampled overlay)
    ss = 2
    overlay = Image.new("RGBA", (size * ss, size * ss), (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)

    def dashed_line(p0, p1, fill, width, dash, gap):
        x0, y0 = p0
        x1, y1 = p1
        length = math.hypot(x1 - x0, y1 - y0)
        if length < 1:
            return
        dx = (x1 - x0) / length
        dy = (y1 - y0) / length
        pos = 0.0
        while pos < length:
            e = min(length, pos + dash)
            draw.line([(x0 + dx * pos, y0 + dy * pos), (x0 + dx * e, y0 + dy * e)], fill=fill, width=width)
            pos += dash + gap

    stitch = (248, 236, 208, 190)
    seam = (52, 38, 28, 70)
    for i in range(blocks + 1):
        p = (border + i * cell) * ss
        draw.line([(p, border * ss), (p, (size - border) * ss)], fill=seam, width=2 * ss)
        draw.line([(border * ss, p), ((size - border) * ss, p)], fill=seam, width=2 * ss)
        off = 5 * ss
        dashed_line((p + off, border * ss), (p + off, (size - border) * ss), stitch, 1 * ss, 7 * ss, 5 * ss)
        dashed_line((p - off, border * ss), (p - off, (size - border) * ss), stitch, 1 * ss, 7 * ss, 5 * ss)
        dashed_line((border * ss, p + off), ((size - border) * ss, p + off), stitch, 1 * ss, 7 * ss, 5 * ss)
        dashed_line((border * ss, p - off), ((size - border) * ss, p - off), stitch, 1 * ss, 7 * ss, 5 * ss)
    # border stitch
    for off in (border * 0.45, border * 0.8):
        o = int(off * ss)
        dashed_line((o, o), (size * ss - o, o), stitch, 1 * ss, 8 * ss, 5 * ss)
        dashed_line((o, size * ss - o), (size * ss - o, size * ss - o), stitch, 1 * ss, 8 * ss, 5 * ss)
        dashed_line((o, o), (o, size * ss - o), stitch, 1 * ss, 8 * ss, 5 * ss)
        dashed_line((size * ss - o, o), (size * ss - o, size * ss - o), stitch, 1 * ss, 8 * ss, 5 * ss)
    # diagonal quilting stitches
    for k in range(-blocks, blocks * 2 + 1):
        dashed_line((k * cell * ss, border * ss), ((k * cell + inner) * ss, (size - border) * ss), (250, 240, 216, 38), 1 * ss, 5 * ss, 9 * ss)

    overlay = overlay.resize((size, size), Image.LANCZOS)
    canvas = paste_rgba(canvas, overlay)

    # puffy shading around seams + cloth noise
    seam_mask = np.zeros((size, size), dtype=np.float32)
    for i in range(blocks + 1):
        p = int(border + i * cell)
        if 0 <= p < size:
            seam_mask[max(0, p - 1):p + 2, border:size - border] = 1.0
            seam_mask[border:size - border, max(0, p - 1):p + 2] = 1.0
    shadow = gaussian(seam_mask, 4.0)
    canvas = canvas * (1.0 - 0.18 * shadow[..., None])
    noise = fractal_noise(size, seed + 99, base_cells=32, octaves=2)
    canvas = soft_shade(canvas, noise, 0.035)
    return canvas


def quilt_pinwheel(size, palette, seed, blocks=3, pattern_kinds=None):
    rng = random.Random(seed)
    field, star, center, accent, dark, light = palette
    kinds = pattern_kinds or ["solid", "gingham", "dots", "stripes", "stars", "cross", "floral"]
    border = int(size * 0.055)
    inner = size - border * 2
    cell = inner / blocks
    canvas = np.zeros((size, size, 3), dtype=np.float32)
    canvas[:] = field
    cols = [field, star, center, accent, dark, light]
    for by in range(blocks):
        for bx in range(blocks):
            x0 = border + int(bx * cell)
            y0 = border + int(by * cell)
            cs = int(round(cell))
            half = cs // 2
            for hy in range(2):
                for hx in range(2):
                    c1 = as_col(rng.choice(cols))
                    c2 = as_col(rng.choice(cols))
                    k1 = rng.choice(kinds)
                    k2 = rng.choice(kinds)
                    t1 = fabric_patch(cs, c1, k1, seed * 31 + bx * 7 + by * 13 + hx + hy * 2)
                    t2 = fabric_patch(cs, c2, k2, seed * 53 + bx * 3 + by * 11 + hx * 5 + hy)
                    yy, xx = np.mgrid[0:cs, 0:cs].astype(np.float32)
                    tri = (xx / cs) + (yy / cs) < 1.0
                    if (hx + hy) % 2 == 1:
                        tri = ~tri
                    tile = np.where(tri[..., None], t1, t2)
                    canvas[y0 + hy * half:y0 + hy * half + half, x0 + hx * half:x0 + hx * half + half] = tile[:half, :half]
    # border
    bcol = as_col(dark)
    canvas[:border] = bcol
    canvas[-border:] = bcol
    canvas[:, :border] = bcol
    canvas[:, -border:] = bcol
    inset = border - int(border * 0.42)
    canvas[inset:border - 2, border:-border] = as_col(accent) * 0.9
    canvas[-border + 2:-inset, border:-border] = as_col(accent) * 0.9
    canvas[border:-border, inset:border - 2] = as_col(accent) * 0.9
    canvas[border:-border, -border + 2:-inset] = as_col(accent) * 0.9

    ss = 2
    overlay = Image.new("RGBA", (size * ss, size * ss), (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)

    def dashed_line(p0, p1, fill, width, dash, gap):
        x0, y0 = p0
        x1, y1 = p1
        length = math.hypot(x1 - x0, y1 - y0)
        dx = (x1 - x0) / length
        dy = (y1 - y0) / length
        pos = 0.0
        while pos < length:
            e = min(length, pos + dash)
            draw.line([(x0 + dx * pos, y0 + dy * pos), (x0 + dx * e, y0 + dy * e)], fill=fill, width=width)
            pos += dash + gap

    stitch = (250, 238, 210, 195)
    seam = (52, 38, 28, 72)
    for i in range(blocks + 1):
        p = (border + i * cell) * ss
        draw.line([(p, border * ss), (p, (size - border) * ss)], fill=seam, width=2 * ss)
        draw.line([(border * ss, p), ((size - border) * ss, p)], fill=seam, width=2 * ss)
    for i in range(blocks * 2 + 1):
        p = (border + i * cell * 0.5) * ss
        if i % 2 == 0:
            continue
        dashed_line((p, border * ss), (p, (size - border) * ss), (58, 42, 32, 90), 2 * ss, 1, 0)
        dashed_line((border * ss, p), ((size - border) * ss, p), (58, 42, 32, 90), 2 * ss, 1, 0)
    for i in range(blocks + 1):
        p = (border + i * cell) * ss
        off = 5 * ss
        dashed_line((p + off, border * ss), (p + off, (size - border) * ss), stitch, 1 * ss, 7 * ss, 5 * ss)
        dashed_line((p - off, border * ss), (p - off, (size - border) * ss), stitch, 1 * ss, 7 * ss, 5 * ss)
        dashed_line((border * ss, p + off), ((size - border) * ss, p + off), stitch, 1 * ss, 7 * ss, 5 * ss)
        dashed_line((border * ss, p - off), ((size - border) * ss, p - off), stitch, 1 * ss, 7 * ss, 5 * ss)
    for k in range(-blocks * 2, blocks * 2 + 1):
        dashed_line((k * cell * 0.5 * ss, border * ss), ((k * cell * 0.5 + inner) * ss, (size - border) * ss), (250, 240, 216, 40), 1 * ss, 5 * ss, 9 * ss)
        dashed_line((k * cell * 0.5 * ss, border * ss), ((k * cell * 0.5 - inner) * ss, (size - border) * ss), (250, 240, 216, 40), 1 * ss, 5 * ss, 9 * ss)
    overlay = overlay.resize((size, size), Image.LANCZOS)
    canvas = paste_rgba(canvas, overlay)

    seam_mask = np.zeros((size, size), dtype=np.float32)
    for i in range(blocks * 2 + 1):
        p = int(border + i * cell * 0.5)
        if 0 <= p < size:
            seam_mask[max(0, p - 1):p + 2, border:size - border] = 1.0
            seam_mask[border:size - border, max(0, p - 1):p + 2] = 1.0
    shadow = gaussian(seam_mask, 4.0)
    canvas = canvas * (1.0 - 0.16 * shadow[..., None])
    noise = fractal_noise(size, seed + 123, base_cells=32, octaves=2)
    canvas = soft_shade(canvas, noise, 0.035)
    return canvas


def make_quilts():
    star_palette = (hexrgb("#F0E4CB"), hexrgb("#2F6E6A"), hexrgb("#E0A63A"), hexrgb("#C95845"), hexrgb("#7C4E75"), hexrgb("#F7EEDC"))
    warm_palette = (hexrgb("#F2E7CF"), hexrgb("#B9432F"), hexrgb("#E2A83C"), hexrgb("#2E6E6A"), hexrgb("#8C5A3C"), hexrgb("#F8F0DE"))
    blue_palette = (hexrgb("#F1E7D2"), hexrgb("#2F4F80"), hexrgb("#7FA8CF"), hexrgb("#E0A63A"), hexrgb("#7A9A6E"), hexrgb("#F9F2E2"))
    green_palette = (hexrgb("#F1E8D2"), hexrgb("#3F7A56"), hexrgb("#C97B6A"), hexrgb("#E2B04A"), hexrgb("#4A6B88"), hexrgb("#FAF3E4"))
    save_rgb(quilt_star(1024, star_palette, 101, blocks=4), "quilt_star.png")
    save_rgb(quilt_pinwheel(1024, warm_palette, 202, blocks=3), "quilt_warm.png")
    save_rgb(quilt_star(1024, blue_palette, 303, blocks=4), "quilt_blue.png")
    save_rgb(quilt_pinwheel(1024, green_palette, 404, blocks=3), "quilt_green.png")


# ---------------------------------------------------------------------------
# Beadboard wainscot + ceiling planks
# ---------------------------------------------------------------------------

def make_beadboard():
    size = 512
    planks = 8
    pw = size // planks
    base = hexrgb("#2F6461")
    rng = np.random.default_rng(11)
    arr = np.zeros((size, size, 3), dtype=np.float32)
    height = np.zeros((size, size), dtype=np.float32)
    grain = fractal_noise(size, 55, base_cells=8, octaves=3)
    streak = np.repeat(rng.random((size, planks)).astype(np.float32), pw, axis=1)[:, :size]
    streak = gaussian(streak, 0.6)
    for p in range(planks):
        x0, x1 = p * pw, (p + 1) * pw
        tint = 1.0 + (rng.random() - 0.5) * 0.08
        u = np.linspace(0, 1, pw)[None, :]
        bevel = 0.82 + 0.18 * np.sin(np.pi * u)
        groove = np.exp(-((np.minimum(u, 1 - u)) / 0.075) ** 2)
        col = base[None, None, :] * tint * bevel[..., None]
        col = col * (1.0 - 0.45 * groove[..., None])
        edge_hi = np.exp(-(((u - 0.07) / 0.03) ** 2)) * 0.08
        col = col + edge_hi[..., None] * np.array([0.6, 0.75, 0.72])[None, None, :]
        col = col * (1.0 + (streak[:, x0:x1] - 0.5) * 0.10)[..., None]
        arr[:, x0:x1] = col
        height[:, x0:x1] = (np.sin(np.pi * u) * 0.6 - groove * 1.2)
    arr = soft_shade(arr, grain, 0.06)
    # scuffs and paint flecks
    fleck = rng.random((size, size)) > 0.9965
    arr[fleck] = arr[fleck] * 0.7 + np.array([0.62, 0.60, 0.52]) * 0.3
    save_rgb(arr, "wainscot_teal.png")
    save_rgb(normal_from_height(height, 2.2), "wainscot_teal_normal.png")


def make_ceiling_planks():
    size = 512
    planks = 8
    ph = size // planks
    base = hexrgb("#EFE2C9")
    rng = np.random.default_rng(23)
    arr = np.zeros((size, size, 3), dtype=np.float32)
    height = np.zeros((size, size), dtype=np.float32)
    grain = fractal_noise(size, 71, base_cells=4, octaves=4)
    for p in range(planks):
        y0, y1 = p * ph, (p + 1) * ph
        tint = 1.0 + (rng.random() - 0.5) * 0.05
        v = np.linspace(0, 1, ph)[:, None]
        groove = np.exp(-((np.minimum(v, 1 - v)) / 0.08) ** 2)
        col = base[None, None, :] * tint * (1.0 - 0.32 * groove[..., None])
        # subtle wood grain running along x
        streak = gaussian(rng.random((ph, size)).astype(np.float32), 1.2)
        col = col * (1.0 + (streak - 0.5) * 0.09)[..., None]
        arr[y0:y1] = col
        height[y0:y1] = 0.5 - groove * 1.0 + (streak - 0.5) * 0.08
    arr = soft_shade(arr, grain, 0.05)
    save_rgb(arr, "ceiling_planks.png")
    save_rgb(normal_from_height(height, 2.0), "ceiling_planks_normal.png")


# ---------------------------------------------------------------------------
# Storybook wallpaper
# ---------------------------------------------------------------------------

def draw_sparkle(d, cx, cy, r, fill):
    pts = []
    for i in range(8):
        a = i * math.pi / 4
        rr = r if i % 2 == 0 else r * 0.34
        pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
    d.polygon(pts, fill=fill)


def draw_toy_motif(d, kind, cx, cy, s, col):
    if kind == "sparkle":
        draw_sparkle(d, cx, cy, s, col)
    elif kind == "moon":
        d.ellipse([cx - s, cy - s, cx + s, cy + s], fill=col)
        d.ellipse([cx - s + s * 0.42, cy - s * 0.72, cx + s + s * 0.42, cy + s * 1.28], fill=(0, 0, 0, 0))
    elif kind == "block":
        d.rounded_rectangle([cx - s, cy - s, cx + s, cy + s], radius=s * 0.22, outline=col, width=max(2, int(s * 0.16)))
        d.line([(cx - s * 0.5, cy - s * 0.5), (cx + s * 0.5, cy + s * 0.5)], fill=col, width=max(2, int(s * 0.14)))
        d.line([(cx + s * 0.5, cy - s * 0.5), (cx - s * 0.5, cy + s * 0.5)], fill=col, width=max(2, int(s * 0.14)))
    elif kind == "top":
        d.polygon([(cx - s * 0.9, cy - s * 0.55), (cx + s * 0.9, cy - s * 0.55), (cx, cy + s * 0.75)], fill=col)
        d.ellipse([cx - s * 0.3, cy - s * 0.55 - s * 0.5, cx + s * 0.3, cy - s * 0.55 + s * 0.5], fill=col)
        d.rectangle([cx - s * 0.08, cy - s * 1.55, cx + s * 0.08, cy - s * 0.95], fill=col)
    elif kind == "crown":
        pts = [(cx - s, cy + s * 0.6), (cx - s, cy - s * 0.4), (cx - s * 0.45, cy + s * 0.1), (cx, cy - s * 0.75),
               (cx + s * 0.45, cy + s * 0.1), (cx + s, cy - s * 0.4), (cx + s, cy + s * 0.6)]
        d.polygon(pts, fill=col)
    elif kind == "heart":
        d.ellipse([cx - s * 0.8, cy - s * 0.7, cx + s * 0.1, cy + s * 0.25], fill=col)
        d.ellipse([cx - s * 0.1, cy - s * 0.7, cx + s * 0.8, cy + s * 0.25], fill=col)
        d.polygon([(cx - s * 0.76, cy - s * 0.05), (cx + s * 0.76, cy - s * 0.05), (cx, cy + s * 0.95)], fill=col)
    elif kind == "diamond":
        d.polygon([(cx, cy - s), (cx + s * 0.7, cy), (cx, cy + s), (cx - s * 0.7, cy)], outline=col, width=max(2, int(s * 0.2)))
    elif kind == "horse":
        # simple rocking-horse silhouette
        d.arc([cx - s, cy - s * 0.2, cx + s, cy + s * 1.1], start=15, end=165, fill=col, width=max(3, int(s * 0.2)))
        d.line([(cx - s * 0.35, cy + s * 0.15), (cx - s * 0.35, cy - s * 0.35)], fill=col, width=max(3, int(s * 0.2)))
        d.line([(cx + s * 0.35, cy + s * 0.15), (cx + s * 0.35, cy - s * 0.35)], fill=col, width=max(3, int(s * 0.2)))
        d.line([(cx - s * 0.5, cy - s * 0.25), (cx + s * 0.4, cy - s * 0.25)], fill=col, width=max(4, int(s * 0.26)))
        d.line([(cx + s * 0.4, cy - s * 0.25), (cx + s * 0.62, cy - s * 0.78)], fill=col, width=max(4, int(s * 0.24)))
        d.polygon([(cx + s * 0.42, cy - s * 0.95), (cx + s * 0.92, cy - s * 0.72), (cx + s * 0.66, cy - s * 0.5)], fill=col)
        d.line([(cx - s * 0.5, cy - s * 0.25), (cx - s * 0.78, cy + s * 0.08)], fill=col, width=max(3, int(s * 0.16)))
    elif kind == "dot":
        d.ellipse([cx - s * 0.42, cy - s * 0.42, cx + s * 0.42, cy + s * 0.42], fill=col)


def make_wallpaper():
    size = 1024
    base = hexrgb("#EDDFC4")
    arr = np.zeros((size, size, 3), dtype=np.float32)
    arr[:] = base
    mottle = fractal_noise(size, 13, base_cells=3, octaves=4)
    plaster = fractal_noise(size, 31, base_cells=24, octaves=2)
    arr = arr * (1.0 + (mottle - 0.5) * 0.10 + (plaster - 0.5) * 0.05)[..., None]
    # soft warm brush clouds
    warm = hexrgb("#E4C99E")
    cloud = smoothstep(0.45, 0.85, mottle)
    arr = arr * (1 - 0.12 * cloud[..., None]) + warm[None, None, :] * 0.12 * cloud[..., None]

    ss = 2
    overlay = Image.new("RGBA", (size * ss, size * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(overlay)
    kinds = ["sparkle", "moon", "block", "top", "crown", "heart", "diamond", "horse", "dot", "sparkle", "floral", "star"]
    colors = [
        (201, 154, 78, 80), (92, 143, 138, 78), (201, 133, 122, 74), (110, 143, 181, 72),
        (201, 154, 78, 66), (122, 154, 110, 76),
    ]
    rng = random.Random(77)
    step = size / 8.0
    for gy in range(8):
        for gx in range(8):
            kind = kinds[(gx * 5 + gy * 7) % len(kinds)]
            cx = (gx + 0.5 + (0.5 if gy % 2 else 0.0)) * step
            cy = (gy + 0.5) * step
            s = rng.uniform(24, 34) if kind != "dot" else rng.uniform(11, 15)
            col = colors[(gx * 3 + gy * 2) % len(colors)]
            for ox in (-size, 0, size):
                for oy in (-size, 0, size):
                    x = (cx + ox) * ss
                    y = (cy + oy) * ss
                    if -120 < x < size * ss + 120 and -120 < y < size * ss + 120:
                        draw_toy_motif(d, kind, x, y, s * ss, col)
            if (gx + gy) % 3 == 0:
                draw_toy_motif(d, "dot", cx * ss + step * 0.5 * ss, cy * ss, 7 * ss, (201, 154, 78, 62))
    overlay = overlay.resize((size, size), Image.LANCZOS)
    overlay = overlay.filter(ImageFilter.GaussianBlur(0.45))
    arr = paste_rgba(arr, overlay)
    arr = soft_shade(arr, fractal_noise(size, 5, base_cells=64, octaves=2), 0.03)
    save_rgb(arr, "wallpaper_toys.png")


# ---------------------------------------------------------------------------
# Sky
# ---------------------------------------------------------------------------

def make_sky():
    w, h = 1024, 512
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / (w - 1)
    v = yy / (h - 1)  # 0 top, 1 bottom
    top = hexrgb("#3F86CE")
    mid = hexrgb("#86BFE8")
    low = hexrgb("#FFE7BC")
    t = smoothstep(0.0, 0.72, v)
    arr = top[None, None, :] * (1 - t[..., None]) + mid[None, None, :] * t[..., None]
    t2 = smoothstep(0.55, 1.0, v)
    arr = arr * (1 - t2[..., None]) + low[None, None, :] * t2[..., None]
    # sun glow upper right
    sx, sy = w * 0.76, h * 0.24
    dist = np.sqrt((xx - sx) ** 2 + (yy - sy) ** 2) / (w * 0.5)
    glow = np.exp(-(dist * 3.1) ** 2)
    arr = arr + np.array([1.0, 0.82, 0.55])[None, None, :] * glow[..., None] * 0.55
    sun = smoothstep(0.045, 0.025, dist)
    arr = arr * (1 - sun[..., None]) + np.array([1.0, 0.97, 0.86])[None, None, :] * sun[..., None]
    # clouds: layered fractal noise
    n1 = fractal_noise((h, w), 301, base_cells=5, octaves=5, persistence=0.58)
    n2 = fractal_noise((h, w), 419, base_cells=9, octaves=4, persistence=0.55)
    cloud = smoothstep(0.50, 0.72, n1 * 0.72 + n2 * 0.28)
    cloud *= smoothstep(0.02, 0.18, v) * (1.0 - smoothstep(0.88, 1.0, v) * 0.6)
    # fake lighting: bright top-left edge, shaded bottom
    lit = np.roll(cloud, 10, axis=0)
    shade = np.clip(cloud - lit, 0, 1)
    cloud_col = np.array([1.0, 0.97, 0.91])[None, None, :] * (0.86 + 0.18 * lit[..., None])
    cloud_col = cloud_col + np.array([1.0, 0.86, 0.68])[None, None, :] * glow[..., None] * 0.35
    cloud_col = cloud_col * (1.0 - 0.22 * shade[..., None])
    arr = arr * (1 - cloud[..., None] * 0.94) + cloud_col * cloud[..., None] * 0.94
    # wispy high clouds
    wisp = smoothstep(0.58, 0.8, fractal_noise((h, w), 777, base_cells=14, octaves=3))
    wisp *= (1 - smoothstep(0.45, 0.8, v)) * 0.35
    arr = arr * (1 - wisp[..., None]) + np.array([1.0, 0.96, 0.9])[None, None, :] * wisp[..., None]
    save_rgb(arr, "day_sky.png")


# ---------------------------------------------------------------------------
# Gift wrap and gingham fabrics
# ---------------------------------------------------------------------------

def make_giftwrap():
    size = 512
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    u, v = xx / size, yy / size
    noise = fractal_noise(size, 3, base_cells=32, octaves=2)
    # stripes
    arr = np.zeros((size, size, 3), dtype=np.float32)
    arr[:] = hexrgb("#C4473A")
    band = (np.floor(u * 8) % 2 == 0)
    arr[band] = hexrgb("#F5E8CF")
    pin = np.exp(-((((u * 8) % 1.0) - 0.5) / 0.06) ** 2)
    arr = arr * (1 - 0.65 * pin[..., None]) + hexrgb("#D9A441")[None, None, :] * 0.65 * pin[..., None]
    arr = soft_shade(arr, noise, 0.045)
    save_rgb(arr, "giftwrap_stripes.png")
    # dots
    arr = np.zeros((size, size, 3), dtype=np.float32)
    arr[:] = hexrgb("#2F6E6A")
    cells = 6
    cu = (u * cells) % 1.0 - 0.5
    cv = (v * cells + np.floor(u * cells) * 0.5) % 1.0 - 0.5
    d = np.sqrt(cu * cu + cv * cv)
    mask = smoothstep(0.23, 0.16, d)
    dotcol = np.where(((np.floor(u * cells) + np.floor(v * cells)) % 2)[..., None] == 0,
                      hexrgb("#F6EAD2")[None, None, :], hexrgb("#E3A63B")[None, None, :])
    arr = arr * (1 - mask[..., None]) + dotcol * mask[..., None]
    arr = soft_shade(arr, noise, 0.045)
    save_rgb(arr, "giftwrap_dots.png")
    # stars
    arr = np.zeros((size, size, 3), dtype=np.float32)
    arr[:] = hexrgb("#2F4F80")
    overlay = Image.new("RGBA", (size * 2, size * 2), (0, 0, 0, 0))
    dr = ImageDraw.Draw(overlay)
    rng = random.Random(5)
    for gy in range(4):
        for gx in range(4):
            cx = (gx + 0.5 + (0.5 if gy % 2 else 0)) * size * 2 / 4
            cy = (gy + 0.5) * size * 2 / 4
            col = (226, 180, 82, 235) if (gx + gy) % 2 == 0 else (242, 226, 190, 220)
            for ox in (-size * 2, 0, size * 2):
                for oy in (-size * 2, 0, size * 2):
                    if -100 < cx + ox < size * 2 + 100 and -100 < cy + oy < size * 2 + 100:
                        draw_sparkle(dr, cx + ox, cy + oy, 26 + rng.random() * 10, col)
                        dr.ellipse([cx + ox + 32, cy + oy + 26, cx + ox + 40, cy + oy + 34], fill=(242, 226, 190, 170))
    overlay = overlay.resize((size, size), Image.LANCZOS)
    arr = paste_rgba(arr, overlay)
    arr = soft_shade(arr, noise, 0.045)
    save_rgb(arr, "giftwrap_stars.png")
    # gingham red + teal
    for name, c1, c2 in (("fabric_gingham_red.png", "#C4473A", "#F7ECD6"), ("fabric_gingham_teal.png", "#2F6E6A", "#F5EBD6")):
        bands = 10
        bx = (np.floor(u * bands) % 2 == 0)
        by = (np.floor(v * bands) % 2 == 0)
        arr = np.zeros((size, size, 3), dtype=np.float32)
        arr[:] = hexrgb(c2)
        arr[bx & ~by] = hexrgb(c1) * 0.55 + hexrgb(c2) * 0.45
        arr[~bx & by] = hexrgb(c1) * 0.55 + hexrgb(c2) * 0.45
        arr[bx & by] = hexrgb(c1)
        weave = (np.sin(xx * 1.8) + np.sin(yy * 1.6)) * 0.012
        arr = soft_shade(arr, noise, 0.05) * (1 + weave[..., None])
        save_rgb(arr, name)


# ---------------------------------------------------------------------------
# Blueprint sheets
# ---------------------------------------------------------------------------

def paper_bg(w, h, seed=1):
    arr = np.zeros((h, w, 3), dtype=np.float32)
    arr[:] = hexrgb("#EADDC0")
    n = fractal_noise(max(w, h), seed, base_cells=4, octaves=4)[:h, :w]
    arr = arr * (1.0 + (n - 0.5) * 0.10)[..., None]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    grid = ((xx % 32 < 1) | (yy % 32 < 1)).astype(np.float32)
    arr = arr * (1 - 0.06 * grid[..., None])
    return arr


def blueprint(name, title, draw_fn, seed):
    w, h = 512, 384
    ss = 2
    arr = paper_bg(w, h, seed)
    overlay = Image.new("RGBA", (w * ss, h * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(overlay)
    ink = (44, 86, 104, 235)
    ink_light = (60, 108, 126, 120)
    # frame
    d.rectangle([18 * ss, 18 * ss, (w - 18) * ss, (h - 18) * ss], outline=ink, width=2 * ss)
    d.rectangle([26 * ss, 26 * ss, (w - 26) * ss, (h - 26) * ss], outline=ink_light, width=1 * ss)
    draw_fn(d, ss, ink, ink_light, w, h)
    # title block
    d.rectangle([w - 210, h - 72, w - 30, h - 30], fill=(234, 221, 192, 220), outline=ink, width=2)
    f_title = font("BebasNeue-Regular.ttf", 34 * ss)
    f_small = font("BebasNeue-Regular.ttf", 16 * ss)
    d.text(((w - 120) * ss, (h - 56) * ss), title, font=f_title, fill=ink, anchor="mm")
    d.text((46 * ss, 44 * ss), "SHEET " + str(seed), font=f_small, fill=ink_light, anchor="lm")
    d.text((46 * ss, 66 * ss), "TOYMAKER WORKSHOP  -  SCALE 1:4", font=f_small, fill=ink_light, anchor="lm")
    overlay = overlay.resize((w, h), Image.LANCZOS)
    arr = paste_rgba(arr, overlay)
    save_rgb(arr, name)


def bp_dim(d, ss, x0, y0, x1, y1, col):
    d.line([(x0 * ss, y0 * ss), (x1 * ss, y1 * ss)], fill=col, width=1 * ss)
    for (x, y) in ((x0, y0), (x1, y1)):
        d.line([((x - 5) * ss, (y - 5) * ss), ((x + 5) * ss, (y + 5) * ss)], fill=col, width=1 * ss)
        d.line([((x - 5) * ss, (y + 5) * ss), ((x + 5) * ss, (y - 5) * ss)], fill=col, width=1 * ss)


def draw_horse(d, ss, ink, light, w, h):
    cx, cy = 240, 180
    # rockers
    d.arc([(cx - 150) * ss, (cy + 60) * ss, (cx + 150) * ss, (cy + 190) * ss], 205, 335, fill=ink, width=4 * ss)
    # body
    d.ellipse([(cx - 92) * ss, (cy - 18) * ss, (cx + 38) * ss, (cy + 68) * ss], outline=ink, width=4 * ss)
    # neck + head
    d.polygon([((cx + 22) * ss, (cy - 6) * ss), ((cx + 66) * ss, (cy - 112) * ss), ((cx + 108) * ss, (cy - 96) * ss), ((cx + 52) * ss, (cy + 22) * ss)], outline=ink, width=4 * ss)
    d.polygon([((cx + 66) * ss, (cy - 112) * ss), ((cx + 122) * ss, (cy - 138) * ss), ((cx + 138) * ss, (cy - 106) * ss), ((cx + 108) * ss, (cy - 96) * ss)], outline=ink, width=4 * ss)
    d.line([((cx + 72) * ss, (cy - 120) * ss), ((cx + 78) * ss, (cy - 148) * ss)], fill=ink, width=4 * ss)
    # legs
    for lx in (-64, -24, 12, 40):
        d.line([((cx + lx) * ss, (cy + 48) * ss), ((cx + lx + (10 if lx < 0 else -6)) * ss, (cy + 112) * ss)], fill=ink, width=5 * ss)
    # tail
    d.arc([(cx - 140) * ss, (cy - 12) * ss, (cx - 82) * ss, (cy + 70) * ss], 110, 250, fill=ink, width=4 * ss)
    # saddle
    d.arc([(cx - 44) * ss, (cy - 38) * ss, (cx + 12) * ss, (cy + 12) * ss], 200, 340, fill=ink, width=4 * ss)
    # eye + handle
    d.ellipse([(cx + 92) * ss, (cy - 118) * ss, (cx + 100) * ss, (cy - 110) * ss], fill=ink)
    # measurements
    bp_dim(d, ss, 70, 300, 440, 300, light)
    bp_dim(d, ss, 70, 60, 70, 300, light)
    d.ellipse([(cx - 160) * ss, (cy + 20) * ss, (cx + 160) * ss, (cy + 230) * ss], outline=light, width=1 * ss)


def draw_bear(d, ss, ink, light, w, h):
    cx, cy = 240, 200
    # head
    d.ellipse([(cx - 62) * ss, (cy - 150) * ss, (cx + 62) * ss, (cy - 26) * ss], outline=ink, width=4 * ss)
    for sx in (-1, 1):
        d.ellipse([(cx + sx * 56 - 24) * ss, (cy - 164) * ss, (cx + sx * 56 + 24) * ss, (cy - 116) * ss], outline=ink, width=4 * ss)
        d.ellipse([(cx + sx * 56 - 11) * ss, (cy - 151) * ss, (cx + sx * 56 + 11) * ss, (cy - 129) * ss], outline=ink, width=2 * ss)
        d.ellipse([(cx + sx * 24 - 6) * ss, (cy - 104) * ss, (cx + sx * 24 + 6) * ss, (cy - 92) * ss], fill=ink)
        d.ellipse([(cx + sx * 80 - 34) * ss, (cy + 6) * ss, (cx + sx * 80 + 34) * ss, (cy + 84) * ss], outline=ink, width=4 * ss)
        d.ellipse([(cx + sx * 62 - 28) * ss, (cy + 118) * ss, (cx + sx * 62 + 28) * ss, (cy + 176) * ss], outline=ink, width=4 * ss)
    # muzzle
    d.ellipse([(cx - 26) * ss, (cy - 80) * ss, (cx + 26) * ss, (cy - 40) * ss], outline=ink, width=3 * ss)
    d.ellipse([(cx - 9) * ss, (cy - 70) * ss, (cx + 9) * ss, (cy - 56) * ss], fill=ink)
    d.arc([(cx - 14) * ss, (cy - 64) * ss, (cx + 14) * ss, (cy - 44) * ss], 20, 160, fill=ink, width=2 * ss)
    # body
    d.ellipse([(cx - 76) * ss, (cy - 30) * ss, (cx + 76) * ss, (cy + 140) * ss], outline=ink, width=4 * ss)
    d.ellipse([(cx - 40) * ss, (cy + 16) * ss, (cx + 40) * ss, (cy + 120) * ss], outline=light, width=2 * ss)
    # bow tie
    d.polygon([((cx - 36) * ss, (cy - 22) * ss), ((cx - 4) * ss, (cy - 6) * ss), ((cx - 36) * ss, (cy + 10) * ss)], outline=ink, width=3 * ss)
    d.polygon([((cx + 36) * ss, (cy - 22) * ss), ((cx + 4) * ss, (cy - 6) * ss), ((cx + 36) * ss, (cy + 10) * ss)], outline=ink, width=3 * ss)
    d.ellipse([(cx - 9) * ss, (cy - 15) * ss, (cx + 9) * ss, (cy + 3) * ss], outline=ink, width=3 * ss)
    bp_dim(d, ss, 60, 330, 420, 330, light)
    bp_dim(d, ss, 60, 50, 60, 330, light)


def draw_train(d, ss, ink, light, w, h):
    # track
    d.line([(50 * ss, 300 * ss), (460 * ss, 300 * ss)], fill=ink, width=4 * ss)
    for x in range(60, 460, 26):
        d.line([(x * ss, 294 * ss), (x * ss, 318 * ss)], fill=ink, width=3 * ss)
    # boiler
    d.rounded_rectangle([150 * ss, 150 * ss, 320 * ss, 250 * ss], radius=16 * ss, outline=ink, width=4 * ss)
    # cab
    d.rectangle([90 * ss, 110 * ss, 170 * ss, 250 * ss], outline=ink, width=4 * ss)
    d.rectangle([104 * ss, 126 * ss, 156 * ss, 176 * ss], outline=ink, width=3 * ss)
    # roof
    d.polygon([(78 * ss, 110 * ss), (182 * ss, 110 * ss), (170 * ss, 92 * ss), (90 * ss, 92 * ss)], outline=ink, width=4 * ss)
    # chimney
    d.rectangle([250 * ss, 96 * ss, 286 * ss, 152 * ss], outline=ink, width=4 * ss)
    d.rectangle([240 * ss, 86 * ss, 296 * ss, 104 * ss], outline=ink, width=4 * ss)
    # dome
    d.arc([300 * ss, 122 * ss, 344 * ss, 166 * ss], 180, 360, fill=ink, width=4 * ss)
    # cowcatcher
    d.polygon([(320 * ss, 250 * ss), (360 * ss, 250 * ss), (380 * ss, 284 * ss), (320 * ss, 284 * ss)], outline=ink, width=4 * ss)
    # wheels
    for wx, wr in ((130, 34), (226, 30), (296, 26)):
        d.ellipse([(wx - wr) * ss, (270 - wr) * ss, (wx + wr) * ss, (270 + wr) * ss], outline=ink, width=4 * ss)
        d.ellipse([(wx - 6) * ss, (264) * ss, (wx + 6) * ss, (276) * ss], fill=ink)
    # carriage
    d.rectangle([390 * ss, 170 * ss, 470 * ss, 250 * ss], outline=ink, width=4 * ss)
    for wx in (414, 446):
        d.ellipse([(wx - 22) * ss, (248) * ss, (wx + 22) * ss, (292) * ss], outline=ink, width=3 * ss)
    # steam
    for i, (sx, sy, r) in enumerate(((268, 70, 14), (252, 48, 18), (282, 30, 12))):
        d.ellipse([(sx - r) * ss, (sy - r) * ss, (sx + r) * ss, (sy + r) * ss], outline=light, width=2 * ss)
    bp_dim(d, ss, 80, 340, 470, 340, light)
    bp_dim(d, ss, 60, 90, 60, 320, light)


def draw_puppet(d, ss, ink, light, w, h):
    cx, cy = 240, 190
    # control bar
    d.line([(170 * ss, 60 * ss), (310 * ss, 60 * ss)], fill=ink, width=5 * ss)
    d.line([(240 * ss, 40 * ss), (240 * ss, 78 * ss)], fill=ink, width=4 * ss)
    # strings
    for (x1, y1, x2, y2) in ((176, 62, 196, 150), (304, 62, 284, 150), (240, 78, 240, 132),
                              (196, 150, 150, 250), (284, 150, 330, 250), (206, 236, 190, 330), (274, 236, 290, 330)):
        d.line([(x1 * ss, y1 * ss), (x2 * ss, y2 * ss)], fill=light, width=1 * ss)
    # head
    d.ellipse([(cx - 34) * ss, (cy - 78) * ss, (cx + 34) * ss, (cy - 10) * ss], outline=ink, width=4 * ss)
    d.ellipse([(cx - 16) * ss, (cy - 52) * ss, (cx - 8) * ss, (cy - 44) * ss], fill=ink)
    d.ellipse([(cx + 8) * ss, (cy - 52) * ss, (cx + 16) * ss, (cy - 44) * ss], fill=ink)
    d.arc([(cx - 12) * ss, (cy - 40) * ss, (cx + 12) * ss, (cy - 22) * ss], 20, 160, fill=ink, width=2 * ss)
    # hat
    d.polygon([(cx - 30) * ss, (cy - 76) * ss, (cx) * ss, (cy - 132) * ss, (cx + 30) * ss, (cy - 76) * ss], outline=ink, width=4 * ss)
    d.ellipse([(cx - 44) * ss, (cy - 86) * ss, (cx + 44) * ss, (cy - 66) * ss], outline=ink, width=3 * ss)
    # torso
    d.polygon([(cx - 34) * ss, (cy - 6) * ss, (cx + 34) * ss, (cy - 6) * ss, (cx + 44) * ss, (cy + 84) * ss, (cx - 44) * ss, (cy + 84) * ss], outline=ink, width=4 * ss)
    # arms
    d.line([(cx - 34 * 1.0) * ss, (cy + 8) * ss, (cx - 86) * ss, (cy + 36) * ss, (cx - 98) * ss, (cy + 74) * ss], fill=ink, width=4 * ss, joint="curve")
    d.line([(cx + 34) * ss, (cy + 8) * ss, (cx + 86) * ss, (cy + 36) * ss, (cx + 98) * ss, (cy + 74) * ss], fill=ink, width=4 * ss, joint="curve")
    # legs
    d.line([(cx - 18) * ss, (cy + 84) * ss, (cx - 26) * ss, (cy + 150) * ss], fill=ink, width=4 * ss)
    d.line([(cx + 18) * ss, (cy + 84) * ss, (cx + 26) * ss, (cy + 150) * ss], fill=ink, width=4 * ss)
    # bells on hat
    for bx, by in ((cx - 30, cy - 76), (cx, cy - 132), (cx + 30, cy - 76)):
        d.ellipse([(bx - 6) * ss, (by - 6) * ss, (bx + 6) * ss, (by + 6) * ss], outline=ink, width=2 * ss)
    bp_dim(d, ss, 90, 352, 390, 352, light)
    bp_dim(d, ss, 440, 60, 440, 340, light)


def make_blueprints():
    blueprint("blueprint_horse.png", "ROCKING HORSE", draw_horse, 1)
    blueprint("blueprint_bear.png", "TEDDY BEAR", draw_bear, 2)
    blueprint("blueprint_train.png", "STEAM ENGINE", draw_train, 3)
    blueprint("blueprint_puppet.png", "MARIONETTE", draw_puppet, 4)


# ---------------------------------------------------------------------------
# Puppet theatre backdrop
# ---------------------------------------------------------------------------

def make_backdrop():
    w, h = 1024, 512
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / (w - 1)
    v = yy / (h - 1)
    top = hexrgb("#161E40")
    mid = hexrgb("#3D3468")
    hor = hexrgb("#C57B80")
    arr = np.zeros((h, w, 3), dtype=np.float32)
    t = smoothstep(0.0, 0.62, v)
    arr[:] = top[None, None, :] * (1 - t[..., None]) + mid[None, None, :] * t[..., None]
    t2 = smoothstep(0.45, 0.85, v)
    arr = arr * (1 - t2[..., None]) + hor[None, None, :] * t2[..., None]
    # moon
    mx, my, mr = w * 0.72, h * 0.30, 62
    dist = np.sqrt((xx - mx) ** 2 + (yy - my) ** 2)
    glow = np.exp(-(dist / (mr * 4.5)) ** 2)
    arr = arr + np.array([1.0, 0.86, 0.62])[None, None, :] * glow[..., None] * 0.5
    moon = smoothstep(mr + 2, mr - 2, dist)
    arr = arr * (1 - moon[..., None]) + hexrgb("#FFF0C8")[None, None, :] * moon[..., None]
    arr = arr * (1 - 0.12 * smoothstep(mr - 10, mr, dist)[..., None] * moon[..., None])
    # stars
    rng = random.Random(42)
    for _ in range(220):
        sx = rng.randint(0, w - 1)
        sy = rng.randint(0, int(h * 0.6))
        b = rng.uniform(0.35, 1.0)
        r = rng.choice([1, 1, 1, 2])
        arr[max(0, sy - r):sy + r + 1, max(0, sx - r):sx + r + 1] += np.array([1.0, 0.95, 0.8]) * b * 0.8
    # clouds
    cn = fractal_noise((h, w), 900, base_cells=5, octaves=4)
    cloud = smoothstep(0.56, 0.76, cn) * smoothstep(0.12, 0.35, v) * (1 - smoothstep(0.55, 0.72, v))
    arr = arr * (1 - 0.5 * cloud[..., None]) + hexrgb("#6F6396")[None, None, :] * 0.5 * cloud[..., None]
    # hills
    def hill(base_y, amp, freq, phase, color):
        curve = base_y + np.sin(u * freq + phase) * amp + np.sin(u * freq * 2.3 + phase * 1.7) * amp * 0.35
        mask = smoothstep(curve - 2 / h, curve + 2 / h, v)
        return mask, curve
    m1, _ = hill(0.66, 0.05, 4.2, 0.4, 0)
    arr = arr * (1 - m1[..., None]) + hexrgb("#2A4D63")[None, None, :] * m1[..., None]
    m2, _ = hill(0.75, 0.045, 3.1, 2.1, 0)
    arr = arr * (1 - m2[..., None]) + hexrgb("#234B4D")[None, None, :] * m2[..., None]
    m3, _ = hill(0.86, 0.035, 2.4, 4.0, 0)
    arr = arr * (1 - m3[..., None]) + hexrgb("#2F6650")[None, None, :] * m3[..., None]

    # castle on the mid hill
    ss = 2
    overlay = Image.new("RGBA", (w * ss, h * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(overlay)
    base_y = int(h * 0.72)
    cx = int(w * 0.36)
    wall = (226, 206, 170, 255)
    wall_shade = (176, 156, 134, 255)
    roof = (168, 58, 62, 255)
    roof2 = (44, 98, 104, 255)
    win = (255, 214, 110, 255)

    def tower(x, w_, top_y, body_col, roof_col, roof_h):
        d.rectangle([(x - w_ // 2) * ss, top_y * ss, (x + w_ // 2) * ss, base_y * ss], fill=body_col)
        d.rectangle([(x + w_ // 2 - 8) * ss, top_y * ss, (x + w_ // 2) * ss, base_y * ss], fill=wall_shade)
        d.polygon([((x - w_ // 2 - 8) * ss, top_y * ss), ((x + w_ // 2 + 8) * ss, top_y * ss), (x * ss, (top_y - roof_h) * ss)], fill=roof_col)
        d.line([(x * ss, (top_y - roof_h) * ss), (x * ss, (top_y - roof_h - 26) * ss)], fill=wall, width=3 * ss)
        d.polygon([(x * ss, (top_y - roof_h - 26) * ss), ((x + 26) * ss, (top_y - roof_h - 16) * ss), (x * ss, (top_y - roof_h - 6) * ss)], fill=win)
        # lit windows
        for wy in range(top_y + 26, base_y - 20, 44):
            d.rounded_rectangle([(x - 6) * ss, wy * ss, (x + 6) * ss, (wy + 18) * ss], radius=6 * ss, fill=win)

    # main keep
    d.rectangle([(cx - 72) * ss, (base_y - 150) * ss, (cx + 72) * ss, base_y * ss], fill=wall)
    d.rectangle([(cx + 40) * ss, (base_y - 150) * ss, (cx + 72) * ss, base_y * ss], fill=wall_shade)
    for i in range(5):
        bx = cx - 72 + i * 30
        d.rectangle([bx * ss, (base_y - 166) * ss, (bx + 16) * ss, (base_y - 146) * ss], fill=wall)
    # keep roof
    d.polygon([((cx - 78) * ss, (base_y - 162) * ss), ((cx + 78) * ss, (base_y - 162) * ss), (cx * ss, (base_y - 250) * ss)], fill=roof2)
    # keep door + windows
    d.rounded_rectangle([(cx - 16) * ss, (base_y - 54) * ss, (cx + 16) * ss, base_y * ss], radius=12 * ss, fill=(74, 48, 40, 255))
    for wx in (cx - 40, cx + 22):
        for wy in (base_y - 120, base_y - 86):
            d.rounded_rectangle([wx * ss, wy * ss, (wx + 16) * ss, (wy + 22) * ss], radius=8 * ss, fill=win)
    tower(cx - 92, 44, base_y - 104, wall, roof, 70)
    tower(cx + 94, 48, base_y - 124, wall, roof, 82)
    tower(cx + 40, 34, base_y - 90, wall, roof2, 54)
    # tiny distant turrets
    tower(int(w * 0.13), 30, base_y - 62, (196, 180, 156, 235), roof2, 46)
    # ground shadow under castle
    d.ellipse([(cx - 170) * ss, (base_y - 10) * ss, (cx + 170) * ss, (base_y + 24) * ss], fill=(24, 50, 46, 150))
    # trees
    for tx, th in ((w * 0.58, 56), (w * 0.63, 74), (w * 0.68, 48), (w * 0.10, 64), (w * 0.88, 70), (w * 0.82, 50)):
        ty = int(base_y + 24)
        d.rectangle([(tx - 4) * ss, (ty - th * 0.3) * ss, (tx + 4) * ss, ty * ss], fill=(74, 54, 42, 255))
        for k, rr in enumerate((th * 0.5, th * 0.4, th * 0.3)):
            d.ellipse([(tx - rr) * ss, (ty - th * (0.35 + k * 0.22) - rr) * ss, (tx + rr) * ss, (ty - th * (0.35 + k * 0.22) + rr) * ss], fill=(46, 96, 74, 255))
    overlay = overlay.resize((w, h), Image.LANCZOS)
    arr = paste_rgba(arr, overlay)
    # painterly vignette and texture
    vig = np.clip(1.0 - (((u - 0.5) * 1.25) ** 2 + ((v - 0.5) * 1.1) ** 2) * 0.55, 0.55, 1.0)
    arr = arr * vig[..., None]
    arr = soft_shade(arr, fractal_noise((h, w), 55, base_cells=48, octaves=2), 0.035)
    save_rgb(arr, "puppet_backdrop.png")


# ---------------------------------------------------------------------------
# Signs
# ---------------------------------------------------------------------------

def sign_board(name, text, w, h, bg, fg, accent, font_name, seed, star_deco=True):
    arr = np.zeros((h, w, 3), dtype=np.float32)
    arr[:] = hexrgb(bg)
    n = fractal_noise(max(w, h), seed, base_cells=6, octaves=3)[:h, :w]
    # wood grain streaks along x
    grain = np.sin(np.linspace(0, 22, w))[None, :] * 0.02 + (n - 0.5) * 0.09
    arr = arr * (1 + grain[..., None])
    ss = 2
    overlay = Image.new("RGBA", (w * ss, h * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(overlay)
    ac = rgb255(hexrgb(accent))
    d.rounded_rectangle([10 * ss, 10 * ss, (w - 10) * ss, (h - 10) * ss], radius=18 * ss, outline=ac + (235,), width=5 * ss)
    d.rounded_rectangle([22 * ss, 22 * ss, (w - 22) * ss, (h - 22) * ss], radius=12 * ss, outline=ac + (120,), width=2 * ss)
    fsize = int(h * 0.52)
    f = font(font_name, fsize * ss)
    # fit text
    while True:
        bbox = d.textbbox((0, 0), text, font=f)
        if bbox[2] - bbox[0] <= (w - 130) * ss or fsize < 20:
            break
        fsize -= 2
        f = font(font_name, fsize * ss)
    d.text((w * ss // 2, h * ss // 2 - 2 * ss), text, font=f, fill=rgb255(hexrgb(fg)) + (255,), anchor="mm",
           stroke_width=2 * ss, stroke_fill=(40, 26, 18, 120))
    if star_deco:
        for sx in (58, w - 58):
            draw_sparkle(d, sx * ss, h * ss // 2, 17 * ss, ac + (230,))
    overlay = overlay.resize((w, h), Image.LANCZOS)
    arr = paste_rgba(arr, overlay)
    save_rgb(arr, name)


def make_signs():
    sign_board("sign_workshop.png", "TOYMAKER'S WORKSHOP", 1024, 256, "#264E4C", "#F5E7C8", "#E0A63A", "LuckiestGuy-Regular.ttf", 5)
    sign_board("sign_theatre.png", "THE TOY THEATRE", 768, 192, "#5E1F26", "#F7E7C4", "#E0A63A", "LuckiestGuy-Regular.ttf", 6)
    sign_board("sign_paint.png", "PAINT & GLUE", 512, 128, "#2F6461", "#F5E8CE", "#E8B65A", "LilitaOne-Regular.ttf", 7)
    sign_board("sign_trains.png", "TRAIN HALL", 512, 128, "#2F4F80", "#F5E8CE", "#E0A63A", "LilitaOne-Regular.ttf", 8)
    sign_board("sign_puppets.png", "PUPPET ATELIER", 512, 128, "#7C4E75", "#F5E8CE", "#E8B65A", "LilitaOne-Regular.ttf", 9)
    sign_board("sign_packing.png", "PACKING ROOM", 512, 128, "#8C5A3C", "#F5E8CE", "#E8B65A", "LilitaOne-Regular.ttf", 10)
    sign_board("sign_workbenches.png", "THE WORKBENCHES", 512, 128, "#2F6461", "#F5E8CE", "#E0A63A", "LilitaOne-Regular.ttf", 12)


# ---------------------------------------------------------------------------
# Paint splat decals
# ---------------------------------------------------------------------------

def make_splats():
    size = 512
    img = Image.new("RGBA", (size * 2, size * 2), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    rng = random.Random(31)
    colors = ["#C95845", "#2F8B86", "#E0A63A", "#3E6DA8", "#8B5A8E", "#E07A3A"]
    spots = [(120, 130, 52), (370, 110, 40), (250, 280, 64), (410, 350, 44), (110, 390, 40), (300, 430, 30)]
    for i, (cx, cy, r) in enumerate(spots):
        col = colors[i % len(colors)]
        # main blob: cluster of ellipses
        for k in range(7):
            ox = rng.randint(-r // 2, r // 2)
            oy = rng.randint(-r // 2, r // 2)
            rr = rng.randint(r // 2, r)
            d.ellipse([(cx + ox - rr) * 2, (cy + oy - rr) * 2, (cx + ox + rr) * 2, (cy + oy + rr) * 2], fill=col)
        # satellites and streaks
        for k in range(18):
            a = rng.uniform(0, math.tau)
            dist = rng.uniform(r * 1.0, r * 2.1)
            sr = rng.uniform(2, r * 0.22)
            sx = cx + math.cos(a) * dist
            sy = cy + math.sin(a) * dist
            d.ellipse([(sx - sr) * 2, (sy - sr) * 2, (sx + sr) * 2, (sy + sr) * 2], fill=col)
    img = img.resize((size, size), Image.LANCZOS)
    arr = np.asarray(img, dtype=np.float32) / 255.0
    save_rgba(arr, "paint_splats.png")


# ---------------------------------------------------------------------------
# Soft paper lantern pattern / star lantern
# ---------------------------------------------------------------------------

def make_lantern_pattern():
    size = 256
    arr = np.zeros((size, size, 3), dtype=np.float32)
    arr[:] = hexrgb("#F6E3B4")
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    u, v = xx / size, yy / size
    # subtle ribs and warm gradient
    arr = arr * (0.9 + 0.14 * np.sin(v * math.pi))[..., None]
    # scattered tiny stars
    ss = 2
    overlay = Image.new("RGBA", (size * ss, size * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(overlay)
    rng = random.Random(9)
    for _ in range(26):
        cx = rng.uniform(0, size)
        cy = rng.uniform(0, size)
        r = rng.uniform(4, 9)
        draw_sparkle(d, cx * ss, cy * ss, r * ss, (214, 138, 66, 150))
    overlay = overlay.resize((size, size), Image.LANCZOS)
    arr = paste_rgba(arr, overlay)
    save_rgb(arr, "lantern_paper.png")


# ---------------------------------------------------------------------------
# Easel painting and soft sun patch
# ---------------------------------------------------------------------------

def make_easel_painting():
    w, h = 512, 640
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / (w - 1)
    v = yy / (h - 1)
    arr = np.zeros((h, w, 3), dtype=np.float32)
    # sky
    t = smoothstep(0.0, 0.7, v)
    arr[:] = hexrgb("#8FC8EA")[None, None, :] * (1 - t[..., None]) + hexrgb("#FFE6BC")[None, None, :] * t[..., None]
    # sun
    sx, sy = w * 0.78, h * 0.2
    d = np.sqrt((xx - sx) ** 2 + (yy - sy) ** 2)
    arr = arr + np.array([1.0, 0.86, 0.5])[None, None, :] * np.exp(-(d / 110) ** 2)[..., None] * 0.4
    arr = arr * (1 - smoothstep(42, 38, d)[..., None]) + hexrgb("#FFE08A")[None, None, :] * smoothstep(42, 38, d)[..., None]
    # rainbow arcs
    colors = ["#C4473A", "#E08A3A", "#E0C04A", "#4E9B5A", "#3E6DA8", "#7C4E75"]
    cx, cy = w * 0.5, h * 0.66
    rad = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)
    for i, c in enumerate(colors):
        r0 = 190 - i * 17
        mask = smoothstep(r0 + 8.5, r0 + 6, rad) * smoothstep(r0 - 8.5, r0 - 6, rad)
        mask = mask * (yy < cy + 8)
        arr = arr * (1 - 0.82 * mask[..., None]) + hexrgb(c)[None, None, :] * 0.82 * mask[..., None]
    # hills
    for base, amp, freq, phase, col in ((0.72, 0.05, 3.2, 0.4, "#5C9A64"), (0.82, 0.045, 2.4, 2.2, "#3F7C58"), (0.92, 0.03, 1.8, 4.0, "#2F6650")):
        curve = base + np.sin(u * freq + phase) * amp + np.sin(u * freq * 2.1 + phase) * amp * 0.35
        mask = smoothstep(curve - 2 / h, curve + 2 / h, v)
        arr = arr * (1 - mask[..., None]) + hexrgb(col)[None, None, :] * mask[..., None]
    # clouds
    cn = fractal_noise((h, w), 22, base_cells=4, octaves=4)
    cloud = smoothstep(0.54, 0.7, cn) * (1 - smoothstep(0.55, 0.75, v))
    arr = arr * (1 - 0.8 * cloud[..., None]) + hexrgb("#FFF6E4")[None, None, :] * 0.8 * cloud[..., None]
    # a little red kite and stars
    ss = 2
    overlay = Image.new("RGBA", (w * ss, h * ss), (0, 0, 0, 0))
    dr = ImageDraw.Draw(overlay)
    kx, ky = w * 0.25, h * 0.28
    dr.polygon([(kx * ss, (ky - 38) * ss), ((kx + 30) * ss, ky * ss), (kx * ss, (ky + 44) * ss), ((kx - 30) * ss, ky * ss)], fill=(196, 71, 58, 255))
    dr.line([(kx * ss, (ky - 38) * ss), (kx * ss, (ky + 44) * ss)], fill=(247, 236, 214, 255), width=3 * ss)
    dr.line([((kx - 30) * ss, ky * ss), ((kx + 30) * ss, ky * ss)], fill=(247, 236, 214, 255), width=3 * ss)
    tail = [(kx, ky + 44), (kx - 16, ky + 76), (kx + 8, ky + 102), (kx - 10, ky + 132)]
    for i in range(len(tail) - 1):
        dr.line([(tail[i][0] * ss, tail[i][1] * ss), (tail[i + 1][0] * ss, tail[i + 1][1] * ss)], fill=(247, 236, 214, 255), width=2 * ss)
    for tx, ty, col in ((tail[1][0], tail[1][1], (224, 166, 58)), (tail[2][0], tail[2][1], (47, 139, 134)), (tail[3][0], tail[3][1], (224, 166, 58))):
        dr.polygon([((tx - 9) * ss, (ty - 6) * ss), ((tx + 9) * ss, (ty - 6) * ss), (tx * ss, (ty + 6) * ss)], fill=col + (255,))
    # paint texture
    overlay = overlay.resize((w, h), Image.LANCZOS)
    arr = paste_rgba(arr, overlay)
    arr = soft_shade(arr, fractal_noise((h, w), 33, base_cells=24, octaves=3), 0.05)
    # canvas border
    b = 16
    arr[:b] = arr[:b] * 0.94
    arr[-b:] = arr[-b:] * 0.94
    arr[:, :b] = arr[:, :b] * 0.94
    arr[:, -b:] = arr[:, -b:] * 0.94
    save_rgb(arr, "easel_painting.png")


def make_sun_patch():
    size = 256
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    u = xx / (size - 1)
    v = yy / (size - 1)
    edge = smoothstep(0.0, 0.22, u) * smoothstep(0.0, 0.22, 1 - u) * smoothstep(0.0, 0.22, v) * smoothstep(0.0, 0.22, 1 - v)
    noise = fractal_noise(size, 8, base_cells=6, octaves=3)
    alpha = edge * (0.72 + 0.28 * noise)
    arr = np.zeros((size, size, 4), dtype=np.float32)
    arr[..., 0] = 1.0
    arr[..., 1] = 0.9
    arr[..., 2] = 0.72
    arr[..., 3] = alpha
    save_rgba(arr, "sun_patch.png")


def main():
    os.makedirs(OUT, exist_ok=True)
    make_quilts()
    make_beadboard()
    make_ceiling_planks()
    make_wallpaper()
    make_sky()
    make_giftwrap()
    make_blueprints()
    make_backdrop()
    make_signs()
    make_splats()
    make_lantern_pattern()
    make_easel_painting()
    make_sun_patch()


if __name__ == "__main__":
    main()
