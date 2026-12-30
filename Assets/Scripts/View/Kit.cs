using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Padel
{
    /// <summary>The solid models of the game: rackets, the things beside the court and the cup. They are modelled as scripts for Bob
    /// (padel-web/src/bob, github.com/Bndrwe/bob) and packed into one file, the same way for computer, browser and phone.</summary>
    public static class Kit
    {
        static Dictionary<string, Mesh> all; static readonly Dictionary<(string, int), Mesh> plain = new Dictionary<(string, int), Mesh>();
        public static readonly string[] Shapes = { "racket_round", "racket_tear", "racket_tear", "racket_diamond", "racket_tear", "racket_diamond", "racket_diamond", "racket_diamond", "racket_diamond", "racket_diamond" };
        public static Mesh Get(string name) { if (all == null) Load(); return all.TryGetValue(name, out var m) ? m : null; }
        static void Load()
        {
            all = new Dictionary<string, Mesh>(); var file = Resources.Load<TextAsset>("Kit"); if (!file) return; using var r = new BinaryReader(new MemoryStream(file.bytes)); int count = r.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                string name = new string(r.ReadChars(r.ReadByte())); int n = r.ReadInt32(), parts = r.ReadByte(); var p = new Vector3[n]; var no = new Vector3[n]; var c = new Color32[n]; var uv = new Vector2[n];
                for (int k = 0; k < n; k++) p[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); for (int k = 0; k < n; k++) no[k] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
                for (int k = 0; k < n; k++) c[k] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte()); if (name.StartsWith("racket")) System.Array.Fill(c, new Color32(255, 255, 255, 255));      /* the materials bring the colour */ for (int k = 0; k < n; k++) uv[k] = new Vector2(r.ReadSingle(), r.ReadSingle());
                var m = new Mesh { name = name, vertices = p, normals = no, colors32 = c, uv = uv, subMeshCount = parts }; for (int s = 0; s < parts; s++) { var t = new int[r.ReadInt32()]; for (int k = 0; k < t.Length; k++) t[k] = r.ReadUInt16(); m.SetTriangles(t, s); }
                if (name.StartsWith("racket")) m.RecalculateTangents(); m.RecalculateBounds(); all[name] = m;
            }
        }
        static readonly Color Rubber = new Color(.035f, .036f, .042f);
        /// <summary>Phone and browser: everything but the printed face is one piece with painted corners, so a racket takes two draws instead of four.</summary>
        static Mesh Two(int k)
        {
            var key = (Shapes[k], k); if (plain.TryGetValue(key, out var had) && had) return had; var m = Object.Instantiate(Get(Shapes[k])); m.name = "Racket " + k; var c = new Color[m.vertexCount]; System.Array.Fill(c, Color.white); var rest = new List<int>();
            for (int s = 1; s < 4; s++) { var ink = (s == 1 ? Menu.Hex(Pics.Frames[k]) : s == 2 ? Menu.Hex(Pics.Grips[k]) : Rubber.gamma).linear; foreach (int v in m.GetTriangles(s)) { c[v] = ink; rest.Add(v); } } m.colors = c; m.subMeshCount = 2; m.SetTriangles(rest, 1); return plain[key] = m;
        }
        static readonly Dictionary<(Material, int, int), Material> inks = new Dictionary<(Material, int, int), Material>();
        static Material Ink(Material m, int k, int part, bool painted)
        {
            if (inks.TryGetValue((m, k, part), out var had) && had) return had; var n = new Material(m) { name = m.name }; string map = n.HasProperty("baseColorTexture") ? "baseColorTexture" : "_BaseMap", ink = n.HasProperty("baseColorFactor") ? "baseColorFactor" : "_BaseColor";
            if (part == 0) { n.SetTexture(map, Pics.FaceOf(k)); n.SetColor(ink, Color.white); } else n.SetColor(ink, painted ? Color.white : part == 1 ? Menu.Hex(Pics.Frames[k]) : part == 2 ? Menu.Hex(Pics.Grips[k]) : Rubber.gamma); if (n.HasProperty("_Vertex")) n.SetFloat("_Vertex", part > 0 && painted ? 1 : 0); return inks[(m, k, part)] = n;
        }
        /// <summary>Puts racket k of the shop into a hand. from: the materials of the racket that came with the player; they fit the light of this version.</summary>
        public static void Racket(MeshFilter f, MeshRenderer r, int k, Dictionary<string, Material> from)
        {
            Material M(string part) => from.TryGetValue(part, out var m) ? m : null; var plainMat = M("Plain"); var face = M("Face"); bool two = plainMat;
            if (two) { f.sharedMesh = Two(k); r.sharedMaterials = new[] { Ink(face, k, 0, true), Ink(plainMat, k, 1, true) }; return; }
            f.sharedMesh = Get(Shapes[k]); r.sharedMaterials = new[] { Ink(face, k, 0, false), Ink(M("Frame"), k, 1, false), Ink(M("Grip"), k, 2, false), Ink(M("EVA"), k, 3, false) };
        }
    }
}
