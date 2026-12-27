using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Padel
{
    /// <summary>Lets the film camera move after everything else in the frame.</summary>
    [DefaultExecutionOrder(9000)]
    public class LateStep : MonoBehaviour { public Action Do; void LateUpdate() => Do?.Invoke(); }

    /// <summary>The game films itself. Command line: -padelFilm folder script.txt. Every line of the script is one take, written as key=value words:
    /// name, kind (title, lobby, launch, match, final, end, scout), venue, seed, human, skill, from (match seconds), len (film seconds), cam, hero, side, hud, slow (from:to:speed).
    /// Each frame is 1/60 s of the match however long it takes to draw, so the film is always smooth. The sound is written next to the pictures.</summary>
    public partial class Game
    {
        Dictionary<string, string> take; string S(string k, string d = "") => take.TryGetValue(k, out var v) ? v : d; float F(string k, float d = 0) => take.TryGetValue(k, out var v) ? float.Parse(v, CultureInfo.InvariantCulture) : d; int N(string k, int d = 0) => Mathf.RoundToInt(F(k, d));
        RenderTexture filmed; int pending; string filmDir; readonly System.Collections.Concurrent.ConcurrentBag<byte[]> plates = new System.Collections.Concurrent.ConcurrentBag<byte[]>(); BinaryWriter tape; int frameNo; StreamWriter events; Keyboard fingers;

        System.Collections.IEnumerator Film(string dir, string script)
        {
            Directory.CreateDirectory(dir); while (!ready) yield return null; yield return null; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var d in InputSystem.devices.ToArray()) if (d is Gamepad) InputSystem.RemoveDevice(d); else InputSystem.DisableDevice(d); fingers = InputSystem.AddDevice<Keyboard>("Film keyboard");
            yield return Size(); Behind(); Cursor.visible = false; Profile.Hints = false; Profile.Music = 0; for (int i = 0; i < 4; i++) { var s = PlayerPrefs.GetString("name" + i, ""); if (s.Length > 0) Profile.Name(i, s); }
            var args = Environment.GetCommandLineArgs(); int st = Array.IndexOf(args, "-padelStep"); SetQuality(3); if (st >= 0 && way != Way.Plain && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u) Step(u, int.Parse(args[st + 1])); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            Profile.Filming = true; Time.captureDeltaTime = 1 / 60f; if (!AudioRenderer.Start()) Debug.LogError("PADEL film: no sound"); var late = gameObject.AddComponent<LateStep>(); late.Do = FilmEye; File.WriteAllText(Path.Combine(dir, "sound.txt"), $"{AudioSettings.outputSampleRate} {(AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2)}");
            float began = Time.realtimeSinceStartup; var log = new System.Text.StringBuilder($"{Screen.width}x{Screen.height} {way} step {step}\n");
            foreach (var line in File.ReadAllLines(script))
            {
                var t = line.Trim(); if (t.Length == 0 || t[0] == '#') continue; take = new Dictionary<string, string>(); foreach (var w in t.Split(' ')) { int e = w.IndexOf('='); if (e > 0) take[w.Substring(0, e)] = w.Substring(e + 1); }
                filmDir = Path.Combine(dir, S("name", "take")); Directory.CreateDirectory(filmDir); float a = Time.realtimeSinceStartup; yield return S("kind") == "scout" ? Scout() : Take(); log.AppendLine($"{S("name")} {frameNo} frames in {Time.realtimeSinceStartup - a:F0} s" + Memory()); File.WriteAllText(Path.Combine(dir, "progress.txt"), log.ToString());
            }
            while (Volatile.Read(ref pending) > 0) yield return null; AudioRenderer.Stop(); log.AppendLine($"done in {Time.realtimeSinceStartup - began:F0} s"); File.WriteAllText(Path.Combine(dir, "done.txt"), log.ToString()); Application.Quit();
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetActiveWindow(); [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr w, IntPtr after, int x, int y, int cx, int cy, uint flags);
        /// <summary>The picture is larger than the desktop; it is drawn behind the other windows, so the computer stays usable.</summary>
        static void Behind() { var w = GetActiveWindow(); if (w != IntPtr.Zero) SetWindowPos(w, (IntPtr)1, 0, 0, 0, 0, 0x13); }
#else
        static void Behind() { }
#endif

        // ---------------------------------------------------------------- one frame of picture and sound
        void Sound(bool keep)
        {
            CountRebuilders();
            int ch = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2, n = AudioRenderer.GetSampleCountForCaptureFrame() * ch; using var b = new NativeArray<float>(n, Allocator.Temp); AudioRenderer.Render(b); if (!keep || tape == null) return; foreach (float x in b) tape.Write(x);
        }
        /// <summary>What the pictures and shapes take up, and which render textures there are: a number that grows from take to take is a leak.</summary>
        static readonly System.Collections.Generic.HashSet<object> made = new System.Collections.Generic.HashSet<object>(); static int kept;
        /// <summary>Counts the buffers of the picture rebuilding (DLSS or STP) that Unity has made so far, and those in use.</summary>
        static void CountRebuilders()
        {
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
            var up = typeof(UnityEngine.Rendering.Universal.UniversalRenderPipeline).GetField("upscaling", F)?.GetValue(null); var man = up?.GetType().GetField("m_ContextManager", F)?.GetValue(up); if (!(man?.GetType().GetField("m_Contexts", F)?.GetValue(man) is System.Collections.IDictionary all)) return; kept = all.Count; foreach (var o in all.Values) made.Add(o);
        }
        static string Memory()
        {
            long Sum(UnityEngine.Object[] a) { long n = 0; foreach (var o in a) n += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(o); return n / 1048576; }
            var rt = Resources.FindObjectsOfTypeAll<RenderTexture>(); var tx = Resources.FindObjectsOfTypeAll<Texture2D>(); var me = Resources.FindObjectsOfTypeAll<Mesh>(); var ma = Resources.FindObjectsOfTypeAll<Material>();
            var by = new System.Collections.Generic.Dictionary<string, int>(); foreach (var r in rt) { string k = $"{r.name}/{r.width}x{r.height}"; by[k] = by.TryGetValue(k, out int c) ? c + 1 : 1; } var many = new System.Text.StringBuilder(); foreach (var k in by) if (k.Value > 2) many.Append($" {k.Key}*{k.Value}");
            return $" | rebuilders made {made.Count} in use {kept} | graphics {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576} MB, render textures {rt.Length} {Sum(rt)} MB, textures {tx.Length} {Sum(tx)} MB, meshes {me.Length} {Sum(me)} MB, materials {ma.Length};{many}";
        }
        void Picture()
        {
            if (N("blind") == 1) return;   // blind=1: play without keeping pictures, for measurements
            int w = Screen.width, h = Screen.height; if (!filmed || filmed.width != w || filmed.height != h) { if (filmed) filmed.Release(); filmed = new RenderTexture(w, h, 0, GraphicsFormat.R8G8B8A8_SRGB); filmed.Create(); }
            ScreenCapture.CaptureScreenshotIntoRenderTexture(filmed); while (Volatile.Read(ref pending) > 7) { AsyncGPUReadback.WaitAllRequests(); Thread.Sleep(3); }
            string file = Path.Combine(filmDir, frameNo.ToString("00000") + ".jpg"); Interlocked.Increment(ref pending); int row = w * 4;
            AsyncGPUReadback.Request(filmed, 0, TextureFormat.RGBA32, r =>
            {
                if (r.hasError) { Interlocked.Decrement(ref pending); Debug.LogError("PADEL film: a picture was lost, " + file); return; }
                if (!plates.TryTake(out var p) || p.Length != row * h) p = new byte[row * h]; var d = r.GetData<byte>(); for (int y = 0; y < h; y++) NativeArray<byte>.Copy(d, y * row, p, (h - 1 - y) * row, row);
                Task.Run(() => { try { File.WriteAllBytes(file, ImageConversion.EncodeArrayToJPG(p, GraphicsFormat.R8G8B8A8_SRGB, (uint)w, (uint)h, 0, 91)); } catch (Exception e) { Debug.LogException(e); } finally { plates.Add(p); Interlocked.Decrement(ref pending); } });
            });
        }

        // ---------------------------------------------------------------- a scripted person with a keyboard, the same way every time
        bool pressing; float pressedAt; Key pressKey; float goX; System.Random whim;
        void Fingers()
        {
            var l = new List<Key>(); if (me != null && mode == Mode.Play && !demo)
            {
                bool serve = sim.Phase == Phase.PreServe && sim.Server == me; float left = me.Plan.Valid ? me.Plan.Time - sim.Time : 9;
                if (!pressing && (serve || sim.Phase == Phase.Rally && left < .82f && left > .34f && me.Swing == Swing.None && !me.Armed))
                {
                    pressing = true; pressedAt = sim.Time; bool high = me.Plan.Valid && me.Plan.Ball.y > 1.95f; float them = (sim.Players[2].Pos.x + sim.Players[3].Pos.x) * .5f; goX = Mathf.Abs(them) > .8f ? -Mathf.Sign(them) * .75f : whim.NextDouble() < .5 ? .7f : -.7f; pressKey = serve ? Key.Space : high ? Key.Space : sim.NetTaken(me.Team) && whim.NextDouble() < .45 ? Key.L : Key.Space;
                }
                else if (pressing && (sim.Time - pressedAt > .39f || left < .30f)) pressing = false;
                RunKeys(l, me); if (pressing) l.Add(pressKey); if (me.Armed || me.Swing != Swing.None) { if (goX > me.Aim.x + .1f) l.Add(Key.RightArrow); else if (goX < me.Aim.x - .1f) l.Add(Key.LeftArrow); }
            }
            else pressing = false;
            InputSystem.QueueStateEvent(fingers, new KeyboardState(l.ToArray()));
        }

        // ---------------------------------------------------------------- takes
        void Set(int v, bool human, float skill)
        {
            StopCameraWork(); ClearStand(); shot = 0; menu.Close(); titleOn = false; if (titleCanvas) { Destroy(titleCanvas.gameObject); titleCanvas = null; } Profile.Venue = v; if (venue.Now != v) venue.Set(v); venue.Turn(false); venue.Focus(0); fx.Stop(); seed = N("seed", 5); UnityEngine.Random.InitState(seed); whim = new System.Random(seed); cupMatch = champion = cheering = false; saved = null; lesson = -1; pressing = false; heldA = null;
            Build(!human, skill); mode = Mode.Play; near = 0; cam.nearClipPlane = .1f; fill.enabled = false; hud.Fade(false); hud.Intro(false); hud.ShowPlay(human); hud.Hint(""); hud.Canvas.enabled = N("hud", human ? 1 : 0) == 1; menu.Canvas.enabled = human; Listen(sim);
        }
        void StopCameraWork() { eyeMode = "game"; Time.timeScale = 1; }
        void Listen(MatchSim m)
        {
            void W(string s) { events?.WriteLine($"{(tape != null || S("kind") == "scout" ? frameNo : -1)}\t{m.Time:F2}\t{s}"); }
            m.OnHit += (p, s) => W($"hit P{p.Index} {s} {p.Swing} {m.LastKmh:F0}km/h n{m.RallyHits} ball {m.Ball.Pos.x:F1},{m.Ball.Pos.y:F1},{m.Ball.Pos.z:F1} at {p.Pos.x:F1},{p.Pos.z:F1}"); m.OnPoint += (t, r, g) => W($"POINT team{t} {r} rally {m.RallyHits} last P{(m.LastHitter != null ? m.LastHitter.Index : -1)} {m.LastShot} game {g} score {m.Score.Text(0)}:{m.Score.Text(1)} games {m.Score.Games[0]}:{m.Score.Games[1]}"); m.OnContact += (e, p, v) => { if (e == BallEvent.Glass && v > 5) W($"glass {p.x:F1},{p.y:F1},{p.z:F1} {v:F0}"); };
        }
        System.Collections.IEnumerator Take()
        {
            var eof = new WaitForEndOfFrame(); string kind = S("kind", "match"); int v = N("venue"), count = Mathf.RoundToInt(F("len", 5) * 60); float from = F("from"); bool human = N("human") == 1; frameNo = 0; events = new StreamWriter(Path.Combine(filmDir, "events.txt"));
            var slow = Array.ConvertAll(S("slow", "0:0:1").Split(':'), x => float.Parse(x, CultureInfo.InvariantCulture)); float pace = 1; eyeHero = N("hero"); eyeSide = F("side", 1); eyePush = F("push"); eyeLens = F("lens"); eyeTurn = F("turn", 26);
            if (kind == "title" || kind == "end") { StopCameraWork(); ClearStand(); fx.Stop(); menu.Close(); Profile.Venue = v; if (venue.Now != v) venue.Set(v); venue.Turn(false); seed = N("seed", 5); UnityEngine.Random.InitState(seed); Build(true, .8f); mode = Mode.Menu; shot = 0; titleOn = true; hud.Canvas.enabled = true; hud.ShowPlay(false); hud.Intro(false); hud.Fade(false); if (!titleCanvas) { Wordmark(true); titleGroup.alpha = 1; } titleAge = F("age"); from = F("from", 3); eyeMode = kind; Listen(sim); }
            else if (kind == "lobby") { StopCameraWork(); Profile.Venue = v; if (venue.Now != v) venue.Set(v); titleOn = false; if (titleCanvas) { Destroy(titleCanvas.gameObject); titleCanvas = null; } Build(true, .8f); mode = Mode.Menu; hud.Canvas.enabled = menu.Canvas.enabled = true; hud.ShowPlay(false); hud.Fade(false); UnityEngine.Random.InitState(N("seed", 5)); FriendlyPage(); from = -1; }
            else if (kind == "launch") { Set(v, true, F("skill", .6f)); mode = Mode.Menu; hud.ShowPlay(false); Launch(false); from = -1; }
            else { Set(v, human, F("skill", .75f)); if (kind == "final") for (int i = 0; i < 60 && !sim.Score.MatchPoint(0); i++) sim.Award(0); }
            // up to the moment before the take nothing has to be drawn
            var run = sim; if (from > 0) { cam.enabled = false; while (run.Time < from - .6f && sim == run) { if (human) Fingers(); yield return eof; Sound(false); } } cam.enabled = true; if (kind != "title" && kind != "end") eyeMode = S("cam", "game"); eyeFresh = true;
            if (from >= 0) while (run.Time < from && sim == run) { if (human) Fingers(); yield return eof; Sound(false); } else for (int i = 0; i < (kind == "lobby" ? 90 : 0); i++) { yield return eof; Sound(false); }
            tape = new BinaryWriter(new BufferedStream(File.Create(Path.Combine(filmDir, "sound.f32")), 1 << 20)); bool heard = false;
            for (frameNo = 0; frameNo < count; frameNo++)
            {
                if (kind == "launch" && !heard && mode == Mode.Intro) { heard = true; Listen(sim); events.WriteLine($"{frameNo}\t0\tintro"); }
                if (slow[2] < 1) { bool in1 = sim.Time >= slow[0] && sim.Time < slow[1]; pace = Mathf.MoveTowards(pace, in1 ? slow[2] : 1, 1 / 60f * (in1 ? 9 : 4)); Time.timeScale = pace; }
                if (human || kind == "launch") Fingers(); yield return eof; Sound(true); Picture(); if (mode == Mode.Results && events != null && !heard) { heard = true; events.WriteLine($"{frameNo}\t{sim.Time:F2}\tresults"); }
            }
            Time.timeScale = 1; tape.Dispose(); tape = null; events.Dispose(); events = null; InputSystem.QueueStateEvent(fingers, new KeyboardState()); while (Volatile.Read(ref pending) > 0) { yield return eof; Sound(false); }
        }
        /// <summary>Plays matches without drawing them and writes down what happens when, to find the moments worth filming. seeds=1:8 len=90</summary>
        System.Collections.IEnumerator Scout()
        {
            var eof = new WaitForEndOfFrame(); var z = S("seeds", "1:3").Split(':'); bool human = N("human") == 1; events = new StreamWriter(Path.Combine(filmDir, "events.txt"));
            for (int s = int.Parse(z[0]); s <= int.Parse(z[1]); s++)
            {
                take["seed"] = s.ToString(); events.WriteLine($"== seed {s} human {human} skill {F("skill", .75f)}"); Set(N("venue"), human, F("skill", .75f)); if (S("form") == "final") for (int i = 0; i < 60 && !sim.Score.MatchPoint(0); i++) sim.Award(0); cam.enabled = false; var run = sim; for (frameNo = 0; run.Time < F("len", 60) && sim == run && mode == Mode.Play; frameNo++) { if (human) Fingers(); yield return eof; Sound(false); }
            }
            cam.enabled = true; events.Dispose(); events = null;
        }

        // ---------------------------------------------------------------- film cameras
        string eyeMode = "game"; int eyeHero; float eyeSide = 1, eyePush, eyeLens, eyeTurn = 26; bool eyeFresh; Vector3 eyePos, eyeAt; float eyeAge;
        void FilmEye()
        {
            if (!Profile.Filming || eyeMode == "game" || !cam.enabled) return; if (eyeMode == "end") { Ui.Put(titlePress, "Windows   |   Mac   |   Android   |   Browser"); titlePress.color = Color.white; return; } if (eyeMode == "title") { titlePress.color = new Color(1, 1, 1, 0); return; } if (mode != Mode.Play && mode != Mode.Results) return;
            float dt = Profile.Step; if (eyeFresh) eyeAge = 0; eyeAge += dt; var b = sim.BallHeld ? HeldBall() : sim.BallView; var p = sim.Players[eyeHero]; var h = p.ViewPos; float s = eyeSide, f = p.Forward, sharp = 0, k = 2.2f, turn = 5; Vector3 goal, at; float lens = 40;
            switch (eyeMode)
            {
                case "rail": goal = new Vector3(s * 4.55f, 1.05f + eyeAge * eyePush * .3f, Mathf.Clamp(h.z - f * 2.6f, -8.6f, 8.6f)); at = Vector3.Lerp(h + Vector3.up * 1.1f, b, .45f); lens = 50; break;                               // low along the side wall
                case "net": goal = new Vector3(s * (4.6f - eyeAge * eyePush), 1.35f, f * .5f); at = Vector3.Lerp(h + Vector3.up * 1.05f, b, .22f); lens = 38; k = 1.6f; sharp = 1; break;                                                   // from the net post towards the player
                case "hero": goal = h + Quaternion.Euler(0, s * f * (eyeTurn + eyeAge * eyePush), 0) * new Vector3(0, 1.15f, f * 3.5f); at = h + Vector3.up * 1.12f; lens = 36; k = 3.5f; turn = 8; sharp = 1; break;                                                       // in front of the player
                case "back": goal = h + new Vector3(s * 1.1f, 2.05f, -f * 3.7f); at = Vector3.Lerp(h + new Vector3(0, .95f, f * 5), b, .25f); lens = 52; k = 5; break;                                                              // over the shoulder
                case "glass": goal = new Vector3(s * (2.6f - eyeAge * eyePush), 1.5f, -f * 13.0f); at = Vector3.Lerp(new Vector3(0, 1.2f, -f * 3), b, .3f); lens = 44; k = 1.2f; break;                                              // from outside through the back glass
                case "crane": { float u = Mathf.SmoothStep(0, 1, eyeAge / 5.5f); goal = Vector3.Lerp(new Vector3(s * 15.5f, 10.5f, -6.5f), new Vector3(s * 5.5f, 7.4f, -14.6f), u); at = new Vector3(0, .3f, -.8f); lens = Mathf.Lerp(46, 42, u); k = 60; turn = 60; break; }
                case "face": { var v = views[eyeHero]; var q = v.Head.position; goal = q + v.transform.forward * 1.55f + v.transform.right * s * .55f + Vector3.up * .04f; at = q + Vector3.up * .06f; lens = 24; k = 9; turn = 16; sharp = 2; break; }
                default: goal = camPos; at = camLook; break;
            }
            if ((eyeMode == "back" || eyeMode == "hero") && !p.Outdoors) { goal.x = Mathf.Clamp(goal.x, -4.45f, 4.45f); goal.z = Mathf.Clamp(goal.z, -9.55f, 9.55f); } if (eyeLens > 0) lens = eyeLens; if (eyeFresh) { eyeFresh = false; eyePos = goal; eyeAt = at; } else { eyePos = Vector3.Lerp(eyePos, goal, 1 - Mathf.Exp(-k * dt)); eyeAt = Vector3.Lerp(eyeAt, at, 1 - Mathf.Exp(-turn * dt)); }
            cam.transform.position = eyePos; cam.transform.LookAt(eyeAt); cam.fieldOfView = lens; cam.nearClipPlane = .1f; float far = Vector3.Distance(eyePos, sharp == 2 ? views[eyeHero].Head.position : h + Vector3.up); venue.Focus(sharp > 0 ? far : 0); flashLight.intensity *= .3f;
        }
    }
}
