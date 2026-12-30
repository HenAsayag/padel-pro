using UnityEngine;

namespace Padel
{
    /// <summary>The second way to play: tap the own court and the player runs there, swipe and the player strikes when the ball arrives.
    /// The feet react to a ball by themselves; the person decides where to wait between two balls and what kind of stroke comes out.
    /// What the stroke can do is told by the range, the disc around the feet: how early the player is set and how close to the net.</summary>
    public partial class MatchSim
    {
        /// <summary>Speed of a guided player. A little below a sprint by hand, because the way to the ball is always right.</summary>
        public const float GuidedRun = RunMax * .95f;
        /// <summary>From this range on the ball is a chance: every power is under control and the whole court is open.</summary>
        public const float PrimeRange = .84f;
        /// <summary>Radius of the disc in metres.</summary>
        public static float Radius(float range, bool prime) => prime ? 2.3f : Mathf.Lerp(.55f, 1.55f, range);

        readonly PlayerInput[] gesture = new PlayerInput[4]; readonly bool[] went = new bool[4], stroked = new bool[4]; float hitAt;

        /// <summary>A place on the own half as two numbers from -1 to 1, seen from behind the player, and back.</summary>
        public static Vector2 SpotOf(Athlete p, Vector3 at) => new Vector2(Mathf.Clamp(at.x * p.Forward / 4.5f, -1, 1), Mathf.InverseLerp(9.4f, .5f, -at.z * p.Forward) * 2 - 1);
        static Vector3 SpotAt(Athlete p, Vector2 s) => new Vector3(Mathf.Clamp(s.x, -1, 1) * 4.5f * p.Forward, 0, -p.Forward * Mathf.Lerp(9.4f, .5f, .5f + .5f * Mathf.Clamp(s.y, -1, 1)));

        /// <summary>Taps and swipes of a guided player.</summary>
        void Gestures(Athlete p)
        {
            int i = p.Index; bool go = went[i], stroke = stroked[i]; var q = gesture[i]; went[i] = stroked[i] = false; p.Guided = input[i].Guided; if (!p.Guided) { p.HasGoal = p.Queued = false; return; }
            if ((go || stroke) && Phase == Phase.PointOver && Drill == Drill.None && Score.Winner < 0 && phaseTime > .45f) { SetupPoint(false); return; }
            if (p.Pending > 0 && Phase == Phase.Rally && hitTeam != p.Team && p.Plan.Valid) p.Pending = Mathf.Max(p.Pending, .3f);      // the swipe counts until this ball is gone
            if (go)
            {   // a tap after the swipe is the next place: first the stroke, then the way
                p.Goal = SpotAt(p, q.Spot); p.HasGoal = Phase != Phase.PointOver && Phase != Phase.MatchOver && !(Phase == Phase.PreServe && p == Server); p.Queued = Phase == Phase.Rally && hitTeam != p.Team && (p.Pending > 0 || p.Swing != Swing.None && !p.SwingHit); p.goalFlight = flight; if (Phase == Phase.Rally && !p.Queued && Drill == Drill.None) Lead(p);
            }
            if (!stroke || p.Swing != Swing.None && !p.SwingHit) return;      // a stroke on its way cannot be changed any more
            bool serve = Phase == Phase.PreServe && p == Server && Drill == Drill.None; if (!serve && Phase != Phase.Rally) return;
            p.Preparing = p.Full = false; p.Over = 0; p.Power = p.Charge = Mathf.Clamp01(q.Power); p.Curve = Mathf.Clamp(q.Curve, -1, 1); p.Ask = serve ? Ask.Any : q.Ask; p.Aim = new Vector2(Mathf.Clamp(q.Aim.x, -1, 1), Mathf.Clamp(q.Aim.y, -1, 1)); p.asked = true; p.wrong = false;
            p.Pending = serve ? 9 : hitTeam == p.Team ? .45f : p.Plan.Valid ? Mathf.Max(.6f, p.Plan.Time - Time + .6f) : 1.6f;
        }
        /// <summary>A swipe just before the opponents hit waits for the ball that is coming now.</summary>
        void Carry(Athlete p) { if (!p.Guided || p.Pending <= 0) return; p.Pending = 2.2f; p.asked = true; }

        // ------------------------------------------------------------------ the range
        /// <summary>Measured from the moment the ball left the other racket: the time that is left after the run, and the distance from the net. It stays the same during one flight, unless the player is sent away from the ball.</summary>
        void SizeUp(Athlete p)
        {
            if (!p.Guided) return; if (p.Swing != Swing.None && !p.SwingHit) return;
            if (Phase != Phase.Rally || hitTeam == p.Team || !p.Plan.Valid || p.Plan.Flight != flight) { p.Sized = p.Prime = false; return; }
            float Run(Vector3 a) { float d = Flat(p.Plan.Stand - a); return Mathf.Max(0, d - .25f) / Top(p) + .16f * Mathf.Clamp01(d); }
            float calm = Mathf.InverseLerp(-.15f, .80f, p.Plan.Time - hitAt - Run(p.from)), close = Mathf.InverseLerp(7.5f, 2.5f, Mathf.Abs(p.Plan.Stand.z)), late = Flat(p.Plan.Stand - p.Pos) < .35f ? 1 : Mathf.InverseLerp(-.20f, .10f, p.Plan.Time - Time - Run(p.Pos));
            p.Range = Mathf.Clamp01(.90f * calm + .34f * close) * late; p.Sized = true; p.Prime = p.Range > (p.Prime ? PrimeRange - .08f : PrimeRange) || p.Plan.Swing == Swing.Smash && p.Range > .5f;
        }
        /// <summary>The hardest swing that stays under control.</summary>
        public static float Control(float range) => .42f + .58f * range;
        static float Excess(Athlete p) => Mathf.Max(0, p.Power - Control(p.Range));
        float Wobble(Athlete p, Shot shot, float stretch)
        {
            float e = shot == Shot.Drop ? .12f + .40f * (1 - p.Range) + stretch * .6f : Mathf.Lerp(.80f, .14f, p.Range) + .9f * Excess(p) + stretch * .4f; return e * (Kind(p) ? 1 - .5f * Forgive : 1) * (1 - Feel.Aim);
        }
        /// <summary>Half width of the far court that is open at a range: from close and calm even the corners.</summary>
        static float Open(float range) => Mathf.Lerp(2.9f, 4.3f, range);

