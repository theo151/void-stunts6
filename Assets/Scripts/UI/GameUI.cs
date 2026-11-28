using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VoidStunts
{
    /// <summary>
    /// The interface, built in code. One calm system everywhere:
    /// paper cards (#F2F1ED) with ink type, a soft-grey field for secondary controls, ink for the one primary action,
    /// dark glass capsules over the 3D view, volt only as a small signal (fuel, combo, selected dot), red only for the record dot and bails.
    /// Nothing sits over the car: the HUD lives in the top band, hints sit by the thumb they refer to.
    /// The menu and sheets are rebuilt when the device rotates (portrait = bottom card, landscape = right column).
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        public Game game; public bool free;

        // palette
        static readonly Color PaperC = new(.949f, .945f, .929f, .96f), Field = new(.886f, .882f, .867f, 1), Ink = new(.067f, .07f, .075f, 1),
            Ink60 = new(.067f, .07f, .075f, .6f), Ink35 = new(.067f, .07f, .075f, .35f), Ink10 = new(.067f, .07f, .075f, .1f), GlassC = new(.06f, .062f, .068f, .52f),
            White = new(.97f, .965f, .95f, 1), White70 = new(.97f, .965f, .95f, .72f), Volt = new(.831f, 1, 0, 1), Red = new(1, .16f, .12f, 1);

        RectTransform safe, menu, sheet, hud, pause, end, loading;
        int sheetKind = -1; bool portrait, built;

        // hud parts
        Text score, mult, speed, timer, toast, bankPts, bankWhat, countT, coachT, deltaT, jobT; bool raceHud, courierHud; Button jobBtn, shopBtn; RectTransform courierPanel; string courierMsg = "";
        RectTransform bank, toastBox, coachBox, countBox, fuelFill; CanvasGroup bankG, toastG, countG, coachG; Image bankBg;
        float bankT, toastT, countT0 = -1; string countS = "";
        readonly List<Image> thumbDots = new();
        // v0.17: minimap, dialogue card, one-thumb ring, garage
        public MiniMapUI minimap; RectTransform sayBox; CanvasGroup sayG; RawImage sayFace; Text sayName, sayRole, sayText; string sayFull = ""; float sayT, sayDur, sayAge;
        RectTransform oneRing; Image oneRingImg, oneDot, oneCharge; Sprite ringGround, ringAir; Text oneHint;
        int garageTab; CarStyle edit; Vector2 garageScroll = new(0, 1);
        RectTransform fareTag; Text fareTagT;
        // pause / end
        Text endHead, pauseGoals, endScore, endBest, endStats, endGoals; Text loadingT; 

        // ================================================================ building blocks
        static RectTransform R(string n, Transform p) => UIKit.Rect(n, p);
        static RectTransform At(string n, Transform p, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size) => UIKit.Box(n, p, anchor, pivot, pos, size);
        static void Stretch(RectTransform r, float l, float b, float rt, float t) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rt, -t); }
        static void TopStrip(RectTransform r, float y, float h, float l = 0, float rt = 0) { r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(.5f, 1); r.offsetMin = new Vector2(l, -y - h); r.offsetMax = new Vector2(-rt, -y); }
        static Image Fill(RectTransform r, Color c, Sprite s = null) { var i = r.gameObject.AddComponent<Image>(); i.sprite = s ?? UIKit.CardSprite; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.4f; i.color = c; return i; } // ≈8-unit corners: fit every control, never squashed
        static Text T(Transform p, string s, int size, Color c, TextAnchor a, Font f = null) { var t = UIKit.Label(p, s, size, c, a, f ?? UIKit.Mono); t.horizontalOverflow = HorizontalWrapMode.Overflow; return t; }

        /// <summary>A button: shape (pill/card), background, label colour. Haptic tick on press.</summary>
        static Button Btn(Transform p, string label, Color bg, Color fg, int size, System.Action act, Font f = null, bool card = false)
        {
            var r = R("Btn " + label, p); var img = Fill(r, bg, card ? UIKit.CardSprite : UIKit.CardSprite);
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.selectedColor = Color.white; cb.pressedColor = new Color(.82f, .82f, .82f); cb.fadeDuration = .05f; b.colors = cb;
            b.onClick.AddListener(() => { Haptics.Play(Haptics.Kind.Selection); game_.sound?.Sfx("tick"); act?.Invoke(); });
            if (label.Length > 0) { var t = T(r, label, size, fg, TextAnchor.MiddleCenter, f ?? UIKit.MonoBold); t.name = "Label"; }
            return b;
        }
        static Game game_;

        public void Build()
        {
            game_ = game;
            UIKit.MakeCanvas(transform, out safe);
            portrait = Screen.height >= Screen.width;
            BuildHud(); BuildPause(); BuildEnd(); BuildMenu(); BuildLoading();
            built = true; ShowMenu();
        }

        // ================================================================ menu
        void BuildMenu()
        {
            bool wasActive = menu == null || menu.gameObject.activeSelf;
            if (menu != null) Destroy(menu.gameObject);
            menu = R("Menu", safe); menu.SetSiblingIndex(1);

            // brand, top-left; a quiet status line; the record dot top-right
            UIKit.Matrix(menu, "VOID STUNTS", 17, portrait ? Ink : Ink, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -22));
            var sub = T(menu, "VS-02  ·  PROTOTYPE  ·  V" + Application.version, 9, Ink60, TextAnchor.UpperLeft); var sr = sub.rectTransform; sr.anchorMin = sr.anchorMax = new Vector2(0, 1); sr.pivot = new Vector2(0, 1); sr.sizeDelta = new Vector2(300, 14); sr.anchoredPosition = new Vector2(23, -46);

            // the card
            var L = game.Levels; int n = L.Length; int cols = portrait ? (n > 3 ? 2 : n) : (n > 4 ? 2 : 1), rowsN = Mathf.CeilToInt(n / (float)cols);
            float tileH = portrait ? (n > 3 ? 62 : 86) : (cols > 1 ? 54 : n > 3 ? 48 : 58), gap = 6;
            float cardH = 38 + rowsN * (tileH + gap) - gap + 14 + 46 + 64 + 44;
            var card = R("Card", menu); Fill(card, PaperC);
            if (portrait) { card.anchorMin = new Vector2(0, 0); card.anchorMax = new Vector2(1, 0); card.pivot = new Vector2(.5f, 0); card.offsetMin = new Vector2(10, 10); card.offsetMax = new Vector2(-10, 10 + cardH); }
            else { card.anchorMin = new Vector2(1, 0); card.anchorMax = new Vector2(1, 1); card.pivot = new Vector2(1, .5f); card.offsetMin = new Vector2(-332, 10); card.offsetMax = new Vector2(-10, -10); }

            float y = 18;
            var lab = T(card, "TRACK", 9, Ink60, TextAnchor.UpperLeft, UIKit.MonoBold); TopStrip(lab.rectTransform, y, 12, 18, 18); y += 20;

            // level tiles: a 2×2 grid (or a row) in portrait, a stack in landscape
            bool compact = tileH < 70;
            for (int i = 0; i < n; i++)
            {
                int k = i; bool on = Settings.level == i; int cI = i % cols, rI = i / cols;
                var b = Btn(card, "", on ? Ink : Field, Ink, 10, () => { if (Settings.level != k) game.SelectLevel(k); }, null, true);
                var r = (RectTransform)b.transform;
                if (portrait || cols > 1) { float ty = y + rI * (tileH + gap); r.anchorMin = new Vector2((float)cI / cols, 1); r.anchorMax = new Vector2((float)(cI + 1) / cols, 1); r.pivot = new Vector2(.5f, 1); r.offsetMin = new Vector2(cI == 0 ? 16 : gap / 2, -ty - tileH); r.offsetMax = new Vector2(cI == cols - 1 ? -16 : -gap / 2, -ty); }
                else TopStrip(r, y + i * (tileH + gap), tileH, 16, 16);
                Color fg = on ? White : Ink, fg2 = on ? White70 : Ink60;
                var nm = T(r, L[i].Name, 12, fg, TextAnchor.UpperLeft, UIKit.Wide); TopStrip(nm.rectTransform, compact ? 9 : 11, 16, 12, 8);
                var bl = T(r, L[i].Blurb, 8, fg2, TextAnchor.UpperLeft); bl.horizontalOverflow = HorizontalWrapMode.Wrap; TopStrip(bl.rectTransform, compact ? 27 : 32, compact ? 12 : 24, 12, 8);
                string bestS;
                if (L[i].IsRace) { float bl2 = PlayerPrefs.GetFloat("vs.lap." + L[i].Id, 0); bestS = bl2 > 0 ? "LAP " + TimeTrial.Fmt(bl2) : "—"; }
                else { int best = Settings.Best(L[i].Id); bestS = best > 0 ? "BEST " + best.ToString("N0") : "—"; }
                var be = T(r, bestS, 8, fg2, portrait || cols > 1 ? TextAnchor.LowerLeft : TextAnchor.UpperRight, UIKit.MonoBold);
                if (portrait || cols > 1) { var br = be.rectTransform; br.anchorMin = new Vector2(0, 0); br.anchorMax = new Vector2(1, 0); br.pivot = new Vector2(0, 0); br.offsetMin = new Vector2(compact ? 40 : 12, compact ? 7 : 9); br.offsetMax = new Vector2(-8, compact ? 19 : 21); }
                else TopStrip(be.rectTransform, 10, 12, 12, 12);
                if (on) { var bar = At("Sel", r, new Vector2(0, 0), new Vector2(0, 0), new Vector2(12, portrait && !compact ? 30 : compact ? 11 : 10), new Vector2(18, 3)); bar.gameObject.AddComponent<Image>().color = Volt; }
            }
            y += portrait || cols > 1 ? rowsN * (tileH + gap) - gap + 14 : n * (tileH + gap) + 8;

            // mode: a segmented control
            var seg = R("Mode", card); Fill(seg, Field, UIKit.CardSprite); TopStrip(seg, y, 36, 16, 16);
            string[] modes = L[Settings.level].IsRace ? new[] { "TIME TRIAL · 3 LAPS", "FREE ROAM" } : L[Settings.level].IsCourier ? new[] { "COURIER · CAREER", "FREE ROAM" } : new[] { "RUN · 3:00", "FREE ROAM" };
            for (int i = 0; i < 2; i++)
            {
                bool on = (i == 1) == free; int k = i;
                var b = Btn(seg, modes[i], on ? White : new Color(0, 0, 0, 0), on ? Ink : Ink60, 10, () => { free = k == 1; BuildMenu(); });
                var r = (RectTransform)b.transform; r.anchorMin = new Vector2(i * .5f, 0); r.anchorMax = new Vector2((i + 1) * .5f, 1); r.offsetMin = new Vector2(i == 0 ? 3 : 1.5f, 3); r.offsetMax = new Vector2(i == 0 ? -1.5f : -3, -3);
            }
            y += 46;

            // the one primary action
            var go = Btn(card, "DRIVE", Ink, White, 14, () => game.StartRun(free), UIKit.Wide); TopStrip((RectTransform)go.transform, y, 54, 16, 16);
            
            y += 64;

            // secondary: four quiet text buttons
            string[] links = { "GARAGE", "LOOKS", "ATMOS", "SETTINGS" };
            var row = R("Links", card);
            if (portrait) TopStrip(row, y, 30, 10, 10); else { row.anchorMin = new Vector2(0, 0); row.anchorMax = new Vector2(1, 0); row.pivot = new Vector2(.5f, 0); row.offsetMin = new Vector2(10, 10); row.offsetMax = new Vector2(-10, 40); }
            for (int i = 0; i < 4; i++)
            {
                int k = i; var b = Btn(row, links[i], new Color(0, 0, 0, 0), Ink, 9, () => OpenSheet(k));
                var r = (RectTransform)b.transform; r.anchorMin = new Vector2(i / 4f, 0); r.anchorMax = new Vector2((i + 1) / 4f, 1); r.offsetMin = r.offsetMax = Vector2.zero;
            }
            if (!wasActive) menu.gameObject.SetActive(false);
        }
        public void RefreshMenu() { if (built) BuildMenu(); }

        // ================================================================ sheets
        void OpenSheet(int k) { sheetKind = k; game.cam.sheetOpen = true; BuildSheet(); }
        void CloseSheet() { sheetKind = -1; if (sheet) Destroy(sheet.gameObject); sheet = null; game.cam.sheetOpen = false; Settings.Save(); BuildMenu(); }

        void BuildSheet()
        {
            if (sheet) Destroy(sheet.gameObject);
            if (sheetKind < 0) return;
            if (sheetKind == 0) { BuildGarage(); return; }
            var items = new List<(string label, string tag, bool on, System.Action act)>(); string head = ""; string hint = "";
            if (sheetKind == 1)
            {
                head = "LOOKS"; hint = "TAP TO USE  ·  TAP AGAIN TO STAR  ·  STARRED LOOKS JOIN THE MOMENTUM LADDER";
                for (int i = 0; i < Looks.NAMES.Length; i++)
                {
                    int k = i; bool fav = System.Array.IndexOf(Settings.favs, i) >= 0;
                    items.Add((Looks.NAMES[i], (fav ? "STARRED  ·  " : "") + Looks.SUBS[i], Settings.look == i, () =>
                    {
                        if (Settings.look == k) { var l = new List<int>(Settings.favs); if (l.Contains(k)) l.Remove(k); else l.Add(k); Settings.favs = l.ToArray(); game.looks.favs = l; }
                        else { Settings.look = k; game.looks.SetBase(k); }
                    }));
                }
                items.Add(("AUTO LADDER", Settings.autoLooks ? "ON" : "OFF", Settings.autoLooks, () => { Settings.autoLooks = !Settings.autoLooks; game.looks.auto = Settings.autoLooks; }));
            }
            else if (sheetKind == 2)
            {
                head = "ATMOSPHERE"; var lv = game.Levels[Settings.level];
                if (lv.Atmosphere >= 0) items.Add(("TRACK DEFAULT", Atmos.PRESETS[lv.Atmosphere].name, !Settings.atmosPinned, () => { Settings.atmosPinned = false; game.atmos.Apply(lv.Atmosphere); }));
                for (int i = 0; i < Atmos.PRESETS.Length; i++) { int k = i; items.Add((Atmos.PRESETS[i].name, "", (Settings.atmosPinned || lv.Atmosphere < 0) && Settings.atmos == i, () => { Settings.atmos = k; Settings.atmosPinned = true; game.atmos.Apply(k); })); }
            }
            else
            {
                head = "SETTINGS";
                items.Add(("CONTROLS", Settings.oneThumb ? "ONE THUMB · FLOW" : "TWO THUMBS", Settings.oneThumb, () => { Settings.oneThumb = !Settings.oneThumb; game.input.oneThumb = Settings.oneThumb; }));
                items.Add(("LOOK STRENGTH", Settings.STRENGTH[Settings.lookStrength], false, () => { Settings.lookStrength = (Settings.lookStrength + 1) % 3; Settings.ApplyLookStrength(); }));
                string[] qd = { "SMOOTHEST", "DEFAULT", "SHARPEST" };
                for (int i = 0; i < 3; i++) { int k = i; items.Add((Settings.QUALITY[i], qd[i], Settings.quality == i, () => { Settings.quality = k; Settings.ApplyQuality(game.veg); })); }
                items.Add(("120 HZ", Settings.hz120 ? "ON" : "OFF", Settings.hz120, () => { Settings.hz120 = !Settings.hz120; Settings.ApplyQuality(game.veg); }));
                items.Add(("SOUND", Settings.sound ? "ON" : "OFF", Settings.sound, () => { Settings.sound = !Settings.sound; game.sound.muted = !Settings.sound; }));
                items.Add(("HAPTICS", Settings.haptics ? "ON" : "OFF", Settings.haptics, () => { Settings.haptics = !Settings.haptics; Haptics.enabled = Settings.haptics; }));
                items.Add(("CONTROL HINTS", Settings.coach ? "ON" : "OFF", Settings.coach, () => { Settings.coach = !Settings.coach; }));
            }

            sheet = R("Sheet", safe);
            var dim = R("Dim", sheet); dim.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .18f); dim.gameObject.AddComponent<Button>().onClick.AddListener(CloseSheet);
            var card = R("Card", sheet); Fill(card, PaperC);
            int cols = !portrait && items.Count > 7 ? 2 : 1; float rowH = 38; int rows = Mathf.CeilToInt(items.Count / (float)cols);
            float hintH = hint.Length > 0 ? 30 : 0, h = 62 + rows * rowH + hintH + 14;
            if (portrait) { card.anchorMin = new Vector2(0, 0); card.anchorMax = new Vector2(1, 0); card.pivot = new Vector2(.5f, 0); card.offsetMin = new Vector2(10, 10); card.offsetMax = new Vector2(-10, 10 + h); }
            else { float w = cols == 2 ? 470 : 340; card.anchorMin = new Vector2(1, 0); card.anchorMax = new Vector2(1, 1); card.pivot = new Vector2(1, .5f); card.offsetMin = new Vector2(-10 - w, 10); card.offsetMax = new Vector2(-10, -10); }

            var title = T(card, head, 14, Ink, TextAnchor.MiddleLeft, UIKit.Wide); TopStrip(title.rectTransform, 18, 26, 20, 100);
            var done = Btn(card, "DONE", Ink, White, 10, CloseSheet); var dr = (RectTransform)done.transform; dr.anchorMin = dr.anchorMax = new Vector2(1, 1); dr.pivot = new Vector2(1, 1); dr.sizeDelta = new Vector2(76, 32); dr.anchoredPosition = new Vector2(-14, -15);

            for (int i = 0; i < items.Count; i++)
            {
                var (label, tag, on, act) = items[i]; int c = i / rows, rI = i % rows;
                var b = Btn(card, "", new Color(0, 0, 0, 0), Ink, 10, () => { act(); BuildSheet(); });
                var r = (RectTransform)b.transform; r.anchorMin = new Vector2(c / (float)cols, 1); r.anchorMax = new Vector2((c + 1) / (float)cols, 1); r.pivot = new Vector2(.5f, 1);
                r.offsetMin = new Vector2(c == 0 ? 14 : 6, -62 - (rI + 1) * rowH); r.offsetMax = new Vector2(c == cols - 1 ? -14 : -6, -62 - rI * rowH);
                var lt = T(r, label, 11, Ink, TextAnchor.MiddleLeft, UIKit.MonoBold); Stretch(lt.rectTransform, 22, 0, 8, 0);
                if (tag.Length > 0) { var tt = T(r, tag, 8, Ink60, TextAnchor.MiddleRight); Stretch(tt.rectTransform, 120, 0, 8, 0); }
                // selected row: a filled field and a short volt bar at the left edge (no radio circles)
                if (on) { var bgr = R("On", r); bgr.SetAsFirstSibling(); Stretch(bgr, 0, 2, 0, 2); Fill(bgr, Field); var sel = At("Sel", r, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(10, 0), new Vector2(3, 16)); sel.gameObject.AddComponent<Image>().color = Ink; }
                if (rI < rows - 1) { var line = R("Rule", r); line.anchorMin = new Vector2(0, 0); line.anchorMax = new Vector2(1, 0); line.offsetMin = new Vector2(4, 0); line.offsetMax = new Vector2(-4, 1); line.gameObject.AddComponent<Image>().color = Ink10; }
            }
            if (hintH > 0) { var ht = T(card, hint, 8, Ink60, TextAnchor.UpperLeft); ht.horizontalOverflow = HorizontalWrapMode.Wrap; TopStrip(ht.rectTransform, 62 + rows * rowH + 10, hintH, 20, 20); }
            sheet.SetAsLastSibling(); loading.SetAsLastSibling();
        }

        // ================================================================ HUD
        void BuildHud()
        {
            hud = R("Hud", safe);
            // left: score, combo, speed
            score = T(hud, "0", 24, White, TextAnchor.UpperLeft, UIKit.Wide); Corner(score.rectTransform, new Vector2(0, 1), new Vector2(18, -14), new Vector2(240, 30));
            Shade(score);
            mult = T(hud, "", 10, Ink, TextAnchor.MiddleCenter, UIKit.MonoBold); var mb = mult.transform.parent;
            var multBox = At("Combo", hud, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -48), new Vector2(46, 18)); Fill(multBox, Volt, UIKit.CardSprite);
            mult.transform.SetParent(multBox, false); Stretch(mult.rectTransform, 0, 0, 0, 0);
            speed = T(hud, "0 KM/H", 9, White70, TextAnchor.UpperLeft, UIKit.MonoBold); Corner(speed.rectTransform, new Vector2(0, 1), new Vector2(19, -70), new Vector2(160, 14)); Shade(speed);

            // centre: timer capsule with the boost-fuel line under it
            var tb = At("Timer", hud, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -14), new Vector2(72, 26)); Fill(tb, GlassC, UIKit.CardSprite);
            timer = T(tb, "3:00", 12, White, TextAnchor.MiddleCenter, UIKit.MonoBold); Stretch(timer.rectTransform, 0, 0, 0, 0);
            var fb = At("Fuel", hud, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -46), new Vector2(96, 3)); var fbi = fb.gameObject.AddComponent<Image>(); fbi.color = new Color(1, 1, 1, .22f); fbi.raycastTarget = false;
            deltaT = T(hud, "", 11, White, TextAnchor.UpperCenter, UIKit.MonoBold); Corner(deltaT.rectTransform, new Vector2(.5f, 1), new Vector2(0, -54), new Vector2(160, 16)); deltaT.rectTransform.pivot = new Vector2(.5f, 1); Shade(deltaT);
            // courier: JOBS / SHOP buttons beside pause, and a two-line job status under the capsule
            jobBtn = Btn(hud, "JOURNAL", Ink, White, 9, () => game.OpenCourier(0), UIKit.MonoBold); Corner((RectTransform)jobBtn.transform, new Vector2(1, 1), new Vector2(-58, -10), new Vector2(74, 38));
            shopBtn = Btn(hud, "SHOP", Volt, Ink, 9, () => game.OpenCourier(1), UIKit.MonoBold); Corner((RectTransform)shopBtn.transform, new Vector2(1, 1), new Vector2(-138, -10), new Vector2(62, 38));
            jobT = T(hud, "", 9, White, TextAnchor.UpperCenter, UIKit.MonoBold); jobT.horizontalOverflow = HorizontalWrapMode.Wrap; jobT.lineSpacing = 1.2f;
            Corner(jobT.rectTransform, new Vector2(.5f, 1), new Vector2(0, -76), new Vector2(330, 34)); jobT.rectTransform.pivot = new Vector2(.5f, 1); Shade(jobT);
            fuelFill = R("Fill", fb); var ffi = fuelFill.gameObject.AddComponent<Image>(); ffi.color = Volt; ffi.raycastTarget = false;

            // right: pause
            var pb = Btn(hud, "", GlassC, White, 10, () => game.Pause(true)); var pr = (RectTransform)pb.transform; pr.anchorMin = pr.anchorMax = new Vector2(1, 1); pr.pivot = new Vector2(1, 1); pr.sizeDelta = new Vector2(38, 38); pr.anchoredPosition = new Vector2(-14, -10);
            for (int i = 0; i < 2; i++) { var bar = At("Bar", pb.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(i == 0 ? -4 : 4, 0), new Vector2(3, 12)); var bi = bar.gameObject.AddComponent<Image>(); bi.color = White; bi.raycastTarget = false; }

            // scoring popup (moves with orientation), toast, count-in, coach
            bank = R("Bank", hud); bankBg = Fill(bank, GlassC); bankBg.raycastTarget = false; bankG = bank.gameObject.AddComponent<CanvasGroup>(); bankG.blocksRaycasts = false;
            bankPts = T(bank, "", 20, White, TextAnchor.UpperCenter, UIKit.Wide); TopStrip(bankPts.rectTransform, 10, 26, 10, 10);
            bankWhat = T(bank, "", 9, White70, TextAnchor.UpperCenter, UIKit.MonoBold); bankWhat.horizontalOverflow = HorizontalWrapMode.Wrap; TopStrip(bankWhat.rectTransform, 40, 26, 12, 12);
            bank.gameObject.SetActive(false);
            toastBox = At("Toast", hud, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -60), new Vector2(300, 26)); Fill(toastBox, GlassC, UIKit.CardSprite).raycastTarget = false; toastG = toastBox.gameObject.AddComponent<CanvasGroup>(); toastG.blocksRaycasts = false;
            toast = T(toastBox, "", 9, White, TextAnchor.MiddleCenter, UIKit.MonoBold); Stretch(toast.rectTransform, 12, 0, 12, 0); toastBox.gameObject.SetActive(false);
            countBox = At("Count", hud, new Vector2(.5f, .64f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(300, 90)); countG = countBox.gameObject.AddComponent<CanvasGroup>(); countG.blocksRaycasts = false;
            countT = T(countBox, "", 54, White, TextAnchor.MiddleCenter, UIKit.Wide); Stretch(countT.rectTransform, 0, 0, 0, 0); Shade(countT); countBox.gameObject.SetActive(false);
            coachBox = R("Coach", hud); Fill(coachBox, GlassC, UIKit.CardSprite).raycastTarget = false; coachG = coachBox.gameObject.AddComponent<CanvasGroup>(); coachG.blocksRaycasts = false;
            coachT = T(coachBox, "", 9, White, TextAnchor.MiddleCenter, UIKit.MonoBold); Stretch(coachT.rectTransform, 14, 0, 14, 0); coachBox.gameObject.SetActive(false);
            for (int i = 0; i < 4; i++) { var r = At("Thumb", hud, Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, i % 2 == 0 ? new Vector2(6, 6) : new Vector2(12, 12)); var d = r.gameObject.AddComponent<Image>(); d.color = new Color(1, 1, 1, i % 2 == 0 ? .35f : .75f); d.raycastTarget = false; thumbDots.Add(d); d.enabled = false; }
            PlaceBank();
            BuildHud17();
            hud.gameObject.SetActive(false);
        }

        // ================================================================ v0.17 HUD parts
        void BuildHud17()
        {
            minimap = MiniMapUI.Make(hud); minimap.gameObject.SetActive(false);
            // the dialogue card: portrait, name, role, the line typed out — never blocks a touch
            sayBox = At("Say", hud, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -92), new Vector2(318, 72)); var sb = Fill(sayBox, new Color(.06f, .062f, .068f, .7f)); sb.raycastTarget = false;
            sayG = sayBox.gameObject.AddComponent<CanvasGroup>(); sayG.blocksRaycasts = false; sayG.interactable = false;
            var fr = At("Face", sayBox, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(8, 0), new Vector2(56, 56)); sayFace = fr.gameObject.AddComponent<RawImage>(); sayFace.raycastTarget = false;
            sayName = T(sayBox, "", 10, White, TextAnchor.UpperLeft, UIKit.Wide); TopStrip(sayName.rectTransform, 8, 14, 74, 10);
            sayRole = T(sayBox, "", 7, new Color(1f, .78f, .88f, .85f), TextAnchor.UpperLeft, UIKit.MonoBold); TopStrip(sayRole.rectTransform, 23, 10, 75, 10);
            sayText = T(sayBox, "", 9, White, TextAnchor.UpperLeft); sayText.horizontalOverflow = HorizontalWrapMode.Wrap; sayText.lineSpacing = 1.1f; TopStrip(sayText.rectTransform, 36, 34, 75, 10);
            sayBox.gameObject.SetActive(false);
            // one-thumb ring: drawn at the thumb's anchor; the zones are marked on it (rocket up, brake/drift down)
            ringGround = RingSprite(false); ringAir = RingSprite(true);
            oneRing = At("OneRing", hud, Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, new Vector2(124, 124)); oneRingImg = oneRing.gameObject.AddComponent<Image>(); oneRingImg.sprite = ringGround; oneRingImg.raycastTarget = false; oneRingImg.color = new Color(1, 1, 1, .85f);
            var ch = At("Charge", oneRing, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(138, 138)); oneCharge = ch.gameObject.AddComponent<Image>(); oneCharge.sprite = UIKit.RingSprite; oneCharge.type = Image.Type.Filled; oneCharge.fillMethod = Image.FillMethod.Radial360; oneCharge.fillOrigin = 2; oneCharge.color = new Color(1f, .55f, .7f, .9f); oneCharge.raycastTarget = false; oneCharge.fillAmount = 0;
            var dt = At("Dot", hud, Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, new Vector2(22, 22)); oneDot = dt.gameObject.AddComponent<Image>(); oneDot.sprite = UIKit.DotSprite; oneDot.color = new Color(.97f, .96f, .93f, .9f); oneDot.raycastTarget = false;
            oneHint = T(oneRing, "", 7, new Color(1, 1, 1, .7f), TextAnchor.UpperCenter, UIKit.MonoBold); var oh = oneHint.rectTransform; oh.anchorMin = oh.anchorMax = new Vector2(.5f, 0); oh.pivot = new Vector2(.5f, 1); oh.sizeDelta = new Vector2(200, 12); oh.anchoredPosition = new Vector2(0, -6);
            oneRing.gameObject.SetActive(false); oneDot.gameObject.SetActive(false);
            // a floating name tag over the nearest named character waiting at the kerb
            fareTag = At("FareTag", hud, Vector2.zero, new Vector2(.5f, 0), Vector2.zero, new Vector2(160, 18)); Fill(fareTag, new Color(.06f, .062f, .068f, .62f)).raycastTarget = false;
            fareTagT = T(fareTag, "", 8, White, TextAnchor.MiddleCenter, UIKit.MonoBold); Stretch(fareTagT.rectTransform, 6, 0, 6, 0); fareTag.gameObject.SetActive(false);
        }
        /// <summary>The one-thumb ring: a fine circle with a volt arc at the top (rocket) and a rose arc at the bottom (brake · drift); in the air, four small chevrons.</summary>
        static Sprite RingSprite(bool air)
        {
            int S = 128; var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; var px = new Color32[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (x + .5f) / S * 2 - 1, v = (y + .5f) / S * 2 - 1, r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u) * Mathf.Rad2Deg; Color c = new(1, 1, 1, 0);
                float line = Mathf.Clamp01(1 - Mathf.Abs(r - .9f) * S * .5f / 1.1f);
                if (!air)
                {
                    c = new Color(1, 1, 1, line * .35f);
                    float arc = Mathf.Clamp01(1 - Mathf.Abs(r - .9f) * S * .5f / 2.4f);
                    if (a > 58 && a < 122) c = new Color(.83f, 1f, .1f, arc * .9f);
                    if (a < -40 && a > -140) c = new Color(1f, .5f, .68f, arc * .85f);
                    if (Mathf.Abs(Mathf.Abs(a) - 0) < 3 || Mathf.Abs(Mathf.Abs(a) - 180) < 3) c.a = Mathf.Max(c.a, Mathf.Clamp01(1 - Mathf.Abs(r - .82f) * 20) * .6f);
                }
                else
                {
                    bool dash = Mathf.Repeat(a + 360, 15) < 7; c = new Color(.7f, 1f, .92f, dash ? line * .5f : 0);
                    for (int k = 0; k < 4; k++)
                    {
                        float ca = k * 90 * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(ca), Mathf.Sin(ca)); var q = new Vector2(u, v);
                        float along = Vector2.Dot(q, d) - .72f, side = Mathf.Abs(Vector2.Dot(q, new Vector2(-d.y, d.x)));
                        if (along > -.08f && along < .02f && side < .12f + along) c = new Color(.7f, 1f, .92f, .85f);
                    }
                }
                px[y * S + x] = c;
            }
            t.SetPixels32(px); t.Apply(false, true); return Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(.5f, .5f), 100);
        }
        /// <summary>A passenger (or the mechanic) speaks: portrait, name, the line typed out, then it fades.</summary>
        public void Say(string name, string role, PersonLook look, string text, float secs = 4)
        {
            if (sayBox == null) return; sayFace.texture = Portrait.For(look); sayName.text = name; sayRole.text = role; sayFull = text; sayText.text = ""; sayAge = 0; sayDur = Mathf.Max(secs, text.Length / 22f + 1.5f); sayT = sayDur;
            sayBox.gameObject.SetActive(true); sayBox.SetAsLastSibling(); sayG.alpha = 0;
        }
        static void Corner(RectTransform r, Vector2 a, Vector2 pos, Vector2 size) { r.anchorMin = r.anchorMax = a; r.pivot = a; r.sizeDelta = size; r.anchoredPosition = pos; }
        static void Shade(Text t) { var s = t.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, .35f); s.effectDistance = new Vector2(0, -1); }
        void PlaceBank()
        {
            if (portrait) { bank.anchorMin = bank.anchorMax = new Vector2(.5f, .78f); bank.pivot = new Vector2(.5f, .5f); bank.sizeDelta = new Vector2(280, 72); bank.anchoredPosition = Vector2.zero; }
            else { bank.anchorMin = bank.anchorMax = new Vector2(1, 1); bank.pivot = new Vector2(1, 1); bank.sizeDelta = new Vector2(260, 72); bank.anchoredPosition = new Vector2(-14, -58); }
        }

        public void Bank(string pts, string what, bool bail)
        {
            bankPts.text = pts; bankWhat.text = what; bankPts.color = bail ? Red : White;
            bankT = 2.1f; bank.gameObject.SetActive(true);
        }
        public void Toast(string t) { toast.text = t; toastT = 2.6f; toastBox.sizeDelta = new Vector2(Mathf.Clamp(t.Length * 6.2f + 32, 120, 380), 26); toastBox.gameObject.SetActive(true); }
        public void Count(string s) { countS = s; countT.text = s; countT0 = Time.unscaledTime; countBox.gameObject.SetActive(s.Length > 0); }
        public void Coach(string s)
        {
            if (!Settings.coach || string.IsNullOrEmpty(s)) { coachBox.gameObject.SetActive(false); return; }
            if (coachT.text != s) coachT.text = s;
            float w = Mathf.Clamp(s.Length * 5.9f + 34, 140, 360);
            Vector2 a = s.StartsWith("LEFT") ? new Vector2(0, 0) : s.StartsWith("RIGHT") ? new Vector2(1, 0) : new Vector2(.5f, 0);
            coachBox.anchorMin = coachBox.anchorMax = a; coachBox.pivot = a; coachBox.sizeDelta = new Vector2(w, 26); coachBox.anchoredPosition = new Vector2(a.x == 0 ? 16 : a.x == 1 ? -16 : 0, 18);
            coachBox.gameObject.SetActive(true);
        }

        // ================================================================ pause / end / loading
        RectTransform Modal(string name, float w, float h, out RectTransform card)
        {
            var m = R(name, safe); var dim = R("Dim", m); dim.gameObject.AddComponent<Image>().color = new Color(.04f, .04f, .045f, .4f);
            card = At("Card", m, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(w, h)); Fill(card, PaperC);
            return m;
        }
        static Button Row(RectTransform card, string label, bool primary, float y, float h, System.Action a, float l = 16, float r = 16)
        {
            var b = Btn(card, label, primary ? Ink : Field, primary ? White : Ink, primary ? 12 : 10, a, primary ? UIKit.Wide : null);
            var rt = (RectTransform)b.transform; rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0); rt.pivot = new Vector2(.5f, 0); rt.offsetMin = new Vector2(l, y); rt.offsetMax = new Vector2(-r, y + h); return b;
        }
        void BuildPause()
        {
            pause = Modal("Pause", 312, 360, out var c);
            var t = T(c, "PAUSED", 16, Ink, TextAnchor.UpperLeft, UIKit.Wide); TopStrip(t.rectTransform, 20, 22, 20, 20);
            var g = T(c, "GOALS", 9, Ink60, TextAnchor.UpperLeft, UIKit.MonoBold); TopStrip(g.rectTransform, 54, 12, 20, 20);
            pauseGoals = T(c, "", 9, Ink, TextAnchor.UpperLeft); pauseGoals.lineSpacing = 1.25f; TopStrip(pauseGoals.rectTransform, 72, 140, 20, 20);
            Row(c, "RESUME", true, 104, 48, () => game.Pause(false));
            var a = Row(c, "RESTART", false, 58, 38, () => { game.Pause(false); game.StartRun(free); }, 16, 160);
            Row(c, "MENU", false, 58, 38, () => { game.Pause(false); game.ToMenu(); }, 160, 16);
            Row(c, "RESET CAR", false, 14, 38, () => { game.Pause(false); game.ResetCar(); });
            pause.gameObject.SetActive(false);
        }
        void BuildEnd()
        {
            end = Modal("End", 320, 440, out var c);
            endHead = T(c, "RUN COMPLETE", 9, Ink60, TextAnchor.UpperLeft, UIKit.MonoBold); TopStrip(endHead.rectTransform, 20, 12, 20, 20);
            endScore = T(c, "", 34, Ink, TextAnchor.UpperLeft, UIKit.Wide); TopStrip(endScore.rectTransform, 38, 42, 18, 18);
            endBest = T(c, "", 9, Ink, TextAnchor.UpperLeft, UIKit.MonoBold); TopStrip(endBest.rectTransform, 86, 14, 20, 20);
            var rule = R("Rule", c); TopStrip(rule, 110, 1, 20, 20); rule.gameObject.AddComponent<Image>().color = Ink10;
            endStats = T(c, "", 9, Ink, TextAnchor.UpperLeft); endStats.lineSpacing = 1.3f; TopStrip(endStats.rectTransform, 122, 70, 20, 20);
            var rule2 = R("Rule", c); TopStrip(rule2, 200, 1, 20, 20); rule2.gameObject.AddComponent<Image>().color = Ink10;
            endGoals = T(c, "", 9, Ink, TextAnchor.UpperLeft); endGoals.lineSpacing = 1.25f; TopStrip(endGoals.rectTransform, 212, 140, 20, 20);
            Row(c, "AGAIN", true, 14, 48, () => game.StartRun(false), 16, 128);
            Row(c, "MENU", false, 14, 48, () => game.ToMenu(), 200, 16);
            end.gameObject.SetActive(false);
        }
        void BuildLoading()
        {
            loading = R("Loading", transform.GetChild(0)); loading.gameObject.AddComponent<Image>().color = new Color(.949f, .945f, .929f, 1);
            UIKit.Matrix(loading, "VOID STUNTS", 20, Ink, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 26));
            loadingT = T(loading, "", 9, Ink60, TextAnchor.MiddleCenter, UIKit.MonoBold); var lr = loadingT.rectTransform; lr.anchorMin = lr.anchorMax = new Vector2(.5f, .5f); lr.sizeDelta = new Vector2(400, 16); lr.anchoredPosition = new Vector2(0, -12);
            loading.gameObject.SetActive(false);
        }
        public void Loading(bool on, string text = "") { loading.gameObject.SetActive(on); loadingT.text = text; loading.SetAsLastSibling(); }

        string GoalList(Scoring s)
        {
            var sb = new System.Text.StringBuilder(); var L = game.Levels[Settings.level];
            foreach (var g in L.Goals) sb.Append(s != null && s.goals.Contains(g.id) ? "[×] " : "[ ] ").Append(g.text).Append('\n');
            return sb.ToString();
        }
        public void ShowPause(bool on, Scoring s) { pause.gameObject.SetActive(on); if (on) { pauseGoals.text = GoalList(s); pause.SetAsLastSibling(); } }
        public void ShowEnd(Scoring s, int best, bool record)
        {
            end.gameObject.SetActive(true); end.SetAsLastSibling(); hud.gameObject.SetActive(false); endHead.text = "RUN COMPLETE";
            endScore.text = s.score.ToString("N0"); endBest.text = record ? "NEW BEST" : "BEST  " + best.ToString("N0"); endBest.color = record ? Red : Ink;
            endStats.text = $"BEST LANDING    {s.statBestLand:N0}\nLONGEST AIR     {s.statLongAir:0.0} S\nROTATIONS       {s.statFlips}\nRINGS           {s.statRings}";
            endGoals.text = GoalList(s);
        }
        public void ShowRaceEnd(TimeTrial r, Scoring s)
        {
            end.gameObject.SetActive(true); end.SetAsLastSibling(); hud.gameObject.SetActive(false);
            bool rec = r.NewRaceBest; endHead.text = "RACE COMPLETE · 3 LAPS";
            endScore.text = TimeTrial.Fmt(r.total); endBest.text = rec ? "NEW RECORD" : "RECORD  " + TimeTrial.Fmt(r.bestRace); endBest.color = rec ? Red : Ink;
            var sb = new System.Text.StringBuilder(); float bestOfRun = float.MaxValue; foreach (var l in r.laps) bestOfRun = Mathf.Min(bestOfRun, l);
            for (int i = 0; i < r.laps.Count; i++) sb.Append("LAP ").Append(i + 1).Append("           ").Append(TimeTrial.Fmt(r.laps[i])).Append(Mathf.Approximately(r.laps[i], bestOfRun) ? "  ·  FASTEST" : "").Append('\n');
            sb.Append("BEST LAP EVER   ").Append(TimeTrial.Fmt(r.bestLap));
            endStats.text = sb.ToString(); endGoals.text = GoalList(s);
        }
        // ================================================================ scrolling content
        static RectTransform Scroller(RectTransform card, float top, float bottom, float contentH, ref ScrollRect sr)
        {
            var vp = R("Viewport", card); vp.anchorMin = Vector2.zero; vp.anchorMax = Vector2.one; vp.offsetMin = new Vector2(0, bottom); vp.offsetMax = new Vector2(0, -top);
            vp.gameObject.AddComponent<RectMask2D>(); var hit = vp.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            var content = R("Content", vp); content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(.5f, 1); content.sizeDelta = new Vector2(0, contentH); content.anchoredPosition = Vector2.zero;
            sr = vp.gameObject.AddComponent<ScrollRect>(); sr.content = content; sr.viewport = vp; sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 18; sr.inertia = true; sr.decelerationRate = .12f;
            return content;
        }

        // ================================================================ courier panels: JOURNAL (0) and the VINE YARD shop (1)
        public void ShowCourier(int kind)
        {
            if (courierPanel) Destroy(courierPanel.gameObject); courierPanel = null; if (kind < 0) { courierMsg = ""; return; }
            var cr = game.courier; if (cr == null) return;
            float w = portrait ? 340 : 460, h = portrait ? 470 : 330;
            courierPanel = Modal("Courier", w, h, out var c);
            var head = T(c, kind == 0 ? "JOURNAL" : "THE VINE YARD", 16, Ink, TextAnchor.UpperLeft, UIKit.Wide); TopStrip(head.rectTransform, 18, 22, 20, 90);
            var sub = T(c, "TIER " + cr.Tier + " · REP " + cr.rep + (cr.Tier < 5 ? "/" + cr.NextTierAt : "") + " · ₵ " + cr.credits.ToString("N0") + " · " + cr.delivered + " FARES" + (cr.streak > 1 ? " · STREAK ×" + cr.streak : ""), 8, Ink60, TextAnchor.UpperLeft, UIKit.MonoBold); TopStrip(sub.rectTransform, 46, 12, 20, 20);
            var close = Btn(c, "CLOSE", Ink, White, 10, game.CloseCourier); Corner((RectTransform)close.transform, new Vector2(1, 1), new Vector2(-14, -14), new Vector2(76, 32));
            ScrollRect sr = null;
            if (kind == 0)
            {
                var cast = Cast.CAST; float rowH = 58;
                var content = Scroller(c, 66, 12, cast.Length * rowH + 40, ref sr); float y = 4;
                var intro = T(content, "PEOPLE OF THE LANTERN QUARTER · A STAR ON YOUR MAP MEANS SOMEONE'S STORY CONTINUES", 7, Ink60, TextAnchor.UpperLeft, UIKit.MonoBold); intro.horizontalOverflow = HorizontalWrapMode.Wrap; TopStrip(intro.rectTransform, y, 22, 16, 16); y += 26;
                foreach (var who in cast)
                {
                    int chn = cr.Chapter(who.id); var r = R("Row", content); TopStrip(r, y, rowH - 6, 12, 12); Fill(r, Field);
                    var face = At("Face", r, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(6, 0), new Vector2(42, 42)).gameObject.AddComponent<RawImage>(); face.texture = Portrait.For(who.look); face.raycastTarget = false;
                    var n1 = T(r, who.name, 10, Ink, TextAnchor.UpperLeft, UIKit.Wide); TopStrip(n1.rectTransform, 7, 14, 58, 10);
                    var n2 = T(r, who.role, 7, Ink60, TextAnchor.UpperLeft, UIKit.MonoBold); TopStrip(n2.rectTransform, 22, 10, 58, 10);
                    string st = chn >= 3 ? "★★★ STORY COMPLETE" : chn + 1 > cr.Tier ? "CHAPTER " + (chn + 1) + " · OPENS AT TIER " + (chn + 1) : "CHAPTER " + (chn + 1) + "/3 · " + who.ch[chn].title + " · LOOK FOR THE ★";
                    var n3 = T(r, st, 8, chn >= 3 ? Ink : chn + 1 > cr.Tier ? Ink35 : Ink, TextAnchor.UpperLeft, UIKit.MonoBold); TopStrip(n3.rectTransform, 34, 12, 58, 10);
                    for (int k = 0; k < 3; k++) { var dot = At("Pip", r, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12 - k * 10, -9), new Vector2(6, 6)).gameObject.AddComponent<Image>(); dot.sprite = UIKit.DotSprite; dot.color = k < chn ? Ink : Ink10; dot.raycastTarget = false; }
                    y += rowH;
                }
            }
            else
            {
                var content = Scroller(c, 66, 12, CourierMode.UPGRADES.Length * 58 + 30, ref sr); float y = 4;
                foreach (var u in CourierMode.UPGRADES)
                {
                    var uu = u; int lv = cr.Level(u.id); bool max = lv >= u.cost.Length;
                    var r = R("Row", content); TopStrip(r, y, 52, 12, 12); Fill(r, Field);
                    var t1 = T(r, u.name + (u.cost.Length > 1 ? "  " + lv + "/" + u.cost.Length : lv > 0 ? "  OWNED" : ""), 10, Ink, TextAnchor.UpperLeft, UIKit.Wide); TopStrip(t1.rectTransform, 8, 14, 12, 96);
                    var t2 = T(r, u.what, 7, Ink60, TextAnchor.UpperLeft, UIKit.MonoBold); t2.horizontalOverflow = HorizontalWrapMode.Wrap; TopStrip(t2.rectTransform, 24, 12, 12, 96);
                    var t3 = T(r, max ? "FULLY UPGRADED" : "₵ " + u.cost[lv].ToString("N0"), 8, Ink, TextAnchor.UpperLeft, UIKit.MonoBold); TopStrip(t3.rectTransform, 36, 12, 12, 96);
                    if (!max) { var bb = Btn(r, "BUY", cr.credits >= u.cost[lv] ? Ink : PaperC, cr.credits >= u.cost[lv] ? White : Ink35, 9, () => { courierMsg = cr.Buy(uu.id) ?? "INSTALLED · " + uu.name; ShowCourier(1); }, UIKit.MonoBold); Corner((RectTransform)bb.transform, new Vector2(1, .5f), new Vector2(-8, 0), new Vector2(72, 34)); }
                    y += 58;
                }
                if (courierMsg.Length > 0) { var m = T(content, courierMsg, 9, Ink, TextAnchor.UpperLeft, UIKit.MonoBold); TopStrip(m.rectTransform, y + 2, 14, 20, 20); }
            }
            courierPanel.SetAsLastSibling();
        }

        // ================================================================ GARAGE
        static readonly string[] GTABS = { "SHAPE", "WHEELS", "ADD-ONS", "PAINT", "LIGHTS", "LOOKS" };
        void BuildGarage()
        {
            edit ??= game.visual.style.Copy();
            sheet = R("Sheet", safe);
            var dim = R("Dim", sheet); dim.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .08f); dim.gameObject.AddComponent<Button>().onClick.AddListener(CloseSheet);
            var card = R("Card", sheet); Fill(card, PaperC);
            float W = portrait ? safe.rect.width - 20 : 392, H = portrait ? Mathf.Min(400, safe.rect.height * .56f) : 0;
            if (portrait) { card.anchorMin = new Vector2(0, 0); card.anchorMax = new Vector2(1, 0); card.pivot = new Vector2(.5f, 0); card.offsetMin = new Vector2(10, 10); card.offsetMax = new Vector2(-10, 10 + H); }
            else { card.anchorMin = new Vector2(1, 0); card.anchorMax = new Vector2(1, 1); card.pivot = new Vector2(1, .5f); card.offsetMin = new Vector2(-10 - W, 10); card.offsetMax = new Vector2(-10, -10); }
            var title = T(card, "GARAGE", 14, Ink, TextAnchor.MiddleLeft, UIKit.Wide); TopStrip(title.rectTransform, 16, 24, 20, 100);
            var name = T(card, CarStyle.BODIES[edit.body] + (edit.factory >= 0 ? " · " + CarVisual.LIVERIES[edit.factory].name : " · " + CarStyle.PAINTS[edit.paint].name + " " + CarStyle.FINISHES[edit.finish]), 8, Ink60, TextAnchor.MiddleLeft, UIKit.MonoBold); TopStrip(name.rectTransform, 38, 12, 21, 100);
            var done = Btn(card, "DONE", Ink, White, 10, () => { edit = null; CloseSheet(); }); var dr = (RectTransform)done.transform; dr.anchorMin = dr.anchorMax = new Vector2(1, 1); dr.pivot = new Vector2(1, 1); dr.sizeDelta = new Vector2(76, 32); dr.anchoredPosition = new Vector2(-14, -14);
            // tabs
            var tabs = R("Tabs", card); TopStrip(tabs, 58, 28, 12, 12); Fill(tabs, Field);
            for (int i = 0; i < GTABS.Length; i++)
            {
                int k = i; bool on = garageTab == i; var b = Btn(tabs, GTABS[i], on ? White : new Color(0, 0, 0, 0), on ? Ink : Ink60, 8, () => { garageTab = k; garageScroll = new Vector2(0, 1); BuildSheet(); });
                var r = (RectTransform)b.transform; r.anchorMin = new Vector2(i / (float)GTABS.Length, 0); r.anchorMax = new Vector2((i + 1) / (float)GTABS.Length, 1); r.offsetMin = new Vector2(2, 2); r.offsetMax = new Vector2(-2, -2);
            }
            // content
            float cw = W - 24; var rows = new List<System.Action<RectTransform, float>>(); float y = 6; ScrollRect sr = null;
            var content = Scroller(card, 92, 10, 10, ref sr);
            void Apply() { game.visual.ApplyStyle(edit); Settings.style = edit.ToString(); Settings.livery = Mathf.Max(0, edit.factory); Settings.plume = edit.plume; garageScroll = new Vector2(0, sr.verticalNormalizedPosition); BuildSheet(); }
            void Label(string a, string b = null)
            {
                var t = T(content, a, 8, Ink60, TextAnchor.UpperLeft, UIKit.MonoBold); TopStrip(t.rectTransform, y, 12, 14, 14);
                if (b != null) { var t2 = T(content, b, 8, Ink, TextAnchor.UpperRight, UIKit.MonoBold); TopStrip(t2.rectTransform, y, 12, 14, 14); }
                y += 16;
            }
            void Chips(string label, string[] opts, int sel, System.Action<int> pick, string[] subs = null)
            {
                Label(label, subs != null && sel >= 0 && sel < subs.Length ? subs[sel] : null);
                float x = 12;
                for (int i = 0; i < opts.Length; i++)
                {
                    float w = opts[i].Length * 6.3f + 22; if (x + w > cw + 12) { x = 12; y += 31; }
                    int k = i; bool on = i == sel; var b = Btn(content, opts[i], on ? Ink : Field, on ? White : Ink, 8, () => pick(k), UIKit.MonoBold);
                    var r = (RectTransform)b.transform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(w, 26); r.anchoredPosition = new Vector2(x, -y);
                    x += w + 5;
                }
                y += 38;
            }
            void Swatches(string label, (string name, Color c)[] cols, int sel, System.Action<int> pick, bool split = false)
            {
                Label(label, sel >= 0 && sel < cols.Length ? cols[sel].name : null);
                float x = 14; const float D = 26;
                for (int i = 0; i < cols.Length; i++)
                {
                    if (x + D > cw + 12) { x = 14; y += D + 8; }
                    int k = i; var col = cols[i].c; if (col.a < .01f) col = i == 4 ? edit.Paint : edit.Accent;
                    var b = Btn(content, "", new Color(0, 0, 0, 0), Ink, 8, () => pick(k)); var r = (RectTransform)b.transform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(D, D); r.anchoredPosition = new Vector2(x, -y);
                    var dot = At("Sw", r, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(D - 6, D - 6)).gameObject.AddComponent<Image>(); dot.sprite = UIKit.DotSprite; dot.color = new Color(col.r, col.g, col.b, 1); dot.raycastTarget = false;
                    if (i == sel) { var ring = At("Ring", r, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(D + 2, D + 2)).gameObject.AddComponent<Image>(); ring.sprite = UIKit.RingSprite; ring.color = Ink; ring.raycastTarget = false; }
                    x += D + 6;
                }
                y += D + 14;
            }
            switch (garageTab)
            {
                case 0:
                    Chips("BODY", CarStyle.BODIES, edit.body, k => { edit.body = k; Apply(); }, CarStyle.BODY_SUB);
                    Chips("NOSE", CarStyle.NOSES, edit.nose, k => { edit.nose = k; Apply(); });
                    break;
                case 1:
                    Chips("RIMS", CarStyle.WHEELS, edit.wheel, k => { edit.wheel = k; Apply(); });
                    Chips("TYRES", CarStyle.TYRES, edit.tyre, k => { edit.tyre = k; Apply(); });
                    Swatches("RIM COLOUR", CarStyle.RIMS, edit.rim, k => { edit.rim = k; Apply(); });
                    break;
                case 2:
                    Chips("WING", CarStyle.WINGS, edit.wing, k => { edit.wing = k; Apply(); });
                    Chips("ROOF", CarStyle.ROOFS, edit.roof, k => { edit.roof = k; Apply(); });
                    Chips("SIDES", CarStyle.SIDES, edit.side, k => { edit.side = k; Apply(); });
                    break;
                case 3:
                    {
                        var fac = new string[CarVisual.LIVERIES.Length + 1]; for (int i = 0; i < CarVisual.LIVERIES.Length; i++) fac[i] = CarVisual.LIVERIES[i].name; fac[^1] = "CUSTOM";
                        Chips("LIVERY", fac, edit.factory < 0 ? fac.Length - 1 : edit.factory, k => { edit.factory = k == fac.Length - 1 ? -1 : k; Apply(); });
                        Swatches("PAINT", CarStyle.PAINTS, edit.factory < 0 ? edit.paint : -1, k => { edit.paint = k; edit.factory = -1; Apply(); });
                        Swatches("ACCENT", CarStyle.PAINTS, edit.factory < 0 ? edit.accent : -1, k => { edit.accent = k; edit.factory = -1; Apply(); });
                        Chips("PATTERN", CarStyle.PATTERNS, edit.factory < 0 ? edit.pattern : -1, k => { edit.pattern = k; edit.factory = -1; Apply(); });
                        Chips("FINISH", CarStyle.FINISHES, edit.factory < 0 ? edit.finish : -1, k => { edit.finish = k; edit.factory = -1; Apply(); });
                        Chips("CANOPY", CarStyle.CANOPIES, edit.canopy, k => { edit.canopy = k; Apply(); });
                    }
                    break;
                case 4:
                    Swatches("LIGHT STRIPS", CarStyle.LEDS, edit.led, k => { edit.led = k; Apply(); });
                    Swatches("UNDERGLOW", CarStyle.GLOWS, edit.glow, k => { edit.glow = k; Apply(); });
                    {
                        var pl = new (string, Color)[CarVisual.PLUMES.Length]; for (int i = 0; i < pl.Length; i++) pl[i] = (CarVisual.PLUMES[i].name, CarVisual.PLUMES[i].swatch);
                        Swatches("ROCKET PLUME", pl, edit.plume, k => { edit.plume = k; Apply(); game.PreviewBoost(); });
                    }
                    break;
                default:
                    {
                        var names = new string[CarStyle.PRESETS.Length]; for (int i = 0; i < names.Length; i++) names[i] = CarStyle.PRESETS[i].name;
                        Chips("START FROM A LOOK", names, -1, k => { edit = CarStyle.Parse(CarStyle.PRESETS[k].style); Apply(); });
                        Chips("OR", new[] { "SURPRISE ME", "BACK TO STOCK" }, -1, k =>
                        {
                            if (k == 1) edit = CarStyle.Stock();
                            else { var r = new System.Random(); edit = new CarStyle { body = r.Next(5), wheel = r.Next(5), tyre = r.Next(4), wing = r.Next(5), roof = r.Next(6), nose = r.Next(5), side = r.Next(5), factory = -1, paint = r.Next(16), accent = r.Next(16), finish = r.Next(6), pattern = r.Next(8), rim = r.Next(6), canopy = r.Next(5), glow = r.Next(6), plume = r.Next(CarVisual.PLUMES.Length), led = r.Next(5) }; }
                            Apply();
                        });
                        var note = T(content, "EVERY PART SITS ON THE SAME VS-02 CHASSIS: LOOKS CHANGE, HANDLING DOESN'T.", 7, Ink60, TextAnchor.UpperLeft, UIKit.MonoBold); note.horizontalOverflow = HorizontalWrapMode.Wrap; TopStrip(note.rectTransform, y, 24, 14, 14); y += 28;
                    }
                    break;
            }
            content.sizeDelta = new Vector2(0, y + 10);
            Canvas.ForceUpdateCanvases(); sr.verticalNormalizedPosition = garageScroll.y;
            sheet.SetAsLastSibling(); loading.SetAsLastSibling();
        }

        public void ShowMenu()
        {
            hud.gameObject.SetActive(false); end.gameObject.SetActive(false); pause.gameObject.SetActive(false);
            if (sheet) { Destroy(sheet.gameObject); sheet = null; sheetKind = -1; }
            BuildMenu(); menu.gameObject.SetActive(true);
        }
        public void ShowHud(bool timed, bool race = false, bool courier = false)
        {
            courierHud = courier; jobBtn.gameObject.SetActive(courier); shopBtn.gameObject.SetActive(false); jobT.text = ""; jobT.gameObject.SetActive(courier);
            minimap.gameObject.SetActive(game.Levels[Settings.level].IsCourier && game.map != null); if (sayBox && !courier) sayBox.gameObject.SetActive(false);
            if (courier) timed = true;
            raceHud = race; deltaT.text = ""; var tb = (RectTransform)timer.transform.parent; tb.sizeDelta = new Vector2(race ? 92 : 72, 26);
            menu.gameObject.SetActive(false); if (sheet) { Destroy(sheet.gameObject); sheet = null; sheetKind = -1; } game.cam.sheetOpen = false;
            end.gameObject.SetActive(false); hud.gameObject.SetActive(true); timer.transform.parent.gameObject.SetActive(timed);
            bank.gameObject.SetActive(false); toastBox.gameObject.SetActive(false); coachBox.gameObject.SetActive(false); countBox.gameObject.SetActive(false);
        }

        // ================================================================ per frame
        void Update()
        {
            if (!built) return;
            bool p = Screen.height >= Screen.width;
            if (p != portrait) { portrait = p; PlaceBank(); if (menu.gameObject.activeSelf) BuildMenu(); if (sheet) BuildSheet(); }
            float dt = Time.unscaledDeltaTime;
            if (bankT > 0) { bankT -= dt; bankG.alpha = Mathf.Clamp01(bankT / .35f); float s = 1 + Mathf.Max(0, bankT - 1.95f) * .5f; bank.localScale = Vector3.one * s; if (bankT <= 0) bank.gameObject.SetActive(false); }
            if (toastT > 0) { toastT -= dt; toastG.alpha = Mathf.Clamp01(toastT / .35f); if (toastT <= 0) toastBox.gameObject.SetActive(false); }
            if (countT0 >= 0)
            {
                // each number pops in and settles; "GO" holds briefly then fades away
                float a = Time.unscaledTime - countT0; float life = countS == "GO" ? .9f : 1f;
                countBox.localScale = Vector3.one * (1 + .22f * Mathf.Exp(-a * 9));
                countG.alpha = countS == "GO" ? Mathf.Clamp01((life - a) / .35f) : 1;
                if (a > life) { countBox.gameObject.SetActive(false); countT0 = -1; }
            }
            if (!hud.gameObject.activeSelf || game.score == null) { foreach (var d in thumbDots) d.enabled = false; return; }
            var sc = game.score; var rc = game.race;
            var cr = game.courier;
            if (courierHud && cr != null)
            {
                score.text = "₵ " + cr.credits.ToString("N0"); mult.transform.parent.gameObject.SetActive(false);
                if (cr.ride != null) { float left = cr.Left; int tt = Mathf.CeilToInt(Mathf.Abs(left)); timer.text = (left < 0 ? "−" : "") + (tt / 60) + ":" + (tt % 60).ToString("00"); timer.color = left < 0 ? Red : left < 10 ? Volt : White; }
                else { timer.text = "TIER " + cr.Tier; timer.color = White; }
                jobT.text = cr.status + (cr.status2.Length > 0 ? "\n" + cr.status2 : "");
                shopBtn.gameObject.SetActive(cr.InGarage && courierPanel == null);
            }
            else if (raceHud && rc != null)
            {
                // race: the clock is the score; the capsule counts laps; the last split's delta hangs under it
                score.text = TimeTrial.Fmt(rc.total); mult.transform.parent.gameObject.SetActive(false);
                timer.text = "LAP " + rc.lap + "/3"; timer.color = White;
                deltaT.text = rc.deltaShow > 0 && !float.IsNaN(rc.delta) ? TimeTrial.Delta(rc.delta) : rc.bestLap > 0 ? "BEST " + TimeTrial.Fmt(rc.bestLap) : "";
                deltaT.color = rc.deltaShow > 0 && !float.IsNaN(rc.delta) ? (rc.delta <= 0 ? Volt : Red) : White70;
            }
            else
            {
                score.text = sc.score.ToString("N0");
                mult.transform.parent.gameObject.SetActive(sc.mult > 1); if (sc.mult > 1) mult.text = "×" + sc.mult;
                int tt = Mathf.CeilToInt(Mathf.Max(0, sc.time)); timer.text = (tt / 60) + ":" + (tt % 60).ToString("00"); timer.color = sc.time < 10 && !free ? Red : White;
            }
            fuelFill.anchorMin = Vector2.zero; fuelFill.anchorMax = new Vector2(Mathf.Clamp01(game.car.fuel), 1); fuelFill.offsetMin = fuelFill.offsetMax = Vector2.zero;
            fuelFill.GetComponent<Image>().color = game.car.boosting ? White : Volt;
            speed.text = Mathf.RoundToInt(game.car.rb.linearVelocity.magnitude * 3.6f) + " KM/H";
            Tick17(dt);
            int i = 0;
            if (!Settings.oneThumb) foreach (var t in game.input.thumbs.Values) { if (i > 2) break; Thumb(thumbDots[i], t.p0); Thumb(thumbDots[i + 1], t.p); i += 2; }
            for (; i < 4; i++) thumbDots[i].enabled = false;
        }
        void Tick17(float dt)
        {
            // minimap
            if (minimap.gameObject.activeSelf)
            {
                var cr = game.courier; var spots = game.Levels[Settings.level].Spots;
                minimap.Tick(game.car.transform, game.car.rb.linearVelocity.magnitude, cr != null ? cr.MapFares() : null, spots != null && spots.Count > 0 ? spots[0].pos : null);
            }
            // dialogue card: fade in, type the line out, hold, fade out
            if (sayBox.gameObject.activeSelf)
            {
                sayAge += dt; sayT -= dt; int n = Mathf.Min(sayFull.Length, Mathf.FloorToInt(sayAge * 48)); if (sayText.text.Length != n) sayText.text = sayFull.Substring(0, n);
                sayG.alpha = Mathf.Clamp01(sayAge / .18f) * Mathf.Clamp01(sayT / .4f); sayBox.anchoredPosition = new Vector2(14 - 8 * (1 - Mathf.Clamp01(sayAge / .25f)), -92);
                if (sayT <= 0) sayBox.gameObject.SetActive(false);
            }
            // one-thumb ring
            bool one = Settings.oneThumb && game.input.active; var th = one ? game.input.One : null;
            oneRing.gameObject.SetActive(th != null); oneDot.gameObject.SetActive(th != null);
            if (th != null)
            {
                Place(oneRing, th.p0); Place(oneDot, th.p); bool air = game.car.grounded == 0;
                oneRingImg.sprite = air ? ringAir : ringGround; oneCharge.fillAmount = air ? 0 : Mathf.Clamp01(game.input.DriftCharge / 2f);
                oneHint.text = game.car.flying ? "FLIGHT" : air ? (game.input.stir > .1f ? "ROLL" : "LET GO TO LAND") : game.car.drifting ? "LET GO OF THE DRIFT · SLINGSHOT" : "";
                oneDot.color = game.car.boosting ? new Color(.83f, 1, .1f, .95f) : game.car.drifting ? new Color(1f, .55f, .72f, .95f) : new Color(.97f, .96f, .93f, .9f);
            }
            // a name tag over the nearest named character at the kerb
            var c2 = game.courier; bool tag = false;
            if (c2 != null && c2.ride == null)
            {
                CourierMode.Fare best = null; float bd = 90;
                foreach (var f in c2.waiting) { if (!f.Named) continue; float d = Vector3.Distance(f.pos, game.car.rb.position); if (d < bd) { bd = d; best = f; } }
                if (best != null)
                {
                    var sp = game.camera3d.WorldToScreenPoint(best.pos + Vector3.up * 3.3f);
                    if (sp.z > 0) { tag = true; fareTagT.text = "★ " + best.name + " · CH." + (best.chapter + 1); fareTag.sizeDelta = new Vector2(fareTagT.text.Length * 5.6f + 18, 18); fareTag.anchoredPosition = ((Vector2)sp - Screen.safeArea.min) / UIScale.Factor; }
                }
            }
            fareTag.gameObject.SetActive(tag);
        }
        void Place(Component c, Vector2 pt) { var px = pt / TouchInput.PointsPerPixel; ((RectTransform)c.transform).anchoredPosition = (px - Screen.safeArea.min) / UIScale.Factor; }
        void Thumb(Image d, Vector2 pt)
        {
            // touch points arrive in input points; convert to pixels, then to this canvas (origin = safe-area corner)
            var px = pt / TouchInput.PointsPerPixel; var o = Screen.safeArea.min;
            d.enabled = true; d.rectTransform.anchoredPosition = (px - o) / UIScale.Factor;
        }
    }
}
