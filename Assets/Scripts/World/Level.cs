using System.Collections.Generic;
using UnityEngine;

namespace VoidStunts
{
    public class Ring { public Vector3 c, n; public float r; public bool active = true; public float cool, flash, side = float.NaN; public Transform t; public Material led; }
    public class Pad { public Vector3 c, d; public float w = 6, l = 11, v = 30, cool, fired; public MeshRenderer mr; public float ok = 1; public Vector3? target; public float apex = 8; public bool locked; public readonly List<Material> lights = new(); }
    /// <summary>A courier stop: where a client lives or a parcel waits. 'how' tells the player how to get there.</summary>
    /// <summary>A flat shape for the vector minimap (world x,z metres). kind: 0 town block · 1 hill block · 2 water · 3 park · 4 landmark · 5 elevated road · 6 void · 7 street.</summary>
    public class MapShape { public int kind; public List<Vector2> pts; public bool line; public float width; }
    public class CourierSpot { public string name, how; public Vector3 pos; public float radius = 9; public bool garage; public Vector3? approach; }
    public class AirInfo { public float t, pitch, yaw, roll, maxY; public Vector3 start; public bool crashed; public int rings; }

    /// <summary>Everything a level hands to the game: geometry kit, vegetation, rings, pads, spawn, goals.</summary>
    public class LevelContext
    {
        public MeshKit kit; public Vegetation veg; public Transform root; public Ambience amb;
        public readonly List<Ring> rings = new(); public readonly List<Pad> pads = new();
        public Vector3 spawn; public float spawnYaw; public float extent = 600;
        public System.Random rng;
        public float R() => (float)rng.NextDouble();
        public float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        static readonly Dictionary<string, Material> signMats = new();

        public void AddRing(Vector3 c, Vector3 n, float r = 5)
        {
            // a slim graphite hoop with one hairline of warm light inside it and four small ember ticks: a gate, not a toy
            var ring = new Ring { c = c, n = n.normalized, r = r };
            var go = new GameObject("Ring"); go.transform.SetParent(root, false); go.transform.position = c; go.transform.rotation = Quaternion.FromToRotation(Vector3.forward, ring.n); go.transform.localScale = Vector3.one * r;
            float tube = Mathf.Clamp(.16f / r, .018f, .035f);
            Geo.Obj("Hoop", go.transform, Geo.Torus(1, tube, 10, 96), Lib.Dark, Vector3.zero);
            ring.led = new Material(Lib.LedWarm) { name = "RingLight" }; ring.led.SetFloat("_FarDim", .4f);
            Geo.Obj("Line", go.transform, Geo.Torus(1 - tube * 1.6f, tube * .22f, 4, 128), ring.led, Vector3.zero, default, false);
            for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + Mathf.PI / 4; Geo.Obj("Tick", go.transform, Geo.Box(tube * 1.2f, .09f, tube * 3.2f), ring.led, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * (1 + tube * 2.2f), new Vector3(0, 0, a - Mathf.PI / 2), false); }
            ring.t = go.transform; rings.Add(ring);
        }

