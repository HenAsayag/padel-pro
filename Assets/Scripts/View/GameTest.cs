using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TP = UnityEngine.InputSystem.TouchPhase;

namespace Padel
{
    /// <summary>Automatic check. Command line: -padelShots folder. Walks through every page and plays through the real
    /// input path with virtual devices, saves pictures and frame times, then quits. The user's saved data is not touched.</summary>
    public partial class Game
    {
        System.Collections.IEnumerator Shots(string dir)
        {
            Directory.CreateDirectory(dir); InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var d in InputSystem.devices.ToArray()) if (d is Gamepad) InputSystem.RemoveDevice(d); else InputSystem.DisableDevice(d);      // whoever uses the computer meanwhile cannot disturb the check
            var kb = InputSystem.AddDevice<Keyboard>("Test keyboard"); var notes = new System.Text.StringBuilder(); int bad = 0; string file = Path.Combine(dir, "report.txt");
            void Check(bool ok, string what) { if (!ok) bad++; notes.Append("\n" + (ok ? "ok   " : "FAIL ") + what); File.WriteAllText(file, "UNFINISHED" + notes); }
            void Keys(params Key[] k) => InputSystem.QueueStateEvent(kb, new KeyboardState(k));
            System.Collections.IEnumerator Tap(Key k) { Keys(k); yield return null; yield return null; Keys(); yield return null; yield return null; }
            System.Collections.IEnumerator Calm() { float w = 0; yield return null; while ((busy || !hudClear) && (w += Time.unscaledDeltaTime) < 4) yield return null; }
            System.Collections.IEnumerator Pick(int row) { while (menu.Index != row) { int had = menu.Index; yield return Tap(menu.Index < row ? Key.DownArrow : Key.UpArrow); if (menu.Index == had) { Check(false, "arrow keys move the selection on " + menu.Title); yield break; } } yield return Tap(Key.Enter); }
            // on the tiled main page the shortest way is looked up first and then walked with the real arrow keys
            System.Collections.IEnumerator Walk(int to)
            {
                var from = new int[menu.Count]; var key = new Key[menu.Count]; for (int i = 0; i < from.Length; i++) from[i] = -2; var q = new System.Collections.Generic.Queue<int>(); q.Enqueue(menu.Index); from[menu.Index] = -1; while (q.Count > 0) { int a = q.Dequeue(); foreach (var (x, y, k) in new[] { (1, 0, Key.RightArrow), (-1, 0, Key.LeftArrow), (0, 1, Key.UpArrow), (0, -1, Key.DownArrow) }) { int b = menu.Beside(a, x, y); if (b >= 0 && from[b] == -2) { from[b] = a; key[b] = k; q.Enqueue(b); } } }
                if (from[to] == -2) { Check(false, "no way with the arrows to tile " + to); yield break; } var way = new System.Collections.Generic.Stack<Key>(); for (int a = to; from[a] >= 0; a = from[a]) way.Push(key[a]); while (way.Count > 0) yield return Tap(way.Pop()); Check(menu.Index == to, "arrows reach tile " + to);
            }
            System.Collections.IEnumerator Main(int to) { yield return Walk(to); yield return Tap(Key.Enter); }
            Check(titleOn && !menu.IsOpen, "the title screen comes first"); yield return new WaitForSeconds(1.5f); yield return Snap(dir, "a_title"); { SetQuality(3); yield return new WaitForSeconds(1.5f); int first = Time.frameCount; float at = Time.realtimeSinceStartup; yield return new WaitForSeconds(3); float fps = (Time.frameCount - first) / (Time.realtimeSinceStartup - at); Check(fps > 50, $"ultra quality runs at {fps:F0} pictures per second, drawn at {scale:F2} of {Screen.width}x{Screen.height}, screen {Screen.currentResolution.refreshRateRatio.value:F0} Hz"); SetQuality(Profile.Quality); titleCanvas.enabled = false; yield return Snap(dir, "a_title_clean"); titleCanvas.enabled = true; } yield return Tap(Key.Space); Check(!titleOn && menu.IsOpen, "any key opens the menu");
            for (int i = 0; i < 4; i++) { var rt = (RenderTexture)faces[i]; var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); RenderTexture.active = old; var c = t.GetPixel(rt.width / 2, rt.height / 2); Check(c.r > c.b, $"scoreboard picture of player {i + 1}"); Destroy(t); }
            yield return new WaitForSeconds(1.2f); yield return Snap(dir, "a0_main"); { var play = menu.Where(0, 1); Check(play.x > Screen.width * .92f && play.y < Screen.height * .2f, $"the lobby fills the screen from the start ({play})"); } Check(stand.Count == 4 && !views[0].gameObject.activeSelf, "the four players stand in the lobby alone"); string[] shots = { "play", "cup", "practice", "players", "records", "settings", "how", "credits" }; string main = menu.Title;
            for (int i = 1; i < 16; i++) { yield return Main(i); if (i > 7) { Check(menu.Title != main && menu.Count == (i == 12 ? 5 : 4), $"lobby button {i} opens: {menu.Title}"); yield return new WaitForSeconds(.4f); if (i < 14) yield return Snap(dir, "a" + i + "_choose"); yield return Tap(Key.Escape); Check(menu.Title == main, "Esc returns to the lobby"); continue; } Check(menu.Title != main, "page opens: " + shots[i]); yield return new WaitForSeconds(i == 4 || i == 5 || i == 7 ? .5f : 1.1f); yield return Snap(dir, "a" + (i + 1) + "_" + shots[i]); if (i == 5) for (int tab = 1; tab < 3; tab++) { while (menu.Index > 0) yield return Tap(Key.UpArrow); yield return Tap(Key.RightArrow); yield return new WaitForSeconds(.5f); yield return Snap(dir, "a6_settings" + tab); } yield return Tap(Key.Escape); Check(menu.Title == main && menu.Index == i, "Esc returns to the same row"); }

