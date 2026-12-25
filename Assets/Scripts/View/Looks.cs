using System;
using System.Collections.Generic;
using UnityEngine;

namespace Padel
{
    /// <summary>What people can choose for the player they put together themselves. A look is four numbers: hair, hair colour, beard, skin.</summary>
    public static class Looks
    {
        public static readonly string[][] Names =
        {
            new[] { "Bald", "Buzz cut", "Side part", "Swept back", "Curly", "Long", "Bun" },
            new[] { "Black", "Dark brown", "Brown", "Blond", "Red", "Grey" },
            new[] { "None", "Stubble", "Short beard", "Full beard", "Goatee", "Moustache" },
            new[] { "Fair", "Light", "Tan", "Brown", "Dark", "Deep" },
        };
        static readonly string[][] hair = { new string[0], new[] { "Sides_buzz" }, new[] { "Hair_short", "Sides_short" }, new[] { "Hair_swept", "Sides_short" }, new[] { "Hair_curly", "Sides_short" }, new[] { "Hair_long", "Sides_long" }, new[] { "Hair_bun", "Sides_bun" } };
        static readonly float[] scalp = { 0, .88f, 1.12f, 1.12f, 1.2f, 1.2f, 1.12f };
        static readonly string[][] beard = { new string[0], new string[0], new[] { "Beard_J", "Beard_C", "Beard_M" }, new[] { "Beard_J", "Beard_C", "Beard_M", "Beard_F" }, new[] { "Beard_C", "Beard_M" }, new[] { "Beard_M" } };
        static readonly Vector3[] shave = { default, new Vector3(.55f, .55f, .50f), new Vector3(.62f, .62f, .60f), new Vector3(.80f, .80f, .70f), new Vector3(0, .62f, .60f), new Vector3(0, 0, .65f) };
        // linear light, not screen values
        static readonly Color[] skin = { new Color(1.06f, 1.10f, 1.14f), new Color(1, 1, 1), new Color(.78f, .70f, .60f), new Color(.52f, .38f, .27f), new Color(.27f, .17f, .12f), new Color(.13f, .075f, .055f) };
        // the simple light of phones and browsers has less glow around a face, so dark skin gets a little more of its own
        static readonly float[] lift = { 1, 1, 1.05f, 1.2f, 1.5f, 1.8f };
        static readonly Color[] shade = { new Color(.016f, .013f, .012f), new Color(.050f, .028f, .017f), new Color(.115f, .060f, .030f), new Color(.52f, .33f, .15f), new Color(.30f, .085f, .025f), new Color(.36f, .35f, .34f) };

        public static bool Part(string n) => n.StartsWith("Hair_") || n.StartsWith("Sides_") || n.StartsWith("Beard_");
        public static bool Worn(int[] look, string n) => Array.IndexOf(hair[look[0]], n) >= 0 || Array.IndexOf(beard[look[2]], n) >= 0;
        /// <summary>Keeps every number inside its list, whatever was stored or came over the network.</summary>
        public static int[] Safe(int[] l) { var r = new int[4]; for (int i = 0; i < 4; i++) r[i] = Mathf.Clamp(l[i], 0, Names[i].Length - 1); return r; }

        // one copy of each material for every self-made player; all views of that player share it, so a new colour shows everywhere at once
        static readonly Dictionary<(Material, int, int), Material> made = new Dictionary<(Material, int, int), Material>(); static readonly Dictionary<Material, Material> source = new Dictionary<Material, Material>();
        static Color Screen(Color c, float f = 1, float add = 0) { var g = new Color(c.r * f + add, c.g * f + add, c.b * f + add).gamma; g.a = 1; return g; }
        /// <summary>The material in the colours of this look. part: name of the mesh that wears it.</summary>
        public static Material Colour(Material m, int id, int[] look, string part)
        {
            if (!m) return m; if (!source.TryGetValue(m, out var src)) src = m; string n = src.name; bool face = n.Contains("Skin_"), strip = n.EndsWith("_Hair"), hairs = n.EndsWith("_Hairs"), brow = n.EndsWith("_BrowHair"); if (!face && !strip && !hairs && !brow) return m;
            int kind = part.StartsWith("Beard") ? 1 : 0; if (!made.TryGetValue((src, id, kind), out var c) || !c) { made[(src, id, kind)] = c = new Material(src) { name = src.name + " of player " + id }; source[c] = src; }
            var h = shade[look[1]]; float light = h.maxColorComponent;
            if (face) { var b = src.GetColor("_BaseColor").linear; var s = skin[look[3]] * (Profile.Slim ? lift[look[3]] : 1); c.SetColor("_BaseColor", Screen(new Color(b.r * s.r, b.g * s.g, b.b * s.b))); var a = shave[look[2]]; c.SetVector("_PaintAmount", new Vector4(scalp[look[0]], a.x, a.y, a.z)); c.SetColor("_PaintColor", Screen(h, .75f)); }
            else if (strip) { c.SetColor("_BaseColor", Screen(h, kind == 1 ? 1.7f : 2)); c.SetColor("_Tint2", Screen(h, 1.6f, .02f)); }
            else c.SetColor("_BaseColor", Screen(h, kind == 1 ? .85f : brow && light > .1f ? .55f : 1));
            return c;
        }
    }
}
