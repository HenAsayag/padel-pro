using UnityEngine;

namespace Padel
{
    /// <summary>One clean point on the far court: the place where the ball will come down. White while the stroke loads, pale green when it is loaded, green in the best moment to let go.
    /// The faint light around it is the area the ball may land in, so it gets smaller when the player stands well and lets go in time.
    /// It is drawn straight on the screen over the finished picture, so it stays sharp while it moves, on every device.</summary>
    public class Reticle : Pen
    {
        /// <summary>At: place on the ground. Size: radius in metres in which the ball may land. Core: colour of the point.</summary>
        public Camera Eye; public Vector3 At; public float Size = 1; public Color Core = Color.white;
        static readonly Color Dark = new Color(.02f, .03f, .05f); const float Point = .17f; float age; Vector2 mid;

        public static Reticle Make(Camera eye)
        {
            var cv = new GameObject("Marks").AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = -5;      // one unit is one pixel, below all other pages
            var g = new GameObject("Point"); g.transform.SetParent(cv.transform, false); var k = g.AddComponent<Reticle>(); k.Eye = eye; k.raycastTarget = false; k.maskable = false; var t = k.rectTransform; t.anchorMin = t.anchorMax = t.pivot = Vector2.zero; t.anchoredPosition = Vector2.zero; t.sizeDelta = Vector2.one; g.SetActive(false); return k;
        }
        public bool On { get => gameObject.activeSelf; set { if (gameObject.activeSelf == value) return; gameObject.SetActive(value); if (value) age = 0; } }
        public void Show() { On = true; age += Time.deltaTime; SetVerticesDirty(); }

        // the canvas asks for the shape after the camera has moved, so the point never lags behind the ground
        protected override void Draw()
        {
            if (!Eye) return; float px = Mathf.Max(1, UnityEngine.Screen.height / 900f) * (Ui.Touch ? 1.35f : 1), pop = 1 + .7f * Mathf.Exp(-age * 16); mid = Eye.WorldToScreenPoint(At); edge = px;
            var one = new Vector2((Px(At + Eye.transform.right) - mid).magnitude, 0); one.y = Mathf.Max((Px(At + Vector3.forward) - Px(At - Vector3.forward)).magnitude * .5f, one.x * .42f);      // pixels of one metre; far away the court is seen very flat, the point never is
            float r = Mathf.Max(one.x * Point, 8.5f * px) * pop, flat = Mathf.Max(.62f, one.y / one.x); Oval(r * 1.1f, Mathf.Max(one.x * Size, r * 2.1f), one.y / one.x, new Color(Core.r, Core.g, Core.b, .26f)); Oval(r + 1.6f * px, r + 5 * px, flat, new Color(Dark.r, Dark.g, Dark.b, .62f)); Oval(r, r + px, flat, Core);
        }
        Vector2 Px(Vector3 w) => Eye.WorldToScreenPoint(w);
        /// <summary>A lying disc: full up to one radius, gone at the other.</summary>
        void Oval(float full, float gone, float flat, Color c)
        {
            const int n = 36; int m = Dot(mid, c); for (int i = 0; i < n; i++) { var d = Turn(i * Mathf.PI * 2 / n); d.y *= flat; Dot(mid + d * full, c); Dot(mid + d * gone, None(c)); }
            for (int i = 0; i < n; i++) { int p = m + 1 + i * 2, q = m + 1 + (i + 1) % n * 2; vh.AddTriangle(m, p, q); vh.AddTriangle(p, p + 1, q + 1); vh.AddTriangle(p, q + 1, q); }
        }
    }
}
