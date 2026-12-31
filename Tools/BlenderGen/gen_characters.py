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


def _smoothstep(e0, e1, x):
    """GLSL-style smoothstep clamped cleanly to [0, 1]."""
    if e1 == e0:
        return 0.0
    u = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return u * u * (3.0 - 2.0 * u)


def _make_unified_hair_shell(name, head_parent, hair_m, z_back=0.115, is_long_curtain=False):
    """Single continuous 360-degree manifold hair dome (zero overlapping spheres, zero horizontal seam!)."""
    import bmesh

    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")

    n_az = 48
    n_rings = 22
    cy_center = 0.020
    cz_center = 0.280
    rx = 0.312
    ry = 0.298
    rz = 0.318
    z_top = cz_center + rz  # 0.598

    apex_v = bm.verts.new((0.0, cy_center, z_top))
    rings = []
    for ri in range(1, n_rings + 1):
        t = ri / n_rings
        t_pow = t ** 1.15
        ring = []
        for si in range(n_az):
            a = (si / n_az) * math.pi * 2.0
            cx = math.cos(a)
            sy = math.sin(a)  # -Y = front face, +Y = back of head

            # Smooth continuous hem height: forehead -> temple/ear-top -> back nape/shoulders
            z_hem = 0.440 + (0.295 - 0.440) * _smoothstep(-0.30, 0.05, sy)
            z_hem = z_hem + (z_back - 0.295) * _smoothstep(0.05, 0.42, sy)

            z = z_top + (z_hem - z_top) * t_pow
            if z >= cz_center:
                nz = max(0.0, min(1.0, (z - cz_center) / rz))
                rad_scale = math.sqrt(max(0.0, 1.0 - nz * nz))
            else:
                k = max(0.0, min(1.0, (cz_center - z) / max(0.001, cz_center - z_back)))
                if is_long_curtain:
                    rad_scale = 1.0 - 0.06 * k + 0.014 * math.sin(a * 5.0) * k
                else:
                    rad_scale = 1.0 - 0.16 * (k * k)

            x = cx * rx * rad_scale
            y = cy_center + sy * ry * rad_scale
            ring.append(bm.verts.new((x, y, z)))
        rings.append(ring)

    # Crown apex fan (ri = 0 -> 1)
    first_ring = rings[0]
    v_top = 1.0
    v_first = 1.0 - (1.0 / n_rings)
    for si in range(n_az):
        sn = (si + 1) % n_az
        u0 = (si / n_az) * 2.0
        u1 = ((si + 1) / n_az) * 2.0
        f = bm.faces.new((apex_v, first_ring[sn], first_ring[si]))
        f.smooth = True
        f.loops[0][uv_layer].uv = ((u0 + u1) * 0.5, v_top)
        f.loops[1][uv_layer].uv = (u1, v_first)
        f.loops[2][uv_layer].uv = (u0, v_first)

    # Periodic quad strips from crown ring to bottom hem
    for ri in range(n_rings - 1):
        r0 = rings[ri]
        r1 = rings[ri + 1]
        v0 = 1.0 - ((ri + 1) / n_rings)
        v1 = 1.0 - ((ri + 2) / n_rings)
        for si in range(n_az):
            sn = (si + 1) % n_az
            u0 = (si / n_az) * 2.0
            u1 = ((si + 1) / n_az) * 2.0
            f = bm.faces.new((r0[si], r0[sn], r1[sn], r1[si]))
            f.smooth = True
            f.loops[0][uv_layer].uv = (u0, v0)
            f.loops[1][uv_layer].uv = (u1, v0)
            f.loops[2][uv_layer].uv = (u1, v1)
            f.loops[3][uv_layer].uv = (u0, v1)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.036)
    for f in bm.faces:
        f.smooth = True

    mesh = c3d.bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = c3d.bpy.data.objects.new(name, mesh)
    c3d.bpy.context.collection.objects.link(obj)
    obj.data.materials.clear()
    obj.data.materials.append(hair_m)
    obj.parent = head_parent
    return obj


def _add_contoured_hairclip(parent, clip_m, gold_m):
    """Detailed 3D pink snap hairclip tucked smoothly flush onto the upper brow of Ansunet's bangs."""
    clip_grp = c3d.make_empty("PinkHairClipPivot", (0.148, -0.194, 0.448), parent=parent)
    clip_grp.rotation_euler = (0.06, 0.16, -0.34)
    # Outer glossy pink snap clip body
    c3d.make_torus("HairClipFrame", 0.050, 0.016, (0, 0, 0), clip_m, parent=clip_grp, rot=(math.pi * 0.5, 0, 0), scale=(1.45, 0.62, 0.68), maj_seg=20, min_seg=10)
    # Inner metallic snap tongue
    c3d.make_rounded_box("HairClipPin", (0.088, 0.012, 0.016), (-0.005, -0.004, 0), gold_m, parent=clip_grp, bevel=0.004, segs=2)


