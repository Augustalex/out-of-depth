"""Draws things to find, homes, what the enemies build, and icons.

    python3 Tools/art/things.py
"""
from drawing import *

INK = "18222a"


def items():
    c = Canvas(200)
    line = c.shape([(38, 112), (52, 66), (100, 44), (152, 64), (168, 112), (140, 150), (84, 156)], "7d8c86", INK, 4)
    c.only_inside(line, lambda d: [d.shape([(30, 120), (100, 130), (180, 110), (180, 180), (30, 180)], "56645f"),
                                   d.shape([(62, 78), (96, 58), (118, 66), (84, 88)], "a9b6ad")])
    c.stroke([(38, 112), (52, 66), (100, 44), (152, 64), (168, 112)], INK, 3)
    c.save("Items/item_pebble")

    c = Canvas(200)
    for angle, length in ((-0.5, 150), (0.02, 172), (0.52, 146)):
        d = np.array([np.cos(angle), np.sin(angle)])
        a, b = np.array([100, 100]) - d * length / 2, np.array([100, 100]) + d * length / 2
        c._polygon(ribbon(np.linspace(a, b, 12), [15, 13, 9, 2]), rgb("3b2740") + (255,))
        c._polygon(ribbon(np.linspace(a + 3, b, 12), [4, 4, 3, 1]), rgb("9a6f9c") + (255,))
    c.save("Items/item_needle")

    c = Canvas(240)
    for angle in np.linspace(0, 2 * np.pi, 9)[:-1]:
        x, y = 120 + np.cos(angle) * 78, 120 + np.sin(angle) * 78
        c.line([(120 + np.cos(angle) * 55, 120 + np.sin(angle) * 55), (x, y)], "2b2f33", 15)
        c.dot(x + np.cos(angle) * 6, y + np.sin(angle) * 6, 10, "c9b06a")
    c.dot(120, 120, 64, "1b1f22")
    c.dot(120, 120, 59, "3f484d")
    line = curve([(66, 130), (120, 140), (176, 128), (160, 170), (120, 182), (80, 168)], True)
    c._polygon(line, rgb("2b3237") + (255,))
    c.shape([(84, 88), (108, 72), (118, 80), (96, 100), (86, 102)], "7f8c90")
    c.line([(62, 122), (178, 118)], "23282b", 5)
    c.save("Items/item_bomb")

    # A can of fermented herring, about to burst. Swedes know.
    c = Canvas(260, 220)
    c.shape([(36, 74), (32, 112), (38, 156), (128, 176), (222, 156), (228, 112), (224, 74)], "c4502f", INK, 5)
    c.shape([(34, 98), (130, 116), (227, 98), (227, 136), (130, 154), (34, 136)], CREAM)
    c.dot(130, 72, 97, INK, 34)
    c.dot(130, 70, 93, "b9a25c", 31)
    c.dot(130, 62, 74, "e6d391", 24)
    c.dot(112, 55, 24, "f7eec4", 8)
    for i, mark in enumerate("SUR!"):
        x = 78 + i * 29
        letters = {"S": [[(18, 2), (6, 0), (3, 8), (16, 14), (13, 24), (0, 23)]], "U": [[(0, 0), (1, 18), (9, 24), (17, 18), (17, 0)]],
                   "R": [[(1, 24), (1, 0), (14, 3), (13, 11), (2, 13), (16, 24)]], "!": [[(6, 0), (6, 15)], [(6, 22), (6, 23)]]}[mark]
        for stroke in letters:
            c.line(curve([(x + a, 116 + b + i % 2) for a, b in stroke]), "8c2f1d", 6)
    for x, s in ((56, 1), (206, -1)):
        c.stroke([(x, 34), (x - 10 * s, 20), (x - 2 * s, 6)], "9fb35a", 7)
    c.stroke([(130, 28), (138, 15), (128, 2)], "9fb35a", 7)
    c.save("Items/item_stink")

    c = Canvas(200, 240)
    c.shape([(100, 28), (142, 80), (164, 142), (140, 204), (100, 220), (60, 204), (36, 142), (58, 80)], "2c2740", INK, 5)
    c.shape([(74, 96), (90, 72), (96, 84), (80, 130), (66, 136)], "6b5f94")
    c.shape([(84, 34), (100, 10), (118, 34), (112, 50), (88, 50)], "4b4168", INK, 4)
    c.stroke([(120, 200), (142, 176), (150, 146)], "433a63", 5)
    c.save("Items/item_smoke")


