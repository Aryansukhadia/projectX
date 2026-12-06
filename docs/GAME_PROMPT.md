# Build Prompt — *Chakravyuha: The Thirteenth Day*

> This prompt is the source for building the **base game prototype** of projectX.
> Base branch: `main_ronak`. Other contributors branch from it once the base gameplay is done.

---

## 1. Role and goal

You are a senior Unity gameplay engineer and game designer. Build a **browser-playable 3D third-person
action-adventure** (Unity WebGL) that retells one episode of the Mahabharata: **Abhimanyu breaking into the
Chakravyuha on the 13th day of the Kurukshetra war.**

This is the **first playable prototype**. Priorities, in order:

1. **Controls and camera feel good.** A responsive third-person controller with a camera behind the main character.
2. **The story is clear.** A new player understands who they are, why they are fighting and what to do next, within one minute.
3. **It starts fast.** The game opens in the browser with no login and no install, and the first playable moment is quick.
4. **It invites curiosity.** Hidden things to find, plus random events that make each run feel different.
5. **The architecture is ready to grow.** More chapters, more playable characters and later multiplayer must slot in without a rewrite.

Use Unity defaults and free official packages wherever possible. Visual polish comes later. Placeholder low-poly or
primitive art is fine as long as it is readable.

---

## 2. Reference and how we differ

Reference: *Thaxnay's Ramayana: The Sacred Fires* (https://thaxnay.com/ramayana/). It is a third-person Unity WebGL
game in which Rama uses a bow, lights sacred fires, uses shrines as checkpoints and has special arrows that cost spirit.

What we keep from it: third-person exploration, a single objective line, world-space markers instead of a minimap,
checkpoints, saves in the browser, and play on desktop or touch.

What we fix or change:

| Reference weakness | Our approach |
|---|---|
| About 45 MB first download, with crashes on Android | First playable under **20 MB**; stream later areas with Addressables |
| No real tutorial | A short **illustrated walkthrough** plus in-world practice in the camp |
| No chapter or story arc | A clear **4-act story** with short cutscenes and narration |
| No random events | A **Daiva (fate) event system**: random battlefield events every run |
| The camera clips through walls | Cinemachine camera with collision handling and a fixed shoulder offset |
| Ranged bow combat only | **Chariot, bow, sword and shield, chariot wheel**: weapons are lost as the story progresses |

The game must be **original**. Do not copy assets, names, UI or code from the reference.

---

## 3. Story (source material for this chapter)

### Setting
Kurukshetra, **Day 13** of the war. Dronacharya, now commander of the Kaurava army, arranges his troops in the
**Chakravyuha**, a rotating, spiral formation of 7 rings that almost no one can break. Only Arjuna, Krishna and a few
others know how to break it. Arjuna has been lured away to the far south of the field by the **Samshaptakas**,
warriors sworn to fight him to the death.

### The hero
**Abhimanyu**: 16 years old, son of Arjuna and Subhadra, nephew of Krishna. As an unborn child he heard Arjuna
explain to Subhadra how to **enter** the Chakravyuha. Subhadra fell asleep before the explanation of how to **exit**, so
Abhimanyu knows only half the secret.

### The plan and the trap
Yudhishthira asks Abhimanyu to break open the formation, and the Pandava warriors (Bhima and the others) promise to
follow him through the breach. **Jayadratha**, using a boon from Shiva, seals the breach behind him and holds back
every Pandava for the whole day. Abhimanyu is alone inside.

### Inside the wheel
Abhimanyu cuts through ring after ring and defeats many warriors, including **Lakshmana, Duryodhana's son**. The
Kaurava commanders realise that no one can beat him in a fair duel, so **six Maharathis surround him together**,
breaking the rules of war:

| # | Maharathi | Role | What he does in the game (attack on the player) |
|---|---|---|---|
| 1 | **Dronacharya** | Commander and teacher | Directs the others. He reveals that Abhimanyu cannot be beaten while he holds his bow, so the bow must be broken from behind |
| 2 | **Karna** | Great archer | Shoots from behind and **breaks Abhimanyu's bow** |
| 3 | **Kripacharya** | Senior warrior | Kills the **charioteer**, or the horses, and leaves him on foot |
| 4 | **Ashwatthama** | Son of Drona | Kills the **horses**, or breaks the chariot |
| 5 | **Kritavarma** | Yadava warrior | Shatters the **shield** |
| 6 | **Brihadbala** | King of Kosala | Breaks the **sword** |

> Note for writers: in the Vyasa text Brihadbala is killed by Abhimanyu during this battle. Our design document
> lists him among the six, and we follow the design document. Keep each warrior's role data-driven so it is easy to
> change.

