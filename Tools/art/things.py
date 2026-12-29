"""Draws things to find, what the enemies build, and icons.

    python3 Tools/art/things.py
"""
from drawing import *

INK = "18222a"


def items():
    c = Canvas(200)
    # Paler than any ground it lies on.
    line = c.shape([(38, 112), (52, 66), (100, 44), (152, 64), (168, 112), (140, 150), (84, 156)], "a4aa99", INK, 5)
    c.only_inside(line, lambda d: [d.shape([(30, 118), (100, 134), (180, 108), (180, 180), (30, 180)], "717e76"),
                                   d.shape([(62, 80), (96, 57), (122, 64), (84, 90)], "d3d6c2"),
                                   d.dot(134, 92, 5, "717e76"), d.dot(118, 108, 3.5, "717e76"), d.dot(70, 108, 4, "717e76")])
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

    # A grate across a tunnel. It slides up into the roof.
    c = Canvas(280, 1500)
    for x in (52, 140, 228):
        c._polygon([(x - 15, 20), (x + 15, 20), (x + 15, 1420), (x, 1490), (x - 15, 1420)], rgb(INK) + (255,))
        c._polygon([(x - 10, 26), (x + 10, 26), (x + 10, 1418), (x, 1472), (x - 10, 1418)], rgb("3d373f") + (255,))
        c._polygon([(x - 7, 26), (x - 3, 26), (x - 3, 1418), (x - 7, 1418)], rgb("6d6470") + (255,))
    for y in range(80, 1400, 165):
        c.shape([(18, y), (262, y - 4), (262, y + 24), (18, y + 28)], "2f2a30", INK, 4, smooth=False)
        for x in (52, 140, 228):
            c.dot(x, y + 12, 7, "6d6470")
    for x, y in ((56, 300), (222, 640), (138, 930), (60, 1180), (230, 160)):
        c.stroke([(x, y), (x + 5, y + 40), (x - 3, y + 110)], "8a4a2e", 10)
    c.save("Enemies/grate")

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
        c.line(curve([(a[0] + 3, a[1] + 4, 1) for a in line]), "ffd49a", thick * 0.4, taper=True)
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
    icon("meat", [(20, 40), (40, 24), (76, 26), (96, 50), (88, 82), (60, 94), (30, 80), (20, 40)], [(90, 76), (112, 100)], [(104, 108), (118, 94)],
         [(44, 48), (60, 44), (70, 56)], width=9)
    icon("sleep", [(24, 40), (56, 38), (26, 78), (60, 76)], [(74, 20), (98, 18), (76, 48), (100, 46)], width=9)
    icon("bite", [(16, 38), (40, 24), (66, 20), (94, 26), (114, 42)], [(20, 42), (34, 76), (46, 34)], [(50, 32), (64, 84), (78, 32)],
         [(82, 34), (96, 76), (108, 44)], width=8)
    icon("shield", [(64, 14), (106, 30), (102, 74), (64, 114), (26, 74), (22, 30), (64, 14)], [(64, 34), (64, 92)], width=9)
    icon("leaf", [(24, 104), (44, 60), (104, 20), (98, 72), (50, 92), (32, 90)], [(24, 104), (60, 66), (90, 40)], width=8)
    icon("berry", [(64, 40), (60, 22), (40, 14)], [(64, 40), (96, 52), (104, 82), (84, 110), (46, 110), (26, 82), (34, 52), (64, 40)], [(46, 68), (56, 58)], width=9)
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


def dead():
    """What tells a body from a fish that swims."""
    c = Canvas(160)
    for a, b, bend in (((24, 26), (136, 134), 8), ((134, 24), (26, 138), -7)):
        middle = ((a[0] + b[0]) / 2 + bend, (a[1] + b[1]) / 2)
        c.line(curve([a, middle, b]), CREAM, 38)
    for a, b, bend in (((24, 26), (136, 134), 8), ((134, 24), (26, 138), -7)):
        middle = ((a[0] + b[0]) / 2 + bend, (a[1] + b[1]) / 2)
        c.line(curve([a, middle, b]), INK, 24)
    c.save("Species/dead_eye")

    # A hole that somebody's teeth left. Only its outline is used.
    c = Canvas(200, seed=8)
    c.dot(100, 100, 58, "ffffff")
    for a in np.linspace(0, 2 * np.pi, 9)[:-1]:
        c.dot(100 + np.cos(a) * 56, 100 + np.sin(a) * 56, c.random.uniform(20, 28), "ffffff")
    c.save("Species/bite_mark")


