"""Draws the plants with dry brush strokes, as the original seaweed is painted. They stand on the bottom edge of
the picture, or hang from the top edge.

    python3 Tools/art/plants.py
"""
from drawing import *

GREENS = ["4d5a3c", "5b6a45", "6b7a50", "7c8a5c", "566c4e"]


def arc(random, x, y, angle, length, bend, points=6):
    line = [(x, y)]
    for _ in range(points):
        angle += bend / points + random.normal() * 0.04
        x += np.cos(angle) * length / points
        y -= np.sin(angle) * length / points
        line.append((x, y))
    return line


def grass(seed, width=320, height=230, blades=70, greens=GREENS):
    c = Canvas(width, height, seed)
    r = c.random
    for i in range(blades):
        x = width / 2 + r.normal() * width * 0.13
        lean = (x - width / 2) / width * 2.2 + r.normal() * 0.22
        c.brush(arc(r, x, height, np.pi / 2 - lean, height * r.uniform(0.35, 0.9), -lean * 0.9), greens[int(r.integers(len(greens)))],
                r.uniform(5, 11), 0.5)
    return c


def kelp(seed, width=300, height=1100):
    c = Canvas(width, height, seed)
    r = c.random
    stems = [(-0.16, 0.8), (0.14, 0.92), (0.0, 1.0)]
    for offset, tall in stems:
        phase = r.uniform(0, 6)
        def at(t):
            return (width / 2 + offset * width * (0.5 + t * 0.5) + np.sin(t * 7 + phase) * 16 * t ** 0.5,
                    height - t * height * 0.94 * tall)
        c.stroke([at(t) for t in np.linspace(0, 1, 12)], "3f4a2e", 9)
        for t in np.linspace(0.05, 0.97, int(34 * tall)):
            side = 1 if r.random() < 0.5 else -1
            x, y = at(t)
            angle = np.pi / 2 - side * r.uniform(0.7, 1.25)
            shade = mix("4f5a35", "8d9455", t * 0.75 + r.uniform(0, 0.25))
            c.brush(arc(r, x, y, angle, r.uniform(50, 105) * (1.1 - t * 0.45), side * 0.8), shade, r.uniform(12, 20), 0.35)
            if r.random() < 0.3:
                c.dot(x + side * 9, y, 6.5, "a5a262", 9)
    return c


def fan(seed, colour, width=460, height=430):
    """A sea fan: branches that keep splitting."""
    c = Canvas(width, height, seed)
    r = c.random

    def branch(x, y, angle, length, thick, depth):
        line = arc(r, x, y, angle, length, r.normal() * 0.25, 4)
        c.line(curve(line), mix(mix(colour, "2a1a20", 0.45), colour, 1 - depth / 7), thick)
        if depth == 0 or thick < 1.5:
            return
        ex, ey = line[-1]
        for turn in ((-0.42, 0.34) if r.random() < 0.8 else (-0.5, 0.02, 0.5)):
            branch(ex, ey, angle * 0.93 + np.pi / 2 * 0.07 + turn + r.normal() * 0.12, length * r.uniform(0.72, 0.92),
                   thick * 0.72, depth - 1)

    branch(width / 2, height, np.pi / 2, 78, 20, 6)
    return c


def sponge(seed, colour, width=360, height=400):
    c = Canvas(width, height, seed)
    r = c.random
    tubes = sorted([(width / 2 + dx, h, w) for dx, h, w in
                    ((-92, 0.45, 56), (84, 0.55, 60), (-44, 0.76, 64), (40, 0.88, 68), (2, 0.6, 70), (120, 0.3, 46))],
                   key=lambda tube: -tube[1])
    for x, tall, wide in tubes:
        top = height - height * tall * 0.94
        lean = (x - width / 2) * 0.28
        left, right = x + lean - wide / 2, x + lean + wide / 2
        shape = [(x - wide * 0.34, height + 6, 1), (x - wide * 0.4 + lean * 0.4, (height + top) / 2), (left, top + 12),
                 (x + lean, top), (right, top + 12), (x + wide * 0.4 + lean * 0.4, (height + top) / 2), (x + wide * 0.34, height + 6, 1)]
        line = c.shape(shape, mix(colour, "20242c", 0.25))

        def paint(d, x=x, lean=lean, top=top, wide=wide):
            for i in range(26):
                sx = x + r.uniform(-0.5, 0.5) * wide
                y = r.uniform(top, height)
                d.brush([(sx + lean * (height - y) / (height - top), y), (sx + lean * 0.8, max(y - r.uniform(40, 110), top))],
                        mix(colour, "f0e0c0" if sx < x else "20242c", r.uniform(0, 0.35)), r.uniform(6, 13), 0.6)

        c.only_inside(line, paint)
        c.dot(x + lean, top + 12, wide / 2 - 2, mix(colour, "f0e0c0", 0.35), 11)
        c.dot(x + lean, top + 13, wide / 2 - 9, mix(colour, "120a10", 0.8), 7)
    return c