### The fall
Stripped of chariot, bow, sword and shield, Abhimanyu lifts a **chariot wheel** and fights on with it. In the end
**Dushasana's son**, who is not one of the six, strikes him with a **mace** after he has lost every weapon. Both fall.
Dushasana's son rises first and delivers the final blow.

### Tone
This is a heroic tragedy. The ending cannot be changed, so the player's victory lies in **how long and how
honourably** they hold out and **how much** they achieve before the fall. Treat the ending with respect: no gore, a
slow camera pull-back, narration, and a lamp lit in his memory.

---

## 4. Game structure (4 acts, about 20–30 minutes)

### Act 1 — The Camp at Dawn *(tutorial hub, small open area)*
- The Pandava camp at sunrise: tents, a practice ground, horses, a fire altar.
- Characters to talk to: **Yudhishthira** (gives the mission), **Bhima** (melee lesson), **Sumitra the charioteer**
  (chariot lesson), **Uttara**, Abhimanyu's wife (an emotional beat with an optional keepsake item).
- Lessons happen in the world: move, sprint, dodge, bow, sword and shield, mount and drive the chariot.
- **Curiosity hook: "Garbha Smriti" (womb memory).** Three glowing lotus echoes are hidden in the camp. Each one plays
  a fragment of Arjuna's voice explaining the formation. They unlock **Insight**, a small buff that shows weak points
  in the rings. The fourth fragment, which would explain the exit, is always **missing**. This foreshadows the ending.

### Act 2 — The Field of Kurukshetra *(open area, chariot travel)*
- A wide battlefield. Drive the chariot toward the giant rotating formation on the horizon.
- Optional side moments: rescue wounded soldiers, find war banners and fallen weapons, see Arjuna's distant battle with
  the Samshaptakas (a story tease and a hook for a future playable chapter).
- Reach the **outer gate** and break it with a bow-and-chariot charge.

### Act 3 — Inside the Chakravyuha *(the core level: 7 rings)*
- Each ring is a circular arena with a **rotating gate** that lines up with the gate of the next ring on a rhythm
  (timed with conch blasts). The player learns to read the rhythm and push inward.
- Rings 1–6: waves of foot soldiers, archers, elephants and chariots, and **minor named warriors** (mini-bosses).
- One cutscene: **Jayadratha seals the breach**, and the Pandavas are stopped outside. The player is now alone. Change
  the music and colour grade.
