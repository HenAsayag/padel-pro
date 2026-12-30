using System;
using UnityEngine;
using UnityEngine.UI;

namespace Padel
{
    /// <summary>Everything on screen while playing: scoreboard, headings, short notes, the row of keys, drill card, intro cards and fades.
    /// Headings and notes stay at the upper edge between the pause button and the scoreboard, the keys at the lower one, so nothing lies over the players or over another text. No text is ever stretched: letters are always drawn in their real size.</summary>
    public class Hud : MonoBehaviour
    {
        public static readonly string[] DrillNames = { "", "Smash drill", "Bandeja drill", "Bajada drill", "Por tres drill", "Groundstroke drill", "Target challenge", "Spin shot", "Wall shot", "Between the legs" };
        const float Wide = 456; static readonly Vector2 TR = new Vector2(1, 1), TL = new Vector2(0, 1), Mid = Vector2.one * .5f, Low = new Vector2(.5f, 0), Up = new Vector2(.5f, 1); static readonly Color Ball = new Color(.86f, 1f, .28f);
        CanvasGroup play, banner, intro, note; RectTransform introCard, root, board, bannerBox, drill, keys, introTop, introLow; Text[] names = new Text[2], games = new Text[2], points = new Text[2]; readonly Text[,] sets = new Text[2, 2]; readonly RawImage[] faces = new RawImage[4]; Image[] lead = new Image[2]; RectTransform serve;
        Text state, message, sub, chip, drillName, drillScore, drillText, ip1, ip2, iv, ia; Image stateBox, chipBox, black, bannerLine; float cardShow, until = -1, chipUntil, show, chipShow, introShow, fade, fadeGoal; bool introOn, quiet; string lastLine, keyLine = "";
        public Canvas Canvas { get; private set; } public string Message => message.text;

