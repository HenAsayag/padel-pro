using System;
using UnityEngine;
using UnityEngine.UI;

namespace Padel
{
    /// <summary>Everything on screen while playing: broadcast scoreboard, announcements, shot meter, drill card, intro cards and fades.</summary>
    public class Hud : MonoBehaviour
    {
        public static readonly string[] DrillNames = { "", "Smash drill", "Bandeja drill", "Bajada drill", "Por tres drill", "Groundstroke drill", "Target challenge", "Spin shot", "Wall shot", "Between the legs" };
        const float Meter = 340; static readonly Vector2 TR = new Vector2(1, 1), TL = new Vector2(0, 1), Mid = Vector2.one * .5f, Low = new Vector2(.5f, 0), Up = new Vector2(.5f, 1);
        CanvasGroup play, banner, intro; RectTransform board, bannerBox, drill, charge, introTop, introLow; Text[] names = new Text[2], games = new Text[2], points = new Text[2]; readonly Text[,] sets = new Text[2, 2]; readonly RawImage[] faces = new RawImage[4]; Image[] lead = new Image[2]; RectTransform serve;
        Text state, message, sub, hint, chip, drillName, drillScore, drillText, ip1, ip2, iv, ia; Image stateBox, chipBox, fill, green, black, bannerLine; float until = -1, chipUntil, show, chipShow, introShow, fade, fadeGoal; bool introOn; string lastLine;
        public Canvas Canvas { get; private set; } public string Message => message.text;