def _add_fairytale_dresses(torso, mats):
    """Adds the 5 shared unlockable pleated 3D fairytale dresses to any hero torso."""
    gold_m = mats["gold"]
    pink_lt = mats["pink_lt"]
    pink_mid = mats["pink_mid"]
    pink_deep = mats["pink_deep"]
    lav_m = mats["lav"]
    sky_m = mats["sky"]
    wing_m = mats["wing"]
    star_dress_m = mats["star_dress"]
    cream_m = mats["cream"]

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
    c3d.make_torus("FairyTiara", 0.198, 0.022, (0, -0.035, 0.968), gold_m, parent=o_fairy, rot=(0.06, 0, 0))
    c3d.make_sphere("FairyTiaraBezel", 0.050, (0, -0.225, 0.976), gold_m, parent=o_fairy, segments=12, rings=8, scale=(1.22, 0.48, 1.28))
    c3d.make_sphere("FairyTiaraGem", 0.042, (0, -0.238, 0.984), pink_lt, parent=o_fairy, segments=14, rings=10, scale=(1.08, 0.56, 1.25))

    # 4. Unicorn Gown (pleated lavender rainbow gown + golden spiral unicorn horn!)
    o_uni = c3d.make_empty("Outfit_unicorn_gown", (0, 0, 0), parent=torso)
    c3d.make_pleated_skirt("UniSkirt", [(0.46, -0.30), (0.39, -0.13), (0.27, 0.04), (0.198, 0.14)], 38, 12, 0.036, (0, 0, 0), lav_m, parent=o_uni, scallop_amp=0.020)
    c3d.make_lathe("UniBodice", [(0.198, 0.12), (0.212, 0.28), (0.185, 0.39)], 24, (0, 0, 0), cream_m, parent=o_uni)
    c3d.make_torus("UniBelt", 0.228, 0.034, (0, 0, 0.11), sky_m, parent=o_uni)
    c3d.make_torus("UniTrim", 0.45, 0.026, (0, 0, -0.29), pink_mid, parent=o_uni)
    c3d.make_torus("UniBand", 0.22, 0.022, (0, 0, 0.89), pink_lt, parent=o_uni, rot=(0.15, 0, 0))
    horn_pts = [(0, -0.14 - i * 0.015, 0.93 + i * 0.048) for i in range(6)]
    c3d.make_tube("UniHorn", horn_pts, [0.052, 0.042, 0.034, 0.025, 0.016, 0.008], gold_m, parent=o_uni, segs=12)
    c3d.make_cone("UniEarL", 0.062, 0.012, 0.13, (-0.17, -0.04, 1.00), cream_m, parent=o_uni, rot=(0, -0.32, 0))
    c3d.make_cone("UniEarR", 0.062, 0.012, 0.13, (0.17, -0.04, 1.00), cream_m, parent=o_uni, rot=(0, 0.32, 0))

    # 5. Starlight Gown (pleated starry twilight gown + golden star crown!)
    o_star = c3d.make_empty("Outfit_starlight_gown", (0, 0, 0), parent=torso)
    c3d.make_pleated_skirt("StarSkirt", [(0.48, -0.32), (0.41, -0.13), (0.28, 0.05), (0.20, 0.15)], 40, 12, 0.038, (0, 0, 0), star_dress_m, parent=o_star, scallop_amp=0.018)
    c3d.make_lathe("StarBodice", [(0.20, 0.13), (0.214, 0.28), (0.186, 0.39)], 24, (0, 0, 0), star_dress_m, parent=o_star)
    c3d.make_torus("StarWaist", 0.224, 0.032, (0, 0, 0.115), gold_m, parent=o_star)
    c3d.make_torus("StarHem", 0.47, 0.024, (0, 0, -0.31), gold_m, parent=o_star)
    c3d.make_torus("StarTiara", 0.195, 0.022, (0, -0.02, 0.90), gold_m, parent=o_star, rot=(0.22, 0, 0))
    c3d.make_sphere("StarGem", 0.058, (0, -0.205, 0.96), gold_m, parent=o_star, segments=12, rings=8)

    # 6. Crown Gown (layered pleated royal magenta ballgown + golden lace trim + puff sleeves + jeweled crown!)
    o_crown = c3d.make_empty("Outfit_crown_gown", (0, 0, 0), parent=torso)
    c3d.make_pleated_skirt("CrownSkirtMain", [(0.52, -0.39), (0.45, -0.16), (0.30, 0.05), (0.205, 0.15)], 42, 14, 0.044, (0, 0, 0), pink_deep, parent=o_crown, scallop_amp=0.022)
    c3d.make_pleated_skirt("CrownPeplum", [(0.39, -0.03), (0.31, 0.06), (0.220, 0.14)], 36, 10, 0.024, (0, 0, 0), pink_lt, parent=o_crown, scallop_amp=0.015)
    c3d.make_lathe("CrownBodice", [(0.205, 0.13), (0.218, 0.28), (0.190, 0.39)], 28, (0, 0, 0), pink_deep, parent=o_crown)
    c3d.make_sphere("PuffL", 0.115, (-0.235, 0, 0.335), pink_mid, parent=o_crown, segments=16, rings=12)
    c3d.make_sphere("PuffR", 0.115, (0.235, 0, 0.335), pink_mid, parent=o_crown, segments=16, rings=12)
    c3d.make_torus("CrownBelt", 0.232, 0.036, (0, 0, 0.12), gold_m, parent=o_crown)
    c3d.make_torus("CrownHem", 0.51, 0.026, (0, 0, -0.38), gold_m, parent=o_crown)
    c3d.make_torus("CrownNeckTrim", 0.145, 0.020, (0, 0, 0.385), gold_m, parent=o_crown)
    c3d.make_torus("RoyalCrownBase", 0.168, 0.030, (0, -0.01, 0.975), gold_m, parent=o_crown)
    for i in range(5):
        a = (i / 5) * math.pi * 2.0
        c3d.make_cone(f"CrownPt_{i}", 0.050, 0.010, 0.145, (math.cos(a) * 0.155, math.sin(a) * 0.155 - 0.01, 1.050), gold_m, parent=o_crown)
        c3d.make_sphere(f"CrownTip_{i}", 0.028, (math.cos(a) * 0.155, math.sin(a) * 0.155 - 0.01, 1.130), pink_lt, parent=o_crown, segments=12, rings=8)
        c3d.make_sphere(f"CrownJewel_{i}", 0.024, (math.cos(a) * 0.192, math.sin(a) * 0.192 - 0.01, 0.975), sky_m if i % 2 == 0 else pink_mid, parent=o_crown, segments=10, rings=8)


