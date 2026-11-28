using System.Collections.Generic;
using UnityEngine;

namespace VoidStunts
{
    /// <summary>
    /// THE LANTERN QUARTER (v0.17) — the courier career's district, rebuilt as two neighbourhoods with a canal between them.
    ///   CANAL TOWN (south, street level): the VINE YARD garage, the canal market, LANTERN PLAZA (an open square round a
    ///   fountain under paper-lantern strings), Nana Oko's spiral roof garden, THE DRUM wall-of-death silo, and long avenues.
    ///   THE CANAL: seven bridges — four of them humpbacks that throw you into the air at speed.
    ///   LANTERN HILL (north, +20 m): every north-south street climbs a steep slope with a crest at the top that launches a fast
    ///   car onto LANTERN ROW, the lantern-strung street along the hill's brow. Up top: the cat café, Dr. Vell's lab, Kiki's
    ///   penthouse (both rooftops, reached by launch pads or flight) and the HILLTOP SHRINE.
    ///   THE SKYWAY climbs out of Canal Town, swings round the west edge and comes in level onto the hill.
    /// Pedestrians walk the sidewalks; passengers hail from the kerb (CourierMode); the minimap is baked from this geometry.
    /// </summary>
    public class DistrictLevel : Level
    {
        public override string Id => "lantern";
        public override string Name => "LANTERN QUARTER";
        public override string Blurb => "COURIER CAREER · CANAL TOWN & LANTERN HILL";
        public override int Atmosphere => 5;
        // a street-level district: the mist only pools in the canal and the far distance, so you can read the streets ahead
        public override float MistScale => .22f;
        public override float MistHeightOverride => -1;
        public override (string, string)[] Goals => new[] {
            ("crest", "FLY OFF THE HILL CREST"), ("hump", "CATCH AIR OFF A HUMPBACK BRIDGE"), ("drum", "RIDE UP THE DRUM"), ("flip", "LAND A FLIP OR ROLL"), ("air3", "3 SECONDS OF AIR"), ("rings", "FLY THROUGH 5 RINGS") };

        readonly List<CourierSpot> spots = new();
        public override List<CourierSpot> Spots => spots;
        /// <summary>Sidewalk loops (people walk them; passengers wait on their kerbs).</summary>
        public readonly List<List<Vector3>> walkways = new();
        public override List<List<Vector3>> Walkways => walkways;
        readonly List<MapShape> shapes = new(); List<Vector3> skywayCp;
        public override List<MapShape> MapShapes => shapes;
        void MapShapesBuild()
        {
            shapes.Clear(); void Add(int k, List<Vector2> p) => shapes.Add(new MapShape { kind = k, pts = p });
            const float F = 2000;
            Add(6, new List<Vector2> { new(-F, E), new(F, E), new(F, F), new(-F, F) }); Add(6, new List<Vector2> { new(-F, -F), new(F, -F), new(F, -E), new(-F, -E) });
            Add(6, new List<Vector2> { new(-F, -E), new(-E, -E), new(-E, E), new(-F, E) }); Add(6, new List<Vector2> { new(E, -E), new(F, -E), new(F, E), new(E, E) });
            for (int i = 0; i < 6; i++) for (int j = 0; j < 6; j++)
            {
                float x = B[i], z = B[j];
                if (Mathf.Abs(z + 156) < 1 && Mathf.Abs(Mathf.Abs(x) - 52) < 1) continue;   // the plaza is drawn whole
                bool park = Mathf.Abs(x + 52) < 1 && Mathf.Abs(z - 260) < 1;
                Add(park ? 3 : j >= 3 ? 1 : 0, Level.RoundRect(x, z, BH, BH, 7));
            }
            Add(2, new List<Vector2> { new(-E, -CANAL), new(E, -CANAL), new(E, CANAL), new(-E, CANAL) });
            foreach (var x in STREETS) Add(7, new List<Vector2> { new(x - 12, -CANAL - 1), new(x + 12, -CANAL - 1), new(x + 12, CANAL + 1), new(x - 12, CANAL + 1) });
            Add(3, Level.RoundRect(0, -156, 92, BH, 7)); Add(2, Level.Circle(0, -156, 11, 24));
            Add(4, Level.Circle(drumC.x, drumC.z, 35)); Add(0, Level.Circle(drumC.x, drumC.z, 20));
            Add(4, Level.Circle(156, -156, 26)); Add(4, Level.RoundRect(-156, 260, 28, 28, 4)); Add(4, Level.RoundRect(260, 260, 20, 20, 4)); Add(4, Level.RoundRect(-52, 230, 12, 3, 2));
            if (skywayCp != null) { var pl = new List<Vector2>(); foreach (var p in skywayCp) pl.Add(new Vector2(p.x, p.z)); shapes.Add(new MapShape { kind = 5, pts = pl, line = true, width = 16 }); }
        }
        LevelContext C; MeshKit K;
        // two neighbourhoods, two palettes: warm plaster and terracotta in canal town, blush and pale blue up on the hill
        Material townA, townB, hillA, hillB, shopGlow; Material[] awnings;
        static readonly float[] B = { -260, -156, -52, 52, 156, 260 };
        static readonly float[] STREETS = { -312, -208, -104, 0, 104, 208, 312 };
        static readonly float[] HUMPS = { -312, -104, 208, 312 };
        const float BH = 40, E = 364, CANAL = 12, HILL = 20, Z0 = 14, Z1 = 92;
        readonly HashSet<(int, int)> special = new();
        Vector3 drumC = new(-260, 0, -52);

        /// <summary>Ground height: canal town at 0, the slope from z 14 to 92, Lantern Hill at +20.</summary>
        public static float H(float z) { if (z <= Z0) return 0; if (z >= Z1) return HILL; float t = (z - Z0) / (Z1 - Z0); return HILL * t * t * (3 - 2 * t); }

        public override string Where(Vector3 p) => new Vector2(p.x - drumC.x, p.z - drumC.z).magnitude < 34 && p.y > 12 ? "drum" : null;
        public override string Special(AirInfo a, Vector3 landPos)
        {
            if (a.t > .9f && a.start.z > 70 && a.start.z < 100 && a.start.y > 14) return "crest";
            if (a.t > .6f && Mathf.Abs(a.start.z) < 16) foreach (var x in HUMPS) if (Mathf.Abs(a.start.x - x) < 13) return "hump";
            return null;
        }

        void Spot(string name, Vector3 pos, string how = "", float radius = 9, bool garage = false, Vector3? approach = null) => spots.Add(new CourierSpot { name = name, pos = pos, how = how, radius = radius, garage = garage, approach = approach });