def food():
    def can(name, colour, open_):
        c = Canvas(280, 240)
        c.shape([(44, 70), (44, 190), (140, 216), (236, 190), (236, 70)], colour, INK, 5, smooth=False)
        c.dot(140, 190, 96, INK, 28)
        c.dot(140, 188, 92, mix(colour, INK, 0.25), 25)
        c._polygon([(48, 72), (232, 72), (232, 186), (48, 186)], rgb(colour) + (255,))
        c.shape([(48, 104), (140, 128), (232, 104), (232, 166), (140, 190), (48, 166)], CREAM)
        c.shape([(98, 146), (128, 132), (164, 136), (180, 148), (196, 136), (196, 164), (180, 154), (160, 166), (124, 164)], "cd7161")
        c.dot(116, 146, 3.5, INK)
        for x in (60, 78):
            c.stroke([(x, 82), (x, 178)], mix(colour, "ffffff", 0.35), 6)
        c.dot(140, 70, 96, INK, 28)
        if open_:
            c.dot(140, 69, 91, "9aa6a3", 25)
            c.dot(140, 72, 80, "3a2320", 20)
        else:
            c.dot(140, 68, 92, "c3cdc8", 25)
            c.dot(140, 68, 74, "a6b2ae", 18)
            c.stroke([(124, 66), (140, 58), (158, 66), (140, 74), (126, 68)], "6d7a78", 5)
        c.save(f"Items/{name}")

    can("food_can", "3f7f86", False)
    can("food_can_open", "3f7f86", True)

    def jar(name, lid):
        c = Canvas(220, 290)
        c.shape([(40, 80), (30, 110), (30, 250), (50, 274), (170, 274), (190, 250), (190, 110), (180, 80)], "a9c4bb", INK, 5)
        c.shape([(42, 116), (42, 246), (56, 262), (164, 262), (178, 246), (178, 116)], "7fa39b")
        for y, lean in ((142, 6), (176, -6), (210, 5), (240, -3)):
            c.shape([(56, y + lean), (100, y - 13), (150, y - lean), (166, y + 5), (110, y + 13)], "c9d2cf")
            c.stroke([(60, y + lean), (106, y - 3), (160, y)], "51696c", 5)
        c.shape([(62, 170), (158, 170), (158, 226), (62, 226)], CREAM, None, smooth=False)
        for i, letter in enumerate(([(16, 2), (5, 0), (2, 8), (14, 14), (12, 24), (0, 23)], [(4, 0), (4, 24)], [(0, 0), (0, 24), (12, 24)], [(0, 0), (0, 24), (12, 24)])):
            c.line(curve([(74 + i * 21 + a, 186 + b) for a, b in letter]), "2e5a63", 5)
        c.stroke([(46, 124), (44, 180), (48, 244)], "dcebe2", 7)
        if lid:
            c.shape([(36, 40), (184, 40), (190, 84), (30, 84)], "c9a24e", INK, 5, smooth=False)
            c.stroke([(44, 54), (176, 54)], "ecd08a", 6)
        else:
            c.dot(110, 82, 76, INK, 17)
            c.dot(110, 82, 70, "3c5753", 12)
        c.save(f"Items/{name}")

    jar("food_jar", True)
    jar("food_jar_open", False)

    for i, (paint) in enumerate((
            lambda c: c.shape([(14, 44), (30, 18), (62, 14), (82, 36), (70, 66), (34, 72)], "d98a6c"),
            lambda c: c.shape([(12, 30), (48, 14), (84, 34), (76, 58), (44, 48), (18, 60)], "c9d2cf"),
            lambda c: c.shape([(20, 26), (60, 16), (80, 46), (56, 76), (22, 62)], "b5b45f"))):
        c = Canvas(96)
        paint(c)
        c.stroke([(34, 40), (50, 34), (64, 42)], ("f2b89a", "f4f7f3", "dfe08c")[i], 6)
        c.save(f"Items/crumb_{i + 1}")


