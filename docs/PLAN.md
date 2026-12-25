# The Soul Seeker: plan to the demo (Wed 30 Dec 2026)

This file replaces the schedule in the old `DEV_PLAN.md`. The design and its numbers are still in `GAME_DESIGN.md`.
**Any session: read section 1, then do the first unticked task in section 4.**

## 1. Where things are

| Item | Value |
|---|---|
| Project | `D:\Unity\VR Project\the-soul-seeker-VR`, branch `abdulhadi/gameplay` (local, not pushed) |
| Unity | 6000.6.2f1 here. The team's `main` is 6000.3.21f1 (see section 6) |
| Our work | Only in `Assets/_Project/` (code in `Code/`). The team's scenes and prefabs are never edited, only copied |
| Rebuild | Menu **Soul Seeker > Build Everything** regenerates data, animators, prefabs, panels, the test arena and all three levels |
| Levels | `Assets/_Project/Scenes/`: `10_Level1`, `20_Level2`, `30_Throne`; test arena `90_CombatGym` |
| Repeatable tests | **Soul Seeker > Test > Auto-play this level** plays the open level by itself. Single checks: `tools/play_tests/*.cs`, run with `unity cmd script eval --file <file>` |
| Test builds | **Soul Seeker > Build**, written to `D:\Unity\VR Project\Builds` |
| What is really verified | `docs/PROGRESS.md` |
| Old docs | `D:\Unity\VR Project\soul-seeker\docs\` |
| Headset | Standalone (Android build). The exact model is not known yet, so everything stays generic OpenXR |

**Prefabs and generated scenes are built by code.** Change `Code/Editor/SoulSeekerBuilder*.cs` and rebuild, or the next build overwrites hand edits. Numbers live in `Data/*.asset`; the builder resets those too, so change the builder when a number is final.

## 2. What the demo must show

The instructor cares most about how the character, weapon and enemy interact. In priority order:

1. **Must:** move and turn, katana combo and heavy attack, enemies that notice, chase, attack and react, hit feedback (sound, haptics, shards), health, death and restart, soul wisps that both sides fight over, boost and parry, Soul Blast, Level 1 from start to fragment.
2. **Should:** Level 2, the spear and weapon panel, the boss Sarab, a start menu, comfort settings.
3. **Could:** Level 3 as one boss arena, the narrated intro and ending, colour returning, music.
4. **Cut for now:** the hub scenes, aim-to-leap with the stick (jump pads do this job), all stretch features.

Rule: a "Should" starts only when every "Must" works in one run from start to finish.

## 3. Days

| Day | Goal at the end of the day |
|---|---|
| Fri 25 | Combat feels right in the test arena (tasks 1.x) |
| Sat 26 | Level 1 playable from start to fragment (2.x) |
| Sun 27 | Weapon panel, spear, Level 2, boss arena (3.x) |
| Mon 28 | Menu, comfort, sound, polish. **No new features after tonight** (4.x) |
| Tue 29 | Build on the real headset, frame rate, fixes, backup video (5.x) |
| Wed 30 | Demo. Only fixes that take minutes |

## 4. Tasks

Tick a task only when its check passes in Play Mode with no Console errors.

### Fri 25: combat
- [x] 1.1 Project set up: branch, XR packages, builder, sounds. *Check: Build Everything runs, no compile errors*
- [x] 1.2 Enemy AI. *Check: standing still, the player is noticed, chased, attacked and killed*
- [x] 1.3 Player attacks. *Check: each katana swing hits once with the right damage; combo is 20, 20, 30; heavy is 45 and staggers*
- [x] 1.4 Swing look: hand and blade position, trail, enemy attack timing matches the damage moment
- [x] 1.5 Parry, wisps, boost, Soul Blast. *Check: each works by its real input, not only by debug key.*
- [x] 1.6 Sarab (Kuero) uses the shared animations. *Check: no twisted limbs, both swords in hand.* The fight itself is task 3.3
- [ ] 1.7 Ten-minute play test; tune numbers in the builder

### Sat 26: Level 1
- [x] 2.1 Copy the team's Level 1 to `Scenes/10_Level1`. Add the player, islands, enemies (1 / 2 / 3) and linked jump pads
- [x] 2.2 Falling off, invisible edges, colliders. *Check: the player cannot leave an island except by a pad*
- [x] 2.3 Fragment at the shrine: level up, colour returns, next scene loads
- [x] 2.4 Death: fade, restart the level. *Check: works three times in a row*
- [x] 2.5 Short tutorial cards: move, attack, wisp, parry, Soul Blast
- [x] 2.6 First test build. Windows: 190 MB, no errors, the first one took 13 minutes. Android only if the headset is standalone; it needs about 10 GB of free disk
- [ ] 2.7 Try the Unity 6000.3 route in section 6, if the team wants that version

### Sun 27: more content
- [x] 3.1 Weapon panel (left Y button, locked in combat) and the spear
- [x] 3.2 Level 2 in the same way, enemies 2 / 3 / 3 at levels 2 and 3
- [x] 3.3 `30_Throne`: one island, two level 3 guards and Sarab
- [x] 3.4 Full run: Level 1, Level 2, Throne, end panel

### Mon 28: finish and freeze
- [x] 4.1 Start menu: Begin, Comfort, Quit; pause menu on the left menu button
- [x] 4.2 Comfort: snap or smooth turn, vignette off / low / high, seated height
- [x] 4.3 Wind and simple music, sound levels. *Nobody has listened to it yet*
- [x] 4.4 Hands: replace the controller models with gauntlets
- [ ] 4.5 Bug pass. **Feature freeze**

### Tue 29: headset
- [ ] 5.1 Build for the lab's headset (Android for a standalone one, Windows for PC VR)
- [ ] 5.2 72 FPS check, then tune wrist display, reach, haptics and the Soul Blast gesture on the device
- [ ] 5.3 Record a full backup video. Keep one working build that nobody touches

## 5. How each task is checked

1. No compile errors, no new Console errors.
2. Play Mode with real inputs: by hand in the XR Interaction Simulator, or with a virtual controller as in `tools/play_tests/`. Debug keys: F1 heal, F2 soul, F3 wisp, F4 blast, F5 kill all, F6 boost, F7 next scene, F8 god mode, F9 overlay, F10 light attack, F11 heavy, F12 parry.
3. Screenshot in `docs/screenshots/`, tick the box here, commit with the task number.

Only a headset can check comfort, haptic strength, reach and real frame rate. List those as "needs headset", never as done.

## 6. Merging and going back to Unity 6000.3

- Best option: the whole team moves to 6000.6.2f1. Ask Faisal and Hassan first.
- Otherwise: Unity cannot open a newer project in an older version safely, so we do not convert it. Start from the team's `main`, copy in `Assets/_Project/`, `Assets/Samples/`, `Assets/XR/` and `tools/`, add the four packages below, and run **Build Everything**. The packages support Unity 6000.0 and later. This route has **not been tested yet**.
- Packages: `com.unity.xr.interaction.toolkit` 3.6.1, `com.unity.xr.openxr` 1.18.0, `com.unity.xr.management` 4.7.0, `com.unity.pipeline` 1.1.0 (only for the automatic tests).
- Test this on Saturday (task 2.7), not on the last day.

## 7. Risks

| Risk | What we do |
|---|---|
| Headset unknown | Generic OpenXR only. Find out by Sat 26, book a test slot for Mon or Tue |
| Low disk (about 7 GB free) and memory | Close Chrome and Discord while Unity runs. **Ask Abdul Hadi before deleting any Library folder** |
| Kuero may not be free to use | It is ignored by git. If in doubt, Sarab becomes a level 5 red Husk with the crown |
| Teammates change the same scenes | We only work on copies in `_Project` |
| Not enough time | Cut from the bottom of section 2, never from "Must" |

## 8. Needs a person

- [ ] Headset model, and whether it runs alone or through a PC
- [ ] Unity version that Faisal and Hassan use, and any work not on GitHub
- [ ] Exact demo time and length
- [ ] Permission before anything is pushed to the public repo
