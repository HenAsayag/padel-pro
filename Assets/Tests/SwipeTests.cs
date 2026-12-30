using NUnit.Framework;
using Padel;
using UnityEngine;

/// <summary>Playing by taps and swipes: the feet, the strokes and the range.</summary>
public class SwipeTests
{
    const float Dt = 1 / 60f;
    static SwipeTrace Swipe(Vector2 from, Vector2 to, float time, float bend = 0)
    {
        var g = new SwipeTrace(); var d = to - from; var side = new Vector2(-d.y, d.x) * bend; for (int i = 0; i <= 12; i++) { float u = i / 12f; g.Add(from + d * u + side * (4 * u * (1 - u)), time * u); } return g;
    }
    [Test] public void AFingerIsReadAsWhatItDid()
    {
        var t = new SwipeTrace(); t.Add(new Vector2(.5f, .3f), 0); t.Add(new Vector2(.51f, .305f), .1f); Assert.IsTrue(t.Tap); Assert.IsFalse(t.Read().Valid);
        var fast = Swipe(new Vector2(.8f, .2f), new Vector2(.8f, .6f), .12f).Read(); Assert.IsTrue(fast.Valid); Assert.AreEqual(Ask.Any, fast.Ask); Assert.Greater(fast.Power, .9f); Assert.Greater(fast.Depth, .8f);
        var slow = Swipe(new Vector2(.8f, .2f), new Vector2(.8f, .6f), .6f).Read(); Assert.AreEqual(Ask.Any, slow.Ask); Assert.Less(slow.Power, .15f); Assert.Greater(slow.Depth, .8f);
        var curved = Swipe(new Vector2(.8f, .2f), new Vector2(.8f, .55f), .25f, .25f).Read(); Assert.AreEqual(Ask.Lob, curved.Ask); Assert.Greater(curved.Curve, .2f); Assert.Less(Swipe(new Vector2(.8f, .2f), new Vector2(.8f, .55f), .25f, -.25f).Read().Curve, -.2f);
        Assert.AreEqual(Ask.Any, Swipe(new Vector2(.8f, .2f), new Vector2(.7f, .55f), .15f, .07f).Read().Ask, "the natural bend of a thumb is no lob");
        Assert.AreEqual(Ask.Drop, Swipe(new Vector2(.8f, .2f), new Vector2(.8f, .32f), .2f).Read().Ask); Assert.AreEqual(Ask.Any, Swipe(new Vector2(.8f, .2f), new Vector2(.8f, .34f), .05f).Read().Ask, "short and fast is a hard short ball"); Assert.IsTrue(Swipe(new Vector2(.8f, .6f), new Vector2(.8f, .3f), .2f).Read().Back);
        var rest = new SwipeTrace(); for (int i = 0; i < 30; i++) rest.Add(new Vector2(.8f, .2f + (i % 2) * .001f), i * Dt); for (int i = 1; i <= 8; i++) rest.Add(new Vector2(.8f, .2f + .05f * i), .5f + i * Dt); Assert.Greater(rest.Read().Power, .7f, "a finger that waited is not a slow swipe");
    }

    static PlayerInput Go(Athlete p, Vector3 at) => new PlayerInput { Guided = true, Go = true, Spot = MatchSim.SpotOf(p, at) };
    static readonly PlayerInput Calm = new PlayerInput { Guided = true };
    /// <summary>Plays until the first ball comes to the person, who only waits.</summary>
    static MatchSim Coming(int seed, bool solo = true)
    {
        var m = new MatchSim(0, seed, true, Drill.None, 1, solo); for (int k = 0; k < 60 * 120; k++) { bool serve = m.Phase == Phase.PreServe && m.Server == m.Players[0]; m.Feed(0, serve ? new PlayerInput { Guided = true, Stroke = true, Power = .4f } : Calm); m.Tick(Dt); if (m.Phase == Phase.Rally && m.HitTeam == 1 && m.Players[0].Plan.Valid) return m; } Assert.Fail("no ball"); return m;
    }

