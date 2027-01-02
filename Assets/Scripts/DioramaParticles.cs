using System;
using System.Collections.Generic;
using UnityEngine;

namespace Schloss
{
    internal enum ParticleKind
    {
        Sparkle,
        Heart,
        Petal,
        WaterDrop,
    }

    /// <summary>
    /// Owns floating soap bubbles and fairytale billboard burst particles
    /// (stars, hearts, rose petals, and sparkling water drops — zero blocky octahedrons!).
    /// </summary>
    internal sealed class DioramaParticles
    {
        private class BubbleRt
        {
            public Transform tr;
            public float x, y, z, speedY, phase;
        }

        private class ParticleRt
        {
            public Transform tr;
            public Renderer rend;
            public ParticleKind kind;
            public Vector3 vel;
            public float age, life, baseScale, gravity, spin, rotZ, swayPhase;
            public Color color;
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly List<BubbleRt> _bubbles = new List<BubbleRt>();
        private readonly List<ParticleRt> _particles = new List<ParticleRt>();
        private readonly Material[] _kindMaterials = new Material[4];
        private readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();
        private readonly Action<UnityEngine.Object> _safeDestroy;

        private Texture2D _starTex;
        private Texture2D _heartTex;
        private Texture2D _petalTex;
        private Texture2D _dropTex;

