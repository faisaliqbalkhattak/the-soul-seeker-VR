# Progress

**Read this, then `PLAN.md`.** Last session: Sat 26 Dec 2026. The game has an opening story. It runs in the team's Unity version, **6000.3.21f1**.

## The opening story (26 Dec)

Scene `05_Story`, built by `Soul Seeker/Steps/9b Story scene`. It is now the first scene of the game and holds the start menu. **Begin** plays the story, then Level 1 starts.

- The texts are Abdul Hadi's own (26 Dec, evening). Long texts are split into pages, and the action waits for the words.
- Six parts, about 4 minutes 50 seconds: war, peace, dungeon, betrayal, last moment, rise. The player watches from one spot per scene and becomes the king in Level 1.
- **Skip:** hold the trigger (left mouse button) for 1.2 seconds.
- All texts and their times: `Data/Story.asset`, set in `StoryTexts()` (reading speed: `lettersPerSecond`) in `SoulSeekerBuilder.Story.cs`. Subtitles, music and sounds, no voices.
- The boss is now called **Morgat**, the king's brother. Files and prefabs keep the old name `Sarab`.
- Comfort: the scenery shakes, never the view or the floor. The player is only moved in the dark.
- Without the King and Kuero models, plain stand-in figures play the roles, so the scene also works in a fresh clone.
- The loved one (pink) and the mother (green) use `Woman.fbx`, made by `tools/blender/make_woman.py`. The father (gold) the follower (purple) and the enemy king (dark red, golden crown) use the Husk body. All have the facets of the red enemies.
- `StoryDirector` runs the parts, `StoryActor` plays clips without an animator controller, `SoulFlow` draws the soul pieces.

![The war and the dungeon](screenshots/story.jpg)

## The king (26 Dec)

- `tools/blender/rig_king.py` rigs and weights the king: 66 bones, 22,928 triangles, at most 4 bones per vertex. Step `Soul Seeker/Steps/King` builds `Prefabs/King.prefab`.
- `RobeFollow` moves his robe and scabbard after the animation.
- The model stays out of the repository (the character belongs to Ubisoft). Files: `D:\Unity\VR Project\Character\King`.

## Changes after the first play test (these replace the older rules in GAME_DESIGN.md)

| What | Now |
|---|---|
| Soul energy (mana) | Gone |
| Running | 4 m/s instead of 2, with footsteps |
| Block (right grip, right click) | Weapon across the body, left hand supports it, up to 2 seconds, no boost needed. A blocked enemy is thrown back 2 m |
| Counter | Attack within 2 seconds after a block (the blade is golden): dash in, one heavy blow from below in slow motion, enemy thrown back. Katana and spear |
| Soul Blast (cross hands, hold Q) | 1 s hands crossed, a heartbeat, 2 s of soul pieces circling, then slow motion and a sphere that shows the reach. Letting go releases it. Letting go early costs nothing |
| Its price | All health. 10 seconds to live, red blinking edges, countdown |
| Staying alive | A wisp resets the 10 seconds. A soul fragment (end of a level) gives full health. An enemy's hit costs 2 seconds. The island sends wisps while the player is dying |
| Strong enemies (level 3 and up, boss) | Block the blast, lose half of their full health but never die from it, and are thrown out of its reach |

Numbers: `PlayerTuning`, `WeaponData` and `EnemyData`, set in the builder. Tests: `MoveChecks` in the combat gym (24 of 24), `RigChecks` (18 of 18), `DesktopChecks` (16 of 16).

![The game, from the start menu to the ending](screenshots/overview.jpg)

**Teammates:** the work is on the branch `abdulhadi/gameplay-6000.3` and opens in Unity 6000.3.21f1. The first time you open it, Unity takes a while to build its `Library` folder.

## How to try it

1. Open `Assets/_Project/Scenes/05_Story.unity` and press Play. To go straight into a fight, open `10_Level1` instead.
2. Without a headset, click the Game view to play with **mouse and keyboard**:

| Key | Does |
|---|---|
| WASD, mouse | Run, look |
| Left click | Strike. Three quick clicks make a combo |
| Hold left, let go | Heavy blow |
| Hold right click | Block. Then left click: counter |
| Hold Q, let go | Soul Blast, costs all health |
| Tab, M | Weapons (out of combat), menu |
| Esc, H | Free the mouse, hide the help |

