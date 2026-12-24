using NUnit.Framework;
using Padel;
using UnityEngine;

public class SimTests
{
    static void Win(Score s, int team, int n) { for (int i = 0; i < n; i++) s.Win(team); }

    [Test] public void GoldenPointDecidesTheGame()
    {
        var s = new Score(); Win(s, 0, 3); Win(s, 1, 3); Assert.IsTrue(s.GoldenPoint); Assert.IsTrue(s.Win(1)); Assert.AreEqual(1, s.Games[1]);
    }
    [Test] public void TieBreakNeedsTwoClearPoints()
    {
        var s = new Score(); for (int i = 0; i < 5; i++) { Win(s, 0, 4); Win(s, 1, 4); } Win(s, 0, 4); Assert.AreEqual(-1, s.Winner); Win(s, 1, 4); Assert.IsTrue(s.TieBreak);
        Win(s, 0, 6); Win(s, 1, 6); s.Win(0); Assert.AreEqual(-1, s.Winner); s.Win(0); Assert.AreEqual(0, s.Winner);
    }
    [Test] public void BestOfThreeSetsAndChangeOfEnds()
    {
        var s = new Score(false, 2); Win(s, 0, 4); Assert.IsTrue(s.ChangeEnds); Win(s, 0, 4); Assert.IsFalse(s.ChangeEnds); Win(s, 0, 16); Assert.AreEqual(1, s.Sets[0]); Assert.AreEqual(0, s.Games[0]); Assert.AreEqual(-1, s.Winner);
        Win(s, 1, 24); Assert.AreEqual(1, s.Sets[1]); Win(s, 0, 23); Assert.IsTrue(s.MatchPoint(0)); s.Win(0); Assert.AreEqual(0, s.Winner); Assert.AreEqual(3, s.Finished.Count);
    }
    [Test] public void ShotLandsOnTargetAndClearsTheNet()
    {
        var b = new BallSim { Pos = new Vector3(1, .9f, -7) }; var target = new Vector3(-2, 0, 6); b.Vel = Ballistics.Solve(b.Pos, target, 14, .2f);
        BallEvent e; do e = b.Advance(); while (e == BallEvent.None);
        Assert.AreEqual(BallEvent.Floor, e); Assert.Less(Vector2.Distance(new Vector2(b.Pos.x, b.Pos.z), new Vector2(-2, 6)), .15f);
    }
    [Test] public void NetStopsALowBall()
    {
        var b = new BallSim { Pos = new Vector3(0, .5f, -2), Vel = new Vector3(0, 1, 12) }; BallEvent e; do e = b.Advance(); while (e == BallEvent.None);
        Assert.AreEqual(BallEvent.Net, e); Assert.Less(b.Pos.z, 0);
    }
    [Test] public void BallOnTheTapeDropsOver()
    {
        var b = new BallSim { Pos = new Vector3(0, .87f, -.05f), Vel = new Vector3(0, .1f, 12) }; BallEvent e; do e = b.Advance(); while (e == BallEvent.None);
        Assert.AreEqual(BallEvent.Cord, e); do e = b.Advance(); while (e == BallEvent.None); Assert.AreEqual(BallEvent.Floor, e); Assert.Greater(b.Pos.z, 0);
    }
    [TestCase(.15f)] [TestCase(.5f)] [TestCase(.9f)] public void AutomaticMatchFinishes(float difficulty)
    {
        var m = new MatchSim(-1, 5) { Difficulty = difficulty }; while (m.Phase != Phase.MatchOver && m.Time < 7200) m.Tick(1 / 60f);
        Assert.AreEqual(Phase.MatchOver, m.Phase); Assert.GreaterOrEqual(m.Score.Winner, 0);
    }

