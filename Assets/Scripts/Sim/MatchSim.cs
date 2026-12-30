using System;
using System.Collections.Generic;
using UnityEngine;

namespace Padel
{
    public enum Swing { None, Forehand, Backhand, Smash, Serve, VolleyF, VolleyB, Bandeja, Lob, Tween }      // Tween: between the legs, with the back to the net
    public enum Shot { Drive, Lob, Smash, Volley, Bandeja, Chiquita, OwnGlass, Bajada, Kick, Save, Drop, Spin, Tween }
    public enum Ask { Any, Forehand, Backhand, Lob, Smash, Bandeja, Bajada, Drop, Spin, Wall, Legs }      // what the human button asks for. Drop: a soft ball to a chosen place. The last three are skills: a ball with side spin, over the own back glass, between the legs
    public enum Miss { None, TooEarly, TooLate, OutOfReach, WrongShot, NoSwing }
    public enum Drill { None, Smash, Bandeja, Bajada, Por3, Ground, Targets, Spin, Wall, Legs }
    public enum Phase { PreServe, Serving, Rally, PointOver, MatchOver }
    public enum PointReason { None, DoubleBounce, IntoNet, Out, WallFirst, DoubleFault, OwnSide, OverSide, OverBack }

    /// <summary>What a human wants this frame. Move and Aim: x across, y depth, -1..1 as seen from behind the player.
    /// Steer is false when nobody touches the aim; the last aim is then kept. Press and Release are edges.</summary>
    /// <summary>The controls of one person. Loose: the aim only follows the running hand, nobody chose it on purpose.</summary>
    public struct PlayerInput { public Vector2 Move, Aim; public bool Steer, ResetAim, Press, Release, Cancel, Sprint, Loose; public Ask Ask;
        /// <summary>Tap and swipe: the feet run by themselves. Go: a tap, Spot is the place on the own half. Stroke: a swipe with Aim, Ask, Power and Curve.</summary>
        public bool Guided, Go, Stroke; public Vector2 Spot; public float Power, Curve; }

