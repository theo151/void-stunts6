using UnityEngine;

namespace VoidStunts
{
    /// <summary>
    /// The garage: everything about how your car looks, saved as one short string (Settings.style).
    /// The stock VS-02 (factory body, stock wheels, no add-ons, a factory livery) is exactly the frozen v0.8 design;
    /// every other choice is an alternative part built on the same chassis, so physics and handling never change.
    /// </summary>
    [System.Serializable]
    public class CarStyle
    {
        // shape
        public int body, wheel, tyre, wing, roof, nose, side;
        // paint: factory ≥ 0 uses a factory livery texture; −1 composes paint + accent + pattern over the VS-02 panel lines
        public int factory, paint, accent, finish, pattern, rim, canopy;
        // light
        public int glow, plume, led;

        public static CarStyle Stock() => new CarStyle { factory = 0, paint = 0, accent = 2, finish = 1, rim = 0, canopy = 0, glow = 0, plume = 0, led = 0 };
        public CarStyle Copy() => (CarStyle)MemberwiseClone();

        // ------------------------------------------------------------------ catalogue
        public static readonly string[] BODIES = { "VS-02", "SHARD", "MOCHI", "HAULER", "NEEDLE" };
        public static readonly string[] BODY_SUB = { "THE FROZEN ORIGINAL", "LOW WEDGE · LONG NOSE", "SHORT · ROUND · FRIENDLY", "TALL BOXY COURIER CAB", "NARROW CIGAR · OPEN WHEELS" };
        public static readonly string[] WHEELS = { "STOCK X", "TURBINE", "SPOKE", "AERO DISC", "FIVE" };
        public static readonly string[] TYRES = { "SLICK", "CHUNKY", "WHITEWALL", "LOW PROFILE" };
        public static readonly string[] WINGS = { "NONE", "DUCKTAIL", "HIGH WING", "TWIN FINS", "HALO" };
        public static readonly string[] ROOFS = { "NONE", "LIGHT BAR", "CARGO RACK", "LANTERN MAST", "VINE GARDEN", "SKY POD" };
        public static readonly string[] NOSES = { "SENSOR VISOR", "SPLITTER", "BULL BAR", "TWIN LAMPS", "CLEAN" };
        public static readonly string[] SIDES = { "NONE", "SKIRTS", "SIDE PIPES", "GLOW LINES", "SCOOPS" };
        public static readonly string[] PATTERNS = { "CLEAN", "TWO-TONE", "TWIN STRIPE", "SWOOSH", "ROUNDEL", "PETALS", "FADE", "CHECKER" };
        public static readonly string[] FINISHES = { "MATTE", "SATIN", "GLOSS", "METALLIC", "PEARL", "CHROME" };
        static readonly Vector2[] FINISH_RM = { new(.86f, 0), new(.55f, .08f), new(.24f, .04f), new(.32f, .78f), new(.18f, .38f), new(.06f, 1f) };
        public static readonly string[] CANOPIES = { "SMOKE", "CLEAR", "ROSE", "AMBER", "MIRROR" };
        static readonly Color[] CANOPY_C = { new(.85f, .9f, .92f, .22f), new(.95f, .97f, .98f, .1f), new(1f, .7f, .8f, .3f), new(1f, .75f, .45f, .32f), new(.6f, .62f, .66f, .62f) };

        public static readonly (string name, Color c)[] PAINTS = {
            ("CHALK", Hex("#eeece6")), ("INK", Hex("#1c1d20")), ("EMBER", Hex("#e9738f")), ("DUSK TEAL", Hex("#2f5d62")), ("MOSS", Hex("#5e6e45")), ("SAFFRON", Hex("#e8a33d")),
            ("PLUM", Hex("#5b3a5e")), ("SKY", Hex("#9db9c9")), ("COPPER", Hex("#b5653d")), ("VOLT", Hex("#d4ff00")), ("BLOSSOM", Hex("#f3b6c8")), ("SLATE", Hex("#4a4f57")),
            ("SIGNAL", Hex("#e3262c")), ("SAGE", Hex("#a9b8a0")), ("SAND", Hex("#d8c7a6")), ("NIGHT", Hex("#262a40")) };
        public static readonly (string name, Color c)[] RIMS = { ("CHALK", Hex("#eeeee9")), ("GRAPHITE", Hex("#2a2b2e")), ("SILVER", Hex("#c9cbcf")), ("COPPER", Hex("#b8703f")), ("PAINT", Color.clear), ("ACCENT", Color.clear) };
        public static readonly (string name, Color c)[] GLOWS = { ("OFF", Color.black), ("EMBER", new Color(1f, .45f, .3f)), ("ROSE", new Color(1f, .4f, .7f)), ("VOLT", new Color(.75f, 1f, .1f)), ("TEAL", new Color(.25f, 1f, .85f)), ("ICE", new Color(.6f, .8f, 1f)) };
        public static readonly (string name, Color c)[] LEDS = { ("WHITE", Color.white), ("WARM", new Color(1f, .78f, .55f)), ("ROSE", new Color(1f, .62f, .78f)), ("VOLT", new Color(.85f, 1f, .4f)), ("TEAL", new Color(.55f, 1f, .92f)) };

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        public Color Paint => PAINTS[Mathf.Clamp(paint, 0, PAINTS.Length - 1)].c;
        public Color Accent => PAINTS[Mathf.Clamp(accent, 0, PAINTS.Length - 1)].c;
        public Vector2 FinishRM => FINISH_RM[Mathf.Clamp(finish, 0, FINISH_RM.Length - 1)];
        public Color CanopyColor => CANOPY_C[Mathf.Clamp(canopy, 0, CANOPY_C.Length - 1)];
        public Color RimColor { get { int i = Mathf.Clamp(rim, 0, RIMS.Length - 1); return i == 4 ? Paint : i == 5 ? Accent : RIMS[i].c; } }

