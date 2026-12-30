using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using Padel; using UnityEngine;

/// <summary>Measures matches between computer players the way padel is analysed in studies: how points end, with which strokes, from where, how fast, and where the players stand meanwhile.</summary>
public class Study
{
    public enum Kind { Serve, Direct, Wall, Lob, Volley, Tray, Smash } public const int Kinds = 7;
    public int Points, Strokes, Matches; public readonly int[] Hits = new int[Kinds], Winners = new int[Kinds], Errors = new int[Kinds], Won = new int[2];
    public int NetPair, NetPairWon, NetEnd, Lobs, LobsWonNet, Between, Seen, SplitPair, Smashes, SmashWon, SmashFar, SmashFarWon, Long; public float Gap, Side, Run, Clock;
    public readonly List<float>[] Kmh = Enumerable.Range(0, Kinds).Select(_ => new List<float>()).ToArray(); public readonly List<float> Net = new List<float>(), Back = new List<float>(), LobDepth = new List<float>(); public readonly List<int> Rally = new List<int>();
    static Kind Of(Shot s, bool glass, int n) => n == 1 ? Kind.Serve : s is Shot.Smash or Shot.Kick ? Kind.Smash : s == Shot.Bandeja ? Kind.Tray : s == Shot.Lob ? Kind.Lob : s == Shot.Volley ? Kind.Volley : glass || s is Shot.OwnGlass or Shot.Bajada or Shot.Save ? Kind.Wall : Kind.Direct;

