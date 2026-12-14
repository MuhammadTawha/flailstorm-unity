# FLAILSTORM – Project Report

**Course:** Game Programming Using Unity – Final Semester Project
**Student:** Muhammad Tawha
**Engine:** Unity 6000.3.26f1 (Unity 6.3 LTS), Universal Render Pipeline
**Repository:** https://github.com/MuhammadTawha/flailstorm-unity
**Builds:** https://github.com/MuhammadTawha/flailstorm-unity/releases/latest (Windows .exe and macOS .app)

---

## 1. Project title and introduction

**FLAILSTORM** is a 3D top-down arena action game with a neon look. The player controls a small hover-core that is
chained to a heavy spiked ball. The player can only move and dash; they never press an "attack" button. The ball swings
behind them, and its speed decides how much damage it does. The game has four levels with rising difficulty, finishing with a
boss fight, and it runs on both Windows and macOS.

I wanted a game that a new player understands in a few seconds without being told anything: the first level shows short
on-screen prompts, and the core idea (move to swing, faster swings hit harder) can be felt straight away.

## 2. Game concept and objectives

- **Concept:** "momentum is your weapon." Moving in circles builds up the ball's speed; a fast ball glows and leaves a
  trail, and hits harder.
- **Player objective:** survive every wave in a level (and defeat the boss in the last level) without losing all three
  lives. Score as many points as possible by chaining kills into combos.
- **Design objectives:**
  1. Easy to learn and hard to master (one mechanic, a lot of depth).
  2. Strong "game feel": every hit is felt through hit-stop, shake, particles and sound.
  3. A clear difficulty curve across 4 levels, plus small adaptive changes within a level.
  4. "One more try" replay value through scores, a saved high score, star ratings and instant retry.

## 3. Gameplay description and player controls

A level starts with a banner and a 3-2-1-GO countdown (Level 1 shows a tutorial instead). Enemies arrive through
glowing spawn portals in waves. When a wave is cleared the player gets a bonus and a reward pickup. After the final
wave the level is cleared and a results screen shows the score, time, kills, best combo, lives left and a 1–3 star
rating.

| Level | Difficulty | Content |
|---|---|---|
| 1 Awakening | Easy | Tutorial (move → swing → smash → dash), slow Chasers, 3 waves |
| 2 Overload | Medium | Shooters and Splitters, 4 electric floor traps, 4 waves |
| 3 Meltdown | Hard | All 5 normal enemy types, 6 traps, a laser fence that shrinks every wave, 5 waves |
| 4 Core Warden | Boss | 2 waves, then the boss: 4 shield plates, bullet rings, summons, and an enraged phase below 50% |

| Action | Keyboard / Mouse | Gamepad |
|---|---|---|
| Move (and swing the ball) | W A S D / Arrow keys | Left stick / D-pad |
| Dash (short burst, invincible while dashing) | Space / Left Shift | South button / Right trigger / Right bumper |
| Pause | Esc / P | Start |
| Retry on results | R | – |
| Menus | Mouse | D-pad/stick, South to select, East to go back |

**Win condition:** clear every wave (and the boss in Level 4).
**Lose condition:** health reaches 0 with no lives left (3 lives per level).
**Restart:** Retry on the results screen (or `R`), Restart in the pause menu, or choose the level again from level select.

## 4. Screenshots

| | |
|---|---|
| ![Main menu](Screenshots/01_main_menu.jpg) Main menu | ![Level select](Screenshots/02_level_select.jpg) Level select with stars and locks |
| ![How to play](Screenshots/03_how_to_play.jpg) How to play | ![Tutorial](Screenshots/04_tutorial.jpg) Tutorial prompt in Level 1 |
| ![Level 2](Screenshots/05_level2_action.jpg) Level 2 with electric traps | ![Combo](Screenshots/06_level2_combo.jpg) Wave cleared banner and combo |
| ![Level 3](Screenshots/07_level3_hazards.jpg) Level 3 with laser fence | ![Pause](Screenshots/08_pause_menu.jpg) Pause menu |
| ![Boss](Screenshots/09_boss_fight.jpg) Boss fight | ![Level clear](Screenshots/10_level_clear.jpg) Results: level clear |
| ![Game over](Screenshots/11_game_over.jpg) Results: game over | |

## 5. Major C# scripts

