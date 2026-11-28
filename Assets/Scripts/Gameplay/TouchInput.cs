using System.Collections.Generic;
using UnityEngine;

namespace VoidStunts
{
    /// <summary>
    /// Two thumbs, three verbs each — hold, slide, flick (the web build's scheme, unchanged).
    /// LEFT = BODY   ground: slide sideways to steer · flick up to hop      air: slide to flip/roll · flick to throw a rotation · hold still to catch
    /// RIGHT = POWER ground: hold for gas · slide up for rocket, down to brake · flick up = rocket burst · flick down = drift   air: slide sideways to spin · flick to spin
    /// Keyboard works in the editor. Distances are in points (iOS pt), not pixels.
    ///
    /// ONE THUMB (Settings.oneThumb) — "FLOW": one thumb anywhere on the screen does everything.
    ///   GROUND  hold = drive · slide sideways = steer (gentle, rate-limited) · LET GO = brake to a stop · pull down = hard brake,
    ///           then reverse · push up = rocket · flick up and let go = hop · hold full lock at speed = power-slide;
    ///           straighten out of it = SLINGSHOT
    ///   AIR     drag up/down = flip · drag sideways = spin · stir in a circle = barrel roll · hold still = catch
    ///           LET GO = the car settles itself onto its wheels as the ground comes up (momentum is kept until then)
    ///   FLIGHT  double-tap in the air · drag to bank and climb · flick up = burst · let go = glide · double-tap to drop
    /// </summary>
    public class TouchInput : MonoBehaviour
    {
        public CarController car; public bool active; public System.Action<string> onVerb; public System.Func<Vector2, bool> blocked;
        public class Thumb { public int id; public bool left; public Vector2 p0, p; public float t0; public List<(float t, Vector2 p)> hist = new(); }
        public System.Action onDoubleTap; float lastTap = -9;
        public readonly Dictionary<int, Thumb> thumbs = new();
        public readonly List<(List<Vector2> pts, float t)> streaks = new();
        const float GZ = 55;
        float burstT, driftT; bool wasAir, wasFlying; float ppp = 3;
        public Thumb One { get { foreach (var t in thumbs.Values) return t; return null; } }

        public static float PointsPerPixel => 1f / Mathf.Max(1, (Screen.dpi > 0 ? Screen.dpi : 460) / 153f);

        void Start() { ppp = 1 / PointsPerPixel; }
        float Now => Time.unscaledTime * 1000;

        void Down(int id, Vector2 px)
        {
            if (!active || (blocked != null && blocked(px))) return;
            bool left = px.x < Screen.width / 2f;
            if (oneThumb) { if (thumbs.Count > 0) return; left = false; }
            else foreach (var t in thumbs.Values) if (t.left == left) return;
            var p = px / ppp; var th = new Thumb { id = id, left = left, p0 = p, p = p, t0 = Now }; th.hist.Add((Now, p)); thumbs[id] = th;
        }
        void Move(int id, Vector2 px)
        {
            if (!thumbs.TryGetValue(id, out var t)) return; t.p = px / ppp; float now = Now; t.hist.Add((now, t.p));
            while (t.hist.Count > 2 && now - t.hist[0].t > 160) t.hist.RemoveAt(0);
        }
        void Up(int id)
        {
            if (!thumbs.TryGetValue(id, out var t)) return; thumbs.Remove(id);
            float now = Now;
            // a quick tap (short, barely moved); two within 320 ms = double-tap (toggles flight in the air)
            if (now - t.t0 < 220 && (t.p - t.p0).magnitude < 14)
            {
                if (now - lastTap < 320) { lastTap = -9; onDoubleTap?.Invoke(); } else lastTap = now;
                return;
            }
            var h = t.hist.FindAll(q => now - q.t < 110); if (h.Count < 2) return;
            // screen y is up in Unity; the web build had it down — flip once here
            float dx = t.p.x - h[0].p.x, dy = -(t.p.y - h[0].p.y), dtm = Mathf.Max(16, now - h[0].t), v = Mathf.Sqrt(dx * dx + dy * dy) / dtm;
            if (v < .5f || Mathf.Sqrt(dx * dx + dy * dy) < 22) return;
            float vx = dx / dtm, vy = dy / dtm; bool air = car.grounded == 0, vert = Mathf.Abs(dy) > Mathf.Abs(dx) * 1.2f, horiz = Mathf.Abs(dx) > Mathf.Abs(dy) * 1.2f;
            string did = null;
            if (oneThumb)
            {
                // a quick flick up and off the glass: hop on the ground, a rocket burst in flight; sideways or down flicks throw a spin in the air
                if (vert && dy < 0 && !air) { car.inp.hop = 7; did = "hop"; }
                else if (vert && dy < 0 && car.flying) { burstT = .6f; did = "boost"; }
                else if (air && !car.flying) { car.inp.flick += new Vector3(Mathf.Clamp(-vy * 4f, -8, 8), Mathf.Clamp(vx * 4f, -8, 8), 0); did = "flick"; }
            }
            else if (t.left)
            {
                if (!air && vert && dy < 0) { car.inp.hop = 7; did = "hop"; }
                else if (air) { car.inp.flick += new Vector3(Mathf.Clamp(-vy * 4.5f, -9, 9), 0, -Mathf.Clamp(vx * 4.5f, -9, 9)); did = "flick"; }
            }
            else
            {
                if (vert && dy < 0) { burstT = .6f; did = "boost"; }
                else if (!air && vert && dy > 0) { driftT = .9f; did = "drift"; }
                else if (air && horiz) { car.inp.flick += new Vector3(0, Mathf.Clamp(vx * 4.5f, -9, 9), 0); did = "flick"; }
            }
            if (did != null) { onVerb?.Invoke(did); var pts = new List<Vector2>(); foreach (var q in t.hist) pts.Add(q.p); streaks.Add((pts, 0)); }
        }

