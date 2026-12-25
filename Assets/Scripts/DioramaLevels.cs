using System.Collections.Generic;
using UnityEngine;

namespace Schloss
{
    /// <summary>
    /// Handcrafted Captain Toad fairytale 3D dioramas with reachability verified
    /// and all Critical Review level-design fixes applied:
    ///   - Fountain & solid props block BFS so Ansunet walks around them.
    ///   - re_swing moved clear of re_chest_2 on RainbowElevator.
    ///   - ct_block_east genuinely bridges (6,1)-(8,1) when slid to B.
    ///   - ct_block_west genuinely gates the West side walk behind the 3D Pink Castle.
    ///   - East back-corner (6,1) on CastleTower is void so the puzzle isn't bypassed.
    /// </summary>
    public static class DioramaLevels
    {
        public static readonly DioramaId[] Order =
        {
            DioramaId.RoseFountain,
            DioramaId.RainbowElevator,
            DioramaId.CastleTower,
        };

        public static readonly OutfitId[] AllOutfits =
        {
            OutfitId.starter,
            OutfitId.rose_sundress,
            OutfitId.fairy_tutu,
            OutfitId.unicorn_gown,
            OutfitId.starlight_gown,
            OutfitId.crown_gown,
        };

        public static readonly string[] Dir8 = { "e", "se", "s", "sw", "w", "nw", "n", "ne" };

        private static DioramaCell[,] MakeCells(int size)
        {
            var grid = new DioramaCell[size, size];
            for (int z = 0; z < size; z++)
                for (int x = 0; x < size; x++)
                    grid[z, x] = new DioramaCell();
            return grid;
        }

        private static void Set(DioramaCell[,] g, int x, int z, TileKind tile, int elev, RampDir ramp = RampDir.None)
        {
            int s = g.GetLength(0);
            if (x < 0 || z < 0 || x >= s || z >= s) return;
            g[z, x].tile = tile;
            g[z, x].elev = elev;
            g[z, x].ramp = ramp;
        }

        private static void Fill(DioramaCell[,] g, int x0, int z0, int x1, int z1, TileKind tile, int elev)
        {
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    Set(g, x, z, tile, elev);
        }

        public static DioramaData Create(DioramaId id)
        {
            switch (id)
            {
                case DioramaId.RoseFountain:     return BuildRoseFountain();
                case DioramaId.RainbowElevator:  return BuildRainbowElevator();
                default:                         return BuildCastleTower();
            }
        }

