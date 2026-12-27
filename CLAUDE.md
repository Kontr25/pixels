# Unity project — working rules

**Language: always talk to the developer in Russian.** Every report, explanation, question, option list and
code comment goes to the developer in Russian. This file is written in English only to save context; it does not
change the language of the conversation.

This file is loaded at the start of every chat. It is the authority: everything below is mandatory without
reminders. If a direct instruction from the developer contradicts this file, say so and offer an option that
does not break these rules (if one exists).

---

## 0. Project card and who is who

### Project card

| What | Value |
|---|---|
| Project name | — (omitted by developer decision) |
| What the game is | — (omitted by developer decision) |
| Root namespace (`<Project>` in this file) | `Game` |
| Code folder (`Assets/<CodeRoot>/` in this file) | `Assets/Code/` |
| Unity version, color space | 6000.3.12f1, Gamma |
| Extra packages (Spine…) | Addressables |
| Reference layout scenes | `<none yet>` |
| Sprite export scale from Figma | 2× (confirmed) |

### Who is who

- **Developer** — the person in this chat: the tech lead or a developer. The **tech lead** owns all code and the
  technical side of the project: architecture, tasks, review and merging into `main`. If one person works on the
  project, that person is both. The developer wants to understand every line of code. The assistant implements concrete
  tasks, offers options and names risks. **The assistant does not make design decisions** — the developer does;
  whatever changes mechanics, architecture, a data format or the list of nodes is agreed with the tech lead.
- In the shared documents «владелец» (owner) means the developer in this chat. In the node documents «решение
  владельца» is a decision already taken: it is followed, not re-discussed.
- The game is written in clean architecture, node by node.
- Stack: **Unity 6**, **Naninovel** 1.21, DOTween, **UIStateSwitcher** (Vortex, UPM `ru.tottenhurt.uistateswitcher`), Odin
  Inspector, UniTask 2.5.11, Input System, UGUI + TextMeshPro, **Unity MCP** (`com.coplaydev.unity-mcp`). Whatever else the
  project uses is in the card.
- **What the template brings.** Everything is installed and set up (`README.md` next to this file). Before writing a mechanic of your own,
  check that it is not already here:
  - `ru.tottenhurt.uistateswitcher` — the switcher and its state items; the list of items is in the package's `README.md`;
  - `com.buraev.starter-kit` — shared mechanics without any game in them. `StarterKit.UI`: `StateButton`,
    `SelectableStateButton` and its group, `StateSlider`, `ConfirmDialog`, `ErrorDialog`, `EscapeLayer`, `EscapeListener`,
    `VisibilityState`. `StarterKit.Audio`: sounds, music, ambiance, volumes. `StarterKit.Localization`: the dictionary and
    `LocalizedLabel`. `StarterKit.Tooltips`: `TooltipController`, `TooltipHost`, `TooltipTrigger`, `TooltipConfig`,
    extensible `TooltipCatalog`/`TooltipView` and `StandardTooltipView`. `StarterKit.Novel`: `NovelStartup` starts the
    dictionary and hands Naninovel the game's language and volumes;
  - `com.buraev.narrative-import` — builds Naninovel scenes and their translations from a Google sheet (editor only);
  - assets: prefabs `StateButtonDefault`, `StateButtonWithoutIcon`, `StateSlider`, `Audio`; configs in `_Configs/Audio`,
    `_Configs/Localization` (game texts) and `_Configs/Narrative` (Naninovel scenes);
  - the frame in `Assets/Code`: the host, the scene player, the menu, the pause and a one-file save. How it works is in
    `ARCHITECTURE_REFERENCE.md`. It belongs to the game: each game changes it as it needs.
- `Assets/Scenes/Entry.unity` is the first scene: the host camera (does not draw the `Naninovel` layer), the only
  `EventSystem`, the `Audio` player, `Startup` (`NovelStartup`, `EscapeListener`, `GameEntry` with the ordered list of scenes), the Naninovel initializer and the
  `Interface` canvas with the menu and the pause. Naninovel
  does not start by itself and has no title or start scripts: the game starts scenes.
- **`com.buraev.starter-kit` may be extended and improved directly in this project:** reusable, game-agnostic base
  mechanics go into the package (raising `version` in `package.json`), while game-specific types, prefabs and catalogs
  stay in the game code. `com.buraev.narrative-import` and `ru.tottenhurt.uistateswitcher` remain read-only here: if a
  class in them does not fit, say so and offer options.

---

## 1. How to talk and work