        static readonly float[] CurtainLen = { 8, 14, 22, 5, 26 }, CurtainW = { 6, 10, 4, 8, 12 };
        /// <summary>
        /// Hangs vine curtains along an edge from a to b (a ledge, a cornice, a deck edge), facing <paramref name="outN"/>.
        /// <paramref name="maxDrop"/> limits how far they may hang (so they never reach a road below); coverage 0…1.
        /// </summary>
        public void Drape(Vector3 a, Vector3 b, Vector3 outN, float coverage = .7f, float maxDrop = 1e6f, float scale = 1)
        {
            if (veg == null) return; outN.y = 0; if (outN.sqrMagnitude < 1e-4f) return; outN.Normalize();
            float L = Vector3.Distance(a, b), yaw = Mathf.Atan2(outN.x, outN.z) * Mathf.Rad2Deg; var dir = (b - a) / Mathf.Max(.01f, L);
            for (float s = R(0, 3); s < L;)
            {
                int k = rng.Next(5); int guard = 0; while (CurtainLen[k] * scale > maxDrop && guard++ < 8) k = rng.Next(5);
                if (CurtainLen[k] * scale > maxDrop) { s += 4; continue; }
                float w = CurtainW[k] * scale;
                if (R() < coverage) veg.AddCurtain(k, a + dir * Mathf.Min(L, s + w / 2) + outN * .4f, yaw + R(-8, 8), scale * R(.85f, 1.1f));
                s += w * R(.7f, 1.05f);
            }
        }
        /// <summary>A giant animated billboard: LED wall in a dark steel frame, a light bar above, vines on the frame corners.</summary>
        public void Billboard(Vector3 centre, Vector3 facing, float width, int ad, bool vines = true)
        {
            facing.y = 0; facing.Normalize(); var r = Vector3.Cross(Vector3.up, facing).normalized; float h = width / 2; var q = Quaternion.LookRotation(facing);
            kit.Box(centre - facing * .5f, new Vector3(width / 2 + .6f, h / 2 + .6f, .45f), q, Lib.Dark, Lib.Dark, Lib.Dark);
            var c = centre + facing * .3f;   // 30 cm proud of the frame: no depth fighting at range
            kit.QuadUV(Lib.Ad(ad), c + r * width / 2 - Vector3.up * h / 2, c - r * width / 2 - Vector3.up * h / 2, c - r * width / 2 + Vector3.up * h / 2, c + r * width / 2 + Vector3.up * h / 2,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            kit.Strip(centre + Vector3.up * (h / 2 + .7f) - r * (width / 2 + .6f) + facing * .1f, centre + Vector3.up * (h / 2 + .7f) + r * (width / 2 + .6f) + facing * .1f, facing, .25f, .1f, Lib.LedWarm);
            if (vines) foreach (var sd in new[] { -1f, 1f }) if (R() < .75f) veg.AddCurtain(rng.Next(2) == 0 ? 3 : 0, centre + Vector3.up * (h / 2 + .6f) + r * sd * (width / 2 - R(0, 3)) + facing * .7f, Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg, R(.6f, .9f));
        }

        static Material padPlate;
        /// <summary>A speed strip: a flush dark plate in a slim steel frame with six warm light bars that run forward in sequence.</summary>
        public void AddPad(Vector3 c, Vector3 dir, float v = 30)
        {
            var pad = new Pad { c = c, d = new Vector3(dir.x, 0, dir.z).normalized, v = v };
            padPlate ??= Lib.Solid(new Color(.06f, .058f, .065f), .18f, .2f);
            var q = Quaternion.LookRotation(pad.d, Vector3.up); var r = Vector3.Cross(Vector3.up, pad.d);
            kit.Box(c + Vector3.up * .02f, new Vector3(pad.w / 2, .02f, pad.l / 2), q, padPlate, padPlate);
            foreach (var sd in new[] { -1f, 1f }) kit.Box(c + r * sd * (pad.w / 2 + .1f) + Vector3.up * .025f, new Vector3(.1f, .025f, pad.l / 2 + .2f), q, Lib.Steel, Lib.Steel);
            foreach (var sd in new[] { -1f, 1f }) kit.Box(c + pad.d * sd * (pad.l / 2 + .1f) + Vector3.up * .025f, new Vector3(pad.w / 2 + .2f, .025f, .1f), q, Lib.Steel, Lib.Steel);
            var bar = Geo.Box(pad.w * .78f, .02f, .16f);
            for (int i = 0; i < 6; i++)
            {
                var m = new Material(Lib.LedWarm) { name = "PadBar" }; m.SetFloat("_FarDim", .5f); pad.lights.Add(m);
                var go = Geo.Obj("PadBar", root, bar, m, c + pad.d * (-pad.l / 2 + 1 + i * (pad.l - 2) / 5f) + Vector3.up * .045f, default, false); go.transform.rotation = q;
                if (i == 0) pad.mr = go.GetComponent<MeshRenderer>();
            }
            pads.Add(pad);
        }
        /// <summary>A sky-launch pad: fires the car on a ballistic arc that lands on <paramref name="target"/> (peaking <paramref name="apex"/> m above the higher end).</summary>
        public void AddLaunch(Vector3 c, Vector3 target, float apex = 8)
        {
            var d = target - c; d.y = 0; var pad = new Pad { c = c, d = d.normalized, v = 0, target = target, apex = apex, w = 8, l = 8 };
            padPlate ??= Lib.Solid(new Color(.06f, .058f, .065f), .18f, .2f);
            kit.Cylinder(c, 4.7f, c.y + .04f, c.y - .05f, 48, padPlate, padPlate, null, false);
            var ring = new List<Vector3>(); for (int i = 0; i <= 64; i++) { float a = i / 64f * Mathf.PI * 2; ring.Add(c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 4.75f + Vector3.up * .04f); }
            kit.Tube(ring, .08f, 6, Lib.Steel);
            foreach (var rr in new[] { 1.2f, 2.4f, 3.6f })
            {
                var m = new Material(Lib.LedPink) { name = "LaunchRing" }; m.SetFloat("_FarDim", .5f); pad.lights.Add(m);
                var go = Geo.Obj("LaunchRing", root, Geo.Torus(rr, .05f, 4, 64), m, c + Vector3.up * .06f, new Vector3(Mathf.PI / 2, 0, 0), false);
                if (pad.mr == null) pad.mr = go.GetComponent<MeshRenderer>();
            }
            pads.Add(pad);
        }
        static Mesh QuadMesh(float w, float l)
        {
            var m = new Geo.M();
            m.v.AddRange(new[] { new Vector3(-w / 2, 0, -l / 2), new Vector3(w / 2, 0, -l / 2), new Vector3(w / 2, 0, l / 2), new Vector3(-w / 2, 0, l / 2) });
            for (int i = 0; i < 4; i++) m.n.Add(Vector3.up);
            m.uv.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            m.t.AddRange(new[] { 0, 2, 1, 0, 3, 2 }); return Geo.Finish(m);
        }

        /// <summary>A dot-matrix blade sign sticking out of a facade (readable from both sides), or flat on it.</summary>
        public void Sign(Vector3 basePos, Vector3 wallNormal, float y, string word, int theme, bool blade = true)
        {
            string key = word + "|" + theme;
            if (!signMats.TryGetValue(key, out var mat))
            {
                Color[] fg = { new(.83f, 1, 0), new(1, .56f, .72f), new(.96f, .95f, .92f), new(1, .76f, .48f), new(.5f, .91f, .85f) };
                var tex = DotMatrix.Render(word, 12, fg[theme % fg.Length], new Color(.05f, .05f, .055f, 1), true, word.Length > 2, 10);
                tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Trilinear;
                mat = new Material(Lib.Emissive) { name = "Sign" }; mat.SetTexture("_BaseMap", tex); mat.SetColor("_BaseColor", Color.white); mat.SetFloat("_Intensity", 2.2f); mat.SetFloat("_FarDim", .6f);
                signMats[key] = mat;
            }
            var tx = (Texture2D)mat.GetTexture("_BaseMap"); float aspect = tx.width / (float)tx.height;
            float h = word.Length > 2 ? word.Length * 1.35f : 2.2f, w = h * aspect;
            var n = wallNormal.normalized;
            var right = Vector3.Cross(Vector3.up, n).normalized;
            var center = basePos + Vector3.up * y + (blade ? n * (w / 2 + .5f) : n * .45f);
            var face = blade ? right : n; // blade signs face along the street
            // each face sits just outside the sign's dark body (±0.08 m), never inside it or flush with a wall
            SignFace(mat, center + (blade ? face * .3f : Vector3.zero), Quaternion.LookRotation(-face, Vector3.up), w, h);
            if (blade)
            {
                SignFace(mat, center - face * .3f, Quaternion.LookRotation(face, Vector3.up), w, h);
                kit.Box(center, new Vector3(.08f, h / 2 + .15f, w / 2 + .15f), Quaternion.LookRotation(n, Vector3.up), Lib.Dark);
                kit.Box(basePos + Vector3.up * (y + h / 2 - .2f) + n * .3f, new Vector3(.06f, .06f, .3f), Quaternion.LookRotation(n), Lib.Steel);
            }
        }
        /// <summary>One readable face of a sign: viewer on the face's −z side looking +z, texture +u to the viewer's right.</summary>
        void SignFace(Material mat, Vector3 c, Quaternion q, float w, float h)
        {
            var r = q * Vector3.right * (w / 2); var u = q * Vector3.up * (h / 2);
            kit.QuadUV(mat, c - r - u, c + r - u, c + r + u, c - r + u, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
        }
        static Mesh QuadMeshV(float w, float h)
        {
            var m = new Geo.M();
            m.v.AddRange(new[] { new Vector3(-w / 2, -h / 2, 0), new Vector3(w / 2, -h / 2, 0), new Vector3(w / 2, h / 2, 0), new Vector3(-w / 2, h / 2, 0) });
            for (int i = 0; i < 4; i++) m.n.Add(Vector3.back);
            m.uv.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }); // viewer on −z looking +z: +x is to the right
            m.t.AddRange(new[] { 0, 1, 2, 0, 2, 3 }); return Geo.Finish(m);
        }

