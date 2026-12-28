<p align="center">
  <img alt="GitHub Release" src="https://img.shields.io/github/v/release/AleFeng/unity-ale-anim-simulator?color=blue">
  <img alt="GitHub Downloads (all assets, all releases)" src="https://img.shields.io/github/downloads/AleFeng/unity-ale-anim-simulator/total?color=green">
  <img alt="Unity Version" src="https://img.shields.io/badge/Unity-2022.3%2B-black?logo=unity">
  <img alt="Unity Version" src="https://img.shields.io/badge/Unity-6000.3%2B-black?logo=unity">
  <img alt="GitHub Repo License" src="https://img.shields.io/badge/license-MIT-blueviolet">
  <img alt="GitHub Repo Issues" src="https://img.shields.io/github/issues/AleFeng/unity-ale-anim-simulator?color=yellow">
</p>

<p align="center">
  🌍
  <a href="./README.md">中文</a> |
  English |
  <a href="./README_JA.md">日本語</a>
</p>

<p align="center">
  📥
  <a href="#-installation">Installation</a> |
  <a href="#-quick-start">Quick start</a> |
  <a href="Packages/com.ale.animsimulatorsystem/README_EN.md">Full docs</a>
</p>

# Ale Anim Simulator System
Ale Anim Simulator System is a **2D animation simulator plugin** for `Unity`. It turns animation assets that artists made in **Spine / Live2D**, or Unity's own `AnimationClip`s, into interactive content you can play with the cursor by **clicking / dragging / rotating / pressing**.
A single `AnimSimulatorConfig` asset holds **the asset paths of backgrounds and actors, the UI prefabs of the action list / skin list / progress bars, the level progress bars and the action progress bars**. On the actor prefab, `AnimActionPlayer` components place "interaction points" around the body, each carrying a set of anim actions. Levels act as the **unlock condition** of actions and skins, progress values act as the **playback condition** of actions, and together with groupable custom outfits they form a complete nurturing / interaction loop.
Built for **game designers**: everything is configured in the Inspector and in ScriptableObjects, with no code. Animations and skins are always referred to by **string name**, and **all three backends use the same naming rules**, so one action / skin group configuration works for Spine, Live2D and Unity's own animation alike.

![alt text](Packages/com.ale.animsimulatorsystem/Docs~/image-51.webp)