def _add_shared_limbs(root, torso, skin_m, pants_m, shoe_m, sole_m, lace_m, uv_scale=1.9):
    """Articulated arms, hands, legs, pants, and sneakers shared by both heroes."""
    arm_l = c3d.make_empty("ArmL", (-0.238, 0, 0.34), parent=torso)
    c3d.make_tube("ArmL_Mesh", [(0.02, 0, -0.01), (-0.042, 0, -0.13), (-0.088, -0.01, -0.25)], [0.042, 0.049, 0.045], skin_m, parent=arm_l, segs=16)
    c3d.make_sphere("HandL", 0.056, (-0.094, -0.015, -0.28), skin_m, parent=arm_l, segments=14, rings=10, scale=(0.95, 0.88, 1.08))
    c3d.make_sphere("ThumbL", 0.025, (-0.054, -0.045, -0.275), skin_m, parent=arm_l, segments=10, rings=8)

    arm_r = c3d.make_empty("ArmR", (0.238, 0, 0.34), parent=torso)
    c3d.make_tube("ArmR_Mesh", [(-0.02, 0, -0.01), (0.042, 0, -0.13), (0.088, -0.01, -0.25)], [0.042, 0.049, 0.045], skin_m, parent=arm_r, segs=16)
    c3d.make_sphere("HandR", 0.056, (0.094, -0.015, -0.28), skin_m, parent=arm_r, segments=14, rings=10, scale=(0.95, 0.88, 1.08))
    c3d.make_sphere("ThumbR", 0.025, (0.054, -0.045, -0.275), skin_m, parent=arm_r, segments=10, rings=8)

    leg_l = c3d.make_empty("LegL", (-0.11, 0, 0.46), parent=root)
    c3d.make_cylinder("LegL_Skin", 0.066, 0.34, (0, 0, -0.20), skin_m, parent=leg_l, verts=16)
    pant_l = c3d.make_cylinder("PantL", 0.086, 0.36, (0, 0, -0.195), pants_m, parent=leg_l, verts=20)
    if uv_scale > 2.0:
        c3d.project_box_uv(pant_l, scale=0.85)
    else:
        c3d.project_box_uv(pant_l, scale=uv_scale)
    _add_sneaker("ShoeL", leg_l, shoe_m, sole_m, lace_m, -1)

    leg_r = c3d.make_empty("LegR", (0.11, 0, 0.46), parent=root)
    c3d.make_cylinder("LegR_Skin", 0.066, 0.34, (0, 0, -0.20), skin_m, parent=leg_r, verts=16)
    pant_r = c3d.make_cylinder("PantR", 0.086, 0.36, (0, 0, -0.195), pants_m, parent=leg_r, verts=20)
    if uv_scale > 2.0:
        c3d.project_box_uv(pant_r, scale=0.85)
    else:
        c3d.project_box_uv(pant_r, scale=uv_scale)
    _add_sneaker("ShoeR", leg_r, shoe_m, sole_m, lace_m, 1)