        public override void Build(LevelContext c)
        {
            C = c; K = c.kit; K.chunkSize = 130; c.extent = E + 6; spots.Clear(); walkways.Clear(); special.Clear();
            townA = Lib.Surf("concrete", 3.2f, new Color(.95f, .86f, .76f), grime: .9f); townA.SetFloat("_Facade", 1);
            townB = Lib.Surf("concrete", 3.2f, new Color(.78f, .58f, .48f), grime: .8f); townB.SetFloat("_Facade", 1);
            hillA = Lib.Surf("concrete", 3.2f, new Color(.97f, .86f, .88f), grime: .6f); hillA.SetFloat("_Facade", 1);
            hillB = Lib.Surf("concrete", 3.2f, new Color(.8f, .85f, .9f), grime: .6f); hillB.SetFloat("_Facade", 1);
            shopGlow = Lib.Led(new Color(1f, .8f, .58f), 1.25f); shopGlow.name = "Shopfront";
            awnings = new[] { Lib.Pink, Lib.Solid(new Color(.52f, .62f, .48f), .8f, 0), Lib.Solid(new Color(.9f, .86f, .78f), .8f, 0), Lib.Solid(new Color(.2f, .19f, .22f), .8f, 0), Lib.Solid(new Color(.86f, .5f, .32f), .8f, 0) };
            Ground(); Canal();
            // the stops (order matters: CourierMode's cast refers to these indices)
            Garage(-52, -52);                                   // 0
            NanaOko(156, -156);                                 // 1
            Slurp(260, -260);                                   // 2
            CatCafe(52, 156);                                   // 3
            Voidline(260, -52);                                 // 4
            LunarLots(-260, -260);                              // 5
            Vell(-156, 260);                                    // 6
            Kiki(260, 260);                                     // 7
            Market(52, -52);                                    // 8
            Spot("BLOSSOM BRIDGE", new Vector3(104, .2f, 0));   // 9
            Skyway();                                           // 10
            Drum();                                             // 11
            Plaza(0, -156);                                     // 12
            Shrine(-52, 260);                                   // 13
            Spot("LANTERN ROW", new Vector3(0, HILL + .2f, 104), "TOP OF THE HILL", 11);   // 14
            for (int i = 0; i < 6; i++) for (int j = 0; j < 6; j++)
            {
                if (!special.Contains((i, j))) { if (j == 3) SlopeBlock(i); else Block(i, j); }
                Walkway(i, j);
            }
            Wires(); Streetscape(); Stunts(); Life(); MapShapesBuild();
            c.spawn = new Vector3(-52, .4f, -78); c.spawnYaw = 0;
        }
        int Bi(float v) { for (int i = 0; i < 6; i++) if (Mathf.Abs(B[i] - v) < 1) return i; return -1; }
        void Mark(float x, float z) => special.Add((Bi(x), Bi(z)));
        static float BaseY(int j) => j >= 4 ? HILL : 0;

        // ================================================================ ground, hill, canal
        void Ground()
        {
            // canal town: flat asphalt tiles with box colliders
            float th = (E - CANAL) / 8;
            for (float x = -E; x < E - .1f; x += 52) for (float z = -E; z < -CANAL - .1f; z += th)
            {
                K.Region(new Vector3(x + 26, 0, z + th / 2));
                K.Quad(Lib.Asphalt, new Vector3(x, 0, z), new Vector3(x + 52, 0, z), new Vector3(x + 52, 0, z + th), new Vector3(x, 0, z + th), Vector3.up, 1);
                K.Box(new Vector3(x + 26, -.5f, z + th / 2), new Vector3(26, .5f, th / 2), Quaternion.identity, Lib.Asphalt, tag: "street", safe: true, render: false);
            }
            // lantern hill: one swept sheet per 52 m column, fine steps on the slope so it shades and collides smoothly
            var zs = new List<float> { CANAL }; for (float z = Z0; z < Z1; z += 3) zs.Add(z); zs.Add(Z1); for (float z = Z1 + 26; z < E; z += 26) zs.Add(z); zs.Add(E);
            var prof = new List<Vector2> { new(-26, 0), new(26, 0) };
            for (float x = -E; x < E - .1f; x += 52)
            {
                var F = new List<Frame>(); foreach (var z in zs) F.Add(new Frame(new Vector3(x + 26, H(z), z), Vector3.right, Vector3.up, z));
                K.Region(new Vector3(x + 26, 0, 120)); K.Sweep(F, _ => prof, Lib.Asphalt, tag: "street", safe: true, colliderEvery: 12);
            }
            // the hill's outer faces (the world ends here; they keep its silhouette solid)
            for (int k = 0; k + 1 < zs.Count; k++) foreach (var sx in new[] { -1f, 1f })
            {
                float z0 = zs[k], z1 = zs[k + 1]; if (H(z1) < .05f) continue;
                K.Quad(Lib.Concrete, new Vector3(sx * E, -1, z0), new Vector3(sx * E, -1, z1), new Vector3(sx * E, H(z1), z1), new Vector3(sx * E, H(z0), z0), new Vector3(sx, 0, 0));
            }
            K.Quad(Lib.Concrete, new Vector3(-E, -1, E), new Vector3(E, -1, E), new Vector3(E, HILL, E), new Vector3(-E, HILL, E), Vector3.forward);
            // flat block plinths (a kerb-high sidewalk slab) in canal town and on the hill
            foreach (var x in B) for (int j = 0; j < 6; j++) if (j != 3) K.ChamferBox(new Vector3(x, BaseY(j) + .1f, B[j]), new Vector3(BH, .1f, BH), Quaternion.identity, .1f, Lib.ConcreteWarm, Lib.ConcreteWarm, "plinth", true);
            // lane marks: short warm dashes down the middle of every street, following the hill
            foreach (var s in STREETS)
                for (float t = -E + 4; t < E - 4; t += 8)
                {
                    if (Mathf.Abs(t) < CANAL + 2) continue;
                    K.Strip(new Vector3(s, H(t) + .01f, t), new Vector3(s, H(t + 3.5f) + .01f, t + 3.5f), Vector3.up, .18f, .03f, Lib.LedWarm);
                    if (Mathf.Abs(s) < 1 || Mathf.Abs(t) > 300) continue;
                    K.Strip(new Vector3(t, H(s) + .01f, s), new Vector3(t + 3.5f, H(s) + .01f, s), Vector3.up, .18f, .03f, Lib.LedWarm);
                }
        }
        void Canal()
        {
            var water = Lib.Surf(null, 1, new Color(.1f, .09f, .1f), .05f, .3f, false, 0); water.name = "CanalWater";
            K.Box(new Vector3(0, -5.5f, 0), new Vector3(E, .5f, CANAL), Quaternion.identity, water, water, water, "water", false);
            foreach (var sd in new[] { -1f, 1f })
            {
                K.Box(new Vector3(0, -2.5f, sd * (CANAL + .4f)), new Vector3(E, 2.5f, .4f), Quaternion.identity, Lib.Concrete, Lib.ConcreteWarm, null, "wall", false);
                C.Drape(new Vector3(-E, -.2f, sd * (CANAL - .1f)), new Vector3(E, -.2f, sd * (CANAL - .1f)), new Vector3(0, 0, -sd), .55f, 4.5f, .6f);
                for (float x = -E + 10; x < E; x += 18) if (!NearStreet(x, 14)) K.Box(new Vector3(x, .6f, sd * (CANAL + .5f)), new Vector3(.12f, .6f, .12f), Quaternion.identity, Lib.Dark);
            }
            foreach (var x in STREETS)
            {
                if (System.Array.IndexOf(HUMPS, x) >= 0) { Hump(x); continue; }
                K.Box(new Vector3(x, -.4f, 0), new Vector3(12, .4f, CANAL), Quaternion.identity, Lib.Concrete, Lib.Asphalt, Lib.Dark, "street", true);
                foreach (var sd in new[] { -1f, 1f }) { K.ChamferBox(new Vector3(x + sd * 12.4f, .5f, 0), new Vector3(.4f, .5f, CANAL), Quaternion.identity, .1f, Lib.ConcreteWarm, Lib.Moss, "wall", false); K.Strip(new Vector3(x + sd * 12.4f, 1.02f, -CANAL), new Vector3(x + sd * 12.4f, 1.02f, CANAL), Vector3.up, .2f, .02f, Lib.LedWarm); }
                if (Mathf.Abs(x - 104) < 1) foreach (var zz in new[] { -8f, 8f }) foreach (var sd in new[] { -1f, 1f }) C.veg.Add(Vegetation.Kind.Blossom, new Vector3(x + sd * 14.5f, .2f, zz), 1);
            }
        }
        static bool NearStreet(float x, float r) { foreach (var s in STREETS) if (Mathf.Abs(x - s) < r) return true; return false; }
        /// <summary>A humpback bridge: a 3.4 m arch over the canal, landing on the foot of the hill to the north.</summary>
        void Hump(float x)
        {
            const float L = 24, RISE = 3.4f;
            var cp = new List<Vector3>(); for (int k = 0; k <= 24; k++) { float z = -L + k * (2 * L / 24f), b = 1 - (z / L) * (z / L); cp.Add(new Vector3(x, .03f + RISE * b * b + H(z), z)); }
            Road(cp, 24, (i, n, sd) => { float z = -L + 2 * L * i / (float)(n - 1); return Mathf.Abs(z) < CANAL + 1 ? .95f : 0; }, null, "street", false);
            // lamp posts at the four corners of the arch
            foreach (var sd in new[] { -1f, 1f }) for (int k = 0; k < 2; k++)
            {
                float z = (k == 0 ? -1 : 1) * (CANAL + .6f), b = 1 - (z / L) * (z / L), deck = .03f + RISE * b * b + H(z);
                K.Box(new Vector3(x + sd * 12.9f, deck + 1.6f, z), new Vector3(.1f, 1.6f, .1f), Quaternion.identity, Lib.Dark);
                K.Box(new Vector3(x + sd * 12.9f, deck + 3.4f, z), new Vector3(.22f, .3f, .22f), Quaternion.identity, Lib.LedWarm);
            }
        }

