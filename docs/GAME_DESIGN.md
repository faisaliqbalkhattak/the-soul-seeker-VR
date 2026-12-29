# The Soul Seeker — Game Design Document

Version 1.0 · 15 Nov 2026 · CS-365 Virtual and Augmented Reality (NUST SEECS)
Team: Abdul Hadi Asad (lead), Muhammad Hassan Ali, Faisal Iqbal

This document says **what the game is**. `DEV_PLAN.md` says **how and in what order it gets built**. If the two disagree, this document wins on design and `DEV_PLAN.md` wins on scope and schedule.

Every number here is a starting value. All of them live in ScriptableObjects so they can be tuned without code changes.

---

## 1. One-paragraph pitch

You are Zaryan, the overthrown king of Asmaan, a kingdom of islands floating above the clouds. Your vizier could not kill you, so he broke your soul into three fragments and scattered them across the sky. You wake as a hollow figure in a world drained of colour. Leap from island to island, cut down the soulless Husks that guard each one, fight them for the drifting soul wisps that leak from your own broken soul, and take the fragments back. Each fragment returns strength to you and colour to the world.

A full playthrough is **12–15 minutes**, so the lab instructor sees every mechanic in one sitting.

## 2. Design pillars

Every feature is judged against these. If a feature serves none, it is cut.

1. **Readable duels.** The instructor wants to see character–weapon–enemy interaction. Every attack has a wind-up, an impact, and a reaction that can be seen, heard, and felt in the controller.
2. **The soul is contested.** Soul wisps help whoever reaches them first. The player and the enemies compete for the same resource, which makes every fight different.
3. **The sky is the level.** Floating islands, leaps across open air, enemies knocked off edges. Height is used for spectacle, never for discomfort.
4. **Small and polished beats big and sloppy.** Three levels, two weapons, one enemy family, one special move. Depth comes from how these combine.

## 3. Fixed scope (approved by the lab engineer)

| Area | Decision |
|---|---|
| Levels | 3 levels, 3–4 islands each |
| Weapons | Katana and spear only. No ranged weapons in the core game |
| Special move | Soul Blast, cast by crossing the controllers |
| Attacks | Trigger-based: a button press plays the attack animation |
| Traversal | Aim-and-leap between islands (no portals) |
| Enemies | One enemy family that scales by level (bulkier and more armoured) |
| Look | Stylised, flat, SUPERHOT-inspired |
| Platform | Standalone VR headset, Unity + URP, Blender for assets |

Ranged weapons and other extras are in section 16 (stretch) and are only built after a working game exists and has been pre-reviewed.

---

## 4. Story and world

### 4.1 Backstory

Asmaan was a kingdom of islands held in the sky by the soul of its king. The vizier, Sarab, wanted the throne. A king whose soul holds up the land cannot simply be killed, so Sarab performed a sundering: he split Zaryan's soul into three fragments and hid them across the sky.

- The **Fragment of Heart** (courage) lies in the Shattered Courtyard.
- The **Fragment of Mind** (memory) lies in the Ashen Grove.
- The **Fragment of Crown** (will) Sarab keeps for himself in the Void Citadel.

When the soul broke, three things happened, and each one explains part of the game:

1. **Colour left the world.** Everything is white and grey. This is why the game looks the way it does. Each recovered fragment returns one band of colour.
2. **The people were emptied.** The king's soldiers became **Husks**: red crystalline bodies with no will, loyal to whoever holds the fragments.
3. **The fragments leak.** Each fragment sheds small **soul wisps** that drift through the level. A wisp briefly empowers anything that absorbs it, king or Husk.

### 4.2 The player character

Zaryan is hollow too: a body of pale blue-white crystal. The player only ever sees their own hands and forearms (faceted crystal gauntlets) and their weapon. As fragments are recovered, glowing blue veins spread across the gauntlets.

### 4.3 Narration script (English, AI voice or recorded)

Keep the delivery calm and tired, not theatrical. Every line is skippable.