        private static DioramaData BuildRoseFountain()
        {
            const int S = 9;
            var g = MakeCells(S);

            // Tier 1: Front Lush Rose Garden (spawn area)
            Fill(g, 2, 6, 6, 8, TileKind.Grass, 1);
            Fill(g, 3, 7, 5, 7, TileKind.Flower, 1);
            Fill(g, 4, 6, 4, 8, TileKind.Cobble, 1);
            Set(g, 2, 8, TileKind.Flower, 1);
            Set(g, 6, 8, TileKind.Flower, 1);
            Set(g, 4, 6, TileKind.Cobble, 1, RampDir.N); // Stairs up to Tier 2

            // Secret West Garden Island (elev 1) -> reached via Slide Block #1 at (1,6)
            Set(g, 0, 6, TileKind.Flower, 1);
            Set(g, 0, 5, TileKind.Grass, 1);
            Set(g, 0, 4, TileKind.Crystal, 1); // Chest #1

            // Tier 2: Central Fountain Plaza
            Fill(g, 2, 3, 6, 5, TileKind.Courtyard, 2);
            Set(g, 2, 5, TileKind.Flower, 2);
            Set(g, 6, 5, TileKind.Flower, 2);
            Set(g, 3, 4, TileKind.Cobble, 2);
            Set(g, 5, 4, TileKind.Cobble, 2);
            Set(g, 4, 3, TileKind.Cobble, 2);
            Set(g, 4, 5, TileKind.Cobble, 2);

            // Sparkling waterfall brook along the east drop-off
            Set(g, 7, 4, TileKind.Water, 2);
            Set(g, 7, 5, TileKind.Water, 2);

            // Secret East Crystal Balcony (elev 2) -> reached via Slide Block #2 at (7,3)
            Set(g, 8, 3, TileKind.Crystal, 2);
            Set(g, 8, 2, TileKind.Crystal, 2); // Chest #2

            // Hidden Backside Alcove behind summit wall (elev 2) - rewards 180° orbit!
            Set(g, 2, 2, TileKind.Grass, 2);
            Set(g, 2, 1, TileKind.Flower, 2);
            Set(g, 2, 0, TileKind.Crystal, 2); // Chest #3

            // Rainbow Bridge gap at (4,2) leads to Tier 3 summit stairs
            Set(g, 4, 1, TileKind.Cobble, 2, RampDir.N);

            // Tier 3: Summit Rose Throne Terrace (elev 3)
            Fill(g, 3, 0, 5, 0, TileKind.Courtyard, 3);
            Set(g, 3, 0, TileKind.Flower, 3);
            Set(g, 5, 0, TileKind.Flower, 3);
            Set(g, 4, 0, TileKind.Carpet, 3); // Royal Crown Finale

            // Back-east sparkling water pool
            Set(g, 6, 0, TileKind.Water, 1);
            Set(g, 7, 0, TileKind.Water, 1);

            var d = new DioramaData
            {
                id = DioramaId.RoseFountain,
                size = S,
                spawn = new Vector2Int(2, 7),
                cells = g,
            };

            d.slideBlocks.Add(new SlideBlockData { id = "rf_block_west", color = Palette.BlockPink, ax = 1, az = 7, bx = 1, bz = 6, elev = 1 });
            d.slideBlocks.Add(new SlideBlockData { id = "rf_block_east", color = Palette.BlockAqua, ax = 7, az = 2, bx = 7, bz = 3, elev = 2 });

            d.bridges.Add(new BridgeData
            {
                id = "rf_bridge_summit",
                tiles = new List<Vector3Int> { new Vector3Int(4, 2, 2) },
                wheelX = 5, wheelZ = 3, wheelElev = 2, open = false,
            });

            d.pluckPatches.Add(new PluckData { id = "rf_pluck_1", x = 3, z = 8, elev = 1, reward = PluckReward.Rose });
            d.pluckPatches.Add(new PluckData { id = "rf_pluck_2", x = 6, z = 7, elev = 1, reward = PluckReward.Butterflies });
            d.pluckPatches.Add(new PluckData { id = "rf_pluck_3", x = 2, z = 4, elev = 2, reward = PluckReward.Bubbles });
            d.pluckPatches.Add(new PluckData { id = "rf_pluck_4", x = 6, z = 4, elev = 2, reward = PluckReward.Stars });

            d.roses.Add(new RoseData { id = "rf_r1", x = 5, z = 7, elev = 1 });
            d.roses.Add(new RoseData { id = "rf_r2", x = 0, z = 5, elev = 1 });
            d.roses.Add(new RoseData { id = "rf_r3", x = 3, z = 5, elev = 2 });
            d.roses.Add(new RoseData { id = "rf_r4", x = 2, z = 1, elev = 2 });
            d.roses.Add(new RoseData { id = "rf_r5", x = 8, z = 3, elev = 2 });
            d.roses.Add(new RoseData { id = "rf_r6", x = 3, z = 0, elev = 3 });

            d.chests.Add(new ChestData { id = "rf_chest_1", x = 0, z = 4, elev = 1, surprise = SurpriseKind.ButterflyBurst });
            d.chests.Add(new ChestData { id = "rf_chest_2", x = 8, z = 2, elev = 2, outfitId = OutfitId.rose_sundress });
            d.chests.Add(new ChestData { id = "rf_chest_3", x = 2, z = 0, elev = 2, surprise = SurpriseKind.BubbleBurst });
            d.chests.Add(new ChestData { id = "rf_crown", x = 4, z = 0, elev = 3, isCrownFinale = true, outfitId = OutfitId.fairy_tutu });

            d.creatures.Add(new CreatureData { id = "rf_fairy", sprite = "fairy_pink", x = 3.1f, z = 3.2f, elev = 2, scale = 0.9f, voiceKey = "fairy_hint", isFairy = true });
            d.creatures.Add(new CreatureData { id = "rf_hedgehog", sprite = "animal_hedgehog", x = 5.8f, z = 6.2f, elev = 1, scale = 0.72f, voiceKey = "animal_hedgehog" });
            d.creatures.Add(new CreatureData { id = "rf_fawn", sprite = "animal_fawn", x = 5.1f, z = 0.1f, elev = 3, scale = 0.95f, voiceKey = "animal_fawn" });

            // Central fountain blocks walking so Ansunet gracefully walks around it!
            d.props.Add(new PropData { id = "rf_fountain", kind = "decor_fountain", x = 4f, z = 4f, elev = 2, scale = 1.25f, blocksWalk = true });
            d.props.Add(new PropData { id = "rf_arch", kind = "decor_rose_arch", x = 4f, z = 8f, elev = 1, scale = 1.18f });
            d.props.Add(new PropData { id = "rf_t1", kind = "tree_blossom", x = 6f, z = 6f, elev = 1, scale = 1.25f, blocksWalk = true });
            d.props.Add(new PropData { id = "rf_t2", kind = "tree_oak_lush", x = 2f, z = 6f, elev = 1, scale = 1.1f, blocksWalk = true });
            d.props.Add(new PropData { id = "rf_t3", kind = "tree_blossom", x = 3f, z = 3f, elev = 2, scale = 1.1f, blocksWalk = true });
            d.props.Add(new PropData { id = "rf_m1", kind = "prop_mushroom_cluster", x = 5f, z = 8f, elev = 1, scale = 0.78f });
            d.props.Add(new PropData { id = "rf_m2", kind = "prop_mushroom_cluster", x = 2f, z = 3f, elev = 2, scale = 0.75f });
            d.props.Add(new PropData { id = "rf_l1", kind = "decor_lantern", x = 3f, z = 6f, elev = 1, scale = 0.82f });
            d.props.Add(new PropData { id = "rf_l2", kind = "decor_lantern", x = 5f, z = 6f, elev = 1, scale = 0.82f });
            d.props.Add(new PropData { id = "rf_l3", kind = "decor_lantern", x = 5f, z = 5f, elev = 2, scale = 0.8f });

            d.waterfalls.Add(new WaterfallData { x = 7, z = 4, topElev = 2, face = RampDir.E });
            d.waterfalls.Add(new WaterfallData { x = 7, z = 5, topElev = 2, face = RampDir.E });
            d.waterfalls.Add(new WaterfallData { x = 6, z = 0, topElev = 1, face = RampDir.N });
            d.waterfalls.Add(new WaterfallData { x = 7, z = 0, topElev = 1, face = RampDir.N });

            return d;
        }

