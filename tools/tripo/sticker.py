"""Turns a generated logo on white into the game's cream paper-cut sticker (transparent outside).

  uv run --with pillow --with numpy --with scipy python tools/tripo/sticker.py in.png out.png 830
"""
import sys
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

CREAM = np.array([243, 227, 195], dtype=float)
src, dst, height = sys.argv[1], sys.argv[2], int(sys.argv[3])
rgb = np.asarray(Image.open(src).convert('RGB')).astype(float)
ink = (255 - rgb.min(axis=2)) > 45                      # anything clearly not white paper
ink = ndimage.binary_opening(ink, iterations=1)         # drop single-pixel noise
grow = ndimage.distance_transform_edt(~ink) <= 70       # swell around the artwork…
shape = ndimage.distance_transform_edt(grow) > 34       # …then pull back: a smooth outline about 36 px out
shape = ndimage.binary_fill_holes(shape)
alpha = Image.fromarray((shape * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2.5))
paper = rgb * CREAM / 255.0                             # multiply: white becomes cream, ink stays ink
out = Image.fromarray(paper.clip(0, 255).astype(np.uint8)).convert('RGBA')
out.putalpha(alpha)
box = alpha.point(lambda v: 255 if v > 8 else 0).getbbox()
pad = 12
out = out.crop((max(box[0] - pad, 0), max(box[1] - pad, 0), min(box[2] + pad, out.width), min(box[3] + pad, out.height)))
width = round(out.width * height / out.height)
out.resize((width, height), Image.LANCZOS).save(dst)
print(dst, width, height)
