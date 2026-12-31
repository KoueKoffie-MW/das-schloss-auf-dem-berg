"""
Shared procedural 3D toybox builders, high-res pure-NumPy texture painters,
real-zebra-hide recolorer, and Unity FBX exporter for 'Das Schloss auf dem Berg' (Blender 5.3).

Coordinate convention:
- Ground base sits at Z = 0 in Blender (Y = 0 in Unity).
- Front of every character/animal/prop faces -Y in Blender (+Z forward in Unity when exported
  with axis_forward='-Z', axis_up='Y').
"""
import collections
import math
import os
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Euler

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
MODELS_DIR = os.path.join(PROJECT_ROOT, "Assets", "Resources", "Models")
TEX_DIR = os.path.join(MODELS_DIR, "Textures")
RAW_ZEBRA_PATH = os.path.join(os.path.dirname(__file__), "raw_zebra_skin.jpg")
RAW_LEOPARD_PATH = os.path.join(os.path.dirname(__file__), "raw_leopard_skin.jpg")


def ensure_dirs():
    os.makedirs(MODELS_DIR, exist_ok=True)
    os.makedirs(TEX_DIR, exist_ok=True)


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def hex_rgba(hex_str, a=1.0):
    h = hex_str.lstrip("#")
    return (int(h[0:2], 16) / 255.0, int(h[2:4], 16) / 255.0, int(h[4:6], 16) / 255.0, a)


def hex_rgb_u8(hex_str):
    h = hex_str.lstrip("#")
    return np.array([int(h[0:2], 16) / 255.0, int(h[2:4], 16) / 255.0, int(h[4:6], 16) / 255.0], dtype=np.float32)


