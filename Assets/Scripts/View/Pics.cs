using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Padel
{
    /// <summary>Pictures of the menus and small helpers to put them on a page. Everything was drawn or rendered for this game (padel-web/src/gear).</summary>
    public static class Pics
    {
        public const int Gear = 0, Plus = 1, Back = 2, Cross = 3, Lock = 4, Cup = 5, Two = 6, Aim = 7, Shop = 8, Star = 9, Rank = 10, List = 11, Wheel = 12, Play = 13, Ok = 14, Copy = 15, Racket = 16, Clock = 17, One = 18, Gift = 19, Up = 20, Bolt = 21, Flag = 22, Next = 23, Home = 24, Tip = 25;
        public static readonly Color Ball = Menu.Hex(0xd9f23c), Gold = Menu.Hex(0xffc83a), Night = Menu.Hex(0x12161c), Deep = Menu.Hex(0x0b0d11), Brown = Menu.Hex(0x3a2400), Pale = Menu.Hex(0xc3ccd8), Dim = Menu.Hex(0x9aa5b4), Red = Menu.Hex(0xe63225), Green = Menu.Hex(0x27a84a), Sky = Menu.Hex(0x57b4ff);
        static readonly Dictionary<string, Texture2D> sheets = new Dictionary<string, Texture2D>(); static readonly Dictionary<(string, int), Sprite> cut = new Dictionary<(string, int), Sprite>();
        static Texture2D Sheet(string n) { if (!sheets.TryGetValue(n, out var t) || !t) sheets[n] = t = Resources.Load<Texture2D>(n); return t; }
        /// <summary>A part of a sheet, measured from its upper left corner.</summary>
        static Sprite Cut(string n, int k, int x, int y, int w, int h) { if (cut.TryGetValue((n, k), out var s) && s) return s; var t = Sheet(n); return cut[(n, k)] = Sprite.Create(t, new Rect(x, t.height - y - h, w, h), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect); }
        public static Sprite Sign(int k) => Cut("Pics", k, k % 8 * 128, k / 8 * 128, 128, 128);
        static Sprite Big(int k) => Cut("Pics", 100 + k, k % 4 * 256, 512 + k / 4 * 256, 256, 256);
        public static Sprite Coin => Big(0); public static Sprite StarBall => Big(1); public static Sprite Shirt(int k) => Big(2 + k); public static Sprite Trail(int k) => Big(5 + k); public static Sprite Pile => Big(8);
        public static Sprite Disc => Cut("Pics", 200, 1024, 0, 512, 512); public static Sprite Pointer => Cut("Pics", 201, 1024, 512, 256, 256);
        public static Sprite RacketOf(int k) => Cut("Gear", k, k % 6 * 341, k / 6 * 512, 341, 512); public static Sprite BagOf(int k) => Cut("Bags", k, k * 512, 0, 512, 452); public static Sprite PlaceOf(int k) => Cut("Places", k, k % 2 * 480, k / 2 * 320, 480, 320);

        static readonly Vector2 Corner = new Vector2(0, 1);
        /// <summary>A picture inside a frame of the given size, whole and in its own proportions. y counts downwards.</summary>
        public static Image Show(Transform p, Sprite s, float x, float y, float w, float h, Color? c = null) { var m = Ui.Node(p, "Picture", Corner, new Vector2(x, -y), new Vector2(w, h)).gameObject.AddComponent<Image>(); m.sprite = s; m.preserveAspect = true; m.raycastTarget = false; m.color = c ?? Color.white; return m; }
        /// <summary>The same picture that can be turned and scaled around its middle.</summary>
        public static Image Mid(Transform p, Sprite s, float x, float y, float w, float h, Color? c = null) { var m = Show(p, s, x, y, w, h, c); m.rectTransform.pivot = Vector2.one * .5f; m.rectTransform.anchoredPosition = new Vector2(x + w * .5f, -y - h * .5f); return m; }
        public static Image Plate(Transform p, float x, float y, float w, float h, Color c, float soft = .95f) { var m = Ui.Box(p, "Plate", Corner, new Vector2(x, -y), new Vector2(w, h), c); m.pixelsPerUnitMultiplier = soft; return m; }
        public static Image Frame(Transform p, float w, float h, Color c, float soft = .72f) { var m = Plate(p, 0, 0, w, h, c, soft); m.sprite = Ui.Outline; m.fillCenter = false; return m; }
        /// <summary>Text in a box; print that is too wide gets smaller.</summary>
        public static Text Write(Transform p, string s, int size, Color c, float x, float y, float w, float h, TextAnchor a = TextAnchor.MiddleLeft, bool heavy = true, bool shadow = false, bool wrap = false)
        {
            var t = Ui.Label(p, s, size, c, a, Corner, new Vector2(x, -y), new Vector2(w, h), heavy, shadow); if (wrap) t.horizontalOverflow = HorizontalWrapMode.Wrap; else Fit(t, size); return t;
        }
        public static void Fit(Text t, int size) { float room = t.rectTransform.sizeDelta.x; t.fontSize = size; if (t.preferredWidth > room) t.fontSize = Mathf.Max(15, (int)(size * room / t.preferredWidth)); }
        public static void Put(Text t, string s, int size) { if (!t) return; Ui.Put(t, s); Fit(t, size); }
        /// <summary>A photo that fills a frame with round corners; what does not fit is cut off. up: which part stays, 0 the lower, 1 the upper.</summary>
        public static RectTransform Photo(Transform p, Texture t, float x, float y, float w, float h, Color? c = null, float up = .5f, float soft = .72f)
        {
            var m = Plate(p, x, y, w, h, Night, soft); m.gameObject.AddComponent<Mask>().showMaskGraphic = true; if (!t) return m.rectTransform; var r = Ui.Node(m.transform, "Photo", Corner, Vector2.zero, new Vector2(w, h)).gameObject.AddComponent<RawImage>(); r.texture = t; r.raycastTarget = false; r.color = c ?? Color.white; float want = w / h, has = t.width / (float)t.height; r.uvRect = want > has ? new Rect(0, (1 - has / want) * up, 1, has / want) : new Rect((1 - want / has) * .5f, 0, want / has, 1); return m.rectTransform;
        }
        public static RectTransform Photo(Transform p, Sprite s, float x, float y, float w, float h, Color? c = null)
        {
            var m = Plate(p, x, y, w, h, Night, .72f); m.gameObject.AddComponent<Mask>().showMaskGraphic = true; float k = Mathf.Max(w / s.rect.width, h / s.rect.height); var i = Show(m.transform, s, (w - s.rect.width * k) * .5f, (h - s.rect.height * k) * .5f, s.rect.width * k, s.rect.height * k, c); return m.rectTransform;
        }
        /// <summary>Dark at the bottom, clear at the top, so that print on a photo can be read.</summary>
        public static void Shade(Transform p, float y, float w, float h, Color c) { var m = Ui.Box(p, "Shade", Corner, Vector2.zero, new Vector2(h, w), c, false); m.sprite = Ui.Fade; m.rectTransform.pivot = Vector2.one * .5f; m.rectTransform.anchoredPosition = new Vector2(w * .5f, -y - h * .5f); m.rectTransform.localRotation = Quaternion.Euler(0, 0, 90); }
        /// <summary>A round photo.</summary>
        public static void Round(Transform p, Texture t, float x, float y, float size, Color ring) { var o = Show(p, TouchPad.Disc, x, y, size, size, ring); var m = Show(o.transform, TouchPad.Disc, 4, 4, size - 8, size - 8, Menu.Hex(0x2a323e)); m.gameObject.AddComponent<Mask>().showMaskGraphic = true; var r = Ui.Node(m.transform, "Photo", Corner, Vector2.zero, Vector2.one * (size - 8)).gameObject.AddComponent<RawImage>(); r.texture = t; r.raycastTarget = false; if (!t) r.enabled = false; }
        /// <summary>A bar and its filled part; the answer can be made longer or shorter.</summary>
        public static RectTransform Bar(Transform p, float x, float y, float w, float h, float full, Color c) { Plate(p, x, y, w, h, new Color(0, 0, 0, .62f), 18f / h); var f = Plate(p, x, y, Mathf.Max(h, w * Mathf.Clamp01(full)), h, c, 18f / h); f.name = "Full"; f.rectTransform.sizeDelta = new Vector2(full <= 0 ? 0 : Mathf.Max(h, w * Mathf.Clamp01(full)), h); return f.rectTransform; }
        public static void Fill(RectTransform bar, float w, float full) { float h = bar.sizeDelta.y; bar.sizeDelta = new Vector2(full <= 0 ? 0 : Mathf.Max(h, w * Mathf.Clamp01(full)), h); }
        /// <summary>A coin and an amount, centred in a box as one group. Answers with the print.</summary>
        public static Text Coins(Transform p, string s, int size, Color c, float x, float y, float w, float h, Sprite sign = null, string before = "")
        {
            float coin = size * 1.12f, gap = size * .28f; var b = before.Length > 0 ? Write(p, before, size, c, x, y, w, h) : null; var t = Write(p, s, size, c, x, y, w, h); float lead = b ? b.preferredWidth + gap : 0, all = lead + coin + gap + t.preferredWidth; if (all > w) { size = Mathf.Max(14, (int)(size * w / all)); t.fontSize = size; if (b) b.fontSize = size; coin = size * 1.12f; gap = size * .28f; lead = b ? b.preferredWidth + gap : 0; all = lead + coin + gap + t.preferredWidth; }
            float at = x + (w - all) * .5f; if (b) b.rectTransform.anchoredPosition = new Vector2(at, -y); Show(p, sign ? sign : Coin, at + lead, y + (h - coin) * .5f, coin, coin); t.rectTransform.anchoredPosition = new Vector2(at + lead + coin + gap, -y); return t;
        }
        /// <summary>The red number that says: something is waiting here.</summary>
        public static void Badge(Transform p, float w, int n) { if (n <= 0) return; Show(p, TouchPad.Disc, w - 28, -12, 40, 40, Color.white); Show(p, TouchPad.Disc, w - 25, -9, 34, 34, Red); Write(p, n.ToString(), 23, Color.white, w - 28, -13, 40, 40, TextAnchor.MiddleCenter); }

        static readonly RenderTexture[] faces = new RenderTexture[Purse.Rackets.Length];
        /// <summary>The printed face of a racket for the one in the player's hand.</summary>
        public static Texture FaceOf(int k)
        {
            if (faces[k] && faces[k].IsCreated()) return faces[k]; if (!faces[k]) faces[k] = new RenderTexture(384, 384, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { useMipMap = true, autoGenerateMips = true, wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
            Graphics.Blit(Sheet("Faces"), faces[k], new Vector2(.2f, .5f), new Vector2(k % 5 * .2f, k < 5 ? .5f : 0)); return faces[k];
        }
        /// <summary>Frame and grip of every racket.</summary>
        public static readonly int[] Frames = { 0x141518,0x25234a,0x8d9097,0x1d1e22,0x0f1013,0x0e0f12,0x101214,0x0f1417,0x141211,0xf4f4f4 }, Grips = { 0xe8e6e0,0x1b1c22,0x17181b,0x17181b,0x121316,0x1a1b1f,0xbfe898,0x14181b,0x131212,0xefefef };
    }
}
