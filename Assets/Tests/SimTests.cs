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

    // one against one
    [TestCase(.15f)] [TestCase(.5f)] [TestCase(.9f)] public void OneOnOneFinishesWithTwoPlayers(float difficulty)
    {
        var m = new MatchSim(-1, 7, true, Drill.None, 1, true) { Difficulty = difficulty }; int far = 0, near = 0, wrong = 0, points = 0, hits = 0, last = -1, same = 0;
        m.OnHit += (p, s) => { if (p.Away) wrong++; else if (p.Team == 0) near++; else far++; if (m.RallyHits == 1 && Mathf.Abs(p.Pos.z) < 6) wrong++; }; m.OnPoint += (t, r, g) => { points++; hits += m.RallyHits; if (g) { if (m.Server.Index == last) same++; last = m.Server.Index; } };
        while (m.Phase != Phase.MatchOver && m.Time < 5400) { m.Tick(1 / 60f); foreach (var p in m.Players) if (p.Away != (p.Index % 2 == 1) || !p.Away && (Mathf.Abs(p.Pos.x) > 12.1f || p.Pos.z * p.Forward > 0)) wrong++; }
        Assert.AreEqual(Phase.MatchOver, m.Phase); Assert.AreEqual(0, wrong); Assert.AreEqual(0, same, "the serve changes after every game"); Assert.Greater(near, 20); Assert.Greater(far, 20); Assert.That(hits / (float)points, Is.InRange(5f, 26f));
    }
    [Test] public void OneOnOneServesDiagonally()
    {
        var m = new MatchSim(-1, 3, true, Drill.None, 1, true) { Difficulty = .5f }; int seen = 0; m.OnHit += (p, s) => { if (m.RallyHits != 1) return; seen++; Assert.AreEqual(m.Server, p); Assert.AreEqual(2 - p.Index, m.Receiver.Index); Assert.Less(m.Receiver.Pos.x * p.Pos.x, 0); };
        while (m.Phase != Phase.MatchOver && m.Time < 5400) m.Tick(1 / 60f); Assert.Greater(seen, 10);
    }

    [Test] public void QuickMatchUsesAdvantage()
    {
        var s = new Score(true); Win(s, 0, 3); Win(s, 1, 3); Assert.IsTrue(s.Deuce); Assert.IsFalse(s.Win(0)); Assert.AreEqual("AD", s.Text(0)); Assert.IsTrue(s.GamePoint(0)); s.Win(1); Assert.IsTrue(s.Deuce); s.Win(1); Assert.IsTrue(s.Win(1)); Assert.AreEqual(1, s.Games[1]);
        Win(s, 1, 4); Assert.IsFalse(s.MatchPoint(1)); Win(s, 1, 3); Assert.IsTrue(s.MatchPoint(1)); s.Win(1); Assert.AreEqual(1, s.Winner);
    }

    // plays the human: loads before the ball, lets go in the green zone
    static void Person(MatchSim m, float dt, ref float down, Vector2 aim, Ask ask = Ask.Any, float hold = .40f, bool runs = true)
    {
        var p = m.Players[0]; var i = new PlayerInput { Aim = aim, Steer = true, Ask = ask }; if (runs) { if (p.Plan.Valid) { var d = (p.Plan.Stand - p.Pos) * p.Forward; i.Move = Vector2.ClampMagnitude(new Vector2(d.x, d.z) * 2, 1); } } float left = p.Plan.Valid ? p.Plan.Time - m.Time : 9; bool serve = m.Phase == Phase.PreServe && m.Server == p && m.Drill == Drill.None;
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
    [TestCase(Drill.Smash, Ask.Smash)] [TestCase(Drill.Bandeja, Ask.Bandeja)] [TestCase(Drill.Bajada, Ask.Bajada)] [TestCase(Drill.Por3, Ask.Smash)] [TestCase(Drill.Spin, Ask.Spin)] [TestCase(Drill.Wall, Ask.Wall)] [TestCase(Drill.Legs, Ask.Legs)] public void DrillsReward(Drill d, Ask ask)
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
    // ---- the game over the internet
    static byte[] Bytes(MatchSim m) { var w = new Wire().Write(); m.Sync(w); Assert.IsFalse(w.Bad); var b = new byte[w.N]; System.Buffer.BlockCopy(w.B, 0, b, 0, w.N); return b; }
    static MatchSim Shared(uint luck, bool versus, bool solo = false) { var m = new MatchSim(0, 1, true, Drill.None, 1, solo) { Even = versus, Luck = luck }; m.Players[versus ? 2 : 1].Human = true; return m; }
    /// <summary>The controls of somebody who hits in time.</summary>
    static PlayerInput Hands(MatchSim m, Athlete p, ref float down)
    {
        var i = new PlayerInput { Steer = true, Aim = new Vector2(Mathf.Sin(m.Time), .2f) }; if (p.Plan.Valid) { var d = (p.Plan.Stand - p.Pos) * p.Forward; i.Move = Vector2.ClampMagnitude(new Vector2(d.x, d.z) * 2, 1); } float left = p.Plan.Valid ? p.Plan.Time - m.Time : 9; bool serve = m.Phase == Phase.PreServe && m.Server == p;
        if (down < 0 && (serve || m.Phase == Phase.Rally && left < .9f && left > .3f && p.Swing == Swing.None && !p.Armed)) { down = m.Time; i.Press = true; i.Ask = ((int)(m.Time * 3) % 6) switch { 0 => Ask.Drop, 1 => Ask.Spin, 2 => Ask.Wall, 3 => Ask.Legs, _ => Ask.Any }; } else if (down >= 0 && (m.Time - down > .4f || left < .34f || m.Time < down)) { down = -1; i.Release = true; } return i;
    }
    /// <summary>A match that is written down and restored in another object goes on in exactly the same way. Fails when a new value is missing in MatchState.</summary>
    [TestCase(true, false)] [TestCase(false, false)] [TestCase(true, true)] public void RestoredMatchGoesOnTheSame(bool versus, bool solo)
    {
        int o = versus ? 2 : 1, tried = 0; var m = Shared(77, versus, solo); var twin = Shared(5, versus, solo); float a = -1, b = -1; int check = 0;
        for (int k = 0; k < 120 * 90 && m.Phase != Phase.MatchOver; k++)
        {
            var x = Move6.From(Hands(m, m.Players[0], ref a), 0); var y = Move6.From(Hands(m, m.Players[o], ref b), 0); m.Apply(0, x); m.Apply(o, y); m.Step();
            if (check > 0) { twin.Apply(0, x); twin.Apply(o, y); twin.Step(); if (--check == 0) { tried++; CollectionAssert.AreEqual(Bytes(m), Bytes(twin), "after " + m.Time + " s"); } } else { var s = Bytes(m); Assert.Less(s.Length, 900); twin.Sync(new Wire().Read(s, 0, s.Length)); check = 61; }
        }
        Assert.Greater(tried, 100);
    }
    /// <summary>Two copies of a match, joined by a slow line that loses packets, tell the same points.</summary>
    [TestCase(true, 0, 0f, false)] [TestCase(true, 6, .05f, false)] [TestCase(false, 6, .05f, false)] [TestCase(true, 6, .05f, true)] public void BothComputersSeeTheSameMatch(bool versus, int late, float loss, bool solo)
    {
        Duel h = new Duel(true, versus, 99, true, 1, .5f, .9f, 1.1f, solo), g = new Duel(false, versus, 1, true, 1, .5f, .9f, 1.1f, solo); var r = new System.Random(3); var line = new System.Collections.Generic.List<(int at, Duel to, byte[] b)>(); int now = 0;
        void Join(Duel from, Duel to) => from.Send = w => { if (r.NextDouble() < loss) return; var b = new byte[w.N]; System.Buffer.BlockCopy(w.B, 0, b, 0, w.N); line.Add((now + late + r.Next(2), to, b)); }; Join(h, g); Join(g, h); string p = "", q = ""; h.Show.OnPoint += (t, why, game) => p += t; g.Show.OnPoint += (t, why, game) => q += g.Turned ? 1 - t : t;
        float a = -1, b2 = -1; h.Ready = g.Ready = true; for (; now < 60 * 150; now++)
        {
            for (int i = 0; i < line.Count; i++) if (line[i].at <= now) { var e = line[i]; line.RemoveAt(i--); e.to.Receive(e.b, 0, e.b.Length); }
            h.Input(Hands(h.Show, h.Me, ref a), 0); h.Advance(1 / 60f); g.Input(Hands(g.Show, g.Me, ref b2), 0); g.Advance(1 / 60f);
        }
        Assert.Greater(p.Length, 4); Assert.LessOrEqual(Mathf.Abs(p.Length - q.Length), 1); int n = Mathf.Min(p.Length, q.Length); Assert.AreEqual(p.Substring(0, n), q.Substring(0, n)); Assert.Less(h.LatePresses, 8);
    }
    /// <summary>Broken packets are refused without disturbing the match.</summary>
    [Test] public void NonsenseFromTheLineIsHarmless()
    {
        var g = new Duel(false, true, 1, true, 1, .5f, .9f, 1.1f) { Ready = true, Id = 0 }; var h = new Duel(true, true, 1, true, 1, .5f, .9f, 1.1f) { Ready = true, Id = 0 }; var r = new System.Random(1); var b = new byte[1200]; g.Send = h.Send = w => { };
        for (int k = 0; k < 3000; k++) { r.NextBytes(b); b[0] = 0; b[5] = 0; int n = r.Next(0, 1200); g.Receive(b, 0, n); h.Receive(b, 0, n); g.Advance(1 / 60f); h.Advance(1 / 60f); } Assert.Pass();
    }
    /// <summary>Share of the balls for the person that come back over the net.</summary>
    static float Returns(bool runs, float forgive)
    {
        int balls = 0, back = 0;
        for (int seed = 1; seed <= 5; seed++)
        {
            var m = new MatchSim(0, seed, true) { Difficulty = .5f, Forgive = forgive }; var p = m.Players[0]; float down = -1; bool his = false; m.OnHit += (h, s) => { if (h == p && his) { balls++; back++; } his = false; }; m.OnPoint += (t, r, g) => { if (his) balls++; his = false; };
            for (int k = 0; k < 60 * 180 && m.Phase != Phase.MatchOver; k++) { if (m.Phase == Phase.Rally && m.HitTeam == 1 && p.Plan.Valid) his = true; Person(m, 1 / 60f, ref down, new Vector2(.4f, 0), Ask.Any, .4f, runs); }
        }
        Assert.Greater(balls, 20); return back / (float)balls;
    }
    /// <summary>The shot button also runs: who only presses, without a hand on the stick, still gets most balls back. Running early on top of that is worth a little more.</summary>
    [TestCase(.95f)] [TestCase(.72f)] [TestCase(.55f)] [TestCase(.4f)] public void APressRunsToTheBall(float forgive) { float both = Returns(true, forgive), press = Returns(false, forgive); Assert.Greater(both, .75f, $"both {both}"); Assert.Greater(press, .6f, $"press {press}"); Assert.Greater(both, press - .05f, $"{both} {press}"); }
    /// <summary>Holding the button too long costs nothing on any level: the stroke comes by itself before the ball is gone.</summary>
    [TestCase(.95f)] [TestCase(.72f)] [TestCase(.55f)] public void HoldingOnStillHits(float forgive)
    {
        int balls = 0, back = 0; for (int seed = 1; seed <= 5; seed++) { var m = new MatchSim(0, seed, true) { Difficulty = .5f, Forgive = forgive }; var p = m.Players[0]; bool his = false; m.OnHit += (h, s) => { if (h == p && his) { balls++; back++; } his = false; }; m.OnPoint += (t, r, g) => { if (his) balls++; his = false; };
            for (int k = 0; k < 60 * 120 && m.Phase != Phase.MatchOver; k++) { float left = p.Plan.Valid ? p.Plan.Time - m.Time : 9; bool serve = m.Phase == Phase.PreServe && m.Server == p; if (m.Phase == Phase.Rally && m.HitTeam == 1 && p.Plan.Valid) his = true; m.Feed(0, new PlayerInput { Press = serve ? k % 60 == 0 : m.Phase == Phase.Rally && m.HitTeam == 1 && left < .9f && !p.Armed && p.Swing == Swing.None, Release = serve && k % 60 == 25 }); m.Tick(1 / 60f); } }
        Assert.Greater(balls, 20); Assert.Greater(back / (float)balls, .6f, $"{back} of {balls}");
    }
    /// <summary>Letting go loaded and just before the ball arrives is better than letting go early: faster and nearer to the aim.</summary>
    [Test] public void TheBestMomentIsWorthIt()
    {
        (float kmh, float off, int clean, int n) Play(bool late)
        {
            float kmh = 0, off = 0; int n = 0, clean = 0; for (int seed = 1; seed <= 8; seed++)
            {
                var m = new MatchSim(0, seed, true) { Difficulty = .3f, Forgive = .72f }; var p = m.Players[0]; bool down = false; float at = 0; m.OnHit += (h, s) => { if (h != p || m.RallyHits < 2 || s != Shot.Drive || Mathf.Abs(m.Landing.z) > 9.5f || m.Landing.z < 1) return; n++; if (p.Clean) clean++; kmh += m.LastKmh; off += Vector2.Distance(new Vector2(m.Landing.x, m.Landing.z), new Vector2(p.AimPoint.x, p.AimPoint.z)); };
                for (int k = 0; k < 60 * 240 && m.Phase != Phase.MatchOver; k++) { float left = p.Plan.Valid ? p.Plan.Time - m.Time : 9; bool serve = m.Phase == Phase.PreServe && m.Server == p; var i = new PlayerInput { Steer = true, Aim = new Vector2(.3f, .3f) }; if (p.Plan.Valid) { var d = (p.Plan.Stand - p.Pos) * p.Forward; i.Move = Vector2.ClampMagnitude(new Vector2(d.x, d.z) * 2, 1); } if (!down && (serve || m.Phase == Phase.Rally && m.HitTeam == 1 && left < 1f && p.Swing == Swing.None && !p.Armed)) { i.Press = down = true; at = m.Time; } else if (down && (late && !serve ? left < .38f || left > 8 : m.Time - at > .31f)) { i.Release = true; down = false; } m.Feed(0, i); m.Tick(1 / 60f); }
            }
            return (kmh / n, off / n, clean, n);
        }
        var a = Play(true); var b = Play(false); Assert.Greater(a.clean, a.n * .6f, $"{a} {b}"); Assert.Greater(a.kmh, b.kmh, $"{a} {b}"); Assert.Less(a.off, b.off, $"{a} {b}");
    }
    /// <summary>Without a button and without a stick nobody moves the person during a rally.</summary>
    [Test] public void WithoutAPressNobodyRuns()
    {
        var m = new MatchSim(0, 4, true) { Difficulty = .5f, Forgive = .85f }; var p = m.Players[0]; int steps = 0; for (int k = 0; k < 60 * 60; k++) { bool mine = m.Phase == Phase.Rally && m.HitTeam == 1 && p.Swing == Swing.None && p.Velocity.magnitude < .01f; var was = p.Pos; m.Feed(0, new PlayerInput { Press = m.Phase == Phase.PreServe && k % 60 == 0, Release = k % 60 == 25 }); m.Tick(1 / 60f); if (mine && !p.Armed && m.Phase == Phase.Rally && Vector3.Distance(p.Pos, m.Players[1].Pos) > 1.2f) { steps++; Assert.Less(Vector3.Distance(was, p.Pos), .02f); } } Assert.Greater(steps, 100);
    }
    /// <summary>The smash has its own button. On a ball that is too low for one it becomes a stroke with full force instead of a miss, and the plain button keeps away from it.</summary>
    [Test] public void TheSmashButtonSmashesWhenItCan()
    {
        (int smash, int hits, int balls) Play(Ask ask) { int smash = 0, hits = 0, balls = 0; for (int seed = 1; seed <= 8; seed++) { var m = new MatchSim(0, seed, true) { Difficulty = .4f, Forgive = .85f, LobNet = 9 }; var p = m.Players[0]; float down = -1; bool his = false; m.OnHit += (h, s) => { if (his) balls++; if (h == p && his) { hits++; if (s is Shot.Smash or Shot.Kick) smash++; } his = false; }; m.OnPoint += (t, r, g) => { if (his) balls++; his = false; }; for (int k = 0; k < 60 * 90; k++) { if (m.Phase == Phase.Rally && m.HitTeam == 1 && p.Plan.Valid && p.Plan.Reachable) his = true; Person(m, 1 / 60f, ref down, new Vector2(.3f, .2f), ask, .45f); } } return (smash, hits, balls); }
        var hard = Play(Ask.Smash); var plain = Play(Ask.Any); Assert.Greater(hard.smash, 5, $"{hard} {plain}"); Assert.Greater(hard.hits, hard.balls * .6f, $"{hard} {plain}"); Assert.Less(plain.smash * 3, hard.smash + 3, $"{hard} {plain}");
    }
    /// <summary>The running hand steers the circle: calmly while running, at once at the right place; let go, it stays; after the own shot it goes home.</summary>
    [Test] public void TheRunningHandSteersTheCircle()
    {
        const float dt = 1 / 60f; var a = Vector2.zero; for (int i = 0; i < 5; i++) a = AimStick.Follow(a, Vector2.left, false, dt); Assert.Less(a.x, -.5f); Assert.Greater(a.x, -.7f); for (int i = 0; i < 60; i++) a = AimStick.Follow(a, Vector2.down, false, dt); Assert.Greater(a.y, -.3f, "running back must not make a short ball");
        a = Vector2.left; for (int i = 0; i < 20; i++) a = AimStick.Follow(a, Vector2.right, true, dt); Assert.Greater(a.x, .95f); Assert.AreEqual(a, AimStick.Follow(a, new Vector2(.1f, 0), true, dt)); for (int i = 0; i < 40; i++) a = AimStick.Rest(a, dt); Assert.AreEqual(Vector2.zero, a);
        var corner = AimStick.Square(new Vector2(.7072f, .7072f)); Assert.Greater(corner.x, .99f); Assert.Greater(corner.y, .99f); Assert.AreEqual(.5f, AimStick.Square(new Vector2(.5f, 0)).x, .001f);
        var w = Move6.From(new PlayerInput { Steer = true, Loose = true }, 0); Assert.IsTrue(w.Input.Loose); Assert.IsTrue(w.Held.Input.Loose);
    }
    /// <summary>An aim that only follows the running hand keeps the lob over a taken net; an aim chosen on purpose does not.</summary>
    [Test] public void OnlyAChosenAimSwitchesTheLobOff()
    {
        int Lobs(bool loose) { int n = 0; for (int seed = 1; seed <= 10; seed++) { var m = new MatchSim(0, seed, true) { Difficulty = .55f, Forgive = .55f }; var p = m.Players[0]; float down = -1; m.OnHit += (h, s) => { if (h == p && s == Shot.Lob) n++; };
            for (int k = 0; k < 60 * 40; k++) { foreach (var o in m.Players) if (o.Team == 1 && m.Phase == Phase.Rally && m.HitTeam == 1 && m.RallyHits > 1) { o.Pos = new Vector3(Mathf.Sign(o.Pos.x) * 2.2f, 0, 2.5f); o.Velocity = Vector3.zero; } var i = new PlayerInput(); if (p.Plan.Valid) { var d = (p.Plan.Stand - p.Pos) * p.Forward; i.Move = Vector2.ClampMagnitude(new Vector2(d.x, d.z) * 2, 1); } i.Aim = new Vector2(.8f, 0); i.Steer = true; i.Loose = loose; float left = p.Plan.Valid ? p.Plan.Time - m.Time : 9; bool serve = m.Phase == Phase.PreServe && m.Server == p; if (down < 0 && (serve || m.Phase == Phase.Rally && left < .9f && left > .3f && p.Swing == Swing.None && !p.Armed)) { down = m.Time; i.Press = true; } else if (down >= 0 && (m.Time - down > .4f || left < .34f)) { down = -1; i.Release = true; } m.Feed(0, i); m.Tick(1 / 60f); } } return n; }
        Assert.Greater(Lobs(true), 5); Assert.AreEqual(0, Lobs(false));
    }
    /// <summary>A soft ball short over the net: opponents far back do not get there, opponents at the net do.</summary>
    [Test] public void ASoftBallBeatsOpponentsWhoAreFarAway()
    {
        int Won(float z) { int won = 0; for (int seed = 1; seed <= 12; seed++) { var m = new MatchSim(0, seed, true) { Difficulty = .55f, Forgive = .45f }; var p = m.Players[0]; float down = -1; int point = -1; bool soft = false; m.OnPoint += (t, r, g) => { if (soft && point < 0) point = t; }; m.OnHit += (h, s) => { if (h == p && s == Shot.Drop) soft = true; else if (soft && point < 0) point = 1; };
            for (int k = 0; k < 60 * 60 && point < 0; k++) { if (!soft && p.Plan.Valid) foreach (var o in m.Players) if (o.Team == 1) { o.Pos = new Vector3(Mathf.Sign(o.Pos.x) * 2.4f, 0, z); o.Velocity = Vector3.zero; } Person(m, 1 / 60f, ref down, new Vector2(0, -.6f), Ask.Drop); } if (point == 0) won++; } return won; }
        int far = Won(8.2f), near = Won(2.5f); Assert.GreaterOrEqual(far, 7, "far " + far); Assert.LessOrEqual(near, 3, "near " + near);
    }
    /// <summary>On a fast screen there are several pictures for one step of the match: the kind of shot must not get lost between them.</summary>
    [TestCase(Ask.Drop)] [TestCase(Ask.Lob)] [TestCase(Ask.Smash)] [TestCase(Ask.Spin)] [TestCase(Ask.Wall)] [TestCase(Ask.Legs)] public void AFastScreenDoesNotForgetTheShot(Ask ask)
    {
        var m = new MatchSim(0, 3, true); var p = m.Players[0]; for (int k = 0; k < 30; k++) { m.Feed(0, new PlayerInput()); m.Tick(1 / 60f); }
        m.Feed(0, new PlayerInput { Press = true, Ask = ask }); m.Feed(0, new PlayerInput()); m.Feed(0, new PlayerInput()); m.Tick(1 / 60f); m.Tick(1 / 60f); Assert.IsTrue(p.Preparing); Assert.AreEqual(ask, p.Ask);
        m.Feed(0, new PlayerInput { Release = true }); m.Tick(1 / 60f); m.Feed(0, new PlayerInput { Press = true }); m.Feed(0, new PlayerInput()); m.Tick(1 / 60f); m.Tick(1 / 60f); Assert.AreEqual(Ask.Any, p.Ask);
    }
    /// <summary>One button, dragged: the shot changes while it is held and the power goes on from where it was.</summary>
    [TestCase(Ask.Lob)] [TestCase(Ask.Drop)] [TestCase(Ask.Smash)] public void ChangingTheShotKeepsThePower(Ask to)
    {
        var m = new MatchSim(0, 5, true, to == Ask.Smash ? Drill.Smash : Drill.Ground); var p = m.Players[0]; while (!(m.Phase == Phase.Rally && p.Plan.Valid && p.Plan.Time - m.Time < .8f)) m.Tick(1 / 60f); p.Pos = p.Plan.Stand;
        m.Feed(0, new PlayerInput { Press = true, Ask = Ask.Any }); m.Tick(1 / 60f); for (int i = 0; i < 12; i++) { m.Feed(0, new PlayerInput()); m.Tick(1 / 60f); } float before = p.Charge; Assert.Greater(before, .3f);
        m.Feed(0, new PlayerInput { Press = true, Ask = to }); m.Tick(1 / 60f); Assert.AreEqual(to, p.Ask); Assert.GreaterOrEqual(p.Charge, before); Assert.IsTrue(p.Preparing);
        m.Feed(0, new PlayerInput { Release = true }); m.Tick(1 / 60f); m.Tick(1 / 60f); Assert.IsFalse(p.Preparing);
        m.Feed(0, new PlayerInput { Press = true, Ask = Ask.Any }); m.Tick(1 / 60f); m.Tick(1 / 60f); Assert.Less(p.Charge, .2f, "a new press starts from nothing");
    }
    [Test] public void WithoutAPressTheBallIsLost() { Assert.AreEqual(0, Lazy(1)); Assert.AreEqual(0, Lazy(0)); }
    // ---- the three special shots
    /// <summary>Side spin bends the ball on its way, turns it further to the same side on the floor and still lands on the target.</summary>
    [TestCase(1f)] [TestCase(-1f)] public void SideSpinBendsTheBall(float side)
    {
        var from = new Vector3(0, .8f, -7); var to = new Vector3(0, 0, 6.6f); var v = Ballistics.Solve(from, to, 15.5f, .25f, 110, side * MatchSim.SideSpin); var b = new BallSim { Pos = from, Vel = v, Spin = BallSim.Twist(v, 110, side * MatchSim.SideSpin) }; float out_ = 0; int bounces = 0;
        for (int i = 0; i < 2000 && bounces < 1; i++) { if (b.Advance() == BallEvent.Floor) bounces++; else out_ = Mathf.Min(out_, b.Pos.x * side); } Assert.Less(out_, -.25f, "it first swings out"); Assert.Less(Mathf.Abs(b.Pos.x), .4f); Assert.Less(Mathf.Abs(b.Pos.z - 6.6f), .5f); Assert.Greater(b.Vel.x * side, 3f, "and jumps away");
    }
    /// <summary>Every special shot comes down at the aim and never counts as a mistake of the rules.</summary>
    [TestCase(Drill.Spin, Ask.Spin, Shot.Spin)] [TestCase(Drill.Wall, Ask.Wall, Shot.OwnGlass)] [TestCase(Drill.Legs, Ask.Legs, Shot.Tween)] public void SpecialShotsLandAtTheAim(Drill d, Ask ask, Shot shot)
    {
        foreach (float x in new[] { -.7f, .7f }) { var m = new MatchSim(0, 8, true, d); var p = m.Players[0]; float down = -1, off = 0, turned = 0; int n = 0; m.OnHit += (h, s) => { if (h != p) return; Assert.AreEqual(shot, s); off += Vector2.Distance(new Vector2(m.Landing.x, m.Landing.z), new Vector2(p.AimPoint.x, p.AimPoint.z)); turned += Mathf.Abs(Mathf.DeltaAngle(0, p.Yaw)); n++; };
            while (m.DrillTries < 12 && m.Time < 200) Person(m, 1 / 60f, ref down, new Vector2(x, .1f), ask, .41f); Assert.Greater(n, 9); Assert.Less(off / n, .6f); if (ask == Ask.Spin) Assert.Less(turned / n, 30); else Assert.Greater(turned / n, 150, "the back is turned to the net"); }
    }
    /// <summary>One button: the aim alone brings out a learned shot, only when it is learned, and never on a ball that it does not fit.</summary>
    [TestCase(Drill.Spin, Ask.Spin, .9f, 0f)] [TestCase(Drill.Wall, Ask.Wall, .2f, -.9f)] [TestCase(Drill.Legs, Ask.Legs, .2f, -.9f)] public void TheAimBringsOutTheLearnedShot(Drill d, Ask want, float x, float y)
    {
        var m = new MatchSim(0, 8, true, d); var p = m.Players[0]; var aim = new Vector2(x, y); int all = 1 << (want - Ask.Spin); Assert.AreEqual(Ask.Any, m.Fitting(p, aim, default, all, Ask.Any), "nothing before the ball comes");
        while (!(m.Phase == Phase.Rally && m.HitTeam == 1 && p.Plan.Valid && p.Plan.Time - m.Time < .8f)) m.Tick(1 / 60f); p.Pos = p.Plan.Stand;
        Assert.AreEqual(want, m.Fitting(p, aim, default, all, Ask.Any)); Assert.AreEqual(Ask.Any, m.Fitting(p, aim, default, 0, Ask.Any), "not learned"); Assert.AreEqual(Ask.Any, m.Fitting(p, Vector2.zero, default, all, Ask.Any), "aimed at the middle");
        Assert.AreEqual(want, m.Fitting(p, aim * .7f, default, all, want), "stays a little longer"); Assert.AreEqual(Ask.Any, m.Fitting(p, aim * .3f, default, all, want));
    }
    /// <summary>In the smash practice every ball is one, so the normal button smashes there as well.</summary>
    [Test] public void TheNormalButtonSmashesAHighBall()
    {
        var m = new MatchSim(0, 3, true, Drill.Smash); int smash = 0, n = 0; m.OnHit += (p, s) => { if (p.Index != 0) return; n++; if (s is Shot.Smash or Shot.Kick) smash++; }; float down = -1; while (m.DrillTries < 20 && m.Time < 300) Person(m, 1 / 60f, ref down, new Vector2(.4f, 0), Ask.Any, .41f); Assert.Greater(n, 10); Assert.GreaterOrEqual(smash, n * .7f, $"{smash} of {n}");
    }
    /// <summary>A special shot that does not fit the ball becomes a plain one instead of a miss.</summary>
    [TestCase(.85f)] [TestCase(.4f)] public void AWrongSpecialShotStillHits(float forgive)
    {
        int plain = 0, hits = 0, asked = 0; for (int seed = 1; seed <= 6; seed++) { var m = new MatchSim(0, seed, true) { Difficulty = .5f, Forgive = forgive }; var p = m.Players[0]; float down = -1; m.OnHit += (h, s) => { if (h != p || m.RallyHits < 2) return; hits++; if (s != Shot.Tween) plain++; }; for (int k = 0; k < 60 * 40; k++) { var i = Hands(m, p, ref down); if (i.Press) { i.Ask = Ask.Legs; if (m.Phase == Phase.Rally) asked++; } m.Feed(0, i); m.Tick(1 / 60f); } } Assert.Greater(plain, 0); Assert.Greater(hits, asked * .8f, $"{hits} of {asked}");
    }
    [Test] public void EveryShotTravelsOverTheLine()
    {
        foreach (Ask a in System.Enum.GetValues(typeof(Ask))) foreach (int order in new[] { -1, 0, 1 }) { var w = Move6.From(new PlayerInput { Press = true, Ask = a }, order); Assert.AreEqual(a, w.Input.Ask); Assert.AreEqual(order, w.Order); Assert.AreEqual(a, w.Held.Input.Ask); Assert.AreEqual(0, w.Held.Order); }
    }
}
