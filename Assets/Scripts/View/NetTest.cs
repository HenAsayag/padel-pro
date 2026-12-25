using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Padel
{
    /// <summary>Automatic check of the online game with two running copies. Command line: -padelDuel folder host   and   -padelDuel folder join,
    /// with -padelNet 40,15,0.03 for a slower line (milliseconds, milliseconds, share of lost packets). A browser cannot hand over files: both get -padelCode there,
    /// pictures and results are told to the page. Both play through the real pages and keys.</summary>
    public partial class Game
    {
        bool robot;
        /// <summary>Plays like a person at the keyboard: holds Space before the ball comes and lets go in time.</summary>
        System.Collections.IEnumerator Robot(Keyboard kb)
        {
            bool down = false; float at = 0; var r = new System.Random(Hosting ? 3 : 4); int hit = 0, side = 0, had = -1; while (true)
            {
                bool may = robot && duel != null && mode == Mode.Play && !busy && !paused && !menu.IsOpen && duel.Running, was = down; if (!may) down = false;
                else { float left = me.Plan.Valid ? me.Plan.Time - sim.Time : 9; bool serve = sim.Phase == Phase.PreServe && sim.Server == me; if (!down && (serve || sim.Phase == Phase.Rally && left < .85f && left > .3f && me.Swing == Swing.None && !me.Armed)) { down = true; at = sim.Time; } else if (down && (sim.Time - at > .42f || left < .34f || sim.Time < at)) down = false; }
                if (down && !was) { hit = r.Next(4); side = r.Next(3); }
                var l = new System.Collections.Generic.List<Key>(); if (may) RunKeys(l, me); if (down) { l.Add(hit == 0 ? Key.F : Key.Space); var turn = side == 1 ? Key.LeftArrow : Key.RightArrow; if (side > 0 && !l.Contains(turn)) l.Add(turn); } int sum = 0; foreach (var q in l) sum = sum * 131 + (int)q; if (sum != had && (may || was || had != 0)) { had = sum; InputSystem.QueueStateEvent(kb, new KeyboardState(l.ToArray())); } yield return null;
            }
        }

        System.Collections.IEnumerator DuelTest(string dir, bool host)
        {
            bool page = Application.platform == RuntimePlatform.WebGLPlayer; void Put(string f, string text) { if (page) Debug.Log($"PADEL FILE {Path.GetFileName(f)}\n{text}"); else File.WriteAllText(f, text); }
            System.Collections.IEnumerator Snap(string to, string n) { if (!page) { yield return this.Snap(to, n); yield break; } Debug.Log("PADEL PICTURE " + n); yield return new WaitForSecondsRealtime(.4f); }
            Directory.CreateDirectory(dir); InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var d in InputSystem.devices.ToArray()) if (d is Gamepad) InputSystem.RemoveDevice(d); else InputSystem.DisableDevice(d);
            var kb = InputSystem.AddDevice<Keyboard>("Test keyboard"); string who = host ? "host" : "join", file = Path.Combine(dir, who + ".txt"); var notes = new System.Text.StringBuilder(); int bad = 0; float began = Time.realtimeSinceStartup;
            void Check(bool ok, string what) { if (!ok) bad++; notes.Append($"\n{(ok ? "ok   " : "FAIL ")}{Time.realtimeSinceStartup - began,5:F1} s  {what}"); }
            void Keys(params Key[] k) => InputSystem.QueueStateEvent(kb, new KeyboardState(k)); System.Collections.IEnumerator Tap(Key k) { Keys(k); yield return null; yield return null; Keys(); yield return null; yield return null; }
            System.Collections.IEnumerator Until(Func<bool> f, float most, string what) { float t = Time.realtimeSinceStartup; while (!f() && Time.realtimeSinceStartup - t < most) yield return null; Check(f(), $"{what} ({Time.realtimeSinceStartup - t:F1} s)"); if (!f()) { yield return Snap(dir, who[0] + "_stopped"); Put(file, "STOPPED" + notes); Application.Quit(); while (true) yield return null; } }
            System.Collections.IEnumerator To(int row) { int guard = 0; while (menu.Index != row && guard++ < 12) yield return Tap(menu.Index < row ? Key.DownArrow : Key.UpArrow); }
            System.Collections.IEnumerator Frame(int f) { float t = Time.realtimeSinceStartup; while (duel != null && duel.Core.Frame < f && Time.realtimeSinceStartup - t < 40) yield return null; Check(duel != null && duel.Core.Frame >= f, "the match reaches step " + f); }
            string S(string n) => who[0] + n; var told = new System.Text.StringBuilder(); void Listen() { sim.OnPoint += (team, r, game) => told.Append($"{(duel.Turned ? 1 - team : team)} {(duel.Turned ? sim.Score.Text(1) + ":" + sim.Score.Text(0) : sim.Score.Text(0) + ":" + sim.Score.Text(1))} {r}\n"); }
            int frames0 = 0; float time0 = 0, slowest = 0; System.Collections.IEnumerator Slowest() { while (true) { slowest = Mathf.Max(slowest, Time.unscaledDeltaTime); yield return null; } } void Numbers(string head) { var d = duel; Check(true, $"{head}: {link.Trip:F0} ms over {link.Route}, step {d.Core.Frame}, {(d.Host ? $"late presses {d.LatePresses}" : $"ahead {d.Lead} steps, slack {d.Slack}, ball corrected {d.Fixes} times, average {(d.Fixes > 0 ? d.SumFix / d.Fixes * 100 : 0):F0} cm, worst {d.WorstFix * 100:F0} cm")}, {(UnityEngine.Time.frameCount - frames0) / (Time.realtimeSinceStartup - time0):F0} pictures per second, worst step {slowest * 1000:F0} ms, {d.Bytes} bytes"); }

            while (!ready) yield return null; if (!page) Screen.SetResolution(1280, 720, false); SetQuality(1); Profile.Name(host ? 4 : 2, host ? "Anna" : "דני"); Profile.Kit(host ? 4 : 2, host ? 0 : 3); if (!host) { Profile.OwnLook(0, 6); Profile.OwnLook(2, 3); Profile.OwnLook(3, 4); } yield return new WaitForSeconds(1); yield return Tap(Key.Space); yield return new WaitForSeconds(.8f); Check(menu.IsOpen && menu.Title == "Your player", "the page of the own player is open"); if (host) yield return Snap(dir, S("0_main"));
            Page1(OnlinePage, 0); yield return new WaitForSeconds(.8f); if (host) yield return Snap(dir, S("1_online")); string codeFile = Path.Combine(dir, "code.txt");
            if (host) { yield return Tap(Key.Enter); yield return Until(() => link != null && link.At == Link.Stage.Waiting, 9, "a code is shown"); yield return new WaitForSeconds(1.2f); Check(link.Outside || page, page ? "a browser only looks for its outside address when somebody comes" : "the outside address is known"); yield return Snap(dir, S("2_code")); yield return Tap(Key.Enter); Check(onPaper == Here + "#join=" + link.Code, "the link can be copied"); yield return To(1); yield return Tap(Key.Enter); Check(onPaper == Link.Pretty(link.Code) && onPaper.Length == 9, "the code can be copied"); Put(codeFile, link.Code); }
            else { if (Link.Fixed == null) yield return Until(() => File.Exists(codeFile), 40, "the other copy has a code"); else yield return new WaitForSeconds(4); yield return new WaitForSeconds(.2f); yield return To(1); yield return Tap(Key.Enter); Check(menu.Editing, "the code can be typed"); foreach (char c in "x" + (Link.Fixed ?? File.ReadAllText(codeFile)) + "9") InputSystem.QueueTextEvent(kb, c); yield return null; yield return null; yield return Snap(dir, S("2_typed")); yield return Tap(Key.Enter); yield return new WaitForSeconds(.3f); yield return Snap(dir, S("3_joining")); }
            yield return Until(() => joined == 1 && inLobby, 30, "connected, both see the match page"); yield return new WaitForSeconds(1); Check(MyCast != OtherCast, $"two different players: {room.Names[MyCast]} and {OtherName}"); yield return Snap(dir, S("4_lobby")); Coroutine hands = StartCoroutine(Robot(kb));
            if (host) { yield return Until(() => room.Guest == 2, 12, "the other one changed the player"); Check(OtherName == "דני" && room.Kits[2] == 3, "with the own name and colour: " + OtherName); yield return To(5); int v = room.Venue; yield return Tap(Key.RightArrow); Check(room.Venue != v, "the court changes"); yield return new WaitForSeconds(1.5f); yield return Snap(dir, S("5_ready")); yield return To(0); yield return Tap(Key.Enter); }
            else { Check(MyCast == 5 && Profile.Look(5)[0] == 6 && Profile.Name(5) == "Guest", "the own player of the guest is known under number 6"); yield return To(0); for (int k = 0; k < 4 && Profile.Player != 2; k++) yield return Tap(Key.RightArrow); yield return Until(() => MyCast == 2, 5, "the own player changes"); int v = room.Venue; yield return Until(() => room.Venue != v && venue.Now == room.Venue, 20, "the court of the host arrives"); yield return new WaitForSeconds(.5f); yield return Snap(dir, S("5_ready")); }

            // against each other
            yield return Until(() => mode == Mode.Intro, 20, "the match begins"); Listen(); yield return new WaitForSeconds(1.2f); yield return Snap(dir, S("6_intro")); yield return Until(() => mode == Mode.Play && duel.Running, 9, "both play"); robot = true; frames0 = Time.frameCount; time0 = Time.realtimeSinceStartup; StartCoroutine(Slowest()); Check(me.Team == 0 && sim.Players[2].Human, "the other person stands on the far side"); foreach (int f in new[] { 400, 900, 1300 }) { yield return Frame(f); yield return Snap(dir, S("7_play" + f)); } yield return Frame(host ? 1500 : 1700); Numbers("against");
            if (!host) { robot = false; yield return Tap(Key.Escape); Check(paused, "pause"); yield return new WaitForSeconds(1); yield return Snap(dir, S("8_pause")); yield return new WaitForSeconds(1.2f); yield return Tap(Key.Escape); Check(!paused, "and on"); robot = true; }
            else { yield return Until(() => duel.OtherPaused, 9, "the pause of the other one arrives"); yield return new WaitForSeconds(.3f); int f = duel.Core.Frame; yield return new WaitForSeconds(1); Check(duel.Core.Frame == f, "the match stands still"); yield return Snap(dir, S("8_waiting")); }
            yield return Until(() => duel.Running, 6, "the match goes on"); yield return Frame(2100);
            if (host) { Link.Loss = 1; yield return new WaitForSeconds(8.6f); Check(!duel.Running, "without a line the match waits"); yield return Snap(dir, S("9_lost")); Link.Loss = loss; } else { yield return Until(() => lost, 14, "the lost line is noticed"); yield return new WaitForSeconds(.6f); yield return Snap(dir, S("9_lost")); yield return Until(() => !lost, 8, "the page closes again"); }
            yield return Until(() => duel.Running, 9, "the line is back"); yield return Frame(2400); Numbers("after the break");
            bool end = venue.Turned; if (host) { var sc = duel.Core.Score; while (duel.Core.Phase == Phase.PointOver) yield return null; if (sc.GamesPlayed % 2 == 0) { while (!sc.GamePoint(0)) sc.Win(0); duel.Core.Award(0); } }
            yield return Until(() => venue.Turned != end, 12, "after an odd game they change ends"); yield return Until(() => duel.Running && !busy, 6, "and play on"); yield return new WaitForSeconds(1.2f); yield return Snap(dir, S("9_ends"));
            if (host) { var sc = duel.Core.Score; while (duel.Core.Phase == Phase.PointOver) yield return null; while (sc.Games[0] < 2) sc.Win(0); while (!sc.MatchPoint(0)) sc.Win(0); duel.Core.Award(0); }
            yield return Until(() => mode == Mode.Results, 25, "the match ends"); robot = false; yield return new WaitForSeconds(1.6f); Check(menu.Title == (host ? "You won!" : "You lost"), menu.Title); yield return Snap(dir, S("a_results")); Put(Path.Combine(dir, who + "_points.txt"), told.ToString());

            // together
            if (host) { yield return To(1); yield return Tap(Key.Enter); } yield return Until(() => inLobby && mode == Mode.Menu && !busy, 9, "back on the match page"); yield return new WaitForSeconds(.8f); if (host) { yield return To(4); yield return Tap(Key.RightArrow); yield return Tap(Key.RightArrow); Check(!room.Versus, "together"); yield return new WaitForSeconds(1); yield return Snap(dir, S("b_lobby")); yield return To(0); yield return Tap(Key.Enter); }
            yield return Until(() => mode == Mode.Play && duel.Running, 25, "the second match runs"); robot = true; Check(sim.Players[1].Human && !sim.Players[2].Human && who_(0) == MyCast && who_(1) == OtherCast, "the other person is the partner"); yield return Frame(500); yield return Snap(dir, S("c_together")); yield return Frame(1100); Numbers("together"); yield return Snap(dir, S("d_together"));
            // one against one, the guest with the own player
            robot = false; yield return null; yield return null; if (host) { yield return Tap(Key.Escape); yield return To(2); yield return Tap(Key.Enter); } yield return Until(() => inLobby && mode == Mode.Menu && !busy, 12, "back on the match page again"); yield return new WaitForSeconds(.8f);
            if (host) { yield return To(4); yield return Tap(Key.LeftArrow); Check(room.Solo, "one on one"); yield return Until(() => room.Guest == 5, 14, "the guest took the own player"); yield return Until(() => room.Worn[1][0] == 3, 9, "and its look arrived"); Check(room.Kits[4] != room.Kits[5], "the two own players wear different shirts"); yield return new WaitForSeconds(1.5f); yield return Snap(dir, S("f_solo_lobby")); yield return To(0); yield return Tap(Key.Enter); }
            else { yield return To(0); for (int k = 0; k < 4 && Profile.Player != 4; k++) yield return Tap(Key.RightArrow); yield return To(1); yield return Tap(Key.Enter); Check(menu.Title == "Players" && !inLobby && menu.Count == 7, "the look can be changed here too"); yield return To(0); for (int k = 0; k < 4; k++) yield return Tap(Key.RightArrow); yield return new WaitForSeconds(.6f); yield return Snap(dir, S("f_look")); yield return To(6); yield return Tap(Key.Enter); Check(inLobby, "Done leads back"); }
            yield return Until(() => mode == Mode.Play && duel.Running && room.Solo, 30, "one against one runs"); robot = true; Check(sim.Solo && sim.Players[2].Human && sim.Players[1].Away && !views[1].gameObject.activeSelf && !views[3].gameObject.activeSelf && who_(0) == MyCast && who_(2) == OtherCast, "nobody else is there"); frames0 = Time.frameCount; time0 = Time.realtimeSinceStartup; slowest = 0; yield return Frame(600); yield return Snap(dir, S("g_solo")); yield return Frame(1300); Numbers("one on one"); yield return Snap(dir, S("h_solo"));
            if (!host) { yield return new WaitForSeconds(1.5f); robot = false; yield return null; yield return null; yield return Tap(Key.Escape);      // the guest runs ahead of the host, who needs a moment to get to the same step
                yield return To(2); yield return Tap(Key.Enter); yield return Until(() => mode == Mode.Menu && !busy, 6, "the guest leaves"); }
            else { yield return Until(() => mode == Mode.Menu && !busy && menu.IsOpen, 12, "the host hears about it"); yield return new WaitForSeconds(.8f); Check(menu.Title.EndsWith("left"), menu.Title); yield return Snap(dir, S("e_left")); } Check(link == null && Profile.Names == null, "everything is closed");
            StopCoroutine(hands); Put(file, (bad == 0 ? "ALL CHECKS OK" : bad + " CHECKS FAILED") + notes); Application.Quit();
        }
        int who_(int i) => who[i]; static float loss;
    }
}
