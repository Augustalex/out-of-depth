"""Draws the new kinds of fish. Each is cut into the same pieces as the original fish, on the same canvas.

    python3 Tools/art/fish.py
"""
from drawing import *


def part(species, name, paint, seed=1):
    canvas = Canvas(500, seed=seed)
    paint(canvas)
    canvas.save(f"Species/{species}_{name}")


def teeth(canvas, line, count, length, colour=LIP, lean=0.0, up=True, width=5, seed=3):
    """A row of thin, uneven teeth along a line."""
    random = np.random.default_rng(seed)
    points = curve(line)
    for t in np.linspace(0.04, 0.96, count):
        x, y = points[int(t * (len(points) - 1))]
        size = length * random.uniform(0.6, 1.15)
        tip = (x + lean * size + random.uniform(-2, 2), y - size if up else y + size)
        canvas._polygon([(x - width / 2, y), (x + width / 2, y), tip], rgb(colour) + (255,))


def eye(species, x, y, radius, white, pupil, brow=None, brow_colour=None, iris=None, tall=None, glint=True):
    def ball(c):
        c.dot(x, y, radius, white, tall or radius)
        if iris:
            c.dot(x, y, radius * 0.72, iris, (tall or radius) * 0.72)

    part(species, "eye", ball)

    def black(c):
        c.dot(x, y, radius * 0.42, pupil, radius * 0.52)
        if glint:
            c.dot(x + radius * 0.14, y - radius * 0.2, radius * 0.13, "ffffff")

    part(species, "pupil", black)
    if brow:
        part(species, "brow", lambda c: c.shape(brow, brow_colour))


def striker():
    """A pike: long, fast and full of teeth. Bites what bites you."""
    outline = [(44, 262), (90, 240), (170, 216), (262, 204), (342, 208), (404, 224), (462, 246), (490, 256, 1),
               (474, 268), (430, 272), (404, 274), (446, 284), (480, 284), (486, 292), (452, 304), (392, 306), (312, 306),
               (222, 300), (130, 284), (78, 278), (48, 280)]

    def body(c):
        line = c.shape(outline, "6f9a8d")

        def markings(d):
            d.shape([(40, 276), (140, 268), (260, 272), (380, 282), (500, 288), (500, 330), (40, 330)], "c9cbac")
            for x, top, low in ((120, 226, 262), (160, 214, 266), (204, 204, 268), (250, 198, 270), (296, 198, 268)):
                d.shape([(x, top - 8), (x + 16, top - 4), (x + 5, (top + low) / 2), (x + 11, low), (x - 7, low - 8),
                         (x - 5, (top + low) / 2)], "4d766e")

        c.only_inside(line, markings)
        c.shape([(404, 274), (440, 272), (480, 268), (484, 284), (446, 285)], DARK_MAROON)
        teeth(c, [(412, 272), (446, 271), (478, 266)], 9, 11, "f7efd8", up=False, width=4)
        teeth(c, [(420, 284), (450, 286), (482, 286)], 8, 15, "f7efd8", up=True, width=4.5, seed=8)
        c.stroke([(352, 222), (340, 250), (348, 284)], "4d766e", 5)
        c.stroke([(338, 226), (328, 250), (333, 276)], "4d766e", 3)

    part("striker", "body", body)
    part("striker", "fin_back", lambda c: c.shape(
        [(66, 262), (40, 236), (4, 196, 1), (18, 240), (28, 268), (18, 300), (2, 338, 1), (42, 302), (68, 278)], CORAL))
    part("striker", "fin_top", lambda c: [c.shape(
        [(150, 226), (128, 178, 1), (164, 188), (184, 162, 1), (206, 186), (232, 160, 1), (246, 190), (280, 176, 1),
         (276, 214), (220, 226)], CORAL)])
    part("striker", "fin_bottom", lambda c: [
        c.shape([(306, 298), (286, 334), (250, 354, 1), (262, 322), (278, 298)], CORAL),
        c.shape([(168, 288), (152, 314), (124, 326, 1), (134, 302), (144, 284)], CORAL)])
    eye("striker", 398, 236, 17, CREAM, MAROON, [(372, 214, 1), (398, 214), (428, 232, 1), (420, 238), (396, 226), (374, 224)],
        "4d766e")


