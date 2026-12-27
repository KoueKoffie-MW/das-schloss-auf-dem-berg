"""
Generates the custom stylized fairytale 3D Pink Castle ('Das Schloss auf dem Berg')
plus seamless procedural textures & tangent-space normal maps in Blender 5.3 (Round 10 polish):
  - Assets/Resources/Models/Textures/castle_stone_tex.png  (warm blush-rose ashlar stonework, isotropic grain)
  - Assets/Resources/Models/Textures/castle_stone_nrm.png  (tangent-space normal map)
  - Assets/Resources/Models/Textures/castle_roof_tex.png   (clean scalloped berry-magenta shingles)
  - Assets/Resources/Models/Textures/castle_roof_nrm.png   (tangent-space normal map)
  - Assets/Resources/Models/Textures/castle_trim_tex.png   (limestone plaster trim texture)
  - Assets/Resources/Models/Textures/castle_trim_nrm.png   (limestone plaster normal map)
  - Assets/Resources/Models/Textures/castle_flag_tex.png   (woven berry silk pennant with gold border)
  - Assets/Resources/Models/Textures/castle_door_tex.png   (royal rosewood carved double doors)
  - Assets/Resources/Models/Textures/castle_glass_tex.png  (daytime leaded cobalt glass)
  - Assets/Resources/Models/Textures/castle_glass_night_tex.png (warm amber leaded glass)
  - Assets/Resources/Models/Textures/castle_clock_tex.png  (ivory royal clock dial)
  - Assets/Resources/Models/castle_3d.fbx

Coordinate convention (matching common_3d.py / Unity exporter):
  - Ground base sits at Z = 0 in Blender (Y = 0 in Unity).
  - Front facade faces -Y in Blender (+Z forward in Unity).
Run via:
  blender --background --python Tools/BlenderGen/gen_castle.py
"""
import math
import os
import sys
import numpy as np
import bpy
import bmesh
from mathutils import Vector, Euler

sys.path.insert(0, os.path.dirname(__file__))
import common_3d as c3d


# ---------------------------------------------------------------------------
# Procedural Seamless NumPy Texture Generators
# ---------------------------------------------------------------------------

def _height_to_normal_rgba(height, strength=3.2):
    """Converts a seamless periodic 2D height field in [0,1] into a tangent-space normal map RGBA array."""
    dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * strength
    dy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * strength
    nx = -dx
    ny = -dy
    nz = np.ones_like(height)
    inv_len = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz + 1e-8)
    rgba = np.ones((height.shape[0], height.shape[1], 4), dtype=np.float32)
    rgba[:, :, 0] = nx * inv_len * 0.5 + 0.5
    rgba[:, :, 1] = ny * inv_len * 0.5 + 0.5
    rgba[:, :, 2] = nz * inv_len * 0.5 + 0.5
    return rgba


def _smooth_periodic(a):
    """3x3 isotropic periodic Gaussian-like smoothing kernel (zero directional hatching)."""
    return (
        4.0 * a
        + 2.0 * (np.roll(a, 1, 0) + np.roll(a, -1, 0) + np.roll(a, 1, 1) + np.roll(a, -1, 1))
        + (
            np.roll(np.roll(a, 1, 0), 1, 1)
            + np.roll(np.roll(a, 1, 0), -1, 1)
            + np.roll(np.roll(a, -1, 0), 1, 1)
            + np.roll(np.roll(a, -1, 0), -1, 1)
        )
    ) / 16.0


def generate_stone_texture(size=512):
    """512x512 seamless running-bond blush-rose ashlar stonework + real tangent-space normal map."""
    rng = np.random.default_rng(42)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)

    rows = 8
    cols = 4
    row_h = size / rows
    col_w = size / cols

    row_idx = np.floor(yy / row_h).astype(np.int32)
    local_y = (yy % row_h) / row_h

    x_shifted = (xx + (row_idx % 2) * (col_w * 0.5)) % size
    col_idx = np.floor(x_shifted / col_w).astype(np.int32)
    local_x = (x_shifted % col_w) / col_w

    wob_y = 0.012 * np.sin(xx * 2.0 * math.pi / (size / 6.0) + row_idx * 1.7)
    wob_x = 0.008 * np.sin(yy * 2.0 * math.pi / (size / 5.0) + col_idx * 2.3)
    ly = np.clip(local_y + wob_y, 0.0, 1.0)
    lx = np.clip(local_x + wob_x, 0.0, 1.0)

    edge_y = np.minimum(ly, 1.0 - ly)
    edge_x = np.minimum(lx, 1.0 - lx) * (col_w / row_h)
    edge_d = np.minimum(edge_y, edge_x)

    mortar_mask = np.clip((0.068 - edge_d) / 0.020, 0.0, 1.0)
    bevel = np.clip((edge_d - 0.052) / 0.115, 0.0, 1.0)
    bevel = bevel * bevel * (3.0 - 2.0 * bevel)

    palette = np.array([
        [0.93, 0.72, 0.80],
        [0.86, 0.61, 0.72],
        [0.95, 0.78, 0.84],
        [0.83, 0.58, 0.70],
        [0.90, 0.67, 0.77],
        [0.88, 0.64, 0.75],
    ], dtype=np.float32)

    brick_pick = rng.integers(0, len(palette), size=(rows, cols))
    brick_tint = rng.uniform(-0.032, 0.032, size=(rows, cols, 1)).astype(np.float32)
    base = palette[brick_pick[row_idx % rows, col_idx % cols]] + brick_tint[row_idx % rows, col_idx % cols]

    # Ultra-soft low-frequency painterly stone variation (ZERO grainy stipple, smooth satin brick faces!)
    raw_n = rng.normal(0.0, 1.0, size=(size, size)).astype(np.float32)
    soft_n = raw_n
    for _ in range(12):
        soft_n = _smooth_periodic(soft_n)
    soft_n = soft_n / (np.std(soft_n) + 1e-6)
    grain = 0.0055 * soft_n

    # Pure bevel-driven normal map -> chunky smooth-faced bricks with crisp carved mortar edges!
    height = bevel * 0.92
    c3d._save_rgba_png("castle_stone_nrm.png", _height_to_normal_rgba(height, strength=3.2))

    # Soft dusty-rose bevel AO & mortar contrast without harsh black lines
    ao = 0.84 + 0.16 * bevel
    col_rgb = base * ao[:, :, None] + grain[:, :, None]
    mortar_col = np.array([0.74, 0.56, 0.65], dtype=np.float32)
    rgb = col_rgb * (1.0 - mortar_mask[:, :, None]) + mortar_col[None, None, :] * mortar_mask[:, :, None]

    rgba = np.ones((size, size, 4), dtype=np.float32)
    rgba[:, :, :3] = np.clip(rgb, 0.0, 1.0)
    return c3d._save_rgba_png("castle_stone_tex.png", rgba)


def generate_trim_texture(size=256):
    """256x256 seamless smooth satin cream-blush limestone trim texture + ultra-gentle normal map."""
    rng = np.random.default_rng(108)
    yy, _xx = np.mgrid[0:size, 0:size].astype(np.float32)
    raw_n = rng.normal(0.0, 1.0, size=(size, size)).astype(np.float32)
    soft_n = raw_n
    for _ in range(12):
        soft_n = _smooth_periodic(soft_n)
    soft_n = soft_n / (np.std(soft_n) + 1e-6)
    grain = 0.0035 * soft_n

    base = np.array([0.93, 0.86, 0.90], dtype=np.float32)
    v_shade = 0.97 + 0.04 * (yy / size)
    rgb = base[None, None, :] * v_shade[:, :, None] + grain[:, :, None]

    c3d._save_rgba_png("castle_trim_nrm.png", _height_to_normal_rgba(0.5 + grain * 0.8, strength=0.35))

    rgba = np.ones((size, size, 4), dtype=np.float32)
    rgba[:, :, :3] = np.clip(rgb, 0.0, 1.0)
    return c3d._save_rgba_png("castle_trim_tex.png", rgba)


def generate_flag_texture(size=256):
    """256x256 woven berry-pink silk royal pennant with crisp bright gold border & diamond emblem."""
    rng = np.random.default_rng(202)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    u = xx / size
    v = yy / size

    silk = np.array([0.95, 0.24, 0.56], dtype=np.float32)
    gold = np.array([0.98, 0.80, 0.28], dtype=np.float32)
    weave = 0.014 * _smooth_periodic(rng.normal(0.0, 1.0, size=(size, size)).astype(np.float32))
    rgb = silk[None, None, :] + weave[:, :, None]

    # Crisp gold border along top, bottom, and swallowtail fly edge
    border = (v < 0.11) | (v > 0.89) | (u > 0.88)
    inner_trim = ((v >= 0.11) & (v < 0.135)) | ((v <= 0.89) & (v > 0.865)) | ((u <= 0.88) & (u > 0.855))
    rgb[border] = gold + weave[border, None] * 0.4
    rgb[inner_trim] *= 0.78

    # Subtle royal golden diamond emblem near the hoist third
    d_dia = np.abs(u - 0.34) * 1.45 + np.abs(v - 0.50)
    emblem = d_dia < 0.12
    emblem_ring = (d_dia >= 0.12) & (d_dia < 0.145)
    rgb[emblem] = gold
    rgb[emblem_ring] *= 0.74

    rgba = np.ones((size, size, 4), dtype=np.float32)
    rgba[:, :, :3] = np.clip(rgb, 0.0, 1.0)
    return c3d._save_rgba_png("castle_flag_tex.png", rgba)


