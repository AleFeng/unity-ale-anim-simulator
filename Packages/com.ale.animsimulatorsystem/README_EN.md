# AnimSimulatorSystem - User manual

[简体中文](README.md) · [English](README_EN.md) · [日本語](README_JA.md)

- Back to the [overview](../../README_EN.md)

# 📜Contents

- [AnimSimulatorSystem - User manual](#animsimulatorsystem---user-manual)
- [📜Contents](#contents)
- [Official tutorials](#official-tutorials)
- [Sample scenes](#sample-scenes)
- [Asset layout for a real project](#asset-layout-for-a-real-project)
- [Getting started](#getting-started)
- [Importing resources](#importing-resources)
- [Animation backends](#animation-backends)
  - [Enabling a backend](#enabling-a-backend)
  - [Spine setup](#spine-setup)
    - [1. Install the runtime](#1-install-the-runtime)
    - [2. Spine actor prefab](#2-spine-actor-prefab)
    - [3. States and animations](#3-states-and-animations)
    - [4. Spine skins](#4-spine-skins)
    - [5. Other](#5-other)
  - [Live2D setup](#live2d-setup)
    - [1. Import the SDK](#1-import-the-sdk)
    - [2. Live2D actor prefab](#2-live2d-actor-prefab)
    - [3. Motion lookup table (required)](#3-motion-lookup-table-required)
    - [4. Track → layer mapping](#4-track--layer-mapping)
    - [5. Live2D skins](#5-live2d-skins)
    - [6. Fades and layer weight](#6-fades-and-layer-weight)
    - [7. Two usage constraints](#7-two-usage-constraints)
  - [Unity Animator setup](#unity-animator-setup)
    - [1. Nothing to install](#1-nothing-to-install)
    - [2. Unity actor prefab](#2-unity-actor-prefab)
    - [3. Animation lookup table (required)](#3-animation-lookup-table-required)
    - [4. Track → animation layer](#4-track--animation-layer)
    - [5. Unity skins](#5-unity-skins)
    - [6. Fades and transparency](#6-fades-and-transparency)
    - [7. Three usage constraints](#7-three-usage-constraints)
    - [8. Animation transitions](#8-animation-transitions)
  - [Playback rate](#playback-rate)
- [System configuration](#system-configuration)
  - [Anim Simulator manager](#anim-simulator-manager)
  - [Asset folder paths](#asset-folder-paths)
  - [Anim action player settings](#anim-action-player-settings)
  - [Actor skin group settings](#actor-skin-group-settings)
  - [Progress bar settings](#progress-bar-settings)
    - [Level progress bar settings](#level-progress-bar-settings)
    - [Action progress bar settings](#action-progress-bar-settings)
- [Using the Anim Simulator](#using-the-anim-simulator)
  - [Actor prefab](#actor-prefab)
    - [Skin groups](#skin-groups)
  - [Anim action player](#anim-action-player)
    - [Tracks and blend weight](#tracks-and-blend-weight)
    - [Anim action list](#anim-action-list)
    - [Action events](#action-events)
    - [Anim action list UI: building and troubleshooting](#anim-action-list-ui-building-and-troubleshooting)
      - [Prefab structure](#prefab-structure)
      - [Operation tips](#operation-tips)
      - [Configuration points](#configuration-points)
      - [Troubleshooting table](#troubleshooting-table)
      - [Runtime self-check snippet](#runtime-self-check-snippet)
  - [Background prefab](#background-prefab)
  - [Save data](#save-data)
  - [UI display settings](#ui-display-settings)
    - [What each of the three entries controls](#what-each-of-the-three-entries-controls)
    - [How to get the UI back after turning it off](#how-to-get-the-ui-back-after-turning-it-off)
    - [Wiring and fallbacks](#wiring-and-fallbacks)

# Official tutorials

Making 2D art assets requires professional 2D animation software such as Spine or Live2D.\
Their official documentation and tutorials introduce the 2D animation production process and features in detail.\
We suggest learning from video tutorials to pick up the basic workflow and usage quickly.\

<span style="color: rgb(255, 255, 0);">**<Game designers can skip this part>**</span> and go straight to the Unity configuration tutorial below.\
We still recommend getting a basic understanding of the Spine or Live2D workflow from the official tutorials, so that you understand how 2D animation assets are structured and composed and can configure and use them better in Unity.

- [Spine official website](https://esotericsoftware.com/)
  - Official video tutorials. English tutorials are only provided on YouTube.
  - You can read along using a browser translation extension to translate the subtitles.
  - You can also find related tutorials on [Bilibili](https://search.bilibili.com/all?keyword=Spine) (in Chinese).
- [Live2D official website](https://www.live2d.com/en/)
  - Official detailed documentation describing all the features of Live2D Cubism.
  - Only available in English here; if English is not your language, you can read it with a browser translation extension.
- [Browser translation extension](https://microsoftedge.microsoft.com/addons/detail/%E6%B2%89%E6%B5%B8%E5%BC%8F%E7%BF%BB%E8%AF%91-%E7%BD%91%E9%A1%B5%E7%BF%BB%E8%AF%91%E6%8F%92%E4%BB%B6-pdf%E7%BF%BB%E8%AF%91-/amkbmndfnliijdhojkpoglbnaaahippg)
  - This is the install link for the translation extension in the Microsoft Edge browser.
  - The same translation extension can also be found for Google Chrome.

# Sample scenes

The sample scenes demonstrate every feature of the Anim Simulator system. Use them as a reference when configuring each kind of feature:
for example the configuration of anim actions, how positions are placed, how interaction works, the size of the interaction range.\
The configuration of action progress bars and level progress bars, level-unlocked anim actions, progress-triggered anim actions, and so on.\
The configuration of the outfit system: skin grouping, unlock conditions, selection rules, and so on.

![alt text](Docs~/image-43.webp)

- The sample scenes (Demo) are **shipped with the package as a UPM Sample**; they only appear in your project after you import them.
  - Before running the sample scenes, your project needs the following (a brand new project outside this repository does not have all of them by default):
    - Install the three packages `Addressables`, `Input System` and `Localization`, use the URP render pipeline, and make `Player Settings > Active Input Handling` include Input System.
    - Enable `ATK_ADDRESSABLE` and `ATK_INPUT_SYSTEM` in the Ale Toolkit Welcome window.
    - Import the TMP essential resources: menu `Window > TextMeshPro > Import TMP Essential Resources`.
    - After importing the sample, click **[Register sample in Addressables]** in this plugin's Welcome window.
  - Import: menu `Window > Package Manager` → select **Anim Simulator System** on the left → the **Samples** tab on the right → click [Import] for `Anim Simulator System Demo`.
  - Where it is imported to: `Assets\Samples\Anim Simulator System\<version>\Anim Simulator System Demo\`
  - There are three sample scenes inside, one per backend. Open one and just run the game to see the Anim Simulator demo in the Game window:
    - `AnimSimulatorSystemDemo_Unity.unity`: **the quickest to get going**. Uses only Unity's own animation, no Spine or Cubism to install; enable `ASS_UNITY_ANIM` and it runs. The character is a little robot: nod and wave (click), pull the antenna (drag), spin (rotate), squash (press), two paint jobs and two headpieces; when the mood reaches 60 it dances by itself; once the battery is full, click the button on the progress bar, then click the action that pops up in place to make it dance manually. The configuration is in `Config/AnimSimulatorConfig_Robot`.
    - `AnimSimulatorSystemDemo_Spine.unity`: install the Spine runtime first (including `urp-shaders` in URP projects) and enable `ASS_SPINE`.
    - `AnimSimulatorSystemDemo_Live2D.unity`: import the Live2D Cubism SDK first and enable `ASS_LIVE2D`; URP projects also need the three required settings.
    - For how to install and enable them, see [Spine setup](#spine-setup), [Live2D setup](#live2d-setup) and [Unity Animator setup](#unity-animator-setup) below.
  - The sample scenes display Chinese; the font (Noto Sans SC, OFL licensed) ships with the sample. To keep the package small, it is a **subset**: the GB2312 common Chinese characters, English, Russian, kana, common punctuation, plus the characters the sample itself uses. Characters outside this set that you type into the sample (rare characters, most Traditional Chinese characters, Korean) show as boxes.
    - To switch back to the full font: download the [full NotoSansSC-Regular.ttf](https://github.com/AleFeng/unity-ale-anim-simulator/raw/main/Assets/Localization/Fonts/NotoSansSC-Regular.ttf) and overwrite the file of the same name in the sample's `Assets/Fonts/` (do not touch the `.meta`, so references stay intact). The full version has no Korean either; Korean needs another font. Your own project uses its own fonts and is not affected.
  - The sample ships multilingual string tables but no `Localization Settings`, locale list or per-language fonts; to switch languages, set those up in your own project.
  - The sample scenes were verified with Unity 6000.3 + Cubism 5-r.5. They have not been verified on 2022.3; the `Koharu` actor was made with 5-r.5, and with 5-r.4.x the two materials it references are missing.

> A Sample is **copied** into `Assets`, so it belongs to your project: change it as you like, package upgrades will not overwrite it. The package itself, on the other hand, lives in `Packages\com.ale.animsimulatorsystem\`; do not put game assets in there.

<video controls="" poster="" src="https://github.com/AleFeng/unity-ale-anim-simulator/raw/main/Docs/Movie_004.mp4" ></video>

- Sample video
  - If the player above does not work, download the [video file](https://github.com/AleFeng/unity-ale-anim-simulator/raw/main/Docs/Movie_004.mp4) and watch it.

![alt text](Docs~/image-51.webp)

- Configuration of the sample scenes
  - The complete Anim Simulator configuration in the sample scenes is very useful as a reference.
    ![alt text](Docs~/image-52.webp)
  - The AnimSimulatorManager prefab in the scene is configured with an AnimSimulatorConfig (the Anim Simulator config) file, which sets up backgrounds, actors, anim action players, skin groups, level progress bars, action progress bars and more in detail.
    ![alt text](Docs~/image-60.webp)
  - The actor prefab has several anim action players, which specify the anim actions that can be played at each position on the character's body. For example, head patting animations are configured on the head, idle and walk animations on the body. The player then switches between and operates on the different animations.

# Asset layout for a real project

The sample scenes above are only feature demos; after import they belong to your project and can be changed freely. But we **do not recommend growing real content directly inside the Sample folder** —— `Assets\Samples\` is where Package Manager imports to, and reimporting or upgrading the package can easily overwrite it or create duplicate copies. Keep real game assets in folders of their own.

![alt text](Docs~/image-11.webp)

Below is a **suggested layout** (these folders do not exist; create them yourself). It matches the example paths in the rest of this document, so following it saves you a few configuration changes:

- Anim Simulator manager: `Assets\Resources\Managers\AnimSimulatorManager.prefab`
  - It is under `Resources` so that it can be loaded along with scenes; you can also drag the prefab straight into the startup scene.
- Actor prefabs: `Assets\ProductAssets\AnimSimulator\Actors\`
- Background prefabs: `Assets\ProductAssets\AnimSimulator\Backgrounds\`
- UI prefabs: `Assets\ProductAssets\AnimSimulator\UI\`
- Anim Simulator config file: `Assets\ProductAssets\AnimSimulator\Config\AnimSimulatorConfig.asset`

> The folder paths of actors and backgrounds **must match what is configured in AnimSimulatorConfig**, otherwise loading by address will not find the assets. See [Asset folder paths](#asset-folder-paths) below for how to change them.

# Getting started

Get familiar with the Anim Simulator system quickly through the simplest possible workflow.\
The detailed configuration methods are explained one by one in the later tutorials.

![alt text](Docs~/image-43.webp)

- Open a sample scene.
  - Follow the steps in [Sample scenes](#sample-scenes) above and first import the Demo from the Samples tab of Package Manager.
  - Open a sample scene in the imported `Assets\Samples\Anim Simulator System\<version>\Anim Simulator System Demo\`. If you have not installed Spine or Cubism, open `AnimSimulatorSystemDemo_Unity.unity`.
  - In the sample scene you can simply run the game to test the features of the Anim Simulator system.

![alt text](Docs~/image-61.webp)

- Importing Spine or Live2D animation assets.
  - First import the Spine or Live2D animation assets made by the artists into Unity and turn them into prefabs.
  - For importing Spine or Live2D assets and making the prefabs, see [Importing resources](#importing-resources) below.
    ![alt text](Docs~/image-62.webp)
  - The actor prefab must be retrievable by the **Addressable address prefix** in `ActorAddressableFolder` of the AnimSimulatorConfig (the Anim Simulator config) —— after registering the demo sample it is `AnimSimulator/Assets/Actors/` (the Welcome window has a one-click register button); in a real project change it to the address of your own assets, see [Asset folder paths](#asset-folder-paths) below.
  - There are usually many animation asset files, so we suggest creating one more folder inside Actors for each actor's animation assets and prefab, named and organized by actor category.

![alt text](Docs~/image-64.webp)

- Add the AnimActor component.
  - Double-click the actor prefab you just made to open Prefab Mode.
  - Select the root object of the actor prefab in the Hierarchy, click [Add Component] in the Inspector and add the AnimActor component.
  - Drag the actor's animation controller (**SpineAnimator** for a Spine actor, **Live2DAnimator** for a Live2D actor, **UnityAnimator** for an actor using Unity's own animation) into the **Animator** field of the AnimActor component. The component usually finds and assigns it by itself, but check again.

![alt text](Docs~/image-63.webp)

- Place an AnimActionPlayer (anim action player).
  - Drag the `Assets\UI\AnimActionPlayer\AnimActionPlayer.prefab` prefab from the Demo (after importing the Sample it is under `Assets\Samples\Anim Simulator System\<version>\...`) into the actor prefab.
  - Set its Position to the body part you want to interact with, for example [0,2,0] as in the image. The position saved in the prefab is off screen, so the tip circle is not visible until you change it.
  - You can also create an empty object by hand and add the AnimActionPlayer and SphereCollider components. Using the prefab simply lets you start from already configured components and values and saves setup time.
  - Drag the actor's animation controller (SpineAnimator / Live2DAnimator / UnityAnimator) into the **Animator** field of the AnimActionPlayer component. The component usually finds and assigns it by itself, but check again.

![alt text](Docs~/image-65.webp)

- Configure the AnimActionPlayer.
  - Adjust the size of the area the player can interact with through the Radius of the SphereCollider component.
    - Center adjusts the position of the interaction range. The default [0,0,0] is usually fine.
  - Set Anim Action Player Type of the AnimActionPlayer component to Operate. This means the player triggers anim actions through this player by operating it, with a selection list to choose which anim action to trigger.
    - If you want "one click plays one at random, without unfolding the list", set it to Random instead; the rest of the configuration stays the same.

![alt text](Docs~/image-66.webp)

- Add an anim action.
  - In Anim Actions (the anim action list) of the AnimActionPlayer component, use the [+][-] buttons at the bottom right to add an anim action entry at the end of the list.
  - Set Action Name to "动作-测试" (Action-Test). This name is only used to identify and refer to the action between configuration files. The name shown in the game is set in UiDisplayActionName (the display action name).
  - Set Action Operation Type to Click. This means the anim action is triggered by the player clicking.
  - In the **Anim Name** field, enter the name of the animation this action plays, for example "dress-up". This is the name given when the animation was made in Spine or Live2D (on the Unity backend, the name registered in the animation lookup table); **all three backends use the same naming rules**.

![alt text](Docs~/image-67.webp)

- Test the anim action.
  - Go back to the scene, select the AnimSimulatorManager object, and in the Test Actor Name field of the Inspector enter the name of the actor prefab you made in the Actors folder. Because it is inside a folder, enter folder name + prefab name, for example "Actor_Test_1/Actor_Test_1". If Test Actor Reference is filled in, clear it first: it takes priority over the name (it is filled in in the Spine sample scene). Then tick Auto Start Test below it, otherwise nothing is loaded when you run (it is already ticked in the sample scenes).
    ![alt text](Docs~/image-68.webp)
  - Click the Play button at the top to run the game. In the Game view, a white tip circle appears where the anim action player is; move the cursor inside the tip circle to show the configured anim action list.
  - Use the mouse wheel to switch within the anim action list. Scroll to the bottom of the list to show the anim action you just configured, then click to play it.

# Importing resources

In the Anim Simulator system you usually import art resources from outside and turn them into prefabs in Unity:
for example Spine animation prefabs of actors, UI images of skins, audio files.\
For the concrete import methods and workflow, see the [official spine-unity documentation](https://esotericsoftware.com/spine-unity) (importing skeleton data, generating the SkeletonAnimation prefab, setting up materials and atlases).

> This section used to link to the Fs framework's "Resource import document". This plugin no longer depends on Fs and that document is not shipped with the package, so it now points to the official Spine documentation.

# Animation backends

The plugin supports three animation backends, **Spine**, **Live2D** and **Unity's own animation**, **which can be enabled in the same project at once**. Three kinds of actor can coexist in one project; which backend is used is decided by whether the actor prefab carries a `SpineAnimator`, a `Live2DAnimator` or a `UnityAnimator`.

The upper layers AnimActor and AnimActionPlayer only deal with the common base class of the animation controllers, `AnimatorBase`, and are unaware of the concrete backend. **Animations and skins are referred to by string names, and all three backends use the same naming rules**, so one action / skin group configuration works for all three.

## Enabling a backend

Backends are controlled by scripting defines, switched in the plugin's Welcome window: menu `Tools > Ale Toolkit > Anim Simulator System > Welcome`.

| Define | Required runtime | Installation |
|---|---|---|
| `ASS_SPINE` | `com.esotericsoftware.spine.spine-unity` (+ `spine-csharp`) | git URL, installed through Package Manager |
| `ASS_LIVE2D` | Cubism SDK for Unity (≥ Cubism 5 SDK R1 beta2) | **Not a UPM package**: download the `.unitypackage` from the official site and import it manually |
| `ASS_UNITY_ANIM` | None | **Built into the engine**, nothing to install |

- The three defines **can be enabled at the same time** and do not exclude each other.
- With the runtime installed but the define off, the corresponding animation controller is not compiled; the Welcome window shows whether the runtime is installed, and asks for confirmation if you enable a define when the runtime cannot be detected. For `ASS_UNITY_ANIM` there is no "installed or not", so its box shows no installation status and no confirmation.
- With none of the three enabled the plugin still compiles, but actor animations cannot play —— the editor tells you so when it loads.

## Spine setup

### 1. Install the runtime

Spine's Unity runtime is distributed by **git URL** (it is not on the UPM registry). Add what you need to `Packages/manifest.json`, or add it through `Add package from git URL...` in Package Manager:

| Package | git URL (`#4.2` is the branch, adjust it to the Spine version your project uses) |
|---|---|
| `com.esotericsoftware.spine.spine-csharp` | `https://github.com/EsotericSoftware/spine-runtimes.git?path=spine-csharp/src#4.2` |
| `com.esotericsoftware.spine.spine-unity` | `https://github.com/EsotericSoftware/spine-runtimes.git?path=spine-unity/Assets/Spine#4.2` |
| `com.esotericsoftware.spine.urp-shaders` | `https://github.com/EsotericSoftware/spine-runtimes.git?path=spine-unity/Modules/com.esotericsoftware.spine.urp-shaders#4.2` |

- `spine-unity` depends on `spine-csharp`; install both.
- **URP projects also need `urp-shaders`**, otherwise Spine materials do not show under URP.
- After installing, enable `ASS_SPINE` in the Welcome window.

For importing skeleton data, generating the `SkeletonAnimation` prefab and setting up materials and atlases, see the [official spine-unity documentation](https://esotericsoftware.com/spine-unity).

### 2. Spine actor prefab

- Import the skeleton data into Unity following the official Spine workflow to create an object with a **`SkeletonAnimation`** component.
  > This system **supports only `SkeletonAnimation`**, not `SkeletonGraphic` (for UI) or `SkeletonMecanim`.
- Add **`SpineAnimator`** to that object and configure:
  - **Spine Skeleton Animation**: the `SkeletonAnimation` on the same object. It is found and filled in automatically when the component is added.
  - **Spine State Data**: the state data list, see [States and animations](#3-states-and-animations) below.
- Add **`AnimActor`** to the **root object** of the actor prefab and drag the `SpineAnimator` into its Animator field.
  > By convention `SkeletonAnimation` + `SpineAnimator` are on a **child object** of the root and `AnimActor` is on the root —— the Demo's `Actor_Test_1` is built this way. Putting them on the same object also works.

### 3. States and animations

**Spine State Data** (the state data list) of `SpineAnimator` defines "state name → the set of animations that state plays"; the state names entered in State Init List of `AnimActor` are defined here. Each state has:

- **State Name**: the state name, for example `idle`.
- **Spine Skeleton Animation** (optional): a renderer dedicated to this state. Leave it empty to use the default renderer configured above; **if set, the animations of this state play on this renderer**, for an actor assembled from several Spine models (this renderer fades in and out automatically as the state is enabled / disabled).
  > **When two models are shown at the same time, give them different Anim Track Sub values.** Tracks do not distinguish models: on the same track only one of them moves, and the console warns once. Anim action players play on the default model, so the tracks they use must also differ from the other models'.
- **Spine Anim Datas**: the list of animations this state plays, each entry containing:
  - **Anim Name**: the animation name, i.e. the name given when the animation was made in Spine. **On Spine it is looked up by name directly in the skeleton data; no extra lookup table is needed** (one difference from Live2D).
  - **Anim Track / Anim Track Sub**: the animation track and sub-track. **Spine's `AnimationState` has no limit on the number of tracks**, so this system's track numbers (`main track × 10 + sub-track`) need not be mapped to a limited set of layers as on Live2D; SpineAnimator only performs an <b>order-preserving compression</b> internally (bringing the two large enum values `Action` / `Other` down to compact ordinals), without affecting configuration or behavior.
  - **Is Loop / Is Reverse / Speed**: whether it loops, whether it plays in reverse, and the playback speed multiplier.
  - **Start Delay Time**: the delay before playing (seconds).
  - **Loop Interval Time Range**: the loop interval (seconds). Only for looping animations: with a non-zero range, after each pass it waits a random time within the range before playing the next one —— for "once in a while" animations such as blinking or an ear twitch.

When you switch states with `SwitchAnimStateArray`, models shared by the old and new states stay shown and only their animations change; only models used by the old state fade out, and only those used by the new one fade in. If a state name is not in the list, the console warns and lists the available names.

States can be added, removed and switched as soon as the actor is created, without waiting for initialization to finish, on all three backends:

- `AddAnimState` / `RemoveAnimState`: add to or remove from State Init List; the initial states are kept.
- `SwitchAnimStateArray`: replaces State Init List; only the set you give is used.
- All take effect together at the actor's `Start`. If you want to change State Init List itself, do it before adding or removing.

### 4. Spine skins

Spine's Skin is a first-class citizen of the skeleton data, so **the skin name is simply the skin name from Spine** (with folder paths separated by `/`, for example `clothes/dress-green`); no separate mapping is needed as on Live2D.

- **Base Skins**: base skins that are always shown, configured on `SpineAnimator`.
- Switchable skins are configured in the [skin groups](#skin-groups) of `AnimActor`.
- At runtime the system merges "base skins + skins currently applied" into a combined skin named `Combined Skin` and applies it to the skeleton as a whole, so **several skins can be shown stacked** (for groups such as accessories, set Skin Select Count Max to 0 for no limit).
- The skin name field **automatically offers a dropdown of the skin names in the skeleton**; no need to type them.

> `SpineAnimator` also has a Spine-specific `RepackedSkin()` method (repacks the current combined skin into a single atlas to reduce draw calls). It is expensive, so it is usually called manually after outfit changes are complete; the system never calls it by itself.

### 5. Other

- **Anim Fade Duration**: the fade duration when models appear, disappear or are switched (seconds). All three backends have it; 0 means no fade. On Spine, the overall alpha of the skeleton, `Skeleton.A`, is tweened.
- **Is Display On Init**: show on initialization. Off by default —— the actor starts transparent and inactive, and fades in once a state takes effect. When on, the default model is fully visible from the start with no fade-in, and still fades out on exit; its initial pose shows for one frame before initialization finishes.
- **Progress control (drag / rotate / press) is natively supported on Spine**: `TrackEntry.TrackTime` is read and written directly, without the separate sampling path that Live2D needs.
- **Reverse playback uses Spine's official `TrackEntry.Reverse`**; when looping, each pass goes from the end back to the start. **Spine animation events in that animation do not fire** during reverse playback, as Spine specifies.

## Live2D setup

### 1. Import the SDK

Live2D Cubism SDK for Unity **is not a UPM package**: it is distributed officially as a `.unitypackage` containing the proprietary Cubism Core native library (the open-source `Live2D/CubismUnityComponents` repository has neither a `package.json` nor the Core). So it cannot be listed in this package's `dependencies` and can only be imported manually.

**Choose the SDK version by Unity version first**; the official download page gives the latest by default:

| Unity | Cubism SDK for Unity | Render pipeline |
|---|---|---|
| 6000.0 and above | 5-r.5 | URP only |
| 2022.3 | 5-r.4.1 | No URP render pass, the three settings below do not apply |

5-r.5 does not compile on 2022.3 (it uses rendering APIs that only Unity 6 has). This plugin compiles with both combinations in the table; for the 2022.3 combination only compilation and automated tests were verified, not model display.

1. Download the Cubism SDK for Unity version matching the table from the [Live2D official download page](https://www.live2d.com/en/sdk/download/unity/).
2. Drag the `.unitypackage` into the project and import it into `Assets/Live2D/Cubism/`. After the import finishes, **close and reopen the project** (required by the official instructions).
3. Enable `ASS_LIVE2D` in the Welcome window. The SDK ships the `Live2D.Cubism` assembly definition, which this plugin references automatically.

#### Three required settings for URP projects

Only for Cubism 5-r.5.

None of the three may be left out, and **their symptoms differ from each other and none raises an error**. Set them one by one following the [official URP import instructions](https://docs.live2d.com/en/cubism-sdk-tutorials/urp-import/):

| Setting | Where | Symptom if missed |
|---|---|---|
| The Renderer List must contain `CubismURPRenderer.asset`, **set as Default** | Universal Render Pipeline Asset | The model is **not shown at all**. With several Renderer Data registered, if it is not Default the Scene view cannot draw it either |
| **HDR Precision = 64 Bits** (or simply turn HDR off) | Same, under `Quality > HDR` | **The whole screen is black except the Live2D model** —— everything drawn before the model, such as backgrounds and Spine actors, is wiped out |
| Anything that must be **behind** the model must go through the **opaque queue** (`renderQueue < 2500`) | That object's material | It **covers the Live2D model** |

The first two are checked automatically by the editor (since 2.11.0): each time Unity starts or recompiles, quality levels used by the current build platform that are misconfigured produce a console warning saying where to fix them. The renderer need not be `CubismURPRenderer.asset`; adding `Cubism Render Pass Feature` to your own renderer also works. The third depends on the individual material and cannot be checked, so you still have to watch for it yourself.

The last two both come from the way Cubism draws and are worth spelling out —— they are very hard to figure out on your own once you hit them:

- **Why HDR must be 64 bits**: Cubism draws the model into an **off-screen RT**, then blits it back into the camera color buffer with `Blend One OneMinusSrcAlpha` (premultiplied alpha). The RT's format is **derived from the camera color format**, and URP uses `B10G11R11_UFloat` when "HDR on + 32-bit precision" —— **which has no alpha channel**. The sampled alpha is always 1, the blend degenerates to `dst = src`, so **the whole screen is overwritten by the RT**, and empty areas are pure black. Switching to 64 bits (`R16G16B16A16`) brings the alpha channel back and blending works.

- **Why backgrounds must go through the opaque queue**: Cubism's draw pass is injected at **`BeforeRenderingTransparents`**, i.e. **before** the regular transparent queue. Anything with `renderQueue >= 2500` is drawn after it and covers the model. Moving the background to the opaque queue (Geometry, 2000) puts it behind the model.

  > This also gives a handy layering rule: **opaque queue = behind the Live2D model, transparent queue = in front of the model**. To put effects or foreground in front of the actor, keep them in the transparent queue.
  >
  > The Demo's background has a dedicated material `M_Backgrounds_Forest_1.mat` (`renderQueue = 2000`) for this —— the built-in `Sprite-Unlit-Default` must not be edited directly, since it is shared by the whole project. Do the same with your own backgrounds.
  >
  > **Spine is not bound by this**: it is an ordinary `MeshRenderer`, sorted by Z in the transparent queue along with the background, so spatial coordinates alone give the correct front-to-back order.

#### Multiple cameras: layer masks decide which camera draws the model

Under URP, Cubism **ignores a camera's `Culling Mask`**: every camera (including Overlay cameras in a camera stack) draws all models in the scene. Add a camera that only renders UI, and an extra actor of the wrong size and position appears on screen.

Models with a `Live2DAnimator` already handle this, **with no configuration needed**: like ordinary objects, the model is rendered only by cameras whose `Culling Mask` includes its layer.

- Put actors in the scene on a layer that the main camera sees and the UI camera does not (the default `Default` layer is fine); to show the model in the UI, put it **with all its children** on a layer the UI camera renders.
- It only takes effect at runtime; models without a `Live2DAnimator` are not managed and are still drawn once by every camera.

### 2. Live2D actor prefab

A Live2D actor prefab is built the same way as a Spine one, only the components differ:

- On the model root object, besides the components Cubism adds on import, you also need **`CubismFadeController`** (assign the model's `.fadeMotionList` asset) and **`CubismMotionController`** (set Layer Count) —— they are prerequisites for Cubism to play motions.
- Add **`Live2DAnimator`** to the root object of the default model (if it is on a parent object, motions stop as soon as this model is hidden), and configure:
  - **Live2D Render Controller**: the model's `CubismRenderController`. This system uses it as the "renderer"; fading tweens its Opacity.
  - **Live2D Motion Controller**: the `CubismMotionController` added above.
  - **Live2D State Data**: state name → the set of animations that state plays. It corresponds one to one with Spine's state data list.
    - Its **Live2D Render Controller** (optional) is a model dedicated to that state; leave it empty to use the default one. It must sit beside the default model, not under another model's object, otherwise Cubism reports errors. It only decides which model fades in and out: motions are always played by the single Live2D Motion Controller above, **only the model the controller is on moves, and a dedicated model shows up static** (except for reverse playback, drag, rotate and press). When several models are shown at once, the animations of the states need different tracks that land on different layers: changing only Anim Track Sub is not enough, you also have to assign them different layers in the [track mapping](#4-track--layer-mapping). If this is not set up, the console warns once.
- Then add **`AnimActor`** to the root object and drag the `Live2DAnimator` into its Animator field. Skin group and anim action player configuration after that is exactly the same as with Spine.

### 3. Motion lookup table (required)

Cubism **has no API to "find a motion by name"** —— importing motion3.json produces scattered `AnimationClip`s with no index between them. So you need to pair animation names with motion clips one by one in **Live2D Anim Clips** (the motion lookup table) of `Live2DAnimator`.

- **Anim Name**: the animation name. This is the name entered in the action configuration.
- **Clip**: the `AnimationClip` produced by importing motion3.json.
- When the animation name is left empty, the clip's own asset name is used as a fallback, saving typing.
- Duplicate animation names raise a warning and the later one is ignored.

### 4. Track → layer mapping

This system's animation track number is `main track × 10 + sub-track` (for example Body/0 = 10, Eyes/0 = 40), with values up to 9990; Cubism, however, has **very few layers**, configured in Layer Count of `CubismMotionController`. The two must be mapped.

**The layer number is the override priority**: Cubism's layer mixer applies layers in order of layer number, so larger numbers cover smaller ones. This is where "a track with a larger enum value overrides a smaller one" from [Tracks and blend weight](#tracks-and-blend-weight) lands on this backend.

Specify "which track goes to which layer" explicitly in **Live2D Track Layers** (track mapping) of `Live2DAnimator`:

- Tracks not specified explicitly are, since 2.3.0, **layered automatically by the track's ordinal within `EAnimTrack`** (clamped to Layer Count). Ordinals preserve order, so "a higher track's layer is never below a lower track's" always holds; and it does not depend on playback order, so the same configuration yields the same layer number every time.
- When there are not enough layers, higher tracks whose ordinal is out of range are clamped to the last layer and overwrite each other; the first time this happens it **warns once** —— specify the mapping explicitly or raise Layer Count.
- **Automatic layering ignores sub-tracks**: Body/0 and Body/1 land on the same layer, the later one stops the earlier one, and the console **warns once**. To play them at once, explicitly give one of them a free layer. If you explicitly point both at the same layer yourself, there is no warning.
- If a layer index in the mapping exceeds Layer Count, the Inspector warns as soon as the component is selected, without waiting until runtime.
- **Layer 0 is the base layer of the layer mixer and its weight is always 1**. Animations that need a track blend weight must not land on layer 0.

> **Behavior change in 2.3.0**: previously, tracks without an explicit mapping "grabbed the first free layer in the order they were first played", so playing `Action` first and then `Body` gave `Body` the larger layer number and made it cover `Action`, and the same configuration could get different layers each time depending on the player's order of operations. The now useless **Live2d Layer Index Default** (default layer index) field was removed at the same time —— after clamping, every track is sure to get a valid layer number, and "no free layer to assign" no longer exists.

### 5. Live2D skins

**Cubism has no concept of a "skin"** —— Spine's Skin is a first-class citizen of the skeleton data that can be fetched by name and combined; Cubism only has parts (`CubismPart`) and drawables (`CubismDrawable`). So a "skin" on Live2D is a **configured mapping**, defined in **Live2D Skins** of `Live2DAnimator`:

- **Skin Name**: the skin name. It follows the same naming rules as on Spine (paths separated by '/'), so one skin group configuration on AnimActor applies to all three backends.
- **Part Ids**: the list of part IDs this skin shows (the part IDs in Cubism Editor).
- **Textures** (optional): texture replacement, swapping the main texture of a drawable for another one. For "the same set of parts, different colorways".

When changing outfits, the union of "base skins + applied skins" is expanded into a set of parts: parts in the set get opacity 1, and the other parts **managed by this component** get 0. **Parts that never appear in any skin (body, face and other inherent parts of the model) are unaffected** and will not be hit by mistake.

### 6. Fades and layer weight

Since 2.8.1, motion switching on Live2D is **smooth**. Before that, the pose jumped back to idle in a single frame when a motion finished —— the root cause was that the stop path called `CubismMotionController.StopAnimation`, which in the same frame disconnected the Playable and cleared the layer's motion fade list, while Cubism's fading only kicks in with **at least two motions on the same layer**, so it could never start.

Fading happens at two levels, each handling its own:

| Situation | Who fades | Who decides the duration |
|---|---|---|
| **Between motions on the same layer** (playing a new motion on top, restoring the animation underneath after it finishes) | Cubism cross-fades by itself (this plugin no longer calls Stop before playing on top, keeping the previous one as the fade-out source) | Each motion's `.fade.asset` (`FadeInTime` / `FadeOutTime`, set when exported from Cubism Editor; 1 second by default on import when motion3.json does not say; for short interactions change it to 0.2~0.4 s) |
| **Entering and leaving across layers** (the first motion fading in on an empty layer, falling back to the lower layer after a motion finishes) | This plugin fills in with **layer weight** —— Cubism's fading cannot reach across layers | **Live2D Layer Fade Duration** on `Live2DAnimator` (default 0.2 s, matching the "empty animation fade-out" of the Spine backend) |

Accompanying behavior: at initialization the weights of empty layers 1 and up are zeroed (`CubismMotionController.OnEnable` sets them all to 1 by default, and an empty layer at full weight holds the base layer down with the default pose); the sampling path for drag / rotate / press does not go through the layer mixer and takes no part in any of the fading above (see item 2 of the next section).

Troubleshooting:

- **Still jumps when finished** → the package version is below 2.8.1; or the asset chain for same-layer cross-fading is broken —— no fadeMotionList assigned on `CubismFadeController`, the `InstanceId` events of the `.fade.asset` and the clip do not match, or the model lacks `CubismParameterStore`. Note that the asset chain only affects **same-layer cross-fading**; the cross-layer layer weight fade-out does not depend on it.
- **Warning "CubismMotionController 未完成初始化" (not fully initialized)** → CubismFadeMotionList is missing, or an AnimatorController was put on the Animator by mistake (the component requires the Animator's Controller field to be empty).
- **The fade rhythm does not feel right** → for same-layer cross-fading change the two durations in `.fade.asset`; for cross-layer in/out change `Live2D Layer Fade Duration`.

### 7. Two usage constraints

1. **Motions must not animate "overall model opacity"**. If motion3.json keys the model opacity (which appears after import as a `CubismRenderController.Opacity` curve in the clip), it fights this system's fading for writes in the same frame. Leave overall fading to the system and do not touch it in motions.
2. **Progress control and reverse playback go through a separate sampling path**. Cubism has no API to read or write playback progress and playback speed must be ≥ 0, so the three interactions drag / rotate / press, plus reverse playback and speed 0, are driven by this plugin sampling the clip every frame; this path **does not go through Cubism's own motion fading** (ordinary looping / forward playback still uses the native path, and fading works normally).

   > **Reverse playback advances by itself** (since 2.11.0): from the end back to the start at the set speed, and looping ones restart from the end when they reach the start, matching the Spine / Unity backends. If `SetAnimProgress` has written the progress during playback, the caller is considered to have taken over and it no longer advances automatically.
   >
   > **"Every frame" is required, not an optional optimization.** `AnimationClip.SampleAnimation` is just a one-off write, while Cubism rewrites the same parameters every frame (native playback on other tracks, and the motion fading of `CubismFadeController`). If sampling only happened when progress changed, the pose would snap back to the start frame as soon as the player stopped moving. For this `Live2DAnimator` implements `ICubismUpdatable`, plugging resampling into Cubism's LateUpdate scheduling at execution order `CubismFadeController + 1` —— it has to write after motion fading so as not to be overwritten, and before `CubismRenderController` so as to be drawn in this frame.
   >
   > This is also one source of **the same configuration behaving differently on the two backends**: Spine writes persistent state such as `TrackEntry.TrackTime`, and `AnimationState.Apply` re-poses from it every frame, so it naturally holds.
   >
   > ⚠️ This brings a deployment constraint: **`Live2DAnimator` should preferably be on the same object as `CubismModel`**. `CubismUpdateController` only registers `ICubismUpdatable`s on the same object; placed elsewhere it falls back to the component's own `LateUpdate`, and its order relative to Cubism's components becomes undefined.

## Unity Animator setup

Drive animation with Unity's own `Animator` and `AnimationClip`. Suits 2D sprite / frame-by-frame animation, 3D models and UGUI —— anything that can be driven by an `.anim` clip.

### 1. Nothing to install

`Animator`, `AnimationClip` and Playables are all built-in engine types; **there is no package to install**. Just enable `ASS_UNITY_ANIM` in the Welcome window.

To see a finished setup: the little robot in the sample (`Assets/Actors/Robot/`, scene `AnimSimulatorSystemDemo_Unity.unity`) was built following this section; body actions transition smoothly, and sprite swaps such as blinking and smiling eyes are on their own eyes track.

The implementation underneath is Playables: `UnityAnimator` builds its own `PlayableGraph` at runtime (an `AnimationLayerMixerPlayable` + one sub-mixer per track, in which the old and new clips transition) and outputs to the actor's `Animator` through `AnimationPlayableOutput`. Therefore:

> **No AnimatorController is needed.** The state machine is at this system's level (state → a set of animations → tracks); stacking an AnimatorController state machine on top only makes the two fight over the same animation stream.

### 2. Unity actor prefab

- The actor needs an **`Animator`** component as the animation output target. **Leave the Controller field empty** —— if filled, it is cleared automatically with a warning (see [7. Three usage constraints](#7-three-usage-constraints)). No Avatar is needed; an ordinary object hierarchy will do.
- Add **`UnityAnimator`** and configure:
  - **Unity Animator**: the `Animator` component above. It is found and filled in automatically when the component is added.
  - **Unity State Data**: state name → the set of animations that state plays. It corresponds one to one with the Spine / Live2D state data lists.
    - Its **Unity Animator** (optional) is a renderer dedicated to that state; leave it empty to use the default one. For an actor assembled from several models. When several models are shown at once, give them different Anim Track Sub values, otherwise only one of them moves and the console warns once.
  - **Unity Anim Clips**: the animation lookup table, see below.
  - **Unity Fade Duration**: the transition length when switching animations, 0.2 s by default, see [8. Animation transitions](#8-animation-transitions).
- Then add **`AnimActor`** to the root object and drag the `UnityAnimator` into its Animator field. Skin group and anim action player configuration after that is exactly the same as on the other two backends.

### 3. Animation lookup table (required)

Unity **has no API to "find a clip by name"** (`RuntimeAnimatorController.animationClips` needs a controller, and it is not the same thing as state names). So, as with Live2D, you need to pair animation names with clips one by one in **Unity Anim Clips** (the animation lookup table) of `UnityAnimator`.

- **Anim Name**: the animation name. This is the name entered in the action configuration.
- **Clip**: an `AnimationClip` asset.
- When the animation name is left empty, the clip's own asset name is used as a fallback, saving typing.
- Duplicate animation names raise a warning and the later one is ignored.

### 4. Track → animation layer

This system's track number (`main track × 10 + sub-track`) is compressed into the **input index** of the layer mixer (`main track ordinal × 10 + sub-track`, up to 289), using the same formula as on Spine, with no manual mapping at all. The number of inputs grows as needed.

**The input index is the override priority**: larger indices apply later and cover smaller ones. This is where "a track with a larger enum value overrides a smaller one" from [Tracks and blend weight](#tracks-and-blend-weight) lands on this backend.

> ⚠️ **One substantive difference from Spine: replacement is "per Transform", not "per property".**
>
> Unity's animation layers blend **by the nodes that are driven**: if a higher track moves a Transform, it replaces **all channels** of that Transform (position / rotation / scale) with its own values, even if it only keys one of them; nodes it does not move show the lower track untouched. Spine's granularity is finer, timeline by timeline.
>
> In practice:
> - **Different tracks move different nodes** → they coexist normally. This is exactly the design of `EAnimTrack` (body / head / face / eyes… are different nodes anyway), so the usual setup never runs into it.
> - **Different tracks move different channels of the same node** (say one moves only position, the other only rotation) → the higher track also resets the lower one's. In this case merge both into one clip, or repartition the nodes with an [AvatarMask](https://docs.unity3d.com/Manual/class-AvatarMask.html)-style approach.

### 5. Unity skins

**Unity has no concept of a "skin" either**, so as with Live2D, a "skin" is a configured mapping, defined in **Unity Skins** of `UnityAnimator`:

- **Skin Name**: the skin name. It follows the same naming rules as on Spine / Live2D (paths separated by '/'), so one skin group configuration on AnimActor applies to all three backends.
- **Objects**: the list of objects this skin shows.
- **Materials** (optional): material / texture override, for "the same set of objects, different colorways".
  - **Renderer** / **Material Index**: the target renderer and material slot.
  - **Material**: replaces `sharedMaterials[Material Index]` —— it changes "which material asset is used" and does not modify any asset's contents.
  - **Texture** / **Texture Property Name**: replaces a texture (leaving the property name empty uses URP's `_BaseMap`; the built-in pipeline usually uses `_MainTex`). It acts on a **private material instance** of that slot (cloned when this component initializes and released when destroyed), so it can be restored and does not dirty the `.mat` on disk.

When changing outfits, the union of "base skins + applied skins" is taken: objects in the set get `SetActive(true)`, and the other objects **managed by this component** get `SetActive(false)`. **Objects that never appear in any skin (body, face and other inherent parts of the actor) are unaffected** and will not be hit by mistake. Several skins can be shown stacked.

> ⚠️ **Do not configure both a material replacement and a texture replacement on the same renderer slot** (even from different skins). Texture replacement needs the slot to keep a private material instance, while material replacement swaps out the whole slot; the two evict each other. The Inspector warns about this when the component is selected. Please unify on one: make a material per colorway and use only material replacement, or use only texture replacement.

### 6. Fades and transparency

**Unity Alpha Mode** decides where overall opacity is written. The default `Auto` detects in this order:

| Mode | Target | For |
|---|---|---|
| `CanvasGroup` | `CanvasGroup.alpha` (including parents) | UGUI |
| `SpriteRenderer` | alpha of each `SpriteRenderer.color` | 2D sprite / frame-by-frame animation |
| `Renderer` | material color written through `MaterialPropertyBlock` (**Unity Alpha Color Property**, `_BaseColor` by default, falling back to `_Color` when the material lacks it) | 3D models |
| `None` | nothing is done | — |

**Translucency and hiding set by artists are preserved.** The `SpriteRenderer` and `Renderer` modes write "original opacity × fade progress": a shadow with alpha 0.4 is still 0.4 after fading in and goes to 0 on fading out; in `Renderer` mode, a renderer with `Renderer.enabled` off stays off after fading in. The original values are taken when this component first takes over the renderer (the sprite's alpha and whether the renderer is enabled), so changing these two by code afterwards gets written back at the next fade; 3D opacity is read from the material every time, so after an outfit swaps materials the new material's color and alpha are used, and multi-material renderers with different slot colors are computed per slot (using per-slot property blocks, which take priority over the renderer-wide block: your own hit flash and the like must use `SetPropertyBlock(block, slot)` on such renderers). The `CanvasGroup` mode writes the progress directly to `CanvasGroup.alpha`; children's own alpha is preserved by UGUI's multiplication, but that `CanvasGroup`'s own original value is not.

> ⚠️ **Do not key opacity in clips** (alpha of `SpriteRenderer` color, `CanvasGroup.alpha`): it fights the fade for writes in the same frame and they overwrite each other.

> ⚠️ **For 3D: the material must be transparent blended.** If Surface Type of URP Lit is Opaque, the shader does not sample alpha at all, so writing it has no visible effect. For this, `Renderer` mode also turns off `Renderer.enabled` as a fallback when opacity reaches zero —— otherwise the actor would "think it is hidden while still fully visible" (when the renderer is on the same object as `UnityAnimator`, the base class's `SetActive(false)` fallback does not trigger either).

### 7. Three usage constraints

1. **Leave the Animator's Controller field empty.** If filled, it builds its own graph that writes to the same animation stream in the same frame as this plugin's output, with undefined order and random results. By default (**Unity Clear Controller On Play**) it is cleared automatically when playback starts, with one warning; if you really need to keep the controller, turn this switch off, in which case you only get the warning and are on your own.
2. **Three Animator settings are corrected automatically** (**Unity Force Animator Settings**, on by default): `Apply Root Motion` is turned off, `Culling Mode` is set to `Always Animate`, `Update Mode` to `Normal`. All three are incompatible with "time driven by the plugin itself" —— root motion teleports at every loop wrap, off-screen culling makes the pose jump when it comes back into view, and fixed update decouples evaluation from the plugin's advancing. Each one warns once before changing.
3. **AnimationEvent is not supported.** The plugin holds the time cursor of every track and writes it each frame; loop wraps create time ranges spanning the whole clip, so the trigger conditions of animation events do not hold (the plugin deliberately squeezes that range to zero for this, so that root motion is not thrown off by the same problem). If you need "something to happen at a certain frame", use the one-shot completion callback of the action.

### 8. Animation transitions

When animations are switched, stopped or resumed, the pose blends smoothly over **Unity Fade Duration** (0.2 s by default), matching the feel of the other two backends. Enter 0 to switch immediately.

- **Changing animation on the same track**: the old fades out and the new fades in. If a third one replaces it mid-transition, it continues transitioning from the current pose without jumping. Replaying the same animation from the start works the same way.
- **Nothing was on the track**: fade in from the pose of the lower track; **stopping with nothing to resume**: fade out to reveal the lower layer.
- **The first batch of animations played when the actor appears are in place immediately**, without the initial pose showing first.
- **Never more than 30% of the time one pass of the new animation takes**, so that short animations are not forever transitioning. A single-frame pose has no length, so the full configured duration is used.
- Transitions follow the playback rate. They pause while the actor is hidden; changing animation while it is not visible, or while `Time.timeScale` is 0, switches immediately.
- Drag, rotate and press animations transition only at the start; progress always follows the hand immediately.

> **Clips that swap images or toggle things do not transition and switch immediately.** That means frame-by-frame animation, expression texture swaps, and clips that toggle objects (`GameObject.m_IsActive`) or components (`enabled`), or flip sprites (`flipX` / `flipY`). Images cannot be blended, and the initial image would flash during a transition; blending toggles would show old and new parts at the same time. Keyed checkboxes in your own scripts cannot be recognized, and they will also be turned on early and off late.
>
> If you want a smooth body while expressions switch as usual, put image swaps, toggles and flips in separate clips assigned to the face, eyes and similar tracks.
>
> Whether a clip contains such curves is recorded automatically by the editor when the prefab is loaded. After **adding** such a curve to a clip, reopen a prefab that uses it once before building.

> ⚠️ **Try to have clips on the same track drive the same set of nodes.** If a node is driven by only one of the old and new clips while a lower track is also moving it, there will be a small jump at the start or end of the transition, by the difference between the lower layer's pose and the initial pose.

## Playback rate

`AnimatorBase.PlaybackRate` (since 2.12.0, default 1) speeds up or slows down all of an actor's animations, for example when fast-forwarding a cutscene. All three backends support it; set it from code:

```csharp
animator.PlaybackRate = 5f;   // 5x speed, takes effect immediately
animator.PlaybackRate = 1f;   // back to normal speed
```

- It is multiplied with each animation's own `Speed`: an animation set to 0.5 runs at 2.5x at rate 5.
- It applies both to what is playing and to what starts later, and switching does not make the pose jump; if set before the actor is activated, it appears with that rate.
- Start delay, loop interval, one-shot completion callbacks and fades follow along, so an action finishing and its callback always line up.
- Values not greater than 0 are ignored. To freeze animation use `Time.timeScale`.
- For drag / rotate / press the player's operation decides the progress, so they are unaffected; Live2D physics, breathing and blinking also keep their original speed.
- **Live2D**: do not also call `CubismMotionController.SetAnimationSpeed` while accelerated —— this SDK method (up to 5-r.5) cuts motions off early, so at 5x only the first fifth plays.

# System configuration

The folder paths of background and actor prefabs, anim action players, progress bars, the UI style of the skin list and so on can all be configured in the AnimSimulatorConfig (the Anim Simulator manager config) file.

![alt text](Docs~/image-69.webp)

- Create an AnimSimulatorConfig (Anim Simulator manager config) file.
  - Right-click in the Project panel to open the menu and click `Create > Ale > AnimSimulator System > AnimSimulator Config` to create an AnimSimulatorConfig file.
  - You can also just copy (Ctrl+C, Ctrl+V) the Demo's `Config\AnimSimulatorConfig` (after importing the Sample it is under `Assets\Samples\Anim Simulator System\<version>\...`) and edit the copy.

## Anim Simulator manager

![alt text](Docs~/image-70.webp)

- The AnimSimulatorConfig is assigned on the AnimSimulatorManager prefab.
  - Drag the created AnimSimulatorConfig (Anim Simulator manager config) file into the AnimSimulatorConfig field in the Inspector of the AnimSimulatorManager prefab, to use it as its configuration file.
- The AnimSimulatorManager prefab, however, is already configured, so <span style="color: rgb(255, 255, 0);">**<you need not change it>**</span> unless required.

### Starting, stopping and switching actors

| Call | Effect |
|---|---|
| `StartAnimSimulatorWithParam("actor")` or `("actor\|background")` | Loads the actor and background and starts. If already started, switches straight to the new actor / background |
| `StartAnimSimulator()` | Only starts: fades in the UI, and the actor and background temporarily hidden earlier |
| `StopAnimSimulator()` | Stops: unloads the actor and background after fading out |
| `StopAnimSimulator(false)` | Temporarily hides: the actor and background stay in memory and reappear as they were on the next start. If you no longer want them, call `StopAnimSimulator()` once more to unload |
| Destroying the object holding `AnimSimulatorManager` | Unloads the actor and background immediately; loads still in progress are discarded |

- ⚠️ **When it has not been started, or has been stopped, player clicks are not responded to and progress bars do not trigger actions automatically**. Even for actors you placed in the scene yourself, `StartAnimSimulator()` must be called once. Automatic triggers that became due while hidden happen after it starts again.
- On stopping, all playing actions stop (looping actions included) and each fires its completion callback; a half-done drag is not carried over. Merely disabling `AnimSimulatorManager` treats a held left button as released. Your own code can still call the APIs to play actions after stopping, so if you chain the next action in a completion callback, check `IsAnimSimulatorStarted` first; it is `false` after stopping.
- Each actor's outfit changes are remembered: switch to another actor, or load it again after stopping, and it is still wearing the same things. To keep them across game restarts as well, see [Save data](#save-data).
- When loading several actors in a row, only the last one requested appears, regardless of which finishes loading first. If you stop during loading, the actor will not pop up later; if stopped with `StopAnimSimulator(false)`, it appears only on the next start.
- While hidden you can switch the actor's states as usual: nothing appears on screen, and on restore only the models of the new state appear, with their animations starting from that moment (except for models that other states were using all along, whose new animation starts immediately). The same goes for hiding and restoring directly with `AnimActor.FadeOut()` / `FadeIn()`; while hidden the actor cannot be clicked and does not block a visible actor right behind it (except for a player still waiting for an action to be picked; another collider in between still blocks as usual), and the tip circle and the action list are put away too, coming back by themselves on restore.
- Get the current actor with `AnimSimulatorManager.Instance.AnimActorCurrent` instead of searching child objects yourself:
  - It is empty when there is no actor, while loading, and after unloading; if hidden during loading, it exists only after starting again. When switching actors it becomes empty first and points to the new one once it has loaded.
  - Right after loading it may not have finished initializing. To wait until it is ready, check `IsInitComplete` or subscribe to `OnInitComplete` (which calls back immediately if already complete).
  - It remains set while temporarily hidden. After `StopAnimSimulator()` it only becomes empty once the UI has faded out and the actor is actually unloaded.
  - Only the `AnimActor` on the **root object** of the actor prefab counts; actors you placed in the scene yourself do not.
- For actors you load and destroy yourself (not through the manager), call the animation controller's `DestroyAnim(out float delay)` on exit: the models being shown fade out together, and you destroy the object after `delay` seconds. A return of `false` means there is nothing to fade out (for example, the actor was only just instantiated and has not appeared yet) and you can destroy it right away. To keep using the actor instead of destroying it, just add or switch states again, or bring it back directly with `AnimActor.FadeIn()`; if it exited before finishing initialization, its initial states have been discarded, so add or switch states again (`FadeIn()` alone only shows the default model without any animation). If you changed `PlaybackRate`, divide the wait time by it yourself.

### Input

Clicking and dragging the actor goes through Unity's Input System (`ATK_INPUT_SYSTEM` must be enabled). The manager looks up the three actions below by name in the Actions of the first `PlayerInput` in the scene; all the names can be changed under "操作输入" (operation input) on the manager:

| Purpose | Field on the manager | Default name | How to set up the action |
|---|---|---|---|
| Cursor position | Input Action Point Name | `Point` | Type Value or Pass Through, Control Type Vector2. With Pass Through, tick Initial State Check; otherwise the position is unknown until the cursor moves |
| Left button | Input Action Left Click Name | `Click` | Button, Value and Pass Through all work; bind it to a button such as the left mouse button or a touch press |
| Right button | Input Action Right Click Name | `RightClick` | Same as the left button. This system does not use the right button itself; it only records whether it is held, for your code to read from `IsRightClickDown` |

- All three actions must be in the same Action Map, named `UI` by default and set by Input Action Map Name.
- That map must be enabled: the manager only listens and does not enable it for you.
- `Assets/Input/AnimSimulatorDemoInput.inputactions` in the sample is already set up; you can copy its settings.
- If the cursor stays still and the actor is loaded or shown again under it, the action list expands by itself and a click works right away.

### ⚠️ Player Camera

**This field must point at the camera that renders the actor**; it decides three things at once:

1. **Which camera the click raycast comes from** —— without a camera no click ever hits anything and nothing anywhere responds.
2. **Where the anim action list UI (tip circle) is placed** —— the action player's world position is projected to the screen by this camera and converted into canvas space.
3. **How many degrees a rotate operation turns** —— the angle is computed on this camera's screen image.

Left empty it falls back to `Camera.main`, that is, **the one tagged `MainCamera` in the scene**. If the tag is missing, both sources fail at once, and coordinate conversion degrades to "treating world coordinates as screen pixels" —— world coordinates in 2D projects are usually single digits, so **all tip circles collapse into a tiny cluster at the bottom left of the screen, less than a pixel apart**.

The symptom looks very much like "wrong anchors / pivot on the UI prefab" and easily sends you in the wrong direction, so since 2.6.4 the manager warns right away at startup if both sources are empty, and `com.ale.toolkit` also reports once for that Canvas. **If all tip circles pile up in a corner, check here first; do not touch the UI prefab first.**

> Projects with multiple cameras / split screen / RenderTexture should specify it explicitly all the more: `Camera.main` picks only the tagged one, which may not be the one rendering the actor.

![alt text](Docs~/image-71.webp)

- All objects in the scene are shown in the Hierarchy panel; blue objects are prefabs. Right-click a prefab in the scene and choose [Prefab > Select Asset] to quickly find and select the source file of the prefab in the Project panel.

## Asset folder paths

![alt text](Docs~/image-72.webp)

- The locations of background and actor assets are configured in AnimSimulatorConfig. Only art assets registered under the specified addresses can be configured and used in the Anim Simulator system.
  - BackgroundAddressableFolder: the **Addressable address prefix** of background assets.
  - ActorAddressableFolder: the **Addressable address prefix** of actor assets.
- ⚠️ These two take **Addressable addresses**, not asset paths on disk. Loading builds the full address as `prefix + name + .prefab`, **so they must end with `/`**.
  - The address can be completely unrelated to the asset path: when you register a folder in Addressables, its entry address is the prefix of the addresses of all assets under it. For example, if the demo sample folder is registered with the address `AnimSimulator`, the address of `Assets/Actors/Koharu/Koharu.prefab` inside it is `AnimSimulator/Assets/Actors/Koharu/Koharu.prefab` —— so the prefix is `AnimSimulator/Assets/Actors/`.
  - There is a ready-made button for this step for the demo sample: **[Register sample in Addressables]** in the Welcome window (menu `Tools > Ale Toolkit > Anim Simulator System > Welcome`) registers the sample folder in the Addressables default group and sets the address to `AnimSimulator`, matching the default values of both fields. This section appears only when `ATK_ADDRESSABLE` is enabled and Addressables is installed.
  - Organize a real project as you see fit. We suggest keeping the assets themselves sorted under `Assets/ProductAssets/AnimSimulator/{Actors,Backgrounds}/`, registering both folders in Addressables and changing the prefixes here to the corresponding addresses.

## Anim action player settings

Settings related to anim action players; here you can replace the UI style of the action list.
![alt text](Docs~/image-73.webp)

- Ui Anim Action List Prefab: the UI prefab of the anim action list. Replace it with your own UI prefab to change the UI style of the anim action list.
  - Click the configured file on the right to quickly find the source file of the current prefab in the Project panel.
  - We suggest putting newly made UI prefabs in the Assets/ProductAssets/AnimSimulator/UI/ folder, organized by category.
  - We suggest copying the whole AnimActionList folder, since a UI prefab usually comes with related resources such as UI animations and effects; this keeps the prefab's related resources complete.

- Replace the UI style by editing the copied new UI prefab: swap images, adjust layout, change animations and so on.
  - The UI of a single anim action entry is made in the UIAnimActionListBox prefab; edit it there.
  - Then assign the UIAnimActionListBox prefab to the Cell Prefab field of the `UIAnimActionScrollList` component, on the `CircularScrollingList` object of the UIAnimActionList prefab. The parameters are explained in [Anim action list UI: building and troubleshooting](#anim-action-list-ui-building-and-troubleshooting).

## Actor skin group settings

Settings related to actor skin groups; here you can replace the UI style of the skin list.
![alt text](Docs~/image.webp)

- Ui Anim Actor Skin Group List Prefab: the UI prefab of the actor skin group list. Replace it to change the UI style.
  - Click the configured file on the right to quickly find the source file of the current prefab in the Project panel.
  - We suggest putting newly made UI prefabs in the Assets/ProductAssets/AnimSimulator/UI/ folder, organized by category.
  - We suggest copying the whole AnimActorSkinList folder, since a UI prefab usually comes with related resources such as UI animations and effects; this keeps the prefab's related resources complete.

![alt text](Docs~/image-1.webp)

- The Ui Anim Actor Skin Group List component is the core component of the actor skin group list.
  - UI Anim Actor Skin Group Tab Prefab: the UI prefab of the actor skin group tab. All tabs are generated from the [actor's skin group configuration](#skin-groups) using this prefab. Replace it to change the UI style.
  - UI Anim Actor Skin Group Tab Root: the root object of the actor skin group tabs. Specifies a child object of the Ui Anim Actor Skin Group List prefab; automatically generated tabs are placed under it. Adjust its position, layout and so on to change the UI style.
  - Scrolling List Skin Group: the scrolling list component of the actor skin group. Usually no change needed.

![alt text](Docs~/image-2.webp)

- The UI Anim Actor Skin Group Tab component is the core component of the actor skin group tab.
  - When making a custom tab UI prefab, we suggest copying this prefab and then changing the UI style.
  - Img Skin Group Icon: the skin group icon. Usually no need to replace it; click the configured object on the right to select it in the Hierarchy and change its size, position, layout, image and so on directly.
  - Img Skin Group Background: the skin group background. Usually no need to replace it; click the configured object on the right to select it in the Hierarchy and change its size, position, layout and so on directly. The icon used is replaced automatically according to the [actor's skin group configuration](#skin-groups).
  - Color Selected: the selected color. Used when the tab is selected. It tints the Img Skin Group Background image directly. White by default, meaning no tint and the image's own color.
  - Color Unselected: the unselected color. Used when the tab is not selected. It tints the Img Skin Group Background image directly. Gray by default, showing the unselected state.
  - Go Is Selected: marker object for the selected state. Activated when the tab is selected. Make frames, effects, tip icons and so on as the marker of the selected state.
  - Go Is Unselected: marker object for the unselected state. Activated when the tab is not selected.
  - Btn Skin Group Tab: the button of the skin group tab. Usually no need to replace it. Adjust the size, position and so on of the button component to change the clickable area.

- The UI Anim Actor Skin Scroll List component is the scrolling list component of the actor skin group, on the ScrollingListSkinGroup object.
  - Cell Prefab: the UI prefab of a single skin option. Replace it with your own to change the style of a single skin option. The list creates the cells as needed; do not place them in Content beforehand.
    - We suggest copying the UIAnimActorSkinBox prefab and then changing the style.
  - Row Pitch Scale: the row pitch multiplier. Row pitch = cell height × multiplier. The default 1 puts rows edge to edge; above 1 opens a gap.
  - Reverse Content Order: reversed order. When ticked, the first skin is at the bottom. Off by default.
  - Reverse Scroll Direction: reversed wheel. Affects only the mouse wheel, not dragging. Off by default.
  - Inertia, elasticity and other scroll feel are set on Unity's native `ScrollRect` component on the same object.

![alt text](Docs~/image-4.webp)

- The UI Anim Actor Skin Box component is the core component of a single skin option in the actor skin group.
  - When making a custom UI prefab for a single skin option, we suggest copying this prefab and then changing the style.
  - Txt Skin Name: text component, the skin name (`TMP_Text`). Usually no change needed. Click the assigned item to quickly select the object in the Hierarchy. Change the text layout, color, size and so on to change the style. The text shown is replaced by Ui Display Skin Name (the display skin name) from the [actor's skin group configuration](#skin-groups).
  - Img Skin: the skin image. Usually no change needed. Click the assigned item to quickly select the object in the Hierarchy. Change the image size, position, layout and so on to change the style. The image shown is replaced by Skin Image (the skin icon) from the [actor's skin group configuration](#actor-prefab).
  - Btn Skin: the button of the skin. Usually no change needed. Adjust the size, position and so on of the button component to change the clickable area.
  - Go Selected Tip: the selected marker object. Activated when this skin option is selected. Make frames, effects, tip icons and so on as the marker of the selected state.
  - Go Unselected Tip: the unselected marker object. Activated when this skin option is not selected.

## Progress bar settings

Settings related to progress bars; here you can replace the UI style of the progress bars.
![alt text](Docs~/image-5.webp)

- Ui Progress Bar View Prefab: the prefab of the progress bar UI view. Replace it with your own UI prefab to change the UI style of progress bars.
  - Click the configured file on the right to quickly find the source file of the current prefab in the Project panel.
  - We suggest putting newly made UI prefabs in the Assets/ProductAssets/AnimSimulator/UI/ folder, organized by category.
  - We suggest copying the whole UIProgressBarView prefab, since a UI prefab usually comes with related resources such as UI animations and effects; this keeps the prefab's related resources complete.
    ![alt text](Docs~/image-6.webp)
  - Ui Groups: groups of the progress bar UI. Configure several progress bar groups as needed, placed at different layout positions.
    - Ui Group Name: the group name. Only used to identify and refer to the group between configuration files. Not shown in the game.
    - Ui Group Root: the group root object. Automatically generated progress bar UI is placed under it. Adjust its position, layout and so on to change the UI style.

### Level progress bar settings

Player operations or other nurturing systems give experience; accumulated experience raises the level, and level-ups usually act as unlock conditions for more anim actions, skins and so on. Experience can also decrease, down to 0; it never lowers the level.
![alt text](Docs~/image-7.webp)

- Ui Level Progress Bar Default: the default level progress bar UI prefab. Replace it with your own UI prefab to change the style of level progress bars.
  - Each level progress bar can also have its own UI prefab to change the style; if not set, the one configured here is used by default.
- Level Exp Curve Configs Default: the default level experience curve configuration. Replace it with your own level experience curve configuration file to change the growth curve of experience needed per level.
  - Each level progress bar can also have its own curve configuration file; if not set, the one configured here is used by default.
  - Level Range Start: start of the level range. From this level on, this growth curve configuration is used. Different growth curves can be configured for different level ranges.
  - Exp Curve Type: the type of the level experience curve. It decides how the experience needed for each level is computed.
    - Linear: linear growth, the experience needed grows by a fixed amount per level. Suits low levels or when you want players to level up quickly. Experience needed = base experience + (level * experience growth rate).
    - Exponent: exponential growth, the amount added per level gets larger and larger. Suits high levels or when you want leveling to get gradually harder. Experience needed = base experience * (level ^ experience growth rate).
  - Exp Base: the base experience. The base value of the experience needed for each level.
  - Exp Growth Rate: the experience growth rate. Depending on the curve type and the current level, it adjusts how much the experience needed per level grows.
- Level Progress Bar Configs: the level progress bar configuration list. Configures all level progress bars.
  - Progress Name: the progress bar name. Only used to identify and refer to it between configuration files. Not shown in the game.
  - Comment: a note. Only for remarks between configuration files. Not shown in the game.
  - Ui Group Name: the UI group name. Adds the progress bar to the specified group. If empty, no progress bar UI is shown, but the progress bar still works. It refers to Ui Group Name in Ui Groups mentioned earlier: the UI object of the level progress bar is created under the Ui Group Root of that UI group.
  - Ui Display Name: the display name. The name of this progress bar that the player sees in the UI. Since 2.2.0 it is a `TextValue`: enter **plain text** in the first line; with `ATK_LOCALIZATION` enabled a "本地化" (Localization) field also appears below to pick a localized entry, falling back to the plain text when it cannot be read.
  - Ui Level Progress Bar: the level progress bar UI prefab. Set a separate level progress bar UI prefab to change the style. If not set, the prefab in Ui Level Progress Bar Default is used.
  - Exp Curve Configs: the level experience curve configuration. Set a separate configuration file to change the growth curve. If not set, the one in Level Exp Curve Configs Default is used.
  - Level Max: the maximum level. Once reached, it no longer levels up.

![alt text](Docs~/image-8.webp)

- The UI Level Progress Bar component is the core component of the level progress bar UI prefab.
  - Txt Name: text component, the name (`TMP_Text`). Usually no change needed. Click the assigned item to quickly select the object in the Hierarchy. Change the text layout, color, size and so on. The text shown is replaced by Ui Display Name of the [level progress bar settings](#level-progress-bar-settings).
  - Slider Progress: the progress slider component. Usually no change needed. Change the slider's size, position, layout and so on. The fill amount is set by the ratio of current experience / experience needed to level up.
  - Slider Tween Base Duration: the duration (seconds) of the smooth change of the slider value. When experience changes, the fill moves smoothly to the new value. The larger the value, the slower the change.
  - Txt Level Number: the level number text. Usually no change needed. Change the text layout, color, size and so on. The text shown is replaced by the current level number.
  - Txt Level: the "Level:" text in front of the level number (`TMP_Text`, optional).
  - Ui Display Level: what the "Level:" text shows. Plain text can be entered; with localization enabled a localized entry can also be chosen, which follows language changes. If neither is filled in, the text box keeps its own text.

### Action progress bar settings

Player operations or item use give progress values, which accumulate. When the progress value reaches the specified amount, an anim action is triggered and the specified progress value is consumed.\
For example, the player can accumulate "happiness" through continuous operations. When "happiness" reaches 100, the character's "dance action" is triggered automatically and the "happiness" is consumed.
![alt text](Docs~/image-9.webp)

- Ui Action Progress Bar Default: the default action progress bar UI prefab. Replace it with your own UI prefab to change the style of action progress bars.
  - Each action progress bar can also have its own UI prefab to change the style; if not set, the one configured here is used by default.
- Action Progress Bar Configs: the action progress bar configuration list. Configures all action progress bars.
  - Progress Name: the progress bar name. Only used to identify and refer to it between configuration files. Not shown in the game.
  - Comment: a note. Only for remarks between configuration files. Not shown in the game.
  - Ui Group Name: the UI group name. Adds the progress bar to the specified group. If empty, no progress bar UI is shown, but the progress bar still works. It refers to Ui Group Name in Ui Groups mentioned earlier: the UI object of the action progress bar is created under the Ui Group Root of that UI group.
  - Ui Display Name: the display name. The name of this progress bar that the player sees in the UI. Since 2.2.0 it is a `TextValue`: enter **plain text** in the first line; with `ATK_LOCALIZATION` enabled a "本地化" (Localization) field also appears below to pick a localized entry, falling back to the plain text when it cannot be read.
  - Ui Action Progress Bar: the action progress bar UI prefab. Set a separate action progress bar UI prefab to change the style. If not set, the prefab in Ui Action Progress Bar Default is used.
  - Progress Value Max: when the current progress value reaches this, the bar is considered full, at 100%.
  - Progress Value Limit: the limit of the progress bar. Once the total progress gained reaches this, the bar no longer increases. This caps the overall number of anim actions that can be played.
  - Action Play Configs: the anim action configuration list. Configures all anim actions of this action progress bar, with their trigger conditions, progress consumed and so on.
    - Action Player Name: the name of the anim action player. Operates on the specified anim action player. The name must be entered in the Action Player Name field of the [anim action player](#anim-action-player).
      - For the [anim action players](#anim-action-player) configured in all [actor prefabs](#actor-prefab), we suggest using one common set of Action Player Name values, so that one name operates the anim action players of all actor prefabs at once.
    - Anim Action Play Type: how the action is played.
      - Auto: automatic. The anim action is triggered automatically when the progress value meets the requirement.
        - While the action player is doing another action, it triggers after that one finishes, without interrupting. Actions that do not end by themselves do not count as busy and are pushed aside: looping actions, and drag / rotate / press actions that were played automatically with no player holding them (a press first goes all the way down). So for action players used by automatic triggers, we suggest only non-looping click actions.
        - While the action player is waiting for the player to pick an action (Select type, list just opened), it triggers after the picked action has finished, or after the player gives up.
        - When the action player is not present (actor not loaded yet, or hidden), it triggers once it appears. The same goes for an actor hidden only with `AnimActor.FadeOut()`: nothing plays and no progress is consumed while hidden, and it triggers after `FadeIn()`.
        - When the action player has no action it can play (all locked by conditions; for random selection, also when the unlocked ones have used up their play limit), it triggers as soon as one unlocks, without waiting for the progress to change again.
        - With several Auto entries, among those whose requirement is met the one with the largest Progress Value Consumed is considered first: if its action player is not present, or has no action it can play, the next one is considered; if it is merely busy, it waits for that one instead of playing a cheaper one. While the actor is hidden, all of them wait. To keep saving up until the expensive one unlocks, put the cheaper one on another progress bar.
        - After triggering and consuming, if the remaining progress still meets the requirement, it triggers again after finishing, consuming one share each time. If the progress did not go down after a trigger (Progress Value Consumed is 0, or the action added the progress back), the next trigger waits until something else changes the progress: actions performed by the player, buttons, loading a save and direct changes from code all count, including changes made while the action is playing; adding more when the progress is already at Progress Value Limit, so that the value stays the same, does not, and neither does progress added by the automatically triggered action itself, or inside its `OnAnimActionStarted` / `OnAnimActionTakeEffect` events. An entry that was passed over at that time because it was locked or not present triggers as soon as it can play, without waiting for the progress to change.
        - If it triggered but failed to play (a wrong animation name and the like), it retries only after the progress changes again, with at least 1 second between attempts.
      - Manual: manual. The anim action is not triggered automatically when the progress meets the requirement; the player has to click the UI button to play it. While the actor is hidden with `AnimActor.FadeOut()`, clicking it plays nothing and consumes no progress.
    - Anim Action Select Type: how the action to play is selected.
      - Select: selected. The player chooses from the anim action list. Clicking the button only opens the list; **progress is consumed and the count recorded only when an action is picked**, and the progress and count are checked once more at that moment: if insufficient it neither plays nor consumes. When triggered automatically there is nobody to pick, so it plays as Random.
        - Any of the following before an action is picked counts as giving up, and you must click the button again to play: moving the cursor away, the list closing, hiding or stopping with `StopAnimSimulator`, the action player being disabled, loading a save, or the same action player playing another action. Hiding only with `AnimActor.FadeOut()` does not count: the list comes back once the actor is shown again and the player can still pick.
      - Order: in order. Plays anim actions one at a time in the configured order.
      - Random: random. Plays anim actions at random from all of them.
    - Action Play Count: play count. The maximum number of times the action can be played; 0 means unlimited. Once reached, the action cannot be played even if the progress meets the requirement.
    - Progress Value Required: required progress value. The progress needed to trigger this anim action.
    - Progress Value Consumed: consumed progress value. The progress consumed after triggering this anim action.
  - Conditions: conditions (since 2.10.0). The progress bar is shown and accumulates only while all of them are met; otherwise it is hidden, keeping its progress without increasing. Empty means unconditional. It is written the same way as the [Conditions](#anim-action-list) of anim actions.

![alt text](Docs~/image-10.webp)

- The UI Action Progress Bar component is the core component of the action progress bar UI prefab.
  - Txt Name: text component, the name (`TMP_Text`). Usually no change needed. Click the assigned item to quickly select the object in the Hierarchy. Change the text layout, color, size and so on. The text shown is replaced by Ui Display Name of the [action progress bar settings](#action-progress-bar-settings).
  - Slider Progress: the progress slider component. Usually no change needed. Change the slider's size, position, layout and so on. The fill amount is set by the ratio of current progress value / Progress Value Max.
  - Slider Tween Base Duration: the duration (seconds) of the smooth change of the slider value. When the progress changes, the fill moves smoothly to the new value. The larger the value, the slower the change.
  - Button: the button that plays the action. It is always enabled, whatever the play type, and only affects entries whose Anim Action Play Type is Manual: once the progress is enough, the player clicks it to play. Adjust the size, position and so on of the button component to change the clickable area.

# Using the Anim Simulator

Using the Anim Simulator system usually takes some setup in Unity: making actor prefabs, placing and configuring anim action players, configuring progress bars, configuring the skin list and so on.

## Actor prefab

The actor prefab must be placed under the actor folder path specified in the [asset folder paths](#asset-folder-paths) of the system configuration before it can be configured and used in the Anim Simulator system.\

![alt text](Docs~/image-75.webp)

- The root object of the actor prefab needs the AnimActor component.
  - AnimActor is the core component of the actor prefab, managing the actor's animation features such as animation states and skins.
  - Animator: the animation controller. Points to the actor's **SpineAnimator**, **Live2DAnimator** or **UnityAnimator**. AnimActor only deals with the common base class of the animation controllers, so **one actor configuration works on all three backends**; switching backend only means swapping this component.
  - State Init List (on the animation controller): the state initialization list. Switching states usually comes with switching animations. The state list and the corresponding animation sets are configured in the Spine Animator / Live2D Animator / Unity Animator component.
  - Base Skins (on the animation controller): the base skin list. The actor's base skins always exist and are never replaced. Usually used for skins of base clothing, body and similar parts. When filling it in, **a dropdown of the skin names the actor has is offered automatically** (Spine takes the skins in the skeleton, Live2D and Unity the skins configured on their animation controllers).

### Skin groups

- Anim Actor Skin Groups: the actor skin group list. Configures all switchable skins of the actor, shown in the UI grouped as configured for the player to pick. Usually used for the actor's outfit system.
  - Skin Group Name: the skin group name. Only used to identify and refer to it between configuration files. The game only shows the icon configured in Skin Group Icon.
  - Skin Group Icon: the skin group icon. Shown in the UI as the representative icon of the group; the player clicks it to select this group.
  - Skin Select Count Max: the maximum number of skins selected. The maximum number of skins applied at once, 0 meaning no limit. For example, in an accessories group several accessory skins can be selected at once; in an eyes group usually only one eye skin can be selected.
  - Is Must Select Skin: a skin must be selected. Whether at least one skin must be selected. For example, in an eyes group one eye skin must be selected; in an accessories group you may select no accessory skin.
  - Default Skin Number: the default skin number. When a skin must be selected, the number of the skin selected by default. Counted from 1.
  - Anim Actor Skins: the actor skin list. Configures all skin options in this group. Each option is one switchable skin.
    - Skin Name: the skin name. Skins on all three backends (Spine / Live2D / Unity) are specified by text names, and **all three use the same naming rules** (folder paths separated by '/'). This name is only used to identify and refer to the skin between configuration files. The name shown in the game is set in UiDisplaySkinName (the display skin name).
      - This field **automatically offers a dropdown of the skin names of the current actor**. When no candidates are available (no animation controller assigned, missing skeleton data, skins not yet configured on Live2D / Unity) it falls back to an ordinary text box that can still be typed in; a filled-in value that is not among the candidates is kept and marked "缺失" (missing), not wiped by the dropdown.
    - Ui Display Skin Name: display skin name. The name of this skin that the player sees in the UI. Since 2.2.0 it is a `TextValue`: enter **plain text** in the first line; with `ATK_LOCALIZATION` enabled a "本地化" (Localization) field also appears below to pick a localized entry, falling back to the plain text when it cannot be read.
    - Skin Image: the skin icon. Shown in the UI as the preview icon of this skin; the player clicks it to switch to this skin.

## Anim action player

![alt text](Docs~/image-77.webp)

- AnimActionPlayer configures the anim actions on the actor's body that the player can operate.
  - Drag the AnimActionPlayer prefab straight into the actor prefab. You can also create an empty object by hand and add the AnimActionPlayer component (the SphereCollider component is usually added automatically). Using the prefab lets you start from already configured components and values and saves setup time.
  - Action Player Name: the name of the anim action player. Only used to identify and refer to it between configuration files.
  - Comment: a note about this anim action player, to help designers identify and tell them apart.
  - Animator: the animation controller. Points to the actor's SpineAnimator / Live2DAnimator / UnityAnimator, which plays and controls the animation. It is usually found and assigned automatically on the prefab; if not, add and configure it manually.
  - Anim Track Default: the default animation track. When this action player triggers an animation and the anim action configuration does not specify a track, this default track is used.
  - Anim Track Sub Default: the default animation sub-track. When this action player triggers an animation and the configuration does not specify a sub-track, this default is used.
  - Anim Track Blend Weight: track blend weight (0~1, default 1.0). How strongly this action player's actions **sit on top of lower tracks**. See [Tracks and blend weight](#tracks-and-blend-weight) below.
  - Play Anim Action Interval Time: minimum interval, the minimum time in seconds between consecutive anim action plays. It prevents the player from triggering actions in rapid succession and playing animations too often, which spoils the effect. Usually about 0.5 s.
  - Stop Anim Action Delay Time: delay before stopping an anim action, in seconds. After the action finishes or the player stops operating, wait this long before stopping it. Usually about 0.5 s, which makes stopping more natural.
  - Anim Action Player Type: the type of anim action player. It decides whether this action player **accepts player clicks** and **who decides which one plays**:

    | Type | On hover | On click | Which one plays |
    |---|---|---|---|
    | Operate (player operated) | Click tip fades in **+ action list unfolds** | Plays the entry currently selected in the list | The player scrolls the list and picks |
    | Random (click for random) | The click tip behaves **exactly like Operate**, but **the list does not unfold** | Draws one at random on the spot and plays it | The system, randomly by weight |
    | ProgressBar (progress bar controlled) | No reaction | Does not accept clicks | Driven by the progress bar configuration |

    - **Random** is available since 2.3.0. It draws only among actions whose **unlock conditions are met** and obeys `Random Type Weight` (random weight) and `Random Type Play Limit` (play count limit) on the anim actions below —— the same draw used by progress-bar-driven random playback. It suits light interactions where "you can click here, but the player does not choose what comes out".
    - The three types can be switched at any time, with nothing to reset after switching.
    - An action player that accepts clicks but has **no playable action** (all its actions are still locked; for Random, also when the unlocked ones have used up their play limits) shows no click tip and does not unfold on hover; the tip appears by itself once an action becomes available.
  - Show Click Tip: on by default. Turned off, this action player's tip circle is **never shown**, not even on hover; the action list and the operation tip played on press are unaffected. Use it for action players that signal "you can click here" some other way, such as a hotspot that changes the cursor icon on hover. It is not the **Interaction points** (`操作点`) entry of the display config: that one is the player's global switch and only covers the idle tip.

### Tracks and blend weight

Several tracks can play at once. When they **drive the same bone**, which one covers which is decided by the **track number**:

> **A track with a larger `EAnimTrack` enum value overrides one with a smaller value.**

So `Action`(900) / `Other`(999) cover base tracks such as `Body`(1) / `Head`(2) —— actions triggered by player operations therefore always win over looping animations such as the actor's idle or breathing, giving the most direct feedback. This guarantee holds on all three backends (Spine applies tracks in ascending order, Live2D applies layers in layer order, Unity applies layer mixer inputs in input index order; the plugin compresses the sparse track numbers into order-preserving compact numbers internally before handing them to each runtime).

**Anim Track Blend Weight** decides "how completely it covers", set on the `AnimActionPlayer`, from 0 to 1:

| Value | Effect |
|---|---|
| 1.0 (default) | Completely covers lower tracks. Identical to the behavior before 2.3.0 |
| 0.5 | Half this action, half the lower track's pose; the motion looks half as large |
| 0 | This action is invisible; the lower track shows unchanged |

Note that the weight only affects **strength**, not **direction** —— a lower track can never cover a higher one, and changing weights does not reverse this.

- **Spine**: goes to `TrackEntry.Alpha`. **With weight 1 the result is fully deterministic**; below 1 there is one inherent Spine behavior to know —— "using this entry as the base pose" (`MixBlend.First`) applies only to Spine's **track 0**, while this system's tracks start from `Body` and track 0 is empty. So **bones that no track has keyed** are mixed with the previous frame's pose rather than starting from the setup pose, approaching rather than holding a value over many frames. If you really need a strict base pose, put the base looping animation on `EAnimTrack.None` (i.e. track 0).
- **Live2D**: goes to `CubismMotionController.SetLayerWeight`. **This Cubism method silently returns for layer 0**, so a weight set there has no effect (it warns once) —— a choice made by Cubism itself, not a rule of Unity's layer mixer; also, drag / rotate / press and reverse playback use the per-frame sampling path, which bypasses the layer mixer, so the weight does not apply to them.
- **Unity**: goes to the weight of the layer mixer input (`SetInputWeight`). Input 0 honors the weight as usual, without the Live2D restriction. Note that **replacement is per Transform, not per property**; see [4. Track → animation layer](#4-track--animation-layer).

### Anim action list

![alt text](Docs~/image-78.webp)

- Anim Actions: the anim action list. Configures all anim action options of this anim action player. Each option is one anim action that can be triggered.
  - Action Name: the action name. Only used to identify and refer to it between configuration files. The name shown in the UI is set in UiDisplayActionName (the display action name).
  - Comment: a note about this anim action, to help designers identify and tell them apart.
  - Ui Display Action Name: display action name. The name of this anim action that the player sees in the UI. Since 2.2.0 it is a `TextValue`: enter **plain text** in the first line; with `ATK_LOCALIZATION` enabled a "本地化" (Localization) field also appears below to pick a localized entry, falling back to the plain text when it cannot be read.
  - Action Icon: the action icon. Shown in the UI as the preview icon of this anim action.
  - Anim Track: the animation track. Distinguishes different types of animation, for easy organization. Animations on different tracks can play at once. Anim Track Default above configures the default track; if none is specified here (set to None), the default is used.
  - Anim Track Sub: the animation sub-track. Distinguishes animations of the same type, for easy organization. Animations on different sub-tracks can play at once. (On Live2D you also have to assign them different layers in the [track mapping](#4-track--layer-mapping).) Anim Track Sub Default above configures the default sub-track; if none is specified here (set to None), the default is used.
  - Show Gizmos: show the wireframe. Whether to show the wireframe of this anim action's interaction range in the Scene view, to help adjust its position and size.
  - Action Operation Type: the action operation type. By which means this anim action is triggered.
    - Click: plays the anim action directly on click.
    - Drag: drag back and forth along the specified direction; used as the progress parameter of animation playback.
    - Rotate: drag around a specified center to rotate; used as the progress parameter of animation playback.
    - Press: while held, animation progress rises to 100%. On release it falls to 0%.
    - During drag / rotate / press, if another animation takes over the same track, both the animation progress and the progress bars pause; once the track is free again it continues from where it was. A drag with settling that has already been released or crossed the threshold is the exception: it does not wait for the track and settles at once. With Start Delay Time set, counting starts only when the animation actually starts playing. If the drag / rotate cursor moved and then stopped during this time, the animation moves to the cursor's position by itself once it gets the track.
  - Action Range: the interaction range of the action. **The diameter of the drag travel**, in meters. Usually about 2.0.
    Note that it is **not the click range** —— whether you can click is decided by the SphereCollider's Radius, and the two are unrelated; in the Scene view the cyan sphere is this one and the orange sphere is the click range.
    - Drag: **the only type that actually uses it**. Dragging from the center along the action direction to the edge of the range (half the travel) raises animation progress to 100%, and dragging back to the center drops it to 0%. Make it larger and a full drag takes a longer distance, so the animation changes more slowly. With Drag From Press Pos on, it is measured from the press position instead; the distance to drag is the same.
    - Rotate: progress is decided by the **angle turned** (see Rotate Mode Angle Range Max below), regardless of how far the cursor is from the center, so this value only needs to be **greater than 0**; 2 and 100 behave the same. With 0, rotation stops working entirely.
    - Click / Press: **this value is not used at all**.
    > ⚠️ **Behavior change**: previously the drag progress conversion missed a division by the radius, which cancelled this value out completely —— whatever you entered, a full 100% always took a fixed 1-meter drag. With the default 2.0 (radius 1 meter) the two calculations happen to be equivalent, so the fault never showed. After the fix, drag actions where it had been changed from 2.0 will feel different and need to be checked again.
  - Action Direction X: the interaction direction of the action, X axis. Rotates the X axis of the interaction direction to adjust it. For example, the default drag direction is vertically upward; this value can be used to change it.
  - Action Direction Y: the interaction direction, Y axis. Rotates the Y axis of the direction to adjust it.
  - Action Direction Z: the interaction direction, Z axis. Rotates the Z axis of the direction to adjust it.
  - Anim Name: the animation name. The animation this action plays, specified by **the name given when the animation was made**, for example "dress-up". All three backends **use the same naming rules** —— one action configuration works for all three. (Spine looks it up by name directly in the skeleton data; Live2D and Unity need it registered in the lookup table of their animation controllers.)
    - Spine looks it up by name in the skeleton data; Live2D looks it up by name in the "动作查找表" (motion lookup table) of Live2DAnimator (Cubism has no API to find a motion by name, so the animation name must first be paired with the motion clip in that table).
  - Damping Time: damping time. Smooths the change of animation progress, in seconds. Usually about 0.05 s, which makes the progress change more natural. A larger value makes the animation react more sluggishly and feel heavier.
  - Is Loop: whether it loops. Whether this anim action should loop. For example, switching from an Idle animation to a Walk animation, both looping, this anim action must be set to loop.
  - Is Reverse: whether reversed. Whether this anim action should play in reverse.
  - Start Delay Time: start delay, in seconds. After the player triggers the anim action, wait this long before the animation starts playing.
  - Linked Anims: linked animations (since 2.9.0). Other animations that **start and stop together** with the main one, each with Anim Name and Anim Track / Anim Track Sub. For when artists split one interaction into several animations, for example "mouth - tentacle thrusting" paired with "torso - mouth - tentacle thrusting".
    - Loop, reverse, speed, start delay and track blend weight all **follow this action**; during drag / rotate / press, the progress the player writes is also written to the linked animations (in proportion to their lengths, so paired animations should have the same length).
    - The tracks of linked animations **must differ from the main animation's**; on the same track they replace each other (a warning appears when the component is selected).
    - When the action ends is decided only by the main animation: one-shot linked animations shorter than the main one finish first on their own, and longer ones are stopped together with it.

    ![alt text](Docs~/image-79.webp)
  - The following two parameters take effect during **random draws**; both kinds of randomness use them: an anim action player of type Random, and Anim Action Select Type set to Random in the [action progress bar settings](#action-progress-bar-settings).
  - Random Type Weight: random weight. The larger the weight, the higher the chance of being drawn. Chance = this anim action's weight / the sum of all anim actions' weights. For example, with two actions, A with weight 10 and B with weight 40, the chance of drawing A is 10/(10+40)=20% and of B 40/(10+40)=80%.
  - Random Type Play Limit: play count limit. The maximum number of times this anim action can be played; once reached it is no longer drawn. 0 means unlimited.
  - Click Mode Anim Play Speed: animation playback speed in click mode. The speed multiplier of this anim action, 1.0 by default.
    > ⚠️ **Do not enter 0**. Speed 0 shows on all three backends as "the animation frozen at the first frame" and **raises no error** (on Spine it is `TrackEntry.TimeScale = 0`, on Live2D Cubism cannot express a pause so it switches to the sampling path stuck at progress 0, on Unity the time cursor no longer advances), leaving an actor that does not move with no clue why. Since 2.3.1 such a configuration **warns once**.
    >
    > Actions whose **progress is driven by the player**, such as drag / rotate / press, do not need it set to 0 either —— they start at normal speed, and then the progress written by the player takes over (Live2D switches to the sampling path, Spine and Unity write the playback time directly).
  - Drag Settle Threshold: settle threshold in drag mode, 0 to 1, 0 by default. 0 keeps the original behavior: the action takes effect only when dragged to the end, and simply ends on release. Above 0, the drag is settled: at or past the threshold the animation **plays to the end by itself and takes effect**; released before that, it **returns to the start by itself** and ends without taking effect. When it settles depends on Drag Settle On Release below. The auto-completed part adds to progress bars as usual, and pressing the action player again during it does nothing; the automatic return does not add.
  - Drag Settle On Release: when the settle happens in drag mode, off by default. Off = the animation completes and takes effect as soon as the drag crosses the threshold, without waiting for release and with no way to cancel, suited to "one tug and it comes off"; on = progress is checked only on release, so nothing takes effect while dragging, even at the end, and dragging back before releasing cancels it, suited to back-and-forth switches such as "past halfway it goes through, otherwise it springs back". Only used when the settle threshold is above 0.
  - Drag Settle Speed: settle speed in drag mode, how much progress per second the automatic completion or return covers, 1.0 by default (the whole animation in one second). For the animation's own speed, enter 1 ÷ animation length in seconds.
  - Drag From Press Pos: measure the drag from the press position, off by default. On = progress follows how far the cursor has moved from **where it was pressed** along the action direction, so it starts from the beginning wherever the action player was pressed, and the animation moves as far as the cursor does. Off keeps the original behavior: progress follows the distance from the cursor to the action player's center, so pressing off-center makes it jump first.
  - Rotate Mode Angle Range Max: maximum angle range in rotate mode, in degrees. When the rotation angle reaches this maximum, animation progress reaches 100%. Set to 360 for full-turn interaction, to 180 for half-turn interaction.
  - Is Anti Clockwise: anticlockwise or not. Whether rotation is performed anticlockwise during rotate interaction.
  - Press Mode Anim Press Speed: animation press speed in press mode. The multiplier of how fast progress rises while pressing, 1.0 by default.
  - Press Mode Anim Release Speed: animation release speed in press mode. The multiplier of how fast progress falls on release, 1.5 by default.
  - Press Mode Anim Action Stop Delay: action stop delay in press mode (seconds). After the press is released and nothing more is done, wait a while before stopping the action.

    ![alt text](Docs~/image-80.webp)
  - Progress Bar Configs: the progress bar configuration list. The progress bars linked to the action, operated on by it.
    - Progress Name: the progress bar name. Specifies the linked progress bar. The progress bar must be configured in the [progress bar settings](#progress-bar-settings) of the system configuration.
    - Progress Modify Value: progress modify value. The amount added to or subtracted from the progress bar when the anim action completes once. A negative value decreases the bar.
  - Conditions: conditions. **The action appears in the anim action list only when all of them are met; empty means unconditional.**

    Since 2.2.0 this uses Ale Toolkit's **Condition System** (`Ale.Condition`), edited inline in the Inspector. The structure is a fixed two levels:

    ```
    Condition (expression)        between groups: AND / OR
    └─ Group                      a group can be negated (NOT); between entries in a group: AND / OR
       └─ Entry                   an entry can be negated (NOT); pick an "evaluator" and fill its parameters
    ```

    - **Group operator / entry operator**: click the `AND` / `OR` button to toggle.
    - **NOT**: tick to negate the result of that group / entry.
    - **Evaluator**: click the dropdown on the entry and choose by category. This plugin provides two (category "动画模拟器", Anim Simulator):

      | Evaluator | Parameters | Notes |
      |---|---|---|
      | 等级进度条-等级 (level progress bar - level) | level progress bar name / comparison / level | Compares with the **current level** of that progress bar. The bar must be configured in the [progress bar settings](#progress-bar-settings) first |
      | 进度条-进度值 (progress bar - progress value) | progress bar name / comparison / progress value | Compares with the **current progress value** of that bar; works for both level and action bars |

      There are five comparison operators: 大于 (greater than) / 大于等于 (greater than or equal) / 等于 (equal) / 小于等于 (less than or equal) / 小于 (less than).

    - The Condition System itself also has three general evaluators, `总是成立` (always true) / `持有标记` (has flag) / `数值比较` (number comparison), which can be used alongside.
    - **To hook up your own game system** (for example "owns a certain item"), write a class marked `[ConditionEvaluator("yourKey")]` implementing `IConditionEvaluator`; the runtime discovers it automatically and it appears in the dropdown, without changing this plugin.

    > **Evaluation always "fails closed"**: a progress bar name not found, no `AnimSimulatorManager` in the scene, missing parameters —— all of these count as **not met**. Before 2.2.0 the implementation counted them as met instead, so a condition with a wrong name failed silently and the action was unlocked out of nowhere.

    > **Unlocking is live**: as soon as the progress bar reading a condition depends on changes, `AnimSimulatorManager` broadcasts once and the action list is re-evaluated, without reopening the list.

    **Using your own data in conditions** (since 2.10.0): state such as poses or clothing is not in this system; inject the data source and evaluators can read it. Notify explicitly once the data changes.

    ```csharp
    // tagSource implements Ale.GameplayTags.IGameplayTagSource; after this, action conditions can use the "持有标签" (has tag) evaluator
    AnimSimulatorManager.Instance.RegisterConditionService<IGameplayTagSource>(tagSource);

    // after the tags change
    AnimSimulatorManager.NotifyConditionInputsChanged();
    ```

### Action events

Since 2.10.0, `AnimActionPlayer` provides two static events shared by all action players:

| Event | When it fires | Good for |
|---|---|---|
| `OnAnimActionStarted` | The action starts playing, any operation type | Recording "has been played", playing sounds |
| `OnAnimActionTakeEffect` | The action takes effect, at most once per play. Click: at the start; drag / press: the first time progress reaches 100% (for drags with settling, when the automatic completion reaches the end), slightly before the last bit is added to the progress bars; rotate: does not fire | Settling results, such as clothing having been taken off |

Releasing before a drag reaches the end or a press reaches the bottom does not fire `OnAnimActionTakeEffect`. Drags with a Drag Settle Threshold are the exception: once past the threshold they complete by themselves and fire it on reaching the end; an automatic return does not fire it. To interrupt an action call `StopCurrentAnimAction()`, which can also stop looping actions.

**When an animation cannot play** (usually a misspelled animation name): that play does not happen, the console warns once, no progress is added, neither event nor the passed callback fires, and the action being played is unaffected. Ordered playback skips it and plays the next one next time.

`PlayAnimActionByType` can take a completion callback. The rules are:

- For the `Select` type the callback waits until the player has picked an action from the list opened this time and that action has finished; if the player gives up it never comes, see the [action progress bar settings](#action-progress-bar-settings) for when giving up happens. You can also pass `canPlaySelected`, to ask once more at the moment of picking whether it may play.
- Each play calls back exactly once. One-shot, drag, rotate and press call back when the action ends; looping actions call back `Stop Anim Action Delay Time` after they start, and the animation keeps looping.
- **You can play the next action directly in the callback**, to chain a combo.
- The callback also fires when an action is interrupted, including calling `StopCurrentAnimAction()`, calling `ClearAllAnim()` on the animation controller (non-looping click actions only), being replaced by a new action, and the action player or actor being disabled or destroyed. In the last two cases playing the next one in the callback does not take: when replaced the new action wins, and after being disabled it could not play anyway. If the old action's callback stops the simulator, the new action does not start either.
- By the time the callback runs, `AnimActionCurrent` is already empty (except for looping actions, which are still playing). To know which action it was, record it with `OnAnimActionStarted` above.

### Anim action list UI: building and troubleshooting

[Anim action list](#anim-action-list) above covers the **data** (which actions are configured on the AnimActionPlayer). This section covers the **UI prefab that shows that data** (`UIAnimActionList.prefab`): the list that fades in when the player moves the cursor onto the character, and is scrolled to choose an action.

The tip circle and the list are repositioned every frame to the action player's position, following camera movement and zoom, window resizing, and body parts moving with bones.

Since 2.0.0 this list changed from the third-party CircularScrollingList to Unity's native `ScrollRect` + the toolkit's virtual scrolling list (`UiwFocusOrderList`). The two are driven completely differently, and **none of the points below existed in the old implementation**; they are new constraints after the rebuild —— when not met, the symptoms are often very confusing (such as "the list is clearly shown but never moves"), so they get a section of their own.

#### Prefab structure

```
UIAnimActionList              ← Animator (fade / open-close animation) + UIAnimActionList script
├─ CircularScrollingList      ← CanvasGroup + ScrollRect + UIAnimActionScrollList
│  └─ Viewport                ← RectMask2D + transparent Image (required, see point ②)
│     └─ Content              ← empty RectTransform, cells are instantiated here by script
├─ CircleClickTip             ← purely visual click tip, takes no part in raycasts
│  └─ ImgCircleClickTip
└─ OperationTip               ← operation tip (since 2.7.0), **its own Animator**, see [Operation tips](#operation-tips) below
   ├─ ClickGroup / DragGroup / RotateGroup / PressGroup
```

- The **node name** `CircularScrollingList` is historical (before 2.0.0 it held a third-party component of the same name); it now holds Unity's native ScrollRect. Do not rename it —— the curves of 5 animation clips (`A_FadeIn` / `A_FadeOut` / `A_ListOpen` / `A_ListClose` / `A_TipOnly`) are **bound by node path names**, and renaming breaks all the open/close animations. Likewise do not move `CircleClickTip` in the hierarchy.
- Showing / hiding the list is driven by the Animator through `Alpha` and `Blocks Raycasts` of the CanvasGroup on `CircularScrollingList`: `A_ListOpen` sets 1, `A_ListClose` / `A_FadeOut` / `A_TipOnly` set 0. **While collapsed the list receives no UI raycasts at all**, on purpose.
- **`A_TipOnly` is a state dedicated to the Random type** (since 2.3.1). It treats `CircleClickTip` **exactly like** `A_ListOpen` (enlarge to 1.55x + continuous rotation), only holding the list's two curves at 0 —— two kinds of action player that are equally "clickable" must give the same click tip visual feedback, differing only in whether the list unfolds.

  So the state machine has five states:

  ```
  A_FadeOut ──TriggerFadeIn──▶ A_FadeIn ──(auto when done)──▶ A_ListClose
                                                               │
                                        TriggerListOpen ◀──────┼──────▶ TriggerTipOnly
                                                │                              │
                                                ▼                              ▼
                                           A_ListOpen ◀──────────────────▶ A_TipOnly
                                    (circle expands + list unfolds)    (only the circle expands)
  ```

  `A_ListOpen` and `A_TipOnly` transition to each other so that sliding the cursor from one kind of action player straight to another switches in place. Both accept `TriggerListClose` to collapse and `TriggerFadeOut` to fade out directly.

  **`A_ListClose` is the idle state, not a hidden state.** After the cursor leaves, both Operate and Random return here —— the tip circle shrinks back to 1.0x, and the slow rotation (`A_CircleRotation`) in a separate layer of the state machine (the `CircleClickTip` layer) keeps running, so the "you can click here" hint remains. What actually makes the tip circle disappear is `A_FadeOut`, triggered when the action player is unbound, while an action is playing, when there is no playable action, or while the actor is hidden, unrelated to hovering.

  > **Add this state to custom UI prefabs.** With an old prefab (no `TriggerTipOnly` parameter) the plugin raises no error; the tip circle of Random action players stays "faded in but not expanded", with one warning the first time it happens.
- The cell prefab (`UIAnimActionListBox.prefab`) is assigned to `Cell Prefab` of `UIAnimActionScrollList`; do not pre-place it as a child in Content —— cells are instantiated and reused on demand by virtual scrolling.
- **New-action badge** (optional, since 2.10.0): put a badge object in the cell and drag it onto `New Mark` of `UIAnimActionListBox`. Whether it shows is decided by `AnimSimulatorManager.IsAnimActionNew`; this system does not record whether an action has been played. After the result changes, call `AnimSimulatorManager.NotifyConditionInputsChanged()` to refresh.

#### Operation tips

**Since 2.7.0**: at the moment the player presses and the action really starts, a finger tip animation matching the action's **Action Operation Type** plays **once** —— one each for click / drag / rotate / press, telling the player "how to operate this action next".

**Why it must have its own Animator.** As soon as the action starts, the manager fades out the whole list (`FadeAnimActionList(player, false)`), and `A_FadeOut` brings the alpha of both the `CircularScrollingList` **and** `CircleClickTip` CanvasGroups to 0. The tip is supposed to play exactly at this moment, and under either of those nodes it would fade away as soon as it started. So `OperationTip` is a third branch on the same level, running its own `AC_OperationTip`, unaffected by the list's open/close state machine.

```
OperationTip                  ← CanvasGroup + Animator(AC_OperationTip)
├─ ClickGroup                 ← Ripple(btn_circle_line) / Dot / Finger
├─ DragGroup                  ← DashLine / ArrowFore / ArrowBack / Finger   ← code rotates Z to the drag direction
├─ RotateGroup                ← DashCircle / RotateOrbit(ArrowCurve + Finger)  ← mirrored on X when anticlockwise
└─ PressGroup                 ← Ring(btn_circle_line) / Dot / Finger
```

- The state machine is `A_TipIdle` (default, all four groups at alpha 0) + four one-shot states, each entered **from AnyState** via `TriggerTipClick` / `TriggerTipDrag` / `TriggerTipRotate` / `TriggerTipPress`, returning to `A_TipIdle` automatically when done. AnyState is used because the four tips are unrelated and can be interrupted and replayed at any time; the five states of `AC_UIAnimActionList` are sustained states of one another, so it has not a single AnyState.
- Each of the four groups **has its own finger**. One finger could not hang under both the drag and the rotate direction roots at once; separating them keeps the four animations completely isolated from each other.
- Every clip **writes the alpha of all four groups** (animating its own and holding the other three at 0). Write Defaults is off on the states, so properties not written stay at their last values —— writing only its own group would leave the previous one visible when switching tip types.

**The direction follows the action configuration:**

- **Drag**: the direction is `Quaternion.Euler(Action Direction X/Y/Z) * Vector3.up` (the same formula `AnimActionPlayer` uses internally for the drag axis, base direction **+Y**), projected into **screen space**, its angle assigned to the Z rotation of `DragGroup`. The `tip_arrow` image is drawn facing +Y, so "drag up" corresponds to 0° with no extra offset.
  > Screen space rather than world space is used to match how rotate operations are judged at runtime (which is in screen space); with a perspective camera, world-space angles would not match what the player sees.
- **Rotate**: when `Is Anti Clockwise` is true, `RotateGroup` is mirrored on X so the finger circles the other way; **the finger itself inside the group is mirrored once more**, otherwise the hand shape would become a left hand.
  > `Rotate Mode Angle Range Max` **does not affect** the tip —— the tip always draws a fixed arc, showing only "which way to turn", not "how many degrees".
- **Click / Press**: no direction, nothing is positioned.

**When no tip plays:**

- **Actions triggered automatically by a progress bar**. The tip is for the person operating; automatic playback has no operator, and drawing a hand would only confuse. The trigger point sits in the manager's mouse-press branch, so automatic playback is naturally not covered.
- **When the action fails to start** (limited by the minimum interval, or no action selected). The tip follows "it really started playing".

> **Keeping an old UI prefab raises no error.** Without `Operation Tip Animator` wired, pressing an action simply plays no tip, with **one warning** the first time. To get this tip set, update the Demo's `UIAnimActionList.prefab`.

#### Configuration points

**① The size of Content is managed by script; do not set it manually, and do not add a Layout Group / Content Size Fitter.**

- **Cell height** comes automatically from the height of the root RectTransform of `Cell Prefab` (60 in the sample).
- **Row pitch** = cell height × `Row Pitch Scale` (row pitch multiplier, on `UIAnimActionScrollList`, default `1.0`). **To adjust how dense the entries are, change this multiplier; there is no need to change the cell prefab's height** —— changing the prefab height also changes the space available to all elements in the cell. A multiplier above 1 adds gaps; below 1 adjacent rows overlap.
  - Needs **`com.ale.toolkit` ≥ 1.7.5**. Changing this value in Play mode takes effect immediately, convenient for tuning side by side.
- **Content height** = number of entries × row pitch **+ padding at both ends**.
- **Padding at both ends** is specific to focus lists: with `Focus Anchor` set to `Center`, the first and last entries must also be able to reach the middle of the viewport, so `(viewport height − row pitch) / 2` is added at the head and tail of Content.
- ⚠️ This needs **`com.ale.toolkit` ≥ 1.7.1**. Below that there is no padding; with only 3 actions Content is just 180px, shorter than the 400px viewport, and ScrollRect decides "nothing to scroll" —— **the entries all crowd at the top of the list and the wheel does nothing**; even with many actions, half a viewport of entries at each end **can never be selected**.
- **The focused entry is strictly centered**: with a `Focus Scale Curve` configured, the visual center of the focused entry coincides with the focus line. This needs **`com.ale.toolkit` ≥ 1.7.5** —— earlier versions put the cell pivot at the top, so enlarged cells grow only downward and the focused entry sits `(scale − 1) × row pitch / 2` below the focus line (exactly 15px at a peak scale of 1.5 and pitch 60).

**② The Viewport must have a "transparent but hittable" Image.**

The native ScrollRect receives the wheel through UI raycasts: the cursor has to hit some Raycast Target before the event bubbles up the parent chain to the ScrollRect. The old CircularScrollingList polled the mouse wheel itself and needed no raycast, so the old prefab has no such image —— it must be added after the rebuild. Both settings are **required**:

- `Image`: `Color` **A = 0**, **`Raycast Target` ticked**
- `CanvasRenderer`: **`Cull Transparent Mesh` not ticked** ← the easiest to miss. When ticked, a graphic with alpha 0 is culled and **loses raycast hits along with it**, so you added it for nothing

Symptom when missed: scrolling works only when the cursor happens to be on some cell's icon or text; scrolling in the gaps between cells does nothing.

**③ The Viewport width must fit the action name label.**

`RectMask2D` clips to the Viewport rectangle, while the action name label **extends to the right** from the cell center (in the sample `ImgNameLabel` reaches +150px). With a Viewport only 100px wide the action name is cut off and only the middle icon remains. The sample uses 500×400 (widened **symmetrically about the center**, so the relative positions of cells and their children are unaffected). When changing the action name layout, remember to check this width too.

**④ The wheel steps by "whole entries": one notch moves one action.**

| Field | Where | Meaning |
|---|---|---|
| `Wheel Rows Per Notch` | UIAnimActionScrollList | **How many entries one notch moves** (`com.ale.toolkit` ≥ 1.7.8). Default 1 = one notch changes the focus by one |
| `Scroll Tween Duration` | UIAnimActionScrollList | **How long one notch takes** (seconds). Default 0.1; 0 restores an instant jump |
| `Reverse Scroll Direction` | UIAnimActionScrollList | **Reverses the wheel direction** (`com.ale.toolkit` ≥ 1.7.7). **Ticked** in the Demo. It only affects the wheel, **not dragging** —— dragging is "grabbing the content", so its direction is naturally right |

⚠️ **`Scroll Sensitivity` (on ScrollRect) has no effect on this list**, since `com.ale.toolkit` 1.7.8. Before that it was "how many pixels per notch", which had to be set by hand to the row pitch so as not to stop between two entries —— while the row pitch is computed as `Cell Prefab height × Row Pitch Scale`, meaning someone had to maintain a duplicate value and remember to sync it whenever `Row Pitch Scale` changed. Now the displacement comes directly from row pitch × notch count, with no second number.

- If you used to set it to `2 × row pitch` to get "two entries per notch", configure `Wheel Rows Per Notch = 2` instead.
- The value **is still taken at runtime and set to 0**, see below —— that is so the ScrollRect does not process the same wheel event again, and has nothing to do with the displacement.

`Clamped` is recommended for `Movement Type`, so that scrolling to either end does not bounce and overshoot.

**"Layout order" and "wheel direction" are two different things; do not confuse them.** The former decides how entries are arranged, the latter which way the wheel turns:

| Field | Controls | Demo value |
|---|---|---|
| `Reverse Content Order` | Whether item 0 is at the top or the bottom | Not ticked (item 0 at the top, the natural configured order) |
| `Reverse Scroll Direction` | Whether the wheel direction is inverted | **Ticked** |

> Since 2.3.1 `Reverse Content Order` has taken over the reversed display of the action list. Before that this plugin did it by flipping the whole data array, so "the Nth item" meant opposite things in the data layer and in the configuration; after moving to a presentation-layer switch the **data indices are unchanged**, and `FocusedIndex` returns the natural index in the configuration.
>
> ⚠️ **To keep the pre-2.3.1 look of "item 0 at the bottom", tick `Reverse Content Order` by hand** (the Demo does not, so it shows the natural order). The two switches are independent; ticking one does not affect the other.

⚠️ **`Scroll Sensitivity` is taken by the list at runtime and set to 0**; this is intentional, not a bug. The reason is that `ScrollRect` and `UIAnimActionScrollList` are on the same GameObject, and `ExecuteEvents` dispatches the wheel event to **all** `IScrollHandler`s on that object —— both receive it. Without zeroing the `ScrollRect` sensitivity, it would first move by its own pixel amount and then the list by whole entries, jittering for a frame and ending up misaligned. After zeroing, the displacement comes entirely from the list and the behavior is unambiguous.

- This only changes the field value at runtime and **does not modify the prefab**; so **reading `scrollSensitivity` as 0 at runtime is normal**; do not conclude from it that "the wheel is broken".
- The value on the prefab is now **only historical and changing it has no effect** (before 1.7.8 it was the step). To change how far one notch scrolls, change `Wheel Rows Per Notch`.
- When scrolling several notches in a row it accumulates on the **target slot**, not the current position —— otherwise each notch would restart from halfway and it would get shorter and shorter.
- The start of a notch is first snapped to the nearest whole entry: normally the start is already aligned and snapping changes nothing; if drag snapping is off and it stopped halfway, one notch also pulls it back onto the grid.

**⑤ Snap alignment after releasing a drag** (`com.ale.toolkit` ≥ 1.7.8).

The semantics of a focus list are "whatever entry it stops on is selected". When dragging stops between two entries there is no clear selection, and the focus scale curve leaves both of them half enlarged. Since 2.3.1 it aligns automatically on release:

| Field | Where | Meaning |
|---|---|---|
| `Snap After Drag` | UIAnimActionScrollList | **Whether to snap on release**. **On** by default. Turning it off hands everything back to ScrollRect (it stays where you let go, the behavior before 2.3.1) |
| `Snap Tween Duration` | UIAnimActionScrollList | **Duration of the snap tween** (seconds). Default 0.15. 0 = align instantly |
| `Snap Velocity Threshold` | UIAnimActionScrollList | **How slow inertia must get before snapping starts** (pixels/second). Default 200 |
| `Inertia` / `Deceleration Rate` | ScrollRect | Inertia itself is still ScrollRect's native one; the list leaves it alone |

- **Inertia is not swallowed**: on the release frame it only records "snap pending" and lets ScrollRect's inertia glide as usual, taking over only when the speed decays below the threshold —— so the "flick to skip several entries" feel is kept. A larger threshold = snaps earlier (shorter glide), a smaller one = closer to native inertia, `0` = wait until inertia stops completely. If `Inertia` is off on the ScrollRect, it snaps on release.
  > The reason not to wait for inertia to reach zero naturally: ScrollRect's inertia decays exponentially and is only cleared when `|v| < 1`, a very long tail. That slow creep is meaningless for choosing an action and delays the snap.
- **The snap target is the current focused entry**, not "find another one" —— snapping and `FocusedIndex` use the same inverse calculation, so the **selection does not jump** during alignment; it just moves from "closest to the focus line" to "right on the focus line".
- There is no extra movement at either end: the padding ensures the boundary positions are already on the focus line.

**⑥ The input module of the scene's EventSystem must be wired (the most hidden one).**

This system has **two independent** input paths; be sure to tell them apart first:

| Path | What it goes through | What it handles |
|---|---|---|
| Character interaction | `AnimSimulatorManager`'s `ToolkitInputBinder` + **physics raycasts** (2D first with `Physics2D.GetRayIntersection`, then 3D with `Physics.Raycast`) | Cursor movement, hover fade-in / unfold of the list, click / drag / rotate / press driving animation |
| List interaction | **UI EventSystem** (`GraphicRaycaster` + `InputSystemUIInputModule`) | List wheel, cell clicks |

Character interaction is not triggered through the EventSystem; it only asks it one thing: whether the cursor is over operable UI such as a button or slider (see [When UI covers the actor](#when-ui-covers-the-actor)). So when the EventSystem is broken, **hover unfolding all works, only the list cannot scroll and cells cannot be clicked** —— easily misjudged as a problem of the list itself. Check:

- The `Actions Asset` of `InputSystemUIInputModule` on the EventSystem and the action references such as `Point` / `Left Click` / `Scroll Wheel` must all point to `.inputactions` assets that **really exist** in the project. When a reference points to a deleted asset, the Inspector **still seems to show a name** (such as `UI/ScrollWheel`), but it actually resolves to null, without any error.
- If the scene's `PlayerInput` has `UI Input Module` set, it overrides the module's Actions Asset with **its own** Actions at runtime and remaps references by "action map name/action name". **Both should point to the same asset**, otherwise the remapping can fail entirely and wipe all references to null.
- The Demo scene hit exactly this: the module referenced an `.inputactions` that disappeared together with the Fs plugins (its GUID no longer exists in the project), all ten action references failed to resolve, and not a single UI pointer event was produced. The module and `PlayerInput` now share the sample's own `Assets/Input/AnimSimulatorDemoInput.inputactions`.

#### Troubleshooting table

| Symptom | Most likely cause | How to confirm |
|---|---|---|
| Entries all crowd at the top of the list, the wheel does nothing | ① No padding at the ends (toolkit < 1.7.1) | Check whether Content height ≤ Viewport height |
| The first and last few actions can never be selected, the middle ones are fine | ① Same as above | Scroll to the bottom and see whether the focus reaches the last entry |
| Scrolls only when over a cell, not in the gaps | ② Viewport lacks a hittable Image, or Cull Transparent Mesh is ticked | Check the Viewport's Image and CanvasRenderer |
| Neither wheel nor cell clicks respond, but hover unfolding is fine | ⑥ Broken input module references on the EventSystem | In Play mode check whether the module's `scrollWheel` / `point` are empty |
| Action names invisible, only the middle icon left | ③ Viewport too narrow, clipped by RectMask2D | Widen the Viewport and see whether the label comes back |
| One wheel notch keeps stopping between two entries | ④ toolkit < 1.7.8: the step was the pixel value of Scroll Sensitivity, and if it differs from the row pitch it stops halfway | Upgrade the toolkit; until then, as a stopgap set it equal to Cell Prefab height × Row Pitch Scale |
| One wheel notch skips several entries | ④ `Wheel Rows Per Notch` is greater than 1 | Set it back to 1 |
| Changed Scroll Sensitivity but the wheel distance does not change | ④ Since 1.7.8 it no longer decides the displacement | Change `Wheel Rows Per Notch` |
| The focused entry is clearly low, off the viewport center line | ① toolkit < 1.7.5, the cell pivot is at the top and enlargement grows only downward | Measure whether the offset is exactly (scale − 1) × row pitch / 2 |
| Want to change entry density but can only change the cell prefab height | ① toolkit < 1.7.5, no Row Pitch Scale | Upgrade the toolkit and change the multiplier, not the prefab height |
| After upgrading to 2.3.1 actions show in natural order | ④ `Reverse Content Order` is not ticked on the UI prefab (the duty moved from plugin code to the list; the Demo does not tick it either) | Tick it on `UIAnimActionScrollList` if you want the reverse order |
| Wheel direction is wrong but dragging is right | ④ `Reverse Scroll Direction` is ticked the wrong way | It only affects the wheel; dragging is unaffected |
| Switching entries with the wheel jumps instantly | ④ Scroll Tween Duration is 0, or toolkit < 1.7.2 | Set it to about 0.1 |
| Wheel movement is too slow / sluggish | ④ Scroll Tween Duration too large | 0.1 s is responsive; above 0.2 it feels noticeably sticky |
| Scroll Sensitivity reads 0 at runtime | Normal, the list takes over the wheel as described in ④ | Check whether the value on the prefab is still the row height |
| Stops between two entries after releasing a drag | ⑤ `Snap After Drag` not ticked, or toolkit < 1.7.8 | Tick it; older toolkit versions do not have the field |
| It takes a long time to align after release | ⑤ `Snap Velocity Threshold` too small, the inertia tail drags on | Raise it to 200～400 and try |
| Gets "snapped" the moment you release, cannot flick past a few | ⑤ Threshold too large, or `Inertia` is off on the ScrollRect | Lower the threshold; confirm `Inertia` of the ScrollRect is ticked |
| The selection jumps to another action while snapping | Cannot happen: the snap target is the current focused entry | If it really does, first check whether `Scroll Sensitivity` ≠ row pitch |
| Cells are misplaced / overlapping | Content has a Layout Group or Content Size Fitter | Remove these components and leave positioning to virtual scrolling |
| The list has faded out but still blocks clicks behind it | The open/close animation does not set `Blocks Raycasts` back to 0 | Check the curves of `A_ListClose` / `A_FadeOut` / `A_TipOnly` |
| The click tip of Random action players does not enlarge or rotate, "one size smaller" than Operate's | The UI prefab lacks the `A_TipOnly` state and the `TriggerTipOnly` parameter | Check the console for the warning "没有 TriggerTipOnly 参数" (no TriggerTipOnly parameter) |
| The list also unfolds when hovering a Random action player | The two curves of `CircularScrollingList` in `A_TipOnly` are not set to 0 | Check that `CanvasGroup.Alpha` / `BlocksRaycasts` in that clip are constantly 0 |
| Some action player's tip circle disappears entirely as soon as the cursor leaves (others stay) | The close branch judged it as "does not accept clicks" | Check whether that action player's `Anim Action Player Type` is ProgressBar |
| No operation tip at all when pressing an action | `Operation Tip Animator` not wired on the UI prefab | Check the console for the warning "没有接『操作提示 Animator』" (the operation tip Animator is not wired); update the UI prefab |
| Only one operation type plays no tip | `AC_OperationTip` lacks the corresponding trigger or state | Check that the controller has all four parameters `TriggerTipClick/Drag/Rotate/Press` |
| The tip plays but the previous group's graphics stay on screen | The clip does not hold the other three groups' alpha at 0 (Write Defaults is off on the states) | All four clips must write `CanvasGroup.Alpha` of all four groups |
| The drag tip arrow direction does not match the actual drag direction | The action's `Action Direction X/Y/Z` is not what you expect | The base direction is **+Y**; what `Euler(X,Y,Z) * up` computes is the actual drag axis |
| The rotation tip hand became a left hand | `Operation Tip Rotate Finger` not wired | Anticlockwise mirrors the whole group, so the finger needs one more mirror to keep the hand shape |

#### Runtime self-check snippet

To tell "is it the list or the EventSystem", enter Play mode and run the snippet below. It first checks whether the input module has actions, then synthesizes a wheel event directly for the list —— **if the synthetic event scrolls but the real wheel does not, the problem is definitely on the EventSystem side**.

```csharp
// 1) Does the input module get its actions
var uim = UnityEngine.EventSystems.EventSystem.current.currentInputModule
          as UnityEngine.InputSystem.UI.InputSystemUIInputModule;
Debug.Log($"scrollWheel = {(uim.scrollWheel?.action == null ? "NOT WIRED!" : uim.scrollWheel.action.name)}");
Debug.Log($"point       = {(uim.point?.action == null ? "NOT WIRED!" : uim.point.action.name)}");

// 2) Synthesize a wheel event for the list and see whether Content moves
var scrollRect = /* the ScrollRect on the list */;
var ped = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
{
    position    = RectTransformUtility.WorldToScreenPoint(null, scrollRect.viewport.position),
    scrollDelta = new Vector2(0f, -1f),   // one notch down
};
var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
UnityEngine.EventSystems.EventSystem.current.RaycastAll(ped, hits);
Debug.Log($"Raycast hit {hits.Count}, topmost = {(hits.Count > 0 ? hits[0].gameObject.name : "none")}");
if (hits.Count > 0)
{
    ped.pointerCurrentRaycast = hits[0];
    var handler = UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(
        hits[0].gameObject, ped, UnityEngine.EventSystems.ExecuteEvents.scrollHandler);
    Debug.Log($"Wheel handled by {(handler ? handler.name : "nobody")}, Content = {scrollRect.content.anchoredPosition}");
}
```

How to read it:

- **0 raycast hits** → the list is collapsed (`Blocks Raycasts` is 0), or point ② is not set up.
- **Hit but "handled by nobody"** → the object hit is not in the ScrollRect's subtree (for example a sibling's graphic is blocking on top).
- **Content moves but the real wheel does not** → the list is fine; check the input module in point ⑥.

## Background prefab

The background prefab must be placed under the background folder path specified in the [asset folder paths](#asset-folder-paths) of the system configuration before it can be configured and used in the Anim Simulator system.\
Background prefabs and actor prefabs are actually configured the same way: import Spine / Live2D / Unity animation assets into Unity, make a prefab, and add the AnimActor component with the corresponding animation controller (SpineAnimator / Live2DAnimator / UnityAnimator).\
The distinction is for organizing by category, and so that the system configuration can distinguish the background and actor folder paths to manage resources differently.

## Save data

`AnimSimulatorManager` does not save by itself: levels, progress and outfits only live within the current run by default. To keep them after a restart, use the two methods below; where and when to save is up to you.

| Call | Effect |
|---|---|
| `SaveData()` | Returns an `AnimSimulatorSaveData` that can be handed directly to `JsonUtility` or another serialization library |
| `LoadData(data)` | Reads it all back, replacing the current state, and refreshes the unlock conditions of actions in the same frame |

Attach the script below to any object in the scene and it saves to a file on quit and reads it back next time:

```csharp
using System.IO;
using Ale.AnimSimulatorSystem;
using UnityEngine;

public class AnimSimulatorSaveExample : MonoBehaviour
{
    private static string FilePath => Path.Combine(Application.persistentDataPath, "AnimSimulator.json");

    // Put it in Start: the manager initializes in Awake and is not ready any earlier
    private void Start()
    {
        if (!File.Exists(FilePath)) return;
        var data = JsonUtility.FromJson<AnimSimulatorSaveData>(File.ReadAllText(FilePath));
        AnimSimulatorManager.Instance.LoadData(data);
    }

    // Do not put it in OnDestroy: the actor may already be destroyed by then and the outfits would be incomplete
    private void OnApplicationQuit()
    {
        File.WriteAllText(FilePath, JsonUtility.ToJson(AnimSimulatorManager.Instance.SaveData()));
    }
}
```

What is saved:

- The level and experience of each level progress bar, the progress of each action progress bar, and how many times each entry in its Action Play Configs has been played (only those with Action Play Count configured ever use it).
- For every actor that has appeared, the skins selected in each skin group. Only actors loaded through the manager; for actors you placed in the scene yourself, use `SaveData` / `LoadData` of the `AnimActor` on them.

On loading:

- Actors already present change outfits immediately; those not loaded yet wear the saved skins the moment they appear.
- It is a full replacement, not a merge: progress bars not in the save are reset to zero and actors not in it return to their default outfit. So it can be used directly to switch save slots.
- `UILevelProgressBar.OnLevelNumberChanged` is not fired, so level-up rewards given in that event are not given again.
- Progress already over an automatic trigger threshold triggers as usual.
- Actions currently playing do not stop, but they no longer add progress, so as not to add to the loaded save; actions started after loading add progress as usual.
- Passing `null` or an empty save warns once and leaves the current state unchanged.

When updating the game, saves already shipped match by name, so note:

- ⚠️ Progress Name of progress bars, actor prefab names, Skin Group Name and skin names **no longer match once renamed**, and are treated as deleted. Moving an actor prefab to another folder does not matter, but prefabs of different actors cannot share a name.
- ⚠️ Play counts correspond to the order of Action Play Configs, **so append new entries at the end**.
- Deleted progress bars and skins are skipped. A level above the current cap is clamped to the cap, and experience beyond what a level-up needs levels up as usual.

When to save: on quit, when an action completes, or when switching screens are all fine. Saving inside the level-up event (`OnLevelNumberChanged`) also works; level, experience, consumed progress and play counts are consistent. When one action adds progress to several progress bars at once, saving inside the event includes only the ones already added; to get everything, wait until the next frame to save.

What is not saved: actions being played, which entry is selected in the action list, the play limit of random actions (Random Type Play Limit) and which one ordered playback is at (both restart each time the actor is loaded), and the order in which skins of different groups were put on —— after loading they are stacked in skin group order, which only shows when skins of different groups occupy the same part. The UI display settings save themselves in `PlayerPrefs`, see the next section.

## UI display settings

Since 2.8.0 there is **an eye button at the bottom right** of the screen; clicking it opens a column of settings, clicking again closes it. Each row is, from left to right, "feature name", "visibility switch" and "opacity slider"; switches are all on and opacities all 1.0 by default.

Settings are **saved in `PlayerPrefs`** (six keys, prefixed `AnimSim.Display.`) and remain next time.

The panel is specified by **Ui Display Config Panel Prefab** on `AnimSimulatorConfig`; **leave it empty and none is created** —— old projects upgrading will not suddenly grow a button.

### What each of the three entries controls

| Entry | Visibility switch | Opacity |
|---|---|---|
| **UI** | Alpha of the root `CanvasGroup` goes to 0 + `Blocks Raycasts` set to false (**the Canvas object is not deactivated**) | Alpha of the root `CanvasGroup`, **minimum 10%** |
| **Interaction points** (`操作点`) | Controls whether the tip circle is shown **while idle**. Turned off, it shrinks away when idle, but **the enlarge + fast rotate on mouse hover is completely unchanged** —— that is operation feedback, not a permanent hint | Opacity of the whole tip circle |
| **Operation tips** (`操作提示`) | Whether the finger tip plays when an action is pressed. Turned off, it **does not play at all** and no direction is computed | Opacity of the whole tip set |

> ⚠️ **Opacity is multiplied, not absolute.** When the tip circle fades in, the animation brings the circle image's own `m_Color.a` down to 0.78, and the slider value is applied on top. So a slider at full (1.0) means **keeping the current look**, not "fully opaque".

> **The "UI" visibility switch does not deactivate the Canvas object**; it only sets Alpha to 0 and stops intercepting raycasts. Deactivating the object would also stop the `Update` and coroutines of all components under it and run `OnDisable`/`OnEnable`, which can mess up the state of some components; while zero alpha + no raycasts achieves "invisible and unclickable" just as well.
>
> Activation is only handled by `StartAnimSimulator` / `StopAnimSimulator` —— **two layers each control one thing**: the system level controls activation, the user level opacity and raycasts.

> "UI opacity" is also the **target value of the fade-in animation**. Before, `FadeInUI` hard-coded tweening alpha to 1, so the slider value was wiped back to opaque on every fade-in.

> ⚠️ **The "UI" opacity cannot be dragged to 0; the minimum is 10%** (`AnimSimulatorManager.UiDisplayAlphaMin`). Making it fully transparent would lock you out —— the root Canvas is still active (the visibility switch is still on), and "click anywhere to restore" below **only recognizes the visibility switch and does not apply to opacity**; meanwhile the settings panel itself becomes invisible too, and you could only recover by blindly clicking the bottom right corner from memory.
>
> The clamp is done on the **manager side** (both on write and on read); the slider's minimum on the panel only keeps the feel consistent —— even if someone sets `Alpha Min` back to 0 in the prefab, the UI will not really disappear. **Interaction points and operation tips have no lower limit**: at zero the settings panel is still visible and they can be turned back up at any time.

### How to get the UI back after turning it off

**Clicking anywhere on the screen restores it.** Turning the UI off is for freeing the screen to look at the actor or CG, and one click brings it back afterwards —— so the settings panel itself is inside the controlled Canvas too and disappears with it, without staying on screen in the way.

That click is **swallowed** and not passed on to the actor: otherwise the click meant to "clear the screen and look" would also trigger an action.

Restoring only applies to UI **the player turned off themselves**. UI turned off by `StopAnimSimulator()` is system level and is not brought back by any click —— the two visibility layers are orthogonal, and the final display = both system level and user level true.

**While the settings list is open, clicking anywhere outside the panel closes it**, and that click is not passed on to the actor. The eye button and the settings list count as "inside the panel"; clicking them does not close it —— the former is for the button to toggle itself, the latter is where settings are being changed.

> **While the settings panel is open, character interaction is suspended**; clicking blank areas of the panel does not reach the actor either.

### When UI covers the actor

Your own popups and menus can be placed right in front of the actor: clicking buttons and dragging sliders does not go through to the actor, and the action list does not unfold while the cursor is over them. The rules are:

- Only the **topmost** UGUI element under the cursor counts. If it or one of its parents can respond to click, press or drag (`Button`, `Toggle`, `Slider`, `ScrollRect`, `EventTrigger` and so on, grayed-out ones included), the input belongs to the UI.
- An image or text that cannot itself be operated does not block; the actor responds as usual.
- The action list does not count as UI; it covers the actor's hotspots by design.
- After clicking a progress bar button to open the action list, until an action is picked that button does not count as UI either: clicking again in place picks the action.
- A drag already holding the actor is not interrupted by passing over a button, and releasing over a button finishes it as usual.
- With no `EventSystem` in the scene, this check is not performed.

To stop an operable element from blocking (for example a slider used only for display), remove `Raycast Target` from its images. Operable UI drawn **behind** the actor (for example a full-screen background button) blocks as well; handle it the same way.

To stop the actor responding the whole time a panel is open, or for UI not made with UGUI, set `AnimSimulatorManager.Instance.IsUiCapturingInput` to `true` on open and back to `false` on close. The package's own settings panel also uses this flag and sets it back to `false` when it closes.

### Wiring and fallbacks

Two new fields on the action list UI prefab (the Demo's `UIAnimActionList.prefab` is already wired):

| Field | Points to | When missing |
|---|---|---|
| **Click Tip Idle Root** | `CircleClickTip/ImgCircleClickTip` | Turning off "interaction points" does not make the tip circle disappear while idle (opacity still works), and turning off Show Click Tip on an action player has no effect. Warns once when either happens |
| **Operation Tip Canvas Group** | The `CanvasGroup` on the `OperationTip` node (a new component) | Operation tip opacity has no effect (the visibility switch still works). Warns once |

Keeping an old prefab **raises no error**; that half of the feature just silently does nothing. To enable it fully, update the Demo's `UIAnimActionList.prefab`.

> **Why these two nodes.** `CircleClickTip` is driven entirely by animation, with no C# involved. Comparing the curve bindings of the five clips one by one shows that the animations write `m_LocalScale` / `localEulerAnglesRaw` of `CircleClickTip`, and `localEulerAnglesRaw` / `m_Color.a` of `ImgCircleClickTip` —— exactly **not** writing the former's CanvasGroup alpha or the latter's scale. These two empty channels are just enough, and do not fight the animation over the same property (which would result in what code writes being overwritten the same frame, with no error at all).
>
> Likewise, the CanvasGroups of the four sub-groups of `OperationTip` are written by clips every frame (each clip writes the alpha of all four), and only the **root node** level is empty, so opacity is applied on the root.
