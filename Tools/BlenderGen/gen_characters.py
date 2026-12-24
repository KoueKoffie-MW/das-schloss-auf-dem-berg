"""
Generates 3D toybox Ansunet (with 6 swappable 3D outfits) and Hobbi (pink-and-blue zebra bunny).
Run via: blender --background --python Tools/BlenderGen/gen_characters.py
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import common_3d as c3d


def build_ansunet():
    c3d.reset_scene()

    skin_m = c3d.make_mat("Skin", c3d.hex_rgba("#FCE0D0"), roughness=0.68)
    face_m = c3d.make_mat("AnsunetFace", roughness=0.65, tex_name="tex_ansunet_face.png")
    hair_m = c3d.make_mat("HairBrown", c3d.hex_rgba("#76513C"), roughness=0.72)
    clip_m = c3d.make_mat("HairClipPink", c3d.hex_rgba("#FF7BB8"), roughness=0.35)
    shirt_m = c3d.make_mat("AnsunetShirt", roughness=0.70, tex_name="tex_ansunet_shirt.png")
    shirt_solid_m = c3d.make_mat("AnsunetShirtSolid", c3d.hex_rgba("#F2524D"), roughness=0.70)
    pants_m = c3d.make_mat("AnsunetPants", roughness=0.74, tex_name="tex_ansunet_pants.png")
    shoe_m = c3d.make_mat("ShoeWhite", c3d.hex_rgba("#FFF7F8"), roughness=0.45)
    sole_m = c3d.make_mat("SolePink", c3d.hex_rgba("#FF8EC3"), roughness=0.55)
    gold_m = c3d.make_mat("Gold", c3d.hex_rgba("#FFD166"), roughness=0.25, metallic=0.6, emission_rgba=c3d.hex_rgba("#FFAA22"), emission_strength=0.45)
    pink_lt = c3d.make_mat("PinkLight", c3d.hex_rgba("#FFAAD4"), roughness=0.58)
    pink_mid = c3d.make_mat("PinkMid", c3d.hex_rgba("#FF6BB2"), roughness=0.52)
    pink_deep = c3d.make_mat("PinkDeep", c3d.hex_rgba("#E83B8A"), roughness=0.48)
    lav_m = c3d.make_mat("Lavender", c3d.hex_rgba("#C8A2FF"), roughness=0.52)
    mint_m = c3d.make_mat("Mint", c3d.hex_rgba("#8BE9CC"), roughness=0.55)
    sky_m = c3d.make_mat("SkyBlue", c3d.hex_rgba("#85DBFF"), roughness=0.52)
    wing_m = c3d.make_mat("FairyWing", c3d.hex_rgba("#FFE5F6"), roughness=0.3, emission_rgba=c3d.hex_rgba("#FFC4EA"), emission_strength=0.6)
    star_dress_m = c3d.make_mat("StarlightDress", roughness=0.48, tex_name="tex_starlight_dress.png")
    cream_m = c3d.make_mat("Cream", c3d.hex_rgba("#FFF5FA"), roughness=0.55)

    root = c3d.make_empty("Root", (0, 0, 0))
    torso = c3d.make_empty("Torso", (0, 0, 0.46), parent=root)

    # Head pivot at neck (0, 0, 0.42 relative to Torso -> world Z = 0.88)
    head = c3d.make_empty("Head", (0, 0, 0.42), parent=torso)
    head_ball = c3d.make_sphere("HeadMesh", 0.285, (0, 0, 0.26), face_m, parent=head, segments=28, rings=20, scale=(1.04, 0.96, 0.98))
    c3d.project_front_uv(head_ball, (-0.27, 0.27), (-0.26, 0.26))
    # Cute ears
    c3d.make_sphere("EarL", 0.055, (-0.29, 0.0, 0.23), skin_m, parent=head, segments=12, rings=10, scale=(0.65, 0.85, 1.0))
    c3d.make_sphere("EarR", 0.055, (0.29, 0.0, 0.23), skin_m, parent=head, segments=12, rings=10, scale=(0.65, 0.85, 1.0))
    # Neck
    c3d.make_cylinder("Neck", 0.085, 0.14, (0, 0, 0.02), skin_m, parent=head, verts=16)

    # Sculpted brown chin-length bob hair shell + bangs + pink hairclip!
    c3d.make_sphere("HairCap", 0.305, (0, 0.045, 0.31), hair_m, parent=head, segments=24, rings=16, scale=(1.06, 1.04, 0.94))
    c3d.make_sphere("HairBack", 0.29, (0, 0.11, 0.16), hair_m, parent=head, segments=20, rings=14, scale=(1.08, 0.82, 0.92))
    # Side bob locks framing face
    c3d.make_sphere("HairSideL", 0.135, (-0.26, 0.01, 0.18), hair_m, parent=head, segments=16, rings=12, scale=(0.68, 1.05, 1.38))
    c3d.make_sphere("HairSideR", 0.135, (0.26, 0.01, 0.18), hair_m, parent=head, segments=16, rings=12, scale=(0.68, 1.05, 1.38))
    # Soft toddler bangs framing forehead + iconic pink hairclip clearly visible in front!
    c3d.make_sphere("BangL", 0.135, (-0.11, -0.20, 0.43), hair_m, parent=head, segments=16, rings=10, scale=(1.15, 0.72, 0.56))
    c3d.make_sphere("BangR", 0.135, (0.11, -0.20, 0.43), hair_m, parent=head, segments=16, rings=10, scale=(1.15, 0.72, 0.56))
    c3d.make_sphere("BangC", 0.105, (0.0, -0.23, 0.435), hair_m, parent=head, segments=14, rings=10, scale=(1.05, 0.62, 0.50))
    # Iconic pink hairclip on viewer's right (+X) temple, resting cleanly on front of bangs
    c3d.make_rounded_box("PinkHairClip", (0.115, 0.036, 0.048), (0.165, -0.295, 0.425), clip_m, parent=head, rot=(0.18, 0.12, -0.32), bevel=0.015, segs=3)

    # Articulated Arms (pivots at shoulders)
    arm_l = c3d.make_empty("ArmL", (-0.24, 0, 0.34), parent=torso)
    c3d.make_cylinder("ArmL_Mesh", 0.056, 0.25, (-0.03, 0, -0.14), skin_m, parent=arm_l, verts=14, rot=(0, -0.22, 0))
    c3d.make_sphere("HandL", 0.062, (-0.06, 0, -0.27), skin_m, parent=arm_l, segments=12, rings=10)

    arm_r = c3d.make_empty("ArmR", (0.24, 0, 0.34), parent=torso)
    c3d.make_cylinder("ArmR_Mesh", 0.056, 0.25, (0.03, 0, -0.14), skin_m, parent=arm_r, verts=14, rot=(0, 0.22, 0))
    c3d.make_sphere("HandR", 0.062, (0.06, 0, -0.27), skin_m, parent=arm_r, segments=12, rings=10)

    # Articulated Legs (pivots at hips Z = 0.46)
    leg_l = c3d.make_empty("LegL", (-0.11, 0, 0.46), parent=root)
    c3d.make_cylinder("LegL_Skin", 0.072, 0.34, (0, 0, -0.20), skin_m, parent=leg_l, verts=14)
    pant_l = c3d.make_cylinder("PantL", 0.082, 0.35, (0, 0, -0.19), pants_m, parent=leg_l, verts=16)
    c3d.project_box_uv(pant_l, scale=1.9)
    c3d.make_sphere("ShoeL", 0.095, (0, -0.045, -0.40), shoe_m, parent=leg_l, segments=14, rings=10, scale=(0.95, 1.38, 0.68))
    c3d.make_sphere("SoleL", 0.096, (0, -0.045, -0.435), sole_m, parent=leg_l, segments=14, rings=8, scale=(0.98, 1.40, 0.32))

    leg_r = c3d.make_empty("LegR", (0.11, 0, 0.46), parent=root)
    c3d.make_cylinder("LegR_Skin", 0.072, 0.34, (0, 0, -0.20), skin_m, parent=leg_r, verts=14)
    pant_r = c3d.make_cylinder("PantR", 0.082, 0.35, (0, 0, -0.19), pants_m, parent=leg_r, verts=16)
    c3d.project_box_uv(pant_r, scale=1.9)
    c3d.make_sphere("ShoeR", 0.095, (0, -0.045, -0.40), shoe_m, parent=leg_r, segments=14, rings=10, scale=(0.95, 1.38, 0.68))
    c3d.make_sphere("SoleR", 0.096, (0, -0.045, -0.435), sole_m, parent=leg_r, segments=14, rings=8, scale=(0.98, 1.40, 0.32))

    # --- 6 Swappable 3D Outfits ---

    # 1. Starter (Coral red "Ansunet" MATLAB/Simscape shirt — local UV space centered at 0!)
    o_start = c3d.make_empty("Outfit_starter", (0, 0, 0), parent=torso)
    shirt_body = c3d.make_sphere("ShirtBody", 0.22, (0, 0, 0.19), shirt_m, parent=o_start, segments=24, rings=18, scale=(1.02, 0.88, 1.18))
    c3d.project_front_uv(shirt_body, (-0.21, 0.21), (-0.21, 0.21))
    c3d.make_sphere("ShirtSleeveL", 0.095, (-0.24, 0, 0.33), shirt_solid_m, parent=o_start, segments=14, rings=10, scale=(1.0, 0.9, 1.05))
    c3d.make_sphere("ShirtSleeveR", 0.095, (0.24, 0, 0.33), shirt_solid_m, parent=o_start, segments=14, rings=10, scale=(1.0, 0.9, 1.05))
    c3d.make_torus("ShirtHem", 0.21, 0.028, (0, 0, 0.00), shirt_solid_m, parent=o_start, scale=(1.02, 0.88, 1.0))

    # 2. Rose Sundress
    o_rose = c3d.make_empty("Outfit_rose_sundress", (0, 0, 0), parent=torso)
    c3d.make_lathe("RoseSkirt", [(0.36, -0.20), (0.31, -0.08), (0.22, 0.08), (0.19, 0.24), (0.19, 0.38)], 24, (0, 0, 0), pink_lt, parent=o_rose)
    c3d.make_torus("RoseSash", 0.21, 0.032, (0, 0, 0.10), pink_deep, parent=o_rose)
    for i in range(6):
        a = (i / 6) * math.pi * 2.0
        c3d.make_sphere(f"HemRose_{i}", 0.052, (math.cos(a) * 0.33, math.sin(a) * 0.33, -0.15), pink_mid, parent=o_rose, segments=10, rings=8)
    c3d.make_sphere("RoseBow", 0.085, (0, -0.20, 0.90), pink_deep, parent=o_rose, segments=12, rings=8, scale=(1.6, 0.55, 0.7))

    # 3. Fairy Tutu (+ glowing pastel wings & tiara!)
    o_fairy = c3d.make_empty("Outfit_fairy_tutu", (0, 0, 0), parent=torso)
    c3d.make_lathe("FairyBodice", [(0.19, 0.08), (0.20, 0.26), (0.18, 0.39)], 20, (0, 0, 0), pink_mid, parent=o_fairy)
    c3d.make_lathe("FairyTutuTop", [(0.42, -0.04), (0.34, 0.04), (0.19, 0.11)], 24, (0, 0, 0), pink_lt, parent=o_fairy)
    c3d.make_lathe("FairyTutuLow", [(0.40, -0.11), (0.30, -0.01), (0.19, 0.07)], 24, (0, 0, 0), lav_m, parent=o_fairy)
    for side in (-1, 1):
        c3d.make_sphere(f"FairyWingU_{side}", 0.22, (side * 0.26, 0.24, 0.33), wing_m, parent=o_fairy, segments=14, rings=10, scale=(1.35, 0.16, 0.85))
        c3d.make_sphere(f"FairyWingL_{side}", 0.14, (side * 0.19, 0.24, 0.16), wing_m, parent=o_fairy, segments=12, rings=8, scale=(1.2, 0.15, 0.78))
    c3d.make_torus("FairyTiara", 0.18, 0.02, (0, -0.02, 0.90), gold_m, parent=o_fairy, rot=(0.25, 0, 0))

    # 4. Unicorn Gown (+ golden horn headband!)
    o_uni = c3d.make_empty("Outfit_unicorn_gown", (0, 0, 0), parent=torso)
    c3d.make_lathe("UniSkirt1", [(0.42, -0.25), (0.36, -0.12), (0.21, 0.10), (0.19, 0.39)], 24, (0, 0, 0), lav_m, parent=o_uni)
    c3d.make_torus("UniBelt", 0.23, 0.036, (0, 0, 0.09), sky_m, parent=o_uni)
    c3d.make_torus("UniTrim", 0.42, 0.032, (0, 0, -0.24), pink_mid, parent=o_uni)
    c3d.make_torus("UniBand", 0.21, 0.022, (0, 0, 0.89), pink_lt, parent=o_uni, rot=(0.15, 0, 0))
    c3d.make_cone("UniHorn", 0.055, 0.008, 0.24, (0, -0.16, 1.03), gold_m, parent=o_uni, rot=(0.42, 0, 0))
    c3d.make_cone("UniEarL", 0.06, 0.012, 0.12, (-0.17, -0.04, 1.00), cream_m, parent=o_uni, rot=(0, -0.32, 0))
    c3d.make_cone("UniEarR", 0.06, 0.012, 0.12, (0.17, -0.04, 1.00), cream_m, parent=o_uni, rot=(0, 0.32, 0))

    # 5. Starlight Gown (navy starry ballgown + golden star tiara!)
    o_star = c3d.make_empty("Outfit_starlight_gown", (0, 0, 0), parent=torso)
    sg = c3d.make_lathe("StarSkirt", [(0.45, -0.28), (0.39, -0.10), (0.21, 0.10), (0.19, 0.39)], 28, (0, 0, 0), star_dress_m, parent=o_star)
    c3d.make_torus("StarWaist", 0.22, 0.03, (0, 0, 0.10), gold_m, parent=o_star)
    c3d.make_torus("StarHem", 0.44, 0.025, (0, 0, -0.27), gold_m, parent=o_star)
    c3d.make_torus("StarTiara", 0.19, 0.022, (0, -0.02, 0.90), gold_m, parent=o_star, rot=(0.22, 0, 0))
    c3d.make_sphere("StarGem", 0.055, (0, -0.20, 0.95), gold_m, parent=o_star, segments=10, rings=8)

    # 6. Crown Gown (grand royal magenta princess gown + puff sleeves + golden crown!)
    o_crown = c3d.make_empty("Outfit_crown_gown", (0, 0, 0), parent=torso)
    c3d.make_lathe("CrownSkirt", [(0.48, -0.30), (0.43, -0.12), (0.22, 0.10), (0.20, 0.39)], 28, (0, 0, 0), pink_deep, parent=o_crown)
    c3d.make_sphere("PuffL", 0.11, (-0.24, 0, 0.34), pink_mid, parent=o_crown, segments=14, rings=10)
    c3d.make_sphere("PuffR", 0.11, (0.24, 0, 0.34), pink_mid, parent=o_crown, segments=14, rings=10)
    c3d.make_torus("CrownBelt", 0.23, 0.034, (0, 0, 0.10), gold_m, parent=o_crown)
    c3d.make_torus("CrownHem", 0.47, 0.034, (0, 0, -0.29), gold_m, parent=o_crown)
    c3d.make_torus("RoyalCrownBase", 0.16, 0.028, (0, -0.01, 0.94), gold_m, parent=o_crown)
    for i in range(5):
        a = (i / 5) * math.pi * 2.0
        c3d.make_cone(f"CrownPt_{i}", 0.048, 0.01, 0.14, (math.cos(a) * 0.15, math.sin(a) * 0.15 - 0.01, 1.01), gold_m, parent=o_crown)
        c3d.make_sphere(f"CrownTip_{i}", 0.026, (math.cos(a) * 0.15, math.sin(a) * 0.15 - 0.01, 1.09), pink_lt, parent=o_crown, segments=10, rings=8)

    c3d.export_unity_fbx("ansunet_3d.fbx")


def build_hobbi():
    """Pink-and-blue zebra-striped toybox bunny Hobbi!"""
    c3d.reset_scene()

    zebra_m = c3d.make_mat("HobbiZebra", roughness=0.68, tex_name="tex_hobbi_zebra.png")
    pink_in = c3d.make_mat("HobbiInnerEar", c3d.hex_rgba("#FF95CB"), roughness=0.65)
    nose_m = c3d.make_mat("HobbiNose", c3d.hex_rgba("#FF5BA3"), roughness=0.45)
    eye_m = c3d.make_mat("EyeDark", c3d.hex_rgba("#1E1A2A"), roughness=0.12)
    white_m = c3d.make_mat("FluffWhite", c3d.hex_rgba("#FFF9FC"), roughness=0.72)

    root = c3d.make_empty("Root", (0, 0, 0))
    body = c3d.make_empty("Body", (0, 0, 0.0), parent=root)

    # Plump bunny body & oversized cute head
    b_mesh = c3d.make_sphere("TorsoMesh", 0.24, (0, 0.02, 0.25), zebra_m, parent=body, segments=24, rings=18, scale=(1.0, 1.15, 0.96))
    c3d.project_box_uv(b_mesh, scale=1.35)
    h_mesh = c3d.make_sphere("HeadMesh", 0.23, (0, -0.06, 0.50), zebra_m, parent=body, segments=24, rings=18, scale=(1.08, 1.0, 0.96))
    c3d.project_box_uv(h_mesh, scale=1.35)

    # Shiny button eyes + white highlights
    for side in (-1, 1):
        c3d.make_sphere(f"Eye_{side}", 0.044, (side * 0.11, -0.26, 0.52), eye_m, parent=body, segments=12, rings=10)
        c3d.make_sphere(f"EyeHi_{side}", 0.016, (side * 0.095, -0.295, 0.54), white_m, parent=body, segments=8, rings=6)
        c3d.make_sphere(f"Cheek_{side}", 0.046, (side * 0.155, -0.23, 0.45), pink_in, parent=body, segments=10, rings=8, scale=(1.2, 0.45, 0.72))

    # Cute pink button nose
    c3d.make_sphere("Nose", 0.036, (0, -0.285, 0.47), nose_m, parent=body, segments=12, rings=10, scale=(1.25, 0.85, 0.85))

    # Long expressive zebra bunny ears with pivots at skull top
    ear_l = c3d.make_empty("EarL", (-0.11, -0.02, 0.67), parent=body)
    el_out = c3d.make_sphere("EarL_Out", 0.095, (-0.03, 0.02, 0.19), zebra_m, parent=ear_l, segments=16, rings=12, scale=(0.68, 0.42, 2.15))
    c3d.project_box_uv(el_out, scale=1.4)
    c3d.make_sphere("EarL_In", 0.062, (-0.03, -0.012, 0.18), pink_in, parent=ear_l, segments=12, rings=10, scale=(0.55, 0.25, 1.85))
    ear_l.rotation_euler = (-0.12, -0.18, 0)

    ear_r = c3d.make_empty("EarR", (0.11, -0.02, 0.67), parent=body)
    er_out = c3d.make_sphere("EarR_Out", 0.095, (0.03, 0.02, 0.19), zebra_m, parent=ear_r, segments=16, rings=12, scale=(0.68, 0.42, 2.15))
    c3d.project_box_uv(er_out, scale=1.4)
    c3d.make_sphere("EarR_In", 0.062, (0.03, -0.012, 0.18), pink_in, parent=ear_r, segments=12, rings=10, scale=(0.55, 0.25, 1.85))
    ear_r.rotation_euler = (-0.12, 0.18, 0)

    # Fluffy white cotton tail
    tail = c3d.make_empty("Tail", (0, 0.27, 0.22), parent=body)
    c3d.make_sphere("TailPuff", 0.105, (0, 0.04, 0), white_m, parent=tail, segments=14, rings=10)

    # Cute paws touching ground (Z = 0)
    for name, loc in [("PawFL", (-0.12, -0.16, 0.055)), ("PawFR", (0.12, -0.16, 0.055)), ("PawBL", (-0.16, 0.12, 0.065)), ("PawBR", (0.16, 0.12, 0.065))]:
        p = c3d.make_sphere(name, 0.075, loc, white_m, parent=body, segments=12, rings=10, scale=(0.9, 1.35, 0.72))

    c3d.export_unity_fbx("hobbi_3d.fbx")


if __name__ == "__main__":
    c3d.generate_all_textures()
    build_ansunet()
    build_hobbi()
    print("[gen_characters] Done.")
