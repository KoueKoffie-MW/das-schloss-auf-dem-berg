"""
Shared procedural 3D toybox builders, pure-NumPy texture painters, and Unity FBX exporter
for 'Das Schloss auf dem Berg' (Blender 5.3 compatible).

Coordinate convention:
- Ground base sits at Z = 0 in Blender (Y = 0 in Unity).
- Front of every character/animal/prop faces -Y in Blender (+Z forward in Unity when exported
  with axis_forward='-Z', axis_up='Y').
"""
import math
import os
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix, Euler

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
MODELS_DIR = os.path.join(PROJECT_ROOT, "Assets", "Resources", "Models")
TEX_DIR = os.path.join(MODELS_DIR, "Textures")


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


def _draw_circle(img, cx, cy, rx, ry, color, soft=0.0):
    h, w, _ = img.shape
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.sqrt(((xx - cx) / max(rx, 1e-4)) ** 2 + ((yy - cy) / max(ry, 1e-4)) ** 2)
    if soft > 0.0:
        a = np.clip((1.0 - d) / soft, 0.0, 1.0)
    else:
        a = np.clip((1.0 - d) * 20.0, 0.0, 1.0)
    col = np.array(color, dtype=np.float32)
    for c in range(3):
        img[:, :, c] = img[:, :, c] * (1.0 - a) + col[c] * a


def _draw_arc_smile(img, cx, cy, rx, ry, thickness, color, t_min=math.pi * 1.12, t_max=math.pi * 1.88):
    steps = 120
    for i in range(steps):
        t = t_min + (t_max - t_min) * (i / (steps - 1))
        px = cx + math.cos(t) * rx
        py = cy + math.sin(t) * ry
        _draw_circle(img, px, py, thickness, thickness, color)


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
    yy, xx = np.mgrid[0:h, 0:w]
    dx = xx - cx
    dy = yy - cy
    ang = np.arctan2(dy, dx) - math.pi * 0.5
    dist = np.sqrt(dx * dx + dy * dy)
    # 5-point star polar radius
    sector = (ang % (2 * math.pi / 5)) - (math.pi / 5)
    t = np.abs(sector) / (math.pi / 5)
    r = r_out * (1.0 - t) + r_in * t
    a = np.clip((r - dist) * 1.5, 0.0, 1.0)
    col = np.array(color, dtype=np.float32)
    for c in range(3):
        img[:, :, c] = img[:, :, c] * (1.0 - a) + col[c] * a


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
    th = max(2.2, scale * 0.105)
    for ch in "Ansunet":
        for poly in strokes[ch]:
            pts = [(cx + px * scale, y_base + py * scale) for px, py in poly]
            _draw_polyline(img, pts, th, color)
        cx += advances[ch] * scale


