using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Padel
{
    /// <summary>The gamepads a person can hold. Android TV boxes also report parts of the system as gamepads (on a SHIELD "virtual-search" and
    /// "shield-ask-remote"). They have buttons but no sticks, never send anything and come first in Gamepad.all, so the real pad was never read.</summary>
    public static class Pads
    {
        [Serializable] class Caps { public int[] motionAxes; }
        static readonly Dictionary<int, bool> known = new Dictionary<int, bool>(); static readonly List<Gamepad> real = new List<Gamepad>();

        /// <summary>In the order in which they were connected: the player, then the partner.</summary>
        public static IReadOnlyList<Gamepad> All
        {
            get
            {
                real.Clear(); var all = Gamepad.all;
                for (int i = 0; i < all.Count; i++) { var g = all[i]; if (!known.TryGetValue(g.deviceId, out bool yes)) { var d = g.description; known[g.deviceId] = yes = Real(d.interfaceName, d.capabilities); if (!yes) Debug.Log("PADEL not a gamepad: " + d.product); } if (yes) real.Add(g); }
                return real;
            }
        }
        /// <summary>The pad that was used last.</summary>
        public static Gamepad Used { get { var all = All; for (int i = 0; i < all.Count; i++) if (all[i] == Gamepad.current) return all[i]; return all.Count > 0 ? all[0] : null; } }

        /// <summary>Only Android is asked, and only a device that is known to have no stick or other axis is left out.</summary>
        public static bool Real(string system, string capabilities)
        {
            if (system != "Android" || string.IsNullOrEmpty(capabilities)) return true;
            try { var c = JsonUtility.FromJson<Caps>(capabilities); return c == null || c.motionAxes != null && c.motionAxes.Length > 0; } catch (ArgumentException) { return true; }
        }
    }
}
