# -*- coding: utf-8 -*-
"""从 idle.png 生成 exe 用的 ico。"""
from PIL import Image
import os

HERE = os.path.dirname(os.path.abspath(__file__))
src = Image.open(os.path.join(HERE, '..', 'assets', 'idle.png')).convert('RGB')
key = (11, 43, 11)
# 把绿色键色还原成透明
rgba = src.convert('RGBA')
px = rgba.load()
w, h = rgba.size
for y in range(h):
    for x in range(w):
        r, g, b, a = px[x, y]
        if abs(r - key[0]) < 6 and abs(g - key[1]) < 6 and abs(b - key[2]) < 6:
            px[x, y] = (0, 0, 0, 0)
rgba.save(os.path.join(HERE, '..', 'naiwa.ico'), sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (16, 16)])
print('ico ok')