def homes():
    # A big sea snail's shell.
    c = Canvas(720, 520)
    c.shape([(36, 470), (60, 330), (170, 190), (330, 120), (480, 150), (596, 250), (660, 390), (640, 480), (420, 516), (180, 510)],
            "d9a184", INK, 6)
    spiral = curve([(60, 330), (170, 190), (330, 120), (480, 150), (596, 250), (660, 390), (640, 480), (420, 516), (180, 510), (36, 470)], True)

    def bands(d):
        for i, x in enumerate((250, 350, 440, 520, 590)):
            d.stroke([(x - 40, 100), (x + 10 - i * 4, 240), (x - 50 - i * 14, 380), (x - 150 - i * 20, 520)], "bd7c66", 26)
        d.shape([(60, 520), (260, 470), (500, 490), (700, 440), (700, 560), (60, 560)], "b97c68")
        d.stroke([(90, 320), (190, 212), (330, 146), (470, 172)], "f2cdb0", 15)

    c.only_inside(spiral, bands)
    c.shape([(330, 118), (352, 62), (420, 22, 1), (440, 80), (482, 150)], "c98a72", INK, 6)
    c.stroke([(362, 84), (392, 92), (436, 84)], "a86a58", 9)
    c.shape([(70, 480), (64, 380), (128, 296), (220, 286), (286, 340), (300, 430), (268, 500)], "f4d9c3", INK, 5)
    c.shape([(96, 486), (96, 398), (142, 330), (212, 322), (256, 366), (264, 440), (240, 500)], "3b2230")
    c.save("Homes/home_shell")

    # The dark insides that get drawn over the boot and the pot when somebody lives there.
    c = Canvas(300)
    for i in range(3):
        c.shape([(150 - 60 + i * 60 - 16, 160), (150 - 60 + i * 60, 128), (150 - 60 + i * 60 + 16, 160), (150 - 60 + i * 60, 186)], CORAL)
    c.save("Homes/home_sign")


def enemy_things():
    # A pole of skulls that marks what belongs to the raiders.
    c = Canvas(420, 760)
    c.stroke([(206, 756), (214, 560), (202, 330), (212, 90)], "3a2a22", 26, taper=False)
    c.stroke([(196, 750), (204, 560), (193, 330), (203, 96)], "5b4334", 7)
    for y, s, flip in ((610, 1.0, 1), (430, 1.12, -1), (240, 1.28, 1)):
        def p(x, dy):
            return (210 + x * s * flip, y + dy * s)
        c.shape([p(-96, -26), p(-50, -66), p(20, -72), p(84, -40), p(136, 8), p(86, 20), p(40, 46), p(-30, 56), p(-84, 34)], BONE, INK, 5)
        c.dot(*p(28, -14), 19 * s, DARK_MAROON, 22 * s)
        c.stroke([p(52, 22), p(92, 12), p(130, 8)], INK, 5)
        for x in (62, 80, 98, 114):
            c._polygon([p(x - 6, 13), p(x + 6, 11), p(x + 1, 30)], rgb(BONE) + (255,))
        c.stroke([p(-86, -4), p(-40, -10), p(-10, 26)], "a59f7c", 5)
    c.stroke([(120, 330), (160, 352), (260, 340), (304, 316)], "7a5a3a", 13, taper=False)
    c.stroke([(118, 520), (170, 536), (250, 530), (300, 506)], "7a5a3a", 13, taper=False)
    c.save("Enemies/totem")

    # The bars of a cage, drawn in front of whoever is inside.
    c = Canvas(640, 560)
    c.shape([(30, 70), (610, 70), (610, 104), (30, 104)], "2f2a30", INK, 5, smooth=False)
    c.shape([(30, 500), (610, 500), (610, 540), (30, 540)], "2f2a30", INK, 5, smooth=False)
    for x in range(56, 600, 66):
        c._polygon([(x, 100), (x + 17, 100), (x + 17, 504), (x, 504)], rgb("3d373f") + (255,))
        c._polygon([(x + 3, 100), (x + 7, 100), (x + 7, 504), (x + 3, 504)], rgb("6d6470") + (255,))
    c.stroke([(320, 70), (300, 40), (320, 14), (342, 40), (320, 70)], "3d373f", 13, taper=False)
    for x in (60, 330, 570):
        c.stroke([(x, 108), (x + 6, 140), (x - 2, 190)], "8a4a2e", 9)
    c.save("Enemies/cage")
    c = Canvas(150, 170)
    c.stroke([(44, 80), (44, 40), (75, 18), (106, 40), (106, 80)], "6d6470", 13, taper=False)
    c.shape([(24, 76), (126, 76), (126, 154), (24, 154)], "8a6a3a", INK, 5, smooth=False)
    c.dot(75, 106, 11, INK)
    c.line([(75, 108), (75, 134)], INK, 9)
    c.save("Enemies/lock")

    # Cracks to draw on top of the wall that explosives open.
    c = Canvas(600, seed=4)
    r = c.random
    def crack(x, y, angle, length, thick):
        line = [(x, y)]
        for _ in range(6):
            angle += r.normal() * 0.45
            x, y = x + np.cos(angle) * length / 6, y + np.sin(angle) * length / 6
            line.append((x, y, 1))
        c.line(curve(line), "0c1416", thick, taper=True)
        c.line(curve([(a[0] + 3, a[1] + 4, 1) for a in line]), "8fb3a4", thick * 0.25, taper=True)
        if thick > 6:
            for i in (2, 4):
                crack(line[i][0], line[i][1], angle + r.choice([-1, 1]) * r.uniform(0.6, 1.2), length * 0.55, thick * 0.55)
    for angle in np.linspace(0, 2 * np.pi, 8)[:-1]:
        crack(300, 300, angle, 270, 15)
    c.save("Enemies/cracks")