- Ring 6 includes a duel with **Lakshmana (Duryodhana's son)**.
- Insight shows weak points, if the player found the womb-memory echoes.

### Act 4 — The Six *(finale, staged boss sequence at the centre)*
The **Disarming Sequence** is a scripted boss fight in phases. In each phase one Maharathi takes something away, and the
player's moveset changes:

| Phase | What is taken | What the player fights with |
|---|---|---|
| 1 | — | Chariot plus bow (full moveset) |
| 2 | Charioteer and horses (Kripacharya, Ashwatthama) | On foot with the bow |
| 3 | Bow, broken from behind (Karna, on Drona's instruction) | Sword and shield |
| 4 | Shield (Kritavarma), then sword (Brihadbala) | **Chariot wheel** (a heavy, slow, sweeping weapon) |
| 5 | Wheel shattered | Bare hands. **Dushasana's son** enters with a mace, and the final cutscene plays |

- Each phase ends after a time or damage threshold, **not** when the player wins. The player is scored on survival
  time, enemies defeated and honour.
- **Ending:** a cutscene, narration, a results screen (time held, warriors defeated, echoes found, fate events
  survived) and **"Light a lamp for Abhimanyu"**, a global counter of everyone who has finished, which is optional and
  can be added later.

---

## 5. Random events — the Daiva (fate) system

Every 45–90 seconds in Acts 2–3, pick one weighted random event that fits the current context. Each event is a
**ScriptableObject** (`DaivaEvent`) with a weight, a cooldown, conditions (which act, which ring, player state), a
duration and an effect. Show a short banner with an icon and one line of narration.

Starter set:

| Event | Effect |
|---|---|
| **Conch of Krishna** (heard from afar) | A morale boost: stamina regenerates faster for 20 s |
| **Gandiva's twang** (Arjuna far away) | A short damage buff with narration about the father's bow |
| **Dust storm** | Lower visibility; enemy archers become less accurate |
| **Maddened elephant** | An elephant charges across the ring; it can be dodged or turned against enemies |
| **Rotation surge** | Drona's drums speed up the ring rotation, so gates line up faster but stay open for less time |
| **Deserter's tip** | A Kaurava soldier surrenders and marks a hidden weak point |
| **Broken axle** | The chariot slows until the player repairs it at a marked point (Act 2 only) |
| **Taunt of Duryodhana** | An elite squad spawns, and defeating it gives bonus honour |
| **Vulture omen** | A cosmetic sky event with narration that foreshadows the ending |
| **Echo in the dust** | A rare event: a hidden womb-memory lore fragment appears nearby |

The event roll must be seedable, so a run can be replayed and debugged.

---

## 6. Controls (shown in the walkthrough and the pause menu)

Use the Unity **Input System** with a single `InputActionAsset` and three control schemes: keyboard and mouse,
gamepad, and touch.

| Action | Keyboard and mouse | Gamepad | Touch |
|---|---|---|---|
| Move | WASD | Left stick | Left virtual joystick |
| Look | Mouse | Right stick | Drag on the right half of the screen |
| Sprint | Shift | L3 | Double-tap the joystick |
| Jump | Space | A | Jump button |
| Dodge roll | E | B | Dodge button |
| Light attack | Left click | X | Attack button |
| Heavy or charged attack | Hold left click | Hold X | Hold attack |
| Aim the bow | Right click (hold) | LT | Aim button |
| Block or parry | Q | RB | Shield button |
| Interact, mount, talk | F | Y | Context button |
| Special (Insight) | R | LB | Special button |
| Pause | Esc / P | Start | Pause icon |

Chariot: W/S accelerate and brake, A/D steer, mouse aims the bow while driving, F dismounts.

---

## 7. Camera and character

- **Third-person camera behind the character** using **Cinemachine 3** (`CinemachineCamera` with
  `ThirdPersonFollow`). Use a shoulder offset, collision handling (`CinemachineDeoccluder`) so the camera never clips
  through walls, and a tighter over-the-shoulder camera while aiming.
- Add a separate wider camera for the chariot and short Timeline cameras for cutscenes.
- Start from Unity's **Starter Assets – Third Person Controller** (character controller plus a humanoid
  placeholder), then extend it with combat states.
- Make the character a **component-based `PlayableCharacter`**. Abhimanyu is the first instance of it, so Arjuna,
  Bhima and others can be added later with their own move sets.

---

## 8. Teaching the rules — the illustrated walkthrough

Show it on the first launch. It can be skipped and replayed from the pause menu. It has **6 cards**, each with one simple
illustration (a 2D sprite or a stylised render) and at most two lines of text:

1. **Who you are:** Abhimanyu, 16, son of Arjuna. *"Today, you break the unbreakable."*
2. **The Chakravyuha:** a top-down sketch of the 7 rotating rings. *"Push inward when the gates align."*
3. **Move and look:** an illustration of the control scheme that matches the device in use.
4. **Fight:** bow, sword, shield, dodge. *"You will lose weapons. Adapt."*
5. **Fate:** the Daiva banner. *"The battlefield changes. Read the signs."*
6. **Curiosity:** a glowing lotus. *"Listen for your mother's memory."*

After the cards, the Act 1 camp works as a **hands-on tutorial**: each NPC teaches one skill with on-screen prompts.

---

## 9. UI and HUD

- **Top left:** health (saffron), stamina (blue) and the current weapon icon. The weapon slot visibly breaks when a
  weapon is lost.
- **Top centre:** a single **objective line**, for example *"Reach the 3rd ring gate"*.
- **Bottom right:** context button hints that match the active input device.
- **World space:** gold diamond markers for objectives with distance; off-screen markers stick to the edge of the screen.
  No minimap.
- **Ring indicator:** a small 7-segment wheel icon showing which ring the player is in.
- **Daiva banner:** slides in from the top for 3 s.
- **Damage-direction ring** around the character.
- **Pause menu:** resume, controls, replay walkthrough, restart from the last checkpoint, settings (volume, mouse
  sensitivity, graphics quality, subtitles), quit to title.
- **Title screen:** a "Play" button that works on the first click, with the story-so-far shown in three lines.
- Use Unity's **UI Toolkit** or uGUI with large, readable text, Indian-inspired accent colours (saffron, gold, deep
  maroon), and subtitles for all narration.

---

## 10. Checkpoints and saving

- **Checkpoints:** fire altars in Act 1, chariot standards in Act 2, and ring gates in Act 3.
- Save to browser storage (`PlayerPrefs`, which maps to IndexedDB on WebGL) as a JSON blob containing the current
  chapter id, a checkpoint id, story flags, echoes found, settings, and whether the walkthrough has been seen.
- On death, fade out and respawn at the last checkpoint with full health.

---

## 11. Performance and loading budget (WebGL)

