# Padel Pro: padel in doubles or one on one

A 3D padel game built with Unity, for Windows, Mac, Android and the browser, with online play between any two of them.

**Play now:** `Build/Padel.exe`

**Open the project:** Unity Hub → Add → Add project from disk → this folder (Unity 6000.7.1f1). Open `Assets/Scenes/Match.unity` and press Play.

> **Cloned from Git?** The player models are not included, because four of them are based on real people. To run or build the game, add `Assets/Models/player1.glb` through `player5.glb` (the fifth is the player you design in the game, together with `player5_paint_face.png` and `player5_paint_head.png`), then choose `Padel > Rebuild scene`. The `Build`, `Build-Android` and `Build-Mac` folders are not included either.

## Controls

Hold a shot button to charge and release to hit. A power bar appears next to the player. A full bar is the most accurate, and holding longer costs nothing. Releasing locks power only, so you can keep changing direction until contact. From the moment you press, your player runs to the ball, and the stick or the arrows only aim. Without a press the player neither runs to the ball nor hits, and you can move them yourself. You can run again right after contact. If you run away from the ball, your partner takes it. There are three buttons: hit, lob and smash. The smash needs a high ball. When the ball is too low it becomes a bandeja, a bajada or a full-force hit, faster but with a little more risk.

Position decides: standing far from the ball makes the shot less accurate, and if you do not get there you do not hit. Pressing slightly early or late still becomes a shot. Without a press there is no shot, and the point is lost. In practice mode the timing stays strict.

**Planned soft shot:** hold RB (the R1 button), or F on the keyboard. A red target opens on the opponents' court. Move it with the aim controls and release. A green dot in the middle of the target means no opponent will get there, yellow means maybe, and red means an opponent is close. Opponents react late to this shot, and those who are far away do not make it. Off a very fast ball the shot is harder and can end in the net.

| Action | Keyboard | Gamepad |
|---|---|---|
| Move | WASD | Left stick |
| Sprint (lasts about two seconds, refills on its own) | Shift | LT |
| Send partner to the net / back, until the point ends | E / Q | D-pad up / down |
| Start the next point without waiting | Space | Bottom button |
| Aim | Arrow keys | Left stick while charging, or right stick (leaves the left stick free for running) |
| Hit / serve | Space | Bottom button |
| Lob | L | Top button |
| Smash | K | Left button (X) |
| Soft shot to a marked spot | F, or the right mouse button | RB (R1) |
| Reset aim | C | Left stick click |
| Pause, training and settings | Esc | Start or Select |

**Kick / por tres:** a high smash within 5.8 m of the net, charged to at least 85% and aimed diagonally down and out.

**Special shots:** get them on the Skills page with stars earned by playing: spin 15, off your own wall 25, between the legs 40. Then learn the technique: two demonstrations and four good balls. They have no button. The hit button plays them by itself once the shot is learned and the moment fits: aiming wide to the side gives the spin shot, aiming back at your own glass gives the shot off the wall, and running back after a ball that passed you gives the shot between the legs. The sign on the racket button shows what is about to come out.

**A second gamepad** controls the partner's timing and aim. The partner keeps running on its own.

**Touch screen:** a joystick on the left and two buttons on the right, as in a football game: a large Hit button and a Smash button beside it. Hold a button and you run to the ball, let go as it arrives. Slide up from Hit for a lob, or over to Smash; the power is kept. **Soft shot to an exact spot:** touch the opponents' court, drag the target and lift your finger.

A small point shows where the ball will land. While you hold a shot button, a point on the opponents' court shows where your shot will go: white while loading, green at the best moment to let go. Holding longer costs nothing. Letting go loaded, just before the ball arrives, gives a faster and more exact shot.

## Features

