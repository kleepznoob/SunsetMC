# ZURBAX

A VR game for Quest and PC: a parkour race against the clock, played with two gorilla arms, where bodies come apart.

- **Move with your hands.** No stick walking. Push off floors, walls, pipes and trees, and momentum carries on.
- **Race.** Reach the shop before the timer runs out. When it does, THE WHISTLE comes for you and cannot be stopped.
- **Shop.** Buy an upgrade with scrap, take a curse (you have to), vote for the next map, drop through the hatch.
- **Rip.** Grab a limb with a grip and pull. Arms, heads and whole bodies tear. Lose an arm and you go on with one.

## Open it

1. Install **Unity 6000.3.31f1** from Unity Hub, with *Android Build Support* (including OpenJDK and SDK/NDK).
2. Add this folder in Unity Hub and open it. The first import takes a while.
3. The project sets itself up on first open: pipeline, scene, Quest settings, OpenXR. The Console prints a list of what was done.
4. Press **Play**. It works without a headset, using a mouse and keyboard.
5. For the headset: plug in the Quest with developer mode on, then **ZURBAX > Build for Quest (.apk)**. The file lands in `Builds/ZURBAX.apk`; install it with `adb install -r Builds/ZURBAX.apk`.
6. For a PC headset: **ZURBAX > Build for Windows** (needs *Windows Build Support* on a Mac or Linux). Only this one can have real players, see *Playing with real people*.

If a setup line says FAILED, run **ZURBAX > Set up project again**.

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

- **3 hand-built stages:** BLUE SKIES (floating islands), RUSTWORKS (an abandoned base), SUNBURN (desert). Sixteen sections and about half a kilometre each: a sky ship, a village, a castle, a train yard, a foundry, offices, a buried town, a colossus and more. Nothing is generated.
- **5 modes:** DIVE RUN (endless rounds), LAST LAP (3 laps, the slowest get cut, the track falls apart), HUNT (one ape is the beast and rips the rest), DAILY (the same three stages and curses for everybody, one clock), MONSTER (below).
- **MONSTER: you against 7 apes.** Pick who you are on the wall: Cubey (level 1), Disc (3), Marsh (5), Bomby (8), Shreddy (12) or Corrupt (16). Each has one power on the right trigger; the ripping you do with your hands. The apes fix five machines, and each one takes 15 seconds off your clock. Each kill gives 8 back. The last ape gets both arms back and 40 seconds. Divers can parry a grab (yellow ring), Rushers sprint, Floaters put arms back on. Three arenas of its own, one per map: WINDY FARM, BOILER HALL and OLD FORT (`Arenas.cs`).
- **The vote wall:** three pictures, one per map. Touch one: its frame turns white and your dot appears under the picture. Everyone's dots show.
- **Levels bought with scrap** (level N costs N x 100), 3 daily quests out of 15 with a streak, 16 upgrades, 22 curses, 12 enemies, 3 classes.
- **Every enemy has one trick:** Cubey splits in three, Disc comes back, Shreddy digs under you, Marsh spits goo, Bomby throws bombs, Corrupt takes arms, Toasty shoots toast you can catch and eat, Lootie looks like scrap and steals yours, Magno pulls you in, Ticky puts you back 3 seconds, Bulby blinds you if you look, Boxy only moves when you do not look.
- **Your ape:** drawn fur in 21 colours and four rare ones, 12 hats (Santa hat, wizard hat, road cone, crown and more) and 8 things to wear (Christmas sweater, wizard robe, scarf, bow tie, duck ring, beach shirt, cape, nut chain). Clothes tear with the ape.
- **Your name** floats over your head in pixel letters. Type it on the computer.
- **A mouth that talks:** it moves when you speak, and opens wide when you get hurt. For that, the microphone is only used for how loud and how deep the sound is. Nothing is recorded or saved. Only with voice chat on, in a room with other people, they hear what you say. The switches are on the computer.
- **The lobby** is something to play in: a tree and blocks to climb, monkey bars, a slide, tyres and ropes, a moving platform, trampolines, a hoop with a bin of loose heads and arms to throw at it, a timed gong run, a mirror, and high fives.
- **Gore:** red, confetti or off, on the computer.
- **Voice chat on a PC:** your voice goes through Steam to the players in the same place and comes out of your mouth there, loud up close and gone on the other side of the map. VOICE CHAT switches it off, PLAYERS mutes one person. On a headset nothing is sent.
- **The computer** stands next to the mirror. SERVER: type a code and join it, or go to a random server. A code nobody uses yet makes a private room. COLOR: 21 free colours and the four rare ones. NAME: type yours. SETTINGS: turning, gore, tunnel vision, volume, music, talking mouth, and voice chat on a PC. PLAYERS (PC only): who is in the room, their ping, and mute. There is a keyboard on the desk to hit.
- **Public servers:** real people on a PC, through Steam (see below). On a Quest by itself the list, player counts and ping are made up and the other apes are bots, because Steam does not run there.

## Playing with real people (PC VR)

