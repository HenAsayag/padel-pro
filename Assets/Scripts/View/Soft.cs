using UnityEngine;
using UnityEngine.InputSystem;

namespace Padel
{
    /// <summary>The soft, planned shot. R1 (F, the right mouse button, the racket dragged down, or a finger on the far court) opens a target there; it moves like a cursor and the ball drops on it.
    /// Its point is green where nobody arrives in time, yellow where it is close and white where an opponent is waiting. The running hand steers it too, as it steers the circle of every other shot (AimStick).</summary>
    public partial class Game
    {
        bool soft, planted, loose = true; float softAge, look, late; int softTips, farTips, runTips; int ballFrom = -1, aimTips; Vector2 mark, circle; Vector3 aimAt;  bool farTold, runTold;
        static readonly Vector2 SoftStart = new Vector2(0, -.55f); static readonly Color Free = new Color(.25f, 1f, .42f), Close = new Color(1f, .82f, .2f), Taken = Color.white;

        Gauge gauge; void BuildSoft() { reticle = Reticle.Make(cam); gauge = Gauge.Make(cam, reticle.transform.parent); BuildSwipe(); }

        Vector3 MarkPoint(Vector2 v) => new Vector3(MatchSim.DropWide * v.x * me.Forward, .02f, me.Forward * Mathf.Lerp(MatchSim.DropNear, MatchSim.DropFar, .5f + .5f * v.y));
        /// <summary>The place on the far court under a point of the screen, or false when the point is somewhere else.</summary>
        bool MarkAt(Vector2 px, out Vector2 v, float loose = .15f)
        {
            v = SoftStart; var ray = cam.ScreenPointToRay(px); if (ray.direction.y > -.01f) return false; var p = ray.GetPoint(-ray.origin.y / ray.direction.y); v = new Vector2(p.x * me.Forward / MatchSim.DropWide, (p.z * me.Forward - MatchSim.DropNear) / (MatchSim.DropFar - MatchSim.DropNear) * 2 - 1);
            bool inside = Mathf.Abs(v.x) < 1 + loose && Mathf.Abs(v.y) < 1 + loose; v = Vector2.Max(-Vector2.one, Vector2.Min(Vector2.one, v)); return inside;
        }

        bool Loading => me.Armed || me.Swing != Swing.None && !me.SwingHit;
        /// <summary>The hand that runs goes on running until the player stands where the ball will be met. From there it only aims.</summary>
        bool Stands(bool loading, bool serving)
        {
            if (serving) return true; if (!loading) return false; float d = me.Plan.Valid ? Flat(me.Pos - me.Plan.Stand) : me.Swing != Swing.None ? 0 : 99; return d < (planted ? 1.25f : .6f);
        }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>Turns sticks, arrows, pointer and finger into running and aiming. Left is the running hand, which always steers the circle as well; right only aims and takes over until the next ball; slide is the arrow keys.</summary>
        void Hands(Vector2 left, Vector2 right, Vector2 slide, ref PlayerInput a)
        {
            bool serving = sim.Phase == Phase.PreServe && sim.Server == me && sim.Drill == Drill.None; var mouse = Mouse.current; float dt = Mathf.Min(Time.deltaTime, .05f);
            if (a.Press && a.Ask == Ask.Drop && (serving || sim.Phase == Phase.PointOver)) a.Ask = Ask.Any;
            if (a.Press) { soft = a.Ask == Ask.Drop; if (soft) { softAge = look = 0; late = -1; mark = new Vector2(circle.x * .8f, SoftStart.y); if (touch.Soft && MarkAt(touch.SoftPx, out var q)) mark = q; if (softTips < 3) { softTips++; hud.Chip("Green point: nobody gets there"); } } }
            else if (soft && (softAge += dt) > .12f && !(Loading && me.Ask == Ask.Drop)) soft = false;
            if (sim.HitTeam != ballFrom) { ballFrom = sim.HitTeam; if (ballFrom != me.Team) { rightA = false; loose = true; } }      // a new ball: the running hand steers again
            bool loading = a.Press || Loading; var hand = Profile.Web ? left + slide : left; pushed = hand.magnitude > .25f || slide != Vector2.zero ? pushed + dt : 0; float soon = dt * Mathf.Lerp(.45f, 1, pushed / .12f);      // a short tap makes a small change, holding on is quick
            planted = Stands(loading, serving) || loading && sim.Phase == Phase.Rally && (sim.Carries(me) || a.Press && me.Plan.Valid && sim.HitTeam != me.Team);      // the button runs to the ball, so the hand is free for the aim at once
             if (!planted) a.Move += hand; if (right.magnitude > .25f || !Profile.Web && slide != Vector2.zero) rightA = true;
            if (soft)
            {
                var v = right.magnitude > .15f ? right : Vector2.zero; float own = planted ? 1 : .4f; if (!rightA && !touch.Soft && left.magnitude > .15f) v += left * own; v += Profile.Web ? slide * own : slide; mark += Vector2.ClampMagnitude(v, 1) * dt * 2.3f; if (touch.Soft) mark += touch.Drag / 150f;
                if (mouse != null && heldA == mouse.rightButton) { MarkAt(mouse.position.ReadValue(), out var q); mark = q; } mark = Vector2.Max(-Vector2.one, Vector2.Min(Vector2.one, mark)); a.Aim = circle = mark; a.Steer = true; loose = false; return;
            }
            if (a.ResetAim) { circle = Vector2.zero; loose = true; a.Loose = true; return; } if (!steered) circle = me.Aim; steered = true;
            if (right.magnitude > .25f) { circle = AimStick.Square(right); loose = false; }
            else if (slide != Vector2.zero && (!Profile.Web || planted)) { float s = AimStick.Quick * soon; if (slide.x != 0) circle.x = Mathf.MoveTowards(circle.x, slide.x, s); if (slide.y != 0) circle.y = Mathf.MoveTowards(circle.y, slide.y, s); loose = false; }
            else if (!rightA && hand.magnitude > .25f) { circle = AimStick.Follow(circle, hand, planted, soon); if (planted) loose = false; }
            else if (!loading && !serving && (sim.Phase == Phase.PointOver || sim.Phase == Phase.Rally && sim.HitTeam == me.Team) && circle != Vector2.zero) circle = AimStick.Rest(circle, dt);
            else steered = false;
            if (steered) { a.Aim = circle; a.Steer = true; } a.Loose = loose;
        }