| Area | Contents |
|---|---|
| Your player | The first screen: hair, hair color, beard, skin color, clothes and name. You can also choose one of the four characters. The choice is saved |
| Matches for coins | Choose a place (Beach Club, Tel Aviv Rooftop, Central Arena) and pay the entry. The winner takes the pot, experience and a prize bag. New places open by level. With no coins you can play at the beach for free. The next four places (Barcelona, Paris, Dubai, Madrid) are marked "Later" |
| Rackets | Ten real models with ratings from padelful.com (read on 26 December 2026). Each racket slightly changes power, accuracy and reach, and is visible in the player's hand. The drawings were made for the game, without the manufacturers' logos. Model and manufacturer names belong to their owners |
| Shop and gifts | Bags, outfits and a ball trail, all for coins that can only be earned by playing. Free coins every 4 hours, a daily wheel and three tasks a day |
| Friendly match | No coins, from Practice: doubles or one on one, with a choice of partner or opponent, venue, level and length: first to 3 games, a full set or best of three sets |
| Tournament | Entry costs 1,000 coins. Quarterfinal at the beach, semifinal on the roof and final in the arena. The winner gets 6,000 coins and a cup bag, and a loss ends the tournament |
| Practice and challenge | A six-step tutorial, groundstrokes, smash, bandeja, bajada, por tres and a target challenge with a high score |
| Special shots | Stars earned by playing, three shots and a technique lesson for each |
| Players | Change your player, names and outfit colors |
| Settings | Volume, quality, three cameras, game speed (normal by default, fast, very fast), the point that shows where the ball will land, vibration, replay (off by default) and full screen |
| Online play | Two devices, any mix of Windows, Mac, browser and Android, in one home or two: against each other with partners, one on one, or together against the computer |

The three venues are the Central Arena (night), Tel Aviv Rooftop (sunset) and the Beach Club (day).

Practice is also available from the pause menu. The match and score are kept.

## Online play

Both sides need the same version. One player chooses `Friends` and then `Create a game`, and gets an 8-digit code and a link. Whoever opens the link joins in the browser, on a computer or phone, with nothing to install or type. Players with an installed version choose `Friends` and then `Join with a code`, and type the code. The player who created the game sets the court, speed, length and mode, and presses `Start the match`.

- **Direct connection:** the match itself runs directly between the two devices (UDP, and WebRTC in the browser). Two public message services (MQTT: broker.emqx.io and broker.hivemq.com) are used only to exchange the addresses, which are encrypted with the code, and they do not store them. STUN servers from Google and Cloudflare tell each device its outside address.
- **If the networks block a direct connection:** there is no relay server, so on some mobile networks the connection will fail. On home WiFi it usually works. Between two installed versions you can also install Tailscale on both computers.
- **Disconnects:** the match stops and continues when the line returns. A pause by one player pauses both.

How it is built: `Sim/Duel.cs` runs the same match on both computers. The computer that created the match decides, and the other runs a few steps ahead so that the controls respond at once, and corrects itself with every packet. `Sim/MatchState.cs` writes and restores the full state of the match: every new value that affects play must be added there, and the `RestoredMatchGoesOnTheSame` test finds what is missing. `View/Link.cs` is the connection, `View/Board.cs` the meeting point, `View/Rtc.cs` lets an installed version answer a browser (STUN, DTLS, SCTP), `View/Web.cs` and `Plugins/WebGL/PadelNet.jslib` are the browser side, and `View/Online.cs` holds the screens.

## The light edition

The browser and the phone get the same game and rules with lighter graphics: fewer, thicker hairs (`Tools/web/lean.py`), bodies with fewer triangles (`Thin` in `ProjectSetup.cs`), one light with one shadow (`Padel/Lean` and the `PADEL_PHONE` part of `Character.shader`), and a sky that is drawn once. Build it from a separate project with `Padel > Build browser game` and `Padel > Build Android APK`.

## Mac

The game is also built for Mac: one app for Apple Silicon and Intel, macOS 12 and later, Metal. **It was built and tested on Windows, and has not yet run on a real Mac.**

