using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TP = UnityEngine.InputSystem.TouchPhase;

namespace Padel
{
    /// <summary>Check of the special shots. Command line: -padelSkills folder. Gets all three with points, watches and plays every lesson through the
    /// real keys, tries them with a pad and with fingers, and saves strips of the body around the hit. The user's saved data is not touched.</summary>
    public partial class Game
    {
        System.Collections.IEnumerator SkillCheck(string dir)
        {
            Directory.CreateDirectory(dir); InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var d in InputSystem.devices.ToArray()) if (d is Gamepad) InputSystem.RemoveDevice(d); else InputSystem.DisableDevice(d);
            var kb = InputSystem.AddDevice<Keyboard>("Test keyboard"); var notes = new System.Text.StringBuilder(); int bad = 0; string file = Path.Combine(dir, "report.txt"); bool page = Application.platform == RuntimePlatform.WebGLPlayer; void Put(string f, string text) { if (page) Debug.Log($"PADEL FILE {Path.GetFileName(f)}\n{text}"); else File.WriteAllText(f, text); }
            System.Collections.IEnumerator Snap(string to, string n) { if (!page) { yield return this.Snap(to, n); yield break; } Debug.Log("PADEL PICTURE " + n); Time.timeScale = 0; yield return new WaitForSecondsRealtime(.7f); Time.timeScale = 1; }
             void Check(bool ok, string what) { if (!ok) bad++; notes.Append("\n" + (ok ? "ok   " : "FAIL ") + what); Put(file, "UNFINISHED" + notes); }
            void Keys(params Key[] k) => InputSystem.QueueStateEvent(kb, new KeyboardState(k)); System.Collections.IEnumerator Tap(Key k) { Keys(k); yield return null; yield return null; Keys(); yield return null; yield return null; } System.Collections.IEnumerator Calm() { float w = 0; yield return null; while ((busy || !hudClear) && (w += Time.unscaledDeltaTime) < 6) yield return null; }
            while (!ready) yield return null; titleOn = false; titleCanvas.enabled = false; Random.InitState(5); seed = 11; Time.captureDeltaTime = 1 / 60f; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; var words = System.Environment.GetCommandLineArgs(); int at0 = System.Array.IndexOf(words, "-padelPart"), part = at0 < 0 ? -1 : int.Parse(words[at0 + 1]); MainPage(); yield return new WaitForSeconds(.6f); yield return Snap(dir, "0_main"); Key main = Profile.Web ? Key.A : Key.Space;

            if (part <= 0) {      // without the shot the aim alone changes nothing
            SkillsPage(); yield return new WaitForSeconds(.6f); yield return Snap(dir, "1_skills_poor"); Check(menu.Title == "Skills" && menu.Count == 5 && Profile.Points == 0, "the page opens with nothing earned"); SkillPage(0, MainPage); yield return new WaitForSeconds(.5f); yield return Snap(dir, "1_spin_locked"); Check(menu.Count == 2, "a locked shot cannot be practiced");
            Enter(() => StartDrill(Drill.Ground)); yield return Calm(); while (!(sim.Phase == Phase.Rally && me.Plan.Valid && me.Plan.Time - sim.Time < .9f)) yield return null; me.Pos = me.Plan.Stand; circle = new Vector2(.95f, 0); Keys(main, Key.RightArrow); for (int i = 0; i < 12; i++) yield return null; Check(me.Armed && me.Ask == Ask.Any && Profile.Skill(0) == 0, "without the skill a wide aim stays a plain hit"); yield return Snap(dir, "1_plain"); Keys(); yield return null;
            int had = Profile.Points; { bool down = false; float at = 0; float w = 0; while (sim.DrillGood < 2 && (w += Time.deltaTime) < 25) { Keys(Play(main, ref down, ref at)); yield return null; } Keys(); yield return null; Check(Profile.Points >= had + 2, $"practice earns points ({Profile.Points})"); }
            ToMenu(); yield return Calm(); }
            Profile.Points = 80;

