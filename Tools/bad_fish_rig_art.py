"""Turns the drawn parts of the big fish into the pieces its 3D rig needs.

Every piece gets two images: the colours, redrawn four times sharper, and a shape map with how far the
surface bulges out (red) and which way it faces (green, blue). Needs numpy and Pillow.

    python3 Tools/bad_fish_rig_art.py
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ART = Path(__file__).parent.parent / "Assets/Images/BadFish"
OUT = ART / "Rig"
ZOOM = 4

SKIN = np.array([53, 30, 29], float)
MOUTH = np.array([34, 11, 10], float)
FIN = np.array([95, 54, 51], float)
TOOTH = np.array([206, 170, 140], float)
BACK_TOOTH = np.array([142, 108, 90], float)


def load(name):
    return np.array(Image.open(ART / f"fish_bad_{name}.png").convert("RGBA")).astype(float)


def near(image, colour, reach=26):
    return (image[..., 3] > 110) & (np.abs(image[..., :3] - colour).sum(-1) < reach)


def sharpen(mask, blur=0.8):
    """Redraws a jagged mask at the higher resolution, with a smooth edge."""
    size = (mask.shape[1] * ZOOM, mask.shape[0] * ZOOM)
    big = Image.fromarray((mask * 255).astype(np.uint8)).resize(size, Image.BICUBIC)
    big = np.array(big.filter(ImageFilter.GaussianBlur(blur * ZOOM))).astype(float) / 255
    return np.clip((big - 0.5) * 5 + 0.5, 0, 1)


def polygon(points, shape):
    image = Image.new("1", (shape[1], shape[0]))
    ImageDraw.Draw(image).polygon(points, fill=1)
    return np.array(image)


def smooth(field, radius):
    data = field
    kernel = np.exp(-0.5 * (np.arange(-3 * radius, 3 * radius + 1) / max(radius, 0.5)) ** 2)
    kernel /= kernel.sum()
    pad = len(kernel) // 2
    for axis in (0, 1):
        data = np.apply_along_axis(lambda v: np.convolve(np.pad(v, pad, mode="edge"), kernel, "valid"), axis, data)
    return data


def bulge(mask, open_edge, depth):
    """Rounds a flat shape like a balloon. The surface doesn't close along open_edge, where the mouth is."""
    inside = np.argwhere(mask)
    padded = np.pad(mask, 1)
    rim = padded[1:-1, 1:-1] & ~(padded[:-2, 1:-1] & padded[2:, 1:-1] & padded[1:-1, :-2] & padded[1:-1, 2:])
    rim &= ~open_edge
    edge = np.argwhere(rim)
    distance = np.zeros(mask.shape)
    for chunk in np.array_split(inside, 40):
        d = np.sqrt(((chunk[:, None, :] - edge[None, :, :]) ** 2).sum(-1)).min(1)
        distance[chunk[:, 0], chunk[:, 1]] = d
    t = np.clip(distance / depth, 0, 1)
    return np.sqrt(np.clip(1 - (1 - t) ** 2, 0, 1))


def grain(shape, seed, scales, stretch=(1, 1)):
    random = np.random.default_rng(seed)
    total = np.zeros(shape)
    for scale, weight in scales:
        small = random.random((max(2, int(shape[0] / scale / stretch[1])) + 1, max(2, int(shape[1] / scale / stretch[0])) + 1))
        image = Image.fromarray((small * 255).astype(np.uint8)).resize((shape[1], shape[0]), Image.BICUBIC)
        total += (np.array(image) / 255.0 - 0.5) * weight
    return total


def save(name, box, colour, alpha, height, thickness, surface=None):
    """box is in pixels of the original drawing: left, top, right, bottom."""
    left, top, right, bottom = [v * ZOOM for v in box]
    cut = np.s_[top:bottom, left:right]
    # Colour runs on under the transparent edge, so filtering doesn't darken it.
    rgba = np.dstack([np.clip(colour, 0, 255), alpha * 255])[cut]
    Image.fromarray(rgba.astype(np.uint8)).save(OUT / f"{name}.png", optimize=True)

    pixels_per_unit = 100 * ZOOM
    # Thin teeth are left out of the surface, or they would shade like tiny cliffs.
    dy, dx = np.gradient((height if surface is None else surface) * thickness * pixels_per_unit)
    length = np.sqrt(dx ** 2 + dy ** 2 + 1)
    shape = np.dstack([height, -dx / length * 0.5 + 0.5, dy / length * 0.5 + 0.5])[cut]
    Image.fromarray((np.clip(shape, 0, 1) * 255).round().astype(np.uint8)).save(OUT / f"{name}_shape.png", optimize=True)
    print(name, rgba.shape, "box", box)


def paint(layers, base):
    colour = np.ones(layers[0][0].shape + (3,)) * base
    alpha = np.zeros(layers[0][0].shape)
    for mask, tint in layers:
        colour = colour * (1 - mask[..., None]) + tint * mask[..., None]
        alpha = np.maximum(alpha, mask)
    return colour, alpha


