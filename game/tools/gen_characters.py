#!/usr/bin/env python3
"""Sinh sprite sheet nhân vật chibi 2-đầu (64x64, 4 hướng x 2 frame idle) + normal map.

Chạy:  python3 game/tools/gen_characters.py
Xuất:  game/assets/chars/nam.png / nam_n.png / nu.png / nu_n.png   (128x256)

Bố cục frame (giữ khớp scripts/character_sprites.gd):
  cột 0 = idle A, cột 1 = idle B (nhấp nhô 1px)
  hàng 0 = trước (down), 1 = sau (up), 2 = trái (left), 3 = phải (right, mirror của left)
Normal map: bevel theo viền silhouette + nghiêng trên (đè sáng trên-trái, design/01 §7).
"""
import struct
import zlib
from pathlib import Path

F = 64          # frame
COLS, ROWS = 2, 4

# ---------------------------------------------------------------- PNG writer
def write_png(path, w, h, pixels):
    raw = bytearray()
    for y in range(h):
        raw.append(0)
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

class Frame:
    def __init__(self):
        self.px = [(0, 0, 0, 0)] * (F * F)
    def set(self, x, y, c):
        if 0 <= x < F and 0 <= y < F:
            self.px[y * F + x] = (c[0], c[1], c[2], c[3] if len(c) > 3 else 255)
    def rect(self, x, y, w, h, c):
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                self.set(xx, yy, c)
    def circle(self, cx, cy, r, c):
        for yy in range(int(cy - r), int(cy + r) + 1):
            for xx in range(int(cx - r), int(cx + r) + 1):
                if (xx - cx) ** 2 + (yy - cy) ** 2 <= r * r:
                    self.set(xx, yy, c)
    def mirror_into(self, other):
        for y in range(F):
            for x in range(F):
                other.px[y * F + (F - 1 - x)] = self.px[y * F + x]

# ---------------------------------------------------------------- palette
SKIN = (238, 205, 170)
SKIN_SH = (216, 178, 142)
EYE = (30, 30, 40)
MOUTH = (180, 120, 110)
BOOT = (42, 36, 34)

NAM = dict(robe=(58, 86, 140), robe_d=(40, 62, 104), trim=(214, 222, 234),
           sash=(210, 180, 110), hair=(38, 34, 44), hair2=(56, 50, 64),
           acc=(190, 200, 220), acc2=(150, 110, 60))
NU = dict(robe=(62, 132, 110), robe_d=(42, 96, 82), trim=(228, 238, 228),
          sash=(230, 190, 210), hair=(70, 40, 56), hair2=(96, 58, 78),
          acc=(214, 140, 160), acc2=(150, 90, 60))

