using System.Collections.Generic;
using UnityEngine;

namespace VoidStunts
{
    /// <summary>
    /// COURIER OF THE VINES (v0.17) — a Crazy-Taxi-style career with an indie-RPG heart.
    /// People wave from the kerb (a ring at their feet says how far they're going: sage short, saffron medium, rose long).
    /// Pull up beside one and stop: they hop in, say hello, and the minimap draws the route. Every passenger has a MOOD —
    /// thrill-seekers tip for air and tricks, nervous ones want it smooth, hurried ones want it fast, streamers want content —
    /// and some carry cargo that changes how the car drives. Arrive, stop in the ring, get paid in credits and stars.
    /// Stars build reputation; reputation opens chapters of the named characters' stories (a star marks them on the map).
    /// Credits buy upgrades at the VINE YARD. Progress is saved (vs.cr.*).
    /// </summary>
    public class CourierMode
    {
        // ------------------------------------------------------------------ cargo (carried by some passengers)
        public class Cargo
        {
            public string id, name, quirk; public float fragile = 1, thresh = 10, gravity = 1, drive = 1, payMul = 1;
            public bool cools, upright, balloons, egg;
        }
        public static readonly Cargo[] CARGO = {
            new Cargo { id = "bonsai", name = "BONSAI", quirk = "FRAGILE · LAND SOFT", fragile = 1.2f },
            new Cargo { id = "noodles", name = "HOT NOODLES", quirk = "COOLING · BE QUICK", fragile = .5f, cools = true },
            new Cargo { id = "docs", name = "LEGAL DOCUMENTS", quirk = "STRICT DEADLINE", fragile = .2f },
            new Cargo { id = "balloons", name = "PARTY BALLOONS", quirk = "FLOATY · HARD LANDINGS POP THEM", fragile = 0, gravity = .62f, balloons = true },
            new Cargo { id = "cat", name = "SLEEPING CAT", quirk = "STAY UPRIGHT", fragile = .4f, upright = true },
            new Cargo { id = "rock", name = "MOON ROCK", quirk = "HEAVY · SLUGGISH · PAYS BIG", fragile = .15f, gravity = 1.3f, drive = .78f, payMul = 1.5f },
            new Cargo { id = "egg", name = "THE EGG", quirk = "EXTREMELY FRAGILE · PAYS A FORTUNE", fragile = 6, thresh = 6, egg = true, payMul = 2.2f },
        };
        public class Upgrade { public string id, name, what; public int[] cost; }
        public static readonly Upgrade[] UPGRADES = {
            new Upgrade { id = "susp", name = "SOFT SUSPENSION", what = "PASSENGERS AND CARGO FEEL LESS OF EVERY LANDING", cost = new[] { 300, 700, 1400 } },
            new Upgrade { id = "cradle", name = "CARGO CRADLE", what = "CARGO SHRUGS OFF KNOCKS", cost = new[] { 450, 1100 } },
            new Upgrade { id = "fuel", name = "FUEL CELLS", what = "BOOST AND FLIGHT LAST LONGER", cost = new[] { 350, 800, 1500 } },
            new Upgrade { id = "launch", name = "LAUNCH PASS", what = "UNLOCKS THE ROSE LAUNCH PADS · ROOFTOP FARES", cost = new[] { 600 } },
            new Upgrade { id = "grip", name = "MAG-GRIP TYRES", what = "STICK TO WALLS AND THE DRUM", cost = new[] { 900 } },
            new Upgrade { id = "fins", name = "FLIGHT FINS", what = "DOUBLE-TAP IN THE AIR TO FLY", cost = new[] { 1600, 2400 } },
        };

        // ------------------------------------------------------------------ fares
        public class Fare
        {
            public Person person; public Cast.Character who; public int chapter = -1; public Cast.Chapter chap;
            public string name, role; public Cast.Mood mood; public int to; public Cargo cargo; public Vector3 pos; public float dist, limit, pay, age;
            public GameObject marker; public Material mat; public Color col; public int lengthClass;
            public bool Named => who != null;
            public PersonLook Look => person != null ? person.look : who?.look;
        }
        public readonly List<Fare> waiting = new(); public Fare ride; Fare boarding; float boardT; readonly List<(Person p, Vector3 to, float t)> leaving = new();

