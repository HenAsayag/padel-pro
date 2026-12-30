# Padel Pro

A 3D doubles padel game built with Unity: quick matches, a tournament, guided training and three venues, on keyboard, gamepad and touch.

**Play the browser edition:** https://henasayag.github.io/padel-web/

## Getting started

1. Open Unity Hub, choose **Add → Add project from disk** and select this folder (Unity 6000.7.1f1).
2. Open `Assets/Scenes/Match.unity` and press **Play**.

> **Cloned from Git?** The four player models are not included because they are based on real people. To run or build the game, add `Assets/Models/player1.glb` through `player4.glb`, then choose `Padel > Rebuild scene`. The `Build`, `Build-Android` and `Build-Mac` folders are not included either.

## Controls

Hold a shot button to charge and release to hit. The green zone of the bar (78%–93%) is the most accurate; overcharging costs accuracy. Releasing locks power only, so you can keep changing direction until contact. With no movement input, the player moves to the ball automatically (this can be turned off under "Auto run" in the settings). You can run again right after contact. If you run away from the ball, your partner takes it. The regular shot button smashes only when there is no other option; use `I` for a deliberate smash.

The game is forgiving: pressing early, late or the wrong button still becomes a shot. Without a press there is no shot, and the point is lost. Mistakes happen mostly against fast or distant balls. In practice mode the timing stays strict.

| Action | Keyboard | Gamepad |
|---|---|---|
| Move | WASD | Left stick |
| Sprint (lasts about two seconds, refills on its own) | Shift | LT |
| Send partner to the net / back, until the point ends | E / Q | D-pad up / down |
| Start the next point without waiting | Space | Bottom button |
| Aim | Arrow keys | Left stick while charging, or right stick (leaves the left stick free for running) |
| Hit / serve | Space | Bottom button |
| Lob | L | Top button |
| Smash | I | Right button |
| Bandeja | B | Left button |
| Bajada (off the back glass) | N | RT |
| Backhand / forehand | J / K | LB / RB |
| Reset aim | C | Left stick click |
| Pause, training and settings | Esc | Start or Select |

**Kick / por tres:** a high smash within 5.8 m of the net, charged to at least 85% and aimed diagonally down and out.

**A second gamepad** controls the partner's timing and aim. The partner keeps running on its own.

**Touch screen:** a joystick on the left and three buttons, HIT, LOB and SMASH. Aim with the stick or by dragging your thumb on the button.

The yellow ring marks where the ball will land, the white ring where to stand, and the orange-green ring is the target of your shot.

## Features

| Area | Contents |
|---|---|
| Quick match | Choose player, partner, venue, level and length: first to 3 games, a full set or best of three sets |
| Tournament | Quarterfinal at the beach, semifinal on the roof and final in the arena. Opponents improve, and progress is saved |
| Practice and challenge | A five-step tutorial, groundstrokes, smash, bandeja, bajada, por tres and a target challenge with a high score |
| Players | Edit names and outfit colors |
| Settings | Volume, quality, three cameras, game speed (normal by default, fast, very fast), auto run, vibration, replay (off by default) and full screen |

The three venues are the Central Arena (night), Tel Aviv Rooftop (sunset) and the Beach Club (day).

Practice is also available from the pause menu; the match and score are kept.

## Mac

Version 1.5.0 is also built for Mac: one app for Apple Silicon and Intel, macOS 12 and later, Metal. **It was built and tested on Windows, and has not yet run on a real Mac.**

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
| `Assets/Shaders` | Skin, hair and cloth, sky, sea, city and effects |
| `Assets/Tests` | Automated tests (Test Runner) |
| `Tools/mac` | Building, signing and packing the Mac version |

`Padel > Rebuild scene` recreates the scene, materials and textures, and overwrites any manual changes to them.

## Rules

Quick match (default): first to three games, with deuce and advantage. Full set: six games, a golden point at 40:40 and a tiebreak at 6:6.

One bounce, play off the glass after the floor, returns through your own glass allowed, a second serve, and a let when the serve touches the net. A ball that leaves over the side wall is still in play if you can run through the door and return it before the second bounce.

Teams change ends after every odd game, and every six points in a tiebreak. The venue rotates, so your team always stays near the camera.

## Lobs, ball sharing and touch

- When both opponents are at the net, a regular shot with no direction becomes a lob. Aiming with the arrows or stick keeps it a regular shot. Your partner and the opponents lob in this situation too.
- Opponents aim more balls at your player, and a ball between you and your partner is yours.
- On touch screens there is a large two-column menu, a back button and three game buttons: hit, lob and smash. The ring around the button turns green when it is time to release. The lob button pops when a lob is a good idea.

## Testing and building

- `Assets/Tests`: tests for the ball, rules, aiming, practice, reach and frame rate.
- `Build/Padel.exe -padelShots <folder>`: an automated match with virtual keyboard, gamepads and touch, screenshots and a `report.txt` report.
- `Build/Padel.exe -padelMotion <folder>`: the same match every time. Measures sliding shoes and sudden joint jumps, and saves strips of pictures.
- `Padel > Build Android APK`: builds `Build-Android/Padel.apk` (ARM64, landscape, Android 8 and later). The tools (Java, SDK, NDK) go in an `android-tools` folder next to the project. It needs about 15 GB of free disk space. The APK has a development signature: suitable for direct installation, not for a store.

## Credits

Motion is based on 100STYLE (Mason, Starke, Komura 2022, CC BY 4.0) and the heads on ICT-FaceKit (USC, MIT). The fonts are Inter and Noto Sans Hebrew (OFL 1.1). Music and sound were created for the game. The credit appears on the credits screen and must stay there.
