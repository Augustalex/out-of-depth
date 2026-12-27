"""Draws the parts of the monsters that guard the ways out.

    python3 Tools/art/monsters.py
"""
from drawing import *


def crab():
    """A hermit crab that found a cooking pot. The pot is the original drawing."""
    shell, light, dark = "b5533c", "d98a62", "6e2a24"

    def save(name, size, paint, seed=1):
        c = Canvas(*size, seed=seed)
        paint(c)
        c.save(f"Monsters/crab_{name}")

    def body(c):
        line = c.shape([(70, 150), (110, 80), (220, 44), (350, 50), (440, 100), (466, 170), (420, 236), (300, 264), (160, 252), (90, 212)], shell)
        c.only_inside(line, lambda d: [d.shape([(40, 210), (250, 226), (500, 190), (500, 300), (40, 300)], light),
                                       *[d.dot(x, y, r, dark) for x, y, r in ((160, 110, 9), (200, 86, 7), (250, 100, 10), (310, 80, 7), (190, 140, 6), (290, 128, 6))]])
        c.stroke([(330, 196), (370, 214), (412, 196)], dark, 8)
        for x in (346, 366, 386):
            c._polygon([(x - 7, 204), (x + 7, 204), (x, 226)], rgb("f4dcc0") + (255,))
        for x, y in ((370, 60), (430, 88)):
            c.stroke([(x, y + 16), (x + 4, y - 20), (x + 12, y - 44)], shell, 16, taper=False)

    save("body", (540, 300), body)
    save("eye", (100, 100), lambda c: [c.dot(50, 50, 34, CREAM), c.dot(58, 48, 15, MAROON, 18), c.dot(64, 40, 5, "ffffff"),
                                       c.shape([(12, 26, 1), (48, 12), (92, 40, 1), (88, 48), (46, 30), (14, 38)], dark)])
    save("limb", (300, 90), lambda c: [c.shape([(10, 45), (40, 16), (150, 18), (260, 26), (290, 46), (260, 66), (150, 74), (40, 74)], shell),
                                       c.shape([(40, 54), (150, 56), (262, 54), (150, 72), (46, 70)], light)])
    save("leg", (300, 80), lambda c: [c.shape([(8, 38), (40, 14), (140, 16), (240, 30), (296, 44, 1), (236, 48), (140, 58), (40, 62)], shell),
                                      c.stroke([(40, 30), (140, 28), (250, 40)], light, 6)])

    def palm(c):
        c.shape([(30, 150), (60, 70), (160, 40), (260, 70), (330, 60), (440, 100), (500, 170, 1), (420, 156), (330, 160), (300, 190), (290, 250), (200, 280), (90, 250)], shell)
        c.shape([(80, 110), (160, 66), (240, 84), (180, 110), (110, 140)], light)
        for x, y in ((350, 158), (386, 154), (424, 156), (458, 160)):
            c._polygon([(x - 13, y - 6), (x + 13, y - 4), (x + 4, y + 22)], rgb("f4dcc0") + (255,))
        for x, y in ((130, 200), (170, 224), (210, 200)):
            c.dot(x, y, 9, dark)

    save("claw", (520, 310), palm)
    save("finger", (300, 160), lambda c: [c.shape([(14, 60), (60, 30), (150, 60), (230, 50), (290, 14, 1), (264, 90), (170, 132), (70, 124)], shell),
                                          c.stroke([(50, 100), (150, 114), (240, 82)], light, 9),
                                          *[c._polygon([(x - 11, y + 5), (x + 11, y + 4), (x + 2, y - 18)], rgb("f4dcc0") + (255,)) for x, y in ((130, 58), (170, 62), (210, 56))]])


def jelly():
    """A jellyfish the size of a house, with a storm inside."""
    c = Canvas(900, 620, 3)
    line = c.shape([(40, 470), (66, 300), (180, 130), (340, 50), (450, 36), (560, 50), (720, 130), (834, 300), (860, 470),
                    (800, 520), (740, 486), (680, 536), (610, 494), (540, 546), (450, 500), (360, 546), (290, 494), (220, 536), (160, 486), (100, 520)], "5a6fa8")

    def paint(d):
        r = d.random
        for i in range(44):
            t = r.uniform(-1, 1)
            d.brush([(450 + t * 150, 60 + abs(t) * 40), (450 + t * 300, 240), (450 + t * 400, 480)], mix("7f92c4", "44558a", r.random()), r.uniform(12, 26), 0.6)
        for t in (-0.8, -0.45, 0, 0.45, 0.8):
            d.stroke([(450 + t * 120, 60), (450 + t * 330, 250), (450 + t * 420, 500)], "9fb0dc", 7)

    c.only_inside(line, paint)
    c.save("Monsters/jelly_bell")
    c = Canvas(700, 420, 5)
    for t in (-1, 1, 0):
        x = 350 + t * 160
        c.shape([(x, 40), (x + 96, 110), (x + 110, 230), (x + 40, 330), (x, 360), (x - 40, 330), (x - 110, 230), (x - 96, 110)], "e9a06a")
        c.shape([(x, 80), (x + 60, 130), (x + 66, 220), (x, 310), (x - 66, 220), (x - 60, 130)], "ffd48c")
    c.save("Monsters/jelly_heart")
    c = Canvas(64, 512, 7)
    c._polygon([(10, 0), (54, 0), (46, 512), (18, 512)], rgb("8496c8") + (255,))
    c._polygon([(24, 0), (38, 0), (36, 512), (28, 512)], rgb("cfdaf4") + (255,))
    c.save("Monsters/jelly_tentacle")
    c = Canvas(220, 900, 9)
    r = c.random
    for i in range(26):
        y = i * 34
        s = 1 if i % 2 else -1
        c.brush([(110, y), (110 + s * r.uniform(40, 90), y + 34), (110 + s * 20, y + 90)], mix("c77f9a", "f0bcc0", r.random()), r.uniform(18, 32), 0.3)
    c.save("Monsters/jelly_frill")


