using UnityEngine;

namespace Padel
{
    /// <summary>The match as a value that can be sent, restored and looked at from the other side. Used by the game over the internet.</summary>
    public partial class MatchSim
    {
        /// <summary>Steps of 1/120 s since the start.</summary>
        public int Frame => tick; public int Flight => flight; public bool GameEnded => gameEnded;
        /// <summary>Both pairs have a person, so the computer players on both sides are equally good.</summary>
        public bool Even;
        /// <summary>Chance as a plain number, so that it can be sent along. 0: the usual generator, which only one computer knows.</summary>
        public uint Luck;
        public int PointsDone { get; private set; } public int Faults { get; private set; } public int Lets { get; private set; } public int Misses { get; private set; } public int MissBy { get; private set; }
        float NextLuck() { uint x = Luck; x ^= x << 13; x ^= x >> 17; x ^= x << 5; Luck = x; return (x >> 8) * (1f / 16777216f); }

        /// <summary>The controls of one person for the coming step.</summary>
        public void Apply(int player, Move6 m) { var p = Players[player]; if (m.Order != 0) order[p.Team] = m.Order; Feed(player, m.Input); }
        public void Step() { ballPrev = Ball.Pos; foreach (var p in Players) { p.prevPos = p.Pos; p.prevYaw = p.Yaw; } StepOnce(Tick120); }
        /// <summary>Positions for drawing, u of the way from the step before to the last one.</summary>
        public void Look(float u)
        {
            BallView = (Ball.Pos - ballPrev).sqrMagnitude > 1f ? Ball.Pos : Vector3.Lerp(ballPrev, Ball.Pos, u); foreach (var p in Players) { p.ViewPos = Vector3.Lerp(p.prevPos, p.Pos, u); p.ViewYaw = Mathf.LerpAngle(p.prevYaw, p.Yaw, u); }
        }

        /// <summary>Moves only the drawn ball, to hide a correction.</summary>
        internal void Shift(Vector3 by) => BallView += by;

        // ------------------------------------------------------------------ writing and restoring
        static void Pair(Wire w, int[] a) { w.Short(ref a[0]); w.Short(ref a[1]); }
        static void Flags(Wire w, ref bool a, ref bool b, ref bool c, ref bool d, ref bool e, ref bool f, ref bool g, ref bool h)
        {
            int v = (a ? 1 : 0) | (b ? 2 : 0) | (c ? 4 : 0) | (d ? 8 : 0) | (e ? 16 : 0) | (f ? 32 : 0) | (g ? 64 : 0) | (h ? 128 : 0); w.Byte(ref v);
            a = (v & 1) != 0; b = (v & 2) != 0; c = (v & 4) != 0; d = (v & 8) != 0; e = (v & 16) != 0; f = (v & 32) != 0; g = (v & 64) != 0; h = (v & 128) != 0;
        }
        static void SyncBall(Wire w, ref BallSim b) { w.Vec(ref b.Pos); w.Vec(ref b.Vel); w.Vec(ref b.Spin); w.Bool(ref b.Outside); }

