"""Draw periodic overhead pixel tiles for the Frozen Court and Clockwork Conservatory."""
from math import atan2, cos, hypot, pi, sin
from pathlib import Path
from random import Random
import struct
import zlib

OUT = Path(__file__).resolve().parents[2] / "Assets/Danmaku/Art/StageParallax"
W, H = 240, 352


class Tile:
    def __init__(self, width=W, height=H):
        self.w, self.h = width, height
        self.data = bytearray(width * height * 4)

    def pixel(self, x, y, color):
        i = ((y % self.h) * self.w + x % self.w) * 4
        self.data[i:i + 4] = bytes((*color, 255) if len(color) == 3 else color)

    def rectangle(self, x, y, width, height, color):
        for py in range(y, y + height):
            for px in range(x, x + width):
                self.pixel(px, py, color)

    def line(self, points, color):
        for (x0, y0), (x1, y1) in zip(points, points[1:]):
            steps = max(abs(x1 - x0), abs(y1 - y0), 1)
            for n in range(steps + 1):
                self.pixel(round(x0 + (x1 - x0) * n / steps), round(y0 + (y1 - y0) * n / steps), color)

    def polygon(self, points, color):
        edges = list(zip(points, points[1:] + points[:1]))
        for y in range(min(p[1] for p in points), max(p[1] for p in points) + 1):
            intersections = sorted(x + (y + .5 - v) * (u - x) / (w - v)
                                   for (x, v), (u, w) in edges if min(v, w) <= y + .5 < max(v, w))
            for a, b in zip(intersections[::2], intersections[1::2]):
                for x in range(round(a), round(b)):
                    self.pixel(x, y, color)

    def ring(self, cx, cy, radius, thickness, color):
        inside = (radius - thickness) ** 2
        outside = radius ** 2
        for y in range(-radius, radius + 1):
            for x in range(-radius, radius + 1):
                if inside <= x*x + y*y <= outside:
                    self.pixel(cx + x, cy + y, color)

    def save(self, name):
        def chunk(label, data):
            return struct.pack(">I", len(data)) + label + data + struct.pack(">I", zlib.crc32(label + data))
        raw = bytearray()
        for start in range(0, len(self.data), self.w * 4):
            raw += b"\0" + self.data[start:start + self.w * 4]
        header = struct.pack(">IIBBBBB", self.w, self.h, 8, 6, 0, 0, 0)
        (OUT / (name + ".png")).write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) +
                                           chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def sky(name, base, step, clock=False):
    tile = Tile()
    for y in range(H):
        for x in range(W):
            phase = y * 2*pi/H
            glow = (.52 + .27*cos(phase + x*.032) + .19*sin(phase*2 - x*.046)) * 2.7
            glow += max(0, 1 - abs(x - W / 2) / (W / 2)) * .7
            shade = round(glow + ((x + 3*y) % 4) / 5)
            tile.pixel(x, y, tuple(c + shade * s for c, s in zip(base, step)))
    rng = Random(13 if clock else 67)
    for _ in range(95):
        x, y = rng.randrange(W), rng.randrange(H)
        tile.pixel(x, y, (26, 42, 48) if clock else (36, 42, 65))
    tile.save(name)


def frozen_mist():
    tile = Tile()
    strands = ((-28, 22, 138), (65, 60, 178), (-12, 162, 184), (63, 249, 177), (-38, 338, 183))
    for x, y, length in strands:
        steps = [(x + t, y + round(11*sin(t/32) + 4*sin(t/13))) for t in range(0, length + 1, 5)]
        arc = [(px, py + 5 + round(6*sin(pi*i/len(steps)))) for i, (px, py) in enumerate(steps)]
        tile.polygon(steps + arc[::-1], (58, 65, 100, 77))
        tile.line(arc[2:-3], (97, 114, 141, 42))
        tile.line([(px, py + 3) for px, py in arc[5:-2]], (84, 103, 134, 34))
    tile.save("frozen_mist")


def glacial_ridges():
    tile = Tile()
    for x, y, flip in ((18, 29, 1), (220, 58, -1), (15, 178, 1), (227, 208, -1), (20, 320, 1)):
        def path(points):
            return [(x + u*flip, y + v) for u, v in points]
        tile.polygon(path([(-33,-35),(15,-26),(54,6),(37,26),(18,49),(-17,62),(-35,48)]),
                     (31, 39, 69, 222))
        tile.polygon(path([(-18,-26),(15,-26),(32,-10),(54,6),(32,6),(21,20),(18,35),(-15,48)]),
                     (43, 56, 86, 220))
        tile.polygon(path([(-10,-23),(15,-26),(33,-10),(54,6),(34,4),(25,9),(20,18),(12,12),(8,1)]),
                     (55, 72, 103, 223))
        tile.line(path([(10,-20),(14,-12),(27,-6),(32,1),(48,5)]), (68, 86, 113, 185))
        tile.line(path([(-6,32),(7,28),(14,21),(13,16)]), (57, 73, 94, 148))
    tile.save("glacial_ridges")


