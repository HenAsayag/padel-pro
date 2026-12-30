using UnityEngine;

namespace Padel
{
    /// <summary>The second manner of the computer players: they move, choose and hit the way coaches teach padel and the way professional matches are measured.
    /// The first manner is untouched and stays available, per pair, so the two can be compared and can even play each other.</summary>
    public partial class MatchSim
    {
        /// <summary>Which pair plays in the coached manner. Like Difficulty it is part of the set-up: both sides of an online match need the same.</summary>
        public readonly bool[] Coached = new bool[2];
        /// <summary>The numbers of the coached manner. Metres from the net: Net and Home are the two places where a pair waits. SmashFrom: up to here a smash is worth it, further back a tray keeps the net.
        /// Bounce: a lob that comes down deeper than this may bounce and is played off the glass.</summary>
        public class Manual
        {
            public float Net = 2.87f, Home = 8.26f, Retreat = 6.17f, Shift = 0.39f;                                                                                       // places
            public float SmashFrom = 3.82f, SmashFar = 2.2f, SmashGain = 1.99f, Tray = 2.5f, Bounce = 6.99f, Air = 1.41f, OffWall = -0.28f;                                    // which ball
            public float Deep = 0.01f, Corner = 0.48f, Middle = 0.58f, Pass = 1.56f, Lob = -0.32f, Soft = 1.85f, Touch = 0.11f;                                                              // which shot
            public float SmashPace = 0.97f, SmashDrop = 0.11f, Drive = 1.01f, Finish = 0.09f, Calm = 0.2f, Vary = 0.05f, Short = 4.41f, Risk = 1.03f, VolleyRisk = 1.73f, React = 0.04f, Angle = 3.81f, Kick = 0.32f;       // how hard, how safe
            /// <summary>One against one there are no professional numbers; these give rallies and endings of about the same shape.</summary>
            public static Manual Alone() => new Manual { SmashFrom = 3.59f, SmashFar = 2.22f, Tray = 1.76f, Bounce = 6.8f, Air = 2.84f, OffWall = 0f, Deep = 0.18f, Corner = 0.67f, Pass = 1.19f, Lob = 0.62f, Soft = 1.71f, Touch = 0.06f, Drive = 1.14f, Finish = 0.16f, Calm = 0.27f, Short = 3.62f, Risk = 1.6f, Angle = 4.59f, Kick = 0.36f };
        }
        public Manual Coach { get => coach ??= Solo ? Manual.Alone() : new Manual(); set => coach = value; } Manual coach;

        /// <summary>Which ball to take: smash only near the net, otherwise a tray that keeps the net; a deep lob may bounce; a ball out of the air when standing at the net, never from the middle of the court.</summary>
        float Lesson(Athlete p, Swing k, Sample s, float net, float dist)
        {
            var c = Coach; if (k == Swing.Smash) return -c.SmashGain + Mathf.Max(0, net - c.SmashFrom) * c.SmashFar + Mathf.Max(0, dist - 1.2f) * .5f;
            if (k == Swing.Bandeja) return s.Glass ? -c.OffWall : s.Bounces == 0 ? net > c.Bounce ? 2.2f : -c.Tray : 0;
            return Volley(k) ? net < 4.6f ? -c.Air : .5f : 0;
        }

        /// <summary>What a place is worth beyond the open room: deep and towards the corners from the net; between two players at the net, or over them, from the back.</summary>
        float Teaching(Athlete p, Vector3 from, Shot s, Vector3 t, float press, int net)
        {
            var c = Coach; float deep = Mathf.InverseLerp(5.8f, 8.6f, Mathf.Abs(t.z)), wide = Mathf.InverseLerp(1.2f, 3.6f, Mathf.Abs(t.x)); bool back = Mathf.Abs(from.z) > 5.5f; int all = Solo ? 1 : 2;
            if (s is Shot.Volley or Shot.Bandeja or Shot.Bajada) return c.Deep * deep + c.Corner * wide;
            if (s == Shot.Lob) return net == all ? back ? c.Lob + press * .6f : -.6f : -.8f;
            if (s == Shot.Chiquita && net == 0 && Mathf.Abs(from.z) < 4.5f) return c.Touch + c.Corner * wide - press;      // both are far back: a short one from the net
            if (s == Shot.Chiquita) return net == all && back && press < .4f ? c.Soft : 0;
            if (s == Shot.Drive && net == 2) { float mid = 0; foreach (var o in Players) if (o.Team != p.Team) mid += o.Pos.x * .5f; return Mathf.Max(c.Middle * Mathf.Clamp01(1 - Mathf.Abs(t.x - mid)), c.Pass * wide * (1 - press)); }
            return s == Shot.Drive ? c.Deep * deep : 0;
        }