| ID | When | Line |
|---|---|---|
| N01 | Intro cutscene | "Asmaan was a kingdom above the clouds, and I was its king." |
| N02 | Intro cutscene | "My vizier, Sarab, wanted the throne. He could not kill me. So he broke my soul in three, and scattered the pieces across the sky." |
| N03 | Intro cutscene | "The colour left the world that day. My soldiers became Husks. Empty. Obedient. His." |
| N04 | Intro cutscene | "I woke in the ruins of my own throne room, with a sword and one thought. Find the pieces. Take it all back." |
| N05 | First enemy seen | "They do not know me. Good. I will not have to hesitate." |
| N06 | First wisp appears | "That light is mine. A scrap of my own soul. If they reach it first, it will serve them instead." |
| N07 | First boost | "I remember this. Strength. Now I can turn their blades aside." |
| N08 | Fragment of Heart | "Courage. I had forgotten the weight of it." |
| N09 | Level 2 start | "The Grove. I planted these trees. Sarab burned them white." |
| N10 | Fragment of Mind | "I remember their names now. Every soldier I have cut down today." |
| N11 | Level 3 start | "The Citadel. He built it from what was left of my palace." |
| N12 | Sarab appears | "Sarab. You are wearing my crown." |
| N13 | Fragment of Crown | "Whole. After all this, whole." |
| N14 | Ending | "Colour came back to Asmaan that morning. The Husks woke, one by one, and looked at their hands. I did not tell them what those hands had done. A king carries that alone." |
| N15 | On death (random 1 of 3) | "Not yet." / "Again." / "The soul scatters. It gathers." |

---

## 5. Core loop

**Moment to moment (seconds):** watch the enemy wind up → strike, step back, or parry → feel the hit → enemy reacts.

**Island loop (1–2 minutes):** land → Husks notice and charge → fight while competing for wisps → last Husk shatters → the next island's beacon lights → leap.

**Level loop (4–5 minutes):** cross 3–4 islands → clear the final island → take the fragment (level up, colour returns) → walk through the gate.

**Game loop (12–15 minutes):** Hub → Level 1 → Level 2 → Level 3 → Ending.

---

## 6. Controls

Written for a generic OpenXR controller pair (thumbstick, trigger, grip, two face buttons per hand). The weapon is always in the **right** hand. The left hand is free.

| Input | Action |
|---|---|
| Left thumbstick | Move (continuous, head-relative, 2.0 m/s) |
| Right thumbstick left/right | Turn (snap 45° by default, smooth optional) |
| Right thumbstick forward (hold, then release) | Aim a leap, then leap |
| Right trigger (tap) | Light attack, chains into a combo |
| Right trigger (hold 0.5 s, release) | Heavy attack |
| Right grip | Parry (only works while boosted) |
| Cross both controllers in front of the chest (hold 0.3 s) | Soul Blast |
| Both grips + both triggers (hold 0.5 s) | Soul Blast fallback, if gesture tracking is unreliable |
| Touch a wisp with either hand, or walk into it | Absorb the wisp |
| Left secondary button (Y) | Open or close the weapon panel (out of combat only) |
| Left menu button | Pause menu (resume, comfort settings, return to hub) |
| Look at left wrist | See the health and soul bars |

**Keyboard debug keys** (editor and development builds only, for testing without a headset):

| Key | Effect |
|---|---|
| F1 | Heal to full |
| F2 | Fill the soul bar |
| F3 | Spawn a wisp 2 m in front of the player |
| F4 | Fire Soul Blast (skips the gesture) |
| F5 | Kill all enemies on the current island |
| F6 | Give the player a boost |
| F7 | Load the next scene |
| F8 | Toggle god mode |
| F9 | Toggle the on-screen debug overlay (FPS, state names) |

---

## 7. Player systems

### 7.1 Health, soul, and levels

| Player level | Reached by | Max health | Damage multiplier | Boost duration | Unlocks |
|---|---|---|---|---|---|
| 1 | Start | 100 | 1.00 | 10 s | Katana |
| 2 | Fragment of Heart | 130 | 1.25 | 12 s | Spear |
| 3 | Fragment of Mind | 160 | 1.50 | 14 s | Soul Blast radius +1 m |