def generate_roof_texture(size=512):
    """512x512 seamless overlapping scalloped berry-magenta shingles + tangent-space normal map + vertical gradient."""
    rng = np.random.default_rng(77)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)

    rows = 10
    cols = 10
    row_h = size / rows
    col_w = size / cols

    rgb = np.zeros((size, size, 3), dtype=np.float32)
    rgb[:, :] = np.array([0.48, 0.09, 0.28], dtype=np.float32)
    height = np.zeros((size, size), dtype=np.float32)

    tile_palette = np.array([
        [0.88, 0.21, 0.53],
        [0.82, 0.17, 0.48],
        [0.92, 0.27, 0.59],
        [0.77, 0.15, 0.44],
        [0.85, 0.23, 0.55],
    ], dtype=np.float32)
    pick = rng.integers(0, len(tile_palette), size=(rows, cols))

    for r_vis in range(-1, rows):
        r_idx = r_vis % rows
        y_center = (r_vis + 0.5) * row_h
        offset = (r_idx % 2) * (col_w * 0.5)
        for c_vis in range(-1, cols + 1):
            c_idx = c_vis % cols
            cx = (c_vis + 0.5) * col_w + offset
            dx = (xx - cx) / (col_w * 0.53)
            tongue_y = yy - (y_center + row_h * 0.02)
            d_circle = np.sqrt(dx * dx + (np.minimum(tongue_y, 0.0) / (row_h * 0.52)) ** 2)
            in_tile = (np.abs(dx) <= 1.0) & (yy <= y_center + row_h * 0.92) & (
                (tongue_y >= 0.0) | (d_circle <= 1.0)
            )
            if not np.any(in_tile):
                continue

            shadow_band = (np.abs(dx) <= 1.06) & (tongue_y < 0.0) & (d_circle > 1.0) & (d_circle <= 1.28)
            rgb[shadow_band] *= 0.56

            col_t = tile_palette[pick[r_idx, c_idx]]
            t_v = np.clip((yy - (y_center - row_h * 0.5)) / (row_h * 1.4), 0.0, 1.0)
            shade = 1.08 - 0.26 * t_v - 0.11 * (dx * dx)
            lip = np.clip(1.0 - np.abs(d_circle - 0.89) / 0.11, 0.0, 1.0) * (tongue_y <= 0.08 * row_h)
            c_out = col_t[None, None, :] * shade[:, :, None] + lip[:, :, None] * np.array([0.13, 0.09, 0.11], dtype=np.float32)
            rgb[in_tile] = c_out[in_tile]

            # Shingle height: higher at overlapping lower lip, slopes down under next row above
            h_tile = (0.35 + 0.55 * (1.0 - t_v)) * (1.0 - 0.22 * (dx * dx))
            height[in_tile] = h_tile[in_tile]

    # Gentle vertical spire gradient: richer deep berry near eaves -> brighter warm rose toward apex
    v_grad = 0.90 + 0.18 * (yy / size)
    rgb *= v_grad[:, :, None]

    c3d._save_rgba_png("castle_roof_nrm.png", _height_to_normal_rgba(height, strength=4.8))

    rgba = np.ones((size, size, 4), dtype=np.float32)
    rgba[:, :, :3] = np.clip(rgb, 0.0, 1.0)
    return c3d._save_rgba_png("castle_roof_tex.png", rgba)


def generate_door_texture(size=512):
    """512x512 royal plum-rosewood arched double doors with carved planks, antique gold straps, heart crests & ring knockers."""
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    u = xx / size
    v = yy / size

    # Rich royal berry-rosewood gradient (high contrast against cream & blush stone!)
    dist_c = np.sqrt((u - 0.5) ** 2 * 1.4 + (v - 0.45) ** 2)
    wood_hi = np.array([0.58, 0.22, 0.41], dtype=np.float32)
    wood_mid = np.array([0.44, 0.15, 0.31], dtype=np.float32)
    wood_dark = np.array([0.26, 0.08, 0.19], dtype=np.float32)
    t = np.clip(dist_c * 1.35, 0.0, 1.0)
    rgb = wood_hi * (1.0 - t[:, :, None]) + wood_mid * t[:, :, None]

    # Fine vertical wood grain
    wood_grain = 0.025 * np.sin(u * 95.0 + np.sin(v * 14.0) * 1.5)
    rgb += wood_grain[:, :, None]

    # Plank groove lines
    for px in [0.16, 0.33, 0.67, 0.84]:
        g = np.exp(-((u - px) / 0.011) ** 2)
        rgb = rgb * (1.0 - 0.72 * g[:, :, None]) + wood_dark[None, None, :] * (0.72 * g[:, :, None])

    # Crisp dark center seam between double doors
    seam = np.exp(-((u - 0.5) / 0.016) ** 2)
    rgb = rgb * (1.0 - 0.92 * seam[:, :, None]) + np.array([0.14, 0.04, 0.10])[None, None, :] * (0.92 * seam[:, :, None])

    # Clean carved double-door background ONLY — crisp beveled 3D metallic gold hardware sits proud on top!
    c3d._draw_arc(rgb, size * 0.5, size * 0.50, size * 0.445, size * 0.445, 9.0, (0.22, 0.06, 0.14), 0.0, math.pi)

    bot_sh = np.clip((0.09 - v) / 0.09, 0.0, 1.0) * 0.38
    rgb *= (1.0 - bot_sh[:, :, None])

    rgba = np.ones((size, size, 4), dtype=np.float32)
    rgba[:, :, :3] = np.clip(rgb, 0.0, 1.0)
    return c3d._save_rgba_png("castle_door_tex.png", rgba)


def generate_glass_texture(size=256):
    """256x256 leaded fairytale blue enamel window glass with soft sky sheen (zero metallic chrome look)."""
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    u = xx / size
    v = yy / size

    top_col = np.array([0.48, 0.77, 0.94], dtype=np.float32)
    mid_col = np.array([0.27, 0.56, 0.78], dtype=np.float32)
    bot_col = np.array([0.19, 0.39, 0.62], dtype=np.float32)
    rgb = np.where(
        v[:, :, None] > 0.5,
        mid_col + (top_col - mid_col) * ((v[:, :, None] - 0.5) * 2.0),
        bot_col + (mid_col - bot_col) * (v[:, :, None] * 2.0),
    )
    # Subtle fairytale diamond leaded lattice lines
    d1 = np.abs(((u + v) * 3.0) % 1.0 - 0.5)
    d2 = np.abs(((u - v + 1.0) * 3.0) % 1.0 - 0.5)
    lead = np.clip((0.032 - np.minimum(d1, d2)) / 0.015, 0.0, 1.0) * 0.24
    rgb = rgb * (1.0 - lead[:, :, None]) + np.array([0.12, 0.20, 0.34])[None, None, :] * lead[:, :, None]

    # Gentle soft curved sky gloss
    gloss = np.exp(-(((u + v) - 1.28) / 0.22) ** 2) * 0.16
    rgb += gloss[:, :, None] * np.array([0.90, 0.96, 1.0], dtype=np.float32)
    edge = np.minimum(np.minimum(u, 1.0 - u), np.minimum(v, 1.0 - v))
    ao = 0.78 + 0.22 * np.clip(edge / 0.16, 0.0, 1.0)
    rgb *= ao[:, :, None]

    rgba = np.ones((size, size, 4), dtype=np.float32)
    rgba[:, :, :3] = np.clip(rgb, 0.0, 1.0)
    return c3d._save_rgba_png("castle_glass_tex.png", rgba)


def generate_glass_night_texture(size=256):
    """256x256 warm honey-amber leaded fairytale glass for Sunset/Starlight (keeps diamond lattice crisp!)."""
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    u = xx / size
    v = yy / size

    # Rich radial center-to-edge hearth glow (bright cream-gold center -> burnt-amber outer frame!)
    d_c = np.sqrt((u - 0.5) ** 2 * 1.6 + (v - 0.40) ** 2 * 1.4)
    core = np.clip(1.0 - d_c * 1.35, 0.0, 1.0)
    core = core * core * (3.0 - 2.0 * core)
    edge_col = np.array([0.78, 0.34, 0.10], dtype=np.float32)
    mid_col = np.array([1.00, 0.68, 0.22], dtype=np.float32)
    center_col = np.array([1.00, 0.94, 0.66], dtype=np.float32)
    t_mid = np.clip(d_c * 1.5, 0.0, 1.0)
    rgb = mid_col * (1.0 - t_mid[:, :, None]) + edge_col * t_mid[:, :, None]
    rgb = rgb * (1.0 - core[:, :, None]) + center_col * core[:, :, None]
    # Crisp dark-bronze diamond leaded lattice silhouette preserved over glowing interior!
    d1 = np.abs(((u + v) * 3.0) % 1.0 - 0.5)
    d2 = np.abs(((u - v + 1.0) * 3.0) % 1.0 - 0.5)
    lead = np.clip((0.044 - np.minimum(d1, d2)) / 0.014, 0.0, 1.0) * 0.80
    rgb = rgb * (1.0 - lead[:, :, None]) + np.array([0.20, 0.10, 0.06])[None, None, :] * lead[:, :, None]
    # Soft dark inner arch frame vignette
    edge = np.minimum(np.minimum(u, 1.0 - u), np.minimum(v, 1.0 - v))
    ao = 0.58 + 0.42 * np.clip(edge / 0.14, 0.0, 1.0)
    rgb *= ao[:, :, None]

    rgba = np.ones((size, size, 4), dtype=np.float32)
    rgba[:, :, :3] = np.clip(rgb, 0.0, 1.0)
    return c3d._save_rgba_png("castle_glass_night_tex.png", rgba)


def generate_clock_texture(size=256):
    """256x256 ivory royal clock dial with 12 crisp plum-gold hour indices and antique border ring."""
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    u = (xx - size * 0.5) / (size * 0.5)
    v = (yy - size * 0.5) / (size * 0.5)
    r = np.sqrt(u * u + v * v)

    rgb = np.ones((size, size, 3), dtype=np.float32) * np.array([0.99, 0.95, 0.90], dtype=np.float32)
    # Soft warm radial vignette toward dial rim
    rgb *= (1.03 - 0.14 * np.clip(r, 0.0, 1.0))[:, :, None]
    # Bold antique gold outer tick ring + crisp plum inner bezel ring
    c3d._draw_arc(rgb, size * 0.5, size * 0.5, size * 0.445, size * 0.445, 7.0, (0.76, 0.54, 0.16), 0.0, 2.0 * math.pi)
    c3d._draw_arc(rgb, size * 0.5, size * 0.5, size * 0.410, size * 0.410, 2.5, (0.34, 0.10, 0.22), 0.0, 2.0 * math.pi, opacity=0.75)
    c3d._draw_arc(rgb, size * 0.5, size * 0.5, size * 0.235, size * 0.235, 2.2, (0.84, 0.64, 0.28), 0.0, 2.0 * math.pi, opacity=0.55)

    # 12 unmistakable plum hour bars + bold gold jewel dot markers (legible at hero distance!)
    plum = (0.28, 0.08, 0.19)
    gold = (0.86, 0.62, 0.16)
    for h in range(12):
        ang = (h / 12.0) * 2.0 * math.pi
        is_card = (h % 3 == 0)
        r0 = size * (0.295 if is_card else 0.335)
        r1 = size * 0.415
        x0 = size * 0.5 + math.sin(ang) * r0
        y0 = size * 0.5 + math.cos(ang) * r0
        x1 = size * 0.5 + math.sin(ang) * r1
        y1 = size * 0.5 + math.cos(ang) * r1
        c3d._draw_polyline(rgb, [(x0, y0), (x1, y1)], 7.5 if is_card else 4.8, plum)
        dot_r = 9.0 if is_card else 5.5
        c3d._draw_circle(rgb, x0, y0, dot_r, dot_r, gold)

    rgba = np.ones((size, size, 4), dtype=np.float32)
    rgba[:, :, :3] = np.clip(rgb, 0.0, 1.0)
    return c3d._save_rgba_png("castle_clock_tex.png", rgba)


