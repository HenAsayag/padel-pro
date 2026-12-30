using System.Collections.Generic;
using UnityEngine;

namespace Padel
{
    /// <summary>What one finger did on the court: a tap, or a swipe with a direction, a length, a pace and a bend. Lengths are parts of the short side of the
    /// screen, so the same movement means the same on every phone.</summary>
    public class SwipeTrace
    {
        /// <summary>Up to TapSize the finger only touched. Between Short and Long the ball goes from short to deep, between Slow and Fast from soft to full power, from Bend on the swipe is a curve.</summary>
        public const float TapSize = .035f, TapTime = .8f, Short = .10f, Long = .42f, Slow = .55f, Fast = 3.2f, Bend = .14f, SoftLength = .17f, SoftPower = .30f;
        readonly List<Vector2> at = new List<Vector2>(); readonly List<float> when = new List<float>();
        public int Count => at.Count; public IReadOnlyList<Vector2> Points => at; public float Age => at.Count == 0 ? 0 : when[at.Count - 1] - when[0];
        public void Clear() { at.Clear(); when.Clear(); }
        public void Add(Vector2 p, float t) { if (at.Count > 0 && (p - at[at.Count - 1]).sqrMagnitude < 1e-7f) { if (at.Count > 1 && (at[at.Count - 1] - at[at.Count - 2]).sqrMagnitude < 1e-7f) { when[at.Count - 1] = t; return; } } at.Add(p); when.Add(t); }

        /// <summary>The furthest the finger got from where it came down.</summary>
        public float Spread { get { float m = 0; foreach (var p in at) m = Mathf.Max(m, (p - at[0]).magnitude); return m; } }
        public bool Tap => at.Count > 0 && Spread < TapSize && Age < TapTime;

        public struct Stroke
        {
            public bool Valid; public Vector2 Way; public float Length, Pace, Power, Depth, Curve; public Ask Ask;
            /// <summary>Drawn towards the player instead of towards the net.</summary>
            public bool Back;
        }
        /// <summary>Reads the swipe as it is now, also while the finger is still moving. A rest before the start or after the end does not make it slower.</summary>
        public Stroke Read()
        {
            var s = new Stroke(); int n = at.Count; if (n < 2 || Spread < TapSize) return s;
            int a = 0, b = n - 1; while (a < b - 1 && (at[a + 1] - at[0]).magnitude < .012f) a++; while (b > a + 1 && (at[b - 1] - at[n - 1]).magnitude < .008f) b--;
            var chord = at[b] - at[a]; s.Length = chord.magnitude; if (s.Length < TapSize * .8f) return s; s.Way = chord / s.Length; var left = new Vector2(-s.Way.y, s.Way.x);
            float path = 0, off = 0; for (int i = a + 1; i <= b; i++) { path += (at[i] - at[i - 1]).magnitude; float d = Vector2.Dot(at[i] - at[a], left); if (Mathf.Abs(d) > Mathf.Abs(off)) off = d; }
            s.Pace = path / Mathf.Max(.04f, when[b] - when[a]); s.Power = Mathf.InverseLerp(Slow, Fast, s.Pace); s.Curve = Mathf.Clamp(off / s.Length, -1, 1);      // above 0: the line swings out to the left and comes back, so the ball bends to the right
            s.Back = s.Way.y < -.35f; bool curved = Mathf.Abs(s.Curve) > Bend; bool soft = s.Back || !curved && s.Length < SoftLength && s.Power < SoftPower;
            s.Ask = soft ? Ask.Drop : curved ? Ask.Lob : Ask.Any; s.Depth = s.Back ? -.5f : soft ? Mathf.Lerp(-1, .3f, Mathf.InverseLerp(TapSize, SoftLength, s.Length)) : Mathf.InverseLerp(Short, Long, s.Length) * 2 - 1; s.Valid = true; return s;
        }
    }
}
