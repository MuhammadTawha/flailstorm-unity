# FLAILSTORM

**Swing. Smash. Survive.**

FLAILSTORM is a neon arena action game made in **Unity 6 (URP)**. You pilot a small hover-core that drags a spiked
wrecking ball on a chain. You never attack directly: **you move, and the ball swings behind you**. Run in circles to whip it
up to speed and smash waves of enemies. Chain kills for combo multipliers, dash through danger, and take down the
Core Warden boss.

![Gameplay](Docs/Screenshots/gameplay.gif)

> **Download and play:** [Latest release (Windows + macOS)](https://github.com/MuhammadTawha/flailstorm-unity/releases/latest)

---

## Screenshots

| Main menu | Level select |
|---|---|
| ![Main menu](Docs/Screenshots/01_main_menu.jpg) | ![Level select](Docs/Screenshots/02_level_select.jpg) |
| **Tutorial prompts** | **Level 2 – Overload** |
| ![Tutorial](Docs/Screenshots/04_tutorial.jpg) | ![Level 2](Docs/Screenshots/05_level2_action.jpg) |
| **Level 3 – Meltdown** | **Boss – Core Warden** |
| ![Level 3](Docs/Screenshots/07_level3_hazards.jpg) | ![Boss](Docs/Screenshots/09_boss_fight.jpg) |
| **Pause menu** | **Results with star rating** |
| ![Pause](Docs/Screenshots/08_pause_menu.jpg) | ![Results](Docs/Screenshots/10_level_clear.jpg) |

---

## Features

- **Physics flail combat.** The ball is a real Rigidbody held by a `ConfigurableJoint` chain. Damage depends on how fast
  the ball is moving when it hits, so skill = swing speed.
- **4 levels with a clear difficulty curve**, each with its own colour, music intensity and hazards:

  | # | Level | Difficulty | What's new |
  |---|---|---|---|
  | 1 | Awakening | Easy | Built-in tutorial, slow Chasers only |
  | 2 | Overload | Medium | Shooters, Splitters, electric floor traps |
  | 3 | Meltdown | Hard | Bombers, armoured Brutes, a laser fence that closes in |
  | 4 | Core Warden | Boss | Two waves, then a boss with shield plates, bullet rings and an enraged phase |

- **6 enemy types** with different behaviour: Chaser (rushes you), Shooter (keeps distance and fires, with a warning
  glow), Splitter (splits into 2 Minis), Bomber (fuse, then explodes and also hurts other enemies), Brute (armoured,
  only fast hits break through, and it charges).
- **Adaptive wave director.** Each wave has a "threat budget" that it spends on enemies. If you play perfectly the next
  wave gets a little harder; if you lose a life it eases off.
- **Combo system:** kills in quick succession raise a score multiplier up to x5.
- **Pickups and power-ups:** score shards, hearts, Mega Ball (bigger and stronger ball), Shield (blocks one hit) and
  Magnet (pulls in shards).
- **Star rating (1–3 stars) per level:** clear it, clear it without losing a life, and beat the par time.
- **Saved progress:** high score, unlocked levels, best stars and settings are saved to a JSON file.
- **Game feel:** hit-stop, slow motion on big moments, camera shake, chromatic aberration pulses, particles,
  floating damage numbers, hit flashes and squash animations.
- **Full UI:** animated main menu, level select, how-to-play, settings (music, SFX, fullscreen, screen shake),
  pause menu, results screen with stats and a "new high score" badge, smooth fades between scenes, and animated buttons with
  sounds.
- **Original audio:** all 29 sound effects and 3 music tracks were synthesised from code (see `Tools/AudioGenerator`).
- **Keyboard + mouse and gamepad** supported through the new Input System.

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Move (swings the ball) | `W A S D` / Arrow keys | Left stick / D-pad |
| Dash (brief invincibility) | `Space` / `Left Shift` | `A` (South) / Right trigger / Right bumper |
| Pause | `Esc` / `P` | `Start` |
| Retry on results screen | `R` | – |
| Menu navigation | Mouse | D-pad / stick + `A`, `B` to go back |

**Tip:** move in circles or figure-eights to keep the ball fast. A glowing ball with a trail hits hardest.

---

## How to run

### Windows
1. Download `Flailstorm-Windows.zip` from the [latest release](https://github.com/MuhammadTawha/flailstorm-unity/releases/latest).
2. Unzip it and run `Flailstorm.exe`.
3. If Windows SmartScreen shows a warning, click **More info → Run anyway** (the game is not code-signed).

### macOS (Intel and Apple Silicon)
1. Download `Flailstorm-macOS.zip` from the [latest release](https://github.com/MuhammadTawha/flailstorm-unity/releases/latest) and unzip it.
2. The first time, **right-click `Flailstorm.app` → Open → Open** (the app is not notarised, so Gatekeeper asks once).
   If macOS says the app is damaged, run this in Terminal from the folder that contains the app:
   ```
   xattr -cr Flailstorm.app
   ```

### From source (Unity Editor)
1. Install **Unity 6000.3.26f1 (Unity 6.3 LTS)** with Unity Hub. For building, add the modules
   *Windows Build Support (Mono)* and/or *Mac Build Support (Mono)*.
2. Clone the repository and open the folder in Unity Hub (**Add → Add project from disk**).
3. Open `Assets/Scenes/MainMenu.unity` and press **Play**.
4. To make a build, use the menu **Flailstorm → Build → Windows / macOS**. The output goes to the `Builds/` folder.

Command-line build (any OS; replace the Unity path with yours):
```
Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildWindows
Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildMac
```

---

## Technologies

| Area | Used |
|---|---|
| Engine | Unity **6000.3.26f1** (Unity 6.3 LTS) |
| Rendering | Universal Render Pipeline 17.3 with HDR, Bloom, Tonemapping, Vignette, Chromatic Aberration, Film Grain |
| Input | Input System 1.20 (`FlailstormControls.inputactions`: Move, Dash, Pause) |
| Physics | Rigidbody, ConfigurableJoint, Sphere/Box/Capsule colliders, triggers, physics materials, layer collision matrix |
| Animation | Animator Controllers for the player, enemies, boss, pickups and UI (banner, countdown, panels) |
| UI | uGUI + TextMeshPro |
| Testing | Unity Test Framework: EditMode and PlayMode tests |
| Language | C# (Mono scripting backend) |
| Audio tools | Python 3 + NumPy/SciPy (sound synthesis script) |

## Project structure

```
Assets/
  Scripts/
    Core/       plain C# game rules: ScoreSystem, HealthSystem, StarRating, WaveDirector, SaveSystem, LevelData
    Player/     PlayerController, FlailBall
    Enemies/    Enemy, EnemyBullet, BossController, BossPart
    Gameplay/   GameManager, WaveSpawner, Pickup, ElectricZone, LaserFence, SpawnPortal, TutorialGuide
    UI/         HUD, MainMenu, LevelSelectCard, PauseMenu, SettingsMenu, ResultsScreen, SceneFader, UIButtonFX
    Effects/    CameraRig, TimeController, PostFXController, FloatingText, Spinner
    Audio/      AudioManager
    Dev/        AutoPilot (test bot), AutoCapture (screenshot tool)
  Editor/       FlailstormBuilder (generates scenes, prefabs, materials, UI, animations), BuildScript
  Tests/        EditMode and PlayMode tests
  Scenes/       MainMenu, Gameplay, GameOver
  Prefabs/      Player, 6 enemies, boss, pickups, power-ups, bullets, hazards, effects
  Levels/       4 LevelData assets (ScriptableObjects)
  Audio/        SFX and Music (generated)
Tools/AudioGenerator/   Python script that synthesises every sound and music loop
Docs/                   Report, diagram and screenshots
```

## Testing

The project has **62 automated tests** (Unity Test Framework), all passing:

- **EditMode (45):** score and combo rules, health, star rating, wave director budget and difficulty, save and load,
  plus checks that the scenes, levels, prefabs, input actions, animators and audio are set up correctly.
- **PlayMode (17):** scene loading, keyboard movement and dash (via a virtual keyboard), the ball killing an enemy,
  an enemy hurting the player, pickups, pause, game over, winning, restart and the tutorial. Three long tests let a
  test bot play Level 1, Level 2 and the boss fight from start to finish.

Run them from **Window → General → Test Runner**, or from the command line:
```
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults editmode.xml
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults playmode.xml
```

## Save file location

Progress is stored in `flailstorm_save.json` inside Unity's `Application.persistentDataPath`:
- Windows: `%USERPROFILE%\AppData\LocalLow\Muhammad Tawha\Flailstorm\`
- macOS: `~/Library/Application Support/Muhammad Tawha/Flailstorm/`

Delete that file to reset progress.

## Credits

- Design, programming, art and audio: **Muhammad Tawha**
- Fonts: [Inter](https://rsms.me/inter/) (SIL Open Font License 1.1) and [Roboto Mono](https://fonts.google.com/specimen/Roboto+Mono) (Apache License 2.0)
- Made for the *Game Programming Using Unity* course, Riphah International University.
