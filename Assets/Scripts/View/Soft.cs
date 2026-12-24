using UnityEngine;
using UnityEngine.InputSystem;

namespace Padel
{
    /// <summary>The soft, planned shot. R1 (F, the right mouse button, or a finger on the free court) opens a mark on the far court; it moves like a cursor and the ball drops there.
    /// The mark is green where nobody arrives in time, yellow where it is close and red where an opponent is waiting. Also decides when the running hand may aim.</summary>
    public partial class Game
    {
        bool soft, planted, freed; float softAge, look, late, inviteAge; int softTips, farTips, runTips; Vector2 mark, ranWith; Transform dropMark, dropWave, dropPin; Material dropMat, dropFill, waveMat; bool farTold, runTold;
        static readonly Vector2 SoftStart = new Vector2(0, -.55f); static readonly Color Free = new Color(.25f, 1f, .42f), Close = new Color(1f, .82f, .2f), Taken = new Color(1f, .30f, .24f);

        void BuildSoft()
        {
            dropMark = Marker("Soft shot", .58f, out dropMat); dropMark.GetComponent<LineRenderer>().widthMultiplier = .12f; var dot = Marker("Middle", .10f, out var im); dot.SetParent(dropMark, false); dot.localRotation = Quaternion.identity; dot.gameObject.SetActive(true); im.color = Color.white; dot.GetComponent<LineRenderer>().widthMultiplier = .09f;
            dropWave = Marker("Wave", .58f, out waveMat); var disc = new GameObject("Fill"); disc.transform.SetParent(dropMark, false); var v = new Vector3[33]; var t = new int[32 * 6]; for (int i = 0; i < 32; i++) { float a = i / 32f * Mathf.PI * 2; v[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * .58f; int b = i + 1, c = (i + 1) % 32 + 1; t[i * 6] = 0; t[i * 6 + 1] = b; t[i * 6 + 2] = c; t[i * 6 + 3] = 0; t[i * 6 + 4] = c; t[i * 6 + 5] = b; }
            var m = new Mesh { vertices = v, triangles = t }; m.RecalculateBounds(); disc.AddComponent<MeshFilter>().sharedMesh = m; var r = disc.AddComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; dropFill = r.material = new Material(markerMaterial);
            // an arrow above the mark, so that it is found behind the net and between the players
            var pin = new GameObject("Pin"); dropPin = pin.transform; pin.transform.SetParent(transform, false); var w = new Mesh { vertices = new[] { new Vector3(0, 0, 0), new Vector3(-.26f, .34f, 0), new Vector3(.26f, .34f, 0), new Vector3(-.09f, .34f, 0), new Vector3(.09f, .34f, 0), new Vector3(-.09f, .62f, 0), new Vector3(.09f, .62f, 0) }, triangles = new[] { 0, 1, 2, 0, 2, 1, 3, 5, 6, 3, 6, 5, 3, 6, 4, 3, 4, 6 } }; w.RecalculateBounds(); pin.AddComponent<MeshFilter>().sharedMesh = w; var pr = pin.AddComponent<MeshRenderer>(); pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; pr.sharedMaterial = dropMat; pin.SetActive(false);
        }

        Vector3 MarkPoint(Vector2 v) => new Vector3(MatchSim.DropWide * v.x * me.Forward, .02f, me.Forward * Mathf.Lerp(MatchSim.DropNear, MatchSim.DropFar, .5f + .5f * v.y));
        /// <summary>The place on the far court under a point of the screen, or false when the point is somewhere else.</summary>
        bool MarkAt(Vector2 px, out Vector2 v, float loose = .15f)
        {
            v = SoftStart; var ray = cam.ScreenPointToRay(px); if (ray.direction.y > -.01f) return false; var p = ray.GetPoint(-ray.origin.y / ray.direction.y); v = new Vector2(p.x * me.Forward / MatchSim.DropWide, (p.z * me.Forward - MatchSim.DropNear) / (MatchSim.DropFar - MatchSim.DropNear) * 2 - 1);
            bool inside = Mathf.Abs(v.x) < 1 + loose && Mathf.Abs(v.y) < 1 + loose; v = Vector2.Max(-Vector2.one, Vector2.Min(Vector2.one, v)); return inside;
        }

        bool Loading => me.Armed || me.Swing != Swing.None && !me.SwingHit;
        /// <summary>The hand that runs goes on running until the player stands where the ball will be met. From there it aims, but only after a new movement: whoever came running from the left does not want to aim right.</summary>
        bool Aims(bool loading, bool serving, Vector2 hand)
        {
            if (!loading) { planted = freed = false; ranWith = hand; return false; } if (serving) return planted = freed = true;
            float d = me.Plan.Valid ? Flat(me.Pos - me.Plan.Stand) : me.Swing != Swing.None ? 0 : 99; planted = d < (planted ? 1.25f : .6f); if (!planted) { freed = false; ranWith = hand; return false; }
            if (hand.magnitude < .25f || (hand - ranWith).magnitude > .6f) freed = true; return freed;
        }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>Turns sticks, arrows, pointer and finger into running and aiming. Left is the running hand, right only aims, slide is the arrow keys.</summary>
        void Hands(Vector2 left, Vector2 right, Vector2 slide, ref PlayerInput a)
        {
            bool serving = sim.Phase == Phase.PreServe && sim.Server == me && sim.Drill == Drill.None; var mouse = Mouse.current; float dt = Mathf.Min(Time.deltaTime, .05f);
            if (a.Press && a.Ask == Ask.Drop && (serving || sim.Phase == Phase.PointOver)) a.Ask = Ask.Any;
            if (a.Press) { soft = a.Ask == Ask.Drop; if (soft) { softAge = look = 0; late = -1; mark = SoftStart; if (touch.Soft && MarkAt(touch.SoftPx, out var q)) mark = q; if (softTips < 3) { softTips++; hud.Chip("Green mark: nobody gets there"); } } rightA = false; }
            else if (soft && (softAge += dt) > .12f && !(Loading && me.Ask == Ask.Drop)) soft = false;
            bool loading = a.Press || Loading; var hand = Profile.Web ? left + slide : left; bool aims = Aims(loading, serving, hand); if (!planted) a.Move += hand; if (right.magnitude > .25f) rightA = true;
            if (soft)
            {
                var v = right.magnitude > .15f ? right : Vector2.zero; if (aims && left.magnitude > .15f) v += left; if (!Profile.Web || aims) v += slide; mark += Vector2.ClampMagnitude(v, 1) * dt * 2.3f; if (touch.Soft) mark += touch.Drag / 150f;
                if (mouse != null && heldA == mouse.rightButton) { MarkAt(mouse.position.ReadValue(), out var q); mark = q; } mark = Vector2.Max(-Vector2.one, Vector2.Min(Vector2.one, mark)); a.Aim = mark; a.Steer = true; return;
            }
            if (right.magnitude > .25f) { a.Aim = right; a.Steer = true; } else if (aims && !rightA && left.magnitude > .25f) { a.Aim = left; a.Steer = true; }
            if (slide != Vector2.zero && (!Profile.Web || aims)) { var at = me.Aim; float s = 6.5f * dt; if (slide.x != 0) at.x = Mathf.MoveTowards(at.x, slide.x, s); if (slide.y != 0) at.y = Mathf.MoveTowards(at.y, slide.y, s); a.Aim = at; a.Steer = true; }
        }

        /// <summary>Draws the mark, tells the player about the right moment and, on a phone, invites the finger to the free place.</summary>
        void ShowSoft(float dt)
        {
            bool on = soft && mode == Mode.Play && !demo && me != null && (sim.Phase == Phase.Rally || Loading); if (dropMark.gameObject.activeSelf != on) { dropMark.gameObject.SetActive(on); dropWave.gameObject.SetActive(on); dropPin.gameObject.SetActive(on); }
            bool rally = mode == Mode.Play && !demo && me != null && sim.Phase == Phase.Rally, mine = rally && me.Plan.Valid && me.Swing == Swing.None; touch.SoftColor = !on ? Color.white : late > -.02f ? Free : late > -.28f ? Close : Taken;
            if (on)
            {
                var p = MarkPoint(mark); dropMark.position = p; dropWave.position = p; if ((look -= dt) <= 0) { look = .1f; float now = sim.Safe(me, me.Plan.Valid ? me.Plan.Ball : me.Pos + new Vector3(0, .9f, .4f * me.Forward), p); if (now > -.02f && late <= -.02f) { Buzz(14); Rumble(.05f, .35f, .05f); } late = now; }
                dropPin.position = p + Vector3.up * (.75f + .12f * Mathf.Sin(Time.time * 6)); dropPin.rotation = Quaternion.Euler(0, cam.transform.eulerAngles.y, 0); var c = late > -.02f ? Free : late > -.28f ? Close : Taken; dropMat.color = c; c.a = .34f; dropFill.color = c; float w = Mathf.Repeat(Time.time * 1.6f, 1); dropWave.localScale = Vector3.one * (1 + w * .8f); c.a = late > -.02f ? .8f * (1 - w) : 0; waveMat.color = c; dropMark.localScale = Vector3.one * (1 + .25f * Mathf.Exp(-softAge * 9));
            }
            // both opponents far back: the moment for a soft ball
            float near = 99; if (mine) foreach (var o in sim.Players) if (o.Team != me.Team) near = Mathf.Min(near, Mathf.Abs(o.Pos.z)); bool far = mine && !soft && !me.Armed && near > 5.4f && near < 90;
            if (far && !farTold && farTips < 4 && sim.Drill == Drill.None) { farTips++; hud.Chip(touch.On ? "They are far back: touch their court" : padUsed ? "They are far back: soft shot (R1)" : "They are far back: soft shot (F)"); } farTold = far;
            inviteAge = far && touch.On ? inviteAge + dt : 0; if (inviteAge > .12f) { float side = 0; foreach (var o in sim.Players) if (o.Team != me.Team) side += o.Pos.x; touch.Invite(cam.WorldToScreenPoint(MarkPoint(new Vector2(side * me.Forward > 0 ? -.5f : .5f, -.6f)))); } else touch.Invite(null);
            // the feet decide: the ring on the own side grows while the player is away from it
            if (mine) { float d = Flat(me.Pos - me.Plan.Stand); bool there = d < .6f; spotMat.color = there ? new Color(.3f, 1f, .45f, .95f) : new Color(1, 1, 1, .85f); spot.localScale = Vector3.one * (there ? 1 : 1.15f + .18f * Mathf.Sin(Time.time * 11)); bool run = d > 1.3f && sim.Drill == Drill.None; if (run && !runTold && runTips < 3) { runTips++; hud.Chip("Run to the ring"); } runTold = run; }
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
