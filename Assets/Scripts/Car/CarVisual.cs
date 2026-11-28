using System.Collections.Generic;
using UnityEngine;

namespace VoidStunts
{
    /// <summary>
    /// VS-02, frozen at v0.8. A number-for-number port of buildCar()/carVisual() from the web build.
    /// v0.17: the garage (CarStyle) can swap the body loft, wheels, tyres and add-ons and repaint the car. The stock style
    /// rebuilds the frozen design exactly; every alternative part hangs off the same chassis and wheel packaging.
    /// Everything lives under "Shell", which has scale (-1,1,1): that converts three.js's right-handed space to Unity's
    /// left-handed one, so every position and XYZ-Euler rotation is copied verbatim and the car renders identically.
    /// </summary>
    public class CarVisual : MonoBehaviour
    {
        // packaging (frozen): every wheel has a reserved envelope at full lock and full travel; the body is clamped out of it
        public static class WV
        {
            public const float fx = .98f, rx = 1.0f, fz = 1.32f, rz = -1.28f, fr = .37f, rr = .38f, fw = .30f, rw = .38f, cyMin = -.62f, cyMax = -.26f, steerMax = .62f, fenR = .46f, fenWF = .38f, fenWR = .44f, gap = .05f;
            public static readonly float frontIn = fx - (fenWF / 2 * Mathf.Cos(steerMax) + fenR * Mathf.Sin(steerMax)) - gap, frontZ = Mathf.Sqrt(fenR * fenR + fenWF * fenWF / 4) + gap;
            public static readonly float rearIn = rx - fenWR / 2 - gap, rearZ = fenR + gap;
        }
        static float BodyLimit(float z) { float L = 9; if (Mathf.Abs(z - WV.fz) < WV.frontZ) L = Mathf.Min(L, WV.frontIn); if (Mathf.Abs(z - WV.rz) < WV.rearZ) L = Mathf.Min(L, WV.rearIn); return L; }
        static readonly float[][] BODY_ST = {
            new[] { -2.18f, .48f, .16f, -.16f }, new[] { -2.06f, .58f, .24f, -.24f }, new[] { -1.70f, .64f, .30f, -.28f }, new[] { -1.10f, .67f, .34f, -.30f }, new[] { -0.50f, .70f, .37f, -.31f }, new[] { 0.10f, .70f, .36f, -.31f },
            new[] { 0.60f, .60f, .30f, -.30f }, new[] { 0.95f, .47f, .24f, -.29f }, new[] { 1.40f, .45f, .16f, -.28f }, new[] { 1.85f, .40f, .07f, -.27f }, new[] { 2.10f, .30f, -.01f, -.24f }, new[] { 2.24f, .14f, -.08f, -.19f } };
        // the garage's alternative bodies (same wheel packaging; BodyLimit still clamps every loft clear of the wheels)
        static float[][] T(params float[] f) { var r = new float[f.Length / 4][]; for (int i = 0; i < r.Length; i++) r[i] = new[] { f[i * 4], f[i * 4 + 1], f[i * 4 + 2], f[i * 4 + 3] }; return r; }
        static readonly float[][][] BODIES = {
            null,
            T(-2.25f,.5f,.12f,-.14f, -2.12f,.62f,.2f,-.22f, -1.7f,.68f,.26f,-.27f, -1.1f,.7f,.29f,-.29f, -.5f,.71f,.31f,-.3f, .1f,.7f,.3f,-.3f, .6f,.62f,.24f,-.29f, .95f,.52f,.18f,-.28f, 1.4f,.47f,.1f,-.27f, 1.9f,.39f,.02f,-.25f, 2.25f,.27f,-.06f,-.21f, 2.46f,.1f,-.1f,-.16f),
            T(-1.98f,.44f,.22f,-.18f, -1.88f,.58f,.34f,-.26f, -1.5f,.66f,.44f,-.3f, -.9f,.7f,.5f,-.31f, -.3f,.72f,.52f,-.31f, .3f,.7f,.5f,-.31f, .8f,.63f,.42f,-.3f, 1.2f,.54f,.32f,-.29f, 1.6f,.45f,.21f,-.28f, 1.92f,.33f,.09f,-.25f, 2.07f,.15f,-.01f,-.2f),
            T(-2.18f,.56f,.46f,-.18f, -2.12f,.66f,.6f,-.26f, -1.6f,.7f,.66f,-.3f, -.9f,.71f,.68f,-.31f, -.2f,.71f,.68f,-.31f, .35f,.7f,.66f,-.31f, .75f,.67f,.52f,-.3f, 1.15f,.62f,.34f,-.29f, 1.65f,.56f,.26f,-.28f, 2.02f,.49f,.18f,-.26f, 2.2f,.31f,.05f,-.22f),
            T(-2.3f,.3f,.12f,-.12f, -2.16f,.42f,.2f,-.2f, -1.6f,.5f,.26f,-.24f, -.9f,.54f,.3f,-.26f, -.2f,.55f,.32f,-.27f, .5f,.5f,.28f,-.26f, 1.1f,.42f,.2f,-.24f, 1.7f,.32f,.12f,-.2f, 2.2f,.2f,.04f,-.15f, 2.5f,.06f,-.02f,-.08f),
        };
        static readonly float[] BODY_N = { 3.1f, 4.2f, 2.3f, 5f, 2.6f };
        static readonly float[][][] CANOPIES = {
            null,
            T(-1.1f,.3f,.26f,.08f, -.7f,.4f,.46f,.08f, -.1f,.42f,.58f,.08f, .5f,.36f,.5f,.08f, .95f,.24f,.3f,.1f, 1.15f,.1f,.16f,.12f),
            T(-1.2f,.4f,.46f,.2f, -.8f,.52f,.72f,.2f, -.2f,.55f,.86f,.2f, .4f,.5f,.8f,.2f, .85f,.36f,.6f,.22f, 1.05f,.16f,.42f,.24f),
            T(.15f,.55f,.74f,.4f, .45f,.6f,.76f,.4f, .8f,.52f,.66f,.36f, 1.05f,.34f,.48f,.3f, 1.15f,.14f,.36f,.28f),
            T(-1.0f,.24f,.24f,.08f, -.6f,.3f,.44f,.08f, -.1f,.32f,.56f,.08f, .4f,.28f,.48f,.08f, .8f,.18f,.28f,.1f, .98f,.08f,.16f,.12f),
        };
        static readonly float[][] CANOPY_ST = { new[] { -1.25f, .34f, .30f, .08f }, new[] { -0.90f, .43f, .55f, .08f }, new[] { -0.30f, .46f, .74f, .08f }, new[] { 0.30f, .41f, .66f, .08f }, new[] { 0.80f, .29f, .40f, .1f }, new[] { 1.0f, .12f, .2f, .12f } };

