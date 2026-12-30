using System;
using UnityEngine;

namespace Padel
{
    /// <summary>One match played on two computers. The host's match is the real one. The guest plays the same match a moment ahead, so that its own
    /// controls answer at once; every packet from the host replaces its state, and the steps since then are played again with the guest's own presses.
    /// Knows nothing about sockets, screens or clocks, so it can be tested with an invented network.</summary>
    public class Duel
    {
        const int Ring = 256, Mask = Ring - 1, Most = 110;      // Most: how many steps the guest may be ahead of the last word of the host
        public readonly bool Host, Turned; public readonly int Mine, Theirs; readonly int[] map;
        /// <summary>Core: the match itself, equal on both computers. Show: the same match with the own pair at the near end and the own player as number 0.</summary>
        public readonly MatchSim Core, Show; public Athlete Me => Show.Players[0];
        /// <summary>Speed of play, chosen by the host.</summary>
        public float Rate = 1; public byte Id;
        /// <summary>Gives a finished packet to the connection.</summary>
        public Action<Wire> Send;

        // what the other side said last
        public bool OtherReady { get; private set; } public bool OtherPaused { get; private set; } public bool Running { get; private set; }
        /// <summary>Set by the game every frame: shown and able to play; menu open; seconds since anything was heard.</summary>
        public bool Ready, Paused; public float Silence;

        readonly Wire output = new Wire(), held = new Wire(), good = new Wire(); readonly Move6[] mine = new Move6[Ring], theirs = new Move6[Ring]; readonly int[] theirsAt = new int[Ring];
        Move6 now, edges, last, late; int newest, sent, seq, seen, ahead; float progress, quiet; bool fresh, any;
        // guest
        readonly Score sure; int points, faults, lets, misses, hitShown; bool again; int acked, jumpedAt = -1; float window, best = 1e9f, speed = 1; readonly Vector3[] off = new Vector3[4]; readonly float[] turnOff = new float[4]; Vector3 ballOff;
        /// <summary>For the test log: how far the guest's picture had to be corrected, how often it was, and how many steps were played again.</summary>
        public float WorstFix { get; private set; } public float SumFix { get; private set; } public int Fixes { get; private set; } public int Replayed { get; private set; } public int LatePresses { get; private set; } public int Slack { get; private set; } public int Lead => Host ? 0 : Core.Frame - ahead; public int Bytes { get; private set; }

        /// <summary>versus: the two people stand against each other, each with a computer partner; otherwise they are partners. solo: against each other without anybody else.</summary>
        public Duel(bool host, bool versus, uint luck, bool quick, int sets, float level, float forgive, float help, bool solo = false, bool coached = false)
        {
            versus |= solo; Host = host; int other = versus ? 2 : 1; Mine = host ? 0 : other; Theirs = host ? other : 0; Turned = !host && versus;
            MatchSim New() { var m = new MatchSim(0, 1, quick, Drill.None, sets, solo) { Even = versus, Difficulty = level, Forgive = forgive, TimingHelp = help, Luck = luck | 1 }; m.Players[other].Human = true; m.Coached[0] = m.Coached[1] = coached; return m; }
            Core = New(); Show = host ? Core : New(); map = host ? new[] { 0, 1, 2, 3 } : versus ? new[] { 2, 3, 0, 1 } : new[] { 1, 0, 2, 3 }; for (int i = 0; i < Ring; i++) theirsAt[i] = -1; sure = new Score(quick, sets);
            if (!host) { Core.OnContact += (e, p, v) => { if (!again) Show.Tell(e, Turned ? new Vector3(-p.x, p.y, -p.z) : p, v); }; hitShown = Core.Flight; Core.Look(1); Show.Mirror(Core, map, Turned, sure); }
        }

        /// <summary>The own controls of this frame. Presses wait for the next step, so none gets lost between two of them.</summary>
        public void Input(PlayerInput i, int order) { now = Move6.From(i, order); if (now.Presses) { edges = any ? now.Held.With(edges).With(now) : now; any = true; } }
        Move6 Take() { var m = now.Held; if (any) { m = m.With(edges); any = false; } edges = default; return m; }

        // ------------------------------------------------------------------ every frame
        public void Advance(float dt)
        {
            dt = Mathf.Min(dt, .1f); quiet += dt; if (Host) HostFrame(dt); else GuestFrame(dt);
        }

