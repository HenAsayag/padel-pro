using UnityEngine;

namespace Padel
{
    /// <summary>Keeps the last seconds of play and returns them in slow motion.</summary>
    public class Replay
    {
        public class Frame { public float t; public Vector3 ball; public Athlete[] players = { new Athlete(), new Athlete(), new Athlete(), new Athlete() }; }
        const int Size = 600; readonly Frame[] ring = new Frame[Size]; readonly Frame mix = new Frame(); int head, count, at; float clock, start, end, hit;
        public bool Playing { get; private set; } public bool Fresh { get; private set; } public int Hero { get; private set; }
        public float Rate => clock > hit - .35f && clock < hit + .5f ? .22f : .55f;

        public void Clear() { count = 0; Playing = false; }
        public void Record(MatchSim s, Vector3 held)
        {
            var f = ring[head] ??= new Frame(); head = (head + 1) % Size; count = Mathf.Min(count + 1, Size); f.t = s.Time; f.ball = s.BallHeld ? held : s.BallView;
            for (int i = 0; i < 4; i++) Copy(s.Players[i], f.players[i]);
            if (s.LastHitter != null && s.LastHitter != last.a | s.RallyHits != last.n) { last = (s.LastHitter, s.RallyHits); if (s.RallyHits > 0) { hit = s.Time; Hero = s.LastHitter.Index; } }
        }
        (Athlete a, int n) last;
        static void Copy(Athlete a, Athlete b) { b.Index = a.Index; b.Team = a.Team; b.Pos = a.Pos; b.Velocity = a.Velocity; b.Yaw = a.Yaw; b.Swing = a.Swing; b.SwingTime = a.SwingTime; b.SwingHit = a.SwingHit; b.Plan = a.Plan; b.Running = a.Running; b.ViewPos = a.ViewPos; b.ViewYaw = a.ViewYaw; b.Prep = a.Prep; b.PrepSwing = a.PrepSwing; }
        Frame At(int i) => ring[(head - count + i + Size * 2) % Size];

        public void Begin()
        {
            if (count < 30) return; start = Mathf.Max(At(0).t, hit - 1.0f); end = Mathf.Min(At(count - 1).t, hit + 1.7f); if (end - start < .5f) return;
            clock = start; at = 0; Playing = Fresh = true;
        }
        public void Stop() { Playing = false; }
        public bool Step(float dt, out Frame f)
        {
            f = mix; if (!Fresh || clock > start) Fresh = false; if (clock == start) Fresh = true; clock += dt * Rate; if (clock >= end) { Playing = false; return false; }
            while (at < count - 2 && At(at + 1).t < clock) at++;
            Frame a = At(at), b = At(at + 1); float u = Mathf.Clamp01(Mathf.InverseLerp(a.t, b.t, clock)); mix.t = clock; mix.ball = Vector3.Lerp(a.ball, b.ball, u);
            for (int i = 0; i < 4; i++) { Copy(b.players[i], mix.players[i]); var p = mix.players[i]; p.Pos = p.ViewPos = Vector3.Lerp(a.players[i].ViewPos, b.players[i].ViewPos, u); p.Yaw = p.ViewYaw = Mathf.LerpAngle(a.players[i].ViewYaw, b.players[i].ViewYaw, u); p.Prep = Mathf.Lerp(a.players[i].Prep, b.players[i].Prep, u); if (a.players[i].Swing == b.players[i].Swing) p.SwingTime = Mathf.Lerp(a.players[i].SwingTime, b.players[i].SwingTime, u); }
            return true;
        }
    }
}