def upscale(field):
    size = (field.shape[1] * ZOOM, field.shape[0] * ZOOM)
    return np.array(Image.fromarray(field.astype(np.float32), "F").resize(size, Image.BICUBIC))


def skin_tone(colour, mask, seed, shape_y):
    """Darker back, paler belly and faint blotches, so a big fish doesn't look like a flat cut-out."""
    tone = 1 + 0.35 * shape_y + grain(mask.shape, seed, [(90, 0.34), (34, 0.22), (12, 0.12)])
    return colour * (1 + (tone - 1) * mask)[..., None]


def head():
    drawn = load("head_open")
    shape = drawn.shape[:2]
    skin, mouth = near(drawn, SKIN), near(drawn, MOUTH, 22)
    front_teeth, back_teeth = near(drawn, np.array([198, 150, 125]), 70), near(drawn, BACK_TOOTH, 40)

    upper = polygon([(320, 200), (460, 200), (460, 266), (452, 275), (425, 284), (402, 296), (388, 299), (374, 305), (366, 310), (320, 312)], shape)
    upper_teeth = polygon([(376, 292), (460, 262), (460, 296), (420, 297), (395, 309), (380, 312)], shape)
    # The lower jaw: a near side in front, and the far side with the inside of the mouth behind it.
    near_side = polygon([(355, 309), (374, 305), (374, 316), (386, 330), (402, 346), (424, 361), (437, 365), (450, 380), (400, 385), (350, 330)], shape)

    skull = ((skin | mouth) & upper)
    gum = mouth & upper
    # Fill what the teeth cover.
    skull |= polygon([(388, 299), (402, 295), (452, 272), (446, 268), (400, 288), (380, 298)], shape) & (drawn[..., 3] > 110)
    teeth = front_teeth & upper_teeth
    mouth_line = polygon([(366, 300), (374, 298), (400, 284), (455, 262), (460, 285), (402, 303), (366, 316)], shape)
    rise = bulge(skull, mouth_line, 46)
    rise = np.where(skull, rise, 0)
    skull_big, teeth_big, gum_big = sharpen(skull), sharpen(teeth, 0.5), sharpen(gum, 0.6)
    colour, alpha = paint([(skull_big, SKIN)], SKIN)
    ramp = np.clip((np.arange(shape[0] * ZOOM)[:, None] / ZOOM - 262) / 50, -1, 1) * np.ones((1, shape[1] * ZOOM))
    colour = skin_tone(colour, skull_big, 3, ramp)
    colour = colour * (1 - gum_big[..., None]) + MOUTH * gum_big[..., None]
    colour = colour * (1 - teeth_big[..., None]) + TOOTH * teeth_big[..., None]
    height = smooth(spread(rise, skull), 2)
    # Teeth stand a little inside the lips.
    surface, height = height, np.where(teeth & ~skull, 0.62, height)
    save("skull", (324, 206, 458, 316), colour, np.maximum(alpha, teeth_big), upscale(height), 0.36, upscale(surface))

    jaw = skin & ~upper & near_side
    jaw |= polygon([(366, 309), (374, 306), (376, 318), (368, 318)], shape)
    lower_teeth = front_teeth & ~upper_teeth
    lip = polygon([(370, 304), (378, 312), (392, 328), (410, 345), (436, 361), (445, 352), (430, 340), (400, 320), (380, 300)], shape)
    rise = bulge(jaw, lip, 15)
    jaw_big, teeth_big = sharpen(jaw), sharpen(lower_teeth, 0.5)
    colour, alpha = paint([(jaw_big, SKIN)], SKIN)
    colour = skin_tone(colour, jaw_big, 5, ramp * 0 + 0.35)
    colour = colour * (1 - teeth_big[..., None]) + TOOTH * teeth_big[..., None]
    height = smooth(spread(rise, jaw), 1)
    surface, height = height, np.where(lower_teeth & ~jaw, 0.75, height)
    save("jaw", (362, 300, 450, 376), colour, np.maximum(alpha, teeth_big), upscale(height), 0.26, upscale(surface))

    inside = ((mouth | skin) & ~upper) | jaw | (lower_teeth & ~jaw & mouth_area(drawn))
    far_teeth = back_teeth & ~upper_teeth | (back_teeth & ~upper)
    inside_big, far_big, skin_big = sharpen(inside), sharpen(far_teeth, 0.5), sharpen(skin & ~upper & ~near_side, 0.6)
    colour, alpha = paint([(inside_big, MOUTH), (skin_big, SKIN * 0.8), (far_big, BACK_TOOTH)], MOUTH)
    save("mouth", (362, 292, 450, 376), colour, alpha, np.zeros(inside_big.shape), 0.02)


def mouth_area(drawn):
    return polygon([(372, 306), (400, 298), (438, 345), (438, 362), (400, 345)], drawn.shape[:2])