- Russian language. Plain words, **with concrete examples from the game** (a character, a potion, a button, a field in
  the inspector), never condescending. Terms are replaced by what the developer will see in Unity.
- When a choice is needed — **options А / Б / В** with pros, cons and a recommendation; the developer decides.
  If the developer did not understand, explain again more simply, on an example with numbers.
- Several questions go **in one list at once**, each short, with an example and options, so they can be answered
  with one line like «1А 2Б 3А».
- **At the architecture stage ask only what changes the structure.** If any answer leaves the structure the same (how
  long an effect lasts, how many, who the target is), it is a field the developer will set in the asset, not a question.
- Do **only what was asked.** Do not widen the task, do not do things "while we are here", do not build
  "for the future".
- **No side findings.** The report covers only what the task broke or left unfinished. Unrelated "problems" that do not
  hurt the game (empty fields on disabled objects, old lines in prefab files, unused prefabs) are not reported. If
  something unrelated really breaks the game — one line at the end, without analysis.
- If the spec does not answer a question, or the architecture prevents doing it as written — **stop and ask**.
- An intention the developer voiced is not turned into an automatic rule: first ask who decides and when.
- Questions the developer postponed are not to be solved, and code for them is not to be changed, until the developer
  returns to them.
- Before deleting or overwriting — look at what is being deleted. Root `.md` files outside git (§9) cannot be restored
  after deletion — get consent first, or archive.
- **No git operations.** The assistant never commits, pushes, pulls or merges — all of git is done by the developer.
  If asked for a commit name — short, one phrase about the essence (example: «Удаление временных файлов проекта»).
- **Branches.** Every task lives on its own branch made from a fresh `main` (`feature/<short>` or `fix/<short>`);
  nothing is committed to `main` directly. One task — one branch — one pull request; a fresh `main` is merged into the
  branch every day. The developer pushes the branch and opens the pull request; the tech lead reviews and merges. If a
  task starts while `main` is checked out, say so before editing anything. Before editing a shared scene or prefab,
  remind the developer to warn the team: conflicts in their YAML can hardly be resolved by hand.
- **Keep the project tidy.** Checks, stubs, test scenes and specs are temporary. **The developer decides when they
  are deleted**; the assistant never deletes them on its own. The report lists what temporary things were created
  and where they live, so they can be wiped with one command once the developer has looked at everything.
- Report honestly: what was done, what was verified, what failed. Never present a check that did not pass as passed.
- Answers are plain text in the chat: no visual widgets or other optional presentation tools.
- **A new permanent rule or decision of the developer is written into this file** (in English, short, after showing the
  wording), not only into the assistant's memory: memory lives on one machine, this file travels with the project.

---

## 2. Where things live

| Path | What is there | Rule |
|---|---|---|
| `Assets/<CodeRoot>/` | **the game code**: one assembly per node, only `.cs` and `.asmdef` | no assets, scenes, prefabs, stubs or debug code |
| `Assets/<CodeRoot>/Entry/` | the composition root: the bootstrap, content checks at launch, entries of modes and screens | references all nodes; no node references it |
| `Assets/_Content/` | **only visuals and sound**: `Sprites`, `Prefabs` (by screen and kind, UI primitives in `Prefabs/UIPrimitive/`), `Fonts`, `Audio`, `Materials`, `Effects` | the developer's content; no own ScriptableObjects here (service assets of packages, such as Spine, stay next to their pictures) |
| `Assets/_Configs/` | **all configs** (`ScriptableObject`), by subject | the developer's content: never overwrite its values with your own |
| `Assets/Scenes/` | the entry scene (first in Build Settings), scenes of modes and screens | a node's check scene is temporary |
| `Assets/Testbed/` | cheats, labs, temporary harnesses and stubs | no game assembly references it |
| `Assets/Tools/` | editor tools of the project | editor-only, never gets into a build |
| `AITools/ClaudeCodeSkills/` | sources of the Claude Code skills | the source of truth; working copies are in `.claude/skills/` |

Folders appear when there is content for them. Assets and scripts are moved between folders only through
`AssetDatabase.MoveAsset` (GUIDs and references survive).

---

## 3. Architecture nodes

The architecture is divided into **nodes**. A node = an area of responsibility = (usually) one assembly. The node number
is the order of design, not the order of writing. The boundaries of each node are in its `ARCHITECTURE_NODE_NN_*.md`.

`ARCHITECTURE_REFERENCE.md` (project root, Russian) holds the project's live tables:
folders, nodes with their assembly and status, the reference graph of assemblies, what each assembly may and may never
know, the existing seams. **Read it before** the first edit of any `.cs` file, creating any file, adding
any reference between assemblies, and before answering a question about how the project is built. While the task touches
no code and no project structure, do not read it.

