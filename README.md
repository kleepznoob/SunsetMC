# RIPDIVE

A VR game for Quest: a parkour race against the clock, played with two gorilla arms, where bodies come apart.

- **Move with your hands.** No stick walking. Push off floors, walls, pipes and trees, and momentum carries on.
- **Race.** Reach the shop before the timer runs out. When it does, THE WHISTLE comes for you and cannot be stopped.
- **Shop.** Buy an upgrade with scrap, take a curse (you have to), vote for the next map, drop through the hatch.
- **Rip.** Grab a limb with a grip and pull. Arms, heads and whole bodies tear. Lose an arm and you go on with one.

## Open it

1. Install **Unity 6000.3.31f1** from Unity Hub, with *Android Build Support* (including OpenJDK and SDK/NDK).
2. Add this folder in Unity Hub and open it. The first import takes a while.
3. The project sets itself up on first open: pipeline, scene, Quest settings, OpenXR. The Console prints a list of what was done.
4. Press **Play**. It works without a headset, using a mouse and keyboard.
5. For the headset: plug in the Quest with developer mode on, then **RIPDIVE > Build for Quest (.apk)**. The file lands in `Builds/RIPDIVE.apk`; install it with `adb install -r Builds/RIPDIVE.apk`.

If a setup line says FAILED, run **RIPDIVE > Set up project again**.

## Controls

| | Headset | Keyboard and mouse |
|---|---|---|
| Move | Push with your hands | WASD + Space |
| Look | Your head, right stick turns | Mouse |
| Dive (class ability) | Right trigger | Click |
| Super push, air hop | Left trigger | Hold Shift while you push |
| Grab and rip | Grips, then pull | F |
| Touch a board | Touch it | Click it |
| Parry | Dive into an attack | Same |
| Leave a run | Hold B or Y | Hold Backspace |
| Watch a demo | | T |

## What is in it

- **3 hand-built stages:** BLUE SKIES (floating islands), RUSTWORKS (an abandoned base), SUNBURN (desert). Ten sections each. Nothing is generated.
- **4 modes:** DIVE RUN (endless rounds), LAST LAP (3 laps, the slowest get cut, the track falls apart), HUNT (one ape is the beast and rips the rest), DAILY (the same three stages and curses for everybody, one clock).
- **The vote wall:** three pictures, one per map. Touch one: its frame turns white and your dot appears under the picture. Everyone's dots show.
- **Levels bought with scrap** (level N costs N x 100), 3 daily quests out of 12 with a streak, 16 upgrades, 16 curses, 7 enemies, 10 furs, 9 hats, 3 classes.
- **Gore:** red, confetti or off, on the settings board.
- **Public servers are a mock.** The list, player counts and ping are made up and the other apes are bots. `Servers.cs` and the bots in `SimBots.cs` are what real networking would replace.

Before going online for real: scores, scrap and ripping are decided on the player's own device now. A server has to decide them, or cheating will be easy.

## How the code is laid out

| Folder | What |
|---|---|
| `Assets/RipDive/Core` | The whole game as plain C#, no Unity in it: movement, stages, enemies, bots, modes, shop, quests, saves, meshes |
| `Assets/RipDive/Unity` | Reads the headset, draws, plays sound |
| `Assets/RipDive/Editor` | First-time setup and builds |
| `Tests/Core` | Tests: `dotnet test Tests/Core` |
| `Tools/Preview` | Plays the Unity scripts on a small stand-in engine and draws them in a browser, so changes can be looked at without Unity |
| `Tools/Art`, `Tools/Sound` | Scripts that made every texture and sound |

After adding files under `Assets` without Unity, run `python3 Tools/Unity/meta.py`.

    dotnet build -c Release Tools/Preview
    dotnet Tools/Preview/bin/Release/net8.0/Preview.dll Tools/out/gore gore
    node Tools/Preview/shot.js Tools/out/gore 1100 620

Scenarios: `lobby boards vote stage0 stage1 stage2 lap hunt gore shop vr long who`.

See [docs/RESEARCH.md](docs/RESEARCH.md) for what was taken from Gilla and DIVE, and what was left alone on purpose.
