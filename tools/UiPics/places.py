"""Draws Resources/UI/Pics/place_<id>.png (every street) and city_<id>.png (steps 9.1 and 9.2). Needs numpy and Pillow.   python3 tools/UiPics/places.py [--sheet out.png]"""
import math, os, sys
from PIL import Image, ImageDraw

N, S = 160, 4                                        # finished size, drawing scale
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/_Game/Resources/UI/Pics/")


class Pic:
    def __init__(self, sky, ground, floor=118):
        self.im = Image.new("RGB", (N * S, N * S), sky)
        self.d = ImageDraw.Draw(self.im, "RGBA")
        self.f = floor
        self.box(0, floor, N, N, ground)

    def box(self, x0, y0, x1, y1, c): self.d.rectangle((x0 * S, y0 * S, x1 * S - 1, y1 * S - 1), fill=c)
    def rbox(self, x0, y0, x1, y1, r, c): self.d.rounded_rectangle((x0 * S, y0 * S, x1 * S, y1 * S), r * S, fill=c)
    def poly(self, c, *p): self.d.polygon([(x * S, y * S) for x, y in p], fill=c)
    def ball(self, x, y, r, c, ry=None): ry = ry or r; self.d.ellipse(((x - r) * S, (y - ry) * S, (x + r) * S, (y + ry) * S), fill=c)
    def line(self, c, w, *p): self.d.line([(x * S, y * S) for x, y in p], fill=c, width=int(w * S), joint="curve")
    def ring(self, x, y, r, w, c): self.d.ellipse(((x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S), outline=c, width=int(w * S))

    def house(self, x, w, h, wall, roof=None, flat=None, lit="#FFF3C9", door=None, awning=None, rows=None):
        f = self.f
        self.box(x, f - h, x + w, f, wall)
        self.box(x + w * .8, f - h, x + w, f, "#0000001A")
        if roof: self.poly(roof, (x - 4, f - h), (x + w + 4, f - h), (x + w / 2, f - h - w * .45))
        if flat: self.box(x - 2, f - h - 5, x + w + 2, f - h, flat)
        y = f - h + 9
        while y < f - 34:
            n = max(1, int(w // 16))
            for i in range(n):
                cx = x + w * (i + .5) / n
                self.rbox(cx - 4, y, cx + 4, y + 10, 1, lit)
            y += 18
        self.rbox(x + w * .16, f - 22, x + w * .62, f - 4, 1.5, lit)
        self.rbox(x + w * .70, f - 24, x + w * .90, f, 1.5, door or "#8A5A3C")
        if awning:
            for i in range(6):
                a = x + 2 + i * (w - 4) / 6
                self.box(a, f - 31, a + (w - 4) / 6, f - 23, awning if i % 2 == 0 else "#FFFFFF")

    def tree(self, x, r=13, c="#7FAE68"): self.box(x - 2, self.f - r, x + 2, self.f + 2, "#A97B4E"); self.ball(x, self.f - r * 1.7, r, c); self.ball(x - r * .3, self.f - r * 2, r * .55, "#97C27E")
    def pine(self, x, h=34, c="#4E7F69"):
        for i in range(3): self.poly(c, (x - 11 + i * 2.6, self.f - i * h * .26), (x + 11 - i * 2.6, self.f - i * h * .26), (x, self.f - h * .5 - i * h * .26))
    def palm(self, x, h=52):
        top = self.f - h; self.line("#B98658", 4, (x, self.f), (x + 3, top + h / 2), (x + 8, top))
        for a in (-2.8, -2.2, -1.2, -.4, .1): self.line("#4F9D6B", 5, (x + 8, top), (x + 8 + 12 * math.cos(a), top + 8 * math.sin(a) - 2), (x + 8 + 22 * math.cos(a), top + 14 * math.sin(a) + 8))
    def sun(self, x=128, y=30, r=13, c="#FFE08A"): self.ball(x, y, r + 5, c + "55"); self.ball(x, y, r, c)
    def cloud(self, x, y, c="#FFFFFFCC"): self.ball(x, y, 9, c); self.ball(x + 12, y - 4, 12, c); self.ball(x + 25, y, 9, c); self.rbox(x - 6, y, x + 32, y + 9, 4, c)
    def boat(self, x, y, c): self.poly(c, (x - 16, y), (x + 16, y), (x + 11, y + 9), (x - 11, y + 9)); self.poly("#FFFFFF", (x, y - 2), (x, y - 30), (x + 15, y - 2)); self.poly("#FFFFFFBB", (x - 3, y - 2), (x - 3, y - 22), (x - 12, y - 2))


DAY, EVE, NIGHT = "#BFE3EE", "#F7CFA6", "#3B3570"


def corner():
    p = Pic(DAY, "#D8CDB8"); p.sun(); p.house(8, 52, 62, "#F6D9B0", flat="#C98472"); p.house(100, 54, 50, "#FBE7C8", roof="#C94B36")
    p.box(54, 92, 104, 120, "#F28C28"); p.box(54, 104, 104, 107, "#FFFFFF"); p.box(57, 64, 60, 92, "#8A5A3C"); p.box(98, 64, 101, 92, "#8A5A3C")
    for i in range(6): p.box(50 + i * 9.7, 56, 59.7 + i * 9.7, 68, "#E4573D" if i % 2 == 0 else "#FFFFFF")
    return p


def office(): p = Pic(DAY, "#CFD6D6"); p.cloud(16, 28); p.house(8, 40, 92, "#8FB4C4", flat="#5E8494"); p.house(54, 44, 72, "#A9C7D2", flat="#5E8494"); p.house(104, 48, 100, "#7DA3B5", flat="#4E7384"); return p
def lowrent(): p = Pic(DAY, "#CFC6B4"); p.house(6, 46, 60, "#C98472", flat="#8D5A4C", awning="#5CB8A5"); p.house(56, 46, 72, "#B8685A", flat="#7E463B"); p.house(106, 48, 54, "#D9A184", flat="#8D5A4C", awning="#E8A33D"); return p
def nightlife():
    p = Pic(NIGHT, "#4A4460"); p.house(6, 46, 66, "#5A4F96", flat="#2F2A58", lit="#FF9BD2"); p.house(108, 46, 74, "#6B5CA8", flat="#2F2A58", lit="#8CF0F0"); p.house(56, 48, 54, "#7F4F8F", flat="#2F2A58", lit="#FFD36B")
    p.poly("#FF9BD2", (68, 34), (92, 34), (80, 48)); p.box(79, 47, 81, 58, "#FF9BD2"); p.box(74, 57, 86, 59, "#FF9BD2"); p.ball(128, 22, 9, "#FFF3C9"); return p
def park(): p = Pic(DAY, "#A9CC7E"); p.sun(); p.tree(24, 17); p.tree(136, 18); p.house(56, 46, 34, "#FBE7C8", roof="#5F9279"); p.ball(118, 136, 24, "#74C3C9", 9); return p
def station():
    p = Pic(EVE, "#CDBFA8"); p.house(20, 118, 56, "#E8C79A", flat="#B8685A"); p.poly("#B8685A", (52, 60), (108, 60), (80, 32)); p.ball(80, 51, 9, "#FFFFFF"); p.line("#4B3A33", 2, (80, 51), (80, 45)); p.line("#4B3A33", 2, (80, 51), (85, 53))
    p.rbox(8, 122, 100, 146, 6, "#E4573D")
    for i in range(4): p.rbox(16 + i * 20, 127, 30 + i * 20, 136, 2, "#CFEAF2")
    p.box(0, 148, N, 151, "#7B6A5C"); return p
def theatre():
    p = Pic(EVE, "#CDBFA8"); p.box(24, 48, 136, 118, "#F3DDB8"); p.poly("#D9B98A", (18, 48), (142, 48), (80, 20))
    for i in range(5): p.box(32 + i * 22, 52, 40 + i * 22, 118, "#FFF7E8")
    p.rbox(62, 84, 98, 118, 2, "#C93A3A"); p.rbox(40, 72, 120, 82, 3, "#E4573D")
    for i in range(8): p.ball(45 + i * 10, 77, 2, "#FFE08A")
    return p
def oldtown():
    p = Pic(DAY, "#D8C6A4"); p.sun(24, 26); p.house(6, 42, 52, "#F9DDB4", roof="#D2714A"); p.house(110, 44, 56, "#F3CBA2", roof="#C8643C", awning="#5CB8A5"); p.house(60, 38, 82, "#FFF1D6", roof="#C8643C"); p.ball(79, 56, 8, "#FFFFFF"); p.line("#4B3A33", 2, (79, 56), (79, 51)); return p
def campus():
    p = Pic(DAY, "#A9CC7E"); p.cloud(100, 26); p.house(14, 130, 46, "#C98472", flat="#FFF1D6"); p.poly("#FFF1D6", (50, 68), (110, 68), (80, 46))
    for i in range(4): p.box(56 + i * 14, 72, 61 + i * 14, 118, "#FFF7E8")
    p.poly("#33507A", (80, 14), (110, 26), (80, 38), (50, 26)); p.poly("#26406A", (64, 32), (96, 32), (96, 42), (64, 42)); p.line("#F2C14E", 2, (108, 27), (108, 42)); return p
def quay():
    p = Pic("#F9DEC0", "#74B9C4"); p.sun(30, 32); p.house(86, 34, 46, "#C94B36", roof="#6B4A3A"); p.house(122, 34, 40, "#5CB8A5", roof="#6B4A3A"); p.box(78, 118, N, 126, "#B98658"); p.box(88, 126, 92, 146, "#8A5A3C"); p.box(140, 126, 144, 146, "#8A5A3C"); p.boat(42, 126, "#33507A"); return p
def stadium():
    p = Pic(NIGHT, "#6FA85C"); p.ball(80, 104, 74, "#C9D3D6", 34); p.ball(80, 100, 62, "#7E8E96", 25); p.ball(80, 104, 46, "#7DBB62", 15); p.line("#FFFFFF", 1.6, (80, 90), (80, 118)); p.box(0, 138, N, N, "#6FA85C")
    for x in (18, 136): p.box(x, 34, x + 4, 96, "#DDE3E5"); p.rbox(x - 9, 24, x + 13, 38, 2, "#FFF3C9"); p.ball(x + 2, 31, 18, "#FFF3C944")
    return p
def suburbs(): p = Pic(DAY, "#B7D08A"); p.cloud(20, 30); p.house(30, 100, 46, "#FBE7C8", flat="#E8A33D", awning="#E4573D"); p.rbox(54, 56, 106, 72, 4, "#E4573D"); p.ball(67, 64, 4, "#FFFFFF"); p.ball(80, 64, 4, "#FFE08A"); p.ball(93, 64, 4, "#FFFFFF"); p.tree(16, 12); p.tree(146, 12); return p
def boardwalk():
    p = Pic("#A9E0EC", "#4FB3BF"); p.sun(28, 28); p.ring(108, 70, 34, 4, "#E4573D")
    for i in range(8): a = i * math.pi / 4; q = (108 + 34 * math.cos(a), 70 + 34 * math.sin(a)); p.line("#FFFFFF", 2, (108, 70), q); p.ball(*q, 5, ("#F2C14E", "#5CB8A5", "#F28C28", "#FFFFFF")[i % 4])
    p.line("#FFFFFF", 4, (108, 70), (94, 118)); p.line("#FFFFFF", 4, (108, 70), (122, 118)); p.box(0, 116, N, 126, "#D9A066"); p.box(0, 138, N, N, "#F6E3B4"); p.palm(34); return p
def oldport(): p = Pic("#BFE3EE", "#5BA9B8"); p.house(8, 38, 42, "#F08A5D", roof="#8D5A4C"); p.house(52, 36, 54, "#FFFFFF", roof="#4FB3BF"); p.box(0, 116, 96, 124, "#B98658"); p.boat(122, 122, "#E4573D"); p.house(116, 14, 76, "#FFFFFF", roof="#E4573D"); p.box(116, 74, 130, 84, "#E4573D"); return p
def neon():
    p = Pic("#2B2558", "#3D3470")
    for x, w, h, c, l in ((4, 34, 96, "#4B3F82", "#FF9BD2"), (122, 34, 104, "#5A4F96", "#8CF0F0"), (42, 34, 78, "#6B5CA8", "#FFD36B"), (80, 38, 88, "#574A94", "#FF9BD2")): p.house(x, w, h, c, flat="#2A2350", lit=l)
    p.rbox(34, 46, 46, 86, 3, "#E4573D"); p.rbox(112, 40, 124, 78, 3, "#38B6B6")
    for i in range(3): p.box(37, 52 + i * 11, 43, 58 + i * 11, "#FFF3C9"); p.box(115, 46 + i * 10, 121, 52 + i * 10, "#FFF3C9")
    for x in (56, 72, 88, 104): p.ball(x, 84, 6, "#E4573D", 7)
    return p
def towers(): p = Pic("#D9D3F0", "#B9B4CC"); p.house(8, 34, 84, "#A9B4DC", flat="#5A4F96"); p.house(108, 44, 74, "#B9C4E4", flat="#5A4F96"); p.house(50, 48, 106, "#8B9BD0", flat="#4B3F82"); p.box(73, 2, 75, 12, "#4B3F82"); p.box(0, 92, N, 96, "#7B6A8C"); p.rbox(20, 82, 92, 93, 4, "#FFFFFF"); p.box(20, 88, 92, 90, "#E4573D"); return p
def lift():
    p = Pic("#CFE6F2", "#FFFFFF"); p.poly("#A9BFCC", (-20, 118), (60, 22), (130, 118)); p.poly("#FFFFFF", (30, 58), (60, 22), (88, 60), (72, 54), (60, 64), (48, 52)); p.poly("#BFD2DC", (70, 118), (130, 44), (190, 118)); p.poly("#FFFFFF", (112, 66), (130, 44), (148, 66), (130, 60))
    p.line("#4B5B64", 1.6, (0, 96), (N, 30)); 
    for x, y, c in ((44, 78, "#E4573D"), (112, 50, "#F2C14E")): p.box(x - .8, y, x + .8, y + 9, "#4B5B64"); p.rbox(x - 10, y + 9, x + 10, y + 25, 3, c); p.rbox(x - 7, y + 12, x + 7, y + 19, 1, "#CFEAF2")
    p.pine(18); p.pine(146, 40); return p
def village(): p = Pic("#DCEBF3", "#FFFFFF"); p.house(8, 46, 40, "#B98658", roof="#FFFFFF"); p.house(106, 46, 44, "#A8774E", roof="#FFFFFF"); p.house(66, 28, 66, "#FFF1D6", roof="#8D5A4C"); p.pine(60, 40); p.ball(80, 134, 18, "#E4EEF3", 6); return p
def piazza():
    p = Pic("#F9DFB6", "#E6CB9C"); p.house(6, 44, 66, "#F3CBA2", flat="#C8643C", awning="#C93A3A"); p.house(110, 44, 72, "#F9DDB4", flat="#C8643C", awning="#5F9279"); p.house(68, 24, 92, "#FBE7C8", roof="#C8643C")
    p.ball(80, 138, 30, "#C9B48A", 9); p.ball(80, 136, 25, "#74C3C9", 6); p.box(77, 114, 83, 136, "#C9B48A"); p.ball(80, 114, 12, "#C9B48A", 4)
    for dx in (-9, 9): p.line("#BFE8EE", 2.4, (80, 106), (80 + dx * .7, 104), (80 + dx, 113))
    return p
def marina(): p = Pic("#F7CFA6", "#4F9FB2"); p.sun(80, 46, 16, "#FFB765"); p.house(110, 46, 52, "#F9DDB4", roof="#C8643C"); p.box(92, 116, N, 124, "#D9B98A"); p.boat(36, 120, "#FFFFFF"); p.boat(78, 134, "#33507A"); return p
def central():
    p = Pic("#C4CED4", "#A9AFB2"); p.house(14, 132, 50, "#B8685A", flat="#5C6B75"); p.house(60, 40, 86, "#C98472", flat="#5C6B75"); p.ball(80, 48, 12, "#FFFFFF"); p.line("#4B3A33", 2, (80, 48), (80, 40)); p.line("#4B3A33", 2, (80, 48), (87, 50))
    rain(p); return p
def riverside():
    p = Pic("#BECBD2", "#6FA9B8"); p.house(4, 38, 60, "#C98472", flat="#5C6B75"); p.house(118, 38, 66, "#8FA1AA", flat="#4D5B64"); p.box(0, 108, N, 116, "#5C6B75")
    p.d.arc((20 * S, 66 * S, 140 * S, 170 * S), 180, 360, fill="#C94B36", width=5 * S)
    for x in (44, 62, 80, 98, 116): p.box(x - 1, 70 + abs(x - 80) ** 2 / 60, x + 1, 110, "#C94B36")
    rain(p); return p
def rain(p):
    for i in range(16): x, y = (i * 47) % N, (i * 31) % 90; p.line("#FFFFFF77", 1.4, (x, y), (x - 4, y + 11))


STREETS = dict(corner=corner, office=office, lowrent=lowrent, nightlife=nightlife, park=park, station=station, theatre=theatre, oldtown=oldtown, campus=campus, quay=quay, stadium=stadium, suburbs=suburbs,
               boardwalk=boardwalk, oldport=oldport, neon=neon, towers=towers, lift=lift, village=village, piazza=piazza, marina=marina, central=central, riverside=riverside)


def rounded(im):
    mask = Image.new("L", im.size, 0); ImageDraw.Draw(mask).rounded_rectangle((0, 0, im.width - 1, im.height - 1), im.width * .16, fill=255)
    im = im.convert("RGBA"); im.putalpha(mask); return im.resize((N, N), Image.LANCZOS)


done = []
for name, draw in STREETS.items():
    im = rounded(draw().im); im.save(OUT + f"place_{name}.png", optimize=True); done.append(im)
import world_map                                      # the cities are cut out of the big map
for c, (x, y) in world_map.CITIES.items():
    r = 56 * world_map.S; cx, cy = int(x * world_map.w), int((y - .03) * world_map.h)
    im = rounded(world_map.big.crop((cx - r, cy - r, cx + r, cy + r))); im.save(OUT + f"city_{c}.png", optimize=True); done.append(im)
if "--sheet" in sys.argv:
    sheet = Image.new("RGB", (7 * 170, 4 * 170), "#FFFAF0")
    for i, im in enumerate(done): sheet.paste(im, (i % 7 * 170 + 5, i // 7 * 170 + 5), im)
    sheet.save(sys.argv[sys.argv.index("--sheet") + 1])