        /// <summary>A shape-level signature: when it changes the car is rebuilt, otherwise only materials are touched.</summary>
        public string ShapeKey => $"{body}.{wheel}.{tyre}.{wing}.{roof}.{nose}.{side}";

        // ------------------------------------------------------------------ save / load
        public override string ToString() => string.Join(",", new[] { body, wheel, tyre, wing, roof, nose, side, factory, paint, accent, finish, pattern, rim, canopy, glow, plume, led });
        public static CarStyle Parse(string s, int legacyLivery = 0, int legacyPlume = 0)
        {
            var st = Stock(); st.factory = Mathf.Clamp(legacyLivery, 0, CarVisual.LIVERIES.Length - 1); st.plume = Mathf.Clamp(legacyPlume, 0, CarVisual.PLUMES.Length - 1);
            if (string.IsNullOrEmpty(s)) return st;
            var p = s.Split(','); int I(int k, int d) => k < p.Length && int.TryParse(p[k], out var v) ? v : d;
            st.body = I(0, 0); st.wheel = I(1, 0); st.tyre = I(2, 0); st.wing = I(3, 0); st.roof = I(4, 0); st.nose = I(5, 0); st.side = I(6, 0);
            st.factory = I(7, 0); st.paint = I(8, 0); st.accent = I(9, 2); st.finish = I(10, 1); st.pattern = I(11, 0); st.rim = I(12, 0); st.canopy = I(13, 0);
            st.glow = I(14, 0); st.plume = I(15, 0); st.led = I(16, 0);
            st.Clamp(); return st;
        }
        public void Clamp()
        {
            body = Mathf.Clamp(body, 0, BODIES.Length - 1); wheel = Mathf.Clamp(wheel, 0, WHEELS.Length - 1); tyre = Mathf.Clamp(tyre, 0, TYRES.Length - 1);
            wing = Mathf.Clamp(wing, 0, WINGS.Length - 1); roof = Mathf.Clamp(roof, 0, ROOFS.Length - 1); nose = Mathf.Clamp(nose, 0, NOSES.Length - 1); side = Mathf.Clamp(side, 0, SIDES.Length - 1);
            factory = Mathf.Clamp(factory, -1, CarVisual.LIVERIES.Length - 1); paint = Mathf.Clamp(paint, 0, PAINTS.Length - 1); accent = Mathf.Clamp(accent, 0, PAINTS.Length - 1);
            finish = Mathf.Clamp(finish, 0, FINISHES.Length - 1); pattern = Mathf.Clamp(pattern, 0, PATTERNS.Length - 1); rim = Mathf.Clamp(rim, 0, RIMS.Length - 1); canopy = Mathf.Clamp(canopy, 0, CANOPIES.Length - 1);
            glow = Mathf.Clamp(glow, 0, GLOWS.Length - 1); plume = Mathf.Clamp(plume, 0, CarVisual.PLUMES.Length - 1); led = Mathf.Clamp(led, 0, LEDS.Length - 1);
        }

        /// <summary>A few complete looks to start from.</summary>
        public static readonly (string name, string style)[] PRESETS = {
            ("VS-02 STOCK", "0,0,0,0,0,0,0,0,0,2,1,0,0,0,0,0,0"),
            ("NIGHT COURIER", "3,4,1,0,2,3,1,-1,15,2,1,1,1,1,2,3,1"),
            ("ROSE SHARD", "1,1,3,2,0,1,3,-1,10,1,4,2,2,2,2,4,2"),
            ("MOSS MOCHI", "2,3,2,1,4,4,0,-1,4,14,0,5,0,0,1,3,1"),
            ("COPPER NEEDLE", "4,2,3,3,0,4,2,-1,8,1,3,6,1,3,1,3,1"),
            ("LANTERN RUNNER", "0,1,0,1,3,3,3,-1,3,5,2,3,3,3,1,3,1"),
        };
    }