        void HostFrame(float dt)
        {
            Running = Ready && !Paused && (OtherReady && !OtherPaused && Silence < .8f || Core.Score.Winner >= 0);      // after the last point nobody is waited for
            if (!Running) { any = false; edges = default; }
            else
            {
                progress += dt * 120 * Rate;
                while (progress >= 1)
                {
                    progress--; int n = Core.Frame + 1; Move6 g; if (theirsAt[n & Mask] == n) { g = theirs[n & Mask]; last = g.Held; } else g = last; if (late.Presses) { g = g.With(late); late = default; LatePresses++; }
                    Core.Apply(Mine, last0 = Take()); Core.Apply(Theirs, g); Core.Step();
                }
                Core.Look(Mathf.Clamp01(progress));
            }
            if (Core.Frame - sent >= 3 || quiet > .1f) { sent = Core.Frame; quiet = 0; SendState(); }
        }
        Move6 last0;

        void SendState()
        {
            var w = output.Write(); int id = Id, f = (Ready ? 1 : 0) | (Paused ? 2 : 0) | (Running ? 4 : 0); w.Byte(ref id); w.Byte(ref f); seq++; w.Int(ref seq); w.Int(ref newest); last0.Held.Sync(w); Core.Sync(w); Bytes = w.N; if (w.Bad) throw new InvalidOperationException("the match does not fit into a packet"); Send?.Invoke(w);
        }

        /// <summary>A packet from the other side. Returns false for one that belongs to another match.</summary>
        public bool Receive(byte[] b, int start, int count)
        {
            if (Host) { held.Read(b, start, count); return Inputs(held); }
            if (count < 12 || b[start] != Id) return false; int q = b[start + 2] | b[start + 3] << 8 | b[start + 4] << 16 | b[start + 5] << 24; if (q <= seen) return true; seen = q; held.Read(b, start, count); fresh = !held.Bad; return true;
        }

        bool Inputs(Wire w)
        {
            int id = 0, f = 0, n = 0, count = 0; w.Byte(ref id); if (id != Id) return false; w.Byte(ref f); w.Int(ref n); w.Byte(ref count); if (w.Bad || n < 0 || n > Core.Frame + Ring) return true; if (n >= newest) { OtherReady = (f & 1) != 0; OtherPaused = (f & 2) != 0; }
            for (int k = n - count + 1; k <= n; k++)
            {
                Move6 m = default; m.Sync(w); if (w.Bad) return true; if (k <= newest) continue;
                if (k > Core.Frame) { theirs[k & Mask] = m; theirsAt[k & Mask] = k; } else { if (m.Presses) late = late.Presses ? late.With(m) : m; last = m.Held; }
            }
            newest = Mathf.Max(newest, n); return true;
        }

        // ------------------------------------------------------------------ guest
        void GuestFrame(float dt)
        {
            if (fresh) { fresh = false; Restore(); }
            bool go = Running && Ready && !Paused && Silence < .8f; Pace(dt);
            if (go)
            {
                progress += dt * 120 * Rate * speed; while (progress >= 1) { if (Core.Frame - ahead >= Most) { progress = .999f; break; } progress--; Own(Take()); }
            }
            else { any = false; edges = default; }
            Core.Look(Mathf.Clamp01(progress)); if (Core.Flight != hitShown) { bool hit = Core.Flight > hitShown && Core.RallyHits > 0 && !Core.BallHeld; hitShown = Core.Flight; struck |= hit; }
            Draw(dt); SendInputs();
        }
        bool struck;

        /// <summary>One more step ahead of the host.</summary>
        void Own(Move6 m) { int n = Core.Frame + 1; mine[n & Mask] = m; Core.Apply(Theirs, last); Core.Apply(Mine, m); Core.Step(); }