        void Awake()
        {
            Canvas = Ui.Screen("Match canvas", 5); Canvas.transform.SetParent(transform); var root = Full("Play", Canvas.transform); play = root.gameObject.AddComponent<CanvasGroup>();
            // scoreboard: names on the left, then sets, games and points towards the right
            board = Ui.Box(root, "Scoreboard", TR, new Vector2(-28, -26), new Vector2(486, 108), Ui.Panel).rectTransform;
            for (int r = 0; r < 2; r++)
            {
                float y = -4 - r * 50; lead[r] = Ui.Box(board, "Colour", TL, new Vector2(6, y - 7), new Vector2(5, 36), r == 0 ? Ui.Accent : Ui.Rival); for (int k = 0; k < 2; k++) faces[r * 2 + k] = Ui.Face(board, null, TL, new Vector2(17 + k * 43, y - 5), 40, r == 0 ? Ui.Accent : Ui.Rival);
                names[r] = Ui.Label(board, "", 21, Color.white, TextAnchor.MiddleLeft, TL, new Vector2(122, y), new Vector2(204, 50), true); for (int k = 0; k < 2; k++) sets[r, k] = Ui.Label(board, "", 21, Ui.Soft, TextAnchor.MiddleCenter, TR, new Vector2(-126 - (1 - k) * 32, y), new Vector2(30, 50));
                games[r] = Ui.Label(board, "0", 26, Color.white, TextAnchor.MiddleCenter, TR, new Vector2(-80, y), new Vector2(40, 50), true); Ui.Box(board, "Points", TR, new Vector2(-8, y - 4), new Vector2(66, 42), r == 0 ? Ui.Accent : new Color(.90f, .93f, .97f)); points[r] = Ui.Label(board, "0", 27, Ui.Ink, TextAnchor.MiddleCenter, TR, new Vector2(-8, y - 4), new Vector2(66, 42), true);
            }
            serve = Ui.Box(board, "Serve", TL, Vector2.zero, new Vector2(11, 11), Ui.Accent).rectTransform; serve.GetComponent<Image>().sprite = TouchPad.Disc;
            stateBox = Ui.Box(root, "State", TR, new Vector2(-28, -140), new Vector2(486, 38), new Color(.055f, .060f, .075f, .62f)); state = Ui.Label(stateBox.transform, "", 20, Ui.Soft, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(16, 0), new Vector2(450, 36));
            // drill card takes the scoreboard's place
            drill = Ui.Box(root, "Drill", TR, new Vector2(-28, -26), new Vector2(486, 126), Ui.Panel).rectTransform; drillName = Ui.Label(drill, "", 27, Color.white, TextAnchor.MiddleLeft, TL, new Vector2(20, -10), new Vector2(330, 40), true); drillText = Ui.Label(drill, "", 20, Ui.Soft, TextAnchor.UpperLeft, TL, new Vector2(20, -54), new Vector2(446, 60)); drillText.horizontalOverflow = HorizontalWrapMode.Wrap; drillScore = Ui.Label(drill, "", 30, Ui.Accent, TextAnchor.MiddleRight, TR, new Vector2(-20, -10), new Vector2(200, 40), true); drill.gameObject.SetActive(false);
            // announcement
            bannerBox = Ui.Box(root, "Banner", Up, new Vector2(0, -196), new Vector2(720, 118), new Color(.055f, .060f, .075f, .80f)).rectTransform; banner = bannerBox.gameObject.AddComponent<CanvasGroup>(); bannerLine = Ui.Box(bannerBox, "Line", Low, new Vector2(0, 0), new Vector2(680, 4), Ui.Accent); message = Ui.Label(bannerBox, "", 48, Color.white, TextAnchor.MiddleCenter, Up, new Vector2(0, -8), new Vector2(700, 62), true); sub = Ui.Label(bannerBox, "", 25, Ui.Soft, TextAnchor.MiddleCenter, Up, new Vector2(0, -70), new Vector2(700, 36));
            hint = Ui.Label(root, "", 19, Ui.Soft, TextAnchor.MiddleCenter, Low, new Vector2(0, 18), new Vector2(1500, 32), false, true);
            charge = Ui.Box(root, "Power", Low, new Vector2(0, 66), new Vector2(Meter + 12, 24), new Color(.02f, .03f, .06f, .78f)).rectTransform; green = Ui.Box(charge, "Sweet zone", new Vector2(0, .5f), new Vector2(6 + Meter * MatchSim.SweetLow, 0), new Vector2(Meter * (MatchSim.SweetHigh - MatchSim.SweetLow), 34), new Color(.2f, .85f, .35f, .85f)); fill = Ui.Box(charge, "Fill", new Vector2(0, .5f), new Vector2(6, 0), new Vector2(Meter, 14), Ui.Accent, false);
            breathBox = Ui.Box(root, "Breath", Low, new Vector2(0, 54), new Vector2(Meter + 4, 9), new Color(.02f, .03f, .06f, .7f)).rectTransform; breathFill = Ui.Box(breathBox, "Fill", new Vector2(0, .5f), new Vector2(2, 0), new Vector2(Meter, 6), Color.white, false); breathBox.gameObject.SetActive(false);
            chipBox = Ui.Box(root, "Chip", TL, new Vector2(28, -26), new Vector2(330, 48), Ui.Panel); chip = Ui.Label(chipBox.transform, "", 24, Color.white, TextAnchor.MiddleCenter, Mid, Vector2.zero, new Vector2(320, 44), true); chipBox.gameObject.SetActive(false);
            frame = Full("Picture frame", root); frame.anchorMin = new Vector2(.0175f, .56f); frame.anchorMax = new Vector2(.2075f, .90f); for (int i = 0; i < 4; i++) { var b = Ui.Box(frame, "Edge", Mid, Vector2.zero, Vector2.zero, i == 0 ? Ui.Accent : Ui.Ink, false).rectTransform; bool h = i < 2; b.anchorMin = h ? new Vector2(0, i) : new Vector2(i - 2, 0); b.anchorMax = h ? new Vector2(1, i) : new Vector2(i - 2, 1); b.sizeDelta = h ? new Vector2(5, 5) : new Vector2(5, 0); } frame.gameObject.SetActive(false);
            // match introduction
            var ir = Full("Intro", Canvas.transform); intro = ir.gameObject.AddComponent<CanvasGroup>(); introTop = Ui.Box(ir, "Top bar", Up, Vector2.zero, new Vector2(3000, 74), Color.black, false).rectTransform; introLow = Ui.Box(ir, "Low bar", Low, Vector2.zero, new Vector2(3000, 74), Color.black, false).rectTransform;
            iv = Ui.Label(ir, "", 54, Color.white, TextAnchor.MiddleCenter, Up, new Vector2(0, -104), new Vector2(1200, 74), true, true); ia = Ui.Label(ir, "", 28, Color.white, TextAnchor.MiddleCenter, Up, new Vector2(0, -176), new Vector2(1200, 40), false, true); teams = new RectTransform[2];
            for (int r = 0; r < 2; r++) { var b = Ui.Box(ir, "Team", new Vector2(r == 0 ? 0 : 1, 0), new Vector2(r == 0 ? 90 : -90, 118), new Vector2(560, 156), Ui.Panel); teams[r] = b.rectTransform; Ui.Box(b.transform, "Line", new Vector2(.5f, 0), Vector2.zero, new Vector2(530, 5), r == 0 ? Ui.Accent : Ui.Rival); for (int k = 0; k < 2; k++) big[r * 2 + k] = Ui.Face(b.transform, null, TL, new Vector2(18 + k * 126, -18), 116, r == 0 ? Ui.Accent : Ui.Rival); var t = Ui.Label(b.transform, "", 32, Color.white, TextAnchor.MiddleLeft, new Vector2(1, .5f), new Vector2(-18, 0), new Vector2(262, 120), true); if (r == 0) ip1 = t; else ip2 = t; }
            black = Ui.Box(Canvas.transform, "Fade", Mid, Vector2.zero, new Vector2(4000, 3000), Color.black, false); fade = fadeGoal = 1; ShowPlay(false); intro.alpha = 0;
        }
        readonly float[] pop = new float[2]; RectTransform breathBox; Image breathFill; float breath = 1;
        RectTransform[] teams; readonly RawImage[] big = new RawImage[4];
        static RectTransform Full(string n, Transform p) { var r = Ui.Node(p, n, Mid, Vector2.zero, Vector2.zero); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.sizeDelta = Vector2.zero; return r; }