def _add_shared_dress_mats():
    return {
        "gold": c3d.make_mat("Gold", c3d.hex_rgba("#FFD166"), roughness=0.20, metallic=0.72, emission_rgba=c3d.hex_rgba("#FFAA22"), emission_strength=0.45),
        "pink_lt": c3d.make_mat("PinkLight", c3d.hex_rgba("#FFB0D8"), roughness=0.52),
        "pink_mid": c3d.make_mat("PinkMid", c3d.hex_rgba("#FF68B0"), roughness=0.46),
        "pink_deep": c3d.make_mat("PinkDeep", c3d.hex_rgba("#E02F82"), roughness=0.42),
        "lav": c3d.make_mat("Lavender", c3d.hex_rgba("#C89EFF"), roughness=0.48),
        "sky": c3d.make_mat("SkyBlue", c3d.hex_rgba("#7BD8FF"), roughness=0.48),
        "wing": c3d.make_mat("FairyWing", c3d.hex_rgba("#F2D8FF"), roughness=0.24, emission_rgba=c3d.hex_rgba("#FFD0F0"), emission_strength=0.48),
        "star_dress": c3d.make_mat("StarlightDress", roughness=0.44, tex_name="tex_starlight_dress.png"),
        "cream": c3d.make_mat("Cream", c3d.hex_rgba("#FFF7FC"), roughness=0.50),
    }


def build_ansunet():
    c3d.reset_scene()

    skin_m = c3d.make_mat("Skin", c3d.hex_rgba("#FCE0D0"), roughness=0.64)
    nose_m = c3d.make_mat("NoseRosy", c3d.hex_rgba("#F2B8A8"), roughness=0.58)
    face_m = c3d.make_mat("AnsunetFace", roughness=0.60, tex_name="tex_ansunet_face.png")
    hair_m = c3d.make_mat("AnsunetHair", roughness=0.52, tex_name="tex_ansunet_hair.png")
    clip_m = c3d.make_mat("HairClipPink", c3d.hex_rgba("#FF6EB2"), roughness=0.22)
    shirt_m = c3d.make_mat("AnsunetShirt", roughness=0.68, tex_name="tex_ansunet_shirt.png")
    shirt_solid_m = c3d.make_mat("AnsunetShirtSolid", roughness=0.68, tex_name="tex_ansunet_shirt_solid.png")
    sleeve_sim_m = c3d.make_mat("AnsunetSleeveSim", roughness=0.68, tex_name="tex_ansunet_sleeve.png")
    pants_m = c3d.make_mat("AnsunetPants", roughness=0.72, tex_name="tex_ansunet_pants.png")
    shoe_m = c3d.make_mat("ShoeWhite", c3d.hex_rgba("#FFF9FB"), roughness=0.40)
    sole_m = c3d.make_mat("SolePink", c3d.hex_rgba("#FF8EC3"), roughness=0.48)
    mats = _add_shared_dress_mats()

    root = c3d.make_empty("Root", (0, 0, 0))
    torso = c3d.make_empty("Torso", (0, 0, 0.46), parent=root)

    # --- Detailed Toddler Head & Seamless Bob Hair ---
    head = c3d.make_empty("Head", (0, 0, 0.42), parent=torso)
    head_ball = c3d.make_sphere("HeadMesh", 0.288, (0, 0, 0.265), face_m, parent=head, segments=32, rings=24, scale=(1.04, 0.96, 0.98))
    c3d.project_front_uv(head_ball, (-0.275, 0.275), (-0.265, 0.265))
    # Tiny sculpted 3D toddler button nose (warm rosy hue so it never reads chalky!)
    c3d.make_sphere("Nose3D", 0.028, (0, -0.272, 0.232), nose_m, parent=head, segments=14, rings=10, scale=(1.12, 0.90, 0.82))
    # Cute ears + neck
    c3d.make_sphere("EarL", 0.056, (-0.292, 0.0, 0.235), skin_m, parent=head, segments=14, rings=10, scale=(0.62, 0.88, 1.0))
    c3d.make_sphere("EarR", 0.056, (0.292, 0.0, 0.235), skin_m, parent=head, segments=14, rings=10, scale=(0.62, 0.88, 1.0))
    c3d.make_cylinder("Neck", 0.088, 0.16, (0, 0, 0.03), skin_m, parent=head, verts=20)

    # Single continuous manifold bob hair shell (zero overlapping spheres, zero horizontal seam!)
    _make_unified_hair_shell("HairBobUnified", head, hair_m, z_back=0.115, is_long_curtain=False)
    # Sleek curved forehead fringe sitting CLEANLY ABOVE eyebrows & eyes!
    bang_pts = [(-0.21, -0.14, 0.435), (-0.11, -0.215, 0.455), (0.0, -0.232, 0.462), (0.11, -0.215, 0.455), (0.21, -0.14, 0.435)]
    bangs = c3d.make_tube("HairFringe", bang_pts, [0.044, 0.056, 0.058, 0.056, 0.044], hair_m, parent=head, segs=14)
    c3d.project_spherical_uv(bangs, 1.5, 1.0)
    # Contoured 3D pink snap hairclip resting right on her fringe!
    _add_contoured_hairclip(head, clip_m, mats["gold"])

    # --- Articulated Arms & Legs ---
    _add_shared_limbs(root, torso, skin_m, pants_m, shoe_m, sole_m, mats["pink_mid"], uv_scale=1.9)

    # --- 6 Detailed Swappable 3D Outfits ---
    o_start = c3d.make_empty("Outfit_starter", (0, 0, 0), parent=torso)
    shirt_body = c3d.make_lathe(
        "ShirtBody",
        [(0.215, -0.02), (0.228, 0.08), (0.220, 0.22), (0.208, 0.34), (0.125, 0.415)],
        32, (0, 0, 0), shirt_m, parent=o_start, cap_ends=True
    )
    shirt_body.scale = (1.03, 0.88, 1.0)
    c3d.project_front_uv(shirt_body, (-0.215, 0.215), (0.00, 0.39))
    c3d.make_torus("ShirtCollar", 0.118, 0.017, (0, 0, 0.405), shirt_solid_m, parent=o_start)
    c3d.make_torus("ShirtHem", 0.214, 0.012, (0, 0, -0.016), shirt_solid_m, parent=o_start, scale=(1.03, 0.88, 1.0))
    # Smooth tailored starter sleeves tucked BELOW shoulder curve (ZERO epaulette horns, ZERO skin gaps!)
    sleeve_l_pts = [(-0.155, 0, 0.332), (-0.198, 0, 0.312), (-0.232, -0.002, 0.280), (-0.260, -0.004, 0.238), (-0.274, -0.005, 0.212), (-0.278, -0.006, 0.200)]
    sleeve_r_pts = [(-p[0], p[1], p[2]) for p in sleeve_l_pts]
    sleeve_rads = [0.056, 0.068, 0.072, 0.072, 0.075, 0.066]
    c3d.make_tube("ShirtSleeveL", sleeve_l_pts, sleeve_rads, shirt_solid_m, parent=o_start, segs=22)
    sl_r = c3d.make_tube("ShirtSleeveR", sleeve_r_pts, sleeve_rads, sleeve_sim_m, parent=o_start, segs=22)
    c3d.project_side_uv(sl_r, (-0.075, 0.075), (0.205, 0.345))

    _add_fairytale_dresses(torso, mats)

    c3d.export_unity_fbx("ansunet_3d.fbx")


