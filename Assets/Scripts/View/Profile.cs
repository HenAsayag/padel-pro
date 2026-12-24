using UnityEngine;

namespace Padel
{
    /// <summary>Everything that is kept between sessions: settings, names, kit colours, records and the running tournament.</summary>
    public static class Profile
    {
        static readonly System.Collections.Generic.Dictionary<string, object> test = new System.Collections.Generic.Dictionary<string, object>();
        static int I(string k, int d) => Frozen ? test.TryGetValue(k, out var v) ? (int)v : d : PlayerPrefs.GetInt(k, d); static void I(string k, int d, int v) { if (Frozen) test[k] = v; else PlayerPrefs.SetInt(k, v); }
        /// <summary>True in the browser game (or with -padelWeb): arrows run and aim, A hits, S lobs, D smashes.</summary>
        /// <summary>Phone or browser: the lean look, less work per picture.</summary>
        public static bool Slim => Web || Application.isMobilePlatform;
        public static readonly bool Web = Application.platform == RuntimePlatform.WebGLPlayer || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-padelWeb") >= 0;
        public static int Music { get => I("music", 6); set => I("music", 0, Mathf.Clamp(value, 0, 10)); }
        public static int Effects { get => I("effects", 9); set => I("effects", 0, Mathf.Clamp(value, 0, 10)); }
        public static int Fans { get => I("fans", 7); set => I("fans", 0, Mathf.Clamp(value, 0, 10)); }
        public static bool Shake { get => I("shake", 1) == 1; set => I("shake", 0, value ? 1 : 0); }
        public static bool Hints { get => I("hints", 1) == 1; set => I("hints", 0, value ? 1 : 0); }
        public static bool Replays { get => I("highlights", 0) == 1; set => I("highlights", 0, value ? 1 : 0); }
        /// <summary>Game speed: calm, fast, very fast.</summary>
        public static int Speed { get => I("pace", 0); set => I("pace", 0, (value % 3 + 3) % 3); } public static readonly string[] SpeedNames = { "Normal", "Fast", "Very fast" }; public static readonly float[] Speeds = { 1f, 1.18f, 1.35f };
        /// <summary>Whether the player runs to the ball alone while no direction is held.</summary>
        public static int Camera { get => I("camera", 0); set => I("camera", 0, (value % 3 + 3) % 3); }
        public static int Player { get => I("player", 0); set => I("player", 0, (value % 4 + 4) % 4); }
        /// <summary>1..3: the partner's distance from the player in the list of four.</summary>
        public static int Mate { get => I("mate", 1); set => I("mate", 0, (value - 1 + 3) % 3 + 1); }
        public static int Partner => (Player + Mate) % 4;
        public static int Venue { get => I("venue", 1); set => I("venue", 0, (value % 3 + 3) % 3); }
        public static int Level { get => I("level", 1); set => I("level", 0, (value % 3 + 3) % 3); }
        public static int Length { get => I("length", 0); set => I("length", 0, (value % 3 + 3) % 3); }
        /// <summary>During an online match the names and colours come from the host.</summary>
        public static string[] Names; public static int[] Kits;
        public static string Name(int i) => Names != null ? Names[i] : OwnName(i); public static string OwnName(int i) { var s = GivenName(i); return s.Length > 0 ? s : "Player " + (i + 1); }
        /// <summary>The name that was typed on this device, or nothing.</summary>
        public static string GivenName(int i) => Frozen ? test.TryGetValue("name" + i, out var v) ? (string)v : "" : PlayerPrefs.GetString("name" + i, "");
        public static void Name(int i, string s) { if (Frozen) test["name" + i] = s.Trim(); else { PlayerPrefs.SetString("name" + i, s.Trim()); Save(); } }
        public static int Kit(int i) => Kits != null ? Kits[i] : OwnKit(i); public static int OwnKit(int i) => I("kit" + i, 0); public static void Kit(int i, int v) => I("kit" + i, 0, (v % KitNames.Length + KitNames.Length) % KitNames.Length);
        public static readonly string[] KitNames = { "Original", "Red", "Gold", "Green", "Turquoise", "Purple" }; public static readonly float[] KitHue = { 0, .995f, .125f, .36f, .50f, .76f };
        /// <summary>Accent hue of each player's original kit.</summary>
        public static readonly float[] KitFrom = new[] { .05f, .943f, .493f, .218f };

        // records
        public static int Matches { get => I("matches", 0); set => I("matches", 0, value); } public static int Wins { get => I("wins", 0); set => I("wins", 0, value); }
        public static int Titles { get => I("titles", 0); set => I("titles", 0, value); } public static int BestTargets { get => I("targets", 0); set => I("targets", 0, value); }
        public static int LongestRally { get => I("rally", 0); set => I("rally", 0, value); } public static int Fastest { get => I("fastest", 0); set => I("fastest", 0, value); }
        /// <summary>Full screen size: 0 the size of the desktop, 1 the largest size the screen offers, 2 1440 lines when that lies between them.</summary>
        public static int Size { get => I("size", 1); set => I("size", 0, (value % 3 + 3) % 3); }
        /// <summary>A Mac with a small graphics part starts one step lower, so the first match is smooth.</summary>
        static readonly bool Light = Application.platform == RuntimePlatform.OSXPlayer && (SystemInfo.graphicsDeviceName.Contains("Intel") || SystemInfo.graphicsDeviceName == "Apple M1" || SystemInfo.graphicsDeviceName == "Apple M2");
        public static int Quality { get => I("quality", Application.isMobilePlatform ? 0 : Web || Light ? 1 : 2); set => I("quality", 0, (value % 4 + 4) % 4); }
        public static bool Rumble { get => I("rumble", 1) == 1; set => I("rumble", 0, value ? 1 : 0); }
        public static bool Taught { get => I("taught", 0) == 1; set => I("taught", 0, value ? 1 : 0); }
        // tournament: the stage to play next, or -1
        public static int Cup { get => I("cup", -1); set => I("cup", 0, value); }
        public static readonly string[] Stages = { "Quarter-final", "Semi-final", "Final" }; public static readonly int[] StageVenue = { Padel.Venue.Beach, Padel.Venue.Roof, Padel.Venue.Arena }; public static readonly float[] StageSkill = { .25f, .55f, .85f };
        public static void Record(MatchSim m, bool won) { Matches++; if (won) Wins++; LongestRally = Mathf.Max(LongestRally, m.LongestRally); Fastest = Mathf.Max(Fastest, Mathf.RoundToInt(m.FastestKmh)); Save(); }
        public static void Save() { if (!Frozen) PlayerPrefs.Save(); }
        /// <summary>The automatic check runs on clean values and never touches the user's own.</summary>
        public static bool Frozen;
        /// <summary>Real time since the last frame. While the game films itself every frame counts as the same small step, however long it takes to draw.</summary>
        public static float Step => Filming ? Time.captureDeltaTime : Time.unscaledDeltaTime; public static bool Filming;
    }
}