def generate_all_textures():
    """Creates all 8 stylized PNG textures using pure NumPy into Assets/Resources/Models/Textures/."""
    ensure_dirs()

    # 1. tex_ansunet_face.png (512x512) - front face centered at (256, 256)
    S = 512
    img = np.ones((S, S, 4), dtype=np.float32)
    skin = hex_rgb_u8("#FCE0D0")
    img[:, :, :3] = skin
    # Warm rosy cheeks
    _draw_circle(img, 148, 212, 46, 30, hex_rgb_u8("#FF9BB4"), soft=0.9)
    _draw_circle(img, 364, 212, 46, 30, hex_rgb_u8("#FF9BB4"), soft=0.9)
    # Soft peach blush nose
    _draw_circle(img, 256, 224, 14, 10, hex_rgb_u8("#EBA691"), soft=0.7)
    # Big adorable sky-blue eyes
    for ex in (180, 332):
        _draw_circle(img, ex, 278, 42, 46, hex_rgb_u8("#FFFFFF"))
        _draw_circle(img, ex, 274, 34, 38, hex_rgb_u8("#4C8DC4"))
        _draw_circle(img, ex, 270, 26, 30, hex_rgb_u8("#6CB6EA"))
        _draw_circle(img, ex, 274, 18, 21, hex_rgb_u8("#1F2A3C"))
        # Double catchlights
        _draw_circle(img, ex - 12, 290, 10, 10, hex_rgb_u8("#FFFFFF"))
        _draw_circle(img, ex + 10, 260, 5, 5, hex_rgb_u8("#FFFFFF"))
        # Top lash line
        _draw_arc_smile(img, ex, 282, 41, 41, 5.2, hex_rgb_u8("#4B3328"), math.pi * 0.14, math.pi * 0.86)
        # Soft brown eyebrow
        _draw_arc_smile(img, ex, 326, 36, 16, 5.5, hex_rgb_u8("#6D4A36"), math.pi * 0.18, math.pi * 0.82)
    # Sweet toddler smile
    _draw_arc_smile(img, 256, 198, 40, 28, 5.5, hex_rgb_u8("#C85C68"), math.pi * 1.15, math.pi * 1.85)
    _save_rgba_png("tex_ansunet_face.png", img)

    # 2. tex_ansunet_shirt.png (512x512) - coral red shirt with "Ansunet", MATLAB logo & Simscape patch
    img = np.ones((S, S, 4), dtype=np.float32)
    img[:, :, :3] = hex_rgb_u8("#F2524D")
    # Subtle soft shading bottom-to-top
    yy = np.linspace(0.0, 1.0, S, dtype=np.float32)[:, None, None]
    img[:, :, :3] *= (0.90 + 0.14 * yy)
    # Crisp white "Ansunet" lettering across chest
    _draw_ansunet_text(img, 62, 224, 68, hex_rgb_u8("#FFFFFF"))
    # Gentle underline
    _draw_polyline(img, [(70, 204), (442, 208)], 6.5, hex_rgb_u8("#FFE8E6"))
    # Tiny MATLAB L-membrane badge on upper-right chest (viewer's right, matching photo!)
    mx, my = 368, 344
    _draw_polyline(img, [(mx - 34, my - 10), (mx + 2, my + 24), (mx + 34, my - 18), (mx - 6, my - 22), (mx - 34, my - 10)], 9, hex_rgb_u8("#3B84C4"))
    _draw_polyline(img, [(mx - 20, my - 4), (mx + 4, my + 18), (mx + 24, my - 12)], 11, hex_rgb_u8("#F26C29"))
    _draw_circle(img, mx + 2, my + 6, 12, 12, hex_rgb_u8("#FFD166"))
    # Tiny Simscape pill on side edge
    img[220:268, 448:500, :3] = hex_rgb_u8("#CFE8FA")
    img[232:256, 456:492, :3] = hex_rgb_u8("#4C8DC4")
    _save_rgba_png("tex_ansunet_shirt.png", img)

    # 3. tex_ansunet_pants.png (256x256) - royal blue & white wavy zebra stripes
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

    # 4. tex_hobbi_zebra.png (512x512) - creamy white bunny with pink & sky-blue zebra stripes!
    yy, xx = np.mgrid[0:S, 0:S]
    w1 = np.sin(xx / S * math.pi * 6.0) * 24.0 + np.cos(yy / S * math.pi * 4.0) * 12.0
    band = ((yy + w1) / S * 9.0) % 1.0
    pink_m = np.clip(1.0 - np.abs(band - 0.25) / 0.14, 0.0, 1.0)
    blue_m = np.clip(1.0 - np.abs(band - 0.72) / 0.14, 0.0, 1.0)
    pink_m = np.clip(pink_m * 2.2, 0.0, 1.0)[:, :, None]
    blue_m = np.clip(blue_m * 2.2, 0.0, 1.0)[:, :, None]
    cream = hex_rgb_u8("#FFF7FB")[None, None, :]
    pink = hex_rgb_u8("#FF74BC")[None, None, :]
    sky = hex_rgb_u8("#5AC8FF")[None, None, :]
    hobbi = np.ones((S, S, 4), dtype=np.float32)
    rgb = cream * (1.0 - pink_m) + pink * pink_m
    rgb = rgb * (1.0 - blue_m) + sky * blue_m
    hobbi[:, :, :3] = rgb
    _save_rgba_png("tex_hobbi_zebra.png", hobbi)

    # 5. tex_fawn_spots.png (256x256)
    img = np.ones((P, P, 4), dtype=np.float32)
    img[:, :, :3] = hex_rgb_u8("#C98E5B")
    rng = np.random.default_rng(42)
    for _ in range(28):
        cx = rng.uniform(16, P - 16)
        cy = rng.uniform(16, P - 16)
        _draw_circle(img, cx, cy, rng.uniform(8, 15), rng.uniform(6, 12), hex_rgb_u8("#FFF4E4"), soft=0.35)
    _save_rgba_png("tex_fawn_spots.png", img)

    # 6. tex_mushroom_cap.png (256x256)
    img = np.ones((P, P, 4), dtype=np.float32)
    img[:, :, :3] = hex_rgb_u8("#F04F78")
    spots = [(45, 70, 22), (128, 110, 26), (205, 80, 20), (85, 175, 24), (175, 185, 22), (235, 170, 16), (25, 195, 15)]
    for cx, cy, r in spots:
        _draw_circle(img, cx, cy, r, r, hex_rgb_u8("#FFF9F2"), soft=0.2)
    _save_rgba_png("tex_mushroom_cap.png", img)

    # 7. tex_picnic_gingham.png (256x256)
    yy, xx = np.mgrid[0:P, 0:P]
    gx = ((xx // 32) % 2).astype(np.float32)
    gy = ((yy // 32) % 2).astype(np.float32)
    gval = (gx + gy)[:, :, None] * 0.5
    img = np.ones((P, P, 4), dtype=np.float32)
    w_col = hex_rgb_u8("#FFF9FC")[None, None, :]
    p_col = hex_rgb_u8("#FF8CC4")[None, None, :]
    img[:, :, :3] = w_col * (1.0 - gval) + p_col * gval
    _save_rgba_png("tex_picnic_gingham.png", img)

    # 8. tex_starlight_dress.png (512x512)
    img = np.ones((S, S, 4), dtype=np.float32)
    yy = np.linspace(0.0, 1.0, S, dtype=np.float32)[:, None, None]
    top_c = hex_rgb_u8("#3B3A8C")[None, None, :]
    bot_c = hex_rgb_u8("#26225E")[None, None, :]
    img[:, :, :3] = bot_c * (1.0 - yy) + top_c * yy
    rng = np.random.default_rng(7)
    for _ in range(38):
        sx = rng.uniform(24, S - 24)
        sy = rng.uniform(24, S - 24)
        sr = rng.uniform(10, 22)
        _draw_star(img, sx, sy, sr, sr * 0.42, hex_rgb_u8("#FFE27A"))
    _save_rgba_png("tex_starlight_dress.png", img)


# --- Material Helper (Blender 5.3 Safe!) ---

_MAT_CACHE = {}


def clear_mat_cache():
    _MAT_CACHE.clear()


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


def make_sphere(name, radius, loc, mat, parent=None, segments=20, rings=14, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=radius, location=(0, 0, 0))
    obj = bpy.context.active_object
    obj.location = Vector(loc)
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


def make_torus(name, major_r, minor_r, loc, mat, parent=None, rot=(0, 0, 0), scale=(1, 1, 1), maj_seg=24, min_seg=12):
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
            ang = (si / segments) * math.pi * 2.0 - math.pi * 0.5  # seam on back (+Y)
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


def make_tube(name, points, radii, mat, parent=None, segs=12):
    """Builds a smooth tube along 3D polyline points with per-point radii."""
    bm = bmesh.new()
    rings = []
    n = len(points)
    for i in range(n):
        p = Vector(points[i])
        if i == 0:
            t = (Vector(points[1]) - p).normalized()
        elif i == n - 1:
            t = (p - Vector(points[i - 1])).normalized()
        else:
            t = (Vector(points[i + 1]) - Vector(points[i - 1])).normalized()
        up = Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0))
        bx = t.cross(up).normalized()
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


def project_front_uv(obj, x_range, z_range):
    """Projects clean front-facing planar UVs (facing -Y). Back vertices clamp to border skin/fabric."""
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


def project_box_uv(obj, scale=1.0):
    """Simple cylindrical/box UV mapping for patterned textures like stripes/spots/gingham."""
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
