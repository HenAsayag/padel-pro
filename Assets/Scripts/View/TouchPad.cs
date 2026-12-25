using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace Padel
{
    /// <summary>On-screen controls: a floating stick on the left and three shot buttons on the right.
    /// A button loads while it is held; sliding the same thumb aims, or the left stick does. A cancelled touch drops the shot.
    /// A learned special shot lives on the same three buttons: a short tap and then the usual hold (hit: spin, lob: over the own glass, smash: between the legs).
    /// The free court itself is the button of the soft shot: a finger on it opens the mark, dragging moves the mark, letting go plays the ball.</summary>
    public class TouchPad : MonoBehaviour
    {
        class Btn { public RectTransform rt; public float size = 1, speed; public Image image; public Vector2 at; public float r; public Ask ask; public int finger = -1; public Vector2 from; public float at0 = -9, up = -9; public bool brief; public Image badge; }
        readonly Btn[] shots = new Btn[3]; RectTransform root, ring, knob, pause, wave; Image power, waveImage; float pulse, waveAge = 9; Canvas canvas; int stick = -1, softFinger = -1; Vector2 softLast; RectTransform invite, inviteDot; Image inviteImage, inviteFill; float inviteAge; Vector2 origin; static Sprite disc;
        const float Radius = 95;
        public bool On { get; private set; }
        public Vector2 Move { get; private set; } public Vector2 Aim { get; private set; }
        /// <summary>A finger holds the mark of the soft shot: where it is on the screen and how far it moved since the last picture, in canvas units.</summary>
        /// <summary>Says whether the special shot of a button can be used.</summary>
        public System.Func<int, bool> Special; static readonly string[] SpecialNames = { "2x Spin", "2x Wall", "2x Legs" }; const float Twice = .34f, Brief = .24f;
        /// <summary>Says whether a point of the screen lies on the far court: a finger there is always the soft shot, also on the left half.</summary>
        public System.Func<Vector2, bool> Far; /// <summary>The colour of the mark. The finger covers the mark itself, so the ring around it says whether an opponent gets there.</summary>
        public Color SoftColor = Color.white; public bool Soft => softFinger >= 0; public Vector2 SoftPx { get; private set; } public Vector2 Drag { get; private set; }
        public bool Press { get; private set; } public bool Release { get; private set; } public bool Cancel { get; private set; } public bool Pause { get; private set; } public bool Tap { get; private set; } public Ask Ask { get; private set; }

        public static Sprite Disc
        {
            get
            {
                if (disc) return disc; const int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, true); var c = new Color32[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = new Vector2(x - 63.5f, y - 63.5f).magnitude; c[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(62.5f - d)); }
                t.SetPixels32(c); t.Apply(true); return disc = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
            }
        }

        public void Build(Canvas c, Font font)
        {
            canvas = c; root = new GameObject("Touch controls", typeof(RectTransform)).GetComponent<RectTransform>(); root.SetParent(c.transform, false); root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero; root.SetAsFirstSibling();
            wave = Dot("Wave", Color.white, 10, new Vector2(1, 0), Vector2.zero); waveImage = wave.GetComponent<Image>(); waveImage.sprite = Art("TouchRing"); waveImage.color = Color.clear;
            shots[0] = Shot("Hit", "TouchHit", new Vector2(-206, 204), 130, Ask.Any, new Color(.10f, .20f, .04f), 52, 0); shots[1] = Shot("Lob", "TouchLob", new Vector2(-478, 142), 96, Ask.Lob, Color.white, 42, -40); shots[2] = Shot("Smash", "TouchSmash", new Vector2(-142, 472), 100, Ask.Smash, Color.white, 34, -34);
            for (int i = 0; i < 3; i++) { var b = Dot("Special", new Color(.04f, .05f, .07f, .82f), 10, new Vector2(1, 0), shots[i].at + new Vector2(0, -shots[i].r * 1.02f)); b.sizeDelta = new Vector2(124, 40); shots[i].badge = b.GetComponent<Image>(); shots[i].badge.sprite = Ui.Round; shots[i].badge.type = Image.Type.Sliced; Text(SpecialNames[i], b, 24).color = Ui.Accent; }
            var back = Dot("Track", new Color(0, 0, 0, .35f), 10, new Vector2(1, 0), Vector2.zero); back.GetComponent<Image>().sprite = Art("TouchRing"); power = Dot("Power", Color.white, 10, new Vector2(.5f, .5f), Vector2.zero).GetComponent<Image>(); power.sprite = Art("TouchRing"); power.type = Image.Type.Filled; power.fillMethod = Image.FillMethod.Radial360; power.fillOrigin = (int)Image.Origin360.Top; power.transform.SetParent(back, false); back.gameObject.SetActive(false);
            ring = Dot("Stick", new Color(1, 1, 1, .16f), Radius * 2.3f, Vector2.zero, new Vector2(230, 230)); knob = Dot("Knob", new Color(1, 1, 1, .5f), 84, Vector2.zero, new Vector2(230, 230));
            pause = Dot("Pause", new Color(.04f, .07f, .12f, .7f), 104, new Vector2(0, 1), new Vector2(74, -74)); Text("II", pause, 38);
            Btn Shot(string s, string art, Vector2 at, float r, Ask a, Color ink, int size, float low)
            {
                var d = Dot(s, Color.white, r * 2.4f, new Vector2(1, 0), at); d.GetComponent<Image>().sprite = Art(art); var t = Text(s, d, size); t.color = ink; t.rectTransform.anchoredPosition = new Vector2(0, low); if (ink != Color.white) Destroy(t.GetComponent<Shadow>());
                return new Btn { rt = d, image = d.GetComponent<Image>(), at = at, r = r, ask = a };
            }
            Text Text(string s, RectTransform p, int size) { var g = new GameObject("Text", typeof(RectTransform)); g.transform.SetParent(p, false); var t = g.AddComponent<Text>(); t.font = font; t.fontSize = size; t.fontStyle = FontStyle.Bold; t.alignment = TextAnchor.MiddleCenter; t.color = Color.white; t.text = Ui.He(s); t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; var o = g.AddComponent<Shadow>(); o.effectColor = new Color(0, 0, 0, .6f); return t; }
            invite = Dot("Invitation", Color.clear, 150, Vector2.zero, Vector2.zero); inviteImage = invite.GetComponent<Image>(); inviteImage.sprite = Art("TouchRing"); inviteDot = Dot("Finger", Color.clear, 54, Vector2.zero, Vector2.zero); inviteFill = inviteDot.GetComponent<Image>();
            root.gameObject.SetActive(false);
        }
        /// <summary>A small finger taps the free place on the far court: here a soft ball would win now.</summary>
        public void Invite(Vector3? px)
        {
            bool on = On && px.HasValue && softFinger < 0; inviteAge = on ? inviteAge + Time.deltaTime : 0; if (!on) { inviteImage.color = inviteFill.color = Color.clear; return; }
            float w = Mathf.Repeat(inviteAge * 1.5f, 1); invite.anchoredPosition = inviteDot.anchoredPosition = (Vector2)px.Value / canvas.scaleFactor; invite.localScale = Vector3.one * (.45f + w * .9f); inviteImage.color = new Color(.35f, 1, .5f, .95f * (1 - w)); inviteFill.color = new Color(1, 1, 1, .75f); inviteDot.localScale = Vector3.one * (1 - .22f * Mathf.Max(0, 1 - w * 3));
        }
        static Sprite Art(string n) { var t = Resources.Load<Texture2D>(n); return Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * .5f); }
        RectTransform Dot(string n, Color c, float size, Vector2 anchor, Vector2 pos) { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(root, false); var m = g.AddComponent<Image>(); m.sprite = Disc; m.color = c; m.raycastTarget = false; var r = m.rectTransform; r.sizeDelta = Vector2.one * size; r.anchorMin = r.anchorMax = anchor; r.anchoredPosition = pos; return r; }

        /// <summary>Shows or hides the controls. Hiding also drops whatever the fingers were doing.</summary>
        public void Show(bool on) { if (on == On) return; On = on; root.gameObject.SetActive(on); if (!on) Drop(); }
        void Drop() { stick = softFinger = -1; Move = Aim = Drag = Vector2.zero; Press = Release = Pause = Tap = false; Cancel = false; foreach (var b in shots) b.finger = -1; ring.anchoredPosition = knob.anchoredPosition = new Vector2(230, 230); }
        void OnApplicationFocus(bool f) { if (!f && On) { bool held = softFinger >= 0; foreach (var b in shots) held |= b.finger >= 0; Drop(); Cancel = held; } }

        /// <summary>Life of the buttons: they squash under the finger and spring back, a wave runs out of a pressed one, a ring around it
        /// shows the power and turns green when it is time to let go. The lob button hops while both opponents are at the net.</summary>
        public void Animate(bool lob, float charge, float dt)
        {
            if (!On) return; pulse = lob ? pulse + dt * 6 : 0; int held = -1; dt = Mathf.Min(dt, .033f);
            for (int i = 0; i < 3; i++)
            {
                var b = shots[i]; bool down = b.finger >= 0; if (down) held = i; bool special = Special != null && Special(i); if (b.badge.gameObject.activeSelf != special) b.badge.gameObject.SetActive(special); float goal = down ? .86f : i == 1 && lob ? 1.05f + .10f * Mathf.Abs(Mathf.Sin(pulse)) : 1;
                b.speed += ((goal - b.size) * 420 - b.speed * 17) * dt; b.size += b.speed * dt; b.rt.localScale = Vector3.one * b.size; b.rt.localRotation = Quaternion.Euler(0, 0, i == 1 && lob && !down ? Mathf.Sin(pulse * 2) * 4 : 0); b.image.color = new Color(1, 1, 1, down || i == 1 && lob ? 1 : .88f);
            }
            var track = (RectTransform)power.transform.parent; track.gameObject.SetActive(held >= 0 || Soft);
            if (held >= 0 || Soft) { bool f = held < 0; float d = f ? 250 : shots[held].r * 2.55f; track.anchorMin = track.anchorMax = f ? Vector2.zero : new Vector2(1, 0); track.anchoredPosition = f ? softLast : shots[held].at; track.sizeDelta = power.rectTransform.sizeDelta = Vector2.one * d; power.rectTransform.anchoredPosition = Vector2.zero; power.fillAmount = charge; power.color = f ? SoftColor : charge < MatchSim.SweetLow ? Color.Lerp(Color.white, new Color(1, .85f, .2f), charge) : charge <= MatchSim.SweetHigh ? new Color(.25f, 1f, .42f) : new Color(1f, .32f, .25f); }
            waveAge += dt * 2.6f; waveImage.color = new Color(1, 1, 1, waveAge < 1 ? .7f * (1 - waveAge) : 0); wave.localScale = Vector3.one * (1 + waveAge * .7f);
        }
        void Wave(Vector2 at) { waveAge = 0; wave.anchorMin = wave.anchorMax = Vector2.zero; wave.anchoredPosition = at; wave.sizeDelta = Vector2.one * 210; }
        void Wave(Btn b) { waveAge = 0; wave.anchorMin = wave.anchorMax = new Vector2(1, 0); wave.anchoredPosition = b.at; wave.sizeDelta = Vector2.one * b.r * 2.2f; }

        /// <summary>Screen position of a control, for the automatic check.</summary>
        public Vector2 Where(int shot) => (Vector2)(shot < 0 ? pause : shots[shot].rt).position;

        public void Read()
        {
            Press = Release = Pause = Tap = false; Cancel = false; Drag = Vector2.zero; if (!On) return;
            var ts = Touchscreen.current; if (ts == null) return; float k = canvas.scaleFactor, w = Screen.width / k; bool stickAlive = false, softAlive = false; var alive = new bool[3];
            foreach (var t in ts.touches)
            {
                var ph = t.phase.ReadValue(); if (ph == UnityEngine.InputSystem.TouchPhase.None) continue; int id = t.touchId.ReadValue(); Vector2 px = t.position.ReadValue(), p = px / k; bool ended = ph == UnityEngine.InputSystem.TouchPhase.Ended, gone = ph == UnityEngine.InputSystem.TouchPhase.Canceled;
                if (id == stick) { if (!ended && !gone) { stickAlive = true; var d = p - origin; if (d.magnitude > Radius) origin += d - d.normalized * Radius; Move = Dead(Vector2.ClampMagnitude(d / Radius, 1)); ring.anchoredPosition = origin; knob.anchoredPosition = origin + Move * Radius; } continue; }
                if (id == softFinger) { if (gone) { Cancel = true; softFinger = -1; } else if (ended) { Release = true; softFinger = -1; } else { softAlive = true; Drag += p - softLast; softLast = p; SoftPx = px; } continue; }
                bool mine = false;
                for (int i = 0; i < 3; i++) if (shots[i].finger == id)
                { mine = true; var b = shots[i]; if (gone) { Cancel = true; b.finger = -1; } else if (ended) { Release = true; b.finger = -1; b.up = Time.unscaledTime; b.brief = b.up - b.at0 < Brief; } else { alive[i] = true; Aim = Dead(Vector2.ClampMagnitude((p - b.from) / 110f, 1)); } }
                if (mine || !(ph == UnityEngine.InputSystem.TouchPhase.Began || t.press.wasPressedThisFrame) || ended || gone) continue;
                if (((Vector2)pause.position - px).magnitude < 76 * k) { Pause = true; continue; }
                int hit = -1; float best = 99; for (int i = 0; i < 3; i++) { float d = ((Vector2)shots[i].rt.position - px).magnitude / (shots[i].r * k); if (d < best) { best = d; hit = i; } } if (best > 1.25f) hit = -1;
                if (hit >= 0)
                {   // one shot at a time: a second button is ignored while the first is held
                    Tap = true; bool busy = softFinger >= 0; foreach (var b in shots) busy |= b.finger >= 0; if (busy) continue; shots[hit].finger = id; shots[hit].from = p; alive[hit] = true; Press = true; Wave(shots[hit]); var now = shots[hit]; bool again = now.brief && Time.unscaledTime - now.up < Twice && Special != null && Special(hit); now.at0 = Time.unscaledTime; now.brief = false; Ask = again ? Ask.Spin + hit : now.ask; Aim = Vector2.zero;
                }
                else if (p.x < w * .5f && stick < 0 && !(Far != null && softFinger < 0 && Far(px))) { stick = id; stickAlive = true; origin = p; Move = Vector2.zero; }
                else if (best > 1.6f && softFinger < 0)
                {   // any free place on the right, or the far court beside the thumb that already runs
                    Tap = true; bool busy = false; foreach (var b in shots) busy |= b.finger >= 0; if (busy) continue; softFinger = id; softLast = p; SoftPx = px; softAlive = true; Press = true; Ask = Ask.Drop; Aim = Vector2.zero; Wave(p);
                }
            }
            if (softFinger >= 0 && !softAlive) { softFinger = -1; Cancel = true; }
            if (!stickAlive && stick >= 0) { stick = -1; Move = Vector2.zero; ring.anchoredPosition = knob.anchoredPosition = new Vector2(230, 230); }
            bool any = false; for (int i = 0; i < 3; i++) { if (shots[i].finger >= 0 && !alive[i]) { shots[i].finger = -1; Cancel = true; } any |= shots[i].finger >= 0; }
            if (!any) Aim = Vector2.zero;
        }
        static Vector2 Dead(Vector2 v) => v.magnitude < .16f ? Vector2.zero : v;
    }
}