## 📜 Contents
- [Ale Anim Simulator System](#ale-anim-simulator-system)
  - [📜 Contents](#-contents)
  - [Overview](#overview)
    - [Features](#features)
    - [Three animation backends](#three-animation-backends)
  - [💻 Requirements](#-requirements)
    - [Required: Ale Toolkit](#required-ale-toolkit)
    - [Other](#other)
  - [📦 Installation](#-installation)
    - [Using UPM (recommended)](#using-upm-recommended)
    - [Install the animation backend runtimes](#install-the-animation-backend-runtimes)
    - [Import the demo Sample (optional)](#import-the-demo-sample-optional)
    - [Other ways](#other-ways)
  - [🚀 Quick start](#-quick-start)
    - [1. Enable an animation backend](#1-enable-an-animation-backend)
    - [2. Create the config asset](#2-create-the-config-asset)
    - [3. Make an actor prefab](#3-make-an-actor-prefab)
    - [4. Place anim action players](#4-place-anim-action-players)
    - [5. Set up the scene and try it](#5-set-up-the-scene-and-try-it)
    - [6. Runtime API](#6-runtime-api)
  - [🖥️ Welcome window](#️-welcome-window)
  - [🧩 Scripting defines](#-scripting-defines)
  - [📖 Full documentation](#-full-documentation)
  - [📁 Directory structure](#-directory-structure)
  - [📄 License](#-license)

## Overview
Spine and Live2D only **play** the animation. An interaction such as "the player touches the character's head, and the head animation follows the movement of the hand" has to be built yourself, all the way from input, raycasts, tracks and blend weights to the UI. This plugin packs that whole chain into something you configure:

1. **Place points, write no code** —— an `AnimActionPlayer` with a `SphereCollider` is one interaction point on the character. Put it on the head for head patting, put it on the hem for lifting the skirt. One point carries a set of actions, and the list unfolds when the player hovers over it.
2. **The animation follows your hand** —— the Drag / Rotate / Press operations convert cursor displacement, angle and press duration into **animation playback progress**, instead of triggering a clip and letting it run to the end. Stop your hand and the animation stops; move back and it runs in reverse.
3. **Multiple tracks layered** —— breathing, blinking, idle loops and the action the player is performing can all play at once. A track with a larger `EAnimTrack` enum value overrides a smaller one, so operation feedback always wins over the basic loops; how strongly it covers them is set by the **track blend weight** (0~1).
4. **A ready-made nurturing loop** —— level progress bars (experience → level → unlock) and action progress bars (accumulate → trigger → consume) each come with runtime logic and UI, and unlock conditions are set up with a visual condition system.
5. **One configuration for three backends** —— animation names and skin names follow the same naming rules, so switching backend only means swapping the animation controller component on the actor prefab.

### Features
| Feature | Description |
| --- | --- |
| Three backends side by side | **Spine, Live2D and Unity's own animation can be enabled in the same project at once**; which one is used is decided by whether the actor prefab carries a `SpineAnimator`, a `Live2DAnimator` or a `UnityAnimator`. Everything backend-independent (state machine, track playback stack, timing, skin roster, fades) lives in the abstract base class `AnimatorBase`, and the upper layers `AnimActor` / `AnimActionPlayer` are unaware of the concrete backend. |
| Four cursor operations | **Click / Drag / Rotate / Press**. The last three convert cursor displacement, angle and press duration into animation playback progress (interaction range, direction, damping, rotation angle range and press rise/fall speed are configurable). Drags can also settle (since 2.16.0): past a threshold they complete by themselves, otherwise they spring back. |
| Operation tip animation | When an action is pressed, a finger tip matching its operation type plays **once** (since 2.7.0), and **its direction follows the configuration the action already has** —— the drag arrow is angled by `Action Direction`, and rotation picks clockwise or anticlockwise from `Is Anti Clockwise`. Playback driven by a progress bar shows no tip. |
| UI display settings | An eye button at the bottom right of the screen opens per-item visibility switches and opacity for **UI / interaction points / operation tips** (since 2.8.0), saved in `PlayerPrefs`. With the UI turned off, **clicking anywhere on the screen brings it back**, and that click is not passed on to the actor. |
| Three kinds of action player | `Operate` (hover unfolds the list, the player scrolls and picks one) / `Random` (**only fades in the click tip; a click draws one at random by weight**) / `ProgressBar` (does not accept clicks, driven by a progress bar). |
| Multiple tracks and blend weight | Track number = `main track × 10 + sub-track`; **a track with a larger `EAnimTrack` enum value overrides a smaller one**; `Anim Track Blend Weight` (0~1, default 1.0) sets how strongly it covers. On Spine it goes to `TrackEntry.Alpha`, on Live2D to `CubismMotionController.SetLayerWeight`, on Unity to `SetInputWeight` of the layer mixer input. |
| Level progress bars | Experience → level, with the level as the unlock condition of actions and skins. The experience curve can be configured per **level range** with `Linear` / `Exponent` growth. |
| Action progress bars | When the accumulated value reaches the threshold it **consumes progress and triggers an action**. Play type `Auto` / `Manual`, selection type `Select` / `Order` / `Random`, plus a play count limit per action and a total limit per progress bar. |
| Unlock condition system | Built on the toolkit's `Ale.Condition`: two levels of AND / OR, each group and entry can be negated, edited inline in the Inspector. It ships with the "level progress bar - level" and "progress bar - progress value" evaluators; to hook up your own game system you only write a class marked `[ConditionEvaluator]`, without touching this plugin. **Unlocking is live**: the list is re-evaluated as soon as a progress bar reading changes. |
| Groupable outfits | Skins are configured in groups (tops / trousers / hair / eyes / accessories…), each group with a maximum selection count, whether one is required, and a default. Spine merges skins from the skeleton into a combined skin (**they stack**), Live2D maps part IDs, Unity uses show/hide groups of objects, and **the skin naming rules are the same**; skin name fields automatically offer a dropdown of what the actor has. |
| Virtual-scrolling UI | The action list and the skin list are built on the toolkit's virtual scrolling (object pool + only the visible area is rendered). The focused entry is **strictly centered**, and entry spacing is tuned with the `Row Pitch Scale` multiplier, without changing the cell prefab height. |
| Optionally localized display names | Action names / skin names / progress bar names are all `TextValue`: **the plain-text entry is always there**, the Unity Localization entry is an addition and falls back automatically when it cannot be read. Turning `ATK_LOCALIZATION` off no longer loses display names. |
| Built-in save data | `SaveData()` / `LoadData()` export and read back, in one call, levels, progress, how many times actions have been played and what every actor is wearing. The data can be serialized directly with `JsonUtility`; where and when to save it is up to you. |
| Animation transitions | On all three backends the pose blends smoothly when the animation changes. On the Unity backend the transition length is set by `Unity Fade Duration` (default 0.2 s); clips that swap sprites, toggle objects or flip switch immediately. |
| UI does not click through | When a popup or button covers the actor, clicks and drags belong to the UI: the actor does not react and the action list does not unfold. For UI not made with UGUI, set `IsUiCapturingInput`. |
| Current actor is public | `AnimSimulatorManager.Instance.AnimActorCurrent` (read-only) gives you the actor the manager has loaded, without searching child objects. |
| Robot demo | An original little robot that uses only Unity's own animation, with all four operations, outfits, progress bars and automatic dancing, so you can try everything without installing Spine or Cubism. |
| Zero third-party runtime dependencies | Since 2.1.0 it no longer depends on DOTween; fades / start delay / one-shot completion / random loop interval all use `ToolkitTween`. There is no runtime dependency other than Ale Toolkit. |
| Welcome window wizard | One-click backend define switches that **check in real time whether the runtime is installed**, plus shortcuts to create the config asset and open the docs; the interface language and the `ATK_*` global defines are configured in the Ale Toolkit Welcome window, which this window links to. |

### Three animation backends
| Backend | Component | Required runtime | Installation | What differs on this backend |
| --- | --- | --- | --- | --- |
| **Spine** | `SpineAnimator` | `com.esotericsoftware.spine.spine-unity` (+ `spine-csharp`) | git URL, installed through Package Manager | Animations are **looked up by name directly in the skeleton data**, no lookup table needed; unlimited tracks; skins are first-class citizens of the skeleton data, selectable from a dropdown and stackable; progress control is supported natively (reads and writes `TrackEntry.TrackTime` directly). |
| **Live2D** | `Live2DAnimator` | Cubism SDK for Unity (≥ Cubism 5 SDK R1 beta2) | **Not a UPM package**: download the `.unitypackage` from the [official site](https://www.live2d.com/en/sdk/download/unity/) and import it into `Assets/Live2D/Cubism/` | Motions must be **registered in a lookup table** (Cubism has no API to find a motion by name); tracks must be mapped to Cubism **layers**; a "skin" is a configured part ID mapping; progress control and reverse playback go through a **per-frame sampling path**. |
| **Unity's own animation** | `UnityAnimator` | None | **Built into the engine**, nothing to install | Builds its own animation graph with Playables, **no AnimatorController needed**; clips must be **registered in a lookup table**; tracks are compressed automatically into layer mixer input indices, no manual mapping; a "skin" is a show/hide group of objects + optional material / texture override; progress control and reverse playback are supported natively. Suits 2D sprite / frame-by-frame animation, 3D models and UGUI. |

> **Why Live2D cannot come through UPM**: it is distributed officially as a `.unitypackage` that contains the proprietary Cubism Core native library; the open-source `Live2D/CubismUnityComponents` repository has neither a `package.json` nor the Core. So it cannot be listed in `dependencies` of `package.json` and can only be imported manually. Fortunately the Cubism 5 SDK ships the `Live2D.Cubism` assembly definition, which this plugin references automatically once it is imported.

> For the complete setup steps of the three backends (including the extra settings under URP), see the "Animation backends" chapter of the [full documentation](#-full-documentation).

## 💻 Requirements
- `Unity 2022.3` or newer (the minimum declared in `package.json`; this repository is developed and maintained on `Unity 6000.3`).
- **At least one animation backend** must be enabled to play animations. With none enabled the plugin still compiles, but actor animations cannot play —— the editor tells you so when it loads.
  - The least effort is `ASS_UNITY_ANIM` (Unity's own animation): built into the engine, tick it and it works, with no runtime to install.
- Cursor operation input (click / drag / rotate / press) depends on `com.unity.inputsystem` and the `ATK_INPUT_SYSTEM` define.

### Required: Ale Toolkit
This plugin is built on **[Ale Toolkit](https://github.com/AleFeng/unity-ale-toolkit)** (`com.ale.toolkit`, **≥ 2.9.0**). It uses these low-level capabilities:

| Toolkit capability | What the plugin uses it for |
|---|---|
| `ToolkitMonoSingleton<T>` | Singleton base class of `AnimSimulatorManager` |
| `ToolkitAssets` (load by address) | Loading, instantiating and releasing actor / background assets |
| `ToolkitInputBinder` | Input bindings for cursor movement / left button / right button |
| `ToolkitTween` | All timing: fades, start delay, one-shot completion, random loop interval |
| `UIUtility.WorldPosToUILocalPos` | Positioning the action list over the actor's world coordinates |
| `UiwFocusOrderList<,>` / `UiwVirtualOrderList<,>` | Virtual scrolling, focus selection and row pitch of the action list and the skin list |
| `TextValue` | Display text of action names / skin names / progress bar names (plain text + optional localized entry) |
| `Ale.Condition` (Condition System) | Unlock conditions of anim actions: two levels of AND/OR/NOT, inline editor, extensible evaluators |
| `LocalizedFontEvent` | Switching fonts of the Demo prefabs with the language |
| `DefineUtils` / `ToolkitEditorL10n` | Define switches and the three interface languages of this plugin's Welcome window |

The toolkit is distributed by git URL / local path (it is not on the UPM registry), so it is not listed in `dependencies` of `package.json` and you have to install it yourself.

> **The minimum version is 2.9.0**:
> - **2.9.0** added `SetSpeed` to tween handles; `AnimatorBase.PlaybackRate` relies on it to make timing and fades follow the rate. Below this version it does not compile.
> - **1.7.3** added the generic float tween `To()` to `ToolkitTween`, which this plugin uses to tween Spine's `Skeleton.A` and Live2D's `CubismRenderController.Opacity` —— neither target is a `UnityEngine.Object`, so neither fits any of the toolkit's earlier fixed channels.
> - **1.7.5** **decoupled row pitch from cell height** in the ordered virtual list (new `rowPitchScale` multiplier) and moved the cell pivot from the top to the center. The latter fixes a display problem in the action list: when the focus scale curve enlarged the focused entry, a top pivot made it grow only downward, leaving its visual center `(scale − 1) × row pitch / 2` below the focus line. Below this version the plugin still compiles and runs, but the spacing of action list entries cannot be adjusted and the focused entry is off the center line.
> - **1.7.7** added `reverseContentOrder` (reverse layout) and `reverseScrollDirection` (reverse wheel) to the ordered virtual list. Since 2.3.1 the reversed display of the action list is handled by the former —— before that this plugin did it by flipping the data array, so "the Nth item" meant opposite things in the data layer and in the configuration. Below this version the plugin still compiles and runs, but the action list is shown in the configured order.
> - **1.7.8** makes "a focus list always comes to rest aligned on an item" hold: added `snapAfterDrag` (snap after dragging, on by default), and changed the wheel from "a fixed pixel step by `Scroll Sensitivity`" to **whole-item steps** (`wheelRowsPerNotch`, one item per notch by default). Resting between two items leaves no clear selection, and the focus scale curve leaves both of them half enlarged; and the wheel's pixel step was data duplicating the row pitch that had to be kept in sync by hand —— the row pitch is computed from cell height × multiplier, and whenever the two differ the list is bound to stop halfway. Below this version the plugin still compiles and runs, but the list stays wherever you let go, and you have to set `Scroll Sensitivity` equal to the row pitch yourself.

> **A note on `ToolkitMonoSingleton`**: its `Instance` **is not created automatically**. An `AnimSimulatorManager` component must already exist in the scene before `AnimActionPlayer` and others can register with it; otherwise you get a clear warning instead of silent failure.

### Other
The plugin also depends on **TextMeshPro** (the level number of progress bars and the three display name texts use `TMP_Text`; in Unity 6 it is part of `com.unity.ugui`).

> **Since 2.1.0 it no longer depends on DOTween**. It used to be a hard dependency whose absence made fades, one-shot completion, random loop intervals and start delays **fail silently** (so the actor never appeared); all of them now use `ToolkitTween`, and the plugin has zero third-party runtime dependencies.

## 📦 Installation

> ⚠️ **This plugin depends on the shared base package [`com.ale.toolkit`](https://github.com/AleFeng/unity-ale-toolkit). Install it first, then this plugin.** Unity Package Manager does not support git URLs in `dependencies` of `package.json`, so it cannot be fetched automatically, and **the order cannot be swapped**. Install the toolkit first, the same way as below: `https://github.com/AleFeng/unity-ale-toolkit.git?path=/Packages/com.ale.toolkit`. If it is missing or installed afterwards you get compile errors such as `Ale.Toolkit.*` not found —— just add the toolkit and wait for recompilation; there is no need to reinstall this plugin.

### Using UPM (recommended)
`Window > Package Manager` → the `+` at the top left → `Install package from git URL...` → paste:

```
https://github.com/AleFeng/unity-ale-anim-simulator.git?path=/Packages/com.ale.animsimulatorsystem
```

This installs the latest commit of `main`. **To pin a version, add `#<tag>` at the very end of the whole URL** (it must come after `?path=`):

```
https://github.com/AleFeng/unity-ale-anim-simulator.git?path=/Packages/com.ale.animsimulatorsystem#2.17.1
```

For the available tags see [Releases](https://github.com/AleFeng/unity-ale-anim-simulator/releases).

### Install the animation backend runtimes
After installing the plugin itself you also need the runtime of an animation backend, otherwise actor animations cannot play. The three backends **can be enabled at the same time**; once installed, tick the corresponding define in the [Welcome window](#️-welcome-window).

**Unity's own animation**: nothing to install, it is built into the engine; just tick `ASS_UNITY_ANIM`. Only the two backends below need a runtime.

**Spine** (add all three packages through `Add package from git URL...`; `#4.2` is the branch, adjust it to the Spine version your project uses):

| Package | git URL |
|---|---|
| `com.esotericsoftware.spine.spine-csharp` | `https://github.com/EsotericSoftware/spine-runtimes.git?path=spine-csharp/src#4.2` |
| `com.esotericsoftware.spine.spine-unity` | `https://github.com/EsotericSoftware/spine-runtimes.git?path=spine-unity/Assets/Spine#4.2` |
| `com.esotericsoftware.spine.urp-shaders` | `https://github.com/EsotericSoftware/spine-runtimes.git?path=spine-unity/Modules/com.esotericsoftware.spine.urp-shaders#4.2` |

`spine-unity` depends on `spine-csharp`, so install both; **URP projects also need `urp-shaders`**, otherwise Spine materials do not show under URP.

**Live2D**: download Cubism SDK for Unity from the [official download page](https://www.live2d.com/en/sdk/download/unity/) (**choose by Unity version: 5-r.5 for 6000.0 and above, 5-r.4.1 for 2022.3**; 5-r.5 does not compile on 2022.3), import the `.unitypackage` into `Assets/Live2D/Cubism/`, and when the import finishes **close and reopen the project** (required by the official instructions).

> ⚠️ **With 5-r.5, URP projects also have three required settings; none may be left out and none raises an error**: the Renderer List of the render pipeline asset must contain `CubismURPRenderer.asset` **set as Default** (otherwise the model is not shown at all); **HDR Precision must be set to 64 Bits** (the 32-bit color format has no alpha channel, which turns **the whole screen black** except the model); and anything that must be drawn **behind** the model (backgrounds and so on) must go through the **opaque queue** (Cubism's draw pass runs before the regular transparent queue, so otherwise it covers the model). For the causes and troubleshooting of all three, see "Three required settings for URP projects" in the [full documentation](#-full-documentation).

### Import the demo Sample (optional)
After installing, select this package in Package Manager → `Samples` → import **Anim Simulator System Demo** (the config asset `AnimSimulatorConfig` + manager prefab + localization tables + UI sample scenes), open a sample scene and press Play. A brand new project also needs Addressables / Input System / Localization installed, URP, `ATK_ADDRESSABLE` and `ATK_INPUT_SYSTEM` enabled, the TMP essential resources imported and the sample registered in Addressables; the checklist is in ["Sample scenes" in the full documentation](Packages/com.ale.animsimulatorsystem/README_EN.md#sample-scenes).
- `AnimSimulatorSystemDemo_Unity.unity`: **the quickest to get going**. Uses only Unity's own animation, no Spine or Cubism to install; just enable `ASS_UNITY_ANIM`.
- `AnimSimulatorSystemDemo_Spine.unity`: needs the Spine runtime (including `urp-shaders` in URP projects) and `ASS_SPINE`.
- `AnimSimulatorSystemDemo_Live2D.unity`: needs the Live2D Cubism SDK and `ASS_LIVE2D`; URP projects also need the three required settings above.

Where it is imported to: `Assets/Samples/Anim Simulator System/<version>/Anim Simulator System Demo/`.

> A Sample is **copied** into `Assets`, so it belongs to your project: change it as you like, package upgrades will not overwrite it. The package itself, on the other hand, lives in `Packages/com.ale.animsimulatorsystem/`; do not put game assets in there.

### Other ways
You can also download the repository and copy the whole `Packages/com.ale.animsimulatorsystem` folder into your project's **`Packages/` directory** (not `Assets/`) —— Unity recognizes it as a local package automatically.

After a successful installation the menu bar shows **`Tools → Ale Toolkit → Anim Simulator System`**, and the **Welcome window** also pops up the first time in each Unity session.

## 🚀 Quick start
Below is the shortest path to using it; **for complete configuration notes and troubleshooting see the [full documentation](#-full-documentation)**. If you just want to see the finished thing, import the Demo as above and open a sample scene.

### 1. Enable an animation backend
Open the Welcome window (`Tools > Ale Toolkit > Anim Simulator System > Welcome`), tick `ASS_SPINE`, `ASS_LIVE2D` or `ASS_UNITY_ANIM` in the "Plugin Support (Defines)" section, and wait for Unity to recompile. The first two show whether the runtime is installed, and ticking one that is not detected asks for confirmation first; `ASS_UNITY_ANIM` is built into the engine and has no installation status.

### 2. Create the config asset
```
Right-click in the Project panel > Create > Ale > AnimSimulator System > AnimSimulator Config
```
(Or click "Create Config" in the Welcome window; you can also copy the Demo's `Config/AnimSimulatorConfig` and edit the copy.)

After creating it, first change the two asset folder paths to those of your project —— **only prefabs placed in these two folders can be loaded**. Enter the prefix of the Addressable address, ending with `/`; the folders must be registered in Addressables first, and if you did not change the address when registering, the prefix is the folder path starting with `Assets`:

- `ActorAddressableFolder`: actors, for example `Assets/ProductAssets/AnimSimulator/Actors/`
- `BackgroundAddressableFolder`: backgrounds, for example `Assets/ProductAssets/AnimSimulator/Backgrounds/`

### 3. Make an actor prefab
Import the animation assets into Unity following the official Spine / Live2D workflow and turn them into a prefab (with Unity's own animation, an object with an `Animator` and a few `AnimationClip`s is enough), then:

- Add **`SpineAnimator`**, **`Live2DAnimator`** or **`UnityAnimator`** to the model object and set up its state data list (state name → the set of animations that state plays). Live2D and Unity also need the lookup table filled in.
- Add **`AnimActor`** to the **root object** of the prefab and drag the animation controller above into its `Animator` field (it is usually found automatically).
- Put the prefab into the actor folder configured in step 2.

### 4. Place anim action players
Drag the `AnimActionPlayer` prefab (in the Demo's `Assets/UI/AnimActionPlayer/`) into the actor prefab, move it to where you want the interaction, and tune the interaction range with the `Radius` of its `SphereCollider`. Then set up three things:

- Choose `Operate` (hover unfolds the action list) or `Random` (a click plays one at random) for `Anim Action Player Type`.
- Click `+` in `Anim Actions` to add an action, and fill in `Action Name` (the identifier used inside the configuration) and `Ui Display Action Name` (the name the player sees).
- Choose `Action Operation Type` (`Click` / `Drag` / `Rotate` / `Press`), and enter in `Anim Name` **the name given when the animation was made** (for example `dress-up`) —— all three backends use the same naming rules.

### 5. Set up the scene and try it
Create a GameObject in the scene, add the `AnimSimulatorManager` component, drag the config asset into the `Anim Simulator Config` field, then wire up `Ui Canvas`, `Ui Canvas Group` and the three UI root nodes (action list / skin group list / progress bar view). Leaving `Player Camera` empty uses the main camera. The easiest way is to use the preconfigured `AnimSimulatorManagerBase` prefab from the Demo.

To check the configuration right away, tick `Auto Start Test`, enter in `Test Actor Name` the path of the actor prefab relative to the actor folder (for example `Actor_Test_1/Actor_Test_1`; clear `Test Actor Reference` first if it is filled in, as it is in the Demo prefab, because it takes priority) and press Play: the simulator starts automatically and loads that actor. This also works in a build, so remember to untick it for real use.

### 6. Runtime API
In real use your own game code drives it. `Instance` **is not created automatically**; an `AnimSimulatorManager` must already exist in the scene.

```csharp
using Ale.AnimSimulatorSystem;

// Start: load the actor (optionally with a background, separated by |) and fade in the UI and the actor
// Names are paths relative to the respective asset folder, without the .prefab extension
AnimSimulatorManager.Instance.StartAnimSimulatorWithParam(
    "Actor_Test_1/Actor_Test_1|Backgrounds_Forest_1/Backgrounds_Forest_1");

// Change progress: positive adds, negative subtracts. Level progress bars level up by the experience curve and trigger unlocks
AnimSimulatorManager.Instance.ModifyProgressBars("动作进度-心情", 10f);   // 动作进度-心情: the demo's "Mood" action progress bar

// Read progress: the level of a level bar, the current progress value of any bar
AnimSimulatorManager.Instance.TryGetLevel("熟练度-打量", out int level);   // 熟练度-打量: the demo's "Look proficiency" level bar
AnimSimulatorManager.Instance.TryGetProgressValue("动作进度-心情", out float value);

// Stop: fade out the UI and the actor; loaded actors and backgrounds are unloaded by default (pass false to keep them)
AnimSimulatorManager.Instance.StopAnimSimulator();
```

> The progress bar names in the example come from the Demo's `AnimSimulatorConfig`; replace them with the names you configured. **A name that cannot be found is always reported as failure** (it never silently counts as success), and a typo raises a clear warning.

## 🖥️ Welcome window
The plugin's single entry panel, gathering the backend define switches and a few shortcuts. It pops up once the first time in each Unity session (you can turn off "Auto-show on startup" in the footer), and can also be opened by hand at any time:

```
Tools > Ale Toolkit > Anim Simulator System > Welcome
```

From top to bottom below the header: the **"Open Ale Toolkit Settings" link**, **Quick Actions** (Create Config / View Manual, the latter opening the Chinese, English or Japanese version by interface language), **Demo Sample** ([Register sample in Addressables], shown only when `ATK_ADDRESSABLE` is enabled and Addressables is installed), **Plugin Support (Defines)** (one-click switches for `ASS_SPINE` / `ASS_LIVE2D` / `ASS_UNITY_ANIM`, the first two checking live whether the runtime is installed), and **Auto-show on startup**.

> **The interface language and the optional-dependency `ATK_*` defines are project-wide settings, configured in the Ale Toolkit Welcome window (`Tools > Ale Toolkit > Welcome`).** A button at the top of this window takes you there. Switching the language only affects editor interface text and has nothing to do with localization of runtime content.

## 🧩 Scripting defines
All of the defines below are **manual project-wide switches** (written to `Player Settings > Scripting Define Symbols`, read and written for you by the two Welcome windows). The `versionDefines` of the plugin asmdef have been emptied —— having automatic detection alongside manual switches led to "installing a package forces the define on and the switch cannot turn it off", so only the manual switches decide.

| Define | Managed by | Required runtime | Effect when not enabled |
|---|---|---|---|
| `ATK_LOCALIZATION` | Ale Toolkit Welcome window<br/>(`Tools > Ale Toolkit > Welcome`) | `com.unity.localization` | `TextValue` has only the plain-text entry; localized entries are not compiled |
| `ATK_TMP` | Same | Built into `com.unity.ugui` | The toolkit's localized font components are not compiled |
| `ATK_INPUT_SYSTEM` | Same | `com.unity.inputsystem` | Cursor operation input (click / drag / rotate / press) is unavailable |
| `ATK_ADDRESSABLE` | Same | `com.unity.addressables` | Actors / backgrounds cannot be loaded asynchronously by address (falls back to `Resources` with a warning) |
| `ASS_SPINE` | This plugin's Welcome window<br/>(`Tools > Ale Toolkit > Anim Simulator System > Welcome`) | `com.esotericsoftware.spine.spine-unity` | `SpineAnimator` is not compiled; Spine animation playback and outfits are unavailable |
| `ASS_LIVE2D` | Same | Cubism SDK for Unity | `Live2DAnimator` is not compiled; Live2D motion playback and outfits are unavailable |
| `ASS_UNITY_ANIM` | Same | None (built into the engine) | `UnityAnimator` is not compiled; playback and outfits with Unity's own animation are unavailable |

`ASS_` is this plugin's own prefix (= AnimSimulatorSystem). **The three backend defines can be enabled at the same time** and do not exclude each other. After switching a define, wait for Unity to recompile for it to take effect.

> **Since 2.2.0, turning `ATK_LOCALIZATION` off no longer loses display names.** Action / skin / progress bar names used to be "a field of the same name whose type switched between `LocalizedString` and `string` by define", so switching the define lost data; they are now all `TextValue` —— the plain-text entry is **always there**, and the localized entry is an addition. Turning the define off only stops the localization table lookup; the plain text still shows.
>
> The other direction still needs care: **an asset saved while the define is off loses its localized entry** (the field is not serialized then). This holds for every define-gated field, the three backend defines (`ASS_SPINE` / `ASS_LIVE2D` / `ASS_UNITY_ANIM`) included —— saving an actor prefab with the define off drops that backend's configuration.

> In projects upgraded from 2.0.0, note that `ASS_SPINE` used to be called `HAS_SPINE`. This plugin **does not** rewrite Player Settings automatically (that would fight with plugins that define `HAS_SPINE` and make the editor recompile over and over); tick `ASS_SPINE` yourself in the Welcome window.

## 📖 Full documentation
This README is for an overview and a quick start. For the **complete manual** —— setup steps of the three backends, the meaning of every configuration field, making and troubleshooting the UI prefabs, runtime self-check snippets and so on —— see the documentation inside the plugin:

👉 **[Packages/com.ale.animsimulatorsystem/README_EN.md](Packages/com.ale.animsimulatorsystem/README_EN.md)**

Main chapters:

- [Getting started](Packages/com.ale.animsimulatorsystem/README_EN.md#getting-started) — from the sample scene to your first interactive actor
- [Animation backends](Packages/com.ale.animsimulatorsystem/README_EN.md#animation-backends) — [Spine setup](Packages/com.ale.animsimulatorsystem/README_EN.md#spine-setup) / [Live2D setup](Packages/com.ale.animsimulatorsystem/README_EN.md#live2d-setup) / [Unity Animator setup](Packages/com.ale.animsimulatorsystem/README_EN.md#unity-animator-setup): runtime installation, actor prefabs, states and animations, skins, and each one's usage constraints
- [System configuration](Packages/com.ale.animsimulatorsystem/README_EN.md#system-configuration) — asset paths of `AnimSimulatorConfig`, replacing the UI style of the action list / skin list / progress bars
- [Using the Anim Simulator](Packages/com.ale.animsimulatorsystem/README_EN.md#using-the-anim-simulator) — actor prefabs, skin groups, anim action players, the full table of action fields, unlock conditions
- [Tracks and blend weight](Packages/com.ale.animsimulatorsystem/README_EN.md#tracks-and-blend-weight) — the override priority rules, and where they land and what their limits are on the three backends
- [Anim action list UI: building and troubleshooting](Packages/com.ale.animsimulatorsystem/README_EN.md#anim-action-list-ui-building-and-troubleshooting) — prefab structure, 6 configuration points, troubleshooting table, runtime self-check snippet

Others:

- [Art asset specification](Packages/com.ale.animsimulatorsystem/Docs~/ArtAssets/AnimSimulatorSystemArtAssets.md) (Chinese) — format, size and layout requirements for backgrounds / portraits / characters / effects / audio / icons
- [Changelog](Packages/com.ale.animsimulatorsystem/CHANGELOG.md) (Chinese) — version changes, breaking changes and upgrade notes

## 📁 Directory structure
```
Packages/com.ale.animsimulatorsystem/     ← package root
├── package.json  CHANGELOG.md  README.md   ← full manual (also README_EN.md / README_JA.md)
├── Runtime/
│   ├── AnimSimulatorManager.cs   main flow and child component management (singleton), progress bar access, condition broadcast
│   ├── AnimSimulatorSaveData.cs  data of the built-in save
│   ├── AnimSimLog.cs             unified logging
│   ├── Animator/                 AnimActor / AnimActionPlayer / AnimatorBase / AnimData
│   │                             + SpineAnimator / Live2DAnimator / UnityAnimator / AnimTrackOrdinal
│   ├── Attributes/               attribute that marks the skin name dropdown
│   ├── Condition/                unlock condition evaluators (level progress bar - level / progress bar - progress value)
│   ├── Config/                   AnimSimulatorConfig (ScriptableObject)
│   └── UI/                       AnimActionList (action list) / AnimActorSkinList (skin list)
│                                 / ProgressBar (level bar + action bar) / DisplayConfig (display settings panel)
│                                 / AnimLocale (language change broadcast)
├── Editor/
│   ├── AnimSimulatorWelcomeWindow.cs   Welcome window
│   ├── AnimSimulatorDefines*.cs        ASS_ define switches and runtime installation detection
│   ├── AnimSkinNameDrawer.cs           skin name dropdown drawer
│   ├── Addressables/                   registers the demo sample in Addressables
│   └── L10n/                           three interface languages of the Welcome window
├── Tests/              PlayMode tests
├── Docs~/              documentation images, and ArtAssets/ art asset specification
└── Samples~/Demo/      demo Sample (config asset + manager prefab + localization tables + UI sample scenes)
```

## 📄 License
This project is open source under the [MIT License](LICENSE) and free to use in commercial and non-commercial projects.