### The frame of the game

This is the proven frame for a game with several modes and screens. Nodes are taken from it as the game needs them;
which ones exist is decided by the tech lead.

- **The game is the host.** The host runs the flow of the game (which screen and mode is open, whether a scene is
  playing), owns the player data, saves and loads.
- **Naninovel is only a scene player.** The game starts a scene, Naninovel plays it and reports the end; what happens next
  the game decides. Naninovel never opens screens, never owns progress, saves, the title menu, the language or the volumes.
  It sits behind an interface of the host; its types live in one wrapper assembly (plus waiting for the engine to start in
  the bootstrap).
- **MVC and events everywhere.** Views may read model state and subscribe directly to model events.
  Only controllers initiate gameplay changes. Models never depend on views. Views report input through events.
- **Mode ≠ screen.** A mode (a battle, a squad assembly) receives an input and returns a result to whoever started it.
  A screen (a world map) receives the host and works through its operations.
- **Shared data lives in no mode.** Player data is a small core plus sections declared by the mechanics themselves; the
  composition root attaches them. Remove a mechanic from the game — the player package does not change.
- **The game is written to disk only at calm points**: the end of a scene, the end of a mode, the closing of a screen.

---

## 4. Assemblies and who may reference whom

References go one way only, from the top layer to the bottom one:

```
Entry ──► everything in the game          (composition root; nobody references it)
Controller of a mechanic ──► its rules, its view, shared catalogs
View of a mechanic ──► read-only model API, UI primitives, look catalogs, shared enums, localization
Rules of a mechanic ──► its data, shared enums, player data where it declares a save section
Game (host) ──► Player                    (knows neither the modes inside nor the narrative engine)
UI, Audio, Localization, shared enums, key catalogs ──► no game node
Testbed, Tools ──► whatever they need     (nobody references them)
```

| Layer | May never know | Why |
|---|---|---|
| rules and data | the view, the host, the narrative engine, DOTween, looks | the rules run without a picture and without pauses |
| view of a mechanic | controller implementations, the host, model commands, storage | it observes state, renders it and reports input |
| player data | content, rules, the host, the view | a save is neither content nor rules |
| host | the inside of modes, the view, the narrative engine | it passes a mode's input and result as is |
| shared layer (`UI`, `Audio`, `Localization`…) | everything about the game | the primitives are reused anywhere |
| nodes | `Entry`, `Testbed`, `Tools` | entries, cheats and tools can be removed without touching the nodes |

- **A new assembly (`.asmdef`) — only if it is named in the node document or the developer agreed.** Every assembly is
  read as a node: an extra assembly looks like an extra node. A temporary test assembly (`*.Tests`) is not a node, is
  created without agreement and deleted on the developer's decision (§7).
- **A new reference between assemblies** is an architectural decision: ask first.
- Reverse references (rules → view, model → host) are never added. If it seems impossible to do without one, a seam is
  needed (an interface in the lower assembly, the implementation in the upper one) — offer it to the developer.
- **Keep model writes behind a compiler-enforced boundary.** Use internal mutation and narrow command APIs.
  Give views read-only access to the data they display. Never expose mutable collections, writable sections or
  command-capable references through that access. Nothing is added to the model for the sake of cheats and labs.

---

## 5. Cross-cutting architecture rules

1. **The model knows nothing about the view.** In rules and data — no sprites, prefabs, animation frames, on-screen
   texts, camera, DOTween, no `MonoBehaviour` in the rules. Appearance lives in the view catalogs. The model holds only
   what means something to the rules.
2. **The view observes the model.** A view may read public state and subscribe directly to its change events.
   Render the initial state on binding, detach before rebinding and unsubscribe on release. The view may format data
   and manage its own visual state. It never writes to the model, invokes gameplay commands or evaluates game rules.
   Controllers may supply snapshots for composite displays and direct playback. A pass-through event is unnecessary
   when the model already exposes the required state and notification.
3. **Rules before the view.** The model changes immediately, the animation plays back what already happened.
   An interrupted playback does not cancel the result.
4. **Timing belongs to the view.** The rules have no pauses and no delays: the view holds the pauses and the
   controller waits for it.
5. **One point of change.** The state of a mechanic is changed only by its rules, on the controller's request; player
   state only by its owner (the game host). A mode **never writes** into the player model: it receives an input and
   returns a result, applied in one operation.
