#!/usr/bin/env python3
"""Sinh SFX tổng hợp cho game (WAV mono 16-bit 22050 Hz) — không cần asset bên ngoài.

Chạy:  python3 game/tools/gen_audio.py   →  game/assets/audio/*.wav
Thuần stdlib (wave, math, random, array). Âm thiết kế theo design/04 §8 (tiếng tương tác).
"""
import math
import os
import random
import wave
from array import array

SR = 22050
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets", "audio")
random.seed(7)


def _attack(i: int) -> float:
    return min(1.0, i / (0.002 * SR))


def sine(freq: float, dur: float, amp: float = 0.5, decay: float = 4.0, vib: float = 0.0) -> array:
    n = int(SR * dur)
    out = array("h")
    ph = 0.0
    for i in range(n):
        t = i / SR
        f = freq * (1.0 + vib * math.sin(2 * math.pi * 6.0 * t))
        ph += 2 * math.pi * f / SR
        e = amp * math.exp(-decay * i / n) * _attack(i)
        out.append(int(32767 * e * math.sin(ph)))
    return out


def sweep(f0: float, f1: float, dur: float, amp: float = 0.5, decay: float = 3.0) -> array:
    n = int(SR * dur)
    out = array("h")
    ph = 0.0
    for i in range(n):
        f = f0 + (f1 - f0) * i / n
        ph += 2 * math.pi * f / SR
        e = amp * math.exp(-decay * i / n) * _attack(i)
        out.append(int(32767 * e * math.sin(ph)))
    return out


def noise(dur: float, amp: float = 0.5, decay: float = 6.0, lowpass: float = 0.2) -> array:
    n = int(SR * dur)
    out = array("h")
    prev = 0.0
    for i in range(n):
        prev += lowpass * (random.uniform(-1, 1) - prev)   # lowpass 1 cực
        e = amp * math.exp(-decay * i / n) * _attack(i)
        out.append(int(32767 * e * prev))
    return out


def mix(*tracks: array) -> array:
    n = max(len(t) for t in tracks)
    out = array("h", [0] * n)
    for t in tracks:
        for i, v in enumerate(t):
            out[i] = max(-32767, min(32767, out[i] + v))
    return out


def seq(*tracks: array, gap: float = 0.0) -> array:
    out = array("h")
    pad = array("h", [0] * int(SR * gap))
    for i, t in enumerate(tracks):
        out.extend(t)
        if i < len(tracks) - 1:
            out.extend(pad)
    return out


def write_wav(name: str, data: array) -> None:
    path = os.path.join(OUT, name + ".wav")
    with wave.open(path, "w") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())
    print("✅ %-10s %.2fs  %5d bytes" % (name, len(data) / SR, os.path.getsize(path)))


def main() -> None:
    os.makedirs(OUT, exist_ok=True)
    write_wav("click",    sine(660, 0.05, 0.35, decay=9))
    write_wav("pickup",   seq(sine(988, 0.09, 0.40, 5), sine(1319, 0.12, 0.40, 5), gap=0.01))
    write_wav("hit",      mix(noise(0.09, 0.50, 8, 0.5), sine(140, 0.09, 0.50, 9)))
    write_wav("die",      mix(sweep(300, 80, 0.22, 0.45), noise(0.22, 0.20, 7, 0.35)))
    write_wav("slash",    mix(noise(0.11, 0.40, 7, 0.9), sweep(1800, 500, 0.09, 0.12)))
    write_wav("levelup",  seq(sine(523, 0.14, 0.42, 4), sine(659, 0.14, 0.42, 4),
                              sine(784, 0.14, 0.42, 4), sine(1046, 0.30, 0.45, 3), gap=0.01))
    write_wav("quest",    seq(sine(1319, 0.12, 0.35, 5), sine(1760, 0.18, 0.35, 4), gap=0.01))
    write_wav("faint",    mix(sweep(420, 170, 0.42, 0.40, 2.2), noise(0.42, 0.10, 4, 0.15)))
    write_wav("thunder",  mix(noise(0.55, 0.55, 3.2, 0.12), sine(55, 0.55, 0.60, 3.5)))
    write_wav("craft",    seq(sine(880, 0.10, 0.35, 5), sine(1047, 0.16, 0.35, 4), gap=0.01))
    # --- vòng lặp môi trường (loop 3s, biên độ ổn định để nối tiếp êm) ---
    write_wav("rain_loop",  _rain_loop(3.0))
    write_wav("night_loop", _night_loop(3.0))
    write_wav("wind_loop",  _wind_loop(3.0))


def _rain_loop(dur: float) -> array:
    n = int(SR * dur)
    out = array("h")
    prev = 0.0
    for i in range(n):
        t = i / SR
        prev += 0.06 * (random.uniform(-1, 1) - prev)          # nền mưa xào xạc
        swell = 0.8 + 0.2 * math.sin(2 * math.pi * t / dur)     # nhịp lên xuống êm
        out.append(int(32767 * 0.34 * swell * prev))
    return out


def _night_loop(dur: float) -> array:
    n = int(SR * dur)
    out = array("h", [0] * n)
    # dế kêu: 3 chùm mỗi giây, mỗi chùm ~60ms tần số 4200 Hz
    for k in range(int(dur * 3)):
        start = int((k / 3.0 + 0.05 * math.sin(k * 1.7)) * SR)
        for j in range(int(SR * 0.06)):
            idx = (start + j) % n                       # vòng lại = loop mượt
            e = 0.16 * math.exp(-6.0 * j / (SR * 0.06))
            out[idx] = max(-32767, min(32767, out[idx] + int(32767 * e * math.sin(2 * math.pi * 4200 * j / SR))))
    # nền đêm nhẹ
    prev = 0.0
    for i in range(n):
        prev += 0.02 * (random.uniform(-1, 1) - prev)
        out[i] = max(-32767, min(32767, out[i] + int(32767 * 0.05 * prev)))
    return out


def _wind_loop(dur: float) -> array:
    n = int(SR * dur)
    out = array("h")
    prev = 0.0
    for i in range(n):
        t = i / SR
        prev += 0.03 * (random.uniform(-1, 1) - prev)          # gió trầm
        swell = 0.55 + 0.45 * math.sin(2 * math.pi * t / dur)
        out.append(int(32767 * 0.3 * swell * prev))
    return out


if __name__ == "__main__":
    main()
