"""Trace a flat raster icon (1024 px, transparent background) into the suite's SVG form.

Usage (in a venv with `pip install vtracer resvg-py pillow numpy`):
    python trace-icon.py branding/sources/<app>.png <out>/icon.svg

Each visible pixel is snapped to one of five colour roles (body, rim, shadow, hole, highlight), traced with
vtracer, and every path gets the role as its class, so the colours live in one <style> block. The suite values of
the roles are fixed below. The script prints how far the rendered SVG is from the source.
"""
import sys, io, re, numpy as np, vtracer, resvg_py
from PIL import Image
src, out = sys.argv[1], sys.argv[2]
ROLES = ["body", "rim", "shadow", "hole", "highlight"]
seeds = np.array([[0xfc,0xcb,0x42],[0xe9,0x8b,0x01],[0xc4,0x6e,0x01],[0xf5,0x9a,0x06],[0xf9,0xe4,0xb8]], float)
a = np.array(Image.open(src).convert("RGBA")); vis = a[..., 3] > 127; rgb = a[..., :3][vis].astype(float)
C = seeds.copy()
for _ in range(30):
    lab = np.argmin(((rgb[:, None] - C[None]) ** 2).sum(-1), 1)
    C = np.array([rgb[lab == i].mean(0) if (lab == i).any() else C[i] for i in range(len(C))])
C = C.round().astype(np.uint8)
# The suite's role colours (docs/standards/icons-branding.md); the per-image tones above only drive the snapping.
SUITE = np.array([[0xfc,0xcc,0x41],[0xe8,0x8a,0x01],[0xbd,0x6b,0x01],[0xf6,0x9d,0x04],[0xf9,0xe5,0xba]], np.uint8)
q = np.zeros_like(a); q[..., :3][vis] = C[lab]; q[..., 3][vis] = 255
import os, tempfile
qp = os.path.join(tempfile.mkdtemp(), "q.png"); Image.fromarray(q).save(qp)
cfg = vtracer.Config(clustering="color-cluster", hierarchical="stacked", mode="spline", filter_speckle=8,
    color_precision=8, layer_difference=4, corner_threshold=60, length_threshold=4.0, splice_threshold=45, path_precision=1)
svg = cfg.convert_bytes(open(qp, "rb").read(), "png")
# Snap every fill to its role and name the role, so a colour is changed in one place.
hexes = ["#%02x%02x%02x" % tuple(c) for c in SUITE]
def role(m):
    c = np.array([int(m.group(1)[i:i+2], 16) for i in (0, 2, 4)], float)
    return f'class="{ROLES[int(np.argmin(((C.astype(float) - c) ** 2).sum(1)))]}"'
paths = re.findall(r'<path [^>]*/>', svg)
body = "\n".join(re.sub(r'fill="#([0-9A-Fa-f]{6})"', role, p) for p in paths)
style = "\n".join(f"    .{r} {{ fill: {h}; }}" for r, h in zip(ROLES, hexes))
doc = f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 1024" width="1024" height="1024">
  <!-- Traced from the artist's raster original. The five colour roles are shared by the suite's icons. -->
  <style>
{style}
  </style>
{body}
</svg>
'''
open(out, "w").write(doc)
png = bytes(resvg_py.svg_to_bytes(svg_path=out, width=1024, height=1024))
r = np.array(Image.open(io.BytesIO(png)).convert("RGBA")).astype(int); comp = lambda x: x[..., :3] * (x[..., 3:4] / 255) + 128 * (1 - x[..., 3:4] / 255)
d = np.abs(comp(r) - comp(a.astype(int))).max(-1)
print(f"{src.split('/')[-1]}: {len(doc)//1024} KiB, {len(paths)} paths, colours {dict(zip(ROLES, hexes))}, "
      f"mean diff {d.mean():.2f}, px off >40: {(d>40).mean()*100:.2f}%")
