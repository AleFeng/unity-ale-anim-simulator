# AnimSimulatorSystem 动画模拟器系统-使用文档

[简体中文](README.md) · [English](README_EN.md) · [日本語](README_JA.md)

- 返回 [说明文档](../../README.md)

# 📜目录

- [AnimSimulatorSystem 动画模拟器系统-使用文档](#animsimulatorsystem-动画模拟器系统-使用文档)
- [📜目录](#目录)
- [官方教程](#官方教程)
- [示例场景](#示例场景)
- [正式项目的资产布局](#正式项目的资产布局)
- [快速入门](#快速入门)
- [资源导入](#资源导入)
- [动画后端](#动画后端)
  - [启用后端](#启用后端)
  - [Spine 接入](#spine-接入)
    - [一、安装运行时](#一安装运行时)
    - [二、Spine 角色预制体](#二spine-角色预制体)
    - [三、状态与动画](#三状态与动画)
    - [四、Spine 皮肤](#四spine-皮肤)
    - [五、其它](#五其它)
  - [Live2D 接入](#live2d-接入)
    - [一、导入 SDK](#一导入-sdk)
    - [二、Live2D 角色预制体](#二live2d-角色预制体)
    - [三、动作查找表（必填）](#三动作查找表必填)
    - [四、轨道 → 层 映射](#四轨道--层-映射)
    - [五、Live2D 皮肤](#五live2d-皮肤)
    - [六、淡入淡出与层权重](#六淡入淡出与层权重)
    - [七、两条使用约束](#七两条使用约束)
  - [Unity Animator 接入](#unity-animator-接入)
    - [一、无需安装](#一无需安装)
    - [二、Unity 角色预制体](#二unity-角色预制体)
    - [三、动画查找表（必填）](#三动画查找表必填)
    - [四、轨道 → 动画层](#四轨道--动画层)
    - [五、Unity 皮肤](#五unity-皮肤)
    - [六、淡入淡出与透明度](#六淡入淡出与透明度)
    - [七、三条使用约束](#七三条使用约束)
    - [八、动画过渡](#八动画过渡)
  - [播放倍率](#播放倍率)
- [系统配置](#系统配置)
  - [动画模拟管理器](#动画模拟管理器)
  - [资源文件路径](#资源文件路径)
  - [动画动作播放器 配置](#动画动作播放器-配置)
  - [动画角色皮肤组 配置](#动画角色皮肤组-配置)
  - [进度条 配置](#进度条-配置)
    - [等级进度条 配置](#等级进度条-配置)
    - [动作进度条 配置](#动作进度条-配置)
- [动画模拟器 使用](#动画模拟器-使用)
  - [角色预制体](#角色预制体)
    - [皮肤组](#皮肤组)
  - [动画动作播放器](#动画动作播放器)
    - [轨道与混合权重](#轨道与混合权重)
    - [动画动作列表](#动画动作列表)
    - [动作事件](#动作事件)
    - [动画动作列表UI 制作与排错](#动画动作列表ui-制作与排错)
      - [预制体结构](#预制体结构)
      - [操作提示](#操作提示)
      - [配置要点](#配置要点)
      - [排错速查](#排错速查)
      - [运行期自检片段](#运行期自检片段)
  - [背景预制体](#背景预制体)
  - [存档](#存档)
  - [UI 显示配置](#ui-显示配置)
    - [三条配置各自控什么](#三条配置各自控什么)
    - [关掉 UI 之后怎么回来](#关掉-ui-之后怎么回来)
    - [接线与降级](#接线与降级)

# 官方教程

2D美术资源的制作，需要使用Spine或Live2D等，专业的2D动画制作软件来完成。\
官方文档与教程中，会对2D动画制作的流程与功能进行详细介绍。\
建议 学习视频教程 来快速掌握 基本流程 与 使用。\

<span style="color: rgb(255, 255, 0);">**<策划可以跳过这部分>**</span>，直接进入下面的 Unity配置教程。\
但仍建议从 官方教程 来基本了解一下Spine或Live2D的制作流程，理解2D动画美术资源的结构与组成，以便更好地进行 Unity中的配置与使用。

- [Spine 官方网站](https://zh.esotericsoftware.com/)
  - 官方的视频教程。只在 YouTube 提供了英文教程。
  - 可以使用 浏览器翻译插件 翻译中文字幕 进行阅读。
  - 另外，也可以在 [Bilibili](https://search.bilibili.com/all?keyword=Spine) 上查找到相关教程。
- [Live2D 官方网站](https://www.live2d.com/zh-CHS/)
  - 官方的详细文档，详细描述了 Live2D Cubism 的各项功能。
  - 只有 英文 的版本。可以使用 浏览器翻译插件 进行阅读。
- [浏览器 翻译插件](https://microsoftedge.microsoft.com/addons/detail/%E6%B2%89%E6%B5%B8%E5%BC%8F%E7%BF%BB%E8%AF%91-%E7%BD%91%E9%A1%B5%E7%BF%BB%E8%AF%91%E6%8F%92%E4%BB%B6-pdf%E7%BF%BB%E8%AF%91-/amkbmndfnliijdhojkpoglbnaaahippg)
  - 这里提供 微软Edge浏览器 中的翻译插件的安装链接。
  - 另外，在 Google Chrome浏览器 中，也可以找到这款 翻译插件。

# 示例场景

在示例场景中，演示了所有 动画模拟器系统 的功能。可以参考示例场景，来完成各类功能的配置。
例如，动画动作的配置，位置的放置，交互操作的方式，交互范围的大小等。\
动作进度条、等级进度条的配置，等级解锁 动画动作，进度触发 动画动作等。\
换装系统的配置，皮肤的分组，解锁条件，选择方式等。

![alt text](Docs~/image-43.webp)

- 示例场景（Demo）以 **UPM 的 Sample 形式随包分发**，需要先导入才会出现在工程里。
  - 运行示例场景前，工程里要有这些（本仓库之外的全新工程默认不全有）：
    - 安装 `Addressables`、`Input System`、`Localization` 三个包，工程用 URP 渲染管线，`Player Settings > Active Input Handling` 包含 Input System。
    - 在 Ale Toolkit 欢迎窗口启用 `ATK_ADDRESSABLE` 与 `ATK_INPUT_SYSTEM`。
    - 导入 TMP 基础资源：菜单 `Window > TextMeshPro > Import TMP Essential Resources`。
    - 导入样例后，在本插件欢迎窗口点 **[登记样例到 Addressables]**。
  - 导入：菜单 `Window > Package Manager` → 左侧选中 **Anim Simulator System** → 右侧 **Samples** 页 → 点击 `Anim Simulator System Demo` 的 [Import]。
  - 导入后的位置：`Assets\Samples\Anim Simulator System\<版本号>\Anim Simulator System Demo\`
  - 里面有三个示例场景，一个后端一个。打开其中一个，直接 运行游戏 就能在 Game窗口 中看到 动画模拟器系统 的演示内容：
    - `AnimSimulatorSystemDemo_Unity.unity`：**最快上手的一个**。只用 Unity 自带动画，不用装 Spine 或 Cubism，启用 `ASS_UNITY_ANIM` 就能运行。角色是一个小机器人：点头和挥手（点击）、拉天线（拖拽）、转圈（旋转）、按扁（按压），两套涂装与两种头饰，心情攒到 60 自动跳舞；电量攒满后点进度条上的按钮，再点一下原地弹出的动作，手动让它跳舞。配置在 `Config/AnimSimulatorConfig_Robot`。
    - `AnimSimulatorSystemDemo_Spine.unity`：需要先装 Spine 运行时（URP 工程含 `urp-shaders`）并启用 `ASS_SPINE`。
    - `AnimSimulatorSystemDemo_Live2D.unity`：需要先导入 Live2D Cubism SDK、启用 `ASS_LIVE2D`，URP 工程还要做好那三项必需设置。
    - 安装与启用的方法见下面的 [Spine 接入](#spine-接入)、[Live2D 接入](#live2d-接入) 与 [Unity Animator 接入](#unity-animator-接入)。
  - 示例场景显示中文，字体（Noto Sans SC，OFL 授权）随样例带着。为了让安装包小一些，带的是**裁剪版**：GB2312 常用汉字、英文、俄文、假名、常用标点，加上样例自己写到的字。在样例里填了这以外的字（生僻字、多数繁体字、韩文），会显示成方框。
    - 换回完整字体：下载 [完整版 NotoSansSC-Regular.ttf](https://github.com/AleFeng/unity-ale-anim-simulator/raw/main/Assets/Localization/Fonts/NotoSansSC-Regular.ttf)，覆盖样例 `Assets/Fonts/` 里的同名文件（`.meta` 不要动，引用就不会断）。完整版也没有韩文，韩文要另配字体。自己的工程用自己的字体，不受影响。
  - 样例带了多语言字符串表，但不带 `Localization Settings`、语言列表和各语言的字体；要切语言，在自己的工程里建好这些。
  - 示例场景在 Unity 6000.3 + Cubism 5-r.5 下验证过。在 2022.3 上没有验证过；`Koharu` 角色按 5-r.5 制作，装 5-r.4.x 时它引用的两个材质会缺失。

> Sample 是**复制**到 `Assets` 下的，属于你自己的工程资产，可以随意修改，不会被包升级覆盖。反过来，包本体位于 `Packages\com.ale.animsimulatorsystem\`，不要把游戏资产放进去。

<video controls="" poster="" src="https://github.com/AleFeng/unity-ale-anim-simulator/raw/main/Docs/Movie_004.mp4" ></video>

- 示例视频
  - 上面播不出来时，点击 [视频文件](https://github.com/AleFeng/unity-ale-anim-simulator/raw/main/Docs/Movie_004.mp4) 下载后观看。

![alt text](Docs~/image-51.webp)

- 示例场景的配置
  - 示例场景里那套 动画模拟器 的完整配置，具有很多参考价值。
    ![alt text](Docs~/image-52.webp)
  - 在场景的AnimSimulatorManager预制体上，配置了AnimSimulatorConfig(动画模拟器配置)的文件，上面对 背景、角色、动画动作的播放器、皮肤组、等级进度条、动作进度条等项目，做了详细的配置。
    ![alt text](Docs~/image-60.webp)
  - 在角色的预制体上，配置了多个 动画动作的播放器，用于指定 角色身上每个位置 可以播放的 动画动作。例如，在头部配置摸头的动画，在身体配置空闲与走路的动画。之后通过玩家操作，在不同的动画之间进行切换与操作。

# 正式项目的资产布局

上面的示例场景 仅作为功能的演示，导入后归你的工程所有、可以随意改动。但**不建议直接在 Sample 目录里长出正式内容**——`Assets\Samples\` 是 Package Manager 的导入落点，重新导入或升级包时容易被覆盖或产生重复副本。正式的游戏资产请另建目录存放。

![alt text](Docs~/image-11.webp)

下面是一份**建议布局**（不是既存目录，需要自己建）。它与本文档其余章节的示例路径一致，照着摆能少改几处配置：

- 动画模拟器管理器：`Assets\Resources\Managers\AnimSimulatorManager.prefab`
  - 放在 `Resources` 下，是为了让它能被随场景加载；也可以直接把该预制体拖进启动场景。
- 角色预制体：`Assets\ProductAssets\AnimSimulator\Actors\`
- 背景预制体：`Assets\ProductAssets\AnimSimulator\Backgrounds\`
- UI 预制体：`Assets\ProductAssets\AnimSimulator\UI\`
- 动画模拟器配置文件：`Assets\ProductAssets\AnimSimulator\Config\AnimSimulatorConfig.asset`

> 角色与背景的文件夹路径**必须与 AnimSimulatorConfig 里配置的一致**，否则按地址加载会找不到资产。改法见下面的 [资源文件路径](#资源文件路径) 一节。

# 快速入门

通过最简洁的流程，快速熟悉 动画模拟器系统。\
而关于 详细的配置方法，会在之后的教程中 逐一进行解说。

![alt text](Docs~/image-43.webp)

- 打开示例场景。
  - 按上面 [示例场景](#示例场景) 一节的步骤，先从 Package Manager 的 Samples 页导入 Demo。
  - 打开导入后的 `Assets\Samples\Anim Simulator System\<版本号>\Anim Simulator System Demo\` 里的示例场景。没装 Spine 或 Cubism 的，打开 `AnimSimulatorSystemDemo_Unity.unity`。
  - 在示例场景中，可以直接点击运行游戏，测试 动画模拟器系统 的功能。

![alt text](Docs~/image-61.webp)

- Spine或Live2D 动画资源的导入。
  - 首先需要将 美术制作好的Spine或Live2D的动画资源，导入到Unity中，并制作成 预制体。
  - Spine或Live2D 动画资源的导入 与 预制体的制作方法，见下面的 [资源导入](#资源导入) 一节。
    ![alt text](Docs~/image-62.webp)
  - 动画角色的预制体，需要能按 AnimSimulatorConfig(动画模拟器配置)的 `ActorAddressableFolder` 这个 **Addressable 地址前缀**取到——演示样例登记后是 `AnimSimulator/Assets/Actors/`（欢迎窗口有一键登记按钮），正式项目改成自己资产的地址即可，改法见下面的 [资源文件路径](#资源文件路径) 一节。
  - 动画资源的文件 一般会有很多，建议在 Actors 文件夹中 再新建一个文件夹，放置每个角色的 动画资源与预制体，并按照 角色的分类进行 命名与整理。

![alt text](Docs~/image-64.webp)

- 挂载 AnimActor组件。
  - 双击刚制作好的 角色预制体，打开 预制体编辑模式。
  - 在 Hierarchy面板中 选中 角色预制体的 根物体，在 Inspector面板中 点击 [Add Component]按钮，添加 AnimActor组件。
  - 将角色的动画控制器（Spine 角色是 **SpineAnimator**，Live2D 角色是 **Live2DAnimator**，用 Unity 自带动画的角色是 **UnityAnimator**），拖拽到 AnimActor组件的 **Animator(动画控制器)** 栏中。组件一般会 自动寻找并挂载，可以再次确认。

![alt text](Docs~/image-63.webp)

- 放置 AnimActionPlayer(动画动作播放器)。
  - 将 Demo 中的 `Assets\UI\AnimActionPlayer\AnimActionPlayer.prefab` 预制体（导入 Sample 后位于 `Assets\Samples\Anim Simulator System\<版本号>\...` 下），拖拽放置到 角色预制体中。
  - 把它的 Position(位置)改到要交互的部位，例如图中的 [0,2,0]。预制体自带的位置在画面之外，不改就看不到提示圈。
  - 也可以自己手动创建空物体，并挂载 AnimActionPlayer组件 与 SphereCollider组件 来完成。只是通过预制体的方式，能够直接使用 已经配置好的 组件与参数，节省了配置的时间。
  - 将角色的动画控制器（SpineAnimator / Live2DAnimator / UnityAnimator），拖拽到 AnimActionPlayer组件的 **Animator(动画控制器)** 栏中。组件一般会 自动寻找并挂载，可以再次确认。

![alt text](Docs~/image-65.webp)

- 配置 AnimActionPlayer(动画动作播放器)。
  - 通过 SphereCollider组件的 Radius(半径)参数，来调整 玩家进行交互操作的 范围大小。
    - Center(中心)参数，可以调整 交互范围 的位置。一般默认保持[0,0,0]即可。
  - 将 AnimActionPlayer组件的 Anim Action Player Type(动画动作播放器类型)设置成 Operate(操作)。表示这个 动画动作播放器 是通过玩家操作 来触发动画动作的，玩家在操作时会有一个选择列表 来选择想要触发的 动画动作。
    - 若希望「点一下就随机播一个、不铺开列表」，改设成 Random(点击随机) 即可，其余配置不变。

![alt text](Docs~/image-66.webp)

- 添加 动画动作。
  - 在 AnimActionPlayer组件的 Anim Actions(动画动作列表)中，点击右下角的[+][-]按钮，在列表末尾 增加一个 动画动作条目。
  - 将 Action Name(动作名称)设置成“动作-测试”。这个名称 仅用于配置文件之间的识别与指定。游戏中显示的名称，需要在 UiDisplayActionName(显示动作名称)中进行设置。
  - 将 Action Operation Type(动作操作类型)设置成 Click(点击)。表示这个 动画动作 是通过玩家点击 来触发的。
  - 在 **Anim Name(动画名称)** 栏中，填写这个动作要播放的动画名，例如“dress-up”。这个名字就是在 Spine 或 Live2D 中制作动画时起的名字（Unity 后端则是动画查找表里登记的名字），**三个后端使用相同的命名规则**。

![alt text](Docs~/image-67.webp)

- 测试 动画动作。
  - 返回到 场景中，点击 AnimSimulatorManager 物体，在Inspector面板中的 Test Actor Name(测试角色名称)栏中，填写之前制作的 Actors文件夹中的 角色预制体的名称，因为放置在文件夹中，所以需要填写文件夹名称+预制体名称，例如 "Actor_Test_1/Actor_Test_1"。Test Actor Reference(角色资产引用)填着的话先清空，它优先于名称（Spine 示例场景里填着）。再勾选下面的 Auto Start Test(自动开始测试)，运行时才会加载它（示例场景里已经勾好）。
    ![alt text](Docs~/image-68.webp)
  - 点击上方最左边的[开始]按钮，运行游戏。在Game面板中，动画动作播放器的位置 会显示一个 白色的提示圈，当光标移到 提示圈范围内时，会显示 配置的动画动作列表。
  - 通过鼠标的滚轮，可以在 动画动作列表中 进行切换。切换到列表的最下方，就会显示出 刚配置的动画动作，鼠标单击 就可以触发这个动画动作的播放。

# 资源导入

在 动画模拟器系统中，通常需要从外部导入 美术制作的资源文件，并在Unity中制作成 预制体。\
例如，角色的Spine动画预制体、皮肤的UI图片、音频文件等。\
具体的导入方法与流程，请参考 [Spine 官方的 spine-unity 文档](https://zh.esotericsoftware.com/spine-unity)（骨骼数据的导入、SkeletonAnimation 预制体的生成、材质与图集的设置）。

> 本节原先链接的是 Fs 框架的《资源导入文档》。本插件已不再依赖 Fs，那份文档也不随本包分发，故改为指向 Spine 官方文档。

# 动画后端

插件支持 **Spine**、**Live2D** 与 **Unity 自带动画** 三个动画后端，**可在同一工程内同时启用**。一个工程里三种角色并存，用哪个后端由角色预制体上挂的是 `SpineAnimator`、`Live2DAnimator` 还是 `UnityAnimator` 决定。

上层的 AnimActor 与 AnimActionPlayer 只与动画控制器的公共基类 `AnimatorBase` 打交道，对具体后端无感。**动画与皮肤都用字符串名指定，三个后端使用相同的命名规则**，因此同一份动作 / 皮肤组配置对三边都成立。

## 启用后端

后端由编译宏控制，在插件的欢迎窗口里开关：菜单 `Tools > Ale Toolkit > Anim Simulator System > Welcome`。

| 宏 | 需要的运行时 | 安装方式 |
|---|---|---|
| `ASS_SPINE` | `com.esotericsoftware.spine.spine-unity`（+ `spine-csharp`） | git URL，经 Package Manager 安装 |
| `ASS_LIVE2D` | Cubism SDK for Unity（≥ Cubism 5 SDK R1 beta2） | **不是 UPM 包**，需从官网下载 `.unitypackage` 手动导入 |
| `ASS_UNITY_ANIM` | 无 | **引擎内置**，无需安装任何东西 |

- 三个宏**可以同时启用**，互不排斥。
- 只装了运行时、没开宏，对应的动画控制器不会参与编译；欢迎窗口会显示运行时的安装状态，开宏时若检测不到运行时会先弹确认。`ASS_UNITY_ANIM` 没有「装没装」这一说，故它的方块里不显示安装状态、也不弹确认。
- 三个都不启用时插件仍能编译，但角色动画无法播放——编辑器加载时会给出提示。

## Spine 接入

### 一、安装运行时

Spine 的 Unity 运行时以 **git URL** 分发（不在 UPM 注册表中），在 `Packages/manifest.json` 里按需添加，或经 Package Manager 的 `Add package from git URL...` 添加：

| 包 | git URL（`#4.2` 为分支，按项目使用的 Spine 版本调整） |
|---|---|
| `com.esotericsoftware.spine.spine-csharp` | `https://github.com/EsotericSoftware/spine-runtimes.git?path=spine-csharp/src#4.2` |
| `com.esotericsoftware.spine.spine-unity` | `https://github.com/EsotericSoftware/spine-runtimes.git?path=spine-unity/Assets/Spine#4.2` |
| `com.esotericsoftware.spine.urp-shaders` | `https://github.com/EsotericSoftware/spine-runtimes.git?path=spine-unity/Modules/com.esotericsoftware.spine.urp-shaders#4.2` |

- `spine-unity` 依赖 `spine-csharp`，两者都要装。
- **URP 工程还需装 `urp-shaders`**，否则 Spine 材质在 URP 下不显示。
- 装好后在欢迎窗口中启用 `ASS_SPINE`。

骨骼数据的导入、`SkeletonAnimation` 预制体的生成、材质与图集设置，见 [Spine 官方的 spine-unity 文档](https://zh.esotericsoftware.com/spine-unity)。

### 二、Spine 角色预制体

- 按 Spine 官方流程把骨骼数据导入 Unity，生成带 **`SkeletonAnimation`** 组件的物体。
  > 本系统**只支持 `SkeletonAnimation`**，不支持 `SkeletonGraphic`（UI 用）与 `SkeletonMecanim`。
- 在该物体上挂载 **`SpineAnimator`**，并配置：
  - **Spine Skeleton Animation**：同物体上的 `SkeletonAnimation`。添加组件时会自动寻找并填入。
  - **Spine State Data**：状态数据列表，见下面的[状态与动画](#三状态与动画)。
- 角色预制体的**根物体**上挂 **`AnimActor`**，把 `SpineAnimator` 拖到它的 Animator 栏。
  > 惯例上 `SkeletonAnimation` + `SpineAnimator` 放在根物体的**子物体**里，`AnimActor` 在根物体上——Demo 的 `Actor_Test_1` 就是这么搭的。放在同一个物体上也能正常工作。

### 三、状态与动画

`SpineAnimator` 的 **Spine State Data(状态数据列表)** 定义「状态名 → 该状态要播的一组动画」，`AnimActor` 的 State Init List 里填的状态名就是在这里定义的。每条状态：

- **State Name**：状态名称，例如 `idle`。
- **Spine Skeleton Animation**（可选）：该状态专用的渲染器。留空则用上面配置的默认渲染器；**填了则该状态的动画会播到这个渲染器上**，用于一个角色由多个 Spine 模型拼成的场合（该渲染器会随状态的启用 / 停用自动淡入淡出）。
  > **两个模型同时显示时，给它们配不同的 Anim Track Sub。** 轨道不区分模型，配成同一条时只有一个会动，控制台会警告一次。动作播放器播在默认模型上，它用的轨道也要和其他模型错开。
- **Spine Anim Datas**：这个状态要播放的动画列表，每条包含：
  - **Anim Name**：动画名，即在 Spine 中制作动画时起的名字。**Spine 侧按名直接在骨架数据中查找，不需要额外的查找表**（这是与 Live2D 的一处差异）。
  - **Anim Track / Anim Track Sub**：动画轨道与子轨道。**Spine 的 `AnimationState` 轨道数不受限制**，本系统的轨道号（`主轨道 × 10 + 子轨道`）无需像 Live2D 那样映射到有限的层；SpineAnimator 内部只做一次<b>保序压缩</b>（把 `Action` / `Other` 这两个大枚举值收敛到紧凑序号），配置与行为都不受影响。
  - **Is Loop / Is Reverse / Speed**：是否循环、是否反向、播放速度倍率。
  - **Start Delay Time**：起播延迟（秒）。
  - **Loop Interval Time Range**：循环间隔（秒）。仅循环动画有效，填非零范围后，每播完一次会在该范围内随机等待一段时间再播下一次——用于眨眼、耳朵抖动这类「偶尔来一下」的动画。

用 `SwitchAnimStateArray` 切换状态时，新旧状态共用的模型一直显示，只换动画；只有旧状态用到的模型淡出，只有新状态用到的淡入。状态名不在列表里时，控制台会警告并列出可用的名称。

角色刚创建就可以增删、切换状态，不必等初始化完成，三个后端都一样：

- `AddAnimState` / `RemoveAnimState`：在 State Init List 的基础上增减，初始状态保留。
- `SwitchAnimStateArray`：取代 State Init List，只用你给的这一组。
- 都在角色的 `Start` 时一起生效。State Init List 要改的话，在增删之前改。

### 四、Spine 皮肤

Spine 的 Skin 是骨架数据里的一等公民，因此**皮肤名直接就是 Spine 中制作时的皮肤名**（含文件夹路径时用 `/` 分隔，例如 `clothes/dress-green`），不需要像 Live2D 那样另做映射配置。

- **Base Skins**：始终显示的基础皮肤，在 `SpineAnimator` 上配置。
- 可切换的皮肤在 `AnimActor` 的[皮肤组](#皮肤组)里配置。
- 运行时，系统把「基础皮肤 + 当前应用中的皮肤」合并成一个名为 `Combined Skin` 的组合皮肤整体套到骨架上，因此**多件皮肤可以叠加显示**（配饰之类的皮肤组把 Skin Select Count Max 设为 0 即可不限数量）。
- 皮肤名字段会**自动列出骨架里可用的皮肤名下拉**，不必手打。

> `SpineAnimator` 另有一个 Spine 专有的 `RepackedSkin()` 方法（把当前组合皮肤重打包成单张图集以减少绘制调用）。它开销较大，一般在换装全部完成后再手动调用，系统不会自动调。

### 五、其它

- **Anim Fade Duration**：模型出现、消失与切换时的淡入淡出时长（秒），三个后端都有，填 0 就不淡。Spine 补间的是骨架的整体透明度 `Skeleton.A`。
- **Is Display On Init**：初始化时就显示。默认关闭——角色初始为透明且非激活，等状态生效后再淡入。勾上后默认模型一开始就是全显，没有进场淡入，退场照常淡出；初始化完成前会先露出一帧初始姿势。
- **进度控制（拖拽 / 旋转 / 按压）在 Spine 侧是原生支持的**：直接读写 `TrackEntry.TrackTime`，不像 Live2D 那样需要走单独的采样通道。
- **反向播放用的是 Spine 官方的 `TrackEntry.Reverse`**，循环时每一遍都从末尾倒回开头。反向播放期间**不触发该动画里的 Spine 动画事件**，这是 Spine 的规定。

## Live2D 接入

### 一、导入 SDK

Live2D Cubism SDK for Unity **不是 UPM 包**：官方以 `.unitypackage` 分发，其中包含专有的 Cubism Core 原生库（开源的 `Live2D/CubismUnityComponents` 仓库既没有 `package.json`、也不含 Core）。因此它无法写进本包的 `dependencies`，只能手动导入。

**先按 Unity 版本选 SDK 版本**，官方下载页默认给的是最新版：

| Unity | Cubism SDK for Unity | 渲染管线 |
|---|---|---|
| 6000.0 及以上 | 5-r.5 | 只支持 URP |
| 2022.3 | 5-r.4.1 | 没有 URP 渲染通道，下面的三项设置不适用 |

5-r.5 在 2022.3 上编译不过（用了 Unity 6 才有的渲染接口）。本插件在上表两种组合下都能编译；2022.3 这一组只验证过编译和自动测试，模型显示没有验证过。

1. 从 [Live2D 官方下载页](https://www.live2d.com/en/sdk/download/unity/) 下载上表对应版本的 Cubism SDK for Unity。
2. 把 `.unitypackage` 拖入工程，导入到 `Assets/Live2D/Cubism/`。导入完成后**关闭并重新打开工程**（官方要求）。
3. 在欢迎窗口中启用 `ASS_LIVE2D`。SDK 自带 `Live2D.Cubism` 程序集定义，本插件会自动引用到。

#### URP 工程的三项必需设置

只针对 Cubism 5-r.5。

三项缺一不可，且**症状互不相同、都不会报错**，照 [官方 URP 导入说明](https://docs.live2d.com/en/cubism-sdk-tutorials/urp-import/) 逐项配好：

| 设置 | 位置 | 漏掉的症状 |
|---|---|---|
| Renderer List 里要有 `CubismURPRenderer.asset`，且**设为 Default** | Universal Render Pipeline Asset | 模型**完全不显示**。注册了多个 Renderer Data 时若它不是 Default，Scene 视图也画不出来 |
| **HDR Precision = 64 Bits**（或索性关掉 HDR） | 同上，`Quality > HDR` 下 | **除 Live2D 模型外满屏漆黑** —— 背景、Spine 角色等在模型绘制前画的东西全被抹掉 |
| 需要位于模型**之后**的东西必须走**不透明队列**（`renderQueue < 2500`） | 该物体的材质 | 它会**盖住 Live2D 模型** |

前两项由编辑器自动检查（2.11.0 起）：每次启动 Unity 或重新编译后，当前构建平台用得到的画质档里有漏配的，会在控制台给出警告和修改位置。渲染器不必就是 `CubismURPRenderer.asset`，在自己的渲染器上添加 `Cubism Render Pass Feature` 也可以。第三项要看具体材质，查不了，仍需自己留意。

后两项都源自 Cubism 的绘制方式，值得说清楚——踩上了很难自己想明白：

- **为什么 HDR 必须 64 位**：Cubism 把模型画进一张**离屏 RT**，再用 `Blend One OneMinusSrcAlpha`（预乘 alpha）把它 blit 回相机颜色缓冲。这张 RT 的格式**从相机颜色格式派生**，而 URP 在「HDR 开 + 32 位精度」下用的是 `B10G11R11_UFloat`——**没有 alpha 通道**。采样出的 alpha 恒为 1，混合式退化成 `dst = src`，于是**整屏被 RT 覆盖**，空白处就是纯黑。改 64 位（`R16G16B16A16`）后 alpha 通道回来，混合才正常。

- **为什么背景要走不透明队列**：Cubism 的绘制通道注入在 **`BeforeRenderingTransparents`**，即在常规透明队列**之前**。任何 `renderQueue >= 2500` 的东西都在它之后绘制，会盖住模型。把背景改到不透明队列（Geometry，2000）即可排到模型之后。

  > 这条同时给出了一条好用的分层规则：**不透明队列 = 排在 Live2D 模型之后，透明队列 = 排在模型之前**。想在角色前面放特效或前景，保持它在透明队列即可。
  >
  > Demo 的背景为此配了专用材质 `M_Backgrounds_Forest_1.mat`（`renderQueue = 2000`）——不能直接改内置的 `Sprite-Unlit-Default`，那是全工程共用的。自己的背景照此办理。
  >
  > **Spine 不受这条约束**：它是普通的 `MeshRenderer`，与背景同在透明队列里按 Z 排序，因此仅靠空间坐标就能得到正确的前后关系。

#### 多相机：由层遮罩决定哪台相机画模型

Cubism 在 URP 下**不看相机的 `Culling Mask`**：每台相机（含相机栈里的 Overlay 相机）都会把场上全部模型画一遍。场景里多一台只渲染 UI 的相机，画面里就会多出一个大小、位置都不对的角色。

挂了 `Live2DAnimator` 的模型已经处理好这一点，**无需任何配置**：模型与普通物体一样，只由 `Culling Mask` 包含它所在层的相机渲染。

- 场景里的角色放在主相机能看到、UI 相机看不到的层（默认的 `Default` 层即可）；要让模型显示在界面里，就把它**连同全部子物体**设到 UI 相机渲染的层。
- 只在运行期生效；没挂 `Live2DAnimator` 的模型不受管理，仍会被每台相机都画一遍。

### 二、Live2D 角色预制体

Live2D 角色预制体的搭法与 Spine 一致，只是组件不同：

- 模型根物体上，除了 Cubism 导入时自带的组件外，还需要 **`CubismFadeController`**（指定模型的 `.fadeMotionList` 资产）与 **`CubismMotionController`**（设置 Layer Count）——它们是 Cubism 播放动作的前提。
- 在默认模型的根物体上挂载 **`Live2DAnimator`**（挂在父物体上的话，这个模型一隐藏动作就停了），并配置：
  - **Live2D Render Controller**：模型的 `CubismRenderController`。本系统以它作为「渲染器」，淡入淡出即补间它的 Opacity。
  - **Live2D Motion Controller**：上面添加的 `CubismMotionController`。
  - **Live2D State Data**：状态名 → 该状态要播的一组动画。与 Spine 的状态数据列表一一对应。
    - 其中的 **Live2D Render Controller**（可选）是该状态专用的模型，留空则用默认的。它要和默认模型并排放，不能放在另一个模型的物体下面，否则 Cubism 会报错。它只决定淡入淡出哪个模型：动作一律由上面那一个 Live2D Motion Controller 播放，**只有控制器所在的模型会动，专用模型显示出来是静止的**（倒放、拖拽、旋转、按压除外）。多个模型同时显示时，各状态的动画要配不同的轨道，并落在不同的层上：只改 Anim Track Sub 不够，还要在[轨道映射](#四轨道--层-映射)里给它们指定不同的层。没配好时控制台会警告一次。
- 根物体上再挂 **`AnimActor`**，把 `Live2DAnimator` 拖到它的 Animator 栏。之后的皮肤组、动画动作播放器配置与 Spine 完全相同。

### 三、动作查找表（必填）

Cubism **没有「按名查找动作」的 API**——motion3.json 导入后会生成一个个散落的 `AnimationClip`，彼此之间没有索引。因此需要在 `Live2DAnimator` 的 **Live2D Anim Clips(动作查找表)** 里，把动画名与动作剪辑一一对应起来。

- **Anim Name**：动画名。动作配置里填的就是这个名字。
- **Clip**：motion3.json 导入后生成的 `AnimationClip`。
- 动画名留空时，会用剪辑自身的资产名兜底，省去手填。
- 重复的动画名会给出告警，后一条被忽略。

### 四、轨道 → 层 映射

本系统的动画轨道号是 `主轨道 × 10 + 子轨道`（例如 Body/0 = 10、Eyes/0 = 40），值域最大到 9990；而 Cubism 的**层（layer）数量很少**，在 `CubismMotionController` 的 Layer Count 上配置。两者必须映射。

**层号即覆盖优先级**：Cubism 的层混合器按层号先后应用，层号大的盖住层号小的。这正是 [轨道与混合权重](#轨道与混合权重) 里「枚举值大的轨道覆盖枚举值小的」在本后端的落点。

在 `Live2DAnimator` 的 **Live2D Track Layers(轨道映射)** 中显式指定「哪条轨道走哪一层」：

- 未显式指定的轨道，自 2.3.0 起**按轨道在 `EAnimTrack` 中的序数自动分层**（钳制在 Layer Count 内）。序数保序，故「高轨道的层号永远不低于低轨道」恒成立；且与播放顺序无关，同一份配置每次都算出同一个层号。
- 层数不够时，序数超出范围的高轨道会被钳到最后一层、互相覆盖，首次发生时**告警一次**——请显式指定映射，或调大 Layer Count。
- **自动分层不看子轨道**：Body/0 与 Body/1 会落到同一层，后播的停掉先播的，控制台会**告警一次**。要让它们同时播，给其中一条显式指定一个空着的层。两条都是你显式指到同一层的，不告警。
- 映射里的层索引若超出 Layer Count，选中组件时 Inspector 就会告警，不必等到运行时才发现。
- **0 号层是层混合器的基准层，权重恒为 1**。需要用轨道混合权重的动画，不要落到 0 号层上。

> **2.3.0 的行为变更**：此前未显式映射的轨道是「按首次播放的先后抢第一个空闲层」，先播 `Action` 再播 `Body` 会让 `Body` 拿到更大的层号、反过来盖住 `Action`，同一份配置还会因玩家操作顺序不同而每次算出不同的层。同时删掉了已无作用的 **Live2d Layer Index Default(默认层索引)** 字段——钳取之后任何轨道都必得到有效层号，不再存在「无空闲层可分配」这回事。

### 五、Live2D 皮肤

**Cubism 没有「皮肤」这个概念**——Spine 的 Skin 是骨架数据里的一等公民，可按名取用并合并；Cubism 只有部件（`CubismPart`）与可绘制对象（`CubismDrawable`）。所以 Live2D 侧的「一件皮肤」是一份**配置出来的映射**，在 `Live2DAnimator` 的 **Live2D Skins** 中定义：

- **Skin Name**：皮肤名。与 Spine 侧使用相同的命名规则（含路径时用 '/' 分隔），这样 AnimActor 上的一份皮肤组配置对三个后端都适用。
- **Part Ids**：该皮肤要显示的部件 ID 列表（即 Cubism Editor 中的部件 ID）。
- **Textures**（可选）：贴图替换，把某个可绘制对象的主贴图换成另一张。用于「同一套部件、不同花色」的场合。

换装时取「基础皮肤 + 应用中皮肤」的并集展开成部件集合，集合内的部件不透明度置 1、其余**被本组件管辖的**部件置 0。**未在任何皮肤里出现过的部件（身体、脸等模型固有部件）不受影响**，不会被误伤。

### 六、淡入淡出与层权重

自 2.8.1 起，Live2D 侧的动作切换是**平滑**的。此前动作播完会在一帧内跳回 idle 姿势——根源是停止路径调用了 `CubismMotionController.StopAnimation`，它同帧断开 Playable 并清空该层的动作淡化表，而 Cubism 的淡化要求**同层至少两条动作**才介入，于是永远无法启动。

淡化分两层，各管各的：

| 场合 | 谁来淡 | 时长由谁决定 |
|---|---|---|
| **同层动作之间**（叠播新动作、播完恢复下面压着的动画） | Cubism 自己交叉淡化（本插件不再在叠播前 Stop，留住上一条当淡出源） | 各 motion 的 `.fade.asset`（`FadeInTime` / `FadeOutTime`，Cubism Editor 导出时设置；motion3.json 没写时导入默认 1 秒，短促互动建议改到 0.2~0.4 秒） |
| **跨层进出**（空层上的第一条动作淡入、动作播完回落到下层） | 本插件用**层权重**补——Cubism 的淡化管不到跨层 | `Live2DAnimator` 上的 **Live2D Layer Fade Duration**（默认 0.2 秒，与 Spine 后端「空动画淡出」一致） |

配套行为：初始化时会把 1 号及以上的空层权重清零（`CubismMotionController.OnEnable` 默认全部置 1，空层满权重会以默认姿势压住基准层）；拖拽 / 旋转 / 按压的采样通道不经层混合器，不参与上述任何淡化（见下一节第 2 条）。

排错：

- **播完仍跳变** → 包版本低于 2.8.1；或同层交叉淡化的资产链路断了——`CubismFadeController` 上没指派 fadeMotionList、`.fade.asset` 与剪辑的 `InstanceId` 事件对不上号、或模型上缺 `CubismParameterStore`。注意资产链路只影响**同层交叉淡化**，跨层回落的层权重淡出不依赖它们。
- **告警「CubismMotionController 未完成初始化」** → 缺 CubismFadeMotionList，或 Animator 上误挂了 AnimatorController（该组件要求 Animator 的 Controller 栏为空）。
- **淡化节奏不合适** → 同层交叉淡化改 `.fade.asset` 的两个时长；跨层进出改 `Live2D Layer Fade Duration`。

### 七、两条使用约束

1. **动作不要动画「模型整体不透明度」**。若 motion3.json 给模型不透明度打了关键帧（导入后表现为剪辑里一条 `CubismRenderController.Opacity` 曲线），它会与本系统的淡入淡出同帧争写。整体淡入淡出请交给系统，动作里不要碰。
2. **进度控制与反向播放走单独的采样通道**。Cubism 没有读写播放进度的 API、播放速度也必须 ≥ 0，因此拖拽 / 旋转 / 按压三种交互，以及反向播放、速度为 0 的场合，改由本插件逐帧采样剪辑来驱动；这条通道**不经过 Cubism 自己的动作淡入淡出**（常规的循环 / 正向播放仍走原生通道，淡入淡出正常）。

   > **反向播放会自己推进**（2.11.0 起）：从末尾按速度倒回开头，循环的到头后从末尾重来，与 Spine / Unity 后端一致。播放途中调用 `SetAnimProgress` 写过进度的，视为由调用方接管，不再自动推进。
   >
   > **「逐帧」是必须的，不是可省的优化。** `AnimationClip.SampleAnimation` 只是一次性写入，而 Cubism 每帧都会重写同一批参数（其它轨道的原生播放、以及 `CubismFadeController` 的动作淡入淡出）。只在进度变化时采样的话，玩家一停手姿势就被打回起始帧。为此 `Live2DAnimator` 实现了 `ICubismUpdatable`，把重采样接进 Cubism 的 LateUpdate 调度，执行序取 `CubismFadeController + 1`——在动作淡入淡出之后落笔才不会被覆盖，在 `CubismRenderController` 之前落笔才会被画进这一帧。
   >
   > 这也是**同一份配置在两个后端表现不同**的一个来源：Spine 侧写的是 `TrackEntry.TrackTime` 这种持久状态，`AnimationState.Apply` 每帧会照着它重摆姿势，天然就停得住。
   >
   > ⚠️ 由此带来一条部署约束：**`Live2DAnimator` 最好与 `CubismModel` 挂在同一个物体上**。`CubismUpdateController` 只登记同物体上的 `ICubismUpdatable`；挂到别处时会回落到组件自身的 `LateUpdate`，与 Cubism 各组件的先后顺序就变成未定义的了。

## Unity Animator 接入

用 Unity 自带的 `Animator` 与 `AnimationClip` 驱动动画。适合 2D 精灵 / 逐帧动画、3D 模型与 UGUI——凡是能被 `.anim` 剪辑驱动的东西都可以。

### 一、无需安装

`Animator`、`AnimationClip`、Playables 都是引擎内置类型，**没有要装的包**。在欢迎窗口里启用 `ASS_UNITY_ANIM` 即可。

想看配好的成品：示例里的小机器人（`Assets/Actors/Robot/`，场景 `AnimSimulatorSystemDemo_Unity.unity`）就是按本节做的，身体动作能平滑过渡，眨眼与笑眼这类换图单独放在眼睛轨道上。

底层实现是 Playables：`UnityAnimator` 在运行时自建一张 `PlayableGraph`（`AnimationLayerMixerPlayable` + 每条轨道一个子混合器，新旧剪辑在里面过渡），经 `AnimationPlayableOutput` 输出到角色的 `Animator`。因此：

> **不需要 AnimatorController。** 状态机在本系统这一层（状态 → 一组动画 → 轨道），再叠一层 AnimatorController 的状态机只会两边争写同一条动画流。

### 二、Unity 角色预制体

- 角色上需要有一个 **`Animator`** 组件作为动画输出的目标。**Controller 栏留空**——填了会被自动置空并告警（见[七、三条使用约束](#七三条使用约束)）。不需要 Avatar，普通物体树即可。
- 挂载 **`UnityAnimator`**，并配置：
  - **Unity Animator**：上面那个 `Animator` 组件。添加组件时会自动寻找并填入。
  - **Unity State Data**：状态名 → 该状态要播的一组动画。与 Spine / Live2D 的状态数据列表一一对应。
    - 其中的 **Unity Animator**（可选）是该状态专用的渲染器，留空则用默认的。用于一个角色由多个模型拼成的场合。多个模型同时显示时，给它们配不同的 Anim Track Sub，否则只有一个会动，控制台会警告一次。
  - **Unity Anim Clips**：动画查找表，见下。
  - **Unity Fade Duration**：切换动画时的过渡时长，默认 0.2 秒，见[八、动画过渡](#八动画过渡)。
- 根物体上再挂 **`AnimActor`**，把 `UnityAnimator` 拖到它的 Animator 栏。之后的皮肤组、动画动作播放器配置与另两个后端完全相同。

### 三、动画查找表（必填）

Unity **没有「按名查找剪辑」的 API**（`RuntimeAnimatorController.animationClips` 要有控制器才有，而且与状态名不是一回事）。因此与 Live2D 一样，需要在 `UnityAnimator` 的 **Unity Anim Clips(动画查找表)** 里把动画名与剪辑一一对应起来。

- **Anim Name**：动画名。动作配置里填的就是这个名字。
- **Clip**：`AnimationClip` 资产。
- 动画名留空时，会用剪辑自身的资产名兜底，省去手填。
- 重复的动画名会给出告警，后一条被忽略。

### 四、轨道 → 动画层

本系统的轨道号（`主轨道 × 10 + 子轨道`）会被压成层混合器的**输入下标**（`主轨道序数 × 10 + 子轨道`，上界 289），与 Spine 侧用的是同一条公式，无需任何手工映射。输入数按需增长。

**输入下标即覆盖优先级**：下标大的后应用、盖住下标小的。这就是 [轨道与混合权重](#轨道与混合权重) 里「枚举值大的轨道覆盖枚举值小的」在本后端的落点。

> ⚠️ **一条与 Spine 的实质差异：替换粒度是「逐 Transform」，不是「逐属性」。**
>
> Unity 的动画层在混合时以**被动到的节点**为单位：高轨道动了某个 Transform，就会把这个 Transform 的**全部通道**（位移 / 旋转 / 缩放）都换成自己的值，哪怕它只给其中一条打了关键帧；它没动到的节点则原样透出低轨道。Spine 的粒度更细，是逐条 timeline 的。
>
> 实际影响：
> - **不同轨道动不同的节点** → 正常共存。这也正是 `EAnimTrack` 的设计（身体 / 头部 / 面部 / 眼睛……本来就是不同节点），常规配法不会踩到。
> - **不同轨道动同一个节点的不同通道**（比如一条只动位移、另一条只动旋转）→ 高轨道会把低轨道那条也一并复位。这种场合请把两者合进同一条剪辑，或改用 [AvatarMask](https://docs.unity3d.com/Manual/class-AvatarMask.html) 思路重新划分节点。

### 五、Unity 皮肤

**Unity 侧同样没有「皮肤」这个概念**，所以与 Live2D 一样，「一件皮肤」是一份配置出来的映射，在 `UnityAnimator` 的 **Unity Skins** 中定义：

- **Skin Name**：皮肤名。与 Spine / Live2D 侧使用相同的命名规则（含路径时用 '/' 分隔），这样 AnimActor 上的一份皮肤组配置对三个后端都适用。
- **Objects**：该皮肤要显示的物体列表。
- **Materials**（可选）：材质 / 贴图覆盖，用于「同一套物体、不同花色」的场合。
  - **Renderer** / **Material Index**：目标渲染器与材质槽位。
  - **Material**：替换 `sharedMaterials[Material Index]`——换的是「用哪个材质资产」，不修改任何资产的内容。
  - **Texture** / **Texture Property Name**：替换贴图（属性名留空用 URP 的 `_BaseMap`，内置管线一般是 `_MainTex`）。它作用在该槽位的**私有材质实例**上（本组件初始化时克隆、销毁时释放），因此既能还原、也不会弄脏磁盘上的 `.mat`。

换装时取「基础皮肤 + 应用中皮肤」的并集，集合内的物体 `SetActive(true)`、其余**被本组件管辖的**物体 `SetActive(false)`。**未在任何皮肤里出现过的物体（身体、脸等角色固有部分）不受影响**，不会被误伤。多件皮肤可以叠加显示。

> ⚠️ **同一个渲染器槽位不要既配材质替换、又配贴图替换**（哪怕来自不同皮肤）。贴图替换要求该槽位常驻私有材质实例，而材质替换会把整个槽位换掉，两者互相驱逐。选中组件时 Inspector 会就此告警。请统一成一种：为每种花色各做一个材质、只用材质替换，或者只用贴图替换。

### 六、淡入淡出与透明度

**Unity Alpha Mode** 决定整体透明度往哪写。默认 `Auto`，依次探测：

| 模式 | 落点 | 适用 |
|---|---|---|
| `CanvasGroup` | `CanvasGroup.alpha`（含父级查找） | UGUI |
| `SpriteRenderer` | 各 `SpriteRenderer.color` 的 alpha | 2D 精灵 / 逐帧动画 |
| `Renderer` | 经 `MaterialPropertyBlock` 写材质色（**Unity Alpha Color Property**，默认 `_BaseColor`，材质没有该属性时自动退到 `_Color`） | 3D 模型 |
| `None` | 不处理 | — |

**美术设的半透明与隐藏会保留。** `SpriteRenderer` 与 `Renderer` 模式写的是「原透明度 × 淡入淡出进度」：透明度 0.4 的影子淡入后仍是 0.4，淡出到 0；`Renderer` 模式下原本关着 `Renderer.enabled` 的渲染器，淡入后仍然关着。原值取自组件第一次接管该渲染器时（精灵的透明度与渲染器是否启用），之后用代码改这两项会在下一次淡入淡出时被写回；3D 的透明度每次现读材质，换装换了材质就用新材质的颜色与透明度，各槽颜色不同的多材质渲染器按槽位分别计算（用的是逐槽属性块，它优先于整个渲染器的属性块：你自己的受击闪白之类要对这种渲染器用 `SetPropertyBlock(block, 槽位)`）。`CanvasGroup` 模式直接把进度写到 `CanvasGroup.alpha`，子物体各自的透明度由 UGUI 相乘保留，该 `CanvasGroup` 自己原来的值不保留。

> ⚠️ **剪辑里不要给透明度打关键帧**（`SpriteRenderer` 颜色的 alpha、`CanvasGroup.alpha`）：它会与淡入淡出同帧争写、互相覆盖。

> ⚠️ **3D 场合：材质必须是透明混合的。** URP Lit 的 Surface Type 若是 Opaque，着色器根本不采 alpha，写了也看不出效果。为此 `Renderer` 模式在透明度归零时会顺带把 `Renderer.enabled` 关掉兜底——否则角色会「以为自己隐藏了却仍然全见」（渲染器与 `UnityAnimator` 同体时，基类的 `SetActive(false)` 那条兜底也不会触发）。

### 七、三条使用约束

1. **Animator 的 Controller 栏要留空。** 填了的话它会自建一张图，与本插件的输出同帧争写同一条动画流，先后没有定义、表现随机。默认（**Unity Clear Controller On Play**）会在起播时自动置空并告警一次；确实要保留控制器的，可以关掉这个开关，那时只出告警、后果自负。
2. **Animator 的三项设置会被自动修正**（**Unity Force Animator Settings**，默认开）：`Apply Root Motion` 关闭、`Culling Mode` 改 `Always Animate`、`Update Mode` 改 `Normal`。三者都与「时间由插件自己驱动」不兼容——根运动会在每次循环回绕时瞬移，离屏剔除会让姿势在回到画面时突然跳一下，固定更新则会让求值与插件的推进脱钩。每项在改动前各告警一次。
3. **不支持 AnimationEvent。** 插件自己持有每条轨道的时间游标并逐帧写入，循环回绕会造出跨整条剪辑的时间区间，动画事件的触发条件因此不成立（插件为此刻意把该区间压成零，以免根运动被同一个问题带偏）。需要「播到某一帧触发点什么」的话，请用动作的单次播放完成回调。

### 八、动画过渡

切换、停止、恢复动画时，姿势会用 **Unity Fade Duration**（默认 0.2 秒）平滑接上，与另两个后端的观感一致。填 0 就是立刻切换。

- **同一条轨道上换动画**：旧的淡出、新的淡入。过渡途中又换第三条，从当时的姿势接着过渡，不会跳。从头重播同一条动画也一样。
- **轨道上原本没有动画**：从下层轨道的姿势淡入；**停下且没有可恢复的动画**：淡出，露出下层。
- **角色刚出现时播的第一批动画直接就位**，不会先露出初始姿势。
- **不超过新动画播一遍所需时间的 30%**，免得短动画一直在过渡。单帧姿势没有时长，用满配置的时长。
- 过渡跟随播放倍率。角色藏起来时暂停；看不见，或 `Time.timeScale` 为 0 时换动画，立刻切换。
- 拖拽、旋转、按压的动画只在起播时过渡，进度始终立刻跟手。

> **带换图或开关的剪辑不过渡，立刻切换。** 指逐帧动画、换表情贴图，以及用剪辑开关物体（`GameObject.m_IsActive`）或组件（`enabled`）、翻转精灵（`flipX` / `flipY`）的。图片没法混合，过渡中会闪出初始图；开关混合时新旧两个部件会同时显示。自己脚本里的勾选项打了关键帧的认不出来，也会提前打开、推迟关闭。
>
> 想让身体平滑、表情照常切换，把换图、开关与翻转放进单独的剪辑，配到面部、眼睛等轨道上。
>
> 剪辑里有没有这类曲线，由编辑器在载入预制体时自动记下。给剪辑**新加**这类曲线后，重新打开一次用到它的预制体再打包。

> ⚠️ **同一条轨道上的剪辑，尽量控制同一批节点。** 某个节点只有新旧其中一条剪辑在控制、下层轨道又正好在动它时，过渡的开头或结尾会跳一小下，幅度是下层姿势与初始姿势的差。

## 播放倍率

`AnimatorBase.PlaybackRate`（2.12.0 起，默认 1）让一个角色的动画整体加速或减速，例如剧情快进时。三个后端都支持，用代码设置：

```csharp
animator.PlaybackRate = 5f;   // 5 倍速，立即生效
animator.PlaybackRate = 1f;   // 恢复原速
```

- 与每条动画自己的 `Speed` 相乘：配了 0.5 的动画在 5 倍下是 2.5 倍。
- 对正在播的和之后起播的动画都生效，切换时姿势不跳变；角色还没激活就设好，它一出场就是这个倍率。
- 起播延迟、循环间隔、单次播放完成的回调、淡入淡出一起跟随，动作播完与回调始终对得上。
- 不大于 0 的值会被忽略。要停住动画请用 `Time.timeScale`。
- 拖拽 / 旋转 / 按压由玩家的操作决定进度，不受影响；Live2D 的物理、呼吸、眨眼也保持原速。
- **Live2D**：加速期间不要另外调用 `CubismMotionController.SetAnimationSpeed`——SDK（到 5-r.5 为止）的这个方法会让动作提前截断，5 倍时只播前五分之一。

# 系统配置

背景、角色预制体的 文件夹路径、动画动作播放器、进度条、皮肤列表的UI样式 等。都可以在 AnimSimulatorConfig(动画模拟管理器配置)文件中进行配置。

![alt text](Docs~/image-69.webp)

- 创建 AnimSimulatorConfig(动画模拟管理器配置)文件。
  - 在 Project面板中，鼠标右键 打开操作菜单，点击 `Create > Ale > AnimSimulator System > AnimSimulator Config` 来创建一个 AnimSimulatorConfig文件。
  - 也可以直接从 Demo 的 `Config\AnimSimulatorConfig`（导入 Sample 后位于 `Assets\Samples\Anim Simulator System\<版本号>\...` 下），直接复制(Ctrl+C、Ctrl+V)一个 AnimSimulatorConfig文件，进行修改使用。

## 动画模拟管理器

![alt text](Docs~/image-70.webp)

- AnimSimulatorConfig，需要配置在 AnimSimulatorManager(动画模拟管理器) 预制体上进行。
  - 将创建好的 AnimSimulatorConfig(动画模拟管理器配置)文件，拖拽到 AnimSimulatorManager预制体的 Inspector面板中的AnimSimulatorConfig栏中，作为它的 配置文件 进行使用。
- 不过，AnimSimulatorManager 预制体上 已经做好了相关的配置，如无需要 <span style="color: rgb(255, 255, 0);">**<可不进行修改>**</span>。

### 开始、结束与切换角色

| 调用 | 效果 |
|---|---|
| `StartAnimSimulatorWithParam("角色")` 或 `("角色\|背景")` | 加载角色与背景，并开始。已经开始的，直接换成新的角色 / 背景 |
| `StartAnimSimulator()` | 只开始：淡入界面，以及之前暂时隐藏的角色与背景 |
| `StopAnimSimulator()` | 结束：淡出后卸载角色与背景 |
| `StopAnimSimulator(false)` | 暂时隐藏：角色与背景留在内存里，再次开始时原样出现。之后不想要了，再调用一次 `StopAnimSimulator()` 就会卸载 |
| 销毁 `AnimSimulatorManager` 所在物体 | 立刻卸载角色与背景，还在加载的作废 |

- ⚠️ **没有开始过、或已经结束时，不响应玩家的点击，进度条也不自动触发动作**。角色是自己摆进场景的，也要调用一次 `StartAnimSimulator()`。隐藏期间进度够了的自动触发，重新开始后会补上。
- 结束时，正在播的动作都会停掉（包括循环动作），并触发各自的完成回调；拖拽到一半的不会留到下次。只是停用 `AnimSimulatorManager` 的话，按住的左键当作松手。你自己的代码仍可以在结束后直接调用接口播动作，所以在完成回调里接播下一个动作的，请先看 `IsAnimSimulatorStarted`，结束后它是 `false`。
- 每个角色换过的衣服会记住：切到别的角色、或结束后再加载它，还穿着原来那件。要在重启游戏后也保留，见 [存档](#存档)。
- 连续加载多个角色时，只有最后要求的那个会出现，与谁先加载完无关。加载途中结束的，角色不会再冒出来；用 `StopAnimSimulator(false)` 结束的，等再次开始时才出现。
- 隐藏期间可以照常切换角色的状态：画面上什么都不会出现，恢复时只出现新状态的模型，它的动画也从那时开始播（一直有别的状态在用的模型除外，新动画当场起播）。直接用 `AnimActor.FadeOut()` / `FadeIn()` 隐藏与恢复的也一样；隐藏期间角色点不动，也不挡住正后方看得见的角色（正等玩家挑动作的播放器除外；中间隔着别的碰撞体的，照旧被它挡住），提示圈与动作列表也收起，恢复后自己回来。
- 当前角色用 `AnimSimulatorManager.Instance.AnimActorCurrent` 取，不用自己到子物体里找：
  - 没有角色、还在加载、已经卸载时是空的；加载途中就隐藏的，再次开始时才有。换角色时先变空，新角色加载好才指向新的。
  - 刚加载出来时它可能还没初始化完。要等它就绪，看 `IsInitComplete`，或订阅 `OnInitComplete`（已经完成的会立即回调）。
  - 暂时隐藏时仍是它。`StopAnimSimulator()` 之后，要等界面淡出完、角色真正卸载了才变空。
  - 只认角色预制体**根物体**上的 `AnimActor`；自己摆进场景的角色不算。
- 自己加载、自己销毁角色的（没有经过管理器），退场时调用动画控制器的 `DestroyAnim(out float delay)`：正在显示的模型一起淡出，等 `delay` 秒后再销毁物体。返回 `false` 表示没有东西要淡出（例如角色刚实例化、还没显示出来），可以直接销毁。不销毁、想接着用的，重新添加或切换状态，或直接 `AnimActor.FadeIn()` 恢复即可；还没初始化完就退场的，初始状态已经不要了，要重新添加或切换状态（只调 `FadeIn()`，出来的是没有动画的默认模型）。改过播放倍率 `PlaybackRate` 的，等待时间要自己除以它。

### 输入

角色的点击与拖拽走 Unity 的 Input System（要启用 `ATK_INPUT_SYSTEM`）。管理器按名字去场景里第一个 `PlayerInput` 的 Actions 里找下面三个动作，名字都在管理器的「操作输入」里改：

| 用途 | 管理器上的字段 | 默认名字 | 动作怎么配 |
|---|---|---|---|
| 光标位置 | Input Action Point Name | `Point` | 类型用 Value 或 Pass Through，Control Type 选 Vector2。用 Pass Through 时勾上 Initial State Check，否则光标动一下之前不知道它在哪 |
| 左键 | Input Action Left Click Name | `Click` | Button、Value、Pass Through 都可以，绑定到鼠标左键、触屏按下这类按键 |
| 右键 | Input Action Right Click Name | `RightClick` | 同左键。本系统自己不用右键，只记下有没有按着，给你的代码读 `IsRightClickDown` |

- 三个动作要放在同一个 Action Map 里，默认叫 `UI`，由 Input Action Map Name 指定。
- 这个 Map 要处于启用状态：管理器只负责接收，不会替你启用它。
- 样例的 `Assets/Input/AnimSimulatorDemoInput.inputactions` 已经配好，可以直接照着配。
- 光标停着不动、角色才加载出来或恢复显示的，动作列表会自己展开，直接点就有反应。

### ⚠️ 玩家相机（Player Camera）

**这一项必须指向渲染角色的那台相机**，它同时决定三件事：

1. **点击射线从哪台相机发出**——取不到相机时任何点击都收不到命中，全场没反应。
2. **动画动作列表 UI（提示圈）摆在哪**——播放器的世界坐标要经这台相机投影到屏幕，再换算进画布空间。
3. **旋转操作转了多少度**——角度按这台相机的屏幕画面计算。

留空时回退到 `Camera.main`，也就是**场景里打了 `MainCamera` 标签的那台**。标签漏打时两个来源同时落空，此时坐标换算会退化成「把世界坐标当屏幕像素」——2D 工程的世界坐标通常是个位数，于是**所有提示圈塌到屏幕左下角一小撮里、彼此相差不到一个像素**。

这个症状极像「UI 预制体的锚点 / 轴心配错了」，很容易往错的方向查，故 2.6.4 起：管理器启动时若两个来源都空会直接告警，`com.ale.toolkit` 也会就该 Canvas 报一次。**遇到「提示圈全堆在角落」先看这里，不要先去动 UI 预制体。**

> 多相机 / 分屏 / RenderTexture 的工程更要显式指定：`Camera.main` 只会挑到打了标签的那一台，未必是渲染角色的那台。

![alt text](Docs~/image-71.webp)

- 场景中的所有物体 会显示在 Hierarchy 面板中，蓝色的物体代表是预制体，鼠标右键 场景中的预制体，点击操作菜单中的[Prefab > Select Asset]就能在 Project 面板中，快速找到并选中 预制体的源文件。

## 资源文件路径

![alt text](Docs~/image-72.webp)

- 背景、角色的资源位置，在 AnimSimulatorConfig 中配置。只有登记在 指定地址下的 美术资源，才可以在 动画模拟器系统中 进行配置与使用。
  - BackgroundAddressableFolder：背景资产的 **Addressable 地址前缀**。
  - ActorAddressableFolder：角色资产的 **Addressable 地址前缀**。
- ⚠️ 这两项填的是 **Addressable 地址**，不是磁盘上的资产路径。加载时按 `前缀 + 名称 + .prefab` 拼成完整地址去取，**因此必须以 `/` 结尾**。
  - 地址与资产路径可以毫无关系：把一个文件夹登记进 Addressables 时，它的条目地址就是这个文件夹下所有资源地址的前缀。例如把演示样例的文件夹登记为地址 `AnimSimulator`，那么它里面的 `Assets/Actors/Koharu/Koharu.prefab` 的地址就是 `AnimSimulator/Assets/Actors/Koharu/Koharu.prefab`——于是前缀写 `AnimSimulator/Assets/Actors/` 即可。
  - 演示样例的这一步有现成按钮：欢迎窗口（菜单 `Tools > Ale Toolkit > Anim Simulator System > Welcome`）的 **[登记样例到 Addressables]**，它会把样例文件夹登记到 Addressables 的默认分组并把地址设成 `AnimSimulator`，与两个字段的默认值正好对上。该区块仅在启用了 `ATK_ADDRESSABLE` 且装了 Addressables 时出现。
  - 正式项目按自己的规划来即可。建议资源本身放在 `Assets/ProductAssets/AnimSimulator/{Actors,Backgrounds}/` 下分类整理，再把这两个文件夹各自登记进 Addressables，把这里的前缀改成对应的地址。

## 动画动作播放器 配置

动画动作播放器 相关的配置，在这里可以替换 动作列表的UI样式。
![alt text](Docs~/image-73.webp)

- Ui Anim Action List Prefab：动画动作列表的 UI预制体。可以替换成 自己制作的 UI预制体，来修改动画动作列表的 UI样式。
  - 点击右侧配置的文件，就可以在 Project面板中，快速找到当前的预制体的源文件。
  - 建议将新制作的UI预制体，放置在 Assets/ProductAssets/AnimSimulator/UI/ 文件夹中，进行分类整理。
  - 建议直接复制整个AnimActionList文件夹，因为UI预制体通常还会制作 UI动画、特效等相关的资源文件，这样能够保持UI预制体的 相关资源文件的完整性。

- 在复制出来的新的UI预制体上，进行修改来完成UI样式的替换。例如，替换图片、调整排版、修改动画效果等。
  - 单个 动画动作的条目UI，是制作在 UIAnimActionListBox 预制体中的，需要在这个预制体上进行修改。
  - 之后，将 UIAnimActionListBox预制体，配置在 UIAnimActionList预制体的 `CircularScrollingList` 物体上，挂载到 `UIAnimActionScrollList` 组件的 Cell Prefab 栏中。各项参数的说明，见 [动画动作列表UI 制作与排错](#动画动作列表ui-制作与排错)。

## 动画角色皮肤组 配置

动画角色皮肤组 相关的配置，在这里可以替换 皮肤列表的UI样式。
![alt text](Docs~/image.webp)

- Ui Anim Actor Skin Group List Prefab：动画角色皮肤组列表的 UI预制体。可以替换这个UI预制体，来修改 UI样式。
  - 点击右侧配置的文件，就可以在 Project面板中，快速找到当前的预制体的源文件。
  - 建议将新制作的UI预制体，放置在 Assets/ProductAssets/AnimSimulator/UI/ 文件夹中，进行分类整理。
  - 建议直接复制整个 AnimActorSkinList文件夹，因为UI预制体通常还会制作 UI动画、特效等相关的资源文件，这样能够保持UI预制体的 相关资源文件的完整性。

![alt text](Docs~/image-1.webp)

- Ui Anim Actor Skin Group List组件，是动画角色皮肤组列表的 核心组件。
  - UI Anim Actor Skin Group Tab Prefab：动画角色皮肤组标签的 UI预制体。所有的Tab标签 都会根据 [角色的皮肤组配置](#皮肤组) 并使用这个预制体来自动生成。可以替换这个UI预制体，来修改UI样式。
  - UI Anim Actor Skin Group Tab Root：动画角色皮肤组标签的根物体。指定 Ui Anim Actor Skin Group List预制体中的一个子物体，自动生成的 Tab标签 就会放置在这个物体下。可以调整这个物体的位置、排版等，来修改UI样式。
  - Scrolling List Skin Group：动画角色皮肤组的 滚动列表组件。通常不需要修改。

![alt text](Docs~/image-2.webp)

- UI Anim Actor Skin Group Tab组件，是动画角色皮肤组标签的 核心组件。
  - 制作自定义的Tab标签UI预制体时，建议直接从这个预制体进行复制，再修改UI样式。
  - Img Skin Group Icon：皮肤组图标。通常不需要替换，直接点击右侧配置的物体，快速选中 Hierarchy面板中的这个物体，直接修改 大小、位置、排版、图片等。
  - Img Skin Group Background：皮肤组背景。通常不需要替换，直接点击右侧配置的物体，快速选中 Hierarchy面板中的这个物体，直接修改 大小、位置、排版等。使用的 图标，会根据 [角色的皮肤组配置](#皮肤组) 的配置自动替换。
  - Color Selected：选中颜色。当Tab标签被选中时 使用的颜色。会直接着色到 Img Skin Group Background图片上。默认为白色，表示不进行着色，使用图片原本的颜色。
  - Color Unselected：未选中颜色。当Tab标签未被选中时 使用的颜色。会直接着色到 Img Skin Group Background图片上。默认为灰色，表示未选中状态的颜色。
  - Go Is Selected：选中状态的标记物体。当Tab标签被选中时，这个物体会被激活显示。可以制作一些外框、特效、提示图标等，来作为选中状态的标记物体。
  - Go Is Unselected：未选中状态的标记物体。当Tab标签未被选中时，这个物体会被激活显示。
  - Btn Skin Group Tab：皮肤组标签的按钮。通常不需要替换。可以调整这个按钮组件的大小、位置等，来修改按钮的可点击范围。

- UI Anim Actor Skin Scroll List组件，是动画角色皮肤组的 滚动列表组件，挂在 ScrollingListSkinGroup物体上。
  - Cell Prefab：单个 皮肤选项的 UI预制体。可以替换成 自己制作的 UI预制体，来修改单个皮肤选项的 UI样式。格子由列表按需生成，不用预先摆进 Content。
    - 建议直接从 UIAnimActorSkinBox预制体进行复制，再修改UI样式。
  - Row Pitch Scale：行距倍率。行距 = 格子高度 × 倍率，默认为 1，逐行紧贴；大于 1 拉开间隙。
  - Reverse Content Order：倒序排布。勾选后第一个皮肤在最下方。默认不勾选。
  - Reverse Scroll Direction：反向滚轮。只影响鼠标滚轮，不影响拖拽。默认不勾选。
  - 滚动的惯性、回弹等手感，在同一物体的 Unity 原生 `ScrollRect` 组件上调整。

![alt text](Docs~/image-4.webp)

- UI Anim Actor Skin Box组件，是动画角色皮肤组中，单个皮肤选项的 核心组件。
  - 制作自定义的单个皮肤选项UI预制体时，建议直接从这个预制体进行复制，再修改UI样式。
  - Txt Skin Name：文本组件，皮肤名称（`TMP_Text`）。通常不需要修改。点击已配置的内容，就可以在Hierarchy面板中，快速选中这个物体。直接修改 文本的排版、颜色、大小等，来修改UI样式。显示的文本内容，会根据 [角色的皮肤组配置](#皮肤组) 的 Ui Display Skin Name(显示皮肤名称)进行替换。
  - Img Skin：皮肤图片。通常不需要修改。点击已配置的内容，就可以在Hierarchy面板中，快速选中这个物体。直接修改 图片的大小、位置、排版等，来修改UI样式。显示的图片内容，会根据 [角色的皮肤组配置](#角色预制体) 的 Skin Image(皮肤图标)进行替换。
  - Btn Skin：皮肤的按钮。通常不需要修改。可以调整这个按钮组件的大小、位置等，来修改按钮的可点击范围。
  - Go Selected Tip：选中提示物体。当这个皮肤选项被选中时，这个物体会被激活显示。可以制作一些外框、特效、提示图标等，来作为选中状态的标记物体。
  - Go Unselected Tip：未选中提示物体。当这个皮肤选项未被选中时，这个物体会被激活显示。

## 进度条 配置

进度条相关的 配置，在这里可以替换 进度条的UI样式。
![alt text](Docs~/image-5.webp)

- Ui Progress Bar View Prefab：进度条UI视口的预制体。可以替换成 自己制作的 UI预制体，来修改进度条的 UI样式。
  - 点击右侧配置的文件，就可以在 Project面板中，快速找到当前的预制体的源文件。
  - 建议将新制作的UI预制体，放置在 Assets/ProductAssets/AnimSimulator/UI/ 文件夹中，进行分类整理。
  - 建议直接复制整个UIProgressBarView预制体，因为UI预制体通常还会制作 UI动画、特效等相关的资源文件，这样能够保持UI预制体的 相关资源文件的完整性。
    ![alt text](Docs~/image-6.webp)
  - Ui Groups：进度条UI的分组。可以根据需求，配置多个不同的 进度条分组，分布在不同的排版位置。
    - Ui Group Name：分组名称。这个名称 仅用于配置文件之间的识别与指定。游戏中不显示。
    - Ui Group Root：分组根物体。自动生成的 进度条UI 会放置在这个物体下。可以调整这个物体的位置、排版等，来修改UI样式。

### 等级进度条 配置

随着玩家的操作 或其他系统的养成，会获得经验值，经验值的积累会提升等级，而等级的提升一般会作为解锁条件，来解锁更多的 动画动作、皮肤等内容。经验也可以减少，减到 0 为止，不会降级。
![alt text](Docs~/image-7.webp)

- Ui Level Progress Bar Default：默认的 等级进度条UI预制体。可以替换成 自己制作的 UI预制体，来修改等级进度条的 UI样式。
  - 每个 等级进度条还可以 单独配置不同的 UI预制体，来修改UI样式。但未单独配置时，会默认使用这里配置的 UI预制体。
- Level Exp Curve Configs Default：等级经验曲线配置，默认。可以替换成 自己制作的 等级经验曲线配置文件，来修改 等级所需经验的 增长曲线。
  - 每个 等级进度条还可以 单独配置不同的 等级经验曲线配置文件，但未单独配置时，会默认使用这里配置的 等级经验曲线配置文件。
  - Level Range Start：起始等级范围。大于等于这个等级时，使用这个 经验增长曲线的配置。可以在不同的等级范围，配置多组不同的 经验增长曲线。
  - Exp Curve Type：等级经验曲线类型。决定每一级所需经验的计算方式。
    - Linear：线性增长，每升一级，所需经验增加一个固定的数值，适合于等级较低，或者想要让玩家快速升级的情况。所需经验 = 经验基础值 + (等级 * 经验增长率)。
    - Exponent：指数增长，每升一级，所需经验增加的数值会越来越大，适合于等级较高，或者想要让玩家升级难度逐渐增加的情况。所需经验 = 经验基础值 * (等级 ^ 经验增长率)。
  - Exp Base：经验基础值。每一级所需经验的基础值。
  - Exp Growth Rate：经验增长率。根据曲线类型 与当前等级，调整每一级 所需经验的增长量。
- Level Progress Bar Configs：等级进度条 配置组。配置了所有 等级进度条。
  - Progress Name：进度条名称。这个名称 仅用于配置文件之间的识别与指定。游戏中不显示。
  - Comment：备注。仅用于配置文件之间的备注说明。游戏中不显示。
  - Ui Group Name：UI分组名称。会将 进度条 添加到指定 分组下。若为空，则不显示UI的进度条，但会保留 进度条功能。在之前提到的 Ui Groups 中的 Ui Group Name，等级进度条的UI物体，会自动生成在指定的 UI分组的 Ui Group Root物体下。
  - Ui Display Name：显示名称。玩家在UI中，看到的这个进度条的名称。自 2.2.0 起是 `TextValue`：上面一行直接填**纯文本**；启用 `ATK_LOCALIZATION` 后，下方还会多出一个「本地化」栏可选多语言条目，取不到时自动回退到纯文本。
  - Ui Level Progress Bar：等级进度条UI预制体。可以单独配置 不同的等级进度条UI预制体，来修改UI样式。未单独配置时，会默认使用 Ui Level Progress Bar Default中配置的 UI预制体。
  - Exp Curve Configs：等级经验曲线配置。可以单独配置 不同的等级经验曲线配置文件，来修改 等级所需经验的 增长曲线。未单独配置时，会默认使用 Level Exp Curve Configs Default中配置的 等级经验曲线配置文件。
  - Level Max：最大等级，达到后就是满级，不再升级。

![alt text](Docs~/image-8.webp)

- UI Level Progress Bar组件，是等级进度条UI预制体中的 核心组件。
  - Txt Name：文本组件，名称（`TMP_Text`）。通常不需要修改。点击已配置的内容，就可以在Hierarchy面板中，快速选中这个物体。直接修改 文本的排版、颜色、大小等，来修改UI样式。显示的文本内容，会根据 [等级进度条 配置](#等级进度条-配置) 的 Ui Display Name(显示名称)进行替换。
  - Slider Progress：进度滑条组件。通常不需要修改。直接修改 滑条的大小、位置、排版等，来修改UI样式。滑条的填充量，会根据 当前经验值/升级所需经验值 的比例进行填充。
  - Slider Tween Base Duration：滑条数值平滑变化的 持续时间(秒)。当经验值发生变化时，滑条的填充量 会平滑地变化到 新的数值。数值越大，变化就越慢。
  - Txt Level Number：等级数字文本。通常不需要修改。直接修改 文本的排版、颜色、大小等，来修改UI样式。显示的文本内容，会根据 当前等级数值 来进行替换。
  - Txt Level：等级数字前的「等级:」文本（`TMP_Text`，可选）。
  - Ui Display Level：「等级:」显示的内容。可填纯文本，启用本地化后还可另选多语言条目，切换语言时跟着变。两者都没填时，保留文本框原有的文字。

### 动作进度条 配置

随着玩家的操作 或道具的使用，会获得进度值，进度值会逐渐积累。当进度值达到 指定的数值时，就会触发一个动画动作，并消耗 指定的进度值。\
例如，玩家通过持续的操作，可以积累“快乐值”。当“快乐值”达到100时，就会自动触发角色的“跳舞动作”，并消耗掉“快乐值”。
![alt text](Docs~/image-9.webp)

- Ui Action Progress Bar Default：默认的 动作进度条UI预制体。可以替换成 自己制作的 UI预制体，来修改动作进度条的 UI样式。
  - 每个 动作进度条还可以 单独配置不同的 UI预制体，来修改UI样式，但未单独配置时，会默认使用这里配置的 UI预制体。
- Action Progress Bar Configs：动作进度条配置组。配置了所有 动作进度条。
  - Progress Name：进度条名称。这个名称 仅用于配置文件之间的识别与指定。游戏中不显示。
  - Comment：备注。仅用于配置文件之间的备注说明。游戏中不显示。
  - Ui Group Name：UI分组名称。会将 进度条 添加到指定 分组下。若为空，则不显示UI的进度条，但会保留 进度条功能。在之前提到的 Ui Groups 中的 Ui Group Name，动作进度条的UI物体，会自动生成在指定的 UI分组的 Ui Group Root物体下。
  - Ui Display Name：显示名称。玩家在UI中，看到的这个进度条的名称。自 2.2.0 起是 `TextValue`：上面一行直接填**纯文本**；启用 `ATK_LOCALIZATION` 后，下方还会多出一个「本地化」栏可选多语言条目，取不到时自动回退到纯文本。
  - Ui Action Progress Bar：动作进度条UI预制体。可以单独配置 不同的动作进度条UI预制体，来修改UI样式。未单独配置时，会默认使用 Ui Action Progress Bar Default中配置的 UI预制体。
  - Progress Value Max：当前进度值达到该值后，进度条将视为满值，进度达到100%。
  - Progress Value Limit：进度条的限制值。获取的进度值总和达到该值后，进度条将不再增加。以此来限制可以播放的动画动作的 总体上限。
  - Action Play Configs：动画动作 配置组。配置了这个 动作进度条中，所有的动画动作，以及对应的触发条件、消耗进度值等。
    - Action Player Name：动画动作播放器 名称。对指定的 动画动作播放器 进行操作。这个名称 需要配置在 [动画动作播放器](#动画动作播放器) 中的 Action Player Name栏中，来进行指定。
      - 所有 [角色预制体](#角色预制体) 中，配置的 [动画动作播放器](#动画动作播放器)，建议使用 同一套 Action Player Name名称，这样就可以通过相同的一个名称，来同时对 所有角色预制体 中的动画动作播放器 进行操作。
    - Anim Action Play Type：动作的播放方式。
      - Auto：自动。当进度值 达到要求时，自动触发 动画动作的播放。
        - 播放器正在做别的动作时，等它做完再触发，不会打断。不会自己结束的动作不算正在做，会被顶掉：循环动作，以及自动播出来、没有玩家按着的拖拽 / 旋转 / 按压动作（按压会先按到底）。所以给自动触发用的播放器，建议只放不循环的点击动作。
        - 播放器正等玩家挑动作时（Select 类型刚打开列表），等玩家挑完做完、或放弃了再触发。
        - 播放器不在场时（角色还没加载、正隐藏着），等它出现再触发。只用 `AnimActor.FadeOut()` 隐藏的也一样，隐藏期间不播也不扣进度，`FadeIn()` 之后再触发。
        - 播放器没有动作能播时（全被条件锁着；随机的还包括没锁的那些次数已用完），等到有动作解锁就触发，不用等进度再变化。
        - 配了几条 Auto 时，够要求的几条里先看 Progress Value Consumed 最大的：它的播放器不在场、或没有动作能播时，改看下一条；只是正忙的，等它，不改播消耗低的。角色隐藏期间，几条都等着。想一直攒着等高的那条解锁，就把低的配到另一条进度条上。
        - 触发并消耗之后，剩下的进度仍达到要求的，做完一次接着再触发一次，每次各消耗一份。触发一次后进度没有减少的（Progress Value Consumed 为 0，或动作自己又把进度加了回来），等别处再改变进度才会触发下一次：玩家做的动作、按钮、读档、代码里直接修改都算，播放期间改的也算；进度已经到 Progress Value Limit 又往上加、读数没变的不算，自动触发的动作自己加的、在它的 `OnAnimActionStarted`、`OnAnimActionTakeEffect` 事件里加的也不算。当时因为锁着或不在场被跳过的那条，能播了就触发，不用等进度变化。
        - 触发了但没播成（动画名写错等），等进度再变化才会重试，两次尝试至少隔 1 秒。
      - Manual：手动。当进度值 达到要求时，不会自动触发，而是需要玩家 手动点击UI按钮，来触发 动画动作的播放。角色用 `AnimActor.FadeOut()` 隐藏着时，点了不播也不扣进度。
    - Anim Action Select Type：动作的播放选择方式。
      - Select：选择。由玩家在 动画动作的列表中，进行选择。点了按钮只是打开列表，**挑中动作时才扣进度、记次数**，那一刻会再查一次进度与次数，不够就不播也不扣。自动触发时没有人来挑，按 Random 播。
        - 没挑就算放弃，要播得再点一次按钮：光标移开、列表收起、用 `StopAnimSimulator` 隐藏或结束、播放器停用、读档，或同一个播放器播了别的动作。只用 `AnimActor.FadeOut()` 隐藏的不算，恢复后列表回来接着挑。
      - Order：顺序。直接按照配置的顺序，一次一个 播放动画动作。
      - Random：随机。在所有的动画动作中，随机 播放动画动作。
    - Action Play Count：动作播放次数。最多可播放的动作次数，0表示不限制次数。达到该次数后，即使进度值满足要求，也无法播放动作。
    - Progress Value Required：进度值 要求。触发这个动画动作的播放，需要达到的进度值。
    - Progress Value Consumed：进度值 消耗。触发这个动画动作的播放后，需要消耗的进度值。
  - Conditions：条件（2.10.0 起）。全部满足时才显示这条进度条并累积进度；不满足时隐藏，已有进度保留、不再增加。留空即为无条件。写法与动画动作的 [Conditions](#动画动作列表) 相同。

![alt text](Docs~/image-10.webp)

- UI Action Progress Bar组件，是动作进度条UI预制体中的 核心组件。
  - Txt Name：文本组件，名称（`TMP_Text`）。通常不需要修改。点击已配置的内容，就可以在Hierarchy面板中，快速选中这个物体。直接修改 文本的排版、颜色、大小等，来修改UI样式。显示的文本内容，会根据 [动作进度条 配置](#动作进度条-配置) 的 Ui Display Name(显示名称)进行替换。
  - Slider Progress：进度滑条组件。通常不需要修改。直接修改 滑条的大小、位置、排版等，来修改UI样式。滑条的填充量，会根据 当前进度值/Progress Value Max(进度值上限) 的比例进行填充。
  - Slider Tween Base Duration：滑条数值平滑变化的 持续时间(秒)。当进度值发生变化时，滑条的填充量 会平滑地变化到 新的数值。数值越大，变化就越慢。
  - Button：播放动作的按钮，一直启用，不随播放方式显示或隐藏。只对 Anim Action Play Type(动画动作播放方式)为 Manual(手动)的条目起作用：进度够了，玩家点它触发。可以调整这个按钮组件的大小、位置等，来修改按钮的可点击范围。

# 动画模拟器 使用

使用 动画模拟器系统，通常需要在 Unity中 进行一些配置，例如，角色预制体的制作、动画动作播放器的摆放与配置、进度条的配置、皮肤列表的配置等。

## 角色预制体

角色预制体 需要放置在 系统配置中 [资源文件路径](#资源文件路径) 中指定的角色文件夹路径下，才可以在动画模拟器系统中进行配置与使用。\

![alt text](Docs~/image-75.webp)

- 角色预制体的根物体，需要挂载 AnimActor组件。
  - AnimActor组件 是角色预制体的核心组件，负责管理角色的动画状态、皮肤等动画相关的功能。
  - Animator：动画控制器。指向角色的 **SpineAnimator**、**Live2DAnimator** 或 **UnityAnimator**。AnimActor 只与动画控制器的公共基类打交道，因此**同一份角色配置对三个后端都成立**，换后端只需换这个组件。
  - State Init List（在动画控制器上）：状态初始化列表。状态的切换，通常会伴随 动画的切换。状态列表与对应的动画组，在 Spine Animator / Live2D Animator / Unity Animator 组件中进行配置。
  - Base Skins（在动画控制器上）：基础皮肤列表。角色的基础皮肤，会始终存在，不会被替换。通常用于角色的基础服装、身体等部位的皮肤配置。填写时会**自动列出该角色可用的皮肤名下拉**（Spine 取骨架里的皮肤，Live2D 与 Unity 取各自动画控制器上配置的皮肤）。

### 皮肤组

- Anim Actor Skin Groups：角色皮肤组列表。配置了角色上所有可切换的皮肤，按照配置 在UI中分组显示，供玩家进行选择切换。通常用于角色的换装系统的配置。
  - Skin Group Name：皮肤组名称。这个名称 仅用于配置文件之间的识别与指定。游戏中仅显示 Skin Group Icon 中配置的图标。
  - Skin Group Icon：皮肤组图标。这个图标 会显示在UI中，作为这个皮肤组的代表图标，玩家通过点击这个图标，来选择切换这个皮肤组。
  - Skin Select Count Max：皮肤选择的最大数量。同时可应用的皮肤 最大数量，0则不限制。例如，饰品的皮肤组，可以同时选择多个饰品皮肤。眼睛的皮肤组，通常只能选择 一个眼睛皮肤。
  - Is Must Select Skin：必须选择皮肤。是否 必须选择 至少一个皮肤。例如，眼睛的皮肤组，必须选择一个眼睛皮肤。饰品的皮肤组，可以不选择任何一个饰品皮肤。
  - Default Skin Number：默认皮肤序号。在必须选择皮肤时，默认选择的皮肤序号。从1开始计数。
  - Anim Actor Skins：角色皮肤列表。配置了这个皮肤组中，所有的皮肤选项。每个皮肤选项，代表一个可切换的皮肤。
    - Skin Name：皮肤名称。Spine / Live2D / Unity 三个后端的皮肤，都通过 文本名称 来进行指定，**三个后端使用相同的命名规则**（含文件夹路径时用 '/' 分隔）。这个名称 仅用于配置文件之间的 识别与指定。游戏中显示的名称，需要在 UiDisplaySkinName(显示皮肤名称)中进行设置。
      - 该栏会**自动列出当前角色可用的皮肤名下拉**。取不到候选时（未指定动画控制器、骨架数据缺失、Live2D / Unity 尚未配置皮肤）会退化为普通文本框，仍可手工填写；已填但不在候选内的值会被保留并标注「缺失」，不会被下拉洗掉。
    - Ui Display Skin Name：显示皮肤名称。玩家在UI中，看到的这个皮肤的名称。自 2.2.0 起是 `TextValue`：上面一行直接填**纯文本**；启用 `ATK_LOCALIZATION` 后，下方还会多出一个「本地化」栏可选多语言条目，取不到时自动回退到纯文本。
    - Skin Image：皮肤图标。这个图标 会显示在UI中，作为这个皮肤的 预览图标，玩家通过点击这个图标，来选择切换这个皮肤。

## 动画动作播放器

![alt text](Docs~/image-77.webp)

- AnimActionPlayer(动画动作播放器)，用于配置 角色身上可以被 玩家操作的动画动作。
  - 可以将 AnimActionPlayer预制体，直接拖拽放置到 角色预制体中。也可以自己手动创建空物体，并挂载 AnimActionPlayer组件(SphereCollider组件通常会自动添加)来完成。通过预制体的方式，能够直接使用 已经配置好的 组件与参数，节省了配置的时间。
  - Action Player Name：动画动作播放器名称。这个名称 仅用于配置文件之间的识别与指定。
  - Comment：备注。对于这个动画动作播放器的备注说明，便于策划进行识别与区分。
  - Animator：动画控制器。指向角色的 SpineAnimator / Live2DAnimator / UnityAnimator，负责动画的播放与控制。通常会自动寻找并挂载到预制体上，如果没有找到，也可以手动添加并配置。
  - Anim Track Default：动画轨道默认值。当通过这个动画动作播放器，触发播放动画时，如果没有在动画动作的配置中，指定动画轨道，就会使用这个默认的动画轨道。
  - Anim Track Sub Default：动画子轨道默认值。当通过这个动画动作播放器，触发播放动画时，如果没有在动画动作的配置中，指定动画子轨道，就会使用这个默认的动画子轨道。
  - Anim Track Blend Weight：轨道混合权重（0~1，默认 1.0）。这个播放器的动作**压在更低轨道之上的强度**。详见下面的 [轨道与混合权重](#轨道与混合权重)。
  - Play Anim Action Interval Time：最小间隔时间，连续播放 动画动作的 最小间隔时间，单位是秒。避免玩家连续快速地 触发动画动作，导致动画播放过于频繁，影响动画播放效果。一般设置成0.5秒左右。
  - Stop Anim Action Delay Time：停止动画动作 延迟时间。单位是秒。动画动作 播放完成 或 玩家停止操作后，等待指定时间后，才停止动画动作的播放。一般设置成0.5秒左右，能够让动画动作的停止更自然一些。
  - Anim Action Player Type：动画动作播放器 类型。决定这个播放器**接不接受玩家点击**、以及**播哪一条由谁决定**：

    | 类型 | 光标悬停时 | 点击时 | 播哪一条 |
    |---|---|---|---|
    | Operate(玩家操作) | 淡入点击提示 **+ 铺开动作列表** | 播放列表中当前选中的那条 | 玩家滚动列表自己挑 |
    | Random(点击随机) | 点击提示的表现**与 Operate 完全一致**，但**不铺开列表** | 当场随机抽一条播放 | 系统按权重随机 |
    | ProgressBar(进度条控制) | 无反应 | 不接受点击 | 由进度条配置驱动 |

    - **Random(点击随机)** 自 2.3.0 起提供。抽样只在**满足解锁条件**的动作中进行，并遵守下面动画动作上的 `Random Type Weight`（随机权重）与 `Random Type Play Limit`（限制播放次数）——与进度条驱动的随机播放是同一套抽样。适合「这里可以点，但点出什么不由玩家挑」的轻交互。
    - 三种类型都可以随时切换，切换后不需要复位任何东西。
    - 接受点击的播放器如果**一条能播的动作都没有**（动作全部还没解锁；Random 的还包括解锁的那些次数已用完），点击提示不出现，悬停也不展开；有动作可用之后自己出现。
  - Show Click Tip：显示点击提示，默认勾选。取消后这个播放器的提示圈**始终不显示**，光标悬停时也不出现；动作列表、按下时的操作提示不受影响。给靠别的方式提示「这里能点」的播放器用，例如悬停时换光标图标的热区。它和显示配置里的「操作点」是两回事：那个是玩家的全局开关，只管空闲时的常驻提示。

### 轨道与混合权重

多条轨道可以同时播放。当它们**控制到同一根骨骼**时，谁盖谁由**轨道号**决定：

> **`EAnimTrack` 枚举值大的轨道，覆盖枚举值小的轨道。**

所以 `Action`(900) / `Other`(999) 会盖住 `Body`(1) / `Head`(2) 这些基础轨道——玩家操作触发的动作因此总能压过角色的待机、呼吸等循环动画，操作反馈最直观。这条保证在三个后端上都成立（Spine 按轨道号升序应用，Live2D 按层号先后应用，Unity 按层混合器的输入下标先后应用；插件内部会把稀疏的轨道号压成保序的紧凑编号交给各自的运行时）。

**Anim Track Blend Weight（轨道混合权重）** 决定「盖得有多实」，配在 `AnimActionPlayer` 上，取值 0~1：

| 值 | 效果 |
|---|---|
| 1.0（默认） | 完全覆盖低轨道。与 2.3.0 之前的行为完全一致 |
| 0.5 | 本动作与低轨道的姿势各占一半，动作幅度看起来减半 |
| 0 | 完全看不出本动作，低轨道原样显示 |

注意权重只影响**强度**，不影响**方向**——低轨道永远盖不过高轨道，改权重也不会反转这个关系。

- **Spine**：落到 `TrackEntry.Alpha`。**权重取 1 时结果完全确定**；取小于 1 时有一处 Spine 的固有语义要知道——「以本条为基准姿势」（`MixBlend.First`）只作用于 Spine 的 **0 号轨道**，而本系统的轨道从 `Body` 起、0 号轨道空着。于是**没有任何轨道打过关键帧的骨骼**会与上一帧的姿势相混而非从初始姿势起混，多帧下呈渐近而非定值。真需要严格的基准姿势，把基础循环动画配到 `EAnimTrack.None`（即 0 号轨道）即可。
- **Live2D**：落到 `CubismMotionController.SetLayerWeight`。**Cubism 的这个方法对 0 号层直接静默返回**，落到那里的权重设置无效（会告警一次）——这是 Cubism 自己的取舍，不是 Unity 层混合器的规则；另外拖拽 / 旋转 / 按压与反向播放走的是逐帧采样通道，不经过层混合器，权重对它们不适用。
- **Unity**：落到层混合器输入的权重（`SetInputWeight`）。0 号输入照常认权重，没有 Live2D 那条限制。需要留意的是**替换粒度是逐 Transform 而非逐属性**，详见 [四、轨道 → 动画层](#四轨道--动画层)。

### 动画动作列表

![alt text](Docs~/image-78.webp)

- Anim Actions：动画动作列表。配置了这个动画动作播放器中，所有的动画动作选项。每个动画动作选项，代表一个可触发的动画动作。
  - Action Name：动作名称。这个名称 仅用于配置文件之间的识别与指定。UI中显示的名称，需要在 UiDisplayActionName(显示动作名称)中进行设置。
  - Comment：备注。对于这个动画动作的备注说明，便于策划进行识别与区分。
  - Ui Display Action Name：显示动作名称。玩家在UI中，看到的这个动画动作的名称。自 2.2.0 起是 `TextValue`：上面一行直接填**纯文本**；启用 `ATK_LOCALIZATION` 后，下方还会多出一个「本地化」栏可选多语言条目，取不到时自动回退到纯文本。
  - Action Icon：动作图标。这个图标 会显示在UI中，作为这个动画动作的预览图标。
  - Anim Track：动画轨道。用于不同类型的动画的区分，便于分类整理。不同轨道的动画 可以同时播放。在上面的 Anim Track Default(动画轨道默认值)中，配置了默认的动画轨道，如果在这里没有 指定动画轨道(设置为None)，就会使用默认的动画轨道。
  - Anim Track Sub：动画子轨道。用于同一类型动画的区分，便于分类整理。不同子轨道的动画 可以同时播放。（Live2D 还要在[轨道映射](#四轨道--层-映射)里给它们指定不同的层。）在上面的 Anim Track Sub Default(动画子轨道默认值)中，配置了默认的动画子轨道，如果在这里没有 指定动画子轨道(设置为None)，就会使用默认的动画子轨道。
  - Show Gizmos：显示线框。在Scene场景视图中，是否显示这个动画动作的交互范围的线框。便于调整交互范围的位置与大小。
  - Action Operation Type：动作操作类型。这个动画动作 是通过什么方式 来触发的。
    - Click(点击)：点击后，直接播放 动画动作。
    - Drag(拖拽)：沿着指定方向来回拖拽，作为动画播放的进度参数。
    - Rotate(旋转)：绕指定中心拖拽旋转，作为动画播放的进度参数。
    - Press(按压)：长按时，动画进度涨到100%。松开时，动画进度落到0%。
    - 拖拽 / 旋转 / 按压途中，若同一条轨道被别的动画占用，动画进度与进度条都暂停；轨道让出来后，从原来的位置接着算。带结算的拖拽已经松手或过线的例外：不等轨道，当场结算完。配了 Start Delay Time 的，等动画真正起播才开始算。这期间拖拽 / 旋转的光标移动过又停住的，轨道到手后动画会自己走到光标所在的位置。
  - Action Range：动作的交互范围。**拖拽行程的直径**，单位是米。一般设置成2.0左右。
    注意它**不是点击范围**——点不点得到由 SphereCollider 的 Radius 决定，两者互不相干；Scene 视图里青色球是它，橙色球才是点击范围。
    - Drag(拖拽)：**只有这一种类型真正用到它**。沿动作方向从中心拖到范围边缘（即行程的一半）时，动画进度涨到100%，拖回中心则落到0%。调大它，拖满全程要走的距离就更长，动画变化也更慢。勾了 Drag From Press Pos 的从按下的位置算起，要拖的距离一样。
    - Rotate(旋转)：进度由**转过的角度**决定（见下面的 Rotate Mode Angle Range Max），与光标离中心多远无关，所以这个值只需**大于0**即可，填2还是填100都一样。填0则旋转彻底失效。
    - Click(点击) / Press(按压)：**完全不使用**这个值。
    > ⚠️ **行为变更**：此前拖拽的进度换算漏除了一次半径，这个值被整个约掉——无论填多少，都固定拖满 1 米才涨到100%。默认值 2.0（半径 1 米）下两种算法恰好等价，所以这处失效一直没有暴露。修复后，此前把它改成非 2.0 的拖拽动作手感会随之改变，需要重新确认一遍。
  - Action Direction X：动作的交互方向 X轴。对交互方向的X轴进行旋转，调整交互的方向。例如，拖拽的交互方向，默认是水平垂直向上的，可以通过这个值进行选择来调整。
  - Action Direction Y：动作的交互方向 Y轴。对交互方向的Y轴进行旋转，调整交互的方向。
  - Action Direction Z：动作的交互方向 Z轴。对交互方向的Z轴进行旋转，调整交互的方向。
  - Anim Name：动画名称。这个动作要播放的动画，用**动画制作时起的名字**来指定，例如“dress-up”。三个后端**使用相同的命名规则**——同一份动作配置对三边都成立。（Spine 按名直接在骨架数据中查找；Live2D 与 Unity 需要在各自动画控制器的查找表里登记。）
    - Spine 侧按名在骨架数据中查找；Live2D 侧按名在 Live2DAnimator 的「动作查找表」中查找（Cubism 没有按名找动作的 API，需先在那张表里把动画名与动作剪辑对应起来）。
  - Damping Time：阻尼时间。用于平滑过渡动画的进度变化，单位是秒。一般设置成0.05秒左右，能够让动画进度的变化更自然一些。增大这个值，可以让动画的反应更迟钝，更有重量感。
  - Is Loop：是否循环。这个动画动作 是否需要循环播放。例如，从Idle动画切换到Walk动画，两个动画均为循环动画，那么这个动画动作就需要设置成 循环。
  - Is Reverse：是否反向。这个动画动作 是否需要反向播放。
  - Start Delay Time：开始延迟时间，单位是秒。玩家触发这个动画动作后，等待指定时间，才开始播放动画。
  - Linked Anims：联动动画（2.9.0 起）。与主动画**同时起播、同时停止**的其它动画，每条填 Anim Name 与 Anim Track / Anim Track Sub。用于美术把一个互动拆成多条动画制作的场合，例如「口部-触手抽插」配「躯干部位-口部-触手抽插」。
    - 循环、反向、速度、开始延迟、轨道混合权重都**跟随本动作**；拖拽 / 旋转 / 按压时，玩家写入的进度会同步写给联动动画（按各自时长的比例，故建议成对的动画时长一致）。
    - 联动动画的轨道**必须与主动画不同**，同轨会互相顶替（选中组件时会告警）。
    - 动作何时结束只由主动画决定：比主动画短的单次联动动画先自行播完，比它长的随主动画一起被停掉。

    ![alt text](Docs~/image-79.webp)
  - 下面两个参数在**随机抽样**时生效，两处随机都用它们：动画动作播放器的类型设为 Random(点击随机)，以及 [动作进度条配置](#动作进度条-配置) 里 Anim Action Select Type 设为 Random(随机)。
  - Random Type Weight：随机权重。权重值越大，被随机到的概率就越大。随机概率 = 这个动画动作的权重值 / 所有动画动作的权重值总和。例如，两个动画动作，动画动作A的权重值是10，动画动作B的权重值是40，那么动画动作A被随机到的概率就是10/(10+40)=20%，动画动作B被随机到的概率就是40/(10+40)=80%。
  - Random Type Play Limit：限制播放次数。这个动画动作可以被播放的最大次数，达到这个次数后，就不会再被随机到。设置为0则不限制。
  - Click Mode Anim Play Speed：点击模式 动画播放速度。这个动画动作的动画播放速度的倍速，默认为1.0。
    > ⚠️ **不要填 0**。速度 0 在三个后端都表现为「动画定格在起始帧」且**不报错**（Spine 是 `TrackEntry.TimeScale = 0`，Live2D 会因 Cubism 表达不了暂停而切到采样通道停在进度 0，Unity 则是时间游标不再推进），角色一动不动却毫无线索。自 2.3.1 起遇到这种配置会**告警一次**。
    >
    > 拖拽 / 旋转 / 按压这类**由玩家驱动进度**的动作也不需要把它设为 0——它们以正常速度起播，之后由玩家写入的进度接管（Live2D 会切到采样通道，Spine 与 Unity 直接写播放时间）。
  - Drag Settle Threshold：拖拽模式 结算阈值，0~1，默认为0。0 是原有行为：拉到头才生效，松手就原样结束。大于0时，拖拽会结算：达到阈值的**自动补到头并生效**；没达到就松手的，**自动退回起点**后结束，不生效。什么时候结算看下面的 Drag Settle On Release。自动补完的那一段照常加进度条，期间再按它没有反应；自动退回的不加。
  - Drag Settle On Release：拖拽模式 结算时机，默认不勾。不勾 = 一拖过阈值立刻自动补完并生效，不用等松手，也不能反悔，适合「拽一下就脱落」；勾选 = 松手时才看进度够不够，拖着的时候哪怕拖到了头也不生效，拖回去再松手可以反悔，适合「拖过一半算成、没过一半弹回」这类来回切换。结算阈值大于0时才有用。
  - Drag Settle Speed：拖拽模式 结算速度，自动补完、退回时每秒走多少进度，默认为1.0（一秒走完整段动画）。想按动画原速走，填 1 ÷ 动画时长（秒）。
  - Drag From Press Pos：拖拽模式 从按下的位置起算，默认不勾。勾选后进度按光标相对**按下位置**、沿动作方向挪了多远来算，按在播放器的哪里都从起点开始，光标挪多远动画走多远。不勾是原有行为：按光标到播放器中心的距离算，按偏了进度会先跳一下。
  - Rotate Mode Angle Range Max：旋转模式 角度范围最大值，单位是 度。旋转的角度达到这个最大值时，动画进度涨到100%。设置为360度时，可以进行全方位的旋转交互。设置为180度时，可以进行半周的旋转交互。
  - Is Anti Clockwise：是否逆时针。旋转交互时，是否 逆时针的方向来进行旋转。
  - Press Mode Anim Press Speed：按压模式 动画按压速度。在按压时 动画进度 上涨的速度倍率，默认为1.0。
  - Press Mode Anim Release Speed：按压模式 动画松开速度。在松开时 动画进度 下降的速度倍率，默认为1.5。
  - Press Mode Anim Action Stop Delay：按压模式 动画动作停止延迟时间（秒），按压松开 并不进行操作后，等待一段时间 再停止动作。

    ![alt text](Docs~/image-80.webp)
  - Progress Bar Configs：进度条 配置组。动作关联的 进度条 配置组，对进度条 进行操作。
    - Progress Name：进度条名称。指定关联的 进度条名称。进度条需要在 系统配置的 [进度条配置](#进度条-配置) 中进行配置。
    - Progress Modify Value：进度条 修改值。完成一次动画动作，对进度条 进行增加或减少的值。配置为负数时，就会对进度条进行减少。
  - Conditions：条件。**全部满足时，本动作才会出现在 动画动作列表 中；留空即为无条件。**

    自 2.2.0 起，这里用的是 Ale Toolkit 的**条件系统**（`Ale.Condition`），在 Inspector 上直接内联编辑。结构是固定的两层：

    ```
    条件（表达式）           组之间：AND / OR
    └─ 组                    组可整体取反(NOT)；组内条目之间：AND / OR
       └─ 条目               条目可单独取反(NOT)；选一个「判定器」并填其参数
    ```

    - **组操作符 / 条目操作符**：点那个 `AND` / `OR` 按钮即可切换。
    - **NOT**：勾上即对该组 / 该条目的结果取反。
    - **判定器**：点条目上的下拉，按分类选择。本插件提供两个（分类「动画模拟器」）：

      | 判定器 | 参数 | 说明 |
      |---|---|---|
      | 等级进度条-等级 | 等级进度条名称 / 比较 / 等级 | 与该进度条的**当前等级**比较。进度条需先在 [进度条配置](#进度条-配置) 中配好 |
      | 进度条-进度值 | 进度条名称 / 比较 / 进度值 | 与该进度条的**当前进度值**比较，等级条与动作条都适用 |

      比较符有「大于 / 大于等于 / 等于 / 小于等于 / 小于」五种。

    - 条件系统本身还自带 `总是成立` / `持有标记` / `数值比较` 三个通用判定器，可一并使用。
    - **要接自己的游戏系统**（例如「持有某道具」），写一个带 `[ConditionEvaluator("你的键")]` 的类实现 `IConditionEvaluator` 即可，运行时会自动发现并出现在下拉里，不需要改本插件。

    > **判定一律「失败即关」**：进度条名称查不到、场景中没有 `AnimSimulatorManager`、参数缺失——这些情况都判为**不满足**。2.2.0 之前的实现在这些情况下反而判为满足，配错名字的条件会静默失效、动作凭空解锁。

    > **解锁是实时的**：条件依赖的进度条读数一变，`AnimSimulatorManager` 就广播一次，动作列表随即重新求值，无需重开列表。

    **条件里用自己的数据**（2.10.0 起）：姿势、服装这类状态不在本系统里，把数据源注入进来，判定器就能取到。数据变化后要主动通知一次。

    ```csharp
    // tagSource 实现 Ale.GameplayTags.IGameplayTagSource，之后动作条件里就能用「持有标签」判定器
    AnimSimulatorManager.Instance.RegisterConditionService<IGameplayTagSource>(tagSource);

    // 标签变化后
    AnimSimulatorManager.NotifyConditionInputsChanged();
    ```

### 动作事件

2.10.0 起，`AnimActionPlayer` 提供两个静态事件，所有播放器共用：

| 事件 | 什么时候触发 | 适合做什么 |
|---|---|---|
| `OnAnimActionStarted` | 动作开始播放，任何操作类型 | 记录「播放过」、放音效 |
| `OnAnimActionTakeEffect` | 动作生效，每次播放最多一次。点击：开播时；拖拽 / 按压：进度第一次到 100%（带结算的拖拽是自动补完到头时），比给进度条加最后那一点略早；旋转：不触发 | 结算结果，例如衣服脱掉了 |

拖拽没拉到头、按压没按到底就松手，不会触发 `OnAnimActionTakeEffect`。配了 Drag Settle Threshold 的拖拽例外：达到阈值的会自动补完，补到头时触发；自动退回的不触发。需要中断动作时调用 `StopCurrentAnimAction()`，循环动作也能停。

**动画播不出来时**（多半是动画名写错）：这次播放不成立，控制台警告一条，不加进度，两个事件和传入的回调都不触发，正在播的动作也不受影响。顺序播放会跳过它，下次播后面那条。

`PlayAnimActionByType` 可以传入完成回调。规则如下：

- `Select` 类型要等玩家从这次打开的列表里挑了动作、那条动作做完才回调；玩家放弃了就不会来，放弃的条件见 [动作进度条 配置](#动作进度条-配置)。还可以传入 `canPlaySelected`，挑中的那一刻再问一次能不能播。
- 每次播放只回调一次。单次、拖拽、旋转、按压在动作结束时回调；循环动作在开播后等 `Stop Anim Action Delay Time` 就回调，动画继续循环。
- **回调里可以直接播下一个动作**，用来串成一套连招。
- 动作被中途打断也会回调，包括调用 `StopCurrentAnimAction()`、调用动画控制器的 `ClearAllAnim()`（只限不循环的点击动作）、被新动作顶替、播放器或角色被停用与销毁。后两种情况下，在回调里播下一个不会成立：顶替时以新动作为准，停用后本来就不能播。旧动作的回调里结束了模拟器的，新动作也不再起播。
- 回调执行时 `AnimActionCurrent` 已经是空的（循环动作除外，它还在播）。要知道是哪个动作，用上面的 `OnAnimActionStarted` 记下来。

### 动画动作列表UI 制作与排错

上面的 [动画动作列表](#动画动作列表) 讲的是**数据**（AnimActionPlayer 上配置了哪些动作）。这一节讲的是**显示这些数据的 UI 预制体**（`UIAnimActionList.prefab`）：玩家把光标移到角色身上时淡入、滚动选择动作的那个列表。

提示圈与列表每帧按播放器的位置重新定位，相机移动缩放、窗口改变大小、部位随骨骼移动时都跟着走。

自 2.0.0 起，这个列表由第三方的 CircularScrollingList 改为 Unity 原生 `ScrollRect` + toolkit 的虚拟滚动列表（`UiwFocusOrderList`）。两者的驱动方式完全不同，**下面这些点在原来的实现里都不存在**，是重做后新增的约束——不满足时的表现往往非常具有迷惑性（比如"列表明明显示出来了却一动不动"），故单列一节。

#### 预制体结构

```
UIAnimActionList              ← Animator（淡入淡出 / 开合动画）+ UIAnimActionList 脚本
├─ CircularScrollingList      ← CanvasGroup + ScrollRect + UIAnimActionScrollList
│  └─ Viewport                ← RectMask2D + 透明 Image（必需，见要点 ②）
│     └─ Content              ← 空 RectTransform，格子由脚本实例化到此
├─ CircleClickTip             ← 纯视觉的点击提示，不参与射线
│  └─ ImgCircleClickTip
└─ OperationTip               ← 操作提示（2.7.0 起），**独立 Animator**，见下面的[操作提示](#操作提示)
   ├─ ClickGroup / DragGroup / RotateGroup / PressGroup
```

- `CircularScrollingList` 这个**节点名是历史遗留**（2.0.0 之前挂的是同名的第三方组件），现在挂的是 Unity 原生 ScrollRect。不要改名——5 个动画剪辑（`A_FadeIn` / `A_FadeOut` / `A_ListOpen` / `A_ListClose` / `A_TipOnly`）的曲线是**按节点路径名绑定**的，改名会让整套开合动画失配。同理，`CircleClickTip` 也不要挪层级。
- 列表的显示 / 隐藏由 Animator 驱动 `CircularScrollingList` 上 CanvasGroup 的 `Alpha` 与 `Blocks Raycasts`：`A_ListOpen` 置 1、`A_ListClose` / `A_FadeOut` / `A_TipOnly` 置 0。**收起状态下列表是收不到任何 UI 射线的**，这是有意为之。
- **`A_TipOnly` 是 Random(点击随机) 类型专用的状态**（2.3.1 起）。它对 `CircleClickTip` 的处理与 `A_ListOpen` **逐条相同**（放大到 1.55 倍 + 持续旋转），只是把列表的两条曲线按住 0——两种同样「能点」的播放器，点击提示的视觉反馈必须一致，差别只在列表铺不铺开。

  状态机因此是五个状态：

  ```
  A_FadeOut ──TriggerFadeIn──▶ A_FadeIn ──(播完自动)──▶ A_ListClose
                                                          │
                                    TriggerListOpen ◀──────┼──────▶ TriggerTipOnly
                                            │                              │
                                            ▼                              ▼
                                       A_ListOpen ◀──────────────────▶ A_TipOnly
                                    （提示圈展开 + 列表铺开）      （只有提示圈展开）
  ```

  `A_ListOpen` 与 `A_TipOnly` 之间互设转换，是为了让光标从一种播放器直接滑到另一种时能就地切换。两者都接受 `TriggerListClose` 收回、`TriggerFadeOut` 直接淡出。

  **`A_ListClose` 是 idle 态，不是隐藏态。** 光标离开后 Operate 与 Random 都回到这里——提示圈缩回 1.0 倍、状态机里单独一层（`CircleClickTip` 层）的慢速自转（`A_CircleRotation`）继续跑，「这里能点」的提示仍在。真正让提示圈消失的是 `A_FadeOut`：播放器解绑、动作播放期间，一条能播的动作都没有，或角色隐藏着时触发，与悬停无关。

  > **自制 UI 预制体要补上这个状态。** 沿用旧预制体（没有 `TriggerTipOnly` 参数）时插件不会报错，Random 类型的提示圈会停在「已淡入但未展开」的形态，并在首次发生时告警一次。
- 格子预制体（`UIAnimActionListBox.prefab`）挂在 `UIAnimActionScrollList` 的 `Cell Prefab` 上，不要作为子物体预先摆进 Content —— 格子由虚拟滚动按需实例化与复用。
- **新动作角标**（可选，2.10.0 起）：在格子里放一个角标物体，拖到 `UIAnimActionListBox` 的 `New Mark` 上。显不显示由 `AnimSimulatorManager.IsAnimActionNew` 决定，本系统不记录动作有没有播放过；判定结果变化后调用 `AnimSimulatorManager.NotifyConditionInputsChanged()` 刷新。

#### 操作提示

**2.7.0 起**：玩家按下、动作真正开始的那一刻，会按该动作的 **Action Operation Type** 播**一次**对应的手指提示动画——点击 / 拖拽 / 旋转 / 按压各一段，告诉玩家「这条动作接下来该怎么操作」。

**为什么它必须是独立的一套 Animator。** 动作一开始，管理器就把整个列表淡出了（`FadeAnimActionList(player, false)`），而 `A_FadeOut` 会把 `CircularScrollingList` **和** `CircleClickTip` 两个 CanvasGroup 的 alpha 一起压到 0。提示恰恰要在这一刻播，挂在那两个节点下面就会刚播出来就跟着淡没。所以 `OperationTip` 是与它们平级的第三个分支，跑自己的 `AC_OperationTip`，不受列表开合状态机的影响。

```
OperationTip                  ← CanvasGroup + Animator(AC_OperationTip)
├─ ClickGroup                 ← Ripple(btn_circle_line) / Dot / Finger
├─ DragGroup                  ← DashLine / ArrowFore / ArrowBack / Finger   ← 代码按拖拽方向转 Z
├─ RotateGroup                ← DashCircle / RotateOrbit(ArrowCurve + Finger)  ← 逆时针时按 X 镜像
└─ PressGroup                 ← Ring(btn_circle_line) / Dot / Finger
```

- 状态机是 `A_TipIdle`（默认，四组 alpha 全 0）+ 四个一次性状态，各自**从 AnyState** 经 `TriggerTipClick` / `TriggerTipDrag` / `TriggerTipRotate` / `TriggerTipPress` 进入，播完自动回 `A_TipIdle`。用 AnyState 是因为四段提示互不相干、随时可被打断重放；`AC_UIAnimActionList` 那五个态互为持续状态，所以一条 AnyState 都没有。
- 四个分组**各有各的手指**。一只手指没法同时挂在拖拽和旋转两个方向根节点下面，分开反而让四段动画彼此完全隔离、互不干扰。
- 每段剪辑都把**四个分组的 alpha 全写死**（自己那组做动画，另外三组按住 0）。状态的 Write Defaults 是关着的，不写的属性会停在上一次的值——只写自己那组，切换提示类型时上一组会残留可见。

**方向跟随动作配置：**

- **拖拽**：方向取 `Quaternion.Euler(Action Direction X/Y/Z) * Vector3.up`（与 `AnimActionPlayer` 内部算拖拽轴的是同一条公式，基准方向即 **+Y**），投到**屏幕空间**后取角度，赋给 `DragGroup` 的 Z 旋转。`tip_arrow` 这张图本身就是朝 +Y 画的，所以「向上拖」对应 0°，不需要额外偏移。
  > 取屏幕空间而不是世界空间，是为了与旋转操作在运行期的判定口径一致（那边就是屏幕空间的）；透视相机下世界空间的角度会与玩家看到的对不上。
- **旋转**：`Is Anti Clockwise` 为真时把 `RotateGroup` 按 X 镜像，手指便沿反方向绕行；**同时把该组里的手指自身再镜像一次**，否则手形会翻成左手。
  > `Rotate Mode Angle Range Max` **不参与**提示——提示固定画一段示意弧，只表达「往哪个方向转」，不表达「要转多少度」。
- **点击 / 按压**：无方向，不做任何摆位。

**不会播提示的场合：**

- **由进度条自动触发的动作**。提示是给正在操作的人看的，自动播放没有操作者，画一只手反而困惑。实现上触发点就放在管理器的鼠标按下分支里，天然不覆盖自动播放。
- **动作起播失败时**（受最小间隔限制、或没有选中动作）。提示跟着「真的播起来了」走。

> **沿用旧 UI 预制体不会报错。** `Operation Tip Animator` 没接时按下动作只是不播提示，并在首次发生时**告警一次**。要补上这套提示，把 Demo 的 `UIAnimActionList.prefab` 更新过去即可。

#### 配置要点

**① Content 的尺寸由脚本接管，不要手动设置，也不要挂 Layout Group / Content Size Fitter。**

- **格子高度**自动取自 `Cell Prefab` 根 RectTransform 的高度（示例中为 60）。
- **行距** = 格子高度 × `Row Pitch Scale`（行距倍率，在 `UIAnimActionScrollList` 上，默认 `1.0`）。**想调条目的疏密改这个倍率即可，不必再去改格子预制体的高度**——改预制体高度会连带改变格子里所有元素的可用空间。倍率大于 1 拉开间隙，小于 1 让相邻行重叠。
  - 需要 **`com.ale.toolkit` ≥ 1.7.5**。Play 模式下改这个值会立刻生效，方便对着调。
- **Content 高度** = 条目数 × 行距 **+ 首尾留白**。
- **首尾留白**是焦点列表特有的：`Focus Anchor` 设为 `Center` 时，第一条和最后一条也必须能滚到视口正中，所以 Content 头尾各补 `(视口高 − 行距) / 2`。
- ⚠️ 这一项需要 **`com.ale.toolkit` ≥ 1.7.1**。低于该版本时没有留白，动作只有 3 条时 Content 仅 180px、比 400px 的视口还矮，ScrollRect 判定"无内容可滚"——表现为**条目全挤在列表顶部、滚轮完全没反应**；即便动作很多，首尾各半个视口的条目也**永远无法被选中**。
- **焦点条目严格居中**：配了 `Focus Scale Curve`（焦点缩放曲线）时，焦点条目的视觉中心与焦点线重合。这需要 **`com.ale.toolkit` ≥ 1.7.5**——更早的版本把格子轴心设在顶端，放大的格子只向下长开，焦点条目会比焦点线低 `(缩放 − 1) × 行距 / 2`（缩放峰值 1.5、行距 60 时正好偏 15px）。

**② Viewport 上必须有一张"透明但可命中"的 Image。**

原生 ScrollRect 靠 UI 射线收滚轮：光标必须命中某个 Raycast Target，事件才会沿父链冒泡到 ScrollRect。原来的 CircularScrollingList 是自己轮询鼠标滚轮的，不依赖射线，所以旧预制体上没有这张图——重做后必须补。两个设置**缺一不可**：

- `Image`：`Color` 的 **A = 0**、**`Raycast Target` 勾选**
- `CanvasRenderer`：**`Cull Transparent Mesh` 不要勾** ← 最容易漏。勾上后 alpha 为 0 的图形会被剔除，**连带失去射线命中**，等于白加

漏掉时的表现：只有光标恰好压在某个格子的图标或文字上才滚得动，格子之间的空隙一滚就停。

**③ Viewport 宽度必须容得下动作名标签。**

`RectMask2D` 是按 Viewport 矩形裁剪的，而动作名标签是自格子中心**向右伸出**的（示例中 `ImgNameLabel` 伸到 +150px）。Viewport 只有 100px 宽时，动作名会被齐根切掉、只剩中间的图标。示例取 500×400（**关于中心对称**加宽，格子与其子物体的相对位置不受影响）。调整动作名排版时，记得同步复查这个宽度。

**④ 滚轮按「整数条」步进，一档换一条动作。**

| 字段 | 在哪 | 含义 |
|---|---|---|
| `Wheel Rows Per Notch` | UIAnimActionScrollList | **一档滚轮跨几条**（`com.ale.toolkit` ≥ 1.7.8）。默认 1 = 一档换一条焦点 |
| `Scroll Tween Duration` | UIAnimActionScrollList | **一档走完用多久**（秒）。默认 0.1；设为 0 则恢复瞬间跳变 |
| `Reverse Scroll Direction` | UIAnimActionScrollList | **滚轮方向反过来**（`com.ale.toolkit` ≥ 1.7.7）。Demo 里**勾选**。只影响滚轮，**不影响拖拽**——拖拽是「抓着内容走」，方向天然正确 |

⚠️ **`Scroll Sensitivity`（ScrollRect 上）对本列表不起作用**，`com.ale.toolkit` 1.7.8 起如此。此前它是「一档走多少像素」，得手工设成等于行距才不会停在两条之间——而行距是 `Cell Prefab 高度 × Row Pitch Scale` 自动算出来的，等于要人维护一份重复数据，`Row Pitch Scale` 一改就得记着回来同步。现在位移量直接由行距 × 档位条数得出，不再有第二份数值。

- 原先靠把它设成 `2 × 行距` 来实现「一档两条」的，改配 `Wheel Rows Per Notch = 2`。
- 该值**仍会在运行期被取走并置 0**，见下方说明——那是为了不让 ScrollRect 重复处理同一次滚轮，与位移量无关。

`Movement Type` 建议 `Clamped`，滚到两端不回弹过冲。

**「排布方向」与「滚轮方向」是两件事，别混。** 前者决定条目怎么排，后者决定滚轮往哪转：

| 字段 | 管什么 | Demo 的取值 |
|---|---|---|
| `Reverse Content Order` | 第 0 条排在最上还是最下 | 不勾选（第 0 条在最上方，按配置的自然序） |
| `Reverse Scroll Direction` | 滚轮方向是否取反 | **勾选** |

> `Reverse Content Order` 自 2.3.1 起接管了动作列表的倒序显示。此前是本插件把数据数组整个翻过来实现的，于是「第几条」在数据层与配置层含义相反；改用呈现层开关后**数据索引不变**，`FocusedIndex` 拿到的就是配置里的自然序号。
>
> ⚠️ **想保持 2.3.1 之前那种「第 0 条在最下方」的观感，需要手动勾上 `Reverse Content Order`**（Demo 没有勾，故按正序显示）。两个开关彼此独立，勾哪个不影响另一个。

⚠️ **`Scroll Sensitivity` 在运行期会被列表取走并置 0**，这是有意的，不是 bug。原因是 `ScrollRect` 与 `UIAnimActionScrollList` 挂在同一个 GameObject 上，而 `ExecuteEvents` 会把滚轮事件派发给该物体上**全部** `IScrollHandler`——两者都会收到。不把 `ScrollRect` 的灵敏度清零，就会先被它按自己的像素值挪一下、再被列表按整数条挪一下，白抖一帧且位置错乱。清零后位移完全由列表给出，行为唯一。

- 这只改运行期的字段值，**不动预制体**；所以**运行时读到 `scrollSensitivity` 为 0 属正常**，别照着它去反推「滚轮坏了」。
- 预制体上那个值现在**只是历史遗留，改它没有任何效果**（1.7.8 前它才是步长）。要调一档滚多少，改 `Wheel Rows Per Notch`。
- 连滚数档时按**目标槽位**累加，而非按当前位置——否则每档都从半路重新起算，越滚越短。
- 一档的起点会先归到最近的整条上：常态下起点本就对齐、归整不改变它；若因关掉了拖拽吸附而停在半路，一档滚轮顺带把它拉回格上。

**⑤ 拖拽松手后的吸附对齐**（`com.ale.toolkit` ≥ 1.7.8）。

焦点列表的语义是「停在哪条就选中哪条」。拖拽停在两条之间时，既没有明确的选中项，焦点缩放曲线还会让上下两条都呈半放大态。自 2.3.1 起松手后会自动对齐：

| 字段 | 在哪 | 含义 |
|---|---|---|
| `Snap After Drag` | UIAnimActionScrollList | **松手是否吸附**。默认**开**。关掉则完全交还 ScrollRect（拖到哪停哪，2.3.1 之前的表现） |
| `Snap Tween Duration` | UIAnimActionScrollList | **吸附补间时长**（秒）。默认 0.15。0 = 瞬间对齐 |
| `Snap Velocity Threshold` | UIAnimActionScrollList | **惯性降到多慢才开始吸附**（像素/秒）。默认 200 |
| `Inertia` / `Deceleration Rate` | ScrollRect | 惯性本身仍是 ScrollRect 原生的，列表不碰 |

- **不吞惯性**：松手当帧只登记「待吸附」，先让 ScrollRect 的惯性照常滑，速度衰减到阈值以下才接管——「甩一下翻好几条」的手感因此保留。阈值调大 = 更早吸附（滑行更短促），调小 = 更贴近原生惯性，`0` = 等惯性完全停下。ScrollRect 没开 `Inertia` 时松手即吸附。
  > 之所以不等惯性自然归零：ScrollRect 的惯性是指数衰减，要到 `|v| < 1` 才清零，尾巴很长。那段慢速蠕动对选择动作毫无意义，还让吸附迟迟不来。
- **吸附目标就是当前焦点条目**，不是「重新找一条」——吸附与 `FocusedIndex` 用的是同一条反解，所以对齐过程中**选中项不会跳变**，只是把它从「最接近焦点线」挪到「正对焦点线」。
- 滚到两端时不会有多余动作：首尾留白保证了边界位置本就正对焦点线。

**⑥ 场景 EventSystem 的输入模块必须接线（最隐蔽的一条）。**

本系统有**两条互相独立**的输入通路，务必先分清：

| 通路 | 走什么 | 负责什么 |
|---|---|---|
| 角色交互 | `AnimSimulatorManager` 的 `ToolkitInputBinder` + **物理射线**（先查 2D 的 `Physics2D.GetRayIntersection`，再查 3D 的 `Physics.Raycast`） | 光标移动、列表的悬停淡入 / 展开、点击 / 拖拽 / 旋转 / 按压驱动动画 |
| 列表交互 | **UI EventSystem**（`GraphicRaycaster` + `InputSystemUIInputModule`） | 列表滚轮、格子点击 |

角色交互不靠 EventSystem 触发，只向它问一件事：光标是不是停在按钮、滑条这类能操作的界面上（见[界面盖住角色时](#界面盖住角色时)）。所以 EventSystem 一旦坏掉，**悬停展开一切正常，只有列表滚不动、格子点不动**——极易误判成列表本身的问题。检查项：

- EventSystem 上 `InputSystemUIInputModule` 的 `Actions Asset`，以及 `Point` / `Left Click` / `Scroll Wheel` 等动作引用，必须都指向工程内**确实存在**的 `.inputactions` 资产。引用指向一份已被删除的资产时，Inspector 里**看起来仍有名字**（如 `UI/ScrollWheel`），但实际解析为 null，不会有任何报错。
- 场景里的 `PlayerInput` 若设置了 `UI Input Module`，它会在运行时用**自己的** Actions 覆盖模块的 Actions Asset，并按「动作图名/动作名」重映射引用。**两边应指向同一份资产**，否则重映射可能整体落空、把引用全部洗成 null。
- Demo 场景就踩过这个坑：模块引用的是一份随 Fs 插件一起消失的 `.inputactions`（GUID 在工程中已不存在），十个动作引用全部解析失败，UI 指针事件一个都产不出来。现在模块与 `PlayerInput` 共用样例自带的 `Assets/Input/AnimSimulatorDemoInput.inputactions`。

#### 排错速查

| 症状 | 最可能的原因 | 怎么确认 |
|---|---|---|
| 条目全挤在列表顶部，滚轮完全没反应 | ① 缺首尾留白（toolkit < 1.7.1） | 比一下 Content 高度是否 ≤ Viewport 高度 |
| 首尾几条动作永远选不中，中间的正常 | ① 同上 | 滚到底，看焦点能否落到最后一条 |
| 只有压在格子上才滚得动，空隙处滚不动 | ② Viewport 缺可命中 Image，或勾了 Cull Transparent Mesh | 查 Viewport 的 Image 与 CanvasRenderer |
| 滚轮和格子点击都没反应，但悬停展开正常 | ⑥ EventSystem 输入模块引用失效 | 播放时查模块的 `scrollWheel` / `point` 是否为空 |
| 动作名看不见，只剩中间的图标 | ③ Viewport 太窄，被 RectMask2D 裁掉 | 把 Viewport 加宽，看标签是否回来 |
| 一档滚轮总停在两条之间 | ④ toolkit < 1.7.8：那时步长是 Scroll Sensitivity 的像素值，与行距不等就会卡半路 | 升级 toolkit；升级前的权宜之计是令其等于 Cell Prefab 高度 × Row Pitch Scale |
| 一档滚轮跳过好几条 | ④ `Wheel Rows Per Notch` 大于 1 | 改回 1 |
| 改了 Scroll Sensitivity 但滚轮距离没变化 | ④ 1.7.8 起它已不决定位移量 | 改 `Wheel Rows Per Notch` |
| 焦点条目明显偏下，对不准视口中线 | ① toolkit < 1.7.5，格子轴心在顶端、放大只向下长开 | 量一下偏移是否恰为 (缩放 − 1) × 行距 / 2 |
| 想调条目疏密，却只能改格子预制体高度 | ① toolkit < 1.7.5，没有 Row Pitch Scale | 升级 toolkit 后改倍率，不要动预制体高度 |
| 升级到 2.3.1 后动作变成正序显示了 | ④ UI 预制体上没勾 `Reverse Content Order`（该职责已从插件代码移到列表上；Demo 也没勾） | 想要倒序就在 `UIAnimActionScrollList` 上勾选它 |
| 滚轮方向不对，但拖拽是对的 | ④ `Reverse Scroll Direction` 勾反了 | 它只作用于滚轮，拖拽不受其影响 |
| 滚轮切换条目是瞬间跳变的 | ④ Scroll Tween Duration 为 0，或 toolkit < 1.7.2 | 把它设为 0.1 左右 |
| 滚轮位移过慢 / 拖沓 | ④ Scroll Tween Duration 过大 | 0.1 秒是较跟手的取值，超过 0.2 会明显发黏 |
| 运行时看到 Scroll Sensitivity 变成 0 | 正常现象，列表按 ④ 接管了滚轮 | 看预制体上的值是否仍是行高 |
| 拖拽松手后停在两条之间 | ⑤ `Snap After Drag` 没勾，或 toolkit < 1.7.8 | 勾上它；低版本 toolkit 没有这个字段 |
| 松手后要等好一会儿才对齐 | ⑤ `Snap Velocity Threshold` 太小，惯性尾巴拖太久 | 调大到 200～400 试试 |
| 松手立刻被"吸"住，甩不动几条 | ⑤ 阈值太大，或 ScrollRect 关了 `Inertia` | 调小阈值；确认 ScrollRect 的 `Inertia` 是勾上的 |
| 吸附时选中项跳到了别的动作上 | 不会发生：吸附目标就是当前焦点条目 | 若确有此现象，先查 `Scroll Sensitivity` 是否 ≠ 行距 |
| 格子位置错乱 / 相互重叠 | Content 上挂了 Layout Group 或 Content Size Fitter | 移除这些组件，定位交回虚拟滚动 |
| 列表已淡出却仍挡住背后的点击 | 开合动画未把 `Blocks Raycasts` 归 0 | 查 `A_ListClose` / `A_FadeOut` / `A_TipOnly` 的曲线 |
| Random 播放器的点击提示不放大、不旋转，比 Operate 的"小一号" | UI 预制体缺 `A_TipOnly` 状态与 `TriggerTipOnly` 参数 | 看控制台是否有「没有 TriggerTipOnly 参数」的告警 |
| Random 播放器悬停时列表也铺开了 | `A_TipOnly` 里 `CircularScrollingList` 的两条曲线没归 0 | 查该剪辑的 `CanvasGroup.Alpha` / `BlocksRaycasts` 是否恒 0 |
| 光标一离开，某个播放器的提示圈就整个消失（别的还在） | 关闭分支把它判成了「不接受点击」 | 查该播放器的 `Anim Action Player Type` 是不是 ProgressBar |
| 按下动作时完全不播操作提示 | UI 预制体上 `Operation Tip Animator` 没接 | 看控制台是否有「没有接『操作提示 Animator』」的告警；更新 UI 预制体 |
| 只有某一种操作类型不播提示 | `AC_OperationTip` 缺对应的触发器或状态 | 查控制器上 `TriggerTipClick/Drag/Rotate/Press` 四个参数是否齐全 |
| 提示播了，但上一次的那组图形还留在屏幕上 | 剪辑没把其余三组的 alpha 按住 0（状态 Write Defaults 是关着的） | 四段剪辑都必须写全四个分组的 `CanvasGroup.Alpha` |
| 拖拽提示的箭头方向与实际拖拽方向对不上 | 动作的 `Action Direction X/Y/Z` 与预期不符 | 基准方向是 **+Y**；`Euler(X,Y,Z) * up` 算出来的才是实际拖拽轴 |
| 旋转提示的手变成了左手 | `Operation Tip Rotate Finger` 没接 | 逆时针会镜像整组，手指需反向再镜像一次才不翻手形 |

#### 运行期自检片段

排查"到底是列表的问题还是 EventSystem 的问题"时，进入播放模式后执行下面这段即可分辨。它先看输入模块有没有动作，再直接给列表合成一个滚轮事件——**若合成事件能滚而实际滚轮不能，问题就一定在 EventSystem 一侧**。

```csharp
// 1) 输入模块是否拿得到动作
var uim = UnityEngine.EventSystems.EventSystem.current.currentInputModule
          as UnityEngine.InputSystem.UI.InputSystemUIInputModule;
Debug.Log($"scrollWheel = {(uim.scrollWheel?.action == null ? "未接线!" : uim.scrollWheel.action.name)}");
Debug.Log($"point       = {(uim.point?.action == null ? "未接线!" : uim.point.action.name)}");

// 2) 给列表合成一个滚轮事件，看 Content 会不会动
var scrollRect = /* 列表上的 ScrollRect */;
var ped = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
{
    position    = RectTransformUtility.WorldToScreenPoint(null, scrollRect.viewport.position),
    scrollDelta = new Vector2(0f, -1f),   // 向下滚一档
};
var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
UnityEngine.EventSystems.EventSystem.current.RaycastAll(ped, hits);
Debug.Log($"射线命中 {hits.Count} 个，最上层 = {(hits.Count > 0 ? hits[0].gameObject.name : "无")}");
if (hits.Count > 0)
{
    ped.pointerCurrentRaycast = hits[0];
    var handler = UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(
        hits[0].gameObject, ped, UnityEngine.EventSystems.ExecuteEvents.scrollHandler);
    Debug.Log($"滚轮由 {(handler ? handler.name : "无人")} 处理，Content = {scrollRect.content.anchoredPosition}");
}
```

判读方式：

- **射线命中 0 个** → 列表处于收起态（`Blocks Raycasts` 为 0），或要点 ② 没配好。
- **命中了但"无人处理"** → 命中的对象不在 ScrollRect 的子树下（例如被某个兄弟节点的图形挡在了上层）。
- **Content 动了，但实际滚轮不动** → 列表侧没问题，去查要点 ⑥ 的输入模块。

## 背景预制体

背景预制体 需要放置在 系统配置中 [资源文件路径](#资源文件路径) 中指定的背景文件夹路径下，才可以在动画模拟器系统中进行配置与使用。\
背景预制体 与 角色预制体的 配置方式 其实是相同的，都是把 Spine / Live2D / Unity 动画资源导入到Unity中，制作成预制体，并挂载 AnimActor组件 与对应的动画控制器（SpineAnimator / Live2DAnimator / UnityAnimator）来完成。\
做出区分是为了方便 分类整理，以及在系统配置中，能够区分背景与角色的文件夹路径，来进行不同的资源管理。

## 存档

`AnimSimulatorManager` 不会自己存档：等级、进度和穿着默认只在本次运行里有效。要让它们重启后还在，就用下面两个方法，存到哪、什么时候存由你决定。

| 调用 | 效果 |
|---|---|
| `SaveData()` | 返回一份 `AnimSimulatorSaveData`，可以直接交给 `JsonUtility` 或别的序列化库 |
| `LoadData(数据)` | 整份读回，替换现在的状态，同一帧刷新动作的解锁条件 |

把下面的脚本挂到场景里任意物体上，就会在退出时存进文件、下次进来时读回：

```csharp
using System.IO;
using Ale.AnimSimulatorSystem;
using UnityEngine;

public class AnimSimulatorSaveExample : MonoBehaviour
{
    private static string FilePath => Path.Combine(Application.persistentDataPath, "AnimSimulator.json");

    // 放在 Start：管理器在 Awake 里初始化，更早的话它还没准备好
    private void Start()
    {
        if (!File.Exists(FilePath)) return;
        var data = JsonUtility.FromJson<AnimSimulatorSaveData>(File.ReadAllText(FilePath));
        AnimSimulatorManager.Instance.LoadData(data);
    }

    // 不要放在 OnDestroy：那时角色可能已经销毁，穿着会存不全
    private void OnApplicationQuit()
    {
        File.WriteAllText(FilePath, JsonUtility.ToJson(AnimSimulatorManager.Instance.SaveData()));
    }
}
```

存下的内容：

- 每条等级进度条的等级与经验，每条动作进度条的进度，以及它的 Action Play Configs 里每一条已经播放的次数（只有配了 Action Play Count 的才用得上）。
- 每个出现过的角色，各皮肤组选中的皮肤。只管经管理器加载的角色；自己摆进场景的，用它身上 `AnimActor` 的 `SaveData` / `LoadData`。

读回时：

- 角色已经在场的立刻换装；还没加载的，等它出现的那一刻就穿着存档里的皮肤。
- 是整份替换，不是合并：存档里没有的进度条归零，没有的角色换回默认穿着。所以可以直接用来切换存档位。
- 不触发 `UILevelProgressBar.OnLevelNumberChanged`，在这个事件里发升级奖励的不会重复发。
- 进度已经够自动触发门槛的，照常触发。
- 正在播的动作不会停，但它不再给进度条加进度，免得加到读进来的存档上；读档之后开始的动作照常加。
- 传入 `null` 或空的存档，警告一条，现有状态不变。

更新游戏时，已经发出去的存档靠名称对应，请留意：

- ⚠️ 进度条的 Progress Name、角色预制体名、Skin Group Name、皮肤名**改了名就对不上**，按删掉处理。角色预制体换文件夹没有关系，但不同角色的预制体不能同名。
- ⚠️ 已播放的次数按 Action Play Configs 的先后对应，**新的请加在末尾**。
- 删掉的进度条与皮肤会跳过。等级超过现在上限的收到上限，经验超过升级所需的照常升级。

什么时候存：退出时、动作完成时、切换界面时都可以。在升级事件（`OnLevelNumberChanged`）里存也行，等级、经验、扣掉的进度与已播放次数是对得上的。一个动作同时给好几条进度条加进度时，在事件里存只含已经加上的那几条；要存全，就等到下一帧再存。

没有存下的：正在播的动作、动作列表选中了哪一条、随机动作的次数上限（Random Type Play Limit）与顺序播放轮到了哪一条（都是每次加载角色重新开始），以及不同皮肤组之间穿上的先后——读回后按皮肤组的顺序叠加，只有不同组的皮肤占同一个部位时才看得出来。界面的显示设置自己存在 `PlayerPrefs` 里，见下一节。

## UI 显示配置

自 2.8.0 起，画面**右下角有一个眼睛按钮**，点开是一列配置项，再点收起。每行从左到右是「功能名称」「显示开关」「透明度滑条」，开关默认全开、透明度默认全 1.0。

设置会**存进 `PlayerPrefs`**（六个键，前缀 `AnimSim.Display.`），下次进来还在。

面板由 `AnimSimulatorConfig` 上的 **Ui Display Config Panel Prefab** 指定，**留空则不创建**——老工程升级上来不会凭空多出一个按钮。

### 三条配置各自控什么

| 条目 | 显示开关 | 透明度 |
|---|---|---|
| **UI** | 根 `CanvasGroup` 的 Alpha 归 0 + `Blocks Raycasts` 置 false（**不停用 Canvas 物体**） | 根 `CanvasGroup` 的 Alpha，**下限 10%** |
| **操作点** | 控制提示圈**在空闲时**是否显示。关掉后空闲时缩至消失，但**鼠标悬停时放大 + 快速旋转的表现完全不变**——那是操作反馈，不是常驻提示 | 提示圈整体的透明度 |
| **操作提示** | 按下动作时是否播放手指提示。关掉后**根本不播**，也不做方向计算 | 整套提示的透明度 |

> ⚠️ **透明度是相乘的，不是绝对值。** 提示圈淡入时动画会把圈图自身的 `m_Color.a` 压到 0.78，滑条的值叠在它上面。所以滑条拉满（1.0）等于**维持现有观感**，而不是「变成全不透明」。

> **「UI」的显示开关不会停用 Canvas 物体**，只把 Alpha 归 0 并停止拦截射线。停用物体会把它下面所有组件的 `Update` 与协程一并停掉、还会走一遍 `OnDisable`/`OnEnable`，某些组件的状态会因此错乱；而 alpha 归零 + 不吃射线同样达到「看不见且点不着」。
>
> 激活态只由 `StartAnimSimulator` / `StopAnimSimulator` 负责——**两层各管一样东西**，系统级管激活、用户级管透明度与射线。

> 「UI 透明度」同时也是**淡入动画的目标值**。此前 `FadeInUI` 把 alpha 写死补间到 1，那样滑条设的值每次淡入都会被抹回不透明。

> ⚠️ **「UI」的透明度拖不到 0，下限是 10%**（`AnimSimulatorManager.UiDisplayAlphaMin`）。调到全透明会把自己锁死——根 Canvas 还激活着（显示开关仍是开的），而下面那条「点击任意处恢复」**只认显示开关、对透明度不生效**；与此同时配置面板自己也一起看不见了，只能凭记忆盲点右下角才有救。
>
> 钳制做在**管理器侧**（写入与读取都钳），面板上滑条的最小值只是让手感一致——即使有人把预制体上的`Alpha Min` 改回 0，界面也不会真的被调没。**操作点与操作提示不设下限**：它们归零时配置面板仍看得见，随时能调回来。

### 关掉 UI 之后怎么回来

**点击屏幕任意处即可恢复。** 关 UI 的用途就是把画面让出来看角色或 CG，看完随手一点就回来——所以配置面板自己也在受控 Canvas 内部，会跟着一起消失，不必留在画面上碍事。

那一次点击会被**吃掉**，不派发给角色：否则「想清屏看看画面」的那一下会顺手触发一个动作。

恢复只对**玩家自己关掉**的情况生效。`StopAnimSimulator()` 关掉的 UI 属于系统级，不会被随便一次点击唤回来——两层可见性是正交的，最终显示 = 系统级与用户级皆为真。

**配置列表展开时，点面板以外的任意位置即可收起它**，那一次点击不会派发给角色。眼睛按钮与配置列表本身算「面板之内」，点它们不触发收起——前者留给按钮自己切换，后者是正在改配置。

> **配置面板展开期间，角色交互会被挂起**，点在面板的空白处也不会点到角色。

### 界面盖住角色时

你自己的弹窗、菜单可以直接放在角色前面，点按钮、拖滑条不会穿透到角色，光标停在上面时动作列表也不展开。规则如下：

- 只看光标下**最上层**的 UGUI 元素。它或它的父级能响应点击、按下或拖拽（`Button`、`Toggle`、`Slider`、`ScrollRect`、`EventTrigger` 等，置灰的也算），这一下就归界面。
- 只是一张图片或文字、本身不能操作的，不拦，角色照常响应。
- 动作列表不算界面，它本来就盖在角色的热点上。
- 点进度条按钮打开动作列表后，在挑动作之前，那个按钮也不算界面：原地再点一下就是挑动作。
- 已经按住角色在拖的，划过按钮不会打断，在按钮上松手照常收尾。
- 场景里没有 `EventSystem` 时不做这项判断。

想让某个能操作的元素不拦（例如只用来显示的滑条），去掉它各个图片的 `Raycast Target`。画在角色**后面**的可操作界面（例如铺满屏幕的背景按钮）同样会拦，也这样处理。

想在整个面板打开期间都不响应角色，或界面不是用 UGUI 做的，就在打开时把 `AnimSimulatorManager.Instance.IsUiCapturingInput` 设为 `true`，关闭时设回 `false`。包自带的配置面板也用这个标记，它收起时会设回 `false`。

### 接线与降级

动作列表 UI 预制体上新增了两个字段（Demo 的 `UIAnimActionList.prefab` 已接好）：

| 字段 | 指向 | 缺失时 |
|---|---|---|
| **Click Tip Idle Root** | `CircleClickTip/ImgCircleClickTip` | 关闭「操作点」时提示圈不会在空闲态消失（透明度仍生效），播放器取消 Show Click Tip 也不起作用。遇到时告警一次 |
| **Operation Tip Canvas Group** | `OperationTip` 节点上的 `CanvasGroup`（新增组件） | 操作提示的透明度不生效（显示开关仍有效）。告警一次 |

沿用旧预制体**不会报错**，只是对应的那一半功能静默失效。要完整启用，把 Demo 的 `UIAnimActionList.prefab` 更新过去即可。

> **为什么是这两个节点。** `CircleClickTip` 全靠动画驱动、没有任何 C# 参与。逐条比对五个剪辑的曲线绑定后可以确认：动画写的是 `CircleClickTip` 的 `m_LocalScale` / `localEulerAnglesRaw`，以及 `ImgCircleClickTip` 的 `localEulerAnglesRaw` / `m_Color.a`——恰好**没写**前者的 CanvasGroup alpha 与后者的 scale。这两条空通道正好够用，且不会与动画抢写同一属性（抢写的结果是代码写进去当帧就被覆盖，且毫无报错）。
>
> 同理，`OperationTip` 的四个子分组的 CanvasGroup 被剪辑逐帧写死（每段剪辑都写全四组的 alpha），只有**根节点**这一层是空的，所以透明度加在根节点上。