def build_mathilda():
    """Playable 3D friend Mathilda: shoulder-length wavy golden-blonde hair, hazel eyes, lilac tee, denim jeans + 5 dresses!"""
    c3d.reset_scene()

    skin_m = c3d.make_mat("Skin", c3d.hex_rgba("#FCE0D0"), roughness=0.64)
    nose_m = c3d.make_mat("NoseRosy", c3d.hex_rgba("#F2B8A8"), roughness=0.58)
    face_m = c3d.make_mat("MathildaFace", roughness=0.60, tex_name="tex_mathilda_face.png")
    hair_m = c3d.make_mat("MathildaHair", roughness=0.48, tex_name="tex_mathilda_hair.png")
    shirt_m = c3d.make_mat("MathildaShirt", roughness=0.68, tex_name="tex_mathilda_shirt.png")
    shirt_solid_m = c3d.make_mat("MathildaShirtSolid", roughness=0.68, tex_name="tex_mathilda_shirt_solid.png")
    pants_m = c3d.make_mat("MathildaPants", roughness=0.74, tex_name="tex_mathilda_pants.png")
    shoe_m = c3d.make_mat("ShoeWhite", c3d.hex_rgba("#FFF9FB"), roughness=0.40)
    sole_m = c3d.make_mat("SoleLilac", c3d.hex_rgba("#B485F2"), roughness=0.46)
    lace_m = c3d.make_mat("LaceLilac", c3d.hex_rgba("#8E5AD4"), roughness=0.46)
    mats = _add_shared_dress_mats()

    root = c3d.make_empty("Root", (0, 0, 0))
    torso = c3d.make_empty("Torso", (0, 0, 0.46), parent=root)

    # --- Head & Expressive Hazel Eyes ---
    head = c3d.make_empty("Head", (0, 0, 0.42), parent=torso)
    head_ball = c3d.make_sphere("HeadMesh", 0.288, (0, 0, 0.265), face_m, parent=head, segments=32, rings=24, scale=(1.04, 0.96, 0.98))
    c3d.project_front_uv(head_ball, (-0.275, 0.275), (-0.265, 0.265))
    c3d.make_sphere("Nose3D", 0.028, (0, -0.272, 0.232), nose_m, parent=head, segments=14, rings=10, scale=(1.10, 0.90, 0.80))
    c3d.make_sphere("EarL", 0.054, (-0.292, 0.0, 0.235), skin_m, parent=head, segments=14, rings=10, scale=(0.60, 0.88, 1.0))
    c3d.make_sphere("EarR", 0.054, (0.292, 0.0, 0.235), skin_m, parent=head, segments=14, rings=10, scale=(0.60, 0.88, 1.0))
    c3d.make_cylinder("Neck", 0.088, 0.16, (0, 0, 0.03), skin_m, parent=head, verts=20)

    # --- Shoulder-Length Wavy Golden-Blonde Hair (single continuous manifold shell, zero seam!) ---
    _make_unified_hair_shell("HairLongUnified", head, hair_m, z_back=-0.020, is_long_curtain=True)

    # Signature off-center parted sweep bangs tucked cleanly onto unified dome (zero protruding temple wedge!)
    part_l = [(-0.07, -0.195, 0.468), (-0.15, -0.172, 0.448), (-0.205, -0.125, 0.418), (-0.228, -0.055, 0.385)]
    pl_obj = c3d.make_tube("HairPartL", part_l, [0.044, 0.048, 0.042, 0.028], hair_m, parent=head, segs=16)
    c3d.project_spherical_uv(pl_obj, 1.5, 1.0)

    part_r = [(-0.04, -0.205, 0.472), (0.07, -0.198, 0.464), (0.155, -0.155, 0.438), (0.222, -0.055, 0.395)]
    pr_obj = c3d.make_tube("HairPartR", part_r, [0.044, 0.048, 0.042, 0.028], hair_m, parent=head, segs=16)
    c3d.project_spherical_uv(pr_obj, 1.5, 1.0)

    # Cute golden star hairclip seated clearly visible & flatter on the longer right sweep!
    c3d.make_sphere("StarClipCore", 0.044, (0.150, -0.236, 0.456), mats["gold"], parent=head, segments=12, rings=8, scale=(1.2, 0.45, 1.2))
    c3d.make_sphere("StarClipDot", 0.019, (0.150, -0.252, 0.456), mats["pink_lt"], parent=head, segments=8, rings=6)

    # --- Articulated Arms & Legs (denim jeans + white/lilac sneakers) ---
    _add_shared_limbs(root, torso, skin_m, pants_m, shoe_m, sole_m, lace_m, uv_scale=2.2)

    # --- 6 Detailed Swappable 3D Outfits ---
    o_start = c3d.make_empty("Outfit_starter", (0, 0, 0), parent=torso)
    shirt_body = c3d.make_lathe(
        "ShirtBody",
        [(0.215, -0.02), (0.228, 0.08), (0.220, 0.22), (0.208, 0.34), (0.125, 0.415)],
        32, (0, 0, 0), shirt_m, parent=o_start, cap_ends=True
    )
    shirt_body.scale = (1.03, 0.88, 1.0)
    c3d.project_front_uv(shirt_body, (-0.215, 0.215), (0.00, 0.39))
    c3d.make_torus("ShirtCollar", 0.118, 0.017, (0, 0, 0.405), shirt_solid_m, parent=o_start)
    c3d.make_torus("ShirtHem", 0.214, 0.012, (0, 0, -0.016), shirt_solid_m, parent=o_start, scale=(1.03, 0.88, 1.0))
    sleeve_l_pts = [(-0.155, 0, 0.332), (-0.198, 0, 0.312), (-0.232, -0.002, 0.280), (-0.260, -0.004, 0.238), (-0.274, -0.005, 0.212), (-0.278, -0.006, 0.200)]
    sleeve_r_pts = [(-p[0], p[1], p[2]) for p in sleeve_l_pts]
    sleeve_rads = [0.056, 0.068, 0.072, 0.072, 0.075, 0.066]
    c3d.make_tube("ShirtSleeveL", sleeve_l_pts, sleeve_rads, shirt_solid_m, parent=o_start, segs=22)
    c3d.make_tube("ShirtSleeveR", sleeve_r_pts, sleeve_rads, shirt_solid_m, parent=o_start, segs=22)

    _add_fairytale_dresses(torso, mats)

    c3d.export_unity_fbx("mathilda_3d.fbx")