def keep_roof(tile, x, y, width, height):
    a, b = width//2, height//2
    tile.polygon([(x-a-3,y-b+2),(x+a+11,y-b+2),(x+a+11,y+b+10),(x-a-3,y+b+10)],
                 (12, 18, 34, 204))
    border = [(x-a,y-b),(x+a,y-b),(x+a,y+b),(x-a,y+b),(x-a,y-b)]
    tile.rectangle(x-a,y-b,width+1,height+1,(30, 40, 62))
    tile.line(border,(69,81,109))
    tile.polygon([(x-a+1,y-b+1),(x,y-b-2),(x,y+b+2),(x-a+1,y+b-1)],(57,70,96))
    tile.line([(x,y-b),(x,y+b)],(80,92,114))
    for i in range(y-b+3,y+b,4):
        tile.line([(x-a+3,i+1),(x-2,i)],(65,79,107))
        tile.line([(x+2,i),(x+a-2,i+1)],(38,49,73))
    tile.pixel(x+a-3,y+b-3,(108, 88, 79))


def frozen_court():
    tile = Tile()
    for x,y,sign in ((29,38,1),(211,106,-1),(19,172,1),(216,240,-1),(43,315,1)):
        tile.polygon([(x-31,y-27),(x+28,y-27),(x+37,y-16),(x+29,y+35),(x-28,y+38),(x-34,y+11)],
                     (34, 48, 70, 218))
        for v in range(-23,35,7):
            tile.line([(x-25,y+v),(x+25,y+v)],(50,64,85,143))
        # A turret and covered bridge establish scale from above.
        keep_roof(tile,x-12*sign,y-8,22,27)
        keep_roof(tile,x+12*sign,y+5,18,21)
        tile.rectangle(x-18,y+18,37,7,(45,57,81))
        for i in range(-17,18,6):
            tile.rectangle(x+i,y+18,3,2,(74,89,110))
        tile.ring(x+17*sign,y-15,8,2,(73,86,111))
        tile.ring(x+17*sign,y-15,5,4,(44,59,83))
        tile.pixel(x+17*sign,y-15,(98,106,125))
    tile.save("frozen_court")