        public struct Livery { public string name; public Color trim, face, cap, tyre, canopy; public float rough, canopyA; }
        public static readonly Livery[] LIVERIES = {
            new Livery { name = "TRANSPARENT", rough = .4f, face = Hex("#f4f3ef"), cap = Hex("#16171a"), tyre = Hex("#151516"), canopy = Hex("#dfe5e7"), canopyA = .2f, trim = Hex("#ecebe6") },
            new Livery { name = "SECTION", rough = .72f, face = Hex("#262722"), cap = Hex("#f0ac2c"), tyre = Hex("#1a1a17"), canopy = Hex("#9cb2a8"), canopyA = .34f, trim = Hex("#6c6f5b") },
            new Livery { name = "VINYL", rough = .86f, face = Hex("#ff8fb8"), cap = Hex("#141416"), tyre = Hex("#29292d"), canopy = Hex("#cfc6d6"), canopyA = .3f, trim = Hex("#141416") },
            new Livery { name = "OIL", rough = .62f, face = Hex("#1d2a2c"), cap = Hex("#e9dcbc"), tyre = Hex("#1b1b19"), canopy = Hex("#9fc6c1"), canopyA = .3f, trim = Hex("#1d2a2c") },
            new Livery { name = "INK", rough = .3f, face = Hex("#1f2022"), cap = Hex("#d4ff00"), tyre = Hex("#0f0f10"), canopy = Hex("#8d9396"), canopyA = .38f, trim = Hex("#17181a") },
        };
        public struct Plume { public string name; public Vector4 core, sheath; public Color swatch; }
        public static readonly Plume[] PLUMES = {
            new Plume { name = "ION", core = new Vector4(2.4f, 2.8f, 3.4f), sheath = new Vector4(.32f, .62f, 1.5f), swatch = Hex("#8fc4ff") },
            new Plume { name = "VOLT", core = new Vector4(3f, 3.1f, 2.3f), sheath = new Vector4(.95f, 1.45f, 0f), swatch = Hex("#d4ff00") },
            new Plume { name = "SIGNAL", core = new Vector4(3.3f, 2.7f, 2.5f), sheath = new Vector4(1.7f, .12f, .1f), swatch = Hex("#e3262c") },
            new Plume { name = "AMBER", core = new Vector4(3.3f, 2.9f, 2.1f), sheath = new Vector4(1.7f, .62f, .08f), swatch = Hex("#ffa12a") },
            new Plume { name = "ROSE", core = new Vector4(3.3f, 2.6f, 2.9f), sheath = new Vector4(1.6f, .3f, .8f), swatch = Hex("#ff7fb6") },
            new Plume { name = "TEAL", core = new Vector4(2.4f, 3.3f, 3.0f), sheath = new Vector4(.1f, 1.3f, 1.0f), swatch = Hex("#3fe6c8") },
            new Plume { name = "WHITE", core = new Vector4(3.2f, 3.2f, 3.2f), sheath = new Vector4(1.1f, 1.1f, 1.2f), swatch = Hex("#f2f2f2") },
        };
        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        class Wheel { public Transform steer, spin, la, lb, up, damp, sh, spring, knuckle, glow; public bool front; public float s; }
        Transform shell; readonly List<Wheel> wheels = new(); readonly List<Transform> petals = new();
        Material plumeA, plumeB, canopyMat;
        float heat, on, fold; static Material glowMat;
        public int livery, plume; public CarStyle style = CarStyle.Stock(); string builtShape;
        float[][] bodyT, canT; float tailZ, noseZ; static Material crateMat, whiteWall, pipeMat; Material glowUnder; Transform glowT; float glowA;
        public float[] loftS; // body loft samples (for the clearance check)
        List<float[]> bodyS;