        /// <summary>Takes over the state of the host and plays the steps since then again.</summary>
        void Restore()
        {
            var w = held.Again(); int id = 0, f = 0, q = 0, got = 0; w.Byte(ref id); w.Byte(ref f); w.Int(ref q); w.Int(ref got); Move6 h = default; h.Sync(w); int was = Core.Frame; var eye = new Vector3[4]; var yaw = new float[4]; for (int i = 0; i < 4; i++) { eye[i] = Core.Players[i].ViewPos + off[i]; yaw[i] = Core.Players[i].ViewYaw + turnOff[i]; } var ball = Core.BallView + ballOff; bool rolled = !Core.BallHeld;
            Core.Sync(w); if (w.Bad) { if (good.N > 0) { Core.Sync(good.Again()); } return; } Keep(w);
            OtherReady = (f & 1) != 0; OtherPaused = (f & 2) != 0; Running = (f & 4) != 0; last = h; ahead = Core.Frame; acked = got; sure.Take(Core.Score, false); News();
            again = true; int to = Mathf.Min(Mathf.Max(was, ahead), ahead + Most); bool first = was < ahead || q == 1; for (int n = ahead + 1; n <= to; n++) { Replayed++; Core.Apply(Theirs, last); Core.Apply(Mine, mine[n & Mask]); Core.Step(); } again = false;
            // while the host waits, its clock stands still and so does the measurement
            if (Running) { int slack = got - ahead; if (got >= jumpedAt) { best = Mathf.Min(best, slack); Slack = slack; } }
            Core.Look(Mathf.Clamp01(progress)); if (first) { for (int i = 0; i < 4; i++) { off[i] = Vector3.zero; turnOff[i] = 0; } ballOff = Vector3.zero; return; }
            for (int i = 0; i < 4; i++) { var d = eye[i] - Core.Players[i].ViewPos; off[i] = d.sqrMagnitude > 4 ? Vector3.zero : d; turnOff[i] = Mathf.DeltaAngle(Core.Players[i].ViewYaw, yaw[i]); }
            var e = ball - Core.BallView; bool same = rolled && !Core.BallHeld && e.sqrMagnitude < 9; float size = same ? (e - ballOff).magnitude : 0; ballOff = same ? e : Vector3.zero; if (size > .02f) { Fixes++; SumFix += size; WorstFix = Mathf.Max(WorstFix, size); }
        }
        /// <summary>The last state that could be read, in case a broken packet comes in.</summary>
        void Keep(Wire w) { int from = 16; good.Read(w.B, from, w.N - from); }

        /// <summary>Points, faults and missed swings are announced only when the host has said so, never on a guess.</summary>
        void News()
        {
            if (Core.PointsDone != points) { points = Core.PointsDone; tellPoint = true; } if (Core.Faults != faults) { faults = Core.Faults; tellFault = true; } if (Core.Lets != lets) { lets = Core.Lets; tellLet = true; } if (Core.Misses != misses) { misses = Core.Misses; tellMiss = Array.IndexOf(map, Core.MissBy); why = Core.LastMiss; }
            pointTeam = Core.LastPointTeam; pointWhy = Core.LastReason; pointGame = Core.GameEnded;
        }
        bool tellPoint, tellFault, tellLet, pointGame; int tellMiss = -1, pointTeam; Miss why; PointReason pointWhy;

        /// <summary>Stays just far enough ahead that the host has every press before it needs it, whatever the connection does.</summary>
        void Pace(float dt)
        {
            window += dt; if (window < .5f) return; window = 0; if (best > 1e8f) return; float want = 2.5f, miss = want - Mathf.Min(best, 40); best = 1e9f;
            if (miss > 7 && Running) { int jump = Mathf.Min(Mathf.CeilToInt(miss), Most - (Core.Frame - ahead)); for (int i = 0; i < jump; i++) Own(now.Held); jumpedAt = Core.Frame; speed = 1; return; }
            speed = 1 + Mathf.Clamp(miss * .010f, -.05f, .05f);
        }

        void Draw(float dt)
        {
            float k = Mathf.Exp(-13 * dt); for (int i = 0; i < 4; i++) { off[i] *= k; turnOff[i] *= k; } ballOff *= Mathf.Exp(-20 * dt);
            for (int i = 0; i < 4; i++) { var p = Core.Players[i]; p.ViewPos += off[i]; p.ViewYaw += turnOff[i]; } Core.Shift(ballOff); Show.Mirror(Core, map, Turned, sure); Core.Shift(-ballOff); for (int i = 0; i < 4; i++) { var p = Core.Players[i]; p.ViewPos -= off[i]; p.ViewYaw -= turnOff[i]; }
            if (struck) { struck = false; Show.TellHit(); } if (tellFault) { tellFault = false; Show.TellFault(); } if (tellLet) { tellLet = false; Show.TellLet(); } if (tellMiss >= 0) { int m = tellMiss; tellMiss = -1; Show.TellMiss(m, why); }
            if (tellPoint) { tellPoint = false; Show.TellPoint(Turned ? 1 - pointTeam : pointTeam, pointWhy, pointGame); }
        }

        void SendInputs()
        {
            if (Core.Frame == sent && quiet < .1f && !flagsChanged) return; sent = Core.Frame; quiet = 0; was0 = (Ready, Paused); var w = output.Write(); int id = Id, f = (Ready && Silence < .8f ? 1 : 0) | (Paused ? 2 : 0), n = Core.Frame, count = Mathf.Clamp(n - Mathf.Max(acked, ahead - 1), 0, Most);
            w.Byte(ref id); w.Byte(ref f); w.Int(ref n); w.Byte(ref count); for (int k = n - count + 1; k <= n; k++) mine[k & Mask].Sync(w); Bytes = w.N; Send?.Invoke(w);
        }
        (bool, bool) was0; bool flagsChanged => was0 != (Ready, Paused);
    }
}