        /// <summary>who: list of player numbers, ours first.</summary>
        public void Teams(int[] who, Texture[] pictures, bool solo)
        {
            alone = solo;
            string N(int i) => Profile.Name(who[i]); string Both(int i, string between) => solo ? N(i) : N(i) + between + N(i + 1); Ui.Put(names[0], Both(0, " / ")); Ui.Put(names[1], Both(2, " / ")); Ui.Put(ip1, Both(0, "\n")); Ui.Put(ip2, Both(2, "\n")); for (int i = 0; i < 4; i++) { faces[i].texture = pictures[who[i]]; big[i].texture = pictures[who[i]]; if (i % 2 == 1) { Edge(faces[i]).SetActive(!solo); Edge(big[i]).SetActive(!solo); } }
            foreach (var t in names) { t.rectTransform.anchoredPosition = new Vector2(solo ? 79 : 122, t.rectTransform.anchoredPosition.y); t.rectTransform.sizeDelta = new Vector2(solo ? 247 : 204, 50); }
            foreach (var t in names) t.fontSize = t.text.Length > 19 ? 17 : 21;
        }
        public void ShowPlay(bool on) { play.alpha = on ? 1 : 0; play.gameObject.SetActive(on); if (on) { banner.alpha = show = 0; until = -1; chipBox.gameObject.SetActive(false); chipUntil = 0; } }
        public void Intro(bool on, string place = "", string about = "") { introOn = on; if (on) { Ui.Put(iv, place); Ui.Put(ia, about); introShow = 0; } }
        public void Fade(bool dark) => fadeGoal = dark ? 1 : 0; public bool Dark => fade > .98f; public bool Clear => fade < .02f;
        public void Hint(string s) => Ui.Put(hint, s); public void ChipOffset(float x) => chipBox.rectTransform.anchoredPosition = new Vector2(x, -26);
        /// <summary>Announcement. The small one stays above the far players, so the next ball is never covered.</summary>
        /// <summary>True while the circle is on the far court: headings go to the upper edge then and leave the court free.</summary>
        public bool FarBusy; bool bannerSmall; float lift;
        public void Say(string a, string b, float seconds, bool ours = true, bool small = false) { bannerSmall = small; if (a.Length == 0) { until = -1; return; } Ui.Put(message, a); Ui.Put(sub, b); bannerLine.color = ours ? Ui.Accent : Ui.Rival; until = Time.time + seconds; bannerBox.sizeDelta = new Vector2(Mathf.Clamp(Mathf.Max(message.preferredWidth, sub.preferredWidth) + 90, 420, 1200), b.Length > 0 ? 118 : 78); bannerLine.rectTransform.sizeDelta = new Vector2(bannerBox.sizeDelta.x - 40, 4); }
        /// <summary>Small card in the corner: shot name and speed, or the replay mark.</summary>
        public void Chip(string s) { Ui.Put(chip, s); chipBox.rectTransform.sizeDelta = new Vector2(chip.preferredWidth + 44, 48); chipUntil = Time.time + 1.8f; }
        /// <summary>The reason a swing missed, in two words.</summary>
        public void Missed(Miss m)
        {
            string a = m switch { Miss.TooEarly => "Too early", Miss.TooLate => "Too late", Miss.OutOfReach => "Run to the ball", Miss.WrongShot => "Wrong shot", Miss.NoSwing => "No swing", _ => "" }; if (a.Length > 0) Chip(a);
        }
        public void DrillCard(string name, string text, string score) { Ui.Put(drillName, name); Ui.Put(drillText, text); Ui.Put(drillScore, score); }