def spread(field, mask, steps=14):
    """Continues the edge values outwards, so smoothing doesn't pull the surface down at the mouth."""
    field, known = field.copy(), mask.copy()
    for _ in range(steps):
        total, count = np.zeros(field.shape), np.zeros(field.shape)
        for dy, dx in ((0, 1), (1, 0), (0, -1), (-1, 0)):
            total += np.roll(field * known, (dy, dx), (0, 1))
            count += np.roll(known, (dy, dx), (0, 1))
        grow = ~known & (count > 0)
        field[grow] = total[grow] / count[grow]
        known |= grow
    return field


def shift(image, x, y):
    """Moves a drawing by hundredths of a unit, right and up."""
    return np.roll(image, (-round(y * 100), round(x * 100)), (0, 1))


def trunk():
    # Where each drawing sits on the fish, compared to where it was drawn.
    body = near(shift(load("body"), -0.115, 0.015), SKIN) & box_mask((130, 195, 385, 285))
    tail = near(shift(load("tail"), -0.045, -0.015), SKIN) & box_mask((20, 195, 200, 285))
    fins = load("fins_all")
    dorsal = near(shift(fins, 0.12, 0.0), FIN) & box_mask((130, 180, 340, 214))
    caudal = near(shift(fins, -0.044, -0.02), FIN) & box_mask((0, 220, 62, 285))
    belly = near(shift(fins, 0.084, -0.013), FIN) & box_mask((90, 245, 160, 290))
    skin = body | tail
    shape = skin.shape

    # Redraw the body between two smooth curves, which removes the stair steps of the small drawing.
    columns = np.flatnonzero(skin.sum(0) > 3)
    first, last = columns[0], columns[-1]
    top = skin[:, first:last + 1].argmax(0).astype(float)
    bottom = shape[0] - skin[::-1, first:last + 1].argmax(0).astype(float)
    x = np.arange(shape[1] * ZOOM) / ZOOM
    y = np.arange(shape[0] * ZOOM)[:, None] / ZOOM
    along = np.arange(first, last + 1) + 0.5
    top, bottom = [np.interp(x, along, np.convolve(np.pad(v, 6, mode="reflect", reflect_type="odd"),
                                                   np.hanning(15)[1:-1] / np.hanning(15).sum(), "valid"))
                   for v in (top, bottom)]
    middle, half = (top + bottom) / 2, np.maximum((bottom - top) / 2, 1)
    # Round off both ends.
    ends = np.minimum(np.clip((x - first) / 14, 0, 1), np.clip((last + 1 - x) / 10, 0, 1))
    half = half * np.sqrt(1 - (1 - ends) ** 2)
    across = np.clip((y - middle) / np.maximum(half, 0.01), -1, 1)
    inside = (x > first) & (x < last + 1)
    skin_big = np.clip((half - np.abs(y - middle)) * ZOOM / 2 + 0.5, 0, 1) * inside
    round_off = np.sqrt(1 - across ** 2) * inside
    width = np.interp(x, [first, first + 60, first + 200, last - 30, last], [0.12, 0.45, 0.9, 1.0, 0.9])

    fin_big = np.maximum.reduce([sharpen(dorsal, 0.6), sharpen(caudal, 0.6), sharpen(belly, 0.6)])
    colour, alpha = paint([(fin_big, FIN * 0.85), (skin_big, SKIN)], SKIN)
    colour = skin_tone(colour, skin_big, 7, across)
    # Muscle bands, bent like the ones on a real fish, and the line along its side.
    bands = np.sin((x + 9 * np.abs(across)) * 0.55) * (1 - across ** 2) * 0.10
    side = np.exp(-((across + 0.12) / 0.05) ** 2) * 0.28
    colour *= (1 + (bands + side) * skin_big)[..., None]
    # Rays in the fins.
    rays = np.sin(x * 1.9 + y * 0.8) * 0.07 * fin_big * (1 - skin_big)
    colour *= (1 + rays)[..., None]
    save("trunk", (0, 180, 380, 290), colour, alpha, round_off * width, 0.26)

    fin = near(fins, FIN) & box_mask((248, 244, 310, 280))
    fin_big = sharpen(fin, 0.6)
    colour, alpha = paint([(fin_big, FIN)], FIN)
    save("fin", (248, 244, 310, 280), colour, alpha, np.zeros(alpha.shape), 0.02)

    gill = near(load("head_gill"), FIN, 40)
    gill_big = sharpen(gill, 0.6)
    colour, alpha = paint([(gill_big, FIN * 0.9)], FIN)
    save("gill", (328, 230, 392, 310), colour, alpha, np.zeros(alpha.shape), 0.02)


def box_mask(box, shape=(500, 500)):
    mask = np.zeros(shape, bool)
    mask[box[1]:box[3], box[0]:box[2]] = True
    return mask


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True)
    head()
    trunk()