        /// <summary>Everything the next step depends on. Whatever is added to the match has to be added here as well; the test "RestoredMatchGoesOnTheSame" finds what is missing.</summary>
        public void Sync(Wire w)
        {
            w.Int(ref tick); w.UInt(ref Luck); { float t = Time; w.Float(ref t); Time = t; } int ph = (int)Phase; w.Small(ref ph, 5); Phase = (Phase)ph; w.Float(ref phaseTime); w.Float(ref replan); w.Float(ref servePower); w.Float(ref hitAt);
            bool held = BallHeld, second = SecondServe, right = serveSide > 0, no = false; Flags(w, ref held, ref second, ref right, ref gameEnded, ref serveFlight, ref netTouched, ref cord, ref ownGlass); BallHeld = held; SecondServe = second; serveSide = right ? 1 : -1;
            Flags(w, ref wasOut, ref attack[0], ref attack[1], ref fly, ref no, ref no, ref no, ref no); w.Short(ref flight); w.Small(ref hitTeam, 2); w.Byte(ref bounces);
            int g = guard + 1; w.Small(ref g, 5); guard = g - 1; for (int i = 0; i < 2; i++) { int o = order[i] + 1; w.Small(ref o, 3); order[i] = o - 1; w.Float(ref fed[i]); w.Flat(ref lastTarget[i]); var h = habits[i]; w.Float(ref h.side); w.Float(ref h.depth); w.Float(ref h.swap); w.Float(ref h.weight); int l = h.last + 1; w.Small(ref l, 3); h.last = l - 1; }
            int sv = Server.Index, lh = LastHitter == null ? 4 : LastHitter.Index; w.Small(ref sv, 4); w.Small(ref lh, 5); Server = Players[sv]; LastHitter = lh == 4 ? null : Players[lh];
            int lp = LastPointTeam + 1, lr = (int)LastReason, ls = (int)LastShot, lm = (int)LastMiss, mb = MissBy; w.Small(ref lp, 3); w.Small(ref lr, 9); w.Small(ref ls, 13); w.Small(ref lm, 6); w.Small(ref mb, 4); LastPointTeam = lp - 1; LastReason = (PointReason)lr; LastShot = (Shot)ls; LastMiss = (Miss)lm; MissBy = mb;
            int a = PointsDone, b = Faults, c = Lets, d = Misses, e = RallyHits, f = LongestRally, s = Saves; w.Short(ref a); w.Short(ref b); w.Short(ref c); w.Short(ref d); w.Short(ref e); w.Short(ref f); w.Short(ref s); PointsDone = a; Faults = b; Lets = c; Misses = d; RallyHits = e; LongestRally = f; Saves = s;
            float k1 = LastKmh, k2 = FastestKmh, k3 = LongestReach; w.Float(ref k1); w.Float(ref k2); w.Float(ref k3); LastKmh = k1; FastestKmh = k2; LongestReach = k3; Pair(w, Winners); Pair(w, Errors); Pair(w, AtNet); Score.Sync(w);
            foreach (var p in Players) Sync(w, p);
            var land = Landing; w.Vec(ref land); SyncBall(w, ref Ball);
            if (fly) { var was = from; float wasT = fromT; int wasN = fromN; SyncBall(w, ref from); w.Float(ref fromT); w.Byte(ref fromN); if (w.Reading && (path.Count == 0 || was.Pos != from.Pos || was.Vel != from.Vel || wasT != fromT || wasN != fromN)) Foresee(); } else if (w.Reading) path.Clear();
            Landing = land;
        }
        void Sync(Wire w, Athlete p)
        {
            bool side = p.Side > 0, valid = p.Plan.Valid; Flags(w, ref p.Human, ref p.AutoMove, ref p.SwingHit, ref p.Running, ref p.Preparing, ref p.chance, ref p.asked, ref p.wrong); Flags(w, ref p.yours, ref p.Sprinting, ref p.Full, ref side, ref valid, ref p.Plan.Reachable, ref p.Plan.Glass, ref p.Plan.Out); p.Side = side ? 1 : -1;
            w.Flat(ref p.Pos); w.Flat(ref p.Velocity); w.Float(ref p.Yaw); w.Float(ref p.turn); w.Float(ref p.SwingTime); w.Float(ref p.rate); w.Float(ref p.wait); w.Float(ref p.Prep);
            int sw = (int)p.Swing, ps = (int)p.PrepSwing, st = (int)p.shot, ask = (int)p.Ask; w.Small(ref sw, 10); w.Small(ref ps, 10); w.Small(ref st, 13); w.Small(ref ask, 11); int back = (p.Turned ? 1 : 0) | (valid && p.Plan.Turned ? 2 : 0); w.Small(ref back, 4); p.Turned = (back & 1) != 0; p.Swing = (Swing)sw; p.PrepSwing = (Swing)ps; p.shot = (Shot)st; p.Ask = (Ask)ask;
            if (p.Human) { w.Float(ref p.Charge); w.Float(ref p.Over); w.Float(ref p.Pending); w.Float(ref p.Power); w.Vec(ref p.Aim); w.Flat(ref p.AimPoint); w.Float(ref p.Breath); bool no = false; Flags(w, ref p.Guided, ref p.HasGoal, ref p.Queued, ref p.Sized, ref p.Prime, ref no, ref no, ref no); if (p.Guided) { w.Flat(ref p.Goal); w.Flat(ref p.from); w.Float(ref p.Range); w.Float(ref p.Curve); w.Short(ref p.goalFlight); } }
            if (!valid) { if (w.Reading) p.Plan = default; return; }
            p.Plan.Valid = true; p.Plan.Turned = (back & 2) != 0; int q = (int)p.Plan.Swing; w.Small(ref q, 10); p.Plan.Swing = (Swing)q; w.Float(ref p.Plan.Time); w.Vec(ref p.Plan.Ball); w.Flat(ref p.Plan.Stand); w.Float(ref p.Plan.Cost); w.Short(ref p.Plan.Flight);
        }