        void Awake()
        {
            Canvas = Ui.Screen("Match canvas", 5); Canvas.transform.SetParent(transform); root = Full("Play", Canvas.transform); play = root.gameObject.AddComponent<CanvasGroup>();
            // scoreboard: names on the left, then sets, games and points towards the right
            board = Ui.Card(root, "Scoreboard", TR, new Vector2(-28, -24), new Vector2(Wide, 108)).rectTransform;
            for (int r = 0; r < 2; r++)
            {
                float y = -4 - r * 50; var team = r == 0 ? Ui.Accent : Ui.Rival; lead[r] = Ui.Box(board, "Colour", TL, new Vector2(7, y - 7), new Vector2(5, 36), team); for (int k = 0; k < 2; k++) faces[r * 2 + k] = Ui.Face(board, null, TL, new Vector2(18 + k * 42, y - 5), 40, team);
                names[r] = Ui.Label(board, "", 21, Color.white, TextAnchor.MiddleLeft, TL, new Vector2(120, y), new Vector2(186, 50), true); for (int k = 0; k < 2; k++) sets[r, k] = Ui.Label(board, "", 22, Ui.Soft, TextAnchor.MiddleCenter, TR, new Vector2(-118 - (1 - k) * 30, y), new Vector2(28, 50));
                games[r] = Ui.Label(board, "0", 27, Color.white, TextAnchor.MiddleCenter, TR, new Vector2(-78, y), new Vector2(38, 50), true); Ui.Box(board, "Points", TR, new Vector2(-8, y - 4), new Vector2(66, 42), team); points[r] = Ui.Label(board, "0", 28, r == 0 ? Color.white : Ui.Ink, TextAnchor.MiddleCenter, TR, new Vector2(-8, y - 4), new Vector2(66, 42), true);
            }
            serve = Ui.Box(board, "Serve", TL, Vector2.zero, new Vector2(12, 12), Ball).rectTransform; serve.GetComponent<Image>().sprite = TouchPad.Disc; serve.GetComponent<Image>().type = Image.Type.Simple;
            stateBox = Ui.Box(root, "State", TR, new Vector2(-28, -138), new Vector2(Wide, 38), Ui.Glass); state = Ui.Label(stateBox.transform, "", 20, Color.white, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(16, 0), new Vector2(Wide - 30, 36));
            // the drill card takes the scoreboard's place
            drill = Ui.Card(root, "Drill", TR, new Vector2(-28, -24), new Vector2(Wide, 126)).rectTransform; Ui.Box(drill, "Colour", TL, new Vector2(7, -14), new Vector2(5, 34), Ui.Accent); drillName = Ui.Label(drill, "", 27, Color.white, TextAnchor.MiddleLeft, TL, new Vector2(24, -10), new Vector2(310, 42), true); drillText = Ui.Label(drill, "", 21, Color.white, TextAnchor.UpperLeft, TL, new Vector2(24, -58), new Vector2(Wide - 44, 60)); drillText.horizontalOverflow = HorizontalWrapMode.Wrap; drillText.lineSpacing = 1.05f; drillScore = Ui.Label(drill, "", 28, Ui.Warm, TextAnchor.MiddleRight, TR, new Vector2(-20, -10), new Vector2(200, 42), true); drill.gameObject.SetActive(false);
            // heading at the upper edge
            bannerBox = Ui.Card(root, "Banner", Up, new Vector2(0, -24), new Vector2(560, 96)).rectTransform; banner = bannerBox.gameObject.AddComponent<CanvasGroup>(); bannerLine = Ui.Box(bannerBox, "Line", Low, new Vector2(0, 0), new Vector2(520, 4), Ui.Accent, false); message = Ui.Label(bannerBox, "", 36, Color.white, TextAnchor.MiddleCenter, Up, new Vector2(0, -8), new Vector2(700, 48), true); sub = Ui.Label(bannerBox, "", 21, Color.white, TextAnchor.UpperCenter, Up, new Vector2(0, -56), new Vector2(500, 60)); sub.horizontalOverflow = HorizontalWrapMode.Wrap;
            keys = Ui.Box(root, "Keys", Low, new Vector2(0, 16), new Vector2(100, 46), Ui.Glass).rectTransform; keys.gameObject.SetActive(false);
            chipBox = Ui.Card(root, "Note", Up, new Vector2(0, -24), new Vector2(330, 54)); note = chipBox.gameObject.AddComponent<CanvasGroup>(); chip = Ui.Label(chipBox.transform, "", 25, Color.white, TextAnchor.MiddleCenter, Mid, Vector2.zero, new Vector2(320, 48), true); note.alpha = 0;
            frame = Full("Picture frame", root); frame.anchorMin = new Vector2(.0175f, .56f); frame.anchorMax = new Vector2(.2075f, .90f); for (int i = 0; i < 4; i++) { var b = Ui.Box(frame, "Edge", Mid, Vector2.zero, Vector2.zero, i == 0 ? Ui.Accent : Ui.Ink, false).rectTransform; bool h = i < 2; b.anchorMin = h ? new Vector2(0, i) : new Vector2(i - 2, 0); b.anchorMax = h ? new Vector2(1, i) : new Vector2(i - 2, 1); b.sizeDelta = h ? new Vector2(5, 5) : new Vector2(5, 0); } frame.gameObject.SetActive(false);
            // match introduction
            var ir = Full("Intro", Canvas.transform); intro = ir.gameObject.AddComponent<CanvasGroup>(); introTop = Ui.Box(ir, "Top bar", Up, Vector2.zero, new Vector2(3000, 74), Color.black, false).rectTransform; introLow = Ui.Box(ir, "Low bar", Low, Vector2.zero, new Vector2(3000, 74), Color.black, false).rectTransform;
            introCard = Ui.Card(ir, "Place", Up, new Vector2(0, -96), new Vector2(620, 132)).rectTransform; iv = Ui.Label(ir, "", 54, Color.white, TextAnchor.MiddleCenter, Up, new Vector2(0, -104), new Vector2(1200, 74), true, true); ia = Ui.Label(ir, "", 28, Color.white, TextAnchor.MiddleCenter, Up, new Vector2(0, -176), new Vector2(1200, 40), false, true); teams = new RectTransform[2];
            for (int r = 0; r < 2; r++) { var team = r == 0 ? Ui.Accent : Ui.Rival; var b = Ui.Card(ir, "Team", new Vector2(r == 0 ? 0 : 1, 0), new Vector2(r == 0 ? 90 : -90, 118), new Vector2(560, 156)); teams[r] = b.rectTransform; Ui.Box(b.transform, "Line", new Vector2(.5f, 0), Vector2.zero, new Vector2(530, 5), team, false); for (int k = 0; k < 2; k++) big[r * 2 + k] = Ui.Face(b.transform, null, TL, new Vector2(18 + k * 126, -18), 116, team); var t = Ui.Label(b.transform, "", 32, Color.white, TextAnchor.MiddleLeft, new Vector2(1, .5f), new Vector2(-18, 0), new Vector2(262, 120), true); if (r == 0) ip1 = t; else ip2 = t; }
            black = Ui.Box(Canvas.transform, "Fade", Mid, Vector2.zero, new Vector2(4000, 3000), Color.black, false); fade = fadeGoal = 1; ShowPlay(false); intro.alpha = 0;
        }
        readonly float[] pop = new float[2]; RectTransform[] teams; readonly RawImage[] big = new RawImage[4];
        static RectTransform Full(string n, Transform p) { var r = Ui.Node(p, n, Mid, Vector2.zero, Vector2.zero); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.sizeDelta = Vector2.zero; return r; }

