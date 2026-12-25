using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Padel
{
    /// <summary>Draws thin clean lines, rings and bars straight on the screen, every edge with a soft border, so nothing has steps or gets blurred.</summary>
    public abstract class Pen : MaskableGraphic
    {
        protected VertexHelper vh; /// <summary>Width of the soft border in units of the canvas.</summary>
        protected float edge = 1; readonly List<Vector2> pts = new List<Vector2>();
        protected override void OnPopulateMesh(VertexHelper v) { v.Clear(); vh = v; Draw(); }
        protected abstract void Draw();
        protected int Dot(Vector2 p, Color c) { vh.AddVert(p, c, Vector4.zero); return vh.currentVertCount - 1; }
        protected static Color None(Color c) { c.a = 0; return c; }
        protected static Vector2 Turn(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        void Side(int a, int b) { vh.AddTriangle(a, a + 1, b + 1); vh.AddTriangle(a, b + 1, b); }

        /// <summary>A line through points. shut joins the end to the start.</summary>
        protected void Line(IList<Vector2> p, int n, float wide, Color c, bool shut = false, float thin = 1) => Line(p, 0, n, wide, c, c, shut, thin);
        protected void Line(IList<Vector2> p, int first, int n, float wide, Color from, Color to, bool shut = false, float thin = 1)
        {
            if (n < 2) return; int b = vh.currentVertCount, all = shut ? n + 1 : n;
            for (int i = 0; i < all; i++)
            {
                int k = i % n; Vector2 at = p[first + k], back = k > 0 ? p[first + k - 1] : shut ? p[first + n - 1] : at, on = k < n - 1 ? p[first + k + 1] : shut ? p[first] : at, d = (on - back).normalized, s = new Vector2(-d.y, d.x); float u = i / (float)(all - 1), h = wide * .5f * Mathf.Lerp(thin, 1, u); var c = Color.Lerp(from, to, u);
                Dot(at + s * (h + edge * .5f), None(c)); Dot(at + s * Mathf.Max(0, h - edge * .5f), c); Dot(at - s * Mathf.Max(0, h - edge * .5f), c); Dot(at - s * (h + edge * .5f), None(c));
            }
            for (int i = 0; i < all - 1; i++) for (int k = 0; k < 3; k++) Side(b + i * 4 + k, b + i * 4 + 4 + k);
        }
        protected void Line(Vector2 a, Vector2 b, float wide, Color c) { pts.Clear(); pts.Add(a); pts.Add(b); Line(pts, 2, wide, c); }
        /// <summary>A piece of a ring between two radii and two angles.</summary>
        protected void Slice(Vector2 o, float near, float far, float from, float to, Color c, int n = 48)
        {
            int b = vh.currentVertCount; for (int i = 0; i <= n; i++) { var d = Turn(Mathf.Lerp(from, to, i / (float)n)); Dot(o + d * (far + edge * .5f), None(c)); Dot(o + d * (far - edge * .5f), c); Dot(o + d * Mathf.Max(0, near + edge * .5f), c); Dot(o + d * Mathf.Max(0, near - edge * .5f), None(c)); }
            for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) Side(b + i * 4 + k, b + i * 4 + 4 + k);
        }
        protected void Blob(Vector2 o, float r, Color c, int n = 40) => Slice(o, 0, r, 0, Mathf.PI * 2, c, n);
        /// <summary>A round shade that is full up to one radius and gone at the other.</summary>
        protected void Haze(Vector2 o, float full, float gone, Color c, int n = 40)
        {
            int m = Dot(o, c); for (int i = 0; i < n; i++) { var d = Turn(i * Mathf.PI * 2 / n); Dot(o + d * full, c); Dot(o + d * gone, None(c)); }
            for (int i = 0; i < n; i++) { int p = m + 1 + i * 2, q = m + 1 + (i + 1) % n * 2; vh.AddTriangle(m, p, q); Side(p, q); }
        }
        /// <summary>A lying bar from x0 to x1 with its own colour at both ends.</summary>
        protected void Bar(float x0, float x1, float y0, float y1, Color a, Color b)
        {
            if (x1 <= x0) return; int s = vh.currentVertCount; float e = edge * .5f; foreach (var (x, c) in new[] { (x0 - e, None(a)), (x0 + e, a), (x1 - e, b), (x1 + e, None(b)) }) { Dot(new Vector2(x, y0 - e), None(c)); Dot(new Vector2(x, y0 + e), c); Dot(new Vector2(x, y1 - e), c); Dot(new Vector2(x, y1 + e), None(c)); }
            for (int i = 0; i < 3; i++) for (int k = 0; k < 3; k++) Side(s + i * 4 + k, s + i * 4 + 4 + k);
        }
    }

    /// <summary>The power bar beside the player: it fills while the button is held, the green part is the right moment to let go.
    /// Under it a thin line for the breath while sprinting. The name of a chosen shot stands above it.</summary>
    public class Gauge : Pen
    {
        public Camera Eye; public Vector3 Head; public float Side = 1, Charge, Show, Breath = 1, BreathShow; public bool Soft, Over; Text label; float unit = 1; string told = "";
        static readonly Color Back = new Color(.03f, .035f, .05f, .82f), Weak = new Color(.52f, .46f, .10f), Warm = new Color(1f, .93f, .28f), Good = new Color(.28f, .96f, .36f), Much = new Color(1f, .30f, .20f);
        public static Gauge Make(Camera eye, Transform page)
        {
            var g = new GameObject("Power"); g.transform.SetParent(page, false); var k = g.AddComponent<Gauge>(); k.Eye = eye; k.raycastTarget = false; k.maskable = false; var t = k.rectTransform; t.anchorMin = t.anchorMax = t.pivot = Vector2.zero; t.sizeDelta = Vector2.one;
            k.label = Ui.Label(g.transform, "", 20, Color.white, TextAnchor.LowerCenter, Vector2.zero, Vector2.zero, new Vector2(300, 40), true, true); k.label.rectTransform.pivot = new Vector2(.5f, 0); g.SetActive(false); return k;
        }
        /// <summary>What is seen this frame. word: the chosen shot, or nothing.</summary>
        public void Step(bool play, Athlete me, string word, float dt)
        {
            bool load = play && me.Preparing, wait = play && !load && (me.Pending > 0 || me.Swing != Swing.None && !me.SwingHit) && Show > 0; if (load) { Charge = me.Charge; Soft = me.Ask == Ask.Drop; Over = !Soft && me.Over > .12f; }
            Show = Mathf.MoveTowards(Show, load || wait ? 1 : 0, dt * (load ? 12 : 4)); Breath = play ? me.Breath : 1; BreathShow = Mathf.MoveTowards(BreathShow, play && Breath < .985f ? 1 : 0, dt * 6); if (!play) Show = BreathShow = 0;
            bool on = Show > 0 || BreathShow > 0; if (gameObject.activeSelf != on) gameObject.SetActive(on); if (!on) return; if (load) told = word; Ui.Put(label, told); label.color = new Color(1, 1, 1, Show); unit = UnityEngine.Screen.height / 900f * (Ui.Touch ? 1.2f : 1); int size = Mathf.RoundToInt(21 * unit); if (label.fontSize != size) label.fontSize = size; SetVerticesDirty();
        }
        protected override void Draw()
        {
            if (!Eye) return; float u = unit, w = 144 * u, h = 14 * u; edge = Mathf.Max(1, u); Vector2 o = Eye.WorldToScreenPoint(Head); o += new Vector2(Side * 38 * u - (Side < 0 ? w : 0), 6 * u); o.x = Mathf.Clamp(o.x, 12 * u, UnityEngine.Screen.width - w - 12 * u); o.x = Mathf.Round(o.x); o.y = Mathf.Round(o.y); Color F(Color c, float a) { c.a *= a; return c; }
            if (Show > 0)
            {
                float lo = Soft ? .5f : MatchSim.SweetLow, hi = Soft ? 1 : MatchSim.SweetHigh, c = Charge; bool good = c >= lo && c <= hi && !Over; Bar(o.x - 4 * u, o.x + w + 4 * u, o.y - 4 * u, o.y + h + 4 * u, F(Back, Show), F(Back, Show)); float X(float q) => o.x + w * q;
                Bar(X(lo), X(hi), o.y, o.y + h, F(new Color(Good.r, Good.g, Good.b, .34f), Show), F(new Color(Good.r, Good.g, Good.b, .34f), Show));
                if (good) Bar(o.x, X(c), o.y, o.y + h, F(Color.Lerp(Good, Color.black, .25f), Show), F(Good, Show)); else { Bar(o.x, X(Mathf.Min(c, lo)), o.y, o.y + h, F(Weak, Show), F(Color.Lerp(Weak, Warm, Mathf.Min(c, lo) / lo), Show)); if (c > lo) Bar(X(lo), X(c), o.y, o.y + h, F(Much, Show), F(Much, Show)); }
                for (int i = 1; i < 8; i++) Bar(X(i / 8f) - .75f * u, X(i / 8f) + .75f * u, o.y, o.y + h, F(new Color(0, 0, 0, .45f), Show), F(new Color(0, 0, 0, .45f), Show)); Bar(X(c) - 1.5f * u, X(c) + 1.5f * u, o.y - 3 * u, o.y + h + 3 * u, F(Color.white, Show), F(Color.white, Show));
            }
            if (BreathShow > 0) { float y = o.y - 13 * u; Bar(o.x - 2 * u, o.x + w + 2 * u, y - 2 * u, y + 6 * u, F(Back, BreathShow), F(Back, BreathShow)); var c = Breath < .2f ? Much : new Color(.55f, .88f, 1f); Bar(o.x, o.x + w * Breath, y, y + 4 * u, F(c, BreathShow), F(c, BreathShow)); }
            label.rectTransform.anchoredPosition = new Vector2(Mathf.Round(o.x + w * .5f), Mathf.Round(o.y + h + 7 * u));
        }
    }
}
