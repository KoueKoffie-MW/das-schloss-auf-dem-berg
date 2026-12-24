"""
Generates high-detail Nintendo/Pixar-style 3D toybox Ansunet (with 6 detailed pleated 3D outfits)
and Hobbi (seamless real zebra-hide recolored pink & sky-blue bunny).
Run via: blender --background --python Tools/BlenderGen/gen_characters.py
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import common_3d as c3d


def _add_sneaker(name_prefix, leg_parent, shoe_m, sole_m, lace_m, side_sign):
    """Cute rounded 3D toddler sneaker with midsole, pink outsole, tongue, and laces."""
    c3d.make_sphere(f"{name_prefix}_Upper", 0.095, (0, -0.042, -0.395), shoe_m, parent=leg_parent, segments=18, rings=12, scale=(0.96, 1.40, 0.72))
    c3d.make_sphere(f"{name_prefix}_ToeCap", 0.088, (0, -0.105, -0.405), shoe_m, parent=leg_parent, segments=14, rings=10, scale=(0.95, 0.85, 0.58))
    c3d.make_sphere(f"{name_prefix}_Sole", 0.098, (0, -0.044, -0.435), sole_m, parent=leg_parent, segments=16, rings=8, scale=(1.0, 1.42, 0.30))
    c3d.make_cylinder(f"{name_prefix}_Cuff", 0.080, 0.055, (0, 0.004, -0.35), sole_m, parent=leg_parent, verts=16)
    c3d.make_rounded_box(f"{name_prefix}_Tongue", (0.068, 0.032, 0.062), (0, -0.072, -0.345), shoe_m, parent=leg_parent, rot=(0.45, 0, 0), bevel=0.012, segs=2)
    # Two cute pink shoelace bars
    for li, (ly, lz) in enumerate([(-0.088, -0.358), (-0.112, -0.376)]):
        c3d.make_rounded_box(f"{name_prefix}_Lace_{li}", (0.076, 0.018, 0.016), (0, ly, lz), lace_m, parent=leg_parent, bevel=0.006, segs=2)


def _add_contoured_hairclip(parent, clip_m, gold_m):
    """Detailed 3D pink snap hairclip with realistic raised bezel & inner slot resting on bangs."""
    clip_grp = c3d.make_empty("PinkHairClipPivot", (0.165, -0.285, 0.425), parent=parent)
    clip_grp.rotation_euler = (0.18, 0.14, -0.34)
    # Outer glossy pink snap clip body
    c3d.make_torus("HairClipFrame", 0.050, 0.016, (0, 0, 0), clip_m, parent=clip_grp, rot=(math.pi * 0.5, 0, 0), scale=(1.45, 0.62, 0.68), maj_seg=20, min_seg=10)
    # Inner metallic snap tongue
    c3d.make_rounded_box("HairClipPin", (0.088, 0.012, 0.016), (-0.005, -0.004, 0), gold_m, parent=clip_grp, bevel=0.004, segs=2)


def build_ansunet():
    c3d.reset_scene()

    skin_m = c3d.make_mat("Skin", c3d.hex_rgba("#FCE0D0"), roughness=0.64)
    face_m = c3d.make_mat("AnsunetFace", roughness=0.60, tex_name="tex_ansunet_face.png")
    hair_m = c3d.make_mat("AnsunetHair", roughness=0.52, tex_name="tex_ansunet_hair.png")
    clip_m = c3d.make_mat("HairClipPink", c3d.hex_rgba("#FF6EB2"), roughness=0.22)
    shirt_m = c3d.make_mat("AnsunetShirt", roughness=0.68, tex_name="tex_ansunet_shirt.png")
    shirt_solid_m = c3d.make_mat("AnsunetShirtSolid", roughness=0.68, tex_name="tex_ansunet_shirt_solid.png")
    sleeve_sim_m = c3d.make_mat("AnsunetSleeveSim", roughness=0.68, tex_name="tex_ansunet_sleeve.png")
    pants_m = c3d.make_mat("AnsunetPants", roughness=0.72, tex_name="tex_ansunet_pants.png")
    shoe_m = c3d.make_mat("ShoeWhite", c3d.hex_rgba("#FFF9FB"), roughness=0.40)
    sole_m = c3d.make_mat("SolePink", c3d.hex_rgba("#FF8EC3"), roughness=0.48)
    gold_m = c3d.make_mat("Gold", c3d.hex_rgba("#FFD166"), roughness=0.20, metallic=0.72, emission_rgba=c3d.hex_rgba("#FFAA22"), emission_strength=0.45)
    pink_lt = c3d.make_mat("PinkLight", c3d.hex_rgba("#FFB0D8"), roughness=0.52)
    pink_mid = c3d.make_mat("PinkMid", c3d.hex_rgba("#FF68B0"), roughness=0.46)
    pink_deep = c3d.make_mat("PinkDeep", c3d.hex_rgba("#E02F82"), roughness=0.42)
    lav_m = c3d.make_mat("Lavender", c3d.hex_rgba("#C89EFF"), roughness=0.48)
    sky_m = c3d.make_mat("SkyBlue", c3d.hex_rgba("#7BD8FF"), roughness=0.48)
    wing_m = c3d.make_mat("FairyWing", c3d.hex_rgba("#FFE5F6"), roughness=0.24, emission_rgba=c3d.hex_rgba("#FFC4EA"), emission_strength=0.65)
    star_dress_m = c3d.make_mat("StarlightDress", roughness=0.44, tex_name="tex_starlight_dress.png")
    cream_m = c3d.make_mat("Cream", c3d.hex_rgba("#FFF7FC"), roughness=0.50)

    root = c3d.make_empty("Root", (0, 0, 0))
    torso = c3d.make_empty("Torso", (0, 0, 0.46), parent=root)

    # --- Detailed Toddler Head & Seamless Bob Hair ---
    head = c3d.make_empty("Head", (0, 0, 0.42), parent=torso)
    head_ball = c3d.make_sphere("HeadMesh", 0.288, (0, 0, 0.265), face_m, parent=head, segments=32, rings=24, scale=(1.04, 0.96, 0.98))
    c3d.project_front_uv(head_ball, (-0.275, 0.275), (-0.265, 0.265))
    # Tiny sculpted 3D toddler button nose
    c3d.make_sphere("Nose3D", 0.030, (0, -0.272, 0.232), skin_m, parent=head, segments=14, rings=10, scale=(1.15, 0.95, 0.85))
    # Cute ears + neck
    c3d.make_sphere("EarL", 0.056, (-0.292, 0.0, 0.235), skin_m, parent=head, segments=14, rings=10, scale=(0.62, 0.88, 1.0))
    c3d.make_sphere("EarR", 0.056, (0.292, 0.0, 0.235), skin_m, parent=head, segments=14, rings=10, scale=(0.62, 0.88, 1.0))
    c3d.make_cylinder("Neck", 0.088, 0.16, (0, 0, 0.03), skin_m, parent=head, verts=20)

    # Smooth continuous sculpted bob hair helmet (BACK-ONLY arc so front face stays 100% open!)
    hair_cap = c3d.make_sphere("HairCap", 0.300, (0, 0.055, 0.315), hair_m, parent=head, segments=32, rings=22, scale=(1.04, 1.00, 0.92))
    c3d.project_spherical_uv(hair_cap, 2.0, 1.0)
    import bmesh
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    prof = [(0.26, 0.03), (0.305, 0.11), (0.312, 0.24), (0.298, 0.36), (0.245, 0.46)]
    n_seg = 22
    ang_start = -0.18  # just forward of right ear (+X)
    ang_end = math.pi + 0.18  # around back (+Y) to left ear (-X)
    rings = []
    for pi, (r, z) in enumerate(prof):
        ring = []
        for si in range(n_seg + 1):
            t = si / n_seg
            a = ang_start + (ang_end - ang_start) * t
            ring.append(bm.verts.new((math.cos(a) * r, math.sin(a) * r + 0.04, z)))
        rings.append(ring)
    for pi in range(len(prof) - 1):
        v0, v1 = pi / (len(prof) - 1), (pi + 1) / (len(prof) - 1)
        for si in range(n_seg):
            u0, u1 = si / n_seg, (si + 1) / n_seg
            f = bm.faces.new((rings[pi][si], rings[pi][si + 1], rings[pi + 1][si + 1], rings[pi + 1][si]))
            f.smooth = True
            f.loops[0][uv_layer].uv = (u0 * 2.0, v0)
            f.loops[1][uv_layer].uv = (u1 * 2.0, v0)
            f.loops[2][uv_layer].uv = (u1 * 2.0, v1)
            f.loops[3][uv_layer].uv = (u0 * 2.0, v1)
    mesh = c3d.bpy.data.meshes.new("HairBobBack")
    bm.to_mesh(mesh)
    bm.free()
    hair_back = c3d.bpy.data.objects.new("HairBobBack", mesh)
    c3d.bpy.context.collection.objects.link(hair_back)
    hair_back.data.materials.clear()
    hair_back.data.materials.append(hair_m)
    hair_back.parent = head
    hb_fill = c3d.make_sphere("HairBackSolidFill", 0.25, (0, 0.14, 0.18), hair_m, parent=head, segments=20, rings=14, scale=(1.02, 0.65, 0.90))
    c3d.project_spherical_uv(hb_fill, 2.0, 1.0)
    # Gently tucked cheek-framing bob side locks (sleek, hugging the skull!)
    for side in (-1, 1):
        pts = [(side * 0.245, 0.01, 0.41), (side * 0.275, 0.00, 0.27), (side * 0.268, -0.01, 0.15), (side * 0.225, -0.02, 0.07)]
        lk = c3d.make_tube(f"HairLock_{side}", pts, [0.068, 0.078, 0.072, 0.048], hair_m, parent=head, segs=14)
        c3d.project_spherical_uv(lk, 1.5, 1.0)
    # Sleek curved forehead fringe sitting CLEANLY ABOVE eyebrows & eyes!
    bang_pts = [(-0.22, -0.14, 0.43), (-0.11, -0.21, 0.455), (0.0, -0.23, 0.462), (0.11, -0.21, 0.455), (0.22, -0.14, 0.43)]
    bangs = c3d.make_tube("HairFringe", bang_pts, [0.052, 0.062, 0.064, 0.062, 0.052], hair_m, parent=head, segs=14)
    c3d.project_spherical_uv(bangs, 1.5, 1.0)
    # Smooth soft crown volume (blends into HairCap!)
    hair_top = c3d.make_sphere("HairTop", 0.265, (0, 0.04, 0.48), hair_m, parent=head, segments=24, rings=16, scale=(1.05, 1.02, 0.40))
    c3d.project_spherical_uv(hair_top, 2.0, 1.0)
    # Contoured 3D pink snap hairclip resting right on her fringe!
    _add_contoured_hairclip(head, clip_m, gold_m)

    # --- Articulated Arms with Cute Hands & Thumbs ---
    arm_l = c3d.make_empty("ArmL", (-0.235, 0, 0.34), parent=torso)
    c3d.make_tube("ArmL_Mesh", [(0, 0, 0), (-0.032, 0, -0.13), (-0.056, -0.01, -0.25)], [0.060, 0.054, 0.048], skin_m, parent=arm_l, segs=14)
    c3d.make_sphere("HandL", 0.058, (-0.06, -0.015, -0.28), skin_m, parent=arm_l, segments=14, rings=10, scale=(0.95, 0.88, 1.08))
    c3d.make_sphere("ThumbL", 0.026, (-0.02, -0.045, -0.275), skin_m, parent=arm_l, segments=10, rings=8)

    arm_r = c3d.make_empty("ArmR", (0.235, 0, 0.34), parent=torso)
    c3d.make_tube("ArmR_Mesh", [(0, 0, 0), (0.032, 0, -0.13), (0.056, -0.01, -0.25)], [0.060, 0.054, 0.048], skin_m, parent=arm_r, segs=14)
    c3d.make_sphere("HandR", 0.058, (0.06, -0.015, -0.28), skin_m, parent=arm_r, segments=14, rings=10, scale=(0.95, 0.88, 1.08))
    c3d.make_sphere("ThumbR", 0.026, (0.02, -0.045, -0.275), skin_m, parent=arm_r, segments=10, rings=8)

    # --- Articulated Legs with Detailed Sneakers ---
    leg_l = c3d.make_empty("LegL", (-0.11, 0, 0.46), parent=root)
    c3d.make_cylinder("LegL_Skin", 0.072, 0.34, (0, 0, -0.20), skin_m, parent=leg_l, verts=16)
    pant_l = c3d.make_cylinder("PantL", 0.084, 0.35, (0, 0, -0.19), pants_m, parent=leg_l, verts=20)
    c3d.project_box_uv(pant_l, scale=1.9)
    _add_sneaker("ShoeL", leg_l, shoe_m, sole_m, pink_mid, -1)

    leg_r = c3d.make_empty("LegR", (0.11, 0, 0.46), parent=root)
    c3d.make_cylinder("LegR_Skin", 0.072, 0.34, (0, 0, -0.20), skin_m, parent=leg_r, verts=16)
    pant_r = c3d.make_cylinder("PantR", 0.084, 0.35, (0, 0, -0.19), pants_m, parent=leg_r, verts=20)
    c3d.project_box_uv(pant_r, scale=1.9)
    _add_sneaker("ShoeR", leg_r, shoe_m, sole_m, pink_mid, 1)

    # --- 6 Detailed Swappable 3D Outfits ---

    # 1. Starter: Seamless coral-red "Ansunet" MATLAB shirt + Simscape sleeve patch!
    o_start = c3d.make_empty("Outfit_starter", (0, 0, 0), parent=torso)
    shirt_body = c3d.make_lathe(
        "ShirtBody",
        [(0.215, -0.02), (0.228, 0.08), (0.220, 0.22), (0.208, 0.34), (0.125, 0.415)],
        32, (0, 0, 0), shirt_m, parent=o_start, cap_ends=True
    )
    shirt_body.scale = (1.03, 0.88, 1.0)
    c3d.project_front_uv(shirt_body, (-0.215, 0.215), (0.00, 0.39))
    c3d.make_torus("ShirtCollar", 0.118, 0.022, (0, 0, 0.405), shirt_solid_m, parent=o_start)
    c3d.make_torus("ShirtHem", 0.218, 0.026, (0, 0, -0.015), shirt_solid_m, parent=o_start, scale=(1.03, 0.88, 1.0))
    # Contoured sleeves using exact matching coral-red texture (zero color mismatch!)
    c3d.make_sphere("ShirtSleeveCapL", 0.088, (-0.21, 0, 0.34), shirt_solid_m, parent=o_start, segments=14, rings=10)
    c3d.make_sphere("ShirtSleeveCapR", 0.088, (0.21, 0, 0.34), shirt_solid_m, parent=o_start, segments=14, rings=10)
    c3d.make_tube("ShirtSleeveL", [(-0.19, 0, 0.34), (-0.25, 0, 0.30), (-0.275, 0, 0.22)], [0.088, 0.080, 0.072], shirt_solid_m, parent=o_start, segs=16)
    sl_r = c3d.make_tube("ShirtSleeveR", [(0.19, 0, 0.34), (0.25, 0, 0.30), (0.275, 0, 0.22)], [0.088, 0.080, 0.072], sleeve_sim_m, parent=o_start, segs=16)
    c3d.project_front_uv(sl_r, (0.20, 0.34), (0.21, 0.35))

    # 2. Rose Sundress (pleated skirt + rose waist sash + sculpted roses + hair bow!)
    o_rose = c3d.make_empty("Outfit_rose_sundress", (0, 0, 0), parent=torso)
    c3d.make_pleated_skirt("RoseSkirt", [(0.40, -0.22), (0.35, -0.10), (0.26, 0.04), (0.195, 0.14)], 36, 10, 0.032, (0, 0, 0), pink_lt, parent=o_rose, scallop_amp=0.018)
    c3d.make_lathe("RoseBodice", [(0.195, 0.12), (0.210, 0.27), (0.180, 0.39)], 24, (0, 0, 0), pink_lt, parent=o_rose)
    c3d.make_torus("RoseSash", 0.208, 0.032, (0, 0, 0.125), pink_deep, parent=o_rose)
    c3d.make_sphere("RoseBackBowL", 0.085, (-0.07, 0.23, 0.12), pink_deep, parent=o_rose, segments=12, rings=8, scale=(1.2, 0.55, 0.85))
    c3d.make_sphere("RoseBackBowR", 0.085, (0.07, 0.23, 0.12), pink_deep, parent=o_rose, segments=12, rings=8, scale=(1.2, 0.55, 0.85))
    for i in range(8):
        a = (i / 8) * math.pi * 2.0
        c3d.make_sphere(f"HemRose_{i}", 0.052, (math.cos(a) * 0.36, math.sin(a) * 0.36, -0.17), pink_mid if i % 2 == 0 else pink_deep, parent=o_rose, segments=12, rings=8)
    c3d.make_sphere("RoseHeadBowL", 0.075, (-0.07, -0.18, 0.90), pink_deep, parent=o_rose, segments=12, rings=8, scale=(1.2, 0.55, 0.8))
    c3d.make_sphere("RoseHeadBowR", 0.075, (0.07, -0.18, 0.90), pink_deep, parent=o_rose, segments=12, rings=8, scale=(1.2, 0.55, 0.8))

    # 3. Fairy Tutu (double ruffled pleated tutu + glowing veined fairy wings + tiara!)
    o_fairy = c3d.make_empty("Outfit_fairy_tutu", (0, 0, 0), parent=torso)
    c3d.make_lathe("FairyBodice", [(0.195, 0.09), (0.208, 0.26), (0.180, 0.39)], 24, (0, 0, 0), pink_mid, parent=o_fairy)
    c3d.make_pleated_skirt("FairyTutuTop", [(0.44, -0.05), (0.35, 0.04), (0.20, 0.11)], 40, 14, 0.042, (0, 0, 0), pink_lt, parent=o_fairy, scallop_amp=0.020)
    c3d.make_pleated_skirt("FairyTutuLow", [(0.42, -0.13), (0.31, -0.02), (0.20, 0.08)], 40, 12, 0.038, (0, 0, 0), lav_m, parent=o_fairy, scallop_amp=0.018)
    for side in (-1, 1):
        c3d.make_sphere(f"FairyWingU_{side}", 0.24, (side * 0.28, 0.25, 0.34), wing_m, parent=o_fairy, segments=16, rings=10, scale=(1.38, 0.14, 0.84), rot=(0, -side * 0.18, side * 0.18))
        c3d.make_sphere(f"FairyWingL_{side}", 0.15, (side * 0.20, 0.25, 0.15), wing_m, parent=o_fairy, segments=14, rings=8, scale=(1.22, 0.13, 0.78))
    c3d.make_torus("FairyTiara", 0.185, 0.022, (0, -0.02, 0.90), gold_m, parent=o_fairy, rot=(0.24, 0, 0))
    c3d.make_cone("FairyTiaraGem", 0.042, 0.008, 0.11, (0, -0.19, 0.95), pink_lt, parent=o_fairy)

    # 4. Unicorn Gown (pleated lavender rainbow gown + golden spiral unicorn horn!)
    o_uni = c3d.make_empty("Outfit_unicorn_gown", (0, 0, 0), parent=torso)
    c3d.make_pleated_skirt("UniSkirt", [(0.46, -0.26), (0.39, -0.11), (0.27, 0.04), (0.198, 0.14)], 38, 12, 0.036, (0, 0, 0), lav_m, parent=o_uni, scallop_amp=0.020)
    c3d.make_lathe("UniBodice", [(0.198, 0.12), (0.212, 0.28), (0.185, 0.39)], 24, (0, 0, 0), cream_m, parent=o_uni)
    c3d.make_torus("UniBelt", 0.228, 0.034, (0, 0, 0.11), sky_m, parent=o_uni)
    c3d.make_torus("UniTrim", 0.45, 0.030, (0, 0, -0.25), pink_mid, parent=o_uni)
    c3d.make_torus("UniBand", 0.22, 0.022, (0, 0, 0.89), pink_lt, parent=o_uni, rot=(0.15, 0, 0))
    # Sculpted golden spiral horn
    horn_pts = [(0, -0.14 - i * 0.015, 0.93 + i * 0.048) for i in range(6)]
    c3d.make_tube("UniHorn", horn_pts, [0.052, 0.042, 0.034, 0.025, 0.016, 0.008], gold_m, parent=o_uni, segs=12)
    c3d.make_cone("UniEarL", 0.062, 0.012, 0.13, (-0.17, -0.04, 1.00), cream_m, parent=o_uni, rot=(0, -0.32, 0))
    c3d.make_cone("UniEarR", 0.062, 0.012, 0.13, (0.17, -0.04, 1.00), cream_m, parent=o_uni, rot=(0, 0.32, 0))

    # 5. Starlight Gown (pleated starry twilight gown + golden star crown!)
    o_star = c3d.make_empty("Outfit_starlight_gown", (0, 0, 0), parent=torso)
    c3d.make_pleated_skirt("StarSkirt", [(0.48, -0.28), (0.41, -0.11), (0.28, 0.05), (0.20, 0.15)], 40, 12, 0.038, (0, 0, 0), star_dress_m, parent=o_star, scallop_amp=0.018)
    c3d.make_lathe("StarBodice", [(0.20, 0.13), (0.214, 0.28), (0.186, 0.39)], 24, (0, 0, 0), star_dress_m, parent=o_star)
    c3d.make_torus("StarWaist", 0.224, 0.032, (0, 0, 0.115), gold_m, parent=o_star)
    c3d.make_torus("StarHem", 0.47, 0.026, (0, 0, -0.27), gold_m, parent=o_star)
    c3d.make_torus("StarTiara", 0.195, 0.022, (0, -0.02, 0.90), gold_m, parent=o_star, rot=(0.22, 0, 0))
    c3d.make_sphere("StarGem", 0.058, (0, -0.205, 0.96), gold_m, parent=o_star, segments=12, rings=8)

    # 6. Crown Gown (layered pleated royal magenta ballgown + golden lace trim + puff sleeves + jeweled crown!)
    o_crown = c3d.make_empty("Outfit_crown_gown", (0, 0, 0), parent=torso)
    c3d.make_pleated_skirt("CrownSkirtMain", [(0.52, -0.30), (0.45, -0.12), (0.30, 0.05), (0.205, 0.15)], 42, 14, 0.044, (0, 0, 0), pink_deep, parent=o_crown, scallop_amp=0.022)
    c3d.make_pleated_skirt("CrownPeplum", [(0.42, -0.04), (0.33, 0.06), (0.225, 0.14)], 36, 10, 0.026, (0, 0, 0), pink_lt, parent=o_crown, scallop_amp=0.016)
    c3d.make_lathe("CrownBodice", [(0.205, 0.13), (0.218, 0.28), (0.190, 0.39)], 28, (0, 0, 0), pink_deep, parent=o_crown)
    c3d.make_sphere("PuffL", 0.12, (-0.24, 0, 0.34), pink_mid, parent=o_crown, segments=16, rings=12)
    c3d.make_sphere("PuffR", 0.12, (0.24, 0, 0.34), pink_mid, parent=o_crown, segments=16, rings=12)
    c3d.make_torus("CrownBelt", 0.232, 0.036, (0, 0, 0.12), gold_m, parent=o_crown)
    c3d.make_torus("CrownHem", 0.51, 0.032, (0, 0, -0.29), gold_m, parent=o_crown)
    c3d.make_torus("CrownNeckTrim", 0.145, 0.020, (0, 0, 0.385), gold_m, parent=o_crown)
    # Detailed 5-point jeweled golden crown
    c3d.make_torus("RoyalCrownBase", 0.168, 0.030, (0, -0.01, 0.94), gold_m, parent=o_crown)
    for i in range(5):
        a = (i / 5) * math.pi * 2.0
        c3d.make_cone(f"CrownPt_{i}", 0.050, 0.010, 0.145, (math.cos(a) * 0.155, math.sin(a) * 0.155 - 0.01, 1.015), gold_m, parent=o_crown)
        c3d.make_sphere(f"CrownTip_{i}", 0.028, (math.cos(a) * 0.155, math.sin(a) * 0.155 - 0.01, 1.095), pink_lt, parent=o_crown, segments=12, rings=8)
        c3d.make_sphere(f"CrownJewel_{i}", 0.024, (math.cos(a) * 0.192, math.sin(a) * 0.192 - 0.01, 0.94), sky_m if i % 2 == 0 else pink_mid, parent=o_crown, segments=10, rings=8)

    c3d.export_unity_fbx("ansunet_3d.fbx")


def build_hobbi():
    """Plush 3D bunny Hobbi wrapped seamlessly in the recolored REAL pink-and-blue zebra skin!"""
    c3d.reset_scene()

    zebra_m = c3d.make_mat("HobbiZebra", roughness=0.72, tex_name="tex_hobbi_zebra.png")
    pink_in = c3d.make_mat("HobbiInnerEar", c3d.hex_rgba("#FF95CB"), roughness=0.66)
    nose_m = c3d.make_mat("HobbiNose", c3d.hex_rgba("#FF5BA3"), roughness=0.42)
    eye_m = c3d.make_mat("EyeDark", c3d.hex_rgba("#1A1424"), roughness=0.10)
    white_m = c3d.make_mat("FluffWhite", c3d.hex_rgba("#FFF9FC"), roughness=0.76)

    root = c3d.make_empty("Root", (0, 0, 0))
    body = c3d.make_empty("Body", (0, 0, 0.0), parent=root)

    # Plump organic plush torso & oversized cute head with SEAMLESS spherical UVs
    b_mesh = c3d.make_sphere("TorsoMesh", 0.245, (0, 0.02, 0.255), zebra_m, parent=body, segments=32, rings=24, scale=(1.02, 1.15, 0.96))
    c3d.project_spherical_uv(b_mesh, 1.35, 1.1)
    h_mesh = c3d.make_sphere("HeadMesh", 0.238, (0, -0.055, 0.515), zebra_m, parent=body, segments=32, rings=24, scale=(1.09, 1.0, 0.96))
    c3d.project_spherical_uv(h_mesh, 1.25, 1.0)
    # Soft plump cheek puffs blending seamlessly into muzzle
    for side in (-1, 1):
        chk = c3d.make_sphere(f"Haunch_{side}", 0.145, (side * 0.16, 0.12, 0.19), zebra_m, parent=body, segments=18, rings=14, scale=(0.88, 1.12, 0.95))
        c3d.project_spherical_uv(chk, 0.8, 0.8)

    # Shiny expressive bunny eyes with dual catchlights + rosy cheeks
    for side in (-1, 1):
        c3d.make_sphere(f"Eye_{side}", 0.046, (side * 0.112, -0.268, 0.535), eye_m, parent=body, segments=14, rings=12)
        c3d.make_sphere(f"EyeHiA_{side}", 0.017, (side * 0.096, -0.306, 0.556), white_m, parent=body, segments=10, rings=8)
        c3d.make_sphere(f"EyeHiB_{side}", 0.008, (side * 0.122, -0.304, 0.520), white_m, parent=body, segments=8, rings=6)
        c3d.make_sphere(f"Cheek_{side}", 0.048, (side * 0.162, -0.235, 0.462), pink_in, parent=body, segments=12, rings=8, scale=(1.25, 0.42, 0.72))

    # Cute sculpted pink button nose & tiny muzzle cushion
    c3d.make_sphere("Muzzle", 0.072, (0, -0.258, 0.462), white_m, parent=body, segments=16, rings=12, scale=(1.35, 0.72, 0.82))
    c3d.make_sphere("Nose", 0.036, (0, -0.304, 0.482), nose_m, parent=body, segments=12, rings=10, scale=(1.28, 0.82, 0.82))

    # Long expressive zebra bunny ears with sculpted pink inner-ear cups
    for side, name in [(-1, "EarL"), (1, "EarR")]:
        ear = c3d.make_empty(name, (side * 0.112, -0.02, 0.685), parent=body)
        e_out = c3d.make_sphere(f"{name}_Out", 0.098, (side * 0.032, 0.02, 0.20), zebra_m, parent=ear, segments=20, rings=16, scale=(0.70, 0.42, 2.18))
        c3d.project_spherical_uv(e_out, 0.9, 1.0)
        c3d.make_sphere(f"{name}_In", 0.062, (side * 0.032, -0.015, 0.19), pink_in, parent=ear, segments=14, rings=10, scale=(0.56, 0.22, 1.85))
        ear.rotation_euler = (-0.10, side * 0.18, 0)

    # Multi-puff fluffy cotton tail
    tail = c3d.make_empty("Tail", (0, 0.28, 0.22), parent=body)
    c3d.make_sphere("TailPuffC", 0.105, (0, 0.05, 0.0), white_m, parent=tail, segments=16, rings=12)
    c3d.make_sphere("TailPuffU", 0.072, (0, 0.03, 0.075), white_m, parent=tail, segments=12, rings=8)

    # Cute plush paws touching ground (Z = 0)
    for name, loc in [("PawFL", (-0.12, -0.17, 0.055)), ("PawFR", (0.12, -0.17, 0.055)), ("PawBL", (-0.17, 0.12, 0.065)), ("PawBR", (0.17, 0.12, 0.065))]:
        c3d.make_sphere(name, 0.078, loc, white_m, parent=body, segments=14, rings=10, scale=(0.92, 1.38, 0.72))

    c3d.export_unity_fbx("hobbi_3d.fbx")


if __name__ == "__main__":
    c3d.generate_all_textures()
    build_ansunet()
    build_hobbi()
    print("[gen_characters] Done.")