            // the finger-sized menu in the shape of a phone, operated by touch
            var tm = InputSystem.AddDevice<Touchscreen>("Menu touch"); int tid = 40; Screen.SetResolution(1600, 720, false); for (int i = 0; i < 12; i++) yield return null; Ui.Touch = true; MainPage(); yield return new WaitForSeconds(.8f); yield return Snap(dir, "t0_main");
            System.Collections.IEnumerator Poke(Vector2 at) { tid++; InputSystem.QueueStateEvent(tm, new TouchState { touchId = tid, phase = TP.Began, position = at }); yield return null; yield return null; InputSystem.QueueStateEvent(tm, new TouchState { touchId = tid, phase = TP.Ended, position = at }); yield return null; yield return null; yield return new WaitForSeconds(.35f); }
            for (int i = 1; i < 8; i++) { yield return Poke(menu.Where(i)); Check(menu.Title != main, "touch opens: " + shots[i]); if (i == 1) { int pl = Profile.Player; yield return Poke(menu.Where(1, .92f)); Check(Profile.Player == (pl + 1) % 4, "touch: the right arrow goes on"); yield return Poke(menu.Where(1, .08f)); Check(Profile.Player == pl, "touch: the left arrow goes back"); } yield return new WaitForSeconds(.6f); yield return Snap(dir, "t" + (i + 1) + "_" + shots[i]); if (menu.Title == main) continue; yield return Poke(menu.Where(-1)); Check(menu.Title == main, "touch: back button"); }
            // every match setting is chosen by touch and shown on the lobby afterwards
            foreach (var (row, option, done, now) in new (int, int, int, Func<int>)[] { (8, 2, 3, () => Profile.Venue), (9, 0, 3, () => Profile.Level), (10, 1, 3, () => Profile.Speed), (11, 1, 3, () => Profile.Length), (12, 2, 4, () => Profile.Player), (13, 1, 3, () => Profile.Mate - 1) })
            {
                int before = now(); yield return Poke(menu.Where(row)); string head = menu.Title; yield return Poke(menu.Where(option)); yield return new WaitForSeconds(.3f); yield return Snap(dir, "u" + row); Check(now() == option && menu.Title == head, $"touch: {head} option {option}"); yield return Poke(menu.Where(done)); Check(menu.Title == main, "touch: Done returns to the lobby"); if (row == 8) Check(venue.Now == option, "the court behind the lobby changes"); if (row == 13) yield return Snap(dir, "u_after"); yield return Poke(menu.Where(row)); yield return Poke(menu.Where(before)); yield return Poke(menu.Where(before)); Check(now() == before && menu.Title == main, "touch: the marked option goes back");
            }
            { var body = cam.WorldToScreenPoint(stand[0].transform.position + Vector3.up * .8f); yield return Poke(body); Check(menu.Title != main, "touch: a player answers on the body"); yield return Poke(menu.Where(menu.Count - 1)); }
            Ui.Touch = false; wantTouch = false; InputSystem.RemoveDevice(tm); Screen.SetResolution(1280, 720, false); for (int i = 0; i < 12; i++) yield return null; home = 0; MainPage(); yield return null;

