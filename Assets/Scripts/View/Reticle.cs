using UnityEngine;

namespace Padel
{
    /// <summary>The target on the far court: two thin rings around a point, lying on the ground, and a broken line that shows how the ball will come down there.
    /// It is drawn straight on the screen over the finished picture, so it stays sharp while it moves, on every device.</summary>
    public class Reticle : Pen
    {
        /// <summary>At: place on the ground. Size: radius in metres. Wave: 0..1, a ring that runs outwards, negative for none. Core: colour of the point in the middle.
        /// From: where the racket meets the ball; Speed and Above: pace and height over the net; Bend: how far the ball swings to the side.</summary>
        public Camera Eye; public Vector3 At, From; public float Size = 1, Glow = 1, Wave = -1, Speed = 16, Above = .3f, Bend; public bool Path = true; public Color Tone = Red, Core = Color.white;
        public static readonly Color Red = new Color(1f, .235f, .165f); static readonly Color Dark = new Color(.03f, .02f, .05f); const int N = 44, Turns = 40;
        readonly Vector2[] loop = new Vector2[Turns], way = new Vector2[N], piece = new Vector2[N + 2]; readonly float[] far = new float[N]; float flow;

        public static Reticle Make(Camera eye)
        {
            var cv = new GameObject("Marks").AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = -5;      // one unit is one pixel, below all other pages
            var g = new GameObject("Circle"); g.transform.SetParent(cv.transform, false); var k = g.AddComponent<Reticle>(); k.Eye = eye; k.raycastTarget = false; k.maskable = false; var t = k.rectTransform; t.anchorMin = t.anchorMax = t.pivot = Vector2.zero; t.anchoredPosition = Vector2.zero; t.sizeDelta = Vector2.one; g.SetActive(false); return k;
        }
        public bool On { get => gameObject.activeSelf; set { if (gameObject.activeSelf != value) gameObject.SetActive(value); } }
        public void Show() { On = true; flow += Time.deltaTime; SetVerticesDirty(); }

        // the canvas asks for the shape after the camera has moved, so the rings never lag behind the ground
        protected override void Draw()
        {
            if (!Eye || Glow <= .01f) return; float px = Mathf.Max(1, UnityEngine.Screen.height / 900f), wide = 2.3f * px; edge = px; mid = Px(At); half = new Vector2((Px(At + Eye.transform.right * Size) - mid).magnitude, 0); half.y = Mathf.Max((Px(At + Vector3.forward * Size) - Px(At - Vector3.forward * Size)).magnitude * .5f, half.x * .33f);
            if (Path) Way(px, 3.6f * px);
            Ring(1, wide + 2.4f * px, With(Dark, .24f)); Ring(.52f, wide + 2.4f * px, With(Dark, .24f)); if (Wave >= 0) Ring(1 + .8f * Wave, wide, With(Core, .85f * (1 - Wave)));
            Ring(1, wide, With(Tone, 1)); Ring(.52f, wide, With(Tone, 1)); Point(.20f, With(Core, 1));
        }
        /// <summary>Middle and half axes of the outer ring in pixels. Far away the court is seen so flat that the rings would run into each other, so they are never flatter than a third.</summary>
        Vector2 mid, half;
        Vector2 Px(Vector3 w) => Eye.WorldToScreenPoint(w);
        Color With(Color c, float a) { c.a = a * Glow; return c; }
        void Ring(float r, float wide, Color c) { for (int i = 0; i < Turns; i++) loop[i] = mid + Vector2.Scale(half, Turn(i * Mathf.PI * 2 / Turns)) * r; Line(loop, Turns, wide, c, true); }
        void Point(float r, Color c) { var o = mid; float x = Mathf.Max(edge * 3, half.x * r), y = Mathf.Max(edge * 1.8f, half.y * r); int m = Dot(o, c); for (int i = 0; i < 20; i++) { var d = Turn(i * Mathf.PI / 10); Dot(o + new Vector2(d.x * x, d.y * y), c); Dot(o + new Vector2(d.x * (x + edge), d.y * (y + edge)), None(c)); } for (int i = 0; i < 20; i++) { int p = m + 1 + i * 2, q = m + 1 + (i + 1) % 20 * 2; vh.AddTriangle(m, p, q); vh.AddTriangle(p, p + 1, q + 1); vh.AddTriangle(p, q + 1, q); } }

        /// <summary>The path in the air, from halfway to the net on to the target. It starts invisible and the pieces run towards the target.</summary>
        void Way(float px, float wide)
        {
            var flat = new Vector3(At.x - From.x, 0, At.z - From.z); float t = Mathf.Max(.18f, flat.magnitude / Speed), g = BallSim.Gravity, cross = From.z * At.z < 0 ? Mathf.Abs(From.z) / Mathf.Abs(From.z - At.z) : .3f;
            float High(float u) => Mathf.Lerp(From.y, 0, u) + .5f * g * t * t * u * (1 - u); for (int i = 0; i < 40 && High(cross) < BallSim.NetHeight(0) + Above; i++) t *= 1.06f;
            var side = Vector3.Cross(Vector3.up, flat).normalized; float first = cross * .5f; for (int i = 0; i < N; i++) { float u = Mathf.Lerp(first, 1, i / (N - 1f)); way[i] = Px(From + flat * u + Vector3.up * (High(u) - From.y) + side * (Bend * 4 * u * (1 - u))); }
            far[N - 1] = 0; for (int i = N - 2; i >= 0; i--) far[i] = far[i + 1] + (way[i + 1] - way[i]).magnitude; float all = far[0]; if (all < 8 * px) return; float on = 15 * px, step = 23 * px, move = Mathf.Repeat(flow * 60 * px, step);
            for (float e = -move; e < all; e += step)
            {   // one piece: from e to e + on, measured backwards from the target
                float a = Mathf.Max(0, e), b = Mathf.Min(all, e + on); if (b - a < 1) continue; int n = 0; piece[n++] = On2(b); for (int i = 0; i < N; i++) if (far[i] < b && far[i] > a) piece[n++] = way[i]; piece[n++] = On2(a);
                float Seen(float d) => Mathf.SmoothStep(0, 1, 1.25f * (1 - d / all)); float w = wide * Mathf.Lerp(1, .62f, a / all); Line(piece, 0, n, w + 2.4f * px, With(Dark, .20f * Seen(b)), With(Dark, .20f * Seen(a))); Line(piece, 0, n, w, With(Tone, Seen(b)), With(Tone, Seen(a)));
            }
        }
        /// <summary>The point of the path at a distance from the target.</summary>
        Vector2 On2(float d) { for (int i = N - 2; i >= 0; i--) if (far[i] >= d) return Vector2.Lerp(way[i + 1], way[i], (d - far[i + 1]) / Mathf.Max(.001f, far[i] - far[i + 1])); return way[0]; }
    }
}