- **Health** does not regenerate. Taking a fragment heals 50% of max health. Health carries over between levels.
- **Soul bar** holds 0–100. It starts each level at 30.

| Soul source | Amount |
|---|---|
| Light or heavy hit landed | +8 |
| Enemy killed | +15 |
| Successful parry | +10 |
| Wisp absorbed | +40 (and starts a boost) |
| Soul Blast cast | −60 |

### 7.2 Boost (the "charged" state)

Absorbing a wisp starts a boost. While boosted:

- Damage ×1.3 and attack animations play 15% faster.
- **Parry is enabled.** This is the only time the player can parry.
- Blue rays stream upward from the player's hands and weapon, the blade glows, and a low hum plays.
- A ring on the wrist display drains to show time remaining. The hum rises in pitch for the last 2 seconds.

Absorbing a second wisp while boosted resets the timer to full. It does not stack.

### 7.3 Taking damage and dying

- The player's hurtbox is a capsule under the headset (radius 0.25 m, head to floor).
- On hit: both controllers pulse (0.5 strength, 0.15 s), a red flash appears at the edge of vision for 0.3 s, and a dull impact sound plays. The camera is never shaken or moved.
- There is no dodge button. Physically stepping back or leaping away is the dodge.
- At 0 health: enemies freeze, the world fades to white over 1.5 s, a death line plays (N15), and the current level reloads from its entry snapshot.

---

## 8. Combat

### 8.1 How a trigger-based attack works in first person

The weapon is held in the tracked right hand, so the player aims by pointing their arm. Pressing the trigger plays a short authored swing on the weapon itself:

1. The weapon model sits on a `WeaponPivot` under the right-hand anchor.
2. On trigger, the pivot plays an attack clip (rotation and position curves relative to the hand). The hand stays tracked the whole time, so the swing always goes where the player is pointing.
3. Each clip has three phases: **wind-up** (hitbox off), **active** (hitbox on, trail visible), **recovery** (hitbox off, next input buffered).
4. During the active phase, the blade is swept from its previous position to its current one every frame, so fast swings cannot pass through an enemy without registering.
5. Each swing can hit each enemy once.

### 8.2 Weapons

| | Katana | Spear |
|---|---|---|
| Role | Fast, close, single-target | Slow, long reach, crowd control |
| Reach | 1.0 m | 2.2 m |
| Light attacks | 3-hit combo: right diagonal (20), left diagonal (20), overhead (30) | 2-hit combo: thrust (28), thrust (28) |
| Light timing (wind-up / active / recovery) | 0.08 / 0.15 / 0.20 s | 0.15 / 0.12 / 0.35 s |
| Heavy attack | Rising slash, 45 damage, staggers | Wide sweep, 35 damage to every enemy in a 150° arc, knocks back 2 m |
| Heavy timing | 0.5 s charge, 0.2 s active, 0.4 s recovery | 0.5 s charge, 0.25 s active, 0.5 s recovery |
| Combo reset | 0.8 s without input | 0.8 s without input |
| Trail colour | White, blue when boosted | White, blue when boosted |

### 8.3 Damage formula

```
damage = weaponBase × playerLevelMultiplier × (boosted ? 1.3 : 1.0) × (1 − enemyArmour)
if enemy is staggered by a parry: damage × 2
```

Soul Blast ignores armour.

### 8.4 Hit feedback (the "feel" checklist)

Every landed hit triggers all of these in the same frame:

| Channel | Light hit | Heavy hit | Kill |
|---|---|---|---|
| Haptics (right hand) | 0.3 strength, 0.06 s | 0.6 strength, 0.12 s | 0.8 strength, 0.2 s |
| Hit-stop | Enemy animation freezes 0.05 s | 0.09 s | none |
| Visual | Enemy flashes white for 0.1 s, 6–8 red shards burst from the contact point | Same, 15 shards, enemy slides back 0.5 m | Enemy shatters into about 40 shards that fall and fade |
| Audio (spatial, at contact point) | Glass crack | Heavier crack and low thump | Full shatter |

Hit-stop only freezes the enemy's animator. The player's view and hands are never frozen.

