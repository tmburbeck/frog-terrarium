"""Writes how near things are in the three pictures, in small, as BackWallPictures.Near.cs.
  python3 depth.py <width> <height> <ship.raw> <city.raw> <space.raw> <out.cs>"""
import base64
import sys
import textwrap
import numpy as np

COLS, ROWS = 240, 25
w, h, raws, out = int(sys.argv[1]), int(sys.argv[2]), sys.argv[3:6], sys.argv[6]
text = ('namespace FrogTerrarium.Simulation\n{\n'
        '    // Written by tools/BackWallPainter/depth.py: how near things are, 240 across and 25 up from the bottom.\n'
        '    public static partial class BackWallPictures\n    {\n')
for name, raw in zip(('SunkenShip', 'CitySkyline', 'OuterSpace'), raws):
    d = np.asarray(np.memmap(raw, np.uint16, 'r', shape=(h, w, 4))[::-1, :, 3], np.float32)
    xs, ys = np.linspace(0, w, COLS + 1).astype(int), np.linspace(0, h, ROWS + 1).astype(int)
    small = np.add.reduceat(np.add.reduceat(d, ys[:-1], 0), xs[:-1], 1) / (np.diff(ys)[:, None] * np.diff(xs)[None])
    low, high = np.percentile(small, 1), np.percentile(small[5:], 99.8)
    small = np.clip((small - low) / (high - low), 0, 1)
    if name == 'CitySkyline':
        # Towers must stay upright from close by, so the city stands on a flat wall and only the river comes forward.
        y = (np.arange(ROWS) + 0.5) / ROWS * 5
        small = np.repeat(np.interp(y, [0.5, 1.4], [1, 0.3])[:, None], COLS, 1)
    # Soften it a little, so the picture isn't stretched over sudden steps.
    small = 0.5 * small + 0.25 * (np.roll(small, 1, 1) + np.roll(small, -1, 1))
    pad = np.pad(small, ((1, 1), (0, 0)), 'edge')
    small = 0.5 * small + 0.25 * (pad[:-2] + pad[2:])
    code = base64.b64encode((small * 255 + 0.5).astype(np.uint8).tobytes()).decode()
    lines = ' +\n'.join('            "%s"' % part for part in textwrap.wrap(code, 180))
    text += '        private const string %sNear =\n%s;\n' % (name, lines)
open(out, 'w', newline='\n').write(text + '    }\n}\n')
