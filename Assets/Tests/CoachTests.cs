using System.Linq; using NUnit.Framework; using Padel; using UnityEngine; using K = Study.Kind;

/// <summary>The coached manner of the computer players against the numbers of professional padel, and against the classic manner.
/// Professional numbers: Escudero-Tena et al. 2022 (2759 points, World Padel Tour 2021) for winners and errors; shares of volleys and overheads as cited in Escudero-Tena et al. 2021.</summary>
public class CoachTests
{
    static void Coached(MatchSim m) => m.Coached[0] = m.Coached[1] = true;
    static float Part(int[] a, params K[] k) => Study.Share(k.Sum(x => a[(int)x]), a.Skip(1).Sum());

    [TestCase(.55f)] [TestCase(.95f)] public void PairsPlayLikeProfessionals(float skill)
    {
        var r = Study.Many(24, skill, false, i => Coached); Debug.Log("PADEL coach " + r.Text());
        Assert.That(Part(r.Hits, K.Tray, K.Smash), Is.InRange(11, 25), "professionals: 12 to 18 of 100 strokes are overheads"); Assert.That(Part(r.Hits, K.Volley), Is.InRange(16, 29), "professionals: 20 to 25"); Assert.Greater(r.Hits[(int)K.Tray], r.Hits[(int)K.Smash] * .7f, "a tray is the usual answer to a lob");
        Assert.That(r.WinnerShare, Is.InRange(27, 52), "professionals: 44"); Assert.That(Part(r.Errors, K.Volley), Is.InRange(27, 53), "professionals: 37"); Assert.Less(Part(r.Errors, K.Tray, K.Smash), 26, "professionals: 13");
        Assert.Greater(Study.Share(r.NetPairWon, r.NetPair), 52, "the net is worth having"); Assert.Greater(Study.Share(r.NetEnd, r.Points), 50); Assert.Greater(Study.Share(r.LobsWonNet, r.Lobs), 45, "a lob is the way to the net");
        Assert.Less(Study.Share(r.Between, r.Seen), 9, "nobody waits in the middle of the court"); Assert.That(Study.Mid(r.Net), Is.InRange(2.3f, 3.5f)); Assert.That(Study.Mid(r.Back), Is.InRange(7.4f, 8.8f)); Assert.That(r.Side / r.Long, Is.InRange(3f, 5f)); Assert.That(r.Strokes / (float)r.Points, Is.InRange(6.5f, 15f));
    }
    [Test] public void NeitherMannerRunsAway()
    {
        foreach (bool solo in new[] { false, true }) { int won = 0, all = 0; for (int side = 0; side < 2; side++) { int t = side; var r = Study.Many(20, .55f, solo, i => m => m.Coached[t] = true); won += r.Won[t]; all += r.Points; } float share = Study.Share(won, all); Debug.Log($"PADEL coach against classic, {(solo ? "one" : "two")} a side: {share:F0}% of {all}"); Assert.That(share, Is.InRange(36, 62)); }
    }
    [Test] public void ClassicIsTheUsualAndHasMoreSmashes()
    {
        var m = new MatchSim(); Assert.IsFalse(m.Coached[0] || m.Coached[1]); var old = Study.Many(12, .55f, false); var now = Study.Many(12, .55f, false, i => Coached); Assert.Greater(Part(old.Hits, K.Smash), 2.5f * Part(now.Hits, K.Smash)); Assert.Greater(Study.Share(old.Between, old.Seen), 3 * Study.Share(now.Between, now.Seen));
    }
    [TestCase(.2f)] [TestCase(.9f)] public void OneOnOneEnds(float skill) { var r = Study.Many(6, skill, true, i => Coached); Assert.Greater(r.Points, 100); Assert.Less(r.Strokes / (float)r.Points, 16); }
}
