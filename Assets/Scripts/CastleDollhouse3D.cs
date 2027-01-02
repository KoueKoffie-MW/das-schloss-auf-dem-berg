using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Schloss
{
    public enum DollhouseHitKind
    {
        Floor,
        Throne,
        Mirror,
        Crown,
        TeaTable,
        Teapot,
        Cupcakes,
        Bed,
        Lamp,
        Companion,
    }

    public class DollhouseHitProxy : MonoBehaviour
    {
        public DollhouseHitKind kind;
    }

    /// <summary>
    /// Live 3D Cutaway Castle Dollhouse (Salon, Tea Party, Bedroom) where the real 3D
    /// Ansunet/Mathilda and Hobbi/Owley walk around, twirl at the royal mirror, pour tea,
    /// eat cupcakes, toggle the bedside nightlight, and bounce/tuck into the canopy bed!
    /// Uses DioramaGameController's serialized URP template materials for Android safety
    /// and destroys every owned runtime Material on ClearRoom / Close / OnDestroy.
    /// </summary>
    public class CastleDollhouse3D : MonoBehaviour
    {
        private DioramaGameController _game;
        private DioramaAudio _audio;
        private DioramaCameraRig _camRig;
        private Camera _mainCam;

        public bool IsOpen { get; private set; }
        public DollhouseRoom CurrentRoom { get; private set; } = DollhouseRoom.Salon;

        private GameObject _root;
        private Light _roomLight;
        private readonly List<Material> _roomMats = new List<Material>();
        private readonly List<Material> _heroMats = new List<Material>();
        private DioramaParticles _fx;
        private Texture2D _shadowTex;
        private Material _shadowMat;

        public Vector3 HeroPosition => _heroPos;

        private HeroId _heroId = HeroId.Ansunet;
        private OutfitId _outfitId = OutfitId.starter;
        private Transform _heroGroup;
        private Transform _heroVisual;
        private Transform _pTorso, _pArmL, _pArmR, _pLegL, _pLegR, _pPantL, _pPantR;
        private Vector3 _pTorsoBasePos;
        private Quaternion _pArmLBase, _pArmRBase, _pLegLBase, _pLegRBase;
        private readonly Dictionary<OutfitId, GameObject> _outfitGroups = new Dictionary<OutfitId, GameObject>();

        private Transform _compGroup;
        private Transform _compVisual;
        private Transform _hEarL, _hEarR, _hTail, _hWingL, _hWingR;
        private Quaternion _hEarLBase, _hEarRBase, _hTailBase, _hWingLBase, _hWingRBase;

        private Transform _teapotTr;
        private Quaternion _teapotBaseRot = Quaternion.identity;
        private float _teapotPourTimer;
        private Transform _lampGlowTr;
        private Transform _crownFloatTr;
        private bool _nightLightDim;

        private Vector3 _heroPos = new Vector3(0f, 0f, 0.9f);
        private Vector3 _heroTarget = new Vector3(0f, 0f, 0.9f);
        private Vector3 _heroDir = new Vector3(0f, 0f, 1f);
        private float _walkPhase;
        private float _directMoveTimer;
        private float _twirlTimer;
        private float _jumpTimer;
        private bool _onBed;
        private DollhouseHitKind? _pendingHit;

        private Vector3 _compPos = new Vector3(-0.9f, 0f, 1.0f);
        private Vector3 _compDir = new Vector3(0f, 0f, 1f);
        private float _hopPhase;
        private float _compHappyTimer;
        private float _sleepStarTimer;

        public void InjectReferences(DioramaGameController game, DioramaAudio audio, DioramaCameraRig camRig, Camera mainCam)
        {
            _game = game;
            _audio = audio;
            _camRig = camRig;
            _mainCam = mainCam;
        }

        private void EnsureRefs()
        {
            if (_game == null) _game = GetComponent<DioramaGameController>();
            if (_audio == null) _audio = GetComponent<DioramaAudio>();
            if (_mainCam == null) _mainCam = Camera.main;
            if (_camRig == null && _mainCam != null) _camRig = _mainCam.GetComponent<DioramaCameraRig>();
        }

        private static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        private void ClearMaterialList(List<Material> mats)
        {
            for (int i = 0; i < mats.Count; i++)
                SafeDestroy(mats[i]);
            mats.Clear();
        }

        private void ClearParticles()
        {
            _fx?.ClearParticles();
        }

        public void Open(HeroId hero, OutfitId outfit, DollhouseRoom room = DollhouseRoom.Salon)
        {
            EnsureRefs();
            _heroId = hero;
            _outfitId = outfit;
            IsOpen = true;
            BuildRoom(room);
            _camRig?.SetDollhouseMode(true, new Vector3(-0.24f, 1.40f, -0.24f), 13.9f, 1.03f, 0.24f);
        }

        public void SwitchRoom(DollhouseRoom room)
        {
            if (!IsOpen) return;
            BuildRoom(room);
            _audio?.PlayChime("bridge");
        }

        public void MoveHeroDirect(Vector2 worldDir, float dt)
        {
            if (!IsOpen || _root == null || worldDir.sqrMagnitude < 0.001f) return;
            _pendingHit = null;
            Vector2 dir = worldDir.normalized;
            float step = 2.85f * dt;
            Vector3 next = _heroPos + new Vector3(dir.x * step, 0f, dir.y * step);
            bool insideBedNow = _onBed && IsInsideBedFootprint(next);
            next = ResolveWalkPos(next, insideBedNow);
            if (!insideBedNow) _onBed = false;
            next.y = _onBed ? 0.56f : 0f;
            bool moved = (next - _heroPos).sqrMagnitude > 1e-7f;
            _heroTarget = next;
            _heroPos = next;
            _heroDir = new Vector3(dir.x, 0f, dir.y);
            if (moved)
            {
                _walkPhase += dt * 10f;
                _directMoveTimer = 0.12f;
            }
        }

        private bool IsInsideBedFootprint(Vector3 p)
        {
            return CurrentRoom == DollhouseRoom.Bedroom
                && Mathf.Abs(p.x - (-0.55f)) < 1.24f
                && Mathf.Abs(p.z - (-0.95f)) < 0.92f;
        }

        public Vector3 ResolveWalkPos(Vector3 pos, bool ignoreBed = false)
        {
            Vector3 p = pos;
            for (int pass = 0; pass < 2; pass++)
            {
                p.x = Mathf.Clamp(p.x, -2.45f, 2.45f);
                p.z = Mathf.Clamp(p.z, -1.65f, 2.05f);

                // Macaron cushions in front-right corner (all rooms)
                PushOutCircle(ref p, -2.25f, 1.50f, 0.62f);

                if (CurrentRoom == DollhouseRoom.Salon)
                {
                    PushOutBox(ref p, -1.55f, -1.25f, 0.62f, 0.55f); // Throne
                    PushOutCircle(ref p, 0.0f, -1.35f, 0.72f);         // Crown pedestal
                    PushOutBox(ref p, 1.75f, -1.15f, 0.64f, 0.46f);   // Mirror
                }
                else if (CurrentRoom == DollhouseRoom.Tea)
                {
                    PushOutCircle(ref p, 0.05f, -0.35f, 1.06f);  // Tea table
                    PushOutCircle(ref p, -1.55f, -0.35f, 0.62f); // Left chair
                    PushOutCircle(ref p, 1.65f, -0.35f, 0.62f);  // Right chair
                }
                else
                {
                    if (!ignoreBed)
                        PushOutBox(ref p, -0.55f, -0.95f, 1.28f, 0.96f); // Canopy bed
                    PushOutBox(ref p, 1.65f, -1.25f, 0.62f, 0.55f);     // Nightstand & lamp
                }
            }
            p.x = Mathf.Clamp(p.x, -2.45f, 2.45f);
            p.z = Mathf.Clamp(p.z, -1.65f, 2.05f);
            return p;
        }

        private static void PushOutBox(ref Vector3 p, float cx, float cz, float hx, float hz)
        {
            float dx = p.x - cx;
            float dz = p.z - cz;
            if (Mathf.Abs(dx) >= hx || Mathf.Abs(dz) >= hz) return;
            float penX = hx - Mathf.Abs(dx);
            float penZ = hz - Mathf.Abs(dz);
            if (penX < penZ) p.x = cx + (dx >= 0f ? hx : -hx);
            else p.z = cz + (dz >= 0f ? hz : -hz);
        }

        private static void PushOutCircle(ref Vector3 p, float cx, float cz, float r)
        {
            float dx = p.x - cx;
            float dz = p.z - cz;
            float dSq = dx * dx + dz * dz;
            if (dSq >= r * r) return;
            float d = Mathf.Sqrt(dSq);
            if (d < 0.0001f) { p.z = cz + r; return; }
            float s = r / d;
            p.x = cx + dx * s;
            p.z = cz + dz * s;
        }

        public void InteractNearest()
        {
            if (!IsOpen || _root == null) return;
            if (Vector2.Distance(new Vector2(_heroPos.x, _heroPos.z), new Vector2(_compPos.x, _compPos.z)) < 1.35f)
            {
                TriggerCompanionJoy();
                return;
            }

            DollhouseHitKind? bestKind = null;
            float bestDist = 1.75f;
            void Check(DollhouseHitKind kind, Vector2 pos)
            {
                float d = Vector2.Distance(new Vector2(_heroPos.x, _heroPos.z), pos);
                if (d < bestDist) { bestDist = d; bestKind = kind; }
            }

            if (CurrentRoom == DollhouseRoom.Salon)
            {
                Check(DollhouseHitKind.Throne, new Vector2(-1.55f, -1.25f));
                Check(DollhouseHitKind.Mirror, new Vector2(1.75f, -1.15f));
                Check(DollhouseHitKind.Crown, new Vector2(0f, -1.35f));
            }
            else if (CurrentRoom == DollhouseRoom.Tea)
            {
                Check(DollhouseHitKind.Teapot, new Vector2(-0.35f, -0.35f));
                Check(DollhouseHitKind.Cupcakes, new Vector2(0.45f, -0.35f));
            }
            else
            {
                Check(DollhouseHitKind.Bed, new Vector2(-0.45f, -0.95f));
                Check(DollhouseHitKind.Lamp, new Vector2(1.65f, -1.25f));
            }

            if (!bestKind.HasValue)
            {
                _twirlTimer = 0.95f;
                _compHappyTimer = 1.1f;
                SpawnBurst(_heroPos + Vector3.up * 0.95f, 14, Palette.ParticlePetals);
                _audio?.PlayChime("dress");
                _audio?.PlayRandomVoice(new[] { "dress_twirl", "twirl_2" }, true);
                return;
            }

            if (bestKind.Value == DollhouseHitKind.Lamp)
            {
                _nightLightDim = !_nightLightDim;
                SpawnBurst(new Vector3(1.65f, 1.45f, -1.25f), 14, Palette.Rainbow);
                _audio?.PlayChime("tap");
                _audio?.PlayVoice("day_night", true);
                return;
            }
            if (bestKind.Value == DollhouseHitKind.Bed)
            {
                _heroTarget = new Vector3(-0.35f, 0.56f, -0.90f);
                _pendingHit = DollhouseHitKind.Bed;
                return;
            }
            ExecutePending(bestKind.Value);
        }

        public void RefreshHero(HeroId hero, OutfitId outfit)
        {
            _heroId = hero;
            _outfitId = outfit;
            if (IsOpen && _root != null)
            {
                BuildHeroAndCompanion();
                UpdateCharacters(0f);
            }
        }

        public void Close()
        {
            IsOpen = false;
            ClearRoom();
        }

        private void OnDestroy()
        {
            ClearRoom();
            _fx?.Dispose();
            _fx = null;
        }

        private void ClearRoom()
        {
            ClearParticles();
            if (_root != null)
            {
                SafeDestroy(_root);
                _root = null;
            }
            _roomLight = null;
            _heroGroup = _heroVisual = _compGroup = _compVisual = null;
            _teapotTr = _lampGlowTr = _crownFloatTr = null;
            ClearMaterialList(_heroMats);
            ClearMaterialList(_roomMats);
            SafeDestroy(_shadowTex);
            _shadowTex = null;
            _shadowMat = null;
        }

        private Material MakeLit(Color color, float smoothness, Color? emissive = null, float emMul = 0f, List<Material> bucket = null)
        {
            return _game.CreateNormalizedLit(color, smoothness, null, emissive, emMul, bucket ?? _roomMats);
        }

        private GameObject CreateRoomPart(PrimitiveType primitive, string partName, Vector3 pos, Vector3 scale, Material mat, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = partName;
            SafeDestroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent != null ? parent : _root.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private void AddContactShadow(Transform parent, Vector3 localPos, float sx, float sz)
        {
            if (_shadowMat == null) return;
            var sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sh.name = "ContactShadow";
            SafeDestroy(sh.GetComponent<Collider>());
            sh.transform.SetParent(parent, false);
            sh.transform.localPosition = localPos;
            sh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sh.transform.localScale = new Vector3(sx, sz, 1f);
            var r = sh.GetComponent<Renderer>();
            r.sharedMaterial = _shadowMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private GameObject PlaceModel(string prefabName, Vector3 pos, float rotY, float scale, DollhouseHitKind hitKind, Vector3 colCenter, Vector3 colSize)
        {
            var go = new GameObject("DollProp_" + prefabName);
            go.transform.SetParent(_root.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            var col = go.AddComponent<BoxCollider>();
            col.center = colCenter;
            col.size = colSize;
            go.AddComponent<DollhouseHitProxy>().kind = hitKind;

            var prefab = Resources.Load<GameObject>("Models/" + prefabName);
            if (prefab != null)
            {
                var pivot = new GameObject("Pivot");
                pivot.transform.SetParent(go.transform, false);
                var inst = Instantiate(prefab, pivot.transform, false);
                inst.transform.localScale = inst.transform.localScale * scale;
                _game.NormalizeModelMaterialsInto(inst, _roomMats);
            }
            return go;
        }

        private void BuildWindow(DollhouseRoom room, Material trimMat, Material goldMat, Material winMat)
        {
            float winX = room == DollhouseRoom.Bedroom ? 1.85f : 0f;
            float winY = room == DollhouseRoom.Bedroom ? 2.30f : 2.25f;
            Color drapeCol = room == DollhouseRoom.Salon ? Palette.Hex("#FF82BF")
                           : room == DollhouseRoom.Tea   ? Palette.Hex("#FF9CC9")
                                                         : Palette.Hex("#C58CF5");
            var drapeMat = MakeLit(drapeCol, 0.18f);

            CreateRoomPart(PrimitiveType.Cube, "WinFrame", new Vector3(winX, winY, -2.49f), new Vector3(1.58f, 1.58f, 0.06f), trimMat);
            CreateRoomPart(PrimitiveType.Quad, "WinGlow", new Vector3(winX, winY, -2.455f), new Vector3(1.30f, 1.30f, 1f), winMat);
            CreateRoomPart(PrimitiveType.Cube, "WinMullionH", new Vector3(winX, winY, -2.445f), new Vector3(1.34f, 0.07f, 0.04f), trimMat);
            CreateRoomPart(PrimitiveType.Cube, "WinMullionV", new Vector3(winX, winY, -2.445f), new Vector3(0.07f, 1.34f, 0.04f), trimMat);
            CreateRoomPart(PrimitiveType.Cube, "WinSill", new Vector3(winX, winY - 0.80f, -2.42f), new Vector3(1.74f, 0.09f, 0.18f), trimMat);
            CreateRoomPart(PrimitiveType.Cube, "CurtainRod", new Vector3(winX, winY + 0.86f, -2.41f), new Vector3(1.94f, 0.05f, 0.06f), goldMat);
            CreateRoomPart(PrimitiveType.Cube, "CurtainL", new Vector3(winX - 0.82f, winY + 0.02f, -2.42f), new Vector3(0.28f, 1.62f, 0.08f), drapeMat);
            CreateRoomPart(PrimitiveType.Cube, "CurtainR", new Vector3(winX + 0.82f, winY + 0.02f, -2.42f), new Vector3(0.28f, 1.62f, 0.08f), drapeMat);
        }

        private void BuildWallDecor(DollhouseRoom room, Material goldMat, Material rugMat, Material winMat)
        {
            // Framed storybook picture on right-hand wall (x = -3.11 inner face)
            var frameRoot = new GameObject("WallArtFrame").transform;
            frameRoot.SetParent(_root.transform, false);
            frameRoot.localPosition = new Vector3(-3.09f, 2.08f, 0.35f);

            var canvasMat = MakeLit(room == DollhouseRoom.Bedroom ? Palette.Hex("#262C6E") : Palette.Hex("#FFF9F2"), 0.14f);
            CreateRoomPart(PrimitiveType.Cube, "FrameOuter", Vector3.zero, new Vector3(0.04f, 0.92f, 0.74f), goldMat, frameRoot);
            CreateRoomPart(PrimitiveType.Cube, "FrameCanvas", new Vector3(0.015f, 0f, 0f), new Vector3(0.02f, 0.76f, 0.58f), canvasMat, frameRoot);

            if (room == DollhouseRoom.Salon)
            {
                CreateRoomPart(PrimitiveType.Cube, "CrownBase", new Vector3(0.03f, -0.07f, 0f), new Vector3(0.02f, 0.11f, 0.28f), goldMat, frameRoot);
                for (int i = -1; i <= 1; i++)
                    CreateRoomPart(PrimitiveType.Sphere, "CrownPt_" + i, new Vector3(0.03f, 0.04f + (i == 0 ? 0.04f : 0f), i * 0.10f), Vector3.one * 0.08f, goldMat, frameRoot);
            }
            else if (room == DollhouseRoom.Tea)
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = (i / 5f) * Mathf.PI * 2f;
                    CreateRoomPart(PrimitiveType.Sphere, "Petal_" + i, new Vector3(0.03f, Mathf.Sin(a) * 0.10f, Mathf.Cos(a) * 0.10f), new Vector3(0.03f, 0.11f, 0.11f), rugMat, frameRoot);
                }
                CreateRoomPart(PrimitiveType.Sphere, "FlowerCore", new Vector3(0.035f, 0f, 0f), new Vector3(0.03f, 0.09f, 0.09f), goldMat, frameRoot);
            }
            else
            {
                CreateRoomPart(PrimitiveType.Sphere, "MoonDisc", new Vector3(0.03f, 0.03f, -0.04f), new Vector3(0.02f, 0.22f, 0.22f), goldMat, frameRoot);
                CreateRoomPart(PrimitiveType.Sphere, "MoonCut", new Vector3(0.034f, 0.06f, 0.02f), new Vector3(0.02f, 0.18f, 0.18f), canvasMat, frameRoot);
                CreateRoomPart(PrimitiveType.Sphere, "StarA", new Vector3(0.03f, 0.16f, 0.14f), Vector3.one * 0.06f, goldMat, frameRoot);
                CreateRoomPart(PrimitiveType.Sphere, "StarB", new Vector3(0.03f, -0.06f, 0.16f), Vector3.one * 0.05f, goldMat, frameRoot);
            }

            // Warm wall sconce fixture (backplate + bracket arm + cup + cream lampshade)
            var shadeMat = MakeLit(Palette.Hex("#FFF6D8"), 0.20f, Palette.Hex("#FFE4A0"), 0.42f);
            CreateRoomPart(PrimitiveType.Cube, "SconceMount", new Vector3(-3.095f, 2.12f, -0.55f), new Vector3(0.04f, 0.24f, 0.16f), goldMat);
            CreateRoomPart(PrimitiveType.Cube, "SconceArm", new Vector3(-3.025f, 2.08f, -0.55f), new Vector3(0.14f, 0.04f, 0.04f), goldMat);
            CreateRoomPart(PrimitiveType.Cylinder, "SconceCup", new Vector3(-2.96f, 2.12f, -0.55f), new Vector3(0.10f, 0.04f, 0.10f), goldMat);
            CreateRoomPart(PrimitiveType.Cylinder, "SconceShade", new Vector3(-2.96f, 2.24f, -0.55f), new Vector3(0.20f, 0.09f, 0.20f), shadeMat);
            var sconceLightGo = new GameObject("SconceLight");
            sconceLightGo.transform.SetParent(_root.transform, false);
            sconceLightGo.transform.localPosition = new Vector3(-2.76f, 2.28f, -0.55f);
            var sl = sconceLightGo.AddComponent<Light>();
            sl.type = LightType.Point;
            sl.color = Palette.Hex("#FFE8BC");
            sl.range = 4.2f;
            sl.intensity = 0.55f;
            sl.shadows = LightShadows.None;

            // Stacked pastel macaron floor cushions in front-right corner
            var cushRoot = new GameObject("MacaronCushions").transform;
            cushRoot.SetParent(_root.transform, false);
            cushRoot.localPosition = new Vector3(-2.25f, 0f, 1.50f);
            var butterMat = MakeLit(Palette.Hex("#FFE7A0"), 0.24f);
            var creamMat = MakeLit(Palette.Hex("#FFF7EC"), 0.20f);
            var berryMat = MakeLit(Palette.Hex("#FF9AC8"), 0.24f);
            AddContactShadow(cushRoot, new Vector3(0f, 0.008f, 0f), 1.20f, 1.20f);
            CreateRoomPart(PrimitiveType.Cylinder, "MacaronBot", new Vector3(0f, 0.075f, 0f), new Vector3(0.76f, 0.075f, 0.76f), butterMat, cushRoot);
            CreateRoomPart(PrimitiveType.Cylinder, "MacaronFill", new Vector3(0f, 0.08f, 0f), new Vector3(0.78f, 0.024f, 0.78f), creamMat, cushRoot);
            CreateRoomPart(PrimitiveType.Cylinder, "MacaronTop", new Vector3(-0.04f, 0.19f, -0.02f), new Vector3(0.66f, 0.06f, 0.66f), berryMat, cushRoot);
        }

        private void BuildRoom(DollhouseRoom room)
        {
            ClearRoom();
            CurrentRoom = room;
            _nightLightDim = false;
            _onBed = false;
            _pendingHit = null;
            _teapotPourTimer = 0f;
            _twirlTimer = 0f;
            _jumpTimer = 0f;

            _root = new GameObject("CastleDollhouse3DRoot");
            _root.transform.SetParent(transform, false);

            Color floorCol, wallCol, rugCol, bgCol;
            if (room == DollhouseRoom.Salon)
            {
                floorCol = Palette.Hex("#F2D2DE");
                wallCol = Palette.Hex("#F7C6DB");
                rugCol = Palette.Hex("#EC4899");
                bgCol = Palette.Hex("#FCE7F3");
            }
            else if (room == DollhouseRoom.Tea)
            {
                floorCol = Palette.Hex("#F0DEC4");
                wallCol = Palette.Hex("#C5EFE2");
                rugCol = Palette.Hex("#FF9AC7");
                bgCol = Palette.Hex("#E0F5EF");
            }
            else
            {
                floorCol = Palette.Hex("#DCD0F2");
                wallCol = Palette.Hex("#CBB5F2");
                rugCol = Palette.Hex("#FF8EC5");
                bgCol = Palette.Hex("#EDE5FA");
            }

            if (_mainCam != null)
            {
                _mainCam.backgroundColor = bgCol;
                _mainCam.clearFlags = CameraClearFlags.SolidColor;
            }
            RenderSettings.fog = false;

            var floorMat = MakeLit(floorCol, 0.28f);
            var wallMat = MakeLit(wallCol, 0.16f);
            var trimMat = MakeLit(Palette.Hex("#FFF6FA"), 0.30f);
            var goldMat = MakeLit(Palette.GoldAccent, 0.65f, Palette.GoldEmissive, 0.25f);
            var rugMat = MakeLit(rugCol, 0.12f);
            var winMat = _game.CreateUnlitTransparent(null, Palette.WindowWarm, 0.95f, _roomMats);
            _shadowTex = Palette.MakeShadowTexture(0.58f, 1.15f, 0.36f);
            _shadowMat = _game.CreateUnlitTransparent(_shadowTex, Palette.PureWhite, 1f, _roomMats);

            // Floor slab + tap collider (aligned flush with outer wall edges at x=-3.33, z=-2.73)
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "RoomFloor";
            floor.transform.SetParent(_root.transform, false);
            floor.transform.localPosition = new Vector3(-0.015f, -0.22f, -0.015f);
            floor.transform.localScale = new Vector3(6.63f, 0.44f, 5.43f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;
            floor.AddComponent<DollhouseHitProxy>().kind = DollhouseHitKind.Floor;

            // Flush gold base plinth (y=[-0.60, -0.44], zero overlap with floor)
            CreateRoomPart(PrimitiveType.Cube, "RoomPlinth", new Vector3(-0.015f, -0.52f, -0.015f), new Vector3(6.93f, 0.16f, 5.73f), goldMat);

            // Butt-jointed back & left cutaway walls (zero corner interpenetration)
            CreateRoomPart(PrimitiveType.Cube, "BackWall", new Vector3(-0.015f, 1.85f, -2.62f), new Vector3(6.63f, 3.70f, 0.22f), wallMat);
            CreateRoomPart(PrimitiveType.Cube, "LeftWall", new Vector3(-3.22f, 1.85f, 0.095f), new Vector3(0.22f, 3.70f, 5.21f), wallMat);

            // Butt-jointed white wainscoting & chair rail (zero corner overlap or shadow acne)
            CreateRoomPart(PrimitiveType.Cube, "WainL", new Vector3(-3.08f, 0.48f, 0.095f), new Vector3(0.06f, 0.96f, 5.21f), trimMat);
            CreateRoomPart(PrimitiveType.Cube, "WainB", new Vector3(0.125f, 0.48f, -2.48f), new Vector3(6.35f, 0.96f, 0.06f), trimMat);
            CreateRoomPart(PrimitiveType.Cube, "RailL", new Vector3(-3.0725f, 0.985f, 0.095f), new Vector3(0.075f, 0.05f, 5.21f), trimMat);
            CreateRoomPart(PrimitiveType.Cube, "RailB", new Vector3(0.1325f, 0.985f, -2.4725f), new Vector3(6.335f, 0.05f, 0.075f), trimMat);

            // Butt-jointed gold cornice cap resting cleanly atop walls (y=[3.70, 3.84])
            CreateRoomPart(PrimitiveType.Cube, "MoldB", new Vector3(-0.015f, 3.77f, -2.60f), new Vector3(6.63f, 0.14f, 0.26f), goldMat);
            CreateRoomPart(PrimitiveType.Cube, "MoldL", new Vector3(-3.20f, 3.77f, 0.115f), new Vector3(0.26f, 0.14f, 5.17f), goldMat);

            BuildWindow(room, trimMat, goldMat, winMat);
            BuildWallDecor(room, goldMat, rugMat, winMat);

            // Thin plush woven rug (top at y=0.016f so contact shadows at y=0.020f never sink underneath!)
            CreateRoomPart(PrimitiveType.Cylinder, "RoomRug", new Vector3(0.1f, 0.008f, 0.45f), new Vector3(2.9f, 0.008f, 2.2f), rugMat);
            CreateRoomPart(PrimitiveType.Cylinder, "RoomRugRim", new Vector3(0.1f, 0.005f, 0.45f), new Vector3(3.1f, 0.006f, 2.4f), goldMat);

            // Room point light
            var lGo = new GameObject("RoomLight");
            lGo.transform.SetParent(_root.transform, false);
            lGo.transform.localPosition = new Vector3(0.2f, 3.1f, 0.5f);
            _roomLight = lGo.AddComponent<Light>();
            _roomLight.type = LightType.Point;
            _roomLight.color = Palette.Hex("#FFF3DC");
            _roomLight.range = 12f;
            _roomLight.intensity = 2.6f;

            // Place room-specific Blender 3D furniture with soft grounding contact shadows!
            if (room == DollhouseRoom.Salon)
            {
                var throneGo = PlaceModel("doll_throne_3d", new Vector3(-1.55f, 0f, -1.25f), 20f, 1.05f, DollhouseHitKind.Throne, new Vector3(0f, 0.9f, 0f), new Vector3(1.1f, 1.9f, 1.0f));
                AddContactShadow(throneGo.transform, new Vector3(0f, 0.008f, 0f), 1.56f, 1.38f);

                var mirrorGo = PlaceModel("doll_mirror_3d", new Vector3(1.75f, 0f, -1.15f), -25f, 1.05f, DollhouseHitKind.Mirror, new Vector3(0f, 0.95f, 0f), new Vector3(1.2f, 1.9f, 0.7f));
                AddContactShadow(mirrorGo.transform, new Vector3(0f, 0.008f, 0f), 1.56f, 0.96f);

                // Floating sparkling royal crown centerpiece above plush pedestal
                var ped = CreateRoomPart(PrimitiveType.Cylinder, "CrownPedestal", new Vector3(0f, 0.42f, -1.35f), new Vector3(0.75f, 0.42f, 0.75f), trimMat);
                AddContactShadow(_root.transform, new Vector3(0f, 0.008f, -1.35f), 1.20f, 1.20f);

                var cGo = new GameObject("SalonCrown");
                cGo.transform.SetParent(_root.transform, false);
                cGo.transform.localPosition = new Vector3(0f, 1.18f, -1.35f);
                var cCol = cGo.AddComponent<SphereCollider>();
                cCol.radius = 0.48f;
                cGo.AddComponent<DollhouseHitProxy>().kind = DollhouseHitKind.Crown;
                CreateRoomPart(PrimitiveType.Cylinder, "CrownBand", Vector3.zero, new Vector3(0.54f, 0.16f, 0.54f), goldMat, cGo.transform);
                for (int i = 0; i < 5; i++)
                {
                    float a = (i / 5f) * Mathf.PI * 2f;
                    CreateRoomPart(PrimitiveType.Sphere, "CrownGem_" + i, new Vector3(Mathf.Cos(a) * 0.24f, 0.18f, Mathf.Sin(a) * 0.24f), Vector3.one * 0.16f, (i % 2 == 0) ? goldMat : rugMat, cGo.transform);
                }
                _crownFloatTr = cGo.transform;

                _heroPos = _heroTarget = new Vector3(0.35f, 0f, 0.95f);
                _compPos = new Vector3(-0.75f, 0f, 1.05f);
            }
            else if (room == DollhouseRoom.Tea)
            {
                var tableGo = PlaceModel("doll_tea_table_3d", new Vector3(0.05f, 0f, -0.35f), 0f, 1.10f, DollhouseHitKind.TeaTable, new Vector3(0f, 0.65f, 0f), new Vector3(1.8f, 1.3f, 1.8f));
                AddContactShadow(tableGo.transform, new Vector3(0f, 0.020f, 0f), 1.65f, 1.65f);
                _teapotTr = FindChildDeep(tableGo.transform, "Teapot");
                if (_teapotTr != null) _teapotBaseRot = _teapotTr.localRotation;

                // Dedicated clickable Cupcakes hitbox slightly right of center
                var cakeHit = new GameObject("CupcakesHit");
                cakeHit.transform.SetParent(tableGo.transform, false);
                cakeHit.transform.localPosition = new Vector3(0.30f, 0.92f, -0.15f);
                cakeHit.AddComponent<SphereCollider>().radius = 0.44f;
                cakeHit.AddComponent<DollhouseHitProxy>().kind = DollhouseHitKind.Cupcakes;

                var chairL = PlaceModel("doll_tea_chair_3d", new Vector3(-1.55f, 0f, -0.35f), -90f, 1.10f, DollhouseHitKind.Floor, new Vector3(0f, 0.5f, 0f), new Vector3(0.75f, 1.0f, 0.75f));
                AddContactShadow(chairL.transform, new Vector3(0f, 0.008f, 0f), 1.14f, 1.14f);

                var chairR = PlaceModel("doll_tea_chair_3d", new Vector3(1.65f, 0f, -0.35f), 90f, 1.10f, DollhouseHitKind.Floor, new Vector3(0f, 0.5f, 0f), new Vector3(0.75f, 1.0f, 0.75f));
                AddContactShadow(chairR.transform, new Vector3(0f, 0.008f, 0f), 1.14f, 1.14f);

                _heroPos = _heroTarget = new Vector3(0.95f, 0f, 1.15f);
                _compPos = new Vector3(-0.85f, 0f, 1.15f);
            }
            else
            {
                var bedGo = PlaceModel("doll_bed_3d", new Vector3(-0.55f, 0f, -0.95f), 0f, 1.08f, DollhouseHitKind.Bed, new Vector3(0f, 0.9f, 0f), new Vector3(2.3f, 2.0f, 1.7f));
                AddContactShadow(bedGo.transform, new Vector3(0f, 0.020f, 0f), 2.58f, 1.96f);

                var lampGo = PlaceModel("doll_lamp_3d", new Vector3(1.65f, 0f, -1.25f), -18f, 1.08f, DollhouseHitKind.Lamp, new Vector3(0f, 0.75f, 0f), new Vector3(0.95f, 1.55f, 0.85f));
                AddContactShadow(lampGo.transform, new Vector3(0f, 0.008f, 0f), 1.32f, 1.18f);
                _lampGlowTr = FindChildDeep(lampGo.transform, "LampShade");

                _heroPos = _heroTarget = new Vector3(0.65f, 0f, 1.15f);
                _compPos = new Vector3(-0.55f, 0f, 1.25f);
            }

            BuildHeroAndCompanion();
            UpdateCharacters(0f);
        }

        private void BuildHeroAndCompanion()
        {
            ClearMaterialList(_heroMats);
            if (_heroGroup != null) SafeDestroy(_heroGroup.gameObject);
            if (_compGroup != null) SafeDestroy(_compGroup.gameObject);

            bool isMathilda = _heroId == HeroId.Mathilda;

            _heroGroup = new GameObject("DollhouseHero").transform;
            _heroGroup.SetParent(_root.transform, false);
            AddContactShadow(_heroGroup, new Vector3(0f, 0.020f, 0f), 0.96f, 0.96f);
            var hPrefab = Resources.Load<GameObject>("Models/" + (isMathilda ? "mathilda_3d" : "ansunet_3d"));
            _outfitGroups.Clear();
            _pTorso = _pArmL = _pArmR = _pLegL = _pLegR = _pPantL = _pPantR = null;
            if (hPrefab != null)
            {
                var pivot = new GameObject("HeroPivot");
                pivot.transform.SetParent(_heroGroup, false);
                var inst = Instantiate(hPrefab, pivot.transform, false);
                inst.transform.localScale = inst.transform.localScale * 1.18f;
                _game.NormalizeModelMaterialsInto(inst, _heroMats);
                _heroVisual = pivot.transform;
                _pTorso = FindChildDeep(inst.transform, "Torso");
                _pArmL = FindChildDeep(inst.transform, "ArmL");
                _pArmR = FindChildDeep(inst.transform, "ArmR");
                _pLegL = FindChildDeep(inst.transform, "LegL");
                _pLegR = FindChildDeep(inst.transform, "LegR");
                _pPantL = FindChildDeep(inst.transform, "PantL");
                _pPantR = FindChildDeep(inst.transform, "PantR");
                if (_pTorso != null) _pTorsoBasePos = _pTorso.localPosition;
                if (_pArmL != null) _pArmLBase = _pArmL.localRotation;
                if (_pArmR != null) _pArmRBase = _pArmR.localRotation;
                if (_pLegL != null) _pLegLBase = _pLegL.localRotation;
                if (_pLegR != null) _pLegRBase = _pLegR.localRotation;
                foreach (OutfitId oid in DioramaLevels.AllOutfits)
                {
                    var grp = FindChildDeep(inst.transform, "Outfit_" + oid);
                    if (grp != null)
                    {
                        grp.gameObject.SetActive(oid == _outfitId);
                        _outfitGroups[oid] = grp.gameObject;
                    }
                }
                bool isStarter = _outfitId == OutfitId.starter;
                if (_pPantL != null) _pPantL.gameObject.SetActive(isStarter);
                if (_pPantR != null) _pPantR.gameObject.SetActive(isStarter);
            }

            _compGroup = new GameObject("DollhouseCompanion").transform;
            _compGroup.SetParent(_root.transform, false);
            AddContactShadow(_compGroup, new Vector3(0f, 0.020f, 0f), 0.66f, 0.66f);
            var col = _compGroup.gameObject.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.36f, 0f);
            col.radius = 0.42f;
            _compGroup.gameObject.AddComponent<DollhouseHitProxy>().kind = DollhouseHitKind.Companion;

            var cPrefab = Resources.Load<GameObject>("Models/" + (isMathilda ? "owley_3d" : "hobbi_3d"));
            _hEarL = _hEarR = _hTail = _hWingL = _hWingR = null;
            if (cPrefab != null)
            {
                var pivot = new GameObject("CompPivot");
                pivot.transform.SetParent(_compGroup, false);
                var inst = Instantiate(cPrefab, pivot.transform, false);
                inst.transform.localScale = inst.transform.localScale * 1.12f;
                _game.NormalizeModelMaterialsInto(inst, _heroMats);
                _compVisual = pivot.transform;
                _hEarL = FindChildDeep(inst.transform, "EarL");
                _hEarR = FindChildDeep(inst.transform, "EarR");
                _hTail = FindChildDeep(inst.transform, "Tail");
                _hWingL = FindChildDeep(inst.transform, "WingL");
                _hWingR = FindChildDeep(inst.transform, "WingR");
                if (_hEarL != null) _hEarLBase = _hEarL.localRotation;
                if (_hEarR != null) _hEarRBase = _hEarR.localRotation;
                if (_hTail != null) _hTailBase = _hTail.localRotation;
                if (_hWingL != null) _hWingLBase = _hWingL.localRotation;
                if (_hWingR != null) _hWingRBase = _hWingR.localRotation;
            }
        }

        public void HandleTap(Vector2 screenPos)
        {
            if (!IsOpen || _mainCam == null || _root == null) return;
            Ray ray = _mainCam.ScreenPointToRay(screenPos);
            var hits = Physics.RaycastAll(ray, 40f);
            if (hits.Length == 0) return;
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var h in hits)
            {
                var hp = h.collider.GetComponent<DollhouseHitProxy>();
                if (hp == null) continue;

                switch (hp.kind)
                {
                    case DollhouseHitKind.Companion:
                        TriggerCompanionJoy();
                        return;
                    case DollhouseHitKind.Throne:
                        _onBed = false;
                        _heroTarget = new Vector3(-1.35f, 0f, -0.35f);
                        _pendingHit = DollhouseHitKind.Throne;
                        _audio?.PlayChime("tap");
                        return;
                    case DollhouseHitKind.Mirror:
                        _onBed = false;
                        _heroTarget = new Vector3(1.55f, 0f, -0.15f);
                        _pendingHit = DollhouseHitKind.Mirror;
                        _audio?.PlayChime("tap");
                        return;
                    case DollhouseHitKind.Crown:
                        _onBed = false;
                        _heroTarget = new Vector3(0.0f, 0f, -0.35f);
                        _pendingHit = DollhouseHitKind.Crown;
                        _audio?.PlayChime("tap");
                        return;
                    case DollhouseHitKind.TeaTable:
                    case DollhouseHitKind.Teapot:
                        _onBed = false;
                        _heroTarget = new Vector3(-0.75f, 0f, 0.85f);
                        _pendingHit = DollhouseHitKind.Teapot;
                        _audio?.PlayChime("tap");
                        return;
                    case DollhouseHitKind.Cupcakes:
                        _onBed = false;
                        _heroTarget = new Vector3(0.75f, 0f, 0.85f);
                        _pendingHit = DollhouseHitKind.Cupcakes;
                        _audio?.PlayChime("tap");
                        return;
                    case DollhouseHitKind.Bed:
                        _heroTarget = new Vector3(-0.35f, 0.56f, -0.90f);
                        _pendingHit = DollhouseHitKind.Bed;
                        _audio?.PlayChime("tap");
                        return;
                    case DollhouseHitKind.Lamp:
                        _nightLightDim = !_nightLightDim;
                        SpawnBurst(new Vector3(1.65f, 1.45f, -1.25f), 14, Palette.Rainbow);
                        _audio?.PlayChime("tap");
                        _audio?.PlayVoice("day_night", true);
                        return;
                    case DollhouseHitKind.Floor:
                        _onBed = false;
                        Vector3 lp = _root.transform.InverseTransformPoint(h.point);
                        lp.y = 0f;
                        _heroTarget = ResolveWalkPos(lp, false);
                        _pendingHit = null;
                        _audio?.PlayChime("tap");
                        return;
                }
            }
        }

        private void TriggerCompanionJoy()
        {
            _compHappyTimer = 1.4f;
            bool isOwley = _heroId == HeroId.Mathilda;
            SpawnBurst(_compPos + Vector3.up * 0.75f, 14, isOwley ? Palette.ParticleOwley : Palette.ParticleHearts);
            if (isOwley)
            {
                _audio?.PlayOwlHoot();
                _audio?.PlayRandomVoice(new[] { "owley", "owley_2" }, true);
            }
            else
            {
                _audio?.PlayChime("hop");
                _audio?.PlayRandomVoice(new[] { "hobbi", "hobbi_2" }, true);
            }
        }

        private void ExecutePending(DollhouseHitKind kind)
        {
            switch (kind)
            {
                case DollhouseHitKind.Throne:
                    _jumpTimer = 0.8f;
                    _compHappyTimer = 1.0f;
                    SpawnBurst(_heroPos + Vector3.up * 1.15f, 16, Palette.Rainbow);
                    _audio?.PlayChime("dress");
                    _audio?.PlayVoice("dress_twirl", true);
                    break;
                case DollhouseHitKind.Mirror:
                    _twirlTimer = 1.1f;
                    _compHappyTimer = 1.2f;
                    SpawnBurst(new Vector3(1.75f, 1.2f, -1.0f), 18, Palette.ParticlePetals);
                    _audio?.PlayChime("dress");
                    _audio?.PlayRandomVoice(new[] { "dress_twirl", "twirl_2" }, true);
                    break;
                case DollhouseHitKind.Crown:
                    _twirlTimer = 1.0f;
                    SpawnBurst(new Vector3(0f, 1.35f, -1.35f), 20, Palette.Rainbow);
                    _audio?.PlayChime("fanfare");
                    _audio?.PlayVoice("dress_found", true);
                    break;
                case DollhouseHitKind.Teapot:
                    _teapotPourTimer = 1.4f;
                    SpawnBurst(new Vector3(0.05f, 1.15f, -0.35f), 16, Palette.ParticleHearts);
                    _audio?.PlayChime("bridge");
                    _audio?.PlayVoice("pour_tea", true);
                    break;
                case DollhouseHitKind.Cupcakes:
                    _jumpTimer = 0.85f;
                    _compHappyTimer = 1.4f;
                    SpawnBurst(new Vector3(0.35f, 1.10f, -0.25f), 18, Palette.Rainbow);
                    _audio?.PlayChime("rose");
                    _audio?.PlayVoice("eat_cupcake", true);
                    break;
                case DollhouseHitKind.Bed:
                    _onBed = true;
                    _nightLightDim = true;
                    _jumpTimer = 0.9f;
                    _compHappyTimer = 1.1f;
                    SpawnBurst(new Vector3(-0.45f, 1.35f, -0.95f), 18, Palette.ParticlePetals);
                    _audio?.PlayChime("dress");
                    _audio?.PlayVoice("tuck_bed", true);
                    break;
            }
        }

        private void SpawnBurst(Vector3 pos, int count, Color[] colors, ParticleKind? forcedKind = null)
        {
            if (_root == null || _game == null) return;
            if (_fx == null) _fx = new DioramaParticles(SafeDestroy);
            _fx.SpawnBurst(_root.transform, pos, count, colors, (tex, col, alpha) => _game.CreateUnlitTransparent(tex, col, alpha, null), forcedKind);
        }

        public void PreviewTeaBurstForCapture()
        {
            if (!IsOpen || _root == null) return;
            _fx?.ClearParticles();
            SpawnBurst(new Vector3(-0.35f, 1.38f, -0.35f), 8, new[] { Palette.Hex("#FFB830"), Palette.Hex("#FF6EA8"), Palette.PureWhite }, ParticleKind.Sparkle);
            SpawnBurst(new Vector3(0.45f, 1.35f, -0.25f), 6, Palette.ParticleHearts, ParticleKind.Heart);
            PreviewTickForCapture(0.16f);
        }

        public void PreviewTickForCapture(float simSeconds)
        {
            if (!IsOpen || _root == null) return;
            const float step = 0.04f;
            int steps = Mathf.Max(1, Mathf.CeilToInt(simSeconds / step));
            float dt = simSeconds / steps;
            Quaternion camRot = _mainCam != null ? _mainCam.transform.rotation : Quaternion.identity;
            for (int i = 0; i < steps; i++)
            {
                _fx?.Tick(dt, 0.25f + i * dt, null, camRot);
            }
        }

        private void Update()
        {
            if (!IsOpen || _root == null) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime);

            if (_crownFloatTr != null)
            {
                _crownFloatTr.Rotate(0f, 65f * dt, 0f);
                Vector3 cp = _crownFloatTr.localPosition;
                _crownFloatTr.localPosition = new Vector3(cp.x, 1.18f + Mathf.Sin(Time.time * 2.8f) * 0.08f, cp.z);
            }
            if (_teapotTr != null)
            {
                float targetTilt = _teapotPourTimer > 0f ? 28f : 0f;
                if (_teapotPourTimer > 0f) _teapotPourTimer = Mathf.Max(0f, _teapotPourTimer - dt);
                _teapotTr.localRotation = Quaternion.Slerp(_teapotTr.localRotation, _teapotBaseRot * Quaternion.Euler(0f, 0f, targetTilt), Mathf.Clamp01(dt * 6f));
            }
            if (_roomLight != null)
            {
                float tgtInt = _nightLightDim ? 1.15f : 2.65f;
                Color tgtCol = _nightLightDim ? Palette.Hex("#FFD699") : Palette.Hex("#FFF3DC");
                _roomLight.intensity = Mathf.Lerp(_roomLight.intensity, tgtInt, Mathf.Clamp01(dt * 3f));
                _roomLight.color = Color.Lerp(_roomLight.color, tgtCol, Mathf.Clamp01(dt * 3f));
            }
            if (_onBed && _nightLightDim)
            {
                _sleepStarTimer -= dt;
                if (_sleepStarTimer <= 0f)
                {
                    _sleepStarTimer = 1.1f;
                    SpawnBurst(new Vector3(-0.35f, 1.55f, -0.90f), 4, new[] { Palette.GoldAccent, Palette.StarTint, Palette.FlowerPink }, ParticleKind.Sparkle);
                }
            }

            Quaternion camRot = _mainCam != null ? _mainCam.transform.rotation : Quaternion.identity;
            _fx?.Tick(dt, Time.time, null, camRot);

            UpdateCharacters(dt);
        }

        private void UpdateCharacters(float dt)
        {
            if (_heroGroup == null || _compGroup == null) return;

            if (_directMoveTimer > 0f) _directMoveTimer = Mathf.Max(0f, _directMoveTimer - dt);
            Vector3 diff = _heroTarget - _heroPos;
            float dist = diff.magnitude;
            bool moving = _directMoveTimer > 0f;
            if (dist > 0.08f)
            {
                float step = Mathf.Min(dist, 2.8f * dt);
                Vector3 nextPos = _heroPos + diff.normalized * step;
                bool allowBed = _onBed || (_pendingHit == DollhouseHitKind.Bed && dist < 1.35f);
                nextPos = ResolveWalkPos(nextPos, allowBed);
                if (!allowBed) nextPos.y = 0f;
                _heroPos = nextPos;
                _heroDir = new Vector3(diff.x, 0f, diff.z);
                if (_heroDir.sqrMagnitude < 0.001f) _heroDir = new Vector3(0f, 0f, 1f);
                _walkPhase += dt * 10f;
                moving = true;
            }
            else if (_pendingHit.HasValue)
            {
                var hk = _pendingHit.Value;
                _pendingHit = null;
                ExecutePending(hk);
            }

            if (_twirlTimer > 0f) _twirlTimer = Mathf.Max(0f, _twirlTimer - dt);
            if (_jumpTimer > 0f) _jumpTimer = Mathf.Max(0f, _jumpTimer - dt);
            float twirlProg = _twirlTimer > 0f ? 1f - _twirlTimer / 1.1f : 0f;
            float jump = (twirlProg > 0f ? Mathf.Sin(twirlProg * Mathf.PI) * 0.36f : 0f) +
                         (_jumpTimer > 0f ? Mathf.Abs(Mathf.Sin(_jumpTimer * 10f)) * 0.30f : 0f);

            _heroGroup.localPosition = _heroPos;
            if (_heroVisual != null)
            {
                _heroVisual.localPosition = new Vector3(0f, jump, 0f);
                Quaternion desired = Quaternion.LookRotation(_heroDir.normalized, Vector3.up);
                if (twirlProg > 0f) _heroVisual.localRotation = desired * Quaternion.Euler(0f, twirlProg * 720f, 0f);
                else _heroVisual.localRotation = Quaternion.Slerp(_heroVisual.localRotation, desired, Mathf.Clamp01(dt * 10f));

                float swing = moving ? Mathf.Sin(_walkPhase) * 32f : 0f;
                if (_pLegL != null) _pLegL.localRotation = _pLegLBase * Quaternion.Euler(swing, 0f, 0f);
                if (_pLegR != null) _pLegR.localRotation = _pLegRBase * Quaternion.Euler(-swing, 0f, 0f);
                if (_pArmL != null) _pArmL.localRotation = _pArmLBase * Quaternion.Euler(twirlProg > 0f ? -70f : -swing * 0.7f, 0f, twirlProg > 0f ? 26f : 0f);
                if (_pArmR != null) _pArmR.localRotation = _pArmRBase * Quaternion.Euler(twirlProg > 0f ? -70f : swing * 0.7f, 0f, twirlProg > 0f ? -26f : 0f);
                if (_pTorso != null) _pTorso.localPosition = _pTorsoBasePos + new Vector3(0f, moving ? Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.04f : Mathf.Sin(Time.time * 2.4f) * 0.012f, 0f);
            }

            // Companion follows cheerfully beside/behind while respecting furniture footprints
            Vector3 cTgt = ResolveWalkPos(_heroPos + new Vector3(-0.92f, 0f, 0.25f), false);
            cTgt.y = 0f;
            Vector3 cDiff = cTgt - _compPos;
            float cDist = cDiff.magnitude;
            if (cDist > 0.14f)
            {
                float cStep = Mathf.Min(cDist, 2.5f * dt);
                Vector3 nextComp = _compPos + cDiff.normalized * cStep;
                nextComp = ResolveWalkPos(nextComp, false);
                nextComp.y = 0f;
                _compPos = nextComp;
                _compDir = new Vector3(cDiff.x, 0f, cDiff.z);
                if (_compDir.sqrMagnitude < 0.001f) _compDir = new Vector3(0f, 0f, 1f);
                _hopPhase += dt * 10f;
            }
            else if (_compHappyTimer > 0f) _hopPhase += dt * 12f;
            else _hopPhase = 0f;
            if (!_onBed)
                PushOutCircle(ref _compPos, _heroPos.x, _heroPos.z, 0.68f);
            _compPos = ResolveWalkPos(_compPos, false);
            _compPos.y = 0f;
            if (_compHappyTimer > 0f) _compHappyTimer = Mathf.Max(0f, _compHappyTimer - dt);

            bool isOwley = _heroId == HeroId.Mathilda;
            float cy = isOwley
                ? 0.28f + Mathf.Sin(Time.time * 3.0f) * 0.07f + (_compHappyTimer > 0f ? Mathf.Abs(Mathf.Sin(_compHappyTimer * 10f)) * 0.22f : 0f)
                : (_compHappyTimer > 0f ? Mathf.Abs(Mathf.Sin(_compHappyTimer * 12f)) * 0.30f : Mathf.Abs(Mathf.Sin(_hopPhase)) * 0.14f);

            _compGroup.localPosition = _compPos;
            if (_compVisual != null)
            {
                _compVisual.localPosition = new Vector3(0f, cy, 0f);
                _compVisual.localRotation = Quaternion.Slerp(_compVisual.localRotation, Quaternion.LookRotation(_compDir.normalized, Vector3.up), Mathf.Clamp01(dt * 10f));
                if (isOwley)
                {
                    float flap = Mathf.Sin(Time.time * (_compHappyTimer > 0f ? 16f : 7.5f)) * (_compHappyTimer > 0f ? 34f : 14f);
                    if (_hWingL != null) _hWingL.localRotation = _hWingLBase * Quaternion.Euler(0f, flap, 0f);
                    if (_hWingR != null) _hWingR.localRotation = _hWingRBase * Quaternion.Euler(0f, -flap, 0f);
                }
                else
                {
                    float earFlop = cy * 40f;
                    if (_hEarL != null) _hEarL.localRotation = _hEarLBase * Quaternion.Euler(-7f + earFlop, 0f, -10f);
                    if (_hEarR != null) _hEarR.localRotation = _hEarRBase * Quaternion.Euler(-7f + earFlop, 0f, 10f);
                    if (_hTail != null) _hTail.localRotation = _hTailBase * Quaternion.Euler(0f, Mathf.Sin(Time.time * 8f) * 14f, 0f);
                }
            }
        }

        private static Transform FindChildDeep(Transform parent, string name)
        {
            if (parent == null) return null;
            if (parent.name == name) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindChildDeep(parent.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
