using System.Collections.Generic;
using UnityEngine;

namespace VoidStunts
{
    /// <summary>
    /// The level seen from above, baked once at load by raycasting a 256² grid onto the colliders: a styled map texture for
    /// the minimap and a height-aware drivable grid for routes (A* with octile steps; a step is only allowed between cells
    /// whose surfaces are within 1.7 m of each other, so a route never jumps off a skyway or up a wall).
    /// </summary>
    public class MapData
    {
        public const int N = 256;
        public float ext, cell; public Texture2D tex;
        readonly float[] h = new float[N * N]; readonly byte[] kind = new byte[N * N];   // 0 nothing · 1 road · 2 roof · 3 water · 4 sidewalk · 5 obstacle
        static readonly HashSet<string> OBST = new() { "wall", "pillar", "pole", "post", "fountain", "stall", "gate", "lantern", "bench", "planter" };
        static readonly HashSet<string> WALK = new() { "plinth", "plaza", "nest", "sidewalk" };

        public static MapData Bake(LevelContext ctx)
        {
            var m = new MapData { ext = ctx.extent }; m.cell = 2 * m.ext / N; int mask = ~(1 << CarController.CarLayer);
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                var p = m.Center(i, j); int k = j * N + i;
                if (!Physics.Raycast(new Vector3(p.x, 600, p.z), Vector3.down, out var hit, 1200, mask, QueryTriggerInteraction.Ignore)) { m.kind[k] = 0; m.h[k] = -99; continue; }
                var st = hit.collider.GetComponent<SurfaceTag>(); string tg = st != null ? st.tagName : "";
                m.h[k] = hit.point.y;
                m.kind[k] = (byte)(tg == "water" ? 3 : tg == "roof" ? 2 : OBST.Contains(tg) ? 5 : WALK.Contains(tg) ? 4 : hit.normal.y < .55f && !(st != null && st.grip) ? 5 : 1);
            }
            m.Paint(); return m;
        }
        public Vector3 Center(int i, int j) => new(-ext + (i + .5f) * cell, 0, -ext + (j + .5f) * cell);
        public bool Cell(Vector3 p, out int i, out int j) { i = Mathf.FloorToInt((p.x + ext) / cell); j = Mathf.FloorToInt((p.z + ext) / cell); return i >= 0 && j >= 0 && i < N && j < N; }
        public Vector2 UV(Vector3 p) => new((p.x + ext) / (2 * ext), (p.z + ext) / (2 * ext));

