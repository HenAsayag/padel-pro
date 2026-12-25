using System;
using UnityEngine;

namespace Padel
{
    /// <summary>The ball between the legs. There is no recording of it, so the body follows a short path of its own: feet wide apart, the back bent,
    /// the racket falls in front of the body and swings through between the knees to where the player came from.</summary>
    public partial class CharacterView
    {
        float tween, tweenAt = 9; Vector3 tweenBall;
        // seconds from contact; hand and racket direction in the player's own space, for a body with a standing head height of 1.75 m
        static readonly float[] TweenTime = { -.60f, -.32f, -.12f, 0, .09f, .26f, .50f };
        static readonly Vector3[] TweenHand = { new Vector3(.24f, 1.02f, .36f), new Vector3(.27f, 1.30f, .44f), new Vector3(.15f, .86f, .40f), new Vector3(.05f, .66f, .18f), new Vector3(.03f, .63f, .10f), new Vector3(.08f, .72f, .22f), new Vector3(.20f, .95f, .34f) };
        static readonly Vector3[] TweenRacket = { new Vector3(-.35f, .75f, .55f), new Vector3(.05f, .95f, .30f), new Vector3(0, -.55f, .83f), new Vector3(0, -.80f, -.60f), new Vector3(0, -.38f, -.92f), new Vector3(0, -.72f, -.55f), new Vector3(-.25f, -.1f, .95f) };
        static readonly float[] TweenBend = { 8, 14, 32, 40, 40, 26, 8 };

        static int Part(float t, out float u, out float h) { int i = 0; while (i < TweenTime.Length - 2 && t > TweenTime[i + 1]) i++; h = TweenTime[i + 1] - TweenTime[i]; u = Mathf.Clamp01((t - TweenTime[i]) / h); return i; }
        static Vector3 Along(Vector3[] v, float t)
        {
            int i = Part(t, out float u, out float h); Vector3 Slope(int k) => k <= 0 || k >= v.Length - 1 ? Vector3.zero : (v[k + 1] - v[k - 1]) / (TweenTime[k + 1] - TweenTime[k - 1]); float a = u * u, b = a * u;
            return v[i] * (2 * b - 3 * a + 1) + Slope(i) * (h * (b - 2 * a + u)) + v[i + 1] * (3 * a - 2 * b) + Slope(i + 1) * (h * (b - a));
        }

        /// <summary>How far the body is in this stroke; called before the feet are placed.</summary>
        void TweenStep(Athlete a, float dt)
        {
            float c = MatchSim.ContactTime[(int)Swing.Tween]; bool swing = a.Swing == Swing.Tween, on = swing ? a.SwingTime < c + .42f : a.Swing == Swing.None && a.Prep > .02f && a.PrepSwing == Swing.Tween;
            tweenAt = swing ? a.SwingTime - c : on ? c * MatchSim.FromPrep * a.Prep - c : tweenAt + dt; if (swing && a.Plan.Valid) tweenBall = a.Plan.Ball; tween = Mathf.MoveTowards(tween, on ? 1 : 0, dt * (on ? 7 : 4.5f));
        }
        /// <summary>The shoes stand wide apart while the racket passes between them.</summary>
        float TweenStance => .17f * Mathf.SmoothStep(0, 1, tween) * Ease(-.45f, -.15f, tweenAt);
        void TweenBody()
        {
            if (tween <= 0) return; float w = Mathf.SmoothStep(0, 1, tween), t = Mathf.Clamp(tweenAt, TweenTime[0], TweenTime[TweenTime.Length - 1]), size = HeadRest / 1.75f; int i = Part(t, out float u, out _); var right = transform.right;
            spine.rotation = Quaternion.AngleAxis(Mathf.SmoothStep(TweenBend[i], TweenBend[i + 1], u) * w, right) * spine.rotation;
            var dir = transform.TransformDirection(Along(TweenRacket, t).normalized); var goal = transform.TransformPoint(Along(TweenHand, t) * size);
            for (int k = 0; k < 2; k++)
            {   // the strings look along the way of the swing; the second time the hand is moved so that they meet the ball
                Hand(upper, fore, hand, goal, w, right + transform.forward * .3f); var face = Vector3.ProjectOnPlane(-transform.forward + transform.up * (t < 0 ? -.4f : .3f), dir).normalized; var turn = Quaternion.LookRotation(face, dir) * Quaternion.Inverse(Racket.rotation); hand.rotation = Quaternion.Slerp(Quaternion.identity, turn, w) * hand.rotation;
                float near = tweenBall != Vector3.zero ? 1 - Mathf.Clamp01(Mathf.Abs(tweenAt) / .16f) : 0; if (k > 0 || near <= 0) break; goal += Vector3.ClampMagnitude(tweenBall - Racket.TransformPoint(Sweet), .4f) * Mathf.SmoothStep(0, 1, near);
            }
            Hand(armL, foreL, LeftHand, transform.TransformPoint(new Vector3(-.52f, 1.02f + .10f * Ease(-.2f, .1f, t), .16f) * size), w * .85f, -right);
        }
    }
}