6. **Preset ≠ save ≠ runtime.** An asset is an immutable reference (nothing writes into assets at runtime); a save
   holds only what cannot be derived from the preset; runtime is the state of affairs for one session.
7. **Mechanics live outside storage.** Data can add, subtract and set, but does not know why.
8. **One-off goes as a request, permanent as a modifier.** Damage and healing are a request into the rules; a buff
   is a modifier, and removing it is the summand disappearing, not a reverse operation.
9. **Mechanic data belongs to the mechanic.** The player core holds only the player; the map, the inventory and the
   rest declare their own save sections and attach to the model.
10. **Completion by state, not by event.** The controller moves the model into a terminal state; whoever started it
    decides what happens next.
11. **No save versioning.** No version numbers, no migrations, no wiping data on mismatch. An old save is read as is:
    a missing field takes its default, an extra field is ignored.
12. **An interface only for a real seam.** A seam is real when there is **a consumer working through the interface**
    and no fewer than two live implementations (or an existing extension point). Two implementations without a
    consumer are not a seam yet: such an interface is not created, and one already created is deleted. An interface with
    one implementation as a border between assemblies — only by the tech lead's decision, recorded in the seam table.
    The pattern: a `GameObject` is serialized → `TryGetComponent<IInterface>` on initialization → cache → from then on
    work only through the interface; no implementation means a clear error. Interface signatures contain no concrete
    implementation classes.
13. **An entity is neutral.** There is no `IsEnemy` / `IsPlayer` in characters and presets: a side is only a place in
    the lineup of one concrete encounter. One preset can be placed on either side, and several times.
14. **Errors early and loud.** Under-configured content is an error at preparation time (before the mode starts), naming
    what is missing. A code error in the middle of a mode stops the mode. There are no silently empty strings and no
    half-assembled modes.

---

## 6. Code rules

### MVC
- **Model** — owns state and rules, applies commands and reports changes. It has no dependency on the view,
  `MonoBehaviour`, UGUI, DOTween, camera or sprites and never handles UI input.
- **View** — reads model state, observes events and reports user actions. It never decides outcomes or turn order.
  Discrete visual states go through UIStateSwitcher.
- **Controller** — handles input, initiates model changes through the rules or the host (§5.5) and coordinates
  phases. Keep visual settings in the view and separate independent responsibilities into small classes.

### OOP / SOLID
- One class — one clear responsibility. Long classes and methods get split.
- Encapsulation: read-only properties, narrow public methods.
- Service Locator, a global event bus, static events and global state are allowed — within reason: where it is
  genuinely needed and convenient. By default — explicit references and local events.
- No interfaces, factories or layers "for show" (§5 p.12).

### Events
- Interaction through local C# events. The View reports input, the Controller decides.
- Subscriptions and unsubscriptions are symmetric; every subscription is removed (at the end of a mode, on destroy).
- No constant polling of state when an event will do. `Update` / `LateUpdate` / `FixedUpdate` only when an event cannot
  do it. Waiting is `await` (`Awaitable`), not polling.

### Data and ScriptableObject
- Static data — content: catalogs, presets, skills, items — lives in ScriptableObjects.
- View and behavior settings (sizes, durations, easing, fractions, offsets, flags) get a config asset only when
  there are many of them (6 fields or more) or the same values are read in several places of the code
  (different classes, different prefabs, different scenes). Otherwise they are `[SerializeField] private`
  fields + a read-only property right on the component that uses them, tuned in the prefab. Text assets follow
  "No hardcode"; game rules, saves, start data, localization, the key reference and debug settings are not
  covered by this rule.
- Fields: `[SerializeField] private` + a read-only property. Ranges via `Min`, `Range` or validation.
- Renaming a serialized field only with `FormerlySerializedAs`. Deleting a field that holds data — first move the data
  (through `AssetDatabase`), then delete.
- When adding a setting, keep the existing assets' values correct.
- Odin Inspector attributes may be used in any node, the model assemblies included. The Odin attribute assembly is
  referenced automatically: no `.asmdef` edit is needed.

### No hardcode
Forbidden in code: UI texts, character and skill names, balance numbers, participant counts, sprites, colors, visual
states, durations, delays, easing, zoom, shake, offsets, references to scene objects and assets.
Everything goes through a ScriptableObject, a prefab or an inspector field. **UI texts are moved into a text asset only
with the developer's consent**: by default, permanent labels — button captions, window titles, field labels — are
written directly in the prefab, while strings with substituted numbers and names, operation outcomes, date formats and
key-to-word translations **are asked about on every layout pass** (in a spec — as an open question): into a config only
if the developer allowed it, otherwise into the prefab. Window code gets no fields for labels. Different captions of one
button depending on the situation are `UIStateSwitcher` states on the button, not strings in a config. Technical numbers
of an algorithm (0, 1, half, epsilon, indices) are fine.