    [Test] public void ATapSendsThePlayerThereAtHisOwnSpeed()
    {
        var m = new MatchSim(0, 4, true, Drill.None, 1, true); var p = m.Players[0]; while (m.Phase != Phase.Rally || m.HitTeam != 0) { m.Feed(0, m.Phase == Phase.PreServe && m.Server == p ? new PlayerInput { Guided = true, Stroke = true, Power = .4f } : Calm); m.Tick(Dt); }
        for (int k = 0; k < 40; k++) { m.Feed(0, Calm); m.Tick(Dt); if (m.HitTeam != 0) break; } if (m.HitTeam != 0 || m.Phase != Phase.Rally) Assert.Inconclusive();
        var start = p.Pos; m.Feed(0, Calm); m.Tick(Dt); Assert.Less((p.Pos - start).magnitude, MatchSim.Stroll * Dt + .001f, "without a tap the player only walks");
        var goal = p.Pos + new Vector3(-1.5f, 0, .8f); m.Feed(0, Go(p, goal)); float far = (goal - p.Pos).magnitude, t = 0, top = 0; while (p.HasGoal || t == 0) { m.Tick(Dt); m.Feed(0, Calm); t += Dt; top = Mathf.Max(top, p.Velocity.magnitude); if (t > 2 || m.HitTeam != 0 || m.Phase != Phase.Rally) break; }
        Assert.LessOrEqual(top, MatchSim.GuidedRun + .01f); if (m.HitTeam == 0 && m.Phase == Phase.Rally) { Assert.Less((p.Pos - goal).magnitude, .25f); Assert.Greater(t, far / MatchSim.GuidedRun); }
    }
    [Test] public void ThePlayerRunsToTheBallButNeverSwingsAlone()
    {
        int near = 0, all = 0; for (int seed = 1; seed <= 20; seed++) { var m = Coming(seed); var p = m.Players[0]; float best = 9; int hits = m.RallyHits; while (m.Phase == Phase.Rally) { m.Feed(0, Calm); m.Tick(Dt); if (p.Plan.Valid) best = Mathf.Min(best, (p.Pos - p.Plan.Stand).magnitude); Assert.AreEqual(Swing.None, p.Swing); } Assert.AreEqual(hits, m.RallyHits); all++; if (best < .3f) near++; }
        Assert.Greater(near, all * .7f, $"{near} of {all}");
    }

