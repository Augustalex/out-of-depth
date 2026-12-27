"""Draws the pictures of the menus and the touch controls. Needs Pillow and numpy."""
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

MENU = Path(__file__).parent.parent / "Assets/Images/Menu"
CHALK = (233, 216, 211)
CORAL, CORAL_DARK = (205, 113, 97), (168, 82, 74)
SAGE, SAGE_DARK = (186, 188, 164), (138, 146, 128)
TEAL, TEAL_DARK, TEAL_DEEP = (100, 139, 127), (62, 104, 104), (38, 70, 76)
CREAM, CREAM_DARK = (245, 229, 177), (203, 181, 128)
SCALE = 4


def smooth(points, is_closed=False, steps=12):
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
    def __init__(self, width, height=None):
        self.size = (width, height or width)
        self.image = Image.new("RGBA", (self.size[0] * SCALE, self.size[1] * SCALE))
        self.draw = ImageDraw.Draw(self.image)

    def fill(self, outline, colour, alpha=255):
        self.draw.polygon([(x * SCALE, y * SCALE) for x, y in outline], fill=colour + (alpha,))

    def blob(self, points, colour):
        self.fill(smooth(points, True), colour)

    def dot(self, x, y, r, colour):
        self.draw.ellipse([v * SCALE for v in (x - r, y - r, x + r, y + r)], fill=colour + (255,))

    def line(self, points, width=9.5, colour=CHALK, is_curve=True, is_closed=False):
        path = smooth(points, is_closed) if is_curve else [np.array(p, float) for p in points + (points[:1] if is_closed else [])]
        for a, b in zip(path, path[1:] + (path[:1] if is_curve and is_closed else [])):
            for t in np.linspace(0, 1, max(2, int(np.hypot(*(b - a))))):
                self.dot(*(a + (b - a) * t), width / 2, colour)

    def save(self, name):
        MENU.mkdir(exist_ok=True)
        self.image.resize(self.size, Image.LANCZOS).save(MENU / f"{name}.png")


def rounded(x0, y0, x1, y1, r, hand, wobble=1.2):
    """A box with round corners, by hand."""
    points = []
    for cx, cy, start in ((x1 - r, y0 + r, -90), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180)):
        for turn in (4, 45, 86):
            angle = math.radians(start + turn)
            points.append((cx + r * math.cos(angle) + hand.uniform(-wobble, wobble), cy + r * math.sin(angle) + hand.uniform(-wobble, wobble)))
    return smooth(points, True)


# ---------- icons, in chalk

def draw_icons():
    dash = Drawing(128)
    dash.line([(118, 62), (96, 42), (66, 40), (46, 62), (66, 84), (96, 82), (118, 62)], is_curve=True)
    dash.dot(97, 57, 5.5, CHALK)
    dash.line([(46, 62), (30, 46)]), dash.line([(46, 62), (30, 80)])
    dash.line([(50, 24), (18, 25)], 8), dash.line([(16, 62), (8, 62)], 8), dash.line([(52, 103), (22, 102)], 8)
    dash.save("icon_dash")

    anchor = Drawing(128)
    anchor.line([(64, 34), (64, 110)]), anchor.line([(42, 50), (86, 49)])
    anchor.line([(64, 14), (74, 24), (64, 35), (54, 24)], 8, is_closed=True)
    anchor.line([(22, 76), (32, 100), (64, 112), (96, 100), (106, 75)])
    anchor.line([(12, 86), (22, 73), (35, 84)], 8, is_curve=False), anchor.line([(93, 84), (106, 73), (117, 86)], 8, is_curve=False)
    anchor.save("icon_anchor")

    chart = Drawing(128)
    chart.line([(16, 34), (46, 22), (82, 36), (112, 24), (113, 92), (82, 105), (46, 92), (16, 104)], 9, is_curve=False, is_closed=True)
    chart.line([(46, 24), (46, 90)], 6), chart.line([(82, 37), (82, 103)], 6)
    chart.line([(56, 70), (62, 58), (72, 60)], 6), chart.line([(92, 52), (102, 64)], 6), chart.line([(102, 52), (92, 64)], 6)
    chart.save("icon_map")

    pause = Drawing(128)
    pause.line([(45, 26), (43, 102)], 17), pause.line([(84, 27), (85, 101)], 17)
    pause.save("icon_pause")

    lines = Drawing(128)
    for y in (36, 65, 94):
        lines.line([(22, y), (43, y - 6), (64, y), (85, y + 6), (106, y)], 10)
    lines.save("icon_menu")

    ram = Drawing(128)
    ram.line([(70, 40), (92, 26), (112, 40), (118, 70), (106, 98), (78, 102), (62, 84), (60, 58)], 9, is_closed=True)
    ram.line([(10, 64), (40, 64)]), ram.line([(27, 48), (43, 64), (27, 81)], is_curve=False)
    ram.line([(56, 30), (48, 18)], 7), ram.line([(54, 98), (45, 110)], 7)
    ram.save("icon_ram")

    finger = Drawing(128)
    finger.line([(50, 78), (49, 32), (56, 24), (64, 32), (65, 62), (78, 60), (92, 64), (103, 74), (100, 96), (88, 116), (60, 117), (42, 100), (26, 80), (32, 70), (50, 80)], 8.5)
    finger.line([(34, 34), (40, 14), (58, 7), (75, 14), (81, 32)], 6.5)
    finger.save("icon_finger")

    happy = Drawing(128)
    happy.line([(24, 58), (30, 44), (42, 44), (48, 57)]), happy.line([(80, 57), (86, 44), (98, 44), (104, 57)])
    happy.line([(28, 78), (44, 96), (64, 102), (84, 96), (100, 78)])
    happy.save("icon_happy")


# ---------- keys, a mouse and a gamepad, painted