def clock_faces():
    tile = Tile()
    for x, y, radius in ((48,45,42),(182,143,51),(73,244,47),(193,326,32)):
        tile.ring(x, y, radius, 2, (43,70,74,155))
        tile.ring(x, y, radius-6, 1, (47,66,71,150))
        for step in range(12):
            t = step*pi/6
            line = [(x+round(cos(t)*r),y+round(sin(t)*r))
                    for r in (radius-9,radius-16 if step%3==0 else radius-12)]
            tile.line(line,(69,86,82,156))
        tile.line([(x-7,y+5),(x,y),(x+radius//2,y-9)],(67,84,82,167))
        tile.line([(x,y),(x-8,y-radius//2)],(70,89,84,171))
        tile.ring(x,y,4,2,(75,88,76,160))
    tile.save("distant_dials")


def observatory():
    tile = Tile()
    for x, y, direction in ((19,20,1),(219,100,-1),(23,174,1),(222,254,-1),(29,322,1)):
        def project(points):
            return [(x + direction*u, y+v) for u,v in points]
        deck = [(-31,-35),(17,-35),(38,-12),(38,23),(12,38),(-31,38)]
        tile.polygon(project([(u+3,v+6) for u,v in deck]),(10,19,27,194))
        tile.polygon(project(deck),(25,41,51,242))
        tile.line(project(deck+[deck[0]]),(51,70,73,255))
        tile.line(project([(-23,-27),(13,-27),(30,-10),(30,19),(9,30),(-24,30)]),(38,58,63))
        for v in range(-18,29,8):
            tile.line(project([(-24,v),(24,v)]),(41,58,65))
            tile.line(project([(15,v),(15,v+5)]),(50,70,71))
        tile.ring(x,y,21,3,(53,72,78))
        tile.ring(x,y,16,2,(65,83,79))
        for u, v in ((-14,-25),(12,-21),(-11,27),(20,20)):
            tile.pixel(x+direction*u,y+v,(93,104,78))
    tile.save("observatory_decks")


def rails():
    tile = Tile()
    for x in (6, 232):
        for u in (0, 6, 11):
            tile.rectangle(x+u-5,0,1,H,(48,68,68,222))
        for y in range(0,H,16):
            tile.rectangle(x-6,y,14,2,(59,79,76,203))
            tile.pixel(x,y,(88,95,75))
    for x, y in ((36,90),(202,247)):
        for r in (19, 23, 26):
            tile.ring(x,y,r,1,(54,77,79,191))
        tile.line([(x-8,y+26),(x-8,y+42),(x-18,y+53)],(66,85,73,183))
        tile.line([(x+8,y-26),(x+8,y-55)],(50,72,75,198))
    tile.save("gear_rails")


def gear():
    tile = Tile(55,55)
    for y in range(55):
        for x in range(55):
            dx, dy = x-27, y-27
            r, a = hypot(dx,dy), atan2(dy,dx)
            tooth = abs((a*14/(2*pi)+.5)%1-.5)<.27
            spoke = abs((a*6/(2*pi)+.5)%1-.5)<.07
            if 17 <= r < (25 if tooth else 21) or (6 < r < 19 and spoke) or 4 <= r <= 8:
                color = (60,79,74) if r<18 else (74,84,71)
                if 20 < r <= 21 or 7 < r <= 8:
                    color = (96,98,73)
                tile.pixel(x,y,color)
    tile.ring(27,27,16,1,(49,72,69,195))
    tile.save("brass_rotor")


def particles(name, clock):
    tile = Tile()
    rng = Random(71 if clock else 22)
    for i in range(47 if clock else 66):
        x, y = rng.randrange(7,W-7), rng.randrange(H)
        base = (76,128,115,121) if clock else (112,143,174,111)
        tile.pixel(x,y,base)
        if i % 5 == 0:
            for v in range(1, rng.randint(3, 8)):
                tile.pixel(x,y-v,(*base[:3], max(16,90-v*10)))
        if i % 17 == 0:
            tile.line([(x-2,y+2),(x,y),(x+1,y-3)],(*base[:3],129))
    tile.save(name)


def royal_palace():
    tile = Tile()
    for x, y, facing in ((29, 75, 1), (217, 174, -1), (30, 290, 1)):
        def path(points):
            return [(x + facing*u, y+v) for u, v in points]
        wall = [(-43,-48),(11,-48),(26,-34),(26,-19),(52,-19),(52,18),
                (26,18),(26,33),(10,46),(-43,46)]
        tile.polygon(path(wall), (23, 33, 54, 229))
        tile.line(path(wall+[wall[0]]), (62, 80, 107, 224))
        tile.line(path([(-42,-41),(7,-41),(20,-29),(20,29),(7,39),(-42,39)]),
                  (52, 69, 94, 198))
        for wing in (-1, 1):
            keep_roof(tile, x+4*facing, y+wing*25, 24, 22)
            tile.ring(x+28*facing,y+wing*13,5,2,(79,96,120,214))
            tile.line(path([(27,wing*17),(48,wing*17)]),(75,91,116,177))
        tile.ring(x+30*facing,y,11,2,(70,90,115,189))
        tile.polygon(path([(30,-7),(38,0),(30,7),(22,0)]),(56,79,110,214))
        tile.line(path([(26,2),(33,-3),(35,0)]),(83,107,130,195))
    tile.save("royal_palace")


def astronomical_gallery():
    tile = Tile()
    for x, y, facing in ((201, 53, -1), (38, 179, 1), (201, 304, -1)):
        for r, shade in ((49,(47,68,68,150)),(44,(60,81,75,192)),(32,(45,72,72,158))):
            tile.ring(x,y,r,2,shade)
        for i in range(16):
            theta = i*pi/8
            points = [(x+round(cos(theta)*r),y+round(sin(theta)*r)) for r in (35,40)]
            tile.line(points,(77,92,72,177))
        tile.line([(x,y),(x+facing*19,y-21),(x+facing*34,y-21)],(68,91,82,190))
        tile.line([(x,y),(x-facing*12,y+17),(x-facing*29,y+17)],(68,91,82,190))
        tile.ring(x,y,10,3,(64,102,88,200))
        tile.ring(x,y,3,2,(94,118,91,190))
    tile.save("astronomical_gallery")


def weather_event(clock):
    tile = Tile()
    rng = Random(306 if clock else 158)
    base = (96,139,116) if clock else (115,139,171)
    for i in range(28):
        y = rng.randrange(H)
        lane = rng.randrange(10,64) if i < 21 else rng.randrange(67,W-67)
        x = lane if i % 2 == 0 else W-lane
        tile.pixel(x,y,(*base,118))
        if i % 4 == 0:
            if clock:
                tile.line([(x-4,y+3),(x-2,y),(x,y),(x+2,y-3)],(*base,142))
                tile.pixel(x-1,y,(111,155,116,172))
            else:
                tile.polygon([(x-2,y+4),(x-2,y-1),(x+3,y-5),(x+3,y-1),(x,y+3)],(*base,125))
                tile.line([(x-3,y+5),(x,y+1),(x+1,y-1)],(154,167,187,133))
        elif i % 3 == 0:
            tile.line([(x-1,y),(x+1,y)],(*base,103))
            tile.line([(x,y-2),(x,y+1)],(*base,119))
    tile.save("emerald_discharge" if clock else "feather_flurry")


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    sky("frost_sky", (14,19,37), (3,4,7))
    frozen_mist()
    glacial_ridges()
    frozen_court()
    particles("snow_streaks", False)
    sky("temporal_sky", (12,23,32), (3,5,5), clock=True)
    clock_faces()
    observatory()
    rails()
    gear()
    particles("clock_motes", True)
    royal_palace()
    astronomical_gallery()
    weather_event(False)
    weather_event(True)
