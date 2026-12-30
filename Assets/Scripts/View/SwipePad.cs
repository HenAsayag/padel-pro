using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TP = UnityEngine.InputSystem.TouchPhase;

namespace Padel
{
    /// <summary>Follows every finger on the court, and the mouse as one more finger. A finger that goes up leaves a finished trace; the newest one that is still moving can be looked at.</summary>
    public class SwipePad
    {
        const int Mouse_ = -7;
        public class Finger { public int Id; public bool Spent; public readonly SwipeTrace Trace = new SwipeTrace(); public readonly List<Vector2> Px = new List<Vector2>(); public Vector2 First => Px[0]; public Vector2 Last => Px[Px.Count - 1]; }
        readonly List<Finger> down = new List<Finger>(), seen = new List<Finger>(); readonly Queue<Finger> done = new Queue<Finger>();
        /// <summary>A finger came down in this picture, wherever it was.</summary>
        public bool Began { get; private set; }
        public Finger Live { get { for (int i = down.Count - 1; i >= 0; i--) if (!down[i].Spent) return down[i]; return null; } }
        public bool Next(out Finger f) { f = done.Count > 0 ? done.Dequeue() : null; return f != null; }
        public void Clear() { down.Clear(); done.Clear(); Began = false; }

        /// <summary>taken: a part of the screen that belongs to a button.</summary>
        public void Read(System.Func<Vector2, bool> taken)
        {
            Began = false; seen.Clear(); var ts = Touchscreen.current;
            if (ts != null) foreach (var t in ts.touches)
            {
                var ph = t.phase.ReadValue(); if (ph == TP.None) continue; int id = t.touchId.ReadValue(); var px = t.position.ReadValue(); var f = Find(id);
                if (f == null) { if (!(ph == TP.Began || t.press.wasPressedThisFrame) || taken(px)) continue; f = Start(id); }
                if (ph == TP.Canceled) continue; Put(f, px); if (ph == TP.Ended) End(f); else seen.Add(f);
            }
            var m = Mouse.current; if (m != null && !Application.isMobilePlatform)
            {
                var f = Find(Mouse_); var px = m.position.ReadValue(); if (f == null && m.leftButton.wasPressedThisFrame && !taken(px)) f = Start(Mouse_);
                if (f != null) { Put(f, px); if (m.leftButton.isPressed) seen.Add(f); else End(f); }
            }
            for (int i = down.Count - 1; i >= 0; i--) if (!seen.Contains(down[i])) down.RemoveAt(i);
        }
        Finger Find(int id) { foreach (var f in down) if (f.Id == id) return f; return null; }
        Finger Start(int id) { var f = new Finger { Id = id }; down.Add(f); Began = true; return f; }
        void End(Finger f) { down.Remove(f); if (!f.Spent) done.Enqueue(f); }
        static void Put(Finger f, Vector2 px) { f.Trace.Add(px / Mathf.Max(1, Mathf.Min(Screen.width, Screen.height)), Time.unscaledTime); if (f.Px.Count == 0 || (f.Last - px).sqrMagnitude > 4) f.Px.Add(px); }
    }
}