        // ------------------------------------------------------------------ state
        public int credits, rep, delivered, streak; readonly Dictionary<string, int> up = new();
        public float timer, condition = 1, tips, excite, calm = 1; float boredT, quietT, chatT, reactCool, spawnT, routeT, wakeT, coolT;
        public string status = "", status2 = "";
        readonly Game g; readonly CarController car; readonly Scoring sc; readonly List<CourierSpot> spots; readonly LevelContext ctx; readonly List<Vector3> kerbs = new();
        readonly System.Random rng = new(); readonly Transform root;
        GameObject beacon; Material beaconMat;

        public int Tier => rep < 3 ? 1 : rep < 8 ? 2 : rep < 15 ? 3 : rep < 25 ? 4 : 5;
        public int NextTierAt => rep < 3 ? 3 : rep < 8 ? 8 : rep < 15 ? 15 : rep < 25 ? 25 : 999;
        public int Level(string id) => up.TryGetValue(id, out var v) ? v : 0;
        public bool InGarage => (car.rb.position - spots[0].pos).magnitude < 30;
        public CourierSpot Target => ride == null ? null : spots[ride.to];
        public float Left => ride == null ? 0 : ride.limit - timer;
        public int Chapter(string id) => PlayerPrefs.GetInt("vs.cr.ch." + id, 0);
        bool CanFly => Level("launch") > 0 || Level("fins") > 0;
        public static readonly (string name, string role, PersonLook look) MOSS = ("MOSS", "VINE YARD MECHANIC", new PersonLook { skin = new Color(.6f, .42f, .3f), hair = new Color(.3f, .55f, .3f), top = new Color(.33f, .4f, .26f), top2 = new Color(.85f, .8f, .7f), bottom = new Color(.33f, .4f, .26f), accent = new Color(.83f, 1f, 0f), hairStyle = 9, hat = 5, outfit = 5, prop = 10, brows = 2, idle = 0 });

        public CourierMode(Game game, CarController c, Scoring s, Level level, LevelContext context)
        {
            g = game; car = c; sc = s; spots = level.Spots; ctx = context;
            credits = PlayerPrefs.GetInt("vs.cr.credits", 150); rep = PlayerPrefs.GetInt("vs.cr.rep", 0); delivered = PlayerPrefs.GetInt("vs.cr.done", 0);
            foreach (var u in UPGRADES) up[u.id] = PlayerPrefs.GetInt("vs.cr.up." + u.id, 0);
            root = new GameObject("Courier").transform; root.SetParent(context.root, false);
            if (level.Walkways != null) foreach (var loop in level.Walkways) foreach (var p in loop) if (Mathf.Abs(p.z) > 18) kerbs.Add(p);
            sc.onLand += OnLand; sc.onTrick += OnTrick; sc.onImpact += OnImpact;
            beaconMat = new Material(Lib.LedPink) { name = "DropBeacon" }; beacon = new GameObject("Drop"); beacon.transform.SetParent(root, false);
            Geo.Obj("Beam", beacon.transform, Geo.Cylinder(.22f, .22f, 160, 8, true), beaconMat, new Vector3(0, 80, 0), default, false);
            Geo.Obj("Ring", beacon.transform, Geo.Torus(1, .025f, 4, 64), beaconMat, new Vector3(0, .3f, 0), new Vector3(Mathf.PI / 2, 0, 0), false);
            beacon.SetActive(false);
            ApplyUpgrades();
            for (int i = 0; i < 4; i++) Spawn(true);
            if (delivered == 0) Say(MOSS, "Evening, courier. Folks wave from the kerb — pull up beside them and stop, they'll hop in. Follow the rose line on your map.", 7);
            else Say(MOSS, Cast.Pick(new[] { "Busy night. Lanterns are up, people are waving.", "Shop's open when you swing by the Yard.", "Rep's looking good. The regulars talk, you know." }, rng), 4.5f);
        }
        public void Dispose()
        {
            car.gravityScale = car.driveScale = car.fuelDrainScale = 1; car.flightEnabled = car.gripEnabled = true; Scoring.launchEnabled = true;
            foreach (var p in ctx.pads) p.locked = false;
            sc.onLand -= OnLand; sc.onTrick -= OnTrick; sc.onImpact -= OnImpact;
            if (root) Object.Destroy(root.gameObject);
            g.ui.minimap.path = null; g.ui.minimap.target = null;
        }
        void Save()
        {
            PlayerPrefs.SetInt("vs.cr.credits", credits); PlayerPrefs.SetInt("vs.cr.rep", rep); PlayerPrefs.SetInt("vs.cr.done", delivered);
            foreach (var kv in up) PlayerPrefs.SetInt("vs.cr.up." + kv.Key, kv.Value); PlayerPrefs.Save();
        }
        void Say((string name, string role, PersonLook look) who, string text, float secs = 4) => g.ui.Say(who.name, who.role, who.look, text, secs);
        void Say(Fare f, string text, float secs = 4) => g.ui.Say(f.name, f.Named ? f.role : f.role + " · " + Cast.MOOD_NAME[(int)f.mood], f.Look, text, secs);

