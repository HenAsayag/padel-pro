using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Padel
{
    /// <summary>Playing by taps and swipes, with fingers or the mouse. A tap on the own court sends the player there. A swipe is the stroke: its direction is the direction of the ball, its length the depth,
    /// its pace the power; a curved one is a lob, a short slow one a soft shot. The player runs to the ball alone and swings when it arrives. The disc around the feet tells how much that stroke can be.
    /// A key or a gamepad brings the other controls back.</summary>
    public partial class Game
    {
        readonly SwipePad thumbs = new SwipePad(); GroundMarks ground; SwipeInk ink; bool thumb = true, marked, swipedBall; int swipeHits, tapTips, chanceTips, curveTips; float swingShown; string named = "";
        /// <summary>Taps and swipes are chosen and nobody has just used a key or a gamepad.</summary>
        bool ByThumb => Profile.Swipe && thumb && !padUsed && !Profile.Tv;
        bool Swiping => ByThumb && mode == Mode.Play && !demo && me != null && showing <= 0;
        void BuildSwipe() { ground = new GroundMarks(markerMaterial); ink = SwipeInk.Make(reticle.transform.parent); }

        /// <summary>A game key or the mouse decides which controls are in use on a computer.</summary>
        void PickHand(Keyboard k)
        {
            if (!Profile.Swipe) return; bool now = thumb; if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame || Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) { now = true; if (!Profile.Tv) padUsed = false; }
            else if (k != null && mode == Mode.Play && !paused && (k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame || k.lKey.wasPressedThisFrame || k.fKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame)) now = false;
            if (now == thumb) return; thumb = now; if (mode == Mode.Play && sim != null) { Hints(); Card(); }
        }

        bool Ground(Vector2 px, out Vector3 at) { var ray = cam.ScreenPointToRay(px); at = default; if (ray.direction.y > -.01f) return false; at = ray.GetPoint(-ray.origin.y / ray.direction.y); return Mathf.Abs(at.z) < 40; }
        /// <summary>The direction along the ground that looks like this direction on the screen, seen from the place where the ball will be struck.</summary>
        Vector3 Along(Vector2 way)
        {
            var from = sim.Phase == Phase.Rally && me.Plan.Valid ? new Vector3(me.Plan.Ball.x, 0, me.Plan.Ball.z) : new Vector3(me.ViewPos.x, 0, me.ViewPos.z); Vector2 s = cam.WorldToScreenPoint(from); if (way.y < .12f) way = new Vector2(way.x, .12f).normalized;
            return Ground(s + way * Screen.height * .03f, out var a) && Ground(s, out var b) ? a - b : new Vector3(way.x, 0, way.y) * me.Forward;
        }
        /// <summary>What a swipe means now: the kind of stroke and the place, for the match and for the ring on the far court.</summary>
        (Ask ask, Vector2 aim) Meaning(SwipeTrace.Stroke s)
        {
            var way = Along(s.Back ? new Vector2(s.Way.x, -s.Way.y) : s.Way); var ask = s.Ask; bool rally = sim.Phase == Phase.Rally; if (!rally) return (Ask.Any, sim.AimAlong(me, Shot.Drive, way, Mathf.Clamp(s.Depth, -.6f, .9f)));
            if (sim.Drill is Drill.Smash or Drill.Por3) ask = Ask.Smash; else if (sim.Drill == Drill.Bandeja) ask = Ask.Bandeja; else if (sim.Drill == Drill.Bajada) ask = Ask.Bajada; else if (ask == Ask.Any && s.Power > .5f && sim.CanSmash(me)) ask = Ask.Smash;
            var aim = sim.AimAlong(me, sim.Guess(me, ask), way, s.Depth); int know = 0; if (sim.Drill == Drill.None) for (int k = 0; k < 3; k++) know |= Usable(k) ? 1 << k : 0; else if (sim.Drill >= Drill.Spin) know = 1 << (sim.Drill - Drill.Spin);
            if (know != 0 && (s.Back || ask == Ask.Any && s.Power > .3f)) { var own = sim.Fitting(me, s.Back ? new Vector2(aim.x, -.9f) : aim, new Vector2(0, s.Back ? -1 : 0), know, Ask.Any); if (own != Ask.Any) return (own, new Vector2(aim.x, s.Back ? .3f : aim.y)); }
            return (ask, aim);
        }

        /// <summary>Turns fingers into the input of the match. One frame carries one tap or one swipe.</summary>
        void Swipes(ref PlayerInput a)
        {
            a = new PlayerInput { Guided = true }; if (thumbs.Next(out var f))
            {
                var s = f.Trace.Read(); ink.Done(s.Valid && !f.Trace.Tap); if (f.Trace.Tap) Tapped(f.Last, ref a); else if (s.Valid) Swiped(s, ref a); return;
            }
            // the ball is nearly there: what the finger has drawn until now is the stroke
            var live = thumbs.Live; if (live == null || sim.Phase != Phase.Rally || sim.HitTeam == me.Team || !me.Plan.Valid || me.Swing != Swing.None || me.Pending > 0 || me.Plan.Time - sim.Time > .24f) return; var now = live.Trace.Read(); if (!now.Valid || now.Length < .11f) return; live.Spent = true; ink.Done(true); Swiped(now, ref a);
        }
        void Tapped(Vector2 px, ref PlayerInput a)
        {
            if (!Ground(px, out var at) || at.z * me.Forward > 9) return; if (at.z * me.Forward > -.5f) at.z = -.5f * me.Forward;      // beyond the net: up to the net
            a.Go = true; a.Spot = MatchSim.SpotOf(me, at); tapTips = 9; sfx.Click(0); Buzz(6);
        }
        void Swiped(SwipeTrace.Stroke s, ref PlayerInput a)
        {
            var (ask, aim) = Meaning(s); a.Stroke = true; a.Ask = ask; a.Aim = aim; a.Power = s.Power; a.Curve = s.Curve; if (sim.Phase == Phase.Rally || sim.Phase == Phase.PreServe && sim.Server == me) { swipeHits++; swingShown = s.Power; named = ""; Buzz(10); }
        }
        static string Word(Athlete p, Shot s, bool serve) => serve ? "Serve" : s switch { Shot.Lob => "Lob", Shot.Drop => "Soft shot", Shot.Smash or Shot.Kick => "Smash", Shot.Bandeja => "Bandeja", Shot.Bajada => "Bajada", Shot.Spin => "Spin shot", Shot.OwnGlass => "Wall shot", Shot.Tween => "Between the legs", Shot.Volley => "Volley", _ => p.Plan.Swing == Swing.Backhand ? "Backhand" : "Forehand" };

        void Unmark() { if (!marked) return; marked = false; thumbs.Clear(); ground.Hide(); ink.Hide(); reticle.On = false; reticle.Tone = Reticle.Red; reticle.Path = true; named = ""; }
        /// <summary>Everything that is drawn for taps and swipes.</summary>
        void ShowSwipe(float dt)
        {
            marked = true; aimOn = soft = false; bool serve = sim.Phase == Phase.PreServe && sim.Server == me && sim.Drill == Drill.None, serving = sim.Phase == Phase.Serving && sim.Server == me, rally = sim.Phase == Phase.Rally, mine = rally && sim.HitTeam != me.Team, wait = mine && me.Plan.Valid && me.Swing == Swing.None && me.Pending <= 0;
            var live = thumbs.Live; var s = live != null ? live.Trace.Read() : default; bool drawing = s.Valid && s.Length > .06f && (wait || serve); if (live != null && s.Valid) ink.Trace(live.Px); else if (live == null) ink.Done(false);
            bool loading = Loading, own = rally && sim.HitTeam == me.Team && sim.LastHitter == me && sim.Drill == Drill.None; float most = me.Sized ? MatchSim.Control(me.Range) : serve || serving ? 1 : .7f;

            // the disc around the feet, the tapped place
            ground.Range(me.ViewPos, wait && me.Sized ? MatchSim.Radius(me.Range, me.Prime) : 0, me.Prime, me.Range < .12f, dt); ground.Goal(me.HasGoal && !sim.BallHeld || me.HasGoal && sim.Phase == Phase.PreServe, me.Goal, me.ViewPos, me.Queued, dt);

            // the ring on the far court: while the finger moves, until the racket meets the ball, and then the real place until the bounce
            bool ring = false; float over = 0; if (drawing || loading)
            {
                Ask ask = me.Ask; var aim = me.Aim; float power = me.Power; if (drawing) { (ask, aim) = Meaning(s); power = s.Power; } var shot = drawing ? sim.Guess(me, ask) : me.Swing != Swing.None ? sim.Preview(me) : sim.Guess(me, ask); over = me.Sized ? Mathf.Max(0, power - most) : 0;
                var at = sim.Place(me, shot, aim); reticle.At = Vector3.Lerp(at, reticle.On && !own ? reticle.At : at, Mathf.Exp(-30 * dt)); reticle.At.y = .02f; reticle.Size = .55f + .55f * (over * 1.2f + (me.Sized ? .55f * (1 - me.Range) : .3f)); Flight(serve || serving, shot); reticle.Bend = shot is Shot.Drive or Shot.Volley or Shot.Lob ? -1.6f * (drawing ? s.Curve : me.Curve) : reticle.Bend; reticle.Path = true; ring = true;
                if (loading && !drawing) { var w = Word(me, shot, serve || serving); if (named != w) { named = w; ink.Name(w); } }
            }
            else if (own && sim.Landing.z * me.Forward > 0 && sim.Ball.Pos.z * me.Forward < 9.8f && !landed) { reticle.At = new Vector3(sim.Landing.x, .02f, sim.Landing.z); reticle.Size = .5f; reticle.Path = false; ring = true; if (sim.Ball.Pos.y < .12f && sim.Ball.Pos.z * me.Forward > 0) landed = true; }
            if (!own) landed = false; if (ring) { bool hot = over > .10f; reticle.Tone = hot ? Reticle.Red : Color.white; reticle.Core = hot ? Reticle.Red : me.Prime ? new Color(1f, .86f, .25f) : ink.Ink; reticle.Wave = -1; reticle.Show(); } else reticle.On = false;

            var head = me.ViewPos + Vector3.up * 1.85f; Vector2 hp = cam.WorldToScreenPoint(head), fp = cam.WorldToScreenPoint(me.ViewPos); float right = me.Plan.Valid && cam.WorldToScreenPoint(me.Plan.Ball).x > fp.x ? -1 : 1;
            ink.Step(hp, fp, drawing ? s.Power : loading ? swingShown : -1, most, wait && me.Prime, right, dt); if (wait != swipedBall) { swipedBall = wait; if (wait) SwipeTips(); } if (serve && swipeHits == 0 && !told2) { told2 = true; hud.Chip("Swipe up to serve"); }
        }
        bool landed, told2;
        /// <summary>A few words during the first balls.</summary>
        void SwipeTips()
        {
            if (sim.Drill != Drill.None) return; if (swipeHits < 2) hud.Chip("Swipe to hit"); else if (me.Prime && chanceTips < 2) { chanceTips++; hud.Chip("Big circle: swipe fast, aim wide"); } else if (sim.NetTaken(me.Team) && curveTips < 3) { curveTips++; hud.Chip("They are at the net: swipe a curve for a lob"); } else if (tapTips < 3) { tapTips++; hud.Chip("After your shot tap the court to run there"); }
        }
        /// <summary>The same advice for people who swipe.</summary>
        static readonly Dictionary<string, string> SwipeWords = new Dictionary<string, string>
        {
            ["Move with {move}"] = "Tap your side of the court: the player runs there", ["Hold {hit}: you run to the ball. Let go in the green"] = "The player runs to the ball. Swipe up to hit it", ["Hold {hit}, aim at the rings with {aim}"] = "Swipe towards the rings. A longer swipe goes deeper",
            ["High ball: {holdsmash}, let go as it drops"] = "High ball: a fast, straight swipe", ["From further back it is softer: {holdsmash}"] = "From further back it is softer: swipe straight", ["{soft}"] = "A short, slow swipe drops the ball behind the net",
            ["{Holdsmash}, let go as the ball drops"] = "A fast, straight swipe", ["{Holdsmash}, let go in the green"] = "Swipe straight, not too fast", ["Hold {hit}, let go in the green"] = "Swipe straight, not too fast", ["Let it come off the glass, then {holdsmash}"] = "Swipe while it comes off the glass", ["{Holdsmash}, aim short and to the side"] = "A short, very fast swipe to the side",
            ["{spin}, let go in the green"] = "Swipe fast and wide to a side", ["{wall}, let go in the green"] = "Swipe down, towards your own glass", ["{legs}, let go in the green"] = "Let it pass, then swipe down",
            ["{spin}"] = "Swipe fast and wide to a side", ["{wall}"] = "Swipe down, towards your own glass", ["{legs}"] = "Let it pass, then swipe down", ["2. {spin}"] = "2. Swipe fast and wide to a side", ["2. {wall}"] = "2. Swipe down, towards your own glass", ["2. {legs}"] = "2. Let it pass, then swipe down",
            ["1. Let the ball bounce and wait in the ring"] = "1. Let the ball bounce", ["1. Let the ball pass and follow it back"] = "1. Let the ball pass", ["The normal hit: {hit}"] = "The normal hit: a swipe", ["In the green: full spin"] = "Late: you have until the ball is there"
        };
        void MissedBall(Miss m) { if (!Swiping) hud.Missed(m); else hud.Chip(m == Miss.NoSwing ? "Swipe while the ball comes" : m == Miss.OutOfReach ? "Out of reach" : m == Miss.TooEarly ? "Too early" : m == Miss.TooLate ? "Swipe a little earlier" : "Wrong shot"); }
        static readonly List<(string, string)> SwipeTable = new List<(string, string)> { ("Run there", "Tap your court"), ("Hit: the ball goes where you swipe", "Swipe"), ("Longer goes deeper, faster is harder", "Length, pace"), ("Lob, over two at the net", "Curve"), ("Soft shot, when they are far back", "Short, slow"), ("Smash: a high ball", "Fast, straight"), ("Set early and near the net: a stronger shot", "Big circle") };
    }
}