def _save_rgba_png(filename, rgba_arr):
    """Saves an (H, W, 4) float32 array in [0,1] (row 0 = bottom, row H-1 = top) to TEX_DIR."""
    ensure_dirs()
    h, w, _ = rgba_arr.shape
    path = os.path.join(TEX_DIR, filename)
    img = bpy.data.images.new(name=filename, width=w, height=h, alpha=True)
    rgba_arr = np.clip(rgba_arr, 0.0, 1.0).astype(np.float32)
    img.pixels.foreach_set(rgba_arr.ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
    return path


def _draw_circle(img, cx, cy, rx, ry, color, soft=0.0, opacity=1.0):
    h, w, _ = img.shape
    x0 = max(0, int(cx - rx - 3))
    x1 = min(w, int(cx + rx + 4))
    y0 = max(0, int(cy - ry - 3))
    y1 = min(h, int(cy + ry + 4))
    if x1 <= x0 or y1 <= y0:
        return
    yy, xx = np.mgrid[y0:y1, x0:x1]
    d = np.sqrt(((xx - cx) / max(rx, 1e-4)) ** 2 + ((yy - cy) / max(ry, 1e-4)) ** 2)
    if soft > 0.0:
        a = np.clip((1.0 - d) / soft, 0.0, 1.0) * opacity
    else:
        a = np.clip((1.0 - d) * 20.0, 0.0, 1.0) * opacity
    col = np.array(color, dtype=np.float32)
    patch = img[y0:y1, x0:x1, :3]
    img[y0:y1, x0:x1, :3] = patch * (1.0 - a[:, :, None]) + col[None, None, :] * a[:, :, None]


def _draw_arc(img, cx, cy, rx, ry, thickness, color, t_min, t_max, opacity=1.0):
    steps = 160
    for i in range(steps):
        t = t_min + (t_max - t_min) * (i / (steps - 1))
        px = cx + math.cos(t) * rx
        py = cy + math.sin(t) * ry
        _draw_circle(img, px, py, thickness, thickness, color, opacity=opacity)


def _draw_polyline(img, pts, thickness, color):
    for i in range(len(pts) - 1):
        x0, y0 = pts[i]
        x1, y1 = pts[i + 1]
        dist = max(abs(x1 - x0), abs(y1 - y0))
        steps = max(4, int(dist * 1.5))
        for s in range(steps + 1):
            t = s / steps
            _draw_circle(img, x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, thickness, thickness, color)


def _draw_star(img, cx, cy, r_out, r_in, color):
    h, w, _ = img.shape
    x0 = max(0, int(cx - r_out - 2))
    x1 = min(w, int(cx + r_out + 3))
    y0 = max(0, int(cy - r_out - 2))
    y1 = min(h, int(cy + r_out + 3))
    if x1 <= x0 or y1 <= y0:
        return
    yy, xx = np.mgrid[y0:y1, x0:x1]
    dx = xx - cx
    dy = yy - cy
    ang = np.arctan2(dy, dx) - math.pi * 0.5
    dist = np.sqrt(dx * dx + dy * dy)
    sector = (ang % (2 * math.pi / 5)) - (math.pi / 5)
    t = np.abs(sector) / (math.pi / 5)
    r = r_out * (1.0 - t) + r_in * t
    a = np.clip((r - dist) * 1.5, 0.0, 1.0)
    col = np.array(color, dtype=np.float32)
    patch = img[y0:y1, x0:x1, :3]
    img[y0:y1, x0:x1, :3] = patch * (1.0 - a[:, :, None]) + col[None, None, :] * a[:, :, None]


def _draw_ansunet_text(img, x0, y_base, scale, color):
    """Draws crisp rounded hand-lettered 'Ansunet' (row 0 = bottom, row H-1 = top)."""
    strokes = {
        "A": [[(0.0, 0.0), (0.45, 1.0), (0.9, 0.0)], [(0.18, 0.36), (0.72, 0.36)]],
        "n": [[(0.0, 0.0), (0.0, 0.62)], [(0.0, 0.44), (0.2, 0.62), (0.5, 0.62), (0.65, 0.44), (0.65, 0.0)]],
        "s": [[(0.58, 0.55), (0.35, 0.64), (0.10, 0.56), (0.10, 0.38), (0.55, 0.25), (0.58, 0.08), (0.30, 0.0), (0.06, 0.08)]],
        "u": [[(0.05, 0.62), (0.05, 0.18), (0.22, 0.0), (0.48, 0.0), (0.64, 0.18)], [(0.64, 0.62), (0.64, 0.0)]],
        "e": [[(0.08, 0.32), (0.64, 0.32), (0.62, 0.52), (0.38, 0.64), (0.12, 0.54), (0.06, 0.28), (0.16, 0.05), (0.44, 0.0), (0.62, 0.08)]],
        "t": [[(0.28, 0.90), (0.28, 0.10), (0.44, 0.0), (0.58, 0.06)], [(0.06, 0.60), (0.56, 0.60)]],
    }
    advances = {"A": 1.05, "n": 0.80, "s": 0.72, "u": 0.80, "e": 0.78, "t": 0.66}
    cx = x0
    th = max(3.0, scale * 0.108)
    for ch in "Ansunet":
        for poly in strokes[ch]:
            pts = [(cx + px * scale, y_base + py * scale) for px, py in poly]
            _draw_polyline(img, pts, th, color)
        cx += advances[ch] * scale


def _draw_mathilda_text(img, x0, y_base, scale, color):
    """Draws crisp rounded hand-lettered 'Mathilda' (row 0 = bottom, row H-1 = top)."""
    strokes = {
        "M": [[(0.0, 0.0), (0.04, 0.96), (0.48, 0.34), (0.92, 0.96), (0.96, 0.0)]],
        "a": [[(0.56, 0.56), (0.34, 0.64), (0.10, 0.50), (0.08, 0.16), (0.32, 0.0), (0.56, 0.14)], [(0.58, 0.62), (0.58, 0.0)]],
        "t": [[(0.28, 0.92), (0.28, 0.10), (0.44, 0.0), (0.56, 0.06)], [(0.06, 0.60), (0.54, 0.60)]],
        "h": [[(0.08, 0.94), (0.08, 0.0)], [(0.08, 0.44), (0.26, 0.62), (0.50, 0.62), (0.62, 0.42), (0.62, 0.0)]],
        "i": [[(0.20, 0.62), (0.20, 0.0)], [(0.20, 0.86), (0.20, 0.88)]],
        "l": [[(0.20, 0.94), (0.20, 0.08), (0.32, 0.0)]],
        "d": [[(0.56, 0.56), (0.34, 0.64), (0.10, 0.50), (0.08, 0.16), (0.32, 0.0), (0.56, 0.14)], [(0.58, 0.94), (0.58, 0.0)]],
    }
    advances = {"M": 1.12, "a": 0.72, "t": 0.62, "h": 0.76, "i": 0.40, "l": 0.40, "d": 0.74}
    cx = x0
    th = max(3.0, scale * 0.106)
    for ch in "Mathilda":
        for poly in strokes[ch]:
            pts = [(cx + px * scale, y_base + py * scale) for px, py in poly]
            _draw_polyline(img, pts, th, color)
        cx += advances[ch] * scale


def build_recolored_owley_leopard_texture(raw_leopard_path=RAW_LEOPARD_PATH, out_size=1024):
    """
    Loads a real photographic leopard-fur texture and recolors it into STRICTLY 2 colors
    (no white or brown!): bright sunshine yellow (#FFD83D) coat + vivid crimson red (#E62E3D)
    leopard rosettes & spots, preserving organic spot edges and subtle feather grain.
    """
    yellow_rgb = hex_rgb_u8("#FFD83D")[None, None, :]
    red_rgb = hex_rgb_u8("#E62E3D")[None, None, :]

    if not os.path.exists(raw_leopard_path):
        print(f"[common_3d] WARNING: {raw_leopard_path} not found — using 2-color rosette fallback.")
        S = out_size
        out = np.ones((S, S, 4), dtype=np.float32)
        out[:, :, :3] = yellow_rgb
        rng = np.random.default_rng(19)
        for _ in range(95):
            cx = rng.uniform(0, S)
            cy = rng.uniform(0, S)
            rr = rng.uniform(22, 38)
            _draw_arc(out, cx, cy, rr, rr * rng.uniform(0.8, 1.1), 10.0, hex_rgb_u8("#E62E3D"), 0.0, math.pi * 1.65)
            _draw_circle(out, cx + rng.uniform(-6, 6), cy + rng.uniform(-6, 6), 7.0, 7.0, hex_rgb_u8("#E62E3D"))
        return _save_rgba_png("tex_owley_leopard.png", out)

    img = bpy.data.images.load(raw_leopard_path, check_existing=False)
    iw, ih = img.size[0], img.size[1]
    buf = np.empty(iw * ih * 4, dtype=np.float32)
    img.pixels.foreach_get(buf)
    bpy.data.images.remove(img)
    src = buf.reshape((ih, iw, 4))

    side = int(min(iw, ih) * 0.68)
    sy = (ih - side) // 2
    sx = (iw - side) // 2
    crop = src[sy:sy + side, sx:sx + side, :3]
    idx = np.linspace(0, side - 1, out_size).astype(np.int32)
    rgb_src = crop[np.ix_(idx, idx)]

    # Isolate organic dark leopard rosettes/spots from light fur
    lum = 0.299 * rgb_src[:, :, 0] + 0.587 * rgb_src[:, :, 1] + 0.114 * rgb_src[:, :, 2]
    lo, hi = np.percentile(lum, [4, 96])
    lum_n = np.clip((lum - lo) / max(1e-4, hi - lo), 0.0, 1.0)

    # Smooth anti-aliased 2-color blend: 0.0 = yellow coat, 1.0 = red rosette/spot
    spot_alpha = np.clip((0.46 - lum_n) / 0.16, 0.0, 1.0)[:, :, None]
    feather_grain = np.clip(0.92 + 0.14 * lum_n, 0.92, 1.06)[:, :, None]

    out_rgb = (yellow_rgb * (1.0 - spot_alpha) + red_rgb * spot_alpha) * feather_grain
    out_rgba = np.ones((out_size, out_size, 4), dtype=np.float32)
    out_rgba[:, :, :3] = np.clip(out_rgb, 0.0, 1.0)

    saved = _save_rgba_png("tex_owley_leopard.png", out_rgba)
    print(f"[common_3d] Recolored real leopard texture (2-color yellow+red, no white/brown) -> {saved}")
    return saved


def build_recolored_hobbi_zebra_texture(raw_zebra_path=RAW_ZEBRA_PATH, out_size=1024):
    """
    Loads a real photographic zebra-hide texture and recolors it into STRICTLY 2 colors
    (no white!): vibrant pastel pink (#FF85C4) light coat + rich sky blue (#32AEFF) stripes,
    preserving natural organic stripe shapes and subtle plush fur-grain variation.
    """
    pink_rgb = hex_rgb_u8("#FF85C4")[None, None, :]
    blue_rgb = hex_rgb_u8("#32AEFF")[None, None, :]

    if not os.path.exists(raw_zebra_path):
        print(f"[common_3d] WARNING: {raw_zebra_path} not found — using 2-color wave fallback.")
        S = out_size
        yy, xx = np.mgrid[0:S, 0:S]
        w1 = np.sin(yy / S * math.pi * 6.0) * 32.0 + np.cos(xx / S * math.pi * 4.0) * 16.0
        stripe_alpha = np.clip((np.sin((xx + w1) / S * math.pi * 10.0) + 0.15) * 4.0, 0.0, 1.0)[:, :, None]
        out = np.ones((S, S, 4), dtype=np.float32)
        out[:, :, :3] = pink_rgb * (1.0 - stripe_alpha) + blue_rgb * stripe_alpha
        return _save_rgba_png("tex_hobbi_zebra.png", out)

    img = bpy.data.images.load(raw_zebra_path, check_existing=False)
    iw, ih = img.size[0], img.size[1]
    buf = np.empty(iw * ih * 4, dtype=np.float32)
    img.pixels.foreach_get(buf)
    bpy.data.images.remove(img)
    src = buf.reshape((ih, iw, 4))

    # Center-crop square and resize cleanly
    side = min(iw, ih)
    sy = (ih - side) // 2
    sx = (iw - side) // 2
    crop = src[sy:sy + side, sx:sx + side, :3]
    idx = np.linspace(0, side - 1, out_size).astype(np.int32)
    rgb_src = crop[np.ix_(idx, idx)]

    # Normalize luminance to isolate real dark zebra stripes from light fur
    lum = 0.299 * rgb_src[:, :, 0] + 0.587 * rgb_src[:, :, 1] + 0.114 * rgb_src[:, :, 2]
    lo, hi = np.percentile(lum, [4, 96])
    lum_n = np.clip((lum - lo) / max(1e-4, hi - lo), 0.0, 1.0)

    # Smooth anti-aliased 2-color blend: 0.0 = pink coat, 1.0 = sky-blue stripe (NO white!)
    stripe_alpha = np.clip((0.56 - lum_n) / 0.22, 0.0, 1.0)[:, :, None]

    # Subtle plush fur-grain variation preserved cleanly around [0.90, 1.06]
    fur_grain = np.clip(0.90 + 0.16 * lum_n, 0.90, 1.06)[:, :, None]

    out_rgb = (pink_rgb * (1.0 - stripe_alpha) + blue_rgb * stripe_alpha) * fur_grain
    out_rgba = np.ones((out_size, out_size, 4), dtype=np.float32)
    out_rgba[:, :, :3] = np.clip(out_rgb, 0.0, 1.0)

    saved = _save_rgba_png("tex_hobbi_zebra.png", out_rgba)
    print(f"[common_3d] Recolored real zebra texture (2-color pink+blue, no white) -> {saved}")
    return saved


def generate_all_textures():
    """Creates high-res stylized PNG textures into Assets/Resources/Models/Textures/."""
    ensure_dirs()

    # 1. tex_ansunet_face.png (1024x1024) - rich Nintendo/Pixar-style toddler face
    S = 1024
    img = np.ones((S, S, 4), dtype=np.float32)
    skin = hex_rgb_u8("#FCE0D0")
    img[:, :, :3] = skin
    # Subtle warm forehead/chin ambient shading
    yy = np.linspace(0.0, 1.0, S, dtype=np.float32)[:, None, None]
    img[:, :, :3] *= (0.97 + 0.045 * yy)
    # Multi-layered soft rosy cheeks
    _draw_circle(img, 300, 418, 108, 72, hex_rgb_u8("#FFA2BB"), soft=0.95, opacity=0.65)
    _draw_circle(img, 724, 418, 108, 72, hex_rgb_u8("#FFA2BB"), soft=0.95, opacity=0.65)
    _draw_circle(img, 310, 424, 52, 34, hex_rgb_u8("#FF85A8"), soft=0.95, opacity=0.45)
    _draw_circle(img, 714, 424, 52, 34, hex_rgb_u8("#FF85A8"), soft=0.95, opacity=0.45)
    # Tiny blush nose highlight
    _draw_circle(img, 512, 448, 32, 20, hex_rgb_u8("#E89F8A"), soft=0.85, opacity=0.55)
    _draw_circle(img, 512, 456, 12, 7, hex_rgb_u8("#FFF0E8"), soft=0.8, opacity=0.45)
    # Expressive layered sky-blue toddler eyes
    for ex in (362, 662):
        # Soft sclera + slight upper-lid shadow
        _draw_circle(img, ex, 552, 86, 94, hex_rgb_u8("#FBFBFF"))
        _draw_arc(img, ex, 560, 84, 88, 10, hex_rgb_u8("#D8CFE0"), math.pi * 0.14, math.pi * 0.86, opacity=0.55)
        # Outer limbal ring + gradient iris
        _draw_circle(img, ex, 544, 68, 76, hex_rgb_u8("#2E5D8F"))
        _draw_circle(img, ex, 542, 60, 68, hex_rgb_u8("#4C93CE"))
        _draw_circle(img, ex, 534, 48, 52, hex_rgb_u8("#76C4F5"))
        # Deep pupil
        _draw_circle(img, ex, 546, 35, 40, hex_rgb_u8("#1A2233"))
        # Glossy catchlights
        _draw_circle(img, ex - 22, 578, 19, 19, hex_rgb_u8("#FFFFFF"))
        _draw_circle(img, ex + 20, 516, 10, 10, hex_rgb_u8("#FFFFFF"))
        _draw_circle(img, ex - 10, 522, 6, 6, hex_rgb_u8("#D8F2FF"), opacity=0.8)
        # Eyelid crease & curved lashes
        _draw_arc(img, ex, 562, 82, 84, 10.5, hex_rgb_u8("#452E24"), math.pi * 0.11, math.pi * 0.89)
        _draw_arc(img, ex, 594, 72, 60, 4.0, hex_rgb_u8("#C99684"), math.pi * 0.22, math.pi * 0.78, opacity=0.65)
        # Feathered chestnut eyebrows
        _draw_arc(img, ex, 650, 74, 30, 10.5, hex_rgb_u8("#6B4733"), math.pi * 0.16, math.pi * 0.84)
    # Sweet rosy smile + soft lower lip hint
    _draw_arc(img, 512, 392, 80, 54, 10.5, hex_rgb_u8("#C85666"), math.pi * 1.15, math.pi * 1.85)
    _draw_circle(img, 512, 330, 32, 10, hex_rgb_u8("#EE98A4"), soft=0.9, opacity=0.45)
    _save_rgba_png("tex_ansunet_face.png", img)

    # 2. tex_ansunet_hair.png (512x512) - painted silky chestnut hair strands + warm sheen
    H = 512
    yy, xx = np.mgrid[0:H, 0:H]
    strand_a = np.sin(xx / H * math.pi * 42.0) * 0.5 + 0.5
    strand_b = np.sin(xx / H * math.pi * 96.0 + np.sin(yy / H * math.pi * 2.0) * 1.5) * 0.5 + 0.5
    sheen = np.exp(-((yy / H - 0.62) ** 2) / 0.022) * 0.26
    base = hex_rgb_u8("#6E4833")[None, None, :]
    dark = hex_rgb_u8("#4D3021")[None, None, :]
    gold = hex_rgb_u8("#B58059")[None, None, :]
    hair = np.ones((H, H, 4), dtype=np.float32)
    mix = (0.55 * strand_a + 0.45 * strand_b)[:, :, None]
    rgb = dark * (1.0 - mix) + base * mix
    rgb = rgb * (1.0 - sheen[:, :, None]) + gold * sheen[:, :, None]
    hair[:, :, :3] = rgb
    _save_rgba_png("tex_ansunet_hair.png", hair)

    # 3. tex_ansunet_shirt.png (1024x1024) - coral-red shirt with "Ansunet" & crisp MATLAB logo
    img = np.ones((S, S, 4), dtype=np.float32)
    img[:, :, :3] = hex_rgb_u8("#F2524D")
    # Save matching pure solid coral texture so sleeves/hem match the chest sRGB 100% identically!
    solid_shirt = np.ones((128, 128, 4), dtype=np.float32)
    solid_shirt[:, :, :3] = hex_rgb_u8("#F2524D")
    _save_rgba_png("tex_ansunet_shirt_solid.png", solid_shirt)

    # Subtle Simscape sleeve patch texture (same coral base!)
    sleeve_img = np.ones((256, 256, 4), dtype=np.float32)
    sleeve_img[:, :, :3] = hex_rgb_u8("#F2524D")
    sleeve_img[96:164, 78:178, :3] = hex_rgb_u8("#CFE8FA")
    sleeve_img[106:142, 88:168, :3] = hex_rgb_u8("#5BA2DC")
    sleeve_img[146:158, 96:160, :3] = hex_rgb_u8("#316A9E")
    _save_rgba_png("tex_ansunet_sleeve.png", sleeve_img)

    # Crisp centered "Ansunet" text across chest + gentle underline + refined MATLAB L-membrane badge
    _draw_ansunet_text(img, 126, 438, 134, hex_rgb_u8("#FFFFFF"))
    _draw_polyline(img, [(144, 404), (878, 412)], 12.0, hex_rgb_u8("#FFE8E6"))
    mx, my = 742, 676
    _draw_polyline(img, [(mx - 68, my - 18), (mx + 4, my + 48), (mx + 68, my - 36), (mx - 12, my - 44), (mx - 68, my - 18)], 18, hex_rgb_u8("#357FC4"))
    _draw_polyline(img, [(mx - 40, my - 8), (mx + 8, my + 34), (mx + 48, my - 22)], 21, hex_rgb_u8("#F26C29"))
    _draw_circle(img, mx + 4, my + 12, 24, 24, hex_rgb_u8("#FFD166"))
    _save_rgba_png("tex_ansunet_shirt.png", img)

    # 4. tex_ansunet_pants.png (256x256) - royal blue & white wavy zebra stripes
    P = 256
    yy, xx = np.mgrid[0:P, 0:P]
    wave = np.sin(xx / P * math.pi * 4.0) * 14.0 + np.cos(xx / P * math.pi * 2.0) * 8.0
    stripe = np.sin((yy + wave) / P * math.pi * 12.0)
    mask = np.clip((stripe + 0.15) * 4.0, 0.0, 1.0)[:, :, None]
    blue = hex_rgb_u8("#3C7AC9")[None, None, :]
    white = hex_rgb_u8("#F5F9FF")[None, None, :]
    pants = np.ones((P, P, 4), dtype=np.float32)
    pants[:, :, :3] = blue * mask + white * (1.0 - mask)
    _save_rgba_png("tex_ansunet_pants.png", pants)

    # 5. tex_hobbi_zebra.png (1024x1024) - recolored from REAL zebra hide photograph!
    build_recolored_hobbi_zebra_texture(RAW_ZEBRA_PATH, out_size=1024)

    # 6. tex_fawn_spots.png (256x256)
    img = np.ones((P, P, 4), dtype=np.float32)
    img[:, :, :3] = hex_rgb_u8("#C98E5B")
    rng = np.random.default_rng(42)
    for _ in range(28):
        cx = rng.uniform(16, P - 16)
        cy = rng.uniform(16, P - 16)
        _draw_circle(img, cx, cy, rng.uniform(8, 15), rng.uniform(6, 12), hex_rgb_u8("#FFF4E4"), soft=0.35)
    _save_rgba_png("tex_fawn_spots.png", img)

    # 7. tex_mushroom_cap.png (256x256)
    img = np.ones((P, P, 4), dtype=np.float32)
    img[:, :, :3] = hex_rgb_u8("#F04F78")
    spots = [(45, 70, 22), (128, 110, 26), (205, 80, 20), (85, 175, 24), (175, 185, 22), (235, 170, 16), (25, 195, 15)]
    for cx, cy, r in spots:
        _draw_circle(img, cx, cy, r, r, hex_rgb_u8("#FFF9F2"), soft=0.2)
    _save_rgba_png("tex_mushroom_cap.png", img)

    # 8. tex_picnic_gingham.png (256x256)
    yy, xx = np.mgrid[0:P, 0:P]
    gx = ((xx // 32) % 2).astype(np.float32)
    gy = ((yy // 32) % 2).astype(np.float32)
    gval = (gx + gy)[:, :, None] * 0.5
    img = np.ones((P, P, 4), dtype=np.float32)
    w_col = hex_rgb_u8("#FFF9FC")[None, None, :]
    p_col = hex_rgb_u8("#FF8CC4")[None, None, :]
    img[:, :, :3] = w_col * (1.0 - gval) + p_col * gval
    _save_rgba_png("tex_picnic_gingham.png", img)

    # 9. tex_starlight_dress.png (512x512)
    img = np.ones((H, H, 4), dtype=np.float32)
    yy = np.linspace(0.0, 1.0, H, dtype=np.float32)[:, None, None]
    top_c = hex_rgb_u8("#3B3A8C")[None, None, :]
    bot_c = hex_rgb_u8("#26225E")[None, None, :]
    img[:, :, :3] = bot_c * (1.0 - yy) + top_c * yy
    rng = np.random.default_rng(7)
    for _ in range(42):
        sx = rng.uniform(24, H - 24)
        sy = rng.uniform(24, H - 24)
        sr = rng.uniform(10, 22)
        _draw_star(img, sx, sy, sr, sr * 0.42, hex_rgb_u8("#FFE27A"))
    _save_rgba_png("tex_starlight_dress.png", img)

    # 10. tex_mathilda_face.png (1024x1024) - golden-blonde friend with warm hazel/brown eyes
    img = np.ones((S, S, 4), dtype=np.float32)
    skin_m = hex_rgb_u8("#FCE0D0")
    img[:, :, :3] = skin_m
    yy_s = np.linspace(0.0, 1.0, S, dtype=np.float32)[:, None, None]
    img[:, :, :3] *= (0.97 + 0.045 * yy_s)
    # Soft rosy cheeks
    _draw_circle(img, 300, 418, 106, 70, hex_rgb_u8("#FFA6B8"), soft=0.95, opacity=0.60)
    _draw_circle(img, 724, 418, 106, 70, hex_rgb_u8("#FFA6B8"), soft=0.95, opacity=0.60)
    _draw_circle(img, 310, 424, 50, 32, hex_rgb_u8("#FF8CA8"), soft=0.95, opacity=0.40)
    _draw_circle(img, 714, 424, 50, 32, hex_rgb_u8("#FF8CA8"), soft=0.95, opacity=0.40)
    # Cute blush nose highlight
    _draw_circle(img, 512, 448, 30, 19, hex_rgb_u8("#E89F8A"), soft=0.85, opacity=0.52)
    _draw_circle(img, 512, 456, 11, 7, hex_rgb_u8("#FFF0E8"), soft=0.8, opacity=0.42)
    # Expressive warm hazel/brown layered eyes
    for ex in (362, 662):
        _draw_circle(img, ex, 552, 86, 94, hex_rgb_u8("#FBFBFF"))
        _draw_arc(img, ex, 560, 84, 88, 10, hex_rgb_u8("#DDD2D0"), math.pi * 0.14, math.pi * 0.86, opacity=0.52)
        _draw_circle(img, ex, 544, 68, 76, hex_rgb_u8("#3D2614"))  # deep limbal ring
        _draw_circle(img, ex, 542, 60, 68, hex_rgb_u8("#7D4E24"))  # warm hazel-brown
        _draw_circle(img, ex, 534, 46, 50, hex_rgb_u8("#BA863B"))  # golden-amber hazel glow
        _draw_circle(img, ex, 546, 35, 40, hex_rgb_u8("#18120E"))  # pupil
        _draw_circle(img, ex - 22, 578, 19, 19, hex_rgb_u8("#FFFFFF"))
        _draw_circle(img, ex + 20, 516, 10, 10, hex_rgb_u8("#FFFFFF"))
        _draw_circle(img, ex - 10, 522, 6, 6, hex_rgb_u8("#FFF2D8"), opacity=0.8)
        _draw_arc(img, ex, 562, 82, 84, 10.5, hex_rgb_u8("#4D3520"), math.pi * 0.11, math.pi * 0.89)
        _draw_arc(img, ex, 594, 72, 60, 4.0, hex_rgb_u8("#C99A7E"), math.pi * 0.22, math.pi * 0.78, opacity=0.60)
        # Feathered golden-brown eyebrows
        _draw_arc(img, ex, 650, 74, 30, 10.0, hex_rgb_u8("#8A653A"), math.pi * 0.16, math.pi * 0.84)
    # Sweet playful grin (warm gentle smile inspired by Mathilda's photo)
    _draw_arc(img, 512, 396, 88, 52, 10.5, hex_rgb_u8("#C85C6C"), math.pi * 1.14, math.pi * 1.90)
    _draw_circle(img, 512, 336, 34, 10, hex_rgb_u8("#EE9BA8"), soft=0.9, opacity=0.42)
    _save_rgba_png("tex_mathilda_face.png", img)

    # 11. tex_mathilda_hair.png (512x512) - silky golden blonde strands + champagne sheen
    yy, xx = np.mgrid[0:H, 0:H]
    strand_a = np.sin(xx / H * math.pi * 40.0 + np.sin(yy / H * math.pi * 3.0) * 1.2) * 0.5 + 0.5
    strand_b = np.sin(xx / H * math.pi * 92.0 + np.sin(yy / H * math.pi * 2.0) * 1.6) * 0.5 + 0.5
    sheen = np.exp(-((yy / H - 0.58) ** 2) / 0.025) * 0.30
    b_gold = hex_rgb_u8("#E8C16F")[None, None, :]
    d_honey = hex_rgb_u8("#C49645")[None, None, :]
    l_champ = hex_rgb_u8("#FFF0B8")[None, None, :]
    hair_m = np.ones((H, H, 4), dtype=np.float32)
    mix_m = (0.55 * strand_a + 0.45 * strand_b)[:, :, None]
    rgb_m = d_honey * (1.0 - mix_m) + b_gold * mix_m
    rgb_m = rgb_m * (1.0 - sheen[:, :, None]) + l_champ * sheen[:, :, None]
    hair_m[:, :, :3] = rgb_m
    _save_rgba_png("tex_mathilda_hair.png", hair_m)

    # 12. tex_mathilda_shirt.png (1024x1024) + solid lilac matching base
    img = np.ones((S, S, 4), dtype=np.float32)
    img[:, :, :3] = hex_rgb_u8("#A879E8")
    solid_lilac = np.ones((128, 128, 4), dtype=np.float32)
    solid_lilac[:, :, :3] = hex_rgb_u8("#A879E8")
    _save_rgba_png("tex_mathilda_shirt_solid.png", solid_lilac)
    _draw_mathilda_text(img, 146, 442, 134, hex_rgb_u8("#FFFFFF"))
    _draw_polyline(img, [(154, 408), (870, 412)], 11.0, hex_rgb_u8("#EFE4FF"))
    _draw_star(img, 760, 682, 56, 24, hex_rgb_u8("#FFE066"))
    _draw_star(img, 760, 682, 34, 14, hex_rgb_u8("#FFF7D1"))
    _draw_star(img, 240, 696, 26, 11, hex_rgb_u8("#FFE899"))
    _save_rgba_png("tex_mathilda_shirt.png", img)

    # 13. tex_mathilda_pants.png (512x512) - smooth denim-blue (low-contrast twill, zero diagonal moire!)
    yy, xx = np.mgrid[0:H, 0:H]
    twill = (np.sin((xx + yy) / H * math.pi * 16.0) * 0.5 + 0.5) * 0.04
    warp = (np.sin(xx / H * math.pi * 24.0) * 0.5 + 0.5) * 0.03
    denim_a = hex_rgb_u8("#4B76B8")[None, None, :]
    denim_b = hex_rgb_u8("#3B619E")[None, None, :]
    d_mix = np.clip((twill + warp) * 1.8, 0.0, 1.0)[:, :, None]
    denim = np.ones((H, H, 4), dtype=np.float32)
    denim[:, :, :3] = denim_b * (1.0 - d_mix) + denim_a * d_mix
    _save_rgba_png("tex_mathilda_pants.png", denim)

    # 14. tex_owley_leopard.png (1024x1024) - strictly 2-color yellow + red real leopard spots!
    build_recolored_owley_leopard_texture(RAW_LEOPARD_PATH, out_size=1024)


# --- Material Helper (Blender 5.3 Safe!) ---

def make_mat(name, rgba=(1, 1, 1, 1), roughness=0.62, metallic=0.0, emission_rgba=None, emission_strength=0.0, tex_name=None):
    full_name = f"MatTex_{os.path.splitext(tex_name)[0]}" if tex_name else name
    if full_name in bpy.data.materials:
        return bpy.data.materials[full_name]

    mat = bpy.data.materials.new(name=full_name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic

    if emission_rgba is not None and emission_strength > 0.0:
        bsdf.inputs["Emission Color"].default_value = emission_rgba
        bsdf.inputs["Emission Strength"].default_value = emission_strength

    if tex_name:
        tex_path = os.path.join(TEX_DIR, tex_name)
        if os.path.exists(tex_path):
            tex_node = nt.nodes.new("ShaderNodeTexImage")
            tex_node.image = bpy.data.images.load(tex_path, check_existing=True)
            nt.links.new(tex_node.outputs["Color"], bsdf.inputs["Base Color"])

    return mat


# --- Hierarchy & Smooth Primitive Builders ---

def make_empty(name, location=(0, 0, 0), parent=None):
    empty = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(empty)
    empty.location = Vector(location)
    if parent is not None:
        empty.parent = parent
    return empty


def _finish_mesh(obj, name, mat, parent=None, smooth=True, subdiv=0):
    obj.name = name
    if smooth:
        for poly in obj.data.polygons:
            poly.use_smooth = True
    if subdiv > 0:
        mod = obj.modifiers.new("Subdiv", "SUBSURF")
        mod.levels = subdiv
        mod.render_levels = subdiv
    if mat is not None:
        obj.data.materials.clear()
        obj.data.materials.append(mat)
    if parent is not None:
        obj.parent = parent
    return obj


def make_sphere(name, radius, loc, mat, parent=None, segments=22, rings=16, scale=(1, 1, 1), rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=radius, location=(0, 0, 0))
    obj = bpy.context.active_object
    obj.location = Vector(loc)
    obj.rotation_euler = Euler(rot)
    obj.scale = Vector(scale)
    return _finish_mesh(obj, name, mat, parent)


def make_cylinder(name, radius, depth, loc, mat, parent=None, verts=20, rot=(0, 0, 0), scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=(0, 0, 0))
    obj = bpy.context.active_object
    obj.location = Vector(loc)
    obj.rotation_euler = Euler(rot)
    obj.scale = Vector(scale)
    return _finish_mesh(obj, name, mat, parent)


def make_cone(name, r1, r2, depth, loc, mat, parent=None, verts=20, rot=(0, 0, 0), scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=depth, location=(0, 0, 0))
    obj = bpy.context.active_object
    obj.location = Vector(loc)
    obj.rotation_euler = Euler(rot)
    obj.scale = Vector(scale)
    return _finish_mesh(obj, name, mat, parent)


def make_torus(name, major_r, minor_r, loc, mat, parent=None, rot=(0, 0, 0), scale=(1, 1, 1), maj_seg=28, min_seg=14):
    bpy.ops.mesh.primitive_torus_add(major_radius=major_r, minor_radius=minor_r, major_segments=maj_seg, minor_segments=min_seg, location=(0, 0, 0))
    obj = bpy.context.active_object
    obj.location = Vector(loc)
    obj.rotation_euler = Euler(rot)
    obj.scale = Vector(scale)
    return _finish_mesh(obj, name, mat, parent)


def make_rounded_box(name, size, loc, mat, parent=None, rot=(0, 0, 0), bevel=0.04, segs=3):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0))
    obj = bpy.context.active_object
    obj.scale = Vector(size)
    bpy.ops.object.transform_apply(scale=True)
    if bevel > 0:
        mod = obj.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel
        mod.segments = segs
        mod.limit_method = "NONE"
    obj.location = Vector(loc)
    obj.rotation_euler = Euler(rot)
    return _finish_mesh(obj, name, mat, parent)


def make_lathe(name, profile_rz, segments, loc, mat, parent=None, rot=(0, 0, 0), cap_ends=True):
    """Builds a smooth revolved mesh from a list of (radius, z) points with cylindrical UVs."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    rings = []
    n_p = len(profile_rz)
    for pi, (r, z) in enumerate(profile_rz):
        ring = []
        for si in range(segments):
            ang = (si / segments) * math.pi * 2.0 - math.pi * 0.5
            v = bm.verts.new((math.cos(ang) * r, math.sin(ang) * r, z))
            ring.append(v)
        rings.append(ring)

    for pi in range(n_p - 1):
        v0 = pi / max(1, n_p - 1)
        v1 = (pi + 1) / max(1, n_p - 1)
        for si in range(segments):
            sn = (si + 1) % segments
            u0 = si / segments
            u1 = (si + 1) / segments
            f = bm.faces.new((rings[pi][si], rings[pi][sn], rings[pi + 1][sn], rings[pi + 1][si]))
            f.smooth = True
            f.loops[0][uv_layer].uv = (u0, v0)
            f.loops[1][uv_layer].uv = (u1, v0)
            f.loops[2][uv_layer].uv = (u1, v1)
            f.loops[3][uv_layer].uv = (u0, v1)

    if cap_ends:
        if profile_rz[0][0] > 0.002:
            f = bm.faces.new(list(reversed(rings[0])))
            f.smooth = True
        if profile_rz[-1][0] > 0.002:
            f = bm.faces.new(rings[-1])
            f.smooth = True

    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = Vector(loc)
    obj.rotation_euler = Euler(rot)
    return _finish_mesh(obj, name, mat, parent, smooth=True)


def make_pleated_skirt(name, profile_rz, segments, pleat_count, pleat_amp, loc, mat, parent=None, scallop_amp=0.0):
    """Builds a sculpted skirt/tutu/ballgown with soft radial fabric pleats & optional scalloped hem."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    rings = []
    n_p = len(profile_rz)
    for pi, (r, z) in enumerate(profile_rz):
        t_hem = 1.0 - (pi / max(1, n_p - 1))  # 1 at bottom hem, 0 at waist/top
        ring = []
        for si in range(segments):
            ang = (si / segments) * math.pi * 2.0 - math.pi * 0.5
            wave = math.sin(ang * pleat_count)
            rr = r + wave * pleat_amp * (t_hem ** 1.25)
            zz = z + abs(wave) * scallop_amp * (t_hem ** 2.0)
            ring.append(bm.verts.new((math.cos(ang) * rr, math.sin(ang) * rr, zz)))
        rings.append(ring)

    for pi in range(n_p - 1):
        v0 = pi / max(1, n_p - 1)
        v1 = (pi + 1) / max(1, n_p - 1)
        for si in range(segments):
            sn = (si + 1) % segments
            u0 = si / segments
            u1 = (si + 1) / segments
            f = bm.faces.new((rings[pi][si], rings[pi][sn], rings[pi + 1][sn], rings[pi + 1][si]))
            f.smooth = True
            f.loops[0][uv_layer].uv = (u0, v0)
            f.loops[1][uv_layer].uv = (u1, v0)
            f.loops[2][uv_layer].uv = (u1, v1)
            f.loops[3][uv_layer].uv = (u0, v1)

    if profile_rz[0][0] > 0.002:
        f = bm.faces.new(list(reversed(rings[0])))
        f.smooth = True
    if profile_rz[-1][0] > 0.002:
        f = bm.faces.new(rings[-1])
        f.smooth = True

    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = Vector(loc)
    return _finish_mesh(obj, name, mat, parent, smooth=True)


def make_tube(name, points, radii, mat, parent=None, segs=12):
    """Builds a smooth tube along 3D polyline points with parallel-transport frames (zero twist flip!)."""
    bm = bmesh.new()
    rings = []
    n = len(points)
    prev_bx = None
    for i in range(n):
        p = Vector(points[i])
        if i == 0:
            t = (Vector(points[1]) - p).normalized()
        elif i == n - 1:
            t = (p - Vector(points[i - 1])).normalized()
        else:
            t = (Vector(points[i + 1]) - Vector(points[i - 1])).normalized()
        if prev_bx is None:
            ref = Vector((0, 1, 0)) if abs(t.y) < 0.9 else Vector((1, 0, 0))
            bx = t.cross(ref).normalized()
        else:
            # Parallel-transport: project prior bx onto plane orthogonal to current tangent
            proj = prev_bx - t * prev_bx.dot(t)
            if proj.length < 1e-5:
                ref = Vector((0, 1, 0)) if abs(t.y) < 0.9 else Vector((1, 0, 0))
                bx = t.cross(ref).normalized()
            else:
                bx = proj.normalized()
        prev_bx = bx
        by = t.cross(bx).normalized()
        r = radii[i] if isinstance(radii, (list, tuple)) else radii
        ring = [bm.verts.new(p + (bx * math.cos(a) + by * math.sin(a)) * r) for a in [j / segs * math.pi * 2.0 for j in range(segs)]]
        rings.append(ring)

    for i in range(n - 1):
        for j in range(segs):
            jn = (j + 1) % segs
            f = bm.faces.new((rings[i][j], rings[i][jn], rings[i + 1][jn], rings[i + 1][j]))
            f.smooth = True
    f0 = bm.faces.new(list(reversed(rings[0])))
    f0.smooth = True
    f1 = bm.faces.new(rings[-1])
    f1.smooth = True

    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return _finish_mesh(obj, name, mat, parent, smooth=True)


def project_side_uv(obj, y_range, z_range):
    """Projects clean outer +X side-facing planar UVs (for Ansunet's Simscape sleeve patch)."""
    mesh = obj.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    uv_layer = mesh.uv_layers.active.data
    y0, y1 = y_range
    z0, z1 = z_range
    dy = max(1e-5, y1 - y0)
    dz = max(1e-5, z1 - z0)
    for poly in mesh.polygons:
        is_inner = poly.normal.x < 0.25
        for li in poly.loop_indices:
            v = mesh.vertices[mesh.loops[li].vertex_index].co
            if is_inner:
                uv_layer[li].uv = (0.04, 0.5)
            else:
                u = min(0.98, max(0.02, (v.y - y0) / dy))
                w = min(0.98, max(0.02, (v.z - z0) / dz))
                uv_layer[li].uv = (u, w)


def project_front_uv(obj, x_range, z_range):
    """Projects clean front-facing planar UVs (facing -Y). Back vertices clamp to border color."""
    mesh = obj.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    uv_layer = mesh.uv_layers.active.data
    x0, x1 = x_range
    z0, z1 = z_range
    dx = max(1e-5, x1 - x0)
    dz = max(1e-5, z1 - z0)
    for poly in mesh.polygons:
        is_back = poly.normal.y > 0.15
        for li in poly.loop_indices:
            v = mesh.vertices[mesh.loops[li].vertex_index].co
            if is_back:
                uv_layer[li].uv = (0.04, 0.5)
            else:
                u = min(0.98, max(0.02, (v.x - x0) / dx))
                w = min(0.98, max(0.02, (v.z - z0) / dz))
                uv_layer[li].uv = (u, w)


def project_spherical_uv(obj, repeat_u=1.0, repeat_v=1.0, tilt_x_deg=0.0):
    """Seamless spherical UV unwrap so photographic animal fur wraps organically with no box seams."""
    mesh = obj.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    uv_layer = mesh.uv_layers.active.data
    rad = math.radians(tilt_x_deg)
    ct, st = math.cos(rad), math.sin(rad)
    for poly in mesh.polygons:
        us = []
        vs = []
        for li in poly.loop_indices:
            v = mesh.vertices[mesh.loops[li].vertex_index].co.normalized()
            vy = v.y * ct - v.z * st
            vz = v.y * st + v.z * ct
            u = (math.atan2(v.x, -vy) / (2.0 * math.pi) + 0.5) * repeat_u
            w = (math.asin(max(-1.0, min(1.0, vz))) / math.pi + 0.5) * repeat_v
            us.append(u)
            vs.append(w)
        # Prevent UV wrap-around stretching across the back seam
        if max(us) - min(us) > repeat_u * 0.5:
            us = [u + repeat_u if u < repeat_u * 0.5 else u for u in us]
        for k, li in enumerate(poly.loop_indices):
            uv_layer[li].uv = (us[k], vs[k])


def project_box_uv(obj, scale=1.0):
    """Simple box UV mapping for regular patterned fabrics like stripes/spots/gingham."""
    mesh = obj.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    uv_layer = mesh.uv_layers.active.data
    for poly in mesh.polygons:
        n = poly.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for li in poly.loop_indices:
            v = mesh.vertices[mesh.loops[li].vertex_index].co
            if az >= ax and az >= ay:
                uv_layer[li].uv = (v.x * scale + 0.5, v.y * scale + 0.5)
            elif ay >= ax:
                uv_layer[li].uv = (v.x * scale + 0.5, v.z * scale + 0.5)
            else:
                uv_layer[li].uv = (v.y * scale + 0.5, v.z * scale + 0.5)


def export_unity_fbx(filename):
    ensure_dirs()
    out_path = os.path.join(MODELS_DIR, filename)
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=False,
        axis_forward="-Z",
        axis_up="Y",
        apply_scale_options="FBX_SCALE_ALL",
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        path_mode="COPY",
        embed_textures=True,
        add_leaf_bones=False,
        bake_anim=False,
    )
    print(f"[BlenderGen] Exported {out_path} ({os.path.getsize(out_path)} bytes)")