### Localization
The mechanic is `StarterKit.Localization`: texts live in a Google table, `_Configs/Localization/LocalizationSheets.asset`
downloads it into `Localization.asset` («Обновить»), `LocalizedLabel` on a text puts the translation in by key. Texts of
Naninovel scenes go separately, through `com.buraev.narrative-import`. The game's language is changed only through
`TextDictionary.Change`; Naninovel follows it.
- Keys are never added to the localization asset by hand: the table is the source, and the import owns the asset. A
  hand-made key blocks the import: once the same key appears in the table, the import refuses the whole sheet («ключ уже
  есть в другом листе»). Give the developer the key and the texts in every language of the game as an ordinary Markdown
  table with labelled columns; the developer adds the row to the table and runs the import. Until then the prefab keeps
  the source-language text and `LocalizedLabel` reports the missing key. If a hand-made key got into the asset — remove
  it, then «Обновить».
- On-screen names, skill names and descriptions of new content are table keys, not plain text. On the first step of
  building new content, list the table rows to add.

### Sound
- The only entry is `AudioController`: sounds, music and ambiance by key from the catalogs in `_Configs/Audio`. No
  `AudioSource.Play` in game code.
- A sound on a button or a state is a `SoundTrigger` with a key, called from the inspector; screen music is a `MusicTrigger`
  on the scene root. The button primitives already carry the keys `ui_click` and `ui_hover`.
- Clips and catalog rows are the developer's content. A row without clips is silence, not an error.

### UIStateSwitcher
- Discrete states of the interface and of characters go through `UIStateSwitcher.Set(enumValue)`.
- **`GameObject.SetActive` is never called directly in game code:** discrete interface states are set by the switcher;
  sprite, color and activity are not changed by hand if the switcher can configure it. Activity as part of an object's
  life cycle — pools, factories — is not covered by this rule.
- **Every switcher field carries the attribute:**
  ```csharp
  [StateSwitcher(typeof(VisibilityState))]
  [SerializeField] private UIStateSwitcher _visibilitySwitcher;
  ```
  (`Vortex.Tools.UI.Attributes`, `Vortex.Tools.UI.StateSwitcher`, assembly `Vortex.Tools.StateSwitcher`).
- The order of enum values = the order of states in the inspector. Existing values are never renumbered or reordered;
  new ones go only at the end. How a state looks is configured by the developer.
- Continuous movement, zoom, rotation, shake and transparency go through DOTween, not the switcher.

### View
- UGUI (UI Toolkit is not used). DOTween for sequences, camera and transitions.
- One action — one managed sequence; the previous one is stopped before a new one starts.
- After an action the camera, background, characters and interface return; an interruption returns everything.

### Interface layout
- Before editing scenes and prefabs read `UI_LAYOUT_RULES.md`. The reference layout is the scenes named in the project
  card (§0); the primitives are in `Assets/_Content/Prefabs/UIPrimitive/`.
  A new layout rule from the developer is added to that file in its pattern, after showing the wording.
- Layout built through Unity MCP is a draft: afterwards the developer checks it and adjusts every size and offset by
  hand, pixel to pixel with the mockup. The report says so and never presents the layout as finished.
- **No new prefab variants of primitives.** A button with a special look is an instance of a ready primitive with
  overrides: sprites, transparent background, `ColorsSwitch` in the switcher. The button primitive has no text: a label
  is an instance of a text variant of the needed size (`Text28`, `Text40`…) inside the button; the size is not changed
  by an override. A variant is the developer's decision — if it seems unavoidable, ask.
- With the 2× export scale (§0) the element size is half the sprite size (a 960×280 banner for a 480×140 area). This is
  intended and is not a finding.

### Performance
- No `Find`, `GetComponent`, LINQ, collection allocation or resource loading every frame.
- `Resources.Load` as a hidden way to get dependencies is forbidden. References come from a cache or the inspector.
- A pool is for frequently created objects; rare ones do not need one. Optimization without a measurable reason is not done.

### Naming and formatting
- Types, enums, public methods, properties and events — `PascalCase`; private fields — `_camelCase`;
  protected — `camelCase`; locals and parameters — `camelCase`.