        public void Build() => Build(Settings.style.Length > 0 ? CarStyle.Parse(Settings.style, Settings.livery, Settings.plume) : CarStyle.Parse("", Settings.livery, Settings.plume));
        /// <summary>Rebuilds the whole car for a style (only when its shape changed) and applies its paint and lights.</summary>
        public void ApplyStyle(CarStyle st)
        {
            st.Clamp();
            if (st.ShapeKey != builtShape || shell == null) { Build(st); return; }
            style = st.Copy(); ApplyPaint();
        }
        public void Build(CarStyle st)
        {
            style = st.Copy(); style.Clamp(); builtShape = style.ShapeKey;
            if (shell != null) { Destroy(shell.gameObject); shell = null; }
            if (glowT != null) { Destroy(glowT.gameObject); glowT = null; }
            wheels.Clear(); petals.Clear();
            if (crateMat == null) { crateMat = Lib.Solid(new Color(.62f, .46f, .3f), .8f, 0); whiteWall = Lib.Solid(new Color(.93f, .92f, .89f), .7f, 0); pipeMat = Lib.Solid(new Color(.7f, .7f, .72f), .25f, 1); }
            shell = new GameObject("Shell").transform; shell.SetParent(transform, false); shell.localScale = new Vector3(-1, 1, 1);
            var S = shell;
            bodyT = BODIES[style.body] ?? BODY_ST; canT = CANOPIES[style.body] ?? CANOPY_ST; tailZ = bodyT[0][0]; noseZ = bodyT[^1][0];
            float tailY = (bodyT[0][2] + bodyT[0][3]) / 2;
            // body and caps
            var body = Loft(bodyT, 48, BODY_N[style.body], true, out bodyS);
            Part("Body", body.Item1, Lib.Paint, Vector3.zero); Part("Caps", body.Item2, Lib.Paint, Vector3.zero);
            // smoked canopy over the product-diagram internals
            var can = Loft(canT, 40, 2.6f, false, out _);
            canopyMat = new Material(Lib.GlassSmoke); Part("Canopy", can.Item1, canopyMat, Vector3.zero, shadows: false);
            Part("Board", Geo.Box(.8f, .02f, 2.0f), Lib.Board, new Vector3(0, .34f, -.28f));
            Part("Cell", Geo.RoundedBox(.5f, .14f, .7f, 3, .05f), Lib.CellWhite, new Vector3(0, .42f, 0));
            Part("Dot", Geo.Cylinder(.05f, .05f, .03f, 24), Lib.LedVolt, new Vector3(.15f, .5f, .2f), shadows: false);
            Part("Coil", Geo.Torus(.2f, .045f, 12, 40), Lib.Ink, new Vector3(0, .4f, -.86f), new Vector3(Mathf.PI / 2, 0, 0));
            Part("Arc", Geo.Torus(.28f, .011f, 6, 48, Mathf.PI * 1.3f), Lib.CarLed, new Vector3(0, .39f, -.86f), new Vector3(-Mathf.PI / 2, 0, .9f), shadows: false);
            // glyph light: one line along each shoulder, unbroken round the tail
            float gA = noseZ - .49f, gB = tailZ + .18f;
            var gp = new List<Vector3>(); for (int i = 0; i <= 26; i++) gp.Add(Surf(gA - i * ((gA - gB) / 26), .42f, .012f));
            float ty0 = gp[^1].y, tw0 = Mathf.Min(.53f, gp[^1].x * .92f);
            var gl = new List<Vector3>(gp) { new(tw0, ty0, tailZ + .06f), new(tw0 * .75f, ty0, tailZ - .016f), new(0, ty0, tailZ - .018f), new(-tw0 * .75f, ty0, tailZ - .016f), new(-tw0, ty0, tailZ + .06f) };
            for (int i = gp.Count - 1; i >= 0; i--) gl.Add(new Vector3(-gp[i].x, gp[i].y, gp[i].z));
            Part("Glyph", Geo.Tube(gl, 200, .013f, 6), Lib.TailLed, Vector3.zero, shadows: false);
            // nose: sensor visor, three lenses, light bar (the garage can swap the visor for other noses)
            float vz = noseZ - .32f, vy = TopAt(vz) - .02f;
            if (style.nose <= 2)
            {
                Part("Visor", Geo.RoundedBox(.46f, .1f, .3f, 3, .045f), Lib.Graphite, new Vector3(0, vy, vz), new Vector3(.2f, 0, 0));
                foreach (var (x, r) in new[] { (-.12f, .035f), (0f, .05f), (.11f, .025f) })
                {
                    var rot = new Vector3(Mathf.PI / 2 - 1.2f, 0, 0);
                    Part("Lens", Geo.Cylinder(r, r, .03f, 20), Lib.LensBlack, new Vector3(x, vy + .055f, noseZ - .25f), rot);
                    Part("LensRing", Geo.Torus(r + .006f, .004f, 6, 24), Lib.Alu, new Vector3(x, vy + .055f, noseZ - .25f), rot + new Vector3(Mathf.PI / 2, 0, 0));
                }
            }
            Part("Head", Geo.Box(.34f, .016f, .02f), Lib.CarLed, new Vector3(0, MidAt(noseZ - .04f) + .05f, noseZ - .04f), shadows: false);
            // tail: plate, X lights, nozzle with an iris
            float tx = Mathf.Min(.37f, bodyT[1][1] * .62f);
            Part("Plate", Geo.Circle(.27f, 40), Lib.Ink, new Vector3(0, tailY, tailZ - .005f), new Vector3(0, Mathf.PI, 0));
            foreach (var sx in new[] { -1f, 1f }) foreach (var r in new[] { .78f, -.78f }) Part("TailX", Geo.Box(.13f, .022f, .01f), Lib.TailX, new Vector3(sx * tx, tailY + .02f, tailZ + .06f), new Vector3(0, 0, r), shadows: false);
            Part("Nozzle", Geo.Cylinder(.2f, .23f, .2f, 40, true), Lib.Nozzle, new Vector3(0, tailY, tailZ - .09f), new Vector3(Mathf.PI / 2, 0, 0));
            Part("NozzleRing", Geo.Torus(.215f, .018f, 10, 40), Lib.Alu, new Vector3(0, tailY, tailZ - .19f));
            Part("Core", Geo.Circle(.17f, 32), Lib.Core, new Vector3(0, tailY, tailZ - .02f), new Vector3(0, Mathf.PI, 0), shadows: false);
            var petalMesh = Geo.Box(.13f, .006f, .07f);
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2;
                var piv = new GameObject("Petal").transform; piv.SetParent(S, false); piv.localPosition = new Vector3(Mathf.Cos(a) * .2f, tailY + Mathf.Sin(a) * .2f, tailZ - .15f); piv.localRotation = Geo.EulerXYZ(new Vector3(0, 0, a));
                var hinge = new GameObject("Hinge").transform; hinge.SetParent(piv, false);
                Geo.Obj("Leaf", hinge, petalMesh, Lib.Graphite, new Vector3(-.065f, 0, 0), new Vector3(.25f, 0, 0));
                petals.Add(hinge);
            }
            var plumeMesh = Geo.Cylinder(.5f, .5f, 1, 28, true, 0, Mathf.PI * 2, 40);
            plumeA = PlumeMat(.21f, 2.3f, 0, .62f); plumeB = PlumeMat(.09f, 1.25f, 4, 1.15f);
            foreach (var pm in new[] { plumeA, plumeB }) { var go = Part("Plume", plumeMesh, pm, new Vector3(0, tailY, tailZ - .18f), shadows: false); go.GetComponent<MeshRenderer>().receiveShadows = false; }
            // wheels
            var rod = Geo.Cylinder(1, 1, 1, 8);
            var hp = new List<Vector3>(); for (int i = 0; i <= 120; i++) { float t = i / 120f, a = t * 7 * Mathf.PI * 2; hp.Add(new Vector3(Mathf.Cos(a) * .05f, t - .5f, Mathf.Sin(a) * .05f)); }
            var helix = Geo.Tube(hp, 240, .011f, 5);
            var jsX = new[] { .82f, -.82f, .82f, -.82f }; var front = new[] { true, true, false, false };
            for (int wi = 0; wi < 4; wi++)
            {
                float s = Mathf.Sign(jsX[wi]); bool f = front[wi];
                float r = f ? WV.fr : WV.rr, tw = f ? WV.fw : WV.rw, fwid = f ? WV.fenWF : WV.fenWR;
                var w = new Wheel { front = f, s = s };
                w.steer = new GameObject("Wheel").transform; w.steer.SetParent(S, false);
                w.spin = new GameObject("Spin").transform; w.spin.SetParent(w.steer, false);
                WheelParts(w.spin, s, r, tw);
                Geo.Obj("Fender", w.steer, RotZ90(Geo.Cylinder(WV.fenR, WV.fenR, fwid, 40, true, .32f, 2.55f)), Lib.Trim, Vector3.zero);
                var fl = new List<Vector3>(); for (int i = 0; i <= 24; i++) { float th = .32f + i / 24f * 2.55f; fl.Add(new Vector3(s * (fwid / 2 + .004f), Mathf.Sin(th) * (WV.fenR - .03f), Mathf.Cos(th) * (WV.fenR - .03f))); }
                Geo.Obj("FenderLed", w.steer, Geo.Tube(fl, 48, .01f, 5), Lib.CarLed, Vector3.zero, default, false);
                // flight: a hover glow on both wheel faces, scaled to nothing unless the wheels are folded flat
                if (glowMat == null) { glowMat = new Material(Lib.Emissive) { name = "HoverGlow" }; glowMat.SetColor("_BaseColor", new Color(.55f, 1f, .85f)); glowMat.SetFloat("_Intensity", 2.2f); glowMat.SetFloat("_FarDim", 0); }
                w.glow = new GameObject("HoverGlow").transform; w.glow.SetParent(w.steer, false);
                foreach (var sd in new[] { 1f, -1f }) Geo.Obj("Disc", w.glow, Geo.Circle(r * .8f, 32), glowMat, new Vector3(sd * (tw / 2 + .03f), 0, 0), new Vector3(0, sd * Mathf.PI / 2, 0), false);
                w.glow.localScale = Vector3.zero;
                Geo.Obj("Stub", w.steer, Geo.Cylinder(.035f, .035f, .2f, 12), Lib.Alu, new Vector3(-s * (tw / 2 + .06f), 0, 0), new Vector3(0, 0, Mathf.PI / 2));
                w.la = Geo.Obj("ArmA", S, rod, Lib.Graphite, Vector3.zero).transform; w.lb = Geo.Obj("ArmB", S, rod, Lib.Graphite, Vector3.zero).transform; w.up = Geo.Obj("Link", S, rod, Lib.Graphite, Vector3.zero).transform;
                w.damp = Geo.Obj("Damper", S, rod, Lib.Alu, Vector3.zero).transform; w.sh = Geo.Obj("Shaft", S, rod, Lib.Ink, Vector3.zero).transform; w.spring = Geo.Obj("Spring", S, helix, Lib.Spring, Vector3.zero).transform;
                w.knuckle = Geo.Obj("Knuckle", S, Geo.Box(.05f, .3f, .09f), Lib.Graphite, Vector3.zero).transform;
                wheels.Add(w);
            }
            AddOns();
            // underglow: a soft additive pool of light laid on the ground under the car each frame
            glowUnder = new Material(Lib.Inlay) { name = "Underglow" }; glowUnder.SetFloat("_Mode", 2); glowUnder.SetFloat("_Intensity", 0);
            glowT = Geo.Obj("Underglow", transform.parent, QuadXZ(2.9f, 5.6f), glowUnder, Vector3.zero, default, false).transform;
            foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CarController.CarLayer;
            glowT.gameObject.layer = CarController.CarLayer;
            ApplyPaint();
        }

