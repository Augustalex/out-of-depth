"""Makes a seamless texture of brush strokes from the painted rocks, for the walls of the caves.
Red is the paint, green a normal's x, blue its y. Needs numpy and Pillow.

    python3 Tools/rock_texture_art.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

ART = Path(__file__).parent.parent / "Assets/Images"
SIZE = 1024
PATCH = 230


def blur(image, radius):
    """Three box blurs, which is close to a gaussian."""
    size = max(int(radius * 1.9), 1) | 1
    for _ in range(3):
        for axis in (0, 1):
            padded = np.pad(image, [(size // 2 + 1, size // 2) if a == axis else (0, 0) for a in (0, 1)], mode="edge")
            sums = np.cumsum(padded, axis=axis, dtype=np.float64)
            image = (np.take(sums, range(size, sums.shape[axis]), axis) - np.take(sums, range(sums.shape[axis] - size), axis)) / size
    return image.astype(np.float32)


def patches():
    """Squares from inside the rocks, with the big shadows evened out so only the strokes are left."""
    found = []
    for name in ("environment_rock_7", "environment_rock_5", "environment_rock_1", "environment_rock_3"):
        rock = np.array(Image.open(ART / f"Environment/{name}.png").convert("RGBA")).astype(np.float32)
        solid = rock[..., 3] > 250
        light = rock[..., :3].mean(axis=2)
        covered = blur(solid.astype(np.float32), 60) + 1e-3
        even = blur(light * solid, 60) / covered
        spread = np.sqrt(blur(((light - even) * solid) ** 2, 80) / covered) + 3
        strokes = (light - even) / spread
        for y in range(0, 2000 - PATCH, 60):
            for x in range(0, 2000 - PATCH, 60):
                piece = strokes[y:y + PATCH, x:x + PATCH]
                quarters = [piece[a:a + PATCH // 3, b:b + PATCH // 3].std() for a in range(0, PATCH - 70, PATCH // 3)
                            for b in range(0, PATCH - 70, PATCH // 3)]
                # Parts painted plain black have no strokes to show.
                if solid[y:y + PATCH, x:x + PATCH].all() and min(quarters) > 0.38 and max(quarters) < 1.6:
                    found.append((piece - piece.mean()) / piece.std())
    return found


def blotches(random, radius):
    noise = blur(random.normal(size=(PATCH, PATCH)), radius)
    return noise / noise.std()


def main():
    random = np.random.default_rng(4)
    pieces = patches()
    print(len(pieces), "patches")
    canvas = np.zeros((SIZE, SIZE), np.float32)
    known = np.zeros((SIZE, SIZE), np.float32)
    offset = np.abs(np.arange(PATCH) - PATCH / 2) / (PATCH / 2)
    middle = 1 - np.sqrt(np.add.outer(offset ** 2, offset ** 2))
    step = SIZE // 11
    for y in range(0, SIZE, step):
        for x in range(0, SIZE, step):
            rows = np.arange(y, y + PATCH) % SIZE
            columns = np.arange(x, x + PATCH) % SIZE
            place = np.ix_(rows, columns)
            before, sure = canvas[place], known[place]
            choices = random.choice(len(pieces), 60)
            errors = [(((pieces[c] - before) ** 2) * sure).sum() for c in choices]
            piece = pieces[choices[int(np.argmin(errors))]]
            # Where there is paint already, the new patch only covers it with ragged, stroke-like edges.
            ragged = middle + 0.13 * blotches(random, 14) + 0.07 * blotches(random, 4) + piece * 0.05
            edge = np.clip((ragged - 0.18) * 7, 0, 1) * (middle > 0.02)
            mix = np.where(sure > 0, edge, 1)
            canvas[place] = before * (1 - mix) + piece * mix
            known[place] = 1
    wide = np.tile(canvas, (3, 3))
    canvas = (wide - blur(wide, 90))[SIZE:SIZE * 2, SIZE:SIZE * 2]
    canvas = np.clip(canvas / canvas.std(), -2.2, 2.6)
    paint = (canvas - canvas.min()) / (canvas.max() - canvas.min())
    wide = np.tile(paint, (3, 3))
    height = blur(wide, 2.2)
    dy, dx = np.gradient(height)
    cut = slice(SIZE, SIZE * 2)
    normal = [np.clip(0.5 - d[cut, cut] * 9, 0, 1) for d in (dx, -dy)]
    out = np.stack([paint, *normal], axis=2)
    (ART / "Terrain").mkdir(exist_ok=True)
    Image.fromarray((out * 255).astype(np.uint8)).save(ART / "Terrain/rock_paint.png")


main()