    [Test] public void QuickMatchUsesAdvantage()
    {
        var s = new Score(true); Win(s, 0, 3); Win(s, 1, 3); Assert.IsTrue(s.Deuce); Assert.IsFalse(s.Win(0)); Assert.AreEqual("AD", s.Text(0)); Assert.IsTrue(s.GamePoint(0)); s.Win(1); Assert.IsTrue(s.Deuce); s.Win(1); Assert.IsTrue(s.Win(1)); Assert.AreEqual(1, s.Games[1]);
        Win(s, 1, 4); Assert.IsFalse(s.MatchPoint(1)); Win(s, 1, 3); Assert.IsTrue(s.MatchPoint(1)); s.Win(1); Assert.AreEqual(1, s.Winner);
    }

    // plays the human: loads before the ball, lets go in the green zone
    static void Person(MatchSim m, float dt, ref float down, Vector2 aim, Ask ask = Ask.Any, float hold = .40f)
    {
        var p = m.Players[0]; var i = new PlayerInput { Aim = aim, Steer = true, Ask = ask }; float left = p.Plan.Valid ? p.Plan.Time - m.Time : 9; bool serve = m.Phase == Phase.PreServe && m.Server == p && m.Drill == Drill.None;
        if (down < 0 && (serve || m.Phase == Phase.Rally && left < .9f && left > .3f && p.Swing == Swing.None && !p.Armed)) { down = m.Time; i.Press = true; } else if (down >= 0 && (m.Time - down > hold || left < .34f)) { down = -1; i.Release = true; }
        m.Feed(0, i); m.Tick(dt);
    }
    static string Log(float hz, int seed)
    {
        // input changes on a 30 Hz grid in every run, so only the drawing rate differs
        var m = new MatchSim(0, seed, true); var log = new System.Text.StringBuilder(); m.OnHit += (p, s) => log.Append($"{p.Index}{s}{m.Ball.Pos.x:F3},{m.Ball.Pos.z:F3};"); float down = -1; int sub = Mathf.RoundToInt(hz / 30);
        for (int k = 0; k < 30 * 40; k++) { Person(m, 1 / hz, ref down, new Vector2(.4f, 0)); for (int j = 1; j < sub; j++) m.Tick(1 / hz); } return log.ToString();
    }
    [Test] public void FrameRateDoesNotChangeTheMatch() { string a = Log(30, 11); Assert.Greater(a.Length, 100); Assert.AreEqual(a, Log(60, 11)); Assert.AreEqual(a, Log(120, 11)); }

    static float LandingX(float aim, bool late)
    {
        float sum = 0; int n = 0;
        for (int seed = 1; seed <= 12; seed++)
        {
            var m = new MatchSim(0, seed, true, Drill.Smash) { TimingHelp = 1 }; bool struck = false; float power = 0, atRelease = -1; m.OnHit += (p, s) => { if (p.Index == 0) { struck = true; if (m.Landing.z > .5f) { sum += m.Landing.x; n++; } } }; float down = -1;
            for (int k = 0; k < 120 * 8 && !struck; k++) { var p = m.Players[0]; bool released = p.Pending > 0 || p.Swing != Swing.None; if (released && atRelease < 0) atRelease = p.Power; if (p.Swing != Swing.None && !p.SwingHit) power = p.Power; Person(m, 1 / 120f, ref down, new Vector2(late && !released ? -aim : aim, 0), Ask.Smash); }
            Assert.IsTrue(struck); if (atRelease >= 0) Assert.AreEqual(atRelease, power, 1e-4f);
        }
        return sum / n;
    }
    [Test] public void AimChoosesTheSideAndStaysOpenAfterRelease()
    {
        float l = LandingX(-1, false), c = LandingX(0, false), r = LandingX(1, false); Assert.Less(l, -2.8f); Assert.Less(Mathf.Abs(c), 1f); Assert.Greater(r, 2.8f); Assert.Greater(LandingX(1, true), 2.8f);
    }
    [TestCase(Drill.Smash, Ask.Smash)] [TestCase(Drill.Bandeja, Ask.Bandeja)] [TestCase(Drill.Bajada, Ask.Bajada)] [TestCase(Drill.Por3, Ask.Smash)] public void DrillsReward(Drill d, Ask ask)
    {
        var m = new MatchSim(0, 3, true, d); float down = -1; while (m.DrillTries < 20 && m.Time < 300) Person(m, 1 / 60f, ref down, d == Drill.Por3 ? new Vector2(.8f, -.8f) : new Vector2(.4f, 0), ask, .41f); Assert.GreaterOrEqual(m.DrillGood, 10, $"{m.DrillGood}/{m.DrillTries}");
    }
    [Test] public void NobodyHitsBeyondTheArm() { var m = new MatchSim(-1, 21, true) { Difficulty = .9f }; while (m.Phase != Phase.MatchOver && m.Time < 7200) m.Tick(1 / 60f); Assert.Greater(m.LongestReach, .3f); Assert.LessOrEqual(m.LongestReach, MatchSim.Reach); }

