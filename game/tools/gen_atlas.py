#!/usr/bin/env python3
"""Sinh atlas tileset pixel art 8x8 ô (32x32 px) -> game/assets/tiles/atlas.png.

Chạy lại bất cứ lúc nào:  python3 game/tools/gen_atlas.py
Palette khớp design/01-art-lighting.md (thị trấn mùa thu, cỏ lam-lục, nước lam).
Ô tile dùng trong game được khai báo ở scripts/tileset_builder.gd (giữ khớp toạ độ!).
"""
import struct
import zlib
from pathlib import Path

TILE = 32
GRID = 8
SIZE = TILE * GRID

# ---------------------------------------------------------------- PNG writer
def write_png(path, w, h, pixels):  # pixels: flat list of (r,g,b,a)
    raw = bytearray()
    for y in range(h):
        raw.append(0)  # filter: none
        for x in range(w):
            raw.extend(pixels[y * w + x])
    def chunk(tag, data):
        return (struct.pack(">I", len(data)) + tag + data
                + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF))
    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(bytes(raw), 9))
    png += chunk(b"IEND", b"")
    Path(path).write_bytes(png)

class Tile:
    """Một ô 32x32 với RNG tất định theo seed."""
    def __init__(self, seed):
        self.px = [(0, 0, 0, 0)] * (TILE * TILE)
        self.seed = seed & 0x7FFFFFFF
    def rnd(self):
        self.seed = (self.seed * 1103515245 + 12345) & 0x7FFFFFFF
        return self.seed / 0x7FFFFFFF
    def set(self, x, y, c):
        if 0 <= x < TILE and 0 <= y < TILE:
            self.px[y * TILE + x] = (c[0], c[1], c[2], c[3] if len(c) > 3 else 255)
    def fill(self, c):
        self.px = [(c[0], c[1], c[2], c[3] if len(c) > 3 else 255)] * (TILE * TILE)
    def rect(self, x, y, w, h, c):
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                self.set(xx, yy, c)
    def noise(self, amount, density=1.0):
        for y in range(TILE):
            for x in range(TILE):
                if self.rnd() < density:
                    r, g, b, a = self.px[y * TILE + x]
                    d = int((self.rnd() * 2 - 1) * amount)
                    self.set(x, y, (max(0, min(255, r + d)), max(0, min(255, g + d)),
                                    max(0, min(255, b + d)), a))

# ---------------------------------------------------------------- palette
GRASS = [(47, 74, 44), (54, 84, 48), (43, 68, 39)]
DIRT = (122, 102, 66)
SAND = (138, 122, 79)
WATER = (46, 93, 122)
WATER_DEEP = (34, 70, 96)
WATER_HI = (70, 122, 150)
STONE = (91, 95, 87)
MOSS = (86, 112, 72)
WALL = (120, 88, 58)
WALL_DARK = (96, 70, 46)
ROOF = (150, 62, 48)
ROOF_DARK = (118, 46, 36)
FLOOR = (90, 66, 44)
FLOOR_DARK = (72, 52, 34)
GLOW = (255, 214, 140)
DOOR = (88, 62, 40)
TRUNK = (90, 61, 36)
LEAF = [(30, 58, 34), (39, 73, 42)]
RICE = (150, 160, 70)
RICE_DARK = (118, 130, 56)
FLOWER_Y = (232, 202, 110)
FLOWER_P = (214, 140, 160)

def t_grass(i, seed):
    t = Tile(seed); t.fill(GRASS[i]); t.noise(6)
    for _ in range(10):  # nhánh cỏ tối
        x, y = int(t.rnd() * 30), int(t.rnd() * 30)
        t.rect(x, y, 1, 2, tuple(max(0, c - 14) for c in GRASS[i]) + (255,))
    return t

def t_flowers(seed):
    t = t_grass(0, seed)
    for _ in range(6):
        x, y = int(t.rnd() * 28) + 2, int(t.rnd() * 28) + 2
        c = FLOWER_Y if t.rnd() < 0.6 else FLOWER_P
        t.rect(x, y, 2, 2, c)
    return t

def t_dirt(seed):
    t = Tile(seed); t.fill(DIRT); t.noise(8)
    for _ in range(8):
        t.rect(int(t.rnd() * 30), int(t.rnd() * 30), 2, 1, (100, 84, 54))
    return t

def t_sand(seed):
    t = Tile(seed); t.fill(SAND); t.noise(5)
    for y in range(0, TILE, 8):  # gợn cát
        t.rect(0, y, TILE, 1, (126, 110, 70))
    return t

def t_water(deep, seed):
    t = Tile(seed); t.fill(WATER_DEEP if deep else WATER); t.noise(4)
    for _ in range(4 if not deep else 2):
        y = int(t.rnd() * 28) + 2
        x = int(t.rnd() * 20)
        t.rect(x, y, 6 + int(t.rnd() * 8), 1, WATER_HI if not deep else (52, 92, 122))
    return t

def t_stone(moss, seed):
    t = Tile(seed); t.fill(STONE); t.noise(10)
    for _ in range(3):  # vết nứt
        x, y = int(t.rnd() * 24) + 4, int(t.rnd() * 24) + 4
        for k in range(6):
            t.rect(x + k, y + (k % 2), 1, 1, (66, 70, 62))
    if moss:
        for _ in range(5):
            x, y = int(t.rnd() * 26), int(t.rnd() * 26)
            t.rect(x, y, 3, 2, MOSS)
    return t

