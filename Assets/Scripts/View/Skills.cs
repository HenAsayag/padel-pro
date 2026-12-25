using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.Controls;

namespace Padel
{
    /// <summary>Three special shots: with side spin, over the own back glass and between the legs. Playing earns points, points get a shot,
    /// and every shot has a technique that is shown twice and then played four times before it can be used in a match.</summary>
    public partial class Game
    {
        const int Got = 1, Learned = 2, ToLearn = 4, ToWatch = 2, DrillPoints = 10;
        static readonly string[] SkillNames = { "Spin shot", "Wall shot", "Between the legs" }, SkillWhat = { "Bends in the air and jumps sideways off the floor", "Against your own back glass and over the net", "Let the ball pass and hit it between your feet" }, SkillKeys = { "{spin}", "{wall}", "{legs}" };
        static readonly string[] Unfit = { "Too high for a spin shot: let the ball bounce", "For the wall shot stand deep, after the bounce", "Between the legs needs a low ball after the bounce" };
        static readonly (string, string)[][] Technique =
        {
            new[] { ("Ball", "After the bounce, waist high"), ("Press", "{spin}"), ("Let go", "In the green: full spin"), ("Aim", "It bends to the side you aim at"), ("Good for", "Pulling them off the court") },
            new[] { ("Place", "Deep, near your back glass"), ("Press", "{wall}"), ("Body", "You turn your back to the net"), ("Aim", "The circle shows where it lands"), ("Good for", "Time, and a ball over the net pair") },
            new[] { ("Ball", "Low, when it has passed you"), ("Place", "Run back and stand over it"), ("Press", "{legs}"), ("Let go", "In the green, at knee height"), ("Good for", "A surprise: they start late") }
        };
        /// <summary>What the player reads while the ball comes, while the button is held and after the hit.</summary>
        static readonly string[][] Moments =
        {
            new[] { "1. Let the ball bounce and wait in the ring", "2. Hold, and aim at the side it should bend to", "3. It bends in the air and jumps away" },
            new[] { "1. Stay deep, near your back glass", "2. Hold: you turn round to the glass", "3. Off the glass and high over the net" },
            new[] { "1. Let the ball pass and follow it back", "2. Hold: stand over the low ball", "3. Between the legs, and they start late" }
        };
        int teach = -1, showing, gained, earned, moment = -1; float shownAt = -1, tipLook; Ask tried; readonly int[] skillTips = new int[3]; int tipBall = -1;

        bool Usable(int k) => Profile.Skill(k) == Learned || sim != null && sim.Drill == Drill.Spin + k;
        /// <summary>A shot that is not learned yet cannot be pressed; the player hears where to get it.</summary>
        void Skilled(ref PlayerInput q, ref ButtonControl held)
        {
            if (!q.Press) return; if (q.Ask < Ask.Spin) { tried = q.Ask; return; } int k = q.Ask - Ask.Spin; if (Usable(k)) { if (sim.Phase != Phase.Rally) q.Ask = Ask.Any; tried = q.Ask; return; }
            q.Press = false; held = null; hud.Chip(SkillNames[k] + (Profile.Skill(k) == Got ? ": learn the technique in Skills" : ": get it in Skills"));
        }
        /// <summary>Says why another shot came out than the one that was asked for.</summary>
        void Judge(Athlete p, Shot s)
        {
            if (p != me || demo) return; int k = tried - Ask.Spin; tried = Ask.Any; if (k < 0) return; if (s != (k == 0 ? Shot.Spin : k == 1 ? Shot.OwnGlass : Shot.Tween)) hud.Chip(Unfit[k]);
        }
        /// <summary>During a match: the first times that a learned shot fits the ball.</summary>
        void SkillTip()
        {
            if (sim.Phase != Phase.Rally || sim.Drill != Drill.None || demo || me.Armed || me.Swing != Swing.None || sim.HitTeam == me.Team || !me.Plan.Valid || tipBall == sim.RallyHits || (tipLook -= Time.deltaTime) > 0) return; tipLook = .15f;
            for (int k = 2; k >= 0; k--) { if (Profile.Skill(k) != Learned || skillTips[k] >= 3) continue; var own = sim.Intercept(me, Ask.Spin + k); if (!own.Reachable || own.Time - sim.Time < .55f || own.Time - sim.Time > 1.1f) continue; skillTips[k]++; tipBall = sim.RallyHits; hud.Chip(SkillNames[k] + " now: " + Say(SkillKeys[k])); return; }
        }
        /// <summary>The keys of the learned shots for the line at the bottom of the screen.</summary>
        string SkillLine()
        {
            string s = ""; for (int k = 0; k < 3; k++) if (Usable(k)) s += (s == "" ? "   |   " : ", ") + (padUsed ? new[] { "L1 with A spin", "X wall", "B legs" } : Profile.Web ? new[] { "Z spin", "X wall", "V legs" } : new[] { "U spin", "O wall", "P legs" })[k]; return s;
        }

