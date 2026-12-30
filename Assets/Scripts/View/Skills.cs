using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.Controls;

namespace Padel
{
    /// <summary>Three special shots: with side spin, over the own back glass and between the legs. Playing earns stars, stars get a shot,
    /// and every shot has a technique that is shown twice and then played four times before it can be used in a match.</summary>
    public partial class Game
    {
        const int Got = 1, Learned = 2, ToLearn = 4, ToWatch = 2, DrillPoints = 10;
        static readonly string[] SkillNames = { "Spin shot", "Wall shot", "Between the legs" }, SkillWhat = { "Bends in the air and jumps sideways off the floor", "Against your own back glass and over the net", "Let the ball pass and hit it between your feet" }, SkillAim = { "aim wide to a side", "aim back at your glass", "run back and aim back" }, SkillKeys = { "{spin}", "{wall}", "{legs}" };
        static readonly string[] Unfit = { "For the spin aim wide to a side", "For the wall shot aim back at your glass", "Let the ball pass, then aim back" };
        static readonly (string, string)[][] Technique =
        {
            new[] { ("Ball", "After the bounce, waist high"), ("Button", "The normal hit: {hit}"), ("Aim", "Wide to a side, it bends there"), ("Let go", "In the green: full spin"), ("Good for", "Pulling them off the court") },
            new[] { ("Place", "Deep, near your back glass"), ("Button", "The normal hit: {hit}"), ("Aim", "Back, at your own glass"), ("Body", "You turn your back to the net"), ("Good for", "Time, and a ball over the net pair") },
            new[] { ("Ball", "Low, when it has passed you"), ("Place", "Run back and stand over it"), ("Button", "The normal hit: {hit}"), ("Aim", "Back, the way you run"), ("Good for", "A surprise: they start late") }
        };
        /// <summary>What the player reads while the ball comes, while the button is held and after the hit.</summary>
        static readonly string[][] Moments =
        {
            new[] { "1. Let the ball bounce and wait in the ring", "2. {spin}", "3. It bends in the air and jumps away" },
            new[] { "1. Stay deep, near your back glass", "2. {wall}", "3. Off the glass and high over the net" },
            new[] { "1. Let the ball pass and follow it back", "2. {legs}", "3. Between the legs, and they start late" }
        };
        int teach = -1, showing, gained, earned, moment = -1; float shownAt = -1, tipLook; readonly int[] skillTips = new int[3]; int tipBall = -1;

        bool Usable(int k) => Profile.Skill(k) == Learned || sim != null && sim.Drill == Drill.Spin + k;
        /// <summary>There is one button for hitting. While it is held the aim and the ball say which learned shot comes out, and the match hears of every change; the power goes on.</summary>
        void Auto(ref PlayerInput q)
        {
            if (q.Press) { hitting = sim.Phase == Phase.Rally && (q.Ask == Ask.Any || q.Ask == Ask.Smash && sim.Drill is Drill.Smash or Drill.Bandeja or Drill.Bajada or Drill.Por3); coming = Ask.Any; heldFor = nextLook = 0; } if (!hitting) return; heldFor += Time.deltaTime; if (q.Cancel || !q.Press && !me.Preparing && heldFor > .15f) { hitting = false; return; }
            if (q.Press || q.Release || (nextLook -= Time.deltaTime) <= 0)
            {
                nextLook = .04f; int know = 0; if (sim.Drill == Drill.None) for (int k = 0; k < 3; k++) know |= Usable(k) ? 1 << k : 0; else if (sim.Drill >= Drill.Spin) know = 1 << (sim.Drill - Drill.Spin);
                var want = sim.Drill switch { Drill.Smash or Drill.Por3 => Ask.Smash, Drill.Bandeja => Ask.Bandeja, Drill.Bajada => Ask.Bajada, _ => sim.Fitting(me, q.Steer ? q.Aim : me.Aim, runs, know, coming) };
                if (want != coming && (q.Press || me.Preparing)) { coming = want; q.Press = true; q.Ask = want; if (want >= Ask.Spin) Buzz(14); }
            }
            if (q.Release) hitting = false;
        }
        bool hitting; Vector2 runs; Ask coming; float heldFor, nextLook;
        /// <summary>What the button that is held will give, for the sign on the racket and the word beside the power.</summary>
        Ask Coming()
        {
            if (me == null || !Loading) return Ask.Any; if (me.Ask != Ask.Any) return me.Ask; if (sim.Phase != Phase.Rally || !me.Plan.Valid) return Ask.Any; return me.Plan.Swing == Swing.Smash ? Ask.Smash : me.Plan.Swing == Swing.Bandeja ? me.Plan.Glass ? Ask.Bajada : Ask.Bandeja : Ask.Any;
        }
        /// <summary>In the practice of a special shot: what was missing when a plain one came out.</summary>
        void Judge(Athlete p, Shot s)
        {
            if (p != me || demo || showing > 0 || sim.Drill < Drill.Spin) return; int k = sim.Drill - Drill.Spin; if (s != (k == 0 ? Shot.Spin : k == 1 ? Shot.OwnGlass : Shot.Tween)) hud.Chip(Unfit[k]);
        }
        /// <summary>During a match: the first times that a learned shot fits the ball.</summary>
        void SkillTip()
        {
            if (sim.Phase != Phase.Rally || sim.Drill != Drill.None || demo || me.Armed || me.Swing != Swing.None || sim.HitTeam == me.Team || !me.Plan.Valid || tipBall == sim.RallyHits || (tipLook -= Time.deltaTime) > 0) return; tipLook = .15f;
            for (int k = 2; k >= 0; k--) { if (Profile.Skill(k) != Learned || skillTips[k] >= 3) continue; var own = sim.Intercept(me, Ask.Spin + k); if (!own.Reachable || own.Time - sim.Time < .55f || own.Time - sim.Time > 1.1f) continue; skillTips[k]++; tipBall = sim.RallyHits; hud.Chip(SkillNames[k] + " now: " + SkillAim[k]); return; }
        }
        // ---- points
        static bool Affordable { get { for (int k = 0; k < 3; k++) if (Profile.Skill(k) == 0 && Profile.Points >= Profile.SkillPrice[k]) return true; return false; } }
        void Earn(int n) { bool could = Affordable; Profile.Points += n; earned += n; if (!could && Affordable) hud.Chip("You can get a new shot: Skills in the menu"); }