Rooms, codes and voice go through Steam. That needs a PC with Steam running: a PC headset, or a Quest linked to the PC. Up to 8 players share a room, bots fill the empty places, and every mode except DAILY works.

1. In Unity: **ZURBAX > Add Steam (pick the SDK zip)** and choose the `steamworks_sdk_...zip` from partner.steamgames.com. It takes one file out of it. That file is Valve's and stays out of git, so everybody who builds the game does this once.
2. Start Steam and sign in.
3. **ZURBAX > Build for Windows**, or press Play in the editor.
4. The game goes into a public room by itself: the fullest one that has a place, or a new one when there is none. To play with a friend, type the same code on both computers in the lobby. LEAVE ROOM takes you back to the bots, NEW ROOM opens a room of your own.

To test it you need two PCs with two Steam accounts: Steam allows one account per PC at a time.

It runs on Valve's test number 480, so Steam says you are playing "Spacewar". When the game has its own number, change `App` in `Assets/Zurbax/Unity/Steam/SteamWire.cs`. Everybody in a room needs the same version of the game. When messages change, raise `Protocol` in `GameNet.cs`: old and new versions then no longer see each other's rooms.

How it works: there is no server in the middle. Every machine runs the whole game and decides only what happens to its own player. One of them, the keeper, also runs the bots, the clock and the laps. When the keeper leaves, the next one takes over. Without the Steam file, or with Steam closed, the lobby says so and gives you bots.

## Our own free server (headset and PC together)