        /// <summary>How hard: full speed only from a good place, and a high easy ball at the net is finished. The further back a smash is played, and the more a player has to stretch, the calmer the stroke.</summary>
        float Force(Athlete p, Shot shot, float depth, float stretch)
        {
            var c = Coach; float f = shot is Shot.Smash or Shot.Kick ? c.SmashPace - c.SmashDrop * Mathf.InverseLerp(2.5f, 5.8f, depth) : shot is Shot.Lob or Shot.Drop or Shot.Chiquita ? 1 : c.Drive - c.Calm * stretch; if (shot == Shot.Volley && Ball.Pos.y > 1.05f && depth < 4f && stretch < .4f) f += c.Finish; return f * (1 + c.Vary * Gauss());
        }

        /// <summary>Not every lob is a good one: some come down short, and those are the ones that get smashed.</summary>
        float ShortBy() { float u = Rand(0, 1); return u * u * Coach.Short; }
        /// <summary>People need about a fifth of a second to read a stroke, and longer for a hard one from close by.</summary>
        float Reads(Athlete hitter, Shot s) => Coach.React * (s is Shot.Smash or Shot.Kick or Shot.Bajada ? 1.5f : s == Shot.Volley ? 1.2f : 1);
        /// <summary>A volley against a fast ball is the stroke that goes wrong most often.</summary>
        float Danger(Shot s) => Coach.Risk * (s == Shot.Volley ? Coach.VolleyRisk : 1);

        /// <summary>The pair goes forward together behind a deep lob, a low soft ball or a stroke out of the air, and stays back behind the service line after anything else.</summary>
        void March(Athlete p, Shot shot)
        {
            int t = p.Team, o = 1 - t; float land = Mathf.Abs(Landing.z), depth = Mathf.Abs(p.Pos.z);
            if (p.Swing == Swing.Serve) { attack[t] = !Solo; attack[o] = false; }
            else if (shot is Shot.Save or Shot.OwnGlass) attack[t] = land > 6.2f && !Solo;
            else if (shot == Shot.Lob) { attack[t] = land > 6.2f; if (attack[t]) attack[o] = false; }
            else if (Overhead(p.Swing) || Volley(p.Swing)) attack[t] = depth < 6.6f;
            else if (shot == Shot.Chiquita) attack[t] = depth < 8f;
            else if (depth < 4.8f) attack[t] = true;
            else { float far = 0; foreach (var q in Players) if (q.Team == o && !q.Away) far = Mathf.Max(far, Flat(q.Pos - Landing)); attack[t] = !attack[o] && land > 6.6f && depth < 7.6f && (!Solo || far > 3.2f); }
        }

        /// <summary>Where a player waits: the pair forms a line, the one on the side of the ball a little closer to the net and to the line, the other one covering the middle.</summary>
        Vector3 Waits(Athlete p)
        {
            var c = Coach; bool ours = hitTeam == p.Team, up = Up(p); float ballX = ours ? Landing.x : Ball.Pos.x, z = up ? c.Net : c.Home; if (Solo) z = up ? 3.3f : 7.1f;
            if (Phase == Phase.Rally && RallyHits == 1 && p.Team != Server.Team) return StartSpot(p);
            if (ours) foreach (var o in Players)
            {
                if (o.Team == p.Team || !o.Plan.Valid || o.Plan.Flight != flight) continue; ballX = Mathf.Lerp(ballX, o.Plan.Ball.x, .7f); if (!up) continue;
                if (o.Plan.Swing == Swing.Smash) z = c.Retreat; else if (Mathf.Abs(o.Plan.Ball.z) > 6 && o.Plan.Ball.y > 1f) z += .5f; else if (o.Plan.Ball.y < .7f) z -= .4f;      // a hard one is coming; a lob is possible; a low ball has to come up
            }
            if (Solo) return new Vector3(Mathf.Clamp(ballX * (up ? .30f : .16f) + Drift(p, 0), -2.6f, 2.6f), 0, -p.Forward * (z + Drift(p, 2.1f)));
            if (up && z < 4) z += ballX * p.Side > 0 ? -.2f : .25f; float x = p.Side * 2.1f + ballX * c.Shift; if (ours && RallyHits > 1) x += Expect(1 - p.Team) * .45f;
            var mate = Players[p.Index ^ 1]; if (mate.Plan.Valid && mate.Pos.x * p.Side > -.4f) x = Mathf.Lerp(x, -mate.Pos.x * .3f, .5f); x += Drift(p, 0); z += Drift(p, 2.1f); return new Vector3(Mathf.Clamp(x, -4.2f, 4.2f), 0, -p.Forward * z);
        }
    }
}
