"""Draws a level from Assets/Levels as a picture, to try out changes without starting Unity. The small bumps
differ from the game's, everything else is the same. Needs numpy and Pillow.

    python3 Tools/preview_level.py Assets/Levels/1_shelf.txt out.png
"""
import sys

import numpy as np
from PIL import Image, ImageDraw


def smooth_max(a, b, blend=7.0):
    mix = np.clip(0.5 + 0.5 * (a - b) / blend, 0, 1)
    return b + (a - b) * mix + blend * mix * (1 - mix)


def capsule(p, a, b, radius):
    path = b - a
    along = np.clip(((p - a) @ path) / max(path @ path, 0.01), 0, 1)
    return radius - np.linalg.norm(p - a - along[..., None] * path, axis=-1)


def ellipse(p, centre, radii):
    offset = p - centre
    scaled = np.linalg.norm(offset / radii, axis=-1)
    slope = np.linalg.norm(offset / radii ** 2, axis=-1)
    return np.where(scaled < 0.01, radii.min(), scaled * (1 - scaled) / np.maximum(slope, 1e-4))


def box(p, low, high):
    outside = np.abs(p - (low + high) / 2) - (high - low) / 2
    return -(np.linalg.norm(np.maximum(outside, 0), axis=-1) + np.minimum(outside.max(axis=-1), 0))


def main():
    size, opens, rocks, things, surface = (400, 200), [], [], [], 1e9
    for line in open(sys.argv[1]):
        words = line.split("#")[0].split()
        if not words:
            continue
        kind, rest = words[0], words[1:]
        numbers = lambda: np.array([float(w) for w in rest])
        if kind == "size":
            size = tuple(int(float(w)) for w in rest)
        elif kind == "surface":
            surface = float(rest[0])
        elif kind in ("room", "rock"):
            (opens if kind == "room" else rocks).append((ellipse, numbers()[:2], numbers()[2:]))
        elif kind == "box":
            opens.append((box, numbers()[:2], numbers()[2:]))
        elif kind in ("tunnel", "wall"):
            n = numbers()
            for i in range(1, len(n) - 3, 2):
                (opens if kind == "tunnel" else rocks).append((capsule, n[i:i + 2], n[i + 2:i + 4], n[0] / 2))
        elif kind not in ("name", "subtitle", "sun", "water", "stone", "seed", "music", "flora", "roughness"):
            things.append((kind, float(rest[0]), float(rest[1]), " ".join(rest[2:])))
    grid = np.stack(np.meshgrid(np.arange(size[0]), np.arange(size[1])), axis=-1).astype(float)
    open_ = np.full(grid.shape[:2], -40.0)
    for shape, *values in opens:
        open_ = smooth_max(open_, shape(grid, *values))
    for shape, *values in rocks:
        open_ = -smooth_max(-open_, shape(grid, *values))
    zoom = 2
    picture = np.where((open_ > 0)[..., None], (40, 95, 120), (22, 30, 34)).astype(np.uint8)
    picture[(grid[..., 1] > surface)] = (10, 10, 10)
    image = Image.fromarray(picture[::-1]).resize((size[0] * zoom, size[1] * zoom))
    draw = ImageDraw.Draw(image)
    colours = dict(camp="red", raiders="red", boss="magenta", big="orange", pasture="lime", home="yellow", exit="cyan", start="cyan")
    for kind, x, y, more in things:
        colour = colours.get(kind, "white")
        at = (x * zoom, (size[1] - y) * zoom)
        draw.ellipse([at[0] - 2, at[1] - 2, at[0] + 2, at[1] + 2], fill=colour)
        draw.text((at[0] + 4, at[1] - 5), f"{kind} {more}" if kind in ("camp", "boss", "stone") else (more.split() or [kind])[0], fill=colour)
    image.save(sys.argv[2])


main()