            // the three lessons
            const int W = 300, H = 380, Cols = 8, Rows = 3; var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; var lab = new GameObject("Strip camera").AddComponent<Camera>(); lab.CopyFrom(cam); lab.targetTexture = rt; lab.fieldOfView = 34; lab.rect = new Rect(0, 0, 1, 1); lab.depth = -5; lab.nearClipPlane = .1f; lab.enabled = false; var sheet = new Texture2D(W * Cols, H * Rows, TextureFormat.RGB24, false);
            for (int k = 0; k < 3; k++)
            {
                if (part >= 0 && part != k) continue; string n = $"{k + 2}_{SkillNames[k].Replace(' ', '_')}"; SkillsPage(); yield return new WaitForSeconds(.4f); if (k == 0 || part > 0) yield return Snap(dir, "1_skills_rich"); while (menu.Index != k) yield return Tap(menu.Index < k ? Key.RightArrow : Key.LeftArrow); yield return Tap(Key.Enter); Check(menu.Title == SkillNames[k], "the page of " + SkillNames[k]); int points = Profile.Points;
                yield return Tap(Key.Enter); yield return new WaitForSeconds(.4f); Check(Profile.Skill(k) == Got && Profile.Points == points - Profile.SkillPrice[k], $"got for {points - Profile.Points} points"); yield return Snap(dir, n + "_a_got"); yield return Tap(Key.Enter); yield return Calm(); Check(sim.Drill == Drill.Spin + k && showing == ToWatch, "the example starts");
                bool down = false; float at = 0, wait = 0, landed = 0; int tile = 0, strip = 0, hits = 0, own = 0, stray = 0, late = 0, since = 0, fit = 0; bool wasSwing = false, snapCircle = false; var kinds = new Dictionary<Shot, int>(); float gap = 0; int gaps = 0; System.Action<Athlete, Shot> hit = (p, s) => { if (p != me) return; hits++; kinds[s] = kinds.TryGetValue(s, out int c) ? c + 1 : 1; if (showing == 0) own++; landed = Flat(sim.Landing - me.AimPoint); if (landed < 1) fit++; gap += Vector3.Distance(views[0].Racket.TransformPoint(new Vector3(0, .235f, 0)), sim.Ball.Pos); gaps++; }; sim.OnHit += hit;
                while (Profile.Skill(k) != Learned && (wait += Time.deltaTime) < 100)
                {
                    Keys(showing > 0 ? new Key[0] : Play(main, ref down, ref at, k)); bool stroke = me.Swing != Swing.None || me.Prep > .02f; var a = me.ViewPos; int film = hits - (stroke || !wasSwing ? 0 : 1); lab.enabled = !page && stroke && strip < 4 && Time.frameCount % 3 == 0; float s = strip % 2 == 0 ? 1 : -1; lab.transform.position = a + new Vector3(2.7f * s, 1.2f, strip % 2 == 0 ? .9f : 2.4f); lab.transform.LookAt(a + Vector3.up * .85f); wasSwing = stroke;
                    if (reticle.On && !Loading && !soft) stray++; since = me.Preparing ? since + 1 : 0; if (since == 2 && !reticle.On) late++; if (since == 14 && !snapCircle && showing == 0) { snapCircle = true; yield return Snap(dir, n + "_c_circle"); } if (moment == 1 && hits == 0 && since == 12) yield return Snap(dir, n + "_b_watch"); if (me.Swing != Swing.None && hits == 2 && own == 0 && Mathf.Abs(me.SwingTime - MatchSim.ContactTime[(int)me.Swing]) < .01f) yield return Snap(dir, n + "_b_hit");
                    yield return new WaitForEndOfFrame(); if (lab.enabled) { var was = RenderTexture.active; RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), tile % Cols * W, (Rows - 1 - tile / Cols) * H); RenderTexture.active = was; tile++; } if (tile > 0 && (tile == Cols * Rows || !stroke)) { sheet.Apply(); File.WriteAllBytes(Path.Combine(dir, $"{n}_strip{strip++}.jpg"), sheet.EncodeToJPG(88)); tile = 0; for (int y = 0; y < sheet.height; y += 1) { } } yield return null;
                }
                lab.enabled = false; Keys(); string all = ""; foreach (var q in kinds) all += $" {q.Key} {q.Value}"; Check(Profile.Skill(k) == Learned, $"{SkillNames[k]} learned after {wait:F0} s, {own} own hits:{all}, {fit} of {hits} in the circle, racket {gap / Mathf.Max(1, gaps) * 100:F0} cm from the ball"); Check(stray <= hits && late == 0, $"the circle only while pressed ({stray}), and at once ({late})"); yield return new WaitForSeconds(.6f); yield return Snap(dir, n + "_d_learned");
                wait = 0; while (!(mode == Mode.Menu && !busy) && (wait += Time.deltaTime) < 8) yield return null; yield return Calm(); yield return new WaitForSeconds(.5f); Check(menu.Title == SkillNames[k] && menu.Count == 3, "back on its page"); yield return Snap(dir, n + "_e_page");
            }

            // a match with all of them: the line of keys, the pad and the fingers
            if (part is >= 0 and < 3) { Put(file, (bad == 0 ? "ALL CHECKS OK" : bad + " CHECKS FAILED") + notes); Application.Quit(); yield break; } if (part == 3) for (int k = 0; k < 3; k++) Profile.Skill(k, Learned);
            Launch(false); yield return Calm(); introAge = IntroTime; yield return new WaitForSeconds(.4f); { bool down = false; float at = 0, w = 0; int special = 0, n = 0; sim.OnHit += (p, s) => { if (p == me && Tricky_(s)) special++; if (p == me) n++; }; int shots = 0, want = -1; while ((w += Time.deltaTime) < 70 && mode == Mode.Play) { if (!down) { want = -1; for (int k = 2; k >= 0; k--) if (sim.Phase == Phase.Rally && sim.Intercept(me, Ask.Spin + k).Reachable) { want = k; break; } } Keys(Play(main, ref down, ref at, want)); if (shots < 8 && me.Swing != Swing.None && w > shots * 7 && me.SwingTime > MatchSim.ContactTime[(int)me.Swing] - .02f) yield return Snap(dir, "6_match" + shots++); yield return null; } Keys(); Check(special > 3, $"in a match: {special} special shots of {n} hits"); }
            // the same button on every device: the aim makes the shot, the sign on the racket shows it, and turning the aim away gives the plain one back
            var pad = InputSystem.AddDevice<Gamepad>("Test pad"); yield return null; var ts = InputSystem.AddDevice<Touchscreen>("Test touch"); int id = 3; void Finger(int f, TP ph, Vector2 p) => InputSystem.QueueStateEvent(ts, new TouchState { touchId = f, phase = ph, position = p }); var L = new Vector2(Screen.width * .2f, Screen.height * .3f); float far = Screen.width * .07f;
            foreach (bool finger in new[] { false, true }) for (int k = 0; k < 3; k++)
            {
                var want = Ask.Spin + k; var aim = k == 0 ? new Vector2(1, 0) : new Vector2(.3f, -.95f); StartDrill(Drill.Spin + k); wantTouch = finger; if (finger) { id += 2; Finger(id, TP.Began, L); yield return null; yield return null; }
                while (!(sim.Phase == Phase.Rally && sim.HitTeam != 0 && me.Plan.Valid && me.Plan.Time - sim.Time < .95f)) yield return null; me.Pos = me.Plan.Stand; circle = Vector2.zero; yield return null;
                if (finger) { Finger(id + 1, TP.Began, touch.Where(Ask.Any)); yield return null; yield return null; yield return null; } else { InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.South)); yield return null; yield return null; yield return null; } var once = me.Ask; float had = me.Charge;
                if (finger) Finger(id, TP.Moved, L + aim * far); else InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = aim }.WithButton(GamepadButton.South)); for (int i = 0; i < 14; i++) yield return null; Check(once == Ask.Any && me.Preparing && me.Ask == want && me.Charge > had, $"{(finger ? "touch" : "pad")}: one button, {once} becomes {me.Ask} by the aim"); yield return Snap(dir, "7_" + (finger ? "touch" : "pad") + k);
                if (finger) Finger(id, TP.Moved, L + new Vector2(0, 1) * far); else InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = new Vector2(0, 1) }.WithButton(GamepadButton.South)); for (int i = 0; i < 14; i++) yield return null; Check(me.Ask == Ask.Any, $"aiming away gives the plain hit back ({me.Ask}, held {me.Preparing})");
                if (finger) { Finger(id + 1, TP.Ended, touch.Where(Ask.Any)); Finger(id, TP.Ended, L); } else InputSystem.QueueStateEvent(pad, new GamepadState()); yield return null; yield return null;
            }
            InputSystem.RemoveDevice(pad); Check(touch.WayCount == 2, "touch: lob and soft shot around the racket, nothing else");
            Put(file, (bad == 0 ? "ALL CHECKS OK" : bad + " CHECKS FAILED") + notes); Application.Quit();
        }
        static bool Tricky_(Shot s) => s is Shot.Spin or Shot.OwnGlass or Shot.Tween;
        /// <summary>A person who runs to the ring, holds the key and lets go in the green.</summary>
        Key[] Play(Key hit, ref bool down, ref float at, int k = -1)
        {
            var l = new List<Key>(); if (sim.Phase == Phase.Rally) RunKeys(l, me); bool serve = sim.Phase == Phase.PreServe && sim.Server == me && sim.Drill == Drill.None; float left = me.Plan.Valid ? me.Plan.Time - sim.Time : 9; if (!down && (serve || sim.Phase == Phase.Rally && sim.HitTeam != me.Team && left < .86f && left > .34f && me.Swing == Swing.None && !me.Armed)) { down = true; at = sim.Time; } else if (down && (sim.Time - at > .39f || left < .30f)) down = false; if (down) { l.Add(hit); if (k >= 0) { l.RemoveAll(q => q is Key.UpArrow or Key.DownArrow or Key.LeftArrow or Key.RightArrow); l.Add(k == 0 ? Key.RightArrow : Key.DownArrow); } } return l.ToArray();
        }
    }
}
