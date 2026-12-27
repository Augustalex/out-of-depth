"""Draws the tail fin that shows the stamina, whole and bare, and the edges of the view that turn red.
Needs Pillow and numpy."""
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

IMAGES = Path(__file__).parent.parent / "Assets/Images"
# The colours of the fish that shows the health.
CORAL, CORAL_DARK = (205, 113, 97), (168, 82, 74)
SAGE, TEAL, CREAM = (186, 188, 164), (100, 139, 127), (245, 229, 177)
SIZE, SCALE, SAVED_SIZE = 500, 3, 320
ROOT = np.array([250, 384])
RAY_TIPS = [(66, 94), (84, 124), (106, 152), (132, 178), (162, 202), (196, 226),
            (300, 222), (334, 192), (364, 166), (390, 142), (412, 116), (434, 90)]


def smooth(points, is_closed=False, steps=14):
    points = [np.array(point, float) for point in points]
    count, line = len(points), []

    def at(i):
        return points[i % count] if is_closed else points[min(max(i, 0), count - 1)]

    for i in range(count if is_closed else count - 1):
        a, b, c, d = at(i - 1), at(i), at(i + 1), at(i + 2)
        for t in np.arange(steps) / steps:
            line.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return line if is_closed else line + [points[-1]]


class Drawing:
    def __init__(self):
        self.image = Image.new("RGBA", (SIZE * SCALE, SIZE * SCALE))
        self.draw = ImageDraw.Draw(self.image)

    def fill(self, outline, colour):
        self.draw.polygon([(x * SCALE, y * SCALE) for x, y in outline], fill=colour + (255,))

    def stroke(self, points, colour, start, end, middle=None):
        """A line that gets wider or thinner on its way."""
        line = smooth(points)
        left, right = [], []
        for i, point in enumerate(line):
            t = i / (len(line) - 1)
            width = start + (end - start) * t if middle is None else start * (1 - t) ** 2 + middle * 3 * t * (1 - t) + end * t * t
            way = line[min(i + 1, len(line) - 1)] - line[max(i - 1, 0)]
            side = np.array([-way[1], way[0]]) / (np.hypot(*way) + 1e-6) * width / 2
            left.append(point + side)
            right.append(point - side)
        self.fill(left + right[::-1], colour)
        for (x, y), width in ((line[0], start), (line[-1], end)):
            r = width / 2
            self.draw.ellipse([v * SCALE for v in (x - r, y - r, x + r, y + r)], fill=colour + (255,))

    def scribble(self, x, y, width, height, lean, colour, hand):
        """A scale, the way they are drawn on the other fish."""
        points = []
        for i in range(34):
            angle, reach = i / 33 * math.tau * 3.2, .45 + .55 * i / 33
            u = math.cos(angle) * width * reach + hand.uniform(-1, 1)
            v = math.sin(angle) * height * reach + hand.uniform(-1, 1)
            points.append((x + u * math.cos(lean) - v * math.sin(lean), y + u * math.sin(lean) + v * math.cos(lean)))
        self.stroke(points, colour, 2.6, 2.6)

    def fill_inside(self, outline, draw):
        """Keeps what draw does within a shape."""
        inner, mask = Drawing(), Image.new("L", self.image.size)
        draw(inner)
        ImageDraw.Draw(mask).polygon([(x * SCALE, y * SCALE) for x, y in outline], fill=255)
        self.image.paste(inner.image, (0, 0), Image.fromarray(np.minimum(np.array(mask), np.array(inner.image)[..., 3])))

    def save(self, name):
        path = IMAGES / name
        path.parent.mkdir(exist_ok=True)
        self.image.resize((SAVED_SIZE, SAVED_SIZE), Image.LANCZOS).save(path)


def ray(x, y):
    side, away = -1 if x < ROOT[0] else 1, abs(x - ROOT[0])
    return [(250 + side * (5 + away * .12), 384), (250 + side * (12 + away * .62), 384 - (384 - y) * .5), (x, y)]


def whole_tail():
    tail, hand = Drawing(), random.Random(4)
    fin = smooth([(226, 392), (176, 348), (104, 280), (56, 190), (48, 92), (62, 70), (112, 92), (168, 140), (212, 190)])
    fin += smooth([(248, 226), (284, 184), (330, 130), (392, 84), (436, 66), (450, 88), (440, 190), (392, 284), (322, 352), (274, 392)])
    stem = smooth([(214, 372), (214, 404), (200, 440), (210, 456), (250, 464), (290, 456), (300, 440), (286, 404), (286, 372), (250, 350)], True)
    scales = [(236, 376, 12, 6), (266, 380, 11, 6), (248, 402, 14, 6), (228, 424, 10, 5), (272, 426, 12, 6), (248, 446, 12, 5), (214, 444, 8, 4)]

    def rays(inner):
        for x, y in RAY_TIPS:
            inner.stroke(ray(x + (250 - x) * .1, y + (384 - y) * .12), CORAL_DARK, 6, 1.6)

    tail.fill(fin, CORAL)
    tail.fill_inside(fin, rays)
    tail.fill(stem, SAGE)
    tail.fill_inside(stem, lambda inner: [inner.scribble(*scale, -.15, TEAL, hand) for scale in scales])
    tail.save("Stamina/ui_tail_whole.png")


def bare_tail():
    bones = Drawing()
    for x, y in RAY_TIPS:
        bones.stroke(ray(x, y), CREAM, 11, 4)
    bones.fill(smooth([(250, 352), (286, 366), (280, 398), (250, 410), (220, 398), (214, 366)], True), CREAM)
    bones.stroke([(250, 400), (248, 430), (251, 462)], CREAM, 13, 9)
    for y, width in ((430, 34), (452, 28)):
        bones.stroke([(250 - width, y + 8), (250, y - 4), (250 + width, y + 8)], CREAM, 4, 4, 9)
    bones.save("Stamina/ui_tail_bone.png")


def pain():
    """Clear in the middle and full at the edges."""
    y, x = np.mgrid[-1:1:144j, -1:1:256j]
    away = (np.abs(x) ** 2.6 + np.abs(y) ** 2.6) ** (1 / 2.6)
    alpha = np.clip((away - 0.62) / 0.55, 0, 1) ** 1.7
    pixels = np.dstack([np.full_like(alpha, 255)] * 3 + [alpha * 255]).astype("uint8")
    Image.fromarray(pixels, "RGBA").save(IMAGES / "Icons/pain.png")


whole_tail()
bare_tail()
pain()
