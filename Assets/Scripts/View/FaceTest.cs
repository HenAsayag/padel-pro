using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Padel
{
    /// <summary>Close pictures of the faces. Command line: -padelFaces folder. Draws every player as a phone does (quality 0) and as a
    /// computer does (quality 2), twice with the camera moved by a hair, so that glitter shows up as a difference.</summary>
    public partial class Game
    {
        /// <summary>Pictures of all phone menus in several screen shapes. Command line: -padelMenus folder. Also looks for texts that leave their row.</summary>
        System.Collections.IEnumerator Menus(string dir)
        {
            Directory.CreateDirectory(dir); while (!ready) yield return null; yield return new WaitForSeconds(.5f); titleOn = false; titleCanvas.enabled = false; Ui.Touch = true; var log = new System.Text.StringBuilder();
            var words = System.Environment.GetCommandLineArgs(); int at = System.Array.IndexOf(words, "-padelPart"), only = at < 0 ? -1 : int.Parse(words[at + 1]), shape = -1;
            foreach (var (w, h) in new[] { (1600, 720), (1334, 750), (1500, 580), (1024, 768), (1280, 720) })
            {
                if (++shape != only && only >= 0) continue; Ui.Touch = shape < 4; float t0 = 0;
                Screen.SetResolution(w, h, false); for (int i = 0; i < 12; i++) yield return null;
                Club.Coins = 1250; Club.Xp = 0; purse = null; shown = -1; Profile.Cup = -1; void Rich() { Club.Get(48000); Club.Xp = 1240; for (int k = 1; k < 5; k++) Club.BuyRacket(k); Club.Buy(1); Club.Buy(0); Club.BuyShirt(1); Club.BuyTrail(1); for (int k = 0; k < 3; k++) Club.End(true, 0, k, Clock); Club.Count(Purse.Tasks[Club.Task(0, Clock)].deed, 99, Clock); shown = Club.Coins; }
                void Fake(bool won, bool more) { cheering = won; Stand(6, Profile.Player, Profile.Partner); var z = new Prize { Won = won, Coins = won ? 5000 : 0, Xp = won ? 50 : 8, From = 180, To = won ? 230 : 188, Bag = more ? 1 : -1, Bonus = more ? 500 : 0, Opened = more ? 1 : -1 }; PrizePage(won, "3 : 1", z, 17, new List<(string, System.Action, string)> { ("Rematch", MainPage, more ? "2,500" : ""), ("Home", MainPage, ""), ("Places", MainPage, "") }, new List<(string, string)> { ("Winners, you and them", "9 : 4"), ("Errors", "3 : 6"), ("Longest rally", "14 shots"), ("Fastest shot", "101 km/h") }, MainPage, won ? "You won!" : "You lost"); }
                var all = new (string, System.Action)[] { ("first", FirstPage), ("home", MainPage), ("places", () => PlacesPage(true)), ("spin", SpinPage), ("tasks", TasksPage), ("shop", ShopPage), ("rackets", () => RacketsPage(0, 0)), ("cup", CupPage), ("ranking", RankPage), ("profile", ProfilePage), ("skills", SkillsPage), ("prize", () => Fake(true, true)), ("prizeless", () => Fake(true, false)), ("lost", () => Fake(false, false)),
                    ("richhome", () => { cheering = false; Rich(); MainPage(); }), ("richplaces", () => PlacesPage(false)), ("later", () => { pick = 5; Places(0); }), ("bagwait", () => BagPage(2)), ("bagopen", () => { Club.Get(9000); OpenBag(Club.Buy(2), MainPage); }), ("richshop", ShopPage), ("richrackets", () => RacketsPage(3, 0)), ("viper", () => RacketsPage(7, 0)), ("richrank", RankPage), ("richcup", () => { Profile.Cup = 1; CupPage(); }), ("cupfinal", () => { Profile.Cup = 2; CupPage(); }), ("giveup", () => { menu.Drive(0, 0, false, false, 0); CupPage(); }), ("quit", QuitPage), ("friendly", () => { Profile.Cup = -1; FriendlyPage(); }), ("court", ChooseCourt), ("solo", () => { Profile.Solo = true; FriendlyPage(); }), ("rival", ChooseMate), ("double", () => { Profile.Solo = false; FriendlyPage(); }), ("practice", PracticePage), ("skill0", () => SkillPage(0, MainPage)), ("skill1", () => { Profile.Points = 60; Profile.Skill(1, 1); SkillPage(1, MainPage); }), ("skillsrich", SkillsPage), ("players", PlayersPage), ("sound", () => SettingsPage(MainPage, 0, 0)), ("view", () => SettingsPage(MainPage, 1, 0)), ("game", () => SettingsPage(MainPage, 2, 0)), ("how", HowPage), ("credits", CreditsPage), ("pause", PausePage), ("online", OnlinePage), ("digits", () => { OnlinePage(); EnterCode(); }), ("wait", () => Connect(true, "39083681")), ("room", () => { roomKnown = true; room.Names[room.Guest] = "Danny"; OnlineLobby(); }), ("roomjoin", () => { Connect(false, "39083681"); roomKnown = true; room.Names[room.Host] = "Danny"; OnlineLobby(); }), ("last", () => { Hangup(); MainPage(); }) };
                foreach (var (n, open) in all)
                {
                    open(); t0 = n == "home" || n == "richhome" ? 2.2f : n == "bagopen" || n.StartsWith("prize") || n == "lost" ? 1.8f : .5f; yield return new WaitForSeconds(t0); var full = ((RectTransform)menu.Canvas.transform); var c = new Vector3[4];
                    foreach (var x in menu.Canvas.GetComponentsInChildren<UnityEngine.UI.Text>()) { if (!x.enabled || x.text.Length == 0 || x.horizontalOverflow == HorizontalWrapMode.Wrap) continue; var r = x.rectTransform; r.GetWorldCorners(c); float k = menu.Canvas.scaleFactor, wide = x.preferredWidth * k, l = x.alignment == TextAnchor.MiddleRight ? c[2].x - wide : x.alignment == TextAnchor.MiddleLeft ? c[0].x : (c[0].x + c[2].x - wide) / 2; if (l < -1 || l + wide > Screen.width + 1 || c[0].y < -40 * k) log.AppendLine($"FAIL {w}x{h} {n}: text leaves the screen: {Ui.He(x.text)}"); var box = r.parent.GetComponent<RectTransform>(); if (box.name == "Inner" || box.name == "Strip" || box.name == "Row" || box.name == "Tile" || box.name == "Tab" || box.name == "Card" || box.name == "Front" || box.name == "Plate") { box.GetWorldCorners(c); if (l < c[0].x - 1 || l + wide > c[2].x + 1) log.AppendLine($"FAIL {w}x{h} {n}: text leaves its box: {Ui.He(x.text)}"); } }
                    foreach (var x in menu.Canvas.GetComponentsInChildren<UnityEngine.UI.Image>()) if (x.name == "Row" || x.name == "Tile" || x.name == "Card") { x.rectTransform.GetWorldCorners(c); if (c[0].x < 0 || c[0].y < 0 || c[2].x > Screen.width || c[2].y > Screen.height) log.AppendLine($"FAIL {w}x{h} {n}: box leaves the screen"); }
                    yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, $"{w}x{h}_{n}.jpg"), t.EncodeToJPG(88)); Destroy(t);
                }
            }
            log.AppendLine("done"); File.WriteAllText(Path.Combine(dir, $"report{only}.txt"), log.ToString()); Application.Quit();
        }

        System.Collections.IEnumerator Faces(string dir)
        {
            Directory.CreateDirectory(dir); while (!ready) yield return null; yield return new WaitForSeconds(1); titleCanvas.enabled = false;
            foreach (int q in new[] { 0, 2 })
            {
                SetQuality(q);
                for (int i = 0; i < 4; i++)
                {
                    enabled = true; Stand(0, i); menu.Canvas.enabled = false; yield return new WaitForSeconds(.8f); enabled = false; var head = stand[0].Head.position + Vector3.up * .07f; cam.fieldOfView = 24;
                    for (int far = 0; far < 2; far++) for (int k = 0; k < 2; k++)
                    {
                        Time.timeScale = 0; cam.transform.position = head + new Vector3(.38f + k * .0012f, .02f, -1.2f) * (far == 0 ? 1 : 2.1f); cam.transform.LookAt(head); yield return null; yield return new WaitForEndOfFrame();
                        var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, $"q{q}_p{i + 1}_{(far == 0 ? "near" : "far")}{k}.png"), t.EncodeToPNG()); Destroy(t);
                    }
                    Time.timeScale = 1;
                }
            }
            File.WriteAllText(Path.Combine(dir, "done.txt"), $"{Screen.width}x{Screen.height}"); Application.Quit();
        }
    }
}
