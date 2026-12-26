"""Cuts the drawing of the player's open mouth into a skull, a jaw and the inside of the mouth, so the jaw can
move and food can pass between them. Everything keeps its place on the canvas. Needs numpy and Pillow.

    python3 Tools/player_mouth_art.py
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ART = Path(__file__).parent.parent / "Assets/Images"
OUT = ART / "PlayerMouth"
ZOOM = 2

SKIN, INSIDE, LIP, FAR_LIP = 0, 1, 2, 3
PALETTE = np.array([(131, 74, 72), (55, 31, 30), (202, 153, 127), (163, 123, 103)], float)

# Pixels in the drawing. The gape line runs from the corner of the mouth between the lips.
HINGE = np.array([203.0, 336.0])
GAPE_END = np.array([446.0, 268.0])


def load(name):
    return np.array(Image.open(ART / name).convert("RGBA")).astype(float)


def grow(mask, steps):
    for _ in range(steps):
        padded = np.pad(mask, 1)
        mask = mask | padded[:-2, 1:-1] | padded[2:, 1:-1] | padded[1:-1, :-2] | padded[1:-1, 2:]
    return mask


def connected(mask, start):
    """The part of the mask that hangs together with the start pixel (x, y)."""
    part = np.zeros_like(mask)
    part[start[1], start[0]] = True
    while True:
        larger = part
        for _ in range(8):
            larger = grow(larger, 1) & mask
        if larger.sum() == part.sum():
            return part
        part = larger


def spread(colours, known):
    """Fills unknown pixels with the colour next to them, so edges don't pick up the background."""
    colours, known = colours.copy(), known.copy()
    for _ in range(10):
        total = np.zeros_like(colours)
        count = np.zeros(known.shape)
        for axis, step in ((0, 1), (0, -1), (1, 1), (1, -1)):
            neighbour = np.roll(known, step, axis)
            total += np.roll(colours, step, axis) * neighbour[..., None]
            count += neighbour
        new = ~known & (count > 0)
        colours[new] = total[new] / count[new][:, None]
        known |= new
    return colours


def save(name, colours, mask):
    size = (mask.shape[1] * ZOOM, mask.shape[0] * ZOOM)
    alpha = Image.fromarray((mask * 255).astype(np.uint8)).resize(size, Image.BICUBIC)
    alpha = np.array(alpha.filter(ImageFilter.GaussianBlur(0.7 * ZOOM))).astype(float) / 255
    alpha = np.clip((alpha - 0.5) * 2.5 + 0.5, 0, 1)
    rgb = Image.fromarray(np.clip(spread(colours, mask), 0, 255).astype(np.uint8)).resize(size, Image.BICUBIC)
    Image.fromarray(np.dstack([np.array(rgb), (alpha * 255).astype(np.uint8)])).save(OUT / f"{name}.png")


def main():
    OUT.mkdir(exist_ok=True)
    body = load("angler_body_open.png")
    teeth = load("angler_teeth_open.png")
    solid = body[..., 3] > 127
    kind = np.abs(body[..., None, :3] - PALETTE).sum(-1).argmin(-1)
    y, x = np.mgrid[0:500, 0:500]
    along = GAPE_END - HINGE
    below = (x - HINGE[0]) * along[1] - (y - HINGE[1]) * along[0] < 0

    lip = solid & (kind == LIP)
    skin = solid & (kind == SKIN)
    chin = connected(skin & below, (330, 392))
    head = connected(skin & ~grow(chin, 2), (150, 270))
    # Both sides of the mouth keep the rounded corner, so no gap opens there.
    corner = lip & (np.hypot(x - HINGE[0], y - HINGE[1]) < 16)
    jaw = grow(chin, 1) & solid | lip & below | corner
    skull = grow(head, 1) & solid & ~chin | lip & ~below | corner
    inside = solid & ~grow(head, 1) & ~grow(chin, 1) & ~lip

    save("skull", body[..., :3], skull)
    save("jaw", body[..., :3], jaw)
    # The inside continues behind the lips, so no gap shows while the jaw moves.
    away = np.hypot(x - HINGE[0], y - HINGE[1]) > 26
    behind = (grow(inside, 34) & skull | grow(inside, 13) & jaw & (x < 395)) & away
    behind |= grow(inside | behind, 2) & solid & away & ~inside
    colours = body[..., :3].copy()
    colours[behind] = PALETTE[INSIDE]
    save("inside", spread(colours, inside | behind), inside | behind)

    tooth = teeth[..., 3] > 127
    split = HINGE[1] + (x - HINGE[0]) * -0.24
    lower = np.zeros_like(tooth)
    rest = tooth.copy()
    while rest.any():
        start = np.argwhere(rest)[0]
        one = connected(rest, (start[1], start[0]))
        rest &= ~one
        rows, columns = np.nonzero(one)
        if (rows - split[rows, columns]).mean() > 0:
            lower |= one
    save("teeth_upper", teeth[..., :3], tooth & ~lower)
    save("teeth_lower", teeth[..., :3], lower)


if __name__ == "__main__":
    main()