### 8.5 Parry

- Only possible while boosted.
- Every enemy attack has a **telegraph**: at wind-up, the Husk's blade-arm flashes from red to white and a rising "shing" plays. The parry window is from the start of the telegraph to the moment the hitbox turns on.
- Pressing the right grip inside the window is a successful parry: a blue spark burst at the weapon, a hard clang, haptics at 0.7 for 0.15 s, soul +10, and the enemy is **staggered** for 1.5 s (takes double damage).
- Pressing grip outside the window while boosted raises a guard pose for 0.4 s with a 0.6 s cooldown, so it cannot be spammed.
- Pressing grip while not boosted does nothing except a faint tick in the controller and a brief dim flicker on the blade, which teaches that soul is required.

### 8.6 Soul Blast

- **Gesture:** in head-relative space, the left controller is to the right of the right controller by at least 5 cm, the two are within 0.30 m of each other, both are 0.1 m or more in front of the head and below eye level. Held for 0.3 s.
- **Charge feedback:** during the 0.3 s hold, both controllers ramp from 0 to 0.5 haptic strength and blue light gathers at the crossed wrists. This tells the player the gesture is being recognised.
- **Requirement:** soul bar at 60 or more. If lower, the wrists flicker dimly and nothing fires.
- **Effect:** a blue shockwave ring expands from the player to a 5 m radius (6 m at player level 3) over 0.4 s. Every enemy inside takes 40 × level multiplier damage, ignoring armour, and is thrown 4 m directly away. Enemies thrown past an island's edge fall and shatter.
- **Feedback:** full-strength haptics on both hands for 0.3 s, a deep bass hit, the ring VFX, and nearby wisps are pushed outward.
- **Cooldown:** 3 s.
- Frames where a controller's tracking is not fully valid are ignored, so a tracking glitch cannot fire it.

### 8.7 Combat state

The game is "in combat" whenever at least one enemy has noticed the player. In combat, the weapon panel cannot be opened and inter-island leaps are locked.

---

## 9. Enemies: the Husks

### 9.1 Look

A Husk is a faceted red crystal humanoid with no face. Its right forearm ends in a crystal blade, so it needs no separate weapon. Higher levels are taller and broader, and grow darker armour plates over the shoulders, chest, and head. A row of small glowing pips on the chest shows its level (1–5).

### 9.2 Level table

| Enemy level | Health | Damage | Run speed | Reaction time | Armour | Scale | Parry window | Appears in |
|---|---|---|---|---|---|---|---|---|
| 1 | 60 | 10 | 2.5 m/s | 0.80 s | 0% | 1.00 | 0.50 s | Level 1 |
| 2 | 90 | 14 | 2.8 m/s | 0.65 s | 10% | 1.08 | 0.45 s | Levels 1–2 |
| 3 | 130 | 18 | 3.1 m/s | 0.50 s | 20% | 1.16 | 0.42 s | Levels 2–3 |
| 4 | 180 | 22 | 3.4 m/s | 0.40 s | 30% | 1.25 | 0.38 s | Level 3 |
| 5 (Sarab) | 400 | 28 | 3.6 m/s | 0.30 s | 35% | 1.35 | 0.35 s | Final island |

**Reaction time** is the delay between something changing (the player lands on the island, moves out of range, or leaps away) and the Husk responding to it. Low-level Husks are visibly slow to react. High-level ones feel sharp.

### 9.3 Behaviour (state machine)

| State | What the Husk does | Leaves when |
|---|---|---|
| **Watch** | Stands still, head tracks the player if they are visible | Player lands on its island or comes within 12 m → Alert |
| **Alert** | Waits for its reaction time, plays a short "notice" motion | Timer ends → Chase |
| **Chase** | Runs at the player along the navmesh | Within 3 m → Circle or Attack; a wisp is closer than the player → SeekWisp |
| **Circle** | Holds at 3 m, strafes slowly, waits for an attack token | Token granted → Attack |
| **Attack** | Steps in, telegraphs, swings (2 attack variants) | Animation ends → Recover |
| **Recover** | Stands open for 0.6 s | Timer ends → Chase |
| **SeekWisp** | Runs to the nearest wisp and absorbs it | Wisp absorbed or gone → Chase |
| **Hit** | Flinches for 0.3 s (skipped if boosted) | Timer ends → Chase |
| **Staggered** | Reels for 1.5 s after being parried, takes double damage | Timer ends → Chase |
| **Dead** | Shatters, releases its attack token, drops its wisp if boosted | — |