    /// <summary>Composes a custom paint job over the VS-02 panel lines (carmask: R ink lines and type, G accent rules, B underside band).</summary>
    public static class LiveryPainter
    {
        static Color32[] mask; static int MW, MH; static Texture2D outTex;

        static bool LoadMask()
        {
            if (mask != null) return true;
            var t = Resources.Load<Texture2D>("Textures/carmask"); if (t == null) return false;
            try { mask = t.GetPixels32(); MW = t.width; MH = t.height; return true; } catch { mask = null; return false; }
        }

        /// <summary>u runs tail (0) → nose (1); v runs round the body from the underside (0) over the side (.25), the roof (.5), the other side (.75).</summary>
        public static Texture2D Compose(CarStyle s)
        {
            int W = 1024, H = 512; bool hasMask = LoadMask(); if (hasMask) { W = MW; H = MH; }
            if (outTex == null || outTex.width != W) { outTex = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "CustomLivery", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 }; }
            var px = new Color32[W * H];
            Color P = s.Paint, A = s.Accent; if (Dist(P, A) < .08f) A = Lum(P) > .5f ? new Color(.12f, .12f, .13f) : new Color(.93f, .92f, .9f);
            Color ink = Lum(P) > .45f ? new Color(.08f, .08f, .09f) : new Color(.92f, .92f, .9f);
            var rnd = new System.Random(7);
            // petals: scattered discs, denser toward the tail
            var dots = new System.Collections.Generic.List<Vector3>();
            if (s.pattern == 5) for (int i = 0; i < 70; i++) { float u = Mathf.Pow((float)rnd.NextDouble(), 1.6f) * .8f, v = .1f + (float)rnd.NextDouble() * .8f; dots.Add(new Vector3(u * W, v * H, (10 + (float)rnd.NextDouble() * 16) * (1.2f - u))); }
            for (int y = 0; y < H; y++)
            {
                float v = (y + .5f) / H;
                for (int x = 0; x < W; x++)
                {
                    float u = (x + .5f) / W; Color c = P; float a = 0;
                    float side1 = Mathf.Abs(v - .25f), side2 = Mathf.Abs(v - .75f), side = Mathf.Min(side1, side2);
                    switch (s.pattern)
                    {
                        case 1: a = Mathf.Abs(v - .5f) > .17f ? 1 : 0; break;                                                        // two-tone: lower body in the accent
                        case 2: { float d = Mathf.Abs(Mathf.Abs(v - .5f) - .045f); a = d < .022f ? 1 : 0; break; }                       // twin stripe over the roof, nose to tail
                        case 3: { float centre = .07f + .1f * Mathf.SmoothStep(0, 1, u); float w = .025f + .045f * (1 - u); a = Mathf.Abs(side - centre) < w && u > .05f && u < .9f ? 1 : 0; break; }   // swoosh rising toward the nose
                        case 4: { float du = (u - .58f) * 1.3f; float d1 = Mathf.Sqrt(du * du + side1 * side1), d2 = Mathf.Sqrt(du * du + side2 * side2), d = Mathf.Min(d1, d2); a = d < .085f ? (d > .07f ? 0 : 1) : 0; if (d < .07f && d > .062f) a = 0; break; }   // roundel on each door
                        case 5: foreach (var dt in dots) { float dx = x - dt.x, dy = y - dt.y; if (dx * dx + dy * dy < dt.z * dt.z) { a = 1; break; } } break;
                        case 6: a = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.05f, .62f, u)); break;                                  // fade from the tail
                        case 7: if (u < .16f) a = ((Mathf.FloorToInt(u * W / 14f) + Mathf.FloorToInt(v * H / 14f)) & 1) == 0 ? 1 : 0; break;   // chequered tail band
                    }
                    c = Color.Lerp(c, A, a);
                    if (hasMask)
                    {
                        var m = mask[y * W + x]; float mi = m.r / 255f, ma = m.g / 255f, mb = m.b / 255f;
                        c *= Mathf.Lerp(1, .58f, mb);                       // the underside band, darker as on the factory cars
                        c = Color.Lerp(c, A == P ? ink : A, ma);            // accent rules
                        c = Color.Lerp(c, ink, mi * .9f);                   // panel lines and type
                    }
                    px[y * W + x] = c;
                }
            }
            outTex.SetPixels32(px); outTex.Apply(true); return outTex;
        }
        static float Lum(Color c) => c.r * .3f + c.g * .59f + c.b * .11f;
        static float Dist(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
    }
}
