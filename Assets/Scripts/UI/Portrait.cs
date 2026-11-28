using System.Collections.Generic;
using UnityEngine;

namespace VoidStunts
{
    /// <summary>Little painted portraits for the dialogue card, drawn from a PersonLook with soft-edged shapes (cached per look).</summary>
    public static class Portrait
    {
        static readonly Dictionary<PersonLook, Texture2D> cache = new();
        const int S = 96;

        public static Texture2D For(PersonLook L)
        {
            if (L == null) L = new PersonLook();
            if (cache.TryGetValue(L, out var t) && t != null) return t;
            var px = new Color[S * S]; var bg = Color.Lerp(L.accent, new Color(.1f, .1f, .12f), .55f);
            Color skinD = L.skin * .82f; skinD.a = 1; var dark = new Color(.08f, .07f, .08f); var blush = Color.Lerp(L.skin, new Color(1f, .45f, .5f), .55f);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (x + .5f) / S * 2 - 1, v = (y + .5f) / S * 2 - 1;   // −1…1, v up
                float frame = Mathf.Sqrt(u * u + v * v); if (frame > 1) { px[y * S + x] = Color.clear; continue; }
                Color c = bg * (1.05f - .25f * (v + 1) / 2); c.a = 1;
                // shoulders and body
                c = Over(c, L.top, Ell(u, v + 1.05f, .78f, .55f));
                if (L.extra == 1) c = Over(c, L.accent, Box(u, v + .95f, .26f, .35f));
                if (L.extra == 3) c = Over(c, L.accent, Ell(u, v + .52f, .34f, .1f));
                // long hair behind the head
                if (L.hairStyle == 3) c = Over(c, L.hair, Box(u, v + .2f, .42f, .4f));
                if (L.hairStyle == 0) c = Over(c, L.hair, Box(u, v - .02f, .44f, .3f));
                c = Over(c, L.skin, Box(u, v + .48f, .1f, .12f));                       // neck
                c = Over(c, L.skin, Ell(u, v - .08f, .4f, .44f));                       // head
                c = Over(c, skinD, Ell(u + .02f, v + .3f, .32f, .08f) * .35f);         // jaw shade
                // hair
                switch (L.hairStyle)
                {
                    case 0: case 3: c = Over(c, L.hair, Cap(u, v - .08f, .43f, .47f, .02f)); break;
                    case 1: c = Over(c, L.hair, Cap(u, v - .08f, .42f, .46f, .1f)); c = Over(c, L.hair, Ell(u, v - .58f, .16f, .14f)); break;
                    case 2: c = Over(c, L.hair, Cap(u, v - .08f, .42f, .46f, .16f)); break;
                    case 5: c = Over(c, L.hair, Box(u, v - .5f, .07f, .18f)); break;
                }
                // hats
                switch (L.hat)
                {
                    case 1: c = Over(c, L.accent, Cap(u, v - .1f, .45f, .48f, .1f)); c = Over(c, L.accent, Box(u - .18f, v - .1f, .3f, .05f)); break;
                    case 2: c = Over(c, L.accent, Cap(u, v - .1f, .46f, .52f, .04f)); c = Over(c, Color.Lerp(L.accent, Color.white, .5f), Ell(u, v - .66f, .1f, .1f)); break;
                    case 3: c = Over(c, L.accent, Tri(u, v - .42f, .72f, .26f)); break;
                    case 4: c = Over(c, dark, Arc(u, v - .08f, .47f, .05f)); c = Over(c, L.accent, Ell(u - .44f, v - .05f, .09f, .14f)); c = Over(c, L.accent, Ell(u + .44f, v - .05f, .09f, .14f)); break;
                }
                // face
                c = Over(c, dark, Ell(u - .15f, v - .02f, .045f, .065f)); c = Over(c, dark, Ell(u + .15f, v - .02f, .045f, .065f));
                c = Over(c, Color.white, Ell(u - .135f, v - .045f, .014f, .018f)); c = Over(c, Color.white, Ell(u + .165f, v - .045f, .014f, .018f));
                c = Over(c, blush, Ell(u - .25f, v + .13f, .08f, .04f) * .8f); c = Over(c, blush, Ell(u + .25f, v + .13f, .08f, .04f) * .8f);
                c = Over(c, skinD * .7f, Arc(u, v + .1f, .1f, .018f) * (v > -.13f ? 0 : 1));   // a small smile
                c = Over(c, new Color(1, 1, 1, 1), Mathf.Clamp01((frame - .955f) / .03f) * .5f);   // rim
                px[y * S + x] = c;
            }
            t = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixels(px); t.Apply(false, true); cache[L] = t; return t;
        }
        static Color Over(Color a, Color b, float k) { k = Mathf.Clamp01(k); var r = Color.Lerp(a, b, k); r.a = 1; return r; }
        static float AA(float d) => Mathf.Clamp01(.5f - d * 40);
        static float Ell(float u, float v, float a, float b) => AA(Mathf.Sqrt(u * u / (a * a) + v * v / (b * b)) - 1) ;
        static float Box(float u, float v, float a, float b) => AA(Mathf.Max(Mathf.Abs(u) / a, Mathf.Abs(v) / b) - 1);
        static float Cap(float u, float v, float a, float b, float cut) => v > -cut ? Ell(u, v, a, b) * Mathf.Clamp01((v + cut) * 30) : 0;
        static float Tri(float u, float v, float w, float h) => v > 0 && v < h ? AA(Mathf.Abs(u) - w / 2 * (1 - v / h)) : 0;
        static float Arc(float u, float v, float r, float w) => AA(Mathf.Abs(Mathf.Sqrt(u * u + v * v) - r) - w);
    }
}
