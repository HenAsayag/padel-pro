using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Padel
{
    /// <summary>Shared look of all screens: fonts, rounded shapes, colours, order of Hebrew names.</summary>
    public static class Ui
    {
        public static readonly Color Ink = new Color(.039f, .043f, .055f), Panel = new Color(.071f, .078f, .098f, .99f), Glass = new Color(.055f, .060f, .075f, .88f), Row = new Color(.150f, .160f, .192f, .96f), Lit = new Color(.26f, .275f, .32f, 1f), Off = new Color(.36f, .38f, .43f), Accent = new Color(.890f, .200f, .150f), Bright = new Color(1f, .36f, .28f), Warm = new Color(1f, .53f, .44f), Quiet = new Color(1, 1, 1, .88f), Soft = new Color(.76f, .78f, .82f), Faint = new Color(.56f, .58f, .63f), Rival = new Color(.80f, .86f, .94f), Shade = new Color(.020f, .022f, .030f, .93f);
        /// <summary>Large finger-sized menus: always on phones and tablets.</summary>
        public static bool Touch = Application.isMobilePlatform && !Profile.Tv;
        static Font regular, bold; public static Font Regular => regular ? regular : regular = Resources.Load<Font>("UI"); public static Font Bold => bold ? bold : bold = Resources.Load<Font>("UIBold");
        static Sprite round, fade;
        public static Sprite Round
        {
            get
            {
                if (round) return round; const int n = 64; const float r = 15; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); var c = new Color32[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float dx = Mathf.Max(r - x - .5f, x + .5f - (n - r), 0), dy = Mathf.Max(r - y - .5f, y + .5f - (n - r), 0); c[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + .5f)); }
                t.SetPixels32(c); t.Apply(); return round = Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 20);
            }
        }
        static Sprite outline, veil; static readonly Sprite[] signs = new Sprite[16]; static Texture2D signPicture;
        /// <summary>A thin rounded line, the frame of cards, like the lines of the court.</summary>
        public static Sprite Outline
        {
            get
            {
                if (outline) return outline; const int n = 64; const float r = 15; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); var c = new Color32[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float dx = Mathf.Max(r - x - .5f, x + .5f - (n - r), 0), dy = Mathf.Max(r - y - .5f, y + .5f - (n - r), 0), d = dx > 0 || dy > 0 ? r - Mathf.Sqrt(dx * dx + dy * dy) : 99; d = Mathf.Min(d, Mathf.Min(Mathf.Min(x + .5f, n - x - .5f), Mathf.Min(y + .5f, n - y - .5f))); c[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(d + .5f) * Mathf.Clamp01(2.4f - d)); }
                t.SetPixels32(c); t.Apply(); return outline = Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 20);
            }
        }
        /// <summary>Solid, with a soft right edge that keeps its width however wide the picture is drawn. The eye sees it end evenly at the strength of a menu page.</summary>
        public static Sprite Veil { get { if (veil) return veil; var t = new Texture2D(64, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int x = 0; x < 64; x++) for (int y = 0; y < 4; y++) t.SetPixel(x, y, new Color(1, 1, 1, x < 4 ? 1 : (1 - Mathf.Pow(Mathf.SmoothStep(.41f, 1, (x - 4) / 59f), 2.2f)) / .86f)); t.Apply(); return veil = Sprite.Create(t, new Rect(0, 0, 64, 4), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, new Vector4(3, 0, 60, 0)); } }
        /// <summary>White signs drawn for this game: the racket, and for every shot the net, the path of the ball and the place where it lands.</summary>
        public const int RacketSign = 0, HitSign = 1, LobSign = 2, SoftSign = 3, SmashSign = 4, SpinSign = 5, TargetSign = 8, BandejaSign = 9, BajadaSign = 10, Por3Sign = 11, StartSign = 12, StarSign = 13, NextSign = 14, RunSign = 15;
        public static Image Sign(Transform p, int k, Vector2 anchor, Vector2 pos, float size, Color c)
        {
            if (!signPicture) signPicture = Resources.Load<Texture2D>("Signs"); if (!signs[k]) signs[k] = Sprite.Create(signPicture, new Rect(k % 4 * 256, 1024 - (k / 4 + 1) * 256, 256, 256), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            var m = Node(p, "Sign", anchor, pos, Vector2.one * size).gameObject.AddComponent<Image>(); m.sprite = signs[k]; m.color = c; m.raycastTarget = false; return m;
        }
        /// <summary>A dark plate with a thin light frame.</summary>
        public static Image Card(Transform p, string n, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var m = Box(p, n, anchor, pos, size, Panel); var o = Box(m.transform, "Frame", Vector2.one * .5f, Vector2.zero, Vector2.zero, new Color(1, 1, 1, .17f)); o.sprite = Outline; o.fillCenter = false; o.rectTransform.anchorMin = Vector2.zero; o.rectTransform.anchorMax = Vector2.one; o.rectTransform.sizeDelta = Vector2.zero; return m;
        }
        /// <summary>Solid on the left, transparent on the right.</summary>
        public static Sprite Fade { get { if (fade) return fade; var t = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int x = 0; x < 64; x++) t.SetPixel(x, 0, new Color(1, 1, 1, Mathf.SmoothStep(1, 0, x / 63f))); t.Apply(); return fade = Sprite.Create(t, new Rect(0, 0, 64, 1), Vector2.one * .5f); } }

        /// <summary>The text component draws from left to right only, so Hebrew words (names that people typed) are turned around in place.</summary>
        public static string He(string s)
        {
            int i = 0; while (i < s.Length && !Rtl(s[i])) i++; if (i == s.Length) return s; var sb = new StringBuilder(s, 0, i, s.Length);
            while (i < s.Length)
            {
                if (!Rtl(s[i])) { sb.Append(s[i++]); continue; }
                int e = i; for (int j = i; j < s.Length && (Rtl(s[j]) || " -'\"".IndexOf(s[j]) >= 0); j++) if (Rtl(s[j])) e = j; for (int j = e; j >= i; j--) sb.Append(s[j]); i = e + 1;
            }
            return sb.ToString();
        }
        static bool Rtl(char c) => c >= 0x590 && c <= 0x5FF;
        public static void Put(Text t, string s) { s = He(s); if (t.text != s) t.text = s; }
        public static RectTransform Node(Transform p, string n, Vector2 anchor, Vector2 pos, Vector2 size) { var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(p, false); r.sizeDelta = size; r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; return r; }
        public static Image Box(Transform p, string n, Vector2 anchor, Vector2 pos, Vector2 size, Color c, bool rounded = true) { var m = Node(p, n, anchor, pos, size).gameObject.AddComponent<Image>(); m.color = c; m.raycastTarget = false; if (rounded) { m.sprite = Round; m.type = Image.Type.Sliced; m.pixelsPerUnitMultiplier = 1.2f; } return m; }
        public static Text Label(Transform p, string s, int size, Color c, TextAnchor a, Vector2 anchor, Vector2 pos, Vector2 box, bool heavy = false, bool shadow = false)
        {
            var t = Node(p, "Text", anchor, pos, box).gameObject.AddComponent<Text>(); t.font = heavy ? Bold : Regular; t.fontSize = size; t.color = c; t.alignment = a; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; Put(t, s);
            if (shadow) { var h = t.gameObject.AddComponent<Shadow>(); h.effectColor = new Color(0, 0, 0, .65f); h.effectDistance = new Vector2(2, -2); } return t;
        }
        public static RawImage Face(Transform p, Texture t, Vector2 anchor, Vector2 pos, float size, Color ring)
        {
            var b = Box(p, "Face", anchor, pos, new Vector2(size, size), ring); var m = Box(b.transform, "Mask", Vector2.one * .5f, Vector2.zero, Vector2.one * (size - 6), new Color(.16f, .22f, .32f)); m.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var r = Node(m.transform, "Picture", Vector2.one * .5f, Vector2.zero, Vector2.one * (size - 6)).gameObject.AddComponent<RawImage>(); r.texture = t; r.raycastTarget = false; return r;
        }
        public static Canvas Screen(string name, int order) { var g = new GameObject(name); var cv = g.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = order; var sc = g.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1600, 900); sc.matchWidthOrHeight = .5f; g.AddComponent<GraphicRaycaster>(); return cv; }
    }

    /// <summary>What a row looks like on the lobby and on the pages for choosing; Line is an ordinary list row.</summary>
    public enum Part { Line, Play, Nav, Chip, Player, Option, Done, Free }
    /// <summary>Colour of a button that has a body: it stands out from the page and goes down when it is pressed. Clear: only what is painted on it.</summary>
    public enum Skin { Clear, Dark, Red, Blue, Green, Gold, Grey, Card }

    /// <summary>One line of a menu: a button, a value that steps left and right, or both.</summary>
    public class Row
    {
        public Func<string> Name, Value; public Action<int> Step; public Action Go; public string Help = ""; public bool Strong; public Func<float> Fill; public Action Focus; public Func<bool> On; public string[] Tabs; public Func<int> Tab; public Func<Texture> Picture; public Part Part; public Func<Vector3> Follow; public Rect Place; public float Rank = -1; public int Sign = -1; public Func<float, float, Rect> At; public Skin Skin; public Action<RectTransform> Paint; public int Print = 34;
        public Row(string n, Action go, string help = "", bool strong = false) { Name = () => n; Go = go; Help = help; Strong = strong; }
        /// <summary>A choice between pages of rows, shown as a strip of tabs.</summary>
        public static Row Strip(string[] names, Func<int> at, Action<int> step) => new Row("Section", () => names[at()], step) { Tabs = names, Tab = at };
        /// <summary>A button at any place of a page. at: gets width and height of the page, y counts from the top. paint: draws what is on it; without it the name is written.</summary>
        public static Row Tile(string n, Action go, Skin skin, Func<float, float, Rect> at, Action<RectTransform> paint = null, int print = 34) => new Row(n, go) { Part = Part.Free, Skin = skin, At = at, Paint = paint, Print = print };
        /// <summary>Puts one of the drawn signs in front of the text.</summary>
        public Row With(int sign) { Sign = sign; return this; }
        /// <summary>Moves an entry of the upper line to another place there without changing its number in the list.</summary>
        public Row After(float rank) { Rank = rank; return this; }
        /// <summary>Gives the row its part on the lobby. follow: a point on the screen that the row stays above.</summary>
        public Row As(Part part, Func<Texture> picture = null, Func<Vector3> follow = null) { Part = part; Picture = picture; Follow = follow; return this; }
        public Row(string n, Func<string> v, Action<int> step, string help = "", Func<float> fill = null) { Name = () => n; Value = v; Step = step; Help = help; Fill = fill; }
    }

    /// <summary>All menu pages: a lobby around the four players, or a list on the left side with the 3D scene and an optional card on the right.
    /// Works the same with mouse, touch, keyboard and gamepad.</summary>
    public class Menu : MonoBehaviour
    {
        class Item { public Row row; public RectTransform rt, knob, top; public Image back, bar, fill, track, edge; public float room; public int size; public Image[] tabs; public Text[] tabText; public Text name, value, info; public float glow, home, press, slide, wideFill = 170; public bool finger; }
        class Hover : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, IPointerClickHandler { public Action over, down; public void OnPointerDown(PointerEventData e) => down?.Invoke(); public Action<float> click; public void OnPointerEnter(PointerEventData e) => over(); public void OnPointerClick(PointerEventData e) { RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, null, out var p); var box = ((RectTransform)transform).rect; click((p.x - box.xMin) / box.width); } }
        readonly List<Item> items = new List<Item>(); Canvas canvas; CanvasGroup group; RectTransform page, card; Image shade; Text title, sub, help, keys, brand; Action back; RectTransform exit; Text exitText; string under0 = ""; float open, held; int heldDir; Action<RectTransform> draw; bool tiled, free; bool compact; string editing; RectTransform sheet; Image low, high; float padL = 64, padR = 72; bool keyed; Vector4 shape; IList<Row> shown; Action<string> done; Image box; Text boxText, boxTitle; TouchScreenKeyboard board; Keyboard typing;
        public int Index { get; private set; } public bool IsOpen { get; private set; } public string Title { get; private set; } = ""; public Action<int> Sound; public Canvas Canvas => canvas; public bool Editing => editing != null; public int Count => items.Count;
        /// <summary>Runs every frame while the page is open. A new page starts without one.</summary>
        public Action<float> Live; public float Age { get; private set; }

        void Awake()
        {
            canvas = Ui.Screen("Menu canvas", 10); canvas.transform.SetParent(transform); group = canvas.gameObject.AddComponent<CanvasGroup>(); var top = new Vector2(0, 1);
            shade = Ui.Box(canvas.transform, "Shade", new Vector2(0, .5f), Vector2.zero, new Vector2(1180, 2000), new Color(Ui.Shade.r, Ui.Shade.g, Ui.Shade.b, .86f), false); shade.sprite = Ui.Veil; shade.type = Image.Type.Sliced; shade.pixelsPerUnitMultiplier = .14f;
            Image Dim(string n, float edge, float size, float turn) { var m = Ui.Box(canvas.transform, n, new Vector2(.5f, edge), new Vector2(0, (edge > 0 ? -.5f : .5f) * size), new Vector2(size, 5000), Ui.Shade, false); m.sprite = Ui.Fade; m.rectTransform.pivot = Vector2.one * .5f; m.rectTransform.localRotation = Quaternion.Euler(0, 0, turn); return m; }
            low = Dim("Low shade", 0, 380, 90); high = Dim("High shade", 1, 300, -90);
            page = Ui.Node(canvas.transform, "Page", top, new Vector2(64, 0), new Vector2(620, 900)); card = Ui.Node(canvas.transform, "Card", new Vector2(1, 0), new Vector2(-64, 74), new Vector2(560, 300));
            sheet = Ui.Node(page, "Sheet", top, Vector2.zero, Vector2.zero); brand = Ui.Label(page, "PADEL PRO", 22, Ui.Warm, TextAnchor.MiddleLeft, top, new Vector2(0, -44), new Vector2(600, 34), true); cursor = Ui.Box(page, "Selection", top, Vector2.zero, new Vector2(600, 50), Ui.Accent); title = Ui.Label(page, "", 62, Color.white, TextAnchor.MiddleLeft, top, new Vector2(0, -76), new Vector2(900, 78), true); sub = Ui.Label(page, "", 24, Ui.Quiet, TextAnchor.MiddleLeft, top, new Vector2(0, -154), new Vector2(900, 36));
            help = Ui.Label(canvas.transform, "", 22, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(72, 66), new Vector2(900, 34)); keys = Ui.Label(canvas.transform, "", 19, Ui.Soft, TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(72, 30), new Vector2(900, 30));
            box = Ui.Box(canvas.transform, "Edit", Vector2.one * .5f, Vector2.zero, new Vector2(720, 250), new Color(.09f, .098f, .118f, 1)); var dark = Ui.Box(box.transform, "Dark", Vector2.one * .5f, Vector2.zero, new Vector2(5000, 3000), new Color(.03f, .035f, .05f, .72f), false); dark.raycastTarget = true; var plate = Ui.Box(box.transform, "Plate", Vector2.one * .5f, Vector2.zero, Vector2.zero, new Color(.09f, .098f, .118f, 1)).rectTransform; plate.anchorMin = Vector2.zero; plate.anchorMax = Vector2.one; plate.sizeDelta = Vector2.zero; boxTitle = Ui.Label(box.transform, "", 28, Ui.Soft, TextAnchor.MiddleCenter, new Vector2(.5f, 1), new Vector2(0, -28), new Vector2(680, 40)); var line = Ui.Box(box.transform, "Line", Vector2.one * .5f, new Vector2(0, -6), new Vector2(620, 74), Ui.Row); boxLine = line.rectTransform; boxText = Ui.Label(line.transform, "", 38, Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, Vector2.zero, new Vector2(600, 60), true); boxHint = Ui.Label(box.transform, Ui.Touch ? "Confirm on the keyboard to save" : "Enter confirms, Esc cancels", 20, Ui.Faint, TextAnchor.MiddleCenter, new Vector2(.5f, 0), new Vector2(0, 22), new Vector2(680, 30)); box.gameObject.SetActive(false);
            var eb = Ui.Card(canvas.transform, "Back", new Vector2(0, 1), new Vector2(48, -24), new Vector2(220, 92)); eb.raycastTarget = true; exit = eb.rectTransform; Ui.Sign(exit, Ui.NextSign, new Vector2(0, .5f), new Vector2(72, 0), 52, Color.white).transform.localScale = new Vector3(-1, 1, 1); exitText = Ui.Label(exit, "Back", 34, Color.white, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(82, 0), new Vector2(130, 90), true);
            var eh = exit.gameObject.AddComponent<Hover>(); eh.over = () => { }; eh.click = _ => { if (Editing || back == null) return; Sound?.Invoke(3); back(); };
            Close();
        }

        const float Gap = 14, Head = 156;
        /// <summary>Free space at the left and right edge: at least a finger's width, more beside a camera hole or rounded corners. Remembers the
        /// shape of the screen, so that a page is laid out again after turning the phone or going to full screen.</summary>
        Vector4 Shape() { var r = ((RectTransform)canvas.transform).rect; var s = UnityEngine.Screen.safeArea; float k = Mathf.Max(.01f, canvas.scaleFactor); return new Vector4(r.width, r.height, s.xMin / k, (UnityEngine.Screen.width - s.xMax) / k); }
        /// <summary>Place for the tables of a page without a list: under the heading, over the whole width.</summary>
        public RectTransform Sheet => sheet; public float SheetWidth => shape.x - padL - padR;

        /// <summary>Phone page: tabs on top, finger-sized rows in one or two columns, and the main action as one wide bright button below them.</summary>
        void Finger(IList<Row> rows)
        {
            int main = -1, strip = -1; for (int k = 0; k < rows.Count; k++) if (rows[k].Tabs != null) strip = k; else if (rows[k].Strong && rows[k].Value == null) main = k;
            int n = rows.Count - (main >= 0 ? 1 : 0) - (strip >= 0 ? 1 : 0), columns = n > 3 ? 2 : 1, at = 0; float total = columns == 2 ? 940 : 720, wide = (total - (columns - 1) * Gap) / columns, top = Head + (strip >= 0 ? 98 : 0), foot = main >= 0 ? 128 : 0; int lines = (n + columns - 1) / columns;
            float step = lines > 0 ? Mathf.Min(134, (shape.y - top - foot - 24) / lines) : 0, h = step - Gap, end = lines > 0 ? top + lines * step : shape.y - 24 - 114; Bottom = end + (main >= 0 ? 114 : 0);
            for (int k = 0; k < rows.Count; k++)
            {
                var r = rows[k]; int id = k; bool big = k == main, tabs = k == strip; float x = 0, y = big ? end : Head, w = total, high = big ? 114 : 84; if (!big && !tabs) { x = (at % columns) * (wide + Gap); y = top + at / columns * step; w = wide; high = h; at++; }
                var it = new Item { row = r, home = x, finger = true }; it.back = Ui.Box(page, "Row", new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, high), Ui.Row); it.rt = it.back.rectTransform; it.back.raycastTarget = true;
                var tap = it.rt.gameObject.AddComponent<Hover>(); tap.over = () => { }; tap.down = () => it.press = 1;
                tap.click = u => { if (Editing) return; keyed = false; Select(id); if (r.Tabs != null) { int to = Mathf.Clamp((int)(u * r.Tabs.Length), 0, r.Tabs.Length - 1); if (to != r.Tab()) Step(to - r.Tab()); } else if (r.Go != null) Go(); else if (r.On != null) Step(1); else Step(u < .5f ? -1 : 1); };
                if (tabs)
                {
                    it.back.color = Color.clear; it.name = Ui.Label(it.rt, "", 10, Color.clear, TextAnchor.MiddleCenter, Vector2.one * .5f, Vector2.zero, Vector2.one); it.name.enabled = false; it.tabs = new Image[r.Tabs.Length]; it.tabText = new Text[r.Tabs.Length]; float each = total / r.Tabs.Length;
                    for (int i = 0; i < r.Tabs.Length; i++) { it.tabs[i] = Ui.Box(it.rt, "Tab", new Vector2(0, .5f), new Vector2(i * each, 0), new Vector2(each - 8, high), Ui.Row); it.tabText[i] = Ui.Label(it.tabs[i].transform, r.Tabs[i], 33, Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, Vector2.zero, new Vector2(each - 12, high), true); }
                }
                else if (r.Value == null)
                {
                    bool note = r.Help.Length > 0 && high > 88; it.name = Ui.Label(it.rt, r.Name(), big ? 44 : 34, Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, new Vector2(0, note ? 18 : 0), new Vector2(w - 30, 50), true);
                    if (note) { it.info = Ui.Label(it.rt, r.Help, 25, big ? Ui.Quiet : Ui.Soft, TextAnchor.MiddleCenter, Vector2.one * .5f, new Vector2(0, -26), new Vector2(w - 30, 34)); if (it.info.preferredWidth > w - 28) it.info.fontSize = Mathf.Max(18, (int)(25 * (w - 28) / it.info.preferredWidth)); }
                    if (r.Sign >= 0) Signed(it, w, high, big);
                }
                else if (r.On != null)
                {   // a switch: touching the row anywhere turns it over
                    it.name = Ui.Label(it.rt, r.Name(), 32, Color.white, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(28, 0), new Vector2(w - 170, 50), true); it.track = Ui.Box(it.rt, "Switch", new Vector2(1, .5f), new Vector2(-26, 0), new Vector2(104, 54), Color.white); var kn = Ui.Box(it.track.transform, "Knob", new Vector2(0, .5f), new Vector2(6, 0), new Vector2(42, 42), Color.white); kn.sprite = TouchPad.Disc; kn.type = Image.Type.Simple; it.knob = kn.rectTransform;
                }
                else
                {
                    float mid = w - 220; it.name = Ui.Label(it.rt, r.Name(), 26, Ui.Soft, TextAnchor.MiddleCenter, new Vector2(.5f, 1), new Vector2(0, -h * .10f), new Vector2(mid, h * .34f)); it.value = Ui.Label(it.rt, "", 35, Color.white, TextAnchor.MiddleCenter, new Vector2(.5f, 0), new Vector2(0, h * (r.Fill != null ? .20f : .12f)), new Vector2(mid, h * .42f), true);
                    if (r.Go == null && r.Step != null) foreach (int e in new[] { 0, 1 }) { var b = Ui.Box(it.rt, "Arrow", new Vector2(e, .5f), new Vector2(e == 0 ? 8 : -8, 0), new Vector2(96, h - 16), new Color(1, 1, 1, .08f)); if (r.Fill != null) Ui.Label(b.transform, e == 0 ? "–" : "+", 56, Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, new Vector2(0, 4), new Vector2(90, 70), true); else Ui.Sign(b.transform, Ui.NextSign, Vector2.one * .5f, Vector2.zero, 56, Color.white).transform.localScale = new Vector3(e == 0 ? -1 : 1, 1, 1); }
                    else if (r.Go != null) { float left = -80, room = w - 190; it.name.rectTransform.anchoredPosition += new Vector2(left, 0); it.value.rectTransform.anchoredPosition += new Vector2(left, 0); it.name.rectTransform.sizeDelta = new Vector2(room, it.name.rectTransform.sizeDelta.y); it.value.rectTransform.sizeDelta = new Vector2(room, it.value.rectTransform.sizeDelta.y); var b = Ui.Box(it.rt, "Edit", new Vector2(1, .5f), new Vector2(-10, 0), new Vector2(150, h - 16), new Color(1, 1, 1, .08f)); Ui.Label(b.transform, "Edit", 29, Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, Vector2.zero, new Vector2(140, 50), true); }
                    if (r.Fill != null) { it.wideFill = mid - 60; var bg = Ui.Box(it.rt, "Track", new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(it.wideFill, 10), new Color(1, 1, 1, .16f)); it.fill = Ui.Box(bg.transform, "Fill", new Vector2(0, .5f), Vector2.zero, new Vector2(it.wideFill, 10), Ui.Accent); }
                }
                items.Add(it);
            }
            int print = 25; foreach (var i in items) if (i.info && i.row.Sign >= 0) print = Mathf.Min(print, i.info.fontSize); foreach (var i in items) if (i.info && i.row.Sign >= 0) i.info.fontSize = print;      // all explanations in the same size
        }

        /// <summary>A sign in front, the name and the explanation in line behind it.</summary>
        static void Signed(Item it, float w, float high, bool big)
        {
            float s = Mathf.Min(high * .74f, 84), x = big ? 30 : 20, from = x + s + 18, room = w - from - 16; Ui.Sign(it.rt, it.row.Sign, new Vector2(0, .5f), new Vector2(x, 0), s, Color.white); it.name.alignment = TextAnchor.MiddleLeft; Left(it.name); Shrink(it.name, it.name.fontSize, room); if (!it.info) return; it.info.alignment = TextAnchor.MiddleLeft; Left(it.info); it.info.fontSize = 25; Shrink(it.info, 25, room);
            void Left(Text t) { var r = t.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, .5f); r.anchoredPosition = new Vector2(from, r.anchoredPosition.y); r.sizeDelta = new Vector2(room, r.sizeDelta.y); }
        }

        /// <summary>Shows a page. dim: 0 keeps the 3D picture bright, 1 darkens all of it (pause).</summary>
        public void Open(string name, string under, IList<Row> rows, Action onBack, int start = 0, Action<RectTransform> left = null)
        {
            if (editing != null) EndEdit(false); draw = left; shown = rows; Canvas.ForceUpdateCanvases(); shape = Shape(); tiled = rows.Count > 0 && rows[0].Part != Part.Line; free = tiled && rows[0].Part == Part.Free; Live = null; Age = 0; title.enabled = sub.enabled = !free; cursorSet = false; cursor.gameObject.SetActive(!Ui.Touch);
            bool fresh = name != Title || !IsOpen; Title = name; under0 = under; IsOpen = true; canvas.gameObject.SetActive(true); back = onBack; Ui.Put(title, name); Ui.Put(sub, under); foreach (var i in items) Destroy(i.rt.gameObject); items.Clear(); for (int i = card.childCount - 1; i >= 0; i--) Destroy(card.GetChild(i).gameObject); for (int i = sheet.childCount - 1; i >= 0; i--) Destroy(sheet.GetChild(i).gameObject);
            float h = Mathf.Min(66, (shape.y - 325) / rows.Count), y = -218;      // on a very wide screen there is less height for the list
            compact = h < 60;
            bool two = Ui.Touch; bool away = two && !tiled && onBack != null; exit.gameObject.SetActive(away); help.gameObject.SetActive(!two && !tiled); keys.gameObject.SetActive(!tiled); brand.gameObject.SetActive(!two && !tiled); shade.enabled = !tiled; low.enabled = high.enabled = tiled && !free; brand.enabled = true; page.sizeDelta = new Vector2(620, 900); 
            padL = two ? Mathf.Max(48, shape.z + 16) : 64; padR = two ? Mathf.Max(48, shape.w + 16) : 64; float beside = away ? 252 : 0; title.fontSize = two ? 56 : 62; title.rectTransform.anchoredPosition = new Vector2(beside, two ? -24 : -76); sub.fontSize = two ? 28 : 24; sub.rectTransform.anchoredPosition = new Vector2(beside, two ? -100 : -154); exit.anchoredPosition = new Vector2(padL, -24); int tiles = 0; foreach (var r in rows) if (r.Tabs == null && !(r.Strong && r.Value == null) && !(two && r.Go != null && r.Name() == "Back")) tiles++; shade.rectTransform.sizeDelta = new Vector2(padL + (two ? tiles > 3 ? 940 : 720 : 600) + 24 + 428, 2000);
            if (free) { left?.Invoke(sheet); Freely(rows); }
            else if (tiled) Lobby(rows);
            else if (two) { if (onBack != null && rows.Count > 0 && rows[rows.Count - 1].Name() == "Back") { var less = new List<Row>(rows); less.RemoveAt(less.Count - 1); rows = less; } Finger(rows); }
            else foreach (var r in rows)
            {
                var it = new Item { row = r }; it.back = Ui.Box(page, "Row", new Vector2(0, 1), new Vector2(0, y), new Vector2(600, h - 9), Ui.Row); it.rt = it.back.rectTransform; it.back.raycastTarget = true; it.bar = Ui.Box(it.rt, "Bar", new Vector2(0, .5f), new Vector2(9, 0), new Vector2(5, h - 31), Ui.Accent);
                it.name = Ui.Label(it.rt, r.Name(), compact ? 24 : 27, Color.white, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(r.Sign >= 0 ? 84 : 30, 0), new Vector2(420, h - 9), true); if (r.Sign >= 0) Ui.Sign(it.rt, r.Sign, new Vector2(0, .5f), new Vector2(26, 0), Mathf.Min(46, h - 14), Color.white);
                if (r.Value != null) { if (r.Fill != null) { var bg = Ui.Box(it.rt, "Track", new Vector2(1, .5f), new Vector2(-82, 0), new Vector2(170, 8), new Color(1, 1, 1, .16f)); it.fill = Ui.Box(bg.transform, "Fill", new Vector2(0, .5f), Vector2.zero, new Vector2(170, 8), Ui.Accent); } if (r.Tabs != null) Strip(it, h - 9); else { it.value = Ui.Label(it.rt, "", compact ? 22 : 25, Color.white, TextAnchor.MiddleCenter, new Vector2(1, .5f), new Vector2(r.Fill != null ? -6 : -14, 0), new Vector2(r.Fill != null ? 70 : 280, h - 9)); if (r.On != null) { it.value.enabled = false; it.track = Ui.Box(it.rt, "Switch", new Vector2(1, .5f), new Vector2(-120, 0), new Vector2(64, 32), Color.white); var kn = Ui.Box(it.track.transform, "Knob", new Vector2(0, .5f), new Vector2(4, 0), new Vector2(24, 24), Color.white); kn.sprite = TouchPad.Disc; kn.type = Image.Type.Simple; it.knob = kn.rectTransform; } else if (r.Step != null && r.Go == null && r.Fill == null) foreach (int e in new[] { 0, 1 }) Ui.Sign(it.rt, Ui.NextSign, new Vector2(1, .5f), new Vector2(e == 0 ? -290 : -18, 0), 26, Ui.Warm).transform.localScale = new Vector3(e == 0 ? -1 : 1, 1, 1); } }
                var hov = it.rt.gameObject.AddComponent<Hover>(); int k = items.Count; hov.over = () => { if (Index != k && (Time.unscaledTime - mouseMoved < .15f || Application.isMobilePlatform)) { Select(k); Sound?.Invoke(0); } }; hov.click = u => { if (Editing) return; Select(k); if (r.Tabs != null) { int to = Mathf.Clamp((int)(u * r.Tabs.Length), 0, r.Tabs.Length - 1); if (to != r.Tab()) Step(to - r.Tab()); } else if (r.On != null) Step(1); else if (r.Step != null && (r.Go == null || u > .5f)) Step(u > .5f && u < .745f ? -1 : 1); else Go(); };
                items.Add(it); y -= h;
            }
            Index = -1; if (rows.Count > 0) Select(Mathf.Clamp(start, 0, rows.Count - 1)); if (left != null && !free) left(card); for (int i = 0; i < items.Count; i++) if (fresh && !two) items[i].slide = 1 + i * .16f; if (fresh) open = 0; Refresh(); Ui.Put(keys, two ? "" : onBack == null ? (items.Exists(q => q.row.Step != null) ? "Arrows to choose and change   |   Enter to confirm" : "Arrows to choose   |   Enter to confirm") : "Arrows to choose and change   |   Enter to confirm   |   Esc to go back");
        }
        /// <summary>Screen position inside a row (0 left, 1 right), or of the back button for row -1; for the automatic check.</summary>
        public Vector2 Where(int row, float u = .5f) { var r = row < 0 ? exit : items[row].rt; return r.TransformPoint(new Vector3((u - r.pivot.x) * r.rect.width, (.5f - r.pivot.y) * r.rect.height)); }
        /// <summary>Changes only the line under the heading.</summary>
        public void Under(string s) { under0 = s; Ui.Put(sub, s); }
        public void Close() { if (editing != null) EndEdit(false); IsOpen = false; canvas.gameObject.SetActive(false); Title = ""; }
        public void Refresh() { foreach (var i in items) { Ui.Put(i.name, i.row.Name()); if (i.room > 0) { Ui.Put(i.value, i.row.Value()); Shrink(i.value, i.size, i.room); continue; } if (i.value) { Ui.Put(i.value, Fit(i)); if (!i.finger && i.row.Step != null && i.row.Fill == null) Shrink(i.value, compact ? 22 : 25, 216); } if (i.fill) i.fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(8, i.wideFill * i.row.Fill()), i.finger ? 10 : 8); if (i.tabs != null) for (int t = 0; t < i.tabs.Length; t++) { bool on = t == i.row.Tab(); i.tabs[t].color = on ? Ui.Accent : Ui.Row; i.tabText[t].color = on ? Color.white : Ui.Soft; } } }
        static string Fit(Item i) { var s = i.row.Value(); if (i.finger) i.value.fontSize = s.Length > 14 ? 25 : 35; return s; }
        float mouseMoved = -9;
        Image cursor; bool cursorSet; Vector2 cursorAt, cursorSize;
        /// <summary>Tabs side by side inside one row.</summary>
        void Strip(Item it, float h)
        {
            var n = it.row.Tabs; it.name.enabled = false; it.back.color = Color.clear; it.tabs = new Image[n.Length]; it.tabText = new Text[n.Length]; float w = 600f / n.Length;
            for (int i = 0; i < n.Length; i++) { it.tabs[i] = Ui.Box(it.rt, "Tab", new Vector2(0, .5f), new Vector2(i * w, 0), new Vector2(w - 8, h), Ui.Row); it.tabText[i] = Ui.Label(it.tabs[i].transform, n[i], 25, Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, Vector2.zero, new Vector2(w - 12, h), true); }
        }
        /// <summary>Makes the print smaller until a text fits.</summary>
        static void Shrink(Text t, int size, float room) { t.fontSize = size; if (t.preferredWidth > room) t.fontSize = Mathf.Max(16, (int)(size * room / t.preferredWidth)); }
        /// <summary>Height of the free strip of the lobby between the names and the buttons, measured from the bottom, for the camera.</summary>
        public const float LobbyLow = 178, LobbyHigh = 178; /// <summary>Where the list of a phone page ends, measured from the top.</summary>
        public float Bottom { get; private set; } public float High => ((RectTransform)canvas.transform).rect.height;

        /// <summary>The main page: other pages along the top, a name over each player, the match settings and the play button at the bottom.
        /// With options in the list: a panel over the lower part of the lobby where one of them is chosen.</summary>
        void Lobby(IList<Row> rows)
        {
            float W = SheetWidth, H = shape.y; int options = 0, tabs = 0, chip = 0, option = 0; float print = 0, lead = 0; foreach (var r in rows) { if (r.Part == Part.Option) options++; if (r.Part == Part.Nav) { tabs++; title.fontSize = 29; title.font = Ui.Bold; title.text = r.Name(); print += title.preferredWidth; if (r.Strong) lead = title.preferredWidth; } } int navSize = Mathf.Clamp((int)(29 * (SheetWidth - 262 - 16 * tabs) / Mathf.Max(1, print)), 20, 29); print *= navSize / 29f; lead *= navSize / 29f;
            var line = new List<int>(); for (int k = 0; k < rows.Count; k++) if (rows[k].Part == Part.Nav && !rows[k].Strong) line.Add(k); float Rank(int k) => rows[k].Rank >= 0 ? rows[k].Rank : k; line.Sort((a, b) => Rank(a).CompareTo(Rank(b))); var spot = new Dictionary<int, float>(); title.fontSize = navSize; float way = 0; foreach (int k in line) { title.text = rows[k].Name(); spot[k] = way; way += title.preferredWidth; } Ui.Put(title, Title);
            float panel = H * .40f, gap = 18, playW = Mathf.Clamp(W * .29f, 340, 560), chipW = W - playW - 5 * 16, x = 0; float[] share = { .15f, .235f, .19f, .175f, .25f };
            title.fontSize = options > 0 ? 44 : 42; title.rectTransform.anchoredPosition = new Vector2(0, options > 0 ? -panel - 14 : -10); sub.fontSize = 22; sub.rectTransform.anchoredPosition = new Vector2(2, -72);
            if (options > 0) { var p = Ui.Box(sheet, "Panel", new Vector2(0, 1), new Vector2(-padL - 200, -panel), new Vector2(shape.x + 400, H - panel + 80), new Color(Ui.Panel.r, Ui.Panel.g, Ui.Panel.b, 1)); p.pixelsPerUnitMultiplier = .6f; p.raycastTarget = true; }
            else Ui.Label(sheet, "VS", 84, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(shape.x * .5f - padL - 100, -H * .47f + 50), new Vector2(200, 100), true, true);
            float air = tabs > 0 ? Mathf.Clamp((W - 262 - print) / tabs, 12, 44) : 0, nav = W - print - air * tabs + air * .5f, begin = nav; if (lead > 0) nav += lead + air;
            int print1 = 32, seen = 0; title.fontSize = 32; foreach (var r in rows) if (r.Part == Part.Chip) { title.text = r.Value(); print1 = Mathf.Min(print1, Mathf.Max(18, (int)(32 * (chipW * share[seen++ % 5] - 40) / Mathf.Max(1, title.preferredWidth)))); } Ui.Put(title, Title); title.fontSize = options > 0 ? 44 : 42;      // all settings in the same size
            for (int k = 0; k < rows.Count; k++)
            {
                var r = rows[k]; int id = k; var it = new Item { row = r }; Rect q = default; var at = r.Part;
                if (at == Part.Play) q = new Rect(W - playW, H - 164, playW, 138); else if (at == Part.Chip) { float w = chipW * share[chip++ % 5]; q = new Rect(x, H - 154, w, 118); x += w + 16; } else if (at == Part.Player) q = new Rect(0, 0, 230, 74); else if (at == Part.Done) q = new Rect(W - 190, panel + 16, 190, 76); else if (at == Part.Option) { float w = (W - (options - 1) * gap) / options; q = new Rect(option++ * (w + gap), panel + 108, w, H - panel - 108 - 30); }
                it.back = Ui.Box(page, "Tile", new Vector2(0, 1), Vector2.zero, q.size, Color.clear); it.rt = it.back.rectTransform; it.back.raycastTarget = true; var mid = Vector2.one * .5f; float room = q.width - 40;
                if (at == Part.Play || at == Part.Done) { bool go = at == Part.Play; it.name = Ui.Label(it.rt, r.Name(), go ? 70 : 34, Color.white, TextAnchor.MiddleCenter, mid, new Vector2(go ? 50 : 0, 0), q.size, true); if (go) Ui.Sign(it.rt, Ui.RacketSign, mid, new Vector2(50 - it.name.preferredWidth * .5f - 62, 0), 104, Color.white).transform.localRotation = Quaternion.Euler(0, 0, 28); }
                else if (at == Part.Nav)
                {
                    it.name = Ui.Label(it.rt, r.Name(), navSize, Color.white, TextAnchor.MiddleCenter, mid, Vector2.zero, new Vector2(100, 60), true, true); float w = it.name.preferredWidth + air; q = new Rect(r.Strong ? begin : nav + spot[k] + air * line.IndexOf(k), 4, w, 84); it.rt.sizeDelta = q.size; it.name.rectTransform.sizeDelta = q.size;
                }
                else if (at == Part.Chip)
                {
                    it.name = Ui.Label(it.rt, r.Name(), 24, Ui.Soft, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(22, -14), new Vector2(room, 36)); it.value = Ui.Label(it.rt, "", 32, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(22, 18), new Vector2(room, 46), true); it.room = room; it.size = print1; Shrink(it.name, 24, room - 22); Ui.Sign(it.rt, Ui.NextSign, Vector2.one, new Vector2(-12, -19), 26, Ui.Soft);
                }
                else if (at == Part.Player)
                {   // the plate over the head; the body below it answers as well
                    it.name = Ui.Label(it.rt, r.Name(), 28, r.Strong ? Ui.Warm : Ui.Rival, TextAnchor.MiddleCenter, new Vector2(.5f, 1), new Vector2(0, -4), new Vector2(240, 38), true); Shrink(it.name, 28, 226); it.info = Ui.Label(it.rt, r.Help, 21, Ui.Soft, TextAnchor.MiddleCenter, new Vector2(.5f, 0), new Vector2(0, 5), new Vector2(240, 28)); q.width = Mathf.Clamp(Mathf.Max(it.name.preferredWidth, it.info.preferredWidth) + 44, 150, 256); it.rt.sizeDelta = q.size;
                    var body = Ui.Box(it.rt, "Body", new Vector2(.5f, 1), new Vector2(0, -q.height), new Vector2(190, Mathf.Max(100, H - LobbyLow - LobbyHigh)), Color.clear, false); body.raycastTarget = true;
                }
                else
                {   // an option: a picture of a place, a face with a name beside it, or a word with an explanation
                    var inner = Ui.Box(it.rt, "Inner", mid, Vector2.zero, q.size - Vector2.one * 14, Ui.Row); inner.color = new Color(Ui.Row.r, Ui.Row.g, Ui.Row.b, 1); inner.gameObject.AddComponent<Mask>().showMaskGraphic = true; var size = inner.rectTransform.sizeDelta; var tex = r.Picture?.Invoke(); bool face = tex && tex.width == tex.height;
                    if (tex)
                    {
                        bool above = face && size.y > size.x * .85f; var box = above ? new Vector2(size.x, size.y - 84) : face ? new Vector2(Mathf.Min(size.y, size.x * .56f), size.y) : size; var p = Ui.Node(inner.transform, "Picture", new Vector2(0, 1), Vector2.zero, box).gameObject.AddComponent<RawImage>(); p.texture = tex; p.raycastTarget = false; float want = box.x / box.y, has = tex.width / (float)tex.height; p.uvRect = want > has ? new Rect(0, (1 - has / want) * .5f, 1, has / want) : new Rect((1 - want / has) * .5f, 0, want / has, 1);
                        if (above) { it.name = Ui.Label(inner.transform, r.Name(), 32, Color.white, TextAnchor.MiddleCenter, new Vector2(.5f, 0), new Vector2(0, 17), new Vector2(size.x - 24, 50), true); Shrink(it.name, 32, size.x - 28); }
                        else if (face) { it.name = Ui.Label(inner.transform, r.Name(), 32, Color.white, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(box.x + 18, 0), new Vector2(size.x - box.x - 30, 50), true); Shrink(it.name, 32, size.x - box.x - 32); }
                        else { var strip = Ui.Box(inner.transform, "Strip", new Vector2(.5f, 0), Vector2.zero, new Vector2(size.x, 74), new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, .86f), false); it.name = Ui.Label(strip.transform, r.Name(), 34, Color.white, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(22, 0), new Vector2(size.x - 40, 50), true); }
                    }
                    else { bool note = r.Help.Length > 0; it.name = Ui.Label(inner.transform, r.Name(), 44, Color.white, TextAnchor.MiddleCenter, mid, new Vector2(0, note ? 26 : 0), new Vector2(size.x - 30, 60), true); Shrink(it.name, 44, size.x - 40); if (note) { it.info = Ui.Label(inner.transform, r.Help, 25, Ui.Soft, TextAnchor.UpperCenter, mid, new Vector2(0, -56), new Vector2(size.x - 50, 90)); it.info.horizontalOverflow = HorizontalWrapMode.Wrap; } }
                }
                if (at != Part.Option) it.edge = Ui.Box(it.rt, "Edge", new Vector2(.5f, 0), new Vector2(0, at == Part.Nav ? 10 : 0), new Vector2(q.width - 28, 5), Color.clear, false);
                r.Place = q; it.rt.anchoredPosition = new Vector2(q.x, -q.y); it.back.color = Dress(it, 0);
                var hov = it.rt.gameObject.AddComponent<Hover>(); hov.over = () => { if (Index != id && Time.unscaledTime - mouseMoved < .15f) { Select(id); Sound?.Invoke(0); } }; hov.down = () => it.press = 1; hov.click = _ => { if (Editing) return; keyed = false; Select(id); Go(); }; items.Add(it);
            }
        }
        static readonly Color[] skins = { Color.clear, Hex(0x1c222b), Hex(0xe63225), Hex(0x1f6fe0), Hex(0x27a84a), Hex(0xffc83a), Hex(0x39414d), Hex(0x1c222b) }, bodies = { Color.clear, Hex(0x06080a), Hex(0x9c1a11), Hex(0x12458f), Hex(0x146b2c), Hex(0xb87a08), Hex(0x1b2027), Hex(0x06080a) };
        public static Color Hex(int v) => new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f); public static Color Of(Skin s) => skins[(int)s]; public const float Body = 7;
        /// <summary>A page whose buttons lie anywhere.</summary>
        void Freely(IList<Row> rows)
        {
            for (int k = 0; k < rows.Count; k++)
            {
                var r = rows[k]; int id = k; var q = r.Place = r.At(SheetWidth, shape.y); var it = new Item { row = r }; var root = Ui.Box(page, "Tile", new Vector2(0, 1), new Vector2(q.x, -q.y), q.size, Color.clear, false); root.raycastTarget = true; it.rt = root.rectTransform; float soft = Mathf.Min(q.width, q.height) > 160 ? .72f : .95f;
                if (r.Skin != Skin.Clear) Ui.Box(it.rt, "Body", new Vector2(0, 1), new Vector2(0, -Body), q.size, bodies[(int)r.Skin]).pixelsPerUnitMultiplier = soft; it.back = Ui.Box(it.rt, "Front", new Vector2(0, 1), Vector2.zero, q.size, skins[(int)r.Skin]); it.back.pixelsPerUnitMultiplier = soft; it.top = it.back.rectTransform;
                it.name = Ui.Label(it.top, r.Name(), r.Print, r.Skin == Skin.Gold ? Hex(0x3a2400) : r.Skin == Skin.Grey ? Ui.Soft : Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, Vector2.zero, q.size, true); if (r.Paint != null) { it.name.enabled = false; r.Paint(it.top); } else Shrink(it.name, r.Print, q.width - 24);
                it.edge = Ui.Box(it.top, "Edge", Vector2.one * .5f, Vector2.zero, q.size + Vector2.one * 10, Color.clear); it.edge.sprite = Ui.Outline; it.edge.fillCenter = false; it.edge.pixelsPerUnitMultiplier = soft * .62f;
                var hov = it.rt.gameObject.AddComponent<Hover>(); hov.over = () => { if (Index != id && Time.unscaledTime - mouseMoved < .15f) { Select(id); Sound?.Invoke(0); } }; hov.down = () => it.press = 1; hov.click = u => { if (Editing) return; keyed = false; Select(id); if (r.Go == null && r.Step != null) Step(u < .5f ? -1 : 1); else Go(); }; items.Add(it);
            }
        }
        /// <summary>Moves a button sideways from its place, for cards that slide in.</summary>
        public void Nudge(int k, float dx) { if (k < 0 || k >= items.Count) return; var q = items[k].row.Place; items[k].rt.anchoredPosition = new Vector2(q.x + dx, -q.y); }
        /// <summary>Gives a written button another name.</summary>
        public void Rename(int k, string n) { items[k].row.Name = () => n; Ui.Put(items[k].name, n); }
        /// <summary>Puts the same page together again, for example when a finger takes over from the mouse.</summary>
        public void Again() { var live = Live; Open(Title, under0, shown, back, Mathf.Max(0, Index), draw); Live = live; }
        /// <summary>The front of a button of a free page, for things that move on it.</summary>
        public RectTransform Front(int k) => items[k].top;
        /// <summary>Colour of a lobby button; g: how strongly it is selected.</summary>
        static Color Dress(Item t, float g)
        {
            var p = t.row.Part; if (p == Part.Play || p == Part.Done) return Color.Lerp(Ui.Accent, Ui.Bright, g * .7f); if (p == Part.Option) return t.row.On() ? Ui.Accent : Color.Lerp(Color.clear, Ui.Soft, g); if (p == Part.Nav) return Color.clear; return Color.Lerp(Ui.Panel, Ui.Lit, g);
        }
        /// <summary>Movement and colours of the lobby.</summary>
        void Lively(Item t, float g)
        {
            var r = t.row; float mark = Mathf.Max(g, t.press * .6f);
            if (free) { var c = skins[(int)r.Skin]; if (r.Skin != Skin.Clear) t.back.color = Color.Lerp(c, Color.white, (r.Skin == Skin.Dark || r.Skin == Skin.Card ? .10f : .14f) * g); t.top.anchoredPosition = new Vector2(0, r.Skin == Skin.Clear ? 0 : -Body * .8f * Mathf.Min(1, t.press * 1.5f)); t.edge.color = new Color(1, 1, 1, g); return; }
            t.back.color = Dress(t, mark); bool red = r.Part == Part.Play || r.Part == Part.Done; if (t.edge) t.edge.color = red ? new Color(1, 1, 1, g) : new Color(Ui.Bright.r, Ui.Bright.g, Ui.Bright.b, r.Part == Part.Nav && r.Strong ? 1 : g); if (r.Part == Part.Nav) t.name.color = Color.Lerp(Color.white, Ui.Warm, mark); t.rt.localScale = Vector3.one * (1 - .035f * t.press);
            if (r.Follow != null) { var s = r.Follow() / Mathf.Max(.01f, canvas.scaleFactor); var q = r.Place; q.x = s.x - padL - q.width * .5f; q.y = Mathf.Max(sub.text.Length > 0 && q.x < sub.preferredWidth + 20 ? 112 : 90, shape.y - s.y - q.height); r.Place = q; t.rt.anchoredPosition = new Vector2(q.x, -q.y); }
        }
        /// <summary>The tile that lies in a direction, or -1. x to the right, y up.</summary>
        public int Beside(int from, int x, int y)
        {
            if (!tiled) return y == 0 ? -1 : (from - y + items.Count) % items.Count; Vector2 C(int i) { var q = items[i].row.Place; return new Vector2(q.x + q.width * .5f, -q.y - q.height * .5f); } var a = items[from].row.Place; var c = C(from); int best = -1; float score = 1e9f;
            for (int i = 0; i < items.Count; i++)
            {
                if (i == from) continue; var q = items[i].row.Place; var d = C(i) - c; float along, side; if (x != 0) { bool level = q.y < a.y + a.height && a.y < q.y + q.height; if (!level) continue; along = d.x * x; side = Mathf.Abs(d.y); } else { along = d.y * y; bool beyond = y > 0 ? q.y + q.height <= a.y : q.y >= a.y + a.height; if (!beyond) continue; side = Mathf.Max(0, Mathf.Abs(d.x) - (a.width + q.width) * .5f + 1) + Mathf.Abs(d.x) * .15f; }
                if (along <= 0) continue; float s = along + side * 2; if (s < score) { score = s; best = i; }
            }
            return best;
        }
        void Select(int k) { if (k == Index) return; Index = k; Ui.Put(help, items[k].row.Help); items[k].row.Focus?.Invoke(); }
        void Step(int d) { var it = items[Index]; if (it.row.Step == null) return; it.press = 1; it.row.Step(d); Sound?.Invoke(1); if (!items.Contains(it)) return; Refresh(); if (draw != null && !free) { for (int i = card.childCount - 1; i >= 0; i--) Destroy(card.GetChild(i).gameObject); for (int i = sheet.childCount - 1; i >= 0; i--) Destroy(sheet.GetChild(i).gameObject); draw(card); } }
        void Go() { var r = items[Index].row; if (r.Go != null) { Sound?.Invoke(2); r.Go(); } else if (r.Step != null) Step(1); }

        /// <summary>Asks for a short text, for example a player's name.</summary>
        public void Edit(string what, string text, Action<string> ok, bool code = false)
        {
            editing = text; done = ok; digits = code; Ui.Put(boxTitle, what); box.gameObject.SetActive(true); box.transform.SetAsLastSibling(); if (code && Ui.Touch) Pad(true); else if (Application.isMobilePlatform) board = TouchScreenKeyboard.Open(text, code ? TouchScreenKeyboardType.NumberPad : TouchScreenKeyboardType.Default, false, false); else if (Keyboard.current != null) { typing = Keyboard.current; typing.onTextInput += Typed; }
        }
        /// <summary>Own keys for the code: large, always there, and the same on every phone.</summary>
        void Pad(bool on)
        {
            box.rectTransform.sizeDelta = new Vector2(on ? 880 : 720, on ? 660 : 250); boxTitle.rectTransform.anchoredPosition = new Vector2(0, on ? -22 : -28); boxLine.anchoredPosition = new Vector2(0, on ? 225 : -6); boxHint.enabled = !on; if (pad) Destroy(pad.gameObject); if (!on) return; pad = Ui.Node(box.transform, "Pad", new Vector2(0, 1), new Vector2(30, -170), new Vector2(820, 470));
            void Key(string s, int x, int y, int w, int h, Action go) { bool main = s == "Join"; var k = Ui.Box(pad, "Key", new Vector2(0, 1), new Vector2(x * 208, -y * 117), new Vector2(w * 208 - 12, h * 117 - 11), main ? Ui.Accent : Ui.Row); k.raycastTarget = true; Ui.Label(k.transform, s, s.Length > 1 ? 34 : 46, Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, Vector2.zero, new Vector2(w * 208 - 20, 70), true); var v = k.gameObject.AddComponent<Hover>(); float t = 0; v.down = () => { t = Time.unscaledTime; k.transform.localScale = Vector3.one * .95f; }; v.over = () => { }; v.click = _ => { k.transform.localScale = Vector3.one; Sound?.Invoke(0); go(); }; }
            for (int i = 0; i < 9; i++) { char c = (char)('1' + i); Key(c.ToString(), i % 3, i / 3, 1, 1, () => Typed(c)); } Key("0", 0, 3, 3, 1, () => Typed('0')); Key("Delete", 3, 0, 1, 1, () => { if (editing.Length > 0) editing = editing.Substring(0, editing.Length - 1); }); Key("Cancel", 3, 1, 1, 1, () => EndEdit(false)); Key("Join", 3, 2, 1, 2, () => { if (editing.Length == 8) EndEdit(true); });
        }
        RectTransform pad, boxLine; Text boxHint; bool digits; void Typed(char c) { if (editing != null && !char.IsControl(c) && (digits ? c >= '0' && c <= '9' && editing.Length < 8 : editing.Length < 12)) editing += c; }
        void EndEdit(bool keep) { if (typing != null) typing.onTextInput -= Typed; typing = null; var s = editing; editing = null; board = null; if (pad) Pad(false); box.gameObject.SetActive(false); if (keep) done(s); Refresh(); }

        /// <summary>Navigation for this frame: x and y are -1, 0 or 1 while held; ok and no are presses.</summary>
        public void Drive(int x, int y, bool ok, bool no, float dt)
        {
            if (!IsOpen) return;
            if (editing != null)
            {
                if (board != null) { editing = board.text; if (board.status != TouchScreenKeyboard.Status.Visible) { EndEdit(board.status == TouchScreenKeyboard.Status.Done); return; } }
                var k = Keyboard.current; if (k != null) { if (k.backspaceKey.wasPressedThisFrame && editing.Length > 0) editing = editing.Substring(0, editing.Length - 1); if (k.vKey.wasPressedThisFrame && (k.ctrlKey.isPressed || k.leftMetaKey.isPressed || k.rightMetaKey.isPressed)) foreach (char c in GUIUtility.systemCopyBuffer ?? "") Typed(c); if ((k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) && (!digits || editing.Length == 8)) { EndEdit(true); return; } if (k.escapeKey.wasPressedThisFrame) { EndEdit(false); return; } }
                Ui.Put(boxText, (digits ? Link.Pretty(editing) : editing) + (Mathf.Repeat(Time.unscaledTime, 1) < .5f ? "|" : " ")); return;
            }
            int dir = y != 0 ? y : x != 0 ? x * 10 : 0; bool fire = dir != 0 && dir != heldDir; if (dir == heldDir && dir != 0) { held += dt; if (held > .42f) { held -= .11f; fire = true; } } else held = 0; heldDir = dir;
            if (fire) keyed = true; if (fire && items.Count > 0) { if (tiled && !(free && y == 0 && items[Index].row.Step != null)) { int to = Beside(Index, y != 0 ? 0 : x, y); if (to >= 0) { Select(to); Sound?.Invoke(0); } } else if (tiled) Step(x); else if (y != 0) { Select((Index - y + items.Count) % items.Count); Sound?.Invoke(0); } else if (items[Index].row.Step != null) Step(x); }
            if (ok && items.Count > 0) Go(); else if (no && back != null) { Sound?.Invoke(3); back(); }
        }
        void Update()
        {
            if (!IsOpen) return; if ((Ui.Touch || tiled) && editing == null && (Shape() - shape).sqrMagnitude > 4) Again(); float dt = Time.unscaledDeltaTime; Age += dt; Live?.Invoke(dt); if (!IsOpen) return; open = Mathf.MoveTowards(open, 1, dt * 4.5f); float e = 1 - Mathf.Pow(1 - open, 3); group.alpha = e; page.anchoredPosition = new Vector2(padL - 60 * (1 - e), 0); card.anchoredPosition = new Vector2(-padR + 60 * (1 - e), Ui.Touch ? 28 : 74);
            var ms = Mouse.current; if (ms != null && ms.delta.ReadValue().sqrMagnitude > 1) mouseMoved = Time.unscaledTime;      // a resting pointer must not steal the selection from the keys
            for (int i = 0; i < items.Count; i++)
            {
                var t = items[i]; bool on = i == Index && (!Ui.Touch || keyed); t.glow = Mathf.MoveTowards(t.glow, on ? 1 : 0, dt * 8); t.press = Mathf.MoveTowards(t.press, 0, dt * 6); t.slide = Mathf.MoveTowards(t.slide, 0, dt * 5.5f); float g = Mathf.SmoothStep(0, 1, t.glow), late = Mathf.Clamp01(t.slide); late *= late; var p = t.rt.anchoredPosition; bool value = t.row.Value != null;
                if (Ui.Touch && !tiled) t.rt.localScale = Vector3.one * (1 - .035f * t.press);      // answers the finger at once; nothing stays marked afterwards
                if (t.finger)
                {
                    bool main = t.row.Strong && !value; if (t.tabs == null) t.back.color = Color.Lerp(main ? Ui.Accent : Ui.Row, main ? Ui.Bright : Ui.Lit, Mathf.Max(g, t.press * .6f)); p.x = t.home; t.rt.anchoredPosition = p;
                    if (t.track) { bool yes = t.row.On(); float q = 1 - Mathf.Exp(-16 * dt); t.track.color = Color.Lerp(t.track.color, yes ? Ui.Accent : Ui.Off, q); var kp = t.knob.anchoredPosition; kp.x = Mathf.Lerp(kp.x, yes ? 56 : 6, q); t.knob.anchoredPosition = kp; t.knob.GetComponent<Image>().color = Color.white; } continue;
                }
                if (tiled) { Lively(t, g); continue; }
                // lists: one highlight slides from row to row
                if (t.tabs == null) t.back.color = t.row.Strong ? Color.Lerp(new Color(.40f, .10f, .08f, .96f), Color.clear, g) : Color.Lerp(Ui.Row, Color.clear, g); t.name.color = Color.white; t.bar.color = new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, value && t.tabs == null ? g : 0); p.x = -90 * late; t.rt.anchoredPosition = p;
                if (t.value && t.value.enabled) t.value.transform.localScale = Vector3.one * (1 + .10f * t.press);
                if (t.track) { bool yes = t.row.On(); t.track.color = Color.Lerp(t.track.color, yes ? Ui.Accent : Ui.Off, 1 - Mathf.Exp(-16 * dt)); var kp = t.knob.anchoredPosition; kp.x = Mathf.Lerp(kp.x, yes ? 36 : 4, 1 - Mathf.Exp(-18 * dt)); t.knob.anchoredPosition = kp; t.knob.GetComponent<Image>().color = Color.white; }
            }
            if (cursor.gameObject.activeSelf)
            {
                bool show = !tiled && Index >= 0 && Index < items.Count && items[Index].tabs == null; if (!show) { cursor.color = Color.clear; cursorSet = false; return; }
                var it = items[Index]; var at = it.rt.anchoredPosition; var size = it.rt.sizeDelta + new Vector2(14, 0); if (!cursorSet) { cursorSet = true; cursorAt = at; cursorSize = size; } float k = 1 - Mathf.Exp(-24 * dt); cursorAt = Vector2.Lerp(cursorAt, at - new Vector2(7, 0), k); cursorSize = Vector2.Lerp(cursorSize, size, k); cursor.rectTransform.anchoredPosition = cursorAt; cursor.rectTransform.sizeDelta = cursorSize; cursor.color = Color.Lerp(cursor.color, it.row.Value != null ? Ui.Lit : Ui.Accent, k);
            }
        }
    }
}