- **Unity 6 LTS**, **URP** with the mobile or low-quality renderer as default, and a **WebGL** build target.
- **Brotli** compression and **Decompression fallback** on. Strip engine code, set managed stripping to High, and
  remove unused packages.
- **First playable (title, walkthrough and Act 1) under 20 MB.** Load Acts 2–4 as **Addressables** in the background
  while the player is in the camp.
- Use compressed textures (ASTC or ETC2 for mobile, DXT for desktop). Keep audio mono and compressed, and stream the
  music.
- Use GPU instancing for crowds of soldiers, object pooling for arrows, enemies and VFX, and LODs on the formation
  rings.
- Target **60 fps on a mid-range laptop** and **30 fps on a mid-range Android phone**.
- Show a loading screen with a progress bar and rotating Mahabharata quotes or tips.

---

## 12. Architecture for growth (multiplayer and more chapters later)

Design the code so the **story is data** and the **hero is pluggable**:

```
Assets/_Project/
  Core/          GameManager, SaveSystem, SceneLoader, InputRouter, EventBus
  Characters/    PlayableCharacter, CharacterDefinition (SO), Abilities/, Weapons/
  Combat/        Health, Damage, Hitbox, WeaponSlot (breakable), EnemyAI (NavMesh + simple FSM)
  Story/         ChapterDefinition (SO), StoryFlag, DialogueDefinition (SO), CutsceneTrigger (Timeline)
  Daiva/         DaivaEvent (SO), DaivaDirector (seeded weighted roller)
  World/         Chakravyuha ring controller, gates, checkpoints, collectibles
  UI/            HUD, Walkthrough, Pause, Title, Results
  Data/          ScriptableObject assets: chapters, characters, events, dialogue
  Scenes/        Boot, Title, Act1_Camp, Act2_Field, Act3_Vyuha, Act4_Centre
```

Rules:

- **`ChapterDefinition`** holds: the playable character, the scene list, objectives, the Daiva event pool and story
  flags. A new chapter means new data, not new core code.
- **One battle, many fronts.** Day 13 happens at the same time on several fronts, which fits the multiplayer plan:
  - Front A: **Abhimanyu** inside the Chakravyuha (this prototype)
  - Front B: **Arjuna** against the Samshaptakas (future)
  - Front C: **Bhima and Yudhishthira** held at the breach by Jayadratha (future)

  In future multiplayer, each player takes one front. Shared world events, such as a conch blast or a ring rotation
  surge, pass through the **EventBus** so they can later be sent over the network (Netcode for GameObjects or a WebSocket
  relay).
- Keep the gameplay logic separate from input and from the camera, so the same character can be driven by local
  input, AI or the network.
- **No singletons hidden in MonoBehaviours.** Use a small service locator or explicit references in the Boot scene.
- Keep story text in data assets, ready for localisation (English first, with Hindi and Gujarati later).

---

## 13. Deliverables for the base-gameplay milestone

1. A Unity 6 project in `projectX/` with the folder layout above, a `.gitignore` for Unity, and Git LFS for binary
   assets.
2. Boot → Title → Walkthrough → **Act 1 camp, fully playable** (movement, camera, all lessons, 3 echoes, checkpoint,
   save).
3. **Act 3 vertical slice:** at least 2 rotating rings with gate timing, 3 enemy types, 4 Daiva events working.
4. **Act 4 Disarming Sequence:** greybox with all 5 phases, placeholder Maharathi models labelled by name, and the
   final cutscene.
5. A WebGL build that loads under 20 MB for the first playable, plus a local test instruction
   (`python3 -m http.server` or similar).
6. `README.md`: how to open, run, build and add a new chapter, character or Daiva event.
7. All work committed on **`main_ronak`**.

### Out of scope for now
Multiplayer networking, final art, voice acting, the global lamp counter backend, Acts 2 polish, and localisation.

---

## 14. Acceptance checklist

- [ ] A first-time player reaches Act 1 gameplay within **30 seconds** of opening the URL on broadband.
- [ ] A first-time player can explain the goal ("break into the Chakravyuha; I know how to enter, not how to exit")
      after the walkthrough.
- [ ] The camera never clips through camp tents or ring walls during normal play.
- [ ] Keyboard and mouse, gamepad and touch all work. Button hints change with the active device.
- [ ] Two runs of Act 3 with different seeds produce a different sequence of Daiva events.
- [ ] Losing each weapon in Act 4 visibly changes the HUD and the moveset.
- [ ] Reloading the page resumes from the last checkpoint.
- [ ] Adding a new `DaivaEvent` or `ChapterDefinition` asset requires **no code changes**.