**Attack tokens:** at most 2 Husks may be in Attack at once. The rest circle. This keeps fights fair and readable.

**Wisp-seeking:** an unboosted Husk within 6 m of a wisp diverts to it with a chance equal to 30% + 10% per enemy level, checked once per wisp.

**Boosted Husk:** damage ×1.3, speed ×1.2, does not flinch when hit, lasts 10 s, blue rays stream from its body. If it dies while boosted, the wisp is released again where it fell.

**Islands are closed arenas.** Husks never leave their island.

### 9.4 Sarab (final encounter)

Sarab is a level 5 Husk with a jagged white crown, standing in front of the last fragment with two level 3 guards. Differences from a normal Husk:

- A third attack: a 2-hit combo with a longer telegraph.
- When his health drops to 50%, the fragment behind him pulses and releases 2 wisps at once. He will try to take one.
- When he dies, he does not shatter at once. He cracks for 2 seconds, light pours out, then he bursts.

More boss phases are a stretch goal (section 16).

---

## 10. Soul wisps

- **Look:** a fist-sized blue-white orb with a short trailing tail and a soft hum that gets louder as it gets closer.
- **Source:** each level's fragment sits under a pillar of blue light on the last island, visible from everywhere in the level. While a fight is active, a wisp streaks out of that pillar to the island where the player is every 12 s.
- **Limits:** at most 2 wisps on an island at once. A wisp lasts 20 s, then fades.
- **Movement:** drifts at 1.2 m/s between random points on the island at chest height (1.2 m), bobbing gently.
- **Absorbing (player):** touch it with either hand, or come within 0.5 m of it. The wisp flies into the hand, the controller pulses, and the boost starts.
- **Absorbing (Husk):** comes within 0.8 m.
- **Scripted wisps:** the first wisp of the game appears at a fixed moment as a tutorial (section 13).

---

## 11. Movement and traversal

### 11.1 On an island

- Continuous movement at a constant 2.0 m/s in the direction the head faces. It starts and stops instantly, with no acceleration.
- Snap turn of 45° by default. Smooth turn (75°/s) can be chosen in settings.
- A vignette narrows the view while moving or smooth-turning. Its strength is a setting (off, low, high).
- The player can also just walk around their real room.

### 11.2 Soul leap

- Hold the right thumbstick forward: a blue arc appears from the right hand with a landing ring at its end.
- **Between islands:** when an island is cleared, a beacon and a glowing landing pad light up on the next island. Aiming near the pad snaps the ring to it. This is the only way to change islands.
- **On the same island:** the ring can be placed on any walkable ground within 7 m. This is the player's gap-closer and escape. Cooldown 1.5 s.
- Release to leap. The player travels along the arc in 0.6 s under a full vignette, with a rush of wind. On landing: a short thump in both controllers and a ring of dust.
- The player cannot be hit during a leap.
- The view is never rotated or tilted by the game during a leap.

### 11.3 Edges

- A low, shimmering soul barrier appears when the player is within 1 m of an island's edge. The player cannot walk or leap off an island.
- Enemies can be knocked off. Anything that falls 30 m below an island is destroyed.

---

## 12. Interface

Everything is in the world. Nothing is glued to the player's face.

- **Wrist display (left forearm):** a red health bar, a blue soul bar with a notch at 60 (the Soul Blast cost), and a ring that shows boost time. Visible when the wrist is turned toward the face.
- **Enemy health:** a thin bar above each Husk, shown only after it has been hit. Level pips on the chest.
- **Weapon panel:** a floating panel 1.5 m in front of the player with one card per weapon (a slowly rotating model, name, reach, and speed). Point and pull the trigger to select. Locked weapons show as grey silhouettes. The panel cannot be opened in combat.
- **Main menu (hub):** three floating stone tablets: Begin, Comfort, Quit.
- **Comfort settings:** turn mode (snap/smooth), vignette (off/low/high), height (standing/seated).
- **Pause menu:** Resume, Comfort, Return to Hub.
- **Tutorial prompts:** short text on a small floating card near the relevant hand, shown once each.
- **Interaction:** all panels are operated by a ray from the right hand, with a soft tick in the controller on hover and a firmer one on select.