            // names, kit, venues and settings through the keyboard
            yield return Main(3); yield return Tap(Key.DownArrow); yield return Tap(Key.Enter); Check(menu.Editing, "name editing opens"); for (int i = 0; i < 12; i++) yield return Tap(Key.Backspace); foreach (char c in "דנה") InputSystem.QueueTextEvent(kb, c); yield return null; yield return null; yield return Snap(dir, "a9_edit"); yield return Tap(Key.Enter); Check(Profile.Name(0) == "דנה", "name is saved: " + Profile.Name(0));
            yield return Tap(Key.DownArrow); yield return Tap(Key.RightArrow); Check(Profile.Kit(0) == 1, "kit colour changes"); yield return new WaitForSeconds(.4f); yield return Snap(dir, "b0_kit"); yield return Tap(Key.Escape); int music = Profile.Music; yield return Main(5); yield return Tap(Key.RightArrow); Check(Profile.Music == music + 1, "volume changes"); Check(Profile.Speed == 0, "normal speed is the default"); yield return Tap(Key.Escape);
            yield return Main(8); for (int i = 0; i < 3; i++) { yield return Walk((i + 2) % 3); yield return Tap(Key.Enter); yield return Tap(Key.Enter); Check(menu.Title == main && venue.Now == (i + 2) % 3, "keys choose court " + venue.Now); yield return new WaitForSeconds(.7f); yield return Snap(dir, "b" + (i + 1) + "_venue" + venue.Now); if (i < 2) yield return Main(8); }

            yield return Main(0); yield return Calm(); Check(mode == Mode.Intro && views[0].gameObject.activeSelf && ball.gameObject.activeSelf, "the introduction runs"); yield return new WaitForSeconds(1f); yield return Snap(dir, "c0_intro"); yield return new WaitForSeconds(1.7f); yield return Snap(dir, "c1_intro"); yield return Tap(Key.Space); yield return null; Check(mode == Mode.Play && !menu.IsOpen, "a key skips the introduction"); if (mode != Mode.Play) { Application.Quit(); yield break; }