def icons():
    """In chalk, like the title."""
    def icon(name, *lines, dots=(), fill=(), width=9):
        c = Canvas(128)
        for shape, colour in fill:
            c.shape(shape, colour)
        for line in lines:
            c.line(curve(line), CHALK, width)
        for x, y, size in dots:
            c.dot(x, y, size, CHALK)
        c.save(f"Icons/icon_{name}")

    icon("eye", [(12, 64), (38, 36), (66, 28), (96, 38), (118, 64), (92, 90), (64, 98), (34, 90), (12, 64)], dots=[(66, 63, 15)])
    icon("eye_shut", [(12, 58), (38, 80), (66, 88), (96, 78), (118, 56)], [(34, 82), (26, 98)], [(66, 90), (66, 108)], [(96, 82), (106, 98)])
    icon("hungry", [(18, 64), (50, 40), (84, 44), (106, 64), (84, 86), (50, 88), (18, 64)], [(106, 64), (120, 48)], [(106, 64), (120, 82)],
         [(56, 50), (56, 78)], [(72, 50), (72, 80)], [(88, 54), (88, 76)], dots=[(36, 60, 5)], width=7)
    icon("angry", [(24, 32), (44, 48), (30, 66)], [(98, 26), (84, 46), (102, 62)], [(40, 100), (52, 82), (66, 98)], [(80, 98), (92, 82)], width=11)
    icon("heart", fill=[([(64, 44), (84, 20), (112, 34), (108, 66), (64, 110, 1), (20, 66), (16, 34), (44, 20)], CORAL)])
    icon("sleep", [(24, 40), (56, 38), (26, 78), (60, 76)], [(74, 20), (98, 18), (76, 48), (100, 46)], width=9)
    icon("bite", [(16, 38), (40, 24), (66, 20), (94, 26), (114, 42)], [(20, 42), (34, 76), (46, 34)], [(50, 32), (64, 84), (78, 32)],
         [(82, 34), (96, 76), (108, 44)], width=8)
    icon("shield", [(64, 14), (106, 30), (102, 74), (64, 114), (26, 74), (22, 30), (64, 14)], [(64, 34), (64, 92)], width=9)
    icon("leaf", [(24, 104), (44, 60), (104, 20), (98, 72), (50, 92), (32, 90)], [(24, 104), (60, 66), (90, 40)], width=8)
    icon("home", [(18, 96), (16, 58), (48, 26), (90, 28), (114, 62), (110, 98), (18, 96)], [(46, 96), (46, 72), (64, 62), (80, 74), (80, 96)], width=8)
    icon("skull", [(24, 60), (36, 28), (68, 18), (100, 32), (106, 62), (90, 82), (88, 104), (42, 104), (40, 82), (24, 60)],
         [(56, 104), (56, 90)], [(72, 104), (72, 90)], dots=[(48, 58, 10), (82, 58, 10)], width=8)
    icon("exit", [(20, 30), (64, 58), (108, 28)], [(20, 62), (64, 90), (108, 60)], width=11)
    icon("star", [(64, 14, 1), (76, 50, 1), (114, 52, 1), (84, 74, 1), (96, 110, 1), (64, 88, 1), (32, 110, 1), (44, 74, 1), (14, 52, 1), (52, 50, 1), (64, 14, 1)], width=8)
    icon("arrow", [(16, 64), (104, 64)], [(76, 34), (106, 64), (76, 94)], width=11)
    icon("swirl", [(66, 64), (74, 56), (64, 48), (50, 58), (54, 78), (76, 82), (92, 62), (80, 36), (50, 32), (28, 54), (34, 90), (66, 104)], width=9)
    icon("boulder", [(20, 90), (24, 48), (60, 24), (100, 38), (110, 84), (72, 104), (20, 90)], [(48, 50), (62, 66), (56, 84)], width=9)
    icon("bubble", [(64, 12), (104, 26), (116, 60), (98, 92), (62, 98), (44, 112), (44, 94), (18, 74), (14, 42), (34, 18), (64, 12)], width=6)
    c = Canvas(128)
    c.shape([(64, 8), (106, 22), (120, 58), (100, 92), (60, 98), (40, 120, 1), (40, 94), (14, 74), (10, 40), (32, 16)], "16222c")
    c.stroke([(64, 8), (106, 22), (120, 58), (100, 92), (60, 98), (40, 120, 1), (40, 94), (14, 74), (10, 40), (32, 16), (64, 8)], CHALK, 5, taper=False)
    c.save("Icons/icon_thought")
    c = Canvas(128)
    c.dot(64, 64, 58, CHALK)
    c.save("Icons/dot")
    c = Canvas(160)
    c.stroke([(80, 14), (128, 30), (146, 80), (126, 130), (78, 146), (30, 128), (14, 78), (32, 30), (80, 13)], CHALK, 6, taper=False)
    c.save("Icons/slot")