        // ------------------------------------------------------------------ upgrades
        public void ApplyUpgrades()
        {
            Scoring.launchEnabled = Level("launch") > 0; car.flightEnabled = Level("fins") > 0; car.gripEnabled = Level("grip") > 0;
            car.fuelDrainScale = new[] { 1f, .8f, .65f, .5f }[Level("fuel")] * (Level("fins") > 1 ? .7f : 1);
            foreach (var p in ctx.pads) p.locked = p.target.HasValue && !Scoring.launchEnabled;
        }
        public string Buy(string id)
        {
            var u = System.Array.Find(UPGRADES, x => x.id == id); int lv = Level(id);
            if (lv >= u.cost.Length) return "ALREADY MAXED";
            if (credits < u.cost[lv]) return "NOT ENOUGH CREDITS";
            credits -= u.cost[lv]; up[id] = lv + 1; ApplyUpgrades(); Save(); return null;
        }

        // ------------------------------------------------------------------ spawning
        bool Reachable(int spot) => spot >= 0 && spot < spots.Count && (CanFly || !spots[spot].how.Contains("LAUNCH"));
        Vector3 KerbNear(Vector3 p, float minFromCar)
        {
            Vector3 best = p; float bd = 1e9f; var cp = car.rb.position;
            foreach (var k in kerbs) { float d = (new Vector2(k.x - p.x, k.z - p.z)).sqrMagnitude; if (d < bd && (k - cp).magnitude > minFromCar) { bd = d; best = k; } }
            return best;
        }
        void Spawn(bool initial = false)
        {
            if (kerbs.Count == 0) return;
            var cp = car.rb.position; Fare f = null;
            // a named character, if one's story is ready for the next chapter and nobody from it is out already
            if (!waiting.Exists(w => w.Named) && (ride == null || !ride.Named))
            {
                foreach (var who in Shuffle(Cast.CAST))
                {
                    int chn = Chapter(who.id); if (chn >= 3 || chn + 1 > Tier) continue; var chap = who.ch[chn];
                    if (!Reachable(chap.to)) continue;
                    var home = spots[who.home].pos; var at = KerbNear(home, 35);
                    f = new Fare { who = who, chapter = chn, chap = chap, name = who.name, role = who.role, mood = chap.mood, to = chap.to, pos = at, cargo = chap.cargo != null ? System.Array.Find(CARGO, c => c.id == chap.cargo) : null };
                    break;
                }
            }
            if (f == null)
            {
                Vector3 at = Vector3.zero; bool ok = false;
                for (int tries = 0; tries < 30 && !ok; tries++)
                {
                    at = kerbs[rng.Next(kerbs.Count)]; float d = (at - cp).magnitude;
                    ok = d > (initial ? 30 : 60) && d < 340 && !waiting.Exists(w => (w.pos - at).magnitude < 30);
                }
                if (!ok) return;
                int to = -1; for (int tries = 0; tries < 30; tries++) { int s = rng.Next(spots.Count); if (Reachable(s) && (spots[s].pos - at).magnitude > 110) { to = s; break; } }
                if (to < 0) return;
                var mood = (Cast.Mood)rng.Next(Tier >= 2 ? 5 : 4);
                var look = PersonLook.Random(rng); look.idle = mood == Cast.Mood.Thrill ? 1 : mood == Cast.Mood.Nervous ? 2 : mood == Cast.Mood.Hurry ? 3 : mood == Cast.Mood.Stream ? 4 : 0; if (mood == Cast.Mood.Stream) look.prop = 2; if (mood == Cast.Mood.Nervous) look.brows = 1;
                f = new Fare { name = Cast.Pick(Cast.FIRST, rng), role = Cast.Pick(Cast.WHO, rng), mood = mood, to = to, pos = at };
                f.person = Person.Make(root, look, "Fare");
                if (Tier >= 2 && rng.Next(5) == 0) f.cargo = CARGO[rng.Next(Mathf.Min(CARGO.Length, 2 + Tier))];
            }
            if (f.person == null) f.person = Person.Make(root, f.who.look, f.who.name);
            Price(f); Mark(f); f.person.t.position = f.pos; waiting.Add(f);
        }
        IEnumerable<Cast.Character> Shuffle(Cast.Character[] a) { var l = new List<Cast.Character>(a); for (int i = l.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); } return l; }
        void Price(Fare f)
        {
            var tg = spots[f.to]; var dest = tg.approach ?? tg.pos;
            float straight = Vector3.Distance(f.pos, dest); var route = g.map?.Route(f.pos, dest); float d = straight * 1.35f;
            if (route != null && route.Count > 1) { d = 0; for (int i = 1; i < route.Count; i++) d += Vector3.Distance(route[i - 1], route[i]); d += Vector3.Distance(dest, tg.pos) * .5f; }
            f.dist = d;
            float vref = f.mood == Cast.Mood.Hurry ? 21 : f.mood == Cast.Mood.Nervous ? 13 : f.mood == Cast.Mood.Thrill ? 17 : 15.5f;
            f.limit = Mathf.Round(d / vref + (f.mood == Cast.Mood.Hurry ? 10 : 16));
            f.pay = Mathf.Round((40 + d * .42f) * (f.mood == Cast.Mood.Hurry ? 1.4f : 1) * (f.Named ? 1.5f : 1) * (f.cargo?.payMul ?? 1) * (1 + .15f * (Tier - 1)) / 5) * 5;
            f.lengthClass = d < 260 ? 0 : d < 480 ? 1 : 2;
            f.col = f.Named ? new Color(.97f, .95f, .9f) : f.lengthClass == 0 ? new Color(.55f, 1f, .8f) : f.lengthClass == 1 ? new Color(1f, .78f, .35f) : new Color(1f, .45f, .62f);
        }
        void Mark(Fare f)
        {
            var go = new GameObject("FareMark"); go.transform.SetParent(f.person.t, false); f.marker = go;
            f.mat = new Material(Lib.LedWhite) { name = "FareRing" }; f.mat.SetColor("_BaseColor", f.col); f.mat.SetFloat("_FarDim", .2f); f.mat.SetFloat("_Intensity", 2.2f);
            Geo.Obj("Ring", go.transform, Geo.Torus(3.2f, .045f, 4, 64), f.mat, new Vector3(0, .12f, 0), new Vector3(Mathf.PI / 2, 0, 0), false);
            var tip = Geo.Cylinder(0, .22f, .3f, 4); var dm = new GameObject("Gem"); dm.transform.SetParent(go.transform, false); dm.transform.localPosition = new Vector3(0, 2.45f, 0);
            Geo.Obj("Top", dm.transform, tip, f.mat, new Vector3(0, .15f, 0), new Vector3(Mathf.PI, 0, 0), false); Geo.Obj("Bot", dm.transform, tip, f.mat, new Vector3(0, -.15f, 0), default, false);
            if (f.Named) dm.transform.localScale = Vector3.one * 1.5f;
        }
        void Remove(Fare f) { waiting.Remove(f); if (f.person != null) Object.Destroy(f.person.t.gameObject); }