        // ---- the circle of every other shot: on the far court only while a button is pressed, until the racket meets the ball. The running hand steers it all the time, so it opens in the right place
        float aimSize, pushed; bool steered, aimOn; Reticle reticle;
        void ShowAim(float dt)
        {
            bool play = me != null && !demo && mode == Mode.Play, serve = play && sim.Phase == Phase.PreServe && sim.Server == me && sim.Drill == Drill.None, on = play && Profile.Circle && !soft && Loading && (serve || sim.Phase == Phase.Rally || sim.Phase == Phase.Serving && sim.Server == me);
            bool mine = play && sim.Phase == Phase.Rally && sim.HitTeam != me.Team && me.Plan.Valid; if (mine && Profile.Circle && !Loading && aimTips < 2 && !aimTold) { aimTips++; hud.Chip(Say("Hold {hit}: a circle shows where it lands")); } aimTold = mine; if (!on) { aimOn = false; return; }
            float p = me.Charge, size = .72f + .50f * sim.Spread(me); var at = new Vector3(me.AimPoint.x, .018f, me.AimPoint.z); if (!aimOn) { aimOn = true; aimAt = at; aimSize = size * 1.35f; } float s = 1 - Mathf.Exp(-38 * dt); aimAt = Vector3.Lerp(aimAt, at, s); aimSize = Mathf.Lerp(aimSize, size, 1 - Mathf.Exp(-26 * dt));
            bool green = me.Preparing && p >= MatchSim.SweetLow && p <= MatchSim.SweetHigh; reticle.At = aimAt; reticle.Size = aimSize; reticle.Core = green ? Free : Reticle.Red; reticle.Wave = -1; Flight(serve || sim.Phase != Phase.Rally, sim.Preview(me)); reticle.Show();
        }
        /// <summary>The numbers of the flight that is drawn in front of the target: the same ones the stroke will use.</summary>
        void Flight(bool serve, Shot shot)
        {
            var from = serve ? me.ViewPos + new Vector3(0, .95f, .3f * me.Forward) : me.Plan.Valid ? me.Plan.Ball : new Vector3(me.ViewPos.x, 1, me.ViewPos.z); if (!serve && shot == Shot.OwnGlass) from = new Vector3(from.x, 1.8f, -9.9f * me.Forward);
            reticle.From = from; reticle.Speed = serve ? 13 : shot == Shot.OwnGlass ? 9 : MatchSim.Speed(shot, from); reticle.Above = serve ? .18f : shot == Shot.OwnGlass ? 1.6f : MatchSim.Above(shot); reticle.Bend = shot == Shot.Spin && Mathf.Abs(me.Aim.x) > .12f ? -.55f * Mathf.Sign(me.Aim.x) : 0;
        }
        /// <summary>The power bar beside the player, on the side where the ball is not. It stays on that side until it is gone.</summary>
        void ShowPower(float dt)
        {
            bool play = me != null && !demo && mode == Mode.Play && sim.Phase != Phase.MatchOver && !Swiping; if (!play) { gauge.Step(false, null, "", dt); return; }
            var head = me.ViewPos + Vector3.up * 1.62f; if (gauge.Show <= 0 && gauge.BreathShow <= 0) gauge.Side = me.Plan.Valid && cam.WorldToScreenPoint(me.Plan.Ball).x > cam.WorldToScreenPoint(head).x + Screen.height * .012f ? -1 : 1; gauge.Head = head;
            gauge.Step(true, me, Coming() switch { Ask.Lob => "Lob", Ask.Smash => "Smash", Ask.Bandeja => "Bandeja", Ask.Bajada => "Bajada", Ask.Drop => "Soft", Ask.Spin => "Spin", Ask.Wall => "Wall", Ask.Legs => "Legs", _ => "" }, dt);
        }
        bool aimTold, smashTold; int smashTips; float smashLook;
        /// <summary>A ball that can be smashed: the part of the smash glows, and the first times a line says so.</summary>
        void SmashNow()
        {
            if ((smashLook -= Time.deltaTime) > 0) return; smashLook = .08f; bool now = false; if (sim.Phase == Phase.Rally && sim.HitTeam != me.Team && me.Plan.Valid && me.Swing == Swing.None && !demo) { var q = sim.Intercept(me, Ask.Smash); now = q.Reachable && q.Time - sim.Time < 1.4f; }
            touch.SmashNow = now; if (now && !smashTold && !me.Armed && smashTips < 4 && sim.Drill == Drill.None) { smashTips++; hud.Chip(Say("High ball: smash ({smash})")); } smashTold = now;
        }

