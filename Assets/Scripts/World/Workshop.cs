using System.Collections.Generic;
using UnityEngine;

namespace VoidStunts
{
    /// <summary>
    /// THE WORKSHOP — the menu and garage live here, not on a race track. A concrete-and-steel custom shop at dusk: the car on a
    /// lit turntable in the middle, pendant lamps, a pegboard wall of tools, a rack of spare rims and tyres, a workbench, a red tool
    /// chest, shelves of crates and paint, a neon VOID STUNTS sign, vines creeping in, and one long window looking out over the
    /// dusk city (the user's favourite frame, painted on a far plate). Built once at boot, far above every level.
    /// </summary>
    public static class Workshop
    {
        public static readonly Vector3 O = new(0, 1000, 0);      // where it sits in the world
        public const float X0 = -11, X1 = 11, Z0 = -10, Z1 = 11, HGT = 6.6f;
        public static Transform root; static readonly List<Light> lights = new(); public static System.Action<MeshKit, LevelContext> beforeBuild;   // (harness preview hook)

        public static Transform Build(Transform parent, Camera cam)
        {
            root = new GameObject("Workshop").transform; root.SetParent(parent, false); root.position = O;
            var veg = root.gameObject.AddComponent<Vegetation>(); veg.Init(cam, 77);
            var ctx = new LevelContext { kit = new MeshKit(root), veg = veg, root = root, rng = new System.Random(4242) };
            var K = ctx.kit; K.chunkSize = 60;
            Vector3 P(float x, float y, float z) => O + new Vector3(x, y, z);
            var floor = Lib.Surf("concrete", .5f, new Color(.42f, .4f, .41f), .55f, 0, true, 1, .3f); floor.name = "ShopFloor";
            var paintLine = Lib.Solid(new Color(.86f, .8f, .66f), .8f, 0); var wood = Lib.Solid(new Color(.5f, .36f, .24f), .7f, 0); var red = Lib.Solid(new Color(.72f, .12f, .1f), .35f, .2f);
            var panel = Lib.Solid(new Color(.2f, .19f, .21f), .7f, 0); var ceil = Lib.Solid(new Color(.1f, .095f, .105f), .9f, 0); var rubber = Lib.Solid(new Color(.08f, .08f, .085f), .85f, 0);
            var brass = Lib.Solid(new Color(.78f, .6f, .34f), .3f, 1); var cream = Lib.Solid(new Color(.88f, .84f, .76f), .75f, 0);

            // ---- the shell: floor, walls, ceiling and its beams
            K.Box(P(0, -.25f, .5f), new Vector3(X1 + .5f, .25f, (Z1 - Z0) / 2 + .5f), Quaternion.identity, floor, floor, floor, "floor", true);
            K.Box(P(0, HGT + .2f, .5f), new Vector3(X1 + .5f, .2f, (Z1 - Z0) / 2 + .5f), Quaternion.identity, ceil);
            for (float x = -9; x <= 9.1f; x += 3) K.Box(P(x, HGT - .3f, .5f), new Vector3(.14f, .3f, (Z1 - Z0) / 2), Quaternion.identity, Lib.Steel);
            K.Box(P(0, HGT - .7f, 0), new Vector3(X1, .08f, .08f), Quaternion.identity, Lib.Steel);
            // back wall (+z): board-formed concrete with a dark panel band
            K.Box(P(0, HGT / 2, Z1 + .25f), new Vector3(X1 + .5f, HGT / 2, .25f), Quaternion.identity, Lib.Concrete);
            K.Box(P(0, 1.1f, Z1 - .02f), new Vector3(X1, 1.1f, .04f), Quaternion.identity, panel);
            // right wall (+x): a roll-up door, half open, light spilling under it
            K.Box(P(X1 + .25f, HGT / 2, .5f), new Vector3(.25f, HGT / 2, (Z1 - Z0) / 2 + .5f), Quaternion.identity, Lib.Concrete);
            for (float y = 1.3f; y < 5.2f; y += .22f) K.Box(P(X1 - .06f, y, 1), new Vector3(.04f, .1f, 3.6f), Quaternion.identity, Lib.Steel);
            K.Box(P(X1 - .05f, .6f, 1), new Vector3(.02f, .6f, 3.6f), Quaternion.identity, Lib.LedWarm);
            // front wall (−z)
            K.Box(P(0, HGT / 2, Z0 - .25f), new Vector3(X1 + .5f, HGT / 2, .25f), Quaternion.identity, Lib.Concrete);
            // left wall (−x): the long window over the city
            float wy0 = 1.1f, wy1 = 5.2f, wz0 = -6, wz1 = 7;
            K.Box(P(X0 - .25f, wy0 / 2, .5f), new Vector3(.25f, wy0 / 2, (Z1 - Z0) / 2 + .5f), Quaternion.identity, Lib.Concrete);
            K.Box(P(X0 - .25f, (wy1 + HGT) / 2, .5f), new Vector3(.25f, (HGT - wy1) / 2, (Z1 - Z0) / 2 + .5f), Quaternion.identity, Lib.Concrete);
            K.Box(P(X0 - .25f, (wy0 + wy1) / 2, (Z0 + wz0) / 2), new Vector3(.25f, (wy1 - wy0) / 2, (wz0 - Z0) / 2), Quaternion.identity, Lib.Concrete);
            K.Box(P(X0 - .25f, (wy0 + wy1) / 2, (wz1 + Z1) / 2), new Vector3(.25f, (wy1 - wy0) / 2, (Z1 - wz1) / 2), Quaternion.identity, Lib.Concrete);
            for (float z = wz0; z <= wz1 + .01f; z += (wz1 - wz0) / 5) K.Box(P(X0, (wy0 + wy1) / 2, z), new Vector3(.08f, (wy1 - wy0) / 2, .06f), Quaternion.identity, Lib.Dark);
            K.Box(P(X0, 3.4f, (wz0 + wz1) / 2), new Vector3(.08f, .05f, (wz1 - wz0) / 2), Quaternion.identity, Lib.Dark);
            K.Box(P(X0 + .3f, wy0 - .05f, (wz0 + wz1) / 2), new Vector3(.35f, .06f, (wz1 - wz0) / 2 + .2f), Quaternion.identity, Lib.ConcreteWarm);
            // the view: the dusk frame on a far plate (unlit), a soft rose spill coming in
            var view = Resources.Load<Texture2D>("Textures/workshop_view");
            var vm = new Material(Lib.Emissive) { name = "View" }; if (view != null) vm.SetTexture("_BaseMap", view); vm.SetColor("_BaseColor", Color.white); vm.SetFloat("_Intensity", 1.05f);
            var pm = new Geo.M(); float hw = 18.5f, hh = 10.5f;
            pm.v.AddRange(new[] { new Vector3(0, -hh, -hw), new Vector3(0, -hh, hw), new Vector3(0, hh, hw), new Vector3(0, hh, -hw) }); for (int i = 0; i < 4; i++) pm.n.Add(Vector3.right);
            pm.uv.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }); pm.t.AddRange(new[] { 0, 1, 2, 0, 2, 3 });
            Geo.Obj("View", root, Geo.Finish(pm), vm, new Vector3(X0 - 16, 3.4f, .5f), default, false);
            // ---- the turntable
            K.Cylinder(P(0, 0, 0), 3.6f, .07f, -.02f, 64, Lib.Graphite, Lib.Graphite, "floor", true);
            var ring = new List<Vector3>(); for (int i = 0; i <= 96; i++) { float a = i / 96f * Mathf.PI * 2; ring.Add(P(Mathf.Cos(a) * 3.62f, .05f, Mathf.Sin(a) * 3.62f)); }
            K.Tube(ring, .025f, 6, Lib.LedWarm);
            var ring2 = new List<Vector3>(); for (int i = 0; i <= 96; i++) { float a = i / 96f * Mathf.PI * 2; ring2.Add(P(Mathf.Cos(a) * 2.9f, .075f, Mathf.Sin(a) * 2.9f)); }
            K.Tube(ring2, .008f, 4, Lib.Steel);
            // bay lines painted round it
            foreach (var sx in new[] { -1f, 1f }) K.Box(P(sx * 4.6f, .006f, .5f), new Vector3(.06f, .006f, 6.5f), Quaternion.identity, paintLine);
            K.Box(P(0, .006f, -6), new Vector3(4.66f, .006f, .06f), Quaternion.identity, paintLine);
            // ---- pendant lamps over the car (and real light from them)
            foreach (var (x, z) in new[] { (-2.4f, -1.2f), (2.4f, -1.2f), (0f, 2.2f) })
            {
                K.Cylinder(P(x, HGT - 1.25f, z), .015f, HGT - .4f, HGT - 1.25f, 4, Lib.Dark, null, null, false);
                K.Cylinder(P(x, HGT - 1.6f, z), .55f, HGT - 1.25f, HGT - 1.62f, 24, Lib.Dark, Lib.Dark, null, false);
                K.Cylinder(P(x, HGT - 1.66f, z), .3f, HGT - 1.6f, HGT - 1.7f, 16, Lib.LedWarm, Lib.LedWarm, null, false);
                AddLight(P(x, HGT - 1.9f, z), new Color(1f, .78f, .58f), 4.2f, 11);
            }
            AddLight(P(X0 + 2, 3, .5f), new Color(1f, .55f, .62f), 2.6f, 12);   // the dusk coming through the window
            AddLight(P(X1 - 2, 1, 1), new Color(1f, .7f, .45f), 1.6f, 7);        // the gap under the door
            AddLight(P(0, 2.5f, Z0 + 2), new Color(.65f, .72f, 1f), 1.1f, 10);  // cool fill from the bench side
            // strip lights along the beams
            for (float x = -9; x <= 9.1f; x += 6) K.Box(P(x, HGT - .62f, .5f), new Vector3(.05f, .02f, 6), Quaternion.identity, Lib.LedWarm);

