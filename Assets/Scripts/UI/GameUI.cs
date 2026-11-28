using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VoidStunts
{
    /// <summary>
    /// The interface, built in code — v0.18 "night glass".
    /// Dark translucent glass panels with a hairline edge, warm-white type (Michroma for names, Plex Mono for everything else),
    /// one rose accent for the primary action and the current selection, volt only for the fuel line. Corners are soft (16).
    /// The menu is a compact stack under the car in the WORKSHOP (drag the background to turn the car); sheets slide up from the
    /// bottom in portrait and sit in a right column in landscape. The HUD keeps the centre of the screen clear.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        public Game game; public bool free;

        // ---------------------------------------------------------------- palette
        static readonly Color GlassC = new(.075f, .07f, .082f, .82f), GlassHi = new(1, .97f, .94f, .07f), GlassHi2 = new(1, .97f, .94f, .13f), Hair = new(1, .95f, .9f, .12f),
            Txt = new(.965f, .945f, .915f, 1), Txt70 = new(.965f, .945f, .915f, .7f), Txt45 = new(.965f, .945f, .915f, .45f), Txt20 = new(.965f, .945f, .915f, .2f),
            Rose = new(1f, .52f, .68f, 1), RoseDim = new(1f, .52f, .68f, .22f), Dark = new(.07f, .065f, .075f, 1), Volt = new(.831f, 1, 0, 1), Red = new(1, .3f, .28f, 1),
            Shadow = new(0, 0, 0, .35f);
        // old names, mapped onto the new palette (keeps the HUD code readable)
        static readonly Color White = Txt, White70 = Txt70, Ink = Dark;

        RectTransform safe, menu, sheet, hud, pause, end, loading;
        int sheetKind = -1; bool portrait, built;

        // hud
        Text score, mult, speed, timer, toast, bankPts, bankWhat, countT, coachT, deltaT, jobT, jobT2; bool raceHud, courierHud; Button jobBtn, shopBtn; RectTransform courierPanel, statusBox; string courierMsg = "";
        RectTransform bank, toastBox, coachBox, countBox, fuelFill; CanvasGroup bankG, toastG, countG, coachG;
        float bankT, toastT, countT0 = -1; string countS = "";
        readonly List<Image> thumbDots = new();
        public MiniMapUI minimap; RectTransform sayBox; CanvasGroup sayG; RawImage sayFace; Text sayName, sayRole, sayText; string sayFull = ""; float sayT, sayAge;
        RectTransform oneRing; Image oneRingImg, oneDot, oneCharge; Sprite ringGround, ringAir; Text oneHint;
        int garageTab; CarStyle edit; float garageScroll = 1;
        RectTransform fareTag; Text fareTagT;
        Text endHead, pauseGoals, endScore, endBest, endStats, endGoals, loadingT; RectTransform loadBar;

        // ================================================================ building blocks
        static RectTransform R(string n, Transform p) => UIKit.Rect(n, p);
        static RectTransform At(string n, Transform p, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size) => UIKit.Box(n, p, anchor, pivot, pos, size);
        static void Stretch(RectTransform r, float l, float b, float rt, float t) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rt, -t); }
        static void TopStrip(RectTransform r, float y, float h, float l = 0, float rt = 0) { r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(.5f, 1); r.offsetMin = new Vector2(l, -y - h); r.offsetMax = new Vector2(-rt, -y); }
        static void BottomStrip(RectTransform r, float y, float h, float l = 0, float rt = 0) { r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(1, 0); r.pivot = new Vector2(.5f, 0); r.offsetMin = new Vector2(l, y); r.offsetMax = new Vector2(-rt, y + h); }
        static void Corner(RectTransform r, Vector2 a, Vector2 pos, Vector2 size) { r.anchorMin = r.anchorMax = a; r.pivot = a; r.sizeDelta = size; r.anchoredPosition = pos; }
        static Image Fill(RectTransform r, Color c, Sprite s = null) { var i = r.gameObject.AddComponent<Image>(); i.sprite = s ?? UIKit.SoftSprite; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.6f; i.color = c; return i; }
        /// <summary>A glass panel: dark translucent fill, a hairline edge, a soft shadow under it.</summary>
        static Image Glass(RectTransform r, bool shadow = true, float alpha = 1)
        {
            if (shadow) { var sh = R("Shadow", r); sh.offsetMin = new Vector2(-14, -18); sh.offsetMax = new Vector2(14, 8); var si = sh.gameObject.AddComponent<Image>(); si.sprite = UIKit.GlowSprite; si.type = Image.Type.Sliced; si.color = new Color(0, 0, 0, .28f * alpha); si.raycastTarget = false; si.pixelsPerUnitMultiplier = .5f; }
            var img = Fill(r, new Color(GlassC.r, GlassC.g, GlassC.b, GlassC.a * alpha));
            var fr = R("Hair", r); var fi = fr.gameObject.AddComponent<Image>(); fi.sprite = UIKit.FrameSprite; fi.type = Image.Type.Sliced; fi.pixelsPerUnitMultiplier = 1.6f; fi.color = Hair; fi.raycastTarget = false;
            return img;
        }
        static Text T(Transform p, string s, int size, Color c, TextAnchor a, Font f = null) { var t = UIKit.Label(p, s, size, c, a, f ?? UIKit.Mono); t.horizontalOverflow = HorizontalWrapMode.Overflow; return t; }
        static Text Caps(Transform p, string s, Color c, TextAnchor a) => T(p, Spaced(s), 7, c, a, UIKit.MonoBold);
        /// <summary>Letter-spaced small caps for labels (a thin space between letters).</summary>
        static string Spaced(string s) { var sb = new System.Text.StringBuilder(); foreach (var ch in s) { sb.Append(ch); if (ch != ' ') sb.Append(' '); } return sb.ToString().TrimEnd(); }
        static void Shade(Text t) { var s = t.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, .45f); s.effectDistance = new Vector2(0, -1); }

        enum Kind { Primary, Ghost, Chip, ChipOn, Plain, Hud }
        static Button Btn(Transform p, string label, Kind k, int size, System.Action act, Font f = null)
        {
            var r = R("Btn " + label, p);
            Color bg = k == Kind.Primary ? Rose : k == Kind.ChipOn ? Txt : k == Kind.Plain ? new Color(0, 0, 0, 0) : k == Kind.Hud ? GlassC : GlassHi;
            Color fg = k == Kind.Primary || k == Kind.ChipOn ? Dark : Txt;
            var img = Fill(r, bg, k == Kind.Chip || k == Kind.ChipOn ? UIKit.PillSprite : UIKit.SoftSprite);
            if (k == Kind.Ghost || k == Kind.Chip || k == Kind.Hud) { var fr = R("Hair", r); var fi = fr.gameObject.AddComponent<Image>(); fi.sprite = k == Kind.Chip ? UIKit.PillFrame : UIKit.FrameSprite; fi.type = Image.Type.Sliced; fi.pixelsPerUnitMultiplier = 1.6f; fi.color = Hair; fi.raycastTarget = false; }
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.selectedColor = Color.white; cb.pressedColor = new Color(.78f, .78f, .78f); cb.fadeDuration = .06f; b.colors = cb;
            b.onClick.AddListener(() => { Haptics.Play(Haptics.Kind.Selection); game_.sound?.Sfx("tick"); act?.Invoke(); });
            if (label.Length > 0) { var t = T(r, label, size, fg, TextAnchor.MiddleCenter, f ?? UIKit.MonoBold); t.name = "Label"; }
            return b;
        }
        static Game game_;
        /// <summary>A round portrait frame: circular mask, the portrait inside, a hairline ring.</summary>
        static RawImage Face(RectTransform parent, float d, Vector2 pos)
        {
            var m = At("FaceMask", parent, new Vector2(0, .5f), new Vector2(0, .5f), pos, new Vector2(d, d)); var mi = m.gameObject.AddComponent<Image>(); mi.sprite = UIKit.DotSprite; mi.raycastTarget = false; m.gameObject.AddComponent<Mask>().showMaskGraphic = true; mi.color = new Color(.12f, .1f, .12f, 1);
            var f = R("Face", m); var ri = f.gameObject.AddComponent<RawImage>(); ri.raycastTarget = false;
            var ring = At("Ring", parent, new Vector2(0, .5f), new Vector2(0, .5f), pos, new Vector2(d, d)); var rg = ring.gameObject.AddComponent<Image>(); rg.sprite = UIKit.RingSprite; rg.color = Hair; rg.raycastTarget = false;
            return ri;
        }

        public void Build()
        {
            game_ = game;
            UIKit.MakeCanvas(transform, out safe);
            portrait = Screen.height >= Screen.width;
            BuildHud(); BuildPause(); BuildEnd(); BuildMenu(); BuildLoading();
            built = true; ShowMenu();
        }

        // ================================================================ menu (in the workshop)
        void BuildMenu()
        {
            bool wasActive = menu == null || menu.gameObject.activeSelf;
            if (menu != null) Destroy(menu.gameObject);
            menu = R("Menu", safe); menu.SetSiblingIndex(1);
            // the background turns the car
            var bg = R("Turn", menu); var bgi = bg.gameObject.AddComponent<Image>(); bgi.color = new Color(0, 0, 0, 0); bg.gameObject.AddComponent<DragSpin>().cam = game.cam;
            // brand
            UIKit.Matrix(menu, "VOID STUNTS", 15, Txt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -24));
            var sub = Caps(menu, "VS-02 · WORKSHOP · V" + Application.version, Txt45, TextAnchor.UpperLeft); Corner(sub.rectTransform, new Vector2(0, 1), new Vector2(23, -46), new Vector2(320, 12));
            var hint = Caps(menu, "DRAG TO TURN THE CAR", Txt20, TextAnchor.UpperLeft); Corner(hint.rectTransform, new Vector2(0, 1), new Vector2(23, -62), new Vector2(320, 12));
            if (sheetKind >= 0) { if (!wasActive) menu.gameObject.SetActive(false); return; }   // a sheet is open: only the brand stays

            // the stack: level plate · mode · DRIVE · nav
            var L = game.Levels; int n = L.Length, li = Mathf.Clamp(Settings.level, 0, n - 1); var lv = L[li];
            var stack = R("Stack", menu);
            if (portrait) { stack.anchorMin = new Vector2(0, 0); stack.anchorMax = new Vector2(1, 0); stack.pivot = new Vector2(.5f, 0); stack.offsetMin = new Vector2(14, 12); stack.offsetMax = new Vector2(-14, 12 + 300); }
            else { stack.anchorMin = new Vector2(1, 0); stack.anchorMax = new Vector2(1, 0); stack.pivot = new Vector2(1, 0); stack.sizeDelta = new Vector2(340, 300); stack.anchoredPosition = new Vector2(-14, 12); }
            float y = 0;
            // nav
            var nav = R("Nav", stack); BottomStrip(nav, y, 46); Glass(nav);
            string[] links = { "GARAGE", "LOOKS", "ATMOS", "SETTINGS" };
            for (int i = 0; i < 4; i++)
            {
                int k = i; var b = Btn(nav, links[i], Kind.Plain, 9, () => OpenSheet(k));
                var r = (RectTransform)b.transform; r.anchorMin = new Vector2(i / 4f, 0); r.anchorMax = new Vector2((i + 1) / 4f, 1); r.offsetMin = r.offsetMax = Vector2.zero;
                if (i > 0) { var sep = At("Sep", nav, new Vector2(i / 4f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1, 16)); sep.gameObject.AddComponent<Image>().color = Hair; }
            }
            y += 46 + 8;
            // DRIVE
            var go = Btn(stack, "", Kind.Primary, 14, () => game.StartRun(free)); BottomStrip((RectTransform)go.transform, y, 56);
            var gt = T(go.transform, "DRIVE", 16, Dark, TextAnchor.MiddleLeft, UIKit.Wide); Stretch(gt.rectTransform, 22, 0, 22, 0);
            var gs = Caps(go.transform, free ? "FREE ROAM" : lv.IsCourier ? "COURIER CAREER" : lv.IsRace ? "3 LAPS" : "3 MINUTES", new Color(0, 0, 0, .55f), TextAnchor.MiddleRight); Stretch(gs.rectTransform, 22, 0, 22, 0);
            var gl = At("Glow", (RectTransform)go.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(0, 0)); gl.anchorMin = Vector2.zero; gl.anchorMax = Vector2.one; gl.offsetMin = new Vector2(-18, -18); gl.offsetMax = new Vector2(18, 18); gl.SetAsFirstSibling();
            var gli = gl.gameObject.AddComponent<Image>(); gli.sprite = UIKit.GlowSprite; gli.type = Image.Type.Sliced; gli.pixelsPerUnitMultiplier = .5f; gli.color = new Color(1, .45f, .6f, .35f); gli.raycastTarget = false;
            y += 56 + 8;
            // mode
            var seg = R("Mode", stack); BottomStrip(seg, y, 36); Glass(seg);
            string[] modes = lv.IsRace ? new[] { "TIME TRIAL", "FREE ROAM" } : lv.IsCourier ? new[] { "CAREER", "FREE ROAM" } : new[] { "SCORE RUN", "FREE ROAM" };
            for (int i = 0; i < 2; i++)
            {
                bool on = (i == 1) == free; int k = i;
                var b = Btn(seg, modes[i], on ? Kind.ChipOn : Kind.Plain, 9, () => { free = k == 1; BuildMenu(); });
                var r = (RectTransform)b.transform; r.anchorMin = new Vector2(i * .5f, 0); r.anchorMax = new Vector2((i + 1) * .5f, 1); r.offsetMin = new Vector2(i == 0 ? 4 : 2, 4); r.offsetMax = new Vector2(i == 0 ? -2 : -4, -4);
            }
            y += 36 + 8;
            // the level plate, with arrows and a pager
            var plate = R("Plate", stack); BottomStrip(plate, y, 128); Glass(plate);
            var idx = Caps(plate, "TRACK " + (li + 1).ToString("00") + " / " + n.ToString("00"), Txt45, TextAnchor.UpperLeft); TopStrip(idx.rectTransform, 14, 12, 18, 18);
            var nm = T(plate, lv.Name, 17, Txt, TextAnchor.UpperLeft, UIKit.Wide); TopStrip(nm.rectTransform, 32, 24, 18, 60);
            var bl = T(plate, lv.Blurb, 8, Txt70, TextAnchor.UpperLeft, UIKit.MonoBold); bl.horizontalOverflow = HorizontalWrapMode.Wrap; TopStrip(bl.rectTransform, 60, 24, 18, 60);
            string bestS;
            if (lv.IsRace) { float bl2 = PlayerPrefs.GetFloat("vs.lap." + lv.Id, 0); bestS = bl2 > 0 ? "BEST LAP " + TimeTrial.Fmt(bl2) : "NO LAP YET"; }
            else if (lv.IsCourier) bestS = "₵ " + PlayerPrefs.GetInt("vs.cr.credits", 150).ToString("N0") + " · " + PlayerPrefs.GetInt("vs.cr.done", 0) + " FARES";
            else { int best = Settings.Best(lv.Id); bestS = best > 0 ? "BEST " + best.ToString("N0") : "NO SCORE YET"; }
            var be = Caps(plate, bestS, Rose, TextAnchor.LowerLeft); BottomStrip(be.rectTransform, 14, 12, 18, 18);
            for (int i = 0; i < n; i++) { var d = At("Pg", plate, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-18 - (n - 1 - i) * 9, 17), new Vector2(i == li ? 12 : 5, 5)); var di = d.gameObject.AddComponent<Image>(); di.sprite = UIKit.PillSprite; di.type = Image.Type.Sliced; di.color = i == li ? Rose : Txt20; di.raycastTarget = false; }
            foreach (var dir in new[] { -1, 1 })
            {
                int dd = dir; var ab = Btn(plate, dir < 0 ? "‹" : "›", Kind.Ghost, 16, () => game.CycleLevel(dd));
                var ar = (RectTransform)ab.transform; ar.anchorMin = ar.anchorMax = new Vector2(1, 1); ar.pivot = new Vector2(1, 1); ar.sizeDelta = new Vector2(34, 34); ar.anchoredPosition = new Vector2(dir < 0 ? -56 : -16, -16);
            }
            if (!wasActive) menu.gameObject.SetActive(false);
        }
        public void RefreshMenu() { if (built) BuildMenu(); }

        // ================================================================ sheets: GARAGE (0) · LOOKS (1) · ATMOS (2) · SETTINGS (3)
        void OpenSheet(int k) { sheetKind = k; game.cam.sheetOpen = k == 0; BuildMenu(); BuildSheet(); }
        void CloseSheet() { sheetKind = -1; if (sheet) Destroy(sheet.gameObject); sheet = null; game.cam.sheetOpen = false; edit = null; Settings.Save(); BuildMenu(); }
        RectTransform SheetCard(float h, float w = 360)
        {
            sheet = R("Sheet", safe);
            var dim = R("Dim", sheet); dim.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0); dim.gameObject.AddComponent<DragSpin>().cam = game.cam;
            var card = R("Card", sheet); Glass(card);
            if (portrait) { card.anchorMin = new Vector2(0, 0); card.anchorMax = new Vector2(1, 0); card.pivot = new Vector2(.5f, 0); card.offsetMin = new Vector2(10, 10); card.offsetMax = new Vector2(-10, 10 + h); }
            else { card.anchorMin = new Vector2(1, 0); card.anchorMax = new Vector2(1, 1); card.pivot = new Vector2(1, .5f); card.offsetMin = new Vector2(-10 - w, 10); card.offsetMax = new Vector2(-10, -10); }
            return card;
        }
        void SheetHead(RectTransform card, string title, string sub)
        {
            var t = T(card, title, 15, Txt, TextAnchor.UpperLeft, UIKit.Wide); TopStrip(t.rectTransform, 18, 22, 20, 100);
            if (sub != null) { var s = Caps(card, sub, Txt45, TextAnchor.UpperLeft); TopStrip(s.rectTransform, 42, 12, 21, 100); }
            var done = Btn(card, "DONE", Kind.ChipOn, 9, CloseSheet); Corner((RectTransform)done.transform, new Vector2(1, 1), new Vector2(-14, -14), new Vector2(72, 32));
        }
        void BuildSheet()
        {
            if (sheet) Destroy(sheet.gameObject);
            if (sheetKind < 0) return;
            if (sheetKind == 0) { BuildGarage(); return; }
            var items = new List<(string label, string tag, bool on, System.Action act)>(); string head = "", sub = null;
            bool inMenu = game.state == Game.State.Menu;
            if (sheetKind == 1)
            {
                head = "LOOKS"; sub = "TAP TO USE · TAP AGAIN TO STAR FOR THE LADDER";
                for (int i = 0; i < Looks.NAMES.Length; i++)
                {
                    int k = i; bool fav = System.Array.IndexOf(Settings.favs, i) >= 0;
                    items.Add((Looks.NAMES[i], (fav ? "★ " : "") + Looks.SUBS[i], Settings.look == i, () =>
                    {
                        if (Settings.look == k) { var l = new List<int>(Settings.favs); if (l.Contains(k)) l.Remove(k); else l.Add(k); Settings.favs = l.ToArray(); game.looks.favs = l; }
                        else { Settings.look = k; game.looks.SetBase(k); }
                    }));
                }
                items.Add(("STRENGTH", Settings.STRENGTH[Settings.lookStrength], false, () => { Settings.lookStrength = (Settings.lookStrength + 1) % 3; Settings.ApplyLookStrength(); }));
                items.Add(("AUTO LADDER", Settings.autoLooks ? "ON" : "OFF", Settings.autoLooks, () => { Settings.autoLooks = !Settings.autoLooks; game.looks.auto = Settings.autoLooks; }));
            }
            else if (sheetKind == 2)
            {
                head = "ATMOSPHERE"; sub = "FOR THE NEXT DRIVE"; var lv = game.Levels[Settings.level];
                void Ap(int k) { game.atmos.Apply(k); if (inMenu) game.atmos.Interior(); }
                if (lv.Atmosphere >= 0) items.Add(("TRACK DEFAULT", Atmos.PRESETS[lv.Atmosphere].name, !Settings.atmosPinned, () => { Settings.atmosPinned = false; Ap(lv.Atmosphere); }));
                for (int i = 0; i < Atmos.PRESETS.Length; i++) { int k = i; items.Add((Atmos.PRESETS[i].name, "", (Settings.atmosPinned || lv.Atmosphere < 0) && Settings.atmos == i, () => { Settings.atmos = k; Settings.atmosPinned = true; Ap(k); })); }
            }
            else
            {
                head = "SETTINGS";
                items.Add(("CONTROLS", Settings.oneThumb ? "ONE THUMB" : "TWO THUMBS", Settings.oneThumb, () => { Settings.oneThumb = !Settings.oneThumb; game.input.oneThumb = Settings.oneThumb; }));
                string[] qd = { "SMOOTHEST", "DEFAULT", "SHARPEST" };
                for (int i = 0; i < 3; i++) { int k = i; items.Add((Settings.QUALITY[i], qd[i], Settings.quality == i, () => { Settings.quality = k; Settings.ApplyQuality(game.veg); })); }
                items.Add(("120 HZ", Settings.hz120 ? "ON" : "OFF", Settings.hz120, () => { Settings.hz120 = !Settings.hz120; Settings.ApplyQuality(game.veg); }));
                items.Add(("SOUND", Settings.sound ? "ON" : "OFF", Settings.sound, () => { Settings.sound = !Settings.sound; game.sound.muted = !Settings.sound; }));
                items.Add(("HAPTICS", Settings.haptics ? "ON" : "OFF", Settings.haptics, () => { Settings.haptics = !Settings.haptics; Haptics.enabled = Settings.haptics; }));
                items.Add(("CONTROL HINTS", Settings.coach ? "ON" : "OFF", Settings.coach, () => { Settings.coach = !Settings.coach; }));
            }
            float rowH = 42, top = sub != null ? 66 : 58;
            float h = Mathf.Min(top + items.Count * rowH + 14, (safe.rect.height > 0 ? safe.rect.height : 700) * .62f);
            var card = SheetCard(h); SheetHead(card, head, sub);
            ScrollRect sr = null; var content = Scroller(card, top, 8, items.Count * rowH + 6, ref sr);
            for (int i = 0; i < items.Count; i++)
            {
                var (label, tag, on, act) = items[i];
                var b = Btn(content, "", Kind.Plain, 10, () => { act(); BuildSheet(); }); var r = (RectTransform)b.transform; TopStrip(r, i * rowH, rowH, 10, 10);
                if (on) { var bgr = R("On", r); bgr.SetAsFirstSibling(); Stretch(bgr, 0, 3, 0, 3); Fill(bgr, GlassHi); var dot = At("Dot", r, new Vector2(0, .5f), new Vector2(.5f, .5f), new Vector2(14, 0), new Vector2(6, 6)); var di = dot.gameObject.AddComponent<Image>(); di.sprite = UIKit.DotSprite; di.color = Rose; di.raycastTarget = false; }
                var lt = T(r, label, 10, on ? Txt : Txt70, TextAnchor.MiddleLeft, UIKit.MonoBold); Stretch(lt.rectTransform, 28, 0, 8, 0);
                if (tag.Length > 0) { var tt = T(r, tag, 8, on ? Rose : Txt45, TextAnchor.MiddleRight, UIKit.MonoBold); Stretch(tt.rectTransform, 140, 0, 12, 0); }
                if (i < items.Count - 1) { var line = R("Rule", r); line.anchorMin = new Vector2(0, 0); line.anchorMax = new Vector2(1, 0); line.offsetMin = new Vector2(12, 0); line.offsetMax = new Vector2(-12, 1); line.gameObject.AddComponent<Image>().color = Hair; }
            }
            sheet.SetAsLastSibling(); loading.SetAsLastSibling();
        }

        // ================================================================ GARAGE — the custom bay
        static readonly string[] GTABS = { "BODY", "WHEELS", "PARTS", "PAINT", "LIGHTS", "PRESETS" };
        void BuildGarage()
        {
            edit ??= game.visual.style.Copy();
            float H = portrait ? Mathf.Min(430, (safe.rect.height > 0 ? safe.rect.height : 760) * .52f) : 0, W = portrait ? (safe.rect.width > 0 ? safe.rect.width - 20 : 370) : 380;
            var card = SheetCard(H, W);
            SheetHead(card, "CUSTOM BAY", CarStyle.BODIES[edit.body] + " · " + (edit.factory >= 0 ? CarVisual.LIVERIES[edit.factory].name : CarStyle.PAINTS[edit.paint].name + " " + CarStyle.FINISHES[edit.finish]));
            // tabs: words with a rose underline
            var tabs = R("Tabs", card); TopStrip(tabs, 62, 30, 12, 12);
            for (int i = 0; i < GTABS.Length; i++)
            {
                int k = i; bool on = garageTab == i; var b = Btn(tabs, Spaced(GTABS[i]), Kind.Plain, 8, () => { garageTab = k; garageScroll = 1; BuildSheet(); });
                b.GetComponentInChildren<Text>().color = on ? Txt : Txt45;
                var r = (RectTransform)b.transform; r.anchorMin = new Vector2(i / (float)GTABS.Length, 0); r.anchorMax = new Vector2((i + 1) / (float)GTABS.Length, 1); r.offsetMin = r.offsetMax = Vector2.zero;
                if (on) { var u = At("U", r, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 1), new Vector2(22, 2)); u.gameObject.AddComponent<Image>().color = Rose; }
            }
            var rule = R("Rule", card); TopStrip(rule, 92, 1, 14, 14); rule.gameObject.AddComponent<Image>().color = Hair;
            float cw = W - 24, y = 8; ScrollRect sr = null; var content = Scroller(card, 96, 8, 10, ref sr);
            void Apply() { game.visual.ApplyStyle(edit); Settings.style = edit.ToString(); Settings.livery = Mathf.Max(0, edit.factory); Settings.plume = edit.plume; garageScroll = sr.verticalNormalizedPosition; BuildSheet(); }
            void Label(string a, string b = null)
            {
                var t = Caps(content, a, Txt45, TextAnchor.UpperLeft); TopStrip(t.rectTransform, y, 12, 16, 16);
                if (b != null) { var t2 = Caps(content, b, Txt70, TextAnchor.UpperRight); TopStrip(t2.rectTransform, y, 12, 16, 16); }
                y += 18;
            }
            void Chips(string label, string[] opts, int sel, System.Action<int> pick, string[] subs = null)
            {
                Label(label, subs != null && sel >= 0 && sel < subs.Length ? subs[sel] : null);
                float x = 14;
                for (int i = 0; i < opts.Length; i++)
                {
                    float w = opts[i].Length * 6.2f + 26; if (x + w > cw + 10) { x = 14; y += 36; }
                    int k = i; var b = Btn(content, opts[i], i == sel ? Kind.ChipOn : Kind.Chip, 8, () => pick(k));
                    var r = (RectTransform)b.transform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(w, 30); r.anchoredPosition = new Vector2(x, -y);
                    x += w + 6;
                }
                y += 46;
            }
            void Swatches(string label, (string name, Color c)[] cols, int sel, System.Action<int> pick)
            {
                Label(label, sel >= 0 && sel < cols.Length ? cols[sel].name : null);
                float x = 16; const float D = 30;
                for (int i = 0; i < cols.Length; i++)
                {
                    if (x + D > cw + 10) { x = 16; y += D + 8; }
                    int k = i; var col = cols[i].c; if (col.a < .01f) col = i == 4 ? edit.Paint : edit.Accent;
                    var b = Btn(content, "", Kind.Plain, 8, () => pick(k)); var r = (RectTransform)b.transform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(D, D); r.anchoredPosition = new Vector2(x, -y);
                    var dot = At("Sw", r, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(D - 8, D - 8)).gameObject.AddComponent<Image>(); dot.sprite = UIKit.DotSprite; dot.color = new Color(col.r, col.g, col.b, 1); dot.raycastTarget = false;
                    var edge = At("Edge", r, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(D - 8, D - 8)).gameObject.AddComponent<Image>(); edge.sprite = UIKit.RingSprite; edge.color = Hair; edge.raycastTarget = false;
                    if (i == sel) { var ring = At("Ring", r, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(D + 1, D + 1)).gameObject.AddComponent<Image>(); ring.sprite = UIKit.RingSprite; ring.color = Txt; ring.raycastTarget = false; }
                    x += D + 6;
                }
                y += D + 16;
            }
            switch (garageTab)
            {
                case 0:
                    Chips("BODY", CarStyle.BODIES, edit.body, k => { edit.body = k; Apply(); }, CarStyle.BODY_SUB);
                    Chips("NOSE", CarStyle.NOSES, edit.nose, k => { edit.nose = k; Apply(); });
                    Swatches("CANOPY", new[] { ("SMOKE", new Color(.45f, .5f, .52f)), ("CLEAR", new Color(.85f, .9f, .92f)), ("ROSE", new Color(1f, .6f, .72f)), ("AMBER", new Color(1f, .7f, .35f)), ("MIRROR", new Color(.55f, .57f, .6f)) }, edit.canopy, k => { edit.canopy = k; Apply(); });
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
                        var note = Caps(content, "EVERY PART SITS ON THE SAME CHASSIS · LOOKS CHANGE, HANDLING DOESN'T", Txt45, TextAnchor.UpperLeft); note.horizontalOverflow = HorizontalWrapMode.Wrap; TopStrip(note.rectTransform, y, 24, 16, 16); y += 28;
                    }
                    break;
            }
            content.sizeDelta = new Vector2(0, y + 6);
            Canvas.ForceUpdateCanvases(); sr.verticalNormalizedPosition = garageScroll;
            sheet.SetAsLastSibling(); loading.SetAsLastSibling();
        }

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
            float w = portrait ? Mathf.Min(370, safe.rect.width - 20) : 470, h = portrait ? Mathf.Min(560, safe.rect.height - 60) : Mathf.Min(360, safe.rect.height - 30);
            courierPanel = Modal("Courier", w, h, out var c);
            var head = T(c, kind == 0 ? "JOURNAL" : "THE VINE YARD", 15, Txt, TextAnchor.UpperLeft, UIKit.Wide); TopStrip(head.rectTransform, 18, 22, 20, 100);
            var sub = Caps(c, "TIER " + cr.Tier + " · REP " + cr.rep + (cr.Tier < 5 ? "/" + cr.NextTierAt : "") + " · ₵ " + cr.credits.ToString("N0") + " · " + cr.delivered + " FARES", Txt45, TextAnchor.UpperLeft); TopStrip(sub.rectTransform, 44, 12, 21, 20);
            var close = Btn(c, "CLOSE", Kind.ChipOn, 9, game.CloseCourier); Corner((RectTransform)close.transform, new Vector2(1, 1), new Vector2(-14, -14), new Vector2(72, 32));
            ScrollRect sr = null;
            if (kind == 0)
            {
                var cast = Cast.CAST; float rowH = 72;
                var content = Scroller(c, 66, 10, cast.Length * rowH + 10, ref sr); float y = 0;
                foreach (var who in cast)
                {
                    int chn = cr.Chapter(who.id); var r = R("Row", content); TopStrip(r, y, rowH - 8, 12, 12); Fill(r, GlassHi);
                    var face = Face(r, 52, new Vector2(8, 0)); face.texture = Portraits.For(who.look, who.id);
                    var n1 = T(r, who.name, 11, Txt, TextAnchor.UpperLeft, UIKit.Wide); TopStrip(n1.rectTransform, 9, 16, 68, 44);
                    var n2 = Caps(r, who.role, Rose, TextAnchor.UpperLeft); TopStrip(n2.rectTransform, 27, 11, 68, 12);
                    string st = chn >= 3 ? "STORY COMPLETE" : chn + 1 > cr.Tier ? "CHAPTER " + (chn + 1) + " · OPENS AT TIER " + (chn + 1) : "CH." + (chn + 1) + " · " + who.ch[chn].title + " · LOOK FOR ★";
                    var n3 = T(r, st, 8, chn + 1 > cr.Tier && chn < 3 ? Txt45 : Txt70, TextAnchor.UpperLeft, UIKit.MonoBold); TopStrip(n3.rectTransform, 42, 12, 68, 12);
                    for (int k = 0; k < 3; k++) { var dot = At("Pip", r, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12 - k * 10, -12), new Vector2(6, 6)).gameObject.AddComponent<Image>(); dot.sprite = UIKit.DotSprite; dot.color = 2 - k < chn ? Rose : Txt20; dot.raycastTarget = false; }
                    y += rowH;
                }
            }
            else
            {
                var content = Scroller(c, 66, 10, CourierMode.UPGRADES.Length * 66 + 30, ref sr); float y = 0;
                foreach (var u in CourierMode.UPGRADES)
                {
                    var uu = u; int lv = cr.Level(u.id); bool max = lv >= u.cost.Length; bool can = !max && cr.credits >= u.cost[lv];
                    var r = R("Row", content); TopStrip(r, y, 58, 12, 12); Fill(r, GlassHi);
                    var t1 = T(r, u.name, 10, Txt, TextAnchor.UpperLeft, UIKit.Wide); TopStrip(t1.rectTransform, 9, 14, 14, 100);
                    var t2 = T(r, u.what, 7, Txt45, TextAnchor.UpperLeft, UIKit.MonoBold); t2.horizontalOverflow = HorizontalWrapMode.Wrap; TopStrip(t2.rectTransform, 26, 12, 14, 100);
                    var t3 = Caps(r, max ? "FULLY UPGRADED" : (u.cost.Length > 1 ? "LEVEL " + lv + "/" + u.cost.Length + " · " : "") + "₵ " + u.cost[lv].ToString("N0"), max ? Txt45 : Rose, TextAnchor.UpperLeft); TopStrip(t3.rectTransform, 40, 12, 14, 100);
                    if (!max) { var bb = Btn(r, "BUY", can ? Kind.Primary : Kind.Ghost, 9, () => { courierMsg = cr.Buy(uu.id) ?? "INSTALLED · " + uu.name; ShowCourier(1); }); Corner((RectTransform)bb.transform, new Vector2(1, .5f), new Vector2(-10, 0), new Vector2(70, 34)); }
                    y += 66;
                }
                if (courierMsg.Length > 0) { var m = Caps(content, courierMsg, Rose, TextAnchor.UpperLeft); TopStrip(m.rectTransform, y + 4, 14, 20, 20); }
            }
            courierPanel.SetAsLastSibling();
        }

        // ================================================================ HUD
        void BuildHud()
        {
            hud = R("Hud", safe);
            // top-left: score (or credits) and speed
            score = T(hud, "0", 22, White, TextAnchor.UpperLeft, UIKit.Wide); Corner(score.rectTransform, new Vector2(0, 1), new Vector2(18, -14), new Vector2(240, 28)); Shade(score);
            var multBox = At("Combo", hud, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -46), new Vector2(44, 18)); Fill(multBox, Rose, UIKit.PillSprite);
            mult = T(multBox, "", 9, Dark, TextAnchor.MiddleCenter, UIKit.MonoBold); Stretch(mult.rectTransform, 0, 0, 0, 0);
            speed = Caps(hud, "0 KM/H", White70, TextAnchor.UpperLeft); Corner(speed.rectTransform, new Vector2(0, 1), new Vector2(19, -44), new Vector2(160, 12)); Shade(speed);
            // centre: timer capsule and the fuel line
            var tb = At("Timer", hud, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -14), new Vector2(76, 28)); Glass(tb, false);
            timer = T(tb, "3:00", 11, White, TextAnchor.MiddleCenter, UIKit.MonoBold); Stretch(timer.rectTransform, 0, 0, 0, 0);
            var fb = At("Fuel", hud, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -48), new Vector2(76, 2)); var fbi = fb.gameObject.AddComponent<Image>(); fbi.color = new Color(1, 1, 1, .18f); fbi.raycastTarget = false;
            fuelFill = R("Fill", fb); var ffi = fuelFill.gameObject.AddComponent<Image>(); ffi.color = Volt; ffi.raycastTarget = false;
            deltaT = T(hud, "", 10, White, TextAnchor.UpperCenter, UIKit.MonoBold); Corner(deltaT.rectTransform, new Vector2(.5f, 1), new Vector2(0, -56), new Vector2(160, 16)); deltaT.rectTransform.pivot = new Vector2(.5f, 1); Shade(deltaT);
            // top-right: pause, journal
            var pb = Btn(hud, "", Kind.Hud, 10, () => game.Pause(true)); Corner((RectTransform)pb.transform, new Vector2(1, 1), new Vector2(-14, -12), new Vector2(38, 38));
            for (int i = 0; i < 2; i++) { var bar = At("Bar", pb.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(i == 0 ? -4 : 4, 0), new Vector2(2.5f, 12)); var bi = bar.gameObject.AddComponent<Image>(); bi.color = White; bi.raycastTarget = false; }
            jobBtn = Btn(hud, "JOURNAL", Kind.Hud, 8, () => game.OpenCourier(0)); Corner((RectTransform)jobBtn.transform, new Vector2(1, 1), new Vector2(-58, -12), new Vector2(78, 38));
            // courier status: a glass card top-left under the credits
            statusBox = At("Status", hud, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -66), new Vector2(230, 46)); Glass(statusBox, false); statusBox.GetComponent<Image>().raycastTarget = false;
            jobT = T(statusBox, "", 9, White, TextAnchor.UpperLeft, UIKit.MonoBold); jobT.horizontalOverflow = HorizontalWrapMode.Wrap; TopStrip(jobT.rectTransform, 8, 14, 12, 10);
            jobT2 = T(statusBox, "", 7, Txt70, TextAnchor.UpperLeft, UIKit.MonoBold); jobT2.horizontalOverflow = HorizontalWrapMode.Wrap; TopStrip(jobT2.rectTransform, 25, 18, 12, 10);
            // the shop pill appears in the Vine Yard
            shopBtn = Btn(hud, "SHOP · THE VINE YARD", Kind.Primary, 9, () => game.OpenCourier(1)); Corner((RectTransform)shopBtn.transform, new Vector2(.5f, 0), new Vector2(0, 104), new Vector2(190, 38));
            // scoring popup, toast, count-in, coach
            bank = R("Bank", hud); Glass(bank, true); bank.GetComponent<Image>().raycastTarget = false; bankG = bank.gameObject.AddComponent<CanvasGroup>(); bankG.blocksRaycasts = false;
            bankPts = T(bank, "", 18, White, TextAnchor.UpperCenter, UIKit.Wide); TopStrip(bankPts.rectTransform, 10, 24, 10, 10);
            bankWhat = Caps(bank, "", White70, TextAnchor.UpperCenter); bankWhat.horizontalOverflow = HorizontalWrapMode.Wrap; TopStrip(bankWhat.rectTransform, 40, 26, 12, 12);
            bank.gameObject.SetActive(false);
            toastBox = At("Toast", hud, new Vector2(.5f, .6f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(300, 28)); Glass(toastBox, false); toastBox.GetComponent<Image>().raycastTarget = false; toastG = toastBox.gameObject.AddComponent<CanvasGroup>(); toastG.blocksRaycasts = false;
            toast = Caps(toastBox, "", White, TextAnchor.MiddleCenter); Stretch(toast.rectTransform, 12, 0, 12, 0); toastBox.gameObject.SetActive(false);
            countBox = At("Count", hud, new Vector2(.5f, .62f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(300, 90)); countG = countBox.gameObject.AddComponent<CanvasGroup>(); countG.blocksRaycasts = false;
            countT = T(countBox, "", 54, White, TextAnchor.MiddleCenter, UIKit.Wide); Stretch(countT.rectTransform, 0, 0, 0, 0); Shade(countT); countBox.gameObject.SetActive(false);
            coachBox = R("Coach", hud); Glass(coachBox, false); coachBox.GetComponent<Image>().raycastTarget = false; coachG = coachBox.gameObject.AddComponent<CanvasGroup>(); coachG.blocksRaycasts = false;
            coachT = Caps(coachBox, "", White, TextAnchor.MiddleCenter); coachT.horizontalOverflow = HorizontalWrapMode.Wrap; Stretch(coachT.rectTransform, 14, 0, 14, 0); coachBox.gameObject.SetActive(false);
            for (int i = 0; i < 4; i++) { var r = At("Thumb", hud, Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, i % 2 == 0 ? new Vector2(6, 6) : new Vector2(12, 12)); var d = r.gameObject.AddComponent<Image>(); d.sprite = UIKit.DotSprite; d.color = new Color(1, 1, 1, i % 2 == 0 ? .35f : .75f); d.raycastTarget = false; thumbDots.Add(d); d.enabled = false; }
            // minimap
            minimap = MiniMapUI.Make(hud); minimap.gameObject.SetActive(false);
            // the dialogue card (never blocks a touch)
            sayBox = R("Say", hud); Glass(sayBox, true); sayBox.GetComponent<Image>().raycastTarget = false;
            sayG = sayBox.gameObject.AddComponent<CanvasGroup>(); sayG.blocksRaycasts = false; sayG.interactable = false;
            var fr = Face(sayBox, 62, new Vector2(10, 0)); sayFace = fr;
            sayName = T(sayBox, "", 11, Txt, TextAnchor.UpperLeft, UIKit.Wide); TopStrip(sayName.rectTransform, 10, 16, 82, 12);
            sayRole = Caps(sayBox, "", Rose, TextAnchor.UpperLeft); TopStrip(sayRole.rectTransform, 27, 11, 82, 12);
            sayText = T(sayBox, "", 10, Txt, TextAnchor.UpperLeft); sayText.horizontalOverflow = HorizontalWrapMode.Wrap; sayText.lineSpacing = 1.15f; TopStrip(sayText.rectTransform, 41, 40, 82, 14);
            sayBox.gameObject.SetActive(false);
            // one-thumb ring
            ringGround = RingSprite(false); ringAir = RingSprite(true);
            oneRing = At("OneRing", hud, Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, new Vector2(160, 160)); oneRingImg = oneRing.gameObject.AddComponent<Image>(); oneRingImg.sprite = ringGround; oneRingImg.raycastTarget = false; oneRingImg.color = new Color(1, 1, 1, .8f);
            var ch = At("Charge", oneRing, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(172, 172)); oneCharge = ch.gameObject.AddComponent<Image>(); oneCharge.sprite = UIKit.RingSprite; oneCharge.type = Image.Type.Filled; oneCharge.fillMethod = Image.FillMethod.Radial360; oneCharge.fillOrigin = 2; oneCharge.color = new Color(1f, .55f, .7f, .9f); oneCharge.raycastTarget = false; oneCharge.fillAmount = 0;
            var dt = At("Dot", hud, Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, new Vector2(24, 24)); oneDot = dt.gameObject.AddComponent<Image>(); oneDot.sprite = UIKit.DotSprite; oneDot.color = new Color(.97f, .96f, .93f, .9f); oneDot.raycastTarget = false;
            oneHint = Caps(oneRing, "", new Color(1, 1, 1, .7f), TextAnchor.UpperCenter); var oh = oneHint.rectTransform; oh.anchorMin = oh.anchorMax = new Vector2(.5f, 0); oh.pivot = new Vector2(.5f, 1); oh.sizeDelta = new Vector2(220, 12); oh.anchoredPosition = new Vector2(0, -8);
            oneRing.gameObject.SetActive(false); oneDot.gameObject.SetActive(false);
            fareTag = At("FareTag", hud, Vector2.zero, new Vector2(.5f, 0), Vector2.zero, new Vector2(160, 20)); Glass(fareTag, false); fareTag.GetComponent<Image>().raycastTarget = false;
            fareTagT = Caps(fareTag, "", White, TextAnchor.MiddleCenter); Stretch(fareTagT.rectTransform, 8, 0, 8, 0); fareTag.gameObject.SetActive(false);
            Layout();
            hud.gameObject.SetActive(false);
        }
        /// <summary>Places the orientation-dependent HUD parts (bank popup, dialogue card).</summary>
        void Layout()
        {
            if (portrait) { bank.anchorMin = bank.anchorMax = new Vector2(.5f, .7f); bank.pivot = new Vector2(.5f, .5f); bank.sizeDelta = new Vector2(280, 70); bank.anchoredPosition = Vector2.zero; }
            else { bank.anchorMin = bank.anchorMax = new Vector2(.5f, 1); bank.pivot = new Vector2(.5f, 1); bank.sizeDelta = new Vector2(280, 70); bank.anchoredPosition = new Vector2(0, -64); }
            float w = portrait ? Mathf.Min(370, (safe.rect.width > 0 ? safe.rect.width : 390) - 24) : 380;
            sayBox.anchorMin = sayBox.anchorMax = new Vector2(.5f, 0); sayBox.pivot = new Vector2(.5f, 0); sayBox.sizeDelta = new Vector2(w, 86); sayBox.anchoredPosition = new Vector2(0, portrait ? 58 : 14);
        }
        /// <summary>The one-thumb ring: a fine circle with a volt arc at the top (rocket) and a rose arc at the bottom (brake · reverse); in the air, dashes and four chevrons.</summary>
        static Sprite RingSprite(bool air)
        {
            int S = 160; var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; var px = new Color32[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (x + .5f) / S * 2 - 1, v = (y + .5f) / S * 2 - 1, r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u) * Mathf.Rad2Deg; Color c = new(1, 1, 1, 0);
                float line = Mathf.Clamp01(1 - Mathf.Abs(r - .9f) * S * .5f / 1.1f);
                if (!air)
                {
                    c = new Color(1, 1, 1, line * .3f);
                    float arc = Mathf.Clamp01(1 - Mathf.Abs(r - .9f) * S * .5f / 2.2f);
                    if (a > 60 && a < 120) c = new Color(.83f, 1f, .1f, arc * .85f);
                    if (a < -55 && a > -125) c = new Color(1f, .5f, .68f, arc * .85f);
                    if (r < .06f) c = new Color(1, 1, 1, .35f);
                }
                else
                {
                    bool dash = Mathf.Repeat(a + 360, 15) < 7; c = new Color(.7f, 1f, .92f, dash ? line * .45f : 0);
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
            if (sayBox == null) return; sayFace.texture = Portraits.For(look, name + "_" + (look != null ? look.GetHashCode() : 0)); sayName.text = name; sayRole.text = Spaced(role); sayFull = text; sayText.text = ""; sayAge = 0; sayT = Mathf.Max(secs, text.Length / 22f + 1.5f);
            sayBox.gameObject.SetActive(true); sayBox.SetAsLastSibling(); sayG.alpha = 0;
        }
        public void Bank(string pts, string what, bool bail) { bankPts.text = pts; bankWhat.text = Spaced(what); bankPts.color = bail ? Red : White; bankT = 2.1f; bank.gameObject.SetActive(true); }
        public void Toast(string t) { toast.text = Spaced(t); toastT = 2.6f; toastBox.sizeDelta = new Vector2(Mathf.Clamp(t.Length * 7.4f + 36, 120, 400), 28); toastBox.gameObject.SetActive(true); }
        public void Count(string s) { countS = s; countT.text = s; countT0 = Time.unscaledTime; countBox.gameObject.SetActive(s.Length > 0); }
        public void Coach(string s)
        {
            if (!Settings.coach || string.IsNullOrEmpty(s)) { coachBox.gameObject.SetActive(false); return; }
            if (coachT.text != Spaced(s)) coachT.text = Spaced(s);
            float w = Mathf.Clamp(s.Length * 7.2f + 36, 140, Mathf.Min(400, (safe.rect.width > 0 ? safe.rect.width : 390) - 24));
            Vector2 a = s.StartsWith("LEFT") ? new Vector2(0, 0) : s.StartsWith("RIGHT") ? new Vector2(1, 0) : new Vector2(.5f, 0);
            coachBox.anchorMin = coachBox.anchorMax = a; coachBox.pivot = a; coachBox.sizeDelta = new Vector2(w, s.Length * 7.2f + 36 > w ? 42 : 28); coachBox.anchoredPosition = new Vector2(a.x == 0 ? 16 : a.x == 1 ? -16 : 0, 16);
            coachBox.gameObject.SetActive(true);
        }

        // ================================================================ pause / end / loading
        RectTransform Modal(string name, float w, float h, out RectTransform card)
        {
            var m = R(name, safe); var dim = R("Dim", m); dim.gameObject.AddComponent<Image>().color = new Color(.02f, .015f, .03f, .55f);
            card = At("Card", m, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(w, h)); Glass(card);
            return m;
        }
        static Button Row(RectTransform card, string label, bool primary, float y, float h, System.Action a, float l = 18, float r = 18)
        {
            var b = Btn(card, label, primary ? Kind.Primary : Kind.Ghost, primary ? 13 : 9, a, primary ? UIKit.Wide : null);
            var rt = (RectTransform)b.transform; rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0); rt.pivot = new Vector2(.5f, 0); rt.offsetMin = new Vector2(l, y); rt.offsetMax = new Vector2(-r, y + h); return b;
        }
        void BuildPause()
        {
            pause = Modal("Pause", 312, 372, out var c);
            var t = T(c, "PAUSED", 17, Txt, TextAnchor.UpperLeft, UIKit.Wide); TopStrip(t.rectTransform, 22, 24, 22, 22);
            var g = Caps(c, "GOALS", Txt45, TextAnchor.UpperLeft); TopStrip(g.rectTransform, 58, 12, 22, 22);
            pauseGoals = T(c, "", 9, Txt70, TextAnchor.UpperLeft, UIKit.MonoBold); pauseGoals.lineSpacing = 1.35f; TopStrip(pauseGoals.rectTransform, 78, 140, 22, 22);
            Row(c, "RESUME", true, 108, 50, () => game.Pause(false));
            Row(c, "RESTART", false, 62, 38, () => { game.Pause(false); game.StartRun(free); }, 18, 160);
            Row(c, "WORKSHOP", false, 62, 38, () => { game.Pause(false); game.ToMenu(); }, 160, 18);
            Row(c, "RESET CAR", false, 16, 38, () => { game.Pause(false); game.ResetCar(); });
            pause.gameObject.SetActive(false);
        }
        void BuildEnd()
        {
            end = Modal("End", 320, 452, out var c);
            endHead = Caps(c, "RUN COMPLETE", Txt45, TextAnchor.UpperLeft); TopStrip(endHead.rectTransform, 22, 12, 22, 22);
            endScore = T(c, "", 32, Txt, TextAnchor.UpperLeft, UIKit.Wide); TopStrip(endScore.rectTransform, 40, 42, 20, 20);
            endBest = Caps(c, "", Rose, TextAnchor.UpperLeft); TopStrip(endBest.rectTransform, 88, 12, 22, 22);
            var rule = R("Rule", c); TopStrip(rule, 112, 1, 22, 22); rule.gameObject.AddComponent<Image>().color = Hair;
            endStats = T(c, "", 9, Txt70, TextAnchor.UpperLeft, UIKit.MonoBold); endStats.lineSpacing = 1.35f; TopStrip(endStats.rectTransform, 124, 72, 22, 22);
            var rule2 = R("Rule", c); TopStrip(rule2, 204, 1, 22, 22); rule2.gameObject.AddComponent<Image>().color = Hair;
            endGoals = T(c, "", 9, Txt70, TextAnchor.UpperLeft, UIKit.MonoBold); endGoals.lineSpacing = 1.3f; TopStrip(endGoals.rectTransform, 216, 140, 22, 22);
            Row(c, "AGAIN", true, 16, 50, () => game.StartRun(false), 18, 136);
            Row(c, "WORKSHOP", false, 16, 50, () => game.ToMenu(), 196, 18);
            end.gameObject.SetActive(false);
        }
        void BuildLoading()
        {
            loading = R("Loading", transform.GetChild(0)); loading.gameObject.AddComponent<Image>().color = new Color(.055f, .05f, .06f, 1);
            UIKit.Matrix(loading, "VOID STUNTS", 18, Txt, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 28));
            loadingT = Caps(loading, "", Txt45, TextAnchor.MiddleCenter); var lr = loadingT.rectTransform; lr.anchorMin = lr.anchorMax = new Vector2(.5f, .5f); lr.sizeDelta = new Vector2(400, 16); lr.anchoredPosition = new Vector2(0, -8);
            var track = At("Track", loading, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -32), new Vector2(160, 2)); track.gameObject.AddComponent<Image>().color = Txt20;
            loadBar = At("Bar", track, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(40, 2)); loadBar.gameObject.AddComponent<Image>().color = Rose;
            loading.gameObject.SetActive(false);
        }
        public void Loading(bool on, string text = "") { loading.gameObject.SetActive(on); loadingT.text = Spaced(text); loading.SetAsLastSibling(); }

        string GoalList(Scoring s)
        {
            var sb = new System.Text.StringBuilder(); var L = game.Levels[Settings.level];
            foreach (var g in L.Goals) sb.Append(s != null && s.goals.Contains(g.id) ? "●  " : "○  ").Append(g.text).Append('\n');
            return sb.ToString();
        }
        public void ShowPause(bool on, Scoring s) { pause.gameObject.SetActive(on); if (on) { pauseGoals.text = GoalList(s); pause.SetAsLastSibling(); } }
        public void ShowEnd(Scoring s, int best, bool record)
        {
            end.gameObject.SetActive(true); end.SetAsLastSibling(); hud.gameObject.SetActive(false); endHead.text = Spaced("RUN COMPLETE");
            endScore.text = s.score.ToString("N0"); endBest.text = Spaced(record ? "NEW BEST" : "BEST  " + best.ToString("N0"));
            endStats.text = $"BEST LANDING    {s.statBestLand:N0}\nLONGEST AIR     {s.statLongAir:0.0} S\nROTATIONS       {s.statFlips}\nRINGS           {s.statRings}";
            endGoals.text = GoalList(s);
        }
        public void ShowRaceEnd(TimeTrial r, Scoring s)
        {
            end.gameObject.SetActive(true); end.SetAsLastSibling(); hud.gameObject.SetActive(false);
            bool rec = r.NewRaceBest; endHead.text = Spaced("RACE COMPLETE · 3 LAPS");
            endScore.text = TimeTrial.Fmt(r.total); endBest.text = Spaced(rec ? "NEW RECORD" : "RECORD  " + TimeTrial.Fmt(r.bestRace));
            var sb = new System.Text.StringBuilder(); float bestOfRun = float.MaxValue; foreach (var l in r.laps) bestOfRun = Mathf.Min(bestOfRun, l);
            for (int i = 0; i < r.laps.Count; i++) sb.Append("LAP ").Append(i + 1).Append("           ").Append(TimeTrial.Fmt(r.laps[i])).Append(Mathf.Approximately(r.laps[i], bestOfRun) ? "  ·  FASTEST" : "").Append('\n');
            sb.Append("BEST LAP EVER   ").Append(TimeTrial.Fmt(r.bestLap));
            endStats.text = sb.ToString(); endGoals.text = GoalList(s);
        }

        public void ShowMenu()
        {
            hud.gameObject.SetActive(false); end.gameObject.SetActive(false); pause.gameObject.SetActive(false);
            if (sheet) { Destroy(sheet.gameObject); sheet = null; sheetKind = -1; }
            if (courierPanel) { Destroy(courierPanel.gameObject); courierPanel = null; }
            game.cam.sheetOpen = false; BuildMenu(); menu.gameObject.SetActive(true);
        }
        public void ShowHud(bool timed, bool race = false, bool courier = false)
        {
            courierHud = courier; jobBtn.gameObject.SetActive(courier); shopBtn.gameObject.SetActive(false); statusBox.gameObject.SetActive(courier); jobT.text = jobT2.text = "";
            minimap.gameObject.SetActive(game.Levels[Settings.level].IsCourier && game.map != null); if (!courier) sayBox.gameObject.SetActive(false);
            minimap.SetLevel(game.Levels[Settings.level]);
            if (courier) timed = true;
            raceHud = race; deltaT.text = ""; var tb = (RectTransform)timer.transform.parent; tb.sizeDelta = new Vector2(race ? 96 : 76, 28);
            menu.gameObject.SetActive(false); if (sheet) { Destroy(sheet.gameObject); sheet = null; sheetKind = -1; } game.cam.sheetOpen = false;
            end.gameObject.SetActive(false); hud.gameObject.SetActive(true); timer.transform.parent.gameObject.SetActive(timed);
            bank.gameObject.SetActive(false); toastBox.gameObject.SetActive(false); coachBox.gameObject.SetActive(false); countBox.gameObject.SetActive(false);
            speed.rectTransform.anchoredPosition = new Vector2(19, courier ? -44 : -44);
        }

        // ================================================================ per frame
        void Update()
        {
            if (!built) return;
            bool p = Screen.height >= Screen.width;
            if (p != portrait) { portrait = p; Layout(); if (menu.gameObject.activeSelf) BuildMenu(); if (sheet) BuildSheet(); }
            float dt = Time.unscaledDeltaTime;
            if (loading.gameObject.activeSelf) { float k = Mathf.Repeat(Time.unscaledTime * .8f, 1); loadBar.anchoredPosition = new Vector2(k * 120, 0); }
            if (bankT > 0) { bankT -= dt; bankG.alpha = Mathf.Clamp01(bankT / .35f); float s = 1 + Mathf.Max(0, bankT - 1.95f) * .5f; bank.localScale = Vector3.one * s; if (bankT <= 0) bank.gameObject.SetActive(false); }
            if (toastT > 0) { toastT -= dt; toastG.alpha = Mathf.Clamp01(toastT / .35f); if (toastT <= 0) toastBox.gameObject.SetActive(false); }
            if (countT0 >= 0)
            {
                float a = Time.unscaledTime - countT0; float life = countS == "GO" ? .9f : 1f;
                countBox.localScale = Vector3.one * (1 + .22f * Mathf.Exp(-a * 9));
                countG.alpha = countS == "GO" ? Mathf.Clamp01((life - a) / .35f) : 1;
                if (a > life) { countBox.gameObject.SetActive(false); countT0 = -1; }
            }
            if (!hud.gameObject.activeSelf || game.score == null) { foreach (var d in thumbDots) d.enabled = false; return; }
            var sc = game.score; var rc = game.race; var cr = game.courier;
            if (courierHud && cr != null)
            {
                score.text = "₵ " + cr.credits.ToString("N0"); mult.transform.parent.gameObject.SetActive(false);
                if (cr.ride != null) { float left = cr.Left; int tt = Mathf.CeilToInt(Mathf.Abs(left)); timer.text = (left < 0 ? "−" : "") + (tt / 60) + ":" + (tt % 60).ToString("00"); timer.color = left < 0 ? Red : left < 10 ? Rose : White; }
                else { timer.text = "TIER " + cr.Tier; timer.color = White; }
                jobT.text = cr.status; jobT2.text = cr.status2;
                statusBox.gameObject.SetActive(cr.status.Length > 0);
                statusBox.sizeDelta = new Vector2(Mathf.Min(minimap.gameObject.activeSelf ? (safe.rect.width - 170) : 300, 300), cr.status2.Length > 0 ? 50 : 30);
                shopBtn.gameObject.SetActive(cr.InGarage && courierPanel == null);
            }
            else if (raceHud && rc != null)
            {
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
            // combo pill sits under the score; speed moves down when it shows
            speed.rectTransform.anchoredPosition = new Vector2(19, mult.transform.parent.gameObject.activeSelf ? -68 : -44);
            if (courierHud) statusBox.anchoredPosition = new Vector2(14, -62);
            fuelFill.anchorMin = Vector2.zero; fuelFill.anchorMax = new Vector2(Mathf.Clamp01(game.car.fuel), 1); fuelFill.offsetMin = fuelFill.offsetMax = Vector2.zero;
            fuelFill.GetComponent<Image>().color = game.car.boosting ? White : Volt;
            speed.text = Spaced(Mathf.RoundToInt(game.car.rb.linearVelocity.magnitude * 3.6f) + " KM/H");
            Tick2(dt);
            int i = 0;
            if (!Settings.oneThumb) foreach (var t in game.input.thumbs.Values) { if (i > 2) break; Thumb(thumbDots[i], t.p0); Thumb(thumbDots[i + 1], t.p); i += 2; }
            for (; i < 4; i++) thumbDots[i].enabled = false;
        }
        void Tick2(float dt)
        {
            if (minimap.gameObject.activeSelf)
            {
                var cr = game.courier; var spots = game.Levels[Settings.level].Spots;
                minimap.Tick(game.car.transform, game.car.rb.linearVelocity.magnitude, cr != null ? cr.MapFares() : null, spots != null && spots.Count > 0 ? spots[0].pos : null);
            }
            if (sayBox.gameObject.activeSelf)
            {
                sayAge += dt; sayT -= dt; int n = Mathf.Min(sayFull.Length, Mathf.FloorToInt(sayAge * 48)); if (sayText.text.Length != n) sayText.text = sayFull.Substring(0, n);
                sayG.alpha = Mathf.Clamp01(sayAge / .18f) * Mathf.Clamp01(sayT / .4f); float lift = 10 * (1 - Mathf.Clamp01(sayAge / .25f));
                sayBox.anchoredPosition = new Vector2(0, (portrait ? 58 : 14) - lift);
                if (sayT <= 0) sayBox.gameObject.SetActive(false);
            }
            bool one = Settings.oneThumb && game.input.active; var th = one ? game.input.One : null;
            oneRing.gameObject.SetActive(th != null); oneDot.gameObject.SetActive(th != null);
            if (th != null)
            {
                Place(oneRing, th.p0); Place(oneDot, th.p); bool air = game.car.grounded == 0;
                oneRingImg.sprite = air ? ringAir : ringGround; oneCharge.fillAmount = air ? 0 : Mathf.Clamp01(game.input.DriftCharge / 2f);
                oneHint.text = Spaced(game.car.flying ? "FLIGHT" : air ? (game.input.stir > .1f ? "ROLL" : "LET GO TO LAND") : game.car.drifting ? "STRAIGHTEN OUT · SLINGSHOT" : "");
                oneDot.color = game.car.boosting ? new Color(.83f, 1, .1f, .95f) : game.car.inp.brake >= 1 ? new Color(1f, .55f, .72f, .95f) : new Color(.97f, .96f, .93f, .9f);
            }
            var c2 = game.courier; bool tag = false;
            if (c2 != null && c2.ride == null)
            {
                CourierMode.Fare best = null; float bd = 90;
                foreach (var f in c2.waiting) { if (!f.Named) continue; float d = Vector3.Distance(f.pos, game.car.rb.position); if (d < bd) { bd = d; best = f; } }
                if (best != null)
                {
                    var sp = game.camera3d.WorldToScreenPoint(best.pos + Vector3.up * 3.4f);
                    if (sp.z > 0) { tag = true; fareTagT.text = Spaced("★ " + best.name); fareTag.sizeDelta = new Vector2(best.name.Length * 13 + 40, 20); fareTag.anchoredPosition = ((Vector2)sp - Screen.safeArea.min) / UIScale.Factor; }
                }
            }
            fareTag.gameObject.SetActive(tag);
        }
        void Place(Component c, Vector2 pt) { var px = pt / TouchInput.PointsPerPixel; ((RectTransform)c.transform).anchoredPosition = (px - Screen.safeArea.min) / UIScale.Factor; }
        void Thumb(Image d, Vector2 pt) { var px = pt / TouchInput.PointsPerPixel; var o = Screen.safeArea.min; d.enabled = true; d.rectTransform.anchoredPosition = (px - o) / UIScale.Factor; }
    }

    /// <summary>Drag anywhere on the workshop background to spin the car round.</summary>
    public class DragSpin : MonoBehaviour, IDragHandler
    {
        public ChaseCamera cam;
        public void OnDrag(PointerEventData e) { if (cam != null) cam.Spin(-e.delta.x / Mathf.Max(1, UIScale.Factor) * .02f); }
    }
}