        // ================================================================ buildings
        void Tower(Vector3 b, float w, float d, float h, Quaternion q, int seed, bool ad = true, int shops = 15)
        {
            bool hill = b.z > Z0; var mat = hill ? (seed % 2 == 0 ? hillA : hillB) : (seed % 3 == 1 ? townB : townA);
            Shopfronts(b, w, d, q, seed, shops);
            K.ChamferBox(b + Vector3.up * (h / 2 + .2f), new Vector3(w / 2, h / 2, d / 2), q, .6f, mat, Lib.Moss, "roof", true, new FacadeParams(3.6f, 3.4f, seed, seed % 3));
            for (float y = 3.4f * 4; y < h - 2; y += 3.4f * 4)
            {
                K.Box(b + Vector3.up * (y - .4f), new Vector3(w / 2 + .5f, .45f, d / 2 + .5f), q, Lib.ConcreteWarm, Lib.Moss);
                int f = seed % 4; if (C.R() < .55f)
                {
                    var n = q * (f == 0 ? Vector3.forward : f == 1 ? Vector3.back : f == 2 ? Vector3.right : Vector3.left); var al = Vector3.Cross(Vector3.up, n);
                    float hn = f < 2 ? d / 2 : w / 2, ha = f < 2 ? w / 2 : d / 2;
                    C.Drape(b + n * (hn + .9f) + Vector3.up * (y - .2f) - al * ha, b + n * (hn + .9f) + Vector3.up * (y - .2f) + al * ha, n, .6f, y - 3, C.R(.75f, 1.05f));
                }
            }
            if (ad && C.R() < .35f && h > 24)
            {
                int f = C.rng.Next(4); var n = q * (f == 0 ? Vector3.forward : f == 1 ? Vector3.back : f == 2 ? Vector3.right : Vector3.left);
                float hn = f < 2 ? d / 2 : w / 2, span = f < 2 ? w : d;
                C.Billboard(b + n * (hn + 1.4f) + Vector3.up * C.R(14, Mathf.Max(16, h * .7f)), n, Mathf.Min(span * .8f, 22), C.rng.Next(8), true);
            }
            var top = b + Vector3.up * (h + .2f);
            for (int k = 0; k < C.rng.Next(1, 3); k++) { var pc = top + q * new Vector3(C.R(-w / 3, w / 3), 0, C.R(-d / 3, d / 3)); float hh = C.R(5, 14); K.Cylinder(pc, .12f, pc.y + hh, pc.y, 6, Lib.Steel, null); K.Box(pc + Vector3.up * (hh + .2f), Vector3.one * .3f, Quaternion.identity, C.R() < .5f ? Lib.Beacon : Lib.Beacon2); }
            if (C.R() < .4f) C.veg.Add(Vegetation.Kind.Blossom, top + q * new Vector3(C.R(-w / 4, w / 4), 0, C.R(-d / 4, d / 4)), C.R(.6f, .9f));
        }
        /// <summary>Ground floors: a warm lit shop window on each street face and a slanted awning over it, in the district palette.</summary>
        void Shopfronts(Vector3 b, float w, float d, Quaternion q, int seed, int mask)
        {
            for (int f = 0; f < 4; f++)
            {
                if ((mask & (1 << f)) == 0) continue;
                var n = q * (f == 0 ? Vector3.forward : f == 1 ? Vector3.back : f == 2 ? Vector3.right : Vector3.left); var al = Vector3.Cross(Vector3.up, n);
                float hn = f < 2 ? d / 2 : w / 2, span = (f < 2 ? w : d) - 3; if (span < 6) continue;
                var fq = Quaternion.LookRotation(n);
                K.Box(b + n * (hn + .07f) + Vector3.up * 1.75f, new Vector3(span / 2, 1.25f, .05f), fq, shopGlow);
                for (float x = -span / 2 + 3; x < span / 2 - 1; x += 3.2f) K.Box(b + n * (hn + .14f) + al * x + Vector3.up * 1.75f, new Vector3(.06f, 1.3f, .05f), fq, Lib.Dark);
                K.Box(b + n * (hn + .9f) + Vector3.up * 3.35f, new Vector3(span / 2 + .3f, .06f, .95f), fq * Quaternion.Euler(14, 0, 0), awnings[(seed + f) % awnings.Length]);
            }
        }
        void Block(int i, int j)
        {
            var c = new Vector3(B[i], BaseY(j), B[j]); int seed = i * 7 + j * 13; var q = Quaternion.identity;
            int kind = (i * 3 + j * 5) % 4;
            if (kind == 0) Tower(c, 64, 64, C.R(20, 46), q, seed);
            else if (kind == 1) { Tower(c + new Vector3(-18, 0, -18), 34, 34, C.R(40, 92), q, seed); Tower(c + new Vector3(18, 0, 18), 30, 30, C.R(14, 30), q, seed + 1); Planter(c + new Vector3(20, 0, -22)); Planter(c + new Vector3(-22, 0, 20)); }
            else if (kind == 2) { for (int k = 0; k < 4; k++) Tower(c + new Vector3((k % 2 == 0 ? -1 : 1) * 19, 0, (k < 2 ? -1 : 1) * 19), 30, 30, C.R(12, 60), q, seed + k, k == 0); }
            else { Tower(c + new Vector3(0, 0, 12), 72, 44, C.R(18, 34), q, seed); for (int k = -1; k <= 1; k++) Planter(c + new Vector3(k * 24, 0, -28)); }
        }
        /// <summary>A block on the hillside: a sloping plinth and buildings terraced up it, vines spilling down every downhill face.</summary>
        void SlopeBlock(int i)
        {
            float x = B[i]; const float zA = 12.5f, zB = 91.5f;
            var F = new List<Frame>(); for (float z = zA; z <= zB + .01f; z += 3) F.Add(new Frame(new Vector3(x, H(z) + .2f, z), Vector3.right, Vector3.up, z));
            var prof = new List<Vector2> { new(-BH - .4f, -.6f), new(-BH, 0), new(BH, 0), new(BH + .4f, -.6f) };
            K.Region(new Vector3(x, 10, 52)); K.Sweep(F, _ => prof, Lib.ConcreteWarm, tag: "plinth", safe: true);
            int seed = i * 11 + 5; bool split = i % 2 == 0;
            float[] rows = { 25, 52, 79 };
            for (int r = 0; r < 3; r++)
            {
                float zc = rows[r], zLow = zc - 11, baseY = H(zLow) - .4f, rise = H(zc + 11) - baseY;
                if (split)
                    foreach (var sx in new[] { -1f, 1f }) Tower(new Vector3(x + sx * 19, baseY, zc), 32, 21, rise + C.R(6, 22), Quaternion.identity, seed + r * 2 + (sx > 0 ? 1 : 0), r == 1, 2);
                else Tower(new Vector3(x, baseY, zc), 70, 21, rise + C.R(6, 18), Quaternion.identity, seed + r, r == 0, 2);
                // vines down the downhill face of each terrace
                C.Drape(new Vector3(x - 34, H(zLow) + rise * .6f, zLow - 1), new Vector3(x + 34, H(zLow) + rise * .6f, zLow - 1), Vector3.back, .7f, rise * .55f, C.R(.8f, 1.05f));
            }
            for (int k = 0; k < 4; k++) { float z = 18 + k * 22; Planter(new Vector3(x + (k % 2 == 0 ? -36 : 36), H(z), z)); }
        }
        void Planter(Vector3 p)
        {
            K.ChamferBox(p + Vector3.up * .6f, new Vector3(3, .4f, 3), Quaternion.identity, .2f, Lib.ConcreteWarm, Lib.Moss, "planter", true);
            C.veg.Add(C.R() < .7f ? Vegetation.Kind.Blossom : Vegetation.Kind.Broadleaf, p + Vector3.up * 1f, C.R(.7f, 1));
        }
        /// <summary>A loop round the block's sidewalk, 1.6 m in from the kerb (people walk it; fares wait on it).</summary>
        void Walkway(int i, int j)
        {
            if ((i, j) == (Bi(drumC.x), Bi(drumC.z))) return;
            float x = B[i], z = B[j], h = BH - 1.6f; var loop = new List<Vector3>();
            void P(float px, float pz) => loop.Add(new Vector3(px, (j == 3 ? H(pz) + .2f : BaseY(j) + .2f), pz));
            for (int k = 0; k < 8; k++) P(x - h + k * (2 * h / 8), z - h);
            for (int k = 0; k < 8; k++) P(x + h, z - h + k * (2 * h / 8));
            for (int k = 0; k < 8; k++) P(x + h - k * (2 * h / 8), z + h);
            for (int k = 0; k < 8; k++) P(x - h, z + h - k * (2 * h / 8));
            walkways.Add(loop);
        }

