# -*- coding: utf-8 -*-
"""把生成的四帧奶蛙统一抠图、对齐、合成到透明色背景上。"""
import os
from PIL import Image, ImageDraw

KEY = (11, 43, 11)
RAW = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'raw')
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'assets')
os.makedirs(OUT, exist_ok=True)


def load_clean(name):
    p = os.path.join(RAW, name + '.png')
    im = Image.open(p)
    if 'A' in im.mode:
        im = im.convert('RGBA')
    else:
        im = im.convert('RGB')
        w, h = im.size
        for xy in [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)]:
            ImageDraw.floodfill(im, xy, (255, 0, 255), thresh=40)
        im = im.convert('RGBA')
        px = im.load()
        for y in range(h):
            for x in range(w):
                if px[x, y][:3] == (255, 0, 255):
                    px[x, y] = (0, 0, 0, 0)
    a = im.getchannel('A').point(lambda v: 0 if v < 26 else (255 if v > 230 else v))
    im.putalpha(a)
    return im


frames = {n: load_clean(n) for n in ['base', 'mouth_open', 'chew', 'laugh']}

boxes = {}
for n, im in frames.items():
    boxes[n] = im.getchannel('A').getbbox()
    print(n, boxes[n], im.size)

x0 = min(b[0] for b in boxes.values())
y0 = min(b[1] for b in boxes.values())
x1 = max(b[2] for b in boxes.values())
y1 = max(b[3] for b in boxes.values())
print('union', (x0, y0, x1, y1))

# 扩边并做成正方形，角色水平居中、底部对齐留少量空隙
pad = 18
x0 -= pad; y0 -= pad; x1 += pad; y1 += pad
cx = (x0 + x1) / 2
cw = max(x1 - x0, y1 - y0)
box = (int(cx - cw / 2) - 8, int(y0), int(cx + cw / 2) + 8, int(y0) + cw + 16)
print('crop box', box)

SIZE = 512
for n, im in frames.items():
    c = im.crop(box).resize((SIZE, SIZE), Image.LANCZOS)
    name = {'base': 'idle', 'mouth_open': 'mouth', 'chew': 'chew', 'laugh': 'laugh'}[n]
    c = c.convert('RGBA')
    c.save(os.path.join(OUT, name + '.png'))
    print('saved', name, c.size, c.getchannel('A').getbbox())
