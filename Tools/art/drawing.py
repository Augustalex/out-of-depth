"""A small drawing kit in the style of the game: flat shapes with smooth edges, and dry brush strokes for plants.
Needs numpy and Pillow."""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ART = Path(__file__).parent.parent.parent / "Assets/Images"
SMOOTH = 4  # Drawn this much larger and then shrunk.

# The colours of the original drawings.
BONE = "dcd9b2"
CREAM = "f4e4ab"
CORAL = "cd7161"
SAGE = "babca4"
TEAL = "648c82"
PALE_TEAL = "7ba294"
SKIN = "834a48"
MAROON = "351e1d"
DARK_MAROON = "220b0a"
RUST = "5f3835"
LIP = "c6967d"
SAND = "f3d5a3"
PALE_SAND = "f7e4bb"
CHALK = "e9d8d3"


def rgb(colour):
    return tuple(int(colour[i:i + 2], 16) for i in (0, 2, 4)) if isinstance(colour, str) else tuple(int(c) for c in colour)


def mix(a, b, part):
    a, b = rgb(a), rgb(b)
    return tuple(a[i] + (b[i] - a[i]) * part for i in range(3))


def curve(points, closed=False, steps=14):
    """A smooth line through the points. A point with a third value is a sharp corner."""
    n = len(points)
    place = [np.array(p[:2], float) for p in points]
    sharp = [len(p) > 2 for p in points]
    line = []
    for i in range(n if closed else n - 1):
        j = (i + 1) % n
        p1, p2 = place[i], place[j]
        before = place[i - 1] if (closed or i > 0) else p1
        after = place[(i + 2) % n] if (closed or i + 2 < n) else p2
        out = (p2 - p1) * 0.5 if sharp[i] else (p2 - before) * 0.5
        into = (p2 - p1) * 0.5 if sharp[j] else (after - p1) * 0.5
        # Long tangents next to a short piece would make loops.
        length = np.linalg.norm(p2 - p1)
        for tangent in (out, into):
            size = np.linalg.norm(tangent)
            if size > length * 1.2:
                tangent *= length * 1.2 / size
        t = np.linspace(0, 1, steps, endpoint=False)[:, None]
        line.append((2 * t ** 3 - 3 * t ** 2 + 1) * p1 + (t ** 3 - 2 * t ** 2 + t) * out
                    + (-2 * t ** 3 + 3 * t ** 2) * p2 + (t ** 3 - t ** 2) * into)
    line = np.concatenate(line)
    return line if closed else np.vstack([line, place[-1]])


def ribbon(line, widths):
    """The outline of a line with a width that changes along it."""
    line = np.asarray(line, float)
    along = np.linspace(0, 1, len(line))
    width = np.interp(along, np.linspace(0, 1, len(widths)), widths)
    direction = np.gradient(line, axis=0)
    direction /= np.maximum(np.linalg.norm(direction, axis=1, keepdims=True), 1e-6)
    side = np.stack([-direction[:, 1], direction[:, 0]], axis=1) * width[:, None] / 2
    return np.vstack([line + side, (line - side)[::-1]])


