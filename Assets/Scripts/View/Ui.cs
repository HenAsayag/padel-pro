using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Padel
{
    /// <summary>Shared look of all screens: fonts, rounded shapes, colours, Hebrew text order.</summary>
    public static class Ui
    {
        public static readonly Color Ink = new Color(.030f, .050f, .090f), Panel = new Color(.030f, .050f, .090f, .86f), Row = new Color(.10f, .15f, .23f, .82f), Accent = new Color(.84f, .95f, .18f), Soft = new Color(.70f, .77f, .86f), Faint = new Color(.48f, .55f, .65f), Rival = new Color(1f, .46f, .33f);
        /// <summary>Large finger-sized menus: always on phones and tablets.</summary>
        public static bool Touch = Application.isMobilePlatform;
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
        /// <summary>Transparent on the left, solid on the right.</summary>
        public static Sprite Fade { get { if (fade) return fade; var t = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int x = 0; x < 64; x++) t.SetPixel(x, 0, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, x / 63f))); t.Apply(); return fade = Sprite.Create(t, new Rect(0, 0, 64, 1), Vector2.one * .5f); } }

        /// <summary>Visual order for the text component: reverses the line, keeps numbers and Latin words readable.</summary>
        public static string He(string s)
        {
            if (s.IndexOf('\n') >= 0) { var l = s.Split('\n'); for (int j = 0; j < l.Length; j++) l[j] = He(l[j]); return string.Join("\n", l); }
            bool rtl = false; foreach (char c in s) if (c >= 0x590 && c <= 0x5FF) rtl = true; if (!rtl) return s;
            var sb = new StringBuilder(); int i = s.Length - 1;
            while (i >= 0)
            {
                if (Ltr(s[i])) { int e = i; while (i > 0 && (Ltr(s[i - 1]) || i > 1 && ":-.".IndexOf(s[i - 1]) >= 0 && Ltr(s[i - 2]))) i--; sb.Append(s, i, e - i + 1); i--; }
                else { char c = s[i--]; sb.Append(c == '(' ? ')' : c == ')' ? '(' : c); }
            }
            return sb.ToString();
        }
        static bool Ltr(char c) => c == '\u00A0' || c < 128 && char.IsLetterOrDigit(c);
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

    /// <summary>One line of a menu: a button, a value that steps left and right, or both.</summary>
    public class Row
    {
        public Func<string> Name, Value; public Action<int> Step; public Action Go; public string Help = ""; public bool Strong; public Func<float> Fill; public Action Focus;
        public Row(string n, Action go, string help = "", bool strong = false) { Name = () => n; Go = go; Help = help; Strong = strong; }
        public Row(string n, Func<string> v, Action<int> step, string help = "", Func<float> fill = null) { Name = () => n; Value = v; Step = step; Help = help; Fill = fill; }
    }

    /// <summary>All menu pages: a list on the right side, free space for the 3D scene and an optional card on the left.
    /// Works the same with mouse, touch, keyboard and gamepad.</summary>
    public class Menu : MonoBehaviour
    {
        class Item { public Row row; public RectTransform rt; public Image back, bar, fill; public Text name, value; public float glow, home; public bool finger; }
        class Hover : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler { public Action over; public Action<float> click; public void OnPointerEnter(PointerEventData e) => over(); public void OnPointerClick(PointerEventData e) { RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, null, out var p); var box = ((RectTransform)transform).rect; click((p.x - box.xMin) / box.width); } }
        readonly List<Item> items = new List<Item>(); Canvas canvas; CanvasGroup group; RectTransform page, card; Image shade; Text title, sub, help, keys, brand; Action back; RectTransform exit; Text exitText; float open, held; int heldDir; bool compact; string editing; Action<string> done; Image box; Text boxText, boxTitle; TouchScreenKeyboard board; Keyboard typing;
        public int Index { get; private set; } public bool IsOpen { get; private set; } public string Title { get; private set; } = ""; public Action<int> Sound; public Canvas Canvas => canvas; public bool Editing => editing != null; public int Count => items.Count;

        void Awake()
        {
            canvas = Ui.Screen("Menu canvas", 10); canvas.transform.SetParent(transform); group = canvas.gameObject.AddComponent<CanvasGroup>(); var top = new Vector2(1, 1);
            shade = Ui.Box(canvas.transform, "Shade", new Vector2(1, .5f), Vector2.zero, new Vector2(1180, 2000), new Color(.012f, .022f, .045f, .93f), false); shade.sprite = Ui.Fade;
            page = Ui.Node(canvas.transform, "Page", top, new Vector2(-72, 0), new Vector2(620, 900)); card = Ui.Node(canvas.transform, "Card", new Vector2(0, 0), new Vector2(64, 74), new Vector2(560, 300));
            brand = Ui.Label(page, "PADEL PRO", 22, Ui.Accent, TextAnchor.MiddleRight, top, new Vector2(0, -44), new Vector2(600, 34), true); title = Ui.Label(page, "", 62, Color.white, TextAnchor.MiddleRight, top, new Vector2(0, -76), new Vector2(900, 78), true); sub = Ui.Label(page, "", 24, Ui.Soft, TextAnchor.MiddleRight, top, new Vector2(0, -154), new Vector2(900, 36));
            help = Ui.Label(canvas.transform, "", 22, Ui.Soft, TextAnchor.MiddleRight, new Vector2(1, 0), new Vector2(-72, 66), new Vector2(900, 34)); keys = Ui.Label(canvas.transform, "", 19, Ui.Faint, TextAnchor.MiddleRight, new Vector2(1, 0), new Vector2(-72, 30), new Vector2(900, 30));
            box = Ui.Box(canvas.transform, "Edit", Vector2.one * .5f, Vector2.zero, new Vector2(720, 250), new Color(.03f, .05f, .09f, .98f)); boxTitle = Ui.Label(box.transform, "", 28, Ui.Soft, TextAnchor.MiddleCenter, new Vector2(.5f, 1), new Vector2(0, -28), new Vector2(680, 40)); var line = Ui.Box(box.transform, "Line", Vector2.one * .5f, new Vector2(0, -6), new Vector2(620, 74), Ui.Row); boxText = Ui.Label(line.transform, "", 38, Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, Vector2.zero, new Vector2(600, 60), true); Ui.Label(box.transform, Ui.Touch ? "Confirm on the keyboard to save the name" : "Enter to save, Esc to cancel", 20, Ui.Faint, TextAnchor.MiddleCenter, new Vector2(.5f, 0), new Vector2(0, 22), new Vector2(680, 30)); box.gameObject.SetActive(false);
            var eb = Ui.Box(canvas.transform, "Back", new Vector2(0, 1), new Vector2(48, -24), new Vector2(220, 92), Ui.Panel); eb.raycastTarget = true; exit = eb.rectTransform; exitText = Ui.Label(exit, "‹  Back", 34, Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, Vector2.zero, new Vector2(220, 90), true);
            var eh = exit.gameObject.AddComponent<Hover>(); eh.over = () => { }; eh.click = _ => { if (Editing || back == null) return; Sound?.Invoke(3); back(); };
            Close();
        }

        const float Wide = 440, Gap = 14; int columns = 1;
        /// <summary>Finger-sized rows: about a centimetre high, in two columns when there are many, with a large arrow at each end of a value.</summary>
        void Finger(IList<Row> rows)
        {
            columns = rows.Count > 4 ? 2 : 1; float wide = columns == 2 ? Wide : 640, tall = ((RectTransform)canvas.transform).rect.height; int lines = (rows.Count + columns - 1) / columns; float step = Mathf.Min(136, (tall - 196 - 30) / lines), h = step - Gap;
            for (int k = 0; k < rows.Count; k++)
            {
                var r = rows[k]; int id = k, col = k % columns; var it = new Item { row = r, home = -col * (wide + Gap) }; it.back = Ui.Box(page, "Row", new Vector2(1, 1), new Vector2(it.home, -196 - k / columns * step), new Vector2(wide, h), Ui.Row); it.rt = it.back.rectTransform; it.back.raycastTarget = true; it.bar = Ui.Box(it.rt, "Bar", new Vector2(1, .5f), Vector2.zero, new Vector2(0, 0), Ui.Accent); it.finger = true;
                var tap = it.rt.gameObject.AddComponent<Hover>(); tap.over = () => { }; tap.click = u => { if (Editing) return; Select(id); if (r.Step == null || r.Go != null && u > .24f && u < .76f) Go(); else Step(u < .5f ? 1 : -1); };
                if (r.Value == null) it.name = Ui.Label(it.rt, r.Name(), 36, Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, Vector2.zero, new Vector2(wide - 30, h), true);
                else
                {
                    it.name = Ui.Label(it.rt, r.Name(), 25, Color.white, TextAnchor.MiddleCenter, new Vector2(.5f, 1), new Vector2(0, -6), new Vector2(300, h * .42f)); it.value = Ui.Label(it.rt, "", 31, Ui.Accent, TextAnchor.MiddleCenter, new Vector2(.5f, 0), new Vector2(0, r.Fill != null ? 16 : 8), new Vector2(300, h * .5f), true);
                    foreach (int e in new[] { 0, 1 }) { var b = Ui.Box(it.rt, "Arrow", new Vector2(e, .5f), new Vector2(e == 0 ? 8 : -8, 0), new Vector2(92, h - 16), new Color(1, 1, 1, .13f)); Ui.Label(b.transform, r.Fill != null ? e == 0 ? "+" : "−" : e == 0 ? "‹" : "›", 52, Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, new Vector2(0, 3), new Vector2(90, 70), true); }
                    if (r.Fill != null) { var bg = Ui.Box(it.rt, "Track", new Vector2(.5f, 0), new Vector2(0, 9), new Vector2(170, 8), new Color(1, 1, 1, .16f)); it.fill = Ui.Box(bg.transform, "Fill", new Vector2(1, .5f), Vector2.zero, new Vector2(170, 8), Ui.Accent); }
                }
                if (r.Fill != null) { it.name.rectTransform.anchoredPosition = new Vector2(48, -10); it.name.rectTransform.sizeDelta = new Vector2(140, h * .5f); it.value.rectTransform.anchorMin = it.value.rectTransform.anchorMax = it.value.rectTransform.pivot = new Vector2(.5f, 1); it.value.rectTransform.anchoredPosition = new Vector2(-62, -10); it.value.rectTransform.sizeDelta = new Vector2(80, h * .5f); }
                items.Add(it);
            }
        }

        /// <summary>Shows a page. dim: 0 keeps the 3D picture bright, 1 darkens all of it (pause).</summary>
        public void Open(string name, string under, IList<Row> rows, Action onBack, int start = 0, Action<RectTransform> left = null)
        {
            bool fresh = name != Title || !IsOpen; Title = name; IsOpen = true; canvas.gameObject.SetActive(true); back = onBack; Ui.Put(title, name); Ui.Put(sub, under); foreach (var i in items) Destroy(i.rt.gameObject); items.Clear(); for (int i = card.childCount - 1; i >= 0; i--) Destroy(card.GetChild(i).gameObject);
            float h = Mathf.Min(68, 575f / rows.Count), y = -218; compact = h < 60;
            bool two = Ui.Touch; exit.gameObject.SetActive(two && onBack != null); help.gameObject.SetActive(!two || rows.Count <= 3); page.sizeDelta = new Vector2(620, 900); columns = 1;
            if (two) { if (onBack != null && rows.Count > 1 && rows[rows.Count - 1].Name() == "Back") { var less = new List<Row>(rows); less.RemoveAt(less.Count - 1); rows = less; } Finger(rows); }
            else foreach (var r in rows)
            {
                var it = new Item { row = r }; it.back = Ui.Box(page, "Row", new Vector2(1, 1), new Vector2(0, y), new Vector2(600, h - 9), Ui.Row); it.rt = it.back.rectTransform; it.back.raycastTarget = true; it.bar = Ui.Box(it.rt, "Bar", new Vector2(1, .5f), new Vector2(-9, 0), new Vector2(5, h - 31), Ui.Accent);
                it.name = Ui.Label(it.rt, r.Name(), compact ? 24 : 27, Color.white, TextAnchor.MiddleRight, new Vector2(1, .5f), new Vector2(-30, 0), new Vector2(420, h - 9), true);
                if (r.Value != null) { if (r.Fill != null) { var bg = Ui.Box(it.rt, "Track", new Vector2(0, .5f), new Vector2(82, 0), new Vector2(170, 8), new Color(1, 1, 1, .16f)); it.fill = Ui.Box(bg.transform, "Fill", new Vector2(0, .5f), Vector2.zero, new Vector2(170, 8), Ui.Accent); } it.value = Ui.Label(it.rt, "", compact ? 22 : 25, Ui.Accent, TextAnchor.MiddleCenter, new Vector2(0, .5f), new Vector2(r.Fill != null ? 6 : 14, 0), new Vector2(r.Fill != null ? 70 : 280, h - 9)); }
                var hov = it.rt.gameObject.AddComponent<Hover>(); int k = items.Count; hov.over = () => { if (Index != k && (Time.unscaledTime - mouseMoved < .15f || Application.isMobilePlatform)) { Select(k); Sound?.Invoke(0); } }; hov.click = u => { if (Editing) return; Select(k); if (r.Step != null && (r.Go == null || u < .5f)) Step(u < .25f ? 1 : -1); else Go(); };
                items.Add(it); y -= h;
            }
            Index = -1; Select(Mathf.Clamp(start, 0, rows.Count - 1)); if (left != null) left(card); if (fresh) open = 0; Refresh(); Ui.Put(keys, two ? "" : "Arrows to choose and change   |   Enter confirm   |   Esc back");
        }
        /// <summary>Screen position inside a row (0 left, 1 right), or of the back button for row -1; for the automatic check.</summary>
        public Vector2 Where(int row, float u = .5f) { var r = row < 0 ? exit : items[row].rt; return r.TransformPoint(new Vector3((u - r.pivot.x) * r.rect.width, (.5f - r.pivot.y) * r.rect.height)); }
        public void Close() { IsOpen = false; canvas.gameObject.SetActive(false); Title = ""; }
        public void Refresh() { foreach (var i in items) { Ui.Put(i.name, i.row.Name()); if (i.value) Ui.Put(i.value, i.row.Fill != null || i.finger ? Fit(i) : "‹  " + i.row.Value() + "  ›"); if (i.fill) i.fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(8, 170 * i.row.Fill()), 8); } }
        static string Fit(Item i) { var s = i.row.Value(); if (i.finger) i.value.fontSize = s.Length > 14 ? 23 : 31; return s; }
        float mouseMoved = -9;
        void Select(int k) { if (k == Index) return; Index = k; Ui.Put(help, items[k].row.Help); items[k].row.Focus?.Invoke(); }
        void Step(int d) { items[Index].row.Step(d); Sound?.Invoke(1); Refresh(); }
        void Go() { var r = items[Index].row; if (r.Go != null) { Sound?.Invoke(2); r.Go(); } else if (r.Step != null) Step(1); }

        /// <summary>Asks for a short text, for example a player's name.</summary>
        public void Edit(string what, string text, Action<string> ok)
        {
            editing = text; done = ok; Ui.Put(boxTitle, what); box.gameObject.SetActive(true); box.transform.SetAsLastSibling(); if (Application.isMobilePlatform) board = TouchScreenKeyboard.Open(text, TouchScreenKeyboardType.Default, false, false); else if (Keyboard.current != null) { typing = Keyboard.current; typing.onTextInput += Typed; }
        }
        void Typed(char c) { if (editing != null && !char.IsControl(c) && editing.Length < 12) editing += c; }
        void EndEdit(bool keep) { if (typing != null) typing.onTextInput -= Typed; typing = null; var s = editing; editing = null; board = null; box.gameObject.SetActive(false); if (keep) done(s); Refresh(); }

        /// <summary>Navigation for this frame: x and y are -1, 0 or 1 while held; ok and no are presses.</summary>
        public void Drive(int x, int y, bool ok, bool no, float dt)
        {
            if (!IsOpen) return;
            if (editing != null)
            {
                if (board != null) { editing = board.text; if (board.status != TouchScreenKeyboard.Status.Visible) { EndEdit(board.status == TouchScreenKeyboard.Status.Done); return; } }
                var k = Keyboard.current; if (k != null) { if (k.backspaceKey.wasPressedThisFrame && editing.Length > 0) editing = editing.Substring(0, editing.Length - 1); if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) { EndEdit(true); return; } if (k.escapeKey.wasPressedThisFrame) { EndEdit(false); return; } }
                Ui.Put(boxText, editing + (Mathf.Repeat(Time.unscaledTime, 1) < .5f ? "|" : " ")); return;
            }
            int dir = y != 0 ? y : x != 0 ? x * 10 : 0; bool fire = dir != 0 && dir != heldDir; if (dir == heldDir && dir != 0) { held += dt; if (held > .42f) { held -= .11f; fire = true; } } else held = 0; heldDir = dir;
            if (fire && items.Count > 0) { if (y != 0) { Select((Index - y + items.Count) % items.Count); Sound?.Invoke(0); } else if (items[Index].row.Step != null) Step(x < 0 ? 1 : -1); }        // right to left: the left arrow goes on
            if (ok && items.Count > 0) Go(); else if (no && back != null) { Sound?.Invoke(3); back(); }
        }
        void Update()
        {
            if (!IsOpen) return; float dt = Time.unscaledDeltaTime; open = Mathf.MoveTowards(open, 1, dt * 4.5f); float e = 1 - Mathf.Pow(1 - open, 3); group.alpha = e; page.anchoredPosition = new Vector2(-72 + 60 * (1 - e), 0); card.anchoredPosition = new Vector2(64 - 60 * (1 - e), 74);
            var ms = Mouse.current; if (ms != null && ms.delta.ReadValue().sqrMagnitude > 1) mouseMoved = Time.unscaledTime;      // a resting pointer must not steal the selection from the keys
            for (int i = 0; i < items.Count; i++)
            {
                var t = items[i]; bool on = i == Index; t.glow = Mathf.MoveTowards(t.glow, on ? 1 : 0, dt * 9); var c = Color.Lerp(t.row.Strong ? new Color(.20f, .27f, .10f, .92f) : Ui.Row, t.row.Value != null ? new Color(.17f, .25f, .37f, .97f) : Ui.Accent, t.glow); t.back.color = c; t.name.color = Color.Lerp(Color.white, t.row.Value != null ? Color.white : Ui.Ink, t.glow); t.bar.color = new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, t.row.Value != null ? t.glow : 0); var p = t.rt.anchoredPosition; p.x = t.finger ? t.home : -16 * Mathf.SmoothStep(0, 1, t.glow); t.rt.anchoredPosition = p;
            }
        }
    }
}