def t_wall(seed):
    t = Tile(seed); t.fill(WALL); t.noise(6)
    for y in range(0, TILE, 8):
        t.rect(0, y, TILE, 1, WALL_DARK)
        off = 0 if (y // 8) % 2 == 0 else 8
        for x in range(off, TILE, 16):
            t.rect(x, y, 1, 8, WALL_DARK)
    return t

def t_roof(seed):
    t = Tile(seed); t.fill(ROOF); t.noise(5)
    for x in range(0, TILE, 8):
        t.rect(x, 0, 1, TILE, ROOF_DARK)
    for y in range(4, TILE, 10):
        t.rect(0, y, TILE, 1, ROOF_DARK)
    return t

def t_floor(seed):
    t = Tile(seed); t.fill(FLOOR); t.noise(5)
    for x in range(0, TILE, 8):
        t.rect(x, 0, 1, TILE, FLOOR_DARK)
    return t

def t_window(seed):
    t = Tile(seed); t.fill(WALL_DARK)
    t.rect(2, 2, 28, 28, (60, 48, 36))
    t.rect(4, 4, 24, 24, GLOW)
    t.rect(4, 14, 24, 3, (120, 96, 60))   # thanh ngang
    t.rect(14, 4, 3, 24, (120, 96, 60))   # thanh dọc
    t.noise(4, 0.5)
    return t

def t_door(seed):
    t = Tile(seed); t.fill(WALL_DARK)
    t.rect(4, 6, 24, 26, DOOR)
    t.rect(8, 2, 16, 6, DOOR)             # vòm
    t.rect(22, 18, 3, 3, (210, 180, 110)) # then cửa
    t.noise(5, 0.6)
    return t

def t_trunk(seed):
    t = Tile(seed); t.fill(GRASS[1]); t.noise(5)
    t.rect(11, 11, 10, 10, TRUNK)
    t.rect(13, 13, 6, 6, (112, 78, 46))
    return t

def t_leaves(i, seed):
    t = Tile(seed); t.fill(LEAF[i]); t.noise(9)
    for _ in range(8):
        t.rect(int(t.rnd() * 28), int(t.rnd() * 28), 3, 2,
               (LEAF[i][0] + 12, LEAF[i][1] + 14, LEAF[i][2] + 10, 255))
    return t

def t_bridge(seed):
    t = Tile(seed); t.fill((110, 80, 52)); t.noise(6)
    for y in range(0, TILE, 6):
        t.rect(0, y, TILE, 1, (86, 62, 40))
    return t

def t_rice(seed):
    t = Tile(seed); t.fill(RICE); t.noise(5)
    for x in range(2, TILE, 6):
        t.rect(x, 0, 2, TILE, RICE_DARK)
    return t

def t_lily(seed):
    t = t_water(False, seed)
    for _ in range(4):
        x, y = int(t.rnd() * 26) + 2, int(t.rnd() * 26) + 2
        t.rect(x, y, 4, 3, (60, 120, 80))
    return t

def t_rock_tile(seed):
    t = t_grass(2, seed)
    t.rect(6, 8, 20, 16, STONE)
    t.rect(8, 6, 16, 4, STONE)
    t.rect(8, 10, 14, 8, (108, 112, 102))
    t.noise(6, 0.5)
    return t

# ---------------------------------------------------------------- bảng ô
# (col, row) trong lưới 8x8 — GIỮ KHỚP với scripts/tileset_builder.gd
TILES = {
    (0, 0): ("grass_a", lambda s: t_grass(0, s)),
    (1, 0): ("grass_b", lambda s: t_grass(1, s)),
    (2, 0): ("grass_c", lambda s: t_grass(2, s)),
    (3, 0): ("grass_flowers", t_flowers),
    (4, 0): ("dirt", t_dirt),
    (5, 0): ("sand", t_sand),
    (6, 0): ("water", lambda s: t_water(False, s)),
    (7, 0): ("water_deep", lambda s: t_water(True, s)),
    (0, 1): ("stone", lambda s: t_stone(False, s)),
    (1, 1): ("stone_moss", lambda s: t_stone(True, s)),
    (2, 1): ("wall", t_wall),
    (3, 1): ("roof", t_roof),
    (4, 1): ("floor", t_floor),
    (5, 1): ("window", t_window),
    (6, 1): ("door", t_door),
    (7, 1): ("trunk", t_trunk),
    (0, 2): ("leaves_a", lambda s: t_leaves(0, s)),
    (1, 2): ("leaves_b", lambda s: t_leaves(1, s)),
    (2, 2): ("bridge", t_bridge),
    (3, 2): ("rice", t_rice),
    (4, 2): ("lily", t_lily),
    (5, 2): ("rock", t_rock_tile),
}

def main():
    pixels = [(20, 18, 26, 255)] * (SIZE * SIZE)
    out = Tile(0)  # chỉ dùng làm nơi vẽ tạm
    canvas = [list(p) for p in pixels]
    for (col, row), (name, fn) in TILES.items():
        t = fn(hash(name) & 0xFFFF)
        for y in range(TILE):
            for x in range(TILE):
                canvas[(row * TILE + y) * SIZE + (col * TILE + x)] = t.px[y * TILE + x]
        print(f"  tile {name:15s} -> ({col},{row})")
    flat = [tuple(p) for p in canvas]
    dest = Path(__file__).resolve().parents[1] / "assets" / "tiles" / "atlas.png"
    dest.parent.mkdir(parents=True, exist_ok=True)
    write_png(dest, SIZE, SIZE, flat)
    print(f"OK {dest}  {SIZE}x{SIZE}  {len(TILES)} tiles")

if __name__ == "__main__":
    main()