All gameplay code is in `Assets/Scripts` (about 4,000 lines, all commented). The rules of the game (score, health, stars,
waves, saving) are written as **plain C# classes** with no Unity components, so they can be unit tested on their own.

| Script | Responsibility |
|---|---|
| `GameManager` | The centre of a level. Holds the game state (Intro, Playing, LevelClear, GameOver), score, lives and timer. Receives events from the other systems (enemy killed, player died, wave cleared, boss defeated) and decides what happens next. |
| `PlayerController` | Reads the Input System actions, moves the Rigidbody with acceleration, handles dash, invincibility frames, health, shield and magnet power-ups, death, respawn and the respawn shockwave. |
| `FlailBall` | The weapon. Measures its own speed, glows and shows a trail when fast, adds a small "orbit assist" force so circling feels good, and on collision works out damage from speed. |
| `Enemy` | One script for all 6 enemy types. Steering (seek + separation + dodging the ball), type-specific behaviour (shooting, fuse and explosion, armour and charge, splitting), taking hits, knockback, stun and death rewards. |
| `BossController` / `BossPart` | The Core Warden: shield plates that must be broken before the core can be hit, bullet rings, summons, an enraged phase and the defeat sequence. |
| `WaveSpawner` + `WaveDirector` | `WaveDirector` (pure C#) plans each wave from a threat budget and adapts difficulty. `WaveSpawner` runs the level as a coroutine: opens portals, spawns enemies, waits for the wave to end, then starts the boss. |
| `ScoreSystem`, `HealthSystem`, `StarRating` | Pure C# rules for score/combo/multiplier, health, and the 0–3 star rating. |
| `SaveSystem` | Saves high score, unlocked levels, stars, best scores and settings as JSON using `Path.Combine(Application.persistentDataPath, …)`, so it works the same on Windows and macOS. |
| `Pickup`, `ElectricZone`, `LaserFence`, `EnemyBullet`, `SpawnPortal` | Interactive objects: collectables and power-ups, timed floor traps, a closing laser fence, projectiles the ball can block, and enemy entry portals. |
| `HUD`, `MainMenu`, `LevelSelectCard`, `PauseMenu`, `SettingsMenu`, `ResultsScreen`, `SceneFader`, `UIButtonFX` | All UI: live HUD, menus, settings, pause, results with count-up score and star pop-in, scene fades, and animated buttons with sounds. |
| `AudioManager` | Persistent sound manager: sound effects with random pitch, music crossfade between menu/game/boss tracks, volume settings and a low-pass "muffle" while paused. |
| `CameraRig`, `TimeController`, `PostFXController`, `FloatingText` | Game feel: smooth camera with trauma-based shake, hit-stop and slow motion, post-processing pulses, floating damage and score numbers. |
| `TutorialGuide` | Five-step tutorial for Level 1 that waits for the player to actually do each action. |
| `AutoPilot`, `AutoCapture` (Dev) | A simple test bot that plays the game, used by automated tests, and a tool that takes screenshots from a real build. |

The Editor folder contains `FlailstormBuilder`, which generates the scenes, prefabs, materials, meshes, UI and animator
controllers from code (so the whole project can be rebuilt in one click), and `BuildScript` for Windows and macOS builds.

A system diagram is in [SystemDiagram.png](SystemDiagram.png).

## 6. Gameplay mechanics

1. **Momentum flail combat:** damage = impact speed × 2.2; hits under 5 m/s do nothing, hits over 15 m/s are "heavy" (hit-stop and big shake).
2. **Dash:** 0.16 s burst at 24 m/s with invincibility, 0.9 s cooldown (shown by the ring in the bottom-left corner).
3. **Combo and multiplier:** each kill within 2.5 s of the last one continues the combo; every 4 kills adds ×1, up to ×5. Getting hit breaks the combo.
4. **Waves with a threat budget and adaptive difficulty** (see CCPC2).
5. **Six enemy behaviours plus a boss** with phases.
6. **Environmental hazards:** electric floor traps (Off → Warning → Active) that hurt the player *and* enemies, and a laser fence that shrinks the arena.
7. **Pickups and power-ups:** shards (score), hearts (health), Mega Ball, Shield, Magnet.
8. **Lives, respawn and shockwave:** 3 lives; respawning pushes all enemies away and gives 2.5 s of protection.
9. **Star rating, level unlocking and saved high score.**
10. **Bullet blocking:** the ball destroys enemy bullets for a small bonus, which rewards keeping it moving.

## 7. GameObjects, prefabs, physics and collision detection

**Prefabs (30+):** Player (core, ball and chain), 6 enemies (Chaser, Shooter, Splitter, Bomber, Brute, Mini), Boss,
2 bullets, 2 pickups, 3 power-ups, spawn portal, electric zone, floating text, audio manager, and 10 particle effects.

**Physics setup**
- The player core is a **Rigidbody** moved by setting velocity (with acceleration), with rotation frozen.
- The ball is a separate **Rigidbody** connected to the core by a **ConfigurableJoint** with a linear limit of 3.2 m (the chain).
  It has a bouncy physics material and continuous collision detection so fast swings do not pass through enemies.
- Enemies are Rigidbodies, so a hit physically knocks them back; armoured Brutes are heavier.
- The boss uses a kinematic Rigidbody moved with `MovePosition`.
- Custom layers (Player, Ball, Enemy, EnemyBullet, Pickup) and the **layer collision matrix** stop unwanted collisions
  (for example, the ball never collides with the player or pickups).

**Collision interactions**

| Interaction | Type | Result |
|---|---|---|
| Ball → Enemy | `OnCollisionEnter` | Damage from speed, knockback, flash, death and rewards |
| Ball → Boss plate/core | `OnCollisionEnter` | Breaks plates, then damages the core |
| Ball → Wall | `OnCollisionEnter` | Clang sound and sparks |
| Enemy → Player | `OnCollisionStay` | Contact damage |
| Bullet → Player / Ball / Wall | `OnTriggerEnter` | Damage / blocked (+10) / pops |
| Player → Pickup | `OnTriggerEnter` | Collect |
| Player/Enemy → Electric zone, Player → Laser fence | `OnTriggerStay` | Hazard damage |
| Bomber explosion | `Physics.OverlapSphere` | Area damage and force |

**Animation:** Animator controllers for the player (Idle, Hurt, Dash), enemies (Spawn, Idle, Hit), the boss (Idle,
Enraged, Hit), pickups (Float) and UI (title pulse, panel show, banner, countdown).

## 8. CCPC mapping

| Selected CCPC | Problem / Challenge identified | Implemented solution | Supporting evidence |
|---|---|---|---|
| **CCPC2 – Depth of Analysis Required** | Fixed hand-made waves were either too easy for good players or too hard for new players, and writing every wave by hand for 4 levels does not scale. | I modelled each wave as a **threat budget**. Every enemy type has a cost (Chaser 1, Shooter/Splitter/Bomber 2, Brute 4). The budget grows each wave, and the director "buys" a random mix of allowed enemies. After each wave a **difficulty factor** is adjusted from how the player did (–0.15 if a life was lost, +0.10 for a perfect wave), clamped between 0.75 and 1.35. | `WaveDirector.cs`, `WaveSpawner.cs`, `LevelData` assets; EditMode tests `WaveDirectorTests` (budget never exceeded, only allowed types, difficulty stays in range). |
| **CCPC3 – Depth of Knowledge Required** | The flail had to feel heavy and satisfying, but a ball on a chain is a physics problem: it can tunnel through enemies at high speed, the joint can explode under slow motion, and damage had to be fair. | I used a **ConfigurableJoint** with a linear limit as the chain and continuous collision detection, and damage proportional to **impact speed** (a kinetic-energy idea). A small tangential "orbit assist" force helps circling. While the game is slowed down, `TimeController` scales `fixedDeltaTime` with `timeScale` so the physics stays stable. | `FlailBall.cs`, `TimeController.cs`, Player prefab; PlayMode tests `MovingInCircles_SwingsTheBallFastEnoughToHurt` and `FastBall_HittingAnEnemy_KillsItAndScores`. |
| **CCPC4 – Familiarity of Issues** | Enemies that simply move straight at the player bunch into one blob and are trivial to farm with the ball. | Enemies use **steering behaviours**: seek towards the player + **separation** from nearby enemies + **dodging** the ball when it is close and fast (each type has a different dodge skill). Shooters strafe at range, Brutes wind up and charge, and Bombers run a fuse timer. The boss is a phase-based state machine (shielded → exposed → enraged). | `Enemy.cs` (`Separation`, `DodgeBall`), `BossController.cs`; bot playthrough tests clear Level 1, Level 2 and the boss. |
| **CCPC1 – Range of Conflicting Requirements** | The neon look needs strong glow (bloom), but too much glow made enemies, hazards and the HUD unreadable; hit-stop and slow motion add game feel but can break physics and input. | I tested every level with screenshots taken from a real build and **tuned emission strength per object type**: hazards dim when off and bright only when active, enemies glow in their own colour, and a dark fade sits behind the HUD. Slow motion uses unscaled time for UI and scaled `fixedDeltaTime` for physics. | Screenshots in `Docs/Screenshots`, material values in `FlailstormBuilder.Assets.cs`, commit "Fix neon glow on enemies and props, balance glow strength, add HUD top shade". |
| **CCPC8 – Interdependence** | Controls, physics, enemies, scoring, UI, audio, saving and scene flow all depend on each other: one enemy death affects the score, combo, HUD, sound, camera, wave progress and, finally, the level result. | One `GameManager` acts as a **central event hub**. Systems report events to it (`OnEnemyKilled`, `OnPlayerDamaged`, `OnWaveCleared`, `OnBossDefeated` …) and it updates the score, HUD, audio and game state. Rules are kept in separate testable classes. `GameSession` carries the result between scenes and `SaveSystem` stores progress. | `GameManager.cs`, `SystemDiagram.png`, PlayMode tests for win, lose, restart and pause. |

## 9. Testing and implementation summary

**Automated tests (Unity Test Framework): 62 project tests, all passing** (the PlayMode run also lists a few tests that come with the Input System package; the Windows-only ones are skipped automatically on macOS).

| Suite | Count | What is covered |
|---|---|---|
| EditMode – Core logic | 24 | Score, combo timer, multiplier cap, health clamp and death, star rating rules, time format, wave budget and adaptive difficulty, save/load round trip, unlocking |
| EditMode – Project setup | 21 | Build Settings scene order, level data difficulty order, player joint setup, enemy and pickup prefabs, boss parts, input actions with keyboard and gamepad bindings, animator states, every sound effect assigned, every neon material keeps its glow |
| PlayMode – Gameplay | 14 | Menu and gameplay scene loading, keyboard movement and dash (virtual keyboard), ball swing speed, ball kills an enemy, Brute armour, enemy hurts player, shard pickup, pause/resume, losing all lives → Game Over, winning → results and unlock, restart, tutorial |
| PlayMode – Playthroughs | 3 | A bot plays **Level 1, Level 2 and the boss** from start to finish |

**Builds:** Windows 64-bit (`Flailstorm.exe`) and macOS Universal (`Flailstorm.app`, Intel and Apple Silicon) are made
with `BuildScript` from the command line. Both builds finished with 0 errors. The macOS build was launched and run
through every screen (menus, all levels, pause, boss, win and lose screens) with no errors in the player log.

**Problems found and fixed during testing**
- The glow (emission) was missing on some materials after they were re-imported. Fixed by switching the emission keyword on in
  the builder and in the scripts that change glow at runtime.
- The glow was then too strong (hazards and enemies turned white). Fixed by tuning emission values per object.
- The padlock on locked level cards covered the description text. Moved it to the star row.
- The intro coroutine could start waves after the game had already ended. Fixed with a state check.

**Cross-platform:** no OS-specific code or plugins; file paths use `Path.Combine` and `Application.persistentDataPath`;
both keyboard and gamepad are supported through the Input System; `.gitattributes` keeps line endings consistent.

## 10. References and acknowledgements

**References**
- Unity Technologies. *Unity 6 Manual* and *Scripting API*: https://docs.unity3d.com/6000.3/Documentation/Manual/
- Unity Technologies. *Input System package documentation*: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/
- Unity Technologies. *Universal Render Pipeline documentation*: https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.3/
- Unity Technologies. *Unity Test Framework documentation*: https://docs.unity3d.com/Packages/com.unity.test-framework@1.6/
- Reynolds, C. W. (1999). *Steering Behaviors For Autonomous Characters*. Game Developers Conference.

**Third-party assets**
- *Inter* font by Rasmus Andersson – SIL Open Font License 1.1.
- *Roboto Mono* font by Christian Robertson – Apache License 2.0.
- TextMesh Pro essential resources (Unity Technologies).
- All 3D models, textures, sound effects and music were created for this project (meshes and textures generated in
  the editor builder, sounds synthesised with `Tools/AudioGenerator/generate_audio.py`).

**Acknowledgements**

<!-- Write your acknowledgements here in your own words (instructor, classmates, tools and resources that helped you). -->