        public void Clear() { thumbs.Clear(); burstT = driftT = 0; }

        void Update()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var tc = Input.GetTouch(i);
                if (tc.phase == TouchPhase.Began) Down(tc.fingerId, tc.position);
                else if (tc.phase == TouchPhase.Moved || tc.phase == TouchPhase.Stationary) Move(tc.fingerId, tc.position);
                else Up(tc.fingerId);
            }
            if (Input.touchCount == 0)
            {
                if (Input.GetMouseButtonDown(0)) Down(-1, Input.mousePosition); else if (Input.GetMouseButton(0)) Move(-1, Input.mousePosition); else if (Input.GetMouseButtonUp(0)) Up(-1);
            }
            for (int i = streaks.Count - 1; i >= 0; i--) { var s = streaks[i]; s.t += Time.unscaledDeltaTime; if (s.t > .45f) streaks.RemoveAt(i); else streaks[i] = s; }
            if (!active) { Clear(); return; }
            Read(Time.deltaTime);
        }

        static float K(KeyCode k) => Input.GetKey(k) ? 1 : 0;
        static float Dz(float v) => Mathf.Abs(v) < .1f ? 0 : (v - Mathf.Sign(v) * .1f) / .9f;

        void Read(float dt)
        {
            if (oneThumb) { ReadOne(dt); return; }
            var inp = car.inp; bool air = car.grounded == 0; inp.settle = false; inp.oneThumb = false;
            Thumb L = null, R = null; foreach (var t in thumbs.Values) { if (t.left) L = t; else R = t; }
            // on take-off both thumbs re-anchor where they are — nothing rotates until you move on purpose
            if (air && !wasAir) foreach (var t in thumbs.Values) t.p0 = t.p;
            if (car.flying != wasFlying) { foreach (var t in thumbs.Values) t.p0 = t.p; wasFlying = car.flying; }
            wasAir = air;
            float lx = L != null ? Mathf.Clamp((L.p.x - L.p0.x) / GZ, -1, 1) : 0, ly = L != null ? Mathf.Clamp((L.p.y - L.p0.y) / GZ, -1, 1) : 0;
            float rx = R != null ? Mathf.Clamp((R.p.x - R.p0.x) / GZ, -1, 1) : 0, rdy = R != null ? -(R.p.y - R.p0.y) : 0;
            burstT = Mathf.Max(0, burstT - dt); driftT = Mathf.Max(0, driftT - dt);
            inp.steer = Mathf.Clamp(Dz(lx) + K(KeyCode.D) - K(KeyCode.A) + K(KeyCode.RightArrow) - K(KeyCode.LeftArrow), -1, 1);
            inp.gas = Mathf.Max(R != null && rdy < 34 ? 1 : 0, K(KeyCode.W), K(KeyCode.UpArrow));
            inp.brake = (R != null && rdy > 34) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0;
            inp.boost = (R != null && rdy < -34) || burstT > 0 || Input.GetKey(KeyCode.Space);
            inp.drift = driftT > 0 || (Input.GetKey(KeyCode.LeftShift) && Mathf.Abs(inp.steer) > .3f);
            inp.pitch = air ? Dz(ly) + K(KeyCode.I) - K(KeyCode.K) : 0; inp.roll = air ? Dz(lx) + K(KeyCode.L) - K(KeyCode.J) : 0; inp.spin = air ? Dz(rx) + K(KeyCode.O) - K(KeyCode.U) : 0;
            bool still = false;
            if (L != null && air) { float now = Now; var h = L.hist; still = (now - h[0].t > 150 || h.Count < 3) && (L.p - h[0].p).magnitude < 8 && (L.p - L.p0).magnitude < 14; }
            inp.@catch = !car.flying && (still || (air && Input.GetKey(KeyCode.S)));
            if (Input.GetKeyDown(KeyCode.X) && car.grounded >= 2) inp.hop = 6.4f;
            if (Input.GetKeyDown(KeyCode.E)) burstT = .6f;
            if (Input.GetKeyDown(KeyCode.F)) onDoubleTap?.Invoke();
        }
    
        // ================================================================ ONE THUMB (v0.18 — calmer, reliable)
        // Steering is gentle: full lock needs a long 80 pt slide, the response curve is soft near the middle, the wheel is
        // rate-limited and speed takes the edge off it. Braking is never ambiguous: LET GO = brake to a stop; PULL DOWN = brake
        // harder, then reverse once stopped (steering mirrors so the car goes where your thumb points). Drifting is no longer a
        // gesture that can steal a brake — it happens on its own when you hold full lock at speed, and straightening out of a
        // drift is the slingshot.
        const float OZ = 80, OMAX = 140, AIRZ = 70; float oDrift, oStirT, oPrevAng, oRoll, oLock, oSteer; bool oHadAng; public bool oneThumb; public float stir;
        /// <summary>Normalised thumb offset from its anchor (−1…1 per axis at the zone edge, y up). The anchor follows a thumb that runs far past the ring.</summary>
        Vector2 Off(Thumb t, float zone)
        {
            var d = t.p - t.p0;
            if (d.magnitude > OMAX) { t.p0 = t.p - d.normalized * OMAX; d = t.p - t.p0; }
            return new Vector2(Mathf.Clamp(d.x / zone, -1.4f, 1.4f), Mathf.Clamp(d.y / zone, -1.4f, 1.4f));
        }
        static float Curve(float v, float dz = .1f, float pw = 1.7f) { float a = Mathf.Abs(v); if (a < dz) return 0; a = Mathf.Clamp01((a - dz) / (1 - dz)); return Mathf.Sign(v) * Mathf.Pow(a, pw); }

        void ReadOne(float dt)
        {
            var inp = car.inp; bool air = car.grounded == 0; var T = One;
            if (air != wasAir && T != null) T.p0 = T.p;   // re-anchor on take-off and on landing
            if (car.flying != wasFlying) { if (T != null) T.p0 = T.p; wasFlying = car.flying; }
            wasAir = air;
            burstT = Mathf.Max(0, burstT - dt);
            float vFwd = Vector3.Dot(car.rb.linearVelocity, car.transform.forward);
            inp.pitch = inp.roll = inp.spin = 0; inp.@catch = false; inp.drift = false; inp.brake = 0; inp.gas = 0; inp.boost = burstT > 0; inp.settle = false; inp.oneThumb = true;
            float kx = K(KeyCode.D) - K(KeyCode.A) + K(KeyCode.RightArrow) - K(KeyCode.LeftArrow);
            if (car.flying)
            {
                var o = T != null ? Off(T, AIRZ) : Vector2.zero;
                inp.roll = Mathf.Clamp(Curve(o.x, .12f, 1.5f) + kx, -1, 1); inp.pitch = Mathf.Clamp(Curve(o.y, .12f, 1.5f), -1, 1);
                inp.gas = T != null ? 1 : 0; inp.steer = 0; oDrift = 0; stir = 0;
            }
            else if (air)
            {
                stir = 0; var o = T != null ? Off(T, AIRZ) : Vector2.zero;
                if (T != null)
                {
                    float r = o.magnitude, ang = Mathf.Atan2(o.y, o.x);
                    if (r > .5f)
                    {
                        if (oHadAng) { float da = Mathf.DeltaAngle(oPrevAng * Mathf.Rad2Deg, ang * Mathf.Rad2Deg) * Mathf.Deg2Rad; float w = da / Mathf.Max(dt, 1e-4f); if (Mathf.Abs(w) > 3.4f) { oStirT = .22f; oRoll = Mathf.Lerp(oRoll, Mathf.Clamp(-w / 7f, -1, 1), .35f); } }
                        oPrevAng = ang; oHadAng = true;
                    }
                    else oHadAng = false;
                    oStirT -= dt;
                    if (oStirT > 0) { inp.roll = oRoll; stir = Mathf.Abs(oRoll); }
                    else { oRoll = 0; inp.pitch = Curve(o.y, .15f, 1.4f); inp.spin = Curve(o.x, .15f, 1.4f); }
                    var h = T.hist; float now = Now;
                    inp.@catch = (now - h[0].t > 150 || h.Count < 3) && (T.p - h[0].p).magnitude < 8 && r < .25f;
                    inp.gas = 1;
                }
                else { inp.settle = true; oHadAng = false; oStirT = 0; }
                inp.steer = 0; oSteer = 0;
            }
            else
            {
                stir = 0; oHadAng = false; var o = T != null ? Off(T, OZ) : Vector2.zero;
                float want = 0;
                if (T != null)
                {
                    bool down = o.y < -.38f, up = o.y > .6f;
                    float sp = Mathf.Abs(vFwd), tame = Mathf.Lerp(1f, .62f, Mathf.InverseLerp(10, 45, sp));   // speed takes the edge off
                    want = Mathf.Clamp(Curve(o.x, .1f, 1.7f), -1, 1) * tame;
                    if (down)
                    {
                        inp.brake = 1;                                  // hard brake; once stopped, keep holding to reverse
                    }
                    else { inp.gas = 1; if (up) inp.boost = true; }
                    // a power-slide when you hold (nearly) full lock at speed with the throttle on
                    oLock = !down && Mathf.Abs(o.x) > .9f && vFwd > 16 ? oLock + dt : 0;
                    if (oLock > .18f) { inp.drift = true; inp.gas = 1; }
                }
                else if (vFwd > .6f) inp.brake = .55f;                   // let go = brake to a stop (never reverses)
                if (kx != 0) want = Mathf.Clamp(kx, -1, 1);
                // the wheel turns at a limited rate, and returns to centre a little faster than it leaves it
                float rate = (Mathf.Abs(want) < Mathf.Abs(oSteer) ? 4.2f : 2.6f) * dt; oSteer = Mathf.MoveTowards(oSteer, want, rate); inp.steer = oSteer;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) inp.gas = 1;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) inp.brake = 1;
                // SLINGSHOT: straighten out of a held drift and the car is flung out of it
                bool drifting = car.drifting && car.grounded >= 3;
                if (drifting) oDrift += dt;
                else if (oDrift > 0)
                {
                    if (oDrift > .45f && inp.brake < 1)
                    {
                        float k = Mathf.Clamp01((oDrift - .45f) / 1.6f);
                        inp.kick = 3f + 5.5f * k; car.fuel = Mathf.Min(1, car.fuel + .1f + .15f * k);
                        onVerb?.Invoke("sling"); onSling?.Invoke(k);
                    }
                    oDrift = 0;
                }
            }
            if (Input.GetKeyDown(KeyCode.X) && car.grounded >= 2) inp.hop = 6.4f;
            if (Input.GetKeyDown(KeyCode.F)) onDoubleTap?.Invoke();
        }
        public System.Action<float> onSling;
        /// <summary>How long the current drift has been held (for the HUD's slingshot charge).</summary>
        public float DriftCharge => oDrift;
    }
}