        // ------------------------------------------------------------------ the same match from the other side of the net
        /// <summary>Copies another match into this one for drawing. map: which of its players stands here as number 0..3. turn: seen from the far end.</summary>
        public void Mirror(MatchSim o, int[] map, bool turn, Score sure)
        {
            Vector3 T(Vector3 v) => turn ? new Vector3(-v.x, v.y, -v.z) : v; int Here(Athlete a) => System.Array.IndexOf(map, a.Index); int Team(int t) => turn ? 1 - t : t; float s = turn ? -1 : 1;
            for (int i = 0; i < 4; i++)
            {
                Athlete a = o.Players[map[i]], b = Players[i]; b.Human = a.Human; b.AutoMove = a.AutoMove; b.Pos = T(a.Pos); b.ViewPos = T(a.ViewPos); b.Velocity = T(a.Velocity); b.Yaw = a.Yaw + (turn ? 180 : 0); b.ViewYaw = a.ViewYaw + (turn ? 180 : 0); b.Side = a.Side * s; b.Swing = a.Swing; b.SwingTime = a.SwingTime; b.SwingHit = a.SwingHit; b.Running = a.Running; b.Turned = a.Turned; b.turn = a.turn; b.rate = a.rate;
                b.Plan = a.Plan; b.Plan.Ball = T(a.Plan.Ball); b.Plan.Stand = T(a.Plan.Stand); b.Preparing = a.Preparing; b.Charge = a.Charge; b.Over = a.Over; b.Ask = a.Ask; b.Pending = a.Pending; b.Power = a.Power; b.Aim = a.Aim; b.Prep = a.Prep; b.PrepSwing = a.PrepSwing; b.AimPoint = T(a.AimPoint); b.Breath = a.Breath; b.Sprinting = a.Sprinting; b.shot = a.shot; b.Guided = a.Guided; b.HasGoal = a.HasGoal; b.Queued = a.Queued; b.Goal = T(a.Goal); b.Sized = a.Sized; b.Prime = a.Prime; b.Range = a.Range; b.Curve = a.Curve;
            }
            Phase = o.Phase; phaseTime = o.phaseTime; Time = o.Time; tick = o.tick; Ball = o.Ball; Ball.Pos = T(Ball.Pos); Ball.Vel = T(Ball.Vel); Ball.Spin = T(Ball.Spin); BallView = T(o.BallView); BallHeld = o.BallHeld; Server = Players[Here(o.Server)]; serveSide = o.serveSide * s; SecondServe = o.SecondServe; flight = o.flight; hitTeam = Team(o.hitTeam);
            LastPointTeam = o.LastPointTeam < 0 ? -1 : Team(o.LastPointTeam); LastReason = o.LastReason; RallyHits = o.RallyHits; Landing = T(o.Landing); LastShot = o.LastShot; LastHitter = o.LastHitter == null ? null : Players[Here(o.LastHitter)]; LastMiss = o.LastMiss; LastKmh = o.LastKmh; FastestKmh = o.FastestKmh; LongestRally = o.LongestRally; LongestReach = o.LongestReach; Saves = o.Saves; gameEnded = o.gameEnded;
            for (int t = 0; t < 2; t++) { Winners[t] = o.Winners[Team(t)]; Errors[t] = o.Errors[Team(t)]; AtNet[t] = o.AtNet[Team(t)]; } Score.Take(sure, turn);
        }
        /// <summary>Tells the listeners of this match what happened in the one it shows.</summary>
        public void Tell(BallEvent e, Vector3 at, float speed) => OnContact?.Invoke(e, at, speed);
        public void TellHit() { if (LastHitter != null) OnHit?.Invoke(LastHitter, LastShot); }
        public void TellPoint(int team, PointReason r, bool game) => OnPoint?.Invoke(team, r, game);
        public void TellMiss(int player, Miss m) => OnMiss?.Invoke(Players[player], m);
        public void TellFault() => OnFault?.Invoke(); public void TellLet() => OnLet?.Invoke();
    }
}