def build_hobbi():
    """Plush 3D bunny Hobbi wrapped strictly in 2-color pink & sky-blue zebra fur (no white fur)."""
    c3d.reset_scene()

    zebra_m = c3d.make_mat("HobbiZebra", roughness=0.72, tex_name="tex_hobbi_zebra.png")
    pink_in = c3d.make_mat("HobbiInnerEar", c3d.hex_rgba("#FF95CB"), roughness=0.66)
    nose_m = c3d.make_mat("HobbiNose", c3d.hex_rgba("#FF5BA3"), roughness=0.42)
    eye_m = c3d.make_mat("EyeDark", c3d.hex_rgba("#1A1424"), roughness=0.10)
    eye_shine_m = c3d.make_mat("EyeShine", c3d.hex_rgba("#FFFFFF"), roughness=0.10)

    root = c3d.make_empty("Root", (0, 0, 0))
    body = c3d.make_empty("Body", (0, 0, 0.0), parent=root)

    # Plump organic plush torso & oversized cute head with SEAMLESS tilted spherical UVs (zero crown pole pinch)
    b_mesh = c3d.make_sphere("TorsoMesh", 0.245, (0, 0.02, 0.255), zebra_m, parent=body, segments=32, rings=24, scale=(1.02, 1.15, 0.96))
    c3d.project_spherical_uv(b_mesh, 1.35, 1.1, tilt_x_deg=20.0)
    h_mesh = c3d.make_sphere("HeadMesh", 0.238, (0, -0.055, 0.515), zebra_m, parent=body, segments=32, rings=24, scale=(1.09, 1.0, 0.96))
    c3d.project_spherical_uv(h_mesh, 1.25, 1.0, tilt_x_deg=42.0)
    # Soft plump cheek puffs blending seamlessly into muzzle
    for side in (-1, 1):
        chk = c3d.make_sphere(f"Haunch_{side}", 0.145, (side * 0.16, 0.12, 0.19), zebra_m, parent=body, segments=18, rings=14, scale=(0.88, 1.12, 0.95))
        c3d.project_spherical_uv(chk, 0.8, 0.8, tilt_x_deg=25.0)

    # Shiny expressive bunny eyes with dual catchlights + rosy cheeks
    for side in (-1, 1):
        c3d.make_sphere(f"Eye_{side}", 0.046, (side * 0.112, -0.268, 0.535), eye_m, parent=body, segments=14, rings=12)
        c3d.make_sphere(f"EyeHiA_{side}", 0.017, (side * 0.096, -0.306, 0.556), eye_shine_m, parent=body, segments=10, rings=8)
        c3d.make_sphere(f"EyeHiB_{side}", 0.008, (side * 0.122, -0.304, 0.520), eye_shine_m, parent=body, segments=8, rings=6)
        c3d.make_sphere(f"Cheek_{side}", 0.048, (side * 0.162, -0.235, 0.462), pink_in, parent=body, segments=12, rings=8, scale=(1.25, 0.42, 0.72))

    # Cute sculpted pink button nose & zebra-striped muzzle cushion (zero white fur)
    muzzle = c3d.make_sphere("Muzzle", 0.072, (0, -0.258, 0.462), zebra_m, parent=body, segments=16, rings=12, scale=(1.35, 0.72, 0.82))
    c3d.project_spherical_uv(muzzle, 0.55, 0.55, tilt_x_deg=-25.0)
    c3d.make_sphere("Nose", 0.036, (0, -0.304, 0.482), nose_m, parent=body, segments=12, rings=10, scale=(1.28, 0.82, 0.82))

    # Long expressive zebra bunny ears with sculpted pink inner-ear cups
    for side, name in [(-1, "EarL"), (1, "EarR")]:
        ear = c3d.make_empty(name, (side * 0.112, -0.02, 0.685), parent=body)
        e_out = c3d.make_sphere(f"{name}_Out", 0.098, (side * 0.032, 0.02, 0.20), zebra_m, parent=ear, segments=20, rings=16, scale=(0.70, 0.42, 2.18))
        c3d.project_spherical_uv(e_out, 0.9, 1.0)
        c3d.make_sphere(f"{name}_In", 0.062, (side * 0.032, -0.015, 0.19), pink_in, parent=ear, segments=14, rings=10, scale=(0.56, 0.22, 1.85))
        ear.rotation_euler = (-0.10, side * 0.18, 0)

    # Multi-puff zebra-striped fluffy tail (zero white fur)
    tail = c3d.make_empty("Tail", (0, 0.28, 0.22), parent=body)
    tail_c = c3d.make_sphere("TailPuffC", 0.105, (0, 0.05, 0.0), zebra_m, parent=tail, segments=16, rings=12)
    c3d.project_spherical_uv(tail_c, 0.65, 0.65)
    tail_u = c3d.make_sphere("TailPuffU", 0.072, (0, 0.03, 0.075), zebra_m, parent=tail, segments=12, rings=8)
    c3d.project_spherical_uv(tail_u, 0.55, 0.55)

    # Cute plush zebra-striped paws touching ground (Z = 0, zero white fur)
    for name, loc in [("PawFL", (-0.12, -0.17, 0.055)), ("PawFR", (0.12, -0.17, 0.055)), ("PawBL", (-0.17, 0.12, 0.065)), ("PawBR", (0.17, 0.12, 0.065))]:
        paw = c3d.make_sphere(name, 0.078, loc, zebra_m, parent=body, segments=14, rings=10, scale=(0.92, 1.38, 0.72))
        c3d.project_spherical_uv(paw, 0.60, 0.60)

    c3d.export_unity_fbx("hobbi_3d.fbx")