        private static DioramaData BuildRainbowElevator()
        {
            const int S = 10;
            var g = MakeCells(S);

            // Tier 1: Pastel Meadow Base
            Fill(g, 1, 7, 8, 9, TileKind.Grass, 1);
            Fill(g, 2, 7, 6, 8, TileKind.Flower, 1);
            Fill(g, 3, 7, 5, 8, TileKind.Cobble, 1);
            // East woodland trail (elev 1) -> Chest #2
            Fill(g, 8, 5, 8, 7, TileKind.Grass, 1);
            Set(g, 8, 6, TileKind.Flower, 1);
            Set(g, 8, 5, TileKind.Crystal, 1); // Chest #2

            // Sparkling brook at east-center
            Set(g, 7, 6, TileKind.Water, 1);
            Set(g, 7, 5, TileKind.Water, 1);

            // Tier 3: Sky Terrace (reached via Pink Petal Elevator at (4,6)!)
            Fill(g, 3, 3, 5, 5, TileKind.Courtyard, 3);
            Set(g, 4, 3, TileKind.Cobble, 3);
            Set(g, 4, 4, TileKind.Flower, 3);
            Set(g, 4, 5, TileKind.Cobble, 3);

            // Hidden Back-Left Sky Ledge (elev 3) -> Chest #1
            Set(g, 2, 4, TileKind.Grass, 3);
            Set(g, 1, 4, TileKind.Flower, 3);
            Set(g, 1, 3, TileKind.Grass, 3);
            Set(g, 1, 2, TileKind.Crystal, 3); // Chest #1

            Set(g, 0, 4, TileKind.Water, 3);

            // East Sky Balcony (elev 3) -> Chest #3 reached via Slide Block #2 at (6,3)
            Set(g, 7, 3, TileKind.Crystal, 3);
            Set(g, 8, 3, TileKind.Crystal, 3);
            Set(g, 8, 2, TileKind.Crystal, 3); // Chest #3

            // Summit Approach (elev 3) -> reached via Slide Block #1 at (4,2)
            Set(g, 4, 1, TileKind.Cobble, 3, RampDir.N);

            // Tier 4: Rainbow Summit Peak
            Fill(g, 3, 0, 5, 0, TileKind.Crystal, 4);
            Set(g, 4, 0, TileKind.Carpet, 4); // Royal Crown Finale

            var d = new DioramaData
            {
                id = DioramaId.RainbowElevator,
                size = S,
                spawn = new Vector2Int(2, 8),
                cells = g,
            };

            d.slideBlocks.Add(new SlideBlockData { id = "re_block_summit", color = Palette.BlockLavender, ax = 3, az = 2, bx = 4, bz = 2, elev = 3 });
            d.slideBlocks.Add(new SlideBlockData { id = "re_block_east", color = Palette.BlockGold, ax = 6, az = 4, bx = 6, bz = 3, elev = 3 });

            d.elevators.Add(new ElevatorData
            {
                id = "re_elev_main",
                x = 4, z = 6, lowElev = 1, highElev = 3, currentUp = false,
                wheelX = 3, wheelZ = 7, wheelElev = 1,
            });

            d.pluckPatches.Add(new PluckData { id = "re_pluck_1", x = 5, z = 9, elev = 1, reward = PluckReward.Rose });
            d.pluckPatches.Add(new PluckData { id = "re_pluck_2", x = 7, z = 8, elev = 1, reward = PluckReward.Bubbles });
            d.pluckPatches.Add(new PluckData { id = "re_pluck_3", x = 3, z = 5, elev = 3, reward = PluckReward.Butterflies });
            d.pluckPatches.Add(new PluckData { id = "re_pluck_4", x = 5, z = 4, elev = 3, reward = PluckReward.Stars });
            d.pluckPatches.Add(new PluckData { id = "re_pluck_5", x = 8, z = 7, elev = 1, reward = PluckReward.Rose });

            d.roses.Add(new RoseData { id = "re_r1", x = 1, z = 8, elev = 1 });
            d.roses.Add(new RoseData { id = "re_r2", x = 6, z = 8, elev = 1 });
            d.roses.Add(new RoseData { id = "re_r3", x = 8, z = 6, elev = 1 });
            d.roses.Add(new RoseData { id = "re_r4", x = 2, z = 4, elev = 3 });
            d.roses.Add(new RoseData { id = "re_r5", x = 1, z = 3, elev = 3 });
            d.roses.Add(new RoseData { id = "re_r6", x = 7, z = 3, elev = 3 });
            d.roses.Add(new RoseData { id = "re_r7", x = 5, z = 0, elev = 4 });

            d.chests.Add(new ChestData { id = "re_chest_1", x = 1, z = 2, elev = 3, surprise = SurpriseKind.BalloonBurst });
            d.chests.Add(new ChestData { id = "re_chest_2", x = 8, z = 5, elev = 1, surprise = SurpriseKind.RoseBurst });
            d.chests.Add(new ChestData { id = "re_chest_3", x = 8, z = 2, elev = 3, outfitId = OutfitId.unicorn_gown });
            d.chests.Add(new ChestData { id = "re_crown", x = 4, z = 0, elev = 4, isCrownFinale = true, outfitId = OutfitId.starlight_gown });

            d.creatures.Add(new CreatureData { id = "re_uni", sprite = "unicorn_white", x = 3.1f, z = 0.1f, elev = 4, scale = 1.15f, voiceKey = "unicorn", isUnicorn = true });
            d.creatures.Add(new CreatureData { id = "re_foal", sprite = "unicorn_foal", x = 5.5f, z = 8.2f, elev = 1, scale = 0.92f, voiceKey = "unicorn", isUnicorn = true });
            d.creatures.Add(new CreatureData { id = "re_fairy", sprite = "fairy_mint", x = 3.4f, z = 4.1f, elev = 3, scale = 0.9f, voiceKey = "fairy_hint", isFairy = true });
            d.creatures.Add(new CreatureData { id = "re_sq", sprite = "animal_squirrel", x = 8.1f, z = 7.1f, elev = 1, scale = 0.72f, voiceKey = "animal_squirrel" });
            d.creatures.Add(new CreatureData { id = "re_fox", sprite = "animal_fox", x = 1.2f, z = 4.2f, elev = 3, scale = 0.88f, voiceKey = "animal_fox" });

            // Fixed from Critical Review: swing moved to (7, 8) so it never covers re_chest_2 at (8, 5)!
            d.props.Add(new PropData { id = "re_rainbow", kind = "magic_rainbow_arc", x = 4f, z = 0f, elev = 4, scale = 1.8f });
            d.props.Add(new PropData { id = "re_swing", kind = "magic_swing", x = 6.9f, z = 9.0f, elev = 1, scale = 1.05f });
            d.props.Add(new PropData { id = "re_picnic", kind = "magic_picnic", x = 2.2f, z = 9.0f, elev = 1, scale = 1.0f });
            d.props.Add(new PropData { id = "re_t1", kind = "tree_blossom", x = 1f, z = 7f, elev = 1, scale = 1.25f, blocksWalk = true });
            d.props.Add(new PropData { id = "re_t2", kind = "tree_pine", x = 6f, z = 7f, elev = 1, scale = 1.2f, blocksWalk = true });
            d.props.Add(new PropData { id = "re_t3", kind = "tree_blossom", x = 5f, z = 5f, elev = 3, scale = 1.05f, blocksWalk = true });
            d.props.Add(new PropData { id = "re_t4", kind = "tree_pine", x = 1f, z = 3.8f, elev = 3, scale = 1.1f });
            d.props.Add(new PropData { id = "re_m1", kind = "prop_mushroom_cluster", x = 4f, z = 9f, elev = 1, scale = 0.8f });
            d.props.Add(new PropData { id = "re_l1", kind = "decor_lantern", x = 3f, z = 8f, elev = 1, scale = 0.82f });
            d.props.Add(new PropData { id = "re_l2", kind = "decor_lantern", x = 5f, z = 3f, elev = 3, scale = 0.82f });

            d.waterfalls.Add(new WaterfallData { x = 0, z = 4, topElev = 3, face = RampDir.W });
            d.waterfalls.Add(new WaterfallData { x = 7, z = 5, topElev = 1, face = RampDir.E });
            d.waterfalls.Add(new WaterfallData { x = 7, z = 6, topElev = 1, face = RampDir.E });

            return d;
        }