# ---------------------------------------------------------------------------
# UV & Geometry Helpers
# ---------------------------------------------------------------------------

def apply_cylindrical_world_uv(obj, radius_hint, brick_repeat_u=None, height_per_tile=1.22):
    """Assigns distortion-free uniform cylindrical UVs based on REAL vertex height (Z) and angle."""
    mesh = obj.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    uv_layer = mesh.uv_layers.active.data

    if brick_repeat_u is None:
        circum = 2.0 * math.pi * max(0.2, radius_hint)
        brick_repeat_u = max(1, round(circum / 1.45))

    for poly in mesh.polygons:
        us = []
        vs = []
        for li in poly.loop_indices:
            v = mesh.vertices[mesh.loops[li].vertex_index].co
            ang = math.atan2(v.y, v.x) + math.pi  # 0..2pi
            u = (ang / (2.0 * math.pi)) * brick_repeat_u
            w = v.z / height_per_tile
            us.append(u)
            vs.append(w)
        # Prevent wrap-around seam smear when a polygon straddles angle 0 / 2pi
        if max(us) - min(us) > brick_repeat_u * 0.5:
            us = [u + brick_repeat_u if u < brick_repeat_u * 0.5 else u for u in us]
        for k, li in enumerate(poly.loop_indices):
            uv_layer[li].uv = (us[k], vs[k])


def make_arched_panel(name, width, height, depth, loc, mat, parent=None, rot=(0, 0, 0), arch_segs=20):
    """Flat-bottomed semicircular-arch-topped extruded panel centered in X/Y, base at Z=0."""
    hw = width * 0.5
    hd = depth * 0.5
    r = hw
    spring_z = max(0.04, height - r)

    outline = [(-hw, 0.0), (hw, 0.0)]
    for i in range(arch_segs + 1):
        ang = (i / arch_segs) * math.pi
        outline.append((math.cos(ang) * r, spring_z + math.sin(ang) * r))

    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    front_verts = [bm.verts.new((x, -hd, z)) for (x, z) in outline]
    back_verts = [bm.verts.new((x, hd, z)) for (x, z) in outline]

    ff = bm.faces.new(front_verts)
    ff.smooth = False
    for lp in ff.loops:
        co = lp.vert.co
        lp[uv_layer].uv = (co.x / width + 0.5, co.z / height)

    fb = bm.faces.new(list(reversed(back_verts)))
    fb.smooth = False
    for lp in fb.loops:
        co = lp.vert.co
        lp[uv_layer].uv = (0.5 - co.x / width, co.z / height)

    n = len(outline)
    for i in range(n):
        ni = (i + 1) % n
        fs = bm.faces.new((front_verts[ni], front_verts[i], back_verts[i], back_verts[ni]))
        fs.smooth = (1 <= i < n - 1)
        for lp in fs.loops:
            co = lp.vert.co
            lp[uv_layer].uv = (co.x / width + 0.5, co.z / height)

    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = Vector(loc)
    obj.rotation_euler = Euler(rot)
    return c3d._finish_mesh(obj, name, mat, parent, smooth=False)


def _make_tapered_voussoir_wedge(name, inner_r, outer_r, spring_z, ang0, ang1, depth, mat, parent, arc_segs=2):
    """Creates a true tapered trapezoidal beveled arch wedge with clean convex quads and crisp EdgeSplit normals."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    hd = depth * 0.5

    in_f = []
    out_f = []
    in_b = []
    out_b = []
    for k in range(arc_segs + 1):
        a = ang0 + (ang1 - ang0) * (k / arc_segs)
        ca, sa = math.cos(a), math.sin(a)
        in_f.append(bm.verts.new((ca * inner_r, -hd, spring_z + sa * inner_r)))
        out_f.append(bm.verts.new((ca * outer_r, -hd, spring_z + sa * outer_r)))
        in_b.append(bm.verts.new((ca * inner_r, hd, spring_z + sa * inner_r)))
        out_b.append(bm.verts.new((ca * outer_r, hd, spring_z + sa * outer_r)))

    def _set_quad_uv(face):
        for lp in face.loops:
            co = lp.vert.co
            lp[uv_layer].uv = (co.x * 2.0 + 0.5, co.z * 2.0)

    # Clean convex quads on front, back, inner arc, outer arc, and radial sides (zero n-gon shading streaks!)
    for k in range(arc_segs):
        ff = bm.faces.new((in_f[k], in_f[k + 1], out_f[k + 1], out_f[k]))
        ff.smooth = False
        _set_quad_uv(ff)

        fb = bm.faces.new((out_b[k], out_b[k + 1], in_b[k + 1], in_b[k]))
        fb.smooth = False
        _set_quad_uv(fb)

        fi = bm.faces.new((in_b[k], in_b[k + 1], in_f[k + 1], in_f[k]))
        fi.smooth = True
        _set_quad_uv(fi)

        fo = bm.faces.new((out_f[k], out_f[k + 1], out_b[k + 1], out_b[k]))
        fo.smooth = True
        _set_quad_uv(fo)

    fs0 = bm.faces.new((in_b[0], in_f[0], out_f[0], out_b[0]))
    fs0.smooth = False
    _set_quad_uv(fs0)

    fs1 = bm.faces.new((out_b[-1], out_f[-1], in_f[-1], in_b[-1]))
    fs1.smooth = False
    _set_quad_uv(fs1)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = 0.008
    mod.segments = 2
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(32.0)
    es = obj.modifiers.new("EdgeSplit", "EDGE_SPLIT")
    es.split_angle = math.radians(34.0)
    return c3d._finish_mesh(obj, name, mat, parent, smooth=False)


def add_voussoir_arch_ring(name, inner_r, spring_z, block_thick, block_depth, loc, rot_z, trim_m, rose_m, gold_m, parent, blocks=9, key_mat=None):
    """Builds a real hollow sculpted stone voussoir arch surround with tight tapered wedges (zero overhang)."""
    grp = c3d.make_empty(name, loc, parent=parent)
    grp.rotation_euler = Euler((0.0, 0.0, rot_z))

    # Vertical molded side jamb piers
    for side in (-1, 1):
        px = side * (inner_r + block_thick * 0.48)
        c3d.make_rounded_box(f"{name}_Jamb_{side}", (block_thick, block_depth, spring_z), (px, 0, spring_z * 0.5), trim_m, parent=grp, bevel=0.016, segs=2)
        c3d.make_rounded_box(f"{name}_JambBase_{side}", (block_thick + 0.04, block_depth + 0.04, 0.08), (px, 0, 0.04), rose_m, parent=grp, bevel=0.014, segs=2)

    # Tight tapered semicircular voussoir wedges — flush inner_r so keystone NEVER overhangs dark arch lip!
    d_ang = math.pi / blocks
    gap = 0.0055
    for i in range(blocks):
        is_key = (i == blocks // 2)
        ang0 = i * d_ang + (gap * 0.7 if is_key else gap)
        ang1 = (i + 1) * d_ang - (gap * 0.7 if is_key else gap)
        r_in = inner_r
        r_out = inner_r + block_thick * (1.16 if is_key else 1.00)
        bd = block_depth * (1.10 if is_key else 1.00)
        mat = (key_mat if key_mat is not None else gold_m) if is_key else (rose_m if i % 2 == 1 else trim_m)
        _make_tapered_voussoir_wedge(
            f"{name}_V_{i}",
            r_in,
            r_out,
            spring_z,
            ang0,
            ang1,
            bd,
            mat,
            grp,
            arc_segs=3 if is_key else 2,
        )
    return grp


def make_scalloped_skirt(name, radius, drop, scallops, loc, mat, parent=None, thickness=0.045):
    bm = bmesh.new()
    segs = scallops * 6
    rings_z = [0.0, -drop]
    ring_out = []
    ring_in = []
    for rz_i, z0 in enumerate(rings_z):
        ro = []
        ri = []
        for s in range(segs):
            ang = (s / segs) * math.pi * 2.0
            wave = abs(math.sin(ang * scallops * 0.5))
            zz = z0 if rz_i == 0 else -(0.02 + drop * wave)
            rr = radius + (0.015 * wave if rz_i == 1 else 0.0)
            ro.append(bm.verts.new((math.cos(ang) * rr, math.sin(ang) * rr, zz)))
            ri.append(bm.verts.new((math.cos(ang) * (rr - thickness), math.sin(ang) * (rr - thickness), zz)))
        ring_out.append(ro)
        ring_in.append(ri)

    for s in range(segs):
        sn = (s + 1) % segs
        bm.faces.new((ring_out[0][s], ring_out[1][s], ring_out[1][sn], ring_out[0][sn])).smooth = True
        bm.faces.new((ring_in[0][sn], ring_in[1][sn], ring_in[1][s], ring_in[0][s])).smooth = True
        bm.faces.new((ring_out[0][sn], ring_in[0][sn], ring_in[0][s], ring_out[0][s])).smooth = True
        bm.faces.new((ring_in[1][sn], ring_out[1][sn], ring_out[1][s], ring_in[1][s])).smooth = True

    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = Vector(loc)
    return c3d._finish_mesh(obj, name, mat, parent, smooth=True)


def make_wavy_pennant(name, length, height, loc, mat, parent=None, rot_z=0.0, wave_amp=0.072, phase=0.0, freq=2.3):
    """Sculpted wavy fairytale swallowtail banner with notched tip, UVs for gold border & unique per-flag billow."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    cols = 12
    top_v = []
    mid_v = []
    bot_v = []
    ts = []
    for i in range(cols + 1):
        t = i / cols
        ts.append(t)
        x = t * length
        wave_y = math.sin(t * math.pi * freq + phase) * wave_amp * (t ** 0.85)
        half_h = height * 0.5 * (1.0 - 0.42 * t)
        droop = -0.055 * (t ** 1.45) + math.sin(t * math.pi * 1.4 + phase) * 0.022 * t
        # Swallowtail V-notch pulled inward at the final column
        x_mid = x - (length * 0.22 if i == cols else 0.0)
        top_v.append(bm.verts.new((x, wave_y, droop + half_h)))
        mid_v.append(bm.verts.new((x_mid, wave_y, droop)))
        bot_v.append(bm.verts.new((x, wave_y, droop - half_h)))

    for i in range(cols):
        f1 = bm.faces.new((top_v[i], mid_v[i], mid_v[i + 1], top_v[i + 1]))
        f1.smooth = True
        for lp, uv in zip(f1.loops, [(ts[i], 0.0), (ts[i], 0.5), (ts[i + 1], 0.5), (ts[i + 1], 0.0)]):
            lp[uv_layer].uv = uv
        f2 = bm.faces.new((mid_v[i], bot_v[i], bot_v[i + 1], mid_v[i + 1]))
        f2.smooth = True
        for lp, uv in zip(f2.loops, [(ts[i], 0.5), (ts[i], 1.0), (ts[i + 1], 1.0), (ts[i + 1], 0.5)]):
            lp[uv_layer].uv = uv

    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.032)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = Vector(loc)
    obj.rotation_euler = Euler((0.0, 0.0, rot_z))
    return c3d._finish_mesh(obj, name, mat, parent, smooth=True)


