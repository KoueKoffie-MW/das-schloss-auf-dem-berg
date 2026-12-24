using UnityEngine;

namespace Schloss
{
    public enum HitKind
    {
        Tile,
        SlideBlock,
        Elevator,
        ElevWheel,
        BridgeWheel,
        Pluck,
        Chest,
        Rose,
        Creature,
        Ansunet,
        Hobbi,
        Prop,
        Cloud,
        Bubble,
        CastleGate,
        Water,
    }

    [System.Serializable]
    public struct HitInfo
    {
        public HitKind kind;
        public string id;
        public int x, z, elev;
        public string propKind;
        public string voiceKey;
    }

    /// <summary>Attached to interactive 3D diorama meshes and sprites for raycast hit identification.</summary>
    public class HitProxy : MonoBehaviour
    {
        public HitInfo info;
    }
}