def build_owley():
    """Plush 3D owl Owley wrapped seamlessly in the strictly 2-color YELLOW & RED leopard skin!"""
    c3d.reset_scene()

    leop_m = c3d.make_mat("OwleyLeopard", roughness=0.72, tex_name="tex_owley_leopard.png")
    disc_m = c3d.make_mat("OwleyFaceDisc", c3d.hex_rgba("#FFE36E"), roughness=0.68)
    beak_m = c3d.make_mat("OwleyBeak", c3d.hex_rgba("#FF9F1C"), roughness=0.38)
    iris_m = c3d.make_mat("OwleyIris", c3d.hex_rgba("#FFB703"), roughness=0.22)
    eye_m = c3d.make_mat("EyeDark", c3d.hex_rgba("#1A1424"), roughness=0.08)
    white_m = c3d.make_mat("EyeShine", c3d.hex_rgba("#FFFFFF"), roughness=0.10)
    foot_m = c3d.make_mat("OwleyFeet", c3d.hex_rgba("#FF9F1C"), roughness=0.45)

    root = c3d.make_empty("Root", (0, 0, 0))
    body = c3d.make_empty("Body", (0, 0, 0.0), parent=root)

    # Plump round leopard-spotted owl torso & big round owl head
    t_mesh = c3d.make_sphere("TorsoMesh", 0.255, (0, 0.01, 0.29), leop_m, parent=body, segments=32, rings=24, scale=(1.06, 0.96, 1.12))
    c3d.project_spherical_uv(t_mesh, 0.85, 0.82)
    h_mesh = c3d.make_sphere("HeadMesh", 0.242, (0, -0.02, 0.565), leop_m, parent=body, segments=32, rings=24, scale=(1.12, 0.96, 0.94))
    c3d.project_spherical_uv(h_mesh, 0.82, 0.72)

    # Bright warm yellow heart facial disc framing big expressive owl eyes
    for side in (-1, 1):
        c3d.make_sphere(f"FaceDisc_{side}", 0.115, (side * 0.086, -0.175, 0.575), disc_m, parent=body, segments=20, rings=14, scale=(0.94, 0.28, 0.92))
        c3d.make_sphere(f"EyeRim_{side}", 0.068, (side * 0.102, -0.232, 0.578), iris_m, parent=body, segments=16, rings=12)
        c3d.make_sphere(f"Eye_{side}", 0.054, (side * 0.102, -0.248, 0.578), eye_m, parent=body, segments=16, rings=12)
        c3d.make_sphere(f"EyeHiA_{side}", 0.019, (side * 0.085, -0.294, 0.598), white_m, parent=body, segments=10, rings=8)
        c3d.make_sphere(f"EyeHiB_{side}", 0.009, (side * 0.114, -0.292, 0.562), white_m, parent=body, segments=8, rings=6)

    # Cute sculpted curved golden-orange beak
    c3d.make_cone("BeakUpper", 0.046, 0.008, 0.095, (0, -0.268, 0.528), beak_m, parent=body, verts=14, rot=(1.95, 0, 0), scale=(1.0, 0.78, 1.0))

    # Cute leopard-spotted owl ear tufts matched to torso UV scale (zero stretched micro-spots!)
    for side, name in [(-1, "EarL"), (1, "EarR")]:
        ear = c3d.make_empty(name, (side * 0.140, -0.02, 0.695), parent=body)
        tuft = c3d.make_cone(f"{name}_Tuft", 0.088, 0.018, 0.175, (side * 0.022, 0.0, 0.072), leop_m, parent=ear, verts=16, rot=(0.08, side * 0.28, 0), scale=(0.95, 0.65, 1.0))
        c3d.project_front_uv(tuft, (-0.34, 0.34), (-0.24, 0.44))

    # Articulated layered leopard-spotted wings (pivot cleanly at shoulders!)
    for side, name in [(-1, "WingL"), (1, "WingR")]:
        wing = c3d.make_empty(name, (side * 0.245, 0.02, 0.365), parent=body)
        w_main = c3d.make_sphere(f"{name}_Main", 0.165, (side * 0.115, 0.01, -0.04), leop_m, parent=wing, segments=22, rings=16, scale=(1.18, 0.36, 0.88), rot=(0, side * 0.18, -side * 0.10))
        c3d.project_spherical_uv(w_main, 0.55, 0.55)
        w_tip = c3d.make_sphere(f"{name}_Tip", 0.115, (side * 0.220, 0.03, -0.085), leop_m, parent=wing, segments=16, rings=12, scale=(1.12, 0.28, 0.68), rot=(0, side * 0.32, -side * 0.15))
        c3d.project_spherical_uv(w_tip, 0.45, 0.45)

    # Plump sculpted fanned leopard-spotted tail (no flat pancake disc!)
    tail = c3d.make_empty("Tail", (0, 0.20, 0.175), parent=body)
    t_fan = c3d.make_sphere("TailFan", 0.135, (0, 0.065, -0.02), leop_m, parent=tail, segments=18, rings=12, scale=(1.18, 0.84, 0.44), rot=(-0.20, 0, 0))
    c3d.project_spherical_uv(t_fan, 0.55, 0.55)

    # Cute tiny golden-orange owl feet/talons
    for side, name in [(-1, "FootL"), (1, "FootR")]:
        for ti, off in enumerate((-0.026, 0.0, 0.026)):
            c3d.make_sphere(f"{name}_{ti}", 0.028, (side * 0.092 + off, -0.075, 0.042), foot_m, parent=body, segments=10, rings=8, scale=(0.82, 1.65, 0.72))

    c3d.export_unity_fbx("owley_3d.fbx")


if __name__ == "__main__":
    c3d.generate_all_textures()
    build_ansunet()
    build_hobbi()
    build_mathilda()
    build_owley()
    print("[gen_characters] Done.")