def glowcap(seed, width=340, height=360):
    """Mushrooms that shine. The shining parts are a picture of their own."""
    stems, caps = Canvas(width, height, seed), Canvas(width, height, seed)
    r = stems.random
    for dx, tall, wide in ((-96, 0.42, 60), (104, 0.5, 66), (-38, 0.72, 84), (52, 0.92, 104), (8, 0.3, 46)):
        x = width / 2 + dx * 0.9
        top = height - height * tall * 0.9
        lean = dx * 0.14
        stems.brush([(x, height + 4), (x + lean * 0.3, (height + top) / 2), (x + lean, top + 8)], "8b9a94", 15, 0.3)
        cap = [(x + lean - wide / 2, top + 14), (x + lean - wide * 0.36, top - wide * 0.24), (x + lean, top - wide * 0.4),
               (x + lean + wide * 0.36, top - wide * 0.24), (x + lean + wide / 2, top + 14), (x + lean, top + 6)]
        line = caps.shape(cap, "58c4b4")
        caps.only_inside(line, lambda d: [d.dot(x + lean + r.uniform(-0.4, 0.4) * wide, top - r.uniform(-0.05, 0.3) * wide,
                                                r.uniform(3, 8), "d8f6dc") for _ in range(9)])
        caps.stroke([(x + lean - wide * 0.38, top + 10), (x + lean, top + 3), (x + lean + wide * 0.38, top + 10)], "2d7c78", 4)
    return stems, caps


def tubes(seed, width=320, height=330):
    """Tube worms with feathery red heads."""
    c = Canvas(width, height, seed)
    r = c.random
    for i in range(9):
        x = width / 2 + r.normal() * 60
        tall = r.uniform(0.35, 0.8) * height
        lean = (x - width / 2) * 0.4 + r.normal() * 8
        top = height - tall
        c.stroke([(x, height + 4), (x + lean * 0.4, height - tall * 0.5), (x + lean, top)], mix("c9c2a8", "6e6a64", r.uniform(0, 0.6)),
                 r.uniform(12, 17), taper=False)
        for _ in range(16):
            angle = np.pi / 2 + r.normal() * 0.55
            c.brush(arc(r, x + lean, top + 3, angle, r.uniform(26, 58), r.normal() * 0.6, 4), mix("b8433a", "e08a6a", r.random()), 6, 0.3)
    return c


def lettuce(seed, width=360, height=240):
    c = Canvas(width, height, seed)
    r = c.random
    for i in range(16):
        x = width / 2 + r.normal() * 52
        angle = np.pi / 2 - (x - width / 2) / width * 2.6 + r.normal() * 0.25
        length = r.uniform(0.45, 0.85) * height
        line = curve(arc(r, x, height + 4, angle, length, r.normal() * 0.6, 5))
        shade = mix("4a7a4a", "a9c46c", i / 18 + r.uniform(0, 0.12))
        wave = 1 + 0.22 * np.sin(np.linspace(0, 26, len(line)) + r.uniform(0, 6))
        width_ = np.interp(np.linspace(0, 1, len(line)), [0, 0.35, 0.8, 1], [8, 44, 58, 16]) * wave
        c._polygon(ribbon(line, width_), rgb(shade) + (255,))
        c.line(line, mix(shade, "2f4a30", 0.4), 3, taper=True)
    return c


def bones(seed, width=620, height=420):
    """The ribs of something that was once very big."""
    c = Canvas(width, height, seed)
    for i, x in enumerate((90, 180, 275, 370, 455)):
        tall = (0.62, 0.86, 0.94, 0.84, 0.58)[i] * height
        shade = mix("8f8c74", "bdb998", (i % 3) / 2)
        c.line(curve([(x, height + 5), (x - 26, height - tall * 0.5), (x + 22, height - tall * 0.88), (x + 86, height - tall)]), shade, 19, taper=True)
        c.line(curve([(x + 2, height - 20), (x - 20, height - tall * 0.5), (x + 24, height - tall * 0.84)]), mix(shade, "ffffff", 0.18), 4, taper=True)
    c.brush([(30, height - 6), (300, height - 16), (600, height - 4)], "5d5a4c", 26, 0.3)
    return c


def vines(seed, width=260, height=520):
    """Hangs from the roof."""
    c = Canvas(width, height, seed)
    r = c.random
    for i in range(20):
        x = width / 2 + r.normal() * 44
        length = r.uniform(0.3, 0.92) * height
        sway = r.normal() * 16
        c.brush([(x, -4), (x + sway, length * 0.4), (x - sway * 0.6, length * 0.75), (x + sway * 0.7, length)],
                mix("3d4c3a", "7f8f5e", r.random()), r.uniform(6, 13), 0.5)
    return c


def anemone(seed, colour, width=300, height=250):
    c = Canvas(width, height, seed)
    r = c.random
    c.shape([(105, height + 5), (112, height - 60), (150, height - 78), (188, height - 60), (195, height + 5)], mix(colour, "2a1a20", 0.45))
    for i in range(34):
        x = width / 2 + r.uniform(-1, 1) * 42
        angle = np.pi / 2 - (x - width / 2) / 42 * 0.95 + r.normal() * 0.12
        c.brush(arc(r, x, height - 62, angle, r.uniform(80, 135), r.normal() * 0.7, 5), mix(colour, "f7e4bb", r.uniform(0, 0.45)), r.uniform(7, 11), 0.15)
    return c