        /// <summary>who: list of player numbers, ours first.</summary>
        public void Teams(int[] who, Texture[] pictures, bool solo)
        {
            alone = solo;
            string N(int i) => Profile.Name(who[i]); string Both(int i, string between) => solo ? N(i) : N(i) + between + N(i + 1); Ui.Put(names[0], Both(0, " / ")); Ui.Put(names[1], Both(2, " / ")); Ui.Put(ip1, Both(0, "\n")); Ui.Put(ip2, Both(2, "\n")); for (int i = 0; i < 4; i++) { faces[i].texture = pictures[who[i]]; big[i].texture = pictures[who[i]]; if (i % 2 == 1) { Edge(faces[i]).SetActive(!solo); Edge(big[i]).SetActive(!solo); } }
            int size = 22; foreach (var t in names) { float room = solo ? 228 : 186; t.rectTransform.anchoredPosition = new Vector2(solo ? 78 : 120, t.rectTransform.anchoredPosition.y); t.rectTransform.sizeDelta = new Vector2(room, 50); t.fontSize = 22; if (t.preferredWidth > room) size = Mathf.Min(size, Mathf.Max(14, (int)(22 * room / t.preferredWidth))); } foreach (var t in names) t.fontSize = size;      // both lines in the same size
        }
        public void ShowPlay(bool on) { play.alpha = on ? 1 : 0; play.gameObject.SetActive(on); if (on) { banner.alpha = show = note.alpha = chipShow = 0; until = -1; chipUntil = 0; } }
        public void Intro(bool on, string place = "", string about = "") { introOn = on; if (on) { Ui.Put(iv, place); Ui.Put(ia, about); introCard.sizeDelta = new Vector2(Mathf.Max(iv.preferredWidth, ia.preferredWidth) + 90, 132); introShow = 0; } }
        public void Fade(bool dark) => fadeGoal = dark ? 1 : 0; public bool Dark => fade > .98f; public bool Clear => fade < .02f;

