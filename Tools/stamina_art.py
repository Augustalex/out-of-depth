"""Draws the stamina bar, its icon, and the edges of the view that turn red. Needs Pillow and numpy."""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

IMAGES = Path(__file__).parent.parent / "Assets/Images"
CHALK = (233, 216, 211, 255)
SCALE = 4


def canvas(width, height):
    image = Image.new("RGBA", (width * SCALE, height * SCALE), CHALK[:3] + (0,))
    return image, ImageDraw.Draw(image)


def save(image, name):
    image.resize((image.width // SCALE, image.height // SCALE), Image.LANCZOS).save(IMAGES / name)


def bar_outline(inset):
    """Drawn by hand: a long shape with round ends that isn't quite straight."""
    width, height = 480, 48
    left, right, top, bottom = 7 + inset, width - 7 - inset, 7 + inset, height - 7 - inset
    radius, middle = (bottom - top) / 2, height / 2
    points = [(x, top + 1.1 * np.sin(x * 0.021) + 0.5 * np.sin(x * 0.07 + 1)) for x in np.linspace(left + radius, right - radius, 60)]
    points += [(right - radius + radius * np.cos(a), middle + radius * np.sin(a)) for a in np.linspace(-1.5, 1.5, 24)]
    points += [(x, bottom + 1.2 * np.sin(x * 0.018 + 2)) for x in np.linspace(right - radius, left + radius, 60)]
    points += [(left + radius - radius * np.cos(a), middle - radius * np.sin(a)) for a in np.linspace(-1.5, 1.5, 24)]
    return [(x * SCALE, y * SCALE) for x, y in points]


def line(draw, points, width):
    draw.line(points, fill=CHALK, width=width * SCALE, joint="curve")
    for x, y in (points[0], points[-1]):
        r = width * SCALE / 2
        draw.ellipse((x - r, y - r, x + r, y + r), fill=CHALK)


def stamina_bar():
    back, draw = canvas(480, 48)
    outline = bar_outline(0)
    draw.polygon(outline, fill=(10, 18, 26, 150))
    line(draw, outline + outline[:2], 4)
    save(back, "Icons/stamina_back.png")
    fill, draw = canvas(480, 48)
    draw.polygon(bar_outline(6), fill=(255, 255, 255, 255))
    save(fill, "Icons/stamina_fill.png")


def stamina_icon():
    """A tail that beats, and the water it leaves behind."""
    image, draw = canvas(128, 128)
    tail = [(50, 64), (66, 57), (88, 36), (108, 24), (103, 46), (98, 64), (103, 82), (108, 104), (88, 92), (66, 71), (50, 64)]
    line(draw, [(x * SCALE, y * SCALE) for x, y in tail], 8)
    for y, start, end in ((40, 22, 50), (64, 10, 34), (88, 22, 50)):
        line(draw, [(start * SCALE, y * SCALE), (end * SCALE, y * SCALE)], 8)
    save(image, "Icons/icon_stamina.png")


def pain():
    """Clear in the middle and full at the edges."""
    y, x = np.mgrid[-1:1:144j, -1:1:256j]
    away = (np.abs(x) ** 2.6 + np.abs(y) ** 2.6) ** (1 / 2.6)
    alpha = np.clip((away - 0.62) / 0.55, 0, 1) ** 1.7
    pixels = np.dstack([np.full_like(alpha, 255)] * 3 + [alpha * 255]).astype("uint8")
    Image.fromarray(pixels, "RGBA").save(IMAGES / "Icons/pain.png")


stamina_bar()
stamina_icon()
pain()
