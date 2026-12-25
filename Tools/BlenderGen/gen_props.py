"""
Generates 12 stylized 3D fairytale collectibles & diorama props for 'Das Schloss auf dem Berg'.
Run via: blender --background --python Tools/BlenderGen/gen_props.py
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import common_3d as c3d


def build_rose():
    c3d.reset_scene()
    stem_m = c3d.make_mat("RoseStem", c3d.hex_rgba("#4CB569"), roughness=0.65)
    petal_d = c3d.make_mat("RosePetalDeep", c3d.hex_rgba("#FF4D9E"), roughness=0.45, emission_rgba=c3d.hex_rgba("#FF4D9E"), emission_strength=0.18)
    petal_l = c3d.make_mat("RosePetalLight", c3d.hex_rgba("#FF8EC6"), roughness=0.42, emission_rgba=c3d.hex_rgba("#FF8EC6"), emission_strength=0.15)
    gold_m = c3d.make_mat("Gold", c3d.hex_rgba("#FFD166"), roughness=0.25, metallic=0.5, emission_rgba=c3d.hex_rgba("#FFBB33"), emission_strength=0.35)

    root = c3d.make_empty("Root", (0, 0, 0))
    c3d.make_cylinder("Stem", 0.03, 0.42, (0, 0, 0.21), stem_m, parent=root, verts=12)
    c3d.make_sphere("LeafL", 0.09, (-0.10, 0, 0.20), stem_m, parent=root, segments=10, rings=8, scale=(1.5, 0.55, 0.32))
    c3d.make_sphere("LeafR", 0.09, (0.10, 0, 0.25), stem_m, parent=root, segments=10, rings=8, scale=(1.5, 0.55, 0.32))

    # Layered swirling rose petals
    c3d.make_sphere("RoseCore", 0.085, (0, 0, 0.47), gold_m, parent=root, segments=12, rings=8)
    for i in range(5):
        a = (i / 5) * math.pi * 2.0
        c3d.make_sphere(f"PetalIn_{i}", 0.095, (math.cos(a) * 0.085, math.sin(a) * 0.085, 0.46), petal_d, parent=root, segments=12, rings=8, scale=(1.05, 0.52, 1.0))
    for i in range(6):
        a = (i / 6) * math.pi * 2.0 + 0.3
        c3d.make_sphere(f"PetalOut_{i}", 0.125, (math.cos(a) * 0.145, math.sin(a) * 0.145, 0.43), petal_l, parent=root, segments=12, rings=8, scale=(1.1, 0.48, 0.95))

    c3d.export_unity_fbx("rose_3d.fbx")


def build_chest():
    c3d.reset_scene()
    wood_m = c3d.make_mat("ChestPink", c3d.hex_rgba("#F279B4"), roughness=0.48)
    dark_m = c3d.make_mat("ChestTrim", c3d.hex_rgba("#C84688"), roughness=0.52)
    gold_m = c3d.make_mat("Gold", c3d.hex_rgba("#FFD166"), roughness=0.22, metallic=0.72, emission_rgba=c3d.hex_rgba("#FFAA22"), emission_strength=0.28)
    gems = [
        c3d.make_mat("GemPink", c3d.hex_rgba("#FF4DA6"), roughness=0.15, emission_rgba=c3d.hex_rgba("#FF4DA6"), emission_strength=0.5),
        c3d.make_mat("GemAqua", c3d.hex_rgba("#64E2FF"), roughness=0.15, emission_rgba=c3d.hex_rgba("#64E2FF"), emission_strength=0.5),
        c3d.make_mat("GemGold", c3d.hex_rgba("#FFE266"), roughness=0.15, emission_rgba=c3d.hex_rgba("#FFE266"), emission_strength=0.5),
    ]

    root = c3d.make_empty("Root", (0, 0, 0))
    # Box base resting cleanly on Z=0
    c3d.make_rounded_box("Base", (0.76, 0.54, 0.36), (0, 0, 0.18), wood_m, parent=root, bevel=0.04)
    for sx in (-0.31, 0.31):
        c3d.make_rounded_box(f"Strap_{sx}", (0.075, 0.57, 0.37), (sx, 0, 0.185), gold_m, parent=root, bevel=0.018)
    c3d.make_rounded_box("ClaspBase", (0.14, 0.08, 0.15), (0, -0.28, 0.31), gold_m, parent=root, bevel=0.025)

    # Sparkling gem pile nestled inside base
    for i in range(6):
        ang = (i / 6) * math.pi * 2.0
        c3d.make_sphere(f"Gem_{i}", 0.09, (math.cos(ang) * 0.18, math.sin(ang) * 0.11, 0.36), gems[i % len(gems)], parent=root, segments=8, rings=6)
    c3d.make_sphere("GemCenter", 0.11, (0, 0, 0.40), gold_m, parent=root, segments=8, rings=6)

    # Hinged Lid pivot at back-top edge (y = +0.27, z = 0.36) — crisp flat end-caps (no bulging sphere shading!)
    lid = c3d.make_empty("Lid", (0, 0.27, 0.36), parent=root)
    lid_dome = c3d.make_cylinder("LidDome", 0.270, 0.764, (0, -0.27, 0.008), wood_m, parent=lid, verts=28, rot=(0, math.pi * 0.5, 0), scale=(0.75, 1.0, 1.0))
    for poly in lid_dome.data.polygons:
        if abs(poly.normal.z) > 0.8:
            poly.use_smooth = False
    for sx in (-0.31, 0.31):
        st = c3d.make_cylinder(f"LidStrap_{sx}", 0.282, 0.076, (sx, -0.27, 0.008), gold_m, parent=lid, verts=28, rot=(0, math.pi * 0.5, 0), scale=(0.76, 1.0, 1.0))
        for poly in st.data.polygons:
            if abs(poly.normal.z) > 0.8:
                poly.use_smooth = False
    # Decorative gold end-cap trim bosses so chest ends look handcrafted from side views!
    for side in (-1, 1):
        end_boss = c3d.make_cylinder(f"LidEndTrim_{side}", 0.195, 0.024, (side * 0.382, -0.27, 0.015), gold_m, parent=lid, verts=24, rot=(0, math.pi * 0.5, 0), scale=(0.72, 1.0, 1.0))
        for poly in end_boss.data.polygons:
            if abs(poly.normal.z) > 0.8:
                poly.use_smooth = False
        c3d.make_sphere(f"LidEndGem_{side}", 0.048, (side * 0.396, -0.27, 0.022), gems[0], parent=lid, segments=10, rings=8, scale=(0.45, 1.0, 1.0))
    c3d.make_rounded_box("LidClasp", (0.12, 0.06, 0.10), (0, -0.546, -0.02), dark_m, parent=lid, bevel=0.015)

    c3d.export_unity_fbx("chest_3d.fbx")


def build_tree_blossom():
    c3d.reset_scene()
    bark_m = c3d.make_mat("Bark", c3d.hex_rgba("#9A6A52"), roughness=0.88)
    blos_l = c3d.make_mat("BlossomLt", c3d.hex_rgba("#FFC0DF"), roughness=0.72)
    blos_d = c3d.make_mat("BlossomDk", c3d.hex_rgba("#FF8EC5"), roughness=0.68)

    root = c3d.make_empty("Root", (0, 0, 0))
    pts = [(0, 0, 0.0), (0.04, -0.03, 0.35), (-0.05, 0.02, 0.75), (0.0, 0.0, 1.08)]
    rads = [0.22, 0.145, 0.115, 0.09]
    c3d.make_tube("Trunk", pts, rads, bark_m, parent=root, segs=12)

    puffs = [
        ((0, 0, 1.32), 0.44, blos_l),
        ((-0.34, 0.10, 1.18), 0.33, blos_d),
        ((0.35, -0.08, 1.20), 0.35, blos_l),
        ((0.08, 0.30, 1.16), 0.31, blos_d),
        ((-0.12, -0.28, 1.19), 0.30, blos_l),
        ((0.05, 0.0, 1.56), 0.31, blos_d),
    ]
    for i, (loc, r, m) in enumerate(puffs):
        c3d.make_sphere(f"Canopy_{i}", r, loc, m, parent=root, segments=16, rings=12)

    c3d.export_unity_fbx("prop_tree_blossom.fbx")


def build_tree_oak():
    c3d.reset_scene()
    bark_m = c3d.make_mat("Bark", c3d.hex_rgba("#8C5D46"), roughness=0.88)
    leaf_a = c3d.make_mat("LeafLight", c3d.hex_rgba("#86DC75"), roughness=0.72)
    leaf_b = c3d.make_mat("LeafDeep", c3d.hex_rgba("#52B864"), roughness=0.76)
    pink_m = c3d.make_mat("TinyBlossom", c3d.hex_rgba("#FF8EC5"), roughness=0.55)

    root = c3d.make_empty("Root", (0, 0, 0))
    c3d.make_tube("Trunk", [(0, 0, 0), (0, 0, 0.45), (0.04, 0, 0.95)], [0.24, 0.15, 0.11], bark_m, parent=root, segs=12)
    for i, (loc, r, m) in enumerate([
        ((0, 0, 1.28), 0.48, leaf_a),
        ((-0.34, 0.12, 1.14), 0.33, leaf_b),
        ((0.36, -0.08, 1.15), 0.35, leaf_b),
        ((0.06, 0.32, 1.14), 0.30, leaf_a),
        ((0.0, -0.26, 1.16), 0.31, leaf_b),
        ((0, 0, 1.56), 0.28, leaf_a),
    ]):
        c3d.make_sphere(f"Leaf_{i}", r, loc, m, parent=root, segments=16, rings=12)
    # Clean smooth oak canopy (removed tiny clipping pink bud spheres!)

    c3d.export_unity_fbx("prop_tree_oak_lush.fbx")


def build_tree_pine():
    c3d.reset_scene()
    bark_m = c3d.make_mat("Bark", c3d.hex_rgba("#8A5B44"), roughness=0.88)
    pine_a = c3d.make_mat("PineA", c3d.hex_rgba("#4EB88A"), roughness=0.72)
    pine_b = c3d.make_mat("PineB", c3d.hex_rgba("#76CFA8"), roughness=0.68)
    tip_m = c3d.make_mat("PineSnow", c3d.hex_rgba("#FFF5FA"), roughness=0.55)

    root = c3d.make_empty("Root", (0, 0, 0))
    c3d.make_cylinder("Trunk", 0.13, 0.46, (0, 0, 0.23), bark_m, parent=root, verts=12)
    c3d.make_cone("Tier1", 0.56, 0.18, 0.62, (0, 0, 0.66), pine_a, parent=root, verts=18)
    c3d.make_cone("Tier2", 0.44, 0.14, 0.56, (0, 0, 1.06), pine_b, parent=root, verts=18)
    c3d.make_cone("Tier3", 0.30, 0.04, 0.48, (0, 0, 1.44), pine_a, parent=root, verts=18)
    c3d.make_sphere("TipCap", 0.08, (0, 0, 1.66), tip_m, parent=root, segments=12, rings=8)

    c3d.export_unity_fbx("prop_tree_pine.fbx")


def build_fountain():
    c3d.reset_scene()
    marble_m = c3d.make_mat("MarbleCream", c3d.hex_rgba("#FFF4F9"), roughness=0.35)
    trim_m = c3d.make_mat("RoseTrim", c3d.hex_rgba("#FFB0D6"), roughness=0.40)
    water_m = c3d.make_mat("FountainWater", c3d.hex_rgba("#6AD7FA"), roughness=0.14, emission_rgba=c3d.hex_rgba("#4DC5F5"), emission_strength=0.22)
    gold_m = c3d.make_mat("Gold", c3d.hex_rgba("#FFD166"), roughness=0.25, metallic=0.6)

    root = c3d.make_empty("Root", (0, 0, 0))
    c3d.make_lathe("BasinLow", [(0.44, 0.0), (0.56, 0.12), (0.62, 0.28), (0.54, 0.28), (0.48, 0.14), (0.14, 0.14)], 24, (0, 0, 0), marble_m, parent=root)
    c3d.make_cylinder("WaterPoolLow", 0.50, 0.06, (0, 0, 0.22), water_m, parent=root, verts=22)
    c3d.make_torus("RimLow", 0.58, 0.048, (0, 0, 0.28), trim_m, parent=root)
    c3d.make_cylinder("Pillar", 0.12, 0.56, (0, 0, 0.44), marble_m, parent=root, verts=16)
    c3d.make_lathe("BasinMid", [(0.12, 0.62), (0.35, 0.72), (0.38, 0.80), (0.31, 0.80), (0.10, 0.72)], 20, (0, 0, 0), marble_m, parent=root)
    c3d.make_cylinder("WaterPoolMid", 0.32, 0.045, (0, 0, 0.76), water_m, parent=root, verts=18)
    c3d.make_sphere("Finial", 0.11, (0, 0, 0.96), gold_m, parent=root, segments=14, rings=10)
    c3d.make_cone("Plume", 0.04, 0.12, 0.28, (0, 0, 1.14), water_m, parent=root, verts=12)

    c3d.export_unity_fbx("prop_decor_fountain.fbx")


def build_rose_arch():
    c3d.reset_scene()
    arch_m = c3d.make_mat("ArchCream", c3d.hex_rgba("#FFF4FA"), roughness=0.42)
    vine_m = c3d.make_mat("VineGreen", c3d.hex_rgba("#58BD6E"), roughness=0.72)
    rose_a = c3d.make_mat("RoseA", c3d.hex_rgba("#FF6BB4"), roughness=0.48)
    rose_b = c3d.make_mat("RoseB", c3d.hex_rgba("#FFB0D8"), roughness=0.48)

    root = c3d.make_empty("Root", (0, 0, 0))
    pts = []
    for i in range(17):
        t = i / 16.0
        a = math.pi * t
        x = -math.cos(a) * 0.72
        z = 0.72 + math.sin(a) * 0.72
        pts.append((x, 0, z))
    full_pts = [(-0.72, 0, 0.0)] + pts + [(0.72, 0, 0.0)]
    c3d.make_tube("ArchFrame", full_pts, 0.075, arch_m, parent=root, segs=12)

    # Lush foliage & pink roses wrapped along arch
    for i in range(1, len(full_pts) - 1):
        p = full_pts[i]
        c3d.make_sphere(f"Vine_{i}", 0.11, (p[0], 0.04 * (1 if i % 2 == 0 else -1), p[2]), vine_m, parent=root, segments=10, rings=8)
        if i % 2 == 0:
            c3d.make_sphere(f"ArchRose_{i}", 0.088, (p[0], -0.07, p[2] + 0.04), rose_a if (i // 2) % 2 == 0 else rose_b, parent=root, segments=10, rings=8)

    c3d.export_unity_fbx("prop_decor_rose_arch.fbx")


def build_lantern():
    c3d.reset_scene()
    gold_m = c3d.make_mat("GoldPost", c3d.hex_rgba("#EBB852"), roughness=0.30, metallic=0.65)
    glow_m = c3d.make_mat("LanternGlow", c3d.hex_rgba("#FFF0A6"), roughness=0.2, emission_rgba=c3d.hex_rgba("#FFD666"), emission_strength=2.2)

    root = c3d.make_empty("Root", (0, 0, 0))
    c3d.make_cylinder("Base", 0.14, 0.10, (0, 0, 0.05), gold_m, parent=root, verts=14)
    pts = [(0, 0, 0.08), (0, 0, 0.88), (0.04, 0, 1.04), (0.16, 0, 1.12), (0.24, 0, 1.02)]
    c3d.make_tube("Post", pts, 0.036, gold_m, parent=root, segs=10)
    c3d.make_cone("LampRoof", 0.15, 0.02, 0.11, (0.24, 0, 0.96), gold_m, parent=root, verts=12)
    c3d.make_sphere("LampCrystal", 0.105, (0.24, 0, 0.83), glow_m, parent=root, segments=12, rings=10, scale=(0.88, 0.88, 1.25))
    c3d.make_cylinder("LampCup", 0.075, 0.04, (0.24, 0, 0.72), gold_m, parent=root, verts=12)

    c3d.export_unity_fbx("prop_decor_lantern.fbx")


def build_mushrooms():
    c3d.reset_scene()
    cap_m = c3d.make_mat("MushroomCap", roughness=0.48, tex_name="tex_mushroom_cap.png")
    stem_m = c3d.make_mat("MushStem", c3d.hex_rgba("#FFF2E6"), roughness=0.68)

    root = c3d.make_empty("Root", (0, 0, 0))
    specs = [
        ((0.0, 0.0, 0.0), 0.24, 0.34),
        ((-0.24, -0.10, 0.0), 0.17, 0.24),
        ((0.23, 0.08, 0.0), 0.15, 0.20),
    ]
    for i, ((ox, oy, oz), cr, sh) in enumerate(specs):
        c3d.make_cylinder(f"Stem_{i}", cr * 0.36, sh, (ox, oy, oz + sh * 0.5), stem_m, parent=root, verts=14)
        cap = c3d.make_sphere(f"Cap_{i}", cr, (ox, oy, oz + sh), cap_m, parent=root, segments=18, rings=12, scale=(1.1, 1.1, 0.68))
        c3d.project_box_uv(cap, scale=1.8)

    c3d.export_unity_fbx("prop_prop_mushroom_cluster.fbx")


def build_rainbow_arc():
    c3d.reset_scene()
    cols = ["#FF85C0", "#FFBE76", "#FFE66D", "#8BE69B", "#7CDFFF", "#C89BFF"]
    cloud_m = c3d.make_mat("Cloud", c3d.hex_rgba("#FFF8FC"), roughness=0.75)

    root = c3d.make_empty("Root", (0, 0, 0))
    for ci, hx in enumerate(cols):
        m = c3d.make_mat(f"RB_{ci}", c3d.hex_rgba(hx), roughness=0.45, emission_rgba=c3d.hex_rgba(hx), emission_strength=0.28)
        r = 1.65 - ci * 0.105
        pts = [(-math.cos(math.pi * (i / 20.0)) * r, 0, 0.15 + math.sin(math.pi * (i / 20.0)) * r) for i in range(21)]
        c3d.make_tube(f"Band_{ci}", pts, 0.056, m, parent=root, segs=10)

    for side in (-1, 1):
        cx = side * 1.40
        c3d.make_sphere(f"CloudA_{side}", 0.34, (cx, 0, 0.24), cloud_m, parent=root, segments=14, rings=10, scale=(1.3, 0.9, 0.85))
        c3d.make_sphere(f"CloudB_{side}", 0.26, (cx + side * 0.22, 0.05, 0.16), cloud_m, parent=root, segments=12, rings=8)

    c3d.export_unity_fbx("prop_magic_rainbow_arc.fbx")


def build_swing():
    c3d.reset_scene()
    wood_m = c3d.make_mat("SwingWood", c3d.hex_rgba("#F7D4E5"), roughness=0.58)
    gold_m = c3d.make_mat("SwingRope", c3d.hex_rgba("#FFD166"), roughness=0.45)
    seat_m = c3d.make_mat("SwingSeat", c3d.hex_rgba("#FF82BE"), roughness=0.45)
    vine_m = c3d.make_mat("SwingVine", c3d.hex_rgba("#6BC77E"), roughness=0.7)

    root = c3d.make_empty("Root", (0, 0, 0))
    for side in (-1, 1):
        x = side * 0.56
        c3d.make_tube(f"LegF_{side}", [(x, -0.34, 0), (x, 0, 1.38)], 0.052, wood_m, parent=root, segs=10)
        c3d.make_tube(f"LegB_{side}", [(x, 0.34, 0), (x, 0, 1.38)], 0.052, wood_m, parent=root, segs=10)
    c3d.make_cylinder("TopBar", 0.056, 1.30, (0, 0, 1.38), wood_m, parent=root, verts=12, rot=(0, math.pi * 0.5, 0))
    for i in range(5):
        c3d.make_sphere(f"Garland_{i}", 0.08, (-0.40 + i * 0.20, -0.05, 1.44), vine_m if i % 2 == 0 else seat_m, parent=root, segments=10, rings=8)

    # Articulated hanging seat pivot at top bar (0, 0, 1.38)
    seat = c3d.make_empty("Seat", (0, 0, 1.38), parent=root)
    c3d.make_cylinder("RopeL", 0.016, 0.96, (-0.25, 0, -0.48), gold_m, parent=seat, verts=8)
    c3d.make_cylinder("RopeR", 0.016, 0.96, (0.25, 0, -0.48), gold_m, parent=seat, verts=8)
    c3d.make_rounded_box("Board", (0.58, 0.24, 0.055), (0, 0, -0.96), seat_m, parent=seat, bevel=0.018)

    c3d.export_unity_fbx("prop_magic_swing.fbx")


def build_picnic():
    c3d.reset_scene()
    blanket_m = c3d.make_mat("PicnicGingham", roughness=0.78, tex_name="tex_picnic_gingham.png")
    wicker_m = c3d.make_mat("Wicker", c3d.hex_rgba("#D8A068"), roughness=0.75)
    tea_m = c3d.make_mat("TeapotPink", c3d.hex_rgba("#FF95CC"), roughness=0.28)
    cake_m = c3d.make_mat("CupcakeBase", c3d.hex_rgba("#F2C49A"), roughness=0.7)
    frost_m = c3d.make_mat("CupcakeFrost", c3d.hex_rgba("#FFE5F4"), roughness=0.42)
    berry_m = c3d.make_mat("Strawberry", c3d.hex_rgba("#FF4F7A"), roughness=0.38)

    root = c3d.make_empty("Root", (0, 0, 0))
    b = c3d.make_rounded_box("Blanket", (1.05, 0.92, 0.032), (0, 0, 0.016), blanket_m, parent=root, bevel=0.012)
    c3d.project_box_uv(b, scale=1.2)
    c3d.make_rounded_box("Basket", (0.36, 0.24, 0.20), (-0.22, 0.16, 0.13), wicker_m, parent=root, bevel=0.03)
    c3d.make_torus("BasketHandle", 0.13, 0.022, (-0.22, 0.16, 0.24), wicker_m, parent=root, rot=(math.pi * 0.5, 0, 0))
    c3d.make_sphere("Teapot", 0.11, (0.20, 0.06, 0.12), tea_m, parent=root, segments=14, rings=10, scale=(1.05, 1.05, 0.85))
    c3d.make_sphere("TeapotLid", 0.045, (0.20, 0.06, 0.22), frost_m, parent=root, segments=10, rings=8)
    for i, (cx, cy) in enumerate([(0.06, -0.22), (-0.22, -0.20)]):
        c3d.make_cylinder(f"Cup_{i}", 0.062, 0.075, (cx, cy, 0.07), cake_m, parent=root, verts=12)
        c3d.make_sphere(f"Frost_{i}", 0.068, (cx, cy, 0.115), frost_m, parent=root, segments=12, rings=8, scale=(1.0, 1.0, 0.72))
        c3d.make_sphere(f"Berry_{i}", 0.026, (cx, cy, 0.17), berry_m, parent=root, segments=8, rings=6)

    c3d.export_unity_fbx("prop_magic_picnic.fbx")


if __name__ == "__main__":
    build_rose()
    build_chest()
    build_tree_blossom()
    build_tree_oak()
    build_tree_pine()
    build_fountain()
    build_rose_arch()
    build_lantern()
    build_mushrooms()
    build_rainbow_arc()
    build_swing()
    build_picnic()
    print("[gen_props] Done.")