        // ---- points
        static bool Affordable { get { for (int k = 0; k < 3; k++) if (Profile.Skill(k) == 0 && Profile.Points >= Profile.SkillPrice[k]) return true; return false; } }
        void Earn(int n) { bool could = Affordable; Profile.Points += n; earned += n; if (!could && Affordable) hud.Chip("You can get a new shot: Skills in the menu"); }

        // ---- pages
        void SkillsPage() { Stand(0, Profile.Player); SkillsPage(MainPage, 0); }
        void SkillsPage(Action back, int at)
        {
            string State(int k) { int s = Profile.Skill(k), price = Profile.SkillPrice[k]; return s == Learned ? "Learned. " + Say(SkillKeys[k]) : s == Got ? "Yours. Now learn the technique" : Profile.Points >= price ? $"You can get it now for {price} points" : $"{price} points, {price - Profile.Points} more to go"; }
            var rows = new List<Row>(); for (int i = 0; i < 3; i++) { int k = i; rows.Add(new Row(SkillNames[k], () => SkillPage(k, back), State(k), Profile.Skill(k) == Got || Profile.Skill(k) == 0 && Profile.Points >= Profile.SkillPrice[k])); }
            rows.Add(new Row("Earn points", () => PracticePage(() => SkillsPage(back, 3)), "Good practice balls count too"));
            Page("Skills", $"You have {Profile.Points} {(Profile.Points == 1 ? "point" : "points")}", back, at, p => Table(p, "How to earn points", new List<(string, string)> { ("A point won in a match", "+1"), ("A match won", "+5"), ("A tournament match won", "+10"), ("A good practice ball", "+1"), ("The tutorial", "+10") }), rows.ToArray());
        }
        void SkillPage(int k, Action back)
        {
            int s = Profile.Skill(k), price = Profile.SkillPrice[k]; void Again() => SkillsPage(back, k); var rows = new List<Row>(); var lines = new List<(string, string)>(); foreach (var (a, b) in Technique[k]) lines.Add((a, Say(b)));
            if (s == 0 && Profile.Points >= price) rows.Add(new Row($"Get it for {price} points", () => { Profile.Points -= price; Profile.Skill(k, Got); Profile.Save(); sfx.Sting(0); SkillPage(k, back); }, $"You have {Profile.Points}", true));
            else if (s == 0) rows.Add(new Row("Earn points", () => PracticePage(() => SkillPage(k, back)), $"{price - Profile.Points} more to go", true));
            else rows.Add(new Row(s == Got ? "Learn the technique" : "Watch and learn again", () => Enter(() => Teach(k)), "See it twice, then play it four times", s == Got));
            if (s == Learned) rows.Insert(0, new Row("Practice it", () => Enter(() => { lesson = teach = -1; StartDrill(Drill.Spin + k); }), "The same ball again and again", true));
            rows.Add(new Row("Back", Again)); Page(SkillNames[k], SkillWhat[k], Again, 0, p => Table(p, "Technique", lines), rows.ToArray());
        }

        // ---- the lesson: the computer plays the shot twice in slow motion, then it is the player's turn
        void Teach(int k) { lesson = -1; teach = k; showing = ToWatch; shownAt = -1; moment = -1; done = 0; StartDrill(Drill.Spin + k); hud.Say("Watch the technique", SkillWhat[k], 3); }
        void StopTeaching() { teach = -1; showing = 0; shownAt = -1; }
        void YourTurn() { showing = 0; shownAt = -1; moment = -1; Card(); hud.Say("Your turn", Say(SkillKeys[teach] + ", let go in the green"), 3); }
        /// <summary>Gives the match the same input that a person with good technique would give.</summary>
        void Show()
        {
            var ask = Ask.Spin + teach; bool coming = sim.Phase == Phase.Rally && sim.HitTeam != me.Team; var own = coming ? sim.Intercept(me, ask) : default; float left = own.Valid ? own.Time - sim.Time : 9; var a = new PlayerInput { Ask = ask, Steer = true, Aim = circle = new Vector2(showing % 2 == 0 ? .6f : -.6f, .1f) };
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