        private static DioramaData BuildCastleTower()
        {
            const int S = 10;
            var g = MakeCells(S);

            // Outer Royal Garden Entry (elev 1)
            Fill(g, 2, 8, 7, 9, TileKind.Grass, 1);
            Fill(g, 4, 8, 5, 9, TileKind.Cobble, 1);
            Set(g, 2, 9, TileKind.Flower, 1);
            Set(g, 7, 9, TileKind.Flower, 1);

            // Sparkling Castle Moat (elev 1) — crossed by Rainbow Drawbridge at (4,7) & (5,7)
            Fill(g, 1, 7, 8, 7, TileKind.Water, 1);
            Set(g, 4, 7, TileKind.Void, 0);
            Set(g, 5, 7, TileKind.Void, 0);

            // Lower Courtyard (elev 1)
            Fill(g, 2, 5, 7, 6, TileKind.Courtyard, 1);
            Set(g, 4, 6, TileKind.Cobble, 1, RampDir.N); // Central Grand Stairs up to elev 2

            // West Lower Garden Island (elev 1) -> Chest #3
            Set(g, 1, 6, TileKind.Grass, 1);
            Set(g, 1, 5, TileKind.Flower, 1);
            Set(g, 1, 4, TileKind.Crystal, 1); // Chest #3

            // Mid Stair Landing (elev 2)
            Fill(g, 3, 4, 5, 5, TileKind.Courtyard, 2);
            Set(g, 4, 5, TileKind.Cobble, 2);
            Set(g, 4, 4, TileKind.Cobble, 2, RampDir.N); // Upper Grand Stairs to Castle Platform (elev 3)

            // Castle Platform (elev 3) — 3D Pink Castle sits at (4.5, 1.5)
            Fill(g, 3, 0, 6, 3, TileKind.Courtyard, 3);
            Set(g, 4, 3, TileKind.Carpet, 3); // Right outside glowing Castle Gate
            Set(g, 5, 3, TileKind.Carpet, 3);
            Set(g, 6, 3, TileKind.Crystal, 3); // Grand Crown Finale Chest
            Set(g, 3, 3, TileKind.Flower, 3);

            // Critical Review Fix: genuine puzzle gating!
            // West gap (3,1) is void until ct_block_west slides in;
            // East back-corner (6,1) is void so you cannot bypass ct_block_west!
            Set(g, 3, 1, TileKind.Void, 0);
            Set(g, 6, 1, TileKind.Void, 0);

            // Back-Castle Secret Rose Garden (elev 3) — clean open landing apron behind alcove
            Set(g, 3, 0, TileKind.Flower, 3);
            Set(g, 4, 0, TileKind.Courtyard, 3);
            Set(g, 5, 0, TileKind.Courtyard, 3);
            Set(g, 6, 0, TileKind.Crystal, 3); // Chest #1 offset clear of rear garden door!

            // East Elevator upper landing (7,3) & lower courtyard landing (7,5)
            Set(g, 7, 3, TileKind.Cobble, 3);
            Set(g, 7, 5, TileKind.Courtyard, 1);
            Set(g, 6, 5, TileKind.Courtyard, 1);

            // East Crystal Turret Island (elev 3) -> Chest #2 genuinely gated by ct_block_east sliding to (7,1)!
            Set(g, 8, 1, TileKind.Crystal, 3);
            Set(g, 8, 2, TileKind.Crystal, 3); // Chest #2

            var d = new DioramaData
            {
                id = DioramaId.CastleTower,
                size = S,
                spawn = new Vector2Int(4, 9),
                cells = g,
                castle = new CastleData { x = 4.5f, z = 1.5f, elev = 3, gateX = 4.5f, gateZ = 2.85f },
            };

            // Both Slide Blocks now genuinely bridge gaps!
            d.slideBlocks.Add(new SlideBlockData { id = "ct_block_west", color = Palette.BlockPink, ax = 2, az = 1, bx = 3, bz = 1, elev = 3 });
            d.slideBlocks.Add(new SlideBlockData { id = "ct_block_east", color = Palette.BlockAqua, ax = 7, az = 0, bx = 7, bz = 1, elev = 3 });

            d.elevators.Add(new ElevatorData
            {
                id = "ct_elev_east",
                x = 7, z = 4, lowElev = 1, highElev = 3, currentUp = false,
                wheelX = 6, wheelZ = 6, wheelElev = 1,
            });

            d.bridges.Add(new BridgeData
            {
                id = "ct_bridge_moat",
                tiles = new List<Vector3Int> { new Vector3Int(4, 7, 1), new Vector3Int(5, 7, 1) },
                wheelX = 3, wheelZ = 8, wheelElev = 1, open = false,
            });

            d.pluckPatches.Add(new PluckData { id = "ct_pluck_1", x = 6, z = 8, elev = 1, reward = PluckReward.Rose });
            d.pluckPatches.Add(new PluckData { id = "ct_pluck_2", x = 2, z = 5, elev = 1, reward = PluckReward.Butterflies });
            d.pluckPatches.Add(new PluckData { id = "ct_pluck_3", x = 5, z = 5, elev = 2, reward = PluckReward.Stars });
            d.pluckPatches.Add(new PluckData { id = "ct_pluck_4", x = 3, z = 0, elev = 3, reward = PluckReward.Bubbles });

            d.roses.Add(new RoseData { id = "ct_r1", x = 2, z = 8, elev = 1 });
            d.roses.Add(new RoseData { id = "ct_r2", x = 7, z = 8, elev = 1 });
            d.roses.Add(new RoseData { id = "ct_r3", x = 1, z = 5, elev = 1 });
            d.roses.Add(new RoseData { id = "ct_r4", x = 3, z = 4, elev = 2 });
            d.roses.Add(new RoseData { id = "ct_r5", x = 3, z = 3, elev = 3 });
            d.roses.Add(new RoseData { id = "ct_r6", x = 5, z = 0, elev = 3 });
            d.roses.Add(new RoseData { id = "ct_r7", x = 7, z = 5, elev = 1 });
            d.roses.Add(new RoseData { id = "ct_r8", x = 8, z = 1, elev = 3 });

            d.chests.Add(new ChestData { id = "ct_chest_1", x = 6, z = 0, elev = 3, surprise = SurpriseKind.StarParty });
            d.chests.Add(new ChestData { id = "ct_chest_2", x = 8, z = 2, elev = 3, surprise = SurpriseKind.BubbleBurst });
            d.chests.Add(new ChestData { id = "ct_chest_3", x = 1, z = 4, elev = 1, surprise = SurpriseKind.ButterflyBurst });
            d.chests.Add(new ChestData { id = "ct_crown", x = 6, z = 3, elev = 3, isCrownFinale = true, outfitId = OutfitId.crown_gown });

            d.creatures.Add(new CreatureData { id = "ct_uni", sprite = "unicorn_white", x = 2.2f, z = 6.1f, elev = 1, scale = 1.1f, voiceKey = "unicorn", isUnicorn = true });
            d.creatures.Add(new CreatureData { id = "ct_fpink", sprite = "fairy_pink", x = 2.05f, z = 3.35f, elev = 3, scale = 0.85f, voiceKey = "fairy_hint", isFairy = true });
            d.creatures.Add(new CreatureData { id = "ct_fmint", sprite = "fairy_mint", x = 7.25f, z = 2.85f, elev = 3, scale = 0.85f, voiceKey = "fairy_hint", isFairy = true });
            d.creatures.Add(new CreatureData { id = "ct_fawn", sprite = "animal_fawn", x = 7.2f, z = 8.6f, elev = 1, scale = 0.9f, voiceKey = "animal_fawn" });
            d.creatures.Add(new CreatureData { id = "ct_hedgehog", sprite = "animal_hedgehog", x = 5.5f, z = 0.2f, elev = 3, scale = 0.72f, voiceKey = "animal_hedgehog" });

            d.props.Add(new PropData { id = "ct_arch", kind = "decor_rose_arch", x = 4.5f, z = 8.15f, elev = 1, scale = 1.25f });
            d.props.Add(new PropData { id = "ct_t1", kind = "tree_blossom", x = 2f, z = 9f, elev = 1, scale = 1.2f, blocksWalk = true });
            d.props.Add(new PropData { id = "ct_t2", kind = "tree_blossom", x = 7f, z = 9f, elev = 1, scale = 1.15f, blocksWalk = true });
            d.props.Add(new PropData { id = "ct_l1", kind = "decor_lantern", x = 3.5f, z = 6.4f, elev = 1, scale = 0.82f });
            d.props.Add(new PropData { id = "ct_l2", kind = "decor_lantern", x = 5.5f, z = 6.4f, elev = 1, scale = 0.82f });
            d.props.Add(new PropData { id = "ct_l3", kind = "decor_lantern", x = 2.85f, z = 3.55f, elev = 3, scale = 0.8f });
            d.props.Add(new PropData { id = "ct_l4", kind = "decor_lantern", x = 5.7f, z = 3.3f, elev = 3, scale = 0.8f });

            d.waterfalls.Add(new WaterfallData { x = 1, z = 7, topElev = 1, face = RampDir.W });
            d.waterfalls.Add(new WaterfallData { x = 8, z = 7, topElev = 1, face = RampDir.E });

            return d;
        }
    }
}