        // ================================================================ the stops
        void Garage(float x, float z)
        {
            Mark(x, z); var c = new Vector3(x, 0, z);
            K.ChamferBox(c + new Vector3(0, 4.2f, 24), new Vector3(30, 4, 12), Quaternion.identity, .4f, Lib.FacadeDark, Lib.Moss, "roof", true);
            K.Box(c + new Vector3(0, 4.2f, 11.7f), new Vector3(20, 3.2f, .3f), Quaternion.identity, Lib.Dark);
            K.Strip(c + new Vector3(-20, 7.8f, 11.5f), c + new Vector3(20, 7.8f, 11.5f), Vector3.back, .3f, .1f, Lib.LedWarm);
            C.Drape(c + new Vector3(-30, 8.2f, 11.6f), c + new Vector3(30, 8.2f, 11.6f), Vector3.back, .9f, 5.5f, .8f);
            C.Sign(c + new Vector3(-14, 0, 11), Vector3.back, 7, "VINE YARD", 0, false);
            foreach (var px in new[] { -32f, 32f }) Planter(c + new Vector3(px, 0, -30));
            C.Billboard(c + new Vector3(0, 22, 36.5f), Vector3.back, 26, 5, true);
            Spot("THE VINE YARD", c + new Vector3(0, .2f, -8), "", 12, true);
        }
        void NanaOko(float x, float z)
        {
            Mark(x, z); var c = new Vector3(x, 0, z); const float H0 = 30, R = 30;
            K.Cylinder(c + Vector3.up * .2f, 20, H0, .2f, 24, Lib.Facade, null, "wall", false);
            K.Cylinder(c, 25, H0, H0 - .6f, 32, Lib.ConcreteWarm, Lib.Moss, "roof", true);
            for (float y = 7; y < H0 - 2; y += 7) C.Drape(c + new Vector3(-12, y, -20.6f), c + new Vector3(12, y, -20.6f), Vector3.back, .7f, y - 1, .8f);
            for (int k = 0; k < 5; k++) { var a = k / 5f * Mathf.PI * 2; C.veg.Add(k == 0 ? Vegetation.Kind.Broadleaf : Vegetation.Kind.Blossom, c + new Vector3(Mathf.Cos(a) * 13, H0, Mathf.Sin(a) * 13), C.R(.6f, .85f)); for (int s = 0; s < 3; s++) C.veg.Add(Vegetation.Kind.Shrub, c + new Vector3(Mathf.Cos(a) * 15 + C.R(-2, 2), H0, Mathf.Sin(a) * 15 + C.R(-2, 2)), C.R(.6f, 1)); }
            var cp = new List<Vector3>(); int n = 40;
            for (int k = 0; k <= n; k++) { float a = Mathf.PI + k / (float)n * 2.5f * Mathf.PI, t = k / (float)n; cp.Add(c + new Vector3(Mathf.Cos(a) * R, Mathf.Lerp(.26f, H0, Mathf.SmoothStep(0, 1, Mathf.Min(1, t * 1.06f))), Mathf.Sin(a) * R)); }
            Road(cp, 10, (i, cnt, sd) => sd < 0 && i > cnt - 14 ? 0 : 1f, null, "ramp", false);
            Spot("NANA OKO'S ROOF GARDEN", c + Vector3.up * H0, "SPIRAL RAMP", 11, false, cp[0] + new Vector3(0, 0, -8));
        }
        void Slurp(float x, float z)
        {
            Mark(x, z); var c = new Vector3(x, 0, z);
            for (int k = 0; k < 6; k++)
            {
                var p = c + new Vector3(-25 + (k % 3) * 25, 0, (k < 3 ? -1 : 1) * 22);
                K.ChamferBox(p + Vector3.up * 1.4f, new Vector3(5, 1.2f, 3), Quaternion.identity, .2f, Lib.ConcreteWarm, Lib.Dark, "stall", true);
                K.Box(p + new Vector3(0, 3.4f, -1), new Vector3(6, .1f, 4), Quaternion.Euler(-12, 0, 0), k % 2 == 0 ? Lib.Pink : Lib.ConcreteWarm);
                K.Box(p + new Vector3(0, 2.8f, -3.1f), new Vector3(4, .25f, .05f), Quaternion.identity, Lib.LedWarm);
            }
            Tower(c, 22, 16, 18, Quaternion.identity, 41, false);
            C.Billboard(c + new Vector3(0, 13, -8.6f), Vector3.back, 16, 1, true);
            Spot("SLURP DRONE DEPOT", c + new Vector3(0, .2f, -32));
        }
        void CatCafe(float x, float z)
        {
            Mark(x, z); var c = new Vector3(x, HILL, z);
            Tower(c + new Vector3(0, 0, 14), 50, 30, 12, Quaternion.identity, 23, false);
            K.Box(c + new Vector3(0, 6, -1.4f), new Vector3(18, .15f, 2.5f), Quaternion.Euler(-10, 0, 0), Lib.Pink);
            C.Sign(c + new Vector3(-10, 0, -1), Vector3.back, 4, "MOCHI", 0, false);
            foreach (var px in new[] { -26f, 26f }) Planter(c + new Vector3(px, 0, -14));
            Spot("MOCHI CAT CAFÉ", c + new Vector3(0, .2f, -16));
        }
        void Voidline(float x, float z)
        {
            Mark(x, z); var c = new Vector3(x, 0, z);
            Tower(c + new Vector3(0, 0, 16), 44, 40, 76, Quaternion.identity, 55, false);
            C.Billboard(c + new Vector3(0, 40, -4.6f), Vector3.back, 30, 2, false);
            Spot("VOIDLINE MUTUAL", c + new Vector3(0, .2f, -18));
        }
        void LunarLots(float x, float z)
        {
            Mark(x, z); var c = new Vector3(x, 0, z);
            Tower(c + new Vector3(0, 0, 14), 60, 34, 10, Quaternion.identity, 61, false);
            C.Billboard(c + new Vector3(0, 22, 31.6f), Vector3.back, 34, 6, false);
            K.ChamferBox(c + new Vector3(0, 11, 31), new Vector3(.8f, 11, .8f), Quaternion.identity, .1f, Lib.Dark, null, "pole", false);
            Spot("LUNAR LOTS SHOWROOM", c + new Vector3(0, .2f, -16));
        }
        void Vell(float x, float z)
        {
            Mark(x, z); var c = new Vector3(x, HILL, z); const float H0 = 40;
            Tower(c, 56, 56, H0, Quaternion.identity, 71, false);
            K.Cylinder(c + Vector3.up * (H0 + .2f) + new Vector3(14, 0, 14), 5, c.y + H0 + 6, c.y + H0 + .2f, 16, Lib.Steel, Lib.LedTeal);
            var pad = new Vector3(-104, HILL + .04f, 260);
            C.AddLaunch(pad, c + Vector3.up * (H0 + 1.2f), 10);
            C.Sign(new Vector3(-104, HILL, 248), Vector3.back, 2.6f, "LAB", 0, true);
            Spot("DR. VELL'S LAB", c + Vector3.up * (H0 + .2f), "ROOF · LAUNCH PAD OR FLIGHT FINS", 12, false, pad);
        }
        void Kiki(float x, float z)
        {
            Mark(x, z); var c = new Vector3(x, HILL, z); const float H0 = 64;
            Tower(c, 40, 40, H0, Quaternion.identity, 83, false);
            C.Billboard(c + new Vector3(0, H0 - 12, -21.4f), Vector3.back, 30, 4, false);
            for (int k = 0; k < 3; k++) C.veg.Add(Vegetation.Kind.Blossom, c + new Vector3(-12 + k * 12, H0 + .2f, 12), .8f);
            var pad = new Vector3(208, HILL + .04f, 260);
            C.AddLaunch(pad, c + Vector3.up * (H0 + 1.2f), 12);
            C.Sign(new Vector3(208, HILL, 248), Vector3.back, 2.6f, "KIKI", 0, true);
            Spot("KIKI'S PENTHOUSE", c + Vector3.up * (H0 + .2f), "ROOF · LAUNCH PAD OR FLIGHT FINS", 12, false, pad);
        }
        void Market(float x, float z)
        {
            Mark(x, z); var c = new Vector3(x, 0, z);
            for (int k = 0; k < 8; k++)
            {
                var p = c + new Vector3(-30 + (k % 4) * 20, 0, k < 4 ? 26 : 6);
                K.ChamferBox(p + Vector3.up * 1.3f, new Vector3(4, 1.1f, 2.5f), Quaternion.identity, .2f, Lib.ConcreteWarm, Lib.Dark, "stall", true);
                K.Box(p + new Vector3(0, 3.2f, -.8f), new Vector3(5, .1f, 3.5f), Quaternion.Euler(-12, 0, 0), k % 3 == 0 ? Lib.Pink : Lib.ConcreteWarm);
                K.Box(p + new Vector3(0, 2.75f, -2.4f), new Vector3(3.6f, .12f, .05f), Quaternion.identity, Lib.LedWarm);
            }
            Spot("CANAL MARKET", c + new Vector3(0, .2f, 34));
        }
        /// <summary>LANTERN PLAZA: an open square round a fountain and a great blossom tree, paper lanterns strung to a ring of posts.</summary>
        void Plaza(float x, float z)
        {
            Mark(-52, z); Mark(52, z); var c = new Vector3(x, 0, z);
            K.ChamferBox(c + new Vector3(0, .06f, 0), new Vector3(92, .06f, BH), Quaternion.identity, .06f, Lib.ConcreteWarm, Lib.ConcreteWarm, "plaza", true);
            var water = Lib.Surf(null, 1, new Color(.12f, .11f, .13f), .04f, .3f, false, 0);
            K.Cylinder(c, 12, .9f, .1f, 32, Lib.ConcreteWarm, Lib.ConcreteWarm, "fountain", false);
            K.Cylinder(c, 10.8f, .95f, .9f, 32, water, water, null, false);
            K.Cylinder(c, 2.2f, 2.4f, .9f, 16, Lib.ConcreteWarm, Lib.Moss, "fountain", false);
            K.Cylinder(c + Vector3.up * 2.4f, 2.3f, 2.55f, 2.4f, 24, Lib.LedWarm, Lib.LedWarm, null, false);
            C.veg.Add(Vegetation.Kind.Blossom, c + Vector3.up * 2.4f, 1.5f);
            for (int k = 0; k < 10; k++)
            {
                float a = k / 10f * Mathf.PI * 2; var p = c + new Vector3(Mathf.Cos(a) * 34, 0, Mathf.Sin(a) * 30);
                K.Cylinder(p, .14f, 6.2f, .1f, 6, Lib.Dark, null, "post", false);
                K.Box(p + Vector3.up * 6.4f, new Vector3(.3f, .4f, .3f), Quaternion.identity, Lib.LedWarm);
                C.Wire(c + Vector3.up * 9.5f, p + Vector3.up * 6.2f, 1.4f, true);
            }
            K.Cylinder(c + Vector3.up * 2.4f, .2f, 9.8f, 2.4f, 6, Lib.Dark, null, null, false);
            foreach (var (px, pz) in new[] { (-72f, -26f), (72f, -26f), (-72f, 26f), (72f, 26f), (-44f, 0f), (44f, 0f) }) Planter(c + new Vector3(px, .1f, pz));
            for (int k = 0; k < 6; k++) { var p = c + new Vector3(-60 + k * 24, .12f, k % 2 == 0 ? -36 : 36); K.ChamferBox(p + Vector3.up * .3f, new Vector3(1.6f, .25f, .4f), Quaternion.identity, .08f, Lib.Dark, Lib.ConcreteWarm, "bench", false); }
            C.Billboard(c + new Vector3(0, 24, 44), Vector3.back, 28, 0, true);
            Spot("LANTERN PLAZA", c + new Vector3(0, .2f, 22), "", 11);
        }
        /// <summary>The HILLTOP SHRINE: a vine-hung gate, stone lanterns up a short path, blossom trees and a little pavilion with the best view.</summary>
        void Shrine(float x, float z)
        {
            Mark(x, z); var c = new Vector3(x, HILL, z);
            K.ChamferBox(c + new Vector3(0, .12f, 0), new Vector3(BH, .12f, BH), Quaternion.identity, .1f, Lib.ConcreteWarm, Lib.Moss, "plaza", true);
            var g = c + new Vector3(0, 0, -30);
            foreach (var sx in new[] { -1f, 1f }) K.ChamferBox(g + new Vector3(sx * 7.5f, 6.2f, 0), new Vector3(.7f, 6, .7f), Quaternion.identity, .15f, Lib.Pink, Lib.Pink, "gate", false);
            K.ChamferBox(g + new Vector3(0, 12.6f, 0), new Vector3(10.5f, .45f, .9f), Quaternion.identity, .15f, Lib.Pink, Lib.Moss, null, false);
            K.Box(g + new Vector3(0, 11.2f, 0), new Vector3(8.6f, .3f, .5f), Quaternion.identity, Lib.Pink);
            K.Strip(g + new Vector3(-10, 12.1f, -.95f), g + new Vector3(10, 12.1f, -.95f), Vector3.back, .2f, .05f, Lib.LedWarm);
            C.Drape(g + new Vector3(-10, 13, -1), g + new Vector3(10, 13, -1), Vector3.back, .9f, 7, .7f);
            for (int k = 0; k < 4; k++) foreach (var sx in new[] { -1f, 1f }) { var p = c + new Vector3(sx * 5.5f, .24f, -22 + k * 9); K.ChamferBox(p + Vector3.up * .7f, new Vector3(.45f, .7f, .45f), Quaternion.identity, .1f, Lib.ConcreteWarm, Lib.ConcreteWarm, "lantern", false); K.Box(p + Vector3.up * 1.6f, new Vector3(.35f, .25f, .35f), Quaternion.identity, Lib.LedWarm); }
            foreach (var (px, pz) in new[] { (-24f, -10f), (24f, -8f), (-20f, 22f), (22f, 24f) }) C.veg.Add(Vegetation.Kind.Blossom, c + new Vector3(px, .24f, pz), C.R(1.1f, 1.4f));
            var pv = c + new Vector3(0, .24f, 22);
            foreach (var (px, pz) in new[] { (-6f, -4f), (6f, -4f), (-6f, 4f), (6f, 4f) }) K.Cylinder(pv + new Vector3(px, 0, pz), .3f, pv.y + 4.6f, pv.y, 8, Lib.Dark, null, "post", false);
            K.ChamferBox(pv + new Vector3(0, 5, 0), new Vector3(8, .35f, 6), Quaternion.identity, .3f, Lib.Pink, Lib.Moss, null, false);
            C.AddRing(c + new Vector3(0, 16, -30), Vector3.forward, 5);
            Spot("HILLTOP SHRINE", c + new Vector3(0, .3f, -12), "", 11);
        }

