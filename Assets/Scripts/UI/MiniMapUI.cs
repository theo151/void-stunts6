using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VoidStunts
{
    /// <summary>A polyline / polygon drawn straight into the UI mesh (route lines, arrows, diamonds). Masked like any graphic.</summary>
    public class UIShape : MaskableGraphic
    {
        public readonly List<Vector2> pts = new(); public float width = 3; public bool fill, closed; public float dash, dashOffset;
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
            int n = closed ? pts.Count : pts.Count - 1; float run = dashOffset;
            for (int i = 0; i < n; i++)
            {
                var a = pts[i]; var b = pts[(i + 1) % pts.Count]; float L = (b - a).magnitude; if (L < .01f) continue; var d = (b - a) / L; var nrm = new Vector2(-d.y, d.x) * width / 2;
                if (dash <= 0) { Quad(vh, a, b, nrm, col); }
                else
                {
                    float t = 0;
                    while (t < L)
                    {
                        float ph = Mathf.Repeat(run + t, dash * 2), seg = ph < dash ? Mathf.Min(dash - ph, L - t) : Mathf.Min(dash * 2 - ph, L - t);
                        if (ph < dash) Quad(vh, a + d * t, a + d * (t + seg), nrm, col);
                        t += Mathf.Max(seg, .01f);
                    }
                    run += L;
                }
                // round-ish joints: a small square at each corner
                if (i < n - 1 && dash <= 0) { Quad(vh, b - new Vector2(width / 2, 0), b + new Vector2(width / 2, 0), new Vector2(0, width / 2), col); }
            }
        }
        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 n, Color32 c)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a - n, c, Vector2.zero); vh.AddVert(a + n, c, Vector2.zero); vh.AddVert(b + n, c, Vector2.zero); vh.AddVert(b - n, c, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }
    }

    /// <summary>
    /// The minimap: a round window on the baked map, turning with the car (heading up), zooming out with speed.
    /// Shows the route to the current destination as a glowing line, the destination as a rose diamond (pinned to the rim
    /// when it's off the map), waiting fares as dots coloured by trip length, named characters as stars, the garage as a volt V.
    /// </summary>
    public class MiniMapUI : MonoBehaviour
    {
        public RectTransform root; RectTransform mapRT, markers; RawImage map; UIShape route, routeGlow, arrow, north; MapData data; Text label;
        readonly List<(RectTransform r, UIShape s)> pool = new(); int used;
        public float size = 132; float zoom = 110; public List<Vector3> path; public Vector3? target; public string targetName = "";

        public static MiniMapUI Make(Transform parent)
        {
            var go = new GameObject("MiniMap", typeof(RectTransform)); go.transform.SetParent(parent, false); var m = go.AddComponent<MiniMapUI>(); m.Build(); return m;
        }
        void Build()
        {
            root = (RectTransform)transform; root.anchorMin = root.anchorMax = new Vector2(1, 1); root.pivot = new Vector2(1, 1); root.sizeDelta = new Vector2(size, size); root.anchoredPosition = new Vector2(-14, -56);
            var bg = UIKit.Box("Bg", root, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(size, size)); var bgi = bg.gameObject.AddComponent<Image>(); bgi.sprite = UIKit.DotSprite; bgi.color = new Color(.05f, .05f, .07f, .62f); bgi.raycastTarget = false;
            var mk = UIKit.Box("Mask", root, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(size - 6, size - 6)); var mki = mk.gameObject.AddComponent<Image>(); mki.sprite = UIKit.DotSprite; mki.raycastTarget = false; mk.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            mapRT = UIKit.Box("Map", mk, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(100, 100)); map = mapRT.gameObject.AddComponent<RawImage>(); map.raycastTarget = false; map.color = new Color(1, 1, 1, .92f);
            var rl = UIKit.Rect("RouteGlow", mapRT); rl.pivot = Vector2.zero; routeGlow = rl.gameObject.AddComponent<UIShape>(); routeGlow.raycastTarget = false; routeGlow.color = new Color(1f, .45f, .7f, .28f); routeGlow.width = 7;
            var rr = UIKit.Rect("Route", mapRT); rr.pivot = Vector2.zero; route = rr.gameObject.AddComponent<UIShape>(); route.raycastTarget = false; route.color = new Color(1f, .72f, .85f, 1); route.width = 2.6f;
            markers = UIKit.Rect("Markers", mk);
            // the car: a small chalk arrowhead with an ink edge, always pointing up
            var ar = UIKit.Box("Car", mk, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1, 1)); arrow = ar.gameObject.AddComponent<UIShape>(); arrow.raycastTarget = false; arrow.fill = true; arrow.color = new Color(.97f, .96f, .93f);
            arrow.Set(new[] { new Vector2(0, 7.5f), new Vector2(5, -5), new Vector2(0, -2.5f), new Vector2(-5, -5) });
            var ring = UIKit.Box("Ring", root, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(size, size)); var ri = ring.gameObject.AddComponent<Image>(); ri.sprite = UIKit.RingSprite; ri.color = new Color(1, 1, 1, .32f); ri.raycastTarget = false;
            var nr = UIKit.Box("North", root, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1, 1)); north = nr.gameObject.AddComponent<UIShape>(); north.raycastTarget = false; north.fill = true; north.color = new Color(1, 1, 1, .7f);
            label = UIKit.Label(root, "", 8, new Color(.97f, .96f, .93f, .85f), TextAnchor.UpperCenter, UIKit.MonoBold); var lr = label.rectTransform; lr.anchorMin = new Vector2(0, 0); lr.anchorMax = new Vector2(1, 0); lr.pivot = new Vector2(.5f, 1); lr.offsetMin = new Vector2(-40, -18); lr.offsetMax = new Vector2(40, -4);
            label.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .5f);
        }
        public void SetData(MapData d) { data = d; map.texture = d?.tex; gameObject.SetActive(d != null); }

        (RectTransform, UIShape) Marker()
        {
            if (used < pool.Count) { var p = pool[used++]; p.r.gameObject.SetActive(true); return p; }
            var r = UIKit.Box("Mk", markers, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1, 1)); var s = r.gameObject.AddComponent<UIShape>(); s.raycastTarget = false; s.fill = true;
            pool.Add((r, s)); used++; return (r, s);
        }
        static readonly Vector2[] DIAMOND = { new(0, 6), new(5, 0), new(0, -6), new(-5, 0) }, DOT = Circle(3.2f, 10), BIGDOT = Circle(4.6f, 12), STAR = Star(6.5f, 2.8f);
        static Vector2[] Circle(float r, int n) { var a = new Vector2[n]; for (int i = 0; i < n; i++) { float t = i / (float)n * Mathf.PI * 2; a[i] = new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * r; } return a; }
        static Vector2[] Star(float R, float r) { var a = new Vector2[10]; for (int i = 0; i < 10; i++) { float t = Mathf.PI / 2 + i / 10f * Mathf.PI * 2; a[i] = new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * (i % 2 == 0 ? R : r); } return a; }

        /// <summary>Called every frame by the HUD. fares: (position, colour, named).</summary>
        public void Tick(Transform car, float speed, IList<(Vector3 p, Color c, bool named)> fares, Vector3? garage)
        {
            if (data == null || car == null) return;
            float dt = Time.unscaledDeltaTime;
            zoom = Mathf.Lerp(zoom, Mathf.Lerp(95, 190, Mathf.InverseLerp(8, 45, speed)), 1 - Mathf.Exp(-dt * 1.5f));
            float R = (size - 6) / 2, px = R / zoom;                       // UI units per metre
            float W = data.ext * 2 * px; mapRT.sizeDelta = new Vector2(W, W);
            var uv = data.UV(car.position); mapRT.pivot = uv; mapRT.anchoredPosition = Vector2.zero;
            var f = car.forward; float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; mapRT.localRotation = Quaternion.Euler(0, 0, yaw);
            // route, in the map's own coordinates (bottom-left origin)
            var rp = new List<Vector2>();
            if (path != null && path.Count > 1) { rp.Add(new Vector2(uv.x * W, uv.y * W)); foreach (var p in path) { var u = data.UV(p); rp.Add(new Vector2(u.x * W, u.y * W)); } }
            route.Set(rp); routeGlow.Set(rp);
            route.dash = 0; route.color = new Color(1f, .72f, .85f, .75f + .25f * Mathf.Sin(Time.unscaledTime * 4));
            // markers (upright, positioned in the window)
            used = 0; var cpos = car.position; float q = yaw * Mathf.Deg2Rad, cs = Mathf.Cos(q), sn = Mathf.Sin(q);
            Vector2 Place(Vector3 w, bool pin, out bool inside)
            {
                var d = new Vector2(w.x - cpos.x, w.z - cpos.z) * px; d = new Vector2(d.x * cs - d.y * sn, d.x * sn + d.y * cs);
                inside = d.magnitude < R - 4; if (!inside && pin) d = d.normalized * (R - 7); return d;
            }
            if (fares != null) foreach (var fr in fares)
            {
                var p = Place(fr.p, false, out bool ins); if (!ins) continue; var (r, s) = Marker(); r.anchoredPosition = p; s.color = fr.c; s.Set(fr.named ? STAR : DOT);
            }
            if (garage.HasValue) { var p = Place(garage.Value, true, out _); var (r, s) = Marker(); r.anchoredPosition = p; s.color = new Color(.83f, 1, 0, .95f); s.Set(new[] { new Vector2(-4, 4), new Vector2(0, -4), new Vector2(4, 4), new Vector2(0, 1.5f) }); }
            if (target.HasValue)
            {
                var p = Place(target.Value, true, out bool ins); var (r, s) = Marker(); r.anchoredPosition = p; float pulse = 1 + .18f * Mathf.Sin(Time.unscaledTime * 5);
                s.color = new Color(1f, .5f, .72f); r.localScale = Vector3.one * pulse; s.Set(DIAMOND);
                label.text = targetName.Length > 0 ? targetName + " · " + Mathf.RoundToInt(Vector3.Distance(cpos, target.Value)) + " M" : "";
            }
            else label.text = "";
            for (int i = used; i < pool.Count; i++) { pool[i].r.gameObject.SetActive(false); pool[i].r.localScale = Vector3.one; }
            // north tick on the rim
            float nq = yaw * Mathf.Deg2Rad; var nd = new Vector2(-Mathf.Sin(nq), Mathf.Cos(nq)) * (R + 1.5f); var nt = new Vector2(nd.y, -nd.x).normalized * 2.2f; var no = nd.normalized * 4;
            north.Set(new[] { nd + no, nd - nt, nd + nt });
        }
    }
}