        // ---- body sampling for the parts that follow the loft ----
        float[] At(float[][] st, float z)
        {
            int i = 0; while (i < st.Length - 2 && st[i + 1][0] < z) i++;
            var a = st[i]; var b = st[i + 1]; float t = Mathf.Clamp01((z - a[0]) / (b[0] - a[0]));
            return new[] { z, Mathf.Lerp(a[1], b[1], t), Mathf.Lerp(a[2], b[2], t), Mathf.Lerp(a[3], b[3], t) };
        }
        float TopAt(float z) => At(bodyT, z)[2];
        float MidAt(float z) { var r = At(bodyT, z); return (r[2] + r[3]) / 2; }
        float BotAt(float z) => At(bodyT, z)[3];
        float WidthAt(float z) { var r = At(bodyT, z); return Mathf.Min(r[1], BodyLimit(z)); }
        float RoofAt(float z) { float y = TopAt(z); if (z > canT[0][0] && z < canT[^1][0]) y = Mathf.Max(y, At(canT, z)[2]); return y; }
        static Mesh QuadXZ(float w, float l)
        {
            var m = new Geo.M();
            m.v.AddRange(new[] { new Vector3(-w / 2, 0, -l / 2), new Vector3(w / 2, 0, -l / 2), new Vector3(w / 2, 0, l / 2), new Vector3(-w / 2, 0, l / 2) });
            for (int i = 0; i < 4; i++) m.n.Add(Vector3.up);
            m.uv.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            m.t.AddRange(new[] { 0, 2, 1, 0, 3, 2 }); var mesh = Geo.Finish(m); mesh.bounds = new Bounds(Vector3.zero, new Vector3(w, 1, l)); return mesh;
        }

        // ---- wheels: five rim designs and four tyres ----
        void WheelParts(Transform spin, float s, float r, float tw)
        {
            float ri = style.tyre == 3 ? r * .78f : r * .64f, fr = style.tyre == 3 ? r * .76f : r * .66f, face = s * (tw / 2 - .035f);
            var prof = TyreProfile(r, tw); if (style.tyre == 3) { prof[0] = new Vector2(ri, -tw / 2); prof[^1] = new Vector2(ri, tw / 2); }
            if (style.tyre == 1) prof = TyreProfile(r, tw, .11f);
            Geo.Obj("Tyre", spin, RotZ90(Geo.Lathe(prof, 56)), Lib.Tyre, Vector3.zero);
            if (style.tyre == 1) for (int k = 0; k < 22; k++) { float a = k / 22f * Mathf.PI * 2; Geo.Obj("Tread", spin, Geo.Box(tw * .86f, .03f, .07f), Lib.Tyre, new Vector3(0, Mathf.Cos(a), Mathf.Sin(a)) * (r - .005f), new Vector3(a + (k % 2) * .25f, 0, 0)); }
            if (style.tyre == 2) Geo.Obj("Whitewall", spin, Geo.Torus(r * .83f, .02f, 6, 40), whiteWall, new Vector3(s * (tw / 2 + .002f), 0, 0), new Vector3(0, Mathf.PI / 2, 0));
            Geo.Obj("Inner", spin, Geo.Circle(fr, 40), Lib.Graphite, new Vector3(-face, 0, 0), new Vector3(0, -s * Mathf.PI / 2, 0));
            var faceRot = new Vector3(0, s * Mathf.PI / 2, 0);
            switch (style.wheel)
            {
                case 0: // STOCK X (frozen)
                    Geo.Obj("Cover", spin, Geo.Circle(fr, 40), Lib.WheelFace, new Vector3(face, 0, 0), faceRot);
                    foreach (var rz in new[] { .785f, -.785f }) Geo.Obj("X", spin, Geo.Box(.012f, fr / .66f * .95f * (style.tyre == 3 ? .86f : 1), .05f), Lib.WheelCap, new Vector3(s * (tw / 2 - .025f), 0, 0), new Vector3(rz, 0, 0));
                    break;
                case 1: // TURBINE: a face disc with seven swept blades
                    Geo.Obj("Cover", spin, Geo.Circle(fr, 40), Lib.WheelFace, new Vector3(face, 0, 0), faceRot);
                    for (int k = 0; k < 7; k++) { float a = k / 7f * Mathf.PI * 2; Geo.Obj("Blade", spin, Geo.Box(.016f, fr * .62f, .045f), Lib.WheelCap, new Vector3(s * (tw / 2 - .025f), Mathf.Cos(a) * fr * .45f, Mathf.Sin(a) * fr * .45f), new Vector3(a + .45f, 0, 0)); }
                    break;
                case 2: // SPOKE: a slim rim and ten wire spokes over a dark well
                    Geo.Obj("Rim", spin, Geo.Torus(fr * .97f, .018f, 6, 40), Lib.WheelFace, new Vector3(face, 0, 0), faceRot);
                    for (int k = 0; k < 10; k++) { float a = k / 10f * Mathf.PI * 2; Geo.Obj("Spoke", spin, Geo.Box(.01f, fr * .95f, .012f), Lib.WheelFace, new Vector3(s * (tw / 2 - .03f), Mathf.Cos(a) * fr * .47f, Mathf.Sin(a) * fr * .47f), new Vector3(a, 0, 0)); }
                    break;
                case 3: // AERO DISC: flush disc with a hairline of light
                    Geo.Obj("Cover", spin, Geo.Circle(fr * 1.02f, 40), Lib.WheelFace, new Vector3(face + s * .006f, 0, 0), faceRot);
                    Geo.Obj("Line", spin, Geo.Torus(fr * .72f, .005f, 4, 48), Lib.CarLed, new Vector3(face + s * .009f, 0, 0), faceRot, false);
                    break;
                default: // FIVE: five broad spokes
                    Geo.Obj("Rim", spin, Geo.Torus(fr * .96f, .022f, 6, 40), Lib.WheelFace, new Vector3(face, 0, 0), faceRot);
                    for (int k = 0; k < 5; k++) { float a = k / 5f * Mathf.PI * 2; Geo.Obj("Spoke", spin, Geo.Box(.02f, fr * .9f, .085f), Lib.WheelFace, new Vector3(s * (tw / 2 - .03f), Mathf.Cos(a) * fr * .45f, Mathf.Sin(a) * fr * .45f), new Vector3(a, 0, 0)); }
                    break;
            }
            Geo.Obj("Hub", spin, Geo.Cylinder(.06f, .06f, .03f, 24), Lib.WheelCap, new Vector3(s * (tw / 2 - .015f), 0, 0), new Vector3(0, 0, Mathf.PI / 2));
        }