        // ---- pages
        void SkillsPage() => SkillsPage(MainPage, 0);
        void SkillsPage(Action back, int at) => SkillTiles(back, at);
        void SkillPage(int k, Action back)
        {
            if (mode == Mode.Menu) Stand(0, Profile.Player); int s = Profile.Skill(k), price = Profile.SkillPrice[k]; void Again() => SkillsPage(back, k); var rows = new List<Row>(); var lines = new List<(string, string)>(); foreach (var (a, b) in Technique[k]) lines.Add((a, Say(b)));
            if (s == 0 && Profile.Points >= price) rows.Add(new Row($"Get it for {price} stars", () => { Profile.Points -= price; Profile.Skill(k, Got); Profile.Save(); sfx.Sting(0); SkillPage(k, back); }, $"You have {Profile.Points}", true));
            else if (s == 0) rows.Add(new Row("Earn stars", () => PracticePage(() => SkillPage(k, back)), $"{price - Profile.Points} more to go", true));
            else rows.Add(new Row(s == Got ? "Learn the technique" : "Watch and learn again", () => Enter(() => Teach(k)), "See it twice, then play it four times", s == Got));
            if (s == Learned) rows.Insert(0, new Row("Practice it", () => Enter(() => { lesson = teach = -1; StartDrill(Drill.Spin + k); }), "The same ball again and again", true));
            rows.Add(new Row("Back", Again)); Page(SkillNames[k], SkillWhat[k], Again, 0, p => Table(p, "Technique", lines), rows.ToArray());
        }

        // ---- the lesson: the computer plays the shot twice in slow motion, then it is the player's turn
        void Teach(int k) { lesson = -1; teach = k; showing = ToWatch; shownAt = -1; moment = -1; done = 0; StartDrill(Drill.Spin + k); hud.Say("Watch the technique", "", 2); }
        void StopTeaching() { teach = -1; showing = 0; shownAt = -1; }
        void YourTurn() { showing = 0; shownAt = -1; moment = -1; Card(); hud.Say("Your turn", "", 2); }
        /// <summary>Gives the match the same input that a person with good technique would give.</summary>
        void Show()
        {
            var ask = Ask.Spin + teach; bool coming = sim.Phase == Phase.Rally && sim.HitTeam != me.Team; var own = coming ? sim.Intercept(me, ask) : default; float left = own.Valid ? own.Time - sim.Time : 9; var a = new PlayerInput { Ask = ask, Steer = true, Aim = circle = teach == 0 ? new Vector2(showing % 2 == 0 ? .85f : -.85f, .1f) : new Vector2(showing % 2 == 0 ? .5f : -.5f, -.8f) };
            if (me.Plan.Valid && me.Swing == Swing.None) { var d = (me.Plan.Stand - me.Pos) * me.Forward; a.Move = Vector2.ClampMagnitude(new Vector2(d.x, d.z) * 2, 1); }
            if (shownAt < 0 && left < .9f && left > .3f && me.Swing == Swing.None && !me.Armed) { shownAt = sim.Time; a.Press = true; } else if (shownAt >= 0 && (sim.Time - shownAt > .40f || left < .34f)) { shownAt = -1; a.Release = true; }
            sim.Feed(0, a);
        }
        /// <summary>The three sentences of a technique follow the ball, for the example and for the player's own tries.</summary>
        void Coach() { if (teach < 0) return; int now = Loading ? 1 : sim.HitTeam == me.Team && sim.Phase != Phase.PreServe ? 2 : 0; if (now != moment) { moment = now; Card(); } }
        IEnumerator Learnt()
        {
            var from = sim; int k = teach; yield return new WaitForSeconds(.9f); while (paused) yield return null; if (sim != from || teach != k) yield break; StopTeaching(); Profile.Skill(k, Learned); Profile.Save(); Hints(); Card();
            hud.Say(SkillNames[k] + " learned!", "In every match now: " + Say(SkillKeys[k]), 3.4f); fx.Confetti(new Vector3(0, 1.5f, -4), 2.5f); sfx.Sting(1); yield return new WaitForSeconds(3.6f); while (paused) yield return null; if (sim == from && mode == Mode.Play) { if (saved != null) EndDrill(); else Home(() => { Stand(0, Profile.Player); SkillPage(k, MainPage); }); }
        }
    }
}