    [TestCase(1)] [TestCase(-1)] public void BallCanLeaveAndReturnThroughADoor(int side)
    {
        var b = new BallSim { Pos = new Vector3(side * 4f, 1f, -.5f), Vel = new Vector3(side * 6, 2, 0) }; BallEvent e; do e = b.Advance(); while (e == BallEvent.None); Assert.AreEqual(BallEvent.Outside, e); Assert.IsTrue(b.Outside);
        b.Vel = new Vector3(-side * 6, 2, 1); for (int i = 0; i < 120; i++) b.Advance(); Assert.IsFalse(b.Outside); Assert.Less(Mathf.Abs(b.Pos.x), 5);
    }
    [Test] public void AMissStaysSilentAndSaysWhy()
    {
        var m = new MatchSim(0, 5, true, Drill.Bandeja); Miss why = Miss.None; int hits = 0; m.OnMiss += (p, x) => why = x; m.OnHit += (p, s) => { if (p.Index == 0) hits++; }; while (m.Phase != Phase.Rally) m.Tick(1 / 60f); m.Tick(.05f);
        m.Feed(0, new PlayerInput { Press = true, Ask = Ask.Bandeja }); m.Tick(1 / 60f); m.Feed(0, new PlayerInput { Release = true }); for (int i = 0; i < 40; i++) { m.Tick(1 / 60f); m.Feed(0, new PlayerInput()); } Assert.AreEqual(Miss.TooEarly, why); Assert.AreEqual(0, hits);
    }

    /// <summary>A person who never presses the button during a rally: the share of reachable balls that still come back.</summary>
    static float Lazy(float forgive)
    {
        int chances = 0, back = 0;
        for (int seed = 1; seed <= 4; seed++)
        {
            var m = new MatchSim(0, seed, true) { Difficulty = .5f, Forgive = forgive }; var p = m.Players[0]; bool chance = false; float wait = 0; int step = 0;
            m.OnHit += (h, s) => { if (h == p) { if (chance) { chances++; back++; } chance = false; } else if (h.Team == 0) chance = false; }; m.OnPoint += (t, r, g) => { if (chance) chances++; chance = false; };
            for (int k = 0; k < 60 * 240 && m.Phase != Phase.MatchOver; k++)
            {
                var i = new PlayerInput(); if (m.Phase == Phase.PreServe && m.Server == p) { wait += 1 / 60f; if (step == 0 && wait > .1f) { i.Press = true; step = 1; wait = 0; } else if (step == 1 && wait > .38f) { i.Release = true; step = 0; wait = -3; } }
                if (m.Phase == Phase.Rally && m.HitTeam == 1 && p.Plan.Valid && p.Plan.Reachable) chance = true; m.Feed(0, i); m.Tick(1 / 60f);
            }
        }
        Assert.Greater(chances, 10); return back / (float)chances;
    }
    [Test] public void WithoutAPressTheBallIsLost() { Assert.AreEqual(0, Lazy(1)); Assert.AreEqual(0, Lazy(0)); }
}