To build on Windows (Git Bash): `Tools/mac/build.sh`. It needs Unity's Mac Build Support (Mono), Python 3 and the player models. The script builds, signs, checks the signature and packs `Build-Mac/PadelPro-Mac.zip`.

The signature is local (ad hoc), without an Apple developer account. The Mac therefore blocks the game the first time it is opened, and you allow it in System Settings > Privacy & Security > Open Anyway. Full instructions are in `Tools/mac/READ ME FIRST.txt`.

## Project structure

| Path | Contents |
|---|---|
| `Assets/Scripts/Sim` | Ball, rules, scoring, movement and opponents. Independent of the scene |
| `Assets/Scripts/View` | Characters, camera, input, screens and sound |
| `Assets/Editor/ProjectSetup.cs` | Builds the scene and materials. The `Padel` menu in the editor |
| `Assets/Scripts/View/Venue.cs` | The three venues: scenery, lighting, sky and colors |
| `Assets/Scripts/View/Screens.cs` | All menu, tournament, tutorial and results screens |
| `Assets/Scripts/View/Looks.cs` | The options of your player: which parts are worn and in which colors |
| `Assets/Shaders` | Skin, hair and cloth, sky, sea, city and effects |
| `Assets/Tests` | Automated tests (Test Runner) |
| `Tools/mac` | Building, signing and packing the Mac version |

`Padel > Rebuild scene` recreates the scene, materials and textures, and overwrites any manual changes to them.

## Rules

Quick match (default): first to three games, with deuce and advantage. Full set: six games, a golden point at 40:40 and a tiebreak at 6:6.

One bounce, play off the glass after the floor, returns through your own glass allowed, a second serve, and a let when the serve touches the net. A ball that leaves over the side wall is still in play if you can run through the door and return it before the second bounce.

Teams change ends after every odd game, and every six points in a tiebreak. The venue rotates, so your team always stays near the camera.

**One on one:** the same court and the same rules. The serve is diagonal, and the side changes every point.

## Testing and building

- `Assets/Tests`: tests for the ball, rules, aiming, practice, reach and frame rate.
- `Build/Padel.exe -padelShots <folder>`: an automated match with virtual keyboard, gamepads and touch, screenshots and a `report.txt` report.
- `Build/Padel.exe -padelMotion <folder>`: the same match every time. Measures sliding shoes and sudden joint jumps, and saves strips of pictures.
- `Build/Padel.exe -padelDuel <folder> host` and at the same time `-padelDuel <folder> join`: two copies play against each other. `-padelNet 40,15,0.03` adds delay, jitter and packet loss. `-padelCode 12345678` sets the code in advance.
- `Padel > Build Android APK`: builds `Build-Android/Padel.apk` (ARM64, landscape, Android 8 and later). The tools (Java, SDK, NDK) go in an `android-tools` folder next to the project. It needs about 15 GB of free disk space. The APK has a development signature: suitable for direct installation, not for a store.
- **Android TV:** the same APK also appears on the TV home screen (`Assets/Icons/tv_banner.png`) and is played with a gamepad. `View/Pads.cs` ignores system devices that present themselves as a gamepad, such as `virtual-search` on SHIELD.

## Credits

Motion is based on 100STYLE (Mason, Starke, Komura 2022, CC BY 4.0) and the heads on ICT-FaceKit (USC, MIT). The fonts are Inter and Noto Sans Hebrew (OFL 1.1). Music and sound were created for the game. The rackets, benches, ball cart, umpire chair and cup were modelled with [Bob](https://github.com/Bndrwe/bob) (MIT). The credit appears on the credits screen and must stay there.

## Lobs, ball sharing and touch

- When both opponents are at the net, a regular shot with no direction becomes a lob. Aiming with the arrows or stick keeps it a regular shot. Your partner and the opponents lob in this situation too.
- Opponents aim more balls at your player, and a ball between you and your partner is yours.
- On touch screens there is a large two-column menu, a back button, and two shot buttons, Hit and Smash. The ring around the button turns green when it is loaded.
