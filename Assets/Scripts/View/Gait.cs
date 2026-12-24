using System;
using UnityEngine;

namespace Padel
{
    /// <summary>Running feet. Every recorded cycle is measured once: when each shoe carries weight and where. While the player moves,
    /// a shoe lands ahead of the body, stays on that exact spot until it pushes off, and swings to the next one, in any direction.</summary>
    public partial class CharacterView
    {
        struct Contact { public float mid, duty; public Vector2 travel; }
        class Shoe { public bool down, spent; public Vector3 spot, off, from; public float yaw, turn, turnFrom, u0; }
        readonly Contact[,] contacts = new Contact[Moves, 2]; readonly Shoe[] shoes = { new Shoe(), new Shoe() }; float cadence = 1, sink, air, spring; bool walking; Vector3 lastRoot; readonly float[] ankleRest = new float[2];
        const float TopCadence = 2.2f, LongStance = .92f, Hop = .17f, HopTime = .17f;

        void MeasureGait()
        {
            const int S = 48; ankleRest[0] = legs[2].position.y - transform.position.y; ankleRest[1] = legs[6].position.y - transform.position.y; float keep = phase; var p = new Vector3[2, S];
            for (int k = 0; k < Moves; k++)
            {
                Array.Clear(loco, 0, N); loco[Walk + k] = 1; for (int s = 0; s < S; s++) { phase = s / (float)S; Evaluate(loco); for (int i = 0; i < 2; i++) p[i, s] = transform.InverseTransformPoint(legs[3 + i * 4].position); }
                var dir = k < 4 ? Vector3.forward : k == 4 ? Vector3.back : k == 5 ? Vector3.left : Vector3.right;
                for (int i = 0; i < 2; i++)
                {
                    float low = 9; int at = 0; for (int s = 0; s < S; s++) if (p[i, s].y < low) { low = p[i, s].y; at = s; }
                    var on = new bool[S]; for (int s = 0; s < S; s++) on[s] = p[i, s].y < low + .03f && Vector3.Dot(p[i, (s + 1) % S] - p[i, (s + S - 1) % S], dir) * S * .5f < -.35f * strides[k];
                    for (int s = 0; s < S; s++) if (!on[s] && on[(s + S - 1) % S] && (on[(s + 1) % S] || on[(s + 2) % S])) on[s] = true;
                    int best = 0, from = at; for (int s = 0; s < S; s++) { if (!on[s] || on[(s + S - 1) % S]) continue; int n = 0; while (n < S && on[(s + n) % S]) n++; if (n > best) { best = n; from = s; } }
                    if (best < 5) { best = 14; from = (at - 7 + S) % S; }
                    var a = p[i, from]; var b = p[i, (from + best) % S]; contacts[k, i] = new Contact { mid = Mathf.Repeat((from + best * .5f) / S, 1), duty = Mathf.Clamp(best / (float)S, .2f, .62f), travel = new Vector2(a.x - b.x, a.z - b.z) };
                }
            }
            phase = keep; Array.Clear(loco, 0, N); loco[0] = 1; Evaluate(loco);
        }

        /// <summary>Steps per second stay human: when the player is faster than the recording, the steps get longer instead of quicker.</summary>
        float Cadence(float speed, float stride) => Mathf.Min(TopCadence, speed / (Mathf.Max(.45f, stride) * Mathf.Lerp(.6f, 1, Mathf.InverseLerp(.2f, 1.1f, speed)) * (1 + .2f * Mathf.InverseLerp(2.5f, 6.3f, speed))));
        /// <summary>The first step is made by the leg on the side of the movement, the other one pushes.</summary>
        void FirstStep() { int push = vel.x > .05f ? 0 : vel.x < -.05f ? 1 : UnityEngine.Random.Range(0, 2), k = Mathf.Abs(vel.x) > Mathf.Abs(vel.y) ? vel.x < 0 ? 5 : 6 : vel.y < 0 ? 4 : 0; phase = contacts[k, push].mid; }

