using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VoidStunts
{
    /// <summary>A polyline / polygon drawn straight into the UI mesh (map shapes, the route, the arrow, pins). Masked like any graphic.</summary>
    public class UIShape : MaskableGraphic
    {
        public readonly List<Vector2> pts = new(); public float width = 3; public bool fill, closed, round = true;
        public void Set(IList<Vector2> p) { pts.Clear(); pts.AddRange(p); SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (pts.Count < 2) return; var col = color;
            if (fill)
            {
                var c = Vector2.zero; foreach (var p in pts) c += p; c /= pts.Count;
                vh.AddVert(c, col, Vector2.zero); foreach (var p in pts) vh.AddVert(p, col, Vector2.zero);
                for (int i = 0; i < pts.Count; i++) vh.AddTriangle(0, 1 + i, 1 + (i + 1) % pts.Count); return;
            }
            int n = closed ? pts.Count : pts.Count - 1; float hw = width / 2;
            for (int i = 0; i < n; i++)
            {
                var a = pts[i]; var b = pts[(i + 1) % pts.Count]; float L = (b - a).magnitude; if (L < 1e-4f) continue; var d = (b - a) / L; var nrm = new Vector2(-d.y, d.x) * hw;
                Quad(vh, a, b, nrm, col);
                if (round && i < n - 1) Disc(vh, b, hw, col);   // round joints
            }
            if (round) { Disc(vh, pts[0], hw, col); Disc(vh, pts[closed ? 0 : pts.Count - 1], hw, col); }
        }
        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 n, Color32 c)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a - n, c, Vector2.zero); vh.AddVert(a + n, c, Vector2.zero); vh.AddVert(b + n, c, Vector2.zero); vh.AddVert(b - n, c, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }
        static void Disc(VertexHelper vh, Vector2 c, float r, Color32 col)
        {
            int i0 = vh.currentVertCount; vh.AddVert(c, col, Vector2.zero);
            for (int k = 0; k < 8; k++) { float a = k / 8f * Mathf.PI * 2; vh.AddVert(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, col, Vector2.zero); }
            for (int k = 0; k < 8; k++) vh.AddTriangle(i0, i0 + 1 + k, i0 + 1 + (k + 1) % 8);
        }
    }

    /// <summary>
    /// The minimap (v0.18): a round, heading-up window on clean vector shapes — dark city blocks on warm grey streets, teal water,
    /// moss parks, rose landmarks, the skyway as a raised band — with the route drawn as a glowing rose line with a white core.
    /// The destination is a rose pin (pinned to the rim when off the map) with its name and distance in a capsule underneath.
    /// Waiting fares are small dots (a star for named characters); the garage is a volt V. Levels without vector shapes use the
    /// baked raster from MapData.
    /// </summary>
    public class MiniMapUI : MonoBehaviour
    {
        public RectTransform root; RectTransform pivot, world, markers, capsule; RawImage raster; UIShape routeGlow, route, arrowEdge, arrow; MapData data; Text label;
        readonly List<UIShape> shapeGfx = new();
        readonly List<(RectTransform r, UIShape s, UIShape e)> pool = new(); int used;
        public float size = 134; float zoom = 110; public List<Vector3> path; public Vector3? target; public string targetName = "";
        static readonly Color Street = new(.31f, .285f, .3f, 1), Void = new(.06f, .055f, .065f, 1);
        static readonly Color[] KIND = { new(.15f, .138f, .155f, 1), new(.19f, .172f, .19f, 1), new(.1f, .2f, .24f, 1), new(.22f, .26f, .19f, 1), new(.36f, .2f, .28f, 1), new(.52f, .48f, .5f, 1), new(.06f, .055f, .065f, 1), new(.31f, .285f, .3f, 1) };

        public static MiniMapUI Make(Transform parent)
        {
            var go = new GameObject("MiniMap", typeof(RectTransform)); go.transform.SetParent(parent, false); var m = go.AddComponent<MiniMapUI>(); m.Build(); return m;
        }
        Image Img(string n, Transform p, Sprite s, Color c, float sz) { var r = UIKit.Box(n, p, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(sz, sz)); var i = r.gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = false; return i; }
        void Build()
        {
            root = (RectTransform)transform; root.anchorMin = root.anchorMax = new Vector2(1, 1); root.pivot = new Vector2(1, 1); root.sizeDelta = new Vector2(size, size); root.anchoredPosition = new Vector2(-14, -60);
            var sh = Img("Shadow", root, UIKit.GlowSprite, new Color(0, 0, 0, .45f), size + 34); sh.rectTransform.anchoredPosition = new Vector2(0, -4);
            Img("Bg", root, UIKit.DotSprite, Street, size);
            var mk = Img("Mask", root, UIKit.DotSprite, Color.white, size - 2); mk.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            pivot = UIKit.Box("Pivot", mk.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            world = UIKit.Box("World", pivot, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            var rr = UIKit.Box("Raster", world, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.one); raster = rr.gameObject.AddComponent<RawImage>(); raster.raycastTarget = false; raster.enabled = false;
            routeGlow = Shape(world, new Color(1f, .45f, .65f, .35f)); route = Shape(world, new Color(1f, .62f, .78f, 1));
            var core = Shape(world, new Color(1, 1, 1, .9f)); core.name = "RouteCore"; routeCore = core;
            markers = UIKit.Rect("Markers", mk.transform);
            var ar = UIKit.Box("Car", mk.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.one);
            arrowEdge = ar.gameObject.AddComponent<UIShape>(); arrowEdge.raycastTarget = false; arrowEdge.fill = true; arrowEdge.color = new Color(.05f, .04f, .06f, .9f);
            arrowEdge.Set(new[] { new Vector2(0, 10), new Vector2(7, -7), new Vector2(0, -3.5f), new Vector2(-7, -7) });
            var ar2 = UIKit.Box("CarFill", mk.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.one);
            arrow = ar2.gameObject.AddComponent<UIShape>(); arrow.raycastTarget = false; arrow.fill = true; arrow.color = new Color(.98f, .96f, .93f);
            arrow.Set(new[] { new Vector2(0, 7.5f), new Vector2(5, -5), new Vector2(0, -2.5f), new Vector2(-5, -5) });
            var vg = Img("Vignette", root, UIKit.RingSprite, new Color(0, 0, 0, .35f), size - 2);
            Img("Rim", root, UIKit.RingSprite, new Color(1, .95f, .9f, .28f), size);
            // destination capsule under the map
            capsule = UIKit.Box("Dest", root, new Vector2(.5f, 0), new Vector2(.5f, 1), new Vector2(0, -6), new Vector2(150, 20));
            var ci = capsule.gameObject.AddComponent<Image>(); ci.sprite = UIKit.PillSprite; ci.type = Image.Type.Sliced; ci.color = new Color(.075f, .07f, .082f, .85f); ci.raycastTarget = false;
            label = UIKit.Label(capsule, "", 7, new Color(.97f, .95f, .92f), TextAnchor.MiddleCenter, UIKit.MonoBold); label.horizontalOverflow = HorizontalWrapMode.Overflow; var lr = label.rectTransform; lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = lr.offsetMax = Vector2.zero;
            capsule.gameObject.SetActive(false);
        }
        UIShape routeCore;
        UIShape Shape(Transform p, Color c) { var r = UIKit.Box("S", p, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.one); var s = r.gameObject.AddComponent<UIShape>(); s.raycastTarget = false; s.color = c; return s; }

        public void SetData(MapData d) { data = d; raster.texture = d?.tex; gameObject.SetActive(d != null); }
        /// <summary>Builds the vector map for a level (once per level).</summary>
        public void SetLevel(Level lv)
        {
            foreach (var g in shapeGfx) if (g) Destroy(g.gameObject); shapeGfx.Clear();
            var shapes = lv?.MapShapes; bool vec = shapes != null && shapes.Count > 0;
            raster.enabled = !vec && data != null;
            if (!vec && data != null) { var rt = raster.rectTransform; rt.sizeDelta = new Vector2(data.ext * 2, data.ext * 2); rt.anchoredPosition = Vector2.zero; }
            if (!vec) return;
            int idx = 0;
            foreach (var sh in shapes)
            {
                var g = Shape(world, KIND[Mathf.Clamp(sh.kind, 0, KIND.Length - 1)]); g.transform.SetSiblingIndex(idx++);
                g.fill = !sh.line; g.width = sh.width; g.Set(sh.pts); shapeGfx.Add(g);
                if (sh.line) { var edge = Shape(world, new Color(.08f, .07f, .08f, 1)); edge.width = sh.width + 6; edge.Set(sh.pts); edge.transform.SetSiblingIndex(idx - 1); idx++; shapeGfx.Add(edge); }
            }
        }

        (RectTransform, UIShape, UIShape) Marker()
        {
            if (used < pool.Count) { var p = pool[used++]; p.r.gameObject.SetActive(true); return p; }
            var r = UIKit.Box("Mk", markers, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1, 1));
            var e = r.gameObject.AddComponent<UIShape>(); e.raycastTarget = false; e.fill = true;
            var r2 = UIKit.Box("In", r, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1, 1)); var s = r2.gameObject.AddComponent<UIShape>(); s.raycastTarget = false; s.fill = true;
            pool.Add((r, s, e)); used++; return (r, s, e);
        }
        static Vector2[] Circle(float r, int n) { var a = new Vector2[n]; for (int i = 0; i < n; i++) { float t = i / (float)n * Mathf.PI * 2; a[i] = new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * r; } return a; }
        static Vector2[] Star(float R, float r) { var a = new Vector2[10]; for (int i = 0; i < 10; i++) { float t = Mathf.PI / 2 + i / 10f * Mathf.PI * 2; a[i] = new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * (i % 2 == 0 ? R : r); } return a; }
        static readonly Vector2[] DOT = Circle(3.4f, 12), DOTE = Circle(4.8f, 12), STAR = Star(6.5f, 2.9f), STARE = Star(8.5f, 4.2f), PIN = Circle(5.5f, 16), PINE = Circle(8.5f, 16);

        /// <summary>Called every frame by the HUD. fares: (position, colour, named).</summary>
        public void Tick(Transform car, float speed, IList<(Vector3 p, Color c, bool named)> fares, Vector3? garage)
        {
            if (car == null) return;
            float dt = Time.unscaledDeltaTime;
            zoom = Mathf.Lerp(zoom, Mathf.Lerp(90, 180, Mathf.InverseLerp(8, 45, speed)), 1 - Mathf.Exp(-dt * 1.5f));
            float R = (size - 2) / 2, px = R / zoom;
            var cpos = car.position; var f = car.forward; float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            pivot.localRotation = Quaternion.Euler(0, 0, yaw);
            world.localScale = new Vector3(px, px, 1); world.localPosition = new Vector3(-cpos.x * px, -cpos.z * px, 0);
            // route (world metres; widths compensate for the zoom)
            var rp = new List<Vector2>();
            if (path != null && path.Count > 1) { rp.Add(new Vector2(cpos.x, cpos.z)); foreach (var p in path) rp.Add(new Vector2(p.x, p.z)); }
            routeGlow.width = 9 / px; route.width = 4.6f / px; routeCore.width = 1.4f / px;
            routeGlow.Set(rp); route.Set(rp); routeCore.Set(rp);
            // markers (upright, in window space)
            used = 0; float q = yaw * Mathf.Deg2Rad, cs = Mathf.Cos(q), sn = Mathf.Sin(q);
            Vector2 Place(Vector3 w, bool pin, out bool inside)
            {
                var d = new Vector2(w.x - cpos.x, w.z - cpos.z) * px; d = new Vector2(d.x * cs - d.y * sn, d.x * sn + d.y * cs);
                inside = d.magnitude < R - 5; if (!inside && pin) d = d.normalized * (R - 9); return d;
            }
            var dark = new Color(.06f, .05f, .07f, .9f);
            if (fares != null) foreach (var fr in fares)
            {
                var p = Place(fr.p, false, out bool ins); if (!ins) continue; var (r, s, e) = Marker(); r.anchoredPosition = p; r.localScale = Vector3.one;
                s.color = fr.c; s.Set(fr.named ? STAR : DOT); e.color = dark; e.Set(fr.named ? STARE : DOTE);
            }
            if (garage.HasValue)
            {
                var p = Place(garage.Value, true, out _); var (r, s, e) = Marker(); r.anchoredPosition = p; r.localScale = Vector3.one;
                e.color = dark; e.Set(Circle(7, 14)); s.color = new Color(.83f, 1, 0, 1); s.Set(new[] { new Vector2(-3.5f, 3.5f), new Vector2(0, -3.5f), new Vector2(3.5f, 3.5f), new Vector2(0, 1f) });
            }
            if (target.HasValue)
            {
                var p = Place(target.Value, true, out _); var (r, s, e) = Marker(); r.anchoredPosition = p; r.localScale = Vector3.one * (1 + .12f * Mathf.Sin(Time.unscaledTime * 5));
                e.color = new Color(1, 1, 1, .95f); e.Set(PINE); s.color = new Color(1f, .45f, .65f); s.Set(PIN);
                label.text = (targetName + " · " + Mathf.RoundToInt(Vector3.Distance(cpos, target.Value)) + " M").Replace(" ", "  ");
                capsule.sizeDelta = new Vector2(Mathf.Clamp(label.text.Length * 4.3f + 22, 80, 230), 20); capsule.gameObject.SetActive(true);
            }
            else capsule.gameObject.SetActive(false);
            for (int i = used; i < pool.Count; i++) pool[i].r.gameObject.SetActive(false);
        }
    }
}
