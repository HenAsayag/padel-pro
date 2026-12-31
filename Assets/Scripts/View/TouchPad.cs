using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Padel
{
    /// <summary>On-screen controls as in a football game: a floating stick for the left thumb, a large red Hit button and a smaller Smash button beside it for the right one.
    /// Holding a button loads the shot, letting go plays it. The thumb can slide from one button to the other, or up for a lob, and the power goes on.
    /// Learned shots come out of the Hit button by themselves; its sign then says which one. The left thumb aims. A finger on the far court puts the soft shot exactly there.</summary>
    public class TouchPad : MonoBehaviour
    {
        /// <summary>One shot beside the plain hit. Mid and half: the direction in which the thumb slides to it, in degrees, 0 is to the right, 90 up. At and Size: its place and radius beside the Hit button. Far: how far the thumb slides before it counts.</summary>
        public class Way { public Ask ask; public float mid, half, size, far, lit; public Vector2 at; public Image icon; public Text text; }
        class Key : Pen
        {   // the two buttons, and the power as a thin ring around the one that is held
            public const float Knob = 98, Small = 74; public TouchPad pad; public float Charge, Press; public bool Held; public Color Fill = Color.white;
            static readonly Color Night = new Color(.035f, .040f, .055f);
            protected override void Draw()
            {
                edge = 1.4f; var none = Vector2.zero; var s = pad.ways[1]; bool lob = pad.choice == 0, smash = pad.choice == 1; float grow = 1 + .05f * s.lit * (smash ? 1 : 0), all = Mathf.PI * 2;
                Haze(new Vector2(0, -5), Knob * .9f, Knob * 1.24f, new Color(0, 0, 0, .34f)); Haze(s.at + new Vector2(0, -4), Small * .9f, Small * 1.24f, new Color(0, 0, 0, .28f));
                Blob(none, Knob, Color.Lerp(Ui.Accent, new Color(1, .40f, .32f), smash ? 0 : Press), 56); Slice(none, Knob - 4.5f, Knob - 1.5f, 0, all, new Color(1, 1, 1, .85f), 56);
                Blob(s.at, Small * grow, Color.Lerp(new Color(Night.r, Night.g, Night.b, .74f), Color.white, smash ? s.lit : 0), 48); Slice(s.at, Small * grow - 4, Small * grow - 1.5f, 0, all, Color.Lerp(new Color(1, 1, 1, .62f), Lit, smash ? 0 : s.lit), 48); if (!smash && s.lit > .01f) Haze(s.at, Small, Small * (1.12f + .24f * s.lit), new Color(Lit.r, Lit.g, Lit.b, .42f * s.lit));
                var up = pad.ways[0]; float a = Mathf.Max(up.lit, .45f * (1 - Press)); var tip = new Vector2(0, Knob + 26 + 6 * up.lit); var ink = new Color(1, 1, 1, a); chevron[0] = tip + new Vector2(-17, -11); chevron[1] = tip; chevron[2] = tip + new Vector2(17, -11); Line(chevron, 3, 5, ink);
                if (!Held) return; var o = smash ? s.at : none; float r = (smash ? Small * grow : Knob) + 9; const float top = Mathf.PI / 2; Slice(o, r, r + 9, 0, all, new Color(Night.r, Night.g, Night.b, .55f), 72); Slice(o, r, r + 9, top - all * MatchSim.SweetHigh, top - all * MatchSim.SweetLow, new Color(.28f, .96f, .36f, .45f), 24); if (Charge > .01f) Slice(o, r, r + 9, top - all * Charge, top, Fill, 60);
            }
            readonly Vector2[] chevron = new Vector2[3];
        }
        static readonly Color Lit = new Color(.93f, 1f, .22f);
        readonly List<Way> ways = new List<Way>(); Key key; readonly Dictionary<Ask, Image> signs = new Dictionary<Ask, Image>(); float turned; RectTransform wheel, racket, root, ring, knob, pause, wave; Image power, waveImage; float pulse, pulse2, waveAge = 9, tilt, squash = 1, spring; Text hit; Canvas canvas; int stick = -1, softFinger = -1, finger = -1, choice = -1; Vector2 softLast, origin, from, pull; static Sprite disc, hoop;
        const float Radius = 95;
        public bool On { get; private set; } public Vector2 Move { get; private set; }
        /// <summary>What the held button will give; the racket on it becomes the sign of that shot.</summary>
        public Ask Coming; /// <summary>Says whether a point of the screen lies on the far court: a finger there is always the soft shot, also on the left half.</summary>
        public System.Func<Vector2, bool> Far; /// <summary>The colour of the mark. The finger covers the mark itself, so the ring around it says whether an opponent gets there.</summary>
        public Color SoftColor = Color.white; public bool Soft => softFinger >= 0; /// <summary>A finger holds the mark of the soft shot: where it is on the screen and how far it moved since the last picture, in canvas units.</summary>
        public Vector2 SoftPx { get; private set; } public Vector2 Drag { get; private set; }
        /// <summary>The ball that comes can be smashed: the Smash button glows.</summary>
        public bool SmashNow;
        /// <summary>Again: the finger was already down and only chose another shot.</summary>
        public bool Again { get; private set; } public bool Press { get; private set; } public bool Release { get; private set; } public bool Cancel { get; private set; } public bool Pause { get; private set; } public bool Tap { get; private set; } public Ask Ask { get; private set; }

        public static Sprite Disc
        {
            get
            {
                if (disc) return disc; const int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, true); var c = new Color32[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = new Vector2(x - 63.5f, y - 63.5f).magnitude; c[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(62.5f - d)); }
                t.SetPixels32(c); t.Apply(true); return disc = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
            }
        }
        /// <summary>A thin round line.</summary>
        static Sprite Hoop
        {
            get
            {
                if (hoop) return hoop; const int n = 256; var t = new Texture2D(n, n, TextureFormat.RGBA32, true); var c = new Color32[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = new Vector2(x - 127.5f, y - 127.5f).magnitude; c[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(126 - d) * Mathf.Clamp01(d - 121)); }
                t.SetPixels32(c); t.Apply(true); return hoop = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
            }
        }

        public void Build(Canvas c)
        {
            canvas = c; root = new GameObject("Touch controls", typeof(RectTransform)).GetComponent<RectTransform>(); root.SetParent(c.transform, false); root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero; root.SetAsFirstSibling();
            wheel = Ui.Node(root, "Hit button", new Vector2(1, 0), Vector2.zero, Vector2.one); wheel.pivot = Vector2.one * .5f; key = wheel.gameObject.AddComponent<Key>(); key.pad = this; key.raycastTarget = false; key.maskable = false;
            wave = Dot("Wave", Color.white, 10, Vector2.zero, Vector2.zero); waveImage = wave.GetComponent<Image>(); waveImage.sprite = Hoop; waveImage.color = Color.clear; racket = Ui.Sign(wheel, 0, Vector2.one * .5f, Vector2.zero, 108, Color.white).rectTransform; hit = Ui.Label(wheel, "Hit", 25, Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, new Vector2(0, -62), new Vector2(110, 32), true);
            var back = Dot("Track", new Color(0, 0, 0, .35f), 10, Vector2.zero, Vector2.zero); back.GetComponent<Image>().sprite = Art("TouchRing"); power = Dot("Power", Color.white, 10, new Vector2(.5f, .5f), Vector2.zero).GetComponent<Image>(); power.sprite = Art("TouchRing"); power.type = Image.Type.Filled; power.fillMethod = Image.FillMethod.Radial360; power.fillOrigin = (int)Image.Origin360.Top; power.transform.SetParent(back, false); back.gameObject.SetActive(false);
            ring = Dot("Stick", new Color(.035f, .040f, .055f, .34f), Radius * 2.2f, Vector2.zero, new Vector2(230, 230)); Around(ring, Radius * 2.2f, .5f); knob = Dot("Knob", new Color(1, 1, 1, .92f), 82, Vector2.zero, new Vector2(230, 230));
            pause = Dot("Pause", new Color(.035f, .040f, .055f, .66f), 92, new Vector2(0, 1), new Vector2(74, -74)); Around(pause, 92, .55f); foreach (int s in new[] { -1, 1 }) Ui.Box(pause, "Bar", Vector2.one * .5f, new Vector2(s * 10, 0), new Vector2(8, 32), Color.white, false);
            
            void Around(RectTransform p, float size, float a) { var h = Dot("Line", new Color(1, 1, 1, a), size, Vector2.one * .5f, Vector2.zero); h.GetComponent<Image>().sprite = Hoop; h.SetParent(p, false); }
            Ways(); root.gameObject.SetActive(false);
        }
        /// <summary>Lob and smash beside the plain hit, and the signs that the racket can turn into.</summary>
        void Ways()
        {
            if (ways.Count > 0) return; Vector2 beside = Quaternion.Euler(0, 0, 160) * new Vector3(208, 0);
            var lob = new Way { ask = Ask.Lob, mid = 84, half = 42, far = 52, size = 0, at = new Vector2(0, Key.Knob + 62) }; lob.text = Ui.Label(wheel, "Lob", 27, Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, lob.at, new Vector2(110, 34), true, true); ways.Add(lob);
            var smash = new Way { ask = Ask.Smash, mid = 160, half = 34, far = 96, size = Key.Small, at = beside }; smash.icon = Ui.Sign(wheel, Ui.SmashSign, Vector2.one * .5f, beside + new Vector2(0, 11), 74, Color.white); smash.text = Ui.Label(wheel, "Smash", 21, Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, beside + new Vector2(0, -40), new Vector2(110, 28), true); ways.Add(smash);
            racket.SetAsLastSibling(); foreach (var (a, k) in new[] { (Ask.Smash, Ui.SmashSign), (Ask.Spin, Ui.SpinSign), (Ask.Wall, Ui.SpinSign + 1), (Ask.Legs, Ui.SpinSign + 2) }) { var m = Ui.Sign(wheel, k, Vector2.one * .5f, Vector2.zero, 100, Color.clear); signs[a] = m; }
        }
        static Sprite Art(string n) { var t = Resources.Load<Texture2D>(n); return Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * .5f); }
        RectTransform Dot(string n, Color c, float size, Vector2 anchor, Vector2 pos) { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(root, false); var m = g.AddComponent<Image>(); m.sprite = Disc; m.color = c; m.raycastTarget = false; var r = m.rectTransform; r.sizeDelta = Vector2.one * size; r.anchorMin = r.anchorMax = anchor; r.anchoredPosition = pos; return r; }

        /// <summary>Shows or hides the controls. Hiding also drops whatever the fingers were doing.</summary>
        public void Show(bool on) { if (on == On) return; On = on; root.gameObject.SetActive(on); if (!on) Drop(); else { Ways(); Animate(false, 0, 0); } }
        void Drop() { stick = softFinger = finger = choice = -1; Move = Drag = pull = Vector2.zero; Press = Release = Pause = Tap = Again = false; Cancel = false; ring.anchoredPosition = knob.anchoredPosition = new Vector2(230, 230); }
        void OnApplicationFocus(bool f) { if (!f && On) { bool held = softFinger >= 0 || finger >= 0; Drop(); Cancel = held; } }

        /// <summary>Life of the buttons: the racket leans with the thumb, the held button shows the power around it. The word for the lob glows while both opponents are at the net, the Smash button while the ball is high enough.</summary>
        public void Animate(bool lob, float charge, float dt)
        {
            if (!On) return; Ways(); pulse = lob ? pulse + dt * 6 : 0; pulse2 = SmashNow ? pulse2 + dt * 6 : 0; bool held = finger >= 0; dt = Mathf.Min(dt, .033f);
            float gone = Mathf.Max(0, (Screen.width - Screen.safeArea.xMax) / canvas.scaleFactor - 26); wheel.anchoredPosition = new Vector2(-172 - gone, 182);
            for (int i = 0; i < ways.Count; i++)
            {
                var w = ways[i]; bool on = held && i == choice; float want = on ? 1 : w.ask == Ask.Lob ? lob ? .75f + .25f * Mathf.Sin(pulse) : held && choice < 0 ? .5f : 0 : SmashNow ? .7f + .3f * Mathf.Sin(pulse2) : 0; w.lit = Mathf.MoveTowards(w.lit, want, dt * 12);
                if (w.ask == Ask.Lob) { w.text.color = new Color(1, 1, 1, w.lit); w.text.transform.localScale = Vector3.one * (on ? 1.2f : 1); } else { var c = on && w.lit > .5f ? Ui.Ink : Color.white; w.icon.color = w.text.color = c; }
            }
            bool plain = held && choice != 1; tilt = Mathf.LerpAngle(tilt, -32 - (plain ? Mathf.Clamp(pull.x, -60, 60) * .5f : 0), 1 - Mathf.Exp(-18 * dt)); spring += (((plain ? .92f : 1) - squash) * 420 - spring * 17) * dt; squash += spring * dt; var mid = new Vector2(0, 12);
            racket.anchoredPosition = mid; racket.localRotation = Quaternion.Euler(0, 0, tilt); racket.localScale = Vector3.one * squash;
            var sign = held && choice < 0 && signs.TryGetValue(Coming, out var now) ? now : null; turned = Mathf.MoveTowards(turned, sign ? 1 : 0, dt * 9); racket.GetComponent<Image>().color = new Color(1, 1, 1, 1 - turned); foreach (var m in signs.Values) { m.color = new Color(1, 1, 1, m == sign ? turned : Mathf.Min(turned, Mathf.MoveTowards(m.color.a, 0, dt * 14))); m.rectTransform.anchoredPosition = mid; m.transform.localScale = Vector3.one * squash * (.7f + .3f * turned); }
            key.Press = Mathf.MoveTowards(key.Press, held ? 1 : 0, dt * 9); key.Held = held; key.Charge = charge; key.Fill = charge < MatchSim.SweetLow ? Color.Lerp(Color.white, new Color(1, .93f, .28f), charge) : new Color(.28f, .96f, .36f); key.SetVerticesDirty();
            var track = (RectTransform)power.transform.parent; track.gameObject.SetActive(Soft); if (Soft) { track.anchoredPosition = softLast; track.sizeDelta = power.rectTransform.sizeDelta = Vector2.one * 250; power.rectTransform.anchoredPosition = Vector2.zero; power.fillAmount = charge; power.color = SoftColor; }
            waveAge += dt * 2.6f; waveImage.color = new Color(1, 1, 1, waveAge < 1 ? .8f * (1 - waveAge) : 0); wave.localScale = Vector3.one * (1 + waveAge * .7f);
        }
        void Wave(Vector2 at) { waveAge = 0; wave.anchoredPosition = at; wave.sizeDelta = Vector2.one * 210; }

        /// <summary>Screen position of a control, for the automatic check: the Hit button for Ask.Any, otherwise the place of that shot.</summary>
        public Vector2 Where(Ask a) { Vector2 c = wheel.position; foreach (var w in ways) if (w.ask == a) c += w.at * canvas.scaleFactor; return c; }
        public Vector2 PauseAt => pause.position; public Ask Chosen => finger < 0 || choice < 0 ? Ask.Any : ways[choice].ask; public int WayCount => ways.Count;

        /// <summary>The shot the thumb has slid to, or -1 for the plain hit. A shot is left a little later than it was entered, so nothing flickers.</summary>
        int Pointed()
        {
            float d = pull.magnitude, a = Mathf.Atan2(pull.y, pull.x) * Mathf.Rad2Deg; if (choice >= 0 && d > ways[choice].far * .65f && Mathf.Abs(Mathf.DeltaAngle(a, ways[choice].mid)) < ways[choice].half + 7) return choice;
            for (int i = 0; i < ways.Count; i++) if (d >= ways[i].far && Mathf.Abs(Mathf.DeltaAngle(a, ways[i].mid)) < ways[i].half) return i; return -1;
        }
        void Choose(bool first) { int to = Pointed(); if (to == choice && !first) return; choice = to; Press = true; Again = !first; Ask = choice < 0 ? Ask.Any : ways[choice].ask; }

        public void Read()
        {
            Press = Release = Pause = Tap = Again = false; Cancel = false; Drag = Vector2.zero; if (!On) return;
            var ts = Touchscreen.current; if (ts == null) return; float k = canvas.scaleFactor, w = Screen.width / k; bool stickAlive = false, softAlive = false, alive = false; Vector2 centre = (Vector2)wheel.position / k;
            foreach (var t in ts.touches)
            {
                var ph = t.phase.ReadValue(); if (ph == UnityEngine.InputSystem.TouchPhase.None) continue; int id = t.touchId.ReadValue(); Vector2 px = t.position.ReadValue(), p = px / k; bool ended = ph == UnityEngine.InputSystem.TouchPhase.Ended, gone = ph == UnityEngine.InputSystem.TouchPhase.Canceled;
                if (id == stick) { if (!ended && !gone) { stickAlive = true; var d = p - origin; if (d.magnitude > Radius) origin += d - d.normalized * Radius; Move = Dead(Vector2.ClampMagnitude(d / Radius, 1)); ring.anchoredPosition = origin; knob.anchoredPosition = origin + Move * Radius; } continue; }
                if (id == softFinger) { if (gone) { Cancel = true; softFinger = -1; } else if (ended) { Release = true; softFinger = -1; } else { softAlive = true; Drag += p - softLast; softLast = p; SoftPx = px; } continue; }
                if (id == finger) { if (gone) { Cancel = true; finger = -1; } else { pull = p - from; Choose(false); if (ended) { Release = true; finger = -1; } else alive = true; } continue; }
                if (!(ph == UnityEngine.InputSystem.TouchPhase.Began || t.press.wasPressedThisFrame) || ended || gone) continue;
                if (((Vector2)pause.position - px).magnitude < 76 * k) { Pause = true; continue; }
                var smash = ways[1]; float away = (p - centre).magnitude; bool small = (p - centre - smash.at).magnitude < smash.size + 16, far = Far != null && softFinger < 0 && Far(px), busy = finger >= 0 || softFinger >= 0;
                if (away < Key.Knob + 24 || small || !far && p.x >= w * .5f)
                {   // the Smash button: that shot at once. Everywhere else on this half: the plain hit, and the thumb slides from there
                    Tap = true; if (busy) continue; finger = id; alive = true; choice = -1; bool own = small && away > Key.Knob; from = own ? centre : p; pull = own ? smash.at : Vector2.zero; Choose(true); Wave(own ? centre + smash.at : away < Key.Knob + 24 ? centre : p);
                }
                else if (far) { Tap = true; if (busy) continue; softFinger = id; softLast = p; SoftPx = px; softAlive = true; Press = true; Ask = Ask.Drop; Wave(p); }
                else if (stick < 0) { stick = id; stickAlive = true; origin = p; Move = Vector2.zero; }
            }
            if (softFinger >= 0 && !softAlive) { softFinger = -1; Cancel = true; } if (finger >= 0 && !alive) { finger = -1; Cancel = true; } if (finger < 0) choice = -1;
            if (!stickAlive && stick >= 0) { stick = -1; Move = Vector2.zero; ring.anchoredPosition = knob.anchoredPosition = new Vector2(230, 230); }
        }
        static Vector2 Dead(Vector2 v) => v.magnitude < .16f ? Vector2.zero : v;
    }
}