def add_flower_rosette(name, loc, leaf_m, petal_m, center_m, parent, scale=1.0):
    """Layered miniature leaf tuft + multi-petal blossom rosette (replaces plain primitive balls)."""
    grp = c3d.make_empty(name, loc, parent=parent)
    for la in (0.0, 2.1, 4.2):
        c3d.make_sphere(f"{name}_L_{la:.1f}", 0.032 * scale, (math.cos(la) * 0.025 * scale, math.sin(la) * 0.018 * scale, -0.01 * scale), leaf_m, parent=grp, segments=8, rings=6, scale=(1.35, 0.85, 0.55))
    for pa in range(5):
        ang = (pa / 5.0) * math.pi * 2.0
        c3d.make_sphere(f"{name}_P_{pa}", 0.021 * scale, (math.cos(ang) * 0.022 * scale, -0.012 * scale, (0.018 + math.sin(ang) * 0.018) * scale), petal_m, parent=grp, segments=8, rings=6, scale=(1.0, 0.65, 1.0))
    c3d.make_sphere(f"{name}_C", 0.015 * scale, (0, -0.022 * scale, 0.018 * scale), center_m, parent=grp, segments=8, rings=6)


def add_planter_box(name, loc, width, box_m, gold_m, soil_m, leaf_m, petal_a_m, petal_b_m, center_m, parent):
    """Tapered beveled storybook flowerbox with lush rounded green foliage mounds & multi-petal rosettes."""
    grp = c3d.make_empty(name, loc, parent=parent)
    c3d.make_rounded_box(f"{name}_Box", (width, 0.125, 0.092), (0, 0, 0), box_m, parent=grp, bevel=0.018, segs=2)
    c3d.make_rounded_box(f"{name}_Rim", (width + 0.035, 0.145, 0.026), (0, 0, 0.044), gold_m, parent=grp, bevel=0.008, segs=2)
    c3d.make_rounded_box(f"{name}_Soil", (width - 0.04, 0.09, 0.025), (0, 0, 0.042), soil_m, parent=grp, bevel=0.006, segs=2)
    # Lush overlapping green foliage mound across entire planter box so blooms sit in rich greenery
    n_leaf = 4 if width < 0.45 else 6
    for li in range(n_leaf):
        lt = (li / (n_leaf - 1)) - 0.5
        lx = lt * (width - 0.10)
        c3d.make_sphere(f"{name}_Mound_{li}", 0.056, (lx, -0.01, 0.068), leaf_m, parent=grp, segments=10, rings=8, scale=(1.25, 0.95, 0.72))
    n = 3 if width < 0.45 else 4
    for i in range(n):
        t = (i / (n - 1)) - 0.5 if n > 1 else 0.0
        px = t * (width - 0.13)
        p_mat = petal_a_m if i % 2 == 0 else petal_b_m
        add_flower_rosette(f"{name}_F_{i}", (px, -0.025, 0.095), leaf_m, p_mat, center_m, grp, scale=1.02)


def make_u_arch_hood(name, inner_w, height, tube_r, y_front, mat, parent, arch_segs=22):
    """Twist-free planar bmesh U-arch stone molding using fixed normal N=(0,-1,0) — ZERO springline notch!"""
    hw = inner_w * 0.5 + tube_r * 0.55
    r = hw
    spring_z = max(0.04, height - inner_w * 0.5)

    # Explicit twist-free path: (center_x, center_z, radial_out_x, radial_out_z)
    samples = []
    # Right jamb bottom -> springline
    samples.append((hw, -0.01, 1.0, 0.0))
    samples.append((hw, spring_z * 0.5, 1.0, 0.0))
    # Smooth semicircular arch (exact analytical outward normal!)
    for i in range(arch_segs + 1):
        ang = (i / arch_segs) * math.pi
        ca = math.cos(ang)
        sa = math.sin(ang)
        samples.append((ca * r, spring_z + sa * r, ca, sa))
    # Left jamb springline -> bottom
    samples.append((-hw, spring_z * 0.5, -1.0, 0.0))
    samples.append((-hw, -0.01, -1.0, 0.0))

    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs = 12
    rings = []
    for (cx, cz, ox, oz) in samples:
        ring = []
        for s in range(segs):
            phi = (s / segs) * math.pi * 2.0
            rad_c = math.cos(phi) * tube_r
            nrm_c = math.sin(phi) * tube_r
            vx = cx + ox * rad_c
            vy = y_front + nrm_c
            vz = cz + oz * rad_c
            ring.append(bm.verts.new((vx, vy, vz)))
        rings.append(ring)

    n_rings = max(1, len(rings) - 1)
    for i in range(len(rings) - 1):
        u0 = (i / n_rings) * 2.0
        u1 = ((i + 1) / n_rings) * 2.0
        for s in range(segs):
            sn = (s + 1) % segs
            v0 = s / segs
            v1 = (s + 1) / segs
            f = bm.faces.new((rings[i][s], rings[i][sn], rings[i + 1][sn], rings[i + 1][s]))
            f.smooth = True
            for lp, uv in zip(f.loops, [(u0, v0), (u0, v1), (u1, v1), (u1, v0)]):
                lp[uv_layer].uv = uv
    fc0 = bm.faces.new(list(reversed(rings[0])))
    fc0.smooth = True
    for lp in fc0.loops:
        lp[uv_layer].uv = (0.5, 0.5)
    fc1 = bm.faces.new(rings[-1])
    fc1.smooth = True
    for lp in fc1.loops:
        lp[uv_layer].uv = (0.5, 0.5)

    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return c3d._finish_mesh(obj, name, mat, parent, smooth=True)


def add_recessed_window(name, loc, rot_z, w, h, frame_m, rose_m, glass_m, gold_m, parent,
                        with_sill_flowers=False, leaf_m=None, petal_a_m=None, petal_b_m=None, soil_m=None,
                        embed_depth=0.14, compact=False):
    """Richly detailed arched framed window with continuous 3D U-arch hood mold wrapping recessed leaded glass."""
    grp = c3d.make_empty(name, loc, parent=parent)
    grp.rotation_euler = Euler((0.0, 0.0, rot_z))

    if compact:
        # Tight embedded profile for curved turret & spire cylinders (zero boxy grazing-angle overhang!)
        make_arched_panel(f"{name}_Collar", w + 0.04, h + 0.04, embed_depth, (0, embed_depth * 0.5 - 0.025, -0.015), frame_m, parent=grp)
        make_arched_panel(f"{name}_Glass", w + 0.005, h + 0.005, 0.022, (0, -0.048, 0.0), glass_m, parent=grp)
        c3d.make_rounded_box(f"{name}_MulV", (0.022, 0.016, h - 0.01), (0, -0.060, h * 0.49), gold_m, parent=grp, bevel=0.004, segs=2)
        c3d.make_rounded_box(f"{name}_MulH", (w + 0.005, 0.016, 0.022), (0, -0.060, h * 0.48), gold_m, parent=grp, bevel=0.004, segs=2)
        make_u_arch_hood(f"{name}_Hood", w, h, 0.024, -0.062, frame_m, grp, arch_segs=18)
        c3d.make_sphere(f"{name}_Key", 0.030, (0, -0.078, h + 0.030), gold_m, parent=grp, segments=10, rings=8, scale=(1.0, 0.55, 1.15))
        c3d.make_sphere(f"{name}_KeyGem", 0.016, (0, -0.092, h + 0.030), rose_m, parent=grp, segments=8, rings=6)
        c3d.make_rounded_box(f"{name}_Sill", (w + 0.085, 0.11 + embed_depth * 0.25, 0.050), (0, embed_depth * 0.12 - 0.038, -0.026), frame_m, parent=grp, bevel=0.014, segs=2)
    else:
        # Solid wall collar extends straight back (+Y) into flat keep walls with zero gaps
        make_arched_panel(f"{name}_Collar", w + 0.10, h + 0.07, embed_depth, (0, embed_depth * 0.5 - 0.044, -0.02), frame_m, parent=grp)
        # Recessed leaded glass sits neatly BEHIND the outer U-arch hood mold (front face at y = -0.068)
        make_arched_panel(f"{name}_Glass", w + 0.005, h + 0.005, 0.024, (0, -0.056, 0.0), glass_m, parent=grp)
        # Gold mullions sit FLUSH right on the glass face (y = -0.072, inside the -0.098 hood!) -> zero floating plus-sign!
        c3d.make_rounded_box(f"{name}_MulV", (0.024, 0.018, h - 0.01), (0, -0.072, h * 0.49), gold_m, parent=grp, bevel=0.004, segs=2)
        c3d.make_rounded_box(f"{name}_MulH", (w + 0.005, 0.018, 0.024), (0, -0.072, h * 0.48), gold_m, parent=grp, bevel=0.004, segs=2)
        # Continuous seamless U-arch cream stone hood mold protruding proudly in front (y = -0.078 ± 0.032 -> front -0.110!)
        make_u_arch_hood(f"{name}_Hood", w, h, 0.032, -0.078, frame_m, grp, arch_segs=18)
        # Keystone gem perched solidly ON the continuous cream stone hood apex
        c3d.make_sphere(f"{name}_Key", 0.034, (0, -0.096, h + 0.038), gold_m, parent=grp, segments=10, rings=8, scale=(1.0, 0.55, 1.15))
        c3d.make_sphere(f"{name}_KeyGem", 0.018, (0, -0.114, h + 0.038), rose_m, parent=grp, segments=8, rings=6)
        # Compact beveled sill supporting the jamb feet
        c3d.make_rounded_box(f"{name}_Sill", (w + 0.14, 0.16 + embed_depth * 0.30, 0.056), (0, embed_depth * 0.14 - 0.058, -0.030), frame_m, parent=grp, bevel=0.016, segs=2)

    if with_sill_flowers and leaf_m is not None:
        add_planter_box(f"{name}_Planter", (0, -0.105, -0.095), w + 0.09, frame_m, gold_m, soil_m, leaf_m, petal_a_m, petal_b_m, gold_m, grp)


