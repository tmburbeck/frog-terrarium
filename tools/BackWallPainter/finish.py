"""Turns a raw painting from paint.js into the picture the game uses: a little glow round bright things,
film-like contrast, and a hint of grain so smooth skies don't band.
  python3 finish.py <raw> <width> <height> <exposure> <colour> <out.jpg> [depth.png]
Colour is how strong the colours are: 1 as painted, less for a duller, more natural look."""
import sys
import numpy as np
from PIL import Image

def blur(a, r):
    """A soft wrap-round blur (three box blurs each way)."""
    for _ in range(3):
        for axis in (1, 0):
            pad = [(0, 0)] * 3
            pad[axis] = (r + 1, r)
            c = np.cumsum(np.pad(a, pad, mode='wrap' if axis == 1 else 'edge'), axis=axis, dtype=np.float64)
            n = a.shape[axis]
            a = ((np.take(c, np.arange(2 * r + 1, n + 2 * r + 1), axis) - np.take(c, np.arange(0, n), axis)) / (2 * r + 1)).astype(np.float32)
    return a

raw, w, h, exposure, colour, out = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), float(sys.argv[4]), float(sys.argv[5]), sys.argv[6]
d = np.fromfile(raw, np.uint16).reshape(h, w, 4).astype(np.float32) / 65535
c = d[..., :3] ** 2 * 6 * exposure
glow = np.maximum(c - 0.7, 0)
c = c + 0.10 * blur(glow, max(1, w // 1000)) + 0.07 * blur(glow, max(1, w // 260))
c = np.clip(c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14), 0, 1) ** (1 / 2.2)
grey = c @ np.array([0.3, 0.59, 0.11], np.float32)
c = grey[..., None] + (c - grey[..., None]) * colour
c += np.random.default_rng(1).normal(0, 0.006, (h, w, 1)).astype(np.float32)
Image.fromarray((np.clip(c, 0, 1) * 255 + 0.5).astype(np.uint8)).save(out, quality=92, subsampling=0)
if len(sys.argv) > 7:
    Image.fromarray((np.clip(d[..., 3], 0, 1) * 255).astype(np.uint8)).save(sys.argv[7])
