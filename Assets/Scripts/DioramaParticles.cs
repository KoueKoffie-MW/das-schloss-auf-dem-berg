using System;
using System.Collections.Generic;
using UnityEngine;

namespace Schloss
{
    /// <summary>
    /// Owns floating soap bubbles and celebratory burst particle lifecycles,
    /// including clean material disposal in EditMode and PlayMode.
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
            public Vector3 vel;
            public float age, life, baseScale, gravity, spin;
            public Color color;
        }

        private readonly List<BubbleRt> _bubbles = new List<BubbleRt>();
        private readonly List<ParticleRt> _particles = new List<ParticleRt>();
        private readonly Action<UnityEngine.Object> _safeDestroy;

        public DioramaParticles(Action<UnityEngine.Object> safeDestroy)
        {
            _safeDestroy = safeDestroy;
        }

        public void SpawnBubble(Transform fxRoot, Material bubbleMat, int gridSize)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Bubble";
            float r = UnityEngine.Random.Range(0.45f, 0.72f);
            q.transform.SetParent(fxRoot, false);
            q.transform.localScale = Vector3.one * r;
            q.GetComponent<Renderer>().sharedMaterial = bubbleMat;
            q.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.Bubble };
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float d = UnityEngine.Random.Range(2.0f, gridSize * 0.52f);
            float y = UnityEngine.Random.Range(0.9f, 4.2f);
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

        public void SpawnBurst(Transform fxRoot, Vector3 pos, int count, Color[] colors, Func<Texture2D, Color, float, Material> cloneTransparentUnlit)
        {
            for (int i = 0; i < count; i++)
            {
                var p = DioramaWorldBuilder.CreateShapeGO("Particle", MeshHelper.Octahedron());
                p.transform.SetParent(fxRoot, false);
                p.transform.localPosition = pos;
                Color col = colors[i % colors.Length];
                var mat = cloneTransparentUnlit(null, col, 1f);
                var rend = p.GetComponent<Renderer>();
                rend.sharedMaterial = mat;
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(1.0f, 2.5f);
                _particles.Add(new ParticleRt
                {
                    tr = p.transform,
                    rend = rend,
                    vel = new Vector3(Mathf.Cos(a) * spd, UnityEngine.Random.Range(1.8f, 3.8f), Mathf.Sin(a) * spd),
                    age = 0f,
                    life = UnityEngine.Random.Range(0.65f, 1.15f),
                    baseScale = UnityEngine.Random.Range(0.14f, 0.22f),
                    gravity = 5.2f,
                    spin = UnityEngine.Random.Range(-180f, 180f),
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
            SpawnBurst(fxRoot, popPos, 10, Palette.ParticleWater, cloneTransparentUnlit);
            return true;
        }

        public void Tick(float dt, float tNow, Action<Transform> faceCameraY)
        {
            foreach (var b in _bubbles)
            {
                if (b.tr == null) continue;
                b.y += b.speedY * dt;
                if (b.y > 6.8f) b.y = 0.6f;
                b.tr.localPosition = new Vector3(b.x + Mathf.Sin(tNow * 1.4f + b.phase) * 0.22f, b.y, b.z + Mathf.Cos(tNow * 1.1f + b.phase) * 0.22f);
                faceCameraY?.Invoke(b.tr);
            }

            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.age += dt;
                if (p.age >= p.life)
                {
                    _safeDestroy(p.rend != null ? p.rend.sharedMaterial : null);
                    _safeDestroy(p.tr != null ? p.tr.gameObject : null);
                    _particles.RemoveAt(i);
                    continue;
                }
                p.vel.y -= p.gravity * dt;
                p.tr.localPosition += p.vel * dt;
                p.tr.Rotate(p.spin * dt, p.spin * dt, 0f);
                float f = 1f - p.age / p.life;
                p.tr.localScale = Vector3.one * (p.baseScale * f);
                Color c = p.color;
                c.a = f;
                p.rend.sharedMaterial.SetColor("_BaseColor", c);
            }
        }

        public void ClearBubbles()
        {
            _bubbles.Clear();
        }

        public void Dispose()
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
                _safeDestroy(_particles[i].rend != null ? _particles[i].rend.sharedMaterial : null);
            _particles.Clear();
            _bubbles.Clear();
        }
    }
}