def add_wall_lantern(name, loc, gold_m, glow_m, parent):
    """Cohesive wrought-gold lantern solidly anchored directly onto the front face of its jamb column."""
    grp = c3d.make_empty(name, loc, parent=parent)
    # Solid bracket arm extends cleanly backward (+Y = 0..0.14) into the column shaft + vertical finial post
    c3d.make_rounded_box(f"{name}_Bracket", (0.048, 0.18, 0.048), (0, 0.04, 0.14), gold_m, parent=grp, bevel=0.010, segs=2)
    c3d.make_cylinder(f"{name}_Drop", 0.018, 0.09, (0, -0.04, 0.105), gold_m, parent=grp, verts=10)
    c3d.make_cone(f"{name}_Cap", 0.092, 0.022, 0.088, (0, -0.04, 0.06), gold_m, parent=grp, verts=12)
    c3d.make_sphere(f"{name}_Bulb", 0.062, (0, -0.04, -0.028), glow_m, parent=grp, segments=12, rings=10, scale=(0.95, 0.95, 1.15))
    c3d.make_cylinder(f"{name}_Base", 0.062, 0.036, (0, -0.04, -0.098), gold_m, parent=grp, verts=12)


def add_merlon_ring_rect(name, sx, sy, z_base, merlon_w, merlon_h, merlon_d, mat, trim_m, parent, skip_front_center=False):
    nx = max(3, int(sx / (merlon_w * 1.9)))
    for side_y in (-1, 1):
        py = side_y * (sy * 0.5 - merlon_d * 0.45)
        for i in range(nx):
            t = (i / (nx - 1)) - 0.5 if nx > 1 else 0.0
            px = t * (sx - merlon_w * 1.1)
            if skip_front_center and side_y == -1 and abs(px) < 0.42:
                continue
            m = c3d.make_rounded_box(f"{name}_FB_{side_y}_{i}", (merlon_w, merlon_d, merlon_h), (px, py, z_base + merlon_h * 0.5), mat, parent=parent, bevel=0.036, segs=3)
            c3d.project_box_uv(m, scale=0.84)
            c3d.make_rounded_box(f"{name}_FBC_{side_y}_{i}", (merlon_w + 0.048, merlon_d + 0.048, 0.056), (px, py, z_base + merlon_h + 0.018), trim_m, parent=parent, bevel=0.022, segs=3)
    ny = max(2, int(sy / (merlon_w * 1.95)))
    for side_x in (-1, 1):
        px = side_x * (sx * 0.5 - merlon_d * 0.45)
        for i in range(ny):
            t = (i / (ny - 1)) - 0.5 if ny > 1 else 0.0
            py = t * (sy - merlon_w * 1.8)
            m = c3d.make_rounded_box(f"{name}_LR_{side_x}_{i}", (merlon_d, merlon_w, merlon_h), (px, py, z_base + merlon_h * 0.5), mat, parent=parent, bevel=0.036, segs=3)
            c3d.project_box_uv(m, scale=0.84)
            c3d.make_rounded_box(f"{name}_LRC_{side_x}_{i}", (merlon_d + 0.045, merlon_w + 0.045, 0.052), (px, py, z_base + merlon_h + 0.015), trim_m, parent=parent, bevel=0.018, segs=2)


def add_turret(name, x, y, body_r, body_h, roof_h, flag_name, flag_rot_z, flag_len, flag_phase, flag_amp, flag_freq, pole_h,
               stone_m, roof_m, trim_m, rose_m, gold_m, win_glass_m, win_frame_m, flag_m, parent, is_rear=False):
    t_grp = c3d.make_empty(name, (x, y, 0.0), parent=parent)

    # Flared stone plinth base embedded -0.14 into courtyard deck so zero undercut shadow gap exists!
    base_prof = [
        (body_r * 1.30, -0.14),
        (body_r * 1.28, 0.0),
        (body_r * 1.26, 0.16),
        (body_r * 1.09, 0.30),
        (body_r * 1.02, 0.46),
        (body_r * 1.00, body_h * 0.35),
        (body_r * 1.00, body_h * 0.65),
        (body_r * 1.00, body_h * 0.90),
        (body_r * 1.06, body_h * 0.96),
        (body_r * 1.18, body_h + 0.04),
        (body_r * 1.20, body_h + 0.28),
        (body_r * 1.08, body_h + 0.30),
    ]
    shaft = c3d.make_lathe(f"{name}_Shaft", base_prof, 26, (0, 0, 0), stone_m, parent=t_grp)
    # CRITICAL Round 2 Fix: world-height cylindrical UV mapping -> crisp bricks on EVERY turret shaft!
    apply_cylindrical_world_uv(shaft, body_r, brick_repeat_u=2, height_per_tile=1.22)

    # Trim moldings + mauve/rose base grounding band
    c3d.make_torus(f"{name}_BaseSkirt", body_r * 1.26, 0.045, (0, 0, 0.045), rose_m, parent=t_grp, maj_seg=26, min_seg=10)
    for bz, br, bh in [
        (0.29, body_r * 1.13, 0.068),
        (body_h * 0.54, body_r * 1.03, 0.062),
        (body_h + 0.04, body_r * 1.19, 0.078),
        (body_h + 0.28, body_r * 1.22, 0.074),
    ]:
        c3d.make_torus(f"{name}_Ring_{bz:.2f}", br, bh * 0.48, (0, 0, bz), trim_m, parent=t_grp, maj_seg=26, min_seg=10)

    # Stepped tapered machicolation corbels supporting the upper parapet collar
    n_corbels = 10
    for i in range(n_corbels):
        ang = (i / n_corbels) * math.pi * 2.0
        cx_top = math.cos(ang) * (body_r * 1.10)
        cy_top = math.sin(ang) * (body_r * 1.10)
        cx_bot = math.cos(ang) * (body_r * 1.04)
        cy_bot = math.sin(ang) * (body_r * 1.04)
        c3d.make_rounded_box(f"{name}_CorbelT_{i}", (0.088, 0.115, 0.095), (cx_top, cy_top, body_h + 0.00), trim_m, parent=t_grp, rot=(0, 0, ang + math.pi * 0.5), bevel=0.018, segs=2)
        c3d.make_rounded_box(f"{name}_CorbelB_{i}", (0.062, 0.080, 0.095), (cx_bot, cy_bot, body_h - 0.085), trim_m, parent=t_grp, rot=(0, 0, ang + math.pi * 0.5), bevel=0.016, segs=2)

    # Beveled parapet merlons tucked cleanly beneath eaves
    n_mer = 8
    for i in range(n_mer):
        ang = (i / n_mer) * math.pi * 2.0
        mx = math.cos(ang) * (body_r * 1.12)
        my = math.sin(ang) * (body_r * 1.12)
        c3d.make_rounded_box(f"{name}_Merlon_{i}", (0.145, 0.095, 0.155), (mx, my, body_h + 0.35), trim_m, parent=t_grp, rot=(0, 0, ang + math.pi * 0.5), bevel=0.024, segs=2)

    # Recessed arched turret windows deeply embedded at body_r * 0.90 with compact casing -> zero grazing-angle overhang!
    side_ang = -math.pi * 0.5 if x < 0 else math.pi * 0.5
    face_ang = math.pi if is_rear else 0.0
    win_angles = [face_ang, side_ang]
    for wi, wa in enumerate(win_angles):
        wx = math.sin(wa) * (body_r * 0.90)
        wy = -math.cos(wa) * (body_r * 0.90)
        add_recessed_window(f"{name}_Win_{wi}", (wx, wy, body_h * 0.59), wa, 0.145, 0.255, win_frame_m, rose_m, win_glass_m, gold_m, t_grp, embed_depth=0.26, compact=True)

    lwx = math.sin(face_ang) * (body_r * 0.90)
    lwy = -math.cos(face_ang) * (body_r * 0.90)
    add_recessed_window(f"{name}_WinLow", (lwx, lwy, body_h * 0.28), face_ang, 0.125, 0.21, win_frame_m, rose_m, win_glass_m, gold_m, t_grp, embed_depth=0.26, compact=True)

    # Graceful flared fairytale roof with crisp scalloped shingles all the way up toward the apex!
    roof_z = body_h + 0.36
    r_eave = body_r * 1.48
    roof_prof = []
    steps = 16
    for i in range(steps + 1):
        t = i / steps
        rr = max(0.022, r_eave * ((1.0 - t) ** 1.54))
        zz = roof_z + roof_h * (t ** 0.90)
        roof_prof.append((rr, zz))
    roof = c3d.make_lathe(f"{name}_Roof", roof_prof, 28, (0, 0, 0), roof_m, parent=t_grp)
    for lp in roof.data.uv_layers.active.data:
        lp.uv = (lp.uv[0] * 1.35, lp.uv[1] * 1.35)

    c3d.make_torus(f"{name}_EaveRim", r_eave * 0.98, 0.038, (0, 0, roof_z + 0.01), gold_m, parent=t_grp, maj_seg=28, min_seg=10)
    make_scalloped_skirt(f"{name}_Scallop", r_eave * 0.97, 0.098, 10, (0, 0, roof_z + 0.01), rose_m, parent=t_grp)

    # Ornamented golden spire finial collar + varied collared pole + wavy swallowtail pennant
    top_z = roof_z + roof_h
    c3d.make_cylinder(f"{name}_PeakCap", 0.088, 0.14, (0, 0, top_z - 0.05), gold_m, parent=t_grp, verts=16)
    c3d.make_torus(f"{name}_PeakCollar", 0.088, 0.028, (0, 0, top_z - 0.01), gold_m, parent=t_grp, maj_seg=16, min_seg=8)
    c3d.make_sphere(f"{name}_FinialBase", 0.080, (0, 0, top_z + 0.06), gold_m, parent=t_grp, segments=14, rings=10)
    c3d.make_cylinder(f"{name}_Pole", 0.023, pole_h, (0, 0, top_z + 0.06 + pole_h * 0.5), gold_m, parent=t_grp, verts=12)
    c3d.make_sphere(f"{name}_PoleOrb", 0.045, (0, 0, top_z + 0.07 + pole_h), gold_m, parent=t_grp, segments=12, rings=8)

    make_wavy_pennant(flag_name, flag_len, 0.19, (0.012, 0, top_z + pole_h - 0.05), flag_m, parent=t_grp, rot_z=flag_rot_z, wave_amp=flag_amp, phase=flag_phase, freq=flag_freq)


# ---------------------------------------------------------------------------
# Main Castle Builder (Round 2)
# ---------------------------------------------------------------------------