class Canvas:
    def __init__(self, width=500, height=None, seed=1):
        self.size = (width, height or width)
        self.image = Image.new("RGBA", (self.size[0] * SMOOTH, self.size[1] * SMOOTH), (0, 0, 0, 0))
        self.draw = ImageDraw.Draw(self.image)
        self.random = np.random.default_rng(seed)

    def _polygon(self, points, fill):
        self.draw.polygon([(x * SMOOTH, y * SMOOTH) for x, y in points], fill=fill)

    def shape(self, points, colour, outline=None, width=3, smooth=True):
        """A filled shape. Outlines are drawn on top of its edge."""
        line = curve(points, closed=True) if smooth else np.array([p[:2] for p in points], float)
        self._polygon(line, rgb(colour) + (255,))
        if outline:
            self.line(np.vstack([line, line[:1]]), outline, width)
        return line

    def line(self, points, colour, width=3, taper=False):
        points = np.asarray(points, float)
        widths = [width * 0.2, width, width, width * 0.2] if taper else [width, width]
        self._polygon(ribbon(points, widths), rgb(colour) + (255,))
        if not taper:
            for x, y in (points[0], points[-1]):
                self.dot(x, y, width / 2, colour)

    def stroke(self, points, colour, width=3, taper=True):
        self.line(curve(points), colour, width, taper)

    def dot(self, x, y, radius, colour, tall=None):
        tall = tall or radius
        self.draw.ellipse([(x - radius) * SMOOTH, (y - tall) * SMOOTH, (x + radius) * SMOOTH, (y + tall) * SMOOTH],
                          fill=rgb(colour) + (255,))

    def erase(self, points, smooth=True):
        self._polygon(curve(points, closed=True) if smooth else points, (0, 0, 0, 0))

    def only_inside(self, outline, paint):
        """Runs paint(canvas) and keeps only what falls inside the outline."""
        layer = Canvas(*self.size, seed=int(self.random.integers(1 << 30)))
        paint(layer)
        mask = Image.new("L", self.image.size, 0)
        ImageDraw.Draw(mask).polygon([(x * SMOOTH, y * SMOOTH) for x, y in outline], fill=255)
        mask = Image.fromarray(np.minimum(np.array(mask), np.array(layer.image.split()[3])))
        self.image.paste(layer.image, (0, 0), mask)

    def brush(self, points, colour, width, dryness=0.5):
        """A dry brush stroke: thin streaks side by side, some running out of paint before the end."""
        line = curve(points)
        streaks = max(int(width * 1.1), 2)
        colour = np.array(rgb(colour), float)
        for i in range(streaks):
            part = (i + 0.5) / streaks * 2 - 1
            start = self.random.uniform(0, 0.12) * dryness
            end = 1 - self.random.uniform(0, 0.45) ** 2 * dryness * 2 - 0.25 * abs(part) ** 2
            a, b = int(start * len(line)), max(int(end * len(line)), int(start * len(line)) + 3)
            piece = line[a:b]
            if len(piece) < 3:
                continue
            along = np.linspace(start, end, len(piece))
            bulge = np.sin(np.clip(along, 0, 1) ** 0.6 * np.pi) ** 0.7
            direction = np.gradient(piece, axis=0)
            direction /= np.maximum(np.linalg.norm(direction, axis=1, keepdims=True), 1e-6)
            side = np.stack([-direction[:, 1], direction[:, 0]], axis=1)
            piece = piece + side * (part * width / 2 * bulge)[:, None]
            shade = colour * self.random.uniform(0.86, 1.12)
            thick = width / streaks * self.random.uniform(0.9, 1.9)
            self._polygon(ribbon(piece, [thick * 0.4, thick, thick, thick * 0.3]), rgb(np.clip(shade, 0, 255)) + (255,))

    def finished(self):
        """Shrunk to its real size, with colour kept in see-through pixels so that edges don't get dark."""
        pixels = np.array(self.image).astype(np.float32)
        height, width = self.size[1], self.size[0]
        blocks = pixels.reshape(height, SMOOTH, width, SMOOTH, 4)
        alpha = blocks[..., 3:].mean(axis=(1, 3))
        colour = (blocks[..., :3] * blocks[..., 3:]).mean(axis=(1, 3)) / np.maximum(alpha, 1e-3)
        known = alpha[..., 0] > 0.5
        for _ in range(4):
            total, count = np.zeros_like(colour), np.zeros(known.shape, np.float32)
            for axis, step in ((0, 1), (0, -1), (1, 1), (1, -1)):
                near = np.roll(known, step, axis)
                total += np.roll(colour, step, axis) * near[..., None]
                count += near
            fill = ~known & (count > 0)
            colour[fill] = total[fill] / count[fill][:, None]
            known |= fill
        colour[~known] = 0
        return Image.fromarray(np.clip(np.concatenate([colour, alpha], axis=2) + 0.5, 0, 255).astype(np.uint8))

    def save(self, name):
        path = ART / f"{name}.png"
        path.parent.mkdir(parents=True, exist_ok=True)
        self.finished().save(path)