def draw_char(fr: Frame, facing: str, frame: int, C: dict):
    cx, dy = 32, (-1 if frame == 1 else 0)
    def R(x, y, w, h, c): fr.rect(x, y + dy, w, h, c)
    # chân + boots
    R(cx - 8, 46, 6, 15, C["robe_d"]); R(cx + 2, 46, 6, 15, C["robe_d"])
    R(cx - 8, 57, 6, 5, BOOT); R(cx + 2, 57, 6, 5, BOOT)
    # thân áo
    R(cx - 11, 27, 22, 22, C["robe"])
    R(cx - 11, 27, 4, 22, C["robe_d"]); R(cx + 7, 27, 4, 22, C["robe_d"])
    # cổ chữ V
    R(cx - 5, 27, 10, 3, C["trim"]); R(cx - 3, 30, 6, 3, SKIN)
    # thắt lưng
    R(cx - 11, 41, 22, 4, C["sash"])
    # tay
    R(cx - 15, 29, 5, 15, C["robe"]); R(cx + 10, 29, 5, 15, C["robe"])
    R(cx - 15, 42, 5, 3, C["sash"]); R(cx + 10, 42, 5, 3, C["sash"])

    # đầu
    R(cx - 12, 8, 24, 21, SKIN)
    R(cx - 12, 8, 2, 2, C["hair"]); R(cx + 10, 8, 2, 2, C["hair"])   # bo góc
    R(cx - 12, 25, 2, 3, SKIN_SH); R(cx + 10, 25, 2, 3, SKIN_SH)

    if facing == "down":
        R(cx - 13, 5, 26, 9, C["hair"])            # tóc đỉnh
        R(cx - 13, 12, 26, 4, C["hair"])           # tóc mái
        R(cx - 13, 12, 3, 12, C["hair"]); R(cx + 10, 12, 3, 12, C["hair"])
        R(cx - 7, 20, 3, 3, EYE); R(cx + 4, 20, 3, 3, EYE)           # mắt
        R(cx - 2, 25, 4, 2, MOUTH)
    elif facing == "up":
        R(cx - 13, 5, 26, 22, C["hair"])           # gáy: tóc kín
    else:  # left (right = mirror)
        R(cx - 13, 5, 26, 9, C["hair"])
        R(cx + 4, 12, 9, 14, C["hair"])            # tóc che nửa sau
        R(cx - 13, 12, 8, 4, C["hair"])
        R(cx - 8, 20, 3, 3, EYE)
        R(cx - 7, 25, 2, 2, MOUTH)

    # phụ kiện bản mệnh (kiếm đeo sau lưng — chỉ lộ phần sau vai, KHÔNG cắt qua mặt)
    if C is NAM:
        if facing == "up":                          # chéo lưng: cán trên-phải, mũi dưới-trái
            for i in range(14):
                R(cx + 3 - i // 2, 32 - i, 2, 2, NAM["acc"])
            R(cx + 1, 13, 5, 5, NAM["acc2"])        # chuôi
        elif facing == "down":                      # chỉ nhô chuôi sau vai phải
            R(cx + 8, 17, 4, 5, NAM["acc2"])
            R(cx + 8, 22, 3, 5, NAM["acc"])
        else:                                       # left: sau vai phải
            R(cx + 10, 20, 4, 5, NAM["acc2"])
            for i in range(6):
                R(cx + 8 - i // 2, 25 + i, 2, 2, NAM["acc"])
        if facing == "up":                          # búi tóc
            R(cx - 3, 1, 7, 5, NAM["hair"])
            R(cx - 3, 4, 7, 2, NAM["sash"])
    else:  # nữ: hồ lô đan + dải lụa + đuôi ngựa
        fr.circle(cx + 13, 44 + dy, 5, NU["acc2"])
        R(cx + 12, 36 + dy, 3, 5, NU["acc2"])
        if facing != "up":
            R(cx - 16, 16, 2, 12, NU["acc"])       # dải lụa trái (mảnh)
        R(cx + 14, 16, 2, 12, NU["acc"])           # dải lụa phải
        if facing == "up":                          # đuôi ngựa giữa gáy
            R(cx - 4, 20, 8, 13, NU["hair2"])
            R(cx - 4, 31, 8, 3, NU["acc"])

def normal_from(fr: Frame) -> Frame:
    """Bevel normal map: viền silhouette nghiêng ra ngoài, nghiêng trên nhẹ."""
    n = Frame()
    for y in range(F):
        for x in range(F):
            a = fr.px[y * F + x][3]
            if a == 0:
                continue
            r, g = 128, 128
            def opaque(xx, yy):
                return 0 <= xx < F and 0 <= yy < F and fr.px[yy * F + xx][3] > 0
            if not opaque(x, y - 1): g += 60     # mép trên -> ngửa lên
            if not opaque(x, y + 1): g -= 50     # mép dưới -> úp xuống
            if not opaque(x - 1, y): r -= 60     # mép trái
            if not opaque(x + 1, y): r += 50     # mép phải
            n.px[y * F + x] = (max(0, min(255, r)), max(0, min(255, g)), 255, 255)
    return n

def build_sheet(C: dict, stem: str, out_dir: Path):
    sheet = Frame()  # dùng lại struct px cho canvas lớn hơn: tự ghép thủ công
    W, H = F * COLS, F * ROWS
    color_px = [(0, 0, 0, 0)] * (W * H)
    norm_px = [(0, 0, 0, 0)] * (W * H)

    rows = ["down", "up", "left", "right"]
    for row, facing in enumerate(rows):
        for col in range(COLS):
            fr = Frame()
            f = "left" if facing == "right" else facing
            draw_char(fr, f, col, C)
            if facing == "right":
                m = Frame(); fr.mirror_into(m); fr = m
            nm = normal_from(fr)
            ox, oy = col * F, row * F
            for y in range(F):
                for x in range(F):
                    color_px[(oy + y) * W + (ox + x)] = fr.px[y * F + x]
                    norm_px[(oy + y) * W + (ox + x)] = nm.px[y * F + x]
    write_png(out_dir / f"{stem}.png", W, H, color_px)
    write_png(out_dir / f"{stem}_n.png", W, H, norm_px)
    print(f"OK {stem}.png + {stem}_n.png  {W}x{H}")

def main():
    out = Path(__file__).resolve().parents[1] / "assets" / "chars"
    out.mkdir(parents=True, exist_ok=True)
    build_sheet(NAM, "nam", out)
    build_sheet(NU, "nu", out)

if __name__ == "__main__":
    main()