def warden():
    """An angler like the player, but old, huge and scarred. Uses the player's pieces, so this only adds marks."""
    c = Canvas(500)
    for line in ([(150, 190), (178, 214), (186, 246)], [(174, 182), (200, 208), (210, 244)], [(118, 226), (150, 250), (160, 280)]):
        c.stroke(line, "c79a86", 6)
    for a, b in (((156, 214), (176, 206)), ((166, 232), (190, 224)), ((184, 206), (206, 198))):
        c.line([a, b], "c79a86", 3.5)
    c.save("Monsters/warden_scars")
    c = Canvas(300)
    c.shape([(30, 214), (22, 90, 1), (86, 150), (150, 50, 1), (214, 150), (278, 90, 1), (270, 214), (150, 236)], "b8963e", "3a2a12", 7)
    c.shape([(34, 200), (150, 220), (266, 200), (268, 224), (150, 246), (34, 224)], "8a6a28")
    for x, y in ((22, 86), (150, 44), (278, 86)):
        c.dot(x, y, 15, "b5453a")
    for x in (90, 150, 210):
        c.dot(x, 196, 11, "b5453a")
    c.save("Monsters/warden_crown")


def far_away():
    """Large animals in the distance, in shades of white for the colour of the water. They swim to the left."""
    light, middle, dark = "ffffff", "d6d6d6", "a8a8a8"

    c = Canvas(1500, 620)
    body = [(30, 330), (60, 250), (170, 190), (380, 150), (640, 140), (900, 170), (1150, 235), (1360, 300), (1470, 318),
            (1470, 346), (1340, 372), (1100, 420), (860, 470), (600, 500), (360, 490), (160, 440), (60, 390)]
    line = c.shape(body, middle)
    c.only_inside(line, lambda d: (
        d.shape([(0, 360), (200, 372), (420, 380), (700, 400), (980, 410), (1200, 396), (1100, 640), (0, 640)], light),
        [d.stroke([(70 + i * 16, 392 + i * 13), (330 + i * 20, 414 + i * 14), (690 + i * 8, 430 + i * 12)], dark, 5) for i in range(6)],
        d.stroke([(36, 340), (150, 352), (270, 330), (330, 300)], dark, 9),
        d.dot(352, 318, 11, dark)))
    c.shape([(820, 172), (900, 112), (956, 104), (940, 150), (985, 196)], middle)
    c.shape([(430, 440), (520, 470), (620, 560), (690, 612), (600, 606), (480, 550), (400, 480)], dark)
    c.save("Monsters/far_whale")

    c = Canvas(400, 420)
    c.shape([(10, 196), (120, 190), (210, 150), (300, 60), (386, 14), (372, 110), (318, 206), (374, 300), (388, 404),
             (296, 350), (206, 262), (120, 226), (10, 222)], middle)
    c.stroke([(60, 208), (200, 206), (300, 206)], dark, 7)
    c.save("Monsters/far_fluke")

    c = Canvas(1000, 560)
    c.shape([(120, 290), (210, 232), (330, 190), (470, 90), (600, 24), (640, 34), (610, 150), (640, 236), (720, 268), (720, 296),
             (640, 326), (600, 400), (640, 520), (606, 540), (470, 470), (330, 392), (210, 346)], middle)
    c.shape([(210, 256), (420, 216), (600, 250), (690, 280), (600, 312), (420, 356), (210, 324)], light)
    c.stroke([(700, 282), (820, 276), (980, 300)], dark, 9)
    for s in (-1, 1):
        c.shape([(146, 288 + 20 * s), (112, 288 + 40 * s), (84, 288 + 34 * s), (120, 288 + 14 * s)], dark)
        for x in (300, 326, 352):
            c.stroke([(x, 288 + 20 * s), (x - 8, 288 + 48 * s)], dark, 6)
    c.save("Monsters/far_ray")

    c = Canvas(560, 1100)
    for x, bend, length in ((130, -40, 860), (200, 30, 1010), (268, -24, 1060), (330, 40, 980), (420, 26, 880)):
        c.brush([(x, 210), (x + bend, 420), (x - bend * 0.8, 640), (x + bend * 0.5, length)], dark, 26, 0.7)
    line = c.shape([(20, 236), (46, 120), (150, 36), (280, 14), (410, 36), (514, 120), (540, 236), (470, 262), (410, 236),
                    (340, 268), (280, 240), (216, 268), (150, 236), (90, 262)], middle)
    c.only_inside(line, lambda d: (
        d.shape([(110, 170), (170, 80), (280, 50), (330, 60), (220, 110), (160, 200)], light),
        [d.stroke([(280 + s * 20, 40), (280 + s * 110, 120), (280 + s * 150, 240)], dark, 6) for s in (-1.5, -0.7, 0, 0.7, 1.5)]))
    c.save("Monsters/far_jelly")


crab()
jelly()
warden()
far_away()