        public int ActiveParticleCount => _particles.Count;
        public int CachedMaterialCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _kindMaterials.Length; i++)
                    if (_kindMaterials[i] != null) count++;
                return count;
            }
        }

        public DioramaParticles(Action<UnityEngine.Object> safeDestroy)
        {
            _safeDestroy = safeDestroy;
        }

        private void EnsureTextures()
        {
            if (_starTex == null) _starTex = Palette.MakeParticleStarTexture(128);
            if (_heartTex == null) _heartTex = Palette.MakeParticleHeartTexture(128);
            if (_petalTex == null) _petalTex = Palette.MakeParticlePetalTexture(128);
            if (_dropTex == null) _dropTex = Palette.MakeParticleDropTexture(128);
        }

        private Texture2D GetTex(ParticleKind kind)
        {
            EnsureTextures();
            switch (kind)
            {
                case ParticleKind.Heart:     return _heartTex;
                case ParticleKind.Petal:     return _petalTex;
                case ParticleKind.WaterDrop: return _dropTex;
                default:                     return _starTex;
            }
        }

        private Material GetOrCreateMaterial(ParticleKind kind, Func<Texture2D, Color, float, Material> cloneTransparentUnlit)
        {
            int idx = (int)kind;
            if (idx < 0 || idx >= _kindMaterials.Length) idx = 0;
            if (_kindMaterials[idx] == null && cloneTransparentUnlit != null)
                _kindMaterials[idx] = cloneTransparentUnlit(GetTex(kind), Color.white, 1f);
            return _kindMaterials[idx];
        }

        private void ApplyColor(Renderer rend, Color c)
        {
            if (rend == null) return;
            _mpb.Clear();
            _mpb.SetColor(BaseColorId, c);
            _mpb.SetColor(ColorId, c);
            rend.SetPropertyBlock(_mpb);
        }

        private static ParticleKind InferKind(Color[] colors, int idx)
        {
            if (colors == Palette.ParticleHearts)
                return idx % 3 == 0 ? ParticleKind.Sparkle : ParticleKind.Heart;
            if (colors == Palette.ParticlePetals)
                return idx % 4 == 0 ? ParticleKind.Sparkle : ParticleKind.Petal;
            if (colors == Palette.ParticleWater)
                return idx % 3 == 0 ? ParticleKind.Sparkle : ParticleKind.WaterDrop;
            return idx % 4 == 0 ? ParticleKind.Heart : ParticleKind.Sparkle;
        }

        public void SpawnBubble(Transform fxRoot, Material bubbleMat, int gridSize)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Bubble";
            float r = UnityEngine.Random.Range(0.24f, 0.34f);
            q.transform.SetParent(fxRoot, false);
            q.transform.localScale = Vector3.one * r;
            q.GetComponent<Renderer>().sharedMaterial = bubbleMat;
            q.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.Bubble };
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float d = UnityEngine.Random.Range(5.8f, gridSize * 0.72f);
            float y = UnityEngine.Random.Range(1.2f, 3.0f);
            float x = Mathf.Cos(a) * d;
            float z = Mathf.Sin(a) * d;
            q.transform.localPosition = new Vector3(x, y, z);
            _bubbles.Add(new BubbleRt
            {
                tr = q.transform,
                x = x,
                y = y,
                z = z,
                speedY = UnityEngine.Random.Range(0.28f, 0.55f),
                phase = UnityEngine.Random.Range(0f, 6.28f),
            });
        }

        public void SpawnBubbleAt(Transform fxRoot, Material bubbleMat, Vector3 localPos, float radius = 0.28f)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Bubble";
            q.transform.SetParent(fxRoot, false);
            q.transform.localScale = Vector3.one * radius;
            q.transform.localPosition = localPos;
            q.GetComponent<Renderer>().sharedMaterial = bubbleMat;
            q.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.Bubble };
            _bubbles.Add(new BubbleRt
            {
                tr = q.transform,
                x = localPos.x,
                y = localPos.y,
                z = localPos.z,
                speedY = 0.34f,
                phase = (localPos.x * 1.7f + localPos.y * 0.9f),
            });
        }

        public void SpawnBurst(
            Transform fxRoot,
            Vector3 pos,
            int count,
            Color[] colors,
            Func<Texture2D, Color, float, Material> cloneTransparentUnlit,
            ParticleKind? forcedKind = null)
        {
            if (colors == null || colors.Length == 0) colors = Palette.Rainbow;
            EnsureTextures();

            for (int i = 0; i < count; i++)
            {
                ParticleKind kind = forcedKind ?? InferKind(colors, i);
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "Particle_" + kind;
                _safeDestroy(q.GetComponent<Collider>());
                q.transform.SetParent(fxRoot, false);
                q.transform.localPosition = pos;

                Color col = colors[i % colors.Length];
                var mat = GetOrCreateMaterial(kind, cloneTransparentUnlit);
                var rend = q.GetComponent<Renderer>();
                rend.sharedMaterial = mat;
                ApplyColor(rend, col);

                float a = (count > 1 ? (i / (float)count) * Mathf.PI * 2f : 0f) + UnityEngine.Random.Range(-0.28f, 0.28f);
                float spd = kind == ParticleKind.Petal ? UnityEngine.Random.Range(0.75f, 1.75f) : UnityEngine.Random.Range(1.05f, 2.35f);
                float upSpd = kind == ParticleKind.Petal ? UnityEngine.Random.Range(1.5f, 2.8f) : UnityEngine.Random.Range(1.9f, 3.6f);
                float baseScale = kind == ParticleKind.Sparkle ? UnityEngine.Random.Range(0.36f, 0.50f)
                                : kind == ParticleKind.Heart   ? UnityEngine.Random.Range(0.26f, 0.36f)
                                : kind == ParticleKind.Petal   ? UnityEngine.Random.Range(0.26f, 0.36f)
                                                               : UnityEngine.Random.Range(0.26f, 0.34f);
                float gravity = kind == ParticleKind.Petal ? 2.2f : (kind == ParticleKind.Sparkle ? 3.1f : 4.6f);

                _particles.Add(new ParticleRt
                {
                    tr = q.transform,
                    rend = rend,
                    kind = kind,
                    vel = new Vector3(Mathf.Cos(a) * spd, upSpd, Mathf.Sin(a) * spd),
                    age = 0f,
                    life = kind == ParticleKind.Petal ? UnityEngine.Random.Range(1.0f, 1.55f) : UnityEngine.Random.Range(0.75f, 1.25f),
                    baseScale = baseScale,
                    gravity = gravity,
                    spin = kind == ParticleKind.Heart ? UnityEngine.Random.Range(-32f, 32f) : UnityEngine.Random.Range(-140f, 140f),
                    rotZ = UnityEngine.Random.Range(0f, 360f),
                    swayPhase = UnityEngine.Random.Range(0f, 6.28f),
                    color = col,
                });
            }
        }

        public bool TryPopBubble(Transform tr, Transform fxRoot, Func<Texture2D, Color, float, Material> cloneTransparentUnlit, out Vector3 popPos)
        {
            popPos = tr != null ? tr.position : Vector3.zero;
            if (tr == null) return false;
            int idx = _bubbles.FindIndex(b => b.tr == tr);
            if (idx < 0) return false;
            var b = _bubbles[idx];
            popPos = b.tr.position;
            _safeDestroy(b.tr.gameObject);
            _bubbles.RemoveAt(idx);
            SpawnBurst(fxRoot, popPos, 10, Palette.ParticleWater, cloneTransparentUnlit, ParticleKind.WaterDrop);
            return true;
        }

        public void Tick(float dt, float tNow, Action<Transform> faceCameraY, Quaternion camRot)
        {
            foreach (var b in _bubbles)
            {
                if (b.tr == null) continue;
                b.y += b.speedY * dt;
                if (b.y > 3.6f) b.y = 0.6f;
                b.tr.localPosition = new Vector3(b.x + Mathf.Sin(tNow * 1.4f + b.phase) * 0.22f, b.y, b.z + Mathf.Cos(tNow * 1.1f + b.phase) * 0.22f);
                faceCameraY?.Invoke(b.tr);
            }

            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.age += dt;
                if (p.age >= p.life)
                {
                    _safeDestroy(p.tr != null ? p.tr.gameObject : null);
                    _particles.RemoveAt(i);
                    continue;
                }
                p.vel.y -= p.gravity * dt;
                Vector3 pos = p.tr.localPosition + p.vel * dt;
                if (p.kind == ParticleKind.Petal)
                    pos.x += Mathf.Sin(tNow * 5.2f + p.swayPhase) * 0.65f * dt;
                p.tr.localPosition = pos;

                p.rotZ += p.spin * dt;
                float zAngle = p.kind == ParticleKind.Heart || p.kind == ParticleKind.WaterDrop
                    ? Mathf.Sin(tNow * 4f + p.swayPhase) * 12f
                    : p.rotZ;
                p.tr.rotation = camRot * Quaternion.Euler(0f, 0f, zAngle);

                float u = p.age / p.life;
                float pop = u < 0.16f ? Mathf.Lerp(0.15f, 1.18f, u / 0.16f) : Mathf.Lerp(1.18f, 0.0f, (u - 0.16f) / 0.84f);
                float alpha = u < 0.10f ? u / 0.10f : (1f - (u - 0.10f) / 0.90f);
                if (p.kind == ParticleKind.Sparkle)
                {
                    float twinkle = 0.72f + 0.28f * Mathf.Sin(tNow * 18f + p.swayPhase);
                    alpha *= twinkle;
                    pop *= 0.88f + 0.16f * twinkle;
                }

                p.tr.localScale = Vector3.one * (p.baseScale * pop);
                Color c = p.color;
                c.a = Mathf.Clamp01(alpha);
                ApplyColor(p.rend, c);
            }
        }

        public void ClearParticles()
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                _safeDestroy(_particles[i].tr != null ? _particles[i].tr.gameObject : null);
            }
            _particles.Clear();
        }

        public void ClearBubbles()
        {
            _bubbles.Clear();
        }

        public void Dispose()
        {
            ClearParticles();
            _bubbles.Clear();
            for (int i = 0; i < _kindMaterials.Length; i++)
            {
                _safeDestroy(_kindMaterials[i]);
                _kindMaterials[i] = null;
            }
            _safeDestroy(_starTex);
            _safeDestroy(_heartTex);
            _safeDestroy(_petalTex);
            _safeDestroy(_dropTex);
            _starTex = _heartTex = _petalTex = _dropTex = null;
        }
    }
}