        // ------------------------------------------------------------------ the picture
        void Paint()
        {
            tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "Minimap", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            Color road = new(.82f, .78f, .72f), walk = new(.5f, .47f, .48f), roofLo = new(.2f, .19f, .25f), roofHi = new(.36f, .33f, .42f), water = new(.12f, .22f, .27f), obst = new(.32f, .3f, .34f);
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                int k = j * N + i; byte kd = kind[k]; Color c;
                switch (kd)
                {
                    case 1: c = road * Mathf.Lerp(.86f, 1.06f, Mathf.Clamp01(h[k] / 30f)); break;
                    case 2: c = Color.Lerp(roofLo, roofHi, Mathf.Clamp01(h[k] / 90f)); break;
                    case 3: c = water; break;
                    case 4: c = walk * Mathf.Lerp(.9f, 1.08f, Mathf.Clamp01(h[k] / 30f)); break;
                    case 5: c = obst; break;
                    default: c = new Color(0, 0, 0, 0); break;
                }
                // a dark outline round every building and along the water's edge
                if (kd == 2 || kd == 3) for (int d = 0; d < 4; d++)
                {
                    int ni = i + (d == 0 ? 1 : d == 1 ? -1 : 0), nj = j + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (ni < 0 || nj < 0 || ni >= N || nj >= N) continue; if (kind[nj * N + ni] != kd) { c *= .62f; break; }
                }
                c.a = kd == 0 ? 0 : 1; px[k] = c;
            }
            tex.SetPixels32(px); tex.Apply(false, false);
        }

        // ------------------------------------------------------------------ routes
        bool Walk(int k) => kind[k] == 1 || kind[k] == 4;
        static float[] g; static int[] came; static byte[] state; static int[] heap; static int heapN; static float[] f;
        void Push(int k) { heap[heapN] = k; int c = heapN++; while (c > 0) { int p = (c - 1) / 2; if (f[heap[p]] <= f[heap[c]]) break; (heap[p], heap[c]) = (heap[c], heap[p]); c = p; } }
        int Pop()
        {
            int top = heap[0]; heap[0] = heap[--heapN]; int c = 0;
            while (true) { int l = c * 2 + 1, r = l + 1, m = c; if (l < heapN && f[heap[l]] < f[heap[m]]) m = l; if (r < heapN && f[heap[r]] < f[heap[m]]) m = r; if (m == c) break; (heap[m], heap[c]) = (heap[c], heap[m]); c = m; }
            return top;
        }
        /// <summary>The walkable cell nearest to p whose surface is closest to p's height (searches a few cells around).</summary>
        int Snap(Vector3 p, int rad = 10)
        {
            if (!Cell(p, out int ci, out int cj)) { ci = Mathf.Clamp(ci, 0, N - 1); cj = Mathf.Clamp(cj, 0, N - 1); }
            int best = -1; float bs = 1e9f;
            for (int dj = -rad; dj <= rad; dj++) for (int di = -rad; di <= rad; di++)
            {
                int i = ci + di, j = cj + dj; if (i < 0 || j < 0 || i >= N || j >= N) continue; int k = j * N + i; if (!Walk(k)) continue;
                float s = (di * di + dj * dj) * cell * cell + Mathf.Pow(Mathf.Abs(h[k] - p.y) * 2.5f, 2); if (s < bs) { bs = s; best = k; }
            }
            return best;
        }
        /// <summary>A drivable route from a to b (world points, simplified), or null.</summary>
        public List<Vector3> Route(Vector3 a, Vector3 b)
        {
            int s = Snap(a), t = Snap(b); if (s < 0 || t < 0) return null;
            int NN = N * N; if (g == null) { g = new float[NN]; came = new int[NN]; state = new byte[NN]; heap = new int[NN]; f = new float[NN]; }
            System.Array.Clear(state, 0, NN); heapN = 0;
            int ti = t % N, tj = t / N;
            float Hh(int k) { int di = Mathf.Abs(k % N - ti), dj = Mathf.Abs(k / N - tj); return (Mathf.Max(di, dj) + .414f * Mathf.Min(di, dj)) * cell; }
            g[s] = 0; f[s] = Hh(s); came[s] = -1; state[s] = 1; Push(s);
            int guard = 0;
            while (heapN > 0 && guard++ < NN)
            {
                int k = Pop(); if (state[k] == 2) continue; state[k] = 2; if (k == t) break;
                int ki = k % N, kj = k / N;
                for (int d = 0; d < 8; d++)
                {
                    int di = DI[d], dj = DJ[d];
                    int ni = ki + di, nj = kj + dj; if (ni < 0 || nj < 0 || ni >= N || nj >= N) continue; int nk = nj * N + ni;
                    if (!Walk(nk) || state[nk] == 2 || Mathf.Abs(h[nk] - h[k]) > 1.7f) continue;
                    if (di != 0 && dj != 0 && (!Walk(kj * N + ni) || !Walk(nj * N + ki))) continue;   // no cutting corners
                    float step = (di != 0 && dj != 0 ? 1.414f : 1) * cell * (kind[nk] == 4 ? 1.35f : 1);
                    float ng = g[k] + step;
                    if (state[nk] == 0 || ng < g[nk]) { g[nk] = ng; f[nk] = ng + Hh(nk); came[nk] = k; state[nk] = 1; Push(nk); }
                }
            }
            if (state[t] != 2) return null;
            var cells = new List<int>(); for (int k = t; k >= 0; k = came[k]) cells.Add(k); cells.Reverse();
            // string-pull: keep only the corners a straight line can't skip
            var outp = new List<Vector3>(); int a0 = 0; outp.Add(W(cells[0]));
            while (a0 < cells.Count - 1)
            {
                int far = a0 + 1; for (int b0 = Mathf.Min(cells.Count - 1, a0 + 60); b0 > a0 + 1; b0--) if (Clear(cells[a0], cells[b0])) { far = b0; break; }
                outp.Add(W(cells[far])); a0 = far;
            }
            return outp;
        }
        static readonly int[] DI = { -1, 0, 1, -1, 1, -1, 0, 1 }, DJ = { -1, -1, -1, 0, 0, 1, 1, 1 };
        Vector3 W(int k) { var c = Center(k % N, k / N); c.y = h[k]; return c; }
        bool Clear(int a, int b)
        {
            int x0 = a % N, y0 = a / N, x1 = b % N, y1 = b / N, dx = Mathf.Abs(x1 - x0), dy = Mathf.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx - dy; float ph = h[a];
            while (true)
            {
                int k = y0 * N + x0; if (!Walk(k) || Mathf.Abs(h[k] - ph) > 1.7f) return false; ph = h[k];
                if (x0 == x1 && y0 == y1) return true;
                int e2 = 2 * err; if (e2 > -dy) { err -= dy; x0 += sx; } if (e2 < dx) { err += dx; y0 += sy; }
            }
        }
    }
}
