namespace Padel
{
    /// <summary>Quick match: first to three (or as many as asked for) games with deuce and advantage. Full set: golden point, six games (two clear), tie-break at 6-6. A full match can be best of three sets.</summary>
    public class Score
    {
        public readonly int[] Points = new int[2], Games = new int[2];
        public readonly bool Quick;
        public readonly int SetsToWin; public readonly int[] Sets = new int[2]; public readonly System.Collections.Generic.List<(int a, int b)> Finished = new System.Collections.Generic.List<(int a, int b)>();
        public Score(bool quick = false, int setsToWin = 1, int games = 3) { Quick = quick; SetsToWin = setsToWin; this.games = games; }
        /// <summary>Games that win a quick match.</summary>
        readonly int games;
        public int GamesPlayed { get; private set; }
        public int Winner { get; private set; } = -1;
        public bool TieBreak => !Quick && Games[0] == 6 && Games[1] == 6;
        public int PointsInGame => Points[0] + Points[1];

        static readonly string[] Names = { "0", "15", "30", "40" };
        public string Text(int team) => TieBreak ? Points[team].ToString() : Quick && Points[team] > 3 && Points[team] > Points[1 - team] ? "AD" : Names[System.Math.Min(Points[team], 3)];
        public bool GoldenPoint => !Quick && !TieBreak && Points[0] == 3 && Points[1] == 3;
        public bool Deuce => Quick && Points[0] >= 3 && Points[0] == Points[1];

        bool GameWith(int team)
        {
            int a = Points[team] + 1, b = Points[1 - team];
            return TieBreak ? a >= 7 && a - b >= 2 : a >= 4 && (!Quick || a - b >= 2);
        }
        bool SetWith(int team) { int g = Games[team] + 1; return Quick ? g >= games : TieBreak || g >= 6 && g - Games[1 - team] >= 2; }
        /// <summary>Would the next point win the game or the match for this team?</summary>
        public bool GamePoint(int team) => Winner < 0 && GameWith(team);
        public bool SetPoint(int team) => GamePoint(team) && SetWith(team);
        public bool MatchPoint(int team) => SetPoint(team) && Sets[team] + 1 >= SetsToWin;
        /// <summary>Players change ends after the first, third, fifth... game of a set, and after every six points of a tie-break.</summary>
        public bool ChangeEnds { get; private set; }

        internal void Sync(Wire w)
        {
            for (int t = 0; t < 2; t++) { w.Byte(ref Points[t]); w.Byte(ref Games[t]); w.Byte(ref Sets[t]); } int n = Finished.Count, played = GamesPlayed, winner = Winner + 1, ends = ChangeEnds ? 1 : 0; w.Small(ref n, 6); w.Byte(ref played); w.Small(ref winner, 3); w.Byte(ref ends);
            GamesPlayed = played; Winner = winner - 1; ChangeEnds = ends != 0; if (w.Reading) while (Finished.Count > n) Finished.RemoveAt(Finished.Count - 1); for (int i = 0; i < n; i++) { var (a, b) = i < Finished.Count ? Finished[i] : (0, 0); w.Byte(ref a); w.Byte(ref b); if (i < Finished.Count) Finished[i] = (a, b); else Finished.Add((a, b)); }
        }
        /// <summary>Copies another score; swap: seen by the other pair.</summary>
        internal void Take(Score o, bool swap)
        {
            for (int t = 0; t < 2; t++) { int k = swap ? 1 - t : t; Points[t] = o.Points[k]; Games[t] = o.Games[k]; Sets[t] = o.Sets[k]; } GamesPlayed = o.GamesPlayed; Winner = o.Winner < 0 || !swap ? o.Winner : 1 - o.Winner; ChangeEnds = o.ChangeEnds;
            Finished.Clear(); foreach (var (a, b) in o.Finished) Finished.Add(swap ? (b, a) : (a, b));
        }

        /// <summary>Returns true when the point also ended the game.</summary>
        public bool Win(int team)
        {
            if (Winner >= 0) return false;
            bool game = GameWith(team), set = game && SetWith(team); ChangeEnds = false; Points[team]++;
            if (!game) { ChangeEnds = TieBreak && PointsInGame % 6 == 0; return false; }
            Games[team]++; GamesPlayed++; Points[0] = Points[1] = 0; ChangeEnds = (Games[0] + Games[1]) % 2 == 1;
            if (set) { Sets[team]++; Finished.Add((Games[0], Games[1])); if (Sets[team] >= SetsToWin) { Winner = team; ChangeEnds = false; } else Games[0] = Games[1] = 0; }
            return true;
        }
    }
}