        public void Render(MatchSim m, Athlete me)
        {
            bool d = m.Drill != Drill.None; if (board.gameObject.activeSelf == d) { board.gameObject.SetActive(!d); drill.gameObject.SetActive(d); }
            string line = "";
            if (!d)
            {
                for (int t = 0; t < 2; t++) { Set(games[t], m.Score.Games[t].ToString()); var now = m.Score.Text(t); if (points[t].text != now) { points[t].text = now; pop[t] = 1; } for (int k = 0; k < 2; k++) Set(sets[t, k], k < m.Score.Finished.Count ? (t == 0 ? m.Score.Finished[k].a : m.Score.Finished[k].b).ToString() : ""); }
                serve.anchoredPosition = new Vector2(alone ? 62 : 105, -24 - m.Server.Team * 50);
                if (m.Score.Winner < 0) { string who(Athlete a) => Profile.Name(Who[a.Index]); if (m.Phase == Phase.PreServe || m.Phase == Phase.Serving) line = "Serving: " + who(m.Server); string big = m.Score.MatchPoint(0) ? "Match point for " + (alone ? "you" : "us") : m.Score.MatchPoint(1) ? "Match point for them" : m.Score.SetPoint(0) ? "Set point for " + (alone ? "you" : "us") : m.Score.SetPoint(1) ? "Set point for them" : m.Score.GoldenPoint ? "Golden point" : m.Score.TieBreak ? "Tie-break" : m.Score.GamePoint(0) ? "Game point for " + (alone ? "you" : "us") : m.Score.GamePoint(1) ? "Game point for them" : m.Score.Deuce ? "Deuce" : ""; line = line.Length > 0 && big.Length > 0 ? big + "   |   " + line : big + line; }
            }
            if (line != lastLine) { lastLine = line; Ui.Put(state, line); stateBox.gameObject.SetActive(line.Length > 0); }
            breath = me != null ? me.Breath : 1; bool c = me != null && (me.Preparing || me.Pending > 0); if (charge.gameObject.activeSelf != c) charge.gameObject.SetActive(c); if (c) { fill.rectTransform.sizeDelta = new Vector2(Meter * me.Charge, 14); fill.color = me.Ask == Ask.Drop ? me.Charge >= .5f ? new Color(.35f, 1, .5f) : new Color(1, .93f, .78f) : me.Over > 0 ? new Color(1, .22f, .18f) : me.Charge >= MatchSim.SweetLow && me.Charge <= MatchSim.SweetHigh ? new Color(.35f, 1, .5f) : new Color(1, .93f, .78f); }
        }
        /// <summary>Hides the meter and the key line during a replay and frames the small face picture.</summary>
        public void Veil(bool on) => play.alpha = on ? 0 : 1;
        public void Quiet(bool on) { if (on && charge.gameObject.activeSelf) charge.gameObject.SetActive(false); if (hint.enabled == on) hint.enabled = !on; if (on) Frame(false); }
        public void Frame(bool on) { if (frame.gameObject.activeSelf != on) frame.gameObject.SetActive(on); } RectTransform frame;
        static GameObject Edge(RawImage face) => face.transform.parent.parent.gameObject; bool alone; public int[] Who = { 0, 1, 2, 3 }; static void Set(Text t, string s) { if (t.text != s) t.text = s; }

        void Update()
        {
            float dt = Profile.Step; fade = Mathf.MoveTowards(fade, fadeGoal, Mathf.Min(dt, .05f) * 3.6f); black.color = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, fade)); black.enabled = fade > 0;
            show = Mathf.MoveTowards(show, Time.time < until ? 1 : 0, dt * 6); float e = 1 - (1 - show) * (1 - show); banner.alpha = e; bannerBox.anchoredPosition = new Vector2(0, Mathf.Lerp(-196, -22, lift) + 24 * (1 - e)); float want = bannerSmall || FarBusy ? 1 : 0; lift = show <= .2f ? want : Mathf.MoveTowards(lift, want, dt * 5); bannerBox.localScale = Vector3.one * Mathf.Lerp(1, bannerSmall ? .66f : Mathf.Clamp(((play.transform as RectTransform).rect.width - 2 * (28 + 486 + 14)) / bannerBox.sizeDelta.x, .5f, .8f), lift); float br = breath; if (breathBox.gameObject.activeSelf != br < .985f) breathBox.gameObject.SetActive(br < .985f); breathFill.rectTransform.sizeDelta = new Vector2(Meter * br, 6); breathFill.color = br < .2f ? new Color(1, .45f, .25f) : new Color(.45f, .85f, 1);
            for (int t = 0; t < 2; t++) { pop[t] = Mathf.MoveTowards(pop[t], 0, dt * 2.6f); points[t].transform.localScale = Vector3.one * (1 + .55f * pop[t] * pop[t]); }
            bool c = Time.time < chipUntil; if (chipBox.gameObject.activeSelf != c) chipBox.gameObject.SetActive(c);
            introShow = Mathf.MoveTowards(introShow, introOn ? 1 : 0, dt * 1.8f); intro.alpha = Mathf.Clamp01(introShow * 2); float q = 1 - Mathf.Pow(1 - introShow, 3); introTop.anchoredPosition = new Vector2(0, 74 * (1 - q)); introLow.anchoredPosition = new Vector2(0, -74 * (1 - q)); for (int r = 0; r < 2; r++) teams[r].anchoredPosition = new Vector2((r == 0 ? 90 : -90) + (r == 0 ? -500 : 500) * (1 - q), 118);
        }
    }
}