    /// <summary>Somebody who swipes every ball and taps back to the middle.</summary>
    class Thumb
    {
        int ball = -1, tapped = -1; readonly System.Random r = new System.Random(7); public System.Func<MatchSim, Athlete, PlayerInput> Stroke; public bool Recover = true; float wait;
        public PlayerInput Next(MatchSim m, Athlete p, float dt)
        {
            var i = Calm; if (m.Phase != Phase.Rally) ball = tapped = -1; if (m.Phase == Phase.PreServe && m.Server == p) { if ((wait += dt) > .3f) { i.Stroke = true; i.Power = .5f; i.Aim = new Vector2(0, .2f); wait = -2; } return i; } if (m.Phase != Phase.Rally) return i;
            if (m.HitTeam == p.Team) { if (Recover && tapped != m.RallyHits && p.Swing == Swing.None) { tapped = m.RallyHits; i.Go = true; i.Spot = MatchSim.SpotOf(p, new Vector3(p.Side * (m.Solo ? 0 : 2.1f), 0, -p.Forward * 7)); } return i; }
            if (p.Plan.Valid && ball != m.RallyHits && p.Plan.Time - m.Time < .75f) { ball = m.RallyHits; if (Stroke != null) { var q = Stroke(m, p); q.Guided = q.Stroke = true; return q; } i.Stroke = true; i.Power = .35f + .35f * (float)r.NextDouble(); i.Aim = new Vector2((float)r.NextDouble() * 1.4f - .7f, .1f + .5f * (float)r.NextDouble()); i.Ask = m.NetTaken(p.Team) && r.Next(2) == 0 ? Ask.Lob : Ask.Any; i.Curve = i.Ask == Ask.Lob ? .3f : 0; }
            return i;
        }
    }
    struct Tale { public int Chances, Hits, In, Lost; public float Range; public string Why; }
    static Tale Watch(bool solo, float forgive, int seeds, System.Func<MatchSim, Athlete, PlayerInput> stroke = null, bool recover = true, float skill = .5f)
    {
        var t = new Tale(); var why = new System.Collections.Generic.Dictionary<string, int>();
        for (int seed = 1; seed <= seeds; seed++)
        {
            var m = new MatchSim(0, seed, true, Drill.None, 1, solo) { Forgive = forgive, Difficulty = skill }; var p = m.Players[0]; var hand = new Thumb { Stroke = stroke, Recover = recover }; bool chance = false, flying = false; float range = 0;
            m.OnHit += (h, s) => { if (h == p && m.RallyHits > 1) { t.Hits++; t.Range += range; flying = true; } if (h.Team == 1) { if (flying) t.In++; flying = false; } chance = false; };
            m.OnPoint += (team, r, g) => { if (team == 1) t.Lost++; if (chance) t.Chances++; if (flying) { if (team == 0) t.In++; else { string k = m.LastShot + " " + r; why[k] = why.TryGetValue(k, out int n) ? n + 1 : 1; } } flying = chance = false; };
            for (int k = 0; k < 60 * 400 && m.Phase != Phase.MatchOver; k++) { m.Feed(0, hand.Next(m, p, Dt)); m.Tick(Dt); if (m.Phase == Phase.Rally && m.HitTeam == 1 && p.Plan.Valid && p.Plan.Reachable) { chance = true; if (p.Sized) range = p.Range; } }
        }
        foreach (var k in why) t.Why += k.Key + " " + k.Value + ", "; return t;
    }
    [TestCase(true, .85f)] [TestCase(true, .4f)] [TestCase(false, .85f)] [TestCase(false, .55f)] public void SwipesKeepARallyGoing(bool solo, float forgive)
    {
        var t = Watch(solo, forgive, 6); Debug.Log($"PADEL swipe solo {solo} forgive {forgive}: hits {t.Hits}, missed {t.Chances}, in {t.In}, range {t.Range / t.Hits:F2}; {t.Why}"); Assert.Greater(t.Hits, 30); Assert.Greater(t.Hits / (float)(t.Hits + t.Chances), .85f); Assert.Greater(t.In / (float)t.Hits, forgive > .5f ? .85f : .78f);
    }