def build_castle():
    c3d.reset_scene()

    generate_stone_texture(512)
    generate_roof_texture(512)
    generate_trim_texture(256)
    generate_flag_texture(256)
    generate_door_texture(512)
    generate_glass_texture(256)
    generate_glass_night_texture(256)
    generate_clock_texture(256)

    stone_m = c3d.make_mat("MatTex_castle_stone_tex", (1, 1, 1, 1), roughness=0.72, tex_name="castle_stone_tex.png")
    roof_m = c3d.make_mat("MatTex_castle_roof_tex", (1, 1, 1, 1), roughness=0.68, tex_name="castle_roof_tex.png")
    door_m = c3d.make_mat(
        "MatTex_castle_door_tex",
        (1, 1, 1, 1),
        roughness=0.40,
        metallic=0.22,
        emission_rgba=c3d.hex_rgba("#FFCC55"),
        emission_strength=0.14,
        tex_name="castle_door_tex.png",
    )

    trim_m = c3d.make_mat("MatTex_castle_trim_tex", (1, 1, 1, 1), roughness=0.72, tex_name="castle_trim_tex.png")
    rose_m = c3d.make_mat("CastleRoseAccent", c3d.hex_rgba("#D85590"), roughness=0.56)
    deep_rose_m = c3d.make_mat("CastleDeepRoseAccent", c3d.hex_rgba("#9B235F"), roughness=0.50)
    gold_m = c3d.make_mat("CastleGold", c3d.hex_rgba("#E8B84B"), roughness=0.28, metallic=0.82, emission_rgba=c3d.hex_rgba("#CC9428"), emission_strength=0.06)
    win_glass_m = c3d.make_mat("MatTex_castle_glass_tex", (1, 1, 1, 1), roughness=0.18, metallic=0.04, emission_rgba=c3d.hex_rgba("#FFAA38"), emission_strength=0.0, tex_name="castle_glass_tex.png")
    lantern_glow_m = c3d.make_mat("CastleWindowGlow", c3d.hex_rgba("#FFCF6E"), roughness=0.22, emission_rgba=c3d.hex_rgba("#FFA838"), emission_strength=1.05)
    win_frame_m = trim_m
    clock_face_m = c3d.make_mat("MatTex_castle_clock_tex", (1, 1, 1, 1), roughness=0.45, emission_rgba=c3d.hex_rgba("#FFE8B0"), emission_strength=0.08, tex_name="castle_clock_tex.png")
    clock_hand_m = c3d.make_mat("CastleClockHands", c3d.hex_rgba("#4E1838"), roughness=0.40)
    flag_m = c3d.make_mat("MatTex_castle_flag_tex", (1, 1, 1, 1), roughness=0.52, tex_name="castle_flag_tex.png")
    soil_m = c3d.make_mat("CastleSoil", c3d.hex_rgba("#5E3E30"), roughness=0.90)
    leaf_m = c3d.make_mat("CastleFoliage", c3d.hex_rgba("#4FAE55"), roughness=0.66)
    petal_a_m = c3d.make_mat("CastleRosePink", c3d.hex_rgba("#FF54A2"), roughness=0.46)
    petal_b_m = c3d.make_mat("CastleCoralBloom", c3d.hex_rgba("#FF8B94"), roughness=0.46)

    root = c3d.make_empty("Root", (0, 0, 0))

    # 1. Grounded Stepped Foundation Plinth & Threshold Steps
    plinth = c3d.make_rounded_box("PlinthBase", (2.36, 1.62, 0.20), (0, 0, 0.10), trim_m, parent=root, bevel=0.045, segs=3)
    c3d.project_box_uv(plinth, scale=0.65)
    plinth_lip = c3d.make_rounded_box("PlinthRoseBand", (2.22, 1.50, 0.12), (0, 0, 0.24), rose_m, parent=root, bevel=0.028, segs=2)

    # Welcoming royal entry steps (-Y front)
    c3d.make_rounded_box("Step1", (1.36, 0.36, 0.085), (0, -0.90, 0.042), trim_m, parent=root, bevel=0.025, segs=2)
    c3d.make_rounded_box("Step2", (1.14, 0.22, 0.16), (0, -0.80, 0.080), rose_m, parent=root, bevel=0.022, segs=2)
    c3d.make_rounded_box("StepCarpet", (0.76, 0.44, 0.028), (0, -0.89, 0.095), rose_m, parent=root, bevel=0.008, segs=2)

    # 2. Main Fairytale Keep (pastel ashlar stonework — exact 1:1 brick texel density with turrets!)
    keep = c3d.make_rounded_box("MainKeep", (1.92, 1.32, 1.88), (0, 0, 1.12), stone_m, parent=root, bevel=0.065, segs=3)
    c3d.project_box_uv(keep, scale=0.84)

    # Unified carved cream-limestone cornice + subtle gold fillet & dentils (no flat hot-pink strip!)
    c3d.make_rounded_box("KeepBeltMid", (1.92, 1.38, 0.090), (0, 0, 1.24), trim_m, parent=root, bevel=0.016, segs=2)
    c3d.make_rounded_box("KeepGoldFillet", (2.00, 1.46, 0.022), (0, 0, 1.985), gold_m, parent=root, bevel=0.005, segs=1)
    c3d.make_rounded_box("KeepCornice", (2.04, 1.50, 0.145), (0, 0, 2.065), trim_m, parent=root, bevel=0.020, segs=2)
    for sy in (-1, 1):
        for di in range(9):
            dx = -0.60 + (di / 8.0) * 1.20
            c3d.make_rounded_box(f"KeepDentil_{sy}_{di}", (0.055, 0.055, 0.046), (dx, sy * 0.70, 1.960), trim_m, parent=root, bevel=0.010, segs=2)

    # Vertical cream corner pilasters tucked symmetrically into all 4 turret-to-keep creases!
    for px in (-0.74, 0.74):
        for py in (-0.64, 0.64):
            c3d.make_rounded_box(f"KeepPilaster_{px:.2f}_{py:.2f}", (0.11, 0.12, 1.94), (px, py, 1.09), trim_m, parent=root, bevel=0.020, segs=2)

    for sy in (-1, 1):
        for cx in (-0.68, -0.34, 0.0, 0.34, 0.68):
            if abs(cx) < 0.42:
                continue
            c3d.make_rounded_box(f"KeepCorbelT_{sy}_{cx:.2f}", (0.092, 0.115, 0.090), (cx, sy * 0.69, 1.96), trim_m, parent=root, bevel=0.018, segs=2)
            c3d.make_rounded_box(f"KeepCorbelB_{sy}_{cx:.2f}", (0.064, 0.085, 0.090), (cx, sy * 0.66, 1.88), trim_m, parent=root, bevel=0.016, segs=2)

    add_merlon_ring_rect("KeepMerlon", 2.02, 1.48, 2.14, 0.21, 0.27, 0.155, stone_m, trim_m, root, skip_front_center=True)

    # 3. Grand Recessed Arched Royal Portal (-Y front) — textured ashlar vestibule welded flush into turrets!
    psl = c3d.make_rounded_box("PortalSideL", (0.28, 0.24, 1.24), (-0.56, -0.71, 0.66), stone_m, parent=root, bevel=0.040, segs=3)
    c3d.project_box_uv(psl, scale=0.84)
    psr = c3d.make_rounded_box("PortalSideR", (0.28, 0.24, 1.24), (0.56, -0.71, 0.66), stone_m, parent=root, bevel=0.040, segs=3)
    c3d.project_box_uv(psr, scale=0.84)
    ph = c3d.make_rounded_box("PortalHeader", (1.34, 0.26, 0.22), (0, -0.72, 1.26), stone_m, parent=root, bevel=0.045, segs=3)
    c3d.project_box_uv(ph, scale=0.84)
    # Crisp cream apron band & cornice capping the vestibule cleanly above the arch peak beneath the balcony deck
    c3d.make_rounded_box("PortalApronBand", (1.34, 0.265, 0.115), (0, -0.722, 1.305), trim_m, parent=root, bevel=0.018, segs=2)
    c3d.make_rounded_box("PortalCorniceCap", (1.38, 0.285, 0.06), (0, -0.72, 1.38), trim_m, parent=root, bevel=0.016, segs=2)

    make_arched_panel("PortalGoldenDoor", 0.80, 1.00, 0.08, (0, -0.74, 0.09), door_m, parent=root)

    # Real 3D raised metallic gold door hardware (simplified to ONE clean hero knocker pair!)
    hw_y = -0.785
    # 4 forged horizontal hinge straps with jewel rivets
    for hz in (0.24, 0.54):
        for side in (-1, 1):
            c3d.make_rounded_box(f"DoorStrap_{side}_{hz:.2f}", (0.24, 0.022, 0.032), (side * 0.27, hw_y, hz), gold_m, parent=root, bevel=0.006, segs=2)
            c3d.make_sphere(f"DoorStrapGem_{side}_{hz:.2f}", 0.020, (side * 0.145, hw_y - 0.012, hz), petal_a_m, parent=root, segments=10, rings=8)
            c3d.make_sphere(f"DoorRivet_{side}_{hz:.2f}", 0.012, (side * 0.26, hw_y - 0.012, hz), gold_m, parent=root, segments=8, rings=6)
    # Single clean hero pair of sculpted 3D ring knockers + mounting studs
    for side in (-1, 1):
        c3d.make_sphere(f"DoorKnockerBase_{side}", 0.022, (side * 0.11, hw_y - 0.008, 0.42), gold_m, parent=root, segments=10, rings=8)
        c3d.make_torus(f"DoorKnockerRing_{side}", 0.038, 0.009, (side * 0.11, hw_y - 0.017, 0.39), gold_m, parent=root, rot=(math.pi * 0.5, 0, 0), maj_seg=16, min_seg=7)
    # Twin raised 3D beveled diamond upper plaques (crimson wood grain breathes cleanly below!)
    for side in (-1, 1):
        px = side * 0.18
        c3d.make_rounded_box(f"DoorDia_{side}", (0.095, 0.022, 0.095), (px, hw_y - 0.005, 0.69), gold_m, parent=root, rot=(0, math.pi * 0.25, 0), bevel=0.008, segs=2)
        c3d.make_sphere(f"DoorDiaGem_{side}", 0.024, (px, hw_y - 0.018, 0.69), petal_a_m, parent=root, segments=10, rings=8)
    # Sculpted smooth polished 3D 5-point royal gold star in arch tympanum
    star_grp = c3d.make_empty("DoorStar", (0, hw_y - 0.010, 0.87), parent=root)
    c3d.make_sphere("DoorStarC", 0.032, (0, 0, 0), gold_m, parent=star_grp, segments=16, rings=12, scale=(1.0, 0.55, 1.0))
    for si in range(5):
        ang = (si / 5.0) * math.pi * 2.0 + math.pi * 0.5
        c3d.make_cone(f"DoorStarPt_{si}", 0.022, 0.006, 0.068, (math.cos(ang) * 0.044, 0, math.sin(ang) * 0.044), gold_m, parent=star_grp, rot=(0, math.pi * 0.5 - ang, 0), verts=20)

    add_voussoir_arch_ring("PortalVoussoirs", 0.38, 0.60, 0.145, 0.18, (0, -0.82, 0.09), 0.0, trim_m, rose_m, gold_m, root, blocks=13, key_mat=trim_m)

    # Distinct rose-marble engaged columns standing solidly against the portico jambs
    for side in (-1, 1):
        cx = side * 0.54
        c3d.make_cylinder(f"PortalCol_{side}", 0.072, 0.88, (cx, -0.86, 0.52), rose_m, parent=root, verts=16)
        c3d.make_torus(f"PortalColBase_{side}", 0.086, 0.024, (cx, -0.86, 0.12), gold_m, parent=root, maj_seg=16, min_seg=8)
        c3d.make_torus(f"PortalColCap_{side}", 0.088, 0.026, (cx, -0.86, 0.94), gold_m, parent=root, maj_seg=16, min_seg=8)
        c3d.make_sphere(f"PortalFinial_{side}", 0.056, (cx, -0.86, 1.02), gold_m, parent=root, segments=12, rings=10)

    # Refined delicate royal crest medallion mounted cleanly proud of the tapered keystone front face
    c3d.make_rounded_box("PortalCrestBase", (0.082, 0.026, 0.082), (0, -0.922, 1.158), gold_m, parent=root, bevel=0.012, segs=2)
    c3d.make_sphere("PortalCrestGem", 0.024, (0, -0.938, 1.158), petal_a_m, parent=root, segments=10, rings=8, scale=(1.0, 0.55, 1.0))

    # Twin cohesive fairy wall lanterns anchored solidly into the rose-marble columns
    add_wall_lantern("Lantern_L", (-0.54, -0.96, 0.68), gold_m, lantern_glow_m, root)
    add_wall_lantern("Lantern_R", (0.54, -0.96, 0.68), gold_m, lantern_glow_m, root)

    # 4. Upper Front Juliette Balcony — lowered outer flowerbox & taller arched French window (>85% glass clear!)
    c3d.make_rounded_box("BalconyDeck", (0.98, 0.36, 0.082), (0, -0.80, 1.465), trim_m, parent=root, bevel=0.022, segs=2)
    for bx in (-0.44, 0.44):
        c3d.make_rounded_box(f"BalconyCorbel_{bx:.2f}", (0.10, 0.24, 0.12), (bx, -0.76, 1.38), trim_m, parent=root, bevel=0.020, segs=2)
        c3d.make_rounded_box(f"BalconyCorbelB_{bx:.2f}", (0.072, 0.16, 0.09), (bx, -0.74, 1.32), trim_m, parent=root, bevel=0.016, segs=2)
    c3d.make_rounded_box("BalconyRailTop", (0.96, 0.048, 0.036), (0, -0.95, 1.62), gold_m, parent=root, bevel=0.012, segs=2)
    c3d.make_rounded_box("BalconyRailBot", (0.96, 0.044, 0.030), (0, -0.95, 1.52), gold_m, parent=root, bevel=0.008, segs=2)
    for px in (-0.44, -0.32, -0.20, 0.20, 0.32, 0.44):
        c3d.make_cylinder(f"BalconyPost_{px:.2f}", 0.019, 0.11, (px, -0.95, 1.565), gold_m, parent=root, verts=10)
    # Tuck flowerbox cantilever brackets flush into the deck-to-planter seam so zero gold peeks under BalconyDeck
    for sbx in (-0.23, 0.23):
        c3d.make_rounded_box(f"BalconyBoxBrk_{sbx:.2f}", (0.036, 0.085, 0.028), (sbx, -0.965, 1.472), gold_m, parent=root, bevel=0.006, segs=2)
    add_planter_box("BalconyPlanter", (0, -1.03, 1.465), 0.60, trim_m, gold_m, soil_m, leaf_m, petal_a_m, petal_b_m, gold_m, root)

    # Tall graceful French balcony window cleanly visible above flowers & clear below dentil cornice!
    add_recessed_window("BalconyDoor", (0, -0.66, 1.510), 0.0, 0.40, 0.33, win_frame_m, rose_m, win_glass_m, gold_m, root)

    # Sculpted 3-point Royal Gold Crown Crest mounted on a beveled rose-cream shield backplate!
    crown = c3d.make_empty("KeepFrontCrown", (0, -0.75, 2.22), parent=root)
    c3d.make_rounded_box("CrownShield", (0.38, 0.045, 0.24), (0, 0.025, 0.055), rose_m, parent=crown, bevel=0.024, segs=2)
    c3d.make_rounded_box("CrownBand", (0.28, 0.055, 0.075), (0, 0, 0), gold_m, parent=crown, bevel=0.015, segs=2)
    for ci, (cx, ch) in enumerate([(-0.095, 0.11), (0.0, 0.16), (0.095, 0.11)]):
        c3d.make_cone(f"CrownPt_{ci}", 0.044, 0.012, ch, (cx, 0, 0.035 + ch * 0.5), gold_m, parent=crown, verts=10)
        c3d.make_sphere(f"CrownGem_{ci}", 0.030, (cx, -0.015, 0.048 + ch), rose_m if ci == 1 else petal_b_m, parent=crown, segments=10, rings=8)

    # 5. Bespoke Hero Back Facade (+Y -> Secret Rose Garden Trellis Alcove, NOT a duplicated front door!)
    add_recessed_window("BackWin_LowL", (-0.48, 0.66, 0.66), math.pi, 0.185, 0.36, win_frame_m, rose_m, win_glass_m, gold_m, root,
                        True, leaf_m, petal_a_m, petal_b_m, soil_m)
    add_recessed_window("BackWin_LowR", (0.48, 0.66, 0.66), math.pi, 0.185, 0.36, win_frame_m, rose_m, win_glass_m, gold_m, root,
                        True, leaf_m, petal_a_m, petal_b_m, soil_m)
    # Secret Rose Garden arched garden window alcove + bold contrasting voussoirs + grounded two-tone stoop
    add_recessed_window("BackGardenWindow", (0, 0.66, 0.34), math.pi, 0.44, 0.68, win_frame_m, rose_m, win_glass_m, gold_m, root)
    add_voussoir_arch_ring("BackGardenVoussoirs", 0.26, 0.56, 0.12, 0.16, (0, 0.72, 0.18), math.pi, trim_m, deep_rose_m, gold_m, root, blocks=11)
    c3d.make_rounded_box("BackStepRiser", (0.92, 0.36, 0.055), (0, 0.87, 0.028), rose_m, parent=root, bevel=0.016, segs=2)
    c3d.make_rounded_box("BackStepGold", (0.88, 0.32, 0.016), (0, 0.85, 0.052), gold_m, parent=root, bevel=0.005, segs=1)
    c3d.make_rounded_box("BackStep", (0.86, 0.31, 0.060), (0, 0.85, 0.075), trim_m, parent=root, bevel=0.018, segs=2)
    # Climbing roses draping both sides of the garden alcove
    for side in (-1, 1):
        for vi, vz in enumerate((0.36, 0.56, 0.78)):
            add_flower_rosette(f"BackVine_{side}_{vi}", (side * (0.31 - vi * 0.03), 0.79, vz), leaf_m, petal_a_m if vi % 2 == 0 else petal_b_m, gold_m, root, scale=0.90)

    # Rear upper Juliette mini-balcony (lowered planter + raised French window for unobstructed glass!)
    c3d.make_rounded_box("BackBalDeck", (0.68, 0.24, 0.075), (0, 0.74, 1.44), trim_m, parent=root, bevel=0.018, segs=2)
    c3d.make_rounded_box("BackBalRail", (0.66, 0.05, 0.044), (0, 0.84, 1.61), gold_m, parent=root, bevel=0.012, segs=2)
    for bpx in (-0.29, -0.17, 0.17, 0.29):
        c3d.make_cylinder(f"BackBalPost_{bpx:.2f}", 0.020, 0.15, (bpx, 0.84, 1.53), trim_m, parent=root, verts=10)
    add_planter_box("BackBalPlanter", (0, 0.87, 1.42), 0.52, trim_m, gold_m, soil_m, leaf_m, petal_a_m, petal_b_m, gold_m, root)
    add_recessed_window("BackBalDoor", (0, 0.66, 1.505), math.pi, 0.34, 0.38, win_frame_m, rose_m, win_glass_m, gold_m, root)

    # 6. Side Facade Windows (East +X & West -X)
    add_recessed_window("SideWin_L", (-0.96, 0.0, 1.42), -math.pi * 0.5, 0.24, 0.36, win_frame_m, rose_m, win_glass_m, gold_m, root)
    add_recessed_window("SideWin_R", (0.96, 0.0, 1.42), math.pi * 0.5, 0.24, 0.36, win_frame_m, rose_m, win_glass_m, gold_m, root)

    # 7. Four Corner Fairytale Turrets (staggered flag waves & varied pole heights!)
    add_turret("Turret_FL", -1.04, -0.68, 0.38, 1.98, 1.18, "Flag_FL", 0.34, 0.38, 0.3, 0.068, 1.9, 0.42, stone_m, roof_m, trim_m, rose_m, gold_m, win_glass_m, win_frame_m, flag_m, root, is_rear=False)
    add_turret("Turret_FR", 1.04, -0.68, 0.38, 1.98, 1.18, "Flag_FR", -0.26, 0.35, 1.8, 0.092, 2.8, 0.46, stone_m, roof_m, trim_m, rose_m, gold_m, win_glass_m, win_frame_m, flag_m, root, is_rear=False)
    add_turret("Turret_BL", -1.02, 0.68, 0.36, 2.34, 1.30, "Flag_BL", 0.46, 0.41, 3.1, 0.072, 2.1, 0.56, stone_m, roof_m, trim_m, rose_m, gold_m, win_glass_m, win_frame_m, flag_m, root, is_rear=True)
    add_turret("Turret_BR", 1.02, 0.68, 0.36, 2.34, 1.30, "Flag_BR", -0.38, 0.37, 4.4, 0.088, 3.0, 0.36, stone_m, roof_m, trim_m, rose_m, gold_m, win_glass_m, win_frame_m, flag_m, root, is_rear=True)

    # 8. Tall Central Royal Crown / Bell Spire (exact 1:1 brick UV match!)
    mid_base = c3d.make_rounded_box("CenterBase", (1.06, 0.96, 0.44), (0, 0.02, 2.26), stone_m, parent=root, bevel=0.045, segs=2)
    c3d.project_box_uv(mid_base, scale=0.84)
    c3d.make_rounded_box("CenterBaseTrim", (1.14, 1.04, 0.085), (0, 0.02, 2.48), trim_m, parent=root, bevel=0.024, segs=2)

    spire_prof = [
        (0.56, 2.46),
        (0.53, 2.68),
        (0.52, 2.98),
        (0.52, 3.24),
        (0.57, 3.39),
        (0.61, 3.58),
        (0.54, 3.60),
    ]
    spire_shaft = c3d.make_lathe("CenterShaft", spire_prof, 28, (0, 0.02, 0), stone_m, parent=root)
    apply_cylindrical_world_uv(spire_shaft, 0.54, brick_repeat_u=3, height_per_tile=1.22)

    for bz, br in [(2.50, 0.56), (3.24, 0.54), (3.58, 0.62)]:
        c3d.make_torus(f"CenterRing_{bz:.2f}", br, 0.038, (0, 0.02, bz), trim_m, parent=root, maj_seg=28, min_seg=10)

    for dname, wx, wy, wrot in [
        ("F", 0.0, -0.46, 0.0),
        ("B", 0.0, 0.50, math.pi),
        ("L", -0.48, 0.02, -math.pi * 0.5),
        ("R", 0.48, 0.02, math.pi * 0.5),
    ]:
        add_recessed_window(f"SpireWin_{dname}", (wx, wy, 2.68), wrot, 0.20, 0.33, win_frame_m, rose_m, win_glass_m, gold_m, root, embed_depth=0.26, compact=True)

    # Crisp high-contrast Royal Clock Medallion (bold double bezel, 12 plum-gold indices, tapered hands!)
    c3d.make_cylinder("RoseClockRim", 0.158, 0.068, (0, -0.52, 3.31), gold_m, parent=root, verts=28, rot=(math.pi * 0.5, 0, 0))
    c3d.make_torus("RoseClockBezel", 0.146, 0.014, (0, -0.556, 3.31), gold_m, parent=root, rot=(math.pi * 0.5, 0, 0), maj_seg=28, min_seg=8)
    clock_face = c3d.make_cylinder("RoseClockFace", 0.122, 0.075, (0, -0.525, 3.31), clock_face_m, parent=root, verts=28, rot=(math.pi * 0.5, 0, 0))
    c3d.project_front_uv(clock_face, (-0.122, 0.122), (-0.122, 0.122))
    c3d.make_cone("ClockHandH", 0.015, 0.004, 0.072, (0, -0.570, 3.344), clock_hand_m, parent=root, verts=10, scale=(1.0, 0.65, 1.0))
    c3d.make_cone("ClockHandM", 0.013, 0.003, 0.088, (0.042, -0.570, 3.31), clock_hand_m, parent=root, verts=10, rot=(0, math.pi * 0.5, 0), scale=(1.0, 0.65, 1.0))
    c3d.make_sphere("RoseClockPin", 0.025, (0, -0.578, 3.31), gold_m, parent=root, segments=10, rings=8)

    # Graceful flared central shingled spire roof with crisp shingles up to ornate gold cap
    spire_roof_z = 3.58
    spire_roof_h = 1.50
    sr_prof = []
    for i in range(18):
        t = i / 17.0
        rr = max(0.026, 0.80 * ((1.0 - t) ** 1.56))
        zz = spire_roof_z + spire_roof_h * (t ** 0.90)
        sr_prof.append((rr, zz))
    main_roof = c3d.make_lathe("CenterRoof", sr_prof, 30, (0, 0.02, 0), roof_m, parent=root)
    for lp in main_roof.data.uv_layers.active.data:
        lp.uv = (lp.uv[0] * 1.65, lp.uv[1] * 1.38)

    c3d.make_torus("CenterEaveRim", 0.79, 0.044, (0, 0.02, spire_roof_z + 0.01), gold_m, parent=root, maj_seg=30, min_seg=10)
    make_scalloped_skirt("CenterScallop", 0.78, 0.125, 12, (0, 0.02, spire_roof_z + 0.01), rose_m, parent=root)

    # Clean watertight triangular gabled mini dormers on FRONT and BACK slopes!
    for d_name, dy, drot in [("DormerFront", -0.62, 0.0), ("DormerBack", 0.66, math.pi)]:
        dorm = c3d.make_empty(d_name, (0, dy, 3.76), parent=root)
        dorm.rotation_euler = Euler((0.0, 0.0, drot))
        c3d.make_rounded_box(f"{d_name}_Body", (0.28, 0.42, 0.26), (0, 0.15, 0.05), trim_m, parent=dorm, bevel=0.020, segs=2)
        # Watertight solid triangular pitched roof prism extending deep into cone
        bm = bmesh.new()
        hw, y0, y1, zb, zp = 0.20, -0.09, 0.36, 0.17, 0.34
        fv = [bm.verts.new((-hw, y0, zb)), bm.verts.new((hw, y0, zb)), bm.verts.new((0.0, y0, zp))]
        bv = [bm.verts.new((-hw, y1, zb)), bm.verts.new((hw, y1, zb)), bm.verts.new((0.0, y1, zp))]
        bm.faces.new(fv)
        bm.faces.new(list(reversed(bv)))
        bm.faces.new((fv[0], fv[2], bv[2], bv[0]))
        bm.faces.new((fv[2], fv[1], bv[1], bv[2]))
        bm.faces.new((fv[1], fv[0], bv[0], bv[1]))
        rm = bpy.data.meshes.new(f"{d_name}_RoofPrism")
        bm.to_mesh(rm)
        bm.free()
        r_obj = bpy.data.objects.new(f"{d_name}_RoofPrism", rm)
        bpy.context.collection.objects.link(r_obj)
        c3d.project_box_uv(r_obj, scale=1.8)
        c3d._finish_mesh(r_obj, f"{d_name}_RoofPrism", roof_m, parent=dorm, smooth=False)
        c3d.make_cylinder(f"{d_name}_Ridge", 0.022, 0.47, (0, 0.135, 0.34), gold_m, parent=dorm, verts=10, rot=(math.pi * 0.5, 0, 0))
        c3d.make_sphere(f"{d_name}_Finial", 0.032, (0, -0.095, 0.36), gold_m, parent=dorm, segments=10, rings=8)
        # Dormer-to-cone collar trim & gable bargeboard framing
        c3d.make_rounded_box(f"{d_name}_BaseCollar", (0.31, 0.32, 0.036), (0, 0.11, -0.088), trim_m, parent=dorm, bevel=0.010, segs=2)
        c3d.make_rounded_box(f"{d_name}_GableTrimL", (0.024, 0.045, 0.25), (-0.10, -0.086, 0.255), trim_m, parent=dorm, rot=(0, 0.866, 0), bevel=0.006, segs=2)
        c3d.make_rounded_box(f"{d_name}_GableTrimR", (0.024, 0.045, 0.25), (0.10, -0.086, 0.255), trim_m, parent=dorm, rot=(0, -0.866, 0), bevel=0.006, segs=2)
        add_recessed_window(f"{d_name}_Win", (0, -0.06, -0.02), 0.0, 0.14, 0.19, win_frame_m, rose_m, win_glass_m, gold_m, dorm, embed_depth=0.14)

    # Grand Royal Crown Finial + Main Waving Swallowtail Pennant
    peak_z = spire_roof_z + spire_roof_h
    c3d.make_cylinder("MainPeakCap", 0.105, 0.16, (0, 0.02, peak_z - 0.05), gold_m, parent=root, verts=16)
    c3d.make_torus("MainPeakCollar", 0.105, 0.030, (0, 0.02, peak_z - 0.01), gold_m, parent=root, maj_seg=16, min_seg=8)
    c3d.make_sphere("MainFinialOrb", 0.108, (0, 0.02, peak_z + 0.07), gold_m, parent=root, segments=14, rings=10)
    c3d.make_cylinder("MainFlagPole", 0.030, 0.52, (0, 0.02, peak_z + 0.32), gold_m, parent=root, verts=12)
    c3d.make_sphere("MainPoleCrown", 0.060, (0, 0.02, peak_z + 0.59), gold_m, parent=root, segments=12, rings=10)
    make_wavy_pennant("Flag_Main", 0.54, 0.26, (0.02, 0.02, peak_z + 0.44), flag_m, parent=root, rot_z=0.06, wave_amp=0.085, phase=0.9, freq=2.5)

    # Lush 3-tone scalloped 14-puff sculpted topiary urns placed clearly forward of turret plinths!
    leaf_dark_m = c3d.make_mat("CastleFoliageDark", c3d.hex_rgba("#3A8A42"), roughness=0.68)
    leaf_sun_m = c3d.make_mat("CastleFoliageSun", c3d.hex_rgba("#72C864"), roughness=0.62)
    for side in (-1, 1):
        ux = side * 0.56
        uy = -1.19
        c3d.make_cylinder(f"UrnFoot_{side}", 0.095, 0.026, (ux, uy, 0.013), gold_m, parent=root, verts=16)
        c3d.make_cone(f"UrnPot_{side}", 0.082, 0.118, 0.135, (ux, uy, 0.084), trim_m, parent=root, verts=16)
        c3d.make_torus(f"UrnRim_{side}", 0.118, 0.022, (ux, uy, 0.150), gold_m, parent=root, maj_seg=16, min_seg=8)
        puffs = [
            # Lower dark shadowed tier (6 tufts wrapping full pot rim)
            (0.0, 0.0, 0.215, 0.088, leaf_dark_m),
            (-0.082, -0.042, 0.205, 0.062, leaf_dark_m),
            (0.082, -0.042, 0.205, 0.062, leaf_dark_m),
            (-0.060, 0.058, 0.210, 0.060, leaf_dark_m),
            (0.060, 0.058, 0.210, 0.060, leaf_dark_m),
            (0.0, -0.072, 0.212, 0.058, leaf_m),
            # Mid sculpted ring (5 tufts)
            (-0.062, -0.032, 0.292, 0.062, leaf_m),
            (0.062, -0.030, 0.292, 0.060, leaf_m),
            (0.0, -0.052, 0.305, 0.056, leaf_sun_m),
            (-0.040, 0.045, 0.298, 0.058, leaf_m),
            (0.042, 0.042, 0.298, 0.058, leaf_dark_m),
            # Sunlit scalloped upper crown (3 tufts)
            (-0.034, -0.018, 0.372, 0.052, leaf_sun_m),
            (0.034, -0.010, 0.368, 0.050, leaf_m),
            (0.0, -0.008, 0.422, 0.050, leaf_sun_m),
        ]
        for pi, (px, py, pz, pr, pm) in enumerate(puffs):
            c3d.make_sphere(f"UrnPuff_{side}_{pi}", pr, (ux + px, uy + py, pz), pm, parent=root, segments=10, rings=8)
        for fi, (rx, ry, rz) in enumerate([
            (-0.092, -0.088, 0.225),
            (0.092, -0.085, 0.232),
            (-0.050, -0.086, 0.320),
            (0.056, -0.078, 0.325),
            (0.0, -0.048, 0.442),
        ]):
            add_flower_rosette(f"UrnFlw_{side}_{fi}", (ux + rx, uy + ry, rz), leaf_m, petal_a_m if fi % 2 == 0 else petal_b_m, gold_m, root, scale=0.78)

    c3d.export_unity_fbx("castle_3d.fbx")


if __name__ == "__main__":
    build_castle()