        // ================================================================ roads
        /// <summary>A floating road: walls of height wallH(i, n, side) (0 = open), optional frame adjustment, LED edges.</summary>
        List<Frame> Road(IList<Vector3> cp, float width, System.Func<int, int, float, float> wallH, System.Func<int, int, Frame, Frame> adjust, string tag, bool grip)
        {
            var tr = new Track { closed = false }; var (pts, _) = TrackLevel.Resample(cp, false);
            for (int i = 0; i < pts.Count; i++) { tr.p.Add(pts[i]); tr.s.Add(i * 2); tr.w.Add(width); tr.flag.Add(0); }
            TrackLevel.Frames(tr);
            var F = new List<Frame>(); int n = tr.Count;
            for (int i = 0; i < n; i++) { var f = new Frame(tr.p[i], tr.r[i], tr.u[i], tr.s[i]); F.Add(adjust != null ? adjust(i, n, f) : f); }
            float hw = width / 2;
            IList<Vector2> Prof(int i)
            {
                float l = wallH(i, n, -1), r = wallH(i, n, 1);
                return new List<Vector2> { new(-hw - .6f, l + .05f), new(-hw, l), new(-hw, 0), new(hw, 0), new(hw, r), new(hw + .6f, r + .05f) };
            }
            K.Region(F[n / 2].p);
            K.Sweep(F, Prof, Lib.Asphalt, tag: tag, safe: true, grip: grip);
            K.Sweep(F, i => { var p = Prof(i); return new List<Vector2> { p[0], new(-hw - .6f, -1.3f), new(hw + .6f, -1.3f), p[5] }; }, Lib.ConcreteWarm, flip: true, collide: false);
            for (int i = 0; i + 2 < n; i += 2)
                foreach (var sd in new[] { -1f, 1f })
                {
                    float wh = wallH(i, n, sd); if (wh < .1f) continue;
                    K.Strip(F[i].p + F[i].r * sd * (hw - .02f) + F[i].u * .2f, F[i + 2].p + F[i + 2].r * sd * (hw - .02f) + F[i + 2].u * .2f, -F[i].r * sd, .1f, .02f, Lib.LedWarm);
                }
            return F;
        }
        static float GroundAt(Vector3 p) => p.z > CANAL ? H(p.z) : Mathf.Abs(p.z) < CANAL ? -5 : 0;
        void Skyway()
        {
            // out of canal town at the south end of street x = 0, round the south-west corner, north along the west edge,
            // over the canal, and in level onto Lantern Row at the top of the hill
            const float Y = 18, O = 334;
            var cp = new List<Vector3> { new(0, .06f, -226), new(0, 1.5f, -246), new(0, 8, -276), new(0, 15, -302), new(-10, Y, -324), new(-40, Y, -O), new(-120, Y, -O), new(-220, Y, -O), new(-300, Y, -O), new(-324, Y, -324),
                new(-O, Y, -300), new(-O, Y, -156), new(-O, Y, -40), new(-O, Y, 10), new(-O, 18.6f, 45), new(-O, 19.5f, 70), new(-O, 20.2f, 94) };
            skywayCp = cp; var F = Road(cp, 16, (i, n, sd) => i > n - 6 ? 0 : 1.05f, null, "skyway", false);
            for (int i = 6; i < F.Count - 6; i += 15)
            {
                var f = F[i]; float gy = GroundAt(f.p); if (f.p.y - 1.3f - gy < 3) continue;
                K.ChamferBox(new Vector3(f.p.x, (f.p.y - 1.3f + gy) / 2, f.p.z), new Vector3(1.8f, (f.p.y - 1.3f - gy) / 2, 1.8f), Quaternion.LookRotation(Vector3.Cross(f.r, Vector3.up)), .3f, Lib.Concrete, null, "pillar", false);
                if (i % 30 == 6) C.Drape(f.p - f.r * 8.6f - Vector3.up * 1.2f - Vector3.Cross(Vector3.up, f.r) * 5, f.p - f.r * 8.6f - Vector3.up * 1.2f + Vector3.Cross(Vector3.up, f.r) * 5, -f.r, .8f, f.p.y - 3 - gy, .8f);
            }
            Spot("OVERPASS PARK", new Vector3(-O, Y, -156), "SKYWAY", 10);
            for (int k = 0; k < 4; k++) C.veg.Add(Vegetation.Kind.Blossom, new Vector3(-O - 12, 0, -170 + k * 9), 1.1f);
        }