- One main public type — one file with the same name. Generic overloads of one name (`Foo` and `Foo<T>`) live in one file.
- **Exception — `partial` by responsibility.** A large class whose parts all belong to one role but answer for
  different things (e.g. a view: drawing the data, movement, playback, pointer input) may be split
  into `partial` files so it is easy to read. The main file keeps the type's name (`Foo.cs`: Unity binds a
  `MonoBehaviour` / `ScriptableObject` to prefabs and assets through it — never rename it) and holds the serialized
  fields; the other parts are named `Foo<Responsibility>.cs` (`CharacterViewMovement.cs`). Each part gets its own
  Russian `<summary>` saying what it answers for, and the main summary lists the parts. An interface goes on the part
  that implements it. This is a way to read a big class, not a way to hide a God Class: if the parts do not share
  one role and one state, split into separate classes instead.
- **Namespace = assembly:** `<Project>.<Assembly>` — for example `<Project>.Player`, `<Project>.UI`, `<Project>.Testbed`.
- Folders follow subject categories inside an assembly (`Battle/Turns`, `BattleView/SkillPanel`), not
  `Model/View/Controller`.
- **An XML `<summary>` in Russian on every** class, interface, enum, method (including private), field, property and
  event. Short and to the point: purpose or contract, without retelling the lines.
- No comments inside a method body. No commented-out code. No TODO instead of work.
- No comments about versions, "before / after", or edit dates in code.

### Limits of changes
- Do not change game rules, public API or data format without asking.
- Do not delete or overwrite existing sprites, prefabs, scenes, settings and values without asking.
- Do not create a parallel implementation of an existing system.
- Do not touch neighboring files just to reformat them.

---

## 7. Checks

- **Checks are temporary.** Autotests are written, but no permanent suite accumulates in the project: a new
  node is checked at the end of the work on it, and the tests, harnesses, stubs and test scene live until the developer
  has looked at them and says to delete them. **The assistant never deletes check material on its own** — not after
  a successful run, not "while we are here". Once the developer says so — delete through `AssetDatabase`, everything
  related at once.
- What to check with: code in `mcp__UnityMCP__execute_code`, an EditMode test in a `*.Tests` assembly
  (`mcp__UnityMCP__run_tests`), or a test scene with a harness — whatever suits the node. The report contains the run
  numbers and the list of check files created.
- Checks of past nodes that have already been wiped are not re-created and not restored for new code.
- The view and the scenes the developer looks at with their own eyes in Play Mode. Those points are never counted as
  passed.
- A layout can be checked as a picture without Play Mode and without touching the open scene: in `execute_code` —
  `EditorSceneManager.NewPreviewScene()`, a `Camera` in it (`cam.scene = preview`, `targetTexture` at the reference
  resolution, e.g. 1920×1080), a `Canvas` ScreenSpaceCamera + `CanvasScaler` with the same resolution, an instance of the
  prefab, `Canvas.ForceUpdateCanvases()` + `LayoutRebuilder.ForceRebuildLayoutImmediate`, `cam.Render()`, `ReadPixels`,
  PNG into the scratchpad, `ClosePreviewScene`.
