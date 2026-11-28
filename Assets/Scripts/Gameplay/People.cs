using System.Collections.Generic;
using UnityEngine;

namespace VoidStunts
{
    /// <summary>
    /// How a person looks (v0.18): a little vinyl-toy figure — big head, real face (glossy eyes with a highlight, brows that
    /// carry the mood, nose, mouth, ears, blush), an outfit with two colours, hair and hats with real silhouettes, glasses, and a
    /// prop that says who they are. idle sets the personality of their idle animation.
    /// </summary>
    public class PersonLook
    {
        public Color skin = new(.86f, .68f, .55f), hair = new(.12f, .1f, .1f), top = new(.3f, .35f, .4f), top2 = new(.85f, .83f, .78f), bottom = new(.18f, .18f, .2f), shoes = new(.1f, .1f, .11f), accent = new(.95f, .55f, .6f);
        public int hairStyle, hat, extra, outfit, prop, glasses, brows, idle; public float height = 1, build = 1; public bool smile = true;
        // hair: 0 bob · 1 bun · 2 short · 3 long · 4 bald · 5 crest · 6 twin buns · 7 spiky · 8 afro puff · 9 ponytail
        // hat: 0 none · 1 cap · 2 beanie · 3 conical · 4 headphones · 5 cap backwards · 6 cat-ear beanie · 7 bucket hat
        // outfit: 0 tee · 1 hoodie · 2 jacket · 3 lab coat · 4 apron · 5 overalls · 6 suit · 7 cardigan · 8 dress
        // prop: 0 none · 1 cane · 2 selfie stick · 3 vial · 4 cat · 5 ladle · 6 helmet · 7 briefcase · 8 giant scissors · 9 basket
        //       10 wrench · 11 coffee · 12 tote · 13 flowers · 14 skateboard · 15 phone · 16 paper lantern · 17 book
        // glasses: 0 none · 1 round · 2 sunglasses · 3 goggles up · brows: 0 calm · 1 worried · 2 cocky · 3 surprised
        // idle: 0 chill sway · 1 bouncy · 2 fidgety · 3 checks watch · 4 selfie wobble

        static readonly Color[] SKINS = { new(.96f, .8f, .68f), new(.88f, .68f, .52f), new(.74f, .54f, .4f), new(.55f, .38f, .27f), new(.38f, .26f, .2f), new(.93f, .74f, .62f) };
        static readonly Color[] HAIRS = { new(.08f, .07f, .07f), new(.25f, .16f, .1f), new(.55f, .35f, .2f), new(.88f, .85f, .8f), new(.95f, .55f, .68f), new(.3f, .6f, .62f), new(.8f, .62f, .35f), new(.45f, .3f, .55f) };
        static readonly Color[] CLOTHES = { new(.18f, .2f, .26f), new(.88f, .85f, .8f), new(.55f, .25f, .32f), new(.2f, .4f, .42f), new(.6f, .55f, .4f), new(.86f, .45f, .35f), new(.32f, .36f, .22f), new(.95f, .72f, .78f), new(.14f, .14f, .15f), new(.58f, .66f, .76f), new(.9f, .68f, .25f), new(.42f, .3f, .5f) };
        public static PersonLook Random(System.Random r)
        {
            T Pick<T>(T[] a) => a[r.Next(a.Length)];
            int[] props = { 0, 0, 11, 12, 13, 15, 16, 17, 14, 7, 9 };
            return new PersonLook
            {
                skin = Pick(SKINS), hair = Pick(HAIRS), top = Pick(CLOTHES), top2 = Pick(CLOTHES), bottom = Pick(CLOTHES), accent = Pick(CLOTHES),
                hairStyle = r.Next(10), hat = r.Next(10) < 6 ? 0 : 1 + r.Next(7), outfit = r.Next(9), prop = props[r.Next(props.Length)], glasses = r.Next(10) < 7 ? 0 : 1 + r.Next(2),
                brows = r.Next(4), idle = r.Next(4), height = .9f + (float)r.NextDouble() * .2f, build = .9f + (float)r.NextDouble() * .25f, smile = r.Next(5) > 0
            };
        }
    }

    /// <summary>Builds the figures: five vertex-coloured meshes (body, head, two arms, legs share one) on one shared material.</summary>
    public static class PersonMesh
    {
        static Material mat;
        public static Material Mat { get { if (mat == null) { mat = Lib.Solid(Color.white, .62f, 0); mat.name = "People"; } return mat; } }
        static Material glow; public static Material Glow { get { if (glow == null) { glow = Lib.Led(new Color(1f, .78f, .55f), 2.2f); glow.name = "PeopleGlow"; } return glow; } }