The folder `server` is a small room server for [Cloudflare Workers](https://workers.cloudflare.com). The free plan asks for no card. When a day's free part is used up it stops until midnight UTC instead of sending a bill, and the game goes on with bots. By the numbers of the free plan that is about 40 hours of play a day, all players added up.

1. Make a free account at [dash.cloudflare.com](https://dash.cloudflare.com/sign-up).
2. Workers & Pages > Create application > import this repository from GitHub. Name: `zurbax-server`. Root directory: `server`. Deploy command: `npx wrangler deploy`. Under the build settings, set the watch path to `server/*`, or every push restarts the server and throws everybody out of their room.
3. Put the address it shows (`https://zurbax-server.….workers.dev`) into `Assets/Zurbax/Resources/server.txt` and build the game again.

While that file is empty, the game uses Steam on a PC and bots on a headset. With an address, everybody uses this server and Steam is not needed. What people say and do goes through the server to the others in the room; it keeps only the list of open rooms.

`cd server && npm install && npm test` tries the server on your own computer. With `npm run dev` running, `ZURBAX_SERVER=http://127.0.0.1:8787 dotnet test Tests/Core --filter CloudTests` lets whole games play through it.

## The website

`website/` is the page for the game: plain files, nothing to build. The first screen is a real piece of a map drawn live, the vote wall changes the map, and the monsters can be pulled apart. To look at it on your own computer: `cd website && python3 -m http.server`, then open `localhost:8000`.

It lives at https://www.zurbax.com. Vercel follows this repository: every push puts `website/` online, and nothing else (`vercel.json` at the top says so). When the game has a Steam page, put its link in `STEAM` at the top of `website/main.js` and the button shows up.

## What there is to grind for

None of it can be bought, and every bit of it shows, so it is worth having and worth cheating for. `Ladder.cs` and `GameGlory.cs` hold it all.

- **Gold skulls:** five hidden on every stage, off the fast way. 100 scrap each, 500 for a whole map, and all fifteen give you one to wear. You keep them when the run ends, unless the referee ends it.
- **Rare furs:** every rip has a chance to turn you GOLD (1 in 250), DIAMOND (1 in 1,000), GHOST (1 in 4,000) or RAINBOW (1 in 10,000). The odds are on the computer. A second one pays its odds in scrap.
- **Rank:** TWIG, BARK, STONE, IRON, GOLD, DIAMOND, ZURBAX. LAST LAP, HUNT and MONSTER move it up and down, and losing costs more the higher you are. It floats over your head. Being caught cheating costs 100 points and the skulls from that run.
- **Stars:** level 30 can be handed in for a star, ten at most. Each one is 10% more scrap from games and 10% more luck with furs, for good.
- **Gold arms:** 100 apes caught as one monster turns that monster gold.
- **Top 10** in the lobby: rank, best time per map, kills. The other names are made up, and the board says so.

## Anti-cheat

**At the door.** While the start-up screen loads, `Inspector.cs` looks for a rooted headset (su, Magisk, KernelSU, APatch, test keys), mod loaders (MelonLoader, LemonLoader, BepInEx, Scotland2, Harmony, Xposed and others) and hooking tools (Frida, GameGuardian, Cheat Engine, a debugger). If it finds one, the screen goes red, says what to remove, and the game does not start. It looks again every 20 seconds while you play. Nothing it reads leaves the headset. The Unity editor is never checked. Press **F8** in the editor or a development build to see the red screen.

**In the game.** `Referee.cs` knows what arms and gravity can do and watches every step: flying, speeding, teleporting, going through walls, endless stamina, taking no damage, finishing faster than possible. It also checks the game's clock against the real one and whether scrap or levels were edited in memory. A caught run is thrown out with no scrap and no records. Three in a day and you play alone until tomorrow.

**On disk.** Saves are signed, with a backup. An edited save is refused and the last good one comes back. The refused file is kept next to it as `zurbax.txt.refused`.

**To switch on the repack check:** make a development build signed with your own key, find the line `this copy is signed with` in the log, and paste that value into `Signer` in `Integrity.cs`. Until then a re-signed copy of the game is not noticed.

**The owner menu.** There is a small button on the right side of the computer. It asks for the owner's password. Set one in the Unity editor with **ZURBAX > Set the owner password**, then build the game again. Only a salted fingerprint of it goes into the project (`Resources/owner.txt`). With no password set, the button opens the menu in the editor and does nothing in a build. Once open, X on the left hand (M on a keyboard) hangs the menu in front of you, also in a stage:

- ME: fly (hold the dive trigger and point), fast, never hurt, heal, +500 scrap.
- APES: kick, freeze, bring here, go to.
- WORLD: low gravity, stop the clock, lights out, no enemies, win the stage, back to lobby.
- ENEMIES: drop any of the twelve in front of you.

A run with powers in it is worth nothing: no scrap, no records, no quests. It only opens with bots: with real people in the room it stays shut.

**What it cannot do.** All of this runs on the player's own headset, so somebody who takes the game apart can cut it out, and good root hiders can hide. It stops ready-made cheats, not experts. With real people, every game also watches the others (`LineJudge.cs`): somebody who flies, blinks or runs a fast clock is thrown out on every machine that sees it. A server of your own that decides scores and scrap would be stronger. `Referee.cs` has no Unity in it, so the same code can run there. Meta's Platform SDK also offers a server-side check of the headset and the app, which is stronger than anything the game can do alone.

## How the code is laid out

| Folder | What |
|---|---|
| `Assets/Zurbax/Core` | The whole game as plain C#, no Unity in it: movement, stages, enemies, bots, modes, shop, quests, saves, meshes |
| `Assets/Zurbax/Unity` | Reads the headset, draws, plays sound |
| `Assets/Zurbax/Editor` | First-time setup and builds |
| `Tests/Core` | Tests: `dotnet test Tests/Core` |
| `Tools/Preview` | Plays the Unity scripts on a small stand-in engine and draws them in a browser, so changes can be looked at without Unity |
| `Tools/Art`, `Tools/Sound` | Scripts that made every texture and song. `SOUNDS.md` lists where each sound effect comes from (all CC0) |

After adding files under `Assets` without Unity, run `python3 Tools/Unity/meta.py`.

    dotnet build -c Release Tools/Preview
    dotnet Tools/Preview/bin/Release/net8.0/Preview.dll Tools/out/gore gore
    node Tools/Preview/shot.js Tools/out/gore 1100 620

A scripted headset player can also try the game on film, with ticks that are real checks:

    node Tools/Preview/film.js Tools/out/film 14 lobby rip     # quick look: one picture sheet per clip
    node Tools/Preview/film.js Tools/out/film 1 lobby rip      # every frame
    python3 Tools/Preview/film_mix.py Tools/out/film Tools/out/film.mp4 lobby rip

The trailer comes from the same tool. `trailer.py` lists the `t_` clips it wants and cuts them to the beat of the game's songs:

    WIDE=1920 node Tools/Preview/film.js Tools/out/trailer 1 t_wide t_eyes0 t_front0 t_pack t_burn t_worm t_foes t_bomb t_cubey t_rip t_glass t_mon5 t_mon2 t_mon0 t_hunt t_five
    python3 Tools/Preview/trailer.py Tools/out/trailer Tools/out/trailer.mp4

The monster rounds go differently every time, so look at the sheet (`trailer.py … sheet.jpg check`) and move those times first.

The scenes of the website come from it too: the `posters` pictures leave a `.json` next to each map, and `python3 Tools/Preview/site.py <that picture without .json> website/world/<map>.bin` packs one. The clean logo is `node Tools/Art/render.js <folder> clean`.

Scenarios: `boot lobby boards vote stage0 stage1 stage2 lap hunt far0 far1 far2 glory gore shop vr long clock who ape mouth clothes names computer foes tricks worm bombs dark`. `icons` and `posters` make the pictures on the wardrobe boards and the vote wall. Run them again after changing the ape.

**White walls?** Then Unity did not import the pictures. The game says so in the lobby. ZURBAX > Set up project again imports them once more.

**Too slow?** The game lowers its own picture when frames run late (`Pace.cs`, `Frames.cs`). F3 shows the frames per second and how long the game and the graphics took; in a headset they are on the SETTINGS page of the lobby computer. The Unity editor itself is slow, so judge the speed in a build.

`node Tools/Art/render.js Assets/Zurbax/Resources/Art atlas_ape` draws the fur and the cloth patterns again. `dotnet run --project Tools/Export -- <folder>` writes the ape, hats and outfits as OBJ files.

See [docs/RESEARCH.md](docs/RESEARCH.md) for what was taken from Gilla and DIVE, and what was left alone on purpose.