def stonehead():
    """Slow, thick and stubborn. Swims in front and takes the blows."""
    outline = [(70, 262), (104, 224), (160, 170), (236, 138), (322, 132), (396, 152), (444, 196), (462, 246), (452, 298),
               (408, 346), (328, 372), (236, 372), (160, 344), (106, 302)]

    def body(c):
        line = c.shape(outline, "b98a72")

        def plates(d):
            d.shape([(40, 320), (160, 322), (300, 336), (480, 306), (480, 400), (40, 400)], "d8b394")
            d.shape([(268, 90), (500, 90), (500, 262), (440, 268), (392, 262), (352, 292), (300, 288), (272, 230), (262, 160)],
                    "8d9486")
            d.shape([(268, 90), (500, 90), (500, 178), (430, 178), (350, 158), (284, 164)], "a4ab9b")
            for crack in ([(300, 140), (312, 176), (300, 204), (318, 240)], [(384, 140), (372, 172), (386, 204)],
                          [(312, 176), (346, 184), (372, 172)], [(300, 204), (280, 212)]):
                d.stroke(crack, "666d62", 5)
            for x, y, r in ((130, 262, 13), (164, 232, 16), (168, 282, 15), (204, 204, 18), (208, 256, 18), (206, 306, 14),
                            (244, 222, 14), (250, 286, 16)):
                d.shape([(x - r, y), (x - r * 0.3, y - r), (x + r * 0.9, y - r * 0.5), (x + r * 0.8, y + r * 0.7),
                         (x - r * 0.2, y + r)], "a27560")

        c.only_inside(line, plates)
        # A mouth that has never smiled.
        c.shape([(396, 318), (420, 306), (452, 300), (462, 308), (456, 318), (424, 322), (404, 330)], "8f5d4e")
        c.stroke([(398, 322), (424, 313), (458, 309)], "5d352c", 4)

    part("stonehead", "body", body)
    part("stonehead", "fin_back", lambda c: c.shape(
        [(104, 236), (70, 212), (32, 214, 1), (44, 240), (34, 262), (44, 288), (30, 314, 1), (74, 312), (108, 290)], "96604f"))
    part("stonehead", "fin_top", lambda c: c.shape(
        [(150, 190), (140, 140, 1), (176, 152), (190, 112, 1), (218, 134), (240, 100, 1), (262, 142), (230, 170)], "96604f"))
    part("stonehead", "fin_bottom", lambda c: [
        c.shape([(300, 340), (322, 356), (300, 396), (262, 410, 1), (262, 372), (274, 344)], "96604f"),
        c.shape([(190, 346), (190, 376), (158, 392, 1), (160, 358)], "96604f")])
    eye("stonehead", 404, 226, 21, CREAM, MAROON, [(374, 196, 1), (404, 194), (436, 202, 1), (432, 222), (404, 222), (376, 216)],
        "666d62")


def raider():
    """One of the enemies: a piranha with war paint. Never makes friends."""
    outline = [(70, 254), (110, 222), (178, 180), (260, 162), (340, 170), (398, 204), (428, 240), (420, 256), (386, 262),
               (420, 274), (452, 278), (450, 298), (414, 330), (344, 350), (256, 348), (176, 320), (108, 284)]

    def body(c):
        line = c.shape(outline, "45211f")

        def paint(d):
            d.shape([(60, 300), (200, 300), (340, 326), (470, 300), (470, 380), (60, 380)], "582c29")
            for x in (214, 246, 278):
                d.shape([(x, 140), (x + 14, 146), (x + 4, 210), (x + 16, 262), (x + 2, 300), (x - 6, 262), (x - 8, 206)], LIP)

        c.only_inside(line, paint)
        c.shape([(352, 262), (392, 256), (428, 246), (436, 262), (446, 282), (404, 288), (366, 282)], DARK_MAROON)
        teeth(c, [(364, 262), (396, 257), (426, 247)], 7, 18, "e8c9a8", up=False, width=8, seed=5)
        teeth(c, [(378, 285), (410, 286), (448, 281)], 7, 24, "e8c9a8", up=True, width=9, seed=6)

    part("raider", "body", body)
    part("raider", "fin_back", lambda c: c.shape(
        [(96, 238), (62, 206), (18, 186, 1), (36, 220), (22, 232, 1), (44, 252), (20, 272, 1), (40, 284), (16, 322, 1),
         (66, 298), (98, 270)], RUST))
    part("raider", "fin_top", lambda c: c.shape(
        [(150, 206), (120, 156, 1), (158, 168), (162, 124, 1), (194, 154), (208, 108, 1), (232, 148), (256, 108, 1),
         (272, 152), (302, 128, 1), (304, 172), (230, 190)], RUST))
    part("raider", "fin_bottom", lambda c: [
        c.shape([(296, 330), (290, 372), (246, 398, 1), (254, 372), (236, 374, 1), (258, 336)], RUST),
        c.shape([(178, 312), (160, 346), (128, 352, 1), (150, 304)], RUST)])
    eye("raider", 356, 216, 19, "dfe6e0", "101c26", [(318, 184, 1), (352, 188), (386, 216, 1), (376, 222), (350, 202), (322, 200)],
        "2a1110", iris="6f9fc4")


