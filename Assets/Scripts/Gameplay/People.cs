using System.Collections.Generic;
using UnityEngine;

namespace VoidStunts
{
    /// <summary>How a person looks: colours and a few shape choices. Everything is baked into one vertex-coloured mesh.</summary>
    public class PersonLook
    {
        public Color skin = new(.86f, .68f, .55f), hair = new(.12f, .1f, .1f), top = new(.3f, .35f, .4f), bottom = new(.18f, .18f, .2f), shoes = new(.1f, .1f, .11f), accent = new(.95f, .55f, .6f);
        public int hairStyle, hat, extra; public float height = 1;

        static readonly Color[] SKINS = { new(.96f, .8f, .68f), new(.88f, .68f, .52f), new(.74f, .54f, .4f), new(.55f, .38f, .27f), new(.38f, .26f, .2f), new(.93f, .74f, .62f) };
        static readonly Color[] HAIRS = { new(.08f, .07f, .07f), new(.25f, .16f, .1f), new(.55f, .35f, .2f), new(.85f, .82f, .78f), new(.9f, .5f, .6f), new(.3f, .55f, .6f), new(.75f, .6f, .35f) };
        static readonly Color[] CLOTHES = { new(.18f, .2f, .26f), new(.85f, .83f, .78f), new(.45f, .25f, .3f), new(.2f, .38f, .4f), new(.55f, .5f, .38f), new(.8f, .45f, .35f), new(.3f, .32f, .22f), new(.92f, .7f, .75f), new(.15f, .15f, .16f), new(.6f, .65f, .72f) };
        public static PersonLook Random(System.Random r)
        {
            T Pick<T>(T[] a) => a[r.Next(a.Length)];
            return new PersonLook { skin = Pick(SKINS), hair = Pick(HAIRS), top = Pick(CLOTHES), bottom = Pick(CLOTHES), accent = Pick(CLOTHES), hairStyle = r.Next(6), hat = r.Next(10) < 6 ? 0 : 1 + r.Next(4), extra = r.Next(10) < 5 ? 0 : 1 + r.Next(4), height = .9f + (float)r.NextDouble() * .2f };
        }
    }

    /// <summary>Builds chunky, friendly low-poly people: one body mesh and one arm (so they can wave), shared material.</summary>
    public static class PersonMesh
    {
        static Material mat; static Mesh umbrella;
        public static Material Mat { get { if (mat == null) { mat = Lib.Solid(Color.white, .78f, 0); mat.name = "People"; } return mat; } }

        class B
        {
            public readonly List<Vector3> v = new(), n = new(); public readonly List<Color> c = new(); public readonly List<int> t = new();
            public void Add(Mesh m, Vector3 pos, Color col, Vector3? scale = null, Quaternion? rot = null)
            {
                var xf = Matrix4x4.TRS(pos, rot ?? Quaternion.identity, scale ?? Vector3.one); var nx = xf.inverse.transpose;
                var mv = m.vertices; var mn = m.normals; var mt = m.triangles; int i0 = v.Count;
                for (int i = 0; i < mv.Length; i++) { v.Add(xf.MultiplyPoint3x4(mv[i])); n.Add(nx.MultiplyVector(mn[i]).normalized); c.Add(col); }
                foreach (var k in mt) t.Add(i0 + k);
            }
            public Mesh Make(string name)
            {
                var m = new Mesh { name = name }; m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0);
                var uv = new Vector2[v.Count]; m.uv = uv; m.RecalculateBounds(); return m;
            }
        }
        static Mesh sphere, hemi, box, rbox, rboxS, cyl, cone, torus;
        static void Prims()
        {
            if (sphere != null) return;
            var sp = new List<Vector2>(); for (int k = 8; k >= 0; k--) { float a = k / 8f * Mathf.PI; sp.Add(new Vector2(Mathf.Sin(a) + 1e-4f, Mathf.Cos(a))); }   // bottom → top: normals face out
            sphere = Geo.Lathe(sp, 12);
            var hp = new List<Vector2>(); for (int k = 5; k >= 0; k--) { float a = k / 5f * Mathf.PI / 2; hp.Add(new Vector2(Mathf.Sin(a) + 1e-4f, Mathf.Cos(a))); }
            hemi = Geo.Lathe(hp, 12);
            box = Geo.Box(1, 1, 1); rbox = Geo.RoundedBox(1, 1, 1, 2, .3f); rboxS = Geo.RoundedBox(1, 1, 1, 1, .2f);
            cyl = Geo.Cylinder(1, 1, 1, 8); cone = Geo.Cylinder(.02f, 1, 1, 12); torus = Geo.Torus(1, .12f, 4, 16, Mathf.PI);
        }