        public class B
        {
            public readonly List<Vector3> v = new(), n = new(); public readonly List<Color> c = new(); public readonly List<int> t = new();
            public void Add(Mesh m, Vector3 pos, Color col, Vector3? scale = null, Quaternion? rot = null)
            {
                var q = rot ?? Quaternion.identity; var sc = scale ?? Vector3.one; var inv = new Vector3(1 / sc.x, 1 / sc.y, 1 / sc.z);
                var mv = m.vertices; var mn = m.normals; var mt = m.triangles; int i0 = v.Count;
                for (int i = 0; i < mv.Length; i++) { v.Add(pos + q * Vector3.Scale(sc, mv[i])); n.Add((q * Vector3.Scale(inv, i < mn.Length ? mn[i] : Vector3.up)).normalized); c.Add(col); }
                foreach (var k in mt) t.Add(i0 + k);
            }
            public Mesh Make(string name)
            {
                var m = new Mesh { name = name }; m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0);
                m.uv = new Vector2[v.Count]; m.RecalculateBounds(); return m;
            }
        }
        static Mesh sphere, hemi, box, rbox, rboxS, cyl, cone, torus, arc;
        static void Prims()
        {
            if (sphere != null) return;
            var sp = new List<Vector2>(); for (int k = 10; k >= 0; k--) { float a = k / 10f * Mathf.PI; sp.Add(new Vector2(Mathf.Sin(a) + 1e-4f, Mathf.Cos(a))); }
            sphere = Geo.Lathe(sp, 16);
            var hp = new List<Vector2>(); for (int k = 6; k >= 0; k--) { float a = k / 6f * Mathf.PI / 2; hp.Add(new Vector2(Mathf.Sin(a) + 1e-4f, Mathf.Cos(a))); }
            hemi = Geo.Lathe(hp, 16);
            box = Geo.Box(1, 1, 1); rbox = Geo.RoundedBox(1, 1, 1, 3, .38f); rboxS = Geo.RoundedBox(1, 1, 1, 2, .3f);
            cyl = Geo.Cylinder(1, 1, 1, 12); cone = Geo.Cylinder(.02f, 1, 1, 16); torus = Geo.Torus(1, .14f, 6, 20); arc = Geo.Torus(1, .2f, 4, 12, Mathf.PI);
        }
        public class Parts { public Mesh body, head, armL, armR, leg; public bool liftL; }