    /// <summary>The first bounce and the pace of many equal swipes.</summary>
    static (Vector3 mean, float spread, float kmh, float bad) Many(Vector2 aim, float power, Ask ask, float curve, float range)
    {
        Vector3 sum = default; float sq = 0, v = 0; int n = 0, bad = 0; var list = new System.Collections.Generic.List<Vector3>();
        for (int seed = 1; seed <= 40; seed++)
        {
            var m = Coming(seed); var p = m.Players[0]; bool struck = false; m.OnHit += (h, s) => { if (h == p) { struck = true; v += m.LastKmh; } }; m.Feed(0, new PlayerInput { Guided = true, Stroke = true, Aim = aim, Power = power, Ask = ask, Curve = curve });
            while (m.Phase == Phase.Rally && !struck) { if (range >= 0) p.Range = range; m.Tick(1 / 240f); m.Feed(0, Calm); } if (!struck) continue; if (range >= 0 && Mathf.Abs(p.Range - range) > .01f) continue; if (m.Landing.z < .5f || Mathf.Abs(m.Landing.x) > 4.9f || m.Landing.z > 9.9f) { bad++; continue; } list.Add(m.Landing); sum += m.Landing; n++;
        }
        Assert.Greater(n, 10); sum /= n; foreach (var l in list) sq += (l - sum).sqrMagnitude; return (sum, Mathf.Sqrt(sq / n), v / (n + bad), bad / (float)(n + bad));
    }
    [Test] public void TheSwipeChoosesSideDepthAndPace()
    {
        var left = Many(new Vector2(-.9f, 0), .5f, Ask.Any, 0, -1); var right = Many(new Vector2(.9f, 0), .5f, Ask.Any, 0, -1); Assert.Less(left.mean.x, -2); Assert.Greater(right.mean.x, 2);
        var shorter = Many(new Vector2(0, -.4f), .5f, Ask.Any, 0, -1); var deep = Many(new Vector2(0, .8f), .5f, Ask.Any, 0, -1); Assert.Greater(deep.mean.z, shorter.mean.z + 2);
        var soft = Many(new Vector2(0, .4f), .1f, Ask.Any, 0, -1); var hard = Many(new Vector2(0, .4f), .8f, Ask.Any, 0, -1); Assert.Greater(hard.kmh, soft.kmh + 8);
        var lob = Many(new Vector2(.3f, .3f), .5f, Ask.Lob, .3f, -1); Assert.Less(lob.bad, .15f); Debug.Log($"PADEL places: left {left}, right {right}, short {shorter}, deep {deep}, soft {soft}, hard {hard}, lob {lob}");
    }
    [Test] public void AWideRangeIsStrongerAndMoreExact()
    {
        float Far(float range) { var m = Coming(3); var p = m.Players[0]; p.Range = range; p.Sized = true; return Mathf.Abs(m.Place(p, Shot.Drive, new Vector2(1, 0)).x); } Assert.Greater(Far(1), Far(0) + 1.2f);
        Assert.Greater(MatchSim.Control(1), .99f); Assert.Less(MatchSim.Control(0), .5f); Assert.Greater(MatchSim.Radius(1, false), MatchSim.Radius(0, false) + .8f);
        // the same hard swipe, set early and while running
        float Off(float range) { var m = Coming(3); var p = m.Players[0]; p.Range = range; p.Sized = p.Guided = true; p.Power = .95f; return m.Spread(p); } Assert.Greater(Off(.2f), Off(1) * 3);
    }
    [Test] public void WaitingInTheRightPlacePays()
    {
        var good = Watch(true, .7f, 30); var lazy = Watch(true, .7f, 30, null, false);      // many matches: a few of them say little float a = good.Hits / (float)good.Lost, b = lazy.Hits / (float)lazy.Lost; Debug.Log($"PADEL range recovering {a:F2} balls for each point lost, staying {b:F2}"); Assert.Greater(a, b * 1.1f);
    }
    [Test] public void GesturesFitIntoSixBytes()
    {
        var s = Move6.From(new PlayerInput { Guided = true, Stroke = true, Ask = Ask.Lob, Aim = new Vector2(.5f, -.25f), Power = .75f, Curve = -.3f }, 1); var q = s.Input; Assert.IsTrue(q.Guided && q.Stroke && !q.Go); Assert.AreEqual(Ask.Lob, q.Ask); Assert.AreEqual(.75f, q.Power, .01f); Assert.AreEqual(-.3f, q.Curve, .01f); Assert.AreEqual(.5f, q.Aim.x, .01f); Assert.AreEqual(1, s.Order); Assert.AreEqual(Vector2.zero, q.Move);
        var g = Move6.From(new PlayerInput { Guided = true, Go = true, Spot = new Vector2(-.4f, .6f) }, 0); q = g.Input; Assert.IsTrue(q.Go && !q.Stroke); Assert.AreEqual(-.4f, q.Spot.x, .01f); Assert.IsTrue(g.Presses && !g.Held.Presses); Assert.IsTrue(g.Held.Input.Guided);
        Assert.IsTrue(g.With(s).Input.Stroke); Assert.IsTrue(s.With(g).Input.Stroke); Assert.AreEqual(.75f, s.With(g).Input.Power, .01f); Assert.IsTrue(g.Held.With(g).Input.Go);
        var old = Move6.From(new PlayerInput { Move = new Vector2(1, 0), Press = true, Ask = Ask.Smash }, -1).Input; Assert.IsFalse(old.Guided || old.Go || old.Stroke); Assert.AreEqual(1, old.Move.x, .01f);
    }
    static byte[] Bytes(MatchSim m) { var w = new Wire().Write(); m.Sync(w); Assert.IsFalse(w.Bad); var b = new byte[w.N]; System.Buffer.BlockCopy(w.B, 0, b, 0, w.N); return b; }
    [TestCase(false, false)] [TestCase(true, false)] [TestCase(false, true)] [TestCase(true, true)] public void RestoredMatchGoesOnTheSame(bool solo, bool coached)
    {
        MatchSim New(uint luck) { var m = new MatchSim(0, 1, true, Drill.None, 1, solo) { Even = true, Luck = luck }; m.Players[2].Human = true; m.Coached[0] = m.Coached[1] = coached; return m; }
        var a = New(77); var twin = New(5); Thumb h = new Thumb(), g = new Thumb(); int check = 0, tried = 0;
        for (int k = 0; k < 120 * 90 && a.Phase != Phase.MatchOver; k++)
        {
            var x = Move6.From(h.Next(a, a.Players[0], 1 / 120f), 0); var y = Move6.From(g.Next(a, a.Players[2], 1 / 120f), 0); a.Apply(0, x); a.Apply(2, y); a.Step();
            if (check > 0) { twin.Apply(0, x); twin.Apply(2, y); twin.Step(); if (--check == 0) { tried++; CollectionAssert.AreEqual(Bytes(a), Bytes(twin), "after " + a.Time + " s"); } } else { var s = Bytes(a); Assert.Less(s.Length, 900); twin.Sync(new Wire().Read(s, 0, s.Length)); check = 61; }
        }
        Assert.Greater(tried, 60); Assert.Greater(a.LongestRally, 3);
    }
    [TestCase(true, false)] [TestCase(false, true)] public void TwoComputersPlayWithSwipes(bool solo, bool coached)
    {
        Duel h = new Duel(true, true, 99, true, 1, .5f, .9f, 1.1f, solo, coached), g = new Duel(false, true, 1, true, 1, .5f, .9f, 1.1f, solo, coached); var line = new System.Collections.Generic.List<(int at, Duel to, byte[] b)>(); int now = 0; void Join(Duel from, Duel to) => from.Send = w => { var b = new byte[w.N]; System.Buffer.BlockCopy(w.B, 0, b, 0, w.N); line.Add((now + 4, to, b)); }; Join(h, g); Join(g, h);
        string p = "", q = ""; h.Show.OnPoint += (t, why, game) => p += t; g.Show.OnPoint += (t, why, game) => q += g.Turned ? 1 - t : t; int mine = 0, theirs = 0; h.Show.OnHit += (a, s) => { if (a.Index == 0) mine++; else theirs++; }; Thumb x = new Thumb(), y = new Thumb(); h.Ready = g.Ready = true;
        for (; now < 60 * 120; now++) { for (int i = 0; i < line.Count; i++) if (line[i].at <= now) { var e = line[i]; line.RemoveAt(i--); e.to.Receive(e.b, 0, e.b.Length); } h.Input(x.Next(h.Show, h.Me, Dt), 0); h.Advance(Dt); g.Input(y.Next(g.Show, g.Me, Dt), 0); g.Advance(Dt); }
        Assert.Greater(p.Length, 2); int n = Mathf.Min(p.Length, q.Length); Assert.AreEqual(p.Substring(0, n), q.Substring(0, n)); Assert.Greater(mine, 10); Assert.Greater(theirs, 10);
    }
}