def brute():
    """The enemies' heavy: wears the skull of something bigger."""
    outline = [(60, 266), (100, 230), (150, 172), (222, 134), (300, 126), (372, 146), (420, 192), (446, 250), (452, 306),
               (420, 354), (344, 382), (248, 384), (160, 352), (100, 304)]

    def body(c):
        line = c.shape(outline, "3b1c1b")

        def paint(d):
            d.shape([(40, 330), (200, 336), (340, 352), (480, 320), (480, 410), (40, 410)], "4e2725")
            for x, y, r in ((130, 268, 12), (166, 238, 15), (172, 290, 14), (210, 214, 16), (214, 266, 16), (212, 318, 13)):
                d.dot(x, y, r, "2c1312")

        c.only_inside(line, paint)
        c.shape([(352, 316), (404, 306), (450, 300), (456, 330), (430, 356), (376, 352)], DARK_MAROON)
        teeth(c, [(364, 316), (404, 308), (450, 302)], 6, 22, "e8c9a8", up=False, width=12, seed=15)
        teeth(c, [(384, 353), (418, 352), (446, 338)], 5, 26, "e8c9a8", up=True, width=12, seed=16)
        # The skull.
        c.shape([(256, 118, 1), (300, 104), (364, 118), (424, 160), (462, 222), (470, 272, 1), (446, 266), (440, 290, 1),
                 (416, 266), (408, 292, 1), (386, 266), (376, 290, 1), (356, 258), (330, 250), (302, 214), (276, 170)], BONE)
        c.shape([(352, 178), (380, 168), (412, 192), (418, 222), (392, 234), (362, 220)], DARK_MAROON)
        c.stroke([(288, 128), (312, 150), (306, 176)], "a59f7c", 4)
        c.stroke([(424, 184), (436, 204), (432, 226)], "a59f7c", 4)

    part("brute", "body", body)
    part("brute", "fin_back", lambda c: c.shape(
        [(96, 240), (58, 206), (10, 200, 1), (30, 236), (12, 262, 1), (34, 286), (10, 332, 1), (60, 320), (100, 292)], RUST))
    part("brute", "fin_top", lambda c: c.shape(
        [(140, 192), (112, 146, 1), (150, 150), (152, 104, 1), (186, 130), (206, 84, 1), (228, 118), (256, 84, 1), (264, 130),
         (220, 160)], RUST))
    part("brute", "fin_bottom", lambda c: [
        c.shape([(296, 356), (300, 398), (248, 428, 1), (256, 396), (230, 402, 1), (256, 360)], RUST),
        c.shape([(180, 346), (166, 384), (130, 388, 1), (152, 336)], RUST)])
    eye("brute", 386, 202, 17, "dfe6e0", "101c26", iris="c4573c")


def lancer():
    """The enemies' guard: a swordfish with a lance of bone."""
    outline = [(50, 260), (100, 238), (170, 212), (240, 200), (302, 206), (346, 226), (372, 246), (366, 262), (338, 268),
               (362, 278), (356, 292), (312, 304), (236, 310), (160, 298), (96, 276)]

    def body(c):
        c.shape([(330, 240), (380, 244), (440, 248), (498, 246, 1), (440, 260), (384, 264), (336, 262)], BONE)
        c.stroke([(352, 251), (420, 253), (480, 249)], "a59f7c", 3)
        for x in (392, 418, 444):
            c.stroke([(x, 246), (x + 5, 261)], "a59f7c", 2.5)
        line = c.shape(outline, "502522")

        def paint(d):
            d.shape([(40, 284), (180, 276), (300, 284), (400, 280), (400, 330), (40, 330)], "6a3530")
            for x in (150, 184, 218):
                d.shape([(x, 190), (x + 10, 196), (x + 34, 252), (x + 10, 308), (x, 306), (x + 20, 252)], LIP)

        c.only_inside(line, paint)
        c.stroke([(306, 272), (334, 268), (362, 272)], DARK_MAROON, 6)
        teeth(c, [(316, 270), (336, 269), (356, 270)], 5, 9, "e8c9a8", up=False, width=4)

    part("lancer", "body", body)
    part("lancer", "fin_back", lambda c: c.shape(
        [(80, 250), (52, 214), (22, 160, 1), (28, 214), (42, 256), (26, 304), (14, 356, 1), (52, 306), (80, 270)], RUST))
    part("lancer", "fin_top", lambda c: c.shape(
        [(156, 220), (124, 176), (120, 122, 1), (164, 146), (204, 178), (262, 192), (266, 212), (200, 222)], RUST))
    part("lancer", "fin_bottom", lambda c: [
        c.shape([(270, 300), (252, 344), (206, 378, 1), (222, 330), (232, 300)], RUST)])
    eye("lancer", 306, 236, 15, "dfe6e0", "101c26", [(280, 216, 1), (304, 214), (332, 236, 1), (324, 240), (302, 226), (282, 228)],
        "2a1110", iris="d9a53f")


for draw in (striker, stonehead, raider, brute, lancer):
    draw()