---

## 13. Levels

Colour rule: the world is white and pale grey. Husks are red. Anything soul-related is blue. Each level has one accent colour that appears faintly at first and fully after its fragment is taken.

Island sizes are 15–25 m across. No more than 4 Husks are active on an island at once.

### 13.0 Hub — The Fallen Throne (about 1.5 minutes)

A broken slab of throne room floating in white void: a cracked throne, toppled pillars, a weapon rack, and a shallow reflecting pool where the player can see their own hollow figure.

1. The game opens here with the three menu tablets.
2. **Begin** dims the room and plays the intro (N01–N04, about 35 s). Four large floating shards light up one at a time around the player, each showing a still silhouette scene: the kingdom, the sundering, the Husks, the waking king.
3. The katana on the weapon rack glows. A prompt teaches opening the weapon panel and selecting it.
4. A gate of light opens at the edge of the slab. Walking through it loads Level 1.

After each level, the game returns here briefly: the recovered fragment floats above the throne and more of the room has colour.

### 13.1 Level 1 — The Shattered Courtyard (about 4 minutes)

Accent: dawn gold. Broken palace courtyard: flagstones, a dry fountain, fallen arches, banner poles with white banners.

| Island | Contents | Teaches |
|---|---|---|
| 1A Arrival | Empty at first. Prompts for moving and turning. Then one level 1 Husk standing in Watch at the far end (N05). | Move, turn, light attack, combo |
| 1B The Arcade | Two level 1 Husks. After the first one dies, a scripted wisp drifts in (N06). The prompt says to touch it. Once boosted (N07), the remaining Husk's next attack is slowed by 50% so the first parry is easy. Then a prompt teaches Soul Blast with the soul bar filled for free. | Leap, wisp, boost, parry, Soul Blast |
| 1C The Fountain | Two level 1 Husks and one level 2. Normal wisp spawning begins. The Fragment of Heart floats above the fountain. | Everything together |

Taking the fragment: the player reaches out and touches it. Gold floods outward across the level over 3 seconds, the player levels up (N08), the spear unlocks, and the exit gate opens.

### 13.2 Level 2 — The Ashen Grove (about 4 minutes)

Accent: ember orange. A burned orchard: white petrified trees, drifting ash, islands at different heights so leaps go up and down.

| Island | Contents | Idea |
|---|---|---|
| 2A The Edge | Two level 2 Husks (N09). A prompt reminds the player to try the spear. | Warm-up with the new weapon |
| 2B The Causeway | A long, narrow island, 6 m wide. Three level 2 Husks come in single file. | The spear's reach and sweep shine. Soul Blast knocks enemies off the sides |
| 2C The Statue Garden | A grove of stone statues of soldiers. Four of them are Husks standing perfectly still (two level 2, two level 3). They wake one at a time as the player walks between them. | Uses the "watch and wait" behaviour as a surprise |
| 2D The Old Tree | One level 3 Husk and two level 2 under a huge white tree. The Fragment of Mind hangs in its branches at reaching height. | Contested wisps with a strong enemy |

Taking the fragment: ember colour returns, leaves appear on the great tree (N10), player level 3.

### 13.3 Level 3 — The Void Citadel (about 5 minutes)

Accent: deep violet. Pieces of the old palace rebuilt wrong: stairs that end, upside-down towers hanging in the distance, a dark sky. The islands themselves never move. Distant debris turns slowly.

| Island | Contents | Idea |
|---|---|---|
| 3A The Gatehouse | Three level 3 Husks (N11). | Step up in difficulty |
| 3B The Gauntlet | Two waves: two level 3, then one level 3 and one level 4. Wisps come every 8 s here. | Heavy wisp competition |
| 3C The Throne | Sarab (level 5) and two level 3 guards in front of the Fragment of Crown (N12). | Final fight |