# Where the berries hang on the bush, in pixels. Also in BerryPatch.cs.
BERRIES = [(66, 176), (112, 92), (186, 52), (258, 100), (300, 188), (184, 176)]


def berrybush(seed, width=360, height=380):
    """What followers eat. Round and golden, which nothing else is, so that it can't be taken for decoration."""
    c = Canvas(width, height, seed)
    r = c.random
    for i, (x, y) in enumerate(BERRIES):
        root = width / 2 + (x - width / 2) * 0.18
        side = np.sign(x - width / 2) if abs(x - width / 2) > 20 else 0
        c.line(curve([(root, height + 4), (root + (x - root) * 0.42, (height + y) / 2), (x - side * 20, y - 34), (x - side * 4, y - 40),
                      (x, y - 18)] if side else [(root, height + 4), (x + 5, (height + y) / 2), (x, y - 18)]),
               mix("46573a", "6d8050", i / 5), 9)
    for side, x, y, long_, shade in ((-1, 176, 372, 150, "56683f"), (1, 184, 372, 156, "4b5c3a"), (-1, 180, 330, 104, "6f8450"),
                                     (1, 182, 326, 108, "647848"), (-1, 176, 376, 96, "7d9159"), (1, 186, 376, 92, "728652")):
        tip = (x + side * long_, y - long_ * r.uniform(0.28, 0.42), 1)
        c.shape([(x, y, 1), (x + side * long_ * 0.45, y - long_ * 0.5), tip, (x + side * long_ * 0.5, y - long_ * 0.02)], shade)
        c.stroke([(x, y), (x + side * long_ * 0.5, y - long_ * 0.24), tip[:2]], mix(shade, "f4e4ab", 0.35), 4)
    return c


def berry(bites=0):
    """Whole, or with up to three bites taken out of it."""
    c = Canvas(120, 130, 3)
    c.dot(60, 72, 50, "c9772e")
    c.dot(60, 69, 47, "f2b13c")
    c.shape([(30, 60), (46, 34), (76, 30), (94, 52), (78, 66), (48, 72)], "ffdf7a")
    c.dot(45, 52, 9, "fff8dc", 12)
    # From below, so that the last piece hangs from its stalk. The flesh inside is paler than the skin.
    marks = [[(106, 92, 22), (86, 112, 23), (110, 66, 16)], [(16, 96, 23), (40, 114, 24), (62, 106, 20)],
             [(90, 72, 24), (66, 90, 22), (24, 72, 17)]][:bites]
    for x, y, size in sum(marks, []):
        c.only_inside(circle(60, 72, 50), lambda d: d.dot(x, y, size + 6, "ffe9b0"))
    for x, y, size in sum(marks, []):
        c.erase(circle(x, y, size), smooth=False)
    berry_cap(c)
    return c


def berry_cap(c, colour="5f7046"):
    c.shape([(60, 30), (34, 20, 1), (54, 16), (60, 2, 1), (68, 16), (88, 20, 1)], colour)


def berry_gone():
    """Only a dry cap on the stalk is left."""
    c = Canvas(120, 130, 3)
    c.stroke([(60, 24), (58, 36), (62, 46)], "7a6a4c", 6)
    berry_cap(c, "6f6549")
    return c


def circle(x, y, size):
    return [(x + np.cos(a) * size, y + np.sin(a) * size) for a in np.linspace(0, 2 * np.pi, 40)[:-1]]


for i, picture in enumerate([grass(1), grass(2, 260, 180, 50), grass(3, 380, 150, 70, ["4d5a3c", "667a45", "7c8f4c"])]):
    picture.save(f"Plants/grass_{i + 1}")
for i in range(2):
    kelp(11 + i).save(f"Plants/kelp_{i + 1}")
for i, colour in enumerate(["b45a5e", "c98a4e", "8a5f86"]):
    fan(21 + i * 3, colour).save(f"Plants/fan_{i + 1}")
for i, colour in enumerate(["b98a4e", "7b6a94"]):
    sponge(31 + i, colour).save(f"Plants/sponge_{i + 1}")
for i in range(2):
    stems, caps = glowcap(41 + i, 340 - i * 40, 360 - i * 90)
    stems.save(f"Plants/glowcap_{i + 1}")
    caps.save(f"Plants/glowcap_{i + 1}_light")
tubes(51).save("Plants/tubes_1")
tubes(57, 260, 240).save("Plants/tubes_2")
lettuce(61).save("Plants/lettuce_1")
bones(71).save("Plants/bones_1")
vines(81).save("Plants/vines_1")
vines(83, 220, 340).save("Plants/vines_2")
anemone(91, "c96a72").save("Plants/anemone_1")
anemone(93, "d8a860").save("Plants/anemone_2")
berrybush(101).save("Plants/berrybush")
berry().save("Items/berry")
for i in (1, 2, 3):
    berry(i).save(f"Items/berry_bitten_{i}")
berry_gone().save("Items/berry_gone")
