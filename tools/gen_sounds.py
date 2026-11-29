# -*- coding: utf-8 -*-
"""生成三个可爱的小音效：吧唧、吞咽、哈哈大笑。"""
import math, random, struct, wave, os

SR = 22050
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'assets')
os.makedirs(OUT, exist_ok=True)
random.seed(1)


def write(path, samples, gain=0.55):
    n = len(samples)
    data = b''.join(struct.pack('<h', int(max(-1.0, min(1.0, s * gain)) * 32767)) for s in samples)
    with wave.open(path, 'w') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data)
    print(path, round(n / SR, 2), 's')


def baji():
    s = []
    for rep in range(4):
        n = int(0.075 * SR)
        for k in range(n):
            t = k / SR
            env = math.exp(-t * 26) * (1 - math.exp(-t * 900))
            noise = random.uniform(-1, 1) * 0.45
            tone = (math.sin(2 * math.pi * 190 * t) * 0.55 +
                    math.sin(2 * math.pi * 380 * t) * 0.22)
            s.append((noise + tone) * env)
        s.extend([0.0] * int(0.025 * SR))
    return s


def gulp():
    s = []
    n = int(0.28 * SR)
    for k in range(n):
        t = k / SR
        f = 460 * (150 / 460) ** (t / 0.28)
        env = math.sin(math.pi * min(1, t / 0.28)) ** 1.4
        s.append((math.sin(2 * math.pi * f * t) * 0.7 +
                  math.sin(2 * math.pi * f * 2 * t) * 0.15 +
                  random.uniform(-1, 1) * 0.06) * env)
    return s


def laugh():
    s = []
    for i, (f0, dur) in enumerate([(620, 0.11), (700, 0.11), (660, 0.10), (600, 0.16)]):
        n = int(dur * SR)
        for k in range(n):
            t = k / SR
            env = math.sin(math.pi * min(1, t / dur)) ** 1.1
            vib = 1 + 0.03 * math.sin(2 * math.pi * 22 * t)
            f = f0 * vib * (1 + 0.06 * t)
            s.append((math.sin(2 * math.pi * f * t) * 0.62 +
                      math.sin(2 * math.pi * f * 2 * t) * 0.20 +
                      math.sin(2 * math.pi * f * 3 * t) * 0.09 + 
                      random.uniform(-1, 1) * 0.05) * env)
        s.extend([0.0] * int(0.02 * SR))
    s.append(0.0)
    n = int(0.35 * SR)
    for k in range(n):
        t = k / SR
        env = math.exp(-t * 7)
        f = 560 * (0.85 ** (t / 0.35))
        s.append(math.sin(2 * math.pi * f * t) * 0.5 * env)
    return s


write(os.path.join(OUT, 'baji.wav'), baji(), 0.5)
write(os.path.join(OUT, 'gulp.wav'), gulp(), 0.55)
write(os.path.join(OUT, 'laugh.wav'), laugh(), 0.5)