def draw_cap():
    """Is stretched, so everything has to happen near the corners."""
    hand = random.Random(3)
    cap = Drawing(96)
    cap.fill(rounded(4, 8, 92, 93, 20, hand), CREAM_DARK)
    cap.fill(rounded(4, 3, 92, 82, 19, hand), CREAM)
    cap.save("key_cap")
    plate = Drawing(96)
    plate.fill(rounded(3, 3, 93, 93, 24, hand, 1.6), (255, 255, 255))
    plate.save("plate")
    frame = Drawing(96)
    line = rounded(8, 8, 88, 88, 22, hand, 1.6)
    frame.line([tuple(p) for p in line[::4]], 4.6, (255, 255, 255), is_closed=True)
    frame.save("frame")


def draw_mice():
    body = [(48, 5), (72, 11), (85, 34), (87, 74), (78, 108), (48, 121), (18, 108), (9, 74), (11, 34), (24, 11)]
    left = [(45, 5), (24, 11), (11, 34), (9, 56), (28, 60), (45, 58)]
    right = [(51, 5), (72, 11), (85, 34), (87, 56), (68, 60), (51, 58)]
    for name, lit in (("mouse", None), ("mouse_left", left), ("mouse_right", right), ("mouse_middle", "wheel")):
        mouse = Drawing(96, 126)
        mouse.blob(body, SAGE)
        if isinstance(lit, list):
            mouse.fill(smooth(lit[:-2]) + [np.array(lit[-2]), np.array(lit[-1])], CORAL)
        mouse.line([(10, 58), (48, 62), (86, 58)], 4, SAGE_DARK), mouse.line([(48, 6), (48, 60)], 4, SAGE_DARK)
        mouse.line([(48, 26), (48, 42)], 15, CORAL if lit == "wheel" else TEAL_DARK)
        mouse.save(name)


def draw_pad():
    """Without its buttons, which are put on in the game. Places are the same as in PadPage."""
    width, height = 900, 560
    pad = Drawing(width, height)
    half = [(450, 96), (330, 92), (230, 74), (150, 92), (92, 170), (52, 300), (34, 430), (60, 512), (120, 520), (182, 470), (246, 402), (330, 380), (450, 384)]
    mirrored = [(900 - x, y) for x, y in half[-2:0:-1]]
    shade = [(x, y + 14) for x, y in half + mirrored]
    # Shoulders and triggers stick out behind it.
    for mirror in (lambda x: x, lambda x: 900 - x):
        pad.blob([(mirror(x), y) for x, y in ((148, 92), (156, 28), (196, 8), (246, 18), (272, 84))], TEAL_DEEP)
        pad.blob([(mirror(x), y) for x, y in ((118, 122), (140, 76), (214, 52), (292, 70), (306, 116))], SAGE_DARK)
    pad.blob(shade, TEAL_DEEP)
    pad.blob(half + mirrored, TEAL)
    hand = random.Random(9)
    for x, y in ((92, 402), (120, 440), (84, 460), (128, 380), (808, 402), (780, 440), (816, 460), (772, 380), (430, 356), (470, 358)):
        points = []
        for i in range(26):
            angle, r = i / 25 * math.tau * 2.4, .45 + .55 * i / 25
            points.append((x + math.cos(angle) * 13 * r + hand.uniform(-1, 1), y + math.sin(angle) * 6 * r + hand.uniform(-1, 1)))
        pad.line(points, 2.6, TEAL_DARK)
    # Hollows for the sticks, the cross and the four buttons.
    for x, y, r in ((226, 208, 60), (570, 318, 60), (674, 208, 82), (330, 318, 62)):
        pad.blob([(x + math.cos(a) * r + hand.uniform(-2, 2), y + math.sin(a) * r + hand.uniform(-2, 2)) for a in np.arange(12) / 12 * math.tau], TEAL_DARK)
    pad.save("pad")
    cross = Drawing(120)
    cross.fill(rounded(42, 6, 78, 114, 10, hand), TEAL_DEEP), cross.fill(rounded(6, 42, 114, 78, 10, hand), TEAL_DEEP)
    cross.save("pad_cross")


def draw_wash():
    """The deep that the menu is written on: dark to the left, with an edge like brush strokes."""
    width, height = 960, 540
    rnd = np.random.default_rng(5)
    y = np.arange(height)[:, None] / height
    x = np.arange(width)[None, :] / width

    def noise(cells_y, cells_x):
        small = Image.fromarray((rnd.random((cells_y, cells_x)) * 255).astype("uint8"))
        return np.asarray(small.resize((width, height), Image.BICUBIC), float) / 255 - .5

    edge = .5 + .05 * np.sin(y * 5.1 + .6) + noise(6, 9) * .3 + noise(22, 38) * .13 + noise(80, 140) * .05
    alpha = 1 / (1 + np.exp((x - edge) * 20)) * .95
    colour = np.array([9, 24, 34]) + (noise(7, 12)[..., None] + noise(60, 107)[..., None] * .4) * np.array([8, 14, 16]) + np.array([0, 6, 8]) * (1 - y[..., None])
    picture = np.dstack([np.clip(colour, 0, 255), np.clip(alpha, 0, 1) * 255]).astype("uint8")
    Image.fromarray(picture).save(MENU / "wash.png")
    glow_x = np.arange(256)[None, :] / 127.5 - 1
    distance = np.hypot(glow_x, glow_x.T)
    alpha = np.clip(1 - distance, 0, 1) ** 2.2 * 255
    Image.fromarray(np.dstack([np.full((256, 256, 3), 255.), alpha]).astype("uint8")).save(MENU / "glow.png")


if __name__ == "__main__":
    draw_icons()
    draw_cap()
    draw_mice()
    draw_pad()
    draw_wash()