3. Tests, in the menu **Soul Seeker > Test**: a bot that plays the level, and checks of all controls. Their log lines start with `BOT` and `CHECK`.

## Verified before these changes, in Unity 6000.6 (Play Mode, virtual headset, mouse and keyboard)

| What | Result |
|---|---|
| The whole game in one run | Start menu, Level 1, Level 2, boss, ending panel. No deaths, played by the bot at 1.5 times normal speed |
| After the ending | Return to start opens the start menu of a new run |
| Controls in VR | 14 of 14: walking, both ways of turning, pause, seated height, heavy attack, Soul Blast by crossed hands and by both grips and triggers |
| Mouse and keyboard | 12 of 12 |
| Death | The level restarts by itself, five times in a row |
| Edges | Twelve tries to leave an island, eight with the stick and four by really walking: always floor under the feet |
| Enemy distance | Enemy heads stay at least 0.8 m from the eyes while they attack |
| Random buttons | A bot mashed random controls for 110 s of play in each level: no errors, no fall, never stuck. Deaths and Start over worked |
| Without Kuero | The level with the red crowned boss, as teammates will see it, played to the ending |
| Katana numbers | Level 2 enemy: 90, 72, 54, 27. Heavy: 90 to 49.5 and it staggers |
| Windows build | No errors, 190 MB, and it starts without Unity. The first one takes 13 minutes, later ones under a minute |

## Difficulty, measured with a bot that reacts like a careful beginner

| Where | Result |
|---|---|
| Level 1 | Lost 10 of 100 health |
| Level 2 | Lost 74 of 130 health |
| Boss | Won 6 of 10 fights: 3 of 5 starting with 160 health, 3 of 5 with 90 |
| Newest full run | Level 1 and Level 2 lost nothing, the boss took 84 of 160 |

- Enemies used to creep forward and reach 45 cm further at the last moment, so stepping back did not help. Both are now in `EnemyData` (`windUpStep`, `strikeSlack`) and much smaller.
- Every fragment now gives full health, so a level always starts with full health.

## Not verified yet

- **A person playing it**, and how the sounds and music actually sound. All are generated by `tools/make_audio.py`
- Mouse and keyboard inside the built game. They pass in the editor, but the automatic test could not get the game window in front
- The first Quest build (28 Dec, 57 MB) has no errors, is signed and marked for Quest 1, 2, 3, 3S and Pro, but it **has not run on a headset yet**. It takes about 25 minutes, 6 GB of disk and most of the memory: close the editor and build with `-batchmode -buildTarget Android -executeMethod SoulSeeker.EditorTools.SoulSeekerBuilder.BuildQuest`. SDK, NDK and Java are shared with the 6000.6 editor (Preferences > External Tools)
- Draw calls: up to 385 in the editor with PC quality and shadows. Shadows are about half of that, and a standalone headset runs without them
- **Needs headset:** comfort, haptic strength, reach, frame rate, the crossed-hands gesture with real tracking, text size

## Worth knowing

- Everything in `_Project` is generated by **Soul Seeker > Build Everything**. The levels are copies of the team's scenes, so run it again when those change.
- Never change scripts while the game is running. It fills the log with errors.
- **Look at warnings too.** On 25 Dec a repeated Build Everything left the Husks without animation, and only a warning showed it. The builder now stops if that happens, and the test bots count warnings.
- Unity grows by about 2 GB after dozens of test runs. Restart it when memory is short.
- A build changes files in `Assets/Settings` and `ProjectSettings` to the newer Unity format. Do not commit those.
- **Blank screen after a build:** happens when git changes those files just before the build, and Unity still says "Succeeded". The builder now reads changed files first, and logs `SOULBUILD BROKEN` if it ever happens again. Start every build once before trusting it.
- Kuero, its material and `Sarab.prefab` are ignored by git on purpose. A copy without them shows a crowned red Husk as the boss.
- The team's text package (TextMesh Pro) is not imported, so all text uses the simple built-in text.
- Unity starts up to four import helpers of about 1 GB each. On Abdul Hadi's PC this is now set to one. The setting is in Preferences > Asset Pipeline.
