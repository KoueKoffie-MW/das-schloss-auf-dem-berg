"""
Generates 8 stylized 3D fairytale creatures & woodland animals for 'Das Schloss auf dem Berg'.
Run via: blender --background --python Tools/BlenderGen/gen_creatures.py
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import common_3d as c3d


def build_fairy(filename, dress_hex, wing_hex, hair_hex):
    c3d.reset_scene()
    skin_m = c3d.make_mat("Skin", c3d.hex_rgba("#FCE0D0"), roughness=0.65)
    dress_m = c3d.make_mat("FairyDress", c3d.hex_rgba(dress_hex), roughness=0.45, emission_rgba=c3d.hex_rgba(dress_hex), emission_strength=0.22)
    hair_m = c3d.make_mat("FairyHair", c3d.hex_rgba(hair_hex), roughness=0.62)
    wing_m = c3d.make_mat("FairyWing", c3d.hex_rgba(wing_hex), roughness=0.28, emission_rgba=c3d.hex_rgba(wing_hex), emission_strength=0.65)
    gold_m = c3d.make_mat("Gold", c3d.hex_rgba("#FFD166"), roughness=0.25, metallic=0.6, emission_rgba=c3d.hex_rgba("#FFBB33"), emission_strength=0.65)
    eye_m = c3d.make_mat("EyeDark", c3d.hex_rgba("#241B2E"), roughness=0.15)

    root = c3d.make_empty("Root", (0, 0, 0))
    body = c3d.make_empty("Body", (0, 0, 0.35), parent=root)

    # Flared petal skirt + bodice + tiny feet
    c3d.make_lathe("PetalSkirt", [(0.26, -0.14), (0.20, 0.02), (0.12, 0.14), (0.11, 0.28)], 18, (0, 0, 0), dress_m, parent=body)
    c3d.make_sphere("Head", 0.175, (0, 0, 0.43), skin_m, parent=body, segments=20, rings=14)
    c3d.make_sphere("HairCap", 0.185, (0, 0.03, 0.47), hair_m, parent=body, segments=18, rings=12, scale=(1.04, 1.0, 0.88))
    c3d.make_sphere("HairBun", 0.095, (0, 0.07, 0.63), hair_m, parent=body, segments=14, rings=10)
    for side in (-1, 1):
        c3d.make_sphere(f"Eye_{side}", 0.026, (side * 0.068, -0.16, 0.43), eye_m, parent=body, segments=10, rings=8)
        c3d.make_cylinder(f"Leg_{side}", 0.032, 0.16, (side * 0.055, 0, -0.20), skin_m, parent=body, verts=10)

    # Articulated fluttering wings
    wl = c3d.make_empty("WingL", (-0.09, 0.11, 0.24), parent=body)
    c3d.make_sphere("WL_Top", 0.19, (-0.18, 0.04, 0.08), wing_m, parent=wl, segments=14, rings=10, scale=(1.35, 0.14, 0.78))
    c3d.make_sphere("WL_Bot", 0.12, (-0.13, 0.04, -0.08), wing_m, parent=wl, segments=12, rings=8, scale=(1.15, 0.14, 0.68))

    wr = c3d.make_empty("WingR", (0.09, 0.11, 0.24), parent=body)
    c3d.make_sphere("WR_Top", 0.19, (0.18, 0.04, 0.08), wing_m, parent=wr, segments=14, rings=10, scale=(1.35, 0.14, 0.78))
    c3d.make_sphere("WR_Bot", 0.12, (0.13, 0.04, -0.08), wing_m, parent=wr, segments=12, rings=8, scale=(1.15, 0.14, 0.68))

    # Golden star wand
    c3d.make_cylinder("WandStick", 0.015, 0.34, (0.24, -0.12, 0.22), gold_m, parent=body, verts=10, rot=(0.3, 0.45, 0))
    c3d.make_sphere("WandStar", 0.065, (0.31, -0.17, 0.36), gold_m, parent=body, segments=10, rings=8, scale=(1.2, 0.6, 1.2))

    c3d.export_unity_fbx(filename)


def build_unicorn(filename, scale_f=1.0, mane_hexes=("#FF7EC8", "#C89BFF", "#7BDFFF")):
    c3d.reset_scene()
    coat_m = c3d.make_mat("UniCoat", c3d.hex_rgba("#FFF9FD"), roughness=0.50)
    hoof_m = c3d.make_mat("UniHoof", c3d.hex_rgba("#FF95CC"), roughness=0.40)
    gold_m = c3d.make_mat("Gold", c3d.hex_rgba("#FFD166"), roughness=0.22, metallic=0.65, emission_rgba=c3d.hex_rgba("#FFAA22"), emission_strength=0.45)
    eye_m = c3d.make_mat("EyeDark", c3d.hex_rgba("#1E1A2A"), roughness=0.12)
    white_m = c3d.make_mat("EyeHi", c3d.hex_rgba("#FFFFFF"), roughness=0.2)
    mane_mats = [c3d.make_mat(f"Mane_{i}", c3d.hex_rgba(hx), roughness=0.58) for i, hx in enumerate(mane_hexes)]

    root = c3d.make_empty("Root", (0, 0, 0))
    root.scale = (scale_f, scale_f, scale_f)
    body = c3d.make_empty("Body", (0, 0, 0), parent=root)

    # Rounded barrel torso
    c3d.make_sphere("Torso", 0.25, (0, 0.05, 0.48), coat_m, parent=body, segments=22, rings=16, scale=(0.92, 1.52, 0.92))
    # Graceful neck & head facing -Y
    c3d.make_cylinder("Neck", 0.135, 0.36, (0, -0.25, 0.72), coat_m, parent=body, verts=16, rot=(0.45, 0, 0))
    c3d.make_sphere("Head", 0.175, (0, -0.37, 0.90), coat_m, parent=body, segments=20, rings=14, scale=(0.92, 1.18, 0.94))
    c3d.make_sphere("Snout", 0.115, (0, -0.53, 0.85), hoof_m, parent=body, segments=16, rings=12, scale=(0.9, 1.0, 0.78))

    # Eyes & ears & golden horn
    for side in (-1, 1):
        c3d.make_sphere(f"Eye_{side}", 0.036, (side * 0.13, -0.44, 0.92), eye_m, parent=body, segments=10, rings=8)
        c3d.make_sphere(f"EyeHi_{side}", 0.013, (side * 0.145, -0.46, 0.94), white_m, parent=body, segments=8, rings=6)
        c3d.make_cone(f"Ear_{side}", 0.052, 0.01, 0.13, (side * 0.10, -0.30, 1.07), coat_m, parent=body, rot=(0.1, -side * 0.25, 0))
    c3d.make_cone("Horn", 0.044, 0.008, 0.28, (0, -0.45, 1.14), gold_m, parent=body, rot=(0.48, 0, 0))

    # Rainbow/pastel mane puffs along neck
    for i in range(5):
        c3d.make_sphere(f"ManePuff_{i}", 0.088 - i * 0.006, (0, -0.27 + i * 0.06, 0.99 - i * 0.075), mane_mats[i % len(mane_mats)], parent=body, segments=12, rings=10, scale=(0.75, 1.1, 1.0))

    # Articulated fluffy rainbow tail
    tail = c3d.make_empty("Tail", (0, 0.41, 0.52), parent=body)
    for i in range(3):
        c3d.make_sphere(f"Tail_{i}", 0.105 - i * 0.015, (0, 0.09 + i * 0.06, -i * 0.11), mane_mats[i % len(mane_mats)], parent=tail, segments=12, rings=10, scale=(0.82, 1.05, 1.25))

    # 4 legs with pink hooves touching ground (Z=0)
    legs = [(-0.14, -0.18), (0.14, -0.18), (-0.14, 0.26), (0.14, 0.26)]
    for i, (lx, ly) in enumerate(legs):
        c3d.make_cylinder(f"Leg_{i}", 0.068, 0.34, (lx, ly, 0.21), coat_m, parent=body, verts=14)
        c3d.make_cylinder(f"Hoof_{i}", 0.074, 0.085, (lx, ly, 0.042), hoof_m, parent=body, verts=14)

    c3d.export_unity_fbx(filename)


def build_fawn():
    c3d.reset_scene()
    fur_m = c3d.make_mat("FawnSpots", roughness=0.72, tex_name="tex_fawn_spots.png")
    caramel_m = c3d.make_mat("FawnCaramel", c3d.hex_rgba("#C98E5B"), roughness=0.72)
    cream_m = c3d.make_mat("FawnCream", c3d.hex_rgba("#FFF2E0"), roughness=0.75)
    nose_m = c3d.make_mat("NoseDark", c3d.hex_rgba("#4A2F26"), roughness=0.35)
    eye_m = c3d.make_mat("EyeDark", c3d.hex_rgba("#1E1714"), roughness=0.14)

    root = c3d.make_empty("Root", (0, 0, 0))
    body = c3d.make_empty("Body", (0, 0, 0), parent=root)

    t = c3d.make_sphere("Torso", 0.22, (0, 0.04, 0.44), fur_m, parent=body, segments=20, rings=14, scale=(0.88, 1.48, 0.88))
    c3d.project_box_uv(t, scale=1.4)
    c3d.make_sphere("Belly", 0.16, (0, 0.04, 0.36), cream_m, parent=body, segments=14, rings=10, scale=(0.85, 1.35, 0.65))
    c3d.make_cylinder("Neck", 0.10, 0.32, (0, -0.22, 0.64), caramel_m, parent=body, verts=14, rot=(0.42, 0, 0))
    c3d.make_sphere("Head", 0.165, (0, -0.34, 0.80), caramel_m, parent=body, segments=18, rings=14, scale=(0.94, 1.15, 0.92))
    c3d.make_sphere("Snout", 0.095, (0, -0.49, 0.76), cream_m, parent=body, segments=14, rings=10, scale=(0.9, 1.05, 0.75))
    c3d.make_sphere("Nose", 0.032, (0, -0.57, 0.77), nose_m, parent=body, segments=10, rings=8)

    for side in (-1, 1):
        c3d.make_sphere(f"Eye_{side}", 0.034, (side * 0.12, -0.40, 0.82), eye_m, parent=body, segments=10, rings=8)
        c3d.make_sphere(f"Ear_{side}", 0.068, (side * 0.17, -0.28, 0.92), caramel_m, parent=body, segments=12, rings=8, scale=(1.25, 0.45, 0.72))

    tail = c3d.make_empty("Tail", (0, 0.35, 0.48), parent=body)
    c3d.make_sphere("TailPuff", 0.075, (0, 0.04, 0.04), cream_m, parent=tail, segments=10, rings=8, scale=(0.85, 1.1, 1.3))

    for i, (lx, ly) in enumerate([(-0.12, -0.15), (0.12, -0.15), (-0.12, 0.22), (0.12, 0.22)]):
        c3d.make_cylinder(f"Leg_{i}", 0.052, 0.34, (lx, ly, 0.20), caramel_m, parent=body, verts=12)
        c3d.make_cylinder(f"Hoof_{i}", 0.056, 0.06, (lx, ly, 0.03), nose_m, parent=body, verts=12)

    c3d.export_unity_fbx("creature_animal_fawn.fbx")


def build_hedgehog():
    c3d.reset_scene()
    spine_m = c3d.make_mat("HedgeSpine", c3d.hex_rgba("#7C5340"), roughness=0.82)
    face_m = c3d.make_mat("HedgeFace", c3d.hex_rgba("#F2D2B8"), roughness=0.72)
    nose_m = c3d.make_mat("HedgeNose", c3d.hex_rgba("#382320"), roughness=0.35)
    eye_m = c3d.make_mat("EyeDark", c3d.hex_rgba("#1A1312"), roughness=0.14)

    root = c3d.make_empty("Root", (0, 0, 0))
    body = c3d.make_empty("Body", (0, 0, 0), parent=root)

    # Plump spiny back dome
    c3d.make_sphere("SpineDome", 0.26, (0, 0.05, 0.24), spine_m, parent=body, segments=20, rings=14, scale=(1.02, 1.18, 0.88))
    # Cute tuft cones on spine dome
    for ring_z, rad, cnt in [(0.38, 0.16, 7), (0.28, 0.24, 9)]:
        for i in range(cnt):
            a = (i / cnt) * math.pi * 2.0
            if math.sin(a) < -0.55:
                continue  # leave face clear
            c3d.make_cone(f"Tuft_{int(ring_z*100)}_{i}", 0.06, 0.01, 0.11, (math.cos(a) * rad, 0.05 + math.sin(a) * rad, ring_z), spine_m, parent=body, rot=(-math.sin(a) * 0.7, math.cos(a) * 0.7, 0))

    # Creamy face & pointed cute snout
    c3d.make_sphere("Face", 0.175, (0, -0.18, 0.18), face_m, parent=body, segments=18, rings=12, scale=(1.0, 1.15, 0.85))
    c3d.make_sphere("Nose", 0.042, (0, -0.37, 0.18), nose_m, parent=body, segments=10, rings=8)
    for side in (-1, 1):
        c3d.make_sphere(f"Eye_{side}", 0.032, (side * 0.095, -0.29, 0.23), eye_m, parent=body, segments=10, rings=8)
        c3d.make_sphere(f"Ear_{side}", 0.048, (side * 0.15, -0.14, 0.30), face_m, parent=body, segments=10, rings=8, scale=(1.0, 0.5, 1.0))
        c3d.make_sphere(f"PawF_{side}", 0.055, (side * 0.14, -0.14, 0.045), face_m, parent=body, segments=10, rings=8)
        c3d.make_sphere(f"PawB_{side}", 0.058, (side * 0.15, 0.18, 0.048), face_m, parent=body, segments=10, rings=8)

    c3d.export_unity_fbx("creature_animal_hedgehog.fbx")


def build_fox():
    c3d.reset_scene()
    org_m = c3d.make_mat("FoxOrange", c3d.hex_rgba("#F27D3B"), roughness=0.68)
    cream_m = c3d.make_mat("FoxCream", c3d.hex_rgba("#FFF4E6"), roughness=0.72)
    dark_m = c3d.make_mat("FoxDark", c3d.hex_rgba("#3D251E"), roughness=0.45)

    root = c3d.make_empty("Root", (0, 0, 0))
    body = c3d.make_empty("Body", (0, 0, 0), parent=root)

    c3d.make_sphere("Torso", 0.20, (0, 0.04, 0.32), org_m, parent=body, segments=20, rings=14, scale=(0.94, 1.38, 0.88))
    c3d.make_sphere("Chest", 0.14, (0, -0.18, 0.34), cream_m, parent=body, segments=14, rings=10)
    c3d.make_sphere("Head", 0.205, (0, -0.24, 0.56), org_m, parent=body, segments=20, rings=14, scale=(1.12, 1.0, 0.90))
    c3d.make_sphere("Snout", 0.115, (0, -0.40, 0.50), cream_m, parent=body, segments=14, rings=10, scale=(1.05, 1.15, 0.72))
    c3d.make_sphere("Nose", 0.036, (0, -0.52, 0.52), dark_m, parent=body, segments=10, rings=8)
    for side in (-1, 1):
        c3d.make_sphere(f"Eye_{side}", 0.032, (side * 0.10, -0.40, 0.58), dark_m, parent=body, segments=10, rings=8)
        c3d.make_cone(f"Ear_{side}", 0.08, 0.015, 0.19, (side * 0.14, -0.22, 0.77), org_m, parent=body, rot=(0, -side * 0.22, 0))
        c3d.make_cylinder(f"LegF_{side}", 0.052, 0.24, (side * 0.11, -0.14, 0.14), org_m, parent=body, verts=12)
        c3d.make_cylinder(f"PawF_{side}", 0.056, 0.07, (side * 0.11, -0.14, 0.035), dark_m, parent=body, verts=12)
        c3d.make_cylinder(f"LegB_{side}", 0.056, 0.24, (side * 0.12, 0.20, 0.14), org_m, parent=body, verts=12)
        c3d.make_cylinder(f"PawB_{side}", 0.058, 0.07, (side * 0.12, 0.20, 0.035), dark_m, parent=body, verts=12)

    tail = c3d.make_empty("Tail", (0, 0.30, 0.30), parent=body)
    c3d.make_sphere("TailBase", 0.125, (0, 0.14, 0.08), org_m, parent=tail, segments=14, rings=10, scale=(0.88, 1.45, 0.88))
    c3d.make_sphere("TailTip", 0.095, (0, 0.28, 0.16), cream_m, parent=tail, segments=12, rings=10)

    c3d.export_unity_fbx("creature_animal_fox.fbx")


def build_squirrel():
    c3d.reset_scene()
    fur_m = c3d.make_mat("SqFur", c3d.hex_rgba("#C46C3B"), roughness=0.72)
    cream_m = c3d.make_mat("SqCream", c3d.hex_rgba("#FFEFDC"), roughness=0.74)
    dark_m = c3d.make_mat("SqDark", c3d.hex_rgba("#2B1C16"), roughness=0.20)
    acorn_m = c3d.make_mat("GoldAcorn", c3d.hex_rgba("#E8B058"), roughness=0.35, metallic=0.2)

    root = c3d.make_empty("Root", (0, 0, 0))
    body = c3d.make_empty("Body", (0, 0, 0), parent=root)

    c3d.make_sphere("Torso", 0.185, (0, 0.0, 0.24), fur_m, parent=body, segments=18, rings=14, scale=(0.95, 0.95, 1.15))
    c3d.make_sphere("Belly", 0.135, (0, -0.10, 0.23), cream_m, parent=body, segments=14, rings=10, scale=(0.85, 0.65, 1.05))
    c3d.make_sphere("Head", 0.17, (0, -0.04, 0.49), fur_m, parent=body, segments=18, rings=14, scale=(1.06, 0.96, 0.94))
    c3d.make_sphere("Nose", 0.028, (0, -0.20, 0.47), dark_m, parent=body, segments=10, rings=8)
    for side in (-1, 1):
        c3d.make_sphere(f"Eye_{side}", 0.032, (side * 0.088, -0.17, 0.51), dark_m, parent=body, segments=10, rings=8)
        c3d.make_sphere(f"Ear_{side}", 0.056, (side * 0.13, 0.0, 0.63), fur_m, parent=body, segments=10, rings=8, scale=(0.65, 0.45, 1.2))
        c3d.make_sphere(f"Foot_{side}", 0.068, (side * 0.11, -0.08, 0.048), fur_m, parent=body, segments=10, rings=8, scale=(0.88, 1.4, 0.7))

    # Holding cute golden acorn
    c3d.make_sphere("Acorn", 0.072, (0, -0.20, 0.29), acorn_m, parent=body, segments=12, rings=10)

    # Big signature curled fluffy tail!
    tail = c3d.make_empty("Tail", (0, 0.16, 0.16), parent=body)
    pts = [(0, 0.02, 0.0), (0, 0.19, 0.14), (0, 0.24, 0.42), (0, 0.14, 0.64), (0, 0.24, 0.70)]
    rads = [0.09, 0.145, 0.17, 0.145, 0.08]
    c3d.make_tube("FluffyTail", pts, rads, fur_m, parent=tail, segs=14)

    c3d.export_unity_fbx("creature_animal_squirrel.fbx")


if __name__ == "__main__":
    build_fairy("creature_fairy_pink.fbx", "#FF7DC4", "#FFE0F4", "#8D5A40")
    build_fairy("creature_fairy_mint.fbx", "#7BE8C6", "#DCFFF4", "#F2C76E")
    build_unicorn("creature_unicorn_white.fbx", 1.0, ("#FF7EC8", "#C89BFF", "#7BDFFF"))
    build_unicorn("creature_unicorn_foal.fbx", 0.78, ("#FFB5DA", "#FFE588", "#9AEBFF"))
    build_fawn()
    build_hedgehog()
    build_fox()
    build_squirrel()
    print("[gen_creatures] Done.")
