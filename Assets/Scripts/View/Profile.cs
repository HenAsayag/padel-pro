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
        /// <summary>An Android TV box: no touch screen, played with a gamepad.</summary>
        public static readonly bool Tv = Leanback();
        static bool Leanback()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using var u = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var act = u.GetStatic<AndroidJavaObject>("currentActivity"); using var pm = act.Call<AndroidJavaObject>("getPackageManager"); return pm.Call<bool>("hasSystemFeature", "android.software.leanback"); } catch (System.Exception e) { Debug.LogWarning("PADEL no TV check: " + e.Message); }
#endif
            return false;
        }
        public static int Music { get => I("music", 6); set => I("music", 0, Mathf.Clamp(value, 0, 10)); }
        public static int Effects { get => I("effects", 9); set => I("effects", 0, Mathf.Clamp(value, 0, 10)); }
        public static int Fans { get => I("fans", 7); set => I("fans", 0, Mathf.Clamp(value, 0, 10)); }
        public static bool Shake { get => I("shake", 1) == 1; set => I("shake", 0, value ? 1 : 0); }
        /// <summary>The circle on the far court that shows where the ball will land. The mark of the soft shot stays in any case.</summary>
        public static bool Circle { get => I("circle", 1) == 1; set => I("circle", 0, value ? 1 : 0); }
        /// <summary>Taps and swipes on the court instead of the stick and the racket button. The automatic checks of the other controls play without it.</summary>
        /// <summary>How the computer players play. 0: the classic manner, 1: the way coaches teach, 2: one pair of each, to compare them (the coached pair is the far one).</summary>
        public static int Manner { get => I("manner", Frozen ? 0 : 1); set => I("manner", 0, (value % 3 + 3) % 3); } public static readonly string[] MannerNames = { "Classic", "Like the pros", "One pair of each" };
        public static bool Swipe { get => I("swipe", Frozen ? 0 : 1) == 1; set => I("swipe", 0, value ? 1 : 0); }
        public static bool Hints { get => I("hints", 1) == 1; set => I("hints", 0, value ? 1 : 0); }
        public static bool Replays { get => I("highlights", 0) == 1; set => I("highlights", 0, value ? 1 : 0); }
        /// <summary>Game speed: calm, fast, very fast.</summary>
        public static int Speed { get => I("pace", 0); set => I("pace", 0, (value % 3 + 3) % 3); } public static readonly string[] SpeedNames = { "Normal", "Fast", "Very fast" }; public static readonly float[] Speeds = { 1f, 1.18f, 1.35f };
        /// <summary>Whether the player runs to the ball alone while no direction is held.</summary>
        public static int Camera { get => I("camera", 0); set => I("camera", 0, (value % 3 + 3) % 3); }
        /// <summary>0..3: the four people. 4: the player that was put together on this device (online: the one of the host). 5: the one of the guest.</summary>
        public const int Mine = 4, All = 5; public static int Player { get => I("who", Mine); set => I("who", 0, (value % All + All) % All); }
        /// <summary>1..4: how far the partner (one against one: the opponent) stands behind the player in the list of five.</summary>
        public static int Mate { get => I("mate", 1); set => I("mate", 0, (value - 1 + 4) % 4 + 1); }
        public static int Partner => (Player + Mate) % All;
        /// <summary>One against one instead of two against two.</summary>
        public static bool Solo { get => I("solo", 0) == 1; set => I("solo", 0, value ? 1 : 0); }
        static readonly string[] lookKeys = { "hair", "shade", "beard", "skin" }; static readonly int[] lookFirst = { 2, 1, 0, 1 };
        /// <summary>One choice of the own look: 0 hair, 1 hair colour, 2 beard, 3 skin.</summary>
        public static int OwnLook(int k) => Mathf.Clamp(I(lookKeys[k], lookFirst[k]), 0, Looks.Names[k].Length - 1); public static void OwnLook(int k, int v) { int n = Looks.Names[k].Length; I(lookKeys[k], 0, (v % n + n) % n); }
        public static int[] OwnLook() => new[] { OwnLook(0), OwnLook(1), OwnLook(2), OwnLook(3) };
        /// <summary>The looks of the two self-made players during an online match, sent by their owners.</summary>
        public static int[][] Worn; public static int[] Look(int id) => id < Mine ? null : Worn != null ? Worn[id - Mine] : OwnLook();
        /// <summary>Which of the five models a player uses.</summary>
        public static int Model(int id) => Mathf.Min(id, Mine);
        public static int Venue { get => I("venue", 1); set => I("venue", 0, (value % 3 + 3) % 3); }
        public static int Level { get => I("level", 1); set => I("level", 0, (value % 3 + 3) % 3); }
        public static int Length { get => I("length", 0); set => I("length", 0, (value % 3 + 3) % 3); }
        /// <summary>During an online match the names and colours come from the host.</summary>
        public static string[] Names; public static int[] Kits;
        public static string Name(int i) => Names != null ? Names[i] : OwnName(i); public static string OwnName(int i) { var s = GivenName(i); return s.Length > 0 ? s : i >= Mine ? "My player" : "Player " + (i + 1); }
        /// <summary>The name that was typed on this device, or nothing.</summary>
        public static string GivenName(int i) => Frozen ? test.TryGetValue("name" + i, out var v) ? (string)v : "" : PlayerPrefs.GetString("name" + i, "");
        public static void Name(int i, string s) { if (Frozen) test["name" + i] = s.Trim(); else { PlayerPrefs.SetString("name" + i, s.Trim()); Save(); } }
        public static int Kit(int i) => Kits != null ? Kits[i] : OwnKit(i); public static int OwnKit(int i) => I("kit" + i, 0); public static void Kit(int i, int v) => I("kit" + i, 0, (v % KitNames.Length + KitNames.Length) % KitNames.Length);
        public static readonly string[] KitNames = { "Original", "Red", "Gold", "Green", "Turquoise", "Purple", "Clay", "Wave", "Night" }; public static readonly float[] KitHue = { 0, .995f, .125f, .36f, .50f, .76f, .05f, .57f, .62f }, KitSat = { 1, 1, 1, 1, 1, 1, .95f, 1, .35f }, KitVal = { 1, 1, 1, 1, 1, 1, .85f, .9f, .16f };
        /// <summary>The first six outfits belong to everybody, the others come from the shop.</summary>
        public const int FreeKits = 6;
        /// <summary>Coins, rackets, bags and tasks in one line.</summary>
        public static string Club { get => Frozen ? test.TryGetValue("purse", out var v) ? (string)v : "" : PlayerPrefs.GetString("purse", ""); set { if (Frozen) test["purse"] = value; else PlayerPrefs.SetString("purse", value); } }
        /// <summary>Accent hue of each player's original kit.</summary>
        public static readonly float[] KitFrom = new[] { .05f, .943f, .493f, .218f, .414f };

        /// <summary>The three special shots: 0 not there yet, 1 got with points, 2 the technique is learned.</summary>
        public static int Skill(int k) => I("skill" + k, 0); public static void Skill(int k, int v) => I("skill" + k, 0, Mathf.Clamp(v, 0, 2)); public static readonly int[] SkillPrice = { 15, 25, 40 };
        /// <summary>Points earned by playing, to be spent on shots.</summary>
        public static int Points { get => I("points", 0); set => I("points", 0, Mathf.Max(0, value)); }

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