        /// <summary>Feet at the origin, facing +z, about 1.72 m tall at height 1.</summary>
        public static (Mesh body, Mesh arm) Build(PersonLook L)
        {
            Prims(); var b = new B(); var dark = new Color(.08f, .07f, .08f); var blush = Color.Lerp(L.skin, new Color(1f, .45f, .5f), .5f);
            foreach (var sx in new[] { -1f, 1f })
            {
                b.Add(box, new Vector3(sx * .085f, .04f, .03f), L.shoes, new Vector3(.12f, .08f, .24f));
                b.Add(rboxS, new Vector3(sx * .085f, .44f, 0), L.bottom, new Vector3(.12f, .74f, .14f));
            }
            b.Add(rboxS, new Vector3(0, .84f, 0), L.bottom, new Vector3(.33f, .16f, .2f));
            if (L.extra == 4) b.Add(rbox, new Vector3(0, 1.0f, 0), L.top, new Vector3(.4f, .82f, .26f));   // long coat
            b.Add(rbox, new Vector3(0, 1.13f, 0), L.top, new Vector3(.36f, .5f, .22f));
            b.Add(rboxS, new Vector3(-.235f, 1.1f, 0), L.top, new Vector3(.1f, .5f, .11f), Quaternion.Euler(0, 0, -6));
            b.Add(sphere, new Vector3(-.26f, .83f, 0), L.skin, Vector3.one * .05f);
            if (L.extra == 1) b.Add(box, new Vector3(0, .98f, .118f), L.accent, new Vector3(.3f, .48f, .02f));                          // apron
            if (L.extra == 2) b.Add(rbox, new Vector3(0, 1.15f, -.17f), L.accent, new Vector3(.28f, .34f, .14f));                      // backpack
            if (L.extra == 3) b.Add(torus, new Vector3(0, 1.39f, 0), L.accent, new Vector3(.12f, .12f, .14f), Quaternion.Euler(90, 0, 0)); // scarf
            b.Add(cyl, new Vector3(0, 1.41f, 0), L.skin, new Vector3(.05f, .08f, .05f));
            b.Add(sphere, new Vector3(0, 1.56f, 0), L.skin, Vector3.one * .15f);
            foreach (var sx in new[] { -1f, 1f })
            {
                b.Add(box, new Vector3(sx * .05f, 1.555f, .143f), dark, new Vector3(.024f, .036f, .01f));
                b.Add(box, new Vector3(sx * .085f, 1.515f, .13f), blush, new Vector3(.03f, .016f, .01f));
            }
            // hair
            switch (L.hairStyle)
            {
                case 0: b.Add(hemi, new Vector3(0, 1.585f, -.01f), L.hair, new Vector3(.165f, .13f, .17f)); b.Add(rbox, new Vector3(0, 1.5f, -.1f), L.hair, new Vector3(.32f, .22f, .1f)); break;
                case 1: b.Add(hemi, new Vector3(0, 1.585f, -.01f), L.hair, new Vector3(.163f, .12f, .168f)); b.Add(sphere, new Vector3(0, 1.74f, -.07f), L.hair, Vector3.one * .07f); break;
                case 2: b.Add(hemi, new Vector3(0, 1.6f, -.015f), L.hair, new Vector3(.162f, .09f, .166f)); break;
                case 3: b.Add(hemi, new Vector3(0, 1.585f, -.01f), L.hair, new Vector3(.165f, .13f, .17f)); b.Add(rbox, new Vector3(0, 1.38f, -.11f), L.hair, new Vector3(.32f, .46f, .09f)); break;
                case 5: b.Add(rbox, new Vector3(0, 1.72f, -.02f), L.hair, new Vector3(.05f, .12f, .28f)); break;
            }
            // hats
            switch (L.hat)
            {
                case 1: b.Add(hemi, new Vector3(0, 1.6f, -.01f), L.accent, new Vector3(.17f, .12f, .175f)); b.Add(box, new Vector3(0, 1.61f, .15f), L.accent, new Vector3(.2f, .02f, .14f)); break;
                case 2: b.Add(hemi, new Vector3(0, 1.6f, -.01f), L.accent, new Vector3(.172f, .17f, .176f)); b.Add(sphere, new Vector3(0, 1.79f, -.01f), Color.Lerp(L.accent, Color.white, .5f), Vector3.one * .05f); break;
                case 3: b.Add(cone, new Vector3(0, 1.72f, 0), L.accent, new Vector3(.3f, .13f, .3f)); break;
                case 4: b.Add(torus, new Vector3(0, 1.58f, 0), dark, new Vector3(.17f, .17f, .2f)); foreach (var sx in new[] { -1f, 1f }) b.Add(cyl, new Vector3(sx * .16f, 1.56f, 0), L.accent, new Vector3(.06f, .03f, .06f), Quaternion.Euler(0, 0, 90)); break;
            }
            var body = b.Make("Person");
            // the waving arm, pivoting at the shoulder
            var a = new B(); a.Add(rboxS, new Vector3(0, -.24f, 0), L.top, new Vector3(.1f, .5f, .11f)); a.Add(sphere, new Vector3(0, -.52f, 0), L.skin, Vector3.one * .05f);
            return (body, a.Make("Arm"));
        }
        public static Mesh Umbrella(Color c)
        {
            Prims(); var b = new B(); b.Add(cone, new Vector3(0, 2.12f, 0), c, new Vector3(.62f, .2f, .62f)); b.Add(cyl, new Vector3(0, 1.75f, 0), new Color(.1f, .1f, .1f), new Vector3(.012f, .75f, .012f));
            return b.Make("Umbrella");
        }
    }

    /// <summary>One person in the world: a body, a waving arm, an optional umbrella; simple procedural motion.</summary>
    public class Person
    {
        public Transform t, arm, brolly; public PersonLook look; public float wave, phase, scale = 1; public bool walking;
        public static Person Make(Transform parent, PersonLook L, string name = "Person")
        {
            var (bm, am) = PersonMesh.Build(L); var p = new Person { look = L, phase = UnityEngine.Random.value * 10 };
            var go = new GameObject(name); go.transform.SetParent(parent, false); p.t = go.transform; go.transform.localScale = Vector3.one * L.height;
            go.AddComponent<MeshFilter>().sharedMesh = bm; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = PersonMesh.Mat;
            var ag = new GameObject("Arm"); ag.transform.SetParent(go.transform, false); ag.transform.localPosition = new Vector3(.235f, 1.34f, 0); p.arm = ag.transform;
            ag.AddComponent<MeshFilter>().sharedMesh = am; ag.AddComponent<MeshRenderer>().sharedMaterial = PersonMesh.Mat;
            var ug = new GameObject("Umbrella"); ug.transform.SetParent(go.transform, false); p.brolly = ug.transform; ug.transform.localPosition = new Vector3(-.12f, 0, 0);
            ug.AddComponent<MeshFilter>().sharedMesh = PersonMesh.Umbrella(L.accent); var ur = ug.AddComponent<MeshRenderer>(); ur.sharedMaterial = PersonMesh.Mat; ur.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ug.SetActive(false);
            return p;
        }
        /// <summary>Idle sway, a walking bob, and the arm: 0 = hanging, 1 = waving overhead.</summary>
        public void Animate(float time, float dt)
        {
            float ph = time * (walking ? 7.5f : 1.3f) + phase;
            t.localScale = Vector3.one * look.height * scale;
            float bob = walking ? Mathf.Abs(Mathf.Sin(ph)) * .05f : 0;
            float up = Mathf.Lerp(walking ? Mathf.Sin(ph) * 18 : 6, 150 + Mathf.Sin(time * 9 + phase) * 22, wave);
            arm.localRotation = Quaternion.Euler(walking ? -Mathf.Sin(ph) * 22 : 0, 0, up);
            arm.localPosition = new Vector3(.235f, 1.34f + bob, 0);
            brolly.gameObject.SetActive(Atmos.Rain > .3f && wave < .5f);
        }
    }

    /// <summary>The district's pedestrians: people strolling the sidewalk loops at their own pace (umbrellas up in the rain).</summary>
    public class Crowd : MonoBehaviour
    {
        class Walker { public Person p; public List<Vector3> loop; public float s, v, len; public int dir; public float[] cum; }
        readonly List<Walker> walkers = new(); Camera cam;
        public void Init(Camera c, List<List<Vector3>> loops, int count, int seed)
        {
            cam = c; if (loops == null || loops.Count == 0) return; var r = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                var loop = loops[r.Next(loops.Count)]; var w = new Walker { loop = loop, dir = r.Next(2) == 0 ? 1 : -1, v = .9f + (float)r.NextDouble() * .7f };
                w.cum = new float[loop.Count + 1]; for (int k = 0; k < loop.Count; k++) w.cum[k + 1] = w.cum[k] + Vector3.Distance(loop[k], loop[(k + 1) % loop.Count]); w.len = w.cum[^1];
                w.s = (float)r.NextDouble() * w.len; w.p = Person.Make(transform, PersonLook.Random(r), "Walker"); w.p.walking = true;
                walkers.Add(w);
            }
        }
        void Update()
        {
            float dt = Time.deltaTime, time = Time.time; var cp = cam ? cam.transform.position : Vector3.zero;
            foreach (var w in walkers)
            {
                w.s = Mathf.Repeat(w.s + w.v * w.dir * dt, w.len);
                int k = 0; while (k < w.loop.Count - 1 && w.cum[k + 1] < w.s) k++;
                var a = w.loop[k]; var b = w.loop[(k + 1) % w.loop.Count]; float f = Mathf.InverseLerp(w.cum[k], w.cum[k + 1], w.s);
                var pos = Vector3.Lerp(a, b, f); var d = (b - a) * w.dir; d.y = 0;
                bool near = (pos - cp).sqrMagnitude < 260 * 260; if (w.p.t.gameObject.activeSelf != near) w.p.t.gameObject.SetActive(near);
                if (!near) continue;
                w.p.t.position = pos; if (d.sqrMagnitude > 1e-4f) w.p.t.rotation = Quaternion.LookRotation(d);
                w.p.Animate(time, dt);
            }
        }
    }
}
