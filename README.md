# Chakravyuha: The Thirteenth Day

A browser-playable 3D third-person game (Unity 6, WebGL) that retells one day of the Mahabharata: Abhimanyu
breaking into the Chakravyuha. This repository holds the **base gameplay prototype**. The design brief is in
[docs/GAME_PROMPT.md](docs/GAME_PROMPT.md).

All art is placeholder: characters and props are built from primitives, and sounds are synthesised in code.

## Title theme draft

[Chakravyuha title theme draft 1.html](Chakravyuha%20title%20theme%20draft%201.html) is a standalone, self-contained
draft of the title screen with its theme music. Open it directly in a browser; no build or server is needed.
The audio is also available on its own as
[Chakravyuha title theme 44k draft 1.wav](Chakravyuha%20title%20theme%2044k%20draft%201.wav).

## Requirements

- Unity **6000.3.26f1** with **Web Build Support**
- Git LFS (`git lfs install`) for the binary art and audio that will be added later

## Open and play

1. Open the repository folder in Unity Hub.
2. Open `Assets/_Project/Scenes/Boot.unity` and press Play.

You can also press Play in any act scene. The services are created automatically and a run starts in that scene.

## Controls

| Action | Keyboard and mouse | Gamepad | Touch |
|---|---|---|---|
| Move | WASD | Left stick | Left joystick |
| Look | Mouse | Right stick | Drag on the right side |
| Sprint | Shift | L3 | Push the joystick to its rim |
| Jump | Space | A | Jump |
| Dodge roll | E | B | Roll |
| Strike (hold for heavy) | Left click | X or RT | Strike |
| Aim the bow | Hold right click, then hold and release left click | LT, then X or RT | Hold Bow, slide, release |
| Shield | Q | RB | Shield |
| Talk, mount, pick up | F | Y | Act |
| Insight | R | LB | Insight |
| Pause | Esc or P | Start | Pause icon |

On the chariot: forward and back drive, left and right steer, and the attack button draws the bow.

## Build for the web

In the editor: **ProjectX > Build WebGL**. From a terminal:

```bash
Unity -batchmode -quit -projectPath . -buildTarget WebGL \
  -executeMethod ProjectX.EditorTools.BuildScript.BuildWebGL
```

The build goes to `Build/WebGL`. It is Brotli-compressed with a decompression fallback, so any static host works:

```bash
cd Build/WebGL && python3 -m http.server 8080
# open http://localhost:8080
```

### Deploying (Vercel)

Vercel cannot run Unity, so it serves the prebuilt game committed in `public/` (see `vercel.json`).
After a new build, refresh that folder and commit it:

```bash
rm -rf public && cp -r Build/WebGL public
```

## Tests

```bash
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode.xml
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults Logs/playmode.xml
```

- **EditMode**: save system, event bus, stamina, health, weapon fallback, and the seeded fate roller.
- **PlayMode**: boots the game, runs every act for a few seconds and fires every fate event. Any error fails it.

## Project layout

```
Assets/_Project/
  Core/        GameBootstrap, GameManager, Services, EventBus, SaveSystem, SceneLoader, InputRouter, audio
  Characters/  PlayableCharacter, CharacterMotor, CameraRig, ChariotController, HumanoidRig, InsightAbility
  Combat/      Health, weapons, CombatController, Arrow, EnemyAI, EnemySpawner, Maharathi
  Story/       ChapterDefinition, dialogue, objectives, cutscenes, one director per act
  Daiva/       DaivaEvent, DaivaRoller (seeded), DaivaDirector
  World/       ChakravyuhaRing, Checkpoint, Collectible, Destructible, ChargingElephant
  UI/          UI Toolkit screens built in C#, styled by ProjectX.uss
  Data/        ScriptableObject assets: chapter, character, weapons, enemies, fate events, dialogue, text
  Art/         Generated materials, meshes and prefabs
  Scenes/      Boot, Title, Act1_Camp, Act2_Field, Act3_Vyuha, Act4_Centre
  Editor/      Scene and asset generator, build script, English source text
  Tests/       EditMode and PlayMode tests
```

### How the pieces fit

- **Boot** creates every long-lived service once and registers it in `Services`. There are no hidden singletons.
- **Each act scene** has one director (`Act1CampDirector` and so on). It spawns the hero and the camera, then runs the
  act as a coroutine. Progress is stored as story flags, so a reload resumes at the right step.
- **The hero takes commands, not input.** `PlayableCharacter` executes a `CharacterCommand` from any
  `ICharacterCommandSource`. Today that is `LocalPlayerInput`. AI or a network peer can drive the same body later.
- **Shared battle events** (conch blasts, rotation surges, broken weapons) go through `EventBus`, which is where a
  network layer will hook in for multiplayer.

## The generator: read this before editing scenes

The scenes, prefabs, materials and data assets were created by **ProjectX > Rebuild Everything**
(`Assets/_Project/Editor/ProjectBootstrap.cs`). It rebuilds them from code and **overwrites manual edits** to those
generated files.

- While the greybox is still changing, edit the factories in `Assets/_Project/Editor` and rebuild.
- Once you start hand-editing a scene or prefab, stop running the generator for it, or remove that part from the
  generator.

## Adding content

### A fate event

1. Right-click in `Assets/_Project/Data/Daiva` > **Create > ProjectX > Daiva Event**.
2. Set the title, line, icon, weight, cooldown, duration, where it can happen and the effect.
3. Add it to the `daivaPool` list of the chapter asset in `Data/Chapters`.

No code is needed as long as one of the existing effects fits. A new kind of effect is a new `DaivaEffect` value and
a case in `DaivaDirector`.

To replay a sequence of events, set `daivaSeed` on `Data/GameConfig.asset`. The seed of the current run is shown in the
pause menu.

### A playable character

1. Create a `CharacterDefinition` asset (stats and weapons) and a prefab with `PlayableCharacter` and its required
   components. Copy `Art/Prefabs/Abhimanyu.prefab` as a start.
2. Point a chapter at it.

### A chapter

1. Create a `ChapterDefinition`: the character, the scene names in play order, and the fate event pool.
2. Add the scenes to the build list. Give each scene a director that extends `ActDirector`.
3. Add the chapter to `GameConfig.chapters`.

Day 13 has three fronts that happen at the same time, which is the plan for multiplayer: Abhimanyu inside the
formation (this prototype), Arjuna against the Samshaptakas, and Bhima and Yudhishthira held at the breach by
Jayadratha.

### Text

All player-facing text is in `Data/TextTable_en.asset` and the `Data/Dialogue` assets. Their English source is in
`Assets/_Project/Editor/Content`, and the generator writes the assets from it. Code reads text with `Loc.T("key")`
or plays a dialogue by id.

## Not in the prototype yet

- Multiplayer networking
- Final art, animation, voice and music
- Streaming later acts with Addressables. The whole game is small enough to load at once for now, and
  `SceneLoader` is the single place to change.
- Timeline cutscenes and NavMesh pathfinding. Cutscenes are code-driven camera shots, and soldiers steer directly at
  the hero.
- A shared "lamps lit" counter. It is counted on the device only.
- Hindi and Gujarati text

## Branches

`main_ronak` is the base branch for gameplay. Branch from it for new work.