    /// <summary>The hand that runs also steers the circle where the ball will land: at once while the player stands ready, more calmly while running,
    /// and hardly in depth then, because whoever runs back for a ball does not want a short one.</summary>
    public static class AimStick
    {
        public const float Quick = 12f, Calm = 7f, Home = 6f;
        /// <summary>A round stick reaches the corners of the court.</summary>
        public static Vector2 Square(Vector2 v) { float m = Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y)); if (m < .01f) return Vector2.zero; v *= v.magnitude / m; return new Vector2(Mathf.Clamp(v.x, -1, 1), Mathf.Clamp(v.y, -1, 1)); }
        public static Vector2 Follow(Vector2 aim, Vector2 hand, bool stands, float dt)
        {
            if (hand.magnitude < .25f) return aim; var to = Square(hand); if (!stands) to = new Vector2(to.x * .85f, to.y * (to.y > 0 ? .5f : .25f));
            return Vector2.MoveTowards(aim, to, (stands ? Quick : Calm) * dt);
        }
        /// <summary>After the own shot the circle returns to the middle of the far court, so every ball starts from a safe aim.</summary>
        public static Vector2 Rest(Vector2 aim, float dt) => Vector2.MoveTowards(aim, Vector2.zero, Home * dt);
    }

    public class Athlete
    {
        public int Index, Team;
        public bool Human, AutoMove;
        /// <summary>One against one: the place beside the player is empty. This athlete waits out of sight and never takes part.</summary>
        public bool Away;
        public Vector3 Pos, Velocity;
        public float Yaw;                 // degrees, 0 looks along +z
        public float Side = 1f;           // half of the court for this point (sign of world x)
        public Swing Swing;               // current stroke
        public float SwingTime;           // seconds inside the clip
        public bool SwingHit;
        public Plan Plan;
        public bool Turned;               // this stroke is played with the back to the net
        public bool Running;              // turned into the running direction instead of facing the net
        // ---- human stroke: hold to load, release to lock the power, steer until the ball is struck
        public bool Preparing; public float Charge, Over; public Ask Ask; public float Pending; public float Power = -1; public Vector2 Aim; /// <summary>The smash was asked for: a ball that is too low for one is at least struck with everything.</summary>
        public bool Full;
        public float Prep; public Swing PrepSwing = Swing.Forehand; public Vector3 AimPoint;
        internal float rate = 1.35f, wait; internal Shot shot; internal bool chance, asked, wrong, yours; internal Vector3 prevPos; internal float prevYaw;
        public Vector3 ViewPos; public float ViewYaw;
        public float Breath = 1f; public bool Sprinting;
        internal float turn;
        /// <summary>Played by taps and swipes. Goal: the tapped place, Queued: it is meant for after the stroke. Range: 0..1, how well the player will be set for the coming ball; Prime: a chance. Curve: bend of the swipe.</summary>
        public bool Guided, HasGoal, Queued, Sized, Prime; public Vector3 Goal; public float Range, Curve; internal Vector3 from; internal int goalFlight;
        public float Forward => Team == 0 ? 1f : -1f;
        public bool Armed => Preparing || Pending > 0f;
        public bool Outdoors => Mathf.Abs(Pos.x) > 4.9f;
    }

    /// <summary>Where, when and how a player can meet the ball.</summary>
    public struct Plan { public bool Valid, Reachable, Glass, Out, Turned; public Swing Swing; public float Time; public Vector3 Ball, Stand; public float Cost; public int Flight; }

    public struct Sample { public float T; public Vector3 Pos; public int Bounces; public bool Glass, Out, Falling; }

    /// <summary>Rules, ball, movement and decisions for one match, two against two or one against one. No scene objects, so it can run without graphics.
    /// Everything advances in fixed steps of 1/120 s, so the same input gives the same match at any frame rate.</summary>
    public partial class MatchSim
    {
        // Contact moment (clip seconds), racket-head and shoulder position there, relative to the player. The view replaces the offsets with sampled ones.
        public static readonly float[] ContactTime = { 0, 18 / 30f, 18 / 30f, 20 / 30f, 19 / 30f, 9 / 30f, 9 / 30f, 20 / 30f, 18 / 30f, 16 / 30f };
        public static readonly float[] ClipLength = { 0, 38 / 30f, 38 / 30f, 45 / 30f, 40 / 30f, 24 / 30f, 24 / 30f, 42 / 30f, 40 / 30f, 34 / 30f };
        public readonly Vector3[] ContactOffset = { Vector3.zero, new Vector3(.75f, .95f, .55f), new Vector3(-.15f, 1.0f, .85f), new Vector3(.2f, 2.25f, .45f), new Vector3(.75f, .7f, .5f), new Vector3(.6f, 1.35f, .75f), new Vector3(-.3f, 1.35f, .8f), new Vector3(.45f, 2.0f, .45f), new Vector3(.75f, .75f, .55f), new Vector3(.02f, .40f, -.06f) };
        public readonly Vector3[] ShoulderOffset = { Vector3.zero, new Vector3(.12f, 1.36f, .10f), new Vector3(.10f, 1.36f, .18f), new Vector3(.12f, 1.46f, .10f), new Vector3(.15f, 1.36f, .08f), new Vector3(.14f, 1.36f, .12f), new Vector3(.10f, 1.36f, .16f), new Vector3(.14f, 1.42f, .06f), new Vector3(.12f, 1.36f, .10f), new Vector3(.14f, 1.28f, .16f) };
        /// <summary>Arm, racket up to the middle of the head, and the hitting tolerance of the face. Same for every player and level.</summary>
        public const float Arm = .652f, RacketLength = .284f, Tolerance = .058f, Reach = Arm + RacketLength + Tolerance, KneeBend = .38f;
        public const float Tick120 = 1f / 120f, SwingSpeed = 1.35f, FastSwing = 2.5f, LoadTime = .46f, SweetLow = .78f, SweetHigh = .93f, Window = .52f, RunMax = 6.3f, SprintGain = 1.2f, KickSpin = 330f, FromPrep = .42f;
        /// <summary>Side spin of the spin shot, how far from the net a ball over the own glass can start, and how long the opponents are fooled by a ball between the legs.</summary>
        public const float SideSpin = 320f, WallDepth = 6.2f, LegsSurprise = .45f, SpinSurprise = .10f;
        /// <summary>Range of the mark for a soft shot: across, and from just behind the net to the middle of the other half. Backspin that lets the ball die.</summary>
        public const float DropWide = 4.3f, DropNear = 1.15f, DropFar = 7.2f, DropSpin = -280f, DropSpeed = 9f, DropClear = .14f;

        public readonly Athlete[] Players = new Athlete[4];   // 0,1 near team; 2,3 far team
        /// <summary>One against one: only the players 0 and 2 are on the court.</summary>
        public readonly bool Solo;
        public readonly Score Score;
        public Phase Phase { get; private set; }
        public BallSim Ball;
        public Vector3 BallView { get; private set; }         // between two fixed steps, for drawing
        public bool BallHeld { get; private set; } = true;
        public float Time { get; private set; }
        public Athlete Server { get; private set; }
        public Athlete Receiver { get { if (Solo) return Players[2 - Server.Index]; foreach (var p in Players) if (p.Team != Server.Team && p.Side == -serveSide) return p; return Players[2]; } }
        public bool SecondServe { get; private set; }
        public int LastPointTeam { get; private set; } = -1;
        public PointReason LastReason { get; private set; }
        public int RallyHits { get; private set; }
        public Vector3 Landing { get; private set; }
        public float Difficulty = .55f;                       // 0 casual .. 1 pro, applies to the far team
        /// <summary>0 = strict. 1 = the person's player returns nearly everything: early, late and wrong-button presses still become a
        /// stroke, and only hard balls (fast, or far away) can go wrong. Without a press nobody swings and the ball is lost. A good press still gives more power and direction.</summary>
        public float Forgive;
        bool Kind(Athlete p) => Forgive > 0 && p.Human && !p.AutoMove && Drill == Drill.None;
        /// <summary>How hard the coming ball is to return, 0..1: its speed and how far the player is from it.</summary>
        float Hard(float stretch) => Mathf.Clamp01(.75f * Mathf.InverseLerp(11f, 21f, Ball.Vel.magnitude) + .65f * stretch * stretch);
        /// <summary>What the racket of the person adds. Always plain in a match between two homes.</summary>
        public Feel Feel;
        public int HitTeam => hitTeam;
        public float TimingHelp = 1f;                         // widens the release window for beginners
        public Drill Drill { get; private set; }

        public event Action<Athlete, Shot> OnHit;
        public event Action<BallEvent, Vector3, float> OnContact;
        public event Action<int, PointReason, bool> OnPoint;
        public event Action<Athlete, Miss> OnMiss;
        public event Action<DrillResult> OnDrill;
        public event Action OnFault, OnLet;
        // match statistics per team
        public readonly int[] Winners = new int[2], Errors = new int[2], AtNet = new int[2]; public int LongestRally { get; private set; } public float FastestKmh { get; private set; } public float LastKmh { get; private set; }
        public Shot LastShot { get; private set; } public Athlete LastHitter { get; private set; } public Miss LastMiss { get; private set; }
        public float LongestReach { get; private set; } public int Saves { get; private set; }     // furthest shoulder-to-ball distance of any stroke

        readonly System.Random rng;
        readonly List<Sample> path = new List<Sample>(700);
        readonly PlayerInput[] input = new PlayerInput[4]; readonly bool[] pressed = new bool[4], released = new bool[4], reset = new bool[4];
        bool gameEnded; readonly int[] order = new int[2]; int flight, hitTeam, bounces, tick; bool serveFlight, netTouched, cord, ownGlass, wasOut; float phaseTime, acc, serveSide, replan, servePower = -1; Vector3 ballPrev;

        public MatchSim(int human = 0, int seed = 1, bool quick = false, Drill drill = Drill.None, int sets = 1, bool solo = false, int games = 3)
        {
            rng = new System.Random(seed); Score = new Score(quick, sets, games); Drill = drill; Solo = solo && drill == Drill.None;
            for (int i = 0; i < 4; i++) Players[i] = new Athlete { Index = i, Team = i / 2, Away = Solo && i % 2 == 1, Human = i == human, Side = i % 2 == 0 ? 1 : -1 };
            SetupPoint(true); foreach (var p in Players) { p.prevPos = p.ViewPos = p.Pos; p.prevYaw = p.ViewYaw = p.Yaw; }
        }

        float Rand(float a, float b) => a + (b - a) * (Luck != 0 ? NextLuck() : (float)rng.NextDouble());
        float Gauss() => (Rand(-1, 1) + Rand(-1, 1) + Rand(-1, 1)) * .58f;
        float Skill(Athlete a) => a.Team == 1 || Even ? Difficulty : .62f;
        /// <summary>How much an early contact is preferred. High values take time away from the opponents.</summary>
        const float Hurry = 1.5f;
        const float Accel = 22f, Brake = 28f, WalkSpeed = 2.4f, JogSpeed = 4.9f;
        /// <summary>Top speed right now. A sprint is faster, while the breath lasts.</summary>
        float Top(Athlete p) => p.Guided ? GuidedRun : p.Human && !p.AutoMove ? p.Sprinting ? RunMax * SprintGain : RunMax : RunMax * Mathf.Lerp(.78f, .94f, Skill(p));
        readonly bool[] attack = new bool[2];             // does the pair hold (or go for) the net

        /// <summary>Stores the state of the controls. Edges wait here until the next fixed step, so none is lost or repeated.</summary>
        /// <summary>The controls of this moment. There can be several pictures before the next step of the match, so a press that is still waiting keeps the shot it asked for.</summary>
        public void Feed(int player, PlayerInput i) { if (pressed[player] && !i.Press && !i.Cancel) i.Ask = input[player].Ask; input[player] = i; if (i.Cancel) { pressed[player] = released[player] = false; Players[player].Preparing = false; Players[player].Charge = 0; } if (i.Go) { gesture[player].Spot = i.Spot; went[player] = true; } if (i.Stroke) { var g = i; g.Spot = gesture[player].Spot; gesture[player] = g; stroked[player] = true; } if (i.Press) pressed[player] = true; if (i.Release) released[player] = true; if (i.ResetAim) reset[player] = true; }

        // ------------------------------------------------------------------ point set-up
        static readonly int[] ServeOrder = { 0, 2, 1, 3 };

        /// <summary>Sends the partner forward (1), back (-1) or lets them decide (0) until the point ends.</summary>
        public void Order(int team, int way) => order[team] = way; public int Ordered(int team) => order[team];
        bool Up(Athlete p) => p.Index % 2 == 1 && order[p.Team] != 0 ? order[p.Team] > 0 : attack[p.Team];

        void SetupPoint(bool place)
        {
            int turn = Score.GamesPlayed;
            if (Score.TieBreak) turn += (Score.PointsInGame + 1) / 2;
            Server = Players[Solo ? turn % 2 * 2 : ServeOrder[turn % 4]];
            serveSide = Server.Forward * (Score.PointsInGame % 2 == 0 ? 1f : -1f);      // first point from the server's right, then alternate
            foreach (var p in Players)
            {
                if (p.Team == Server.Team) p.Side = p == Server ? serveSide : -serveSide;
                else p.Side = Solo ? -serveSide : p.Index % 2 == 0 ? p.Forward : -p.Forward;
                p.Swing = Swing.None; p.Plan = default; p.Running = false; ClearAsk(p); p.HasGoal = p.Queued = p.Sized = p.Prime = false;
                if (place || p.Away) { p.Pos = StartSpot(p); p.Yaw = FaceNet(p); p.Velocity = Vector3.zero; }
            }
            Phase = Phase.PreServe; phaseTime = 0; BallHeld = true; bounces = 0; RallyHits = 0; path.Clear(); fly = false; flight++; ownGlass = wasOut = false;
            Ball = new BallSim(); attack[Server.Team] = !Solo; attack[1 - Server.Team] = false; cord = false; order[0] = order[1] = 0;
        }
        static void ClearAsk(Athlete p) { p.Preparing = false; p.Pending = 0; p.Charge = p.Over = 0; p.Power = -1; p.asked = p.chance = p.wrong = p.yours = p.Full = false; p.Curve = 0; }

        Vector3 StartSpot(Athlete p)
        {
            if (Drill != Drill.None) return DrillSpot(p); if (p.Away) return new Vector3(0, 0, -p.Forward * 60);
            float z = p == Server ? 7.6f : p.Team == Server.Team ? 2.6f : p.Side == -serveSide ? 7.9f : 5.5f;
            float x = p == Server ? 1.6f : 2.4f;
            return new Vector3(p.Side * x, 0, -p.Forward * z);
        }
        static float FaceNet(Athlete p) => p.Team == 0 ? 0f : 180f;

        // ------------------------------------------------------------------ main loop
        public void Tick(float dt)
        {
            for (acc += Mathf.Min(dt, .1f); acc >= Tick120 - 1e-6f; acc -= Tick120)
            {
                ballPrev = Ball.Pos; foreach (var p in Players) { p.prevPos = p.Pos; p.prevYaw = p.Yaw; }
                StepOnce(Tick120);
            }
            float u = Mathf.Clamp01(acc / Tick120); bool jump = (Ball.Pos - ballPrev).sqrMagnitude > 1f; BallView = jump ? Ball.Pos : Vector3.Lerp(ballPrev, Ball.Pos, u);
            foreach (var p in Players) { p.ViewPos = Vector3.Lerp(p.prevPos, p.Pos, u); p.ViewYaw = Mathf.LerpAngle(p.prevYaw, p.Yaw, u); }
        }

        void StepOnce(float dt)
        {
            phaseTime += dt; tick++;
            foreach (var p in Players) if (p.Human) Controls(p, dt);
            switch (Phase)
            {
                case Phase.PreServe:
                    if (Drill != Drill.None) { if (phaseTime > .6f) FeedBall(); break; }
                    bool ready = phaseTime > .15f && Flat(Server.Pos - StartSpot(Server)) < .15f; if (phaseTime < 2f) foreach (var o in Players) if (Flat(o.Pos - StartSpot(o)) > .9f) ready = false;
                    if (ready && (Server.Human ? Server.Pending > 0 : phaseTime > .4f))
                    { servePower = Server.Human ? Server.Power : -1; Server.Pending = 0; Begin(Server, Swing.Serve, 0, SwingSpeed); Phase = Phase.Serving; }
                    break;
                case Phase.PointOver:
                    if (phaseTime > (Drill != Drill.None ? .9f : Score.Winner >= 0 ? 2.8f : gameEnded ? 1.4f : .75f)) { if (Score.Winner >= 0) Phase = Phase.MatchOver; else SetupPoint(false); }
                    break;
            }
            for (int k = 0; k < 2; k++) { Time += BallSim.Step; Swings(BallSim.Step); if (!BallHeld) Referee(Ball.Advance()); }
            if (Phase == Phase.Rally && Time > replan) { Assign(); replan = Time + .1f; }
            foreach (var p in Players) { SizeUp(p); Move(p, dt); }
        }

        // ------------------------------------------------------------------ human stroke
        void Controls(Athlete p, float dt)
        {
            int i = p.Index; var q = input[i]; bool press = pressed[i], release = released[i]; pressed[i] = released[i] = false;
            Gestures(p); if (reset[i]) { p.Aim = Vector2.zero; reset[i] = false; }
            if (q.Steer) p.Aim = new Vector2(Mathf.Clamp(q.Aim.x, -1, 1), Mathf.Clamp(q.Aim.y, -1, 1));
            if (press && Phase == Phase.PointOver && Drill == Drill.None && Score.Winner < 0 && phaseTime > .3f) SetupPoint(false);       // no need to wait: the button starts the next point
            p.Sprinting = q.Sprint && p.Breath > (p.Sprinting ? 0 : .15f) && Flat(p.Velocity) > 1f; p.Breath = Mathf.Clamp01(p.Breath + (p.Sprinting ? -dt / 2.4f : dt / 3.2f));
            if (press) { if (!p.Preparing) p.Charge = p.Over = 0; p.Preparing = true; p.Ask = q.Ask; p.Pending = 0; p.wrong = false; p.Full = q.Ask == Ask.Smash; }      // another shot while the button is held keeps the power
            if (p.Preparing) { p.Charge = Mathf.Min(1, p.Charge + dt / LoadTime); if (p.Charge >= 1) p.Over += dt; }
            if (release && p.Preparing)
            {   // releasing locks the power only; direction stays open until contact
                p.Preparing = false; p.Power = p.Charge < .2f ? -1 : p.Charge; p.asked = true; p.Pending = Phase == Phase.PreServe ? 9f : Kind(p) ? hitTeam != p.Team ? Mathf.Lerp(.7f, 2f, Forgive) : .8f : Window * TimingHelp; if (Phase != Phase.Rally && (p != Server || Drill != Drill.None)) ClearAsk(p);
                if (Phase == Phase.Rally && p.Swing == Swing.None && hitTeam != p.Team) { p.wrong = p.Ask != Ask.Any && Intercept(p, p.Ask, 9).Reachable == false && Intercept(p, Ask.Any, 9).Reachable; }
            }
            // the racket goes back while loading, more so as the ball gets near
            p.Prep = Mathf.MoveTowards(p.Prep, p.Swing == Swing.None && (p.Preparing || p.Pending > 0) && Phase == Phase.Rally ? .45f + .55f * p.Charge : 0, dt * 5);
            if (p.Prep > 0 && p.Plan.Valid && p.Swing == Swing.None) p.PrepSwing = p.Plan.Swing == Swing.Forehand && Lobs(p, p.Plan.Swing) ? Swing.Lob : p.Plan.Swing;
            if (tick % 2 == i % 2) p.AimPoint = AimAt(p, Preview(p), p.Power < 0 ? p.Preparing ? p.Charge : .6f : p.Power);
            if (!p.Guided && p.Ask == Ask.Smash && p.Armed && !(Drill is Drill.Smash or Drill.Bandeja or Drill.Bajada or Drill.Por3) && Phase == Phase.Rally && hitTeam != p.Team && p.Swing == Swing.None && tick % 3 == 0) Lower(p);
            if ((p.Guided || Kind(p) && Forgive > .45f) && Phase == Phase.Rally && hitTeam != p.Team && p.Swing == Swing.None && tick % 3 == 0) Rescue(p);
            else if (Kind(p) && p.Ask >= Ask.Spin && p.Pending > 0 && Phase == Phase.Rally && hitTeam != p.Team && p.Swing == Swing.None && tick % 3 == 0 && !Intercept(p, p.Ask).Reachable && Intercept(p).Reachable) { p.Ask = Ask.Any; p.wrong = false; }      // a special shot that does not fit this ball becomes a plain one on every level
            if (Phase != Phase.Rally || p.Pending <= 0) return;
            if (p.Swing == Swing.None && hitTeam != p.Team && tick % 3 == 0)
            {
                var plan = Intercept(p, p.Ask, p.Pending, .06f, true); bool early = (Kind(p) || p.Guided) && plan.Valid && plan.Time - Time > Window;      // released early: wait for the ball
                if (plan.Valid && plan.Reachable && !early)
                {
                    p.Plan = plan; Players[i ^ 1].Plan = default; p.shot = Trick(p.Ask, out var trick) ? trick : p.Ask == Ask.Drop ? Shot.Drop : Lobs(p, plan.Swing) ? Shot.Lob : Shot.Drive; var swing = plan.Swing == Swing.Forehand && p.shot == Shot.Lob ? Swing.Lob : plan.Swing;
                    StartSwing(p, swing, plan.Time - Time, p.Prep * FromPrep); p.Turned = plan.Turned; if (!p.Queued) p.HasGoal = false; p.Pending = 0; return;
                }
            }
            p.Pending -= dt;
            if (p.Pending <= 0) { p.Pending = 0; if (p.Swing == Swing.None && hitTeam != p.Team) Whiff(p); }
        }

        /// <summary>Helps before the ball is lost: swaps an impossible shot for a possible one, and lets go of a button held too long.</summary>
        void Rescue(Athlete p)
        {
            if (p.Armed && p.Ask != Ask.Any && p.Ask != Ask.Lob && p.Ask != Ask.Drop && !Intercept(p, p.Ask).Reachable && Intercept(p).Reachable) p.Ask = Ask.Any;
            if (!p.Preparing) return;
            var now = Intercept(p, p.Ask, 9, .06f, true); if (!now.Reachable || Intercept(p, p.Ask, 9, .34f, true).Reachable) return;       // a later moment is still possible
            p.Preparing = false; p.Power = p.Charge < .2f ? -1 : p.Charge;
            p.asked = true; p.wrong = false; p.Pending = .5f;
        }

        /// <summary>The smash button on a ball that never gets high enough: the next best stroke over the head, otherwise a plain one with full force.</summary>
        void Lower(Athlete p) { if (Intercept(p, Ask.Smash).Reachable) return; foreach (var a in Below) if (Intercept(p, a).Reachable) { p.Ask = a; return; } }
        static readonly Ask[] Below = { Ask.Bandeja, Ask.Bajada, Ask.Any };

        /// <summary>Both opponents are at the net or on their way there, so the space is behind them.</summary>
        public bool NetTaken(int team) { for (int i = 0; i < 2; i++) { var o = Players[(1 - team) * 2 + i]; if (!o.Away && (o.Pos.z + o.Velocity.z * .35f) * -o.Forward > 5f) return false; } return true; }
        /// <summary>The plain button answers a taken net with a lob, unless the person aims somewhere.</summary>
        bool Lobs(Athlete p, Swing s) => p.Ask == Ask.Lob || p.Human && !p.Guided && p.Ask == Ask.Any && Drill == Drill.None && Phase == Phase.Rally && (p.Aim.magnitude < .35f || input[p.Index].Loose) && !Overhead(s) && !Volley(s) && NetTaken(p.Team);

        void Whiff(Athlete p)
        {
            var later = Intercept(p, p.Ask, 9, .06f, true);
            var why = p.wrong ? Miss.WrongShot : later.Reachable || !Kind(p) && later.Valid && later.Time - Time > .6f ? Miss.TooEarly : later.Valid && Way(p, later.Stand) > 1f ? Miss.OutOfReach : p.chance ? Miss.TooLate : Miss.OutOfReach;
            Begin(p, p.PrepSwing == Swing.None ? Swing.Forehand : p.PrepSwing, .2f, 1.7f); p.SwingHit = true; Report(p, why);
        }
        void Report(Athlete p, Miss m) { LastMiss = m; MissBy = p.Index; Misses++; OnMiss?.Invoke(p, m); }

        /// <summary>The three shots that a person learns: which one the button asks for.</summary>
        static bool Trick(Ask a, out Shot s) { s = a == Ask.Spin ? Shot.Spin : a == Ask.Wall ? Shot.OwnGlass : Shot.Tween; return a >= Ask.Spin; }
        /// <summary>The learned shot that comes out of the one button for hitting, or Any. The aim decides: wide to a side the spin, back towards the own glass the wall shot,
        /// and back after a ball that has passed the player the one between the legs. know: bit 0 spin, 1 wall, 2 legs. now: what came out until now; it stays a little longer than it takes to get it, so nothing flickers.</summary>
        public Ask Fitting(Athlete p, Vector2 aim, Vector2 run, int know, Ask now)
        {
            if (know == 0 || Phase != Phase.Rally || hitTeam == p.Team || p.Swing != Swing.None) return Ask.Any; bool Knows(Ask a) => (know >> (a - Ask.Spin) & 1) == 1;
            float back = -aim.y; bool wall = back > (now == Ask.Wall ? .38f : .52f), legs = back > (now == Ask.Legs ? .38f : .52f) || run.y < -.55f;
            if (Knows(Ask.Legs) && legs) { var q = Intercept(p, Ask.Legs); if (q.Reachable && (Drill == Drill.Legs || now == Ask.Legs || run.y < -.55f && (q.Stand.z - p.Pos.z) * p.Forward < -.5f)) return Ask.Legs; }
            if (Knows(Ask.Wall) && wall && Intercept(p, Ask.Wall).Reachable) return Ask.Wall;
            if (Knows(Ask.Spin) && !wall && Mathf.Abs(aim.x) > (now == Ask.Spin ? .56f : .70f)) { var q = Intercept(p, Ask.Spin); if (q.Reachable && q.Ball.y > .3f && q.Ball.y < 1.3f) return Ask.Spin; }
            return Ask.Any;
        }
        static bool Tricky(Shot s) => s is Shot.Spin or Shot.OwnGlass or Shot.Tween;
        /// <summary>Played with the back to the net: towards the own glass, or between the legs.</summary>
        static bool Backwards(Ask a) => a == Ask.Wall || a == Ask.Legs;

        public Shot Preview(Athlete p)
        {
            var s = p.Plan.Swing; if (p.Swing != Swing.None && !p.SwingHit && Tricky(p.shot) && p.Human) return p.shot; if (Trick(p.Ask, out var trick) && (p.Armed || p.Swing != Swing.None)) return trick; if (p.Ask == Ask.Drop) return Shot.Drop; if (p.Plan.Valid ? Lobs(p, s) : p.Ask == Ask.Lob) return Shot.Lob;
            return p.Ask == Ask.Smash || s == Swing.Smash ? Shot.Smash : p.Ask == Ask.Bajada || s == Swing.Bandeja && p.Plan.Glass ? Shot.Bajada : p.Ask == Ask.Bandeja || s == Swing.Bandeja ? Shot.Bandeja : Volley(s) ? Shot.Volley : Shot.Drive;
        }

        /// <summary>First bounce the player is asking for. Depth starts from the shot and its power; the stick moves it deeper or shorter.</summary>
        Vector3 AimAt(Athlete p, Shot s, float power)
        {
            if (p.Guided) return Place(p, s, p.Aim); if (Phase == Phase.PreServe || Phase == Phase.Serving) return ServeTarget(p, p.Aim);
            if (s == Shot.Drop) return new Vector3(DropWide * p.Aim.x * p.Forward, 0, p.Forward * Mathf.Lerp(DropNear, DropFar, .5f + .5f * p.Aim.y));
            float w = power < 0 ? .6f : Mathf.Clamp01(power), z = s switch { Shot.Lob => 8.3f, Shot.Smash => Mathf.Lerp(4.6f, 6.4f, w), Shot.Bandeja => 7.4f, Shot.Bajada => 6.4f, Shot.OwnGlass => 8.2f, Shot.Tween => 6.6f, _ => Mathf.Lerp(5.4f, 7.6f, w) };
            float y = s is Shot.OwnGlass or Shot.Tween ? Mathf.Max(0, p.Aim.y) : p.Aim.y;      // aiming back only chose these two; they still go deep
            z = y >= 0 ? Mathf.Lerp(z, 9.35f, y) : Mathf.Lerp(z, 2.05f, -y); if (s == Shot.Lob) z = Mathf.Max(5.4f, z); if (s == Shot.OwnGlass) z = Mathf.Clamp(z, 3.6f, 8.8f);
            return new Vector3(4.08f * p.Aim.x * p.Forward, 0, p.Forward * z);
        }
        Vector3 ServeTarget(Athlete p, Vector2 aim) => new Vector3(-serveSide * 2.4f + aim.x * p.Forward * 1.6f, 0, p.Forward * (4.9f + aim.y * 1.2f));

        // ------------------------------------------------------------------ strokes
        void Begin(Athlete p, Swing s, float at, float rate) { p.Swing = s; p.SwingTime = at; p.SwingHit = p.Turned = false; p.rate = rate; }
        /// <summary>Starts a stroke so that the contact pose meets the ball after "left" seconds.</summary>
        void StartSwing(Athlete p, Swing s, float left, float from)
        {
            float c = ContactTime[(int)s]; from *= c; float rate = (c - from) / Mathf.Max(left, .02f);
            if (rate > FastSwing) { from = c - FastSwing * left; rate = FastSwing; }
            Begin(p, s, from, rate);
        }

        void Swings(float dt)
        {
            foreach (var p in Players)
            {
                if (p.Swing == Swing.None) { if (!p.Human) { TakeBack(p, dt); TryStart(p); } if (p.Swing == Swing.None) continue; }
                int k = (int)p.Swing; p.SwingTime += dt * (p.SwingHit && p.SwingTime > ContactTime[k] + .08f ? SwingSpeed : p.rate);
                if (!p.SwingHit && p.SwingTime >= ContactTime[k] - 1e-4f)
                {
                    p.SwingHit = true;
                    if (p.Swing == Swing.Serve) { if (Phase == Phase.Serving) Serve(p); }
                    else if (Phase == Phase.Rally && p.Plan.Valid && p.Plan.Flight == flight && hitTeam != p.Team)
                    { if (CanReach(p, p.Swing, Ball.Pos, out var dist)) { LongestReach = Mathf.Max(LongestReach, dist); Strike(p); } else if (p.Human) Report(p, Miss.OutOfReach); }
                }
                bool again = p.SwingHit && p.SwingTime > ContactTime[k] + .24f && (p.Armed || p.Plan.Valid && p.Plan.Flight == flight && hitTeam != p.Team);
                if (again || p.SwingTime >= ClipLength[k]) p.Swing = Swing.None;
            }
        }

        /// <summary>Final check at the moment of contact, measured from the hitting shoulder. Low balls allow a knee bend, nothing else.</summary>
        public bool CanReach(Athlete p, Swing s, Vector3 ball, out float dist)
        {
            var o = ShoulderOffset[(int)s]; o.y = Mathf.Clamp(ball.y + .55f, o.y - KneeBend, o.y); var sh = p.Pos + Turn(o, p.Yaw); dist = (ball - sh).magnitude;
            var local = Turn(ball - p.Pos, -p.Yaw); return dist <= Reach + (Kind(p) ? .25f * Forgive : 0) + (p.Human ? Feel.Ease : 0) && local.z > -.45f;
        }

        /// <summary>Computer players turn and take the racket back early, on the way to the ball.</summary>
        void TakeBack(Athlete p, float dt)
        {
            bool on = Phase == Phase.Rally && p.Plan.Valid && p.Plan.Flight == flight && hitTeam != p.Team && p.Plan.Time - Time < .95f && Flat(p.Pos - p.Plan.Stand) < 2.2f;
            if (on && p.Prep < .3f) p.PrepSwing = p.Plan.Swing; p.Prep = Mathf.MoveTowards(p.Prep, on ? 1 : 0, dt * (on ? 2.4f : 4)); if (on && p.PrepSwing != p.Plan.Swing) p.PrepSwing = p.Plan.Swing;
        }

        void TryStart(Athlete p)
        {
            if (Phase != Phase.Rally || !p.Plan.Valid || p.Plan.Flight != flight || hitTeam == p.Team) return;
            float left = p.Plan.Time - Time, lead = ContactTime[(int)p.Plan.Swing] * (1 - FromPrep * p.Prep) / SwingSpeed;
            if (left > lead || left < .1f || Flat(p.Pos - p.Plan.Stand) > .5f + left * RunMax) return;
            Choose(p); StartSwing(p, p.Plan.Swing == Swing.Forehand && p.shot == Shot.Lob ? Swing.Lob : p.Plan.Swing, left, p.Prep * FromPrep); p.Prep = 0;
        }

        static bool Overhead(Swing s) => s == Swing.Smash || s == Swing.Bandeja;
        static bool Volley(Swing s) => s == Swing.VolleyF || s == Swing.VolleyB;

        /// <summary>Shot selection of the computer players, following common padel tactics.</summary>
        void Choose(Athlete p)
        {
            var q = p.Plan; float press = Pressure(p);
            if (Overhead(q.Swing)) { p.shot = q.Swing == Swing.Smash ? Shot.Smash : q.Glass ? Shot.Bajada : Shot.Bandeja; return; }
            float best = -99; foreach (var s in Volley(q.Swing) ? AirShots : GroundShots) { float w = Aim(p, q.Ball, s, press, out _); if (w > best) { best = w; p.shot = s; } }
        }
        static readonly Shot[] AirShots = { Shot.Volley, Shot.Chiquita }, GroundShots = { Shot.Drive, Shot.Lob, Shot.Chiquita };

        static (float near, float far) Depths(Shot s) => s switch { Shot.Lob => (7.7f, 8.9f), Shot.Smash => (2.7f, 5.2f), Shot.Bandeja => (7.2f, 8.8f), Shot.Bajada => (5.4f, 7.6f), Shot.Volley => (5.8f, 8.7f), Shot.Chiquita => (2.6f, 4.2f), _ => (6f, 8.6f) };
        /// <summary>Compares places to play this shot to and returns the most promising one with its value.</summary>
        float Aim(Athlete p, Vector3 from, Shot s, float press, out Vector3 best)
        {
            float top = -99, skill = Skill(p); var (lo, hi) = Depths(s); best = default; if (Coached[p.Team] && (s is Shot.Volley or Shot.Bandeja)) lo = Coach.Angle;
            for (int i = -3; i <= 3; i++) for (int k = 0; k < 2; k++)
            {
                var t = new Vector3(i * 1.27f, 0, p.Forward * Mathf.Lerp(lo, hi, k * .6f + Rand(0, .4f))); float w = Worth(p, from, s, t, press) + Wanted(p, t) + Rand(0, 2.6f) * (1.15f - skill); if (w > top) { top = w; best = t; }
            }
            return top;
        }
        /// <summary>How hard a ball would be for the opponents: the room it leaves them on its way and where it comes down, seen from
        /// where they are heading, minus the danger for the player's own pair.</summary>
        float Worth(Athlete p, Vector3 from, Shot s, Vector3 t, float press)
        {
            float v = s == Shot.Lob ? 7.5f : s == Shot.Chiquita ? 9.5f : s == Shot.Smash ? 25f : 15.5f, dist = Flat(t - from), time = dist / v, room = 4f; int net = 0; var dir = t - from; dir.y = 0; dir /= Mathf.Max(.1f, dist);
            foreach (var o in Players)
            {
                if (o.Team == p.Team || o.Away) continue; var at = o.Pos + o.Velocity * .3f; float z = at.z * p.Forward; bool close = z < 4.6f; if (z < 5.2f) net++;
                float d = Flat(at - (t + dir * (s == Shot.Lob ? 1f : 2.2f))) - time * 3.6f - 1f;                              // can they run to it after the bounce
                if (close && s != Shot.Lob && z < t.z * p.Forward) { float u = (at.z - from.z) / (t.z - from.z), side = Mathf.Abs(Mathf.Lerp(from.x, t.x, u) - at.x); d = Mathf.Max(side * 1.35f - u * time * 2.8f, Mathf.Min(d, side)); }      // or cut it off at the net
                room = Mathf.Min(room, d);
            }
            float w = (Solo ? Mathf.Min(room, SoloRoom) : room) - Mathf.Max(0, Mathf.Abs(t.x) - (Solo ? SoloWide : 3f)) * (.3f + press);
            if (s == Shot.Lob) w += (net == 2 ? LobNet : net * (Solo ? SoloLob : .8f)) - (net == 0 ? Solo ? 1.3f * SoloSame : 1.3f : 0) + press * 1.5f - .2f; else if (s == Shot.Chiquita) w += net > 0 ? -.1f - Mathf.Max(0, Mathf.Abs(from.z) - 7f) * .4f : Solo ? -1.6f * SoloSame - Mathf.Max(0, Mathf.Abs(from.z) - 6f) * .3f : -1.6f; else if (s == Shot.Drive) w -= press * .8f;
            if (Coached[p.Team]) w += Teaching(p, from, s, t, press, net);
            if (Flat(t - lastTarget[p.Team]) < 1.6f) w -= .5f * Skill(p);                                                       // do not become predictable
            return w;
        }
        /// <summary>Share of the opponents' balls that should come to the person; below 0 switches it off. LobNet: how much a lob is worth over two players at the net.</summary>
        public float Share = .66f, LobNet = 3f, Pull = 9f, Yours = .8f; readonly float[] fed = { .5f, .5f };
        Athlete Person(int team) { if (Solo) return null; for (int i = 0; i < 2; i++) { var q = Players[team * 2 + i]; if (q.Human && !q.AutoMove && !Players[q.Index ^ 1].Human) return q; } return null; }
        void Fed(int team, bool toPerson) => fed[team] = Mathf.Lerp(fed[team], toPerson ? 1 : 0, .22f);
        /// <summary>Keeps the person in the rally: the opponents look for whoever of the pair has had too few balls.</summary>
        float Wanted(Athlete p, Vector3 t)
        {
            if (Share < 0) return 0; var h = Person(1 - p.Team); if (h == null) return 0; var m = Players[h.Index ^ 1];
            float side = (Mathf.Abs(m.Pos.x - t.x) - Mathf.Abs(h.Pos.x - t.x)) * .5f; return Mathf.Clamp(side, -1, 1) * (Share - fed[1 - p.Team]) * Pull;
        }
        readonly Vector3[] lastTarget = new Vector3[2];
        float Pressure(Athlete p) => Mathf.Clamp01(Flat(p.Pos - p.Plan.Stand) / 1.6f);

        void Serve(Athlete p)
        {
            var from = p.Pos + Turn(ContactOffset[(int)Swing.Serve], FaceNet(p)); float pw = servePower;
            float err = p.Human ? (p.Guided ? Mathf.Lerp(.24f, .70f, pw) : Precision(pw, 0)) * (Kind(p) ? 1 - .45f * Forgive : 1) : Mathf.Lerp(1.0f, .65f, Skill(p)); if (SecondServe) err *= .6f;
            var target = ServeTarget(p, p.Human ? p.Aim : new Vector2(Rand(-1, 1), Rand(-.6f, 1f))) + new Vector3(Gauss() * err, 0, Gauss() * err);
            float speed = SecondServe ? 11f : p.Human ? Mathf.Lerp(11f, 15f, pw < 0 ? .5f : pw) : 13.5f;
            Launch(p, from, Ballistics.Solve(from, target, speed, .18f, -30), -30, Shot.Drive);
            serveFlight = true; Phase = Phase.Rally;
        }

        /// <summary>Metres of scatter for a human stroke. The green part of the meter is the most accurate; over-loading costs accuracy.</summary>
        static float Precision(float power, float over)
        {
            if (power < 0) return .55f;
            float e = power < SweetLow ? Mathf.Lerp(.62f, .30f, power / SweetLow) : power <= SweetHigh ? .20f : Mathf.Lerp(.24f, .50f, Mathf.InverseLerp(SweetHigh, 1, power));
            return e + Mathf.Min(over, .8f) * .5f;
        }

        /// <summary>Ground speed of a stroke at normal power, and how far it passes over the net. The drawn path of the ball uses the same numbers.</summary>
        public static float Speed(Shot shot, Vector3 from) => shot switch { Shot.Smash => 36f, Shot.Bandeja => 18f, Shot.Bajada => 22f, Shot.Volley => 20f, Shot.Lob => Mathf.Abs(from.z) < 4f ? 7f : 9.4f, Shot.Chiquita => 10f, Shot.Drop => DropSpeed, Shot.Spin => 15.5f, Shot.Tween => 14f, _ => Mathf.Lerp(21f, 15f, Mathf.Clamp01((.9f - from.y) / .6f)) };
        public static float Above(Shot shot) => shot == Shot.Lob ? 2.5f : shot == Shot.Smash ? .12f : shot == Shot.Chiquita ? .14f : shot == Shot.Drop ? DropClear : .22f;

        void Strike(Athlete p)
        {
            var from = Ball.Pos; var swing = p.Swing; bool over = Overhead(swing), vol = Volley(swing), save = p.Plan.Out;
            float stretch = Mathf.Clamp01(Flat(p.Pos - p.Plan.Stand) / .6f), f = p.Forward, depth = Mathf.Abs(from.z), s = Skill(p), power = p.Power; Shot shot; Vector3 target; bool kick = false;
            if (p.Human)
            {
                shot = Tricky(p.shot) ? p.shot : p.Ask == Ask.Drop ? Shot.Drop : p.Ask == Ask.Lob || p.shot == Shot.Lob && (p.Aim.magnitude < .5f || input[p.Index].Loose) ? Shot.Lob : swing == Swing.Smash ? Shot.Smash : swing == Swing.Bandeja ? p.Plan.Glass ? Shot.Bajada : Shot.Bandeja : p.Aim.y < -.45f && !(p.Guided && power > .45f) ? Shot.Chiquita : vol ? Shot.Volley : Shot.Drive;
                // a kick needs a high, balanced ball near the net, full load and a diagonal out-and-short aim; straight aim stays a normal smash
                kick = shot == Shot.Smash && from.y > 2.05f && depth <= 5.8f && stretch < .5f && power >= (p.Guided ? .75f : .85f) && Mathf.Abs(p.Aim.x) > .35f && p.Aim.y < -.35f;
                target = AimAt(p, shot, power);
                // a soft ball needs calm feet and an easy ball, not a certain power: whoever plans it may hold the button as long as it takes
                Scatter(ref target, p.Guided ? Wobble(p, shot, stretch) : shot == Shot.Drop ? (power < .5f ? .40f : .12f) + stretch * .7f + .5f * Mathf.InverseLerp(14f, 24f, Ball.Vel.magnitude) : (Precision(power, p.Over) + stretch * .5f) * (Kind(p) ? 1 - .5f * Forgive : 1) * (1 - Feel.Aim)); if (shot == Shot.Drop) p.Over = 0;
                if (Kind(p)) { target.x = Mathf.Clamp(target.x, -4.35f, 4.35f); target.z = f * Mathf.Clamp(target.z * f, shot == Shot.Drop ? .9f : 1.9f, 9.2f); }
            }
            else
            {
                shot = p.shot; Aim(p, from, shot, stretch, out target); lastTarget[p.Team] = target; target.x *= Mathf.Lerp(.75f, 1f, s); if (shot == Shot.Lob) target.z -= f * (stretch * Rand(1f, 4.5f) + Rand(0, 1.6f) * (1.2f - s));      // a hurried lob falls short and invites a smash
                Scatter(ref target, Mathf.Lerp(.95f, .42f, s) + stretch * Mathf.Lerp(1.0f, .55f, s));
                power = Mathf.Lerp(.45f, .85f, s); kick = shot == Shot.Smash && from.y > 2.05f && depth < 5.2f && Rand(0, 1) < (Coached[p.Team] ? Coach.Kick : .3f) + .5f * s;
            }
            bool coached = Coached[p.Team] && !p.Human; if (coached && shot == Shot.Lob) target.z -= f * ShortBy();
            float w = power < 0 ? .55f : power, pace = Mathf.Lerp(.86f, 1.12f, w); if (p.Guided) { w = Mathf.Min(w, Control(p.Range)); pace = Mathf.Lerp(.74f, 1.16f, w); }
            if (coached) pace *= Force(p, shot, depth, stretch);
            float speed = shot == Shot.Drop ? DropSpeed : pace * Speed(shot, from);
            if (p.Human && shot != Shot.Drop && shot != Shot.Lob) speed *= 1 + Feel.Pace; bool full = p.Human && p.Full && shot is Shot.Drive or Shot.Volley or Shot.Bandeja or Shot.Bajada; if (full) speed *= 1.14f;
            float clear = Above(shot); clear += Gauss() * (.07f + .13f * stretch) * (p.Human ? .7f : 1.25f - s * .8f);
            if (p.Guided && shot is Shot.Drive or Shot.Volley or Shot.Chiquita) clear += .8f * (1 - w) * (1 - w);      // a slow swing sends the ball higher over the net
            float spin = shot switch { Shot.Smash => 70f, Shot.Bandeja => -95f, Shot.Bajada => -60f, Shot.Volley => -60f, Shot.Lob => 25f, Shot.Chiquita => 80f, Shot.Drop => DropSpin, Shot.Spin => 110f, Shot.Tween => 30f, _ => 75f }, side = 0;
            // the ball bends towards the side the person aims at; without a side the natural one of the stroke
            if (shot == Shot.Spin) side = SideSpin * Mathf.Lerp(.7f, 1f, w) * (Mathf.Abs(p.Aim.x) > .12f ? Mathf.Sign(p.Aim.x) : swing == Swing.Backhand || swing == Swing.VolleyB ? 1 : -1);
            if (p.Guided && shot is Shot.Drive or Shot.Volley or Shot.Lob or Shot.Bandeja) side = Mathf.Sign(p.Curve) * Mathf.Min(110, 620 * Mathf.Max(0, Mathf.Abs(p.Curve) - .05f));      // the ball bends like the swipe
            // unforced errors: rarer for better players, more likely when stretched, rushed or late in a long rally
            float risk = p.Guided ? .012f + .03f * (1 - p.Range) + .16f * Excess(p) : p.Human ? .012f + .10f * Mathf.Max(0, Precision(power, p.Over) - .2f) : Mathf.Lerp(.075f, .022f, s) * (coached ? Danger(shot) : 1);
            risk *= 1f + 2.4f * stretch * stretch + 1.6f * Mathf.InverseLerp(8f, 22f, Ball.Vel.magnitude) + Mathf.Max(0, RallyHits - 10) * .14f + (shot == Shot.Smash ? .5f : shot == Shot.Tween ? .4f : 0);
            float whirl = Mathf.InverseLerp(40, 190, Mathf.Abs(Ball.Spin.y)); risk *= 1 + 1.2f * whirl; if (!p.Human) Scatter(ref target, .45f * whirl);      // a ball full of side spin leaves the racket where it wants
            if (Kind(p)) { float hard = Hard(stretch); risk = Mathf.Lerp(risk, .004f + .42f * hard * hard + .02f * Mathf.Min(1, p.Over), Forgive) + .05f * whirl; if (shot != Shot.Smash) clear = Mathf.Max(clear, shot == Shot.Drop ? .10f : .17f); }
            if (full) risk = risk * 1.5f + .02f; if (p.Guided) risk += .30f * Excess(p) * (1 - .6f * Forgive); if (p.Human) risk *= 1 - Feel.Safe;
            bool miss = Rand(0, 1) < Mathf.Min(risk, .5f);
            if (miss) { if (shot == Shot.Drop || Rand(0, 1) < .5f) { target.z = f * .5f; clear = -9f; } else target.z = f * Rand(10.4f, 12.5f); }      // into the net, or long at the glass
            Vector3 v;
            if (shot == Shot.OwnGlass)
            {   // on purpose against the own back glass, from there high over the net
                if (OwnGlass(from, f, target, out v)) { spin = 0; if (miss) v = new Vector3(v.x, v.y * .8f, v.z * .72f); } else { shot = Shot.Lob; spin = 25; v = Ballistics.Solve(from, target, 9.4f, 2.2f, spin); }
            }
            else if (save) { if (!FromOutside(from, f, target.x, out v)) v = Ballistics.Solve(from, target, 9f, 1f); shot = Shot.Save; spin = 0; Saves++; }
            else
            {
                v = Ballistics.Solve(from, target, speed, clear, spin, side);
                if (kick && !miss && Kick(from, f, p.Human ? p.Aim.x * f : 0, out var big)) { v = big; shot = Shot.Kick; spin = KickSpin; }
                // too late to play forward: use the own back glass
                if (!miss && !over && !p.Guided && depth > 7.6f && stretch > .55f && !(p.Human && shot is Shot.Lob or Shot.Drop or Shot.Spin or Shot.Tween) && Rand(0, 1) < .6f && OwnGlass(from, f, target.x, out var wall)) { v = wall; shot = Shot.OwnGlass; spin = 0; }
            }
            if (depth < 4.5f) AtNet[p.Team]++;
            ClearAsk(p); Launch(p, from, v, spin, shot, side);
        }

        /// <summary>Looks for a smash that bounces in and then leaves over the walls. side chooses the wall; 0 takes any exit.</summary>
        bool Kick(Vector3 from, float f, float side, out Vector3 best)
        {
            best = default; float score = -1e9f;
            for (int k = 0; k < 160; k++)
            {
                var t = new Vector3(side == 0 ? Rand(-4.4f, 4.4f) : Mathf.Sign(side) * Rand(-2f, 4.4f), 0, f * Rand(1.6f, 5.5f)); var d = t - from; float sp = Rand(13f, 38f), time = new Vector2(d.x, d.z).magnitude / sp;
                var v = new Vector3(d.x / time, d.y / time + .5f * BallSim.Gravity * time, d.z / time) * 1.06f; if (v.magnitude > 41f) continue;
                var b = new BallSim { Pos = from, Vel = v, Spin = BallSim.TopSpin(v, KickSpin) }; int n = 0;
                for (int i = 0; i < 330; i++)
                {
                    var e = b.Advance(); if (e == BallEvent.None) continue;
                    if (e == BallEvent.Floor && b.Pos.z * f > 0 && n++ == 0) continue;
                    if (e == BallEvent.Outside && n == 1 && (side == 0 || b.Pos.x * Mathf.Sign(side) > 4.9f && Mathf.Abs(b.Pos.z) < 9.9f)) { float c = -v.magnitude * .05f - Rand(0, 1); if (c > score) { score = c; best = v; } }
                    break;
                }
            }
            return score > -1e8f;
        }

        /// <summary>Launch against the own back glass that still drops into the opponents' court.</summary>
        bool OwnGlass(Vector3 from, float f, float wantX, out Vector3 best)
        {
            best = default; float score = -1e9f;
            for (int k = 0; k < 70; k++)
            {
                var v = new Vector3((wantX - from.x) * Rand(.25f, .6f), Rand(4f, 9f), -f * Rand(9f, 18f)); var b = new BallSim { Pos = from, Vel = v }; bool glass = false;
                for (int i = 0; i < 700; i++)
                {
                    var e = b.Advance(); if (e == BallEvent.None) continue;
                    if (e == BallEvent.Glass && !glass && b.Pos.z * f < 0) { glass = true; continue; }
                    if (e == BallEvent.Floor && glass && b.Pos.z * f > 1f) { float c = -Mathf.Abs(b.Pos.z * f - 7f); if (c > score) { score = c; best = v; } }
                    break;
                }
            }
            return score > -1e8f;
        }

        /// <summary>The same on purpose: the way over the glass that comes down closest to the aim.</summary>
        bool OwnGlass(Vector3 from, float f, Vector3 aim, out Vector3 best)
        {
            best = default; float score = -1e9f, slow = NetTaken(f > 0 ? 0 : 1) ? .005f : -.004f;      // high over opponents at the net, quick otherwise
            for (int k = 0; k < 260; k++)
            {
                // first everywhere, then closer and closer around the best one so far
                bool near = k > 110 && score > -1e8f; float g = Mathf.Lerp(1, .15f, (k - 110) / 150f); var v = near ? best + new Vector3(Rand(-1, 1) * 1.6f, Rand(-1, 1) * 1.2f, Rand(-1, 1) * 2f) * g : new Vector3((aim.x - from.x) * Rand(.3f, 1f), Rand(2.5f, 9.5f), -f * Rand(9f, 21f)); if (v.z * f > -8f) continue; var b = new BallSim { Pos = from, Vel = v }; bool glass = false;
                for (int i = 0; i < 700; i++)
                {
                    var e = b.Advance(); if (e == BallEvent.None) continue;
                    if (e == BallEvent.Glass && !glass && b.Pos.z * f < 0 && Mathf.Abs(b.Pos.z) > BallSim.HalfL - .1f) { glass = true; continue; }
                    if (e == BallEvent.Floor && glass && b.Pos.z * f > 1f) { float c = -Flat(b.Pos - aim) + i * slow; if (c > score) { score = c; best = v; } }
                    break;
                }
            }
            return score > -1e8f;
        }

        /// <summary>A legal return from outside the court: over the side wall or through the door opening, straight into the other half.</summary>
        bool FromOutside(Vector3 from, float f, float wantX, out Vector3 best)
        {
            best = default; float score = -1e9f;
            for (int k = 0; k < 160; k++)
            {
                var t = new Vector3(Rand(-4f, 4f), 0, f * Rand(2f, 8.5f)); var d = t - from; float time = Rand(.45f, 2.1f); var v = new Vector3(d.x / time, d.y / time + .5f * BallSim.Gravity * time, d.z / time) * 1.05f;
                var b = new BallSim { Pos = from, Vel = v, Outside = true };
                for (int i = 0; i < 620; i++)
                {
                    var e = b.Advance(); if (e == BallEvent.None) continue;
                    if (e == BallEvent.Floor && !b.Outside && b.Pos.z * f > .5f) { float c = -Mathf.Abs(b.Pos.x - wantX) - Mathf.Abs(b.Pos.z * f - 6.5f); if (c > score) { score = c; best = v; } }
                    break;
                }
            }
            return score > -1e8f;
        }

        /// <summary>How far a stroke may land from the circle, in metres: small with calm feet at the right place and a good moment.</summary>
        public float Spread(Athlete p)
        {
            if (p.Guided) return Phase == Phase.PreServe || Phase == Phase.Serving ? Mathf.Lerp(.24f, .70f, p.Power) : Wobble(p, Preview(p), 0);
            float away = Phase == Phase.Rally && hitTeam != p.Team && p.Plan.Valid && p.Swing == Swing.None ? Mathf.Clamp01(Flat(p.Pos - p.Plan.Stand) / .6f) : 0;
            return (Precision(p.Preparing ? p.Charge : p.Power, p.Over) + away * .5f) * (Kind(p) ? 1 - .5f * Forgive : 1) * (1 - Feel.Aim);
        }
        void Scatter(ref Vector3 t, float e) { t.x += Gauss() * e; t.z += Gauss() * e; }
        int CountAtNet(int team) { int n = 0; foreach (var o in Players) if (o.Team == team && Mathf.Abs(o.Pos.z) < 4.5f) n++; return n; }

        void Launch(Athlete p, Vector3 from, Vector3 vel, float spin, Shot shot, float side = 0)
        {
            Ball.Pos = from; Ball.Vel = vel; Ball.Spin = BallSim.Twist(vel, spin, side); Ball.Outside = Mathf.Abs(from.x) > BallSim.HalfW || Mathf.Abs(from.z) > BallSim.HalfL; BallHeld = false;
            if (hitTeam != p.Team && RallyHits > 0 && Person(p.Team) != null) Fed(p.Team, p.Human);
            hitTeam = p.Team; bounces = 0; serveFlight = false; flight++; RallyHits++; cord = netTouched = wasOut = false; ownGlass = shot == Shot.OwnGlass; LastShot = shot; LastHitter = p; LastMiss = Miss.None;
            LastKmh = vel.magnitude * 3.6f; FastestKmh = Mathf.Max(FastestKmh, LastKmh);
            foreach (var q in Players) { q.Plan = default; q.wait = Rand(0, .5f); q.from = q.Pos; if (q == p) q.Queued = false; if (q.Team != p.Team) { q.chance = q.asked = q.wrong = q.yours = false; Carry(q); } }
            hitAt = Time; Predict(); if (Drill == Drill.None) { Formation(p, shot); foreach (var q in Players) if (q.Guided && q.Team == p.Team) Follow(q, p); if (!Solo) CrossOver(); }
            // a short lob invites a smash over the side: sometimes one defender waits by the door, ready to run out
            if (shot != Shot.Kick) guard = -1; if (Drill == Drill.None && !Solo && shot == Shot.Lob && Mathf.Abs(Landing.z) < 5.6f && Rand(0, 1) < .2f + .35f * Skill(p)) { var g = Players[p.Team * 2 + (Rand(0, 1) < .5f ? 0 : 1)]; if (!g.Human) guard = g.Index; }
            replan = Time + (.07f + (1 - (p.Team == 0 || Even ? Difficulty : .62f)) * .16f) + (shot == Shot.Drop ? Surprise(1 - p.Team) : shot == Shot.Tween ? LegsSurprise : shot == Shot.Spin ? SpinSurprise : 0) + (Coached[1 - p.Team] ? Reads(p, shot) : 0);           // reaction time of the receiving pair; a soft ball looks like any other until it leaves the racket
            OnHit?.Invoke(p, shot);
        }

        /// <summary>Who goes to the net and who falls back after this shot.</summary>
        void Formation(Athlete p, Shot shot)
        {
            if (Coached[p.Team]) { March(p, shot); return; }
            int t = p.Team, o = 1 - t; float land = Mathf.Abs(Landing.z), depth = Mathf.Abs(p.Pos.z);
            if (Solo && (p.Swing == Swing.Serve || shot == Shot.OwnGlass || shot == Shot.Save)) { attack[t] = attack[o] = false; }
            else if (Solo && !Overhead(p.Swing) && !Volley(p.Swing) && shot != Shot.Lob) attack[t] = depth < 4.4f;      // alone nobody runs forward behind an ordinary ball
            else if (p.Swing == Swing.Serve) { attack[t] = true; attack[o] = false; }
            else if ((shot == Shot.Lob || shot == Shot.OwnGlass && p.Human && p.shot == shot) && land > 6.2f) { attack[t] = true; attack[o] = false; }
            else if (Overhead(p.Swing) || Volley(p.Swing)) attack[t] = true;
            else if (depth < (attack[o] ? 5.2f : 7.6f)) attack[t] = true;
            else if (depth > 7f && attack[o]) attack[t] = false;
        }

        /// <summary>Partners who ended up on each other's half keep the new halves instead of running through each other.</summary>
        void CrossOver()
        {
            for (int t = 0; t < 2; t++) { Athlete a = Players[t * 2], b = Players[t * 2 + 1]; if (a.Pos.x * a.Side < -.7f && (b.Pos.x * b.Side < 0 || Mathf.Abs(b.Pos.x) < .6f) || b.Pos.x * b.Side < -.7f && Mathf.Abs(a.Pos.x) < .6f) { a.Side = -a.Side; b.Side = -b.Side; } }
        }

        // ------------------------------------------------------------------ short memory of where each pair likes to play
        class Habit { public float side, depth = 6.5f, swap = .5f, weight; public int last; }
        readonly Habit[] habits = { new Habit(), new Habit() };
        void Remember(int team, Vector3 land)
        {
            var h = habits[team]; const float keep = .84f; int s = land.x > .5f ? 1 : land.x < -.5f ? -1 : 0; h.weight = h.weight * keep + 1;
            h.side = Mathf.Lerp(h.side, land.x / 4f, 1 - keep); h.depth = Mathf.Lerp(h.depth, Mathf.Abs(land.z), 1 - keep); if (s != 0) { if (h.last != 0) h.swap = Mathf.Lerp(h.swap, s != h.last ? 1 : 0, 1 - keep); h.last = s; }
        }
        /// <summary>Expected landing side of a pair's next ball, -1..1. Zero while there is little evidence.</summary>
        public float Expect(int team)
        {
            var h = habits[team]; float trust = Mathf.Clamp01((h.weight - 1.5f) / 3f), alt = Mathf.Clamp01((h.swap - .6f) / .3f);
            return Mathf.Clamp(Mathf.Lerp(h.side * 1.6f, -h.last * .8f, alt), -1, 1) * trust;
        }

        // ------------------------------------------------------------------ prediction and interception
        BallSim from; float fromT; int fromN; bool fly;      // where the forecast starts, so that it can be made again from a saved match
        void Predict() { from = Ball; fromT = Time; fromN = bounces; fly = true; Foresee(); }
        /// <summary>Seconds until the ball touches the floor, negative when it already has or never will.</summary>
        public float LandsIn { get { if (fly && bounces == 0) foreach (var s in path) if (s.Bounces > 0) return s.T - Time; return -1; } }
        void Foresee()
        {
            path.Clear(); var b = from; int n = fromN; bool glass = false, first = n == 0; if (first) Landing = b.Pos;
            for (int i = 1; i < 240 * 6; i++)
            {
                var e = b.Advance();
                if (e == BallEvent.Floor) { if (++n == 1 && first) Landing = b.Pos; if (n == 2) break; }
                if (e == BallEvent.Glass && n == 1 && Mathf.Abs(b.Pos.z) > BallSim.HalfL - .1f) glass = true;        // the back wall; a side wall alone does not count
                if (e == BallEvent.Dead || b.Outside && (n == 0 || Mathf.Abs(b.Pos.z) > BallSim.HalfL)) break;
                if (i % 4 == 0) path.Add(new Sample { T = fromT + i * BallSim.Step, Pos = b.Pos, Bounces = n, Glass = glass, Out = b.Outside, Falling = b.Vel.y < 0 });
            }
        }

        static bool Fits(Ask a, Swing s, bool glass) => a switch { Ask.Forehand => s == Swing.Forehand || s == Swing.VolleyF, Ask.Backhand => s == Swing.Backhand || s == Swing.VolleyB, Ask.Lob => s != Swing.Smash, Ask.Drop => s != Swing.Smash, Ask.Smash => s == Swing.Smash, Ask.Bandeja => s == Swing.Bandeja && !glass, Ask.Bajada => s == Swing.Bandeja && glass, Ask.Spin => s == Swing.Forehand || s == Swing.Backhand, Ask.Wall => s == Swing.Forehand || s == Swing.Backhand, Ask.Legs => s == Swing.Tween, _ => true };

        /// <summary>A person runs alone until a shot button is down. Without one nobody carries them to the ball.</summary>
        bool Runs(Athlete p) => p.Human && !p.AutoMove && !p.Guided;
        /// <summary>From the press until the stroke the legs take the player to the ball by themselves, and both hands are free for the aim.</summary>
        public bool Carries(Athlete p) => Runs(p) && p.Armed && Phase == Phase.Rally && hitTeam != p.Team && p.Plan.Valid && p.Plan.Flight == flight;
        /// <summary>Speed towards a place without help: the full speed while the person really runs that way, otherwise small steps.</summary>
        float Steps(Athlete p, Vector3 to) { if (!Runs(p) || p.Armed && hitTeam != p.Team || p.Swing != Swing.None && !p.SwingHit) return Top(p); var m = input[p.Index].Move; var d = to - p.Pos; d.y = 0; return m.sqrMagnitude > .09f && Vector2.Dot(m, new Vector2(d.x, d.z)) * p.Forward > .35f * m.magnitude * d.magnitude ? Top(p) * Mathf.Min(1, m.magnitude) : Feet; }
        /// <summary>How fast the feet correct the last steps by themselves.</summary>
        float Feet => Easy || Drill != Drill.None ? 2.4f : 1.1f + .8f * Forgive;

        /// <summary>Checks every coming ball position the player could meet, with the running time to get there, and returns the best.
        /// own: only what a person reaches with the present run and small steps; otherwise also what they could still run to.</summary>
        public Plan Intercept(Athlete p, Ask ask = Ask.Any, float within = 9f, float from = .06f, bool own = false)
        {
            if (p.Away) return default; float grace = Kind(p) ? .12f * Forgive : 0, top = Top(p); if (Runs(p) && !own) { grace -= .12f; top *= .88f; } if (p.Guided) grace = -.03f;      // the feet are on their own: promise only what they keep
            bool turned = Backwards(ask); var best = new Plan { Cost = 1e9f }; float facing = FaceNet(p) + (turned ? 180 : 0), spinRound = turned ? Mathf.Abs(Mathf.DeltaAngle(p.Yaw, facing)) / 620 : 0;
            for (int i = 0; i < path.Count; i += within < 1 ? 1 : 2)
            {
                var s = path[i]; float left = s.T - Time;
                if (left < from || s.Pos.z * p.Forward > -.2f || serveFlight && s.Bounces == 0) continue;
                if (left > within) break;
                float net = Mathf.Abs(s.Pos.z); if (s.Out && (Mathf.Abs(s.Pos.x) < 5.35f || Mathf.Abs(s.Pos.x) > 12.3f || net > 9.4f)) continue;
                for (int j = ask == Ask.Legs ? 4 : 0; j < (ask == Ask.Legs ? 5 : 4); j++)
                {
                    // out of the air: volley or overhead; after the bounce: ground stroke or, when the ball sits up, overhead
                    int k = j == 0 ? s.Bounces == 0 ? (int)Swing.VolleyF : (int)Swing.Forehand : j == 1 ? s.Bounces == 0 ? (int)Swing.VolleyB : (int)Swing.Backhand : j == 2 ? (int)Swing.Smash : j == 3 ? (int)Swing.Bandeja : (int)Swing.Tween;
                    if (!Fits(ask, (Swing)k, s.Glass)) continue;
                    var off = ContactOffset[k]; float dy = s.Pos.y - off.y; bool over = j == 2 || j == 3; if (j == 2 && s.Out) continue;
                    if (turned && (s.Out || s.Bounces == 0)) continue; if (ask == Ask.Wall && net < WallDepth) continue;
                    if (k == (int)Swing.Smash) { if (dy < -.4f || dy > .3f || net > 5.8f) continue; }
                    else if (k == (int)Swing.Bandeja) { if (s.Pos.y < 1.53f || s.Pos.y > 2.14f || !s.Out && (s.Glass ? net < 4.5f || s.Pos.y < 1.6f : s.Bounces > 0 || !s.Falling || net < 3.2f || net > 8.4f)) continue; }
                    else if (j == 4) { if (!s.Falling || s.Pos.y < .24f || s.Pos.y > .58f || net < 1.5f) continue; }      // a low ball that has already passed
                    else if (s.Pos.y < .16f || dy > .5f) continue;
                    if (!over && s.Bounces == 0 && net > 6.4f) continue;           // nobody volleys from the back wall
                    // stand so that shoulder, arm and racket really get there
                    var sh = ShoulderOffset[k]; sh.y = Mathf.Clamp(s.Pos.y + .55f, sh.y - KneeBend, sh.y); float up = s.Pos.y - sh.y, room = .90f * .90f - up * up; if (room < .02f) continue;
                    var flat = new Vector3(off.x - sh.x, 0, off.z - sh.z); float h = flat.magnitude, max = Mathf.Sqrt(room); if (h > max) flat *= max / h;
                    var stand = s.Pos - Turn(new Vector3(sh.x + flat.x, 0, sh.z + flat.z), facing); stand.y = 0;
                    float back = -stand.z * p.Forward; if (back > 9.55f || back < .25f || (s.Out ? Mathf.Abs(stand.x) < 5.35f || Mathf.Abs(stand.x) > 12f : Mathf.Abs(stand.x) > 4.65f)) continue;
                    float dist = Way(p, stand), late = Mathf.Max(0, dist - .25f) / (own ? Steps(p, stand) : top) + .16f * Mathf.Clamp01(dist) - left - grace, leadLate = ContactTime[k] * (1 - FromPrep * p.Prep) / FastSwing - left; if (turned) leadLate = Mathf.Max(leadLate, spinRound - left);
                    float cost = Away(p, stand) + Mathf.Abs(dy) * 1.6f + dist * .3f + left * Hurry + (j == 1 ? .15f : 0) + (over ? .1f : 0) + (s.Out ? 1f : 0); if (j == 2 && ask == Ask.Any && Runs(p) && !(Drill is Drill.Smash or Drill.Bandeja or Drill.Bajada or Drill.Por3)) cost += 2.6f;      // the smash has its own button
                    if (k == (int)Swing.Smash) cost += Mathf.Max(0, net - 2.2f) * .45f - left * (Hurry - .3f) - 1.1f;       // step in: a smash is worth a moment, and near the net it can leave the court
                    if (s.Bounces == 0 && !over && (p.Guided ? Mathf.Abs(p.Pos.z) < 4.8f : Up(p))) cost -= 1.4f;       // hold the net
                    if (Coached[p.Team] && !p.Human) cost += Lesson(p, (Swing)k, s, net, dist);
                    if (late > 0) cost += 6 + late * 14;
                    if (leadLate > 0) cost += 3 + leadLate * 20;
                    if (cost < best.Cost) best = new Plan { Valid = true, Reachable = late <= 0 && leadLate <= 0, Swing = (Swing)k, Time = s.T, Ball = s.Pos, Stand = stand, Cost = cost, Flight = flight, Glass = s.Glass, Out = s.Out, Turned = turned };
                }
            }
            return best;
        }

        void Assign()
        {
            int team = 1 - hitTeam; Athlete a = Players[team * 2], b = Players[team * 2 + 1]; if (Drill != Drill.None && team == 1) return;
            foreach (var p in new[] { a, b }) if (p.Swing != Swing.None && !p.SwingHit && p.Plan.Flight == flight) return;       // keep a committed swing
            Plan pa = Meet(a), pb = Meet(b);
            if (a.Human && (Runs(a) ? Intercept(a, Ask.Any, 9, .06f, true) : pa).Reachable) a.chance = true; if (b.Human && (Runs(b) ? Intercept(b, Ask.Any, 9, .06f, true) : pb).Reachable) b.chance = true;
            if (Solo) { a.Plan = pa.Valid ? pa : default; a.yours = true; return; }
            if (Drill != Drill.None) { var wish = Intercept(a, Drill == Drill.Bandeja ? Ask.Bandeja : Drill == Drill.Bajada ? Ask.Bajada : Drill == Drill.Spin ? Ask.Spin : Drill == Drill.Wall ? Ask.Wall : Drill == Drill.Legs ? Ask.Legs : Easy ? Ask.Any : Ask.Smash); a.Plan = wish.Reachable ? wish : pa; return; }
            if (Leaves(a, pa)) pa.Cost += 2.5f; if (Leaves(b, pb)) pb.Cost += 2.5f;
            if (pa.Valid) pa.Cost += SideBias(a, pa); if (pb.Valid) pb.Cost += SideBias(b, pb);
            if (Share > 0) { if (Person(team) == a) pa.Cost -= Yours; else if (Person(team) == b) pb.Cost -= Yours; }      // a ball between the two belongs to the person
            // the closer the ball, the less the pair changes its mind
            if (a.Plan.Valid && a.Plan.Flight == flight) pa.Cost -= Hold(a.Plan); if (b.Plan.Valid && b.Plan.Flight == flight) pb.Cost -= Hold(b.Plan);
            bool first = pa.Valid && (!pb.Valid || pa.Cost <= pb.Cost);
            // a human who already loads gets any ball they can reach; the partner stays out of the way
            if (a.Human && a.Armed && pa.Reachable) first = true; else if (b.Human && b.Armed && pb.Reachable) first = false;
            a.Plan = first ? pa : default; b.Plan = !first && pb.Valid ? pb : default; if (a.Plan.Reachable || b.Plan.Reachable) { a.yours = first; b.yours = !first; }      // whose ball it was, for the message after the point
        }
        /// <summary>Whoever holds the button of a stroke with the back to the net is shown the place for that stroke, when there is one.</summary>
        Plan Meet(Athlete p) { if (p.Human && p.Armed && p.Ask != Ask.Any) { var q = Intercept(p, p.Ask); if (q.Valid && (q.Reachable || !p.Guided && Backwards(p.Ask))) return q; } return Intercept(p); }
        /// <summary>A person who runs away from the ball leaves it to the partner.</summary>
        bool Leaves(Athlete p, Plan q) { if (!p.Human || p.AutoMove || p.Armed || !q.Valid) return false; var d = q.Stand - p.Pos; var m = p.Guided ? !p.HasGoal || p.goalFlight != flight ? Vector2.zero : new Vector2(p.Goal.x - p.Pos.x, p.Goal.z - p.Pos.z) * p.Forward : input[p.Index].Move; return m.magnitude > .5f && Flat(d) > .6f && Vector2.Dot(m.normalized, new Vector2(d.x, d.z).normalized * p.Forward) < -.25f; }
        float Hold(Plan q) => q.Time - Time < .55f ? 3f : .8f;
        static float SideBias(Athlete p, Plan q) => q.Ball.x * p.Side < -.3f ? 1.2f : 0f;

        // ------------------------------------------------------------------ movement
        const float DoorIn = 4.45f, DoorOut = 5.65f, DoorZ = .58f;
        static bool AtDoor(Vector3 v) => Mathf.Abs(v.z) < .95f;
        /// <summary>Running distance, through the door beside the net when one end is outside.</summary>
        float Way(Athlete p, Vector3 to)
        {
            bool a = Mathf.Abs(p.Pos.x) > 5f, b = Mathf.Abs(to.x) > 5f; if (a == b) return Flat(to - p.Pos);
            float s = Mathf.Sign(a ? p.Pos.x : to.x); Vector3 i = new Vector3(s * DoorIn, 0, -p.Forward * DoorZ), o = new Vector3(s * DoorOut, 0, -p.Forward * DoorZ); return Flat(p.Pos - (a ? o : i)) + (DoorOut - DoorIn) + Flat(to - (a ? i : o));
        }
        Vector3 Route(Athlete p, Vector3 to)
        {
            bool a = Mathf.Abs(p.Pos.x) > 5f, b = Mathf.Abs(to.x) > 5f; float s = Mathf.Sign(Mathf.Abs(p.Pos.x) > 4.7f ? p.Pos.x : to.x), dz = -p.Forward * DoorZ;
            if (a != b) return AtDoor(p.Pos) && Mathf.Abs(p.Pos.x) > 4.2f ? new Vector3(s * (b ? DoorOut : DoorIn), 0, dz) : new Vector3(s * (a ? DoorOut : DoorIn), 0, dz);
            return Mathf.Abs(p.Pos.x) > 4.7f && !b && !a ? new Vector3(s * DoorIn, 0, dz) : Mathf.Abs(p.Pos.x) < 5.35f && a ? new Vector3(s * DoorOut, 0, dz) : to;
        }

        void Move(Athlete p, float dt)
        {
            if (p.Away) { p.Pos = StartSpot(p); p.Velocity = Vector3.zero; return; }
            Vector3 want; bool hasPlan = p.Plan.Valid && p.Plan.Flight == flight && Phase == Phase.Rally; var was = p.Pos; bool locked = p.Swing != Swing.None && (!p.SwingHit || p.SwingTime < ContactTime[(int)p.Swing] + .05f);      // free to run right after contact
            if (locked)
            {
                if (hasPlan && !p.SwingHit)
                {   // last steps into the contact position, never faster than running
                    float left = Mathf.Max(.02f, p.Plan.Time - Time); var d = Route(p, p.Plan.Stand) - p.Pos; d.y = 0;
                    want = Vector3.ClampMagnitude(d / left, Steps(p, p.Plan.Stand)); p.Velocity = Vector3.MoveTowards(p.Velocity, want, 45 * dt);
                }
                else p.Velocity = Vector3.MoveTowards(p.Velocity, Vector3.zero, 18 * dt);
            }
            else
            {
                bool walk = Phase == Phase.PreServe || Phase == Phase.PointOver || Phase == Phase.MatchOver; float far = 0; var mv = input[p.Index].Move;
                if (Carries(p))
                {   // the button is down: run to the ball, arrive with a last short step and wait there
                    var d = Route(p, p.Plan.Stand) - p.Pos; d.y = 0; float m = far = Way(p, p.Plan.Stand), near = d.magnitude; want = m < .05f || near < .02f ? Vector3.zero : d / near * Mathf.Min(Top(p), Mathf.Min(m * 9f, Mathf.Sqrt(36f * m)));
                }
                else if (p.Human && !p.AutoMove && Phase == Phase.Rally && mv.sqrMagnitude > .02f)
                { want = Vector3.ClampMagnitude(new Vector3(mv.x, 0, mv.y), 1) * (Top(p) * p.Forward); far = 3f; }
                else if (Runs(p) && Phase == Phase.Rally)
                {   // no direction, no run: only a loaded shot settles the feet when the right place is close
                    var d = p.Plan.Stand - p.Pos; d.y = 0; want = hasPlan && p.Armed && d.magnitude < .9f ? Vector3.ClampMagnitude(d * 6, Feet) : Vector3.zero;
                }
                else
                {
                    if (hasPlan && p.HasGoal && !p.Queued && p.goalFlight != flight) p.HasGoal = false;      // the ball comes first
                    Vector3 goal = walk || Phase == Phase.Serving ? Waiting(p) : hasPlan ? p.Plan.Stand : p.Guided ? Guided(p) : Tactical(p);
                    if (!p.Guided && LastShot == Shot.Drop && Phase == Phase.Rally && hitTeam != p.Team && !p.Plan.Valid && !Players[p.Index ^ 1].Plan.Valid) goal = p.Pos;      // caught by a soft ball: nobody runs on while still guessing
                    if (Phase == Phase.PointOver || Phase == Phase.MatchOver) goal = Drill != Drill.None ? p.Pos : Between(p);
                    float m = far = Way(p, goal); var d = Route(p, goal) - p.Pos; d.y = 0; float near = d.magnitude;
                    float pace = walk ? Phase == Phase.PreServe ? JogSpeed : WalkSpeed : hasPlan ? NeedSpeed(p, m) : p.Guided ? Pace(p, goal) : RunMax * Mathf.Lerp(.5f, .95f, Mathf.Clamp01((m - .4f) / 1.6f));
                    want = m < .07f || near < .02f ? Vector3.zero : d / near * Mathf.Min(pace, Mathf.Min(m * 9f, Mathf.Sqrt(36f * m)));
                }
                float now = Flat(p.Velocity);
                float push = want.magnitude < now ? Brake * .9f : Accel * Mathf.Lerp(1.05f, .62f, now / RunMax); p.Velocity = Vector3.MoveTowards(p.Velocity, want, push * (p.Human ? 1.3f : 1f) * dt);      // quick off the mark, slower to gain the last of the speed: a body has weight
                // short distances: side steps facing the net. Long ones: turn and run
                if (walk) p.Running = far > .8f; else if (p.Running) p.Running = far > .9f && now > 1.2f; else p.Running = far > 1.8f && now > 2.1f;
            }
            if (locked) p.Running = false;
            p.Pos += p.Velocity * dt; Walls(p, was);
            // teammates do not overlap
            var mate = Players[p.Index ^ 1]; var gap = p.Pos - mate.Pos; gap.y = 0;
            float apart = gap.magnitude; if (!mate.Away && apart < .95f && (!locked || p.SwingHit) && !p.Outdoors) { was = p.Pos; p.Pos += (gap.sqrMagnitude > 1e-4f ? gap.normalized : new Vector3(p.Side, 0, 0)) * dt * Mathf.Lerp(8f, 1.5f, apart / .95f); Walls(p, was); }

            float yaw = FaceNet(p); var v = p.Velocity; v.y = 0; bool round = p.Swing != Swing.None ? p.Turned && p.SwingTime < ContactTime[(int)p.Swing] + .30f : hasPlan && p.Plan.Turned && p.Armed && p.Plan.Time - Time < .9f;
            if (round) yaw += 180;      // the back to the net
            else if (!locked && p.Running && v.magnitude > .5f)
            {
                float move = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, off = Mathf.DeltaAngle(yaw, move);
                bool soon = hasPlan && p.Plan.Time - Time < .75f;                        // open up again before the stroke
                yaw += Phase == Phase.Rally ? Mathf.Clamp(off, soon ? -70f : -135f, soon ? 70f : 135f) : off;
            }
            else if (Phase == Phase.Rally && !BallHeld && !locked && !(hasPlan && p.Plan.Time - Time < .5f))
            {   // chest follows the ball
                var b = Ball.Pos - p.Pos; yaw += Mathf.Clamp(Mathf.DeltaAngle(yaw, Mathf.Atan2(b.x, b.z) * Mathf.Rad2Deg), -38f, 38f);
            }
            else if ((Phase == Phase.PointOver || Phase == Phase.MatchOver) && Drill == Drill.None && phaseTime > .2f && !mate.Away)
            {   // open up towards the partner between points
                var b = mate.Pos - p.Pos; yaw += Mathf.Clamp(Mathf.DeltaAngle(yaw, Mathf.Atan2(b.x, b.z) * Mathf.Rad2Deg), -65f, 65f);
            }
            // the body turns with inertia instead of at a constant rate
            float w = Phase == Phase.Rally || Phase == Phase.Serving ? 19f : 11f; p.turn += (w * w * Mathf.DeltaAngle(p.Yaw, yaw) - 2 * w * p.turn) * dt; p.turn = Mathf.Clamp(p.turn, -760f, 760f); p.Yaw += p.turn * dt;
        }

        /// <summary>Players leave the court only through a door.</summary>
        static void Walls(Athlete p, Vector3 was)
        {
            float back = Mathf.Clamp(-p.Pos.z * p.Forward, .22f, 9.6f), x = p.Pos.x, ax = Mathf.Abs(x), sx = Mathf.Sign(x); bool passage = Mathf.Abs(was.x) > 4.65f && Mathf.Abs(was.x) < 5.35f || AtDoor(was);
            if (Mathf.Abs(was.x) >= 5.35f) { ax = Mathf.Clamp(ax, AtDoor(was) ? 0 : 5.35f, 12f); back = Mathf.Min(back, 9.4f); }
            else if (!passage) ax = Mathf.Min(ax, 4.65f); else if (ax > 4.65f && ax < 5.35f) back = Mathf.Clamp(back, .22f, .93f);
            p.Pos = new Vector3(sx * Mathf.Min(ax, 12f), 0, -p.Forward * back);
        }

        // no need to sprint when there is time: arrive a little early
        float NeedSpeed(Athlete p, float dist) => p.Guided ? Mathf.Clamp(dist / Mathf.Max(.05f, p.Plan.Time - Time - .6f), JogSpeed, Top(p)) : Mathf.Clamp(dist / Mathf.Max(.05f, p.Plan.Time - Time - .35f), 1.2f, Top(p));

        // after a point the partners walk to each other
        Vector3 Between(Athlete p)
        {
            if (phaseTime < .25f || !gameEnded || Solo) return p.Pos;
            var mate = Players[p.Index ^ 1]; if (mate.Outdoors != p.Outdoors) return p.Outdoors ? new Vector3(Mathf.Sign(p.Pos.x) * 3.5f, 0, -p.Forward * 1.5f) : p.Pos;
            var mid = (p.Pos + mate.Pos) * .5f; var d = p.Pos - mate.Pos; d.y = 0; d = d.sqrMagnitude > .01f ? d.normalized : new Vector3(p.Side, 0, 0);
            return Flat(p.Pos - mate.Pos) > 5.5f ? p.Pos + (mid - p.Pos) * .5f : mid + d * .55f;
        }

        int guard = -1;
        Vector3 Tactical(Athlete p)
        {
            if (p.Index == guard)
            {   // wait beside the door; when the smash is being hit, run out before the ball does
                bool smash = LastShot == Shot.Kick; foreach (var o in Players) if (o.Team != p.Team && o.Plan.Valid && o.Plan.Swing == Swing.Smash && o.Plan.Reachable && o.Plan.Time - Time < 1.1f) smash = true;
                return smash ? new Vector3(p.Side * 6f, 0, -p.Forward * 2.6f) : new Vector3(p.Side * 4.1f, 0, -p.Forward * 1.3f);
            }
            if (Drill != Drill.None) return p.Team == 0 && p.Index == 0 && hitTeam == 0 ? p.Pos : StartSpot(p);
            if (Coached[p.Team]) return Waits(p);
            if (Solo) return Alone(p);
            // the pair moves as one unit: up and down together, and sideways with the ball
            bool ours = hitTeam == p.Team; float ballX = ours ? Landing.x : Ball.Pos.x, z = Up(p) ? 3.0f : 7.9f; var h = habits[1 - p.Team];
            if (!ours && Mathf.Abs(Landing.z) > 6.8f && Landing.z * p.Forward < 0 && LastShot == Shot.Lob) z = 6.9f;
            if (Phase == Phase.Rally && RallyHits == 1 && p.Team != Server.Team) z = StartSpot(p).z * -p.Forward;
            else if (ours && z < 4)
            {   // at the net: give ground when a smash is coming, close in on a low ball
                foreach (var o in Players) if (o.Team != p.Team && o.Plan.Valid && o.Plan.Flight == flight) { if (o.Plan.Swing == Swing.Smash) z = 5.4f; else if (o.Plan.Ball.y < .8f && Mathf.Abs(o.Plan.Ball.z) > 5) z = 2.4f; ballX = Mathf.Lerp(ballX, o.Plan.Ball.x, .7f); }
            }
            else if (ours && !Up(p) && h.weight > 3) z += Mathf.Clamp((h.depth - 6.5f) * .25f, -.5f, .3f);
            float x = p.Side * 2.1f + ballX * .30f; if (ours && RallyHits > 1) x += Expect(1 - p.Team) * .45f;           // lean slightly towards their habit
            var mate = Players[p.Index ^ 1]; if (mate.Plan.Valid && mate.Pos.x * p.Side > -.4f) x = Mathf.Lerp(x, -mate.Pos.x * .3f, .5f);     // cover the middle a partner has left
            x += Drift(p, 0); z += Drift(p, 2.1f); return new Vector3(Mathf.Clamp(x, -4.2f, 4.2f), 0, -p.Forward * z);
        }
        /// <summary>Nobody waits on one spot like a statue: now and then a short step to another place nearby, each player in an own rhythm. Whole steps, because slow creeping would make the shoes slide.</summary>
        float Drift(Athlete p, float axis) { uint k = (uint)(int)(Time / (1.05f + .13f * p.Index) + p.Index * .37f), h = (k * 73856093u ^ (uint)(p.Index + 1) * 19349663u ^ (axis > 0 ? 83492791u : 0u)) * 2654435761u; return ((h >> 16) / 65535f - .5f) * .62f; }

        /// <summary>One against one: back to the place from where every answer can still be reached, a little towards the side of the ball.</summary>
        Vector3 Alone(Athlete p)
        {
            bool ours = hitTeam == p.Team; float ballX = ours ? Landing.x : Ball.Pos.x, z = Up(p) ? 3.4f : SoloDeep; var o = Players[2 - p.Index];
            if (Phase == Phase.Rally && RallyHits == 1 && p.Team != Server.Team) return StartSpot(p);
            if (ours && o.Plan.Valid && o.Plan.Flight == flight) { ballX = Mathf.Lerp(ballX, o.Plan.Ball.x, .7f); if (Up(p) && o.Plan.Swing == Swing.Smash) z = 5.6f; }
            float x = ballX * (Up(p) ? .30f : .16f) + (ours && RallyHits > 1 ? Expect(1 - p.Team) * .35f : 0); x += Drift(p, 0); z += Drift(p, 2.1f); return new Vector3(Mathf.Clamp(x, -2.6f, 2.6f), 0, -p.Forward * z);
        }
        /// <summary>How the computer plays alone: how much a lob over a player at the net is worth, how sharply it looks for the open side, how close to the walls, where it waits, and how seldom it plays a lob or a short ball to somebody at the back.</summary>
        public float SoloLob = 1.6f, SoloRoom = 4f, SoloWide = 3f, SoloDeep = 6.9f, SoloSame = .4f;

        // ------------------------------------------------------------------ rules
        void Referee(BallEvent e)
        {
            if (e == BallEvent.None) return;
            OnContact?.Invoke(e, Ball.Pos, Ball.Vel.magnitude);
            if (Phase != Phase.Rally) return;
            int side = Ball.Pos.z < 0 ? 0 : 1, other = 1 - hitTeam;
            switch (e)
            {
                case BallEvent.Floor:
                    if (Ball.Outside) { if (bounces > 0) End(hitTeam, PointReason.OverSide); else Lose(PointReason.Out); }
                    else if (side == hitTeam) { if (bounces > 0) End(hitTeam, PointReason.DoubleBounce); else Lose(netTouched ? PointReason.IntoNet : PointReason.OwnSide); }
                    else if (++bounces == 1)
                    {
                        if (serveFlight) { if (!InServiceBox(Ball.Pos)) Lose(PointReason.Out); else if (cord) { Lets++; OnLet?.Invoke(); SetupPoint(false); } }
                        else if (Drill == Drill.None) Remember(hitTeam, Ball.Pos); else if (hitTeam == 0) landed = Ball.Pos;
                    }
                    else End(hitTeam, wasOut ? PointReason.OverSide : PointReason.DoubleBounce);
                    break;
                case BallEvent.Net: netTouched = true; break;
                case BallEvent.Cord: cord = true; break;
                case BallEvent.Glass: if (bounces == 0 && side == other) Lose(PointReason.WallFirst); break;
                case BallEvent.Mesh: if (bounces == 0 && !(ownGlass && side == hitTeam) || serveFlight && bounces == 1) Lose(bounces == 0 ? PointReason.WallFirst : PointReason.Out); break;
                case BallEvent.Dead: if (bounces == 0) Lose(PointReason.Out); else End(hitTeam, Mathf.Abs(Ball.Pos.z) > BallSim.HalfL ? PointReason.OverBack : PointReason.OverSide); break;
                case BallEvent.Outside:
                    if (bounces == 0) { Lose(PointReason.Out); break; }
                    bool behind = Mathf.Abs(Ball.Pos.z) > BallSim.HalfL - .1f; wasOut = true;
                    if (serveFlight) End(hitTeam, PointReason.DoubleBounce); else if (behind || Drill != Drill.None || !SomebodyCanSave(other)) End(hitTeam, behind ? PointReason.OverBack : PointReason.OverSide);
                    break;
            }
            if (e != BallEvent.Net) netTouched = false;
        }

        /// <summary>The ball left over the side after a good bounce. Play goes on only if a player can still run out and meet it.</summary>
        bool SomebodyCanSave(int team)
        {
            Predict(); Plan a = Intercept(Players[team * 2]), b = Intercept(Players[team * 2 + 1]); return a.Reachable || b.Reachable;
        }

        bool InServiceBox(Vector3 p) => Mathf.Abs(p.z) <= 6.98f && p.x * -serveSide >= -.03f;

        void Lose(PointReason r)
        {
            if (!serveFlight) { End(1 - hitTeam, r); return; }
            if (!SecondServe) { SecondServe = true; Faults++; OnFault?.Invoke(); SetupPoint(false); return; }
            End(1 - hitTeam, PointReason.DoubleFault);
        }

        void End(int team, PointReason r)
        {
            var person = Person(1 - hitTeam); if (person != null && team == hitTeam && Phase == Phase.Rally) Fed(1 - hitTeam, person.Plan.Valid);
            LastPointTeam = team; LastReason = r; Phase = Phase.PointOver; phaseTime = 0;
            foreach (var p in Players)
            {   // a reachable ball the human let pass without trying
                if (p.Human && p.Team != hitTeam && team == hitTeam && p.chance && !p.asked && !p.Preparing && (p.yours || Drill != Drill.None)) Report(p, Miss.NoSwing);
                else if (p.Human && p.Team != hitTeam && team == hitTeam && p.Preparing && p.chance) Report(p, Miss.TooLate);
                else if (p.Human && !p.AutoMove && p.Team != hitTeam && team == hitTeam && !p.chance && !p.asked && (p.yours || Drill != Drill.None)) Report(p, Miss.OutOfReach);
                p.Plan = default; ClearAsk(p);
            }
            if (Drill != Drill.None) { FinishDrill(r); return; }
            if (team == hitTeam && !serveFlight) Winners[team]++; else if (team != hitTeam) Errors[1 - team]++; LongestRally = Mathf.Max(LongestRally, RallyHits);
            bool game = gameEnded = Score.Win(team); SecondServe = false; PointsDone++; OnPoint?.Invoke(team, r, game);
        }

        /// <summary>Gives the point to a team at once. Only the automatic check uses it.</summary>
        public void Award(int team) { if (Score.Winner < 0) { hitTeam = team; End(team, PointReason.DoubleBounce); } }

        // ------------------------------------------------------------------ practice: the same ball again and again
        public struct DrillResult { public bool Hit, Good; public Shot Shot; public float Kmh; public Vector3 Landing; public Miss Miss; public PointReason End; }
        Vector3 landed; int feeds; bool Easy => Drill == Drill.Ground || Drill == Drill.Targets;
        /// <summary>The mark to hit in the target challenge.</summary>
        public Vector3 Target { get; private set; }
        public int DrillTries { get; private set; } public int DrillGood { get; private set; }
        Vector3 DrillSpot(Athlete p) => p.Index == 0 ? new Vector3(1.2f, 0, Drill == Drill.Bajada ? -7.4f : Drill == Drill.Bandeja ? -4.6f : Drill == Drill.Por3 ? -2.8f : Drill == Drill.Wall ? -6.9f : Drill == Drill.Legs ? -6.4f : Easy || Drill == Drill.Spin ? -7f : -3.4f) : p.Index == 1 ? new Vector3(-3.6f, 0, -8.6f) : new Vector3(p.Index == 2 ? -3.8f : 3.8f, 0, 8.8f);
        void FeedBall()
        {
            var a = Players[2]; var from = new Vector3(Rand(-1.5f, 1.5f), 1.1f, 6.5f); float x = Rand(-.6f, 1.8f), z = Drill switch { Drill.Bajada => -Rand(7.0f, 7.7f), Drill.Bandeja => -Rand(7.4f, 8.2f), Drill.Por3 => -Rand(3.9f, 4.5f), _ => -Rand(4.6f, 5.4f) }, up = Drill == Drill.Bajada ? 3.4f : 3.0f; feeds++; landed = Vector3.zero;
            if (Easy) { z = -Rand(4.6f, 5.6f); x = Rand(.2f, 2.2f); up = 1.5f; if (Drill == Drill.Targets) { x = Rand(-1.8f, 3f); Target = new Vector3(Rand(-3.6f, 3.6f), 0, Rand(2.6f, 8.6f)); } }
            if (Drill == Drill.Spin) { z = -Rand(4.6f, 5.6f); x = Rand(.4f, 2f); up = 1.5f; } else if (Drill == Drill.Wall) { z = -Rand(7.2f, 7.8f); x = Rand(.4f, 1.8f); up = 2.2f; } else if (Drill == Drill.Legs) { z = -Rand(3.4f, 4.1f); x = Rand(.5f, 1.9f); up = 2.4f; }
            Phase = Phase.Rally; RallyHits = 0; Launch(a, from, Ballistics.Solve(from, new Vector3(x, 0, z), 7.5f, up), 0, Shot.Lob); hitTeam = 1; replan = Time;
        }
        void FinishDrill(PointReason r)
        {
            bool hit = hitTeam == 0, inside = hit && landed.z > 0; var s = LastShot;
            bool good = inside && (Drill switch { Drill.Smash => s == Shot.Smash || s == Shot.Kick, Drill.Bandeja => s == Shot.Bandeja, Drill.Bajada => s == Shot.Bajada, Drill.Ground => true, Drill.Spin => s == Shot.Spin, Drill.Wall => s == Shot.OwnGlass, Drill.Legs => s == Shot.Tween, Drill.Targets => Flat(landed - Target) < 1.3f, _ => r == PointReason.OverSide });
            DrillTries++; if (good) DrillGood++; OnDrill?.Invoke(new DrillResult { Hit = hit, Good = good, Shot = s, Kmh = LastKmh, Landing = landed, Miss = LastMiss, End = r });
        }

        /// <summary>How long the pair needs to understand that a soft ball is coming. People do that themselves; for them this is only the estimate of the mark.</summary>
        float Surprise(int team) => Mathf.Lerp(.55f, .42f, team == 1 || Even ? Difficulty : .62f);
        /// <summary>For the mark of a soft shot: how many seconds the nearest opponent would be too late (above 0: nobody gets there), if the ball
        /// were struck now from the given point. Looks at a copy of the ball, so the match does not change.</summary>
        public float Safe(Athlete p, Vector3 at, Vector3 mark)
        {
            var v = Ballistics.Solve(at, mark, DropSpeed, DropClear, DropSpin); var b = new BallSim { Pos = at, Vel = v, Spin = BallSim.TopSpin(v, DropSpin) }; float best = 9; int n = 0; Vector3 land = mark;
            for (int i = 0; i < 1000; i++)
            {
                var e = b.Advance(); if (e == BallEvent.Floor && ++n == 2 || b.Outside) break; if (n == 0 || b.Pos.y < .16f && b.Vel.y < 0 || i % 4 != 0) continue;
                foreach (var o in Players) if (o.Team != p.Team && !o.Away) { float t = i * BallSim.Step - Surprise(o.Team) - .12f; var to = b.Pos; to.y = 0; best = Mathf.Min(best, Mathf.Max(0, Flat(o.Pos + o.Velocity * .2f - to) - 1.1f) / Top(o) + .16f - t); }
            }
            return best;
        }

        // ------------------------------------------------------------------ helpers
        static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);
        public static Vector3 Turn(Vector3 v, float yaw)
        {
            float a = yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return new Vector3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c);
        }
    }
}