        // ------------------------------------------------------------------ where a swipe sends the ball
        static (float near, float far) Reaches(Shot s) => s switch { Shot.Lob => (6.0f, 9.1f), Shot.Smash => (2.4f, 8.2f), Shot.Bandeja => (4.4f, 8.8f), Shot.Bajada => (4.2f, 8.6f), Shot.Volley => (2.6f, 9.0f), Shot.OwnGlass => (3.6f, 8.8f), Shot.Tween => (4.5f, 9f), _ => (2.8f, 9.1f) };
        /// <summary>The first bounce that belongs to an aim: x across, y the depth, both from -1 to 1.</summary>
        public Vector3 Place(Athlete p, Shot s, Vector2 a)
        {
            if (Phase == Phase.PreServe || Phase == Phase.Serving) return ServeTarget(p, a);
            if (s == Shot.Drop) return new Vector3(DropWide * a.x * p.Forward, 0, p.Forward * Mathf.Lerp(DropNear, DropFar, .5f + .5f * a.y));
            var (near, far) = Reaches(s); float open = p.Sized ? Open(p.Range) : 4.3f; return new Vector3(Mathf.Clamp(4.3f * a.x, -open, open) * p.Forward, 0, p.Forward * Mathf.Lerp(near, far, .5f + .5f * a.y));
        }
        /// <summary>The aim for a ball that leaves in a direction along the ground: the depth comes from the length of the swipe, the side from its direction.</summary>
        public Vector2 AimAlong(Athlete p, Shot s, Vector3 way, float depth)
        {
            bool serve = Phase == Phase.PreServe || Phase == Phase.Serving; var mid = Place(p, s, new Vector2(0, depth)); var from = !serve && p.Plan.Valid ? p.Plan.Ball : p.Pos; way.z = p.Forward * Mathf.Max(way.z * p.Forward, Mathf.Abs(way.x) * .2f + 1e-4f);
            float x = from.x + way.x / way.z * (mid.z - from.z); return new Vector2(Mathf.Clamp((serve ? (x - mid.x) / 1.6f : x / (s == Shot.Drop ? DropWide : 4.3f)) * p.Forward, -1, 1), depth);
        }
        /// <summary>The stroke that a swipe would give now.</summary>
        public Shot Guess(Athlete p, Ask ask)
        {
            if (Trick(ask, out var trick)) return trick; if (ask == Ask.Drop) return Shot.Drop; if (ask == Ask.Lob) return Shot.Lob; if (!p.Plan.Valid) return Shot.Drive; var s = p.Plan.Swing;
            return ask == Ask.Smash || s == Swing.Smash ? Shot.Smash : s == Swing.Bandeja ? p.Plan.Glass ? Shot.Bajada : Shot.Bandeja : Volley(s) ? Shot.Volley : Shot.Drive;
        }
        /// <summary>A straight fast swipe is a smash whenever the ball allows one.</summary>
        public bool CanSmash(Athlete p) => Phase == Phase.Rally && hitTeam != p.Team && Intercept(p, Ask.Smash).Reachable;

        // ------------------------------------------------------------------ the feet
        public static float Stroll = 3.2f;
        /// <summary>Where a guided player goes while the ball is not theirs. A tapped place counts: they run there and hold it. Without one they do what a padel player does: walk along with the pair,
        /// up to the net behind a deep lob or an overhead, back behind the service line when the others attack, never waiting in between. That is slower than a tap, so whoever decides early is there first.</summary>
        Vector3 Guided(Athlete p) => p.HasGoal ? p.Goal : Drill != Drill.None ? p.Pos : Tactical(p);
        float Pace(Athlete p, Vector3 goal) => p.HasGoal ? GuidedRun : (goal.z - p.Pos.z) * p.Forward < -.8f ? JogSpeed : Stroll;
        /// <summary>A tap near the net or far back is a decision for the pair: the partner of the computer comes along.</summary>
        void Lead(Athlete p) { float z = Mathf.Abs(p.Goal.z); if (z < 4.6f) attack[p.Team] = true; else if (z > 6f) attack[p.Team] = false; }
        /// <summary>After a stroke of the own pair: a place that was tapped for this moment counts now, an older one is over.</summary>
        void Follow(Athlete q, Athlete hitter) { if (!q.HasGoal) return; if (q.goalFlight < flight - 1) { q.HasGoal = false; return; } Lead(q); }
        /// <summary>While somebody serves, a tap moves the waiting player only a little.</summary>
        Vector3 Waiting(Athlete p) { var at = StartSpot(p); if (!p.Guided || !p.HasGoal || p == Server) return at; return at + Vector3.ClampMagnitude(p.Goal - at, .8f); }
        /// <summary>How much a meeting place costs because the person tapped somewhere else after the ball had been struck.</summary>
        float Away(Athlete p, Vector3 stand) => p.Guided && p.HasGoal && !p.Queued && p.goalFlight == flight ? .9f * Flat(stand - p.Goal) : 0;
    }
}