            float walkedTo = 0; Vector3 was = me.Pos; float t0 = Time.time, next = 1f, pressAt = 0; int n = 0, frames = 0; float worst = 0, sum = 0; int hits = 0, mine = 0, green = 0; bool down = false; string misses = ""; sim.OnHit += (p, s) => { hits++; if (p.Human) mine++; }; sim.OnMiss += (p, m) => misses += " " + m;
            // a scripted person: loads early, lets go in the green zone, slides the aim with the arrows
            bool runs = true; Key[] Hands(Key hit, float aimX, float aimY)
            {
                var l = new System.Collections.Generic.List<Key>(); if (runs && sim.Phase == Phase.Rally) RunKeys(l, me); bool serve = sim.Phase == Phase.PreServe && sim.Server == me && sim.Drill == Drill.None; float left = me.Plan.Valid ? me.Plan.Time - sim.Time : 9;
                if (!down && (serve || sim.Phase == Phase.Rally && left < .82f && left > .34f && me.Swing == Swing.None && !me.Armed)) { down = true; pressAt = sim.Time; } else if (down && (sim.Time - pressAt > .39f || left < .30f)) { down = false; if (me.Charge >= .75f && me.Charge <= .95f) green++; }
                if (down) l.Add(hit); if (me.Armed || me.Swing != Swing.None) { if (aimX > me.Aim.x + .1f) l.Add(Key.RightArrow); else if (aimX < me.Aim.x - .1f) l.Add(Key.LeftArrow); if (aimY < me.Aim.y - .1f) l.Add(Key.DownArrow); else if (aimY < 5 && aimY > me.Aim.y + .1f) l.Add(Key.UpArrow); }
                return l.ToArray();
            }
            string slow = ""; bool starShot = false; int closeShots = 0;
            while (Time.time - t0 < 24)
            {
                Keys(Hands(sim.RallyHits % 5 == 3 ? Key.L : Key.Space, sim.RallyHits % 4 < 2 ? .7f : -.7f, 9)); walkedTo += (me.Pos - was).magnitude; was = me.Pos;
                if (Time.time - t0 > 1) { sum += Time.unscaledDeltaTime; frames++; if (Time.unscaledDeltaTime > .05f) slow += $" [{Time.time - t0:F1}s {Time.unscaledDeltaTime * 1000:F0}ms]"; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
                if (closeUp.enabled && closeShots < 2 && starTime < 1.2f && !starShot) { starShot = true; yield return Snap(dir, "d_close" + closeShots++); } else if (!closeUp.enabled) starShot = false;
                if (n < 8 && (Time.time - t0 > next || me.Swing != Swing.None && Mathf.Abs(me.SwingTime - MatchSim.ContactTime[(int)me.Swing]) < .03f && Time.time - t0 > next - 1.4f)) { next = Time.time - t0 + 2.8f; yield return Snap(dir, "d" + n++); }
                yield return null;
            }
            Check(mine > 0, $"the person hit {mine} balls"); Keys(); yield return null;

            // hands off: apart from serves the person's player must not hit (a press counts for up to three seconds, so a hit soon after one is wanted)
            {
                int idle = 0, balls = 0; string told = ""; float key = sim.Time; System.Action<Athlete, Shot> hit = (p, x) => { if (p == me && sim.RallyHits > 1 && sim.Time - key > 3.2f) idle++; }; System.Action<Athlete, Miss> miss = (p, m) => { if (p == me && m == Miss.NoSwing) { balls++; told = "told"; } };
                sim.OnHit += hit; sim.OnMiss += miss; float h0 = Time.time; bool shot = false; while (Time.time - h0 < 60 && balls < 3) { var hold = sim.Phase == Phase.PreServe ? Hands(Key.Space, 0, 9) : new Key[0]; if (down || hold.Length > 0) key = sim.Time; Keys(hold); if (sim.Phase != Phase.PreServe) down = false; if (balls == 1 && !shot) { shot = true; yield return new WaitForSeconds(.25f); yield return Snap(dir, "n_noswing"); } yield return null; }
                sim.OnHit -= hit; sim.OnMiss -= miss; Keys(); down = false; Check(idle == 0 && balls > 0, $"without a press the player does not hit ({idle} hits, {balls} balls lost, {told})");
            }

            // the player stands still unless the person runs
            {
                float g0 = Time.time, went = 0; bool seen = false; Vector3 last = me.Pos; while (Time.time - g0 < 75 && went < .01f) { bool wait = sim.Phase == Phase.Rally && sim.RallyHits > 0 && me.Plan.Valid && Flat(me.Pos - me.Plan.Stand) > 1.5f; if (wait) { Keys(); down = false; yield return new WaitForSeconds(.15f); last = me.Pos; float x0 = Time.time; while (Time.time - x0 < .35f && me.Swing == Swing.None && sim.Phase == Phase.Rally) yield return null; seen = true; went = Mathf.Max(.02f, Flat(me.Pos - last)); break; } runs = false; Keys(Hands(Key.Space, 0, 9)); yield return null; }
                runs = true; Keys(); down = false; Check(seen && went < .35f, seen ? $"nobody runs for the person ({went:F2} m in a third of a second)" : "nobody runs for the person: no ball came that was far away");
            }
            // the soft shot: the mark opens at once, moves with the arrows and the ball lands there
            {
                int soft0 = 0, close = 0; float worstOff = 0; bool opened = false, shown = false; System.Action<Athlete, Shot> hit = (p, x) => { if (p == me && x == Shot.Drop) { soft0++; float off = Flat(sim.Landing - MarkPoint(mark)); worstOff = Mathf.Max(worstOff, off); if (off < 1.6f) close++; } }; sim.OnHit += hit; float g0 = Time.time;
                while (Time.time - g0 < 45 && soft0 < 4) { bool serving = sim.Phase == Phase.PreServe; Keys(Hands(serving ? Key.Space : Key.F, soft0 % 2 == 0 ? .6f : -.6f, -.5f)); if (soft && reticle.On) { opened = true; if (!shown && softAge > .3f) { shown = true; yield return Snap(dir, "q_soft"); } } yield return null; }
                sim.OnHit -= hit; Keys(); down = false; Check(opened && soft0 > 0 && close * 2 >= soft0, $"soft shots with a mark: {soft0}, {close} landed at the mark, widest {worstOff:F1} m");
            }
            // between points: how long play really stops, and the button that starts the next point at once
            float stop = 0; int stops = 0; float q0 = Time.time; bool wasOver = false; float o0 = 0; while (Time.time - q0 < 40 && stops < 3) { Keys(Hands(Key.Space, .6f, 9)); bool over = sim.Phase == Phase.PointOver; if (over && !wasOver) o0 = Time.time; if (o0 > 0 && sim.Phase == Phase.Rally) { stop += Time.time - o0; stops++; o0 = 0; } if (over && !wasOver && stops < 2) { yield return new WaitForSeconds(.45f); yield return Snap(dir, "p" + stops + "_after"); } wasOver = over; yield return null; }
            Keys(); down = false; Check(stops > 0 && stop / stops < 4, $"play stops for {stop / Mathf.Max(1, stops):F1} s between points"); q0 = Time.time; while (Time.time - q0 < 20 && sim.Phase != Phase.Rally) { Keys(Hands(Key.Space, .6f, 9)); yield return null; } Keys(); down = false; sim.Award(0); if (sim.Score.Winner < 0) { yield return new WaitForSeconds(.4f); Check(sim.Phase == Phase.PointOver, "a short pause after the point"); yield return Tap(Key.Space); Check(sim.Phase == Phase.PreServe, "the hit button starts the next point at once"); }
            // sprint and orders to the partner, with a picture of the running body
            q0 = Time.time; while (Time.time - q0 < 20 && sim.Phase != Phase.Rally) { Keys(Hands(Key.Space, 0, 9)); yield return null; } Keys(); down = false; float fast = 0; q0 = Time.time; bool ran = false;
            while (Time.time - q0 < 1.6f) { float x = me.Pos.x; Keys(x > 0 ? Key.A : Key.D, Key.W, Key.LeftShift); fast = Mathf.Max(fast, new Vector2(me.Velocity.x, me.Velocity.z).magnitude); if (!ran && fast > 6.4f) { ran = true; yield return Look(1); } yield return null; }
            Keys(); Check(fast > MatchSim.RunMax + .2f && me.Breath < 1, $"sprint reaches {fast:F1} m/s and uses breath"); yield return Tap(Key.E); Check(sim.Ordered(0) == 1, "the partner is sent to the net"); yield return Tap(Key.Q); Check(sim.Ordered(0) == -1, "the partner is called back");
            System.Collections.IEnumerator Look(int k) { yield return new WaitForEndOfFrame(); enabled = false; var h = me.ViewPos; cam.fieldOfView = 34; cam.transform.position = h + new Vector3(3.2f, 1.3f, 2.2f); cam.transform.LookAt(h + Vector3.up * .95f); yield return Snap(dir, "s" + k + "_sprint"); enabled = true; }

            // pause: the match stands still, the camera does not shake, and play goes on afterwards
            shakeLeft = .16f; shakeSize = .1f; yield return Tap(Key.Escape); float pt = sim.Time; var pc = cam.transform.position; yield return new WaitForSecondsRealtime(.4f); yield return Snap(dir, "e0_pause"); Check(paused && sim.Time == pt && cam.transform.position == pc && shakeLeft == 0, "pause stops match and shake"); yield return Tap(Key.Escape); yield return new WaitForSeconds(.2f); Check(!paused && sim.Time > pt, "play continues after the pause");

            // practice keeps the match and its score
            var real = sim; string score = Points(sim); int di = 0; foreach (var (d, key, ax, ay) in new[] { (Drill.Ground, Key.Space, .4f, 9f), (Drill.Smash, Key.I, .5f, 9f), (Drill.Bandeja, Key.B, -.5f, 9f), (Drill.Bajada, Key.N, .5f, 9f), (Drill.Por3, Key.I, .8f, -.8f), (Drill.Ground, Key.F, .3f, -.5f), (Drill.Targets, Key.Space, 0f, 0f) })
            {
                yield return Tap(Key.Escape); StartDrill(d); down = false; float ds = Time.time; bool snap = false; string result = ""; sim.OnDrill += q => result += $" {(q.Good ? "good" : "bad")}:{(q.Hit ? q.Shot.ToString() : q.Miss.ToString())}"; int want = d == Drill.Targets ? 4 : 1;
                while (Time.time - ds < 9 * want && sim.DrillTries < want) { bool aimed = d == Drill.Targets; Keys(Hands(key, aimed ? Mathf.Clamp(sim.Target.x / 3.6f, -1, 1) : ax, aimed ? Mathf.Clamp((sim.Target.z - 5.6f) / 3, -1, 1) : ay)); if (!snap && me.Swing != Swing.None && me.SwingTime > MatchSim.ContactTime[(int)me.Swing] - .02f) { snap = true; yield return Snap(dir, "f" + di + "_" + d); } yield return null; }
                Keys(); yield return null; Check(sim.DrillTries >= want, $"drill {d}{result}" + (d == Drill.Targets ? $" score {targetScore}" : "")); di++;
            }
            EndDrill(); yield return null; Check(sim == real && Points(sim) == score, "the match and its score came back after the drills");

            // tutorial: running completes the first step and the second one follows
            lesson = 0; Lesson(); float ls = Time.time; while (Time.time - ls < 9 && lesson == 0) { Keys(((int)((Time.time - ls) / .9f) & 1) == 0 ? Key.A : Key.D); yield return null; } Keys(); yield return new WaitForSeconds(.5f); yield return Snap(dir, "f9_lesson"); Check(lesson == 1 && sim.Drill == Drill.Ground, "the tutorial moves on after running"); EndDrill(); yield return null; Check(sim == real, "the match is back after the tutorial");

            // two gamepads: the left stick aims while loading, the partner's pad controls only timing and aim
            Keys(); StartDrill(Drill.Bandeja);      // a quiet moment: in the match a point may end right now and clear the load
            var p1 = InputSystem.AddDevice<Gamepad>("Test pad 1"); var p2 = InputSystem.AddDevice<Gamepad>("Test pad 2"); yield return null; yield return null; bool ours = Gamepad.all.Count >= 2 && Gamepad.all[0] == p1;
            for (float w = 0; w < 6 && !(sim.Phase == Phase.Rally && me.Plan.Valid && me.Plan.Time - sim.Time > .7f); w += Time.deltaTime) yield return null; me.Pos = me.Plan.Stand; yield return null;
            InputSystem.QueueStateEvent(p1, new GamepadState().WithButton(GamepadButton.South)); yield return null; yield return null; InputSystem.QueueStateEvent(p1, new GamepadState { leftStick = new Vector2(-1, 0) }.WithButton(GamepadButton.South)); InputSystem.QueueStateEvent(p2, new GamepadState { leftStick = new Vector2(1, 0) }.WithButton(GamepadButton.South)); yield return null; yield return null; yield return new WaitForSeconds(.15f);
            if (ours) { Check(me.Preparing && me.Aim.x < -.6f, $"gamepad 1 loads and aims with the left stick (preparing {me.Preparing}, aim {me.Aim})"); Check(sim.Players[1].Human && sim.Players[1].AutoMove && sim.Players[1].Preparing && sim.Players[1].Aim.x > .6f, "gamepad 2 loads and aims for the partner"); } else notes.Append("\nskip  gamepads: a real pad is connected");
            InputSystem.QueueStateEvent(p1, new GamepadState { rightStick = new Vector2(0, .9f), leftStick = new Vector2(1, 0) }.WithButton(GamepadButton.South)); yield return null; yield return null; yield return null; if (ours) Check(me.Aim.y > .5f, "the right stick takes the aim over"); InputSystem.QueueStateEvent(p1, new GamepadState()); yield return new WaitForSeconds(.1f); if (ours) Check(me.Aim.y > .5f, "the aim stays when the stick returns to the middle");
            InputSystem.RemoveDevice(p1); InputSystem.RemoveDevice(p2); yield return null; yield return null; if (ours) Check(!sim.Players[1].Human, "the partner plays alone again");

            // touch: stick and shot button together, then a cancelled touch
            StartDrill(Drill.Bandeja); for (float w = 0; w < 6 && !(sim.Phase == Phase.Rally && me.Plan.Valid && me.Plan.Time - sim.Time > .7f); w += Time.deltaTime) yield return null; me.Pos = me.Plan.Stand; yield return null; var ts = InputSystem.AddDevice<Touchscreen>("Test touch"); void Finger(int id, TP ph, Vector2 at) => InputSystem.QueueStateEvent(ts, new TouchState { touchId = id, phase = ph, position = at }); var L = new Vector2(Screen.width * .2f, Screen.height * .3f);
            Finger(1, TP.Began, L); yield return null; yield return null; Finger(1, TP.Ended, L); yield return null; yield return null; Check(touch.On, "a touch shows the controls"); me.Aim = Vector2.zero;
            Finger(2, TP.Began, L); yield return null; yield return null; var H = touch.Where(0);
            Finger(3, TP.Began, H); yield return null; yield return null; Finger(2, TP.Moved, L + new Vector2(Screen.width * .05f, 0)); yield return null; yield return null; bool moved = touch.Move.x > .5f; yield return new WaitForSeconds(.22f); Check(moved && me.Preparing && me.Charge > .2f && me.Aim.x > .4f, $"stick and HIT together: load and aim (charge {me.Charge:F2}, aim {me.Aim})"); for (int i = 0; i < 6; i++) touch.Animate(true, me.Charge, .03f); yield return Snap(dir, "g_touch"); Finger(4, TP.Began, touch.Where(2)); yield return null; yield return null; Check(me.Preparing && me.Ask == Ask.Any, "a second button is ignored while loading"); Finger(4, TP.Ended, touch.Where(2));
            Finger(3, TP.Canceled, H); yield return null; yield return null; Check(!me.Armed, "a cancelled touch drops the shot"); Finger(2, TP.Ended, L); yield return null; yield return null; 
            {   // the free court is the button of the soft shot: a finger on it opens the mark, dragging moves it, letting go plays the ball
                Vector2 first = default; Vector3 to = default, landed = default; bool open = false, dropped = false;
                for (int go = 0; go < 3 && !(dropped && Flat(landed - to) < 1.4f); go++)      // one soft ball in twenty ends in the net on purpose, never three in a row
                {
                StartDrill(Drill.Ground); for (float w = 0; w < 6 && !(sim.Phase == Phase.Rally && me.Plan.Valid && me.Plan.Time - sim.Time > .7f); w += Time.deltaTime) yield return null; me.Pos = me.Plan.Stand; yield return null; Vector2 at = cam.WorldToScreenPoint(MarkPoint(new Vector2(.35f, -.3f))); Finger(5, TP.Began, at); yield return null; yield return null; open = soft && touch.Soft && me.Ask == Ask.Drop; first = mark; for (int i = 1; i <= 10; i++) { Finger(5, TP.Moved, at + new Vector2(-6, -2) * i); yield return null; } yield return null; for (int i = 0; i < 6; i++) touch.Animate(false, me.Charge, .03f); if (go == 0) yield return Snap(dir, "g_soft"); for (float w = 0; w < 2 && me.Plan.Valid && me.Plan.Time - sim.Time > .40f; w += Time.deltaTime) yield return null;      // practice wants the right moment
                to = MarkPoint(mark); dropped = false; sim.OnHit += (p, x) => { if (p == me && x == Shot.Drop) { dropped = true; landed = sim.Landing; } }; Finger(5, TP.Ended, at); for (float w = 0; w < 2 && !dropped; w += Time.deltaTime) yield return null;
                }
                Check(open && Vector2.Distance(first, new Vector2(.35f, -.3f)) < .1f, $"a finger on their court opens the mark right there ({first})"); Check(mark.x < first.x - .2f, $"dragging moves the mark ({mark})"); Check(dropped && Flat(landed - to) < 1.4f, dropped ? $"letting go plays the ball to the mark ({Flat(landed - to):F1} m beside it)" : "letting go plays the ball: no shot came");
                Finger(6, TP.Began, touch.Where(0) + new Vector2(-190, 0)); yield return null; yield return null; Check(!touch.Soft, "a finger just beside a button opens nothing"); Finger(6, TP.Ended, touch.Where(0)); yield return null; yield return null;
            }
            {   // the thumb that runs also steers the circle, and the ball lands in it
                bool went = false, seen = false, right = false, turnedBack = false, stays = false, struck = false; float off = 9; Vector3 goal = default, land = default; string how = "";
                for (int go = 0; go < 4 && !(struck && off < 1.6f); go++)
                {
                    StartDrill(Drill.Ground); for (float w = 0; w < 6 && !(sim.Phase == Phase.Rally && me.Plan.Valid && me.Plan.Time - sim.Time > .85f); w += Time.deltaTime) yield return null; me.Pos = me.Plan.Stand - Vector3.right * (1.5f * me.Forward); hud.Say("", "", 0); yield return null; float x0 = me.Pos.x * me.Forward; struck = false; sim.OnHit += (p, x) => { if (p == me && !struck) { struck = true; land = sim.Landing; goal = me.AimPoint; } };
                    Finger(7, TP.Began, L); yield return null; yield return null; Finger(7, TP.Moved, L + new Vector2(Screen.width * .05f, 0)); yield return new WaitForSeconds(.25f); went = me.Pos.x * me.Forward > x0 + .3f; seen = reticle.On; right = me.Aim.x > .3f && aimAt.x * me.Forward > .6f; how = $"ran {me.Pos.x * me.Forward - x0:F1} m, circle {aimAt.x * me.Forward:F1} m to the side"; if (go == 0) yield return Snap(dir, "g_circle1");
                    Finger(8, TP.Began, touch.Where(0)); yield return null; yield return null; for (float w = 0; w < 1 && !planted && me.Plan.Valid && me.Plan.Time - sim.Time > .45f; w += Time.deltaTime) yield return null; Finger(7, TP.Moved, L - new Vector2(Screen.width * .05f, 0)); yield return new WaitForSeconds(.12f); Finger(7, TP.Ended, L); yield return null; yield return null; float held = me.Aim.x; yield return new WaitForSeconds(.06f); stays = Mathf.Abs(me.Aim.x - held) < .02f; turnedBack = held < .2f; if (go == 0) yield return Snap(dir, "g_circle2");
                    for (float w = 0; w < 2 && me.Plan.Valid && me.Plan.Time - sim.Time > .30f; w += Time.deltaTime) yield return null; Finger(8, TP.Ended, touch.Where(0)); for (float w = 0; w < 1.5f && !struck; w += Time.deltaTime) yield return null; off = Flat(land - goal);
                }
                Check(seen && went && right, $"running to the right takes the circle to the right ({how})"); Check(turnedBack && stays, "at the ring the same thumb turns the circle round, and it stays there"); Check(struck && off < 1.6f, struck ? $"the ball lands in the circle ({off:F1} m beside its middle)" : "the ball lands in the circle: no shot came");
            }
            InputSystem.RemoveDevice(ts); wantTouch = false; EndDrill(); Check(sim == real, "back in the same match"); yield return null;

            // a won game: reactions, replay and the change of ends
            float r0 = Time.time; while (Time.time - r0 < 14 && !(sim.Phase == Phase.Rally && sim.RallyHits >= 2)) { Keys(Hands(Key.Space, .3f, 9)); yield return null; } Keys(); yield return null; bool turned = venue.Turned; int pts = 0; sim.OnPoint += (a, b, c) => pts++; int gm = sim.Score.GamesPlayed; for (int i = 0; i < 9 && sim.Score.GamesPlayed == gm; i++) sim.Award(0); bool due = sim.Score.ChangeEnds; float w0 = Time.time; yield return new WaitForSeconds(1.2f); yield return Snap(dir, "h0_cheer"); if (!replay.Playing) replay.Begin(); yield return new WaitForSeconds(1.0f); bool replayed = replay.Playing; yield return Snap(dir, "h1_replay"); replay.Stop();
            while (Time.time - w0 < 9 && venue.Turned == turned) yield return null; Check(replayed, "slow-motion replay"); if (due) Check(venue.Turned != turned, "the teams change ends"); yield return Calm(); yield return new WaitForSeconds(.5f); yield return Snap(dir, "h2_ends");

            // the end of a match and the whole tournament
            System.Collections.IEnumerator WinAll() { for (int i = 0; i < 60 && sim.Score.Winner < 0; i++) sim.Award(0); float w = 0; while (mode != Mode.Results && (w += Time.deltaTime) < 8) yield return null; yield return Calm(); yield return new WaitForSeconds(.8f); }
            yield return WinAll(); Check(mode == Mode.Results && Profile.Matches == 1 && Profile.Wins == 1, "the result is shown and counted"); yield return Snap(dir, "i0_results"); yield return Pick(1); yield return Calm(); Check(mode == Mode.Menu && menu.Title == main, "back in the main menu");
            string venues = ""; yield return Main(1); for (int st = 0; st < 3; st++) { yield return Pick(0); yield return Calm(); Check(mode == Mode.Intro && cupMatch && venue.Now == Profile.StageVenue[st], $"tournament stage {st + 1} starts in venue {venue.Now}"); yield return new WaitForSeconds(.7f); yield return Tap(Key.Space); yield return Calm(); float ms = 0, mx = 0; int fr = 0; while (ms < 2.2f) { float q = Time.unscaledDeltaTime; ms += q; mx = Mathf.Max(mx, q); fr++; yield return null; } venues += $" [{venue.Now}: {ms / fr * 1000:F1} / {mx * 1000:F0}]"; yield return Snap(dir, "j" + st + "_stage"); yield return WinAll(); } Check(champion && Profile.Titles == 1 && Profile.Cup == -1, "the tournament is won"); yield return Snap(dir, "k_champion"); ToMenu(); yield return Calm();

            // every small reaction, seen from the front
            cheering = false; foreach (Gesture g in new[] { Gesture.Clap, Gesture.Pump, Gesture.Nod, Gesture.Tap, Gesture.Strings, Gesture.Wipe, Gesture.Hips, Gesture.Sorry }) { if (g == Gesture.Tap) continue; Stand(1, 0, 1); menu.Canvas.enabled = false; yield return null; for (int i = 0; i < 2; i++) stand[i].Play(g, stand[1 - i]); yield return new WaitForSeconds(.6f); yield return Snap(dir, "r_" + g); yield return new WaitForSeconds(.9f); }

            // faces, close, in the light of the current venue
            for (int i = 0; i < 4; i++) { Stand(0, i); menu.Canvas.enabled = false; yield return new WaitForSeconds(.9f); enabled = false; var v = stand[0]; if (!v.HasFace) Check(false, v.name + " has no facial expressions"); var h = v.Head.position + Vector3.up * .07f; cam.fieldOfView = 24; cam.transform.position = h + new Vector3(.38f, .02f, -1.2f); cam.transform.LookAt(h); yield return Snap(dir, "face" + (i + 1)); enabled = true; }
            File.WriteAllText(file, $"{(bad == 0 ? "ALL CHECKS OK" : bad + " CHECKS FAILED")}{notes}\nmisses{misses} green releases {green} longest reach {real.LongestReach:F3} saves {real.Saves}\navg ms {sum / Mathf.Max(1, frames) * 1000:F2} worst ms {worst * 1000:F1} hits {hits} by human {mine} walked {walkedTo:F0} m points {pts} venues avg/worst ms{venues} slow frames{slow} gpu {SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height}");
            Application.Quit();
        }
        bool hudClear => hud.Clear; static string Points(MatchSim m) => $"{m.Score.Games[0]}-{m.Score.Games[1]} {m.Score.Points[0]}:{m.Score.Points[1]}";
        System.Collections.IEnumerator Snap(string dir, string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, n + ".jpg"), t.EncodeToJPG(90)); Destroy(t); }
    }
}
