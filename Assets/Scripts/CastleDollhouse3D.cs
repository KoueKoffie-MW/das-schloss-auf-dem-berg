using System;
using System.Collections.Generic;
using UnityEngine;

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
        private readonly List<ParticleRt> _particles = new List<ParticleRt>();

        private class ParticleRt
        {
            public Transform tr;
            public Renderer rend;
            public Vector3 vel;
            public float age, life, baseScale, gravity, spin;
            public Color color;
            public Material mat;
        }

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
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                SafeDestroy(_particles[i].mat);
                if (_particles[i].tr != null) SafeDestroy(_particles[i].tr.gameObject);
            }
            _particles.Clear();
        }

        public void Open(HeroId hero, OutfitId outfit, DollhouseRoom room = DollhouseRoom.Salon)
        {
            EnsureRefs();
            _heroId = hero;
            _outfitId = outfit;
            IsOpen = true;
            BuildRoom(room);
            _camRig?.SetDollhouseMode(true, new Vector3(-0.35f, 1.32f, -0.35f), 9.4f, 1.04f, 0.24f);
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
            _onBed = false;
            _pendingHit = null;
            Vector2 dir = worldDir.normalized;
            float step = 2.85f * dt;
            Vector3 next = _heroPos + new Vector3(dir.x * step, 0f, dir.y * step);
            next.x = Mathf.Clamp(next.x, -2.45f, 2.45f);
            next.z = Mathf.Clamp(next.z, -1.65f, 2.05f);
            next.y = 0f;
            _heroTarget = next;
            _heroPos = next;
            _heroDir = new Vector3(dir.x, 0f, dir.y);
            _walkPhase += dt * 10f;
            _directMoveTimer = 0.12f;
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
            float bestDist = 1.65f;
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
        }

        private Material MakeLit(Color color, float smoothness, Color? emissive = null, float emMul = 0f, List<Material> bucket = null)
        {
            return _game.CreateNormalizedLit(color, smoothness, null, emissive, emMul, bucket ?? _roomMats);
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

            // Floor slab + tap collider
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "RoomFloor";
            floor.transform.SetParent(_root.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.22f, 0f);
            floor.transform.localScale = new Vector3(6.6f, 0.44f, 5.4f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;
            floor.AddComponent<DollhouseHitProxy>().kind = DollhouseHitKind.Floor;

            // Cozy scalloped base trim
            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SafeDestroy(plinth.GetComponent<Collider>());
            plinth.transform.SetParent(_root.transform, false);
            plinth.transform.localPosition = new Vector3(0f, -0.50f, 0f);
            plinth.transform.localScale = new Vector3(6.9f, 0.16f, 5.7f);
            plinth.GetComponent<Renderer>().sharedMaterial = goldMat;

            // Back wall & Left cutaway wall
            var backWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SafeDestroy(backWall.GetComponent<Collider>());
            backWall.transform.SetParent(_root.transform, false);
            backWall.transform.localPosition = new Vector3(0f, 1.85f, -2.62f);
            backWall.transform.localScale = new Vector3(6.6f, 3.7f, 0.22f);
            backWall.GetComponent<Renderer>().sharedMaterial = wallMat;

            var leftWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SafeDestroy(leftWall.GetComponent<Collider>());
            leftWall.transform.SetParent(_root.transform, false);
            leftWall.transform.localPosition = new Vector3(-3.22f, 1.85f, 0f);
            leftWall.transform.localScale = new Vector3(0.22f, 3.7f, 5.4f);
            leftWall.GetComponent<Renderer>().sharedMaterial = wallMat;

            // White wainscoting & gold cornice moldings
            var wainB = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SafeDestroy(wainB.GetComponent<Collider>());
            wainB.transform.SetParent(_root.transform, false);
            wainB.transform.localPosition = new Vector3(0f, 0.48f, -2.49f);
            wainB.transform.localScale = new Vector3(6.5f, 0.96f, 0.06f);
            wainB.GetComponent<Renderer>().sharedMaterial = trimMat;

            var wainL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SafeDestroy(wainL.GetComponent<Collider>());
            wainL.transform.SetParent(_root.transform, false);
            wainL.transform.localPosition = new Vector3(-3.09f, 0.48f, 0f);
            wainL.transform.localScale = new Vector3(0.06f, 0.96f, 5.3f);
            wainL.GetComponent<Renderer>().sharedMaterial = trimMat;

            var moldB = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SafeDestroy(moldB.GetComponent<Collider>());
            moldB.transform.SetParent(_root.transform, false);
            moldB.transform.localPosition = new Vector3(0f, 3.66f, -2.46f);
            moldB.transform.localScale = new Vector3(6.6f, 0.14f, 0.16f);
            moldB.GetComponent<Renderer>().sharedMaterial = goldMat;

            var moldL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SafeDestroy(moldL.GetComponent<Collider>());
            moldL.transform.SetParent(_root.transform, false);
            moldL.transform.localPosition = new Vector3(-3.06f, 3.66f, 0f);
            moldL.transform.localScale = new Vector3(0.16f, 0.14f, 5.4f);
            moldL.GetComponent<Renderer>().sharedMaterial = goldMat;

            // Glowing castle window on back wall (shifted right in Bedroom so canopy bed never covers it)
            float winX = room == DollhouseRoom.Bedroom ? 1.85f : 0f;
            float winY = room == DollhouseRoom.Bedroom ? 2.30f : 2.25f;
            var winFrame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SafeDestroy(winFrame.GetComponent<Collider>());
            winFrame.transform.SetParent(_root.transform, false);
            winFrame.transform.localPosition = new Vector3(winX, winY, -2.49f);
            winFrame.transform.localScale = new Vector3(1.55f, 1.55f, 0.08f);
            winFrame.GetComponent<Renderer>().sharedMaterial = trimMat;

            var winGlow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            SafeDestroy(winGlow.GetComponent<Collider>());
            winGlow.transform.SetParent(_root.transform, false);
            winGlow.transform.localPosition = new Vector3(winX, winY, -2.44f);
            winGlow.transform.localScale = new Vector3(1.28f, 1.28f, 1f);
            winGlow.GetComponent<Renderer>().sharedMaterial = winMat;

            var mulH = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SafeDestroy(mulH.GetComponent<Collider>());
            mulH.transform.SetParent(_root.transform, false);
            mulH.transform.localPosition = new Vector3(winX, winY, -2.43f);
            mulH.transform.localScale = new Vector3(1.32f, 0.07f, 0.04f);
            mulH.GetComponent<Renderer>().sharedMaterial = trimMat;

            var mulV = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SafeDestroy(mulV.GetComponent<Collider>());
            mulV.transform.SetParent(_root.transform, false);
            mulV.transform.localPosition = new Vector3(winX, winY, -2.43f);
            mulV.transform.localScale = new Vector3(0.07f, 1.32f, 0.04f);
            mulV.GetComponent<Renderer>().sharedMaterial = trimMat;

            // Plush circular rug
            var rug = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            SafeDestroy(rug.GetComponent<Collider>());
            rug.transform.SetParent(_root.transform, false);
            rug.transform.localPosition = new Vector3(0.1f, 0.02f, 0.45f);
            rug.transform.localScale = new Vector3(2.9f, 0.025f, 2.2f);
            rug.GetComponent<Renderer>().sharedMaterial = rugMat;

            var rugRim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            SafeDestroy(rugRim.GetComponent<Collider>());
            rugRim.transform.SetParent(_root.transform, false);
            rugRim.transform.localPosition = new Vector3(0.1f, 0.014f, 0.45f);
            rugRim.transform.localScale = new Vector3(3.1f, 0.02f, 2.4f);
            rugRim.GetComponent<Renderer>().sharedMaterial = goldMat;

            // Room point light
            var lGo = new GameObject("RoomLight");
            lGo.transform.SetParent(_root.transform, false);
            lGo.transform.localPosition = new Vector3(0.2f, 3.1f, 0.5f);
            _roomLight = lGo.AddComponent<Light>();
            _roomLight.type = LightType.Point;
            _roomLight.color = Palette.Hex("#FFF3DC");
            _roomLight.range = 12f;
            _roomLight.intensity = 2.6f;

            // Place room-specific Blender 3D furniture!
            if (room == DollhouseRoom.Salon)
            {
                PlaceModel("doll_throne_3d", new Vector3(-1.55f, 0f, -1.25f), 20f, 1.05f, DollhouseHitKind.Throne, new Vector3(0f, 0.9f, 0f), new Vector3(1.1f, 1.9f, 1.0f));
                PlaceModel("doll_mirror_3d", new Vector3(1.75f, 0f, -1.15f), -25f, 1.05f, DollhouseHitKind.Mirror, new Vector3(0f, 0.95f, 0f), new Vector3(1.2f, 1.9f, 0.7f));

                // Floating sparkling royal crown centerpiece above plush pedestal
                var ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                SafeDestroy(ped.GetComponent<Collider>());
                ped.transform.SetParent(_root.transform, false);
                ped.transform.localPosition = new Vector3(0f, 0.42f, -1.35f);
                ped.transform.localScale = new Vector3(0.75f, 0.42f, 0.75f);
                ped.GetComponent<Renderer>().sharedMaterial = trimMat;

                var cGo = new GameObject("SalonCrown");
                cGo.transform.SetParent(_root.transform, false);
                cGo.transform.localPosition = new Vector3(0f, 1.18f, -1.35f);
                var cCol = cGo.AddComponent<SphereCollider>();
                cCol.radius = 0.48f;
                cGo.AddComponent<DollhouseHitProxy>().kind = DollhouseHitKind.Crown;
                var gem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                SafeDestroy(gem.GetComponent<Collider>());
                gem.transform.SetParent(cGo.transform, false);
                gem.transform.localScale = new Vector3(0.54f, 0.16f, 0.54f);
                gem.GetComponent<Renderer>().sharedMaterial = goldMat;
                for (int i = 0; i < 5; i++)
                {
                    float a = (i / 5f) * Mathf.PI * 2f;
                    var pt = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    SafeDestroy(pt.GetComponent<Collider>());
                    pt.transform.SetParent(cGo.transform, false);
                    pt.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.24f, 0.18f, Mathf.Sin(a) * 0.24f);
                    pt.transform.localScale = Vector3.one * 0.16f;
                    pt.GetComponent<Renderer>().sharedMaterial = (i % 2 == 0) ? goldMat : rugMat;
                }
                _crownFloatTr = cGo.transform;

                _heroPos = _heroTarget = new Vector3(0.35f, 0f, 0.95f);
                _compPos = new Vector3(-0.75f, 0f, 1.05f);
            }
            else if (room == DollhouseRoom.Tea)
            {
                var tableGo = PlaceModel("doll_tea_table_3d", new Vector3(0.05f, 0f, -0.35f), 0f, 1.10f, DollhouseHitKind.TeaTable, new Vector3(0f, 0.65f, 0f), new Vector3(1.8f, 1.3f, 1.8f));
                _teapotTr = FindChildDeep(tableGo.transform, "Teapot");
                if (_teapotTr != null) _teapotBaseRot = _teapotTr.localRotation;

                // Dedicated clickable Cupcakes hitbox slightly right of center
                var cakeHit = new GameObject("CupcakesHit");
                cakeHit.transform.SetParent(tableGo.transform, false);
                cakeHit.transform.localPosition = new Vector3(0.30f, 0.92f, -0.15f);
                cakeHit.AddComponent<SphereCollider>().radius = 0.44f;
                cakeHit.AddComponent<DollhouseHitProxy>().kind = DollhouseHitKind.Cupcakes;

                PlaceModel("doll_tea_chair_3d", new Vector3(-1.55f, 0f, -0.35f), -90f, 1.10f, DollhouseHitKind.Floor, new Vector3(0f, 0.5f, 0f), new Vector3(0.75f, 1.0f, 0.75f));
                PlaceModel("doll_tea_chair_3d", new Vector3(1.65f, 0f, -0.35f), 90f, 1.10f, DollhouseHitKind.Floor, new Vector3(0f, 0.5f, 0f), new Vector3(0.75f, 1.0f, 0.75f));

                _heroPos = _heroTarget = new Vector3(0.95f, 0f, 1.15f);
                _compPos = new Vector3(-0.85f, 0f, 1.15f);
            }
            else
            {
                PlaceModel("doll_bed_3d", new Vector3(-0.55f, 0f, -0.95f), 0f, 1.08f, DollhouseHitKind.Bed, new Vector3(0f, 0.9f, 0f), new Vector3(2.3f, 2.0f, 1.7f));
                var lampGo = PlaceModel("doll_lamp_3d", new Vector3(1.65f, 0f, -1.25f), -18f, 1.08f, DollhouseHitKind.Lamp, new Vector3(0f, 0.75f, 0f), new Vector3(0.95f, 1.55f, 0.85f));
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
                        lp.x = Mathf.Clamp(lp.x, -2.45f, 2.45f);
                        lp.z = Mathf.Clamp(lp.z, -1.65f, 2.05f);
                        lp.y = 0f;
                        _heroTarget = lp;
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

        private void SpawnBurst(Vector3 pos, int count, Color[] colors)
        {
            if (_root == null) return;
            for (int i = 0; i < count; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                SafeDestroy(p.GetComponent<Collider>());
                p.transform.SetParent(_root.transform, false);
                p.transform.localPosition = pos;
                Color col = colors[i % colors.Length];
                var mat = _game.CreateUnlitTransparent(null, col, 1f, null);
                var rend = p.GetComponent<Renderer>();
                rend.sharedMaterial = mat;
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(0.7f, 1.8f);
                _particles.Add(new ParticleRt
                {
                    tr = p.transform,
                    rend = rend,
                    mat = mat,
                    vel = new Vector3(Mathf.Cos(a) * spd, UnityEngine.Random.Range(1.4f, 2.8f), Mathf.Sin(a) * spd),
                    age = 0f,
                    life = UnityEngine.Random.Range(0.65f, 1.15f),
                    baseScale = UnityEngine.Random.Range(0.11f, 0.19f),
                    gravity = 3.8f,
                    spin = UnityEngine.Random.Range(-180f, 180f),
                    color = col,
                });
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
                    SpawnBurst(new Vector3(-0.35f, 1.55f, -0.90f), 3, new[] { Palette.GoldAccent, Palette.StarTint, Palette.FlowerPink });
                }
            }

            // Update particles
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.age += dt;
                if (p.age >= p.life)
                {
                    SafeDestroy(p.mat);
                    if (p.tr != null) SafeDestroy(p.tr.gameObject);
                    _particles.RemoveAt(i);
                    continue;
                }
                p.vel.y -= p.gravity * dt;
                p.tr.localPosition += p.vel * dt;
                float f = 1f - p.age / p.life;
                p.tr.localScale = Vector3.one * (p.baseScale * f);
                Color c = p.color; c.a = f;
                if (p.mat.HasProperty("_BaseColor")) p.mat.SetColor("_BaseColor", c);
            }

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
                _heroPos += diff.normalized * step;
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

            // Companion follows cheerfully beside/behind
            Vector3 cTgt = _heroPos + new Vector3(-0.92f, _onBed ? 0f : 0f, 0.25f);
            cTgt.x = Mathf.Clamp(cTgt.x, -2.5f, 2.5f);
            cTgt.z = Mathf.Clamp(cTgt.z, -1.7f, 2.1f);
            Vector3 cDiff = cTgt - _compPos;
            float cDist = cDiff.magnitude;
            if (cDist > 0.14f)
            {
                float cStep = Mathf.Min(cDist, 2.5f * dt);
                _compPos += cDiff.normalized * cStep;
                _compDir = new Vector3(cDiff.x, 0f, cDiff.z);
                if (_compDir.sqrMagnitude < 0.001f) _compDir = new Vector3(0f, 0f, 1f);
                _hopPhase += dt * 10f;
            }
            else if (_compHappyTimer > 0f) _hopPhase += dt * 12f;
            else _hopPhase = 0f;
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