        // ---- add-ons: wing, roof, nose, sides ----
        void AddOns()
        {
            var S = shell;
            // WING
            float wz = tailZ + .3f, wt = TopAt(wz), ww = WidthAt(wz);
            switch (style.wing)
            {
                case 1: Part("Ducktail", Geo.RoundedBox(ww * 1.55f, .035f, .26f, 2, .015f), Lib.Paint, new Vector3(0, TopAt(tailZ + .16f) + .025f, tailZ + .16f), new Vector3(-.28f, 0, 0)); break;
                case 2:
                    // a low, wide wing on short raked struts
                    Part("Wing", Geo.RoundedBox(1.5f, .028f, .32f, 2, .013f), Lib.Graphite, new Vector3(0, wt + .27f, wz - .04f), new Vector3(-.1f, 0, 0));
                    Part("WingLed", Geo.Box(1.38f, .01f, .012f), Lib.CarLed, new Vector3(0, wt + .262f, wz - .2f), default, false);
                    foreach (var sx in new[] { -1f, 1f }) { Part("Strut", Geo.Box(.028f, .27f, .07f), Lib.Graphite, new Vector3(sx * .36f, wt + .13f, wz + .03f), new Vector3(.32f, 0, 0)); Part("Endplate", Geo.RoundedBox(.02f, .13f, .34f, 2, .008f), Lib.Paint, new Vector3(sx * .75f, wt + .25f, wz - .04f)); }
                    break;
                case 3:
                    foreach (var sx in new[] { -1f, 1f }) { var fz = tailZ + .5f; Part("Fin", Geo.RoundedBox(.022f, .34f, .5f, 2, .01f), Lib.Paint, new Vector3(sx * Mathf.Min(.3f, WidthAt(fz) * .55f), TopAt(fz) + .14f, fz), new Vector3(.42f, 0, 0)); Part("FinLed", Geo.Box(.024f, .3f, .012f), Lib.CarLed, new Vector3(sx * Mathf.Min(.3f, WidthAt(fz) * .55f), TopAt(fz) + .16f, fz - .25f), new Vector3(.42f, 0, 0), false); }
                    break;
                case 4:
                    { var hz = tailZ + .55f; float hy = TopAt(hz) - .02f, hr = Mathf.Min(.66f, WidthAt(hz) * .95f);
                      Part("Halo", Geo.Torus(hr, .028f, 8, 40, Mathf.PI), Lib.Alu, new Vector3(0, hy, hz));
                      Part("HaloLed", Geo.Torus(hr - .03f, .008f, 4, 40, Mathf.PI), Lib.CarLed, new Vector3(0, hy, hz), default, false); }
                    break;
            }
            // ROOF
            float rz = -.35f, ry = RoofAt(rz);
            switch (style.roof)
            {
                case 1:
                    { float z = Mathf.Clamp(canT[^1][0] - .55f, -.4f, .6f), y = RoofAt(z);
                      Part("Bar", Geo.RoundedBox(.92f, .06f, .1f, 2, .02f), Lib.Graphite, new Vector3(0, y + .07f, z));
                      Part("BarLed", Geo.Box(.84f, .032f, .012f), Lib.CarLed, new Vector3(0, y + .07f, z + .052f), default, false);
                      foreach (var sx in new[] { -1f, 1f }) Part("Mount", Geo.Box(.03f, .06f, .05f), Lib.Graphite, new Vector3(sx * .36f, y + .02f, z)); }
                    break;
                case 2:
                    foreach (var sx in new[] { -1f, 1f }) Part("Rail", Geo.Box(.03f, .03f, 1.3f), Lib.Alu, new Vector3(sx * .32f, ry + .12f, rz));
                    foreach (var bz in new[] { -.85f, -.35f, .15f }) Part("Cross", Geo.Box(.68f, .02f, .03f), Lib.Alu, new Vector3(0, ry + .13f, rz + bz + .35f));
                    foreach (var sx in new[] { -1f, 1f }) foreach (var bz in new[] { -.55f, .5f }) Part("Foot", Geo.Box(.03f, .12f, .03f), Lib.Graphite, new Vector3(sx * .32f, ry + .06f, rz + bz));
                    Part("Crate", Geo.RoundedBox(.5f, .28f, .56f, 2, .02f), crateMat, new Vector3(-.04f, ry + .28f, rz - .1f), new Vector3(0, .06f, 0));
                    Part("Strap", Geo.Box(.52f, .3f, .03f), Lib.Ink, new Vector3(-.04f, ry + .28f, rz - .1f), new Vector3(0, .06f, 0));
                    Part("Parcel", Geo.RoundedBox(.3f, .16f, .26f, 2, .015f), Lib.CellWhite, new Vector3(.12f, ry + .22f, rz + .38f), new Vector3(0, -.2f, 0));
                    break;
                case 3:
                    { float mz = tailZ + .75f, my = RoofAt(mz), mx = .26f;
                      Part("Mast", Geo.Cylinder(.012f, .016f, .62f, 8), Lib.Graphite, new Vector3(mx, my + .31f, mz));
                      Part("Arm", Geo.Box(.26f, .014f, .014f), Lib.Graphite, new Vector3(mx - .12f, my + .6f, mz));
                      Part("Cord", Geo.Box(.006f, .1f, .006f), Lib.Ink, new Vector3(mx - .23f, my + .55f, mz));
                      Part("Lantern", Geo.RoundedBox(.09f, .13f, .09f, 2, .02f), Lib.LedWarm, new Vector3(mx - .23f, my + .44f, mz), default, false);
                      Part("Cap", Geo.Cylinder(.02f, .07f, .03f, 12), Lib.Graphite, new Vector3(mx - .23f, my + .52f, mz)); }
                    break;
                case 4:
                    { float gz = -.45f, gy = RoofAt(gz);
                      Part("Tray", Geo.RoundedBox(.62f, .07f, .86f, 2, .02f), Lib.Graphite, new Vector3(0, gy + .06f, gz));
                      var rnd = new System.Random(11);
                      for (int k = 0; k < 9; k++)
                      {
                          var p = new Vector3(((float)rnd.NextDouble() - .5f) * .5f, gy + .1f, gz + ((float)rnd.NextDouble() - .5f) * .72f); float sc = .18f + (float)rnd.NextDouble() * .14f;
                          var mat = k % 4 == 0 ? Lib.Blossom : Lib.Leaves;
                          for (int q = 0; q < 3; q++) Part("Leaf", Geo.Box(sc, sc, .002f), mat, p + Vector3.up * sc * .45f, new Vector3(0, q * Mathf.PI / 3 + k, 0), false);
                      }
                      Part("Trail", Geo.Box(.004f, .26f, .2f), Lib.Leaves, new Vector3(-.31f, gy - .06f, gz + .1f), default, false); }
                    break;
                case 5:
                    { float pz = -.9f, py = RoofAt(pz);
                      var dome = new List<Vector2>(); for (int k = 0; k <= 10; k++) { float a = k / 10f * Mathf.PI / 2; dome.Add(new Vector2(Mathf.Cos(a) * .3f + .0001f, Mathf.Sin(a) * .24f)); }
                      Part("Pod", Geo.Lathe(dome, 32), canopyMat, new Vector3(0, py - .01f, pz), default, false);
                      Part("PodRing", Geo.Torus(.3f, .012f, 6, 40), Lib.CarLed, new Vector3(0, py, pz), new Vector3(Mathf.PI / 2, 0, 0), false);
                      Part("PodCore", Geo.RoundedBox(.16f, .1f, .16f, 2, .03f), Lib.CellWhite, new Vector3(0, py + .05f, pz)); }
                    break;
            }
            // NOSE
            float nz = noseZ - .14f, nb = BotAt(nz), nw = WidthAt(nz);
            switch (style.nose)
            {
                case 1:
                    Part("Splitter", Geo.RoundedBox(Mathf.Max(1.1f, nw * 2.2f), .022f, .3f, 2, .01f), Lib.Graphite, new Vector3(0, nb + .02f, nz + .02f));
                    Part("SplitLed", Geo.Box(Mathf.Max(1f, nw * 2f), .008f, .01f), Lib.CarLed, new Vector3(0, nb + .02f, nz + .17f), default, false);
                    break;
                case 2:
                    {
                        float bz = noseZ + .1f, top = MidAt(noseZ) + .14f, low = nb + .02f;
                        var bar = new List<Vector3> { new(-.5f, low, bz - .2f), new(-.48f, top, bz - .05f), new(0, top + .03f, bz), new(.48f, top, bz - .05f), new(.5f, low, bz - .2f) };
                        Part("BullBar", Geo.Tube(bar, 40, .025f, 8), Lib.Alu, Vector3.zero);
                        Part("BullCross", Geo.Tube(new List<Vector3> { new(-.49f, low + .1f, bz - .14f), new(0, low + .12f, bz + .02f), new(.49f, low + .1f, bz - .14f) }, 20, .018f, 6), Lib.Alu, Vector3.zero);
                    }
                    break;
                case 3:
                    // twin headlight pods on the hood, tilted to look down the road
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        float lz = noseZ - .55f, lx = sx * Mathf.Min(.3f, WidthAt(lz) * .5f), ly = TopAt(lz) + .045f;
                        Part("Lamp", Geo.Cylinder(.075f, .085f, .12f, 24), Lib.Graphite, new Vector3(lx, ly, lz), new Vector3(Mathf.PI / 2 - .25f, 0, 0));
                        Part("LampFace", Geo.Circle(.066f, 24), Lib.CarLed, new Vector3(lx, ly + .015f, lz + .062f), new Vector3(-.25f, 0, 0), false);
                    }
                    break;
            }
            // SIDES
            if (style.side > 0)
                foreach (var sx in new[] { -1f, 1f })
                {
                    float z0 = WV.rz + WV.rearZ + .05f, z1 = WV.fz - WV.frontZ - .05f, zc = (z0 + z1) / 2, len = z1 - z0, sw = WidthAt(zc), sb = BotAt(zc);
                    switch (style.side)
                    {
                        case 1: Part("Skirt", Geo.RoundedBox(.05f, .09f, len, 2, .02f), Lib.Trim, new Vector3(sx * (sw - .01f), sb + .05f, zc)); break;
                        case 2:
                            {
                                var pts = new List<Vector3>(); for (int k = 0; k <= 8; k++) { float z = Mathf.Lerp(z1 + .1f, tailZ + .1f, k / 8f); pts.Add(new Vector3(sx * (Mathf.Max(WidthAt(z), .4f) + .05f), BotAt(z) + .09f, z)); }
                                Part("Pipe", Geo.Tube(pts, 48, .035f, 8), pipeMat, Vector3.zero);
                                Part("PipeTip", Geo.Cylinder(.045f, .045f, .08f, 16, true), pipeMat, pts[^1] + new Vector3(0, 0, -.02f), new Vector3(Mathf.PI / 2, 0, 0));
                                Part("PipeIn", Geo.Circle(.035f, 16), Lib.Ink, pts[^1] + new Vector3(0, 0, -.055f), new Vector3(0, Mathf.PI, 0), false);
                            }
                            break;
                        case 3: Part("GlowLine", Geo.Box(.012f, .014f, len * .92f), Lib.CarLed, new Vector3(sx * (sw + .004f), sb + .07f, zc), default, false); break;
                        case 4:
                            foreach (var k in new[] { 0, 1, 2 }) Part("Scoop", Geo.RoundedBox(.05f, .05f, .22f, 2, .015f), Lib.Graphite, new Vector3(sx * (sw - .005f), MidAt(zc) - .02f + k * .075f, zc + .25f - k * .02f), new Vector3(0, sx * .15f, 0));
                            break;
                    }
                }
        }

        /// <summary>Paint, finish, rims, canopy tint, LEDs, underglow and plume for the current style (no rebuild).</summary>
        public void ApplyPaint()
        {
            var st = style;
            if (st.factory >= 0) ApplyLivery(st.factory);
            else
            {
                livery = -1; Lib.Paint.SetTexture("_BaseMap", LiveryPainter.Compose(st)); var rm = st.FinishRM;
                Lib.Paint.SetFloat("_Rough", rm.x); Lib.Paint.SetFloat("_Metal", rm.y);
                var trim = Color.Lerp(st.Paint, Color.black, .12f); Lib.Trim.SetColor("_BaseColor", trim); Lib.Trim.SetFloat("_Rough", rm.x); Lib.Trim.SetFloat("_Metal", rm.y);
                Lib.WheelFace.SetColor("_BaseColor", st.RimColor); Lib.WheelCap.SetColor("_BaseColor", st.rim == 1 ? new Color(.85f, .85f, .82f) : new Color(.09f, .094f, .102f)); Lib.Tyre.SetColor("_BaseColor", new Color(.086f, .086f, .09f));
                var c = st.CanopyColor; canopyMat.SetColor("_BaseColor", c);
            }
            if (st.factory >= 0) { Lib.Paint.SetFloat("_Metal", 0); if (st.rim > 0) Lib.WheelFace.SetColor("_BaseColor", st.RimColor); if (st.canopy > 0) canopyMat.SetColor("_BaseColor", st.CanopyColor); }
            ApplyPlume(st.plume);
            ledC = CarStyle.LEDS[st.led].c;
            var g = CarStyle.GLOWS[st.glow].c; glowA = st.glow > 0 ? 1 : 0; if (glowUnder != null) glowUnder.SetColor("_BaseColor", g);
        }
        Color ledC = Color.white;

        GameObject Part(string n, Mesh m, Material mat, Vector3 pos, Vector3 rot = default, bool shadows = true) => Geo.Obj(n, shell, m, mat, pos, rot, shadows);

        static Mesh RotZ90(Mesh mesh)
        {   // three's geometry.rotateZ(π/2): (x, y, z) → (−y, x, z)
            var v = mesh.vertices; var n = mesh.normals;
            for (int i = 0; i < v.Length; i++) { v[i] = new Vector3(-v[i].y, v[i].x, v[i].z); n[i] = new Vector3(-n[i].y, n[i].x, n[i].z); }
            mesh.vertices = v; mesh.normals = n; mesh.RecalculateTangents(); mesh.RecalculateBounds(); return mesh;
        }
        static List<Vector2> TyreProfile(float r, float w, float k = .075f)
        {
            float ri = r * .64f, h = w / 2; var P = new List<Vector2> { new(ri, -h) };
            for (int i = 0; i <= 6; i++) { float a = -Mathf.PI / 2 + i / 6f * Mathf.PI / 2; P.Add(new Vector2(r - k + Mathf.Cos(a) * k, -h + k + Mathf.Sin(a) * k)); }
            for (int i = 0; i <= 6; i++) { float a = i / 6f * Mathf.PI / 2; P.Add(new Vector2(r - k + Mathf.Cos(a) * k, h - k + Mathf.Sin(a) * k)); }
            P.Add(new Vector2(ri, h)); return P;
        }
        static Material PlumeMat(float rad, float len, float n, float inten)
        {
            var m = new Material(Lib.Plume) { renderQueue = 3010 };
            m.SetFloat("_Rad", rad); m.SetFloat("_Len", len); m.SetFloat("_N", n); m.SetFloat("_I", inten); m.SetFloat("_On", 0); return m;
        }

        // ---- the superellipse loft (frozen) ----
        (Mesh, Mesh) Loft(float[][] st, int seg, float n, bool limit, out List<float[]> S)
        {
            S = new List<float[]>(); const int K = 6;
            static float Cr(float a, float b, float c, float d, float t) => .5f * (2 * b + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (-a + 3 * b - 3 * c + d) * t * t * t);
            for (int i = 0; i < st.Length - 1; i++) for (int k = 0; k < (i == st.Length - 2 ? K + 1 : K); k++)
            {
                float t = k / (float)K; var a = st[Mathf.Max(0, i - 1)]; var b = st[i]; var c = st[i + 1]; var d = st[Mathf.Min(st.Length - 1, i + 2)];
                var r = new float[4]; for (int j = 0; j < 4; j++) r[j] = Cr(a[j], b[j], c[j], d[j], t);
                if (limit) r[1] = Mathf.Min(r[1], BodyLimit(r[0])); S.Add(r);
            }
            float z0 = S[0][0], z1 = S[^1][0], e = 2 / n;
            Vector3 Ring(float[] r, int j) { float th = -Mathf.PI / 2 + j / (float)seg * Mathf.PI * 2, c = Mathf.Cos(th), s = Mathf.Sin(th), m = (r[2] + r[3]) / 2, h = (r[2] - r[3]) / 2; return new Vector3(r[1] * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e), m + h * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e), r[0]); }
            var pos = new List<Vector3>(); var uv = new List<Vector2>(); var idx = new List<int>();
            foreach (var r in S) for (int j = 0; j < seg; j++) { pos.Add(Ring(r, j)); uv.Add(new Vector2((r[0] - z0) / (z1 - z0), j / (float)seg)); }
            for (int i = 0; i < S.Count - 1; i++) for (int j = 0; j < seg; j++) { int a = i * seg + j, b = i * seg + (j + 1) % seg, c = (i + 1) * seg + j, d = (i + 1) * seg + (j + 1) % seg; idx.AddRange(new[] { a, b, c, b, d, c }); }
            var g = MakeMesh(pos, uv, idx);
            var cp = new List<Vector3>(); var cu = new List<Vector2>(); var ci = new List<int>();
            foreach (var (ri, dir) in new[] { (0, -1), (S.Count - 1, 1) })
            {
                int bse = cp.Count; var r = S[ri]; cp.Add(new Vector3(0, (r[2] + r[3]) / 2, r[0])); cu.Add(new Vector2(ri > 0 ? 1 : 0, .5f));
                for (int j = 0; j < seg; j++) { cp.Add(Ring(r, j)); cu.Add(new Vector2(ri > 0 ? 1 : 0, j / (float)seg)); }
                for (int j = 0; j < seg; j++) { int a = bse + 1 + j, b = bse + 1 + (j + 1) % seg; if (dir > 0) ci.AddRange(new[] { bse, a, b }); else ci.AddRange(new[] { bse, b, a }); }
            }
            return (g, MakeMesh(cp, cu, ci));
        }
        static Mesh MakeMesh(List<Vector3> v, List<Vector2> uv, List<int> t)
        {
            var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            var c = new Color[v.Count]; for (int i = 0; i < c.Length; i++) c[i] = Color.white; m.colors = c;
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
        Vector3 Surf(float z, float th, float o)
        {
            var S = bodyS; int i = 0; while (i < S.Count - 2 && S[i + 1][0] < z) i++;
            var a = S[i]; var b = S[i + 1]; float t = Mathf.Clamp01((z - a[0]) / (b[0] - a[0]));
            float w = Mathf.Lerp(a[1], b[1], t) + o, tp = Mathf.Lerp(a[2], b[2], t), bt = Mathf.Lerp(a[3], b[3], t), e = 2 / 3.1f, c = Mathf.Cos(th), s = Mathf.Sin(th), m = (tp + bt) / 2, h = (tp - bt) / 2 + o;
            return new Vector3(w * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e), m + h * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e), z);
        }

        /// <summary>The numerical proof from v0.8: sweep full lock and travel, sample tyre + fender, compare to the clamped loft. Must stay &gt; 0.</summary>
        public float ClearanceCheck()
        {
            float worst = 9;
            foreach (bool front in new[] { true, false }) for (int si = 0; si <= 8; si++) for (int yi = 0; yi <= 6; yi++)
            {
                float a = front ? -WV.steerMax + si / 8f * 2 * WV.steerMax : 0, cy = Mathf.Lerp(WV.cyMin, WV.cyMax, yi / 6f), cx = front ? WV.fx : WV.rx, cz = front ? WV.fz : WV.rz, fw = front ? WV.fenWF : WV.fenWR;
                for (int k = 0; k < 48; k++) foreach (var u in new[] { -fw / 2, 0, fw / 2 }) foreach (var rr in new[] { front ? WV.fr : WV.rr, WV.fenR })
                {
                    float th = k / 48f * Mathf.PI * 2, lx = u, lz = Mathf.Cos(th) * rr;
                    float x = cx + lx * Mathf.Cos(a) + lz * Mathf.Sin(a), z = cz - lx * Mathf.Sin(a) + lz * Mathf.Cos(a);
                    var S = bodyS; if (z < S[0][0] || z > S[^1][0]) continue;
                    int i = 0; while (i < S.Count - 2 && S[i + 1][0] < z) i++;
                    float t = (z - S[i][0]) / (S[i + 1][0] - S[i][0]);
                    float bw = Mathf.Max(Mathf.Lerp(S[i][1], S[i + 1][1], t), Mathf.Max(S[i][1], S[i + 1][1])); worst = Mathf.Min(worst, x - bw);
                }
            }
            return worst;
        }

        public void ApplyLivery(int i)
        {
            livery = i; var L = LIVERIES[i];
            Lib.Paint.SetTexture("_BaseMap", Lib.Tex("livery" + i + "_a")); Lib.Paint.SetFloat("_Rough", L.rough);
            Lib.Trim.SetColor("_BaseColor", L.trim); Lib.Trim.SetFloat("_Rough", L.rough); Lib.Trim.SetFloat("_Metal", 0);
            Lib.WheelFace.SetColor("_BaseColor", L.face); Lib.WheelCap.SetColor("_BaseColor", L.cap); Lib.Tyre.SetColor("_BaseColor", L.tyre);
            var c = L.canopy; c.a = L.canopyA; canopyMat.SetColor("_BaseColor", c);
        }
        public void ApplyPlume(int i) { plume = i; var p = PLUMES[i]; foreach (var m in new[] { plumeA, plumeB }) { m.SetVector("_Core", p.core); m.SetVector("_Sheath", p.sheath); } }

        // ---- per-frame pose (carVisual port) ----
        static void Aim(Transform m, Vector3 a, Vector3 b, float rad)
        {
            var d = b - a; float L = d.magnitude; if (L < 1e-5f) return;
            m.localPosition = a + d * .5f; m.localRotation = Quaternion.FromToRotation(Vector3.up, d / L); m.localScale = new Vector3(rad, L, rad);
        }
        static void AimSpring(Transform m, Vector3 a, Vector3 b) { var d = b - a; float L = d.magnitude; if (L < 1e-5f) return; m.localPosition = a + d * .5f; m.localRotation = Quaternion.FromToRotation(Vector3.up, d / L); m.localScale = new Vector3(1, L, 1); }

        /// <param name="hubY">visual hub height per wheel (shell space, before clamping)</param>
        public void Pose(float[] hubY, float[] spin, float steer, bool boosting, bool braking, float dt, bool flight = false)
        {
            // flight form: the wheels fold flat into hover pods (tucked in and up), glow underneath; the LEDs cool to a mint tint
            fold = Mathf.MoveTowards(fold, flight ? 1 : 0, dt * (flight ? 3.2f : 5f)); float fe = fold * fold * (3 - 2 * fold);
            for (int i = 0; i < 4; i++)
            {
                var w = wheels[i]; float s = w.s, tw = w.front ? WV.fw : WV.rw;
                float cy = Mathf.Clamp(hubY[i], WV.cyMin, WV.cyMax), cx = s * (w.front ? WV.fx : WV.rx), cz = w.front ? WV.fz : WV.rz;
                float kx = s * (Mathf.Abs(cx) - (tw / 2 + .09f)), bi = s * (w.front ? .36f : .55f);
                w.steer.localPosition = new Vector3(cx - s * .1f * fe, Mathf.Lerp(cy, WV.cyMax + .04f, fe), cz);
                // inside the mirrored shell a +y rotation turns toward the car's left, so right steer is negative here
                w.steer.localRotation = Geo.EulerXYZ(new Vector3(0, w.front ? -Mathf.Clamp(steer, -WV.steerMax, WV.steerMax) * (1 - fe) : 0, 0)) * Quaternion.AngleAxis(-s * 90 * fe, Vector3.forward);
                w.glow.localScale = Vector3.one * (fe < .02f ? 0 : fe);
                w.spin.localRotation = Geo.EulerXYZ(new Vector3(spin[i], 0, 0));
                var K = new Vector3(kx, cy - .1f, cz);
                Aim(w.la, new Vector3(bi, -.22f, cz + .24f), K, .022f); Aim(w.lb, new Vector3(bi, -.22f, cz - .24f), K, .022f);
                Aim(w.up, new Vector3(bi, 0, cz), new Vector3(kx, cy + .12f, cz), .018f);
                var top = new Vector3(bi - s * .02f, .12f, cz - .06f); var bot = new Vector3(Mathf.Lerp(bi, kx, .7f), Mathf.Lerp(-.22f, cy - .1f, .7f), cz);
                Aim(w.damp, top, Vector3.Lerp(top, bot, .55f), .032f); Aim(w.sh, Vector3.Lerp(top, bot, .5f), bot, .013f); AimSpring(w.spring, top, bot);
                w.knuckle.localPosition = K + new Vector3(0, .1f, 0);
            }
            // rocket: ignition eases in, the iris opens, the nozzle heats and cools slowly
            var bs = PLUMES[plume];
            heat = Mathf.Clamp01(heat + (boosting ? dt * 1.4f : -dt * .3f));
            on = Mathf.Lerp(on, boosting ? 1 : 0, 1 - Mathf.Exp(-dt * (boosting ? 12 : 8)));
            plumeA.SetFloat("_On", on); plumeB.SetFloat("_On", on);
            foreach (var h in petals) h.localRotation = Geo.EulerXYZ(new Vector3(0, -1.2f * on, 0));
            var core = (Vector3)bs.core * on * .32f + (Vector3)bs.sheath * heat * .25f + new Vector3(.06f, .06f, .065f);
            // HDR values are linear: hand SetColor their gamma form so Unity's gamma→linear conversion lands back on them
            Lib.Core.SetColor("_BaseColor", new Color(core.x, core.y, core.z).gamma); Lib.Core.SetFloat("_Intensity", 1);
            Lib.Nozzle.SetColor("_EmissionColor", (new Color(bs.sheath.x, bs.sheath.y, bs.sheath.z) * heat * .07f).gamma);
            Lib.TailLed.SetFloat("_Intensity", 3f * (braking ? 1.4f : .55f));
            Lib.CarLed.SetColor("_BaseColor", Color.Lerp(ledC, new Color(.6f, 1f, .88f), fe));
            // underglow: find the ground under the car, lay the pool of light on it, fade it out with height
            if (glowT != null)
            {
                float k = 0;
                if (glowA > 0 && Physics.Raycast(transform.position + Vector3.up * .5f, Vector3.down, out var gh, 4f, ~(1 << CarController.CarLayer), QueryTriggerInteraction.Ignore))
                {
                    k = Mathf.Clamp01(1 - (gh.distance - 1.1f) / 1.6f);
                    var f = Vector3.ProjectOnPlane(transform.forward, gh.normal); if (f.sqrMagnitude < .01f) f = Vector3.forward;
                    glowT.SetPositionAndRotation(gh.point + gh.normal * .04f, Quaternion.LookRotation(f.normalized, gh.normal));
                }
                glowUnder.SetFloat("_Intensity", k * 1.3f); glowT.gameObject.SetActive(k > .01f);
            }
            if (glowMat != null) glowMat.SetFloat("_Intensity", 1.4f + .9f * Mathf.Sin(Time.time * 7) * .25f + (boosting ? 1 : 0));
            Lib.TailX.SetColor("_BaseColor", (braking ? new Color(3f, .3f, .3f) : new Color(.9f, .08f, .08f)).gamma);
        }
        public float PlumeOn => on;
    }
}