        /// <summary>The row of keys at the lower edge: "Space=Hit|L=Lob". Every key is a small cap with its meaning beside it.</summary>
        public void Hint(string s)
        {
            if (s == keyLine) return; keyLine = s; for (int i = keys.childCount - 1; i >= 0; i--) Destroy(keys.GetChild(i).gameObject); if (s.Length == 0) { keys.gameObject.SetActive(false); return; }
            int size = 19; float room = Width - 56, x = Row(size); if (x > room) { for (int i = keys.childCount - 1; i >= 0; i--) DestroyImmediate(keys.GetChild(i).gameObject); size = Mathf.Max(13, (int)(size * room / x)); x = Row(size); } keys.sizeDelta = new Vector2(x, 46); keys.gameObject.SetActive(!quiet);
            float Row(int f)
            {
                float at = 12, k = f / 19f; var left = new Vector2(0, .5f);
                foreach (var part in s.Split('|'))
                {
                    var q = part.Split('='); foreach (var one in q[0].Split(' ')) { var cap = Ui.Box(keys, "Key", left, new Vector2(at, 0), new Vector2(30, 30), Color.white); cap.pixelsPerUnitMultiplier = 2.2f; var t = Ui.Label(cap.transform, one, f - 1, Ui.Ink, TextAnchor.MiddleCenter, Mid, Vector2.zero, new Vector2(90, 30), true); float w = Mathf.Max(30, t.preferredWidth + 16); cap.rectTransform.sizeDelta = new Vector2(w, 30); at += w + 5; }
                    var l = Ui.Label(keys, q[1], f, Color.white, TextAnchor.MiddleLeft, left, new Vector2(at + 4, 0), new Vector2(300, 40)); at += l.preferredWidth + 4 + 20 * k;
                }
                return at - 20 * k + 14;
            }
        }
        float Width => Mathf.Max(800, ((RectTransform)Canvas.transform).rect.width);
        /// <summary>Heading at the upper edge, between the pause button and the scoreboard.</summary>
        public void Say(string a, string b, float seconds, bool ours = true, bool small = false)
        {
            if (a.Length == 0) { until = -1; return; } Ui.Put(message, a); Ui.Put(sub, b); bannerLine.color = ours ? Ui.Accent : Ui.Rival; until = Time.time + seconds; float most = Mathf.Max(420, Width - 2 * (28 + Wide + 18));
            message.fontSize = 36; if (message.preferredWidth > most - 50) message.fontSize = (int)(36 * (most - 50) / message.preferredWidth); sub.rectTransform.sizeDelta = new Vector2(most - 50, 60); float line = One(sub), w = Mathf.Clamp(Mathf.Max(message.preferredWidth, Mathf.Min(line, most - 50)) + 56, 300, most); sub.rectTransform.sizeDelta = new Vector2(w - 44, 60);
            bannerBox.sizeDelta = new Vector2(w, b.Length == 0 ? 66 : line > w - 44 ? 120 : 96); bannerLine.rectTransform.sizeDelta = new Vector2(w - 36, 4);
        }
        /// <summary>Length of a text in one line, although it may be broken into more.</summary>
        static float One(Text t) { t.horizontalOverflow = HorizontalWrapMode.Overflow; float w = t.preferredWidth; t.horizontalOverflow = HorizontalWrapMode.Wrap; return w; }
        /// <summary>Short note at the upper edge: shot name and speed, advice, or the replay mark.</summary>
        public void Chip(string s) { Ui.Put(chip, s); chipBox.rectTransform.sizeDelta = new Vector2(chip.preferredWidth + 52, 54); chipUntil = Time.time + 2f; }
        /// <summary>The reason a swing missed, in two words.</summary>
        public void Missed(Miss m)
        {
            string a = m switch { Miss.TooEarly => "Too early", Miss.TooLate => "Too late", Miss.OutOfReach => "Too far: press earlier", Miss.WrongShot => "Wrong shot", Miss.NoSwing => "No swing", _ => "" }; if (a.Length > 0) Chip(a);
        }
        public void DrillCard(string name, string text, string score) { if (drillName.text != name) cardShow = 0; Ui.Put(drillName, name); Ui.Put(drillText, text); Ui.Put(drillScore, score); drill.sizeDelta = new Vector2(Wide, 76 + drillText.preferredHeight); }      // as high as its text

