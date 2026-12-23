using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Padel
{
    /// <summary>All pages outside the rally: menus, match introduction, results, tournament, tutorial and target challenge.</summary>
    public partial class Game
    {
        enum Mode { Menu, Intro, Play, Results } Mode mode = Mode.Menu; Menu menu; bool ready, cupMatch, champion, cheering; readonly Texture[] faces = new Texture[4]; float introAge; const float IntroTime = 3.4f; Light fill; int lesson = -1, targetScore, editing; float walked; Vector3 walkedFrom; GameObject cupObject;
        static readonly string[] LevelNames = { "קל", "בינוני", "קשה" }, LengthNames = { "מהיר, עד 3 משחקונים", "סט מלא", "הטוב משלושה סטים" }, CameraNames = { "שידור", "קרובה", "גבוהה" }; static readonly float[] Skills = { .15f, .5f, .9f };
        int[] Lineup() { int a = Profile.Player, b = Profile.Partner; var l = new List<int> { a, b }; for (int i = 0; i < 4; i++) if (i != a && i != b) l.Add(i); return l.ToArray(); }

        IEnumerator Boot(string test)
        {
            for (int i = 0; i < 3; i++) if (i != Profile.Venue) venue.Set(i); venue.Set(Profile.Venue); yield return null;
            // faces for the scoreboard, taken once in an empty corner of the world
            var c = new GameObject("Face camera").AddComponent<Camera>(); c.CopyFrom(cam); c.enabled = false; c.fieldOfView = 16; c.farClipPlane = 6; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.13f, .19f, .29f); fill.enabled = true; fill.intensity = 2.6f;
            for (int i = 0; i < 4; i++)
            {
                var v = Instantiate(characterPrefabs[i], new Vector3(0, 60, 0), Quaternion.Euler(0, 180, 0)).GetComponent<CharacterView>(); for (int k = 0; k < 24; k++) v.Pose(.05f, true, new Vector3(0, 60 + v.HeadRest, -3)); var h = v.Head.position + new Vector3(0, .075f, 0); c.transform.position = h + new Vector3(.12f, .02f, -1.35f); c.transform.LookAt(h); fill.transform.position = h + new Vector3(-.7f, .5f, -1.2f); yield return null;
                var rt = new RenderTexture(320, 320, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) ; c.targetTexture = rt; for (int k = 0; k < 3; k++) { c.Render(); yield return null; } c.targetTexture = null; faces[i] = rt; Destroy(v.gameObject); yield return null;
            }
            Destroy(c.gameObject); Build(true, .6f); ready = true; MainPage(); mode = Mode.Menu; sfx.Music(1); hud.Fade(false); if (test != null) StartCoroutine(Shots(test));
        }

        /// <summary>Fade to black, do the change, fade back.</summary>
        IEnumerator Through(Action change)
        {
            busy = true; hud.Fade(true); while (!hud.Dark) yield return null; busy = false; paused = false; AudioListener.pause = false; change(); yield return null; yield return null; hud.Fade(false);
        }
        void Go(Action a) { if (!busy) StartCoroutine(Through(a)); }
        void ToMenu() => Go(() => { sfx.StopSting(); fx.Stop(); saved = null; lesson = -1; cupMatch = false; replay.Clear(); venue.Set(Profile.Venue); venue.Turn(false); Build(true, .6f); mode = Mode.Menu; hud.ShowPlay(false); hud.Hint(""); sfx.Music(1); champion = cheering = false; MainPage(); });

        // ---------------------------------------------------------------- pages
        void Page(string t, string s, Action back, int start, Action<RectTransform> card, params Row[] r) { shotAge = 0; menu.Open(t, s, r, back, start, card); }
        static string OnOff(bool b) => b ? "פועל" : "כבוי";
        int home;
        void MainPage()
        {
            Stand(0, Profile.Player); int was = home; var rows = new List<Row>
            {
                new Row("משחק מהיר", () => Page1(SetupPage, 0), "זוגות, בחירת זירה, רמה ואורך", true), new Row("טורניר", () => Page1(CupPage, 1), "שלושה שלבים בדרך לגביע"), new Row("אימון ואתגר", () => Page1(PracticePage, 2), "חבטות, מטרות והדרכה למתחילים"), new Row("השחקנים", () => Page1(PlayersPage, 3), "שמות, צבעי תלבושת ובחירת שחקן"),
                new Row("הישגים", () => Page1(RecordsPage, 4), "ניצחונות ושיאים"), new Row("הגדרות", () => Page1(() => SettingsPage(MainPage), 5), "קול, תצוגה ומצלמה"), new Row("איך משחקים", () => Page1(HowPage, 6), "מקשים וחוקים"), new Row("קרדיטים", () => Page1(CreditsPage, 7), "מקורות ורישיונות")
            };
            if (!Application.isMobilePlatform) rows.Add(new Row("יציאה", Application.Quit, "סגירת המשחק")); Page("פאדל זוגות", Profile.Taught ? "מה משחקים היום?" : "פעם ראשונה? מומלץ להתחיל בהדרכה שבאימון", null, was, null, rows.ToArray());
        }
        void Page1(Action open, int from) { home = from; open(); }
        void MatchFaces() => Stand(1, Profile.Player, Profile.Partner);
        void SetupPage()
        {
            MatchFaces(); Page("משחק מהיר", Profile.Name(Profile.Player) + " ו" + Profile.Name(Profile.Partner), MainPage, 0, null,
                new Row("התחלה", () => Launch(false), "יוצאים למגרש", true), new Row("השחקן שלי", () => Profile.Name(Profile.Player), d => { Profile.Player += d; MatchFaces(); }, "השחקן שבשליטתך"), new Row("שותף", () => Profile.Name(Profile.Partner), d => { Profile.Mate += d; MatchFaces(); }, "שני הנותרים הם היריבים"),
                new Row("זירה", () => Venue.Names[Profile.Venue], d => { Profile.Venue += d; venue.Set(Profile.Venue); }, "שלוש זירות עם תאורה ואווירה שונות"), new Row("קצב", () => Profile.SpeedNames[Profile.Speed], d => Profile.Speed += d, "מהירות הכדור והשחקנים"), new Row("רמת היריבים", () => LevelNames[Profile.Level], d => Profile.Level += d, "ברמה קלה חלון התזמון רחב יותר"), new Row("אורך", () => LengthNames[Profile.Length], d => Profile.Length += d, "בסט מלא יש נקודת זהב ושובר שוויון"));
        }
        void Launch(bool cup)
        {
            cupMatch = cup; int st = Mathf.Max(0, Profile.Cup); Go(() =>
            {
                menu.Close(); saved = null; lesson = -1; venue.Set(cup ? Profile.StageVenue[st] : Profile.Venue); venue.Turn(false); Build(false, cup ? Profile.StageSkill[st] : Skills[Profile.Level], cup); ClearStand(); fx.Stop(); venue.Focus(0); mode = Mode.Intro; introAge = 0; hud.ShowPlay(false);
                hud.Intro(true, Venue.Names[venue.Now], cup ? "טורניר, " + Profile.Stages[st] : LengthNames[Profile.Length]); sfx.Music(0); sfx.Sting(0); crowd.React(.5f); sfx.React(.6f);
            });
        }
        void IntroStep(float dt)
        {
            introAge += dt; float u = Mathf.SmoothStep(0, 1, Mathf.Clamp01(introAge / IntroTime)), a = Mathf.Lerp(1.15f, 0, u), rad = Mathf.Lerp(12.5f, 15.6f, u); cam.transform.position = new Vector3(Mathf.Sin(a) * rad, Mathf.Lerp(3.2f, 6.5f, u), -Mathf.Cos(a) * rad); cam.transform.LookAt(new Vector3(0, Mathf.Lerp(2.2f, .2f, u), Mathf.Lerp(3, -2.7f, u))); cam.fieldOfView = Mathf.Lerp(56, 43, u);
            if (introAge < IntroTime) return; mode = Mode.Play; camPos = cam.transform.position; camLook = new Vector3(0, .2f, -2.7f); hud.Intro(false); hud.ShowPlay(true); Hints(); hud.Say(sim.Server == me ? "ההגשה שלך" : "מתחילים", sim.Server == me && !touch.On ? Say("החזיקו {hit} ושחררו בירוק") : "", 2.2f);
        }

        void PausePage()
        {
            var r = new List<Row> { new Row("המשך", () => Pause(false), "", true) };
            if (sim.Drill != Drill.None) { if (saved != null) r.Add(new Row("חזרה למשחק השמור", EndDrill)); else r.Add(new Row("אימון אחר", () => PracticePage(PausePage))); }
            else { r.Add(new Row("התחלה מחדש", () => Launch(cupMatch), "המשחק הנוכחי יימחק")); r.Add(new Row("הפסקה לאימון", () => PracticePage(PausePage), "המשחק נשמר וממשיך אחר כך")); }
            r.Add(new Row("הגדרות", () => SettingsPage(PausePage))); r.Add(new Row("תפריט ראשי", ToMenu)); menu.Open("השהיה", sim.Drill != Drill.None ? Hud.DrillNames[(int)sim.Drill] : Venue.Names[venue.Now], r, () => Pause(false));
        }
        void PracticePage() { Stand(0, Profile.Player); PracticePage(MainPage); }
        void PracticePage(Action back)
        {
            Row D(string n, Drill d, string h) => new Row(n, () => { lesson = -1; Enter(() => StartDrill(d)); }, h);
            Page("אימון ואתגר", "אותו כדור שוב ושוב, עד שזה יושב", back, 0, null, new Row("הדרכה למתחילים", () => Enter(() => { lesson = 0; Lesson(); }), "חמישה צעדים קצרים", !Profile.Taught), D("אתגר מטרות", Drill.Targets, $"20 כדורים. השיא שלך: {Profile.BestTargets} נקודות"), D("חבטות יסוד", Drill.Ground, "כדור נוח ליד קו ההגשה"), D("הנחתה", Drill.Smash, "כדור גבוה ליד הרשת"), D("בנדחה", Drill.Bandeja, "חבטת הגנה מעל הראש ששומרת על הרשת"), D("בחאדה", Drill.Bajada, "התקפה על כדור שחוזר גבוה מהזכוכית"), D("פור טרס", Drill.Por3, "הנחתה שיוצאת מעל הדופן בצד"));
        }
        void Enter(Action a) { if (mode == Mode.Play) a(); else Go(() => { ClearStand(); venue.Focus(0); a(); }); }

        // ---- tournament
        void CupPage()
        {
            MatchFaces(); int st = Mathf.Max(0, Profile.Cup); var rows = new List<Row> { new Row(Profile.Cup < 0 ? "התחלת טורניר" : "אל " + Profile.Stages[st], () => { if (Profile.Cup < 0) Profile.Cup = 0; Profile.Save(); Launch(true); }, Venue.Names[Profile.StageVenue[st]] + ", עד 3 משחקונים", true), new Row("השחקן שלי", () => Profile.Name(Profile.Player), d => { Profile.Player += d; MatchFaces(); }), new Row("שותף", () => Profile.Name(Profile.Partner), d => { Profile.Mate += d; MatchFaces(); }) };
            if (Profile.Cup > 0) rows.Add(new Row("טורניר חדש", () => { Profile.Cup = -1; CupPage(); }, "ההתקדמות תימחק"));
            Page("טורניר", "היריבים משתפרים בכל שלב", MainPage, 0, p => { var l = new List<(string, string)>(); for (int i = 0; i < 3; i++) l.Add((Profile.Stages[i] + ", " + Venue.Names[Profile.StageVenue[i]], i < st ? "עברתם" : i == st ? "הבא בתור" : "נעול")); Table(p, "הדרך לגביע", l); }, rows.ToArray());
        }

        // ---- players
        void PlayersPage() { editing = Profile.Player; Page2(0); }
        void Page2(int at)
        {
            Stand(2, editing); void Turn(int d) { editing = (editing + d + 4) % 4; Stand(2, editing); }
            Page("השחקנים", "השמות והצבעים נשמרים במכשיר", MainPage, at, null, new Row("שחקן", () => (editing + 1) + " מתוך 4", Turn, "מעבר בין ארבעת השחקנים"), new Row("שם", () => Profile.Name(editing), d => Rename(), "לחיצה פותחת עריכה, עד 12 תווים") { Go = Rename }, new Row("תלבושת", () => Profile.KitNames[Profile.Kit(editing)], d => { Profile.Kit(editing, Profile.Kit(editing) + d); foreach (var v in stand) v.Dress(editing, Profile.Kit(editing), venue); Profile.Save(); }, "צבע החולצה והמכנסיים או החצאית"), new Row("לשחק עם השחקן הזה", () => { Profile.Player = editing; Profile.Save(); MainPage(); }, "", true));
        }
        void Rename() => menu.Edit("שם השחקן", Profile.Name(editing), s => Profile.Name(editing, s));

        void RecordsPage()
        {
            Stand(0, Profile.Player); int m = Profile.Matches; Page("הישגים", "", MainPage, 0, p => Table(p, "השיאים שלי", new List<(string, string)> { ("משחקים", m.ToString()), ("ניצחונות", m > 0 ? $"{Profile.Wins} ({Mathf.RoundToInt(Profile.Wins * 100f / m)}%)" : "0"), ("גביעים", Profile.Titles.ToString()), ("אתגר מטרות", Profile.BestTargets + " נקודות"), ("הנקודה הארוכה", Profile.LongestRally + " חבטות"), ("החבטה המהירה", Profile.Fastest + " קמ״ש") }), new Row("חזרה", MainPage));
        }
        void SettingsPage(Action back)
        {
            Row V(string n, Func<int> g, Action<int> s) => new Row(n, () => (g() * 10).ToString(), d => s(g() + d), "", () => g() * .1f); var r = new List<Row> { V("מוזיקה", () => Profile.Music, v => Profile.Music = v), V("אפקטים", () => Profile.Effects, v => Profile.Effects = v), V("קהל", () => Profile.Fans, v => Profile.Fans = v),
                new Row("איכות", () => Quality[Profile.Quality].name, d => { Profile.Quality += d; SetQuality(Profile.Quality); }, "קצב תמונות וגובה הציור"), new Row("מצלמה", () => CameraNames[Profile.Camera], d => Profile.Camera += d, "זווית המשחק"), new Row("רעד מצלמה", () => OnOff(Profile.Shake), d => Profile.Shake = !Profile.Shake), new Row("קצב המשחק", () => Profile.SpeedNames[Profile.Speed], d => Profile.Speed += d, "מהירות הכדור והשחקנים"), new Row("ריצה אוטומטית", () => OnOff(Profile.AutoRun), d => Profile.AutoRun = !Profile.AutoRun, "כשלא נוגעים בתנועה, השחקן רץ לכדור לבד"), new Row("הילוך חוזר", () => OnOff(Profile.Replays), d => Profile.Replays = !Profile.Replays) }; if (!Ui.Touch) r.Add(new Row("שורת מקשים", () => OnOff(Profile.Hints), d => { Profile.Hints = !Profile.Hints; if (paused) Hints(); }));
            if (!Application.isMobilePlatform) r.Add(new Row("מסך מלא", () => OnOff(Screen.fullScreen), d => Screen.fullScreen = !Screen.fullScreen)); r.Add(new Row("חזרה", () => { Profile.Save(); back(); })); menu.Open("הגדרות", "", r, () => { Profile.Save(); back(); });
        }
        void HowPage()
        {
            Stand(-1); Page("איך משחקים", "", MainPage, 0, p => { if (Ui.Touch) Table(p, "מסך מגע", new List<(string, string)> { ("תנועה, ועד הקצה לספרינט", "אצבע שמאל"), ("להחזיק ולשחרר בירוק", "חבטה"), ("להחליק את האצבע תוך כדי", "כיוון"), ("כששני היריבים ברשת", "לוב"), ("כדור גבוה", "הנחתה") }, 0); else Table(p, "מקלדת", new List<(string, string)> { ("תנועה", "WASD"), ("חבטה: להחזיק ולשחרר בירוק", "רווח"), ("כיוון", "חצים"), ("ספרינט", "Shift"), ("השותף לרשת / אחורה", "E / Q"), ("לוב / הנחתה", "L / I"), ("בנדחה / בחאדה", "B / N"), ("גב יד / כף יד", "J / K") }, 0); Table(p, "החוקים בקצרה", new List<(string, string)> { ("הכדור קופץ פעם אחת לכל היותר", "רצפה"), ("מותר אחרי קפיצה בצד שלך", "קירות"), ("פגיעה ישירה בקיר היריב: בחוץ", "חבטה"), ("אלכסונית, מתחת למותן", "הגשה"), ("מחליפים אחרי משחקון אי זוגי", "צדדים") }, Ui.Touch ? 290 : 400); }, new Row("להדרכה", () => Enter(() => { lesson = 0; Lesson(); }), "ללמוד תוך כדי משחק", true), new Row("חזרה", MainPage));
        }
        void CreditsPage() { Stand(0, Profile.Player); Page("קרדיטים", "", MainPage, 0, p => { Table(p, "מקורות ורישיונות", new List<(string, string)> { ("Motion", "100STYLE, Mason et al. 2022 (CC BY 4.0)"), ("Heads", "ICT-FaceKit, USC (MIT)"), ("Fonts", "Inter, Noto Sans Hebrew (OFL 1.1)"), ("Music, sound, venues", "Made for this game") }); }, new Row("חזרה", MainPage)); }

        /// <summary>Card with a heading and rows of label and value.</summary>
        static void Table(RectTransform p, string head, List<(string, string)> rows, float up = 0)
        {
            const float h = 40; var b = Ui.Box(p, "Card", Vector2.zero, new Vector2(0, up), new Vector2(640, 76 + rows.Count * h), Ui.Panel); Ui.Label(b.transform, head, 28, Ui.Accent, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-26, -12), new Vector2(580, 44), true);
            for (int i = 0; i < rows.Count; i++) { float y = -60 - i * h; Ui.Label(b.transform, rows[i].Item1, 22, Ui.Soft, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-26, y), new Vector2(400, h)); Ui.Label(b.transform, rows[i].Item2, rows[i].Item2.Length > 24 ? 18 : 23, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(26, y), new Vector2(400, h), true); }
        }

        // ---------------------------------------------------------------- after a match
        void Results()
        {
            bool won = sim.Score.Winner == 0; var m = sim; mode = Mode.Results; hud.ShowPlay(false); hud.Hint(""); replay.Clear(); Profile.Record(m, won); int st = Mathf.Max(0, Profile.Cup); champion = false; string head = won ? "ניצחון!" : "הפסד", under = "";
            foreach (var f in m.Score.Finished) under += (under.Length > 0 ? ",  " : "") + f.a + ":" + f.b; var rows = new List<Row>();
            if (cupMatch)
            {
                if (won) { if (st >= 2) { champion = true; Profile.Titles++; Profile.Cup = -1; head = "אלופי הטורניר!"; } else { Profile.Cup = st + 1; under = "עליתם אל " + Profile.Stages[st + 1] + "   " + under; rows.Add(new Row("אל " + Profile.Stages[st + 1], () => Launch(true), Venue.Names[Profile.StageVenue[st + 1]], true)); } } else rows.Add(new Row("ניסיון נוסף", () => Launch(true), "השלב נשאר פתוח", true));
            }
            else rows.Add(new Row("משחק חוזר", () => Launch(false), "", true)); rows.Add(new Row("תפריט ראשי", ToMenu)); Profile.Save();
            cheering = won; Stand(1, Profile.Player, Profile.Partner); if (won) fx.Confetti(new Vector3(0, 0, -11), champion ? 9 : 4); sfx.Music(2); crowd.React(won ? .8f : .3f); if (champion) sfx.Sting(1);
            string P(int[] a) => a[0] + " : " + a[1]; Page(head, under, ToMenu, 0, p => Table(p, "אנחנו מול היריבים", new List<(string, string)> { ("נקודות ניצחון", P(m.Winners)), ("טעויות", P(m.Errors)), ("חבטות ליד הרשת", P(m.AtNet)), ("הנקודה הארוכה", m.LongestRally + " חבטות"), ("החבטה המהירה", Mathf.RoundToInt(m.FastestKmh) + " קמ״ש") }), rows.ToArray());
        }

        // ---------------------------------------------------------------- practice results, tutorial and target challenge
        const int TargetBalls = 20;
        static readonly (string head, string text, Drill drill, int goal)[] Lessons = { ("צעד 1: תנועה", "רוצו במגרש עם {move}", Drill.Ground, 0), ("צעד 2: חבטה", "כשהכדור מתקרב החזיקו {hit}, ושחררו בירוק", Drill.Ground, 3), ("צעד 3: כיוון", "בזמן ההחזקה כוונו עם {aim} אל העיגול", Drill.Targets, 2), ("צעד 4: הנחתה", "כדור גבוה: החזיקו {smash} ושחררו כשהוא יורד", Drill.Smash, 2), ("צעד 5: בנדחה", "חבטה רכה מעל הראש: החזיקו {bandeja}", Drill.Bandeja, 2) };
        /// <summary>Puts the names of the keys, buttons or touch controls in use into a text.</summary>
        string Say(string s) { bool t = touch.On || Application.isMobilePlatform, p = padUsed; return s.Replace("{move}", t || p ? "המוט השמאלי" : "WASD").Replace("{hit}", t ? "חבטה" : p ? "A" : "רווח").Replace("{aim}", t || p ? "המוט השמאלי" : "החצים").Replace("{smash}", t ? "הנחתה" : p ? "B" : "I").Replace("{bandeja}", t ? "חבטה" : p ? "X" : "B").Replace("{bajada}", t ? "חבטה" : p ? "RT" : "N"); }
        void Lesson() { var l = Lessons[lesson]; StartDrill(l.drill); walked = 0; walkedFrom = me.Pos; Card(); hud.Say(l.head, Say(l.text), 4); }
        void Card()
        {
            if (sim.Drill == Drill.None) return;
            if (lesson >= 0) { var l = Lessons[lesson]; hud.DrillCard(l.head, Say(l.text), l.goal == 0 ? "" : sim.DrillGood + " / " + l.goal); }
            else if (sim.Drill == Drill.Targets) hud.DrillCard(Hud.DrillNames[(int)sim.Drill], $"נשארו {TargetBalls - sim.DrillTries} כדורים, שיא {Profile.BestTargets}", targetScore + " נק׳"); else hud.DrillCard(Hud.DrillNames[(int)sim.Drill], Say(DrillHelp[(int)sim.Drill]), sim.DrillGood + " / " + sim.DrillTries);
        }
        void Drilled(MatchSim.DrillResult d)
        {
            int p = 0; if (sim.Drill == Drill.Targets && d.Good) { float off = Vector3.Distance(new Vector3(d.Landing.x, 0, d.Landing.z), sim.Target); p = off < .45f ? 3 : off < .9f ? 2 : 1; targetScore += p; }
            string side = d.Landing.x < -1.2f ? "שמאל" : d.Landing.x > 1.2f ? "ימין" : "מרכז"; if (d.Hit) hud.Say(d.Good ? p == 3 ? "בול!" : "מצוין" : "עוד פעם", p > 0 ? "+" + p + " נקודות" : d.Landing.z > 0 ? $"{Mathf.RoundToInt(d.Kmh)} קמ״ש, נחיתה בצד {side}" : "הכדור לא נחת במגרש היריב", 1.5f, d.Good); else if (d.Miss != Miss.None) hud.Missed(d.Miss);
            if (d.Good) { sfx.Point(true); crowd.React(.2f); } Card();
            if (lesson >= 0 && Lessons[lesson].goal > 0 && sim.DrillGood >= Lessons[lesson].goal) StartCoroutine(NextLesson());
            else if (lesson < 0 && sim.Drill == Drill.Targets && sim.DrillTries >= TargetBalls) StartCoroutine(Through(TargetResults));
        }
        IEnumerator NextLesson()
        {
            var from = sim; yield return new WaitForSeconds(.9f); if (sim != from || lesson < 0) yield break; lesson++;
            if (lesson < Lessons.Length) { while (paused) yield return null; if (sim == from && lesson >= 0) { sfx.Click(2); Lesson(); } }
            else { Profile.Taught = true; Profile.Save(); hud.Say("סיימת את ההדרכה!", "אפשר לצאת למשחק ראשון", 3); fx.Confetti(new Vector3(0, 1.5f, -4), 2.5f); sfx.Sting(1); lesson = -1; yield return new WaitForSeconds(3.2f); if (sim == from) { if (saved != null) EndDrill(); else ToMenu(); } }
        }
        void LessonWalk() { if (lesson != 0 || sim.Drill != Drill.Ground || paused) return; float d = (me.Pos - walkedFrom).magnitude; walkedFrom = me.Pos; bool was = walked < 9; if (d < 1) walked += d; if (was && walked >= 9) { hud.Say("יופי", "", 1.2f); StartCoroutine(NextLesson()); } }
        void TargetResults()
        {
            bool best = targetScore > Profile.BestTargets; int good = sim.DrillGood; if (best) { Profile.BestTargets = targetScore; Profile.Save(); fx.Confetti(new Vector3(0, 0, -11), 4); } mode = Mode.Results; hud.ShowPlay(false); hud.Hint(""); cheering = best; Stand(0, Profile.Player); sfx.Music(2); sfx.Sting(best ? 1 : 0); int sc = targetScore;
            var r = new List<Row> { new Row("עוד סיבוב", () => Enter(() => StartDrill(Drill.Targets)), "", true) }; if (saved != null) r.Add(new Row("חזרה למשחק השמור", () => Go(() => { ClearStand(); mode = Mode.Play; hud.ShowPlay(true); menu.Close(); venue.Focus(0); EndDrill(); Hints(); }))); r.Add(new Row("תפריט ראשי", ToMenu));
            Page(best ? "שיא חדש!" : "סוף האתגר", "", ToMenu, 0, p => Table(p, "אתגר מטרות", new List<(string, string)> { ("ניקוד", sc.ToString()), ("פגיעות", good + " מתוך " + TargetBalls), ("שיא", Profile.BestTargets.ToString()) }), r.ToArray());
        }

        // ---------------------------------------------------------------- characters standing in front of the menu camera
        readonly List<CharacterView> stand = new List<CharacterView>(); string standKey = ""; int shot; float shotAge, standAge;
        void ClearStand() { foreach (var v in stand) Destroy(v.gameObject); stand.Clear(); standKey = ""; fill.enabled = false; if (cupObject) cupObject.SetActive(false); }
        /// <summary>kind: 0 one player from the waist up, 1 a pair, 2 whole body, -1 nobody.</summary>
        void Stand(int kind, params int[] list)
        {
            string key = string.Join(",", list); shot = kind; if (key == standKey && (list.Length > 0) == stand.Count > 0) return; ClearStand(); standKey = key; standAge = 0;
            for (int i = 0; i < list.Length; i++) { float x = list.Length == 1 ? 0 : i == 0 ? -.36f : .36f; var v = Instantiate(characterPrefabs[list[i]], new Vector3(x, 0, -12), Quaternion.Euler(0, 180 - x * 22, 0)).GetComponent<CharacterView>(); v.name = "Portrait " + (list[i] + 1); v.Dress(list[i], Profile.Kit(list[i]), venue); stand.Add(v); }
        }
        void Stage(float dt)
        {
            standAge += dt; shotAge += dt; float t = Time.time, top = 1.72f; if (stand.Count > 0) { top = 0; foreach (var v in stand) top = Mathf.Max(top, v.HeadRest); }
            float D = shot == 0 ? 2.7f : shot == 1 ? 3.7f : 5.4f, y = shot == 0 ? top - .20f : shot == 1 ? top - .30f : .98f; if (shot < 0) { D = 8; y = 1.9f; } float w = .788f * D * cam.aspect / 1.778f; var pos = new Vector3(w * .19f + Mathf.Sin(t * .35f) * .05f, y + Mathf.Sin(t * .27f) * .02f, -12 - D); if (cheering && shot == 1) pos.y -= .02f;
            for (int i = 0; i < stand.Count; i++) { var v = stand[i]; v.Pose(dt, cheering || standAge % 8 > .4f && standAge % 8 < 3f, pos, cheering, i, stand.Count > 1 ? stand[1 - i] : null); if (shot == 2) v.transform.rotation = Quaternion.Euler(0, 180 + Mathf.Sin(standAge * .45f) * 38, 0); }
            cam.transform.position = pos; cam.transform.rotation = Quaternion.Euler(shot < 0 ? -2 : 1.5f, 0, 0); cam.fieldOfView = 25; camPos = pos; camLook = pos + Vector3.forward * 8; venue.Focus(D);
            fill.enabled = true; fill.transform.position = new Vector3(-1.0f, top + .45f, -13.9f); fill.intensity = venue.Now == Venue.Beach ? 1.2f : venue.Now == Venue.Roof ? 5.5f : 4.2f; fill.color = venue.Now == Venue.Roof ? new Color(1, .86f, .74f) : new Color(1, .95f, .88f);
            if (champion) { if (!cupObject) MakeCup(); cupObject.SetActive(true); cupObject.transform.position = new Vector3(0, top - .60f, -12.75f); cupObject.transform.rotation = Quaternion.Euler(0, t * 30, 0); } else if (cupObject) cupObject.SetActive(false);
        }
        void MakeCup()
        {
            var k = new MeshKit(); Vector2 P(float r, float h) => new Vector2(r, h); k.Lathe(Vector3.zero, 40, P(0, 0), P(.085f, 0), P(.085f, .05f), P(.055f, .06f), P(.022f, .10f), P(.018f, .16f), P(.045f, .19f), P(.095f, .25f), P(.115f, .34f), P(.120f, .42f), P(.112f, .42f), P(.100f, .30f), P(0, .22f));
            for (int s = -1; s <= 1; s += 2) { var h = new Vector3[13]; for (int i = 0; i < 13; i++) { float a = Mathf.Lerp(-1.2f, 1.5f, i / 12f); h[i] = new Vector3(s * (.095f + .075f * Mathf.Cos(a)), .32f + .075f * Mathf.Sin(a), 0); } k.Tube(h, .009f, .009f, 8); }
            cupObject = k.Object("Cup", null, venue.parts.trophy); cupObject.transform.localScale = Vector3.one * .72f;
        }
    }
}