def stones():
    c = Canvas(560, seed=12)
    r = c.random
    edge = [(280 + np.cos(a) * r.uniform(238, 268), 280 + np.sin(a) * r.uniform(238, 268)) for a in np.linspace(0, 2 * np.pi, 15)[:-1]]
    line = c.shape(edge, "a5a8a0")

    def paint(d):
        for _ in range(150):
            x, y = d.random.uniform(0, 560, 2)
            shade = mix("c9cbc0", "5f6460", np.clip((y + x * 0.3) / 700 + d.random.normal() * 0.13, 0, 1))
            a = d.random.uniform(-0.5, 0.25)
            n = d.random.uniform(50, 130)
            d.brush([(x - n * np.cos(a), y + n * np.sin(a)), (x, y - 9), (x + n * np.cos(a), y - n * np.sin(a))], shade, d.random.uniform(14, 40), 0.6)

    c.only_inside(line, paint)
    c.save("Environment/boulder")

    # A puff of cloud, flat like everything else but frayed at the edge.
    c = Canvas(256, seed=5)
    for a in np.linspace(0, 2 * np.pi, 12)[:-1]:
        c.dot(128 + np.cos(a) * 66, 128 + np.sin(a) * 66, c.random.uniform(34, 52), "ffffff")
    c.dot(128, 128, 84, "ffffff")
    c.save("Fx/puff")

    # For the thought that somebody was just eaten.
    c = Canvas(128)
    c.line([(64, 16), (62, 78)], CHALK, 15)
    c.dot(63, 104, 10, CHALK)
    c.save("Icons/icon_shock")


items()
food()
stones()
homes()
enemy_things()
icons()
