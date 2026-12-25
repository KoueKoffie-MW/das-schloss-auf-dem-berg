using System.Collections.Generic;
using UnityEngine;

namespace Schloss
{
    internal struct SurfaceInfo
    {
        public int elev;
        public RampDir ramp;
        public string elevId;
        public string slideId;
    }

    internal delegate SurfaceInfo? SurfaceQuery(int ix, int iz);

    /// <summary>
    /// BFS grid pathfinder with safe corner-cutting across open flat tiles
    /// so hero movement curves smoothly instead of tracing robotic L-shapes.
    /// </summary>
    internal static class DioramaPathfinder
    {
        private static readonly Vector2Int[] Dirs =
        {
            Vector2Int.right,
            Vector2Int.left,
            Vector2Int.up,
            Vector2Int.down,
        };

        public static bool CanStep(SurfaceQuery surfaceAt, int ax, int az, int bx, int bz)
        {
            var a = surfaceAt(ax, az);
            var b = surfaceAt(bx, bz);
            if (!a.HasValue || !b.HasValue) return false;
            if (a.Value.elev == b.Value.elev) return true;

            int dx = bx - ax, dz = bz - az;
            RampDir dir = dz == -1 ? RampDir.N : dz == 1 ? RampDir.S : dx == 1 ? RampDir.E : RampDir.W;
            RampDir opp = dir == RampDir.N ? RampDir.S : dir == RampDir.S ? RampDir.N : dir == RampDir.E ? RampDir.W : RampDir.E;

            if (b.Value.elev == a.Value.elev + 1 && a.Value.ramp == dir) return true;
            if (a.Value.elev == b.Value.elev + 1 && b.Value.ramp == opp) return true;
            return false;
        }

        public static List<Vector2> FindPath(SurfaceQuery surfaceAt, float sx, float sz, int tx, int tz)
        {
            var start = new Vector2Int(Mathf.RoundToInt(sx), Mathf.RoundToInt(sz));
            var goal = new Vector2Int(tx, tz);
            if (start == goal || !surfaceAt(goal.x, goal.y).HasValue) return new List<Vector2>();

            var q = new Queue<Vector2Int>();
            var parent = new Dictionary<Vector2Int, Vector2Int?>();
            q.Enqueue(start);
            parent[start] = null;

            while (q.Count > 0)
            {
                var c = q.Dequeue();
                if (c == goal)
                {
                    var gridPath = Reconstruct(parent, start, goal);
                    return SmoothPath(surfaceAt, new Vector2(sx, sz), gridPath);
                }
                foreach (var d in Dirs)
                {
                    var n = c + d;
                    if (parent.ContainsKey(n)) continue;
                    if (CanStep(surfaceAt, c.x, c.y, n.x, n.y))
                    {
                        parent[n] = c;
                        q.Enqueue(n);
                    }
                }
            }
            return new List<Vector2>();
        }

        public static List<Vector2> FindNearestReachablePath(SurfaceQuery surfaceAt, float sx, float sz, int tx, int tz)
        {
            var start = new Vector2Int(Mathf.RoundToInt(sx), Mathf.RoundToInt(sz));
            var q = new Queue<Vector2Int>();
            var parent = new Dictionary<Vector2Int, Vector2Int?>();
            q.Enqueue(start);
            parent[start] = null;

            Vector2Int best = start;
            float bestD = Vector2.Distance(start, new Vector2(tx, tz));

            while (q.Count > 0)
            {
                var c = q.Dequeue();
                float d = Vector2.Distance(c, new Vector2(tx, tz));
                if (d < bestD - 0.001f) { bestD = d; best = c; }
                foreach (var dir in Dirs)
                {
                    var n = c + dir;
                    if (parent.ContainsKey(n)) continue;
                    if (CanStep(surfaceAt, c.x, c.y, n.x, n.y))
                    {
                        parent[n] = c;
                        q.Enqueue(n);
                    }
                }
            }

            if (best == start) return new List<Vector2>();
            var gridPath = Reconstruct(parent, start, best);
            return SmoothPath(surfaceAt, new Vector2(sx, sz), gridPath);
        }

        private static List<Vector2Int> Reconstruct(Dictionary<Vector2Int, Vector2Int?> parent, Vector2Int start, Vector2Int goal)
        {
            var res = new List<Vector2Int>();
            Vector2Int? cur = goal;
            while (cur.HasValue && cur.Value != start)
            {
                res.Add(cur.Value);
                cur = parent[cur.Value];
            }
            res.Reverse();
            return res;
        }

        private static bool IsOpenFlat(SurfaceInfo? s, int elev)
        {
            return s.HasValue
                && s.Value.elev == elev
                && s.Value.ramp == RampDir.None
                && s.Value.elevId == null
                && s.Value.slideId == null;
        }

        private static bool HasClearFlatCorridor(SurfaceQuery surfaceAt, Vector2 a, Vector2 b, List<Vector2Int> cells, int fromIdx, int toIdx)
        {
            var startSurf = surfaceAt(Mathf.RoundToInt(a.x), Mathf.RoundToInt(a.y));
            if (!startSurf.HasValue || startSurf.Value.ramp != RampDir.None || startSurf.Value.elevId != null || startSurf.Value.slideId != null)
                return false;
            int elev = startSurf.Value.elev;

            for (int k = fromIdx; k <= toIdx; k++)
            {
                if (!IsOpenFlat(surfaceAt(cells[k].x, cells[k].y), elev))
                    return false;
            }

            Vector2 delta = b - a;
            float dist = delta.magnitude;
            if (dist < 0.01f) return true;

            Vector2 dir = delta / dist;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            int steps = Mathf.Max(2, Mathf.CeilToInt(dist / 0.18f));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                Vector2 p = Vector2.Lerp(a, b, t);
                if (!IsOpenFlat(surfaceAt(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)), elev))
                    return false;
                Vector2 pl = p + perp * 0.28f;
                Vector2 pr = p - perp * 0.28f;
                if (!IsOpenFlat(surfaceAt(Mathf.RoundToInt(pl.x), Mathf.RoundToInt(pl.y)), elev))
                    return false;
                if (!IsOpenFlat(surfaceAt(Mathf.RoundToInt(pr.x), Mathf.RoundToInt(pr.y)), elev))
                    return false;
            }
            return true;
        }

        private static List<Vector2> SmoothPath(SurfaceQuery surfaceAt, Vector2 start, List<Vector2Int> gridPath)
        {
            var result = new List<Vector2>();
            if (gridPath == null || gridPath.Count == 0) return result;
            if (gridPath.Count == 1)
            {
                result.Add(new Vector2(gridPath[0].x, gridPath[0].y));
                return result;
            }

            var cells = new List<Vector2Int>(gridPath.Count + 1)
            {
                new Vector2Int(Mathf.RoundToInt(start.x), Mathf.RoundToInt(start.y)),
            };
            cells.AddRange(gridPath);

            int curIdx = 0;
            Vector2 curPt = start;
            while (curIdx < cells.Count - 1)
            {
                int nextIdx = curIdx + 1;
                // Greedily skip ahead only across verified open flat corridors (never clips stairs, voids, water, or obstacles).
                for (int j = cells.Count - 1; j > curIdx + 1; j--)
                {
                    var cand = new Vector2(cells[j].x, cells[j].y);
                    if (HasClearFlatCorridor(surfaceAt, curPt, cand, cells, curIdx, j))
                    {
                        nextIdx = j;
                        break;
                    }
                }
                curIdx = nextIdx;
                curPt = new Vector2(cells[curIdx].x, cells[curIdx].y);
                result.Add(curPt);
            }
            return result;
        }
    }
}