- Quirks of the editor under Unity MCP (important):
  - Unity **does not tick in Play Mode without focus**, and `read_console` may return empty — so do not start Play Mode
    through MCP; collect output by subscribing to `Application.logMessageReceived` inside `execute_code` and return it
    as a string. The full log is the file at `Application.consoleLogPath`.
  - **Before any check that instantiates prefabs, test `Application.isPlaying`.** If the project enters Play Mode without
    a domain reload, a subscriber left by a check (static events, input actions) survives into the next run and breaks
    it. In Play Mode — instantiate nothing, tell the developer. If something was instantiated anyway — after leaving Play
    Mode call `EditorUtility.RequestScriptReload()`.
  - The `execute_code` compiler is CodeDom (C# 6). Write `UnityEngine.Object.DestroyImmediate` with the full name.
  - `Awaitable.NextFrameAsync` waits are pumped in the editor through reflection: in
    `Awaitable._nextFrameAwaitables._awaitables` (a list of `AwaitableAndFrameIndex`) the field
    `<FrameIndex>k__BackingField` of every element is set to −1, then the private static `Awaitable.OnUpdate()` and
    `SynchronizationContext.Current.Exec()` are called. Tweens — `DOTween.ManualUpdate(step, step)` with
    `DOTween.initialized = true`. **Remember the old `DOTween.initialized` (and `defaultUpdateType`) and restore them
    in `finally`:** without a domain reload a leftover `true` freezes every animation in the game. If it is already
    broken — set `initialized = false` through reflection and call `DOTween.Init()`.
  - The Test Runner **saves unsaved editor assets** before a run — the developer's edits that were hanging in memory
    will end up on disk. Warn before `run_tests`, or stay with `execute_code`.
  - In scenes opened in the editor `Awake` / `OnEnable` are not called — view subscriptions are made explicitly
    (`Prepare` / `Show`).
  - **Do not damage the developer's scene:** open the scene you need with `OpenSceneMode.Additive`, look for objects in
    `scene.GetRootGameObjects()`, and at the end call `CloseScene(scene, true)` and make the developer's scene active
    again.
  - An asset loaded before a scene change gets unloaded — load it again after `OpenScene`.
  - **Compilation is checked only through Unity:** `refresh_unity`, then `EditorUtility.scriptCompilationFailed` and the
    list of loaded `<Project>.*` assemblies through `execute_code`. No own `csc` runs over the `.rsp` files from
    `Library/Bee` and no other compilation past Unity.
  - The MCP bridge is usually on port 6400: on "No Unity Editor instances found" call `set_active_instance` with the
    value `6400` (repeat after a domain reload); the MCP for Unity window shows the real port. An editor started with a
    compilation error hangs on the Safe Mode dialog, and the bridge does not come up.
  - A folder move that hangs with «Moving file failed» — the folder is held by an open Explorer window.
- The real catalogs are project content: for checks create temporary in-memory catalogs, never silently append to the
  assets.
- Scenes, prefabs, components and ScriptableObjects are changed through Unity MCP.
- **Code first, Unity after.** `.cs` files are written and edited with ordinary file tools (Write / Edit), without Unity
  MCP: every script edit through MCP triggers a recompile and a domain reload, and the task stretches into hours. Unity
  MCP is called once the code is finished in full: one `refresh_unity`, a compilation check, then assets, scenes, prefabs
  and checks. Between code edits the editor is not touched.
- Check compilation once, after a connected piece of work. Do not do a Player Build unless asked.

### Before finishing a task
- responsibilities are separated, no God Class and no long methods, no extra methods;
- no hardcode, no `Update` without need, no direct `SetActive` outside pools; states go through a switcher with the attribute;
- references between assemblies match §4 and the table in `ARCHITECTURE_REFERENCE.md`;
- names follow the rules, XML summaries in Russian on everything;
- the changes did not go beyond the task; everything compiles, all `<Project>.*` assemblies are loaded;
- whatever was created for checking is listed in the report; the developer deletes it, or the assistant does on the
  developer's word;
- a temporary hack added or removed by the task is reflected in `TEMP_HACKS.md` (§9);
- the node documents are updated (§8).

---

## 8. Node workflow and documents

### Node life cycle
1. **Boundary document** `ARCHITECTURE_NODE_NN_*.md`: the area of responsibility, what it does and what it does not know,
   where the data comes from, where it reports, the seams, the open questions. Questions go to the developer, with options.
2. **Spec** `TZ_*.md` — **only through the `tz-design` skill** (announce the activation in the first line; project
   maturity level — always release 1.0, fixed from this file without asking (the skill's step 0 question is skipped);
   phases: critical review → data decomposition → document). All open questions are closed before implementation. In the
   conversation the questions follow §1 (plain words, examples from the game, one list); cards and invariant tables are
   for the final document only.
3. **A prompt for the implementation chat** (at the developer's request): written right in the answer as a code block to
   copy, not as a `PROMPT_*.md` file. Contents: what to read, the hard rules from this file, care with data, the order,
   the checks, the document updates, the report. When design and implementation go in different chats, the design chat
   writes specs and prompts and reviews the result, but does not edit code: even a small fix found in review becomes
   a prompt.
4. **Implementation** by the spec, checks per §7.
5. **Documents after implementation:** the decisions from the spec move into `ARCHITECTURE_NODE_NN` (as things are now,
   without a history of edits), into the node row in `ARCHITECTURE_NODES.md` and into the tables of
   `ARCHITECTURE_REFERENCE.md`. The spec is a temporary document: it is deleted once moved, on the developer's word.
   `ARCHITECTURE_ROADMAP.md` is touched only when the change makes something in it wrong — a flow, a main class, the
   assembly map; it gets no section per node. A personal roadmap written for a developer on request is a temporary root
   file (outside git, §9), not a project document anyone maintains.

### What to write where
All documents are in Russian, in the project root, and each is created when there is something to write in it.
- `ARCHITECTURE_MODES.md` — the frame of the whole game: the host, modes and screens, shared data, saving.
- `ARCHITECTURE_NODES.md` — the node table, the order of work, the cross-cutting rules.
- `ARCHITECTURE_NODE_NN_*.md` — the boundaries and the build of a node, its **current** state, the decisions taken and why.
- `ARCHITECTURE_REFERENCE.md` — the live tables of folders, nodes, assemblies and seams (§3).
- `ARCHITECTURE_ROADMAP.md` — the entry point into the project for a developer: what the game is, the ideas the code
  rests on, the assembly map, the player's path through the code, where to look for what. Short, main classes only.
- Documents describe **how things are**, not history. Settled questions are stated, not struck through.
- The architecture documents may lag behind the code. **The code is the truth:** when a document and the code
  disagree, work from the code and tell the developer where the document is out of date.

### Code assessment
- **Code form** (sizes, duplication, metrics) — the `code-quality` skill.
- **Applied robustness** (input→output threads, re-entry, failure, interruption) — the `applied-quality` skill.
  Only the game code is assessed (`Assets/<CodeRoot>`), without `Tools` and `Testbed`; the assessment is **per node**.
  **The package multiplier is the average of the node multipliers**, not the product (the canonical value may be shown
  on one line for reference). Unfinished nodes are not penalized. The report is `APPLIED_QUALITY_<date>.md` in the root.
- **Only reachable findings.** A defect is what happens in the game with the current code, scenes and assets.
  "If an object is disabled", "if it is called twice", "if an empty string is put into the catalog" are not defects and
  cost no points. Before recording a finding, check the real scenes, assets and callers. A noticeable remark about the
  code that breaks nothing now — one line, saying honestly that it breaks nothing.
- Not findings: the localization dictionary `TextDictionary` living between Play Mode runs (intended), sprites at
  double size (§6).
- Each problem in a report is three lines: **what you will see in the game** (a concrete player step and its result),
  **why**, **how to fix**. Skill terms ("re-entry gap", "axis 2", "thread", "over-fetch") are not used; axis points stay
  only in the summary table.
- The chat answer on an assessment ends with a table: where points were taken (axis / multiplier / ceiling), how many,
  for what (the finding and `file:line`), what it cost in the final score; on a separate line — what was found but cost
  nothing, and why.
- For an independent assessment — a new chat without context; earlier reports are not shown to it.

### Skills
They live in `.claude/skills/` (working copies) and `AITools/ClaudeCodeSkills/` (sources): `tz-design`, `code-quality`,
`applied-quality`. A skill is edited in `AITools`, then copied into `.claude/skills` (without `.meta`).
`AITools/ClaudeCodeSkills/` is the source of truth; the working copies follow it. Both folders are in git.

The skills are never edited — not by the assistant, not on the developer's request, not as "a small fix":
the assessment skills must stay exactly as received, or the scores become wrong. The assistant does not even ask
for permission to edit them. New versions come only from the developer, who replaces the files in
AITools/ClaudeCodeSkills/; the assistant only copies them unchanged into .claude/skills/ (without .meta)
when the developer asks.

---

## 9. Miscellaneous

- In git from the project root: `CLAUDE.md`, `AGENTS.md`, `README.md`, `ARCHITECTURE_*.md`, `UI_LAYOUT_RULES.md`,
  `TEMP_HACKS.md`, `AITools/` and `.claude/skills/`. All other root `.md` files (reports, specs, plans, personal notes) and the rest of `.claude/` are
  outside git: editing and deleting them is irreversible. If `.gitignore` does not say so yet, offer the developer to
  add these lines:
  ```gitignore
  /*.md
  !/CLAUDE.md
  !/AGENTS.md
  !/README.md
  !/ARCHITECTURE_*.md
  !/UI_LAYOUT_RULES.md
  !/TEMP_HACKS.md
  /.claude/*
  !/.claude/skills/
  ```
  A new shared root document is added to the exceptions only with the developer's agreement.
- `AGENTS.md` (in git) is the entry for other AI assistants (DeepSeek Harness, Codex, Cursor): a Russian header that
  sends them to read `CLAUDE.md` in full before the first edit. It holds no copy of the rules: rules are written only
  into `CLAUDE.md`.
- `TEMP_HACKS.md` — the list of temporary hacks to remove before release; created with the first hack. A new hack gets a
  row; a row is removed only after the hack is gone from the project.

---

## 10. Game decisions and content

Empty for now. The developer's decisions about this game go here: what a mechanic always does or never does, how a
typical piece of content is assembled step by step, how to read the game designer's documents. Only decisions the
developer has actually taken; nothing is carried over from other projects.