        /// <summary>A sagging cable between two points, optionally hung with warm lanterns.</summary>
        public void Wire(Vector3 a, Vector3 b, float sag, bool lanterns = false)
        {
            var pts = new List<Vector3>(); for (int k = 0; k <= 12; k++) { float t = k / 12f; pts.Add(Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t))); }
            kit.Tube(pts, .035f, 4, Lib.Dark);
            if (lanterns) for (int k = 2; k < 12; k += 2) kit.Box(pts[k] + Vector3.down * .35f, new Vector3(.18f, .24f, .18f), Quaternion.identity, Lib.LedWarm);
        }
    }

    public abstract class Level
    {
        public abstract string Id { get; }
        public abstract string Name { get; }
        public abstract string Blurb { get; }
        public virtual int Look => 0;
        /// <summary>Time-trial circuit (laps + checkpoints) rather than a freestyle sandbox.</summary>
        public virtual bool IsRace => false;
        /// <summary>Default atmosphere preset for this level (-1 = keep the player's choice).</summary>
        public virtual int Atmosphere => -1;
        /// <summary>Below this height the car is put back on its last safe spot (sky levels).</summary>
        public virtual float FallY => -1e9f;
        /// <summary>Overrides the atmosphere's low-mist height (a cloud sea), 0 = keep.</summary>
        public virtual float MistHeight => 0;
        /// <summary>Street-level visibility: scales the atmosphere's height mist and fog; NaN keeps the preset's mist height.</summary>
        public virtual float MistScale => 1;
        public virtual float MistHeightOverride => float.NaN;
        /// <summary>Courier career levels list their stops (spot 0 is the garage).</summary>
        public virtual List<CourierSpot> Spots => null;
        public bool IsCourier => Spots != null;
        /// <summary>Sidewalk loops for pedestrians and kerbside fares (null = no people).</summary>
        public virtual List<List<Vector3>> Walkways => null;
        /// <summary>Clean vector geometry for the minimap (null = use the baked raster).</summary>
        public virtual List<MapShape> MapShapes => null;
        public static List<Vector2> RoundRect(float cx, float cz, float hw, float hh, float r)
        {
            var l = new List<Vector2>(); r = Mathf.Min(r, Mathf.Min(hw, hh));
            var cs = new[] { new Vector2(cx + hw - r, cz + hh - r), new Vector2(cx - hw + r, cz + hh - r), new Vector2(cx - hw + r, cz - hh + r), new Vector2(cx + hw - r, cz - hh + r) };
            for (int k = 0; k < 4; k++) for (int i = 0; i <= 4; i++) { float a = (k * 90 + i * 22.5f) * Mathf.Deg2Rad; l.Add(cs[k] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
            return l;
        }
        public static List<Vector2> Circle(float cx, float cz, float r, int n = 28) { var l = new List<Vector2>(); for (int i = 0; i < n; i++) { float a = i / (float)n * Mathf.PI * 2; l.Add(new Vector2(cx + Mathf.Cos(a) * r, cz + Mathf.Sin(a) * r)); } return l; }
        public abstract (string id, string text)[] Goals { get; }
        public virtual bool Gap(AirInfo a, Vector3 landPos) => false;
        /// <summary>A named landing (e.g. a race shortcut): returns a goal id or null.</summary>
        public virtual string Special(AirInfo a, Vector3 landPos) => null;
        /// <summary>Called every frame with the car's position: returns a goal id when the car is somewhere special.</summary>
        public virtual string Where(Vector3 carPos) => null;
        /// <summary>Lets a level refine the surface tag a landing reports (e.g. terrain on a mesa top).</summary>
        public virtual string LandTag(string tag, Vector3 p) => tag;
        public abstract void Build(LevelContext c);
        public virtual void Tick(float dt) { }
    }
}
