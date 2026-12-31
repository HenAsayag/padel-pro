using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Padel
{
    /// <summary>Split is the hop before a return. The others are the small things people do between points.</summary>
    public enum Gesture { None, Split, Clap, Pump, Nod, Tap, Strings, Wipe, Hips, Sorry }

    /// <summary>Drives one imported character from its Athlete. Legs follow measured motion-capture cycles that are
    /// matched to the real ground speed; strokes and gestures play on the upper body while the legs keep moving.</summary>
    public partial class CharacterView : MonoBehaviour
    {
        public AnimationClip[] clips;             // filled by the project setup, looked up by name
        public float[] strides;                   // metres per full cycle for Walk..Right, filled by the project setup
        public enum C { Idle_Ready, Relax, Walk, Jog, Run, Sprint, Back, Left, Right, Forehand, Backhand, Smash, Serve, VolleyF, VolleyB, Bandeja, Lob, Split, Fist, Sad, Celebrate, Count }
        const int N = (int)C.Count, Walk = (int)C.Walk, Moves = 7;

        public Transform Racket { get; private set; }
        public Transform LeftHand { get; private set; }
        public Transform Head { get; private set; }
        PlayableGraph graph; AnimationMixerPlayable mixer;
        readonly AnimationClipPlayable[] play = new AnimationClipPlayable[N];
        readonly float[] time = new float[N], length = new float[N], loco = new float[N], over = new float[N];
        readonly Transform[] legs = new Transform[8]; readonly Quaternion[] legRot = new Quaternion[8];
        Transform hips, spine, upper, fore, hand, foreL, eyeL, eyeR; Quaternion headFwd, eyeFwdL, eyeFwdR, eyeRestL, eyeRestR;
        float phase, moving, calm, legKeep, reach, blink = 1, footSide; Vector2 vel; Gesture gesture; float gestureTime; C overlay = C.Count; Vector3 gaze; bool hasGaze;
        class Face_ { public SkinnedMeshRenderer r; public int[] id = new int[5]; public float full; }
        readonly List<Face_> faces = new List<Face_>(); static readonly string[] Shapes = { "Blink", "Smile", "Joy", "Effort", "Focus" }; readonly float[] mood = new float[5];
        /// <summary>Standing head height, steady while the idle animation moves.</summary>
        public float HeadRest { get; private set; }
        public bool HasFace => faces.Count > 0;
        /// <summary>Raised when a foot lands; argument is the ground speed.</summary>
        public event Action<Vector3, float> OnStep;
        static readonly Vector3 Sweet = new Vector3(0, .235f, 0);

        void Awake()
        {
            beat = UnityEngine.Random.value * 6;
            var bones = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>()) { int c = t.name.LastIndexOf(':'); bones[c >= 0 ? t.name.Substring(c + 1) : t.name] = t; }
            Transform B(string n) => bones.TryGetValue(n, out var t) ? t : throw new Exception($"{name}: bone {n} is missing");
            Racket = B("Racket"); upper = B("RightArm"); fore = B("RightForeArm"); hand = B("RightHand"); LeftHand = B("LeftHand"); foreL = B("LeftForeArm"); Head = B("Head"); hips = B("Hips"); spine = B("Spine"); eyeL = B("EyeL"); eyeR = B("EyeR");
            armL = B("LeftArm"); narrow = bones.ContainsKey("Shirt"); armR = upper.localPosition * .80f; armLRest = armL.localPosition * .80f;
            var ln = new[] { "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase", "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase" }; for (int i = 0; i < 8; i++) legs[i] = B(ln[i]); gameObject.AddComponent<Footing>().Set(legs[2], legs[3], legs[6], legs[7], hips);
            var inv = Quaternion.Inverse(transform.rotation) * transform.rotation; headFwd = Quaternion.Inverse(Head.rotation) * transform.rotation * inv;
            eyeFwdL = Quaternion.Inverse(eyeL.rotation) * transform.rotation; eyeFwdR = Quaternion.Inverse(eyeR.rotation) * transform.rotation; eyeRestL = eyeL.localRotation; eyeRestR = eyeR.localRotation;
            foreach (var m in GetComponentsInChildren<MeshRenderer>()) if (m.name.StartsWith("Sides")) fine.Add(m);
            foreach (var s in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (s.name.StartsWith("Sides") || s.name.StartsWith("Beard") || s.name.StartsWith("Brows") || s.name.StartsWith("Lash") || s.name.StartsWith("Baby")) { fine.Add(s); s.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                s.updateWhenOffscreen = false; s.localBounds = new Bounds(s.localBounds.center, Vector3.one * 4f); if (s.sharedMesh.blendShapeCount == 0) continue;
                var f = new Face_ { r = s, full = s.sharedMesh.GetBlendShapeFrameWeight(0, 0) }; for (int i = 0; i < 5; i++) f.id[i] = s.sharedMesh.GetBlendShapeIndex(Shapes[i]); if (f.id[0] >= 0) faces.Add(f);
            }
            var anim = GetComponentInChildren<Animator>(); if (!anim) anim = gameObject.AddComponent<Animator>();
            anim.runtimeAnimatorController = null; anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create(name); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual); mixer = AnimationMixerPlayable.Create(graph, N);
            for (int i = 0; i < N; i++)
            {
                var clip = Array.Find(clips, c => c && c.name == ((C)i).ToString()); if (!clip) throw new Exception($"{name}: clip {(C)i} is missing");
                length[i] = clip.length; play[i] = AnimationClipPlayable.Create(graph, clip); play[i].SetApplyFootIK(false); graph.Connect(play[i], 0, mixer, i);
            }
            AnimationPlayableOutput.Create(graph, "out", anim).SetSourcePlayable(mixer); graph.Play();
            phase = UnityEngine.Random.value; time[0] = time[1] = UnityEngine.Random.value * 2; loco[0] = 1; Evaluate(loco); HeadRest = Head.position.y - transform.position.y + .08f; toeRest[0] = legs[3].position.y - transform.position.y; toeRest[1] = legs[7].position.y - transform.position.y; MeasureGait();
        }
        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
        /// <summary>The cameras of the game. Single hairs (beard, brows, lashes, clipped sides) are drawn only when one of them is close enough to show them; the skin under them has the same colour.</summary>
        [Serializable] public class Swap { public SkinnedMeshRenderer r; public Mesh near, far; [NonSerialized] public Material[] all, few; } public Swap[] swaps = new Swap[0];   // finer body and clothes for close views
        public static Camera[] Eyes; readonly List<Renderer> fine = new List<Renderer>(); bool fineOn = true;
        void LateUpdate()
        {
            if (Eyes == null || fine.Count == 0) return; bool on = false; foreach (var e in Eyes) if (e && e.isActiveAndEnabled && (e.transform.position - Head.position).magnitude * Mathf.Tan(e.fieldOfView * .5f * Mathf.Deg2Rad) < (fineOn ? 3.3f : 3.0f) * (Profile.Slim ? .5f : 1)) on = true;
            if (on != fineOn) { fineOn = on; foreach (var r in fine) r.enabled = on; foreach (var s in swaps) if (s.r) { s.r.sharedMesh = on ? s.near : s.far; if (s.far.subMeshCount < s.near.subMeshCount) { if (s.all == null) { s.all = s.r.sharedMaterials; s.few = new Material[s.far.subMeshCount]; Array.Copy(s.all, s.few, s.few.Length); } s.r.sharedMaterials = on ? s.all : s.few; } } }
        }

        void Evaluate(float[] w)
        {
            for (int i = 0; i < N; i++)
            {
                bool loop = i <= (int)C.Right || i == (int)C.Celebrate; float t = i >= Walk && i < Walk + Moves ? phase * length[i] : time[i];
                play[i].SetTime(loop ? Mathf.Repeat(t, length[i]) : Mathf.Clamp(t, 0, length[i] - .001f)); mixer.SetInputWeight(i, w[i]);
            }
            graph.Evaluate(); if (narrow) { upper.localPosition = armR; armL.localPosition = armLRest; }
        }
        // the men's shirts look padded when the arms hang: the shoulder joints sit a little closer to the chest
        bool narrow; Vector3 armR, armLRest; Transform armL;

        // ---- face
        void Mood(float dt, int want, float amount)
        {
            blink -= dt; if (blink < -.17f) blink = UnityEngine.Random.value < .15f ? .12f : UnityEngine.Random.Range(1.6f, 4.8f);
            mood[0] = blink < 0 ? Mathf.Sin(Mathf.Clamp01(-blink / .17f) * Mathf.PI) : 0;
            for (int i = 1; i < 5; i++) mood[i] = Mathf.MoveTowards(mood[i], i == want ? amount : 0, dt * (i == 3 ? 7 : 3.5f));
            foreach (var f in faces) for (int i = 0; i < 5; i++) if (f.id[i] >= 0) f.r.SetBlendShapeWeight(f.id[i], (i == 0 ? mood[0] * (1 - .35f * mood[1] - .45f * mood[2]) : Mathf.SmoothStep(0, 1, mood[i])) * f.full);
        }

        /// <summary>Turns head and eyes towards a world point, within natural limits.</summary>
        void LookAt(Vector3 p, float amount, float dt)
        {
            if (!hasGaze) { gaze = p; hasGaze = true; } gaze = Vector3.Lerp(gaze, p, 1 - Mathf.Exp(-14 * dt));
            var now = Head.rotation * headFwd; var eye = (eyeL.position + eyeR.position) * .5f; var d = gaze - eye; if (d.sqrMagnitude < .05f) return;
            var body = spine.rotation; var want = Quaternion.LookRotation(d, transform.up); var flat = Quaternion.Inverse(transform.rotation) * want; var e = flat.eulerAngles; float yaw = Mathf.Clamp(Mathf.DeltaAngle(0, e.y), -75, 75), pitch = Mathf.Clamp(Mathf.DeltaAngle(0, e.x), -50, 32);
            var goal = transform.rotation * Quaternion.Euler(pitch * .75f, yaw * .8f, 0); Head.rotation = Quaternion.Slerp(now, goal, amount * .8f) * Quaternion.Inverse(headFwd);
            Aim(eyeL, eyeFwdL, d, amount); Aim(eyeR, eyeFwdR, d, amount);
        }
        void Aim(Transform t, Quaternion fwd, Vector3 d, float amount)
        {
            var h = Head.rotation * headFwd; var l = Quaternion.Inverse(h) * Quaternion.LookRotation(d, h * Vector3.up); var e = l.eulerAngles;
            t.rotation = h * Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0, e.x), -14, 14) * amount, Mathf.Clamp(Mathf.DeltaAngle(0, e.y), -24, 24) * amount, 0) * Quaternion.Inverse(fwd);
        }

        /// <summary>Stands in place for the menu portrait.</summary>
        public void Pose(float dt, bool happy, Vector3 eye, bool cheer = false, int part = 0, CharacterView mate = null)
        {
            Array.Clear(loco, 0, N); loco[1] = 1; time[1] += dt * .6f; Evaluate(loco);
            if (cheer)
            {   // a happy pair: they applaud, nod and look at each other now and then
                cheering += dt; int beat = Mathf.FloorToInt((cheering - .35f + part * .25f) / 2.9f); if (beat != lastBeat && cheering > .35f) { lastBeat = beat; Play((beat + part) % 2 == 0 ? Gesture.Clap : part == 0 ? Gesture.Pump : Gesture.Strings, mate, 0); }
                if (mate && react == Gesture.Nod) eye = mate.Head.position;
            }
            React(dt, true); LookAt(eye, 1, dt); Mood(dt, 1, happy ? .45f : .12f);
        }

        /// <summary>Puts the chosen hair, beard and colours on a self-made player. The four people always look like themselves.</summary>
        void Wear(int player)
        {
            var look = Profile.Look(player); if (look == null) return; Material[] Mine(Material[] a, string part) { bool other = false; for (int i = 0; i < a.Length; i++) { var c = Looks.Colour(a[i], player, look, part); other |= c != a[i]; a[i] = c; } return other ? a : null; }
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name.EndsWith("Fix") ? r.name.Substring(0, r.name.Length - 3) : r.name;
                if (Looks.Part(n)) { bool on = Looks.Worn(look, n) && !(r is SkinnedMeshRenderer s && !s.sharedMesh); if (r.gameObject.activeSelf != on) r.gameObject.SetActive(on); if (!on) continue; }
                var mine = Mine(r.sharedMaterials, n); if (mine != null) r.sharedMaterials = mine;
            }
            foreach (var s in swaps) if (s.r && s.all != null) { Mine(s.all, s.r.name); Mine(s.few, s.r.name); }
        }
        /// <summary>Which racket of the shop a player holds, or -1 when nobody chose one.</summary>
        public static System.Func<int, int> Holds; MeshFilter held; Dictionary<string, Material> stock;
        /// <summary>The racket in the hand: the real shape of the chosen model, in place of the simple one that came with the player.</summary>
        void Hand(int player)
        {
            int k = Holds == null ? -1 : Holds(player); if (k < 0) k = Others[Mathf.Clamp(player, 0, 4)]; if (!Kit.Get(Kit.Shapes[k])) return;
            if (!held)
            {
                stock = new Dictionary<string, Material>(); MeshRenderer model = null; foreach (var r in GetComponentsInChildren<Renderer>(true)) { bool own = false; foreach (var m in r.sharedMaterials) if (m && m.name.Contains("_Racket")) { own = true; foreach (var part in new[] { "Plain", "Face", "Frame", "Grip", "EVA" }) if (m.name.Contains("_" + part)) stock[part] = m; } if (own) r.enabled = false; }
                if (!stock.ContainsKey("Face")) return; var g = new GameObject("Racket model"); g.layer = gameObject.layer; g.transform.SetParent(Racket, false); held = g.AddComponent<MeshFilter>(); model = g.AddComponent<MeshRenderer>();
            }
            Kit.Racket(held, held.GetComponent<MeshRenderer>(), k, stock);
        }
        static readonly int[] Others = { 1, 4, 7, 0, 3 };
        /// <summary>Recolours the shirt, shorts and skirt. The change is made once per garment texture and kept.</summary>
        public void Dress(int player, int kit, Venue v)
        {
            Wear(player); Hand(player); player = Profile.Model(player);
            foreach (var r in GetComponentsInChildren<Renderer>()) if (r.sharedMaterial && r.sharedMaterial.name.Contains("Kit_"))
            {
                var m = r.sharedMaterial; if (!original.TryGetValue(r, out var src)) original[r] = src = m.GetTexture("_BaseMap"); if (!src) continue; if (kit == 0) { if (m.GetTexture("_BaseMap") != src) r.material.SetTexture("_BaseMap", src); continue; }
                if (!dyed.TryGetValue((src, kit), out var t) || !t) dyed[(src, kit)] = t = v.Hue(src, Profile.KitFrom[player], .09f, Profile.KitHue[kit], Profile.KitSat[kit], Profile.KitVal[kit]); r.material.SetTexture("_BaseMap", t);
            }
        }
        readonly Dictionary<Renderer, Texture> original = new Dictionary<Renderer, Texture>(); static readonly Dictionary<(Texture, int), RenderTexture> dyed = new Dictionary<(Texture, int), RenderTexture>();

        /// <summary>Racket-head position at contact for a stroke, relative to a player standing at the origin looking at +z.</summary>
        public Vector3 SampleContact(Swing s, out Vector3 shoulder)
        {
            int k = Clip(s); var p = transform.position; var r = transform.rotation; transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            float keep = time[k]; time[k] = MatchSim.ContactTime[(int)s]; Array.Clear(over, 0, N); over[k] = 1; Evaluate(over); time[k] = keep; over[k] = 0;
            var v = Racket.TransformPoint(Sweet); shoulder = upper.position; transform.SetPositionAndRotation(p, r); Evaluate(loco); return v;
        }
        float cheering; int lastBeat = -1;
        static int Clip(Swing s) => (int)C.Forehand + (int)s - 1;

        public void Play(Gesture g, CharacterView partner = null, float delay = 0) { if (g == Gesture.Split) { gesture = g; gestureTime = 0; return; } react = g; if (g != Gesture.None) { shown = g; reactAge = -delay; mateView = partner; sideSet = false; } }
        public bool Busy => react != Gesture.None;

        // ---- small reactions between points: the hands are led along short paths while the legs keep doing their work
        bool sideSet, sideLeft; Gesture react, shown; float reactAge, reactShow; CharacterView mateView; Vector3 acc, lastVel; float leanX, leanZ;
        static float Length(Gesture g) => g switch { Gesture.Clap => 1.7f, Gesture.Pump => 1.0f, Gesture.Nod => 1.2f, Gesture.Tap => 1.2f, Gesture.Strings => 1.9f, Gesture.Wipe => 1.4f, Gesture.Hips => 1.7f, Gesture.Sorry => 1.2f, _ => 0 };
        static float Ease(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        void React(float dt, bool free)
        {
            reactAge += dt; if (!free || reactAge > Length(react)) react = Gesture.None; reactShow = Mathf.MoveTowards(reactShow, react != Gesture.None && reactAge > 0 ? 1 : 0, dt * (free ? 4.2f : 9f)); if (reactShow <= 0) return;
            float w = Mathf.SmoothStep(0, 1, reactShow), t = Mathf.Max(0, reactAge), size = HeadRest / 1.75f, bow = 0; Vector3 At(float x, float y, float z) => transform.TransformPoint(new Vector3(x, y, z) * size); var right = transform.right;
            var to = mateView ? transform.InverseTransformPoint(mateView.transform.position) : new Vector3(-1, 0, .4f); to.y = 0; to = to.sqrMagnitude > .01f ? to.normalized : Vector3.left;
            switch (shown)
            {
                case Gesture.Clap: bow = 3; break; case Gesture.Pump: bow = 9 * Mathf.Sin(Mathf.Clamp01(t / .7f) * Mathf.PI); break; case Gesture.Strings: bow = 8; break; case Gesture.Hips: bow = 4; break; case Gesture.Sorry: bow = 5; break;
            }
            if (bow > 0) spine.rotation = Quaternion.AngleAxis(bow * w, right) * spine.rotation;
            switch (shown)
            {
                case Gesture.Clap:
                {   // palm against the strings, the applause of racket players
                    Hand(upper, fore, hand, At(.16f, 1.20f, .30f), w, right); Point(-right * .55f + transform.up * .7f + transform.forward * .25f, w); float open = .5f + .5f * Mathf.Cos(t * 19f); Hand(armL, foreL, LeftHand, Racket.TransformPoint(Sweet) - right * (.05f + .13f * open) + transform.up * .02f, w, -right); break;
                }
                case Gesture.Pump: { float pull = Ease(.10f, .30f, t) - .35f * Ease(.42f, .6f, t) + .35f * Ease(.6f, .74f, t); Hand(armL, foreL, LeftHand, Vector3.Lerp(At(-.17f, 1.42f, .36f), At(-.25f, 1.22f, .20f), pull), w, -right - transform.forward); break; }
                case Gesture.Nod:
                {
                    if (!sideSet) { sideSet = true; sideLeft = to.x < .15f; } bool left = sideLeft; var side = new Vector3(left ? Mathf.Min(to.x, -.25f) : Mathf.Max(to.x, .25f), 0, Mathf.Max(to.z, .35f)).normalized; float give = .36f + .10f * Ease(.1f, .4f, t);
                    if (left) Hand(armL, foreL, LeftHand, At(-.17f + side.x * give, 1.28f, side.z * give), w, -right); else { Hand(upper, fore, hand, At(.17f + side.x * give, 1.18f, side.z * give), w, right); Point(side.x * right + side.z * transform.forward + transform.up * .5f, w); } break;
                }
                case Gesture.Tap:
                {
                    var mid = mateView ? (transform.position + mateView.transform.position) * .5f + Vector3.up * 1.12f * size : At(-.3f, 1.1f, .4f); mid += transform.forward * .22f; float knock = .10f * (1 - Ease(.28f, .42f, t)) + .07f * Ease(.42f, .52f, t) - .07f * Ease(.52f, .64f, t); mid -= transform.TransformDirection(to) * knock;
                    Point(transform.TransformDirection(to) * .8f + transform.up * .7f, w); var goal = hand.position + (mid - Racket.TransformPoint(Sweet)); Hand(upper, fore, hand, goal, w, right); Point(transform.TransformDirection(to) * .8f + transform.up * .7f, w); break;
                }
                case Gesture.Strings: Hand(upper, fore, hand, At(.17f, 1.16f, .28f), w, right); Point(-right * .8f + transform.up * .35f + transform.forward * .35f, w); Hand(armL, foreL, LeftHand, Racket.TransformPoint(Sweet) + transform.forward * (.03f * Mathf.Sin(t * 5)) - right * .05f, w, -right); break;
                case Gesture.Wipe: Hand(armL, foreL, LeftHand, At(Mathf.Lerp(.07f, -.13f, Ease(.35f, .95f, t)), 1.84f, .20f) + (1 - w) * size * (transform.forward * .35f - right * .7f), w, -right + transform.forward * .4f); break;
                case Gesture.Hips: Hand(armL, foreL, LeftHand, At(-.23f, 1.13f, .06f), w, -right * 1.5f - transform.forward * .5f); break;
                case Gesture.Sorry: Hand(armL, foreL, LeftHand, At(-.27f, 1.27f + .04f * Mathf.Sin(t * 4), .34f), w, -right); break;
            }
        }
        /// <summary>Turns the wrist so that the racket points along a direction.</summary>
        void Point(Vector3 dir, float w) { var now = Racket.TransformPoint(Sweet) - hand.position; hand.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(now, dir), w) * hand.rotation; }
        /// <summary>A hand on its way across the body goes around the belly and not through it.</summary>
        Vector3 Around(Vector3 goal, float w)
        {
            float size = HeadRest / 1.75f; var l = transform.InverseTransformPoint(goal) / size; float high = Ease(.70f, .86f, l.y) * (1 - Ease(1.46f, 1.62f, l.y)), front = .27f * (1 - l.x * l.x / .1f) * high; if (front <= 0 || l.z >= front) return goal;
            l.z = Mathf.Lerp(l.z, front, Mathf.Clamp01(w * 5)); return transform.TransformPoint(l * size);
        }
        /// <summary>True while the left hand is inside the body; for the automatic check.</summary>
        public bool HandInside()
        {
            float size = HeadRest / 1.75f; bool In(Vector3 p) { var l = transform.InverseTransformPoint(p) / size; l.z -= .035f; return l.y > .92f && l.y < 1.47f && Mathf.Pow(l.x / Mathf.Lerp(.16f, .20f, (l.y - 1.2f) * 6), 4) + Mathf.Pow(l.z / .125f, 4) < 1; }
            Vector3 h = LeftHand.position, d = h - foreL.position; return In(h) || In(h + d.normalized * .08f) || In(h + d.normalized * .14f) || In(h - d * .33f) || In(h - d * .6f);
        }
        /// <summary>Two-bone reach of one hand to a world point; the elbow bends towards the hint.</summary>
        void Hand(Transform up, Transform fo, Transform ha, Vector3 goal, float w, Vector3 elbow)
        {
            goal = Vector3.Lerp(ha.position, goal, w); float off = 0; if (shown != Gesture.Hips) { var free = Around(goal, w); off = Vector3.Distance(goal, free); goal = free; } Vector3 s = up.position, e = fo.position, h = ha.position; float a = Vector3.Distance(s, e), b = Vector3.Distance(e, h), d = Mathf.Clamp(Vector3.Distance(s, goal), Mathf.Abs(a - b) + .02f, (a + b) * .985f); var dir = (goal - s).normalized;
            var pole = Vector3.ProjectOnPlane(Vector3.Lerp((e - (s + h) * .5f).normalized, elbow.normalized * .6f + Vector3.down * .8f, w) + transform.forward * Mathf.Min(.5f, off * 5), dir).normalized; float c = Mathf.Clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1); var knee = s + dir * (a * c) + pole * (a * Mathf.Sqrt(1 - c * c));
            up.rotation = Quaternion.FromToRotation(e - s, knee - s) * up.rotation; Vector3 now = ha.position - fo.position, to = s + dir * d - fo.position; fo.rotation = (shown == Gesture.Wipe ? Quaternion.FromToRotation(transform.forward, to) * Quaternion.FromToRotation(now, transform.forward) : Quaternion.FromToRotation(now, to)) * fo.rotation;      // from hanging down to pointing up there is no single shortest way: go through the front
        }

        /// <summary>The whole body leans into a start, a stop and a turn, and stands upright for the stroke.</summary>
        Quaternion Lean(Athlete a, float dt)
        {
            if (dt <= 0) return Quaternion.Euler(leanX, 0, leanZ); var now = Vector3.ClampMagnitude((a.Velocity - lastVel) / dt, 26); lastVel = a.Velocity; acc = Vector3.Lerp(acc, now, 1 - Mathf.Exp(-9 * dt)); var yaw = Quaternion.Inverse(Quaternion.Euler(0, a.ViewYaw, 0)); var l = yaw * acc; var v = yaw * a.Velocity;
            float keep = a.Swing != Swing.None && !a.SwingHit ? .12f : 1, x = Mathf.Clamp(l.z * .55f + Mathf.Max(0, v.z - 2.2f) * 1.1f, -9, 10) * keep, z = Mathf.Clamp(-l.x * .6f - v.x * .5f, -11, 11) * keep; float k = 1 - Mathf.Exp(-12 * dt); leanX = Mathf.Lerp(leanX, x, k); leanZ = Mathf.Lerp(leanZ, z, k); return Quaternion.Euler(leanX, 0, leanZ);
        }

        float varyTurn, varyBow, vary;
        public void Render(Athlete a, MatchSim sim, float dt, Vector3 lookAt, bool relaxed, int feeling)
        {
            transform.SetPositionAndRotation(a.ViewPos, Quaternion.Euler(0, a.ViewYaw, 0) * Lean(a, dt)); viewYaw = a.ViewYaw;
            // ---- legs: directional blend, all cycles share one phase that advances with the distance covered
            var lv = Quaternion.Inverse(transform.rotation) * a.Velocity; vel = Vector2.Lerp(vel, new Vector2(lv.x, lv.z), 1 - Mathf.Exp(-16 * dt)); float speed = vel.magnitude;
            if (moving <= .02f && speed > .12f) FirstStep();
            moving = Mathf.MoveTowards(moving, Mathf.InverseLerp(.12f, .75f, speed), dt * 6); calm = Mathf.MoveTowards(calm, relaxed ? 1 : 0, dt * 2.5f);
            Array.Clear(loco, 0, N); loco[0] = (1 - moving) * (1 - calm); loco[1] = (1 - moving) * calm; time[0] += dt; time[1] += dt * .8f;
            if (moving > 0)
            {
                var d = speed > .01f ? vel / speed : Vector2.up; float f = d.y > 0 ? d.y * d.y : 0, b = d.y < 0 ? d.y * d.y : 0, s = d.x * d.x;
                float w01 = Mathf.InverseLerp(1.1f, 2.0f, speed), w12 = Mathf.InverseLerp(2.0f, 3.2f, speed), w23 = Mathf.InverseLerp(3.4f, 5f, speed);
                Put(0, f * (1 - w01)); Put(1, f * w01 * (1 - w12)); Put(2, f * w12 * (1 - w23)); Put(3, f * w23); Put(4, b); Put(5, d.x < 0 ? s : 0); Put(6, d.x > 0 ? s : 0);
                void Put(int k, float w) => loco[Walk + k] = w * moving;
            }
            // gaits flow into each other: the shares follow with a short, smooth delay, and the step length follows the shares
            float stride = 0, share = 0, ease = dt > 0 ? 1 - Mathf.Exp(-22 * dt) : 0; bool fresh = Time.frameCount - seen > 1; for (int i = 0; i <= (int)C.Right; i++) { if (fresh) flowA[i] = flowB[i] = loco[i]; flowA[i] += (loco[i] - flowA[i]) * ease; flowB[i] += (flowA[i] - flowB[i]) * ease; loco[i] = flowB[i]; if (i >= Walk) { stride += loco[i] * strides[i - Walk]; share += loco[i]; } }
            if (share > .001f)
            {
                stride /= share;
                cadence = Cadence(speed, stride); phase = Mathf.Repeat(phase + dt * cadence, 1);
            }

            // ---- stroke or gesture on top
            C top = C.Count; float fade = .12f;
            TweenStep(a, dt); if (a.Swing == Swing.Tween) gesture = Gesture.None;
            else if (a.Swing != Swing.None) { top = (C)Clip(a.Swing); time[(int)top] = a.SwingTime; fade = .09f; gesture = Gesture.None; }
            else if (a.Prep > .02f && a.PrepSwing != Swing.Tween)
            {   // racket back while loading; the stroke then continues from this very pose
                top = (C)Clip(a.PrepSwing == Swing.None ? Swing.Forehand : a.PrepSwing); time[(int)top] = MatchSim.ContactTime[(int)top - (int)C.Forehand + 1] * MatchSim.FromPrep * a.Prep; fade = .14f; gesture = Gesture.None;
            }
            else if (gesture == Gesture.Split)
            {
                top = C.Split; time[(int)top] = gestureTime; gestureTime += dt * 1.25f;
                if (gestureTime > length[(int)top] - .12f) gesture = Gesture.None;
            }
            {   // the new movement takes over at once; what the body was doing dies away on top of it
                bool cut = top != lastTop || top != C.Count && time[(int)top] < lastTopTime - .05f; lastTop = top; lastTopTime = top != C.Count ? time[(int)top] : 0; if (cut && a.Swing != Swing.None && a.SwingTime < .1f) { varyTurn = UnityEngine.Random.Range(-7f, 7f); varyBow = UnityEngine.Random.Range(-4f, 5f); }
                if (top == C.Count) { legKeep = 0; Evaluate(loco); }
                else
                {
                    float keep = Mathf.InverseLerp(.8f, 2.2f, speed) * (top == C.Smash ? .4f : 1); legKeep = cut ? keep : Mathf.MoveTowards(legKeep, keep, dt * 7); Vector3 hp = default; Quaternion hr = default;
                    if (legKeep > 0) { Evaluate(loco); hp = hips.localPosition; hr = hips.localRotation; for (int i = 0; i < 8; i++) legRot[i] = legs[i].localRotation; }
                    void Stroke(float at)
                    {
                        time[(int)top] = at; Array.Clear(over, 0, N); over[(int)top] = 1; Evaluate(over); over[(int)top] = 0; if (legKeep <= 0) return;
                        var chest = spine.rotation; hips.localPosition = Vector3.Lerp(hips.localPosition, hp, legKeep); hips.localRotation = Quaternion.Slerp(hips.localRotation, hr, legKeep); for (int i = 0; i < 8; i++) legs[i].localRotation = Quaternion.Slerp(legs[i].localRotation, legRot[i], legKeep); spine.rotation = chest;
                    }
                    float at = time[(int)top]; if (a.Swing != Swing.None && a.Swing != Swing.Serve && at < MatchSim.ContactTime[(int)a.Swing] && a.Plan.Valid) { Stroke(MatchSim.ContactTime[(int)a.Swing]); headAt = transform.InverseTransformPoint(Racket.TransformPoint(Sweet)); }
                    Stroke(at);
                }
                Carry(dt, cut, a.Swing != Swing.None ? 19 : top != C.Count ? 14 : 10);
                // running sideways or back the chest stays open to the ball; breathing is heavier after a long run
                var to = lookAt - a.ViewPos; float open = top == C.Count && a.Running && !relaxed && tween <= 0 ? Mathf.Clamp(Mathf.DeltaAngle(a.ViewYaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg) * .38f, -32, 32) * moving : 0; twist = Mathf.Lerp(twist, open, 1 - Mathf.Exp(-9 * dt));
                if (a.Swing != Swing.None && a.Swing != Swing.Tween) { float off = (a.SwingTime - MatchSim.ContactTime[(int)a.Swing]) / .13f; vary = (1 - Mathf.Exp(-off * off)) * Mathf.Clamp01(a.SwingTime / .15f); } else vary = Mathf.MoveTowards(vary, 0, dt * 4);
                if (vary > 0) spine.rotation = Quaternion.AngleAxis(varyTurn * vary, Vector3.up) * Quaternion.AngleAxis(varyBow * vary, transform.right) * spine.rotation;      // nobody swings twice in exactly the same way; at the ball itself the stroke stays exact
                tired = Mathf.Clamp01(tired + dt * (speed > 3 ? .16f : -.07f)); breath += dt * Mathf.Lerp(1.7f, 3.9f, tired); float air = Mathf.Sin(breath) * Mathf.Lerp(.5f, 1.5f, tired) * (1 - moving);
                spine.rotation = Quaternion.AngleAxis(twist, Vector3.up) * Quaternion.AngleAxis(-air, transform.right) * spine.rotation;
            }

            Jump(a, dt); float w = 0; bool stroke = a.Swing != Swing.None && a.Swing != Swing.Serve && a.Swing != Swing.Tween; float gap = stroke ? a.SwingTime - MatchSim.ContactTime[(int)a.Swing] : 9;
            if (stroke && a.Plan.Valid) { lastBall = a.Plan.Ball; armedReach = true; }
            if (armedReach && gap <= .001f) shift = Vector3.ClampMagnitude(lastBall - (transform.TransformPoint(headAt) + Vector3.up * (air - crouch - spring)), .55f);
            if (!stroke) armedReach = false; if (armedReach) w = Mathf.SmoothStep(1, 0, gap < 0 ? -gap / .26f : gap / .34f);
            reach = Mathf.MoveTowards(reach, w, dt * 14);
            // low balls: bend the knees; planted shoes keep their place on the turf while the hips turn
            float low = reach > 0 && stroke ? Mathf.Clamp(upper.position.y - (lastBall.y + .55f), 0, MatchSim.KneeBend) * reach : 0; crouch = Mathf.Lerp(crouch, low + (a.Prep > 0 ? .05f * a.Prep : 0) + (relaxed || a.Swing != Swing.None ? 0 : .045f) + .07f * Mathf.Clamp01((acc.magnitude - 9) / 14) + .13f * tween, 1 - Mathf.Exp(-14 * dt)); 
            // waiting for the ball nobody stands still: the weight goes from foot to foot, a little quicker when the ball comes back
            alert = Mathf.MoveTowards(alert, sim.Phase == Phase.Rally && a.Swing == Swing.None && speed < .5f ? 1 : 0, dt * 2.5f); beat += dt * (sim.HitTeam != a.Team ? 7.2f : 5.4f); float ready = Mathf.SmoothStep(0, 1, alert); sway = Mathf.Sin(beat) * .026f * ready; bob = (.5f - .5f * Mathf.Cos(beat * 2)) * .018f * ready;
            legsFree = top == C.Count ? 1 : legKeep; Feet(dt, speed);
            // bring the racket head to the ball around the contact moment
            if (reach > .01f) Reach(shift * reach); TweenBody();

            React(dt, a.Swing == Swing.None && a.Prep <= .02f && sim.Phase != Phase.Rally);
            bool down = react == Gesture.Strings || react == Gesture.Hips; LookAt(react == Gesture.Strings ? Racket.position : react == Gesture.Hips ? a.ViewPos + transform.forward * 1.6f : lookAt, down ? .7f : relaxed ? .6f : .9f, dt);
            bool effort = a.Swing != Swing.None && a.SwingTime > MatchSim.ContactTime[(int)a.Swing] - .22f && a.SwingTime < MatchSim.ContactTime[(int)a.Swing] + .22f;
            if (effort) Mood(dt, 3, a.Swing == Swing.Smash ? 1 : .6f); else if (feeling > 0) Mood(dt, 2, .85f); else if (feeling < 0) Mood(dt, 4, .7f); else Mood(dt, relaxed ? 1 : 4, relaxed ? .1f : .35f);
        }
        Vector3 lastBall, headAt, shift; bool armedReach; float alert, beat, sway, bob; float crouch; readonly Foot[] feet = { new Foot(), new Foot() }; Vector3 elbowPole; float poleAge = 9;
        class Foot { public Vector3 pos; public Quaternion rot; public float hold; public bool on; public Vector3 off, vel; public Quaternion turn = Quaternion.identity; public bool stepping, spent; }

        // ---- momentum: when the movement changes, every joint continues with the speed it had and settles into the new one
        C lastTop = C.Count; float lastTopTime, twist, tired, breath, lastDt = 1 / 60f; int seen = -9; bool newRaw;
        class Joint { public Transform t; public Quaternion was, before, raw; public Vector3 x, v; }
        Joint[] joints; Vector3 hipWas, hipBefore, hipRaw, hipX, hipV; readonly float[] toeRest = new float[2], flowA = new float[N], flowB = new float[N];
        static Vector3 Log(Quaternion q) { if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w); var v = new Vector3(q.x, q.y, q.z); float s = v.magnitude; return s < 1e-6f ? v * 2 : v * (2 * Mathf.Atan2(s, q.w) / s); }
        static Quaternion Exp(Vector3 v) { float a = v.magnitude; if (a < 1e-6f) return new Quaternion(v.x / 2, v.y / 2, v.z / 2, 1).normalized; v *= Mathf.Sin(a / 2) / a; return new Quaternion(v.x, v.y, v.z, Mathf.Cos(a / 2)); }
        static void Settle(ref Vector3 x, ref Vector3 v, float w, float dt) { float e = Mathf.Exp(-w * dt); var k = (v + x * w) * dt; x = (x + k) * e; v = (v - k * w) * e; }
        void Carry(float dt, bool cut, float w)
        {
            if (joints == null)
            {
                var l = new List<Joint>(); foreach (var t in hips.GetComponentsInChildren<Transform>()) if (t.name.Contains(":") && !t.name.Contains("Eye") || t == hips) l.Add(new Joint { t = t }); joints = l.ToArray();
            }
            bool first = Time.frameCount - seen > 1; seen = Time.frameCount; float back = 1 / Mathf.Max(lastDt, .002f), now = 1 / Mathf.Max(dt, .002f); bool step = dt > 0;
            foreach (var j in joints)
            {
                var raw = j.t.localRotation; if (first) { j.x = j.v = Vector3.zero; j.was = j.before = j.raw = raw; continue; }
                if (cut) { j.v = Vector3.ClampMagnitude(Log(j.was * Quaternion.Inverse(j.before)) * back, 16); j.x = Log(Exp(j.v * dt) * j.was * Quaternion.Inverse(raw)); }
                else if (step) { if (newRaw) j.v -= Vector3.ClampMagnitude(Log(raw * Quaternion.Inverse(j.raw)) * now, 16); Settle(ref j.x, ref j.v, w, dt); }
                var o = j.x.sqrMagnitude > 1e-9f ? Exp(j.x) * raw : raw; j.t.localRotation = o; if (step) { j.before = j.was; j.was = o; j.raw = raw; }
            }
            var h = hips.localPosition; if (first) { hipX = hipV = Vector3.zero; hipWas = hipBefore = hipRaw = h; }
            else
            {
                if (cut) { hipV = (hipWas - hipBefore) * back; hipX = hipWas + hipV * dt - h; } else if (step) { if (newRaw) hipV -= (h - hipRaw) * now; Settle(ref hipX, ref hipV, w, dt); }
                hips.localPosition = h + hipX; if (step) { hipBefore = hipWas; hipWas = h + hipX; hipRaw = h; }
            }
            if (step) { newRaw = cut && !first; lastDt = dt; }
        }

        /// <summary>A shoe that carries weight keeps its place on the turf, also while running. When the body has moved or turned
        /// too far over it, a standing player lifts it and takes a small step.</summary>
        public readonly Vector3[] RawToe = new Vector3[2]; float viewYaw, legsFree = 1;
        void Feet(float dt, float speed)
        {
            float ground = transform.position.y; bool standing = speed < .8f; Vector3 a0 = legs[2].position, a1 = legs[6].position, t0 = legs[3].position, t1 = legs[7].position; Quaternion r0 = legs[2].rotation, r1 = legs[6].rotation;
            var origin = transform.position; var flat = Quaternion.Euler(0, viewYaw, 0) * Quaternion.Inverse(transform.rotation); Vector3 Flat(Vector3 q) => origin + flat * (q - origin); a0 = Flat(a0); a1 = Flat(a1); t0 = Flat(t0); t1 = Flat(t1); r0 = flat * r0; r1 = flat * r1; if (tween > 0) { var apart = Quaternion.Euler(0, viewYaw, 0) * Vector3.right * TweenStance; a0 -= apart; t0 -= apart; a1 += apart; t1 += apart; } bool leaning = Quaternion.Angle(flat, Quaternion.identity) > .05f; RawToe[0] = t0; RawToe[1] = t1;
            bool go = walking ? speed > .32f && legsFree > .35f : speed > .6f && legsFree > .5f; if (go) { Stride(dt, speed, a0, a1, t0, t1, r0, r1); lastRoot = origin; return; }
            if (walking) StopStride(r0, r1); sink = Mathf.Lerp(sink, 0, 1 - Mathf.Exp(-12 * dt)); hips.position += Vector3.down * (crouch + sink + spring + bob - air) + transform.right * sway;
            for (int i = 0; i < 2; i++)
            {
                var f = feet[i]; var other = feet[1 - i]; Vector3 ankle = i == 0 ? a0 : a1, toe = i == 0 ? t0 : t1; var rot = i == 0 ? r0 : r1; bool down = toe.y - ground < toeRest[i] + (standing ? .05f : .03f); if (!down) f.spent = false;
                if (!f.on && down && !f.spent && !f.stepping) { f.on = true; f.pos = toe + f.off; f.rot = f.turn * rot; }
                if (f.on)
                {
                    var o = f.pos - toe; o.y = 0; var q = f.rot * Quaternion.Inverse(rot); float turn = Quaternion.Angle(q, Quaternion.identity), far = Mathf.Max(o.magnitude / (standing ? .15f : .20f), turn / (standing ? 34f : 24f));
                    if (!down) f.on = false; else if (far > 1 && (!standing || !other.stepping || far > 1.8f)) { f.on = false; f.spent = true; f.stepping = standing; } else { if (dt > 0) f.vel = Vector3.ClampMagnitude((o - f.off) / dt, 6); f.off = o; f.turn = q; }
                }
                if (!f.on) { float k = Mathf.Exp(-(f.stepping ? 15 : 20) * dt); Settle(ref f.off, ref f.vel, f.stepping ? 19 : 24, dt); f.turn = Quaternion.Slerp(Quaternion.identity, f.turn, k); if (f.off.magnitude < .02f && Quaternion.Angle(f.turn, Quaternion.identity) < 5) { f.stepping = false; if (standing) f.spent = false; } }
                float lift = f.stepping ? Mathf.Min(.07f, f.off.magnitude * .55f + Quaternion.Angle(f.turn, Quaternion.identity) * .0015f) : 0; f.hold = Mathf.Lerp(f.hold, lift, 1 - Mathf.Exp(-30 * dt));
                // turning happens around the ball of the foot
                var arm = f.turn * (ankle - toe); var turned = f.turn * rot; if (air > .01f) { var point = Quaternion.AngleAxis(26 * air / Hop, transform.right); arm = point * arm; turned = point * turned; }
                var at = toe + f.off; at.y = Mathf.Max(at.y, ground + toeRest[i]); var goal = at + arm + Vector3.up * (f.hold + air); goal.y = Mathf.Max(goal.y, ground + ankleRest[i] - .012f); if (leaning || air > 0 || spring > .001f || sink > .001f || toe.y < ground + toeRest[i] || f.off.sqrMagnitude > 1e-7f || f.hold > .001f || crouch > .003f || alert > 0 || Quaternion.Angle(f.turn, Quaternion.identity) > .1f) Leg(i * 4, goal, turned);
            }
        }
        public string State => $"{lastTop} react {react} {reactShow:F1} reach {reach:F1} feet {feet[0].on}/{feet[1].on} {feet[0].off.magnitude:F2}/{feet[1].off.magnitude:F2} crouch {crouch:F2}";
        /// <summary>Joints for the motion check: ball of both feet, then the large joints.</summary>
        public void Probe(Transform[] to, float[] rest) { to[0] = legs[3]; to[1] = legs[7]; to[2] = hips; to[3] = spine; to[4] = upper; to[5] = fore; to[6] = hand; to[7] = armL; to[8] = foreL; to[9] = legs[0]; to[10] = legs[1]; to[11] = legs[4]; to[12] = legs[5]; rest[0] = toeRest[0]; rest[1] = toeRest[1]; }

        void Leg(int k, Vector3 goal, Quaternion rot)
        {
            Vector3 s = legs[k].position, e = legs[k + 1].position, h = legs[k + 2].position; float a = Vector3.Distance(s, e), b = Vector3.Distance(e, h), d = Mathf.Clamp(Vector3.Distance(s, goal), Mathf.Abs(a - b) + .02f, (a + b) * .998f);
            var dir = (goal - s).normalized; var pole = Vector3.ProjectOnPlane(e - (s + h) * .5f + transform.forward * .06f, dir).normalized; float c = Mathf.Clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1); var knee = s + dir * (a * c) + pole * (a * Mathf.Sqrt(1 - c * c));
            legs[k].rotation = Quaternion.FromToRotation(e - s, knee - s) * legs[k].rotation; legs[k + 1].rotation = Quaternion.FromToRotation(legs[k + 2].position - legs[k + 1].position, s + dir * d - legs[k + 1].position) * legs[k + 1].rotation; legs[k + 2].rotation = rot;
        }

        // Two-bone reach: moves the hand and the racket by an offset, clamped so the arm never overstretches.
        void Reach(Vector3 delta)
        {
            Vector3 s = upper.position, e = fore.position, h = hand.position, t = h + delta; var keep = hand.rotation;
            float a = Vector3.Distance(s, e), b = Vector3.Distance(e, h), d = Mathf.Clamp(Vector3.Distance(s, t), Mathf.Abs(a - b) + .02f, (a + b) * .995f); var dir = (t - s).normalized;
            // the elbow bends to the side it had; an almost straight arm also remembers the side of the previous frame
            var pole = Vector3.ProjectOnPlane(Quaternion.FromToRotation(h - s, dir) * (e - s), dir); if (Time.time - poleAge < .1f) pole += Vector3.ProjectOnPlane(transform.TransformDirection(elbowPole), dir) * .05f; if (pole.sqrMagnitude < 1e-7f) pole = Vector3.ProjectOnPlane(-transform.forward, dir); pole.Normalize(); elbowPole = transform.InverseTransformDirection(pole); poleAge = Time.time;
            float c = Mathf.Clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1); var elbow = s + dir * (a * c) + pole * (a * Mathf.Sqrt(1 - c * c)); var wrist = s + dir * d;
            upper.rotation = Quaternion.FromToRotation(e - s, elbow - s) * upper.rotation; fore.rotation = Quaternion.FromToRotation(hand.position - fore.position, wrist - fore.position) * fore.rotation; hand.rotation = keep;
        }
    }
}
