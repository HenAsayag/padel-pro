using UnityEngine;
using UnityEngine.UI;

namespace Padel
{
    /// <summary>The circle on the far court: a ring that lies on the ground, with an arrow floating above it. It is drawn straight on the screen over the finished picture,
    /// so it stays sharp while it moves, on every device and with every kind of picture rebuilding.</summary>
    public class Reticle : MaskableGraphic
    {
        /// <summary>At: place on the ground. Size: radius in metres. Glow: 0..1. Spin: turning of the ring in radians. Wave: 0..1, a ring that runs outwards, negative for none. Whole: a closed ring for the soft shot.</summary>
        public Camera Eye; public Vector3 At; public float Size = 1, Glow = 1, Spin, Wave = -1, Pin = 1; public bool Whole; public Color Tone = Color.white;
        static readonly Color Dark = new Color(.03f, .04f, .08f);
        VertexHelper vh; readonly Vector2[] pts = new Vector2[16]; float metre, line;

        public static Reticle Make(Camera eye)
        {
            var cv = new GameObject("Marks").AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = -5;      // one unit is one pixel, below all other pages
            var g = new GameObject("Circle"); g.transform.SetParent(cv.transform, false); var k = g.AddComponent<Reticle>(); k.Eye = eye; k.raycastTarget = false; k.maskable = false; var t = k.rectTransform; t.anchorMin = t.anchorMax = t.pivot = Vector2.zero; t.anchoredPosition = Vector2.zero; t.sizeDelta = Vector2.one; g.SetActive(false); return k;
        }
        public bool On { get => gameObject.activeSelf; set { if (gameObject.activeSelf != value) gameObject.SetActive(value); } }
        public void Show() { On = true; SetVerticesDirty(); }

        // the canvas asks for the shape after the camera has moved, so the ring never lags behind the ground
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear(); if (!Eye || Glow <= .01f) return; vh = v; var c = Px(At); metre = ((Vector2)Eye.WorldToScreenPoint(At + Eye.transform.right) - c).magnitude; line = Mathf.Max(1.2f, UnityEngine.Screen.height / 900f);
            Disc(Size * .98f, Size * 1.30f, With(Dark, Whole ? .30f : .50f)); if (Whole) Disc(Size, Size * 1.02f, With(Tone, .30f));
            if (Wave >= 0) Arc(0, Mathf.PI * 2, Size * (1 + .8f * Wave), Size * (.93f + .8f * Wave), With(Tone, .8f * (1 - Wave)), 40);
            if (Whole) { Arc(0, Mathf.PI * 2, Size, Size * .80f, With(Tone, 1), 40); }
            else for (int q = 0; q < 4; q++)
            {
                float a = q * Mathf.PI / 2 + Spin; Arc(a + .26f, a + Mathf.PI / 2 - .26f, Size, Size * .72f, With(Tone, 1), 12);
                pts[0] = Px(Ring(a, Size * .52f)); pts[1] = Px(Ring(a - .19f, Size * 1.16f)); pts[2] = Px(Ring(a + .19f, Size * 1.16f)); Shape(3, With(Tone, 1), 0);
            }
            for (int i = 0; i < 12; i++) pts[i] = Px(Ring(i * Mathf.PI / 6, Size * .17f)); Shape(12, With(Whole ? Color.white : Tone, 1), 0);
            if (Pin > 0) Arrow(Px(At + Vector3.up * (.42f + .10f * Mathf.Sin(Time.time * 5))), Mathf.Max(metre * 1.0f, UnityEngine.Screen.height * .036f) * Pin);
        }

        Vector3 Ring(float a, float r) => At + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
        Vector2 Px(Vector3 w) => Eye.WorldToScreenPoint(w);
        Color With(Color c, float a) { c.a = a * Glow; return c; }
        int Dot(Vector2 p, Color c) { vh.AddVert(p, c, Vector4.zero); return vh.currentVertCount - 1; }

        /// <summary>A round shade that is full up to one radius and gone at the other.</summary>
        void Disc(float full, float gone, Color c)
        {
            const int N = 32; var none = c; none.a = 0; int m = Dot(Px(At), c); for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N; Dot(Px(Ring(a, full)), c); Dot(Px(Ring(a, gone)), none); }
            for (int i = 0; i < N; i++) { int p = m + 1 + i * 2, q = m + 1 + (i + 1) % N * 2; vh.AddTriangle(m, p, q); vh.AddTriangle(p, p + 1, q + 1); vh.AddTriangle(p, q + 1, q); }
        }
        /// <summary>A piece of a ring with soft edges, so that it has no steps.</summary>
        void Arc(float from, float to, float outer, float inner, Color c, int n)
        {
            var none = c; none.a = 0; int b = vh.currentVertCount;
            for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(from, to, i / (float)n); Vector2 o = Px(Ring(a, outer)), q = Px(Ring(a, inner)), d = (o - q).normalized * line; Dot(o + d, none); Dot(o, c); Dot(q, c); Dot(q - d, none); }
            for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) { int p = b + i * 4 + k; vh.AddTriangle(p, p + 1, p + 5); vh.AddTriangle(p, p + 5, p + 4); }
        }
        /// <summary>A filled convex shape from the first n points, made larger by "more" pixels, with a soft edge.</summary>
        void Shape(int n, Color c, float more)
        {
            var none = c; none.a = 0; var mid = Vector2.zero; for (int i = 0; i < n; i++) mid += pts[i]; mid /= n; int m = Dot(mid, c);
            for (int i = 0; i < n; i++)
            {
                Vector2 e = pts[i] - pts[(i + n - 1) % n], f = pts[(i + 1) % n] - pts[i], u = new Vector2(e.y, -e.x).normalized, w = new Vector2(f.y, -f.x).normalized; if (Vector2.Dot(u, pts[i] - mid) < 0) { u = -u; w = -w; }
                var d = (u + w) / Mathf.Max(.45f, 1 + Vector2.Dot(u, w)); Dot(pts[i] + d * more, c); Dot(pts[i] + d * (more + line), none);
            }
            for (int i = 0; i < n; i++) { int p = m + 1 + i * 2, q = m + 1 + (i + 1) % n * 2; vh.AddTriangle(m, p, q); vh.AddTriangle(p, p + 1, q + 1); vh.AddTriangle(p, q + 1, q); }
        }
        void Arrow(Vector2 tip, float h)
        {
            for (int k = 0; k < 2; k++)
            {
                var c = With(k == 0 ? Dark : Tone, k == 0 ? .85f : 1); float more = k == 0 ? Mathf.Max(1.5f, h * .07f) : 0;
                pts[0] = tip + new Vector2(-.16f, .48f) * h; pts[1] = tip + new Vector2(-.16f, 1) * h; pts[2] = tip + new Vector2(.16f, 1) * h; pts[3] = tip + new Vector2(.16f, .48f) * h; Shape(4, c, more);
                pts[0] = tip; pts[1] = tip + new Vector2(-.42f, .52f) * h; pts[2] = tip + new Vector2(.42f, .52f) * h; Shape(3, c, more);
            }
        }
    }
}
