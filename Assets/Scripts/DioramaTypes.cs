using System;
using System.Collections.Generic;
using UnityEngine;

namespace Schloss
{
    public enum DioramaId
    {
        RoseFountain,
        RainbowElevator,
        CastleTower,
    }

    public enum TileKind
    {
        Void,
        Grass,
        Flower,
        Cobble,
        Crystal,
        Courtyard,
        Carpet,
        Water,
    }

    public enum RampDir
    {
        None,
        N, // -Z
        S, // +Z
        E, // +X
        W, // -X
    }

    public enum OutfitId
    {
        starter,
        rose_sundress,
        fairy_tutu,
        unicorn_gown,
        starlight_gown,
        crown_gown,
    }

    public enum HeroId
    {
        Ansunet,
        Mathilda,
    }

    public enum TimeOfDay
    {
        Morning,
        Sunset,
        Starlight,
    }

    public enum VoiceLang
    {
        de,
        af,
        en,
    }

    public enum DollhouseRoom
    {
        Salon,
        Tea,
        Bedroom,
    }

    public enum PluckReward
    {
        Rose,
        Butterflies,
        Bubbles,
        Stars,
    }

    public enum SurpriseKind
    {
        RoseBurst,
        BubbleBurst,
        ButterflyBurst,
        StarParty,
        BalloonBurst,
    }

    public enum ToyKind
    {
        SlideBlock,
        Elevator,
        Bridge,
    }

    [Serializable]
    public class ToyControlInfo
    {
        public string id;
        public ToyKind kind;
        public Color color;
        public bool isActive;
        public bool playerStandingOn;
        public bool highlighted;
        public bool isVertical;
    }

    [Serializable]
    public class DioramaCell
    {
        public TileKind tile = TileKind.Void;
        public int elev;
        public RampDir ramp = RampDir.None;
    }

    public class SlideBlockData
    {
        public string id;
        public Color color;
        public int ax, az, bx, bz, elev;
        public bool extended;
    }

    public class ElevatorData
    {
        public string id;
        public int x, z, lowElev, highElev;
        public bool currentUp;
        public int wheelX, wheelZ, wheelElev;
    }

    public class BridgeData
    {
        public string id;
        public List<Vector3Int> tiles = new List<Vector3Int>(); // (x, z, elev)
        public int wheelX, wheelZ, wheelElev;
        public bool open;
    }

    public class PluckData
    {
        public string id;
        public int x, z, elev;
        public PluckReward reward;
        public bool plucked;
    }

    public class RoseData
    {
        public string id;
        public int x, z, elev;
        public bool collected;
    }

    public class ChestData
    {
        public string id;
        public int x, z, elev;
        public bool isCrownFinale;
        public OutfitId? outfitId;
        public SurpriseKind surprise;
        public bool opened;
    }

    public class CreatureData
    {
        public string id;
        public string sprite;
        public float x, z;
        public int elev;
        public float scale;
        public string voiceKey;
        public bool isFairy;
        public bool isUnicorn;
    }

    public class PropData
    {
        public string id;
        public string kind;
        public float x, z;
        public int elev;
        public float scale;
        public bool blocksWalk;
    }

    public class WaterfallData
    {
        public int x, z, topElev;
        public RampDir face;
    }

    public class CastleData
    {
        public float x, z;
        public int elev;
        public float gateX, gateZ;
    }

    public class DioramaData
    {
        public DioramaId id;
        public int size;
        public Vector2Int spawn;
        public DioramaCell[,] cells;
        public List<SlideBlockData> slideBlocks = new List<SlideBlockData>();
        public List<ElevatorData> elevators = new List<ElevatorData>();
        public List<BridgeData> bridges = new List<BridgeData>();
        public List<PluckData> pluckPatches = new List<PluckData>();
        public List<RoseData> roses = new List<RoseData>();
        public List<ChestData> chests = new List<ChestData>();
        public List<CreatureData> creatures = new List<CreatureData>();
        public List<PropData> props = new List<PropData>();
        public List<WaterfallData> waterfalls = new List<WaterfallData>();
        public CastleData castle;
    }

    [Serializable]
    public class HudSnapshot
    {
        public DioramaId currentDiorama;
        public List<DioramaId> completedDioramas = new List<DioramaId>();
        public int chestsFound;
        public int chestsTotal;
        public bool crownFound;
        public int totalRoses;
        public List<OutfitId> unlockedOutfits = new List<OutfitId>();
        public OutfitId equippedOutfit;
        public HeroId selectedHero;
        public TimeOfDay timeOfDay;
        public bool muted;
        public VoiceLang lang;
        public bool freeRoam;
        public List<ToyControlInfo> toys = new List<ToyControlInfo>();
    }
}