        /// <summary>Jump of the overhead smash: a short dip, off the ground around contact, and a soft landing.</summary>
        void Jump(Athlete a, float dt)
        {
            float want = 0, dip = 0; if (a.Swing == Swing.Smash && a.Plan.Valid) jumpBall = a.Plan.Ball.y;
            if (a.Swing == Swing.Smash) { float t = (a.SwingTime - MatchSim.ContactTime[(int)Swing.Smash]) / HopTime, k = Mathf.InverseLerp(1.75f, 2.15f, jumpBall); want = k * Hop * Mathf.Max(0, 1 - t * t); if (t < -1) dip = .09f * k * Mathf.Sin(Mathf.Clamp01((t + 2.6f) / 1.6f) * Mathf.PI); else if (t > 1) dip = .11f * k * Mathf.Sin(Mathf.Clamp01((t - 1) / 1.5f) * Mathf.PI); } else jumpBall = 0;
            air = want > air ? want : Mathf.MoveTowards(air, want, 2.6f * dt); spring = Mathf.Lerp(spring, dip, 1 - Mathf.Exp(-22 * dt));
        }
        float jumpBall;

        void Stride(float dt, float speed, Vector3 a0, Vector3 a1, Vector3 t0, Vector3 t1, Quaternion r0, Quaternion r1)
        {
            float ground = transform.position.y; var body = Quaternion.Euler(0, viewYaw, 0); var right = body * Vector3.right; var v = body * new Vector3(vel.x, 0, vel.y);
            if (!walking || (transform.position - lastRoot).sqrMagnitude > .5f)
            {   // take over exactly where the standing feet are
                bool jump = walking; walking = true; for (int i = 0; i < 2; i++) { var s = shoes[i]; var f = feet[i]; s.down = s.spent = false; s.off = s.from = jump ? Vector3.zero : f.off; s.turn = s.turnFrom = jump ? 0 : Mathf.DeltaAngle(0, f.turn.eulerAngles.y); s.u0 = -1; }
            }
            var toes = new Pair(t0, t1); var ankles = new Pair(a0, a1); var goals = new Pair(); float need = 0, total = 0; for (int k = 0; k < Moves; k++) total += loco[Walk + k]; if (total < .01f) total = 1;
            for (int i = 0; i < 2; i++)
            {
                var s = shoes[i]; float cx = 0, cy = 0, duty = 0, top = -1; int main = 0; Vector2 travel = default;
                for (int k = 0; k < Moves; k++) { float w = loco[Walk + k] / total; if (w <= 0) continue; var c = contacts[k, i]; cx += w * Mathf.Cos(c.mid * 6.28319f); cy += w * Mathf.Sin(c.mid * 6.28319f); duty += w * c.duty; travel += w * c.travel; if (w > top) { top = w; main = k; } }
                float mid = cx * cx + cy * cy < .06f ? contacts[main, i].mid : Mathf.Atan2(cy, cx) / 6.28319f; duty = Mathf.Clamp(duty, .2f, .62f); if (speed > .1f) duty = Mathf.Clamp(LongStance * cadence / speed, .15f, duty);
                float rel = Mathf.Repeat(phase - mid + .5f, 1) - .5f; bool stance = Mathf.Abs(rel) < duty * .5f; float u = Mathf.Clamp01((rel > 0 ? rel - duty * .5f : rel + 1 - duty * .5f) / (1 - duty)); var toe = toes[i]; if (!stance) s.spent = false;
                if (stance && !s.down && !s.spent && air < .02f) { s.down = true; s.spot = toe + s.off; s.yaw = viewYaw - s.turn; if (speed > .9f) OnStep?.Invoke(s.spot, speed); }
                if (s.down)
                {
                    s.off = s.spot - toe; s.off.y = 0; s.turn = Mathf.DeltaAngle(viewYaw, s.yaw); var far = s.spot - transform.position; far.y = 0;
                    if (!stance || air > .05f || far.magnitude > 1.0f || Mathf.Abs(s.turn) > 62) { s.down = false; s.spent = stance; s.from = s.off; s.turnFrom = s.turn; s.u0 = stance ? -1 : u; }
                }
                if (!s.down)
                {
                    if (stance) { float q = Mathf.Exp(-13 * dt); s.off *= q; s.turn *= q; s.from = s.off; s.turnFrom = s.turn; s.u0 = -1; }
                    else
                    {   // aim for a landing that leaves half of the contact path in front of the body and half behind it
                        if (s.u0 < 0 || s.u0 > u) { s.u0 = u; s.from = s.off; s.turnFrom = s.turn; }
                        var land = Vector3.ClampMagnitude(v * (duty / Mathf.Max(.3f, cadence) * .5f) - body * new Vector3(travel.x, 0, travel.y) * .5f, .55f); float q = Mathf.SmoothStep(0, 1, (u - s.u0) / Mathf.Max(.02f, 1 - s.u0)); s.off = Vector3.Lerp(s.from, land, q); s.turn = Mathf.Lerp(s.turnFrom, 0, q);
                    }
                }
                float rest = ground + toeRest[i], swing = stance ? s.down ? 0 : Mathf.Min(1, s.off.magnitude * 4) * .8f : Mathf.Sin(u * Mathf.PI), y = Mathf.Max(rest + (toe.y - rest) * Mathf.Min(1, swing * 1.6f), rest + swing * Mathf.Lerp(.03f, .085f, speed / 6)); goals[i] = new Vector3(toe.x + s.off.x, y + air, toe.z + s.off.z);
            }
            // where the hips have to be so that the leg with the weight reaches its spot
            for (int i = 0; i < 2; i++) { if (!shoes[i].down) continue; int l = i * 4; var h = legs[l].position; float reach = (Vector3.Distance(h, legs[l + 1].position) + Vector3.Distance(legs[l + 1].position, legs[l + 2].position)) * .99f; var an = goals[i] + Quaternion.Euler(0, shoes[i].turn, 0) * (ankles[i] - toes[i]); var d = an - h; d.y = 0; need = Mathf.Max(need, h.y - (an.y + .05f + Mathf.Sqrt(Mathf.Max(.09f, reach * reach - d.sqrMagnitude)))); }
            sink = Mathf.Lerp(sink, Mathf.Clamp(need, 0, .11f), 1 - Mathf.Exp(-18 * dt)); hips.position += Vector3.down * (Mathf.Max(crouch, sink) + spring + bob - air) + transform.right * sway;
            for (int i = 0; i < 2; i++)
            {
                int l = i * 4; var q = Quaternion.Euler(0, shoes[i].turn, 0); var arm = q * (ankles[i] - toes[i]); var rot = q * (i == 0 ? r0 : r1); var h = legs[l].position; float reach = (Vector3.Distance(h, legs[l + 1].position) + Vector3.Distance(legs[l + 1].position, legs[l + 2].position)) * .992f;
                if (air > .01f) { var point = Quaternion.AngleAxis(26 * air / Hop, right); arm = point * arm; rot = point * rot; }
                for (int k = 0; k < 6 && (goals[i] + arm - h).magnitude > reach; k++) { var lift = Quaternion.AngleAxis(9, right); arm = lift * arm; rot = lift * rot; }      // the heel comes up before the leg is overstretched
                var goal = goals[i] + arm; goal.y = Mathf.Max(goal.y, ground + ankleRest[i] - .012f + air); Leg(l, goal, rot);
            }
        }
        /// <summary>Hands the feet back to the standing logic without a jump.</summary>
        void StopStride(Quaternion r0, Quaternion r1)
        {
            walking = false; for (int i = 0; i < 2; i++) { var s = shoes[i]; var f = feet[i]; f.off = s.off; f.vel = Vector3.zero; f.turn = Quaternion.Euler(0, s.turn, 0); f.on = s.down; f.pos = s.spot; f.rot = f.turn * (i == 0 ? r0 : r1); f.stepping = !s.down; f.spent = false; f.hold = 0; }
        }
        struct Pair { Vector3 a, b; public Pair(Vector3 x, Vector3 y) { a = x; b = y; } public Vector3 this[int i] { get => i == 0 ? a : b; set { if (i == 0) a = value; else b = value; } } }
    }
}