        /// <summary>Feet at the origin, facing +z, about 1.65 m tall at height 1. Pivots: head at the neck (0,1.33,0), arms at the shoulders (±.23,1.27,0), legs at the hips (±.085,.8,0).</summary>
        public static Parts Build(PersonLook L)
        {
            Prims(); var P = new Parts(); var dark = new Color(.06f, .05f, .06f); var blush = Color.Lerp(L.skin, new Color(1f, .45f, .5f), .55f); var skinD = L.skin * .86f; skinD.a = 1;
            float bw = L.build;
            // ---- body: pelvis, torso, outfit, neck, body-held props
            var b = new B();
            b.Add(rboxS, new Vector3(0, 0.750f, 0), L.bottom, new Vector3(.32f * bw, 0.160f, .2f));
            switch (L.outfit)
            {
                case 1: b.Add(rbox, new Vector3(0, 0.970f, 0), L.top, new Vector3(.4f * bw, 0.500f, .27f)); b.Add(rbox, new Vector3(0, 1.210f, -.1f), L.top * .9f, new Vector3(.3f, 0.140f, .12f)); b.Add(box, new Vector3(0, 0.850f, .135f), L.top2, new Vector3(.22f * bw, 0.120f, .02f)); break;
                case 2: b.Add(rbox, new Vector3(0, 0.970f, 0), L.top2, new Vector3(.36f * bw, 0.480f, .24f)); foreach (var sx in new[] { -1f, 1f }) b.Add(rbox, new Vector3(sx * .11f * bw, 0.960f, .01f), L.top, new Vector3(.17f * bw, 0.520f, .26f)); b.Add(rboxS, new Vector3(0, 1.210f, -.02f), L.top, new Vector3(.34f, 0.070f, .24f)); break;
                case 3: b.Add(rbox, new Vector3(0, 0.990f, 0), L.top2, new Vector3(.36f * bw, 0.440f, .24f)); foreach (var sx in new[] { -1f, 1f }) b.Add(rbox, new Vector3(sx * .11f * bw, 0.810f, 0), new Color(.94f, .94f, .92f), new Vector3(.18f * bw, 0.750f, .27f)); break;
                case 4: b.Add(rbox, new Vector3(0, 0.970f, 0), L.top, new Vector3(.36f * bw, 0.480f, .24f)); b.Add(rboxS, new Vector3(0, 0.810f, .12f), L.accent, new Vector3(.3f * bw, 0.530f, .03f)); b.Add(box, new Vector3(0, 1.130f, .1f), L.accent * .85f, new Vector3(.26f, 0.020f, .06f)); break;
                case 5: b.Add(rbox, new Vector3(0, 0.970f, 0), L.top2, new Vector3(.36f * bw, 0.480f, .24f)); b.Add(rboxS, new Vector3(0, 0.910f, .118f), L.top, new Vector3(.26f * bw, 0.300f, .02f)); foreach (var sx in new[] { -1f, 1f }) b.Add(box, new Vector3(sx * .09f, 1.110f, .12f), L.top, new Vector3(.04f, 0.200f, .02f)); break;
                case 6: b.Add(rbox, new Vector3(0, 0.970f, 0), L.top, new Vector3(.38f * bw, 0.500f, .25f)); b.Add(box, new Vector3(0, 1.090f, .126f), L.top2, new Vector3(.08f, 0.200f, .01f)); b.Add(box, new Vector3(0, 1.030f, .131f), L.accent, new Vector3(.03f, 0.200f, .01f)); break;
                case 7: b.Add(rbox, new Vector3(0, 0.970f, 0), L.top2, new Vector3(.36f * bw, 0.480f, .24f)); foreach (var sx in new[] { -1f, 1f }) { b.Add(rbox, new Vector3(sx * .12f * bw, 0.930f, .01f), L.top, new Vector3(.15f * bw, 0.580f, .26f)); } for (int i = 0; i < 3; i++) b.Add(sphere, new Vector3(.045f, 1.15f - i * .1f, .14f), L.accent, Vector3.one * .012f); break;
                case 8: b.Add(rbox, new Vector3(0, 0.990f, 0), L.top, new Vector3(.34f * bw, 0.440f, .23f)); b.Add(cone, new Vector3(0, 0.690f, 0), L.top, new Vector3(.27f * bw, 0.360f, .22f), Quaternion.Euler(180, 0, 0)); break;
                default: b.Add(rbox, new Vector3(0, 0.970f, 0), L.top, new Vector3(.36f * bw, 0.480f, .24f)); b.Add(box, new Vector3(0, 1.070f, .122f), L.top2, new Vector3(.14f, 0.100f, .01f)); break;
            }
            if (L.extra == 2) b.Add(rbox, new Vector3(0, 0.990f, -.18f), L.accent, new Vector3(.28f, 0.340f, .14f));                                        // backpack
            if (L.extra == 3) b.Add(torus, new Vector3(0, 1.220f, 0), L.accent, new Vector3(.13f, 0.130f, .16f), Quaternion.Euler(90, 0, 0));              // scarf
            b.Add(cyl, new Vector3(0, 1.240f, 0), L.skin, new Vector3(.055f, 0.060f, .055f));
            switch (L.prop)
            {
                case 4: // a cat held against the chest
                    { var cat = new Color(.95f, .68f, .4f); b.Add(rbox, new Vector3(0, 0.930f, .2f), cat, new Vector3(.24f, 0.140f, .14f)); b.Add(sphere, new Vector3(.1f, 1.030f, .24f), cat, Vector3.one * .075f);
                      foreach (var ex in new[] { .06f, .14f }) b.Add(cone, new Vector3(ex, 1.100f, .24f), cat, new Vector3(.03f, 0.050f, .03f)); b.Add(rboxS, new Vector3(-.15f, 0.890f, .22f), cat, new Vector3(.03f, 0.030f, .18f), Quaternion.Euler(0, 30, 0));
                      foreach (var ex in new[] { .085f, .125f }) b.Add(box, new Vector3(ex, 1.030f, .312f), dark, new Vector3(.02f, 0.004f, .004f)); }   // sleeping eyes
                    break;
                case 6: b.Add(sphere, new Vector3(-.3f, 0.860f, .05f), L.accent, new Vector3(.15f, 0.140f, .15f)); b.Add(box, new Vector3(-.3f, 0.880f, .17f), dark, new Vector3(.18f, 0.060f, .02f)); break;   // helmet under the arm
                case 12: b.Add(rboxS, new Vector3(.24f, 0.790f, .02f), L.accent, new Vector3(.06f, 0.260f, .22f)); b.Add(box, new Vector3(.08f, 1.030f, .03f), L.accent * .8f, new Vector3(.025f, 0.500f, .02f), Quaternion.Euler(0, 0, 38)); break;   // tote
                case 14: b.Add(rboxS, new Vector3(-.3f, 0.910f, 0), L.accent, new Vector3(.03f, 0.530f, .16f)); foreach (var yy in new[] { .78f, 1.22f }) b.Add(cyl, new Vector3(-.33f, yy, 0), dark, new Vector3(.03f, 0.050f, .03f), Quaternion.Euler(0, 0, 90)); break;   // skateboard
            }
            P.body = b.Make("PersonBody");

            // ---- head (pivot at the neck)
            var h = new B(); var hc = new Vector3(0, .19f, .01f);
            h.Add(sphere, hc, L.skin, new Vector3(.178f, .182f, .17f));
            foreach (var sx in new[] { -1f, 1f }) h.Add(sphere, hc + new Vector3(sx * .172f, -.01f, -.01f), skinD, Vector3.one * .04f);
            h.Add(sphere, hc + new Vector3(0, -.025f, .168f), skinD, new Vector3(.024f, .022f, .022f));
            // eyes with a catch-light; brows carry the mood
            foreach (var sx in new[] { -1f, 1f })
            {
                h.Add(sphere, hc + new Vector3(sx * .064f, .012f, .152f), dark, new Vector3(.026f, .036f, .016f));
                h.Add(sphere, hc + new Vector3(sx * .058f, .024f, .165f), Color.white, Vector3.one * .008f);
                float ang = L.brows == 1 ? -16 * sx : L.brows == 2 ? 14 * sx : 0; float by = L.brows == 3 ? .078f : .062f;
                h.Add(rboxS, hc + new Vector3(sx * .064f, by, .156f), L.hair * .8f + dark * .2f, new Vector3(.055f, .012f, .012f), Quaternion.Euler(0, 0, ang));
                h.Add(sphere, hc + new Vector3(sx * .1f, -.04f, .14f), blush, new Vector3(.03f, .016f, .008f));
            }
            h.Add(arc, hc + new Vector3(0, -.068f, .158f), dark, new Vector3(.034f, .034f, .02f), Quaternion.Euler(0, 0, L.smile ? 180 : 0));
            switch (L.glasses)
            {
                case 1: foreach (var sx in new[] { -1f, 1f }) h.Add(torus, hc + new Vector3(sx * .064f, .012f, .17f), dark, Vector3.one * .042f); h.Add(box, hc + new Vector3(0, .016f, .172f), dark, new Vector3(.03f, .006f, .006f)); break;
                case 2: foreach (var sx in new[] { -1f, 1f }) h.Add(rboxS, hc + new Vector3(sx * .062f, .012f, .168f), dark, new Vector3(.07f, .04f, .012f)); h.Add(box, hc + new Vector3(0, .02f, .172f), dark, new Vector3(.04f, .008f, .006f)); break;
                case 3: foreach (var sx in new[] { -1f, 1f }) { h.Add(cyl, hc + new Vector3(sx * .06f, .15f, .1f), L.accent, new Vector3(.045f, .015f, .045f), Quaternion.Euler(-55, 0, 0)); } h.Add(torus, hc + new Vector3(0, .1f, 0), dark, new Vector3(.18f, .18f, .19f), Quaternion.Euler(-20, 0, 0)); break;
            }
            // hair
            var hr = L.hair;
            switch (L.hairStyle)
            {
                case 0: h.Add(hemi, hc + new Vector3(0, .03f, -.01f), hr, new Vector3(.188f, .17f, .186f)); h.Add(rbox, hc + new Vector3(0, -.06f, -.1f), hr, new Vector3(.37f, .24f, .12f)); h.Add(rboxS, hc + new Vector3(0, .1f, .13f), hr, new Vector3(.3f, .07f, .06f)); break;
                case 1: h.Add(hemi, hc + new Vector3(0, .03f, -.01f), hr, new Vector3(.186f, .16f, .184f)); h.Add(sphere, hc + new Vector3(0, .2f, -.06f), hr, Vector3.one * .085f); break;
                case 2: h.Add(hemi, hc + new Vector3(0, .05f, -.015f), hr, new Vector3(.185f, .13f, .183f)); break;
                case 3: h.Add(hemi, hc + new Vector3(0, .03f, -.01f), hr, new Vector3(.188f, .17f, .186f)); h.Add(rbox, hc + new Vector3(0, -.15f, -.11f), hr, new Vector3(.38f, .44f, .1f)); break;
                case 5: h.Add(rbox, hc + new Vector3(0, .17f, -.02f), hr, new Vector3(.06f, .16f, .32f)); break;
                case 6: h.Add(hemi, hc + new Vector3(0, .03f, -.01f), hr, new Vector3(.186f, .16f, .184f)); foreach (var sx in new[] { -1f, 1f }) h.Add(sphere, hc + new Vector3(sx * .14f, .16f, -.02f), hr, Vector3.one * .075f); break;
                case 7: h.Add(hemi, hc + new Vector3(0, .04f, -.01f), hr, new Vector3(.186f, .15f, .184f)); for (int i = 0; i < 7; i++) { float a = -60 + i * 20; h.Add(cone, hc + Quaternion.Euler(0, 0, a) * new Vector3(0, .17f, 0) + new Vector3(0, 0, -.03f), hr, new Vector3(.05f, .13f, .05f), Quaternion.Euler(0, 0, a)); } break;
                case 8: h.Add(sphere, hc + new Vector3(0, .1f, -.02f), hr, new Vector3(.24f, .2f, .22f)); break;
                case 9: h.Add(hemi, hc + new Vector3(0, .03f, -.01f), hr, new Vector3(.186f, .16f, .184f)); h.Add(rboxS, hc + new Vector3(0, -.04f, -.21f), hr, new Vector3(.07f, .26f, .07f), Quaternion.Euler(20, 0, 0)); h.Add(sphere, hc + new Vector3(0, .07f, -.17f), L.accent, Vector3.one * .03f); break;
            }
            switch (L.hat)
            {
                case 1: h.Add(hemi, hc + new Vector3(0, .05f, -.01f), L.accent, new Vector3(.19f, .15f, .19f)); h.Add(rboxS, hc + new Vector3(0, .06f, .19f), L.accent, new Vector3(.24f, .02f, .16f)); break;
                case 2: h.Add(hemi, hc + new Vector3(0, .05f, -.01f), L.accent, new Vector3(.192f, .2f, .192f)); h.Add(torus, hc + new Vector3(0, .05f, -.01f), L.accent * .85f, new Vector3(.19f, .19f, .3f), Quaternion.Euler(90, 0, 0)); h.Add(sphere, hc + new Vector3(0, .26f, -.01f), Color.Lerp(L.accent, Color.white, .5f), Vector3.one * .055f); break;
                case 3: h.Add(cone, hc + new Vector3(0, .16f, 0), L.accent, new Vector3(.4f, .17f, .4f)); h.Add(box, hc + new Vector3(0, .02f, .16f), dark, new Vector3(.01f, .14f, .01f)); break;
                case 4: h.Add(torus, hc + new Vector3(0, .02f, 0), dark, new Vector3(.2f, .2f, .26f), Quaternion.Euler(0, 90, 0)); foreach (var sx in new[] { -1f, 1f }) h.Add(cyl, hc + new Vector3(sx * .19f, -.01f, 0), L.accent, new Vector3(.075f, .04f, .075f), Quaternion.Euler(0, 0, 90)); break;
                case 5: h.Add(hemi, hc + new Vector3(0, .05f, -.01f), L.accent, new Vector3(.19f, .15f, .19f)); h.Add(rboxS, hc + new Vector3(0, .06f, -.19f), L.accent, new Vector3(.22f, .02f, .14f)); break;
                case 6: h.Add(hemi, hc + new Vector3(0, .05f, -.01f), L.accent, new Vector3(.19f, .17f, .19f)); foreach (var sx in new[] { -1f, 1f }) h.Add(cone, hc + new Vector3(sx * .1f, .21f, 0), L.accent, new Vector3(.07f, .1f, .05f), Quaternion.Euler(0, 0, -sx * 15)); break;
                case 7: h.Add(hemi, hc + new Vector3(0, .06f, -.01f), L.accent, new Vector3(.19f, .15f, .19f)); h.Add(cone, hc + new Vector3(0, .02f, -.01f), L.accent * .9f, new Vector3(.3f, .06f, .3f), Quaternion.Euler(180, 0, 0)); break;
            }
            P.head = h.Make("PersonHead");

            // ---- arms (pivot at the shoulder, hanging along −y); the left hand carries the prop
            Mesh Arm(bool left)
            {
                var a = new B(); var sleeve = L.outfit == 3 ? new Color(.94f, .94f, .92f) : L.outfit == 7 ? L.top : L.outfit == 2 || L.outfit == 6 ? L.top : L.outfit == 5 || L.outfit == 4 ? L.top2 : L.top;
                if (L.outfit == 4) sleeve = L.top;
                a.Add(rboxS, new Vector3(0, -.2f, 0), sleeve, new Vector3(.095f, .44f, .11f)); a.Add(sphere, new Vector3(0, -.46f, 0), L.skin, Vector3.one * .052f);
                if (!left) return a.Make("ArmR");
                var hand = new Vector3(0, -.47f, 0);
                switch (L.prop)
                {
                    case 1: a.Add(cyl, hand + new Vector3(0, -.42f, .02f), new Color(.35f, .22f, .14f), new Vector3(.018f, .84f, .018f)); a.Add(torus, hand + new Vector3(0, .02f, .05f), new Color(.35f, .22f, .14f), new Vector3(.05f, .05f, .07f), Quaternion.Euler(0, 90, 0)); break;
                    case 2: a.Add(cyl, hand + new Vector3(0, -.36f, 0), dark, new Vector3(.012f, .72f, .012f)); a.Add(rboxS, hand + new Vector3(0, -.76f, .02f), dark, new Vector3(.08f, .14f, .014f)); a.Add(box, hand + new Vector3(0, -.76f, .03f), new Color(.8f, 1f, .95f), new Vector3(.066f, .12f, .004f)); break;
                    case 3: a.Add(cyl, hand + new Vector3(0, -.08f, .03f), new Color(.3f, 1f, .85f), new Vector3(.025f, .12f, .025f)); break;
                    case 5: a.Add(cyl, hand + new Vector3(0, -.3f, 0), new Color(.75f, .75f, .78f), new Vector3(.016f, .6f, .016f)); a.Add(hemi, hand + new Vector3(0, -.64f, .04f), new Color(.75f, .75f, .78f), new Vector3(.09f, .06f, .09f), Quaternion.Euler(180, 0, 0)); break;
                    case 7: a.Add(rboxS, hand + new Vector3(0, -.16f, 0), new Color(.3f, .2f, .14f), new Vector3(.08f, .24f, .32f)); a.Add(box, hand + new Vector3(0, -.03f, 0), dark, new Vector3(.02f, .04f, .1f)); break;
                    case 8: a.Add(rboxS, hand + new Vector3(0, -.28f, 0), new Color(.8f, .8f, .84f), new Vector3(.02f, .5f, .06f), Quaternion.Euler(0, 0, 6)); a.Add(rboxS, hand + new Vector3(0, -.28f, .03f), new Color(.8f, .8f, .84f), new Vector3(.02f, .5f, .06f), Quaternion.Euler(0, 0, -6)); a.Add(torus, hand + new Vector3(0, .04f, 0), L.accent, new Vector3(.07f, .07f, .1f), Quaternion.Euler(0, 90, 0)); break;
                    case 9: a.Add(cyl, hand + new Vector3(0, -.2f, 0), new Color(.62f, .45f, .26f), new Vector3(.16f, .16f, .16f)); for (int i = 0; i < 4; i++) a.Add(sphere, hand + new Vector3(-.06f + i * .04f, -.1f, (i % 2) * .05f - .02f), i % 2 == 0 ? new Color(.9f, .3f, .25f) : new Color(.5f, .75f, .3f), Vector3.one * .045f); a.Add(torus, hand + new Vector3(0, -.06f, 0), new Color(.62f, .45f, .26f), new Vector3(.15f, .15f, .2f), Quaternion.Euler(0, 90, 0)); break;
                    case 10: a.Add(rboxS, hand + new Vector3(0, -.15f, 0), new Color(.72f, .72f, .76f), new Vector3(.03f, .3f, .02f)); a.Add(torus, hand + new Vector3(0, -.32f, 0), new Color(.72f, .72f, .76f), new Vector3(.04f, .04f, .06f), Quaternion.Euler(0, 90, 0)); break;
                    case 11: a.Add(cyl, hand + new Vector3(0, -.02f, .05f), Color.white, new Vector3(.04f, .1f, .04f)); a.Add(cyl, hand + new Vector3(0, .02f, .05f), new Color(.45f, .28f, .18f), new Vector3(.042f, .03f, .042f)); break;
                    case 13: a.Add(cyl, hand + new Vector3(0, -.1f, .02f), new Color(.3f, .55f, .3f), new Vector3(.02f, .2f, .02f)); for (int i = 0; i < 5; i++) a.Add(sphere, hand + new Vector3(Mathf.Cos(i * 1.3f) * .05f, -.24f, Mathf.Sin(i * 1.3f) * .05f), i % 2 == 0 ? new Color(1f, .55f, .7f) : new Color(1f, .85f, .5f), Vector3.one * .045f); break;
                    case 15: a.Add(rboxS, hand + new Vector3(0, -.05f, .03f), dark, new Vector3(.05f, .1f, .012f)); a.Add(box, hand + new Vector3(0, -.05f, .038f), new Color(.6f, .8f, 1f), new Vector3(.04f, .085f, .003f)); break;
                    case 16: a.Add(cyl, hand + new Vector3(0, -.1f, 0), dark, new Vector3(.006f, .2f, .006f)); P.liftL = false; break;
                    case 17: a.Add(rboxS, hand + new Vector3(0, -.06f, .04f), L.accent, new Vector3(.12f, .16f, .04f)); break;
                }
                return a.Make("ArmL");
            }
            P.armL = Arm(true); P.armR = Arm(false);
            // ---- leg (pivot at the hip): trouser, shoe
            var lg = new B(); lg.Add(rboxS, new Vector3(0, -.36f, 0), L.outfit == 8 ? L.skin : L.bottom, new Vector3(.12f, .7f, .14f)); lg.Add(rboxS, new Vector3(0, -.77f, .04f), L.shoes, new Vector3(.13f, .08f, .24f));
            P.leg = lg.Make("Leg");
            return P;
        }
    }

    /// <summary>One person in the world: body, head, arms and legs on their own pivots; a little procedural acting.</summary>
    public class Person
    {
        public Transform t, head, armL, armR, legL, legR, brolly, lantern; public PersonLook look; public float wave, phase, scale = 1, talk; public bool walking; public Vector3? lookAt;
        static Mesh umbrella; const float HEAD_Y = 1.24f, ARM_Y = 1.17f, ARM_X = .27f, HIP_Y = .74f;
        public static Person Make(Transform parent, PersonLook L, string name = "Person")
        {
            var parts = PersonMesh.Build(L); var p = new Person { look = L, phase = UnityEngine.Random.value * 10 };
            var go = new GameObject(name); go.transform.SetParent(parent, false); p.t = go.transform; go.transform.localScale = Vector3.one * L.height;
            Transform Part(string n, Mesh m, Vector3 at) { var g = new GameObject(n); g.transform.SetParent(go.transform, false); g.transform.localPosition = at; g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = PersonMesh.Mat; return g.transform; }
            Part("Body", parts.body, Vector3.zero);
            // vinyl-toy proportions: a big head, chunky short limbs, a wide little body
            p.t.GetChild(0).localScale = new Vector3(1.14f, 1, 1.12f);
            p.head = Part("Head", parts.head, new Vector3(0, HEAD_Y, 0)); p.head.localScale = Vector3.one * 1.2f;
            p.armL = Part("ArmL", parts.armL, new Vector3(-ARM_X * L.build, ARM_Y, 0)); p.armR = Part("ArmR", parts.armR, new Vector3(ARM_X * L.build, ARM_Y, 0));
            p.armL.localScale = p.armR.localScale = new Vector3(1.2f, .86f, 1.2f);
            p.legL = Part("LegL", parts.leg, new Vector3(-.1f, HIP_Y, 0)); p.legR = Part("LegR", parts.leg, new Vector3(.1f, HIP_Y, 0));
            p.legL.localScale = p.legR.localScale = new Vector3(1.3f, .88f, 1.22f);
            if (L.prop == 16)
            {
                var lg = new GameObject("Lantern"); lg.transform.SetParent(p.armL, false); lg.transform.localPosition = new Vector3(0, -.72f, 0); p.lantern = lg.transform;
                lg.AddComponent<MeshFilter>().sharedMesh = Geo.RoundedBox(.13f, .17f, .13f, 2, .05f); lg.AddComponent<MeshRenderer>().sharedMaterial = PersonMesh.Glow;
            }
            if (umbrella == null) { var b = new PersonMesh.B(); var cone = Geo.Cylinder(.02f, 1, 1, 16); b.Add(cone, new Vector3(0, 2.1f, 0), new Color(.25f, .26f, .32f), new Vector3(.62f, .2f, .62f)); b.Add(Geo.Cylinder(1, 1, 1, 6), new Vector3(0, 1.72f, 0), new Color(.1f, .1f, .1f), new Vector3(.012f, .76f, .012f)); umbrella = b.Make("Umbrella"); }
            var ug = new GameObject("Umbrella"); ug.transform.SetParent(go.transform, false); p.brolly = ug.transform; ug.transform.localPosition = new Vector3(.12f, 0, 0);
            ug.AddComponent<MeshFilter>().sharedMesh = umbrella; var ur = ug.AddComponent<MeshRenderer>(); ur.sharedMaterial = PersonMesh.Mat; ur.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; ug.SetActive(false);
            p.Animate(0, 0);
            return p;
        }
        /// <summary>Idle acting by personality, a real walk cycle, waving, looking at you, nodding while talking.</summary>
        public void Animate(float time, float dt)
        {
            var L = look; float ph = time + phase; t.localScale = Vector3.one * L.height * scale;
            float lArm = 6, rArm = -6, lArmX = 0, rArmX = 0, legA = 0, bob = 0, headYaw = 0, headPitch = 0, headRoll = 0;
            if (walking)
            {
                float w = Mathf.Sin(ph * 7.5f); legA = w * 26; lArmX = -w * 24; rArmX = w * 24; bob = Mathf.Abs(Mathf.Cos(ph * 7.5f)) * .045f;
            }
            else
            {
                switch (L.idle)
                {
                    case 1: bob = Mathf.Max(0, Mathf.Sin(ph * 4.2f)) * .09f; lArm = 20 + Mathf.Sin(ph * 4.2f) * 12; headRoll = Mathf.Sin(ph * 2.1f) * 6; break;                        // bouncy
                    case 2: headYaw = Mathf.Sin(ph * 3.1f) * 25 * Mathf.Max(0, Mathf.Sin(ph * .7f)); lArm = 2; rArm = -2; lArmX = -12; headPitch = 6; bob = Mathf.Sin(ph * 9) * .006f; break;   // fidgety
                    case 3: { float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Sin(ph * .9f) * 2)); lArmX = -95 * k; lArm = 30 * k; headPitch = 22 * k; legA = Mathf.Max(0, Mathf.Sin(ph * 8)) * 8 * (1 - k); } break;   // checks the watch, taps a foot
                    case 4: lArm = 150; lArmX = -20 + Mathf.Sin(ph * 2.3f) * 8; headRoll = Mathf.Sin(ph * 1.7f) * 8; bob = Mathf.Sin(ph * 2.3f) * .01f; break;                         // selfie
                    default: headRoll = Mathf.Sin(ph * .8f) * 4; bob = Mathf.Sin(ph * 1.6f) * .006f; break;
                }
                if (L.prop == 1) lArm = 12; if (L.prop == 2) lArm = 150; if (L.prop == 5) { lArm = 80 + Mathf.Sin(ph * 3) * 25; lArmX = -30; }
            }
            if (lookAt.HasValue && !walking)
            {
                var d = t.InverseTransformPoint(lookAt.Value); headYaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -55, 55); headPitch = Mathf.Clamp(-Mathf.Atan2(d.y - 1.45f, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -20, 20);
            }
            if (talk > 0) { headPitch += Mathf.Sin(time * 11) * 4 * talk; talk = Mathf.Max(0, talk - dt); }
            // waving: right arm up, hand swinging; an excited one waves with both
            float wv = wave;
            rArm = Mathf.Lerp(rArm, -150 - Mathf.Sin(time * 9 + phase) * 22, wv);
            if (L.idle == 1 && wv > .5f) lArm = Mathf.Lerp(lArm, 150 + Mathf.Sin(time * 9 + phase + 1) * 22, wv);
            t.GetChild(0).localPosition = new Vector3(0, bob, 0);
            head.localPosition = new Vector3(0, HEAD_Y + bob, 0); head.localRotation = Quaternion.Euler(headPitch, headYaw, headRoll);
            armL.localPosition = new Vector3(-ARM_X * L.build, ARM_Y + bob, 0); armR.localPosition = new Vector3(ARM_X * L.build, ARM_Y + bob, 0);
            armL.localRotation = Quaternion.Euler(lArmX, 0, -lArm); armR.localRotation = Quaternion.Euler(rArmX, 0, -rArm);
            legL.localRotation = Quaternion.Euler(legA, 0, 0); legR.localRotation = Quaternion.Euler(-legA, 0, 0);
            if (lantern) lantern.localRotation = Quaternion.Euler(-lArmX + Mathf.Sin(time * 2 + phase) * 6, 0, lArm);
            bool rain = Atmos.Rain > .3f && wave < .5f && L.prop != 2; if (brolly.gameObject.activeSelf != rain) brolly.gameObject.SetActive(rain);
        }
    }

    /// <summary>The district's pedestrians: people strolling the sidewalk loops at their own pace (umbrellas up in the rain).</summary>
    public class Crowd : MonoBehaviour
    {
        class Walker { public Person p; public List<Vector3> loop; public float s, v, len, pause; public int dir; public float[] cum; }
        readonly List<Walker> walkers = new(); Camera cam; System.Random rng;
        public void Init(Camera c, List<List<Vector3>> loops, int count, int seed)
        {
            cam = c; if (loops == null || loops.Count == 0) return; var r = new System.Random(seed); rng = r;
            for (int i = 0; i < count; i++)
            {
                var loop = loops[r.Next(loops.Count)]; var w = new Walker { loop = loop, dir = r.Next(2) == 0 ? 1 : -1, v = .9f + (float)r.NextDouble() * .6f };
                w.cum = new float[loop.Count + 1]; for (int k = 0; k < loop.Count; k++) w.cum[k + 1] = w.cum[k] + Vector3.Distance(loop[k], loop[(k + 1) % loop.Count]); w.len = w.cum[^1];
                w.s = (float)r.NextDouble() * w.len; var look = PersonLook.Random(r); look.idle = r.Next(3) == 0 ? 0 : look.idle; w.p = Person.Make(transform, look, "Walker"); w.p.walking = true;
                walkers.Add(w);
            }
        }
        void Update()
        {
            float dt = Time.deltaTime, time = Time.time; var cp = cam ? cam.transform.position : Vector3.zero;
            foreach (var w in walkers)
            {
                // now and then someone stops to look around, then walks on
                if (w.pause > 0) { w.pause -= dt; w.p.walking = false; } else { w.p.walking = true; if (rng.NextDouble() < dt * .03) w.pause = 2 + (float)rng.NextDouble() * 4; }
                if (w.p.walking) w.s = Mathf.Repeat(w.s + w.v * w.dir * dt, w.len);
                int k = 0; while (k < w.loop.Count - 1 && w.cum[k + 1] < w.s) k++;
                var a = w.loop[k]; var b = w.loop[(k + 1) % w.loop.Count]; float f = Mathf.InverseLerp(w.cum[k], w.cum[k + 1], w.s);
                var pos = Vector3.Lerp(a, b, f); var d = (b - a) * w.dir; d.y = 0;
                bool near = (pos - cp).sqrMagnitude < 220 * 220; if (w.p.t.gameObject.activeSelf != near) w.p.t.gameObject.SetActive(near);
                if (!near) continue;
                w.p.t.position = pos; if (d.sqrMagnitude > 1e-4f) w.p.t.rotation = Quaternion.Slerp(w.p.t.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-dt * 6));
                if ((pos - cp).sqrMagnitude < 90 * 90) w.p.Animate(time, dt);
            }
        }
    }
}