        // ================================================================ THE DRUM
        void Drum()
        {
            Mark(drumC.x, drumC.z); var c = drumC; const float RW = 34, R = 27, TOP = 30, BANK = 55;
            float door0 = -48 * Mathf.Deg2Rad, door1 = -22 * Mathf.Deg2Rad;
            for (int part = 0; part < 2; part++)
            {
                var F = new List<Frame>(); int N = 96;
                for (int k = 0; k <= N; k++)
                {
                    float a = k / (float)N * Mathf.PI * 2; if (part == 0 && a > door0 + Mathf.PI * 2 - .001f) break;
                    float aa = part == 0 ? door1 + k / (float)N * (Mathf.PI * 2 - (door1 - door0)) : a; var d = new Vector3(Mathf.Cos(aa), 0, Mathf.Sin(aa));
                    F.Add(new Frame(c + d * RW, d, Vector3.up, aa * RW));
                }
                float y0 = part == 0 ? .2f : 9, y1 = part == 0 ? 9 : 36;
                var prof = new List<Vector2> { new(0, y0), new(0, y1), new(1.2f, y1), new(1.2f, y0) };
                K.Sweep(F, _ => prof, Lib.Facade, tag: "wall", safe: false, uvU: .4f);
            }
            for (int k = 0; k < 10; k++) { float a = k / 10f * Mathf.PI * 2 + .3f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var al = Vector3.Cross(Vector3.up, d); C.Drape(c + d * (RW + 1.6f) + Vector3.up * 35.6f - al * 9, c + d * (RW + 1.6f) + Vector3.up * 35.6f + al * 9, d, .9f, 30, 1); }
            C.Billboard(c + new Vector3(-RW - 1.8f, 24, 0), Vector3.left, 22, 3, true);
            var cp = new List<Vector3> { c + new Vector3(R, .26f, -52), c + new Vector3(R, .3f, -36) };
            int n = 3 * 32;
            for (int k = 0; k <= n; k++) { float a = k / 32f * Mathf.PI * 2; cp.Add(c + new Vector3(Mathf.Cos(a) * R, .3f + (TOP - .3f) * Mathf.SmoothStep(0, 1, k / (float)n), Mathf.Sin(a) * R)); }
            Road(cp, 10, (i, cnt, sd) => sd < 0 && i > cnt - 18 ? 0 : (sd < 0 ? .4f : 1.2f), (i, cnt, f) =>
            {
                float ease = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(14, 34, i)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(cnt - 34, cnt - 10, i)));
                var inward = c - f.p; inward.y = 0; inward.Normalize(); var t = Vector3.Cross(f.r, f.u);
                var u = (Vector3.up * Mathf.Cos(BANK * Mathf.Deg2Rad * ease) + inward * Mathf.Sin(BANK * Mathf.Deg2Rad * ease)); u = (u - t * Vector3.Dot(u, t)).normalized;
                var r = Vector3.Cross(u, t).normalized; if (Vector3.Dot(r, f.r) < 0) r = -r;
                return new Frame(f.p, r, u, f.s);
            }, "drum", true);
            K.Cylinder(c, R - 5, TOP, TOP - .8f, 32, Lib.ConcreteWarm, Lib.ConcreteWarm, "nest", true);
            K.Cylinder(c, 3, TOP - .8f, .2f, 12, Lib.Dark, null, "pillar", false);
            for (int k = 0; k < 6; k++) { float a = k / 6f * Mathf.PI * 2; C.veg.Add(Vegetation.Kind.Shrub, c + new Vector3(Mathf.Cos(a) * 14, TOP, Mathf.Sin(a) * 14), 1); }
            C.AddRing(c + Vector3.up * 20, Vector3.right, 6);
            Spot("THE DRUM", c + Vector3.up * TOP, "UP THE DRUM WALL", 11, false, cp[0] + new Vector3(0, 0, -6));
        }

        // ================================================================ details, stunts, life
        void Wires()
        {
            for (int k = 0; k < 40; k++)
            {
                float s = new[] { -208f, -104f, 104f, 208f }[k % 4], t = B[(k / 4) % 6] + C.R(-26, 26); bool alongX = k % 2 == 0;
                if (!alongX && Mathf.Abs(t) < CANAL + 4) continue;
                var a = alongX ? new Vector3(s - 12.5f, 0, t) : new Vector3(t, 0, s - 12.5f); var b = alongX ? new Vector3(s + 12.5f, 0, t) : new Vector3(t, 0, s + 12.5f);
                if (Mathf.Abs(a.z) < CANAL + 2 || Mathf.Abs(b.z) < CANAL + 2) continue;
                a.y = H(a.z) + 7.5f; b.y = H(b.z) + 7.5f;
                C.Wire(a, b, 1.2f, true);
            }
            // LANTERN ROW: the hill's brow street strung end to end with lanterns
            for (float x = -338; x <= 338; x += 26) { if (NearStreet(x, 14)) continue; C.Wire(new Vector3(x, HILL + 8, 92.5f), new Vector3(x + 6, HILL + 8, 115.5f), 1.6f, true); }
        }
        /// <summary>
        /// The intentional bits: THE GRAND AXIS (street x = 0) — blossom trees in pairs from Lantern Plaza to the canal and up the
        /// hill, crowned at the crest by the LANTERN GATE, which you can see from the plaza; lantern posts in a steady rhythm along
        /// the main streets; and LANTERN ROW strung end to end.
        /// </summary>
        void Streetscape()
        {
            // the axis: paired blossoms every 20 m on both kerbs
            for (float z = -300; z < 340; z += 20)
            {
                if (Mathf.Abs(z) < CANAL + 6 || (z > -200 && z < -112) || (z > 88 && z < 120)) continue;
                foreach (var sx in new[] { -1f, 1f }) C.veg.Add(Vegetation.Kind.Blossom, new Vector3(sx * 15.5f, H(z) + .2f, z), C.R(.85f, 1.05f));
            }
            // THE LANTERN GATE at the crest of the axis
            float gz = Z1 + 1;
            foreach (var sx in new[] { -1f, 1f })
            {
                K.ChamferBox(new Vector3(sx * 14.2f, HILL + 7, gz), new Vector3(.85f, 7, .85f), Quaternion.identity, .2f, Lib.Pink, Lib.Pink, "gate", false);
                K.ChamferBox(new Vector3(sx * 14.2f, HILL + .6f, gz), new Vector3(1.2f, .6f, 1.2f), Quaternion.identity, .15f, Lib.ConcreteWarm, Lib.ConcreteWarm, "gate", false);
            }
            K.ChamferBox(new Vector3(0, HILL + 14.6f, gz), new Vector3(18.5f, .6f, 1.1f), Quaternion.identity, .2f, Lib.Pink, Lib.Moss, null, false);
            K.Box(new Vector3(0, HILL + 12.4f, gz), new Vector3(15, .35f, .6f), Quaternion.identity, Lib.Pink);
            K.Strip(new Vector3(-16, HILL + 13.9f, gz - 1.15f), new Vector3(16, HILL + 13.9f, gz - 1.15f), Vector3.back, .22f, .05f, Lib.LedWarm);
            for (int k = 0; k < 5; k++) { float x = -9 + k * 4.5f; K.Box(new Vector3(x, HILL + 11.4f, gz), new Vector3(.01f, .6f, .01f), Quaternion.identity, Lib.Dark); K.ChamferBox(new Vector3(x, HILL + 10.5f, gz), new Vector3(.45f, .6f, .45f), Quaternion.identity, .15f, Lib.LedWarm, Lib.LedWarm, null, false); }
            C.Drape(new Vector3(-18, HILL + 15.2f, gz - 1.2f), new Vector3(18, HILL + 15.2f, gz - 1.2f), Vector3.back, .75f, 6, .8f);
            // lantern posts: a steady 26 m rhythm on both kerbs of the main streets
            void Post(Vector3 p)
            {
                K.Cylinder(p, .1f, p.y + 5.4f, p.y, 6, Lib.Dark, null, "post", false);
                K.Box(p + new Vector3(0, 5.4f, 0), new Vector3(.08f, .06f, .08f), Quaternion.identity, Lib.Dark);
                K.ChamferBox(p + new Vector3(0, 5.85f, 0), new Vector3(.28f, .38f, .28f), Quaternion.identity, .1f, Lib.LedWarm, Lib.Dark, null, false);
            }
            foreach (var z in new[] { -104f, 104f, 208f })
                for (float x = -338; x <= 338; x += 26) { if (NearStreet(x, 16)) continue; foreach (var sd in new[] { -1f, 1f }) Post(new Vector3(x, H(z + sd * 13.3f) + .2f, z + sd * 13.3f)); }
            foreach (var x in new[] { -208f, 208f })
                for (float z = -338; z <= 338; z += 26) { if (Mathf.Abs(z) < CANAL + 8 || Mathf.Abs(Mathf.Abs(z) - 104) < 16 || Mathf.Abs(z - 208) < 16 || Mathf.Abs(z + 208) < 16) continue; foreach (var sd in new[] { -1f, 1f }) Post(new Vector3(x + sd * 13.3f, H(z) + .2f, z)); }
        }
        void Stunts()
        {
            // speed strips at the foot of two hill streets: hit them flat out and the crest throws you onto Lantern Row
            C.AddPad(new Vector3(0, .04f, -44), Vector3.forward, 40); C.AddPad(new Vector3(-208, .04f, -44), Vector3.forward, 38);
            C.AddRing(new Vector3(0, HILL + 8, 100), Vector3.forward, 6); C.AddRing(new Vector3(-208, HILL + 8, 100), Vector3.forward, 6);
            // and one at the top of x = 104 pointing downhill: off the brow, over the slope, onto the blossom bridge
            C.AddPad(new Vector3(104, HILL + .04f, 134), Vector3.back, 34);
            foreach (var x in HUMPS) C.AddRing(new Vector3(x, 9, 0), Vector3.forward, 6);
            // kickers: one down an avenue in canal town, one on the hill aimed at the crest
            K.Prism(CityLevel.Curve(20, 20, 7), 10, new Vector3(-104, .05f, -150), 0, Lib.ConcreteWarm, Lib.ConcreteWarm, "kicker"); C.AddRing(new Vector3(-104, 11, -110), Vector3.forward, 6);
            K.Strip(new Vector3(-109, .3f, -150), new Vector3(-99, .3f, -150), Vector3.up, .15f, .04f, Lib.LedWarm);
            K.Prism(CityLevel.Curve(20, 20, 7), 10, new Vector3(208, HILL + .05f, 160), 180, Lib.ConcreteWarm, Lib.ConcreteWarm, "kicker"); C.AddRing(new Vector3(208, HILL + 12, 118), Vector3.back, 6);
            K.Strip(new Vector3(203, HILL + .3f, 160), new Vector3(213, HILL + .3f, 160), Vector3.up, .15f, .04f, Lib.LedWarm);
            C.AddPad(new Vector3(-104, .04f, -190), Vector3.forward, 36);
        }
        void Life()
        {
            if (C.amb == null) return;
            foreach (var (r, y, n, sp) in new[] { (220f, 110f, 14, 34f), (300f, 140f, 16, -38f), (160f, 160f, 10, 30f) })
            {
                var lane = new List<Vector3>(); for (int i = 0; i < 48; i++) { float a = i / 48f * Mathf.PI * 2; lane.Add(new Vector3(Mathf.Sin(a) * r, y + Mathf.Sin(a * 3) * 5, Mathf.Cos(a) * r)); }
                C.amb.AddLane(lane, n, sp);
            }
            foreach (var c in new[] { new Vector3(-100, 80, 100), new Vector3(150, 95, -80), new Vector3(0, 120, 250) }) C.amb.AddFlock(c, C.R(25, 40), C.rng.Next(10, 16));
            C.amb.petals = true;
        }
    }
}