Taking the fragment: violet, then every colour at once (N13). The game loads the Ending.

### 13.4 Ending (about 1 minute)

The Hub again, whole and in full colour, with a blue sky. Husks kneel along the hall, their red fading to ordinary colours. N14 plays. A panel shows the title, the team's names, total time, and deaths, with one button: Return to Hub.

---

## 14. Art direction

- **Shapes:** low-polygon and faceted. Flat shading, hard edges, no textures. Colour comes from materials only.
- **Palette:**

| Use | Colour | Hex |
|---|---|---|
| World base | Warm white | `#F2F0EB` |
| World shadow side | Pale grey | `#C9C7C2` |
| Husks | Red | `#E0261C` |
| Husk armour | Dark red | `#7A1410` |
| Soul (wisps, boost, player, UI highlights) | Blue | `#3FB8FF` |
| Level 1 accent | Dawn gold | `#F2B84B` |
| Level 2 accent | Ember orange | `#E8662A` |
| Level 3 accent | Violet | `#6B3FD4` |
| Sky / void | Off-white fading to pale grey at the horizon | `#FAFAF8` → `#DAD8D4` |

- **Colour return:** all world materials share one shader with a global "colour amount" value from 0 to 1. Taking a fragment animates that value. This is the game's biggest visual payoff and costs almost nothing to render.
- **Glow without post-processing:** soul elements use bright unlit materials plus soft additive sprites. Full-screen bloom is not used because it is too expensive on a standalone headset.
- **Depth cues:** distance fog toward the sky colour, soft blob shadows under every character, and islands at clearly different sizes and heights. Flat shading removes texture cues, so these carry the sense of depth.
- **Shards:** enemy shards are 5 small faceted meshes reused by a particle system.

## 15. Audio direction

- **Spatial (3D):** Husk footsteps (glassy clicks), Husk attack telegraph, hits and shatters at the point of contact, the wisp hum, the fragment pillar's low drone, beacon chimes.
- **Not spatial (2D):** narration, menu sounds, the player's own hurt sound, music.
- **Music:** one sparse ambient bed per level (wind and a low pad). A light percussion layer fades in during combat and out when the island is cleared.
- **Rule:** every gameplay event that has a visual also has a sound and, if the player caused it or was hit by it, a haptic.

---

## 16. Stretch features (only after the core game is complete and pre-reviewed)

In order of value for effort:

1. **Swing bonus.** If the controller is actually moving faster than 1.5 m/s during an attack's active phase, the hit does +25% damage. Rewards physical play without changing the trigger-based design.
2. **Spear throw (first ranged option).** Hold grip and trigger, make a throwing motion, release the trigger. The spear flies, sticks, and returns to the hand after 1.5 s.
3. **Soul Chakram (second ranged option).** A thrown disc that curves back like a boomerang, costing 20 soul per throw.
4. **Leap slam.** Landing a same-island leap within 2 m of an enemy staggers it.
5. **Breakable armour.** Heavy attacks knock armour plates off high-level Husks, lowering their armour value.
6. **Sarab phase 2.** At 30% health he absorbs the fragment's light and becomes permanently boosted.
7. **Slow-motion parry.** The world slows to 50% for 0.7 s after a successful parry. Head and hand tracking stay at full speed.
8. **Left-handed mode.**
9. **Continue from save**, a results screen with best time, and a difficulty choice.

---

## 17. What a successful demo looks like

The lab instructor puts on the headset and, without help, in under 15 minutes:

1. Understands who they are and what they are doing from the intro.
2. Picks a weapon from the floating panel.
3. Fights Husks with visible wind-ups, hits that crack and shatter, and haptics on every contact.
4. Races a Husk to a wisp, gets boosted, and parries an attack.
5. Crosses their wrists and blasts enemies off an island.
6. Leaps between islands at different heights with no discomfort.
7. Sees colour return to the world three times.
8. Beats Sarab and sees the ending.
