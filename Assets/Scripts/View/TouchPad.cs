using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Padel
{
    /// <summary>On-screen controls: a floating stick for the left thumb and one racket button for the right one. Holding the racket loads a normal hit;
    /// dragging it chooses another shot while the power goes on: up the lob, down the smash. Learned shots come out of the racket by themselves;
    /// its sign then says which one. A small key around the button names the two directions. The left thumb aims. A finger on the far court still puts the soft shot exactly there.</summary>
    public class TouchPad : MonoBehaviour
    {
        /// <summary>One direction of the racket button. Middle and half width of its part of the circle are in degrees, 0 is to the right, 90 up.</summary>
        public class Way { public Ask ask; public string name; public int sign; public float mid, half; public float lit; public Image icon; public Text text; }
        class Key : Pen
        {   // the button with its key: a dark ring with a part for every direction, and the power around it
            public const float Knob = 84, In = 98, Out = 206, Track = 214; public TouchPad pad; public float Charge, Press; public bool Held; public Color Fill = Color.white; public Vector2 Shift;
            protected override void Draw()
            {
                edge = 1.4f; var none = Vector2.zero; foreach (var w in pad.ways) Slice(none, In, Out, (w.mid - w.half) * Mathf.Deg2Rad, (w.mid + w.half) * Mathf.Deg2Rad, new Color(.035f, .040f, .055f, Mathf.Lerp(.78f, .86f, Press)), 34);      // lighter while no finger is on it, so the court shows through
                foreach (var w in pad.ways) if (w.lit > .01f) Slice(none, In, Out, (w.mid - w.half) * Mathf.Deg2Rad, (w.mid + w.half) * Mathf.Deg2Rad, new Color(1, 1, 1, .96f * w.lit), 28);
                foreach (var w in pad.ways) Slice(none, Out - 1.5f, Out + 1.5f, (w.mid - w.half) * Mathf.Deg2Rad, (w.mid + w.half) * Mathf.Deg2Rad, new Color(1, 1, 1, .55f), 34);
                if (Held)
                {
                    const float top = Mathf.PI / 2, all = Mathf.PI * 2; Slice(none, Track, Track + 13, 0, all, new Color(.03f, .035f, .05f, .62f), 72); if (!pad.gentle) Slice(none, Track, Track + 13, top - all * MatchSim.SweetHigh, top - all * MatchSim.SweetLow, new Color(.28f, .96f, .36f, .5f), 14);
                    if (Charge > .01f) Slice(none, Track, Track + 13, top - all * Charge, top, Fill, 60);
                }
                Slice(Shift, 0, Knob, 0, Mathf.PI * 2, Color.Lerp(Ui.Accent, new Color(1, .42f, .34f), Press), 48); Slice(Shift, Knob - 5, Knob - 2, 0, Mathf.PI * 2, new Color(1, 1, 1, .85f), 48);
            }
        }
        readonly List<Way> ways = new List<Way>(); Key key; readonly Dictionary<Ask, Image> signs = new Dictionary<Ask, Image>(); float turned; RectTransform wheel, racket, root, ring, knob, pause, wave; Image power, waveImage; float pulse, pulse2, waveAge = 9, tilt, squash = 1, spring; bool gentle; Canvas canvas; int stick = -1, softFinger = -1, finger = -1, choice = -1; Vector2 softLast, origin, from, pull; static Sprite disc, hoop;
        const float Radius = 95, Far1 = 46, Near1 = 30;
        /// <summary>Only the pause button: the rest of the screen belongs to taps and swipes.</summary>
        public bool Plain { get => plain; set { if (plain == value) return; plain = value; Drop(); Bare(); } } bool plain; void Bare() { if (!root) return; foreach (Transform t in root) if (t != pause) t.gameObject.SetActive(!plain && t != power.transform.parent); }
        public bool OnPause(Vector2 px) => ((Vector2)pause.position - px).magnitude < 76 * canvas.scaleFactor;
        public bool On { get; private set; } public Vector2 Move { get; private set; }
        /// <summary>What the held button will give; the racket on it becomes the sign of that shot.</summary>
        public Ask Coming; /// <summary>Says whether a point of the screen lies on the far court: a finger there is always the soft shot, also on the left half.</summary>
        public System.Func<Vector2, bool> Far; /// <summary>The colour of the mark. The finger covers the mark itself, so the ring around it says whether an opponent gets there.</summary>
        public Color SoftColor = Color.white; public bool Soft => softFinger >= 0; /// <summary>A finger holds the mark of the soft shot: where it is on the screen and how far it moved since the last picture, in canvas units.</summary>
        public Vector2 SoftPx { get; private set; } public Vector2 Drag { get; private set; }
        /// <summary>The ball that comes can be smashed: the part of the smash glows.</summary>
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
            wheel = Ui.Node(root, "Racket button", new Vector2(1, 0), Vector2.zero, Vector2.one); wheel.pivot = Vector2.one * .5f; key = wheel.gameObject.AddComponent<Key>(); key.pad = this; key.raycastTarget = false; key.maskable = false;
            wave = Dot("Wave", Color.white, 10, Vector2.zero, Vector2.zero); waveImage = wave.GetComponent<Image>(); waveImage.sprite = Hoop; waveImage.color = Color.clear; racket = Ui.Sign(wheel, 0, Vector2.one * .5f, Vector2.zero, 122, Color.white).rectTransform;
            var back = Dot("Track", new Color(0, 0, 0, .35f), 10, Vector2.zero, Vector2.zero); back.GetComponent<Image>().sprite = Art("TouchRing"); power = Dot("Power", Color.white, 10, new Vector2(.5f, .5f), Vector2.zero).GetComponent<Image>(); power.sprite = Art("TouchRing"); power.type = Image.Type.Filled; power.fillMethod = Image.FillMethod.Radial360; power.fillOrigin = (int)Image.Origin360.Top; power.transform.SetParent(back, false); back.gameObject.SetActive(false);
            ring = Dot("Stick", new Color(.035f, .040f, .055f, .34f), Radius * 2.2f, Vector2.zero, new Vector2(230, 230)); Around(ring, Radius * 2.2f, .5f); knob = Dot("Knob", new Color(1, 1, 1, .92f), 82, Vector2.zero, new Vector2(230, 230));
            pause = Dot("Pause", new Color(.035f, .040f, .055f, .66f), 92, new Vector2(0, 1), new Vector2(74, -74)); Around(pause, 92, .55f); foreach (int s in new[] { -1, 1 }) Ui.Box(pause, "Bar", Vector2.one * .5f, new Vector2(s * 10, 0), new Vector2(8, 32), Color.white, false);
            
            void Around(RectTransform p, float size, float a) { var h = Dot("Line", new Color(1, 1, 1, a), size, Vector2.one * .5f, Vector2.zero); h.GetComponent<Image>().sprite = Hoop; h.SetParent(p, false); }
            Ways(); Bare(); root.gameObject.SetActive(false);
        }
        /// <summary>The two directions of the button, and the signs that the racket can turn into.</summary>
        void Ways()
        {
            if (ways.Count > 0) return;
            void Add(Ask a, string s, int sign, float mid)
            {
                var at = new Vector2(Mathf.Cos(mid * Mathf.Deg2Rad), Mathf.Sin(mid * Mathf.Deg2Rad)) * (Key.In + Key.Out) * .5f; var w = new Way { ask = a, name = s, sign = sign, mid = mid, half = 62 };
                w.icon = Ui.Sign(wheel, sign, Vector2.one * .5f, at + new Vector2(0, 14), 60, Color.white); w.text = Ui.Label(wheel, s, 27, Color.white, TextAnchor.MiddleCenter, Vector2.one * .5f, at + new Vector2(0, -28), new Vector2(110, 30), true); ways.Add(w);
            }
            Add(Ask.Lob, "Lob", Ui.LobSign, 90); Add(Ask.Smash, "Smash", Ui.SmashSign, -90); racket.SetAsLastSibling();
            foreach (var (a, k) in new[] { (Ask.Smash, Ui.SmashSign), (Ask.Spin, Ui.SpinSign), (Ask.Wall, Ui.SpinSign + 1), (Ask.Legs, Ui.SpinSign + 2) }) { var m = Ui.Sign(wheel, k, Vector2.one * .5f, Vector2.zero, 112, Color.clear); signs[a] = m; }
        }
        static Sprite Art(string n) { var t = Resources.Load<Texture2D>(n); return Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * .5f); }
        RectTransform Dot(string n, Color c, float size, Vector2 anchor, Vector2 pos) { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(root, false); var m = g.AddComponent<Image>(); m.sprite = Disc; m.color = c; m.raycastTarget = false; var r = m.rectTransform; r.sizeDelta = Vector2.one * size; r.anchorMin = r.anchorMax = anchor; r.anchoredPosition = pos; return r; }

        /// <summary>Shows or hides the controls. Hiding also drops whatever the fingers were doing.</summary>
        public void Show(bool on) { if (on == On) return; On = on; root.gameObject.SetActive(on); if (!on) Drop(); else { Ways(); Animate(false, 0, 0); } }
        void Drop() { stick = softFinger = finger = choice = -1; Move = Drag = pull = Vector2.zero; Press = Release = Pause = Tap = Again = false; Cancel = false; ring.anchoredPosition = knob.anchoredPosition = new Vector2(230, 230); }
        void OnApplicationFocus(bool f) { if (!f && On) { bool held = softFinger >= 0 || finger >= 0; Drop(); Cancel = held; } }

        /// <summary>Life of the button: the racket follows the thumb and leans towards the chosen shot, the part under it lights up, and the ring around
        /// everything shows the power. The part of the lob glows while both opponents are at the net, the one of the smash while the ball is high enough.</summary>
        public void Animate(bool lob, float charge, float dt)
        {
            if (!On || plain) return; Ways(); pulse = lob ? pulse + dt * 6 : 0; pulse2 = SmashNow ? pulse2 + dt * 6 : 0; bool held = finger >= 0; dt = Mathf.Min(dt, .033f); gentle = false;
            float gone = Mathf.Max(0, (Screen.width - Screen.safeArea.xMax) / canvas.scaleFactor - 26); wheel.anchoredPosition = new Vector2(-262 - gone, 246);
            for (int i = 0; i < ways.Count; i++)
            {
                var w = ways[i]; bool on = held && i == choice; float want = on ? 1 : w.ask == Ask.Lob && lob ? .20f + .16f * Mathf.Sin(pulse) : w.ask == Ask.Smash && SmashNow ? .20f + .16f * Mathf.Sin(pulse2) : 0; w.lit = Mathf.MoveTowards(w.lit, want, dt * 12); bool ink = w.lit > .55f; var c = ink ? Ui.Ink : Color.white; w.icon.color = w.text.color = c; w.icon.transform.localScale = Vector3.one * (1 + (on ? .10f : 0));
            }
            var lean = held ? Vector2.ClampMagnitude(pull * .4f, 20) : Vector2.zero; key.Shift = Vector2.Lerp(key.Shift, lean, 1 - Mathf.Exp(-26 * dt)); tilt = Mathf.LerpAngle(tilt, -32 - (held ? Mathf.Clamp(pull.x, -60, 60) * .5f : 0), 1 - Mathf.Exp(-18 * dt)); spring += (((held ? .93f : 1) - squash) * 420 - spring * 17) * dt; squash += spring * dt;
            racket.anchoredPosition = key.Shift; racket.localRotation = Quaternion.Euler(0, 0, tilt); racket.localScale = Vector3.one * squash;
            var sign = held && choice < 0 && signs.TryGetValue(Coming, out var now) ? now : null; turned = Mathf.MoveTowards(turned, sign ? 1 : 0, dt * 9); racket.GetComponent<Image>().color = new Color(1, 1, 1, 1 - turned); foreach (var m in signs.Values) { m.color = new Color(1, 1, 1, m == sign ? turned : Mathf.Min(turned, Mathf.MoveTowards(m.color.a, 0, dt * 14))); m.rectTransform.anchoredPosition = key.Shift; m.transform.localScale = Vector3.one * squash * (.7f + .3f * turned); }
            key.Press = Mathf.MoveTowards(key.Press, held ? 1 : 0, dt * 9); key.Held = held; key.Charge = charge; key.Fill = gentle ? charge >= .5f ? new Color(.28f, .96f, .36f) : Color.white : charge < MatchSim.SweetLow ? Color.Lerp(Color.white, new Color(1, .93f, .28f), charge) : charge <= MatchSim.SweetHigh ? new Color(.28f, .96f, .36f) : new Color(1f, .34f, .24f); key.SetVerticesDirty();
            var track = (RectTransform)power.transform.parent; track.gameObject.SetActive(Soft); if (Soft) { track.anchoredPosition = softLast; track.sizeDelta = power.rectTransform.sizeDelta = Vector2.one * 250; power.rectTransform.anchoredPosition = Vector2.zero; power.fillAmount = charge; power.color = SoftColor; }
            waveAge += dt * 2.6f; waveImage.color = new Color(1, 1, 1, waveAge < 1 ? .8f * (1 - waveAge) : 0); wave.localScale = Vector3.one * (1 + waveAge * .7f);
        }
        void Wave(Vector2 at) { waveAge = 0; wave.anchoredPosition = at; wave.sizeDelta = Vector2.one * 210; }

        /// <summary>Screen position of a control, for the automatic check: the racket for Ask.Any, otherwise the part of that shot.</summary>
        public Vector2 Where(Ask a) { Vector2 c = wheel.position; foreach (var w in ways) if (w.ask == a) c += (Vector2)w.icon.transform.position - (Vector2)wheel.position; return c; }
        public Vector2 PauseAt => pause.position; public Ask Chosen => finger < 0 || choice < 0 ? Ask.Any : ways[choice].ask; public int WayCount => ways.Count;

        /// <summary>The part the thumb points at, or -1 for the racket itself. The present part is left a little later than it was entered, so nothing flickers.</summary>
        int Pointed()
        {
            float d = pull.magnitude; if (d < (choice < 0 ? Far1 : Near1)) return -1; float a = Mathf.Atan2(pull.y, pull.x) * Mathf.Rad2Deg; if (choice >= 0 && Mathf.Abs(Mathf.DeltaAngle(a, ways[choice].mid)) < ways[choice].half + 7) return choice;
            int best = choice; float near = 999; for (int i = 0; i < ways.Count; i++) { float off = Mathf.Abs(Mathf.DeltaAngle(a, ways[i].mid)) - ways[i].half; if (off < near) { near = off; best = i; } } return near < 16 ? best : -1;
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
                if (((Vector2)pause.position - px).magnitude < 76 * k) { Pause = true; continue; } if (plain) { Tap = true; continue; }
                float away = (p - centre).magnitude; bool far = Far != null && softFinger < 0 && Far(px), busy = finger >= 0 || softFinger >= 0;
                if (away < Key.Out + 14 || !far && p.x >= w * .5f)
                {   // on the racket or beside it: drag from there. On a part of the key: that shot at once
                    Tap = true; if (busy) continue; finger = id; alive = true; choice = -1; bool part = away > Key.In && away < Key.Out + 14; from = part ? centre : p; pull = p - from; Choose(true); Wave(part ? centre : away <= Key.In ? centre : p);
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
