# -*- coding: utf-8 -*-
"""用精灵图合成干净的展示图（cover.png + preview.gif）。"""
import os
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, '..', 'assets')
OUT = os.path.join(HERE, '..', 'screenshots')
os.makedirs(OUT, exist_ok=True)

FONT = r"C:\Windows\Fonts\msyh.ttc"
FONTB = r"C:\Windows\Fonts\msyhbd.ttc"


def bg(w, h):
    """深绿渐变 + 柔光。"""
    im = Image.new('RGB', (w, h))
    d = ImageDraw.Draw(im)
    for y in range(h):
        t = y / h
        c = (int(18 + 10 * (1 - t)), int(34 + 22 * (1 - t)), int(20 + 12 * (1 - t)))
        d.line([(0, y), (w, y)], fill=c)
    glow = Image.new('RGB', (w, h), (0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse([w * 0.15, -h * 0.2, w * 0.85, h * 0.9], fill=(70, 130, 70))
    glow = glow.filter(ImageFilter.GaussianBlur(120))
    im = Image.blend(im, Image.blend(im, glow, 0.45), 0.45)
    # 轻微暗角
    vig = Image.new('L', (w, h), 0)
    vd = ImageDraw.Draw(vig)
    vd.ellipse([-w * 0.35, -h * 0.35, w * 1.35, h * 1.35], fill=255)
    vig = vig.filter(ImageFilter.GaussianBlur(80))
    black = Image.new('RGB', (w, h), (0, 0, 0))
    im = Image.composite(im, black, vig)
    return im


def frog(name, size):
    im = Image.open(os.path.join(SRC, name + '.png')).convert('RGBA')
    return im.resize((size, size), Image.LANCZOS)


def paste_center(canvas, img, cx, cy):
    canvas.paste(img, (int(cx - img.width / 2), int(cy - img.height / 2)), img)


def bubble(canvas, text, cx, top, width=None):
    f = ImageFont.truetype(FONT, 30)
    tmp = ImageDraw.Draw(canvas)
    lines = text.split('\n')
    tw = max(tmp.textlength(l, font=f) for l in lines)
    lh = 46
    padx, pady = 28, 20
    bw = int(width or tw + padx * 2)
    bh = lh * len(lines) + pady * 2
    left = int(cx - bw / 2)
    box = [left, top, left + bw, top + bh]
    layer = Image.new('RGBA', canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    # 尾巴
    cx0 = cx
    d.polygon([(cx0 - 16, top + bh - 6), (cx0 + 16, top + bh - 6), (cx0, top + bh + 22)],
              fill=(255, 255, 255, 255))
    d.rounded_rectangle(box, radius=26, fill=(255, 255, 255, 255), outline=(127, 166, 90, 255), width=3)
    for i, l in enumerate(lines):
        w = d.textlength(l, font=f)
        d.text((cx - w / 2, top + pady + i * lh), l, font=f, fill=(40, 51, 31, 255))
    canvas = Image.alpha_composite(canvas.convert('RGBA'), layer)
    return canvas.convert('RGB')


# ---------- cover ----------
W, H = 1400, 900
cov = bg(W, H).convert('RGBA')
fr = frog('idle', 640)
paste_center(cov, fr, W * 0.5, H * 0.62)
cov = bubble(cov, '点我一下\n我就帮你吃掉一个文件～', W * 0.5, 50)
# 左下角小标签
d = ImageDraw.Draw(cov)
f2 = ImageFont.truetype(FONTB, 34)
d.text((60, H - 90), '奶蛙文件删除器', font=f2, fill=(210, 235, 200, 255))
cov.convert('RGB').save(os.path.join(OUT, 'cover.png'), quality=95)
print('cover ok')

# ---------- preview.gif ----------
G = 520
frames = []
seq = [('idle', None), ('mouth', '啊——张嘴！'), ('chew', '吧唧…吧唧…'), ('idle', '吧唧…吧唧…'),
       ('chew', '吧唧…吧唧…'), ('laugh', '嗝～真香！哇哈哈哈！')]
for name, text in seq:
    canvas = bg(G, G).convert('RGBA')
    f = frog(name, 430)
    paste_center(canvas, f, G / 2, G * 0.62)
    if text:
        canvas = bubble(canvas, text, G / 2, 26)
    frames.append(canvas.convert('P', palette=Image.ADAPTIVE, colors=200))
frames[0].save(os.path.join(OUT, 'preview.gif'), save_all=True, append_images=frames[1:],
               duration=[600, 500, 400, 400, 400, 900], loop=0, optimize=True)
print('gif ok', len(frames))
