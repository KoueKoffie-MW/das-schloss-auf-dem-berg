"""
Generates 6 stylized pastel fairytale 3D furniture models for the live 3D Cutaway Castle Dollhouse
in 'Das Schloss auf dem Berg' (Blender 5.3).
Run via: blender --background --python Tools/BlenderGen/gen_dollhouse.py
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import common_3d as c3d


def build_throne():
    c3d.reset_scene()
    velvet_m = c3d.make_mat("ThronePink", c3d.hex_rgba("#F25CA2"), roughness=0.58)
    cushion_m = c3d.make_mat("ThroneCushion", c3d.hex_rgba("#FF95C8"), roughness=0.64)
    gold_m = c3d.make_mat("Gold", c3d.hex_rgba("#FFD166"), roughness=0.22, metallic=0.68, emission_rgba=c3d.hex_rgba("#FFAA22"), emission_strength=0.22)
    cream_m = c3d.make_mat("ThroneWood", c3d.hex_rgba("#FFF2F7"), roughness=0.45)

    root = c3d.make_empty("Root", (0, 0, 0))
    # Pedestal legs
    for lx in (-0.40, 0.40):
        for ly in (-0.34, 0.34):
            c3d.make_cylinder(f"Leg_{lx}_{ly}", 0.065, 0.30, (lx, ly, 0.15), gold_m, parent=root, verts=14)
    # Seat frame & plush velvet cushion
    c3d.make_rounded_box("SeatBase", (0.98, 0.84, 0.18), (0, 0, 0.34), cream_m, parent=root, bevel=0.04)
    c3d.make_rounded_box("SeatCushion", (0.86, 0.74, 0.14), (0, -0.02, 0.46), cushion_m, parent=root, bevel=0.05)
    # Curved armrests
    for side in (-1, 1):
        c3d.make_rounded_box(f"Arm_{side}", (0.14, 0.72, 0.32), (side * 0.44, 0.04, 0.62), gold_m, parent=root, bevel=0.04)
        c3d.make_sphere(f"ArmCap_{side}", 0.095, (side * 0.44, -0.32, 0.74), gold_m, parent=root, segments=14, rings=10)
    # Tall royal velvet backrest + golden frame + crown crest
    c3d.make_rounded_box("BackFrame", (1.02, 0.16, 1.38), (0, 0.36, 1.08), gold_m, parent=root, bevel=0.05)
    c3d.make_rounded_box("BackVelvet", (0.86, 0.14, 1.24), (0, 0.31, 1.08), velvet_m, parent=root, bevel=0.06)
    c3d.make_sphere("BackArch", 0.48, (0, 0.34, 1.66), velvet_m, parent=root, segments=18, rings=12, scale=(1.02, 0.22, 0.56))
    c3d.make_torus("BackArchRim", 0.46, 0.045, (0, 0.34, 1.64), gold_m, parent=root, rot=(math.pi * 0.5, 0, 0), scale=(1.02, 0.58, 0.7))
    # Crown crest atop throne
    for i, (cx, cz, h) in enumerate([(-0.18, 1.98, 0.20), (0.0, 2.04, 0.28), (0.18, 1.98, 0.20)]):
        c3d.make_cone(f"Crest_{i}", 0.07, 0.015, h, (cx, 0.33, cz), gold_m, parent=root, verts=12)
        c3d.make_sphere(f"CrestGem_{i}", 0.042, (cx, 0.33, cz + h * 0.52), cushion_m, parent=root, segments=10, rings=8)

    c3d.export_unity_fbx("doll_throne_3d.fbx")


def build_mirror():
    c3d.reset_scene()
    gold_m = c3d.make_mat("Gold", c3d.hex_rgba("#FFD166"), roughness=0.20, metallic=0.72, emission_rgba=c3d.hex_rgba("#FFAA22"), emission_strength=0.20)
    glass_m = c3d.make_mat("MirrorGlass", c3d.hex_rgba("#CCF3FF"), roughness=0.08, metallic=0.25, emission_rgba=c3d.hex_rgba("#D6F4FF"), emission_strength=0.45)
    pink_m = c3d.make_mat("MirrorBow", c3d.hex_rgba("#FF77B7"), roughness=0.48)
    cream_m = c3d.make_mat("MirrorCream", c3d.hex_rgba("#FFF5FA"), roughness=0.45)

    root = c3d.make_empty("Root", (0, 0, 0))
    # Wide stable feet & pillars
    c3d.make_rounded_box("Base", (1.10, 0.44, 0.14), (0, 0, 0.07), cream_m, parent=root, bevel=0.04)
    for side in (-1, 1):
        c3d.make_cylinder(f"Post_{side}", 0.06, 1.35, (side * 0.50, 0, 0.78), gold_m, parent=root, verts=16)
        c3d.make_sphere(f"PostCap_{side}", 0.085, (side * 0.50, 0, 1.48), gold_m, parent=root, segments=14, rings=10)
    # Ornate oval mirror frame & sparkling glass
    c3d.make_sphere("BackPlate", 0.48, (0, 0.04, 1.08), gold_m, parent=root, segments=26, rings=18, scale=(0.94, 0.14, 1.48))
    c3d.make_sphere("GlassFace", 0.40, (0, -0.02, 1.08), glass_m, parent=root, segments=24, rings=18, scale=(0.90, 0.08, 1.44))
    c3d.make_torus("MirrorRim", 0.46, 0.048, (0, -0.02, 1.08), gold_m, parent=root, rot=(math.pi * 0.5, 0, 0), scale=(0.94, 1.48, 0.85), maj_seg=28, min_seg=12)
    # Cute pink ribbon bow crest at top
    c3d.make_sphere("BowC", 0.07, (0, -0.08, 1.78), pink_m, parent=root, segments=12, rings=8)
    for side in (-1, 1):
        c3d.make_sphere(f"BowLoop_{side}", 0.12, (side * 0.13, -0.07, 1.80), pink_m, parent=root, segments=14, rings=10, scale=(1.15, 0.45, 0.75))

    c3d.export_unity_fbx("doll_mirror_3d.fbx")


def build_tea_table():
    c3d.reset_scene()
    table_m = c3d.make_mat("TeaTableWhite", c3d.hex_rgba("#FFF7FB"), roughness=0.45)
    cloth_m = c3d.make_mat("TeaClothPink", c3d.hex_rgba("#FFAAD3"), roughness=0.62)
    gold_m = c3d.make_mat("Gold", c3d.hex_rgba("#FFD166"), roughness=0.22, metallic=0.65)
    pot_m = c3d.make_mat("TeapotRose", c3d.hex_rgba("#FF6BB0"), roughness=0.24)
    cup_m = c3d.make_mat("TeacupMint", c3d.hex_rgba("#A2E8DC"), roughness=0.28)
    cake_m = c3d.make_mat("CupcakeBase", c3d.hex_rgba("#E0A978"), roughness=0.72)
    frost_m = c3d.make_mat("FrostingPink", c3d.hex_rgba("#FF82C2"), roughness=0.42)
    cherry_m = c3d.make_mat("CherryRed", c3d.hex_rgba("#F03E5E"), roughness=0.20)

    root = c3d.make_empty("Root", (0, 0, 0))
    # Sculpted pedestal table resting at Z = 0
    c3d.make_cylinder("BaseFoot", 0.46, 0.10, (0, 0, 0.05), table_m, parent=root, verts=24)
    c3d.make_cylinder("Pedestal", 0.14, 0.62, (0, 0, 0.36), table_m, parent=root, verts=20)
    c3d.make_torus("PedRing", 0.18, 0.04, (0, 0, 0.36), gold_m, parent=root)
    c3d.make_cylinder("TableTop", 0.86, 0.10, (0, 0, 0.68), cloth_m, parent=root, verts=32)
    c3d.make_torus("TableTrim", 0.86, 0.045, (0, 0, 0.67), gold_m, parent=root, maj_seg=32, min_seg=10)

    # Articulated Teapot child pivot so Unity tilts it to pour tea!
    pot = c3d.make_empty("Teapot", (-0.24, 0.08, 0.74), parent=root)
    c3d.make_sphere("PotBody", 0.175, (0, 0, 0.15), pot_m, parent=pot, segments=20, rings=14, scale=(1.08, 1.08, 0.90))
    c3d.make_cylinder("PotLid", 0.095, 0.04, (0, 0, 0.29), gold_m, parent=pot, verts=16)
    c3d.make_sphere("PotKnob", 0.042, (0, 0, 0.34), gold_m, parent=pot, segments=10, rings=8)
    c3d.make_tube("PotSpout", [(0.14, 0, 0.12), (0.24, 0, 0.18), (0.29, 0, 0.25)], [0.048, 0.036, 0.026], pot_m, parent=pot, segs=12)
    c3d.make_torus("PotHandle", 0.10, 0.026, (-0.19, 0, 0.16), gold_m, parent=pot, rot=(math.pi * 0.5, 0, 0), maj_seg=18, min_seg=8)

    # Two cute pastel teacups & saucers
    for i, (cx, cy) in enumerate([(-0.44, -0.34), (0.44, -0.32)]):
        c3d.make_cylinder(f"Saucer_{i}", 0.14, 0.025, (cx, cy, 0.745), table_m, parent=root, verts=18)
        c3d.make_cylinder(f"Cup_{i}", 0.085, 0.11, (cx, cy, 0.805), cup_m, parent=root, verts=18)
        c3d.make_torus(f"CupRim_{i}", 0.086, 0.012, (cx, cy, 0.86), gold_m, parent=root, maj_seg=18, min_seg=8)

    # Tiered golden plate of frosted cupcakes!
    plate = c3d.make_empty("Cupcakes", (0.26, 0.16, 0.73), parent=root)
    c3d.make_cylinder("CakePlate", 0.24, 0.03, (0, 0, 0.02), gold_m, parent=plate, verts=22)
    for i, (kx, ky) in enumerate([(-0.10, -0.04), (0.10, -0.04), (0.0, 0.10)]):
        c3d.make_cone(f"CakeWrap_{i}", 0.062, 0.082, 0.09, (kx, ky, 0.075), cake_m, parent=plate, verts=14)
        c3d.make_sphere(f"Frost_{i}", 0.082, (kx, ky, 0.14), frost_m, parent=plate, segments=14, rings=10, scale=(1.0, 1.0, 0.72))
        c3d.make_sphere(f"Cherry_{i}", 0.026, (kx, ky, 0.205), cherry_m, parent=plate, segments=10, rings=8)

    c3d.export_unity_fbx("doll_tea_table_3d.fbx")


def build_tea_chair():
    c3d.reset_scene()
    wood_m = c3d.make_mat("ChairWhite", c3d.hex_rgba("#FFF5FA"), roughness=0.45)
    cush_m = c3d.make_mat("ChairPink", c3d.hex_rgba("#FF95C8"), roughness=0.62)
    gold_m = c3d.make_mat("Gold", c3d.hex_rgba("#FFD166"), roughness=0.25, metallic=0.60)

    root = c3d.make_empty("Root", (0, 0, 0))
    for lx in (-0.22, 0.22):
        for ly in (-0.20, 0.20):
            c3d.make_cylinder(f"Leg_{lx}_{ly}", 0.042, 0.42, (lx, ly, 0.21), wood_m, parent=root, verts=12)
            c3d.make_sphere(f"Foot_{lx}_{ly}", 0.048, (lx, ly, 0.045), gold_m, parent=root, segments=10, rings=8)
    c3d.make_cylinder("Seat", 0.30, 0.10, (0, 0, 0.44), cush_m, parent=root, verts=22)
    c3d.make_torus("SeatRim", 0.30, 0.028, (0, 0, 0.42), gold_m, parent=root, maj_seg=22, min_seg=8)
    for side in (-1, 1):
        c3d.make_cylinder(f"BackPost_{side}", 0.036, 0.56, (side * 0.20, 0.24, 0.72), wood_m, parent=root, verts=12)
    c3d.make_sphere("BackHeart", 0.24, (0, 0.24, 0.86), cush_m, parent=root, segments=18, rings=12, scale=(1.05, 0.22, 0.85))
    c3d.make_torus("BackRim", 0.24, 0.028, (0, 0.24, 0.86), gold_m, parent=root, rot=(math.pi * 0.5, 0, 0), scale=(1.05, 0.85, 0.8))

    c3d.export_unity_fbx("doll_tea_chair_3d.fbx")


def build_bed():
    c3d.reset_scene()
    frame_m = c3d.make_mat("BedCream", c3d.hex_rgba("#FFF4FA"), roughness=0.44)
    gold_m = c3d.make_mat("Gold", c3d.hex_rgba("#FFD166"), roughness=0.22, metallic=0.68)
    quilt_m = c3d.make_mat("BedQuilt", c3d.hex_rgba("#FF82C2"), roughness=0.66)
    sheet_m = c3d.make_mat("BedSheet", c3d.hex_rgba("#FFFBFD"), roughness=0.72)
    canopy_m = c3d.make_mat("BedCanopy", c3d.hex_rgba("#E0C4FF"), roughness=0.60)
    pillow_m = c3d.make_mat("BedPillow", c3d.hex_rgba("#FFF6FC"), roughness=0.74)

    root = c3d.make_empty("Root", (0, 0, 0))
    # Plush bed frame resting on Z = 0
    c3d.make_rounded_box("BaseFrame", (2.10, 1.56, 0.34), (0, 0, 0.26), frame_m, parent=root, bevel=0.05)
    c3d.make_rounded_box("Mattress", (1.96, 1.42, 0.24), (0, 0, 0.46), sheet_m, parent=root, bevel=0.06)
    # Quilted pink blanket folded across lower 2/3 of bed
    c3d.make_rounded_box("Blanket", (1.42, 1.48, 0.20), (0.28, 0, 0.54), quilt_m, parent=root, bevel=0.07)
    c3d.make_rounded_box("BlanketCuff", (0.22, 1.49, 0.14), (-0.36, 0, 0.60), sheet_m, parent=root, bevel=0.05)
    # Two fluffy cream pillows at head end (-X)
    for py in (-0.32, 0.32):
        c3d.make_sphere(f"Pillow_{py}", 0.28, (-0.70, py, 0.68), pillow_m, parent=root, segments=18, rings=12, scale=(0.82, 1.08, 0.46), rot=(0, 0.22, 0))
    # Headboard with golden arch
    c3d.make_rounded_box("Headboard", (0.16, 1.56, 1.05), (-1.04, 0, 0.62), frame_m, parent=root, bevel=0.05)
    c3d.make_sphere("HeadCrest", 0.50, (-1.04, 0, 1.08), quilt_m, parent=root, segments=18, rings=12, scale=(0.18, 1.22, 0.45))
    # 4 canopy posts with golden finials
    for px in (-1.00, 1.00):
        for py in (-0.74, 0.74):
            c3d.make_cylinder(f"Post_{px}_{py}", 0.068, 2.05, (px, py, 1.025), gold_m, parent=root, verts=16)
            c3d.make_sphere(f"Finial_{px}_{py}", 0.10, (px, py, 2.12), gold_m, parent=root, segments=14, rings=10)
    # Pastel scalloped canopy roof
    c3d.make_rounded_box("CanopyTop", (2.16, 1.62, 0.14), (0, 0, 2.02), canopy_m, parent=root, bevel=0.05)
    for py in (-0.80, 0.80):
        for i in range(6):
            sx = -0.82 + i * 0.33
            c3d.make_sphere(f"Scallop_{py}_{i}", 0.16, (sx, py, 1.90), quilt_m if i % 2 == 0 else canopy_m, parent=root, segments=12, rings=8, scale=(1.1, 0.28, 0.75))

    c3d.export_unity_fbx("doll_bed_3d.fbx")


def build_lamp():
    c3d.reset_scene()
    stand_m = c3d.make_mat("NightstandCream", c3d.hex_rgba("#FFF5FA"), roughness=0.45)
    trim_m = c3d.make_mat("NightstandPink", c3d.hex_rgba("#FFA3CE"), roughness=0.50)
    gold_m = c3d.make_mat("Gold", c3d.hex_rgba("#FFD166"), roughness=0.22, metallic=0.68)
    glow_m = c3d.make_mat("LampGlow", c3d.hex_rgba("#FFEFA8"), roughness=0.25, emission_rgba=c3d.hex_rgba("#FFD260"), emission_strength=1.2)

    root = c3d.make_empty("Root", (0, 0, 0))
    # Cute rounded nightstand
    c3d.make_rounded_box("StandBody", (0.72, 0.62, 0.68), (0, 0, 0.36), stand_m, parent=root, bevel=0.05)
    c3d.make_rounded_box("Drawer", (0.58, 0.08, 0.24), (0, -0.29, 0.46), trim_m, parent=root, bevel=0.025)
    c3d.make_sphere("Knob", 0.048, (0, -0.35, 0.46), gold_m, parent=root, segments=12, rings=8)
    c3d.make_rounded_box("StandTop", (0.80, 0.68, 0.08), (0, 0, 0.72), trim_m, parent=root, bevel=0.03)
    # Bedside glowing star lamp
    c3d.make_cylinder("LampBase", 0.14, 0.06, (0, 0, 0.79), gold_m, parent=root, verts=16)
    c3d.make_cylinder("LampStem", 0.042, 0.32, (0, 0, 0.96), gold_m, parent=root, verts=12)
    c3d.make_cone("LampShade", 0.24, 0.13, 0.28, (0, 0, 1.20), glow_m, parent=root, verts=22)
    c3d.make_sphere("LampStar", 0.065, (0, 0, 1.38), gold_m, parent=root, segments=12, rings=8)

    c3d.export_unity_fbx("doll_lamp_3d.fbx")


if __name__ == "__main__":
    build_throne()
    build_mirror()
    build_tea_table()
    build_tea_chair()
    build_bed()
    build_lamp()
    print("[gen_dollhouse] Done.")