        // ------------------------------------------------------------------ per frame
        public void Tick(float dt)
        {
            var pos = car.rb.position; float speed = car.rb.linearVelocity.magnitude, time = Time.time;
            reactCool -= dt;
            // the street: fares wave as you come near, give up after a while if you're far away
            spawnT -= dt; if (spawnT <= 0) { spawnT = 1.2f; if (waiting.Count < (ride == null ? 6 : 4)) Spawn(); }
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                var f = waiting[i]; if (f == boarding) continue; f.age += dt; float d = (f.pos - pos).magnitude;
                if (!f.Named && f.age > 90 && d > 260) { Remove(f); continue; }
                var to = pos - f.pos; to.y = 0; if (d < 70 && to.sqrMagnitude > .1f) f.person.t.rotation = Quaternion.Slerp(f.person.t.rotation, Quaternion.LookRotation(to), 1 - Mathf.Exp(-dt * 4));
                f.person.lookAt = d < 60 ? pos + Vector3.up * .8f : (Vector3?)null; f.person.wave = Mathf.MoveTowards(f.person.wave, ride == null && d < 55 ? 1 : 0, dt * 3); if (d < 120) f.person.Animate(time, dt);
                if (f.marker) { var gem = f.marker.transform.GetChild(1); gem.localPosition = new Vector3(0, 2.45f + Mathf.Sin(time * 2.2f + i) * .12f, 0); gem.localRotation = Quaternion.Euler(0, time * 90, 0); f.marker.SetActive(ride == null); }
                bool near = d < 280; if (f.person.t.gameObject.activeSelf != near) f.person.t.gameObject.SetActive(near);
                // pull up beside them and stop
                if (ride == null && boarding == null && car.grounded > 0 && speed < 6 && new Vector2(to.x, to.z).magnitude < 7.5f && Mathf.Abs(f.pos.y - pos.y) < 3) { boarding = f; boardT = 0; f.marker.SetActive(false); }
            }
            if (boarding != null) Board(dt, pos, speed);
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                var (p, dest, t) = leaving[i]; t += dt; var d = dest - p.t.position; d.y = 0;
                if (d.magnitude > .5f) { p.walking = true; p.t.position += d.normalized * Mathf.Min(d.magnitude, 1.4f * dt); p.t.rotation = Quaternion.LookRotation(d); } else { p.walking = false; p.wave = 1; }
                p.Animate(time, dt); if (t > 5) { Object.Destroy(p.t.gameObject); leaving.RemoveAt(i); } else leaving[i] = (p, dest, t);
            }
            // the ride
            beacon.SetActive(ride != null);
            if (ride == null)
            {
                status = waiting.Count > 0 ? "FIND A FARE · PEOPLE WAVE FROM THE KERB" : ""; status2 = streak > 1 ? "STREAK ×" + streak : "";
                g.ui.minimap.path = null; g.ui.minimap.target = null; return;
            }
            var tg = Target; beacon.transform.position = tg.pos; beacon.transform.GetChild(1).localScale = Vector3.one * tg.radius;
            beaconMat.SetFloat("_Intensity", 2.4f + Mathf.Sin(time * 3) * .6f);
            timer += dt; RideTick(dt, speed);
            routeT -= dt;
            if (routeT <= 0)
            {
                routeT = 1.4f; var aim = tg.approach.HasValue && (pos - tg.approach.Value).magnitude > 30 ? tg.approach.Value : tg.pos;
                g.ui.minimap.path = g.map?.Route(pos, aim);
            }
            g.ui.minimap.target = tg.pos; g.ui.minimap.targetName = tg.name;
            float dist = Vector3.Distance(pos, tg.pos);
            if (new Vector2(pos.x - tg.pos.x, pos.z - tg.pos.z).magnitude < tg.radius && Mathf.Abs(pos.y - tg.pos.y) < 4 && car.grounded > 0 && speed < 9) { Arrive(); return; }
            float grace = ride.mood == Cast.Mood.Hurry || ride.cargo?.id == "docs" ? 0 : ride.mood == Cast.Mood.Thrill ? 8 : 15;
            if (Left < -grace) { Bail(); return; }
            status = "→ " + tg.name + " · " + Mathf.RoundToInt(dist) + " M" + (tg.how.Length > 0 && dist > 40 ? " · " + tg.how : "");
            status2 = ride.name + " · " + Cast.MOOD_HINT[(int)ride.mood] + (ride.cargo != null ? " · " + ride.cargo.name + " " + Mathf.RoundToInt(condition * 100) + "%" : "") + (tips >= 1 ? " · TIPS ₵" + Mathf.RoundToInt(tips) : "");
        }
        void Board(float dt, Vector3 pos, float speed)
        {
            var f = boarding;
            if (speed > 10) { boarding = null; f.person.scale = 1; f.marker.SetActive(true); return; }   // drove off: they wait
            boardT += dt; float k = Mathf.Clamp01(boardT / .7f);
            var door = pos + car.transform.right * 1.1f; f.person.t.position = Vector3.Lerp(f.pos, door, k * k); f.person.scale = 1 - k * .9f; f.person.wave = 0; f.person.Animate(Time.time, dt);
            if (k < 1) return;
            boarding = null; waiting.Remove(f); f.person.t.gameObject.SetActive(false);
            ride = f; timer = 0; condition = 1; tips = 0; excite = 0; calm = 1; boredT = quietT = 0; chatT = 9; wakeT = coolT = 0; routeT = 0;
            if (f.cargo != null) { car.gravityScale = f.cargo.gravity; car.driveScale = f.cargo.drive; }
            Price(f);   // re-price from where they actually got in
            g.sound.Sfx("mode"); Haptics.Play(Haptics.Kind.Medium);
            string board = f.Named ? f.chap.board : Cast.Pick(Cast.BOARD[(int)f.mood], rng);
            Say(f, board, 5.5f);
            g.ui.Toast((f.Named ? f.name + " · CH." + (f.chapter + 1) + " · " + f.chap.title : "FARE · " + Cast.MOOD_NAME[(int)f.mood]) + " · ₵" + f.pay.ToString("N0") + " · " + Mathf.RoundToInt(f.limit) + " S");
        }
        void RideTick(float dt, float speed)
        {
            var f = ride; var m = f.mood;
            quietT += dt; boredT = speed < 7 ? boredT + dt : Mathf.Max(0, boredT - dt * .5f); chatT -= dt;
            if ((m == Cast.Mood.Thrill || m == Cast.Mood.Stream) && quietT > 15) { React(4); quietT = 6; excite *= .9f; }
            if (m == Cast.Mood.Hurry && boredT > 4) { React(4); boredT = 0; }
            if (m == Cast.Mood.Nervous && quietT > 20) { React(5); quietT = 0; calm = Mathf.Min(1, calm + .06f); }
            if (chatT <= 0 && reactCool <= 0) { chatT = 16 + rng.Next(8); var lines = f.Named ? f.chap.chat : m == Cast.Mood.Chill ? Cast.REACT[0][5] : null; if (lines != null && lines.Length > 0) { Say(f, Cast.Pick(lines, rng), 3.8f); reactCool = 4; } }
            // cargo quirks
            var cg = f.cargo; if (cg == null) return;
            if (cg.cools) { coolT += dt; if (coolT > 16) condition = Mathf.Max(.15f, condition - dt * .02f); }
            if (cg.upright) { wakeT -= dt; if (car.transform.up.y < .25f && wakeT <= 0) { wakeT = 3; Hurt(.3f, null); g.ui.Toast("THE CAT IS AWAKE. THE CAT IS DISAPPOINTED."); } }
            if (cg.id == "docs" && Left < 0) condition = 0;
        }
        /// <summary>A passenger line from the mood's reaction set: 0 trick · 1 big air · 2 crash · 3 drift · 4 bored · 5 calm · 6 water.</summary>
        void React(int kind)
        {
            if (ride == null || reactCool > 0) return; reactCool = 3.2f;
            var lines = Cast.REACT[(int)ride.mood][kind]; Say(ride, Cast.Pick(lines, rng), 2.8f);
        }
        void OnTrick(float pts, string kind)
        {
            if (ride == null) return; var m = ride.mood; quietT = 0;
            if (kind == "water") { React(6); calm -= .3f; return; }
            if (kind == "bail") { OnScare(.2f); React(2); return; }
            if (m == Cast.Mood.Thrill) { excite += pts; tips += Mathf.Min(60, pts * .05f); React(kind == "air" ? 1 : kind == "drift" ? 3 : 0); }
            else if (m == Cast.Mood.Stream) { excite += pts; tips += Mathf.Min(90, pts * .07f); React(kind == "air" ? 1 : kind == "drift" ? 3 : 0); }
            else if (m == Cast.Mood.Nervous) { OnScare(kind == "drift" ? .06f : kind == "flip" ? .25f : .16f); React(kind == "air" ? 1 : kind == "drift" ? 3 : 0); }
            else if (rng.Next(3) == 0) React(kind == "air" ? 1 : 0);
        }
        void OnScare(float a) { calm = Mathf.Max(0, calm - a * (new[] { 1f, .8f, .65f, .5f }[Level("susp")])); }
        void OnImpact(float imp)
        {
            if (ride == null) return;
            if (imp > 9) { OnScare(.12f); if (ride.mood != Cast.Mood.Thrill) React(2); }
            if (ride.cargo != null && imp > 7 && ride.cargo.fragile > 0) Hurt((imp - 7) * .012f * ride.cargo.fragile * CradleMul(), "KNOCK");
        }
        void OnLand(float impact, Vector3 p, Vector3 n)
        {
            if (ride == null) return; quietT = 0;
            if (ride.mood == Cast.Mood.Nervous && impact > 8) OnScare(.1f);
            var cg = ride.cargo; if (cg == null) return;
            float susp = new[] { 1f, .75f, .55f, .4f }[Level("susp")];
            if (cg.balloons && impact > 11) { condition = Mathf.Max(0, condition - .12f); g.ui.Toast("POP! · " + Mathf.RoundToInt(condition * 100) + "% OF THE BALLOONS LEFT"); return; }
            if (impact > cg.thresh && cg.fragile > 0) Hurt((impact - cg.thresh) * .03f * cg.fragile * susp * CradleMul(), cg.egg ? "CRACK" : "THUD");
        }
        float CradleMul() => new[] { 1f, .8f, .6f }[Level("cradle")];
        void Hurt(float a, string what)
        {
            if (a <= 0 || ride?.cargo == null) return; float before = condition; condition = Mathf.Clamp01(condition - a);
            if (what != null && before - condition > .04f) g.ui.Toast(what + " · " + ride.cargo.name + " " + Mathf.RoundToInt(condition * 100) + "%");
        }

        // ------------------------------------------------------------------ the end of a ride
        void Arrive()
        {
            var f = ride; var m = f.mood; float left = Left;
            float timeS = left < 0 ? 0 : Mathf.Clamp01(left / f.limit * 2.5f);
            float moodS = m == Cast.Mood.Chill ? 1 : m == Cast.Mood.Hurry ? timeS : m == Cast.Mood.Nervous ? calm : Mathf.Clamp01(excite / (300 + f.dist * 1.2f));
            float cargoS = f.cargo != null ? condition : 1;
            float total = timeS * .4f + moodS * .4f + cargoS * .2f;
            int stars = total > .78f ? 3 : total > .5f ? 2 : 1; if (left < 0 || cargoS < .5f) stars = 1;
            float timeBonus = Mathf.Max(0, left) * 1.5f, mult = 1 + .1f * Mathf.Min(streak, 10);
            int pay = Mathf.RoundToInt((f.pay * (.55f + .45f * total) * (f.cargo != null ? Mathf.Max(.2f, condition) : 1) + timeBonus + tips) * mult);
            int oldTier = Tier;
            credits += pay; delivered++; rep += stars - 1; streak = stars >= 2 ? streak + 1 : 0;
            string chapterDone = "";
            if (f.Named && stars >= 2) { PlayerPrefs.SetInt("vs.cr.ch." + f.who.id, f.chapter + 1); chapterDone = f.chapter + 1 >= 3 ? " · " + f.name + "'S STORY COMPLETE" : " · CHAPTER " + (f.chapter + 1) + " DONE"; }
            Save();
            string starS = new string('★', stars) + new string('☆', 3 - stars);
            g.ui.Bank("+₵ " + pay.ToString("N0") + "  " + starS, f.name + (timeBonus > 1 ? " · FAST +" + Mathf.RoundToInt(timeBonus) : "") + (tips >= 1 ? " · TIPS +" + Mathf.RoundToInt(tips) : "") + (mult > 1.05f ? " · STREAK ×" + mult.ToString("0.0") : "") + chapterDone + (Tier > oldTier ? " · TIER " + Tier + "! NEW STORIES" : ""), stars == 1);
            string line = f.Named ? (stars >= 2 ? f.chap.good : f.chap.bad) : Cast.Pick(stars >= 2 ? Cast.GOOD[(int)m] : Cast.BAD[(int)m], rng);
            Say(f, line, 5);
            g.sound.Sfx(stars >= 2 ? "goal" : "bail"); Haptics.Play(stars >= 2 ? Haptics.Kind.Success : Haptics.Kind.Error);
            Drop(f, Target.pos);
        }
        void Bail()
        {
            var f = ride; streak = 0;
            Say(f, f.Named ? "Too slow, courier. I'll walk. We'll try this another night." : Cast.Pick(new[] { "I'll walk from here!", "Forget it, I'm getting out.", "This is taking forever. Bye!" }, rng), 4);
            g.ui.Bank("FARE LOST", f.name + " GOT OUT · NO PAY", true); g.sound.Sfx("bail"); Haptics.Play(Haptics.Kind.Error);
            var p = car.rb.position; Drop(f, p + (p - Target.pos).normalized * -12);
        }
        void Drop(Fare f, Vector3 walkTo)
        {
            car.gravityScale = car.driveScale = 1;
            var p = f.person; p.t.gameObject.SetActive(true); p.scale = 1; p.wave = 0;
            var at = car.rb.position + car.transform.right * 1.8f; at.y -= .5f;
            if (Physics.Raycast(at + Vector3.up * 2, Vector3.down, out var gh, 8, ~(1 << CarController.CarLayer), QueryTriggerInteraction.Ignore)) at = gh.point;
            p.t.position = at;
            if (f.marker) Object.Destroy(f.marker);
            leaving.Add((p, walkTo, 0));
            ride = null; g.ui.minimap.path = null; g.ui.minimap.target = null;
        }

        /// <summary>Waiting fares for the minimap: position, ring colour, named.</summary>
        public readonly List<(Vector3, Color, bool)> mapFares = new();
        public List<(Vector3, Color, bool)> MapFares() { mapFares.Clear(); if (ride == null) foreach (var f in waiting) mapFares.Add((f.pos, f.col, f.Named)); return mapFares; }
    }
}
