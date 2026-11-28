using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace VoidStunts
{
    /// <summary>
    /// Boots everything in code (the scene only needs to exist): renderer state, camera, atmosphere, looks, the frozen VS-02,
    /// input, audio and UI; builds levels on demand; runs the menu → count-in → run → results loop.
    /// </summary>
    public class Game : MonoBehaviour
    {
        public enum State { Menu, Loading, Count, Play, Free, End }
        public State state = State.Menu; bool paused;
        public Level[] Levels = { new TrackLevel(), new DistrictLevel(), new SkyLevel(), new ParkLevel(), new CityLevel(), new CanyonLevel(), new ProvingLevel() };
        public Camera camera3d; public ChaseCamera cam; public Atmos atmos; public Looks looks; public CarController car; public CarVisual visual; public TyreTracks tracks;
        public TouchInput input; public SynthAudio sound; public GameUI ui; public Fx fx; public Vegetation veg; public Scoring score; public TimeTrial race; public CourierMode courier;
        public MapData map;   // the baked top-down map and route grid (courier levels)
        public System.Collections.Generic.List<CourierSpot> ctxSpots => Levels[builtLevel].Spots;
        LevelContext ctx; Transform levelRoot; int builtLevel = -1; float countT, previewBoost; readonly float[] hubY = new float[4], spin = new float[4];
        float coachT; int coachStep;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (FindFirstObjectByType<Game>() == null) new GameObject("VoidStunts").AddComponent<Game>(); }

        public static Game I;
        void Awake()
        {
            I = this;
            Settings.Load();
            Time.fixedDeltaTime = 1 / 120f; Physics.gravity = new Vector3(0, -CarController.G, 0); Physics.defaultSolverIterations = 8; Physics.queriesHitBackfaces = true; // belt and braces: wheel rays see every mesh-collider face
            Screen.sleepTimeout = SleepTimeout.NeverSleep; Input.multiTouchEnabled = true;
            Lib.Init(); UIKit.Init();

            var cg = new GameObject("Camera"); cg.transform.SetParent(transform, false); camera3d = cg.AddComponent<Camera>(); cg.tag = "MainCamera";
            camera3d.nearClipPlane = .5f; camera3d.farClipPlane = 3400; // near .3: 3× more depth precision (WebGL has no reversed-Z)
            camera3d.clearFlags = CameraClearFlags.Skybox; camera3d.allowHDR = true; camera3d.cullingMask &= ~(1 << 30);   // layer 30 = the portrait studio
            var cd = camera3d.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; cd.antialiasingQuality = AntialiasingQuality.Medium;
            cg.AddComponent<AudioListener>();

            atmos = new GameObject("Atmos").AddComponent<Atmos>(); atmos.transform.SetParent(transform, false); atmos.Init();
            looks = new GameObject("Looks").AddComponent<Looks>(); looks.transform.SetParent(transform, false);
            looks.favs = new System.Collections.Generic.List<int>(Settings.favs); looks.auto = Settings.autoLooks; looks.baseLook = Settings.look; looks.Init(camera3d);

            var carGo = new GameObject("VS-02"); carGo.transform.SetParent(transform, false); carGo.AddComponent<Rigidbody>();
            car = carGo.AddComponent<CarController>(); car.Setup();
            visual = carGo.AddComponent<CarVisual>(); visual.Build();   // the garage style (or the stock VS-02) with its paint and lights
            foreach (var t in carGo.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CarController.CarLayer;
            tracks = new GameObject("Tracks").AddComponent<TyreTracks>(); tracks.transform.SetParent(transform, false); tracks.Init(car);

            cam = cg.AddComponent<ChaseCamera>(); cam.cam = camera3d; cam.car = car;
            input = gameObject.AddComponent<TouchInput>(); input.car = car; input.oneThumb = Settings.oneThumb; input.onVerb = v => { sound.Sfx("trick"); Haptics.Play(Haptics.Kind.Selection); CoachDone(v); };
            input.onSling = k => { ui.Toast(k > .6f ? "SLINGSHOT · FULL CHARGE" : "SLINGSHOT"); sound.Sfx("pad"); cam.Kick(); Haptics.Play(k > .6f ? Haptics.Kind.Heavy : Haptics.Kind.Medium); };
            input.onDoubleTap = () => { if (state != State.Play && state != State.Free) return; if (!car.flightEnabled && car.grounded == 0) { ui.Toast("FLIGHT FINS NEEDED · BUY THEM AT THE VINE YARD"); return; } if (car.ToggleFlight()) { sound.Sfx("mode"); Haptics.Play(Haptics.Kind.Light); if (car.flying) { ui.Toast(Settings.oneThumb ? "FLIGHT · DRAG TO BANK AND CLIMB · DOUBLE-TAP TO DROP" : "FLIGHT · LEFT THUMB STEERS · DOUBLE-TAP TO DROP"); CoachDone("flight"); } } };
            sound = new GameObject("Audio").AddComponent<SynthAudio>(); sound.transform.SetParent(transform, false); sound.muted = !Settings.sound;
            fx = new GameObject("Fx").AddComponent<Fx>(); fx.transform.SetParent(transform, false); fx.Init();
            ui = new GameObject("UI").AddComponent<GameUI>(); ui.transform.SetParent(transform, false); ui.game = this; ui.Build();
            input.blocked = OverUI;

            atmos.Apply(Settings.atmos);
            // the menu is the workshop; a level is only built when you drive
            Workshop.Build(transform, camera3d); Physics.SyncTransforms();
            ToMenu();
        }

        static readonly System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult> hits = new();
        static bool OverUI(Vector2 px)
        {
            var es = UnityEngine.EventSystems.EventSystem.current; if (es == null) return false;
            hits.Clear(); es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = px }, hits); return hits.Count > 0;
        }

        // ---------------- levels ----------------
        IEnumerator LoadLevel(int i, System.Action done)
        {
            state = State.Loading; var L = Levels[i]; ui.Loading(true, L.Name + " · " + L.Blurb);
            Workshop.SetActive(false);
            yield return null; yield return null;
            if (levelRoot) Destroy(levelRoot.gameObject);
            levelRoot = new GameObject("Level_" + L.Id).transform; levelRoot.SetParent(transform, false);
            veg = levelRoot.gameObject.AddComponent<Vegetation>(); veg.Init(camera3d, 7 + i);
            var amb = levelRoot.gameObject.AddComponent<Ambience>(); amb.Init(camera3d);
            ctx = new LevelContext { kit = new MeshKit(levelRoot), veg = veg, root = levelRoot, amb = amb, rng = new System.Random(1337 + i * 101) };
            L.Build(ctx); ctx.kit.Build(true); Atmos.MistHOverride = L.MistHeight; Atmos.MistScale = L.MistScale; Atmos.MistHeightOverride = L.MistHeightOverride;
            atmos.Apply(L.Atmosphere >= 0 && !Settings.atmosPinned ? L.Atmosphere : Settings.atmos);
            Settings.ApplyQuality(veg);
            builtLevel = i; Physics.SyncTransforms();
            // the top-down map (courier levels) and the pedestrians walking the sidewalks
            map = L.IsCourier ? MapData.Bake(ctx) : null; ui.minimap.SetData(map); ui.minimap.gameObject.SetActive(false);
            if (L.Walkways != null) levelRoot.gameObject.AddComponent<Crowd>().Init(camera3d, L.Walkways, 34, 99 + i);
            car.frozen = true; car.Place(ctx.spawn, ctx.spawnYaw, .9f); tracks.ResetAll(); cam.Snap(ctx.spawnYaw);
            yield return new WaitForFixedUpdate();
            ui.Loading(false); done?.Invoke();
        }
        public void SelectLevel(int i)
        {
            if (state != State.Menu) return;
            Settings.level = i; Settings.Save(); ui.RefreshMenu();   // nothing is built until DRIVE
        }
        public void CycleLevel(int d) => SelectLevel((Settings.level + d + Levels.Length) % Levels.Length);

        // ---------------- flow ----------------
        public void ToMenu()
        {
            state = State.Menu; paused = false; Time.timeScale = 1; input.active = false; cam.menu = true; car.frozen = true; car.flying = false;
            score = null; race = null; courier?.Dispose(); courier = null; looks.ResetLadder();
            // into the workshop: the level sleeps, the car rolls onto the turntable, the lights come on
            if (levelRoot) levelRoot.gameObject.SetActive(false);
            Workshop.SetActive(true); car.PlaceExact(Workshop.O + new Vector3(0, .07f + .9f, 0), 200); tracks.ResetAll(); atmos.Interior();
            ui.ShowMenu();
        }
        public void StartRun(bool free)
        {
            if (builtLevel != Settings.level || levelRoot == null) { StartCoroutine(LoadLevel(Settings.level, () => StartRun(free))); return; }
            // out of the workshop and into the level
            Workshop.SetActive(false); levelRoot.gameObject.SetActive(true); var Lv = Levels[Settings.level];
            Atmos.MistHOverride = Lv.MistHeight; Atmos.MistScale = Lv.MistScale; Atmos.MistHeightOverride = Lv.MistHeightOverride;
            atmos.Apply(Lv.Atmosphere >= 0 && !Settings.atmosPinned ? Lv.Atmosphere : Settings.atmos); Physics.SyncTransforms();
            ui.free = free; paused = false; Time.timeScale = 1; input.oneThumb = Settings.oneThumb;
            car.Place(ctx.spawn, ctx.spawnYaw, .9f); car.fuel = 1; tracks.ResetAll(); cam.menu = false; cam.Snap(ctx.spawnYaw);
            foreach (var r in ctx.rings) { r.active = true; r.cool = 0; r.side = float.NaN; }
            score = new Scoring(car, Levels[Settings.level], ctx);
            score.onBank = (p, w, bail) => { ui.Bank(p, w, bail); if (bail) { looks.Bail(); Haptics.Play(Haptics.Kind.Error); } else { looks.Bank(score.score); Haptics.Play(Haptics.Kind.Success); } };
            score.onToast = ui.Toast; score.onSfx = sound.Sfx; score.onGoal = g => Haptics.Play(Haptics.Kind.Success);
            score.onLand = (s, p, n) => { fx.Land(p, n, s); sound.Thud(s); cam.Shake(Mathf.Min(1, s * .05f)); Haptics.Play(s > 14 ? Haptics.Kind.Heavy : Haptics.Kind.Medium); };
            score.onRing = r => { fx.RingPass(r); Haptics.Play(Haptics.Kind.Success); };
            score.onPad = p => { cam.Kick(); Haptics.Play(Haptics.Kind.Heavy); };
            score.onRespawn = () => { cam.Snap(score.safeYaw); tracks.ResetAll(); };
            race = null; var lvl = Levels[Settings.level];
            courier?.Dispose(); courier = null;
            if (lvl.IsCourier && !free) courier = new CourierMode(this, car, score, lvl, ctx);
            if (lvl.IsRace && lvl is TrackLevel tl)
            {
                if (!free)
                {
                    race = new TimeTrial(tl.track, car, score, lvl.Id);
                    race.onGate = (k, t, d) => { ui.Bank(float.IsNaN(d) ? TimeTrial.Fmt(t) : TimeTrial.Delta(d), "GATE " + k + "/" + (tl.track.cps.Count - 1) + "  ·  " + TimeTrial.Fmt(t), d > 0); sound.Sfx("hoop"); Haptics.Play(Haptics.Kind.Light); };
                    race.onLap = (n, t, best) => { ui.Bank(TimeTrial.Fmt(t), best ? "LAP " + n + "  ·  BEST LAP" : "LAP " + n + "  ·  " + TimeTrial.Delta(race.delta), false); sound.Sfx("mode"); Haptics.Play(Haptics.Kind.Success); score.Goal("lap"); };
                    race.onFinish = EndRace;
                    race.onReset = () => ui.Toast("BACK TO THE LAST GATE");
                }
                else score.autoSafe = true;
            }
            looks.ResetLadder(); ui.ShowHud(!free && courier == null, race != null, courier != null);
            state = State.Count; countT = 3.2f; car.frozen = true; input.active = true; coachStep = 0; coachT = 0;
            if (free) { state = State.Free; car.frozen = false; score.scoringOn = true; score.time = 0; ui.Count("GO"); sound.Sfx("go"); }
        }
        public void Pause(bool on)
        {
            if (state != State.Play && state != State.Free && state != State.Count) return;
            paused = on; Time.timeScale = on ? 0 : 1; input.active = !on; ui.ShowPause(on, score); if (on) sound.Drive(car, false);
        }
        public void ResetCar() { if (score != null) score.Respawn(); }
        public void PreviewBoost() => previewBoost = 1.6f;
        void End()
        {
            state = State.End; input.active = false; car.frozen = true; sound.Sfx("end");
            var id = Levels[Settings.level].Id; int best = Settings.Best(id); bool rec = score.score > best; if (rec) Settings.SetBest(id, score.score);
            ui.ShowEnd(score, Mathf.Max(best, score.score), rec);
        }
        /// <summary>Opens the courier job board (0) or the VINE YARD shop (1); the world pauses while it's open.</summary>
        public void OpenCourier(int kind)
        {
            if (courier == null) return; paused = true; Time.timeScale = 0; input.active = false; input.Clear(); ui.ShowCourier(kind);
        }
        public void CloseCourier() { paused = false; Time.timeScale = 1; input.active = true; ui.ShowCourier(-1); }
        void EndRace()
        {
            state = State.End; input.active = false; car.frozen = true; sound.Sfx("end"); Haptics.Play(Haptics.Kind.Success);
            ui.ShowRaceEnd(race, score);
        }
        void OnApplicationPause(bool p) { if (p && (state == State.Play || state == State.Free)) Pause(true); }

        // ---------------- coach ----------------
        static readonly (string verb, string text)[] COACH = {
            ("gas", "RIGHT THUMB · HOLD FOR GAS"), ("steer", "LEFT THUMB · SLIDE SIDEWAYS TO STEER"), ("boost", "RIGHT THUMB · SLIDE OR FLICK UP FOR ROCKET"),
            ("hop", "LEFT THUMB · FLICK UP TO HOP"), ("flick", "IN THE AIR · SLIDE OR FLICK TO ROTATE · HOLD STILL TO CATCH"),
            ("flight", "IN THE AIR · DOUBLE-TAP TO FLY") };
        static readonly (string verb, string text)[] COACH1 = {
            ("gas", "ONE THUMB · HOLD ANYWHERE TO DRIVE · LET GO TO BRAKE"), ("steer", "SLIDE SIDEWAYS TO STEER · GENTLY"), ("boost", "PUSH UP FOR ROCKET"),
            ("drift", "HOLD FULL LOCK AT SPEED TO POWER-SLIDE"), ("sling", "STRAIGHTEN OUT OF THE SLIDE · SLINGSHOT"), ("hop", "FLICK UP AND LET GO TO HOP"),
            ("flick", "IN THE AIR · DRAG TO FLIP AND SPIN · STIR IN A CIRCLE TO ROLL"), ("settle", "LET GO IN THE AIR · THE CAR LANDS ITSELF"), ("flight", "IN THE AIR · DOUBLE-TAP TO FLY") };
        (string verb, string text)[] Coaches => Settings.oneThumb ? COACH1 : COACH;
        void CoachDone(string v) { var C = Coaches; if (coachStep < C.Length && C[coachStep].verb == v) { coachStep++; coachT = 0; } }
        void CoachTick(float dt)
        {
            var COACH = Coaches;
            if (coachStep >= COACH.Length || !Settings.coach) { ui.Coach(""); return; }
            coachT += dt; var c = COACH[coachStep];
            if (c.verb == "drift" && car.drifting && coachT > .5f) CoachDone("drift");
            if (c.verb == "settle" && car.grounded == 0 && car.inp.settle && coachT > .3f) CoachDone("settle");
            if (c.verb == "gas" && car.inp.gas > 0 && coachT > .8f) CoachDone("gas");
            if (c.verb == "steer" && Mathf.Abs(car.inp.steer) > .3f && coachT > .8f) CoachDone("steer");
            if (c.verb == "boost" && car.boosting) CoachDone("boost");
            if (c.verb == "flick" && car.grounded == 0 && (car.inp.pitch != 0 || car.inp.roll != 0 || car.inp.spin != 0)) CoachDone("flick");
            ui.Coach(coachStep < COACH.Length ? COACH[coachStep].text : "");
        }

        // ---------------- frame ----------------
        int scrW, scrH;
        void Update()
        {
            if (Screen.width != scrW || Screen.height != scrH) { scrW = Screen.width; scrH = Screen.height; Settings.ApplyRenderScale(); }
            float dt = Time.deltaTime;
            if (state == State.Count && !paused)
            {
                float prev = countT; countT -= dt;
                for (int k = 3; k >= 1; k--) if (prev > k && countT <= k) { ui.Count(k.ToString()); sound.Sfx("count"); Haptics.Play(Haptics.Kind.Light); }
                if (countT <= 0) { state = State.Play; car.frozen = false; score.scoringOn = true; ui.Count("GO"); sound.Sfx("go"); Haptics.Play(Haptics.Kind.Heavy); }
            }
            if ((state == State.Play || state == State.Free) && !paused)
            {
                score.Tick(dt);
                if (race != null) { if (state == State.Play) race.Tick(dt); }
                else if (courier != null) { if (state == State.Play) courier.Tick(dt); }
                else if (state == State.Play) { score.time -= dt; if (score.time <= 0) { score.time = 0; End(); } } else score.time += dt;
                if (race == null && Levels[builtLevel].IsRace && car.rb.position.y < 6) { score.Respawn(); }
                if (car.rb.position.y < Levels[builtLevel].FallY) { score.Respawn(); ui.Toast("INTO THE CLOUDS · BACK YOU GO"); }
                looks.Tick(dt, true, car.grounded == 0, car.drifting, car.rb.position, m => { ui.Toast("LOOK · " + Looks.NAMES[m] + " · " + Looks.SUBS[m]); sound.Sfx("mode"); });
                CoachTick(dt);
                if (Input.GetKeyDown(KeyCode.R)) ResetCar();
            }
            else { car.ClearEvents(); looks.Tick(dt, false, false, false, car.rb.position, null); }
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) Pause(!paused);
            if (state == State.Count) ui.Coach(Settings.coach ? (Settings.oneThumb ? "ONE THUMB · HOLD TO DRIVE · SLIDE TO STEER · LET GO TO BRAKE · PULL DOWN TO REVERSE" : "TWO THUMBS · LEFT STEERS THE BODY · RIGHT IS POWER") : "");

            // visual: wheels, steering, plume
            car.HubHeights(hubY, spin); previewBoost = Mathf.Max(0, previewBoost - dt);
            visual.Pose(hubY, spin, car.steerAngle, car.boosting || previewBoost > 0, car.inp.brake > 0, dt, car.flying);
            sound.Drive(car, state == State.Play || state == State.Free || state == State.Count);
            if (state != State.Menu) { fx.Tick(dt, ctx); if (builtLevel >= 0) Levels[builtLevel].Tick(dt); }
        }
    }
}