    /// <summary>One short match. change: sets the match up, for example which pair plays in which manner.</summary>
    public static Study Match(int seed, float skill, bool solo, Action<MatchSim> change = null)
    {
        var r = new Study { Matches = 1 }; var m = new MatchSim(-1, seed, true, Drill.None, 1, solo) { Difficulty = skill, Even = true }; change?.Invoke(m);
        var glass = new bool[4]; var air = new bool[4]; var last = Kind.Serve; float at = 0; int lobBy = -1, step = solo ? 2 : 1, holds = -1; bool Up(int t) { for (int i = t * 2; i < t * 2 + 2; i += step) if (Mathf.Abs(m.Players[i].Pos.z) > 5f) return false; return true; }
        m.OnHit += (p, s) =>
        {
            if (lobBy >= 0 && p.Team != lobBy) { r.Lobs++; if (Up(lobBy)) r.LobsWonNet++; lobBy = -1; }
            last = Of(s, glass[p.Index], m.RallyHits); if (last == Kind.Direct && air[p.Index]) last = Kind.Volley; at = Mathf.Abs(p.Pos.z); r.Strokes++; r.Hits[(int)last]++; r.Kmh[(int)last].Add(m.LastKmh); if (last == Kind.Lob) { lobBy = p.Team; r.LobDepth.Add(Mathf.Abs(m.Landing.z)); }
            bool a = Up(0), b = Up(1); holds = a == b ? -1 : a ? 0 : 1; if (m.RallyHits < 3) return;
            for (int i = 0; i < 4; i += step) { var q = m.Players[i]; if (q == p) continue; float z = Mathf.Abs(q.Pos.z); r.Seen++; if (z > 4.6f && z < 6.4f) r.Between++; if (q.Team != p.Team) (z < 5f ? r.Net : r.Back).Add(z); }
            if (!solo) { var c = m.Players[(1 - p.Team) * 2]; var d = m.Players[(1 - p.Team) * 2 + 1]; float gap = Mathf.Abs(Mathf.Abs(c.Pos.z) - Mathf.Abs(d.Pos.z)); r.Gap += gap; r.Side += Vector3.Distance(c.Pos, d.Pos); if (gap > 2.5f) r.SplitPair++; r.Long++; }
        };
        m.OnPoint += (t, why, g) =>
        {
            r.Points++; r.Won[t]++; r.Rally.Add(m.RallyHits); lobBy = -1; if (m.LastHitter == null) return; bool good = m.LastHitter.Team == t; (good ? r.Winners : r.Errors)[(int)last]++; if (at < 5f && last != Kind.Serve) r.NetEnd++;
            if (last == Kind.Smash) { if (at > 4.5f) { r.SmashFar++; if (good) r.SmashFarWon++; } }
            if (holds >= 0) { r.NetPair++; if (holds == t) r.NetPairWon++; } holds = -1;
        };
        while (m.Phase != Phase.MatchOver && m.Time < 7200) { for (int i = 0; i < 4; i++) if (m.Players[i].Plan.Valid) { glass[i] = m.Players[i].Plan.Glass; air[i] = m.Players[i].Plan.Swing is Swing.VolleyF or Swing.VolleyB; } m.Tick(1 / 60f); if (m.Phase == Phase.Rally) { r.Clock += 1 / 60f; for (int i = 0; i < 4; i += step) r.Run += new Vector2(m.Players[i].Velocity.x, m.Players[i].Velocity.z).magnitude / 60f * step / 4; } }
        return r;
    }
    public static Study Many(int matches, float skill, bool solo, Func<int, Action<MatchSim>> change = null)
    {
        var all = new Study[matches]; Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = 6 }, i => all[i] = Match(i + 1, skill, solo, change?.Invoke(i))); var r = new Study(); foreach (var a in all) r.Add(a); return r;
    }
    void Add(Study a)
    {
        Points += a.Points; Strokes += a.Strokes; Matches += a.Matches; NetPair += a.NetPair; NetPairWon += a.NetPairWon; NetEnd += a.NetEnd; Lobs += a.Lobs; LobsWonNet += a.LobsWonNet; Between += a.Between; Seen += a.Seen; SplitPair += a.SplitPair; SmashFar += a.SmashFar; SmashFarWon += a.SmashFarWon; Long += a.Long; Gap += a.Gap; Side += a.Side; Run += a.Run; Clock += a.Clock;
        for (int i = 0; i < Kinds; i++) { Hits[i] += a.Hits[i]; Winners[i] += a.Winners[i]; Errors[i] += a.Errors[i]; Kmh[i].AddRange(a.Kmh[i]); } Won[0] += a.Won[0]; Won[1] += a.Won[1]; Net.AddRange(a.Net); Back.AddRange(a.Back); LobDepth.AddRange(a.LobDepth); Rally.AddRange(a.Rally);
    }
    public static float Mid(List<float> l) { if (l.Count == 0) return 0; var s = l.OrderBy(x => x).ToList(); return s[s.Count / 2]; }
    public static float Share(float a, float b) => 100f * a / Mathf.Max(1, b);
    public float WinnerShare => Share(Winners.Sum(), Points);
    string Row(int[] a, int from = 0) => string.Join(" ", Enumerable.Range(from, Kinds - from).Select(i => $"{((Kind)i).ToString().ToLower()} {Share(a[i], a.Skip(from).Sum()):F0}"));
    public string Text()
    {
        var r = Rally.OrderBy(x => x).ToList();
        return $"{Points} points, strokes {Strokes / (float)Points:F1} (middle {r[r.Count / 2]}, up to 3: {Share(r.Count(x => x <= 3), r.Count):F0}%, over 20: {Share(r.Count(x => x > 20), r.Count):F0}%) | winners {WinnerShare:F0}% | strokes: {Row(Hits)} | winners: {Row(Winners)} | errors: {Row(Errors)} | km/h {string.Join(" ", Kmh.Select((k, i) => $"{((Kind)i).ToString().ToLower()} {Mid(k):F0}"))} | pair alone at the net wins {Share(NetPairWon, NetPair):F0}% of {NetPair}, ends at the net {Share(NetEnd, Points):F0}% | lob wins the net {Share(LobsWonNet, Lobs):F0}%, depth {Mid(LobDepth):F1} | smash from far won {Share(SmashFarWon, SmashFar):F0}% of {SmashFar} | net {Mid(Net):F1} m, back {Mid(Back):F1} m, between {Share(Between, Seen):F0}%, apart {Side / Mathf.Max(1, Long):F1} m, one up one back {Share(SplitPair, Long):F0}% | run {Run / Clock:F2} m/s";
    }
}