def meat():
    """Pieces of something too big to sink in one."""
    for i, (outline, fat, bone) in enumerate((
            ([(22, 70), (40, 28), (92, 20), (136, 46), (132, 92), (84, 116), (36, 106)], [(34, 60), (62, 40), (104, 38)], ((112, 80), (145, 111))),
            ([(20, 52), (66, 22), (124, 34), (142, 78), (104, 112), (48, 104)], [(40, 78), (76, 88), (116, 80)], ((44, 50), (19, 27))),
            ([(30, 36), (84, 18), (130, 52), (120, 104), (70, 122), (24, 88)], [(50, 46), (60, 74), (50, 98)], None))):
        c = Canvas(164, 136, i + 3)
        if bone:
            c.line(bone, INK, 22)
            c.line(bone, BONE, 14)
            for dx, dy in ((6, -6), (-6, 6)):
                c.dot(bone[1][0] + dx * 0.9, bone[1][1] + dy * 0.9, 8, BONE)
        line = c.shape(outline, "a8483f", INK, 5)
        c.only_inside(line, lambda d: [d.shape([(x + 6, y + 26) for x, y in outline], "7c2f2e"), d.stroke(fat, "eab9a0", 10)])
        c.save(f"Items/meat_{i + 1}")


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


def reef():
    """Where good fish live, the counterpart of the raiders' skulls: a warm heap of coral with round doors. The light in
    the doors is a picture of its own."""
    c, light = Canvas(760, 620, seed=31), Canvas(760, 620, seed=32)
    r = c.random
    domes = [(380, 610, 215, 560, "d98a72"), (170, 625, 160, 330, "e0a878"), (590, 625, 165, 380, "c8717c"), (385, 640, 150, 250, "ecc08a")]
    doors = [(372, 215, 47), (468, 330, 36), (290, 345, 33), (160, 440, 44), (600, 400, 46), (392, 505, 52)]
    for x, bottom, wide, tall, colour in domes:
        top = bottom - tall
        outline = [(x - wide * 0.86, bottom, 1), (x - wide, bottom - tall * 0.42), (x - wide * 0.7, bottom - tall * 0.82), (x, top),
                   (x + wide * 0.7, bottom - tall * 0.82), (x + wide, bottom - tall * 0.42), (x + wide * 0.86, bottom, 1)]
        line = c.shape(outline, colour)

        def paint(d, x=x, wide=wide, top=top, tall=tall, colour=colour):
            # Winding ridges, like on brain coral.
            for i in range(95):
                px, py = x + r.uniform(-1, 1) * wide, top + r.uniform(0, 1) * tall
                part = np.clip((py - top) / tall * 0.75 + (px - x) / wide * 0.2 + r.normal() * 0.1, 0, 1)
                angle = r.uniform(-0.6, 0.6) + (px - x) / wide * 0.9
                long_ = r.uniform(26, 60)
                d.brush([(px - np.cos(angle) * long_, py - np.sin(angle) * long_), (px, py - r.uniform(6, 14)), (px + np.cos(angle) * long_, py + np.sin(angle) * long_)],
                        mix(mix(colour, "fff0d8", 0.35), mix(colour, "4a2836", 0.6), part), r.uniform(9, 17), 0.35)

        c.only_inside(line, paint)
    for x, y, size in doors:
        c.dot(x, y + 4, size + 11, "f3d9b0", size + 9)
        c.dot(x, y + 4, size, "3b1f2c")
        light.dot(x, y + 9, size * 0.8, "ffd98a")
        light.dot(x, y + 14, size * 0.5, "fff3c4")
    # Something soft grows on top.
    for x, y, count, colour in ((250, 120, 13, "f0a0a4"), (505, 128, 13, "f6cf86"), (95, 352, 10, "f6cf86"), (675, 300, 11, "f0a0a4")):
        for i in range(count):
            angle = np.pi / 2 + (i / (count - 1) - 0.5) * -1.9 + r.normal() * 0.08
            long_ = r.uniform(48, 80)
            sx = x + (i / (count - 1) - 0.5) * 60
            c.brush([(sx, y + 16), (sx + np.cos(angle) * long_ * 0.5, y - np.sin(angle) * long_ * 0.55), (sx + np.cos(angle) * long_, y - np.sin(angle) * long_)],
                    mix(colour, "ffffff", r.uniform(0, 0.3)), 9, 0.15)
    c.save("Plants/reef_home")
    light.save("Plants/reef_home_light")

    c = Canvas(128)
    c.stroke([(16, 106, 1), (18, 66), (40, 30), (64, 20), (88, 30), (110, 66), (112, 106, 1)], CHALK, 9, taper=False)
    c.line([(12, 107), (116, 107)], CHALK, 9)
    c.dot(64, 74, 17, CHALK)
    c.save("Icons/icon_home")


items()
food()
dead()
meat()
stones()
enemy_things()
icons()
reef()
