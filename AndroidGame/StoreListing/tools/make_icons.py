#!/usr/bin/env python3
"""Builds the Chroma Hide launcher icons and Google Play graphics from the master artwork.

Input : StoreListing/source/icon-source-1024.jpg   (1024x1024, rounded corners baked in as black)
Output: ChromaHide/Assets/ChromaHide/Icons/*.png    adaptive background/foreground layers
        StoreListing/icon-512.png                   Play Console app icon (full-bleed square)
        StoreListing/feature-graphic-1024x500.png   Play Console feature graphic

Only Pillow is required:  python3 StoreListing/tools/make_icons.py
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageEnhance, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "StoreListing" / "source" / "icon-source-1024.jpg"
STORE = ROOT / "StoreListing"
ICONS = ROOT / "ChromaHide" / "Assets" / "ChromaHide" / "Icons"
FONTS = ROOT / "ChromaHide" / "Assets" / "Resources" / "Fonts"

# Square crop of the master art as (centre x, centre y, side) in source pixels. The source carries
# black rounded corners, so every crop below stays clear of them (a launcher mask adds its own).
ICON_CROP = (550, 472, 790)
BANNER_BOX = (40, 105, 984, 566)

ADAPTIVE_SIZES = (432, 324, 216, 162, 108, 81)

source = Image.open(SRC).convert("RGB")


def crop_square(spec):
    cx, cy, side = spec
    x0, y0 = round(cx - side / 2), round(cy - side / 2)
    return source.crop((x0, y0, x0 + side, y0 + side))


def sharpen(image, amount=50):
    return image.filter(ImageFilter.UnsharpMask(radius=0.9, percent=amount, threshold=2))


def scaled(image, size, sharp=True):
    out = image.resize((size, size), Image.LANCZOS)
    return sharpen(out) if sharp and size < image.width else out


def mirror_pad(image, pad):
    w, h = image.size
    out = Image.new("RGB", (w + 2 * pad, h + 2 * pad))
    out.paste(image, (pad, pad))
    out.paste(image.crop((0, 0, pad, h)).transpose(Image.FLIP_LEFT_RIGHT), (0, pad))
    out.paste(image.crop((w - pad, 0, w, h)).transpose(Image.FLIP_LEFT_RIGHT), (pad + w, pad))
    out.paste(image.crop((0, 0, w, pad)).transpose(Image.FLIP_TOP_BOTTOM), (pad, 0))
    out.paste(image.crop((0, h - pad, w, h)).transpose(Image.FLIP_TOP_BOTTOM), (pad, pad + h))
    out.paste(image.crop((0, 0, pad, pad)).transpose(Image.ROTATE_180), (0, 0))
    out.paste(image.crop((w - pad, 0, w, pad)).transpose(Image.ROTATE_180), (pad + w, 0))
    out.paste(image.crop((0, h - pad, pad, h)).transpose(Image.ROTATE_180), (0, pad + h))
    out.paste(image.crop((w - pad, h - pad, w, h)).transpose(Image.ROTATE_180), (pad + w, pad + h))
    return out


def adaptive_background(master=864, ramp=44):
    """108dp canvas: crisp art in the 72dp window a launcher mask shows. Beyond it the art is mirrored
    and eased into a soft blur, so a launcher that reveals a little more than 72dp shows no seam."""
    window = round(master * 72 / 108)
    pad = (master - window) // 2
    art = crop_square(ICON_CROP).resize((window, window), Image.LANCZOS)
    padded = mirror_pad(art, pad)
    blurred = ImageEnhance.Brightness(padded.filter(ImageFilter.GaussianBlur(master * 0.03))).enhance(0.88)
    mask = Image.new("L", (master, master), 0)
    pixels = mask.load()
    for y in range(master):
        oy = max(pad - y, y - (pad + window - 1), 0)
        for x in range(master):
            ox = max(pad - x, x - (pad + window - 1), 0)
            t = min(1.0, (ox * ox + oy * oy) ** 0.5 / ramp)
            pixels[x, y] = round(255 * t * t * (3 - 2 * t))
    return Image.composite(blurred, padded, mask)


def write_png(image, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path, "PNG", optimize=True)


def build_unity_icons():
    background = adaptive_background()
    for size in ADAPTIVE_SIZES:
        write_png(scaled(background, size).convert("RGBA"), ICONS / f"adaptive_background_{size}.png")
        write_png(Image.new("RGBA", (size, size), (0, 0, 0, 0)), ICONS / f"adaptive_foreground_{size}.png")


def build_play_icon():
    icon = scaled(crop_square(ICON_CROP), 512).convert("RGBA")
    write_png(icon, STORE / "icon-512.png")


# --------------------------------------------------------------------------- feature graphic

LOGO_TOP = [
    ("#FF9BD8", "#FF3FA6", "#B3146F"), ("#FFC36B", "#FF8A1F", "#B94700"), ("#FFF07A", "#FFC400", "#C46A00"),
    ("#9BF8B8", "#2BD968", "#11803C"), ("#8ED8FF", "#2A9BFF", "#0F5DB8"), ("#C7A8FF", "#8B5CFF", "#4A22B8"),
]
LOGO_BOTTOM = [
    ("#7BFFF0", "#19D3C5", "#07857C"), ("#FF9BD8", "#FF3FA6", "#B3146F"),
    ("#FFF07A", "#FFC400", "#C46A00"), ("#FFC36B", "#FF8A1F", "#B94700"),
]
OUTLINE = "#3A1290"


def hex_rgb(value):
    value = value.lstrip("#")
    return tuple(int(value[i:i + 2], 16) for i in (0, 2, 4))


def vertical_gradient(width, height, top, mid, bottom):
    gradient = Image.new("RGB", (width, height))
    pixels = gradient.load()
    top, mid, bottom = hex_rgb(top), hex_rgb(mid), hex_rgb(bottom)
    for y in range(height):
        t = y / max(1, height - 1)
        a, b, k = (top, mid, t / 0.5) if t < 0.5 else (mid, bottom, (t - 0.5) / 0.5)
        color = tuple(round(a[i] + (b[i] - a[i]) * k) for i in range(3))
        for x in range(width):
            pixels[x, y] = color
    return gradient


def draw_logo_row(canvas, text, palette, font, origin, stroke, shadow):
    x, y = origin
    for index, letter in enumerate(text):
        left, top, right, bottom = font.getbbox(letter, stroke_width=stroke)
        width, height = right - left + 2 * stroke, bottom - top + 2 * stroke
        pad = stroke * 2
        tile = Image.new("RGBA", (width + pad * 2, height + pad * 2), (0, 0, 0, 0))
        mask = Image.new("L", tile.size, 0)
        ImageDraw.Draw(mask).text((pad - left + stroke, pad - top + stroke), letter, font=font, fill=255)
        outline = Image.new("L", tile.size, 0)
        ImageDraw.Draw(outline).text((pad - left + stroke, pad - top + stroke), letter, font=font, fill=255,
                                     stroke_width=stroke)
        shadow_layer = Image.new("RGBA", tile.size, (0, 0, 0, 0))
        shadow_layer.paste((12, 4, 48, 150), (0, shadow), outline)
        shadow_layer = shadow_layer.filter(ImageFilter.GaussianBlur(3))
        tile = Image.alpha_composite(tile, shadow_layer)
        tile.paste(hex_rgb(OUTLINE), (0, 0), outline)
        top_c, mid_c, bottom_c = palette[index % len(palette)]
        fill = vertical_gradient(tile.width, tile.height, top_c, mid_c, bottom_c).convert("RGBA")
        tile.paste(fill, (0, 0), mask)
        canvas.alpha_composite(tile, (round(x) - pad, round(y) - pad + (index % 2) * -4))
        x += font.getlength(letter) + stroke


def build_feature_graphic():
    width, height = 1024, 500
    banner = source.crop(BANNER_BOX).resize((width, height), Image.LANCZOS)
    banner = ImageEnhance.Contrast(banner).enhance(1.04)
    canvas = banner.convert("RGBA")

    shade = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    pixels = shade.load()
    for x in range(width):
        t = min(1.0, x / 640)
        alpha = round(232 * (1 - t) ** 1.55)
        for y in range(height):
            pixels[x, y] = (12, 7, 46, alpha)
    canvas = Image.alpha_composite(canvas, shade)

    luckiest = str(FONTS / "LuckiestGuy-Regular.ttf")
    chroma_font = ImageFont.truetype(luckiest, 106)
    hide_font = ImageFont.truetype(luckiest, 142)
    draw_logo_row(canvas, "CHROMA", LOGO_TOP, chroma_font, (46, 72), 7, 7)
    draw_logo_row(canvas, "HIDE", LOGO_BOTTOM, hide_font, (52, 178), 8, 8)

    pill_font = ImageFont.truetype(str(FONTS / "Lato-Black.ttf"), 27)
    text = "PAINT  \u00b7  HIDE  \u00b7  SURVIVE"
    text_width = pill_font.getlength(text)
    pill = Image.new("RGBA", (round(text_width) + 56, 52), (0, 0, 0, 0))
    ImageDraw.Draw(pill).rounded_rectangle((0, 0, pill.width - 1, pill.height - 1), radius=26,
                                           fill=hex_rgb("#FF3FA6") + (255,), outline=hex_rgb(OUTLINE) + (255,),
                                           width=4)
    ImageDraw.Draw(pill).text((28, 8), text, font=pill_font, fill=(255, 255, 255, 255))
    canvas.alpha_composite(pill, (52, 396))

    write_png(canvas.convert("RGB"), STORE / "feature-graphic-1024x500.png")


if __name__ == "__main__":
    build_unity_icons()
    build_play_icon()
    build_feature_graphic()
    print("icons ->", ICONS)
    print("store ->", STORE)
