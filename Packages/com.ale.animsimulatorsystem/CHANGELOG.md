# 更新日志（Changelog）

本文件记录 Anim Simulator System（`com.ale.animsimulatorsystem`）的所有重要变更。

格式参考 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.0.0/)，版本号遵循 [语义化版本](https://semver.org/lang/zh-CN/)。

## [未发布]

### 新增

- **拖拽动作新增「结算」**（`AnimAction` 的 `dragSettleThreshold`、`dragSettleOnRelease`、`dragSettleSpeed`）：结算阈值大于 0 时，进度达到阈值就自动补到头并生效，没到就松手的自动退回起点、不生效。结算时机可以选松手时（适合拖过一半算成、没过一半弹回的来回切换），或拖过线立刻结算（适合拽一下就脱落）。玩家拖着的时候不生效，拖回去再松手可以反悔。阈值默认 0，原有的拖拽动作不变。
- **拖拽动作新增「从按下的位置起算」**（`AnimAction.dragFromPressPos`，默认不勾）：进度按光标相对按下位置挪了多远来算，按在播放器的哪里都从起点开始，不会因为按偏了先跳一下。
- **`AnimActionPlayer` 新增「显示点击提示」（Show Click Tip，默认勾选）**：取消后这个播放器的提示圈始终不显示，悬停时也不出现；动作列表、按下时的操作提示不受影响。给靠别的方式提示「这里能点」的播放器用，例如悬停时换光标图标的热区。代码里读 `AnimActionPlayer.ShowClickTip`。原有的预制体不用改，默认是显示。

### 变更

- **接受点击的播放器一条满足条件的动作都没有时，点击提示不再显示，悬停也不展开**：以前提示圈照样常驻，点了却没反应。现在等有动作可用了（升级、条件变化）再自己出现，动作又全锁上时自己消失。动作正在播放、提示被收起期间条件变了，不会提前冒出来。

### 修复

#### 点击与输入

- **左键动作是 Button 或 Value 类型时，拖拽、旋转、按压一按下就结束**：Unity 新建的动作默认就是 Button 类型。现在三种类型都能用，按住能一直操作，松手才结束。输入动作怎么配，见 README「输入」。
- **`ProgressBar` 类型的播放器第一次悬停时能白点一次**，播出动作却不扣进度：现在从一开始就点不动，用进度条按钮打开列表挑动作时照常。用代码直接调它的 `OnLeftClickDown` 也一样会返回 `false`。
- **光标停着不动、角色才加载出来或恢复显示时，点了没反应，要先动一下光标**：现在动作列表自己展开，直接点就有反应。光标底下换成了另一个播放器时，点到的也是眼前这个，不再是原来那个。
- **反复用进度条按钮，播放器每次朝相机挪近一点，次数多了列表一打开就收起**：现在挪到光标处时离相机的远近不变，透视相机下也正好在光标正下方。
- **播放器上次就留在进度条按钮底下时，再点按钮打开列表、光标不动再点一下，可能挑不中**：角色动画把播放器带开一点就会这样，现在照常挑中。

#### 动作进度条

- **自动触发的按压动作给自己那条进度条加的不少于消耗时，会没完没了地重播**：例如消耗 50、动作加 60，喂一次进度就停不下来，进度还越涨越高。现在只播一次，等别处再改变进度才有下一次；只加回一部分的照常接着播，直到不够为止。在它的 `OnAnimActionTakeEffect` 事件里发奖励加进度的也一样。规则见 README「动作进度条 配置」里的 Auto。
- **随机播放时，没锁的动作次数用完、另一条之后才解锁，自动触发不会补上**，要等进度再变一次：现在解锁就触发。
- **只用 `AnimActor.FadeOut()` 隐藏角色时，自动触发照样播放并扣进度**：现在隐藏期间等着，`FadeIn()` 之后再触发。

#### 淡入淡出与退场

- **淡入淡出到一半就反过来时，角色会闪一下**：例如快速隐藏又恢复、刚进场就退场、换到另一个模型又马上换回来。以前先跳到全显或全隐再往回走，现在从当时的透明度接着走，时长不变，模型物体也不会被停用再激活一次。
- **角色刚实例化、还没初始化完就调用 `AnimatorBase.DestroyAnim`，会照常淡入，到时间突然消失**：现在画面上什么都不出现，返回 `false`，可以直接销毁。勾了「初始化时显示」（Is Display On Init）的，从显示的样子淡出。
- **`DestroyAnim` 退场后接着用同一个角色，添加原来的状态、或同一个模型的另一个状态，角色不出现**：现在照常显示并播放。
- **切走状态时清掉的动画，之后在同一条轨道上播完别的动作，又自己播起来**：现在清掉就不再恢复。

### 兼容

- 靠「没有可用动作的播放器也显示提示圈」来占位的用法会受影响：想让提示一直在，给它留一条无条件的动作。

## [2.15.0] - 2026-12-27

**宿主接入时的毛刺收拾干净**：点按钮不再穿透到角色，选择按钮与自动触发不再误算进度，隐藏与退场不再漏掉模型；安装包小了约 12 MB，使用文档有了英文版与日文版。

> ⚠️ **有两处行为变了，升级前请看下面的「兼容」**：能操作的界面会挡住后面的角色；角色隐藏期间换上的新模型，等恢复显示时才出现。

### 新增

- **使用文档的英文版与日文版**：根目录与包内各有 `README_EN.md`、`README_JA.md`，页首互相切换；欢迎窗口的「查看使用文档」按界面语言打开对应的一份，找不到时打开中文版。
- **`AnimSimulatorManager.AnimActorCurrent` 公开（只读）**：直接取管理器加载的当前角色，不用再到子物体里找。没有角色、还在加载、已经卸载时是空的。用法见 README「开始、结束与切换角色」。
- **等级进度条新增「文字 等级」与「等级的内容」两项**（`UILevelProgressBar` 的 `txtLevel`、`uiDisplayLevel`，可选）：绑上后「等级:」跟着语言切换；不绑时和以前一样。自己做过等级条预制体的，想要跟随语言需要绑一下。

### 修复

#### 点击与拖拽

- **界面盖住角色时，点按钮、拖滑条会同时触发角色的动作**：现在归界面，角色不响应，光标停在上面时动作列表也不展开。只是一张图片、本身不能操作的不拦；动作列表照旧；已经按住角色在拖的，划过按钮、在按钮上松手都不受影响。规则见 README「界面盖住角色时」。
- **起播延时或轨道被占用期间把光标拖到位就停住，动画不跟过去**：现在动画拿到轨道后自己走到对应位置。

#### 动作进度条

- **点了「选择」类型的进度条按钮又没挑动作，之后正常点那个播放器会被扣进度、记次数**：现在光标移开、列表收起、隐藏、读档等都算放弃，之后的点击与按钮无关。挑中动作的那一刻会再查一次进度与次数，不够就不播也不扣。
- **等玩家挑动作时，同一个播放器被自动触发，玩家挑的动作就不扣进度了**：自动触发现在等玩家挑完或放弃。
- **本来不接受点击的播放器，挑过一次动作后不移开光标再点，会白播一次**：现在点不动，要再点一次按钮。
- **`PlayAnimActionByType` 用 `Select` 类型传入的完成回调收不到**：现在玩家挑的动作做完后会来一次。
- **够自动触发的门槛时目标的动作全锁着，解锁后不触发，要等进度再变一次**：现在解锁就触发。
- **循环动作被顶掉、它的完成回调里结束了模拟器，新动作照样起播并扣进度**：现在不播也不扣，自动触发的留到重新开始后。
- **自动触发顶掉循环动作时，那条动作的完成回调里换了角色，这次触发就丢了**：现在等新角色出现后补上。
- **点「选择」按钮后马上移动光标，刚打开的列表可能当场收起**：现在光标还在播放器范围内就一直开着。

#### 隐藏与退场

- **`AnimatorBase.DestroyAnim` 只淡出默认模型，专用模型到时间突然消失**：现在正在显示的模型一起淡出。返回值与等待时间的含义不变；没有默认模型、只有专用模型在显示的，现在也返回 `true`。
- **角色隐藏期间切换状态，新状态的模型当场冒出来**：现在等恢复显示时才出现，期间又移除的不再出现。
- **刚换模型就退场、刚隐藏就切状态时，正在淡出的旧模型会突然消失**：现在从当时的透明度接着淡完。
- **刚实例化角色就调用 `AnimActor.FadeIn()`，没有状态在用的默认模型也跟着显示出来，而且一直留着**：现在只出现初始状态用的模型。
- **隐藏的淡出刚结束时，挂在模型下面的组件在 `OnDisable` 里换了状态，之后恢复显示，模型会闪一下又消失**：现在正常显示。

#### 界面与演示

- **在 Unity 2022.3 里导入样例，界面文字全都不显示，编辑器还可能崩溃**：样例的字体资产是用 Unity 6 存的，旧版 TextMeshPro 读不全。现在两个版本都能用。已经导入过样例的 2022.3 工程，请重新导入一次。
- **动作、皮肤、皮肤组没配图标时显示一个白方块**：现在不显示图片，文字位置不变。
- **演示里切换语言时，进度条上的「等级:」一直是中文**：现在跟随语言；俄语、法语这类较长的进度名称自动缩小，不和等级叠在一起。
- **Spine 与 Live2D 演示的动作名只有中文，还有一条占位名「动作-测试」**：现在七种语言都有，只显示动作本身。
- **Spine 演示的「下蹲-按压」加到了「打量熟练度」上**：现在加「下蹲熟练度」，数值不变。
- **在演示角色 `Actor_Test_1` 上调用 `RepackedSkin()` 报错**：它的图集现在按原尺寸导入。

### 变更

- `PlayAnimActionByType` 与 `PlayAnimActionPlayerByType` 末尾新增可选参数 `canPlaySelected`：`Select` 类型在玩家挑中动作的那一刻用它再问一次能不能播。原来的调用不用改。
- README「系统配置」一节的截图重新截取，创建配置的菜单路径与现在一致。
- **演示的动作列表弧线重新调过**：`UIAnimActionList` 预制体上的 `Focus Offset Curve` 从估算值换成圆弧，视口上下边缘向右错开 60 像素（原来 30）。紧挨焦点的两条位置几乎没变，差别主要在最上、最下两条。已经复制到工程里的旧样例不会自动变，想要一样的效果照这条曲线改。
- **安装包小了约 12 MB**：样例自带的中文字体裁成常用字版（10.6 MB → 2.7 MB），说明文档里的 14 张美术图改为 WebP（8.3 MB → 3.7 MB）。字体裁剪后的内部名字是 `Ale Demo Sans SC`，文件名与 GUID 不变。在样例里填常用字以外的字会显示方框，换回完整字体的办法见 README。
- `UIBaseProgressBar.RefreshDisplayName` 改为 `protected virtual`，自己做的进度条可以重写它。
- **使用文档改正了几处过时的说明**：皮肤列表与动作列表的组件参数、两个文件夹字段该填什么、动作进度条的填充比例、欢迎窗口的区块名等，删掉两张旧组件的截图。

### 兼容

- 用 `StopAnimSimulator(false)` 或 `AnimActor.FadeOut()` 隐藏的角色，隐藏期间用 `AddAnimState` / `SwitchAnimStateArray` 换上新的模型，不会再自己显示出来，它的动画也从恢复显示时开始播。要让角色出现，请调用 `StartAnimSimulator()` 或 `AnimActor.FadeIn()`。角色还没初始化完就 `FadeOut()` 的也一样。
- 能操作的界面元素现在会挡住后面的角色，包括只用来显示进度的 `Slider` 和铺满屏幕的透明按钮。不想让它挡，去掉它各个图片的 `Raycast Target`。

## [2.14.0] - 2026-12-27

**补上存档，Unity 后端有了动画过渡和自己的演示角色**，并修掉一批操作、隐藏与多模型的缺陷。

> ⚠️ **有几处行为变了，升级前请看下面的「兼容」**。最容易看出来的两条：Unity 后端换动画从硬切变成 0.2 秒过渡；切换角色再切回来，换过的衣服不再变回默认。

### 新增

- **整体存档**：`AnimSimulatorManager.SaveData()` 导出等级、进度、动作已播放次数和每个角色的穿着，`LoadData()` 一次读回，动作的解锁条件同一帧刷新。数据 `AnimSimulatorSaveData` 可以直接用 `JsonUtility` 序列化；存到哪、什么时候存由你决定。用法见 README「存档」。
- **Unity 后端的动画过渡**：切换、停止、恢复动画时姿势平滑接上，不再一帧硬切。时长由 `UnityAnimator` 的 `Unity Fade Duration` 配置，默认 0.2 秒，不超过新动画播一遍所需时间的 30%。带换图、开关、翻转的剪辑照旧立刻切换。说明见 README「Unity Animator 接入」的「八、动画过渡」。
- **只用 Unity 自带动画的演示场景** `AnimSimulatorSystemDemo_Unity.unity`：不装 Spine、Cubism 就能体验。角色是一个小机器人，四种操作、换装、进度条与自动跳舞都有；配置 `AnimSimulatorConfig_Robot` 与七种语言的文字随样例带着。

### 修复

#### 操作与动作事件

- **反向的拖拽、旋转，光标正好经过中心点时跳到终点**：会多算进度，还可能误触发 `OnAnimActionTakeEffect`。现在拖拽回到起点；旋转在中心点没有角度可言，停在原处。
- **加进度时引发的回调（例如升级）里停掉或换掉动作，`OnAnimActionTakeEffect` 就不来了**：现在照样来一次；点击动作换播时，也不会再误发给换上来的那条。反过来，在这个事件里停掉或换掉动作，最后那点进度也不会丢，仍算给原来的动作。
- **在动作开始的那一刻换播同一个播放器的另一条动作，进度会扣两次、次数记两次**：现在只算一次。
- **在 `OnAnimActionStarted` 里停掉刚播的动作、又给同一个播放器换播另一条，提示圈会消失**：现在一直都在。
- **按住左键时停用管理器，重新启用后第一次点击没反应**：现在有效。

#### 开始、隐藏与卸载

- **用专用模型的角色隐藏不了**：`StopAnimSimulator(false)`、`AnimActor.FadeOut()` 现在会隐藏正在显示的全部模型，恢复时只出现原来那几个，没在用的默认模型不再冒出来。
- **在 `AnimActor.OnInitComplete` 里调用 `StopAnimSimulator(false)`，角色可能随后自己冒出来**：动画组件比它晚初始化时才会这样。现在保持隐藏，重新开始时才出现。在穿默认皮肤的回调里调用的，重新开始后角色再也不出现，也一并修掉。
- **UI 显示配置面板展开时隐藏再开始，拖它的滑条会穿透到角色身上**：现在面板会随界面一起收起。
- **管理器被销毁（例如换场景）时，它加载的角色与背景资源不释放**：现在一并释放，还在加载的也会作废。

#### 状态与各后端

- **刚创建角色就调用 `AddAnimState`，加的状态会丢**：现在和初始状态一起生效。刚创建就调用 `SwitchAnimStateArray` 的，以你给的为准，不再被初始状态盖掉；`RemoveAnimState` 也能去掉初始状态。
- **Live2D 换模型后，新动作约 0.2 秒就停**：现在不会被误停。动作仍只作用在动作控制器所在的模型上。
- **Live2D 的两条子轨道互相顶掉，没有任何提示**：现在警告一次，写明去「轨道映射」里指定不同的层。
- **Spine 循环动画的进度从第二遍起不再变化**：`GetAnimProgress` 现在每一遍都从 0 走到 1，倒放时从 1 走到 0。
- **Spine 单次倒放播完后，淡出时姿势会跳一下**：现在停在开头那一帧再淡出。单帧姿势勾了倒放也能正常显示。

#### 安装与样例

- **装 Cubism 5-r.4.x 时本插件编译不过**（Unity 2022.3 只能用这个版本）：现在 5-r.4.1 与 5-r.5 都能编译。
- **全新工程里导入样例后点不动、拖不动**：场景引用的输入动作表没有随样例带上。现在样例自带一份。
- **全新工程里样例的中文全是方框**：引用的字体只在本仓库里。现在样例自带 Noto Sans SC（OFL 授权），安装包因此大了约 11 MB。
- **打包运行样例时报“找不到资产表”的异常**：样例里按语言换字体的设置引用了本仓库的资产表。现在样例不换字体。
- 样例预制体里几处早已失效的图标引用清掉。
- **README 补上**：各 Unity 版本该用哪个 Cubism 版本，以及全新工程运行样例前要做的几步。

### 变更

- 文档配图压缩（截图转无损 WebP，美术效果图转 JPEG 质量 90），`Docs~` 从约 33 MB 降到约 11 MB。
- **演示的进度条改用中性名称**：心情、活力，以及打量、跳舞、下蹲、走路四条熟练度；配置、角色、解锁条件与七种语言一起换掉，数值与玩法不变。README 的相关截图重新截过。

### 兼容

- **无预制体改动**。`UnityAnimator` 多出来的配置项自动取默认值。
- **新演示和新的进度条名称，要重新导入样例才能拿到**。

**可能要你改东西的：**

- **已经在用 Unity 后端的角色，换动画会从硬切变成 0.2 秒过渡**。想保持原样，把 `Unity Fade Duration` 填 0。
- **切换角色后，换过的衣服不再变回默认**：切到别的角色再切回来，或结束后重新加载同一个角色，还穿着原来那件。想换回默认的，自己调用 `AnimActor.AddSkin` / `RemoveSkin`。
- **角色 `Start` 之前增删、切换的状态，到 `Start` 才生效**，不再当场起播。
- **拖拽、按压到 100% 时，先触发 `OnAnimActionTakeEffect`，再加最后那一点进度**：原来反过来。在这个事件里读进度的，会读到差最后一点的数值（阻尼时间为 0、一下拖到头的，差的是整段）。
- **照着演示的进度条名称写过代码的，要跟着改名**。自己工程里起的名称不受影响。

**不用改、但表现会不一样的：**

- **`UILevelProgressBar.OnLevelNumberChanged` 触发时，经验已经结算完**：原来在事件里读到的还是升级前的经验，在这里存档会多出一级。在事件里再加经验的，加的那份也不再丢。
- **由动作进度条触发的点击动作，先扣进度、记次数，再加它自己的进度**：原来反过来，在升级时存档会存下“经验已到手、代价还没付”，读档可以反复拿。进度条接近 `Progress Value Limit`、动作又给同一条加进度时，结果会略有不同：上限 300，在 290 时扣 50 加 20，原来得 250，现在得 260。若扣掉之后，另一条进度条的显示条件不再满足，动作给那一条加的进度就不算了。
- **已经结束时，再调用一次 `StopAnimSimulator()` 会卸载角色与背景**：原来先 `StopAnimSimulator(false)` 隐藏的，得重新开始再结束才能卸载。
- **管理器停用时，按住的左键当作松手**：正在做的拖拽、按压照常收尾。

## [2.13.0] - 2026-12-27

**修复一批会让玩家看到错误画面、拿到错误进度的缺陷**：动作卡住不结束、进度多加或漏触发、切换状态时闪烁、加载与换装错乱。

> ⚠️ **有几处行为变了，升级前请看下面的「兼容」**。最要紧的一条：没调用过 `StartAnimSimulator` 就不响应点击。

### 新增

- **`AnimSimulatorManager.IsAnimSimulatorStarted`**：模拟器是否已开始。在完成回调里接播下一个动作的，用它判断是否已经结束。
- **`AnimatorBase.PlayAnim` 返回是否播成**（原来没有返回值）。配了起播延时的，会在等待之前先确认动画存在。
- **运行时测试程序集** `Ale.AnimSimulatorSystem.Tests`（`Tests/Runtime/`），在 Test Runner 的 PlayMode 里运行，不进玩家的包。

### 修复

#### 动作播放

- **在完成回调里接着播下一个动作会让程序崩溃**：现在可以放心接播，每播完一个才接下一个。
- **动画名写错时，动作永远不结束却照加进度**：动作列表也不再出现。现在这次播放不成立：警告一条，不加进度，不触发「开始」「生效」，正在播的动作不受影响，列表照常可用；顺序播放会接着播后面那条。
- **播放途中播放器或角色被停用，动作就卡在「播放中」**：现在停用时正常收尾，完成回调来一次；控制台也不再报“无法启动协程”。
- **按压、拖拽途中轨道被别的动画占用时，进度被重复累加，那条动画也被拨乱**：按压配成“做满一次加 1 点”，曾加出 3 点多。现在占用期间不写也不加，按压停在原处等，轨道让出来后接着涨；松手后的回退照常走完。旋转与联动动画同理。
- **拖拽、旋转、按压的动画被插播后恢复时跳回开头**：现在回到被插播前的位置。Spine 上拉到头时跳到动画另一端的问题也一并修掉。
- **配了起播延时的按压、拖拽，延时期间就在加进度**：还会拨动轨道上原有的动画，并可能提前触发「生效」。现在等动画真正起播才开始算。
- **旋转操作不认管理器指定的玩家相机**：相机没打 `MainCamera` 标签时，怎么转进度都是 0。现在与点击射线用同一台相机。
- **单帧姿势（时长为 0）的点击动作不会结束**：现在与普通点击动作一样收尾：过了最小间隔，再等 `Stop Anim Action Delay Time`。
- **在加进度引发的回调里停掉或换掉按压动作会报空引用，或把进度写到新动作上**：现在旧动作当场停干净。

#### 解锁条件、进度条与自动触发

- **已经锁上的动作还能点出来**：条件不再满足后，列表里没有它了，点击却照样播它。现在点击播的始终是列表里正对着的那条，一条都没有时不播；界面隐藏期间锁上的，重新显示后同样生效。
- **自动触发会漏**：进度够了而播放器正忙时，触发失败且不会补上。现在等播放器空闲后补触发；播放器暂时不在场（角色正在加载或隐藏）时也一样。进度逐帧累加、离门槛只差一点点误差时，也不再漏掉。
- **自动触发会打断正在做的动作**：拖拽、按压拉到头的那一下触发了同一个播放器时，原动作的「生效」也会丢。现在等它做完再触发。
- **自动触发配成不消耗进度时可能让程序崩溃**：最小间隔为 0 时会无限递归。现在只触发一次，等进度再变化才触发下一次。
- **自动触发的动画名写错时，进度逐帧上涨会每帧警告一条**：现在两次尝试至少隔 1 秒，进度不变则不再重试。播放器名称写错的，同名只警告一次。
- **点进度条按钮消耗进度后，依赖它的动作不刷新**：要等下一次进度变化才从列表里消失。现在同一帧就刷新。直接调用进度条的 `ModifyProgressValue` 也一样。
- **等级条会欠下负经验**：减到负数后，要先补回来才重新开始涨，界面上却一直是 0。现在减到 0 为止，仍然不会降级。
- **进度条的 `Ui Group Name` 留空时照样显示，还警告找不到分组**：现在不显示、不警告，进度、条件与自动触发照常工作。

#### 加载、开始与结束

- **连续加载两个角色，场上会留下两个**：管理器认的还是先要求、后加载完的那个，另一个没人管，不会淡出也不会卸载。现在只有最后要求的那个会出现。先前那次加载失败，也不再把后来的角色卸掉。
- **隐藏的角色还能点、还涨进度**：`StopAnimSimulator` 之后点击角色原来的位置，动作照播。现在不响应，进度条的自动触发也等到重新开始后再补上；界面淡出的半秒里按钮也点不着。
- **加载途中结束模拟器，角色会在结束之后冒出来**：现在不会。用 `StopAnimSimulator(false)` 结束的，等再次开始时才出现。
- **画布没配 CanvasGroup 时，结束模拟器不会卸载角色与背景**：现在关掉画布后立即卸载。
- **拖拽途中结束模拟器，重新开始后第一次点击没反应**：现在结束时复位悬停、拖拽与按下。重新开始时光标本来就停在角色上的，不用先移开也能点。
- **两个动作播放器重名时，停用其中一个会让另一个也找不到**。
- **角色自己摆进场景时，可能登记不上管理器**：播放器比管理器先启用的，之后没有提示圈，动作列表也用不了。现在会再登记一次。

#### 提示圈与动作列表

- **停在原地不跟着部位走**：相机移动或缩放、窗口改变大小、角色移动之后，它们就错位了。现在每帧重新定位。
- **隐藏后重新开始就不再出现**：现在回到平时的样子。
- **角色自己摆进场景时，开始后不出现**：要等第一次播完动作才有。现在一开始就显示。

#### 状态与循环动画

- **每次切换状态角色都闪一下**：新旧状态用同一个模型时，透明度会先掉到 0、再用 0.2 秒淡回来。现在共用的模型一直显示，只换动画；用不同模型的状态之间仍是旧的淡出、新的淡入。
- **停掉被压住的动画时，正在播的那条也被停掉**：同一轨道上先播单次动画、再播循环动画盖住它，单次动画的时长一到，循环动画跟着停了。
- **带随机间隔的循环动画（眨眼、耳朵抖动等）隐藏一次后不再播**：现在隐藏期间只跳过播放，重新显示后最多等一轮（动画时长加间隔）就恢复。
- **Spine 的循环倒放只播第一遍**：第二遍起画面定住不动。现在改用 Spine 官方的反向播放（`TrackEntry.Reverse`），每一遍都完整播放。`GetAnimProgress` / `SetAnimProgress` 仍是 0 为动画开头、1 为结尾，拖拽 / 旋转 / 按压勾了反向时的画面不变。
- **状态名写错时角色消失且没有提示**：现在会警告，写明角色物体、写错的名称与可用的名称。
- **两个模型用同一条轨道时只有一个会动，且没有提示**：现在会警告一次，写明是哪条轨道、哪两个模型。给它们配不同的动画子轨道即可。
- **Live2D 的拖拽、按压被插播过一次后，动作结束时所在的层仍留着满权重**：现在归零。

#### 换装

- **换角色后，换装列表还指着旧角色**：点皮肤换不上，要切到别的页签再切回来。现在直接指向新角色并选中第一个页签；角色卸载后，或新角色没有皮肤组时，列表清空。
- **`AnimActor.LoadData` 只记账、不换装**：读档后皮肤显示为已选中，身上穿的还是原来的。现在会脱下该组现有皮肤、换上存档记录的；已经删掉的皮肤名跳过，必选组一个都找不回来时保持原样。
- **`SpineAnimator.RepackedSkin` 生成的材质与图集不释放**：换角色后它们还留在内存里。现在随组件销毁一起释放。

#### Unity 后端

- **淡入淡出冲掉美术设的半透明**：0.4 的影子淡入一次后成了实心黑块；3D 模型的材质透明度同样被覆盖，故意关掉的渲染器也被打开。现在写的是「原透明度 × 进度」，关着的保持关着。
- **多材质模型在 `Renderer` 模式下，各槽位都被第一个材质的颜色盖掉**：现在逐槽计算。
- **换装换了材质，模型还显示旧材质的颜色**：要等下一次淡入淡出才变。现在换装时立即生效。
- **`UnityAnimSkinData` 的字段提示与实际不符**：照着配多材质模型会换错槽位。贴图替换实际写到 `Material Index` 指定的槽位上，提示已改正。

#### 样例、文档与安装包

- **样例配置的三处名字对不上**：「敏感度-腿部」「敏感度-臀部」没有进度条，动作加的经验被丢弃（原「敏感度-手臂」没人往里加，已改为腿部，并新增臀部）；「动作进度-快感」触发的播放器两个演示角色身上都没有，改为触发「动作播放器-兴奋度」。已导入过样例的工程需要重新导入才能拿到。
- **README 写错示例场景名**：实际是 `AnimSimulatorSystemDemo_Spine.unity` 与 `AnimSimulatorSystemDemo_Live2D.unity`。
- **包内没有许可文件**：补 `LICENSE.md`。

### 变更

- 演示视频移出安装包（约 53 MB），放到仓库根目录的 `Docs/`，README 改用 GitHub 链接。
- 欢迎窗口删掉读取不存在的 Logo 图片的代码。

### 兼容

- **无预制体改动**。

**可能要你改东西的：**

- **要先开始，才响应点击与自动触发**：没调用过 `StartAnimSimulator` / `StartAnimSimulatorWithParam` 就让玩家直接点角色的，请补上这一次调用。
- **完成回调执行时，`AnimActionPlayer.AnimActionCurrent` 已经是空的**（循环动作除外），以前还是刚结束的那条。要拿到动作本身，用 `OnAnimActionStarted` 事件记下来。
- **`Ui Group Name` 留空的进度条不再显示**。想让它显示的，请填上分组名称。
- **`State Init List` 里填了不存在的状态时，启动会多一条警告**。它的默认值是 `idle`，不用状态的角色请把该列表清空。
- **Spine 动画反向播放时，不再触发该动画里的 Spine 动画事件**，这是 Spine 官方反向播放的规定。直接读写 `TrackEntry` 的代码也请留意：反向播放时 `TimeScale` 是正数，`TrackTime` 从 0 往上走。
- **Unity 后端里各槽颜色不同的多材质模型改用逐槽属性块**：对整个渲染器调用 `SetPropertyBlock`（例如受击闪白）会被盖掉，请改用 `SetPropertyBlock(block, 槽位)`。
- **自己写动画后端的**：`GetAnimDuration` 在动画不存在时请返回负数，这样配了起播延时的也能当场判定失败；继续返回 0 仍能运行，只是要等延时走完才警告。

**表现会不一样的：**

- **`StopAnimSimulator` 会停掉正在播的动作**（包括循环动作），并触发完成回调，以前动作会在隐藏的角色上继续播。
- **自动触发改在进度变化后由管理器的 `Update` 执行**，以前在加进度的调用里当场起播；没有开始、已经结束或管理器停用期间不触发。
- **自动触发会等手上的动作做完**。不会自己结束的动作仍会被顶掉：循环动作，以及自动播出来、没有玩家按着的拖拽 / 旋转 / 按压（按压会先按到底；被循环动画盖住而按不到底的除外）。
- **自动触发消耗后，剩下的进度仍够门槛时，会一次接一次播到不够为止**，以前要等进度再变。
- **停用动作播放器会停掉它的循环动作**，以前动画会继续循环。
- **切换状态时，共用模型上不属于旧状态的动画会继续播**，例如在别的轨道上播着的动作。此前闪的那一下会把它们全部清掉，并把模型复位到初始姿势。
- **单帧姿势起播后随即触发 `PlayAnim` 的单次播完回调**，以前从不触发；姿势仍留在画面上，由调用方停。

## [2.12.0] - 2026-12-26

**角色动画可以整体变速。**

> ⚠️ **最低 toolkit 版本升至 `com.ale.toolkit` ≥ 2.9.0**（用到 `ToolkitTweenHandle.SetSpeed`），更早的版本编译不过。

### 新增

- **`AnimatorBase.PlaybackRate`**（默认 1）：给一个角色的动画整体加速或减速，Spine / Live2D / Unity 三个后端都支持。与每条动画自己的 `Speed` 相乘，对正在播的和之后起播的都生效；起播延迟、循环间隔、单次播放完成的回调与淡入淡出一起跟随。用法见 README「播放倍率」。
- **`AnimatorBase.OnPlaybackRateChanged`** 与 **`AtPlaybackRate`**：自己写动画后端时，在前者里给正在播的动画变速，用后者让新建的补间跟随倍率。逐帧自己推进时间的后端直接乘 `PlaybackRate` 即可，两个都不必用。

### 修复

- **Spine 的循环动画被插播之后丢了自己的速度**：同一轨道上插播一个动作、播完恢复时，配了 0.5 倍速的待机会变成原速，反向的会变成正向。现在按它自己的配置恢复，与 Live2D / Unity 后端一致。

### 兼容

- **无预制体改动**。不设 `PlaybackRate` 时表现与 2.11.0 完全相同。

## [2.11.0] - 2026-12-26

**补齐 Live2D 后端与另外两个后端的差距。**

### 新增

- **编辑器检查 Live2D 的 URP 必需设置**：默认渲染器上没有启用 Cubism 的渲染通道（模型不显示），或开了 HDR 却是 32 位精度（满屏漆黑）时，在控制台警告并写明改哪里。这两处漏配此前没有任何报错。只检查当前构建平台用得到的画质档，不改动任何设置。

### 修复

- **Live2D 模型被每台相机都画一遍**：Cubism 5 SDK R5 起在 URP 下自己画模型，不看相机的 `Culling Mask`，相机栈里只渲染 UI 的相机也会再画一次，画面里多出一个小角色。现在 `Live2DAnimator` 让模型遵守 `Culling Mask`，多相机与相机栈无需额外配置。
- **Live2D 的反向播放停在最后一帧不动**：`isReverse` 的点击动作与状态动画现在按速度从末尾倒回开头，循环的到头后重来；循环倒放被同轨道的动作打断后，恢复时仍是倒放。

### 兼容

- **无预制体改动**。
- 以前靠“反正都会画出来”显示的模型会受影响：模型所在的层不在任何相机的 `Culling Mask` 里时，现在不再显示，把层设对即可。
- 以前为了补上倒放而自己每帧调用 `SetAnimProgress` 的工程照常工作：写过进度的轨道不再自动推进。那段代码可以删掉。

## [2.10.0] - 2026-12-22

**让项目层能接上自己的状态系统。** 动作的解锁条件此前只认进度条，项目层也无从得知「哪个动作做完了」，做不了「脱掉衣服之后才能做的动作」这类玩法。

### 新增

- **条件可以读外部数据**：`AnimSimulatorManager.RegisterConditionService<T>()` / `UnregisterConditionService<T>()` 注入数据源，条件判定器优先取注入的，再回落到管理器自己。注入 `IGameplayTagSource` 后，`Condition.HasGameplayTag` 等通用判定器即可用在动作条件上。
- **`AnimSimulatorManager.NotifyConditionInputsChanged()`**：外部数据变化后调用，动作列表与动作进度条随即重新判定。
- **`AnimActionPlayer.OnAnimActionStarted` / `OnAnimActionTakeEffect`**（静态事件）：前者在动作开播时触发；后者在动作生效时触发，每次播放最多一次——点击开播即生效，拖拽 / 按压要到 100%，旋转没有终点、不触发。
- **`AnimActionPlayer.StopCurrentAnimAction()`**：立即停止当前动作及其联动动画。
- **动作进度条的 `conditions`**：不满足时隐藏且不再累积，已有进度保留。
- **新动作角标**：`UIAnimActionListBox` 新增可选的 `newMark` 节点，是否显示由 `AnimSimulatorManager.IsAnimActionNew` 委托决定。

### 修复

- **条件互斥的动作此消彼长时列表不刷新**：此前只比较可见动作的条数，条数不变就不重建。现在逐条比较。
- **暂停期间动作会提前播完**：动画受 `Time.timeScale` 影响，而单次播放完成、起播延时、循环间隔的计时不受影响。`timeScale` 为 0 时动画停住、计时照走，动作在画面没动的情况下就结束了。现在计时与动画同步。
- **带 `conditions` 的动作进度条，开局条件不满足就永远不出现**（2026-12-25 补）：管理器初始化时 Canvas 是隐藏的，进度条的 `Awake` 不执行，订阅不到条件变化的通知。订阅改到 `SetInfo` 里做。
- **拖拽途中光标离开热区又回来，松手后再点没反应**（2026-12-25 补）：拖拽期间悬停对象变化时新对象不会被设为可操作，松手后也没补，要把光标移出去再移回来。现在松手时给悬停中的播放器补开。
- **拖拽 / 长按 / 画圈动作起播时误报“播放速度为 0”**（2026-12-26 补）：这类动作由玩家驱动进度，起播时速度本就置 0。这次播放不再告警；点击动作速度配成 0 仍照常告警。
- **画圈动作每次经过起点都给进度条多加一整份**（2026-12-26 补）：进度从 1 绕回 0（或反过来）的那一帧，把两个进度直接相减当成了走过的量。现在按实际转过的弧长算。**画圈动作每圈给进度条加的值会变成原来的约一半，回到 `progressModifyValue` 配置的值**；按旧手感调过数值的工程需要重新核对。拖拽、长按、点击不受影响。
- **经验值刚好凑满时不升级**（2026-12-26 补）：进度值逐帧用小数累加，10 次各 5 点凑 50 可能得到 49.99996，要再做一个动作才升级。升级判定现在留 0.001 的误差。

### 兼容

- **无预制体改动**。新字段留空时行为与之前一致。
- 依赖「`timeScale` 改变时动作仍按真实时间结束」的工程会受上面第二条修复影响：慢动作期间动作现在会相应变长，与画面一致。

## [2.9.0] - 2026-12-21

**新增动作联动动画。** 一个动画动作此前只能播一条动画，而美术常把一个互动拆成「部位 + 躯干」两条 motion 分别制作（时长相同、需同时播放），玩家只能分两次触发，两条动画也对不齐。

### 新增

- **`AnimAction.linkedAnims`（联动动画）**：每条填动画名与轨道，与主动画同时起播、同时停止。循环 / 反向 / 速度 / 起播延时 / 混合权重跟随本动作；拖拽 / 旋转 / 按压三种由玩家驱动进度的交互，进度同步写入联动动画的轨道（按各自时长的比例）。
- **编辑期体检**：联动动画的动画名为空、或与主动画同轨（两者会互相顶替）时告警。

### 说明

- 动作何时结束只由主动画决定：单次播放的联动动画比主动画短时会先自行播完，比主动画长时随主动画一起被停掉。
- 联动动画不参与完成回调与进度条计数。

### 兼容

- **无预制体改动**。新字段默认为空数组，既有配置行为不变。

## [2.8.1] - 2026-08-22

**修复 Live2D 动作播完的姿势跳变。** 点击互动动作、待其播放完毕，角色会在一帧内跳回 idle 姿势，没有任何过渡（消费端工程报告，问题分析见其《Live2D动画混合跳变》文档）。根因：停止路径调用 `CubismMotionController.StopAnimation`，它同帧断开 Playable 并清空该层的 `_playingMotions` 淡化表——而 `CubismFadeController` 要求**同层至少两条动作**才介入混合，表被清空后淡化永远无法启动。实测修复前停止帧的参数速度是播放期常态（P90）的 **10.5 倍**（单帧尖刺），修复后降到 **0.7 倍**——低于常态波动，跳变消失。

### 修复

- **动作播完不再跳变**：轨道没有别的动画可恢复时，先把该层的**层权重淡到 0** 露出下层（时长由新增的 `Live2D Layer Fade Duration` 决定，默认 0.2 秒，与 Spine 后端 `SetEmptyAnimation(track, 0.2f)` 的空动画淡出一致），淡完再抽剪辑。Cubism 的动作淡化只发生在同层两条动作之间，跨层回落它管不了，只能用层权重自己补。
- **恢复播放走交叉淡化**：栈里压着上一条时不再「先 Stop 再 Play」——直接叠播，让 Cubism 拿残留的上一条当淡出源按 `.fade.asset` 的时长交叉淡化。实测恢复时同层动作数达到 2 并持续整个淡化窗口（此前恒 ≤1，即淡化从未发生过）。
- **起播不再硬切**：空层上的第一条动作把层权重从 0 淡入到目标值（同样是 Cubism 淡化门槛管不到的场合）；同层已有动作时权重按需补间对齐（同值零开销），交叉淡化交给 Cubism。淡出进行中重新起播会掐断在途淡出并掉头回升，权重不卡中间值。
- **清掉幻影满权重空层**：`CubismMotionController.OnEnable` 把所有层的混合器权重初始化为 1.0，空层满权重会以默认姿势压住基准层。初始化时把 1 号及以上**未被使用**的层权重清零（已播出去的初始状态不受影响）。
- **恢复分支漏带渲染器引用的隐患**：恢复播放时写回的轨道状态此前不带 `renderController`，恢复后若切入采样通道会拿不到渲染器。顺手修复。

### 说明

- **淡化职责分两层**：同层动作之间的交叉淡化归 Cubism（时长在各 motion 的 `.fade.asset` 上，Cubism Editor 导出时设置，缺省导入为 1 秒，短促互动建议 0.2~0.4 秒）；跨层进出（空层淡入 / 回落下层）归本插件的层权重补间（`Live2D Layer Fade Duration`）。README「Live2D 接入」新增「六、淡入淡出与层权重」小节详述。
- **层权重自己记账**：Cubism 没有控制器级的权重读取接口，本插件维护「层 → 当前权重」的账本，所有写入统一走记账通道。
- **误配模型的 NRE 变成一次性告警**：缺 CubismFadeMotionList 或 Animator 上误挂 AnimatorController 时，`SetLayerWeight` 会因控制器未初始化抛 NRE。新增的批量置零调用点已带防护并告警一次（提示检查模型配置）；播放路径维持既有失败面不变。
- **采样通道（拖拽 / 旋转 / 按压）不参与**：不经层混合器，维持既有的直接停止，无回归。
- 消费端若沿用把同一条 motion 同时当 idle 与动作使用的资产做法，恢复时的相位差由交叉淡化盖住；正式内容仍建议为动作配置独立 motion。

### 兼容

- **无预制体改动**。新字段 `Live2D Layer Fade Duration` 走类默认值 0.2 秒，既有预制体不需要重新保存；不想要跨层淡化的话把它设为 0 即可回到旧的立即停止（不推荐）。
- Spine / Unity 后端未触碰。

## [2.8.0] - 2026-08-18

**新增 UI 显示配置面板。** 画面右下角一个眼睛按钮，点开是一列配置项，每行「功能名称 + 显示开关 + 透明度滑条」，逐项控制 UI / 操作点 / 操作提示的显示。此前这套系统的 UI 是**全有或全无**的——只有 `StartAnimSimulator()` / `StopAnimSimulator()` 两级总开关，玩家想把界面收干净点看画面、想把提示圈调淡一些，一个都做不到。

### 新增

- **「UI」的显示开关走 alpha 而不是停用物体**：关掉时把根 `CanvasGroup` 的 Alpha 归 0 并把 `Blocks Raycasts` 置为 false，**不动 Canvas 物体的激活态**。停用物体会把它下面所有组件的 `Update` 与协程一并停掉、还会走一遍 `OnDisable`/`OnEnable`，某些组件的状态会因此错乱；alpha 归零 + 停止拦截射线同样达到「看不见且点不着」，而组件照常运转。**激活态只由 `FadeInUI` / `FadeOutUI`（即 `StartAnimSimulator` / `StopAnimSimulator`）负责**，两层各管各的。
- **`AnimSimulatorManager` 的三组显示配置**：`UiDisplayOn/Alpha`、`ClickTipDisplayOn/Alpha`、`OperationTipDisplayOn/Alpha`，各配一个 setter。改动经 **`OnUiDisplayConfigChanged`（静态事件）**广播，`UIAnimActionList` 在 `OnEnable`/`OnDisable` 订阅。
- **`UIAnimActionList.ApplyClickTipDisplay(bool, float)` / `ApplyOperationTipDisplay(bool, float)`**：前者控制提示圈在空闲态的显隐与整体透明度，后者控制操作提示的播放与透明度。
- **`UIDisplayConfigPanel` / `UIDisplayConfigRow`**（`Runtime/UI/DisplayConfig/`）+ Demo 预制体 `Assets/UI/DisplayConfig/UIDisplayConfigPanel.prefab`。预制体引用配在 `AnimSimulatorConfig.uiDisplayConfigPanelPrefab` 上，**留空则不创建该面板**。
- **关掉「UI」后点击屏幕任意处即可恢复。** 那一次点击会被**吃掉**，不派发给角色——否则「想清屏看看画面」的那一下会顺手触发一个动作。
- **`AnimSimulatorManager.IsUiCapturingInput`**：配置面板展开期间挂起角色交互。
- **配置列表展开时，点面板以外的任意位置即可收起它**（`UIDisplayConfigPanel.TryCollapseByOutsideClick`），那一次点击同样被消费掉、不派发给角色。**眼睛按钮算「面板之内」**——否则它会与按钮自己的 `onClick` 打架，一边收起一边又切换，净效果取决于两者执行先后，表现为「按钮时灵时不灵」。
- **PlayerPrefs 持久化**，六个键，前缀 `AnimSim.Display.`。本包此前零持久化，这套是新建的。
- **「UI」透明度设有 10% 的下限**（`AnimSimulatorManager.UiDisplayAlphaMin`）。调到全透明会把自己锁死：根 Canvas 仍激活着（显示开关还是开的），而「点击任意处恢复」**只认显示开关**、对透明度不生效；与此同时配置面板自己也一起看不见了，玩家只能凭记忆盲点右下角才有救。留一成的底，界面始终隐约可见。钳制在管理器侧（写入与读取都钳），面板那侧的滑条最小值只是让手感一致。**操作点与操作提示不设下限**——它们归零时配置面板仍看得见，随时能调回来。

### 修复

- **拖拽进度漏除了一次交互半径，`Action Range` 被整个约掉。** 原式 `Clamp01(dot(cursor, actionDir) / |actionDir|)` 里，`|actionDir|` 恰好**就是**交互半径，约分后只剩「投影的绝对长度（米）」——于是无论把这个值填成多少，都固定拖满 **1 米**才涨到 100%。默认值 2.0（半径 1 米）下两种算法恰好等价，所以这处失效一直没有暴露。**此前把它改成非 2.0 的拖拽动作，手感会随之改变，需要重新确认一遍。**
- 同时修正了 `Action Range` 的 Tooltip：原文「在交互范围内的操作 会影响动画动作的播放」暗示存在范围内外的门控，而**四种操作类型都不存在这种门控**，它也不是点击范围（点不点得到由 `SphereCollider` 决定）。

### 说明

- **为什么提示圈的两条通道是 CanvasGroup 的 alpha 与图片节点的 scale**：`CircleClickTip` 完全没有 C# 参与，全靠动画驱动。逐条比对五个剪辑的曲线绑定后确认——动画写的是 `CircleClickTip` 的 `m_LocalScale`/`localEulerAnglesRaw` 与 `ImgCircleClickTip` 的 `localEulerAnglesRaw`/`m_Color.a`，恰好**没写**前者的 CanvasGroup alpha 与后者的 scale。这两条空通道正好够用，且不与动画抢写。
- **透明度是相乘的**：`A_FadeIn` 会把提示圈图自身的 `m_Color.a` 压到 0.78，滑条的值叠在它上面。所以滑条 1.0 = **维持现有观感**，而不是「变成全不透明」。
- **关掉「操作点」只关空闲态**：悬停时的放大与快速旋转照旧——那是操作反馈，不是常驻提示。判据是列表的展开状态（`_isOpen`）。
- **为什么广播而不是遍历字典**：动作列表 UI 的实例分两处存放，在用的在 `_animActionPlayerToUIListDic` 里，回收的躺在 `_animActionListInstanceListFree` 里。遍历字典会漏掉池中实例，等它被复用出来就是一个带着旧设置的僵尸。池中实例是 enabled 的，静态事件能覆盖到。
- **系统级与用户级可见性正交，且各管一样东西**：`_isUiFadeIn`（由 `Start/StopAnimSimulator` 控制）管**激活态**，`UiDisplayOn`（玩家设置）管 **alpha 与射线拦截**，两者皆真才看得见。这个分工是必须的——若让用户级也去停用物体，「关着 UI 时停止再开始」会让 `FadeInUI` 提前返回、Canvas 永久停在停用态，之后连点击都唤不回来。现在 `FadeInUI` **无条件激活**，可见与否交给 alpha。淡入的目标值改为 `UiDisplayAlpha` 而非写死的 1，否则滑条设的值每次淡入都会被抹回不透明。「点击恢复」只认后者——`StopAnimSimulator()` 关掉的 UI 不该被随便一次点击唤回来。
- **配置面板展开时挂起角色交互**：本系统的悬停判定是**相机物理射线**、不经 GraphicRaycaster，点在 UI 上会照样穿透到后面的角色身上，拖透明度滑条尤其危险——会被识别成拖拽型动作。

### 兼容

- **沿用旧 UI 预制体不会报错**：`Click Tip Idle Root` 与 `Operation Tip Canvas Group` 没接时，对应的那一半功能静默失效（前者只在真去关闭时告警一次，后者告警一次），显示开关本身仍然有效。要完整启用，把 Demo 的 `UIAnimActionList.prefab` 更新过去即可。
- `AnimSimulatorConfig.uiDisplayConfigPanelPrefab` 留空时不创建面板，老工程升级上来不会凭空多出一个按钮。

## [2.7.0] - 2026-08-17

**动作列表 UI 新增操作提示。** 玩家按下、动作真正开始的那一刻，按该动作的 `Action Operation Type` 播一次对应的手指提示动画（点击 / 拖拽 / 旋转 / 按压），并且方向跟随动作已有的配置。此前操作类型这个信息只存在于 `AnimActionPlayer` 内部（起播分派、停止分派、Gizmos），UI 层完全看不见——玩家把光标移上去只看到一个转圈的提示环，看不出这条动作该点、该拖、该转还是该长按。

### 新增

- **`UIAnimActionList.PlayOperationTip(AnimAction)`**：按操作类型播一次提示动画。由 `AnimSimulatorManager.PlayOperationTip(player, animAction)` 转发，后者与 `FadeAnimActionList` / `OpenCloseAnimActionList` 同形，走 `_animActionPlayerToUIListDic` 找到该播放器的 UI 实例。
- **`AnimActionPlayer.AnimActionCurrent`（只读属性）**：当前正在播放的动作。供 UI 读取本次播放的操作类型与方向配置——`Random` 类型是当场随机抽的，不等于列表里选中的那条，只能由播放器自己报。
- **Demo UI 预制体新增 `OperationTip` 子树**（与 `CircularScrollingList`、`CircleClickTip` 平级）+ 控制器 `AC_OperationTip` + 四段一次性剪辑 `A_TipClick` / `A_TipDrag` / `A_TipRotate` / `A_TipPress`（外加全灭态 `A_TipIdle`）。
- **六张纯白提示图标**（`Assets/Demo/Assets/UI/Images/`）：`tip_finger` / `tip_arrow` / `tip_arrow_curve` / `tip_dot` / `tip_dash_line` / `tip_dash_circle`。沿用工程既有约定——RGB 恒为纯白、形状全部由 alpha 承载，运行时靠 `Image.Color` 上色。点击波纹与长按圈**复用现有的 `btn_circle_line`**，不新增资产。

### 说明

- **提示为什么是独立的一套 Animator**：动作一开始，管理器就调 `FadeAnimActionList(player, false)` 把列表淡出，而 `A_FadeOut` 会把 `CircularScrollingList` 与 `CircleClickTip` 两个 CanvasGroup 的 alpha 一起压到 0。提示恰恰要在这一刻播，挂在那两个节点下面会刚播出来就跟着淡没，故另起一个平级节点跑自己的控制器。
- **四个提示分组各有各的手指**：一只手指没法同时挂在拖拽与旋转两个方向根节点下。
- **每段剪辑都写全四个分组的 alpha**（自己那组做动画、另外三组按住 0）：状态的 Write Defaults 关着，不写的属性会停在上一次的值，只写自己那组会让上一组残留可见。
- **拖拽方向在屏幕空间取角**，与旋转操作在运行期的判定口径一致；透视相机下世界空间的角度会与玩家看到的对不上。
- **不播提示的两种场合**：进度条驱动的自动播放（没有操作者），以及动作起播失败（受最小间隔限制、或没有选中动作）。

### 兼容

- **沿用旧 UI 预制体不会报错**：`Operation Tip Animator` 没接时按下动作只是不播提示，并在首次发生时告警一次。要启用这套提示，把 Demo 的 `UIAnimActionList.prefab` 更新过去即可。
- `Rotate Mode Angle Range Max` 不参与提示——提示固定画一段示意弧，只表达「往哪个方向转」，不表达「要转多少度」。

## [2.6.4] - 2026-08-17

**修正动作列表 UI 的定位：此前把播放器的世界坐标当成画布坐标用了。** 换算所需的相机从没交给过 UI 那一侧——`UIUtility` 只能自己去猜 `Camera.main`。场景相机没打 MainCamera 标签时（Overlay 画布的 `worldCamera` 本就恒为空）两个来源同时落空，换算退化成「世界坐标当屏幕像素」，于是**所有提示圈塌到屏幕左下角一小撮里、彼此相差不到一个像素**。

> ⚠️ **最低 toolkit 版本升至 `com.ale.toolkit` ≥ 1.9.0**（用到新增的 `UIUtility.PositionAtWorldPos`）。

### 修复

- **动作列表 UI 现在按玩家相机投影定位。** 管理器把 `playerCamera`（为空时回退 `Camera.main`）连同 `uiCanvas` 一起下发给 `UIAnimActionList`，两者都必须在 `SetAnimActionPlayer` 之前交出去——那一步内部立刻就会定位一次。从空闲列表复用来的实例也要重设：相机可能在这期间换过。
- **换算基准改为列表 UI 的父级**（经 `UIUtility.PositionAtWorldPos`）。赋的是 `localPosition`，基准就得是父级；此前基准是 Canvas 自己，只在「动画动作列表 UI 根节点恰好与 Canvas 原点重合」时才碰巧正确，根节点一带偏移就整体错位。

### 新增

- **`UIAnimActionList.WorldCamera`**：把播放器世界坐标投影到屏幕所用的相机，由管理器统一下发。**必须与射线检测用的是同一台**，否则提示圈会飘到射线打不到的地方——看着能点，点下去没反应。
- **`AnimSimulatorManager` 启动时检查「玩家相机」与「UI Canvas」**：缺任一个，动作列表 UI 的定位都会静默退化成上面那种塌角。相机同时还是射线检测的前提，缺了则任何点击都收不到命中。

### 变更

- **散在三处的 `playerCamera ? playerCamera : Camera.main` 收成一个 `PlayerCamera` 属性。** 射线检测与 UI 定位共用同一个来源是硬性要求：两侧取到不同相机时，UI 会飘到射线打不到的位置。而这两处此前是各算各的——UI 那侧甚至是在 `UIUtility` 内部算的，管理器完全不知情。

## [2.6.3] - 2026-08-17

**把一批「配错了不报错」的配置问题变成告警。** 这些问题此前一律静默失效——不抛异常、不打日志，只表现为「点了没反应」或「拖了不动」，而症状出现的位置离配错的位置很远，只能靠通读文档回溯。本版把它们在 `OnValidate` 或首次命中时报出来，并在文案里写明**配错后的具体症状**。纯新增告警，**不改变任何运行行为**。

### 新增

- **`AnimActionPlayer` 编辑期体检**（`OnValidate`）：
  - 「动画动作播放器 名称」为空——它是注册进管理器的唯一 Key，留空会与其它空名播放器互相覆盖，进度条配置也指不到它。
  - `SphereCollider` 半径不为正——**点击范围由它决定**，半径为 0 则永远点不到，而 Gizmos 画的却是另一个范围，看上去一切正常。
  - 动作的「动画名称」为空——此前要到运行期真去播时才报，且错误信息里只有一个空名字，回不到是哪一条动作配漏了。
  - 拖拽 / 旋转型动作的「动作的交互范围」不为正——交互向量长度为 0，播放进度恒为 0，拖不动也转不动，全程无任何报错。
  - 「轨道混合权重」小于 1 但播放器含拖拽 / 旋转 / 按压动作——**权重对这三种无效**（它们走逐帧采样通道、不经层混合器），此前「调小权重让动作轻一点」的意图会静默落空。
  - **同级播放器的命中球重叠**——命中判定取射线的第一个命中体，交叠区的点击归属不确定，表现为「点某处有时触发 A、有时触发 B」，是最难复现的一类问题。每对只报一次。
- **`AnimActionPlayer` 选中时额外绘制点击范围**（`OnDrawGizmosSelected`）：用橙色画出 `SphereCollider`，与既有的青色「交互行程」并列，两者都带文字标注。
  - 本组件有两个语义完全不同的「范围」：点击范围（`SphereCollider.radius`，决定点不点得到）与交互行程（动作上的 `actionRange`，只把光标位移映射成播放进度，且是**直径**）。此前 Gizmos **只画了后者**，于是「照着线框调半径却怎么都点不准」成了高频困惑。画出来比写在文档里管用。
- **`Live2DAnimator` 编辑期体检**（`OnValidate`）：
  - 「Live2D Motion Controller」未指定 / 其所在物体缺 `CubismFadeController` / `CubismFadeMotionList` 为空——这三项缺任何一个，`CubismMotionController.OnEnable` 都会提前 return 并停用自己，此后每次播放只留下一句笼统的 `can't start motion.`，那句话既不说是哪个模型也不说缺什么。
  - 同物体的 `Animator` 挂了 Animator Controller——`CubismMotionController` 检测到它就会让位，动作播放整条链路失效。而 Cubism 导入模型时**会自动生成一个空的 controller 资产**，手滑拖上去就中招。
  - 本组件与 `CubismModel` 不在同一物体——`CubismUpdateController` 只调度同物体的 `ICubismUpdatable`，分开挂会让拖拽 / 旋转 / 按压的逐帧采样被 Cubism 覆盖回起始帧。
  - 动作查找表里「剪辑」为空或动画名重复——重复的后一条会被静默忽略，按该名播放时拿到的始终是第一条。
- **进度条名查无此项时告警**（`AnimSimulatorManager.ModifyProgressBars`）：此前是静默 `return`。名字打错一个字的后果是「进度条永远不动」而动作照播，使用者只能看到「攒了半天没反应」。名字来自动作的「进度条 配置组」，是纯手填字符串，拼错是常态。按名去重，同名只报一次（进度条修改是高频调用，不去重会刷屏）。
- **条件引用的进度条不存在时告警**（两个 `AnimSim.*` 判定器）：判定器「失败即关」是刻意设计，但它意味着**名字打错与条件真的不满足表现完全一样**——动作就是不出现在列表里。报出来才能把「配错了」和「还没达标」区分开。按名去重。

### 变更

- 上述告警一律**只提示、不改写**使用者填的值——自动纠正会让人以为自己配对了。

## [2.6.2] - 2026-08-15

**比较符改用 toolkit 的公共实现，移除本地副本。** 判定结果逐位不变；最低 toolkit 版本提至 1.8.0。

### 变更

- **删除 `AnimSimCompare`**（本包 `internal` 的比较符工具），两个判定器改用 toolkit 1.8.0 的 `Ale.Condition.ConditionCompare`。它是 `internal`，**不构成对外 API 破坏**。
  - 这份工具此前在生态里有 4 份副本（toolkit 内置、角色系统、本包、Fs 游戏框架），且已经漂移：形参顺序有两种、「等于」的容差分成了 `1e-6` 与 `1e-9` 两派。根因是 toolkit 的 `OpLabels` 是 `private`，下游想复用够不着；现已在 1.8.0 公开。
  - **本包是纯改名，零实参重排**——`AnimSimCompare.Eval(value, amount, op)` 与 `ConditionCompare.Compare(value, amount, op)` 的形参顺序本就一致。
  - `Labels` 的文本与索引顺序逐字不变，**已配置的条件资产不受影响**。
- **行为等价性已逐组核对**：迁移前后在 366 组输入上（等级 0~5 × 阈值 0~5 × 5 个比较符 + 未知 op；进度值含 `10.1f` / `0.30000001f` 等非整数与容差边界）结果完全一致，fail-closed 的两条路径（无数据源 / 查不到进度条）也不变。
  - 等级路径（`int` 对 `long`）现在绑到 `Compare(long, long, int)` 的精确重载，此前走的是浮点重载 + `1e-6`；对整数而言 `|a-b| < 1e-6` 与 `a == b` 等价，故结果不变。
  - 进度值路径（`float`）仍走浮点重载，容差仍是默认的 `1e-6`。

### 依赖

- ⚠️ **最低 `com.ale.toolkit` 版本由 1.7.8 提至 1.8.0**（`package.json` 的说明文字已同步）。本包的 asmdef 硬引用 `Ale.Condition.Core`，版本不足时会直接编译报错（提示找不到 `ConditionCompare`），升级 toolkit 即可。

## [2.6.1] - 2026-08-15

**资源地址改为与磁盘路径解耦，并补上一键登记。** 背景 / 角色的地址前缀此前默认为空、Demo 里填的是资产路径本身（`Assets/Demo/Assets/...`），换个目录或换个工程就得逐字改。改为相对地址后，「资源放在哪」与「按什么地址取」彻底分开，前者随项目组织，后者只由 Addressables 的条目地址决定。

### 变更

- **`AnimSimulatorConfig` 的两个地址前缀默认值改为相对地址**：`backgroundAddressableFolder` = `AnimSimulator/Assets/Backgrounds/`、`actorAddressableFolder` = `AnimSimulator/Assets/Actors/`（原先均为空串）。
  - 仅影响**新建**的配置资产；已有资产里序列化的值不会变，需要的话请自行改或按下面的按钮对齐。
  - 包内 Demo 的配置资产（`Assets/Demo/Config/AnimSimulatorConfig.asset`）已同步切到新前缀。⚠️ 它需要配合下面的一键登记才能取到资源——`Assets/Demo` 在 Addressables 里的条目地址得是 `AnimSimulator`。
- **欢迎窗口的版本号改为从 `package.json` 动态读取**，不再写死常量。写死的那个已经脱节过一次（窗口停在 2.3.1 而包已是 2.3.2）。

### 新增

- **欢迎窗口新增「演示样例（Addressables 登记）」区块**：一键把演示样例的文件夹登记到 Addressables 的默认分组，并把条目地址设为 `AnimSimulator`——与上面两个前缀的默认值正好对上，省去「手工拖进分组再改地址」。
  - 幂等：已登记且地址正确时什么都不做。已登记但分组不同时**只改地址、不搬分组**（使用者可能特意放在别处）。
  - 写入前弹确认框，并预先报出「此前被单独登记过、因而不会跟着改地址」的资源——这类资源会被文件夹条目静默跳过，不报的话只会表现为「个别资源加载不到」而毫无线索。
  - 样例目录**不按路径名认**，必须同时含有 `Assets/Actors` 与 `Assets/Backgrounds` 两个子目录才算数。否则使用者工程里一个无关的 `Assets/Demo` 会被登记成 `AnimSimulator`，平白改掉别人的资产配置。
  - 实现放在新程序集 **`Ale.AnimSimulatorSystem.Addressables.Editor`**，受 `ATK_ADDRESSABLE` + `ASS_HAS_ADDRESSABLES`（由 `versionDefines` 从 `com.unity.addressables` 自动推出）双重门控。欢迎窗口对 Addressables **零引用**，只持两个 `Func<string>` 钩子（`AnimSimulatorWelcomeWindow.RegisterDemoAddressables` / `.DescribeDemoAddressables`），宏一关子程序集不参与编译、钩子保持 null，那一整块界面自动消失。

### 修复

- **欢迎窗口的 Logo 与「查看使用文档」在非内嵌安装下失效。** 两处都写死了 `Packages/com.ale.animsimulatorsystem/…` 再 `Path.GetFullPath`，那是纯字符串拼接、只有内嵌包才碰巧成立；本包经 git URL 分发时位于 `Library/PackageCache/<name>@<hash>/`，该路径根本不存在。现统一经 `PackageInfo.resolvedPath` 解析。
- **README「资源文件路径」一节把这两个字段当成了磁盘路径**（原文写「格式以 Assets 开头」）。它们其实是 **Addressable 地址**，与资产在磁盘上的位置可以毫无关系。已改写，并补上「地址 = 文件夹条目地址 + 文件夹内相对路径」的拼接规则与一键登记按钮的说明。

## [2.6.0] - 2026-08-13

**收拾 `AnimActor` 上的两笔旧账。** 一是 2.5.0 里点名、当时留待单独一版处理的 `OnInitComplete` 补发缺陷；二是注释写着「计划在 2.2.0 删除」、实际拖到 2.5.1 仍在的 legacy 迁移装置。两者都只影响 `AnimActor`，`AnimatorBase` 与三个后端一字未动。

### 破坏性变更

- **`AnimActor.OnInitComplete` 由公开的 `Action<AnimActor>` 属性改为 `event`。**
  - 修掉两个缺陷：① 旧 setter 在已完成初始化时触发的是**整条委托链**，第二个订阅者一挂上，第一个就会被重播一次；② 它是可写属性，外部能用 `=` 把别人的订阅整条盖掉。新写法只对**本次新增**的那一个委托补发，且外部只能 `+=` / `-=`。与 `AnimatorBase.OnInitComplete`（2.5.0 引入）完全同形。
  - ⚠️ **下游若用 `=` 赋值过这个属性，升级后会编译失败**——改成 `+=` 即可。用 `+=` 的调用方不受影响。包内唯一订阅者 `AnimSimulatorManager` 用的正是 `+=`，无需改动。
  - 广播改由幂等的 `MarkInitComplete()` 统一执行。

- **移除 `AnimActor` 的 legacy 迁移装置**：公开方法 `MigrateLegacyAnimatorConfig()`、两个 `[HideInInspector]` 字段 `stateInitListLegacy` / `baseSkinsLegacy`，以及仅用于调用它的 `OnValidate()` 与 `Awake()`。
  - 「初始状态」与「基础皮肤」自 2.1.2 起已统一由 `AnimatorBase` 持有，这套装置只为搬运 2.1.2 之前的旧数据而存在，本应在 2.2.0 删除。
  - ⚠️ **升级前请先在编辑器中打开并保存一次所有带 `AnimActor` 的预制体 / 场景。** 迁移的落盘只发生在 `OnValidate`（编辑器打开该资产时）；`Awake` 那次是运行期的、不写回磁盘。因此**自 2.1.2 之后从未在编辑器里打开过的资产，数据仍留在两个 legacy 字段里，升级后会丢失**。判断办法：用文本编辑器打开预制体，若 `stateInitListLegacy` / `baseSkinsLegacy` 不是 `[]`，就是还没迁移。
  - 包内 Demo 的两个角色预制体（`Actor_Test_1` / `Koharu`）均已迁移完毕（两个字段都是 `[]`），不受影响。
  - 资产里遗留的这两个 YAML 键会被 Unity 忽略，下次保存该资产时自动消失。

### 新增

- **`AnimActor.IsInitComplete`（属性）**：是否已完成初始化。补齐与 `AnimatorBase` 的接口对称，纯增量。

## [2.5.1] - 2026-08-13

### 修复

- **`RemoveAnimState` 现在会取消被移除状态的「挂起中起播延时」与「单次播放完成计时」。** 此前这两步只有 `StopAnim` 会做，`RemoveAnimState` 漏了——它直接调后端的 `StopAnimOnRenderer`，绕过了 `_animStartDelayHandleMap` / `_animOnceCompleteHandleMap` 这两张簿记表。
  - **后果**：状态被移除时，若它的某条动画还在等 `startDelayTime`，延时照样会到点触发把动画播出来，而那个状态早已不在场；单次完成计时同理，会在状态移除之后才回调。`SwitchAnimStateArray` 的差集移除走的正是 `RemoveAnimState`，因此这条影响所有用状态列表切换的调用方。
  - 只配置 `startDelayTime: 0`（默认值）的工程不受影响。

## [2.5.0] - 2026-08-13

**`AnimatorBase` 新增初始化完成信号，上层不必再靠猜帧序等待动画后端就绪。** 起因是一个真实的对接场景：只持有 `AnimatorBase`、不使用 `AnimActor` 的上层（视觉小说的剧情演出系统即是这种用法），拿不到任何「我准备好了」的通知——`Awake` 时皮肤表与状态表都还没建，`Start` 里才 `InitSkin()` + `SwitchAnimStateArray(stateInitList)`，此前在 `Start` 之前下发的状态切换会被它整个盖掉，皮肤操作更会把皮肤表永久锁成空表。上层只能靠 `yield return null` 猜帧序绕过去。本版把这个信号补进基类，`AnimActor` 独占 `OnInitComplete` 的局面就此结束。

### 新增

- **`AnimatorBase.IsInitComplete`（属性）与 `AnimatorBase.OnInitComplete`（事件）**：`Awake` 解析完渲染器与状态表、`Start` 应用完皮肤与初始状态之后置位并广播。
  - **迟到订阅立即补发，且只补发本次新增的那一个委托**。已在链上的其它委托不会被重复触发。
  - **用 `event` 而非公开的 `Action` 属性**：外部只能 `+=` / `-=`，既不会用 `=` 把别人的订阅整条盖掉，也无法从外部代播。
  - **幂等**：广播恰好一次。`Start` 每个组件实例只跑一次，禁用 / 重新激活都不会再触发；`MarkInitComplete` 自身另有开关守卫。
  - `OnDestroy` 末尾清空订阅链，不再持有已失效订阅者的引用；`_isInitComplete` 不重置——对一个已销毁的组件，这个问句没有意义。
- **`AnimatorBase.OnAnimatorStart()`（`protected virtual`）**：子类的 `Start` 扩展点，在基类应用完皮肤与初始状态之后、广播就绪信号之前调用。

### 破坏性变更

- **`AnimatorBase.Start()` 由 `protected virtual` 改为非虚的 `protected`。** 子类的 `Start` 扩展一律改为 override 新增的 `OnAnimatorStart()`。
  - **起因**：就绪信号必须在「基类 + 子类」两段初始化**都**跑完之后才广播。子类若能 override 掉 `Start`，广播点就会落到子类工作的前面——`Live2DAnimator` 原本正是 `base.Start()` 打头、自己一行收尾，订阅者拿到信号时 `HasUpdateController` 还没赋值。「override 必须最后调 `base`」这条约定没有任何类型系统保障，故改用模板方法从结构上锁死顺序。
  - 保留 `protected` 而非收成 `private`：子类再写一个同名 `Start` 会得到 CS0108 隐藏告警，不至于静默把基类这一份顶掉——Unity 的消息派发只认最派生的那一个。
  - ⚠️ **下游若有自有的 `AnimatorBase` 子类 override 了 `Start`，升级后会得到 CS0506 编译错误**（无法重写继承成员，因为它不是虚拟的）。这是刻意的硬失败——把 `override void Start` 改成 `override void OnAnimatorStart` 并删掉其中的 `base.Start();` 即可。**不会静默改变时序。**
  - 包内 `Live2DAnimator` 已同步改为 `OnAnimatorStart`；`SpineAnimator` 与 `UnityAnimator` 本就没有 override `Start`，不受影响。

### 已知限制

- ~~**`AnimActor.OnInitComplete` 的迟到补发仍是旧写法，本版未动。**~~ **（已在 2.6.0 修复）** 它的 setter 在已完成时触发的是**整条委托链**而非本次新增的那一个，因此第二个订阅者一挂上，第一个就会被重播一次（`AnimSimulatorManager` 用的正是 `+=`）。新的 `AnimatorBase.OnInitComplete` 不存在这个问题。改动 `AnimActor` 会影响既有订阅者的回调次数，留待单独一版处理。

## [2.4.0] - 2026-08-13

**新增第三个动画后端：Unity 自带动画（`Animator` + `AnimationClip`）。** 上层配置一字未改——`AnimActor`、`AnimActionPlayer`、动作 / 皮肤组配置、轨道与混合权重、进度驱动的拖拽 / 旋转 / 按压，对新后端全部原样成立。换后端只需把角色预制体上的动画控制器组件换掉。

### 新增

- **`UnityAnimator`（`Runtime/Animator/UnityAnimator.cs`）**：以 Playables 实现的动画后端。运行时自建 `PlayableGraph`（`AnimationLayerMixerPlayable` + 每条轨道一个 `AnimationClipPlayable`），经 `AnimationPlayableOutput` 输出到角色的 `Animator`。**不需要 AnimatorController**——状态机在本系统这一层。
  - **动画查找表**（`Unity Anim Clips`）：动画名 → `AnimationClip`。Unity 没有按名查找剪辑的 API，与 Live2D 同构。动画名留空时用剪辑的资产名兜底。
  - **轨道**压成层混合器的输入下标（`主轨道序数 × 10 + 子轨道`，上界 289），与 `SpineAnimator` 用同一条公式，无需手工映射，输入数按需增长。实测 0 号输入照常认权重，故不做偏移。
  - **时间由本类自己驱动**：每个剪辑 playable 一律 `SetSpeed(0)`，本类持每轨道的时间游标并在 `Update()` 里逐帧 `SetTime`。`AnimationClipPlayable` 的 `SetLoopTime` 是 internal（只有 Timeline 用得到），循环只能自己取模回绕；而这样一来权威就只有 `AnimData.isLoop`，不会跑到 `.anim` 资产的 Loop Time 导入设置上去。循环 / 反向 / 速度 / 进度擦洗因此共用一条路径，**不需要 Live2D 那套「原生通道 + 采样通道」的双通道**。
  - **透明度**（`Unity Alpha Mode`）自动探测三种落点：`CanvasGroup.alpha`（UGUI）→ `SpriteRenderer.color`（2D 精灵）→ 材质色（3D，经 `MaterialPropertyBlock` 写 `Unity Alpha Color Property`，默认 `_BaseColor`，材质没有该属性时退到 `_Color`），也可手动指定。
- **`UnityAnimSkinData`（`Runtime/Animator/UnityAnimSkinData.cs`）**：Unity 侧的皮肤定义 = 显隐物体组 + 可选的材质 / 贴图覆盖，与 `Live2DSkinData` 同构。只接管「被任一皮肤引用过」的物体，角色固有部分不受影响；多件皮肤可叠加。
- **编译宏 `ASS_UNITY_ANIM`**，与另两个后端对称，在欢迎窗口里开关。**它没有需要安装的运行时**（引擎内置），故不设 `PackageXxx` 常量、探测命名空间与 `IsXxxPackageInstalled()`，宏方块里也不显示安装状态行、启用时不弹确认。

### 变更

- **`AnimSimulatorDefineChecker` 的「尚未启用任何动画后端宏」判据补上第三项**。否则只启用 `ASS_UNITY_ANIM` 的工程，每次域重载都会挨一句无意义的告警。
- **`AnimSimulatorWelcomeWindow.DrawMacroToggle` 新增 `hasRuntimeDependency` 参数**（默认 `true`），为 `false` 时跳过安装状态行与启用前的确认弹窗——这两样都建立在「可能没装」之上，对引擎模块不成立。两个既有调用点一字未改。
- **欢迎窗口副标题与宏区总述改写为三个后端**。这两条的中文原串同时是三语表的查表键，故 `AnimSimulatorEditorL10n.Table.Welcome.cs` 里对应条目一并就地改写，避免静默丢掉 EN / JA 译文。

### 修复

- **README 里 Cubism 0 号层的成因写反了**。原文称「0 号层是层混合器的基准层、权重恒为 1，这是 Unity 层混合器的规则」——实测 `AnimationLayerMixerPlayable` 的 0 号输入照常认权重（权重 0.5 时结果就是初始姿势与剪辑姿势的中点）。静默返回的那个守卫在 Cubism 自己的 `SetLayerWeight` 里，是 Cubism 的取舍。Live2D 侧的实际行为与给用户的建议都不变，只订正归因。

### 已知限制

- **Unity 后端的层替换粒度是「逐 Transform」而非 Spine 的「逐属性」**：高轨道动了某个节点，就会把该节点的全部通道（位移 / 旋转 / 缩放）都换成自己的值。不同轨道动不同节点（`EAnimTrack` 的常规用法）不受影响；动同一节点的不同通道时需要把两者合进同一条剪辑。
- **Unity 后端不支持 `AnimationEvent`**：插件逐帧写入时间游标，循环回绕会造出跨整条剪辑的时间区间，事件触发条件不成立（插件为此刻意把该区间压成零，以免根运动被同一个问题带偏）。需要「播到某帧触发」请用动作的单次播放完成回调。
- **Unity 后端会自动修正 `Animator` 的四项设置**（各告警一次）：清空 `Controller`、关闭 `Apply Root Motion`、`Culling Mode` 改 `Always Animate`、`Update Mode` 改 `Normal`。前者可用 `Unity Clear Controller On Play` 关掉，后三者可用 `Unity Force Animator Settings` 关掉。

## [2.3.2] - 2026-08-11

**移除 `HAS_SPINE` 旧宏迁移：本插件不再改写 PlayerSettings。** `HAS_SPINE` 归定义它的插件管辖，本包不干涉——两边都自动改写同一个宏，编辑器会陷入无限重编译。

### 破坏性变更

- **移除 `AnimSimulatorDefines.LegacyRename` 与 `AnimSimulatorDefineChecker.MigrateLegacyDefines()`**，`HAS_SPINE` → `ASS_SPINE` 的自动迁移就此取消。
  - **起因**：实测撞上死循环。工程里同时装了 Fs 框架与本插件时，Fs 的 `SpineDefineChecker` 检测到 `Spine` 命名空间存在便添加 `HAS_SPINE`，本插件的迁移随即把它删掉换成 `ASS_SPINE`；两个 `[InitializeOnLoad]` 各写一次 PlayerSettings、各触发一次重编译与域重载，然后再来一轮——编辑器停在「Compiling Scripts」上出不来。
  - `HAS_SPINE` 从来不是本插件的宏，2.0.0 之后本插件的代码也不再读它。抢着改别人定义的宏，本就越界。
  - ⚠️ **从 2.0.0 之前升级上来的工程需手动开一次 `ASS_SPINE`**：`Tools > Ale Toolkit > Anim Simulator System > Welcome` 勾选 Spine。不勾的话 `SpineAnimator` 只剩空类壳、Spine 动画不工作（预制体上的组件引用不会变成 Missing Script，但配置读不出来）。
  - `AnimSimulatorDefineChecker` 保留运行时 / 宏一致性提示与首次自动弹窗——**只读不写**。

### 修复

- **`package.json` 的 `description` 里 toolkit 最低版本由 `≥ 1.7.3` 订正为 `≥ 1.7.8`**。2.3.0 抬到 1.7.5、2.3.1 抬到 1.7.7 再抬到 1.7.8，README 与 CHANGELOG 都同步了，只有 `package.json` 一直停在 2.2.0 时代的 1.7.3。
- **说明 `dependencies` 为何留空**：toolkit 只经 git URL 分发，而 UPM 不支持在 `dependencies` 里写 git URL，声明了反而会解析失败——只能靠使用者先装 toolkit 再装本包。这一约束此前只写在 README 里，`package.json` 自身看不出来（JSON 无法写注释），故补进 `description`。

## [2.3.1] - 2026-08-11

**一轮以 Live2D 实测驱动的修补。** 本版把 Live2D 后端第一次放到真实模型上跑（Cubism SDK 自带的 Natori 与 Koharu），沿途暴露并修掉的问题占了大半——多数是「不报任何错、只是表现不对」的那一类。另有 Random 类型点击提示的两处收尾、测试用背景不加载，以及动作列表倒序显示的职责下沉。

### 破坏性变更

- **`Live2dAnimator` 更名为 `Live2DAnimator`**（文件同步更名为 `Live2DAnimator.cs`），与 `Live2D` 官方写法一致。
  - 预制体上的组件引用按 GUID 记录，**不受影响**；按名引用该类型的自有代码需同步改名。
  - 宏关闭时保留的空类声明也一并改名——两个 `#if` 分支的类名必须与文件名一致，否则关掉 `ASS_LIVE2D` 就会报「类名与文件名不符」，而那恰恰是空类体要保住的场合（让预制体上的组件引用不至于变成 Missing Script）。

- **`Live2DAnimator` 的成员拼写一并统一为 `Live2D`**，与上一条同源：`live2d…` → `live2D…`、`FLive2d…` → `FLive2D…`。`Live2dSkinData` / `FLive2dSkinTexture` 随之更名为 `Live2DSkinData` / `FLive2DSkinTexture`（文件同步更名为 `Live2DSkinData.cs`）。
  - 涉及的**序列化字段**共 8 个：`live2DRenderController`、`live2DMotionController`、`live2DStateData`、`live2DAnimClips`、`live2DTrackLayers`、`live2DSkins`，以及状态数据项内的 `live2DRenderController`、`live2DAnimDatas`。
  - **字段名即序列化键**，改名会让已有预制体 / 场景上的这几项数据读不出来（回落为空）。本仓库内的两个 Live2D 角色预制体（`Koharu` / `Natori`）已随本次改动同步迁移；**下游工程需自行迁移**——最省事的办法是给每个字段加一行 `[FormerlySerializedAs("live2dXxx")]`，打开一次预制体并保存后即可移除。
  - 嵌套结构体与 `Live2DSkinData` 的**类型名不参与序列化**，只有字段名会写进 YAML，故仅重命名类型不会丢数据。
  - Inspector 上的显示名随之由 `Live 2d Render Controller` 变为 `Live 2D Render Controller`（`ObjectNames.NicifyVariableName` 的结果），使用文档中的字段名一并更新。

- **编辑器侧的 `Live2d` 拼写一并统一。** `AnimSimulatorDefines` 的公开成员 `Live2d` / `PackageLive2d` / `UrlLive2dDownload` / `IsLive2dEnabled()` / `IsLive2dPackageInstalled()` 更名为 `Live2D` / `PackageLive2D` / `UrlLive2DDownload` / `IsLive2DEnabled()` / `IsLive2DPackageInstalled()`；私有的 `NsLive2d` 与 `AnimSimulatorWelcomeWindow` 的 `_live2dEnabled` / `_live2dInstalled` / `DrawLive2dInstallHint` 同理。
  - **宏名字符串 `"ASS_LIVE2D"` 本身不变**，Player Settings 里已有的宏配置不受影响；改的只是引用它的那个常量的标识符。
  - 这几个是编辑器专用的辅助成员，包内仅 `AnimSimulatorDefineChecker` 与 `AnimSimulatorWelcomeWindow` 两处引用，已同步；下游若有自有编辑器脚本按名引用需同步改名。

**修复 Random(点击随机) 类型的点击提示动画表现。** 2.3.0 引入该类型时，只让它走到「淡入」这一级就停下了。

### 修复

- **Random 类型的点击提示不再停在半途。** 此前它悬停后停在 `A_ListClose`（提示圈 1.0 倍、不旋转），而 Operate 会继续走到 `A_ListOpen`（提示圈 1.55 倍 + 持续旋转）——两种同样「能点」的播放器给出的视觉反馈不一样，Random 的看起来像是没响应完。
  - 新增动画剪辑 **`A_TipOnly`** 与同名状态：对 `CircleClickTip` 的处理与 `A_ListOpen` **逐条相同**，只是把 `CircularScrollingList` 的 `CanvasGroup.Alpha` / `BlocksRaycasts` 两条曲线按住 0。保留曲线而非删除——删了就变成「不写」，列表会留在上一个状态写下的值上。
  - 新增 Animator 参数 **`TriggerTipOnly`**。`UIAnimActionList` 按播放器类型选触发器：Operate 走 `TriggerListOpen`，Random 走 `TriggerTipOnly`。
  - `A_ListOpen` 与 `A_TipOnly` 之间互设转换，光标从一种播放器直接滑到另一种时可就地切换；两者都接受 `TriggerListClose` 与 `TriggerFadeOut`。
  - `_isOpen` 的语义随之由「列表已铺开」放宽为「已进入展开态」，关闭分支因此对两种类型都能正确收回。

- **Live2D 的采样通道停手即弹回起始帧。** 拖拽 / 旋转 / 按压把进度停在中途后，只要玩家不再移动光标，下一帧姿势就被打回去——而 Spine 侧表现正常。
  - 成因：`AnimationClip.SampleAnimation` 是**一次性写入**，而原实现只在「进度发生变化」时采样一次。Cubism 每帧都会重写同一批参数（其它轨道的 `PlayableGraph` 播放、以及执行序 100 的 `CubismFadeController` 按动作淡入淡出再刷一遍），停手后没有任何东西把采样值补回去。Spine 不受影响是因为它写的是 `TrackEntry.TrackTime` 这种**持久状态**，`AnimationState.Apply` 每帧照着它重摆姿势；Cubism 没有等价物。
  - 修复：`Live2dAnimator` 实现 `ICubismUpdatable`，在 `OnLateUpdate` 里把所有处于采样通道的轨道按当前进度**逐帧重写**（类注释原本就写的是「逐帧采样」，此前只是没有真正做到）。
  - 执行序取 `CubismFadeController + 1`（= 101）：必须在动作淡入淡出**之后**落笔才不会被覆盖，又必须在 `CubismRenderController`（10000）**之前**才会被画进这一帧；且排在姿势 / 表情 / 眨眼 / 物理之前，让它们都基于被拖拽出来的姿势继续演算。普通 `LateUpdate` 与 Cubism 组件之间的先后是未定义的，故接进 `CubismUpdateController` 的调度而不是自己写 `LateUpdate`。
  - `FTrackPlayState` 随之记住该轨道的渲染器——逐帧重写时没有调用方传入，而一个角色由多个 Cubism 模型拼成时各状态可以有各自的渲染器，不能图省事用默认渲染器。
  - `CubismUpdateController` 只登记与 `CubismModel` **同物体**的 `ICubismUpdatable`；组件被挂到别处时回落到自身的 `LateUpdate`（时序不如前者确定，但总好过不重放）。

- **「背景-测试用」配置了却不加载。** `Test Background Name` / `Test Background Reference` 两个字段以及配套的 `HasTestBackground` / `ReloadTestBackground()` 一直都在，但 `OnEnable` 只判 `HasTestActor`、也只调 `ReloadTestActor()`——背景那套在启动时**零调用点**，只能靠组件右键菜单手动触发。现改为两者各自独立判定与加载：只配角色、只配背景、两个都配，三种情形都成立。
  - 判定门同时放宽为「两者任一」，此前只配背景时连 `StartAnimSimulator()` 都不会执行。

- **Random 类型在光标离开后不再整个淡出。** 它此前会直接走 `A_FadeOut`（提示圈消失），而 Operate 停在 `A_ListClose`（提示圈缩回 1.0 倍、子物体继续慢转）——「这里能点」这件事在光标离开后仍要提示，不该整个消失。
  - 起因是 2.3.0 在关闭分支里按 `CanExpandList` 决定要不要淡出，而该判据对 Random 也为假。现改为按 `CanFadeIn`：只有**根本不接受点击**的播放器才淡出。
  - 提示圈整体的淡入淡出本就归 `SetAnimActionPlayer` 管（绑定播放器时淡入、解绑时淡出），与悬停无关；关闭分支里那次淡出仅用于「播放器类型在运行期从 Operate/Random 切成 ProgressBar」这一种场合——已淡入的提示得收掉。

### 新增

- **播放速度为 0 时告警一次**（`AnimatorBase.WarnIfSpeedZero`）。速度 0 在两个后端都表现为「动画定格在起始帧」，而且**都不报错**——Spine 侧是 `TrackEntry.TimeScale = 0`，Live2D 侧因 Cubism 表达不了「暂停」而切到采样通道、停在进度 0。角色一动不动却毫无线索，排查代价很高。
  - 判据与两个后端一致（都取 `Mathf.Abs(speed)`），**反向播放不在告警范围内**——那是正常功能。
  - 加在 `AnimatorBase.PlayAnimImmediate` 这个两后端共同的收口点上，一处实现同时覆盖 Spine 与 Live2D。
  - 每个动画控制器实例只告警一次：同一角色上多条动作都配错时，刷满控制台反而会盖住别的信息。
  - 告警文案直接点出最常见的成因（动作上的 `Click Mode Anim Play Speed` 被置零），并说明拖拽 / 旋转 / 按压这类由玩家驱动进度的动作**也不需要**把速度设为 0——它们以正常速度起播，首次写入进度时会自动切到采样通道。

### Demo

- **新增两个 Live2D 测试场景与角色**：`AnimSimulatorSystemDemo_Live2D_Natori` 与 `..._Koharu`（原 Spine 场景同时更名为 `..._Spine`）。角色取自 Cubism SDK 自带的示例模型，模型资产已**完整复制进 Demo**，不再依赖 `Assets/Live2D/Cubism/Samples/`。
  - Natori（9 条动作）用来铺满动作列表并覆盖四种操作类型；Koharu 的 `body` 与 `face01`/`face02` **参数集互不相交**，用来演示多轨道的「叠加」与「覆盖」两种关系——轨道刻意拉开到 `Body`(层1) / `Face`(层3) / `Arms`(层10) / `Action`(层19) / `Other`(层20)，横跨序数区间两端。
  - Koharu 的三条剪辑自带根 `CubismRenderController.Opacity` 曲线（即使用文档里那条约束所述情形），已删除该曲线以免与插件的淡入淡出争写；剪辑内的 `InstanceId` 事件保持不变，故 `fadeMotionList` 仍能匹配。
  - 导入源与中间文件（`model3/motion3/exp3/physics3/pose3.json`、`moc3`、生成的 `.controller`）在确认零引用后删除——moc 字节已内嵌在 `.asset` 中。**副作用**：这两个模型今后无法从源文件重新导入；若把 `model3.json` 放回去，Cubism 导入器会重新生成预制体并覆盖插件组件。

> Demo 的这两个场景用于验证 Live2D 后端，随仓库分发；`Samples~/Demo` 的同步由维护者手动进行。

### 文档

- **动作列表 UI 一节补上两个滚动开关**，并点明「排布方向」与「滚轮方向」是两件事：`Reverse Content Order`（第 0 条排最上还是最下，Demo 不勾）与 `Reverse Scroll Direction`（滚轮方向取反，只影响滚轮不影响拖拽，Demo 勾选）。排错速查随之加两行。
- **`Click Mode Anim Play Speed` 字段说明加了「不要填 0」的警示**，并说明拖拽 / 旋转 / 按压这类进度驱动型动作同样不该设为 0。
- **Live2D 的「采样通道」一条补上「逐帧是必须的、不是可省的优化」**，以及由此带来的部署约束：`Live2DAnimator` 最好与 `CubismModel` 挂在同一个物体上，否则收不到 `CubismUpdateController` 的调度、只能回落到自身 `LateUpdate`，时序变为未定义。
- **补齐「URP 工程的三项必需设置」一节。** 三项缺一不可、症状互不相同、且**都不会报错**，此前文档只写了其中一项（Renderer List）。另两项是本轮在 Live2D 测试场景里实测踩出来的：
  - **HDR Precision 必须 64 Bits**（或关掉 HDR）。Cubism 把模型画进离屏 RT 再以预乘 alpha blit 回相机缓冲，而该 RT 的格式从相机颜色格式派生——URP 在「HDR 开 + 32 位」下用的 `B10G11R11_UFloat` **没有 alpha 通道**，采样出的 alpha 恒为 1，混合退化为直接覆盖，于是**除模型外满屏漆黑**（背景、Spine 角色等在模型之前绘制的东西全被抹掉）。
  - **需要排在模型之后的物体必须走不透明队列**（`renderQueue < 2500`）。Cubism 的绘制通道注入在 `BeforeRenderingTransparents`，透明队列在它之后绘制，会盖住模型。由此也得到一条分层规则：不透明队列 = 模型之后，透明队列 = 模型之前。
  - 附带说明 **Spine 不受第三项约束**——它是普通 `MeshRenderer`，与背景同在透明队列里按 Z 排序，仅靠空间坐标即可得到正确前后关系。这正是「同一套配置在两个后端表现不同」的原因。

### 变更

- **动作列表的倒序显示改由滚动列表承担，`UIAnimActionList.reverseContentOrder` 删除。** 该字段此前的做法是把 `_animActionContentList` 整个 `Reverse()` 掉，于是「第几条」在数据层与配置层含义相反，读代码时得时刻记着这层反转。现改用 `com.ale.toolkit` 1.7.7 在顺序虚拟列表上新增的同名开关——它只是把条目排到另一个槽位上，**数据索引不变**，`FocusedIndex` 拿到的就是配置里的自然序号。
  - 依赖的 `com.ale.toolkit` 最低版本随之由 1.7.5 抬到 **1.7.7**。低于该版本插件仍能编译运行，但动作列表会按配置的正序显示。
  - ⚠️ **想保持 2.3.1 之前那种「第 0 条在最下方」的观感，需要在 `UIAnimActionScrollList` 上手动勾上 `Reverse Content Order`**；不勾则按配置的自然序显示。Demo 没有勾（改为正序），勾上的是 `Reverse Scroll Direction`。
  - 同一批 toolkit 改动还带来 `Reverse Scroll Direction`（反向滚轮，只影响滚轮不影响拖拽），字段默认关，Demo 里开启。两个开关彼此独立。

- **动作列表静止时必定对齐到某一条动作，两条入口都不再停在半路。** 焦点列表的语义是「停在哪条就选中哪条」，停在两条之间既没有明确的选中项，焦点缩放曲线还会让上下两条都呈半放大态。能力全部落在 `com.ale.toolkit` 1.7.8 上，本插件不需要改一行代码——这是列表控件层面的通用行为，不是动作列表特有的。依赖的 toolkit 最低版本随之由 1.7.7 抬到 **1.7.8**。
  - **拖拽松手 → 吸附对齐**（`Snap After Drag`，默认开）。**不吞惯性**：松手先让 `ScrollRect` 的惯性照常滑，速度衰减到 `Snap Velocity Threshold`（默认 200 像素/秒）以下才接管，「甩一下翻好几条」的手感保留；补间时长由 `Snap Tween Duration`（默认 0.15 秒）控制。**吸附目标就是当前焦点条目**（与 `FocusedIndex` 同一条反解），故对齐过程中选中项不会跳变。
  - **滚轮 → 按整数条步进**（`Wheel Rows Per Notch`，默认 1 = 一档一条）。此前一档走的是 `ScrollRect.Scroll Sensitivity` 的像素值——那是一份**与行距重复、要人工同步**的数据：行距由 `Cell Prefab 高度 × Row Pitch Scale` 自动算出，`Row Pitch Scale` 一改就得记着回去改这个像素值，否则滚轮必然停在两条之间。Demo 恰好就处在这个状态（灵敏度 60、行距 90，一档只走 0.667 条）。现在位移量由行距 × 档位条数直接得出，不再有第二份数值。
  - ⚠️ **`Scroll Sensitivity` 就此对动作列表失效**（仍会被取走并置 0，那是为了不让 `ScrollRect` 重复处理同一次滚轮）。原先靠把它设成 `2 × 行距` 实现「一档两条」的，改配 `Wheel Rows Per Notch = 2`。
  - 低于 toolkit 1.7.8 时插件仍能编译运行，但拖拽松手后停哪算哪，且需自行把 `Scroll Sensitivity` 设成等于行距。

- **清掉 `Live2DAnimator` 里两处只写不读的内部状态**，都是 2.3.0 改自动分层算法时遗留的，删除不改变任何行为：
  - `_layersInUse`（已占用的层集合）——「第一个空闲层」式的分配才需要避让别人占了哪些层；改按轨道序数确定性映射后，层号只取决于轨道自身。
  - `FTrackPlayState.speed`——两条通道都用不上：原生通道把速度直接交给 `CubismMotionController.PlayAnimation`，采样通道的进度完全由玩家操作驱动、与速度无关。

- **`AnimSimulatorManager` 消除两类隐患写法**，均无行为变化：
  - `InitProgressBarGroup` 的形参由 `ProgressBarConfig[]` 改为 `IReadOnlyList<ProgressBarConfig>`。调用方传的是 `LevelProgressBarConfig[]` / `ActionProgressBarConfig[]`，**数组的协变是不安全的**——经基类型引用往里写会在运行期抛 `ArrayTypeMismatchException`；`IReadOnlyList<out T>` 的协变因只读而安全，签名本身也就如实表明了「本方法不写回」。
  - 资产槽 `AnimAssetSlot` 的 `Instance` 属性更名为 `InstanceGo`。该类嵌套在 `AnimSimulatorManager` 内，而后者是 `ToolkitMonoSingleton`、自带静态 `Instance`——同名会把外层那个遮住，类内写 `Instance` 拿到的是槽持有的 `GameObject` 而非管理器单例，且编译器不给任何提示。

- **`UIAnimActionList` 触发 Animator 参数前先探测参数是否存在。** Unity 的 `SetTrigger` / `ResetTrigger` 遇到不存在的参数会往控制台刷错误，而 `TriggerTipOnly` 是本版新增的——沿用旧动作列表 UI 预制体的工程没有这个参数。现在探测一次并缓存，缺失时静默退回 2.3.0 的表现（提示圈停在已淡入未展开的形态），并**告警一次**提示更新预制体。Animator 尚未初始化时不缓存探测结果，避免把「参数一个都不存在」错误地记下来。

> **自制动作列表 UI 预制体的工程需要补这个状态**，否则 Random 类型的提示圈表现仍是 2.3.0 的样子。Demo 侧改的是 `AC_UIAnimActionList.controller`（新增参数、状态与转换）并新增 `A_TipOnly.anim`，`UIAnimActionList.prefab` 本身没有改动。

## [2.3.0] - 2026-08-10

**三项功能新增：动作播放器的 Random(点击随机) 类型、可配的轨道混合权重、动作列表的行距倍率与焦点居中。** 前两项是纯加量，既有配置的行为一字不变；Live2D 的自动分层规则有一处行为变更（见「变更」）。

### 新增

- **`EAnimActionPlayerType` 新增 `Random`（点击随机）**：光标悬停时**只淡入点击提示、不铺开动作列表**，点击时从**满足解锁条件**的动作中当场随机抽一条播放。适合「这里可以点，但点出什么不由玩家挑」的轻交互。
  - 抽样复用既有的 `randomTypeWeight`（随机权重）与 `randomTypePlayLimit`（限制播放次数），与进度条驱动的随机播放是同一套逻辑（已抽成共用的 `PlayRandomAnimAction`）。
  - 新枚举值**追加在末尾**（`Operate=0` / `ProgressBar=1` / `Random=2`），既有预制体上配好的类型不受影响。
  - 播放器上新增 `IsPlayerOperable`（接不接受玩家点击）与 `IsAnimActionSelectable`（要不要玩家挑一条）两个语义属性。`UIAnimActionList` 原先用一个「是不是 Operate」同时管着「淡入」与「展开」两级状态，现按这两个属性拆开——`OpenCloseAnimActionList` 的状态守卫也随之按级下放，否则 `_isOpen` 恒为 false 的 Random 类型会连淡入淡出一起被挡掉。
- **轨道混合权重 `Anim Track Blend Weight`**（配在 `AnimActionPlayer` 上，`0~1`，默认 `1.0`）：本播放器的动作**压在更低轨道之上的强度**。1 = 完全覆盖（与本版之前完全一致），小于 1 时与低轨道的姿势按比例混合。
  - 覆盖的**方向**仍由轨道号决定（`EAnimTrack` 枚举值大的轨道盖枚举值小的），权重只决定盖得有多实。
  - Spine 落到 `TrackEntry.Alpha`，Live2D 落到 `CubismMotionController.SetLayerWeight`。轨道播放栈「弹栈恢复上一条」时按**被恢复那条**的权重重设——恢复出来的是一条新的 `TrackEntry` / 层设置，权重不会自己继承。
  - 权重经 `AnimData` 传递，但该字段**刻意不序列化**（与同类的轨道号哨兵一样）：入口在播放器上，逐条状态动画不需要这个旋钮，既有预制体的 `AnimData` 数组布局因此一字未改。
  - 两处后端语义已写进使用文档：Spine 的 `MixBlend.First` 只作用于 0 号轨道（本系统的轨道从 `Body` 起，故 0 号空着）；Cubism 的 0 号层是层混合器的基准层、权重恒为 1，落到那里会告警一次。
- **动作列表的条目间距可调、焦点条目严格居中**——由 `com.ale.toolkit` 1.7.5 提供，本插件侧无需改动，在 `UIAnimActionScrollList` 上多出一个 `Row Pitch Scale`（行距倍率，默认 1.0）。此前想调疏密只能改格子预制体的高度，而那会连带改变格子里所有元素的可用空间；焦点条目也会因顶端轴心比焦点线低 `(缩放 − 1) × 行距 / 2`（缩放峰值 1.5、行距 60 时正好 15px）。

### 变更

- **依赖的 `com.ale.toolkit` 最低版本由 1.7.3 抬到 1.7.5**（行距倍率与焦点居中）。低于该版本插件仍能编译运行，只是动作列表的间距不可调、焦点对不准中线。
- **Live2D：未显式映射的轨道改为按轨道序数自动分层**（`Clamp(序数, 0, LayerCount-1)`）。
  - 此前是「按首次播放的先后抢第一个空闲层」——而 Cubism 的层号就是覆盖优先级，于是先播 `Action` 再播 `Body` 会让 `Body` 拿到更大的层号、**反过来盖住 `Action`**，同一份配置还会因玩家操作顺序不同而每次算出不同的层。新规则单调不降且与播放顺序无关，「枚举值大的轨道覆盖枚举值小的」在 Live2D 侧也成立了。
  - ⚠️ **已有 Live2D 角色且依赖自动分层的工程，层号会变**。显式映射优先，语义不变，需要精确控制请在「轨道映射」里指定。
  - 随之**删除 `Live2dAnimator.live2dLayerIndexDefault`（默认层索引）**：它的用途是「自动分配把层用尽时的兜底层」，钳取之后任何轨道都必得到有效层号，不再存在「用尽」这回事。
- **轨道序数表由 `SpineAnimator` 提取为 `AnimTrackOrdinal`**，供两个后端共用。换算结果与提取前逐值一致（`Body`..`Parts` 恒等、`Action`→19、`Other`→20、Spine 轨道号上界仍为 289）。

## [2.2.0] - 2026-08-10

**两处自研的小系统换成 toolkit 的通用实现：展示文本改用 `TextValue`，动作解锁条件改用 `Ale.Condition`。** 两项都改动序列化布局，属破坏性变更。

顺带查出并修好了一个一直没人发现的问题：**展示名配置从来没接到 UI 上**（详见「修复」第一条）。

### 破坏性变更

- **展示名字段统一改用 `TextValue`**（toolkit 提供）。涉及 `AnimAction.uiDisplayActionName`、`AnimActorSkin.uiDisplaySkinName`、`ProgressBarConfig.uiDisplayName`，以及列表项数据 `UIAnimActionListBoxContent.UIDisplayActionName`。
  - 旧实现是「同名字段按 `ATK_LOCALIZATION` 在 `LocalizedString` 与 `string` 之间换类型」，切宏即丢数据。`TextValue` 把纯文本与多语言条目并置：**纯文本那一项始终存在**，多语言条目是附加的、取不到时自动回退。
  - ⚠️ **升级后需重新指定多语言条目。** 新字段沿用了原字段名，而 Unity 反序列化时真实字段名优先于 `[FormerlySerializedAs]`——旧 YAML 会被喂给新类型、因形状不符而丢弃，兼容字段接不住。这一点无法绕过，故本版不提供自动迁移。纯文本一项本就是新增的，不存在丢失。
  - 三个 UI 组件（`UIBaseProgressBar` / `UIAnimActionListBox` / `UIAnimActorSkinBox`）不再持有 `LocalizeStringEvent` 与 `Text` 两个按宏二选一的字段，改为一个 `TMP_Text`，直接写 `TextValue.ResolveText()`。**预制体需要重新指定该文本组件。**
  - 新增 `AnimLocale`：运行期语言切换的广播。`LocalizeStringEvent` 自带的「语言变了就重刷」由它补回。
  - 副作用（正面）：`ATK_LOCALIZATION` 条件编译由 **7 个运行时文件、20 处** 收敛到 **`AnimLocale.cs` 一处**。

- **动作解锁条件改用 `Ale.Condition`**。`AnimAction.conditions` 由 `AnimActionCondition[]` 改为 `ConditionExpression`；`AnimActionCondition` 结构与 `EAnimActionConditionType` 枚举删除。
  - 免费获得**两级 AND/OR、两级取反、条件分组**，以及内联的条件编辑界面——声明字段即可渲染，本包没有为此写任何编辑器代码。
  - 新增两个判定器：`AnimSim.LevelProgress`（等级进度条的等级）与 `AnimSim.ActionProgress`（进度条的当前进度值）。比较符由旧实现写死的「大于等于」扩展为五种下拉可选。
  - ⚠️ **升级后需重新配置条件。** 同上，类型变更无法自动迁移。
  - **删除「道具持有」条件类型**：它是个 TODO 空壳，且**静默返回「条件满足」**。需要的话自行实现一个 `[ConditionEvaluator("...")]` 类并注册即可，这正是换用条件系统的价值所在。
  - `AnimAction.CheckAllConditionsIsMet(Action<AnimAction>)` → `CheckConditionsIsMet()`；`AnimActionPlayer.GetAnimActionsMeetConditions(Action<AnimAction>)` 去掉入参，成为纯查询。
  - asmdef 新增引用：运行时 `Ale.Condition.Core` / `Ale.Condition.Runtime`，编辑器 `Ale.Condition.Core` / `Ale.Condition.Editor`。

### 修复

- **展示名配置一直没接到 UI 上，同一预制体的多个实例全部显示同一个名字。** 三个 UI 组件的本地化文本字段在示例预制体里**全部未赋值**，`uiDisplayName` 等配置流向 `null`；屏幕上的文字实际来自预制体上 toolkit 的 `LocalizedTextEvent`，而它配的是**每个预制体一个写死的条目**——可这些预制体会被反复实例化。于是三条等级进度条全显示「手臂敏感度」、两条动作进度条全显示「快感」、所有皮肤格与动作格也各自只显示同一个名字。改用 `TextValue` 后这条链路接通，各实例显示各自的名称。示例预制体上那几个 `LocalizedTextEvent` 随之移除（否则两个写入方争写同一个文本组件）。
- **条件判定「失败即开」。** 旧实现在参数解析失败、取不到管理器、进度条名称查不到时一律返回「条件满足」——配错名字的条件会静默失效、动作凭空解锁。新判定器一律判否，并在缺少管理器时给出明确警告。
- **增量解锁只有最后一个订阅者收得到通知。** 旧实现在条件不满足时登记回调，而每次检查都会先把回调置空再只登记最新的一个；那张「未满足条件」映射表还以**活着的 UI 组件的 `GetHashCode()`** 为键，不是稳定标识。现由 `AnimSimulatorManager.OnConditionInputsChanged` 统一广播，各使用方收到后重新求值。

### 新增

- `AnimSimulatorManager` 实现 `IAnimSimConditionSource`（按名取等级 / 取进度值），并提供条件判定用的 `IConditionContext`。
- `AnimSimulatorManager.OnConditionInputsChanged`：条件输入（进度条读数、等级）变化的广播。

## [2.1.2] - 2026-08-10

**一轮全包体检。** 扫描下来，这个包的问题集中在「同一件事写了两遍」——Spine / Live2D 两个后端、角色 / 背景两条资产链、等级条 / 动作条两种进度条、本地化的开 / 关两个分支，四组孪生结构各自复制了一份逻辑，并派生出若干只在其中一份里修过的缺陷。本版把这些结构收敛掉，并修掉沿途查出的运行期缺陷。

**本版不含新功能，也没有可见的行为变化**（下述缺陷修复本身除外）。

### 修复

- **「循环 + 随机间隔」在第二次进入同一状态后退化为只播一次。** 调度器把 `animData.isLoop` 就地改成了 `false`，而 `animData` 是动画组件上序列化数组的元素——改完永久生效，下次 `AddAnimState` 时 `PlayAnimDatas` 里的 `hasLoopInterval` 便判不出来了。现改用 `AnimData.CloneAsOnce()` 取一份一次性副本，原件一字不动。
- **按压过程中切换到另一个动作必然抛空引用。** `StopAnimActionImmediate` 会清空 `_animActionCurrent` / `_animDataCurrent`，但原先只停了「延迟停止」一条协程；按压、松开、进度阻尼、循环完成这四类每帧都在解引用它们，而 `PlayAnimAction` 正是先调该方法再起新动作。现在最先停掉全部在途协程与补间。顺带：按压被打断后 `_isPressModeAnimPlaying` 未复位，会让下次进入按压模式误判为「已在按压中」而恢复上一次的旧进度。
- **`AnimActor` 与 `AnimatorBase` 各存一份「初始状态 / 基础皮肤」，两个 `Start` 各应用一次、执行顺序未定义。** 两处填得不一样时角色最终显示哪一套是不确定的。现统一由 `AnimatorBase` 持有，详见下方「破坏性变更」。
- **Gizmo 两处 `SceneView.lastActiveSceneView` 无判空解引用**（一处是「先抛异常再判空」，另一处完全没判）。Game 视图最大化时该属性为 `null`，画 Gizmo 即抛。
- **`AnimSimulatorManager` 遍历「正在播放」列表时被回调改写集合。** 分发进去的输入回调可能同步走完动作，其完成回调会把该播放器从表里移除，`foreach` 撞 `InvalidOperationException`。拖拽移动与左键抬起两处均改为遍历快照。
- **皮肤格 `SelectSkin` 传入的是旧选中值**，使显示更新分支成为空操作——一直靠 `AnimActor.OnSkinAddOrRemove` 走另一条路兜住，角色引用为空时标记则永不更新。
- **进度条实例化缺两处防护**：配置数组直接取 `.Length`（新建的 `AnimSimulatorConfig` 里这些数组默认为 `null`），以及 `InstantiateProgressBar<T>` 的 `as T` 可能为 `null` 而调用方立刻解引用。后者随泛型参数一并去掉，隐患从根上消失；预制体类型配错时现在有明确告警而非静默空引用。
- **`ClearAllAnim` 未结清在途的淡入淡出**（其余集合都清了），也未清掉循环间隔调度表外层残留的空字典。
- **Live2D 的「默认层索引」形同虚设**：`OnValidate` 里校验它，`MapTrackToLayer` 却回退到 `maxLayer`，Inspector 上那个字段承诺的行为从未实现。
- **动作列表三处对当前播放器的裸解引用**：`FadeAnimActionList` / `OpenCloseAnimActionList` 是 `public` 的，外部在没有播放器时调用即空引用。
- **右键状态在「按住不放又收到一次按下事件」时会被误清成未按下。**
- 清理两处失效逻辑：`UILevelProgressBar.SetInfo` 里不可达的重复判空（日志文案还与入口那条一字不差）、`UIProgressBarView.Init` 里 `TryAdd` 成功分支中多余的重复赋值。

### 变更

均为内部结构调整，序列化布局与运行行为不变：

- **后端契约的 13 个成员由 `abstract` 改为带默认空实现的 `virtual`**，两个后端各 16 行逐字节相同的 `#else` 空桩归零。宏关闭时子类只剩空类体，直接继承默认实现；改契约的编辑点由 4 处降到 1 处。
- **`SpineAnimator` 的轨道压缩表改为静态只读**（原先是可变静态状态，所有实例共享，关闭 Domain Reload 时更会跨播放会话累积）。枚举之外的主轨道号改用确定性折叠，轨道号上界恒为 289。既有配置的换算结果不变。
- **角色与背景的六对孪生加载方法与六个孪生字段抽成 `AnimAssetSlot`**；两段进度条实例化循环靠 `ProgressBarConfig` 新增的 `ResolvePrefab` / `ApplyTo` 两个虚方法收成一个。管理器由 1285 行降至约 1150 行。
- **补间机制归一到 `ToolkitTween`**：进度条滑块与动作进度阻尼两处手写协程改用它，四处无效的 `try/catch StopCoroutine` 收成一个 `KillCor`。缓动曲线与 `timeScale` 取用方式保持原样（OutCubic 手写在回调内、`unscaled` 传 `false`），观感不变。
- **新增 `AnimSimLog` 作为包内统一日志出口**，格式固定为 `[类名] 方法名: 内容`。方法名由 `CallerMemberName` 自动取（消除「方法改名后日志里仍是旧名」这类错误，包内原有 3 处）、类名取自运行期类型、`context` 一律传 `this`（点日志即可选中出问题的对象，原先只有约三分之一传了）。运行时 49 处调用全部迁移，顺带修正 5 处张冠李戴的前缀。
- **两个滚动列表适配器的绑定 / 清空收进 `IUiAnimListCell` 接口与统一助手**（二者继承的是 toolkit 的两个不同基类，C# 单继承下塞不进共同的中间基类）；动作列表的淡入淡出两分支合一并抽出互斥触发器；皮肤组页签的选中态由复制的 `if/else` 压成无分支。
- **三处「查找 AnimatorBase」归一到 `AnimatorBase.FindFor`**，按「自身逐级上溯、每级搜索整棵子树」执行——这是原来三种互不相同的搜索顺序的并集，其中「兄弟分支」一段是必需的（动作播放器与动画组件通常互为兄弟）。
- 欢迎窗口的 `GUIStyle` 移出 `OnGUI`（原先每次重绘都新建）；运行时 asmdef 的 7 个 GUID 引用改为名称引用，与编辑器 asmdef 一致——缺包时 Inspector 能显示缺的是谁，SDK 重导致 GUID 变化时也能自动接上。

### 破坏性变更

本版号是 patch，以下改动都不影响运行行为，但严格说属于 API / 序列化布局变更，特此列出。

- **`AnimActor` 的 `stateInitList` 与 `baseSkins` 移交给动画组件**（`SpineAnimator` / `Live2dAnimator` 的 Inspector）。两个字段降级为隐藏的迁移入口（`[FormerlySerializedAs]` 接住旧数据），`OnValidate` 与 `Awake` 会自动把非空的值搬过去并给出说明去向的日志，**打开一次预制体 / 场景并保存即可固化**。计划在 2.2.0 删除这两个 legacy 字段。
- **删除 3 个方法体为空的公开方法**：`AnimActionPlayer.OnDragMoveSS` / `OnRightClickDown` / `OnRightClickUp`。它们由管理器每次指针移动 / 右键照常调用，而 `AnimActionPlayer` 是 `sealed` 的，空实现不可能作为扩展点。管理器侧的调用同步移除；右键的按下状态改由新增的 `AnimSimulatorManager.IsRightClickDown` 只读属性对外提供。
- **删除 2 个从不被读取的序列化字段**：`AnimActionPlayer` 的「动画动作 选择类型」（实际生效的是 `ActionPlayConfig.animActionSelectType`，留着只会让人在 Inspector 上配了却不起作用）与 `UIAnimActionListBox.btnPlayAction`。
- 删除 `UIAnimActionListBoxContent` / `UIAnimActorSkinBoxContent` 的无参构造（零调用），并去掉 `SetAnimProgressMode` 那个从不使用的入参。
- 新增 `AnimatorBase.StateInitList` 属性与 `AnimatorBase.FindFor` 静态方法（均为新增，不影响既有代码）。

## [2.1.1] - 2026-08-10

**收尾 2.1.0 的动画名迁移，并消除 Spine 侧一处埋着的每帧空转。**

### 破坏性变更

- **移除兼容字段 `AnimData.animRefAsset` 与 `AnimAction.animReferenceAsset`**，动画一律由字符串 `animName` 指定。
  - ⚠️ **这次移除原本公告在 2.2.0，实际提前到了本版本**（2.1.1 是 patch 号，按语义化版本本不该承载破坏性变更，特此说明）。升级前请确认自己工程里的角色预制体与动画动作已经填好 `Anim Name`——2.1.0 起 Inspector 里就有这个字段，留空时才回退读旧的引用资源，现在回退分支已不存在，留空即播不出动画。
  - 随之 `AnimData` 的「按 Spine 动画引用资源」构造重载一并移除；`ResolveAnimName()` 未填名时返回 `null`。
  - 预制体里残留的 `animRefAsset:` / `animReferenceAsset:` YAML 键会被 Unity 忽略，并在下次保存该预制体时自动清除，无需手工处理。
- 副作用（正面）：`AnimData.cs` 与 `AnimActionPlayer.cs` 的 `#if ASS_SPINE` 条件编译**归零**。后端宏现在只出现在各自的后端文件里——`SpineAnimator.cs` 与 `Live2dAnimator.cs`。

### 变更

- **`SpineAnimator` 内部对轨道号做保序压缩**，序列化配置与对外 API 均不变。
  - 起因：`EAnimTrack.Action = 900`、`Other = 999`，算出的轨道号（`主轨道 × 10 + 子轨道`）高达 9000..9999；而 Spine 的 `SetAnimation` 会把 `AnimationState.tracks` 扩容到 `trackIndex + 1`，并在 Update / Apply 等六处按 `tracks.Count` 全量遍历——播一条 `Other` 轨道的动画就要每帧空转近六万次。
  - 做法：改用 `EAnimTrack` 的**声明序数**作紧凑主轨道号。这保住了「轨道号即混合优先级、高轨道覆盖低轨道」这一 `EAnimTrack.Action` 所依赖的语义（若按首次使用顺序发号则会把优先级压反）。
  - **`Body`..`Parts`（值 1..18）的序数恰等于其值，因此除 `Action`(900→19) 与 `Other`(999→20) 外，既有配置的换算都是恒等式**，行为零变化。轨道号上界由 9999 降至 209。

### 文档

- 使用文档的「测试场景」一节改写为 **「正式项目的资产布局」**：删除遗留的 `VNStoryTest.unity`（该场景属于另一个系统，本包内无从验证），并把其中的路径清单明确为**建议布局**而非既存目录；「打开场景直接运行」的内容本就由上面的「示例场景」一节完整覆盖。
- 美术资产规范文档清理同批遗留：标题、简介与目录项由 “VNStoryManager 剧情演出系统” 更正为本系统，其中指向外部仓库 VNStoryManager 文档的链接改为指向本包自己的使用文档。
- 状态数据与动画动作两处的 “Anim Ref Asset / Anim Reference Asset” 说明随字段移除一并删除；「Anim Track」条目补充上述保序压缩的说明。
- 修正使用文档中 4 处失效 / 张冠李戴的链接与措辞：两处进度条章节的锚点缺了「 配置」后缀而点不过去；Spine 官方教程那条的 B 站搜索关键词写的是 “Dialogue System”；Live2D 官方网站那条把其文档描述成了 “Dialogue System 的各项功能”。

## [2.1.0] - 2026-08-10

**接入 Live2D，并使 Spine 与 Live2D 可在同一工程内同时生效。** 此前插件只有 `SpineAnimator` 一个动画后端，且 `AnimActor` / `AnimActionPlayer` 用 `#if ASS_SPINE / #else` 的互斥分支硬绑它——`#else` 分支里那个 `Animator live2DAnimator` 字段全仓库零引用，只是个占位。现在后端无关的机制全部收敛到新的抽象基类 `AnimatorBase`，两个后端各自实现差异部分，上层对具体后端完全无感。

同时**移除了 DOTween 这个第三方硬依赖**——插件现在只依赖 Ale Toolkit 与 Unity 官方包。

### 新增

- **`AnimatorBase` 抽象基类**：承载状态机与渲染器引用计数、每轨道的播放栈（被覆盖时压栈、停止时弹栈并恢复上一条）、循环动画去重、循环随机间隔调度、起播延时、单次播放完成计时、皮肤名册、淡入淡出、轨道编号规则。后端差异收敛为 13 个抽象成员，公开 API 16 个。
  - **渲染器一律以 `Component` 表示**。共享机制从不调用后端渲染器的任何 API，只把它当三样东西用：字典的引用身份键、可 `SetActive` 的 GameObject 宿主、原样回传给后端虚方法的不透明令牌。授权侧仍由各子类声明强类型字段（Spine 的 `SkeletonAnimation` / Live2D 的 `CubismRenderController`），在 `EnumerateStateDatas()` 里转成中性记录——Inspector 的类型约束不退化，既有预制体的字段名与序列化布局也一字不改。
  - **新增 `GetAnimPlayToken(int trackIndex)`**：每次成功播放自增的单调令牌，供调用方判断「我发起的那次播放是否已被顶替」。它取代了原先持有后端播放句柄做引用比较的做法——见「修复」。
- **`Live2dAnimator` 与 `Live2dSkinData`**（受 `ASS_LIVE2D` 约束）。Cubism 与 Spine 有三处根本差异，决定了它的实现形态：
  - **不能按名找动作**（motion3.json 导入成一个个散落的 `AnimationClip`），故需一张「动画名 → 剪辑」查找表；
  - **层（layer）数量很少**且在 `CubismMotionController` 上配置，而本系统的轨道号是 `主轨道*10+子轨道`（值域 0..9990），二者必须显式映射；缺映射时自动分配第一个空闲层，无空闲则钳制并告警。
  - **没有读写播放进度的 API，速度也必须 ≥ 0**。故常规播放（循环 / 正向 / 速度>0）走 `CubismMotionController`，保留 motion3.json 自带的淡入淡出；而反向播放、速度为 0、以及拖拽 / 旋转 / 按压三种进度擦洗，改由 `AnimationClip.SampleAnimation` 逐帧采样驱动，进入前先停掉该层的原生播放以免同帧争写。**采样通道刻意不另建 `PlayableGraph`**：模型上的 `Animator` 已被 Cubism 自己的图占用，再挂一个 `AnimationPlayableOutput` 会互相覆盖。
  - **Cubism 没有「皮肤」概念**，故 `Live2dSkinData` 把一件皮肤定义为「皮肤名 → 部件 ID 集合（+ 可选的贴图替换）」。换装只动「被任一皮肤管辖的部件」，未在任何皮肤里出现过的部件（身体、脸等模型固有部件）不受影响。
- **`ASS_LIVE2D` 编译宏**，与 `ASS_SPINE` **可同时启用**——一个工程里两种角色并存，用哪个后端由角色预制体上挂的是 `SpineAnimator` 还是 `Live2dAnimator` 决定。
- **包内 Editor 程序集与欢迎窗口**（`Tools > Ale Toolkit > Anim Simulator System > Welcome`）：两个后端宏的开关、运行时安装状态检测、快捷操作与文档入口。宏的增删复用 toolkit 的 `DefineUtils`，界面三语复用 `ToolkitEditorL10n`。
- **动画改为按字符串名配置**：`AnimData.animName` / `AnimAction.animName`，两个后端使用相同的命名规则——同一份动作配置对 Spine 与 Live2D 都成立。Spine 侧按名在 `SkeletonData` 中查找，Live2D 侧按名查动作表。
- **`[AnimSkinName]` 特性与皮肤名下拉**，替代原先直接挂在皮肤名字段上的 Spine 专有特性 `[SpineSkin]`（两个后端同时启用后，它会给 Live2D 角色也弹出 Spine 的下拉）。候选由各后端经 `AnimatorBase.EditorCollectSkinNames()` 提供，因此**编辑器程序集不必引用 spine-unity / Live2D.Cubism**。取不到候选时退化为文本框；已填但不在候选内的值会被保留并标注「缺失」，不会一打开 Inspector 就被洗掉。

### 破坏性变更

- **`SpineAnimator` 的公开 API 全部移入基类并去 Spine 化**。该类现在只剩 `RepackedSkin()` 一个自有公开方法（Spine 专有优化，Live2D 无对应概念）。

  | 旧 | 新 |
  |---|---|
  | `PlaySpineAnim(SpineAnimData, Action<TrackEntry>)` | `PlayAnim(AnimData, Action<AnimData>)` |
  | `StopSpineAnim` / `DestroySpineAnim` / `ClearAllSpineAnim` | `StopAnim` / `DestroyAnim` / `ClearAllAnim` |
  | `AddSpineAnimState` / `RemoveSpineAnimState` / `SwitchStateArray` | `AddAnimState` / `RemoveAnimState` / `SwitchAnimStateArray` |
  | `FadeSpineAnimator(bool, SkeletonAnimation, bool)` | `FadeAnimator(bool, Component, bool)` |
  | `GetTrackEntry(int)` | 删除 → `GetAnimProgress` / `SetAnimProgress` / `GetAnimPlayToken` |
  | 嵌套类型 `SpineAnimator.SpineAnimData` | 顶层类型 `AnimData` |

- **序列化字段更名与移位**（均带 `[FormerlySerializedAs]`，既有预制体数据自动迁移）：
  - `SpineAnimator.spineAnimSwitchSpineDuration` → `AnimatorBase.animFadeDuration`
  - `SpineAnimator.spineStateInitList` → `AnimatorBase.stateInitList`
  - `SpineAnimator.baseSkins` → `AnimatorBase.baseSkins`（同名，移到基类）
  - `AnimActor.spineAnimator` / `AnimActionPlayer.spineAnimator` → `animator`，类型由 `SpineAnimator` 改为 `AnimatorBase`
- **删除 `AnimActor.live2DAnimator`**：`#else` 分支里的占位字段，全仓库零引用。
- **`AnimAction.animReferenceAsset` 与 `AnimData.animRefAsset` 降级为兼容字段**，仅在 `animName` 留空时作为回退。计划在 2.2.0 移除，新配置请直接填动画名。（*后续更正：实际已在 2.1.1 移除，见上。*）
- **不再依赖 DOTween**：`DOTWEEN` 宏与相关 `#if` 分支全部删除，asmdef 中解析不到的 DOTween 引用一并移除。补间改用 toolkit 的 `ToolkitTween`（需 `com.ale.toolkit` **≥ 1.7.3**，该版本新增了通用浮点补间 `To()`）。
- asmdef 中 Spine 的两个引用由 GUID 改为**名称引用**（`spine-csharp` / `spine-unity`），并新增名称引用 `Live2D.Cubism`。可选依赖用名称而非 GUID：未安装时 Inspector 能显示缺的是谁，且 SDK 重新导入后 asmdef 的 GUID 若变化，名称引用能自动接上。

### 修复

- **`HAS_SPINE` → `ASS_SPINE` 未落地**。2.0.0 改了宏名却没改工程的 Player Settings，于是**所有 Spine 代码实际上一直被编译掉**，`SpineAnimator` 编译产物是个没有任何序列化字段的空 `MonoBehaviour`——而预制体上那些配置成了孤儿 YAML，一旦有人弄脏并保存就会被静默丢弃。现由 `AnimSimulatorDefineChecker` 在编辑器加载时一次性改写（幂等）。
- **「启用 `ASS_SPINE` 但未装 DOTween」的组合根本无法编译**：循环间隔的记录表声明在 `#if DOTWEEN` 内，却在宏外被访问（3 处 `CS0103`）。因 `ASS_SPINE` 从未真正打开过而一直没暴露。随 DOTween 移除彻底消失。
- **单次播放完成的计时器无法取消**：原先那个延时调用无人持有，动画被提前停止后计时照走，到点再触发一次停止与回调。现登记句柄，`StopAnim` 会取消它。
- **状态自带的渲染器覆盖从不影响真正的播放**：`AddSpineAnimState` 把该渲染器传了下去，但下游的播放实现写死用默认字段——覆盖只影响淡入淡出与引用计数。新的 `PlayAnimOnRenderer(renderer, …)` 接收渲染器。
- **循环动画去重表永远是空的**：悬垂 `else` 导致「表中无记录时不登记」，于是去重从未生效，同一轨道上重复添加同名循环动画会把它重头拉起、产生可见跳帧。
- **进度阻尼协程的轨道身份误判**：原先持有 Spine 的 `TrackEntry` 做引用比较，而它是**对象池复用**的——旧句柄被回收再分配后比较会假阳性，协程会继续去写一条早已易主的轨道。改用 `(轨道, 播放令牌)` 比对。
- **无阻尼分支的空引用**：轨道为空时取到 `null` 却紧接着解引用，且漏了播放器判空。现经 `SetAnimProgress` 返回 `false` 而非抛异常。
- **渲染器与动画组件同体时被误禁用**：淡出会 `SetActive(false)` 渲染器所在物体，若它正是承载动画组件的那个物体，就把组件自己一起停掉，状态机再也跑不起来。Live2D 的 `CubismRenderController` 通常就在模型根上、与 `Live2dAnimator` 同体，一装上就会命中。现同体时只把不透明度归零，物体保持激活。
- **UI 淡入淡出互相打架**：淡出中途改淡入时，旧淡出的完成回调仍会在稍后触发并把刚激活的 UI 关掉。现在发起前先打断在途补间。
- **起播延时句柄无效时永久卡住动画**：无效句柄仍被登记，导致后续播放一律被开头的「已在等待」判断挡回。现仅登记真正在途的延时。
- 所有补间与延时均绑定 `owner`，组件销毁后自动作废，不再对已失效的骨架 / 模型下发写入。

## [2.0.0] - 2026-08-10

**底层框架由 Fs Game Framework 整体迁移到 [Ale Toolkit](https://github.com/AleFeng/unity-ale-toolkit)（`com.ale.toolkit` ≥ 1.7.2）。** 迁移前插件编译期依赖 6 个 Fs 程序集，而 Fs 并不随本仓库分发——任何干净检出都无法编译。迁移后依赖仅剩 toolkit 与 Unity 官方包。**功能与交互语义保持不变**，但命名空间、包名与编译宏全部更换，属破坏性变更。

### 破坏性变更

- **命名空间**：`Fs.GameFramework.Gameplay.AnimSimulatorSystem` → `Ale.AnimSimulatorSystem`（18 个脚本）。脚本文件 GUID 全部保留，预制体 / 场景上的组件引用不受影响。
- **程序集**：`Fs.GameFramework.Gameplay.AnimSimulatorSystem` → `Ale.AnimSimulatorSystem`（asmdef GUID 保留）。
- **包名**：`com.fs.animsimulatorsystem` → `com.ale.animsimulatorsystem`。
- **编译宏全面更名**，且**不再由 asmdef `versionDefines` 自动探测**，改为项目级手动开关：
  | 旧 | 新 | 归属 |
  |---|---|---|
  | `HAS_LOCALIZATION` | `ATK_LOCALIZATION` | Ale Toolkit 欢迎窗口 |
  | `HAS_INPUT_SYSTEM` | `ATK_INPUT_SYSTEM` | 同上 |
  | `HAS_SPINE` | `ASS_SPINE` | 本插件（`ASS_` 前缀） |
  | `HAS_ADDRESSABLES` | 删除 | 代码中从未使用 |

  自动 versionDefine 与手动开关不能并存——前者会在装了包时强制置位，令欢迎窗口的开关无法关闭它，故 `versionDefines` 整体清空。
- **`AnimSimulatorManager.Instance` 不再自动创建实例**。Fs 的 `MonoBehaviourSingleton` 在实例缺失时会凭空造一个 GameObject，`ToolkitMonoSingleton` 不会。场景中必须先放置该组件；插件内 8 处调用点已补判空，`AnimActionPlayer.OnEnable` 注册失败时会给出明确警告而非静默跳过。
- **移除第三方 `CircularScrollingList`**（`AirFishLab.ScrollingList`）。两个列表改用 toolkit 的虚拟滚动列表，`UIAnimActionListBank` / `UIAnimActorSkinListBank` 两个组件类被删除，数据组装职责并入各自的宿主脚本。

### 变更

- **动画动作列表**改用 `UiwFocusOrderList<,>`：「焦点条目 = 当前选中动作」的语义保留（滚到哪儿就选中哪儿），焦点缩放与横向偏移由两条 `AnimationCurve` 驱动。滚动本身交还给 `ScrollRect`，因此**除滚轮外也支持拖拽**（原配置为仅滚轮）。
- **皮肤列表**改用 `UiwVirtualOrderList<,>`（选中由格子内按钮驱动，不需要焦点语义）。
- 列表项由 `ListBox` 子类改为普通 `MonoBehaviour`，`UpdateDisplayContent(IListContent)` 拆为 `Bind(content)` / `Clear()`。
- 角色 / 背景资产的加载卸载改用 `ToolkitAssets` 的按地址接口；实例化时直接指定父节点，省去回调内的二次重挂。
- 输入绑定改用 `ToolkitInputBinder`：绑定时输入源（`PlayerInput`）尚未生成也不会丢回调——先挂起、逐帧重试到其出现为止。

### 修复

- **皮肤格子在虚拟化复用下的状态错位**：`AnimActor.OnSkinAddOrRemove` 的订阅现与绑定严格配对（`Bind` 订阅 / `Clear` 退订 / `OnDestroy` 兜底），此前被回收的格子会继续响应事件、按早已不属于自己的皮肤刷新显示；选中提示的写入改为绑定时强制，避免复用后 `_isSelected` 残留导致增量判断误跳过。
- **Demo 资产切断 Fs 引用**：本地化组件 `LocalizeTmpTextEvent` / `LocalizeTmpFontEvent` → toolkit 的 `LocalizedTextEvent` / `LocalizedFontEvent`（字符串表与字体资产表引用完整保留）；场景中的 Fs `PlayerController` → Unity 原生 `PlayerInput`（`defaultActionMap = "UI"`）。
- **动作列表条目全挤在顶部、滚轮完全失效**。三处叠加所致，逐条修掉：
  - **焦点列表缺首尾留白**（根因，修在 toolkit 1.7.1）。Content 高度原本就是 `条目数 × 行高`：Demo 只有 3 个动作 → 180px，比 400px 的视口还矮，`ScrollRect` 判定无内容可滚，于是条目一律堆在视口顶部且滚轮无反应。补上留白后 Content 为 520px，三条各自都能滚到居中的焦点线上。
  - **`ScrollRect` 全域没有 raycast 目标**。原 `CircularScrollingList` 是自己轮询鼠标滚轮的（`controlMode = 2`），不依赖 UI 射线；换成原生 `ScrollRect` 后必须命中一个 `raycastTarget` 才会收到滚轮事件，而重搭出的 Viewport 只有 `RectMask2D`、没有任何 `Graphic`——只有光标恰好压在某个格子上时才滚得动。现于 Viewport 补一张全透明 `Image`（`cullTransparentMesh = false`，否则 alpha 为 0 的图形会被剔除，连带失去射线命中）。
  - **动作名标签被遮罩裁掉**。名称标签自格子中心向右伸到 +150px，而重搭出的 Viewport 只有 100px 宽，`RectMask2D` 把它们齐根切掉。视口加宽到 400×400（关于中心对称，格子与其子物体的相对位置不变）。
  - 顺带：滚轮灵敏度 20 → 60（= 行高，一档一条动作，还原原库的步进手感）；`movementType` 改 `Clamped`，两端不再回弹过冲。皮肤列表的 Viewport 同样缺 raycast 目标，一并补上。
- **滚轮切换焦点条目时的跳变**。原生 `ScrollRect` 直接改写 `content.anchoredPosition`，一档滚轮正好跨一整条，于是整条列表瞬间跳一格、焦点缩放曲线也跟着突变。改由 toolkit 1.7.2 的 `UiwFocusOrderList` 接管滚轮并按缓出曲线逐帧插值，时长由 `Scroll Tween Duration` 配置（默认 0.1 秒，置 0 恢复跳变）。一档的位移距离仍取自 `ScrollRect` 的 `Scroll Sensitivity`。
- **Demo 场景的 UI 事件系统整体失效**（滚轮只是其中一个症状，UI 点击 / 拖拽同样全废）。`EventSystem` 上 `InputSystemUIInputModule` 的十个 `InputActionReference` 是内联序列化在场景里的，全部指向一份 GUID 为 `2bcd2660…`、**已不存在于工程**的 InputActions 资产（Fs 时代遗留，随 `PluginsIgnore` 一同消失），因此 `point` / `scrollWheel` 等无一能解析，EventSystem 产不出任何指针事件。现改为指向工程内的 `Assets/InputSystem_Actions.inputactions`——与场景中 `PlayerInput` 用的是同一份，故 `PlayerInput.uiInputModule` 在运行时的资产覆盖成为空操作，不会再把引用洗成 null。
- **测试用角色 / 背景增加 `AssetReference` 字段**，可直接拖预制体引用加载（引用优先于名称，`#if UNITY_EDITOR && ATK_ADDRESSABLE` 门控）；同时修正 Demo `AnimSimulatorConfig` 中指向 Fs 时代旧路径（`Assets/Plugins/Fs/...`）的角色 / 背景文件夹配置——此前运行 Demo 会抛 `InvalidKeyException`。

### 已知问题

- 动作列表的 `focusOffsetCurve` 目前填的是像素估算值（峰值 30px，由原 `boxPositionCurve` 的系数 0.6 折算）。原库该曲线的 y 是系数而非像素，无精确换算公式，需在编辑器内目视微调。
- 拖拽滚动后不做吸附对齐：松手停在两条之间时，焦点缩放曲线会让上下两条都呈半放大态。滚轮走的是整格步进不受影响。原库有对齐，`UiwFocusOrderList` 明确不接管输入、也不做释放吸附，如需要应在 toolkit 侧另加。

## [1.0.0] - 2026-07-14
### 新增
- **UPM 包支持**：新增 `package.json`（`com.fs.animsimulatorsystem`），插件现可通过 Unity Package Manager 以 UPM 形式安装。
- **示例（Samples）**：Demo 迁移至 `Samples~/Demo`，作为可选导入的示例（配置资产 `AnimSimulatorConfig`、管理器预制体、多语言表与 UI 示例场景），安装后可在 Package Manager 的 Samples 页导入，不再随包强制编译。
- 首个正式版本，功能沿用现有 Anim Simulator System：
  - **动画模拟器核心**：基于 Spine / Live2D 的 2D 动画资源，用光标进行点击 / 拖拽 / 旋转 / 按压 4 种操作驱动动画动作。
  - **等级进度条**：作为动画动作的解锁条件，达到指定等级后自动解锁对应动作。
  - **动作进度条**：作为动画动作的播放条件，达到指定进度值后消耗进度并自动播放对应动作。
  - **自定义换装系统**：支持将 Spine / Live2D 皮肤分组配置（如衣服、裤子、头发、眼睛等），并显示在各自列表中。

### 说明
- **必需依赖 DOTween**：插件 asmdef 硬引用 `Demigiant.DOTween` 程序集，且插件内全部 DOTween 代码由全局 `DOTWEEN` 宏门控。DOTween 以 Asset Store 资源分发（非 UPM 注册表包），无法经 `dependencies` 声明或 `versionDefines` 探测，须手动导入并定义 `DOTWEEN` 宏——否则 Spine 的淡入淡出 / 单次播放完成 / 循环随机间隔 / 延时播放 等功能会静默失效。详见 README 的『依赖』章节。
- 可选集成（Spine / Localization / Input System / Addressables）均由 asmdef 的 `versionDefines` 门控（`HAS_SPINE` / `HAS_LOCALIZATION` / `HAS_INPUT_SYSTEM` / `HAS_ADDRESSABLES`），故 `package.json` 的 `dependencies` 留空，不硬声明这些依赖；Spine 亦不在 UPM 注册表中，需自行安装。其中 `HAS_ADDRESSABLES` 目前未被插件代码使用。