        /// <summary>Draws the mark and tells the player about the right moment.</summary>
        void ShowSoft(float dt)
        {
            bool on = soft && mode == Mode.Play && !demo && me != null && (sim.Phase == Phase.Rally || Loading); if (!on && !aimOn) reticle.On = false;
            bool rally = mode == Mode.Play && !demo && me != null && sim.Phase == Phase.Rally, mine = rally && me.Plan.Valid && me.Swing == Swing.None; touch.SoftColor = !on ? Color.white : late > -.02f ? Free : late > -.28f ? Close : Taken;
            if (on)
            {
                var p = MarkPoint(mark); if ((look -= dt) <= 0) { look = .1f; float now = sim.Safe(me, me.Plan.Valid ? me.Plan.Ball : me.Pos + new Vector3(0, .9f, .4f * me.Forward), p); if (now > -.02f && late <= -.02f) { Buzz(14); Rumble(.05f, .35f, .05f); } late = now; }
                reticle.At = p; reticle.Size = .85f * (1 + .25f * Mathf.Exp(-softAge * 9)); reticle.Wave = late > -.02f ? Mathf.Repeat(Time.time * 1.6f, 1) : -1; reticle.Core = late > -.02f ? Free : late > -.28f ? Close : Taken; Flight(false, Shot.Drop); reticle.Show();
            }
            // both opponents far back: the moment for a soft ball
            float near = 99; if (mine) foreach (var o in sim.Players) if (o.Team != me.Team) near = Mathf.Min(near, Mathf.Abs(o.Pos.z)); bool far = mine && !soft && !me.Armed && near > 5.4f && near < 90;
            if (far && !farTold && farTips < 4 && sim.Drill == Drill.None) { farTips++; hud.Chip(touch.On ? "They are far back: touch their court" : padUsed ? "They are far back: soft shot (R1)" : Say("They are far back: soft shot ({softkey})")); } farTold = far;
            // where the feet will stand: a quiet ring that turns green once the player is there
            if (mine) { float d = Flat(me.Pos - me.Plan.Stand); bool there = d < .6f; spotMat.color = there ? new Color(.3f, 1f, .45f, .85f) : new Color(1, 1, 1, .42f); spot.localScale = Vector3.one; bool run = d > 1.3f && !me.Armed && sim.Drill == Drill.None; if (run && !runTold && runTips < 3) { runTips++; hud.Chip(Say("Hold {hit}: you run to the ball")); } runTold = run; }
        }

        /// <summary>A short tap in the hand on phones that can do it.</summary>
        static void Buzz(int ms)
        {
            if (!Profile.Rumble) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            PadelBuzz(ms);
#elif UNITY_ANDROID && !UNITY_EDITOR
            try { using var u = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var act = u.GetStatic<AndroidJavaObject>("currentActivity"); using var v = act.Call<AndroidJavaObject>("getSystemService", "vibrator"); if (v != null) v.Call("vibrate", (long)ms); else Handheld.Vibrate(); } catch (System.Exception e) { Debug.Log("no vibration: " + e.Message); }
#endif
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void PadelBuzz(int ms);
#endif
        /// <summary>For the automatic checks: the keys that bring the player to the ring.</summary>
        static void RunKeys(System.Collections.Generic.List<Key> l, Athlete p)
        {
            if (!p.Plan.Valid) return; var d = (p.Plan.Stand - p.Pos) * p.Forward; if (Flat(d) < .3f) return; bool w = Profile.Web; if (d.x > .22f) l.Add(w ? Key.RightArrow : Key.D); else if (d.x < -.22f) l.Add(w ? Key.LeftArrow : Key.A); if (d.z > .22f) l.Add(w ? Key.UpArrow : Key.W); else if (d.z < -.22f) l.Add(w ? Key.DownArrow : Key.S); if (Flat(d) > 2.4f) l.Add(Key.LeftShift);
        }
    }
}
