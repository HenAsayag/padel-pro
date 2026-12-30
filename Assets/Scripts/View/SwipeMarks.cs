using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Padel
{
    /// <summary>What lies on the court while somebody plays by taps and swipes: the disc of the range around the feet, and three arrow heads with a thin line at the tapped place.</summary>
    public class GroundMarks
    {
        readonly Transform disc, goal; readonly LineRenderer ring, way; readonly Transform[] heads = new Transform[3]; readonly Material fill, line, arrow, thread; float radius, goalAge; Vector3 last;
        public float Shown => radius;
        public GroundMarks(Material m)
        {
            Material New() => new Material(m); fill = New(); line = New(); arrow = New(); thread = New();
            Transform Flat(string n, Vector3[] v, int[] t, Material mat) { var g = new GameObject(n); var mesh = new Mesh { vertices = v, triangles = t }; mesh.RecalculateBounds(); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g.transform; }
            const int n = 56; var c = new Vector3[n + 1]; var k = new int[n * 3]; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; c[i + 1] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); k[i * 3] = 0; k[i * 3 + 1] = (i + 1) % n + 1; k[i * 3 + 2] = i + 1; }
            disc = Flat("Range", c, k, fill); ring = Line("Range edge", n, true, line); for (int i = 0; i < n; i++) ring.SetPosition(i, c[i + 1]); ring.transform.SetParent(disc, false); ring.widthMultiplier = .05f;
            goal = new GameObject("Tapped place").transform; for (int i = 0; i < 3; i++) { heads[i] = Flat("Arrow head", new[] { new Vector3(0, 0, 0), new Vector3(-.17f, 0, .30f), new Vector3(.17f, 0, .30f) }, new[] { 0, 1, 2 }, arrow); heads[i].SetParent(goal, false); }
            way = Line("Way", 2, false, thread); way.useWorldSpace = true; way.widthMultiplier = .035f; Hide();
        }
        static LineRenderer Line(string n, int count, bool loop, Material m) { var l = new GameObject(n).AddComponent<LineRenderer>(); l.useWorldSpace = false; l.loop = loop; l.positionCount = count; l.sharedMaterial = m; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.alignment = LineAlignment.View; return l; }
        public void Hide() { radius = 0; disc.gameObject.SetActive(false); goal.gameObject.SetActive(false); way.gameObject.SetActive(false); }

        /// <summary>want: radius in metres, 0 when nothing is to be struck. It opens softly and falls into the feet at once when the person swipes.</summary>
        public void Range(Vector3 feet, float want, bool prime, bool late, float dt)
        {
            radius = Mathf.Lerp(radius, want, 1 - Mathf.Exp(-(want < .01f ? 22 : 13) * dt)); bool on = radius > .06f; if (disc.gameObject.activeSelf != on) disc.gameObject.SetActive(on); if (!on) return; float beat = prime ? .5f + .5f * Mathf.Sin(Time.time * 13) : 0;
            disc.position = new Vector3(feet.x, .016f, feet.z); disc.localScale = Vector3.one * radius * (1 + .035f * beat); ring.widthMultiplier = prime ? .075f : .045f; var c = prime ? new Color(1f, .86f, .25f) : late ? new Color(1f, .62f, .5f) : Color.white; fill.color = new Color(c.r, c.g, c.b, prime ? .26f + .10f * beat : .20f); line.color = new Color(c.r, c.g, c.b, .92f);
        }
        /// <summary>The tapped place: the heads run together there and stay until the player arrives.</summary>
        public void Goal(bool on, Vector3 at, Vector3 feet, bool queued, float dt)
        {
            on &= new Vector2(at.x - feet.x, at.z - feet.z).magnitude > .3f; if (goal.gameObject.activeSelf != on) { goal.gameObject.SetActive(on); way.gameObject.SetActive(on); goalAge = 0; } if (!on) return; if ((at - last).sqrMagnitude > .01f) goalAge = 0; last = at; goalAge += dt;
            float open = .12f + .75f * Mathf.Exp(-goalAge * 11) + .05f * Mathf.Sin(goalAge * 9), a = queued ? .55f : 1; goal.position = new Vector3(at.x, .018f, at.z); for (int i = 0; i < 3; i++) { heads[i].localRotation = Quaternion.Euler(0, i * 120, 0); heads[i].localPosition = heads[i].localRotation * Vector3.forward * open; }
            arrow.color = new Color(1, 1, 1, .95f * a); thread.color = new Color(1, 1, 1, .38f * a); way.SetPosition(0, new Vector3(feet.x, .015f, feet.z)); way.SetPosition(1, new Vector3(at.x, .015f, at.z));
        }
    }

    /// <summary>What a swipe leaves on the picture: the light trail of the finger, the power beside the player with the most that is under control now, the name of the stroke and the sign of a chance.</summary>
    public class SwipeInk : Pen
    {
        class Trail { public readonly List<Vector2> P = new List<Vector2>(); public float Age; public bool Live; }
        readonly List<Trail> trails = new List<Trail>(); readonly List<Vector2> smooth = new List<Vector2>(); Text word, bang; float power, limit, bar, wordAge = 9; Vector2 body; float u = 1, side = 1; public Color Ink = new Color(.25f, .92f, 1f);
        const float Stay = .55f;
        public static SwipeInk Make(Transform page)
        {
            var g = new GameObject("Swipes"); g.transform.SetParent(page, false); var k = g.AddComponent<SwipeInk>(); k.raycastTarget = false; k.maskable = false; var t = k.rectTransform; t.anchorMin = t.anchorMax = t.pivot = Vector2.zero; t.anchoredPosition = Vector2.zero; t.sizeDelta = Vector2.one;
            Text L(string n, int size, Color c) { var l = Ui.Label(g.transform, "", size, c, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, new Vector2(600, 120), true, true); l.name = n; l.rectTransform.pivot = Vector2.one * .5f; return l; }
            k.word = L("Stroke", 24, Color.white); k.bang = L("Chance", 60, new Color(1f, .86f, .25f)); g.SetActive(false); return k;
        }
        public void Hide() { trails.Clear(); bar = 0; wordAge = 9; if (gameObject.activeSelf) gameObject.SetActive(false); }
        public void Trace(IReadOnlyList<Vector2> p) { var t = trails.Find(x => x.Live); if (t == null) trails.Add(t = new Trail { Live = true }); t.P.Clear(); for (int i = 0; i < p.Count; i++) t.P.Add(p[i]); t.Age = 0; }
        /// <summary>The finger is up: the line stays for a moment. keep false: it was no swipe.</summary>
        public void Done(bool keep) { for (int i = trails.Count - 1; i >= 0; i--) if (trails[i].Live) { if (keep) trails[i].Live = false; else trails.RemoveAt(i); } }
        public void Name(string s) { Ui.Put(word, s); wordAge = 0; }

        /// <summary>head, feet: places of the player on the screen. swing: power of the swipe or below 0; most: what stays under control.</summary>
        public void Step(Vector2 head, Vector2 feet, float swing, float most, bool chance, float right, float dt)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true); u = UnityEngine.Screen.height / 900f * (Ui.Touch ? 1.2f : 1); body = new Vector2((head.x + feet.x) * .5f, (head.y + feet.y) * .5f); if (bar <= 0) side = right; if (swing >= 0) { power = swing; limit = most; } bar = Mathf.MoveTowards(bar, swing >= 0 ? 1 : 0, dt * (swing >= 0 ? 14 : 3.5f));
            for (int i = trails.Count - 1; i >= 0; i--) if (!trails[i].Live && (trails[i].Age += dt) > Stay) trails.RemoveAt(i);
            wordAge += dt; float seen = Mathf.Clamp01((1.15f - wordAge) * 5); word.color = new Color(1, 1, 1, seen); Size(word, 25 * u); word.rectTransform.anchoredPosition = Round(head + new Vector2(0, (34 + 14 * Mathf.Min(1, wordAge * 5)) * u));
            float t = Time.time; Ui.Put(bang, chance ? "!" : ""); Size(bang, 68 * u); bang.rectTransform.localScale = Vector3.one * (1 + .16f * Mathf.Sin(t * 14)); bang.rectTransform.localRotation = Quaternion.Euler(0, 0, 7 * Mathf.Sin(t * 19)); bang.rectTransform.anchoredPosition = Round(head + new Vector2(0, 62 * u)); SetVerticesDirty();
        }
        static void Size(Text t, float s) { int k = Mathf.RoundToInt(s); if (t.fontSize != k) t.fontSize = k; } static Vector2 Round(Vector2 v) => new Vector2(Mathf.Round(v.x), Mathf.Round(v.y));

        protected override void Draw()
        {
            edge = Mathf.Max(1, u);
            foreach (var t in trails)
            {   // thin where the finger came down, wide and round where it is now; afterwards it goes out from its start
                if (t.P.Count < 2) continue; Smooth(t.P); float gone = t.Live ? 0 : Mathf.Clamp01(t.Age / Stay); int n = smooth.Count, first = Mathf.Min(n - 2, (int)(gone * gone * n)); float a = t.Live ? 1 : 1 - gone * gone, w = 17 * u;
                Line(smooth, first, n - first, w * 1.9f, new Color(Ink.r, Ink.g, Ink.b, 0), new Color(Ink.r, Ink.g, Ink.b, .28f * a), false, .12f); Line(smooth, first, n - first, w, new Color(Ink.r, Ink.g, Ink.b, .10f * a), new Color(Ink.r, Ink.g, Ink.b, .95f * a), false, .10f); Blob(smooth[n - 1], w * .5f, new Color(Ink.r, Ink.g, Ink.b, .95f * a), 20); Blob(smooth[n - 1], w * .26f, new Color(1, 1, 1, .9f * a), 16);
            }
            if (bar > 0)
            {
                float w = 11 * u, h = 92 * u, x = Mathf.Round(body.x + side * 46 * u - w * .5f), y = Mathf.Round(body.y - h * .5f), top = y + h * Mathf.Clamp01(power), cap = y + h * Mathf.Clamp01(limit); Color F(Color c, float k = 1) { c.a *= bar * k; return c; }
                var back = F(new Color(.03f, .035f, .05f, .80f)); Bar(x - 3 * u, x + w + 3 * u, y - 3 * u, y + h + 3 * u, back, back); var blue = F(new Color(.20f, .62f, 1f)); if (Mathf.Min(top, cap) > y + 1) Bar(x, x + w, y, Mathf.Min(top, cap), blue, blue); if (top > cap + 1) { var red = F(new Color(1f, .30f, .20f)); Bar(x, x + w, cap, top, red, red); }
                if (limit < .97f) Bar(x - 5 * u, x + w + 5 * u, cap - 1.2f * u, cap + 1.2f * u, F(Color.white), F(Color.white));
            }
        }
        /// <summary>A soft line through the points a finger was seen at.</summary>
        void Smooth(List<Vector2> p)
        {
            smooth.Clear(); int n = p.Count; for (int i = 0; i < n - 1; i++) { Vector2 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(n - 1, i + 2)]; int m = Mathf.Clamp((int)((c - b).magnitude / (12 * u)), 1, 12); for (int k = 0; k < m; k++) { float t = k / (float)m; smooth.Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - 3 * c + d - a) * t * t * t)); } } smooth.Add(p[n - 1]);
        }
    }
}