        public void Render(MatchSim m, Athlete me)
        {
            bool d = m.Drill != Drill.None; if (board.gameObject.activeSelf == d) { board.gameObject.SetActive(!d); drill.gameObject.SetActive(d); }
            string line = "";
            if (!d)
            {
                for (int t = 0; t < 2; t++) { Set(games[t], m.Score.Games[t].ToString()); var now = m.Score.Text(t); if (points[t].text != now) { points[t].text = now; pop[t] = 1; } for (int k = 0; k < 2; k++) Set(sets[t, k], k < m.Score.Finished.Count ? (t == 0 ? m.Score.Finished[k].a : m.Score.Finished[k].b).ToString() : ""); }
                serve.anchoredPosition = new Vector2(alone ? 62 : 104, -23 - m.Server.Team * 50);
                if (m.Score.Winner < 0) { string who(Athlete a) => Profile.Name(Who[a.Index]); if (m.Phase == Phase.PreServe || m.Phase == Phase.Serving) line = "Serving: " + who(m.Server); string big = m.Score.MatchPoint(0) ? "Match point for " + (alone ? "you" : "us") : m.Score.MatchPoint(1) ? "Match point for them" : m.Score.SetPoint(0) ? "Set point for " + (alone ? "you" : "us") : m.Score.SetPoint(1) ? "Set point for them" : m.Score.GoldenPoint ? "Golden point" : m.Score.TieBreak ? "Tie-break" : m.Score.GamePoint(0) ? "Game point for " + (alone ? "you" : "us") : m.Score.GamePoint(1) ? "Game point for them" : m.Score.Deuce ? "Deuce" : ""; line = line.Length > 0 && big.Length > 0 ? big + "   |   " + line : big + line; }
            }
            if (line != lastLine) { lastLine = line; state.fontSize = 20; Ui.Put(state, line); if (state.preferredWidth > Wide - 32) state.fontSize = Mathf.Max(14, (int)(20 * (Wide - 32) / state.preferredWidth)); stateBox.gameObject.SetActive(line.Length > 0); }
        }
        /// <summary>Hides everything while the match is paused.</summary>
        public void Veil(bool on) => play.alpha = on ? 0 : 1;
        /// <summary>Hides the row of keys during a replay and frames the small face picture.</summary>
        public void Quiet(bool on) { quiet = on; bool k = !on && keyLine.Length > 0; if (keys.gameObject.activeSelf != k) keys.gameObject.SetActive(k); if (on) Frame(false); }
        public void Frame(bool on) { if (frame.gameObject.activeSelf != on) frame.gameObject.SetActive(on); } RectTransform frame;
        static GameObject Edge(RawImage face) => face.transform.parent.parent.gameObject; bool alone; public int[] Who = { 0, 1, 2, 3 }; static void Set(Text t, string s) { if (t.text != s) t.text = s; }

        void Update()
        {
            float dt = Profile.Step; fade = Mathf.MoveTowards(fade, fadeGoal, Mathf.Min(dt, .05f) * 3.6f); black.color = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, fade)); black.enabled = fade > 0; float Ease(float v) => 1 - (1 - v) * (1 - v);
            show = Mathf.MoveTowards(show, Time.time < until ? 1 : 0, dt * 6); float e = Ease(show); banner.alpha = e; bannerBox.anchoredPosition = new Vector2(0, -24 + 18 * (1 - e));
            chipShow = Mathf.MoveTowards(chipShow, Time.time < chipUntil ? 1 : 0, dt * 7); float c = Ease(chipShow); note.alpha = c; chipBox.rectTransform.anchoredPosition = new Vector2(0, -24 - e * (bannerBox.sizeDelta.y + 10) + 14 * (1 - c));      // under the heading while there is one
            cardShow = Mathf.MoveTowards(cardShow, 1, dt * 3); drill.anchoredPosition = new Vector2(-28 + (Wide + 40) * (1 - Ease(cardShow)), -24);      // a new exercise slides in
            for (int t = 0; t < 2; t++) { pop[t] = Mathf.MoveTowards(pop[t], 0, dt * 2.6f); points[t].transform.localScale = Vector3.one * (1 + .40f * pop[t] * pop[t]); }
            introShow = Mathf.MoveTowards(introShow, introOn ? 1 : 0, dt * 1.8f); intro.alpha = Mathf.Clamp01(introShow * 2); float q = 1 - Mathf.Pow(1 - introShow, 3); introTop.anchoredPosition = new Vector2(0, 74 * (1 - q)); introLow.anchoredPosition = new Vector2(0, -74 * (1 - q)); for (int r = 0; r < 2; r++) teams[r].anchoredPosition = new Vector2((r == 0 ? 90 : -90) + (r == 0 ? -500 : 500) * (1 - q), 118);
        }
    }
}