            // ---- back wall: the neon sign, the pegboard of tools, the rim rack
            ctx.Sign(P(-3.4f, 0, Z1 - .05f), Vector3.back, 3.6f, "VOID STUNTS", 0, false);
            K.Box(P(-6.5f, 3.6f, Z1 - .06f), new Vector3(2.6f, 1.1f, .03f), Quaternion.identity, cream);
            var r = new System.Random(9);
            for (int i = 0; i < 22; i++)
            {
                float x = -8.7f + (i % 11) * .42f, y = i < 11 ? 4.2f : 3.1f, len = .35f + (float)r.NextDouble() * .5f;
                K.Box(P(x, y - len / 2, Z1 - .1f), new Vector3(.025f, len / 2, .02f), Quaternion.Euler(0, 0, (float)r.NextDouble() * 8 - 4), i % 4 == 0 ? red : Lib.Steel);
                K.Box(P(x, y - len - .03f, Z1 - .1f), new Vector3(.06f, .04f, .025f), Quaternion.identity, i % 3 == 0 ? Lib.Dark : Lib.Steel);
            }
            // rim rack: the garage's wheel designs hung on the wall
            for (int i = 0; i < 4; i++)
            {
                var c = new Vector3(3.2f + i * 1.45f, 3.9f, Z1 - .35f) ;
                Geo.Obj("RackTyre", root, Geo.Torus(.5f, .17f, 12, 32), rubber, c, default, true);
                Geo.Obj("RackRim", root, Geo.Circle(.36f, 32), i % 2 == 0 ? Lib.Alu : brass, c + new Vector3(0, 0, -.08f), new Vector3(0, Mathf.PI, 0), true);
                for (int k = 0; k < 5; k++) { float a = k / 5f * Mathf.PI * 2 + i; Geo.Obj("Spoke", root, Geo.Box(.05f, .3f, .02f), Lib.Graphite, c + new Vector3(Mathf.Cos(a) * .15f, Mathf.Sin(a) * .15f, -.1f), new Vector3(0, 0, a - Mathf.PI / 2), true); }
            }
            for (int i = 0; i < 3; i++) Geo.Obj("Stack", root, Geo.Torus(.46f, .16f, 12, 32), rubber, new Vector3(8.6f, .17f + i * .33f, 8.6f), new Vector3(Mathf.PI / 2, 0, 0), true);
            // ---- front wall: workbench, red tool chest, shelves
            K.ChamferBox(P(-4, .95f, Z0 + .6f), new Vector3(2.4f, .06f, .55f), Quaternion.identity, .02f, wood, wood, "bench", false);
            foreach (var sx in new[] { -2.2f, 2.2f }) K.Box(P(-4 + sx, .45f, Z0 + .6f), new Vector3(.05f, .45f, .5f), Quaternion.identity, Lib.Dark);
            K.ChamferBox(P(-5.2f, 1.18f, Z0 + .55f), new Vector3(.4f, .18f, .2f), Quaternion.identity, .03f, red, red, null, false);
            K.Box(P(-3.2f, 1.06f, Z0 + .5f), new Vector3(.35f, .02f, .25f), Quaternion.Euler(0, 12, 0), Lib.Dark);
            K.Box(P(-3.2f, 1.25f, Z0 + .38f), new Vector3(.35f, .2f, .015f), Quaternion.Euler(-15, 12, 0), Lib.LedTeal);
            K.Cylinder(P(-2.3f, .98f, Z0 + .5f), .1f, 1.5f, .98f, 8, Lib.Dark, null, null, false); K.Cylinder(P(-2.3f, 1.5f, Z0 + .5f), .18f, 1.62f, 1.5f, 12, Lib.LedWarm, Lib.Dark, null, false);
            K.ChamferBox(P(1.2f, .7f, Z0 + .45f), new Vector3(.8f, .7f, .38f), Quaternion.identity, .04f, red, red, "chest", false);
            for (int i = 0; i < 5; i++) K.Box(P(1.2f, .25f + i * .27f, Z0 + .84f), new Vector3(.7f, .008f, .01f), Quaternion.identity, Lib.Steel);
            for (int s = 0; s < 3; s++)
            {
                float y = .9f + s * 1.25f; K.Box(P(6.2f, y, Z0 + .4f), new Vector3(3.2f, .03f, .35f), Quaternion.identity, Lib.Steel);
                for (int i = 0; i < 7; i++)
                {
                    float x = 3.4f + i * .82f + (float)r.NextDouble() * .2f; int kind = r.Next(3);
                    if (kind == 0) K.ChamferBox(P(x, y + .22f, Z0 + .4f), new Vector3(.3f, .19f, .26f), Quaternion.Euler(0, (float)r.NextDouble() * 10, 0), .02f, wood, wood, null, false);
                    else if (kind == 1) K.Cylinder(P(x, y, Z0 + .4f), .12f, y + .3f, y + .03f, 12, new[] { cream, red, Lib.Pink, Lib.Steel }[r.Next(4)], Lib.Steel, null, false);
                    else K.ChamferBox(P(x, y + .14f, Z0 + .4f), new Vector3(.22f, .11f, .2f), Quaternion.identity, .02f, Lib.Dark, Lib.Dark, null, false);
                }
            }
            foreach (var sx in new[] { 3f, 9.4f }) K.Box(P(sx, 2.2f, Z0 + .4f), new Vector3(.04f, 2.2f, .04f), Quaternion.identity, Lib.Steel);
            // ---- more of a working shop: lightbox posters, a parts shelf, an engine on a stand, a tool cart, crates, a banner, a lift
            Mesh QuadV(float w, float h) { var m = new Geo.M(); m.v.AddRange(new[] { new Vector3(-w / 2, -h / 2, 0), new Vector3(w / 2, -h / 2, 0), new Vector3(w / 2, h / 2, 0), new Vector3(-w / 2, h / 2, 0) }); for (int i = 0; i < 4; i++) m.n.Add(Vector3.back); m.uv.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }); m.t.AddRange(new[] { 0, 1, 2, 0, 2, 3 }); return Geo.Finish(m); }
            foreach (var (x, ad) in new[] { (1.6f, 2), (8.6f, 5) })
            {
                K.Box(P(x, 3.0f, Z1 - .06f), new Vector3(1.32f, .78f, .04f), Quaternion.identity, Lib.Dark);
                Geo.Obj("Poster", root, QuadV(2.5f, 1.4f), Lib.Ad(ad), new Vector3(x, 3.0f, Z1 - .11f), new Vector3(0, Mathf.PI, 0), false);
            }
            K.Box(P(X1 - .06f, 3.3f, -6.2f), new Vector3(.04f, .8f, 1.4f), Quaternion.identity, Lib.Dark);
            Geo.Obj("Poster", root, QuadV(2.6f, 1.45f), Lib.Ad(6), new Vector3(X1 - .11f, 3.3f, -6.2f), new Vector3(0, -Mathf.PI / 2, 0), false);
            // tall parts shelf in the back-right corner
            for (int sIdx = 0; sIdx < 4; sIdx++)
            {
                float y = .3f + sIdx * 1.15f; K.Box(P(X1 - .6f, y, 6.4f), new Vector3(.45f, .03f, 2.2f), Quaternion.identity, Lib.Steel);
                for (int i = 0; i < 4; i++) { float z = 4.6f + i * 1.15f; int kind = (sIdx + i) % 3; if (kind == 0) K.ChamferBox(P(X1 - .6f, y + .22f, z), new Vector3(.35f, .19f, .4f), Quaternion.identity, .02f, wood, wood, null, false); else if (kind == 1) K.Cylinder(P(X1 - .6f, y + .03f, z), .3f, y + .25f, y + .03f, 16, rubber, rubber, null, false); else K.ChamferBox(P(X1 - .6f, y + .16f, z), new Vector3(.3f, .13f, .35f), Quaternion.identity, .02f, red, red, null, false); }
            }
            foreach (var z in new[] { 4.1f, 8.7f }) K.Box(P(X1 - .6f, 2.2f, z), new Vector3(.04f, 2.2f, .04f), Quaternion.identity, Lib.Steel);
            // an engine block on a stand
            var eng = P(-7.2f, 0, 4.2f);
            K.Box(eng + new Vector3(0, .35f, 0), new Vector3(.05f, .35f, .05f), Quaternion.identity, Lib.Dark); K.Box(eng + new Vector3(0, .04f, 0), new Vector3(.4f, .04f, .4f), Quaternion.identity, Lib.Dark);
            K.ChamferBox(eng + new Vector3(0, .95f, 0), new Vector3(.45f, .28f, .3f), Quaternion.Euler(0, 30, 0), .06f, Lib.Steel, Lib.Steel, null, false);
            for (int i = 0; i < 3; i++) K.Cylinder(eng + new Vector3(-.25f + i * .25f, 1.22f, 0), .09f, eng.y + 1.42f, eng.y + 1.2f, 10, brass, brass, null, false);
            K.Cylinder(eng + new Vector3(.48f, .95f, 0), .16f, eng.y + 1.08f, eng.y + .82f, 12, Lib.LedTeal, Lib.Dark, null, false);
            // a rolling tool cart by the turntable
            var cart = P(4.4f, 0, -3.4f);
            K.ChamferBox(cart + new Vector3(0, .55f, 0), new Vector3(.45f, .4f, .3f), Quaternion.Euler(0, -20, 0), .04f, red, red, null, false);
            K.Box(cart + new Vector3(0, .97f, 0), new Vector3(.47f, .02f, .32f), Quaternion.Euler(0, -20, 0), Lib.Steel);
            for (int i = 0; i < 3; i++) K.Box(cart + new Vector3(-.2f + i * .2f, 1.02f, 0), new Vector3(.02f, .03f, .14f), Quaternion.Euler(0, -20 + i * 15, 0), Lib.Steel);
            // crate stacks and a tyre pile along the walls
            foreach (var (x, z, n) in new[] { (-9.2f, 9.2f, 3), (6.6f, -8.6f, 2), (-9.6f, -3.8f, 2) })
                for (int i = 0; i < n; i++) K.ChamferBox(P(x + (i % 2) * .15f, .32f + i * .62f, z), new Vector3(.45f, .3f, .4f), Quaternion.Euler(0, i * 9, 0), .03f, wood, wood, null, false);
            // a long pink banner hanging from a beam, and a two-post lift in the far corner
            K.Box(P(-3, HGT - 1.5f, 8.8f), new Vector3(2.4f, .9f, .02f), Quaternion.identity, Lib.Pink); K.Box(P(-3, HGT - .62f, 8.8f), new Vector3(2.5f, .03f, .04f), Quaternion.identity, Lib.Dark);
            foreach (var x in new[] { -9.6f, -5.6f }) { K.Box(P(x, 2.2f, -7.8f), new Vector3(.18f, 2.2f, .18f), Quaternion.identity, new Material(red) { name = "Lift" }); K.Box(P(x + (x < -7 ? .6f : -.6f), 1.2f, -7.8f), new Vector3(.6f, .05f, .12f), Quaternion.identity, Lib.Steel); }
            K.Box(P(-7.6f, 4.45f, -7.8f), new Vector3(2.2f, .08f, .15f), Quaternion.identity, Lib.Dark);
            // ---- life: potted plants, vines spilling from the beams and the window, a blossom branch
            foreach (var (x, z, k) in new[] { (X0 + 1f, wz1 + 1.4f, 0), (X0 + 1f, wz0 - 1.4f, 1), (X1 - 1.2f, Z1 - 1.2f, 0), (-9.5f, Z0 + 1.2f, 1) })
            {
                K.Cylinder(P(x, 0, z), .45f, .6f, 0, 16, cream, Lib.Moss, null, false);
                veg.Add(k == 0 ? Vegetation.Kind.Broadleaf : Vegetation.Kind.Blossom, P(x, .6f, z), k == 0 ? .28f : .3f);
            }
            ctx.Drape(P(X0 + .15f, wy1 + .15f, wz0), P(X0 + .15f, wy1 + .15f, wz1), Vector3.right, .8f, 2.4f, .45f);
            for (float x = -9; x <= 9.1f; x += 6) ctx.Drape(P(x - 1.2f, HGT - .65f, Z1 - .5f), P(x + 1.2f, HGT - .65f, Z1 - .5f), Vector3.back, .6f, 1.8f, .4f);
            beforeBuild?.Invoke(K, ctx); K.Build(true);
            return root;
        }
        static void AddLight(Vector3 p, Color c, float intensity, float range)
        {
            var go = new GameObject("ShopLight"); go.transform.SetParent(root, false); go.transform.position = p;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None; lights.Add(l);
        }
        public static void SetActive(bool on) { if (root) root.gameObject.SetActive(on); }
    }
}
