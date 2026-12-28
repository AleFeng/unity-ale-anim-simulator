using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Ale.Condition;
using Ale.Toolkit.Runtime;

#if ATK_INPUT_SYSTEM
using UnityEngine.InputSystem;
// 输入绑定器所在程序集同样受 ATK_INPUT_SYSTEM 约束，宏关闭时该命名空间不存在，故 using 也须一并门控。
using Ale.Toolkit.Runtime.InputSupport;
#endif
#if ATK_ADDRESSABLE
// 仅供「测试用」字段直接挂载资产引用，非运行期依赖。
using UnityEngine.AddressableAssets;
#endif

namespace Ale.AnimSimulatorSystem
{
    /// <summary>
    /// 动画模拟器管理器
    /// 主流程的执行与子组件的管理
    /// </summary>
    public class AnimSimulatorManager : ToolkitMonoSingleton<AnimSimulatorManager>, IAnimSimConditionSource
    {
        #region 条件系统 接线
        /// <summary>
        /// 条件输入已变化。动作解锁条件依赖的是进度条读数，读数一变就广播一次；随机动作的次数用完时也广播，
        /// 由 <see cref="UIAnimActionList"/> 之类的使用方重新求值。
        ///
        /// <para>取代了旧实现里「条件不满足时登记回调、以 <c>GetHashCode()</c> 为键回查」那套：
        /// 那张表以<b>活着的 UI 组件的哈希</b>作键（不是稳定标识），而且每次检查都会把回调置空再只留最新一个，
        /// 两个列表 UI 同时在用时只有后者收得到通知。</para>
        /// </summary>
        public static event Action OnConditionInputsChanged;

        /// <summary>
        /// 通知「条件的输入变了」：让动作列表、动作进度条重新判定一遍。
        /// <para>进度条读数变化、随机动作的次数用完时，本系统会自己通知；条件若还依赖外部数据（经 <see cref="RegisterConditionService{T}"/>
        /// 注入的姿势、服装标签等），或「新动作」的判定结果变了，由外部在变化后调用。</para>
        /// </summary>
        public static void NotifyConditionInputsChanged() => OnConditionInputsChanged?.Invoke();

        // 外部注入的条件数据源
        private readonly ConditionContext _externalConditionServices = new ConditionContext();

        /// <summary>
        /// 注入一个供条件判定器取用的数据源，例如 <c>IGameplayTagSource</c>。同类型后注册的覆盖先注册的，注册后立即重新判定。
        /// <para>按 <typeparamref name="T"/> 精确登记：判定器按接口取用，请按接口类型注册。</para>
        /// </summary>
        public void RegisterConditionService<T>(T service) where T : class
        {
            _externalConditionServices.RegisterService(service);
            NotifyConditionInputsChanged();
        }

        /// <summary>撤销 <see cref="RegisterConditionService{T}"/> 注入的数据源，并立即重新判定。</summary>
        public void UnregisterConditionService<T>() where T : class
        {
            if (_externalConditionServices.UnregisterService<T>()) NotifyConditionInputsChanged();
        }

        // 判定器通过它取数据：先查外部注入的，再回落到本管理器自己提供的读侧数据
        private sealed class AnimSimConditionContext : IConditionContext
        {
            private readonly AnimSimulatorManager _owner;
            public AnimSimConditionContext(AnimSimulatorManager owner) { _owner = owner; }

            public object Subject => _owner;
            public T GetService<T>() where T : class => _owner._externalConditionServices.GetService<T>() ?? _owner as T;
        }

        private IConditionContext _conditionContext;

        /// <summary>条件判定用的上下文。场景中没有管理器时为 <c>null</c>。</summary>
        public static IConditionContext ConditionContext
        {
            get
            {
                var instance = Instance;
                if (!instance) return null;
                return instance._conditionContext ??= new AnimSimConditionContext(instance);
            }
        }

        /// <summary>
        /// 判断某个动作对玩家来说是不是「新」的，决定列表项上显不显示新动作角标。为 <c>null</c>（默认）时一律不显示。
        /// <para>本系统不记录动作有没有播放过，由外部提供判定。判定结果变化后调用 <see cref="NotifyConditionInputsChanged"/> 刷新角标。</para>
        /// </summary>
        public static Func<AnimActionPlayer, AnimAction, bool> IsAnimActionNew { get; set; }

        /// <summary>取某条等级进度条的当前等级。</summary>
        public bool TryGetLevel(string progressName, out int level)
        {
            level = 0;
            var bar = GetProgressBar<UILevelProgressBar>(progressName);
            if (!bar) return false;

            level = bar.LevelNumber;
            return true;
        }

        /// <summary>取某条进度条的当前进度值。</summary>
        public bool TryGetProgressValue(string progressName, out float value)
        {
            value = 0f;
            if (!_progressBarInstanceDic.TryGetValue(progressName, out var bar) || !bar) return false;

            value = bar.ProgressValueCurrent;
            return true;
        }
        #endregion

        /// <summary>
        /// 初始化。由基类在 Awake 中设置好单例实例、并完成 DontDestroyOnLoad 之后调用。
        /// 重复实例不会走到这里——基类在 Awake 里已把后来者销毁。
        /// </summary>
        protected override void Init()
        {
            if (!animSimulatorConfig)
                AnimSimLog.Warn(this, "AnimSimulatorConfig 未设置，动画模拟器系统 无法正常工作！");

            // 「玩家相机」与「UI Canvas」缺一个，动作列表 UI 的定位就会静默退化成把世界坐标当屏幕像素用，
            // 于是所有提示圈塌到屏幕左下角一小撮里。两者同时也是射线检测与 UI 淡入淡出的前提，故在此一并检查。
            if (!PlayerCamera)
                AnimSimLog.Warn(this, "「玩家相机」未设置，且场景中没有打了 MainCamera 标签的相机：" +
                                      "点击射线检测收不到任何命中，动作列表 UI 也无法换算到正确位置。" +
                                      $"请给本组件的 playerCamera 赋值。GameObject={gameObject.name}");
            if (!uiCanvas)
                AnimSimLog.Warn(this, "「UI Canvas」未设置：动作列表 UI 的世界坐标 → UI 坐标换算会原样返回世界坐标，" +
                                      $"提示圈会全部堆在画布左下角。GameObject={gameObject.name}");

            // 初始化 UI设置
            InitUI();
            // 初始化 进度条管理器
            InitProgressBar();
            // 初始化 角色管理器
            InitActor();
            // 初始化 UI显示配置面板
            InitDisplayConfigPanel();
        }

        private void OnEnable()
        {
            // 订阅输入事件
            OnEnableInput();
            
            // 测试用：直接加载配置好的 角色 与 背景。
            if (autoStartTest && (HasTestActor || HasTestBackground))
            {
                // 开始 动画模拟器（淡入 UI，并把随后加载进来的角色 / 背景纳入淡入淡出的管辖）
                StartAnimSimulator();

                if (HasTestActor) ReloadTestActor();
                if (HasTestBackground) ReloadTestBackground();
            }
        }

        private void OnDisable()
        {
            // 取消输入事件订阅
            OnDisableInput();
            // 之后收不到抬起了，按着的当作在此刻松手
            HandleLeftClick(false);
            _isRightClickDown = false;
        }

        protected override void OnDestroy()
        {
            // 退出时不卸载：Addressables 可能已经关了，资源由引擎一并回收
            if (!IsQuitting) UnloadAll();
            base.OnDestroy();
        }

        #region 基础设置
        [Header("基础设置")]
        [Tooltip("动画模拟器 系统配置")]
        [SerializeField] private AnimSimulatorConfig animSimulatorConfig;
        [Tooltip("玩家相机 组件（若为空则使用 主相机）")]
        [SerializeField] private Camera playerCamera;

        /// <summary>
        /// 实际生效的玩家相机：<see cref="playerCamera"/> 优先，为空时回退 <see cref="Camera.main"/>。
        ///
        /// <para><b>射线检测、动作列表 UI 的定位与旋转操作的角度换算必须共用这一个来源。</b>此前 UI 那侧是由
        /// <c>UIUtility</c> 内部自己去猜 <c>Camera.main</c> 的，两侧一旦取到不同的相机（分屏、
        /// 多相机、或本字段指了另一台），提示圈就会飘到射线打不到的位置——看着能点，点下去没反应。</para>
        /// </summary>
        internal Camera PlayerCamera => playerCamera ? playerCamera : Camera.main;

        private bool _isAnimSimulatorStarted; // 动画模拟器 是否已开始
        private bool _isStopping; // 是否正在结束：从停动作起，到界面淡出完为止
        private bool _isUnloadAfterFade; // 界面淡出后 是否卸载角色与背景

        /// <summary>动画模拟器 是否已开始。结束时触发的动作完成回调里，已经是 <c>false</c>。</summary>
        public bool IsAnimSimulatorStarted => _isAnimSimulatorStarted;
        
        /// <summary>
        /// 开始 动画模拟器。没有开始过、或已经结束时，不响应玩家的点击，进度条也不自动触发动作。
        /// </summary>
        public void StartAnimSimulator()
        {
            if (_isAnimSimulatorStarted) return; // 已经开始则不重复执行
            _isAnimSimulatorStarted = true;
            
            // 淡入 UI
            FadeInUI();
            // 淡入 角色与背景。可能被暂时隐藏，之后继续使用。
            ActorSlot.Fade(true);
            BackgroundSlot.Fade(true);

            // 光标可能本来就停在角色上，不等它移动
            RequestHoverRefresh();
        }
        
        /// <summary>
        /// 结束 动画模拟器。正在播的动作会停掉，触发各自的完成回调。
        /// </summary>
        /// <param name="clearAllData">淡出后是否卸载角色与背景。<c>false</c> 只是暂时隐藏，再次开始时原样出现；
        /// 还在加载的也一样，等再次开始时才出现。已经结束的，再传 <c>true</c> 调用一次即可卸载。</param>
        public void StopAnimSimulator(bool clearAllData = true)
        {
            if (!_isAnimSimulatorStarted)
            {
                // 已经结束则不重复执行，只补上卸载。还在淡出的等它淡完，免得角色突然消失
                if (!clearAllData) return;
                // 画布没了的不等：它随场景销毁时，淡出的完成回调不会来
                if (_isStopping && uiCanvasGroup) _isUnloadAfterFade = true;
                else UnloadAll();
                return;
            }
            _isAnimSimulatorStarted = false;
            _isStopping = true;
            _isUnloadAfterFade = clearAllData;

            // 要赶在界面停用之前：动作的完成回调会让动作列表回到平时的样子
            StopAllOperations();
            // 完成回调里可能又开始了，以它为准
            if (_isAnimSimulatorStarted) return;

            // 淡出 UI
            FadeOutUI(() =>
            {
                _isStopping = false;
                // 清除 所有数据
                if (_isUnloadAfterFade) UnloadAll();
            });
            // 淡出 角色与背景
            ActorSlot.Fade(false);
            BackgroundSlot.Fade(false);
        }

        // 卸载 角色与背景
        private void UnloadAll()
        {
            ActorSlot.Unload();
            BackgroundSlot.Unload();
        }

        /// <summary>
        /// 使用参数 开始 动画模拟器。
        /// </summary>
        /// <param name="param">参数字符串，格式为 "ActorName" 或 "ActorName|SceneName"</param>
        public void StartAnimSimulatorWithParam(string param)
        {
            if (string.IsNullOrEmpty(param))
            {
                AnimSimLog.Warn(this, "param 为空，无法启动动画模拟器。");
                return;
            }
            
            // 解析参数，使用 | 分割
            var parts = param.Split('|');
            var actorName = parts.Length >= 1 ? parts[0].Trim() : null;
            var sceneName = parts.Length >= 2 ? parts[1].Trim() : null;
            
            // 加载 角色
            if (!string.IsNullOrEmpty(actorName))
            {
                ActorSlot.LoadByName(actorName);
            }
            // 加载 场景（背景）
            if (!string.IsNullOrEmpty(sceneName))
            {
                BackgroundSlot.LoadByName(sceneName);
            }
            
            // 开始 动画模拟器
            StartAnimSimulator();
        }

        #region 射线检测
        /// <summary>
        /// 屏幕坐标转世界坐标
        /// </summary>
        /// <param name="screenPos"></param>
        /// <returns></returns>
        private Vector3 ScreenToWorld(Vector2 screenPos)
        {
            Camera cam = PlayerCamera;
            if (cam)
            {
                Vector3 sp = new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z));
                return cam.ScreenToWorldPoint(sp);
            }
            
            return new Vector3(screenPos.x, screenPos.y, 0f);
        }
        
        /// <summary>
        /// 从相机发射射线进行检测
        /// </summary>
        /// <param name="rayScreenPos"></param>
        /// <param name="hitWorldPos"></param>
        /// <returns></returns>
        private Component RaycastFromCamera(Vector2 rayScreenPos, out Vector3 hitWorldPos)
        {
            hitWorldPos = Vector3.zero;
            
            // 获取相机
            Camera cam = PlayerCamera;
            if (!cam) return null;

            // 使用相机的像素矩形将屏幕坐标映射到相机视口（支持 RenderTexture / 局部显示）
            Rect camRect = cam.pixelRect;
            Ray ray;
            if (camRect.width > 0f && camRect.height > 0f)
            {
                Vector2 vp = new Vector2((rayScreenPos.x - camRect.x) / camRect.width, (rayScreenPos.y - camRect.y) / camRect.height);
                // 若点击位置不在该相机视口内，则不命中
                if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) return null;
                ray = cam.ViewportPointToRay(new Vector3(vp.x, vp.y, 0f));
            }
            else
            {
                // fallback：直接用屏幕坐标转射线
                ray = cam.ScreenPointToRay(rayScreenPos);
            }
            
            // 正等玩家挑动作的优先：它就挪在光标底下，前面可能还挡着别的播放器
            if (_animActionPlayerHover && _animActionPlayerHover.IsSelecting &&
                _animActionPlayerHover.TryGetComponent(out Collider selecting) &&
                selecting.Raycast(ray, out RaycastHit hitSelecting, Mathf.Infinity))
            {
                hitWorldPos = hitSelecting.point;
                return selecting;
            }

            // 检测 2D 碰撞体（使用射线与 2D 碰撞体相交）
            RaycastHit2D hit2D = Physics2D.GetRayIntersection(ray, Mathf.Infinity);
            if (hit2D.collider)
            {
                hitWorldPos = hit2D.point;
                return hit2D.collider;
            }
            
            // 检测 3D 碰撞体
            if (Physics.Raycast(ray, out RaycastHit hit3D, Mathf.Infinity))
            {
                // 隐藏着的角色碰撞体还在，不能挡住后面看得见的
                if (IsHidingPlayer(hit3D.collider) && TryGetPlayerBehindHiding(ray, out RaycastHit hitBehind)) hit3D = hitBehind;
                hitWorldPos = hit3D.point;
                return hit3D.collider;
            }

            return null;
        }

        private static bool IsHidingPlayer(Collider hit)
            => hit.TryGetComponent(out AnimActionPlayer animActionPlayer) && animActionPlayer.IsActorHiding;

        // 跳过隐藏着的播放器（同一个角色常有几个部位叠着），取最近的一个。它不是播放器的不算，照样挡住更后面的
        private static bool TryGetPlayerBehindHiding(Ray ray, out RaycastHit hitNearest)
        {
            hitNearest = default;
            foreach (var hit in Physics.RaycastAll(ray, Mathf.Infinity)) // 不按远近排
                if (!IsHidingPlayer(hit.collider) && (!hitNearest.collider || hit.distance < hitNearest.distance)) hitNearest = hit;
            return hitNearest.collider && hitNearest.collider.TryGetComponent(out AnimActionPlayer _);
        }
        #endregion
        #endregion

        #region UI设置
        [Header("UI设置")]
        [Tooltip("UI Canvas 组件")]
        [SerializeField] private Canvas uiCanvas;
        [Tooltip("UI CanvasGroup 组件（用于控制 UI淡入淡出）")]
        [SerializeField] private CanvasGroup uiCanvasGroup;

        // 当前是否正在淡入UI。用于控制在拖拽过程中 不切换动画动作播放器时，保持UI状态不变。
        private bool _isUiFadeIn;

        // UI 淡入淡出时长（秒）
        private const float UiFadeDuration = 0.5f;
        
        /// <summary>
        /// 初始化 UI设置
        /// </summary>
        private void InitUI()
        {
            // 先读回玩家的显示配置：下面的淡入淡出会拿 UiDisplayAlpha 当目标值。
            LoadUiDisplayConfig();

            // 初始化 UI设置
            // UI画布 初始化非激活。等待其他系统 调用打开。
            if (uiCanvasGroup)
                uiCanvasGroup.alpha = 0f;
            if (uiCanvas)
                uiCanvas.gameObject.SetActive(false);
            _isUiFadeIn = false;
        }
        
        /// <summary>
        /// 淡入 UI
        /// </summary>
        private void FadeInUI()
        {
            if (_isUiFadeIn) return; // 已经是淡入状态则不重复执行
            _isUiFadeIn = true;

            // 激活 UI。**激活态归系统级独占**：用户级的显示开关只改 alpha 与射线拦截，从不碰它
            // （理由见 ApplyUiDisplay）。所以这里无条件激活——玩家把 UI 关着时，
            // 下面那句会把 alpha 定到 0，物体活着但看不见也点不着。
            if (uiCanvas)
                uiCanvas.gameObject.SetActive(true);

            // 打断在途的淡出：否则那条淡出的完成回调会在稍后触发，把刚激活的 UI 又关掉。
            if (uiCanvasGroup)
                ToolkitTween.Kill(uiCanvasGroup);

            // 淡入的目标值由用户级配置决定：开着就淡到玩家设定的透明度（不是写死的 1，
            // 否则透明度滑条每次淡入都被抹回不透明），关着就淡到 0。
            ApplyUiDisplay(UiFadeDuration);
        }
        
        /// <summary>
        /// 淡出 UI
        /// </summary>
        /// <param name="onComplete"></param>
        private void FadeOutUI(Action onComplete = null)
        {
            if (_isUiFadeIn == false) return; // 已经是淡出状态则不重复执行
            _isUiFadeIn = false;
            
            // 淡出 UI
            if (uiCanvasGroup)
            {
                // 打断在途的淡入，避免两条补间同帧互相争写 alpha。
                ToolkitTween.Kill(uiCanvasGroup);
                // 淡出途中按钮还看得见，先让它们点不着。淡入时 ApplyUiDisplay 会恢复
                uiCanvasGroup.blocksRaycasts = false;
                // 淡出动画
                ToolkitTween.FadeCanvasGroup(uiCanvasGroup, 0f, UiFadeDuration, onComplete: () =>
                {
                    // 非激活 UI
                    if (uiCanvas) uiCanvas.gameObject.SetActive(false);
                    // 完成回调
                    onComplete?.Invoke();
                });
            }
            else
            {
                if (uiCanvas) uiCanvas.gameObject.SetActive(false);
                onComplete?.Invoke();
            }
        }
        #endregion

        #region UI显示配置
        /// <summary>
        /// UI 显示配置已变化（显示开关 / 透明度）。
        ///
        /// <para><b>为什么是广播而不是由管理器遍历下发</b>：动作列表 UI 的实例分两处存放——在用的在
        /// <c>_animActionPlayerToUIListDic</c> 里，回收的躺在 <c>_animActionListInstanceListFree</c> 里。
        /// 遍历字典会漏掉池中实例，等它被 <see cref="RegisterAnimActionPlayer"/> 复用出来，就是一个
        /// 带着旧设置的僵尸；要遍历就得同时扫两个集合、再在复用处补一次，三处都不能漏。
        /// 池中实例是 enabled 的，广播能覆盖到，只需订阅方在 <c>OnEnable</c> 自己拉一次即可。</para>
        ///
        /// <para>与 <see cref="OnConditionInputsChanged"/> 同形。</para>
        /// </summary>
        public static event Action OnUiDisplayConfigChanged;

        // PlayerPrefs 键。本包此前零持久化，这套是新建的；统一带前缀，免得与宿主工程自己的设置撞名。
        private const string PrefKeyUiOn = "AnimSim.Display.Ui.On";
        private const string PrefKeyUiAlpha = "AnimSim.Display.Ui.Alpha";
        private const string PrefKeyClickTipOn = "AnimSim.Display.ClickTip.On";
        private const string PrefKeyClickTipAlpha = "AnimSim.Display.ClickTip.Alpha";
        private const string PrefKeyOperationTipOn = "AnimSim.Display.OperationTip.On";
        private const string PrefKeyOperationTipAlpha = "AnimSim.Display.OperationTip.Alpha";

        // 「UI」显示开关翻转时的过渡时长（秒）。比系统级的 UiFadeDuration 短——
        // 那是场景级的进出场，这里只是玩家随手拨一下开关，半秒会显得迟钝。
        private const float UiDisplayToggleDuration = 0.2f;

        // 缺 CanvasGroup 的一次性告警旗标
        private bool _uiCanvasGroupMissingWarned;

        /// <summary>
        /// 「UI」这一条透明度的<b>下限</b>。
        ///
        /// <para><b>不能允许调到 0。</b>那样根 Canvas 还激活着（<see cref="UiDisplayOn"/> 仍为真），
        /// 而「点击任意处恢复」只认<b>用户级关闭</b>——那条退路根本不会触发；与此同时配置面板自己
        /// 也一起看不见了，玩家只能凭记忆盲点右下角那个按钮才有救。留一成的底，界面始终隐约可见。</para>
        ///
        /// <para>只有「UI」这一条需要下限：操作点与操作提示调到全透明时，配置面板仍然看得见，随时能调回来。</para>
        /// </summary>
        public const float UiDisplayAlphaMin = 0.1f;

        /// <summary>根 Canvas 是否显示（玩家设置）。与系统级的淡入淡出正交，两者皆真才可见。</summary>
        public bool UiDisplayOn { get; private set; } = true;
        /// <summary>根 Canvas 的透明度（玩家设置）。同时是淡入动画的目标值。</summary>
        public float UiDisplayAlpha { get; private set; } = 1f;
        /// <summary>操作点（点击提示圈）在空闲态是否显示。关闭时悬停放大的表现不变。</summary>
        public bool ClickTipDisplayOn { get; private set; } = true;
        /// <summary>操作点的透明度。</summary>
        public float ClickTipDisplayAlpha { get; private set; } = 1f;
        /// <summary>操作提示（按下时的手指提示）是否显示并播放。</summary>
        public bool OperationTipDisplayOn { get; private set; } = true;
        /// <summary>操作提示的透明度。</summary>
        public float OperationTipDisplayAlpha { get; private set; } = 1f;

        /// <summary>
        /// UI 正在独占输入：为真时左键不再派发给角色。
        ///
        /// <para>按钮、滑条这类能操作的 UGUI 元素不用管它，点在上面本来就不会派发给角色。
        /// 要在整个面板打开期间都不响应角色、或界面不是用 UGUI 做的，才需要置位。配置面板展开时会置位它。</para>
        /// </summary>
        public bool IsUiCapturingInput { get; set; }

        /// <summary>从 PlayerPrefs 读回显示配置。缺键时回落到默认值（全开、全不透明）。</summary>
        private void LoadUiDisplayConfig()
        {
            UiDisplayOn = PlayerPrefs.GetInt(PrefKeyUiOn, 1) != 0;
            // 钳到下限：历史存档或手改过的键可能低于它。
            UiDisplayAlpha = Mathf.Clamp(PlayerPrefs.GetFloat(PrefKeyUiAlpha, 1f), UiDisplayAlphaMin, 1f);
            ClickTipDisplayOn = PlayerPrefs.GetInt(PrefKeyClickTipOn, 1) != 0;
            ClickTipDisplayAlpha = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKeyClickTipAlpha, 1f));
            OperationTipDisplayOn = PlayerPrefs.GetInt(PrefKeyOperationTipOn, 1) != 0;
            OperationTipDisplayAlpha = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKeyOperationTipAlpha, 1f));
        }

        /// <summary>
        /// 设置「UI」的显示配置：直接控制根 Canvas。
        /// </summary>
        /// <param name="isOn">是否显示。关闭后点击屏幕任意处即可恢复（见 <c>HandleLeftClick</c>）。</param>
        /// <param name="alpha">透明度。会被钳到 <see cref="UiDisplayAlphaMin"/> 以上，同时成为下一次淡入的目标值。</param>
        public void SetUiDisplay(bool isOn, float alpha)
        {
            // 下限是硬保证：面板那侧的滑条最小值只是让手感一致，配错了也不能真把界面调没。
            alpha = Mathf.Clamp(alpha, UiDisplayAlphaMin, 1f);
            // 开关刚翻转时走一小段补间，只拖动滑条时瞬置——否则拖动的每一帧都会起一条新补间。
            bool isSwitchChanged = UiDisplayOn != isOn;

            UiDisplayOn = isOn;
            UiDisplayAlpha = alpha;
            PlayerPrefs.SetInt(PrefKeyUiOn, isOn ? 1 : 0);
            PlayerPrefs.SetFloat(PrefKeyUiAlpha, alpha);

            ApplyUiDisplay(isSwitchChanged ? UiDisplayToggleDuration : 0f);
            RaiseUiDisplayConfigChanged();
        }

        /// <summary>设置「操作点」（所有动作列表 UI 的点击提示圈）的显示配置。</summary>
        /// <param name="isOn">空闲态是否显示。关闭时空闲缩至消失，悬停放大与快速旋转不受影响。</param>
        /// <param name="alpha">透明度。</param>
        public void SetClickTipDisplay(bool isOn, float alpha)
        {
            ClickTipDisplayOn = isOn;
            ClickTipDisplayAlpha = Mathf.Clamp01(alpha);
            PlayerPrefs.SetInt(PrefKeyClickTipOn, isOn ? 1 : 0);
            PlayerPrefs.SetFloat(PrefKeyClickTipAlpha, ClickTipDisplayAlpha);

            RaiseUiDisplayConfigChanged();
        }

        /// <summary>设置「操作提示」（所有动作列表 UI 的手指提示动画）的显示配置。</summary>
        /// <param name="isOn">是否显示并播放。关闭后按下动作不再播提示。</param>
        /// <param name="alpha">透明度。</param>
        public void SetOperationTipDisplay(bool isOn, float alpha)
        {
            OperationTipDisplayOn = isOn;
            OperationTipDisplayAlpha = Mathf.Clamp01(alpha);
            PlayerPrefs.SetInt(PrefKeyOperationTipOn, isOn ? 1 : 0);
            PlayerPrefs.SetFloat(PrefKeyOperationTipAlpha, OperationTipDisplayAlpha);

            RaiseUiDisplayConfigChanged();
        }

        /// <summary>
        /// 把「UI」这一条的配置落到根 Canvas 上。
        ///
        /// <para>系统级可见性（<c>_isUiFadeIn</c>，由 <see cref="StartAnimSimulator"/> /
        /// <see cref="StopAnimSimulator"/> 控制）与用户级可见性（<see cref="UiDisplayOn"/>）正交：
        /// 系统级关着时这里什么都不做，等 <see cref="FadeInUI"/> 来接手。</para>
        /// </summary>
        /// <param name="duration">变化时长（秒）。0 为瞬置——拖动透明度滑条时用它，免得每帧起一条补间。</param>
        private void ApplyUiDisplay(float duration)
        {
            if (!uiCanvas || !_isUiFadeIn) return;

            if (!uiCanvasGroup)
            {
                // 没有 CanvasGroup 就只剩「停用物体」这一条路，而那会连带停掉 Canvas 内所有组件的
                // Update 与协程、并走一遍 OnDisable/OnEnable。告警一次，提示补一个 CanvasGroup。
                if (!_uiCanvasGroupMissingWarned)
                {
                    _uiCanvasGroupMissingWarned = true;
                    AnimSimLog.Warn(this, "「UI CanvasGroup」未设置：「UI」显示开关只能退化为停用 / 启用 Canvas 物体，" +
                                          "这会连带停掉 Canvas 内所有组件的 Update 与协程。" +
                                          $"请给根 Canvas 加一个 CanvasGroup 并接到本组件的 uiCanvasGroup 上。" +
                                          $"GameObject={gameObject.name}");
                }
                uiCanvas.gameObject.SetActive(UiDisplayOn);
                return;
            }

            // **不动激活态**：停用 Canvas 物体会把它下面所有组件的 Update 与协程一并停掉，
            // 还会走一遍 OnDisable/OnEnable，某些组件的状态会因此错乱。改为 alpha 归零 +
            // 停止拦截射线——同样达到「看不见且点不着」，而组件照常运转。
            // 激活态只由系统级的 FadeInUI / FadeOutUI 负责。
            float targetAlpha = UiDisplayOn ? UiDisplayAlpha : 0f;
            ToolkitTween.Kill(uiCanvasGroup);
            // duration <= 0 时 ToolkitTween 会瞬置并直接完成，不进补间队列，故此处无需分支。
            ToolkitTween.FadeCanvasGroup(uiCanvasGroup, targetAlpha, duration);

            // alpha 为 0 的图形在 uGUI 里**仍然会拦截点击**，必须一并关掉射线拦截。
            uiCanvasGroup.blocksRaycasts = UiDisplayOn;
        }

        /// <summary>触发显示配置变化广播。</summary>
        private static void RaiseUiDisplayConfigChanged()
        {
            var handler = OnUiDisplayConfigChanged;
            if (handler != null) handler.Invoke();
        }
        #endregion

        #region UI显示配置面板 管理
        [Header("UI显示配置面板")]
        [Tooltip("UI显示配置面板 根节点：面板实例会实例化到这个节点下。")]
        [SerializeField] private RectTransform uiDisplayConfigRoot;

        // UI显示配置面板 实例
        private UIDisplayConfigPanel _uiDisplayConfigPanelInstance;

        /// <summary>
        /// 初始化 UI显示配置面板。形状与 <see cref="InitActorSkin"/> / <see cref="InitProgressBar"/> 一致：
        /// 销毁旧实例 → 缺配置则告警 → 实例化到专属根节点下。
        /// </summary>
        private void InitDisplayConfigPanel()
        {
            // 销毁 旧的实例
            if (_uiDisplayConfigPanelInstance)
            {
                Destroy(_uiDisplayConfigPanelInstance.gameObject);
                _uiDisplayConfigPanelInstance = null;
            }

            // 没配预制体就是不需要这个面板，静默跳过——它是可选功能，不该为此刷告警。
            if (!animSimulatorConfig || !animSimulatorConfig.uiDisplayConfigPanelPrefab) return;

            if (!uiDisplayConfigRoot)
            {
                AnimSimLog.Warn(this, "「UI显示配置面板 根节点」未设置，但配置里指定了面板预制体：" +
                                      $"面板不会被创建。GameObject={gameObject.name}");
                return;
            }

            _uiDisplayConfigPanelInstance =
                Instantiate(animSimulatorConfig.uiDisplayConfigPanelPrefab, uiDisplayConfigRoot);
        }

        /// <summary>
        /// 把一次左键按下转给配置面板：落在面板之外就收起配置列表。
        /// </summary>
        /// <returns>列表是否因此被收起。为 <c>true</c> 时这次点击已被消费。</returns>
        private bool TryCollapseDisplayConfigPanelByClick()
        {
            return _uiDisplayConfigPanelInstance &&
                   _uiDisplayConfigPanelInstance.TryCollapseByOutsideClick(_cursorScreenPos);
        }
        #endregion

        #region 操作输入
        [Header("操作输入")]
        [Tooltip("输入动作映射名称")]
        [SerializeField] private string inputActionMapName = "UI";
        [Tooltip("光标移动动作名称")]
        [SerializeField] private string inputActionPointName = "Point";
        [Tooltip("光标左键点击动作名称")]
        [SerializeField] private string inputActionLeftClickName = "Click";
        [Tooltip("光标右键点击动作名称")]
        [SerializeField] private string inputActionRightClickName = "RightClick";
        
        #region 操作事件注册
        /// <summary>
        /// 启用输入事件订阅
        /// </summary>
        private void OnEnableInput()
        {
#if ATK_INPUT_SYSTEM
            // 订阅 Input System 事件。
            // 绑定器允许此刻输入源（PlayerInput）尚未生成——它会把绑定挂起并逐帧重试，不会丢回调，
            // 因此这里无需自行判断输入是否就绪。
            // 光标移动
            ToolkitInputBinder.Bind
            (
                inputActionMapName,
                inputActionPointName,
                OnPointMove
            );
            // 光标左键点击
            ToolkitInputBinder.Bind
            (
                inputActionMapName,
                inputActionLeftClickName,
                OnLeftClick
            );
            // 光标右键点击
            ToolkitInputBinder.Bind
            (
                inputActionMapName,
                inputActionRightClickName,
                OnRightClick
            );
#endif
        }
        
        /// <summary>
        /// 禁用输入事件订阅
        /// </summary>
        private void OnDisableInput()
        {
#if ATK_INPUT_SYSTEM
            // 取消订阅 Input System 事件。绑定已生效则退订，仍在挂起则从待生效队列移除，两种情况都能正确撤销。
            // 光标移动
            ToolkitInputBinder.Unbind
            (
                inputActionMapName,
                inputActionPointName,
                OnPointMove
            );
            // 光标左键点击
            ToolkitInputBinder.Unbind
            (
                inputActionMapName,
                inputActionLeftClickName,
                OnLeftClick
            );
            // 光标右键点击
            ToolkitInputBinder.Unbind
            (
                inputActionMapName,
                inputActionRightClickName,
                OnRightClick
            );
#endif
        }
        #endregion

        #region 操作事件处理
        private bool _isDragging; // 是否正在拖拽中
        private bool _isLeftClickHeld; // 输入那边 左键是否按着。没开始时也照记，与下面那个不同
        private bool _isLeftClickDown; // 是否 左键按下
        private bool _isRightClickDown; // 是否 右键按下
        private bool _isPressOnUi; // 这一次左键 是否按在界面上
        private bool _isHoverBlockedByUi; // 上次刷新悬停时，光标下的模块 是否被界面盖住
        private int _hoverRefreshFrame; // 到了这一帧就重新判断一次悬停，不等光标移动。0 为不用判断
        // 实例化的下一帧骨架才开始动，跟随骨骼的播放器要到那一帧的 LateUpdate 才就位，所以再等一帧
        private const int HoverRefreshDelay = 2;
        private GameObject _selectUi; // 让玩家挑动作时，光标下的界面元素：多半就是打开列表的那个按钮
        private readonly List<RaycastResult> _uiRaycastResults = new List<RaycastResult>();

        /// <summary>右键当前是否处于按下状态。本系统自身不消费右键，此状态供上层业务取用。</summary>
        public bool IsRightClickDown => _isRightClickDown;
        private Vector2 _cursorScreenPos; // 光标屏幕坐标
        private Vector2 _cursorScreenPosLast; // 上一次光标的屏幕坐标（用于计算增量移动）
        private Vector3 _cursorWorldPos; // 光标世界坐标
        private Vector3 _cursorWorldPosLast; // 上一次光标的世界坐标（用于计算增量移动）
        
        // 当前光标悬停的 AnimActionPlayer组件
        private AnimActionPlayer _animActionPlayerHover;
        // 当前正在播放的 AnimActionPlayer组件 列表
        private readonly List<AnimActionPlayer> _animActionPlayerPlayingList = new List<AnimActionPlayer>();

        // 「开始」事件里换播了另一条的播放器。那一条做完不会通知这里，所以不进上表；
        // 但玩家还按着，拖动与松手照样要送到
        private AnimActionPlayer _animActionPlayerReplaced;

        // 遍历上表时的快照。分发给播放器的输入回调可能同步走完一个动作，其完成回调会把该播放器
        // 从上表里移除——直接在上表上 foreach 会撞 InvalidOperationException。提为字段免得每次都新分配。
        private readonly List<AnimActionPlayer> _animActionPlayerPlayingSnapshot = new List<AnimActionPlayer>();

        /// <summary>取玩家正在操作的播放器的一份快照，供遍历中可能改动「正在播放」列表的场合使用。</summary>
        private List<AnimActionPlayer> SnapshotPlayingList()
        {
            _animActionPlayerPlayingSnapshot.Clear();
            _animActionPlayerPlayingSnapshot.AddRange(_animActionPlayerPlayingList);
            _animActionPlayerPlayingSnapshot.Add(_animActionPlayerReplaced);
            return _animActionPlayerPlayingSnapshot;
        }
        
#if ATK_INPUT_SYSTEM
        // 只取值转交，处理都在宏外：两种宏配置都编得过，测试也能直接驱动
        private void OnPointMove(InputAction.CallbackContext ctx) => HandlePointMove(ctx.ReadValue<Vector2>());
        private void OnLeftClick(InputAction.CallbackContext ctx) => HandleLeftClick(Mathf.Approximately(ctx.ReadValue<float>(), 1));

        /// <summary>
        /// 光标右键按下
        /// </summary>
        /// <param name="ctx"></param>
        private void OnRightClick(InputAction.CallbackContext ctx)
        {
            // 判断左键按下还是抬起
            bool isDown = Mathf.Approximately(ctx.ReadValue<float>(), 1);
            
            // 右键目前只维护按下状态：AnimActionPlayer 那两个接收方法的方法体是空的，已一并删除。
            // 之后要接右键行为时，在这里补上分发即可。
            if (isDown && _isRightClickDown == false)
                _isRightClickDown = true;
            else if (isDown == false && _isRightClickDown)
                _isRightClickDown = false;
        }
#endif

        /// <summary>
        /// 光标移动处理
        /// 现在会从相机发射射线检测碰撞体，并尝试获取碰撞体上的 AnimActionPlayer 组件。
        /// 当检测到的 AnimActionPlayer 变化时，会调用 OnAnimActionPlayerChange(newPlayer)。
        /// </summary>
        /// <param name="screenPos">光标的屏幕坐标</param>
        internal void HandlePointMove(Vector2 screenPos)
        {
            // 光标的屏幕坐标 更新
            _cursorScreenPos = screenPos;
            if (!_isAnimSimulatorStarted) return;
            // 更新 光标悬停的模块
            RefreshHover();
            
            // 处理拖拽移动
            if (_isLeftClickDown)
            {
                // 计算增量移动向量
                Vector2 cursorDeltaDirSs = _cursorScreenPos - _cursorScreenPosLast;
                Vector3 cursorDeltaDirWs = _cursorWorldPos - _cursorWorldPosLast;
                // 处理拖拽移动
                if (cursorDeltaDirSs.sqrMagnitude > Mathf.Epsilon || cursorDeltaDirWs.sqrMagnitude > Mathf.Epsilon)
                {
                    // 播放中的模块 处理拖拽移动。按在界面上的不派发：还在收尾的拖拽动作会跟着滑条一起动。
                    if (_isDragging && !_isPressOnUi && !IsUiCapturingInput)
                    {
                        foreach (var animActionPlayer in SnapshotPlayingList())
                        {
                            if (!animActionPlayer) continue;
                            // 通知模块拖拽移动。世界空间
                            // （屏幕空间那一路的接收方法体是空的，已随之删除）
                            animActionPlayer.OnDragMoveWS(_cursorWorldPos, cursorDeltaDirWs);
                        }
                    }
                    _cursorScreenPosLast = _cursorScreenPos; // 更新上次 屏幕位置
                    _cursorWorldPosLast = _cursorWorldPos; // 更新上次 世界位置
                }
            }
        }

        /// <summary>光标没动，点中的播放器却可能变了：过两帧重新判断一次悬停。</summary>
        internal void RequestHoverRefresh() => _hoverRefreshFrame = Time.frameCount + HoverRefreshDelay;

        // 刚开始、有播放器刚登记或注销、或角色刚隐藏或恢复：等它随骨骼摆到位，再判断一次
        private void RefreshHoverIfPending()
        {
            if (!_isAnimSimulatorStarted || _hoverRefreshFrame == 0 || Time.frameCount < _hoverRefreshFrame) return;
            _hoverRefreshFrame = 0;
            // 播放器随角色动画挪开一点的，光标下没有别的就仍算停在它上面；正等玩家挑动作的，换都不换
            if (!_animActionPlayerHover || !_animActionPlayerHover.IsSelecting) RefreshHoverInPlace(isKeepOnMiss: true);
        }

        // 光标没动，重新判断悬停
        private void RefreshHoverInPlace(bool isKeepOnMiss)
        {
            if (_cursorScreenPos == Vector2.zero) return; // 还没收到过光标位置
            // 碰撞体默认要等下一次物理更新才跟上
            Physics.SyncTransforms();
            Physics2D.SyncTransforms();
            RefreshHover(isKeepOnMiss);
        }

        /// <summary>
        /// 按光标当前的屏幕坐标，更新光标的世界坐标与悬停的 AnimActionPlayer。
        /// </summary>
        /// <param name="isKeepOnMiss">光标下没有播放器时，是否保留原来悬停的</param>
        private void RefreshHover(bool isKeepOnMiss = false)
        {
            // 射线检测 碰撞体
            var hit = RaycastFromCamera(_cursorScreenPos, out Vector3 hitWorldPos);
            // 命中，使用射线的命中点世界位置 作为 光标世界位置
            _cursorWorldPos = hit ? hitWorldPos :
                // 未命中，使用屏幕坐标转换的世界位置 作为 光标世界位置
                ScreenToWorld(_cursorScreenPos);

            // 从命中的对象上获取 AnimActionPlayer组件
            AnimActionPlayer animActionPlayerFound = null;
            if (hit)
                // 获取 AnimActionPlayer组件
                animActionPlayerFound = hit.GetComponent<AnimActionPlayer>();
            // 只停用了组件的，碰撞体还在，不算悬停在它上面：否则再启用时悬停没变，列表就不会重新展开
            if (animActionPlayerFound && !animActionPlayerFound.isActiveAndEnabled) animActionPlayerFound = null;
            // 上面盖着能操作的界面，当作没有悬停在它上面
            _isHoverBlockedByUi = animActionPlayerFound && IsCursorOnUi(animActionPlayerFound);
            if (_isHoverBlockedByUi) animActionPlayerFound = null;
            // 替换 当前悬停的 AnimActionPlayer组件。为null时则替换为空。
            if (animActionPlayerFound || !isKeepOnMiss || _isHoverBlockedByUi) ReplaceAnimActionPlayer(animActionPlayerFound);
        }

        /// <summary>
        /// 光标下最上层的界面元素能不能操作：它或它的父级响应点击、按下或拖拽。
        /// 只是一张图片的不算；动作列表也不算，它本来就盖在角色的热点上。
        /// 正等玩家挑动作时，打开列表的那个按钮也不算：播放器就挪在它底下，光标还没离开它，原地再点一下就是挑。
        /// </summary>
        /// <param name="animActionPlayer">光标下的播放器，没有则为 null</param>
        private bool IsCursorOnUi(AnimActionPlayer animActionPlayer)
        {
            var uiCursor = GetCursorUi();
            return uiCursor && !(uiCursor == _selectUi && animActionPlayer && animActionPlayer.IsSelecting);
        }

        // 光标下最上层、能操作的界面元素。没有则为 null
        private GameObject GetCursorUi()
        {
            var eventSystem = EventSystem.current;
            if (!eventSystem) return null;

            eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = _cursorScreenPos }, _uiRaycastResults);
            // 相机上挂着物理射线检测器时，最上层可能就是角色自己
            if (_uiRaycastResults.Count == 0 || !(_uiRaycastResults[0].module is GraphicRaycaster)) return null;

            var uiTop = _uiRaycastResults[0].gameObject;
            if (uiTop.GetComponentInParent<UIAnimActionList>()) return null;
            var uiHandler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(uiTop);
            if (!uiHandler) uiHandler = ExecuteEvents.GetEventHandler<IPointerDownHandler>(uiTop);
            return uiHandler ? uiHandler : ExecuteEvents.GetEventHandler<IDragHandler>(uiTop);
        }
        
        /// <summary>
        /// 光标左键点击处理
        /// </summary>
        /// <param name="isDown">按下还是抬起</param>
        internal void HandleLeftClick(bool isDown)
        {
            // Button 与 Value 类型的输入动作，按一下会连着来两次「按下」，只认第一次。
            // 不能看 _isLeftClickDown：第一次触发的外部事件里可能结束又重新开始过，它已经复位了
            if (_isLeftClickHeld == isDown) return;
            _isLeftClickHeld = isDown;
            if (!_isAnimSimulatorStarted) return;

            if (isDown && _isLeftClickDown == false)
            {
                // 左键按下
                _isLeftClickDown = true;
                // 光标没动，界面也可能刚弹出或刚收起，角色也可能刚出现，悬停的结果就过时了
                _isPressOnUi = IsCursorOnUi(_animActionPlayerHover);
                bool isUiChanged = _isPressOnUi != _isHoverBlockedByUi;
                // 播放器随角色动画挪开一点的，光标下没有别的播放器就仍算点中它；正等玩家挑动作的，换都不换
                if (isUiChanged || !_animActionPlayerHover || !_animActionPlayerHover.IsSelecting)
                    RefreshHoverInPlace(isKeepOnMiss: !isUiChanged);
                _cursorScreenPosLast = _cursorScreenPos; // 记录 起始屏幕位置
                _cursorWorldPosLast = _cursorWorldPos; // 记录 起始世界位置
                
                // 开始拖拽
                _isDragging = true;

                // 玩家自己把 UI 关掉之后，这一次点击只用来把 UI 唤回来，**不派发给角色**——
                // 否则「想清屏看看画面」的那一下会顺手触发一个动作。
                //
                // 只认用户级关闭（UiDisplayOn）：StopAnimSimulator() 关掉的 UI 是系统级的，
                // 不该被随便一次点击唤回来。
                if (!UiDisplayOn)
                {
                    SetUiDisplay(true, UiDisplayAlpha);
                    return;
                }

                // 配置列表展开时，点在面板之外就把它收起，并把这一次点击**消费掉**——
                // 「点空白处关掉浮层」的那一下不该顺带触发一个动作。
                //
                // 必须排在下面那道守卫之前：列表展开期间 IsUiCapturingInput 恒为真，
                // 放在它后面就永远轮不到这里。
                if (TryCollapseDisplayConfigPanelByClick()) return;

                // 按在界面上，或配置面板展开、外部要求挂起角色交互（见 IsUiCapturingInput）时，不派发给角色
                if (_isPressOnUi || IsUiCapturingInput) return;

                // 通知模块开始拖拽
                if (_animActionPlayerHover)
                {
                    var playerClicked = _animActionPlayerHover;
                    bool isCompleted = false; // 完成回调是否已经来过
                    // 通知模块开始拖拽
                    var actionPrev = playerClicked.AnimActionCurrent;
                    bool isPlaySuccess;
                    try
                    {
                        isPlaySuccess = playerClicked.OnLeftClickDown
                        (
                            _cursorWorldPos, 
                            (animActionPlayer) =>
                            {
                                // 动作完成后的回调
                                isCompleted = true;
                                // 清除 当前正在播放的模块
                                if (_animActionPlayerPlayingList.Contains(animActionPlayer))
                                    _animActionPlayerPlayingList.Remove(animActionPlayer);
                                // 淡入 动画动作列表。
                                FadeAnimActionList(animActionPlayer, true);
                                // 仍然是当前悬停的模块时，打开列表
                                if (_animActionPlayerHover == animActionPlayer)
                                    OpenCloseAnimActionList(_animActionPlayerHover, true);
                            }
                        );
                    }
                    catch
                    {
                        // 起播的外部回调里抛了异常，动作可能已经播起来了：照样记下，否则松手时没人通知它。
                        // 不进「正在播放」列表：播的可能已经换了一条，做完不会通知这里，就摘不掉了
                        if (playerClicked && playerClicked.AnimActionCurrent != null && playerClicked.AnimActionCurrent != actionPrev)
                        {
                            _animActionPlayerReplaced = playerClicked;
                            ReleaseIfMissed();
                        }
                        throw;
                    }
                    
                    // 若动作播放成功，且还在播：起播触发的外部事件里可能已经停掉它，或结束了模拟器
                    bool isStillPlaying = isPlaySuccess && playerClicked && playerClicked.AnimActionCurrent != null;
                    if (isStillPlaying && isCompleted)
                    {
                        // 停掉之后又换播了另一条。不淡出列表：那一条做完不会通知这里，淡出了就回不来
                        _animActionPlayerReplaced = playerClicked;
                        ReleaseIfMissed();
                    }
                    else if (isStillPlaying)
                    {
                        // 记录 当前正在播放的模块
                        if (_animActionPlayerPlayingList.Contains(playerClicked) == false)
                            _animActionPlayerPlayingList.Add(playerClicked);
                        // 按操作类型 播一次操作提示。必须在淡出之前取——
                        // 提示读的是本次真正播放的那一条（Random 类型是当场随机抽的，不等于列表选中项）。
                        PlayOperationTip(playerClicked, playerClicked.AnimActionCurrent);
                        // 淡出 动画动作列表。「开始」的回调里又让玩家挑的，列表得留着
                        if (!playerClicked.IsSelecting) FadeAnimActionList(playerClicked, false);
                        ReleaseIfMissed();
                    }

                    // 起播的外部事件里停用过管理器、或结束又开始过的，已经算松手了。那时这个动作还没记下来，收不到，补给它
                    void ReleaseIfMissed()
                    {
                        if (_isLeftClickDown) return;
                        _animActionPlayerReplaced = null;
                        playerClicked.OnLeftClickUp(_cursorWorldPos);
                    }
                }
            }
            else if (_isLeftClickDown)
            {
                // 左键抬起
                _isLeftClickDown = false;
                _cursorScreenPosLast = _cursorScreenPos; // 记录 结束屏幕位置
                _cursorWorldPosLast = _cursorWorldPos; // 记录 结束世界位置
                
                // 通知 正在播放的模块。不用快照：拖动的回调里停用管理器会走到这里，那时快照正在被遍历
                var animActionPlayers = new List<AnimActionPlayer>(_animActionPlayerPlayingList) { _animActionPlayerReplaced };
                _animActionPlayerReplaced = null;
                if (!_isPressOnUi) // 按在界面上的，松手也归界面
                {
                    foreach (var animActionPlayer in animActionPlayers)
                        if (animActionPlayer) animActionPlayer.OnLeftClickUp(_cursorWorldPos);
                    // 只通知玩家自己按下的。悬停的那个可能正播着自动触发的动作，不能替它松手
                }
                
                // 结束拖拽
                _isDragging = false;

                // 拖拽途中悬停对象变过的话，ReplaceAnimActionPlayer 只把旧的设为不可操作、不会打开新的；
                // 松手时光标停在哪个播放器上，就在这里补开，否则要把光标移出去再移回来才能再点。
                if (_animActionPlayerHover)
                {
                    _animActionPlayerHover.SetIsCanOperate(true);
                    // 还在播的不在这里开列表：起播时列表被淡出，要等动作完成的回调再淡入。
                    if (!_animActionPlayerPlayingList.Contains(_animActionPlayerHover))
                        OpenCloseAnimActionList(_animActionPlayerHover, true);
                }
            }
        }

        /// <summary>
        /// 复位悬停、拖拽与按下，并停掉全部正在播的动作。
        /// </summary>
        private void StopAllOperations()
        {
            _isLeftClickDown = false;
            _isDragging = false;
            // 先清悬停：否则完成回调会把它的动作列表重新打开
            ReplaceAnimActionPlayer(null);

            // 进度条自动播的与循环的不在「正在播放」列表里，所以按名册停；同名被顶掉、玩家正在操作的不在名册里，故两张表都要。
            // 停止会触发完成回调，回调可能改动这两张表，故另取一份。
            var animActionPlayers = new List<AnimActionPlayer>(_animActionPlayerRegisterDic.Values);
            animActionPlayers.AddRange(_animActionPlayerPlayingList);
            animActionPlayers.Add(_animActionPlayerReplaced);
            _animActionPlayerReplaced = null;
            foreach (var animActionPlayer in animActionPlayers)
            {
                if (!animActionPlayer) continue;
                // 外部回调抛异常时照样往下走，否则界面与角色会停在「已结束却还显示着」
                try { animActionPlayer.StopCurrentAnimAction(); }
                catch (Exception e) { Debug.LogException(e, animActionPlayer); }
            }

            // 完成回调里可能又让玩家挑动作，隐藏了就挑不了
            if (!_isAnimSimulatorStarted) ReplaceAnimActionPlayer(null);
        }
        #endregion
        #endregion

        #region 动画动作播放器 管理
        [Header("动画动作播放器")]
        [Tooltip("动画动作列表 UI 根节点")]
        [SerializeField] private RectTransform uiAnimActionListRoot;
        
        // 字典 Key：动画动作播放器 名称 Value：动画动作播放器
        private readonly Dictionary<string, AnimActionPlayer> _animActionPlayerRegisterDic =
            new Dictionary<string, AnimActionPlayer>();
        // 字典 Key：动画动作播放器 Value：动画动作播放器列表UI 实例
        private readonly Dictionary<AnimActionPlayer, UIAnimActionList> _animActionPlayerToUIListDic =
            new Dictionary<AnimActionPlayer, UIAnimActionList>();
        // 动画动作播放器列表UI 实例 空闲列表
        private readonly List<UIAnimActionList> _animActionListInstanceListFree = new List<UIAnimActionList>();

        #region 注册与注销
        /// <summary>
        /// 注册 动画动作播放器
        /// </summary>
        /// <param name="animActionPlayer"></param>
        public bool RegisterAnimActionPlayer(AnimActionPlayer animActionPlayer)
        {
            // 注册 动画动作播放器
            if (!animActionPlayer) return false;
            // 已经登记过：外部手动登记的，播放器自己随后还会再来一次
            if (_animActionPlayerToUIListDic.ContainsKey(animActionPlayer)) return true;
            // 重名则 直接覆盖。之后也会分配对应的 列表UI
            if (_animActionPlayerRegisterDic.ContainsKey(animActionPlayer.ActionPlayerName))
                AnimSimLog.Warn(this, $"动画动作播放器 名称 '{animActionPlayer.ActionPlayerName}' 重复注册，已覆盖旧的实例。");
            _animActionPlayerRegisterDic[animActionPlayer.ActionPlayerName] = animActionPlayer;
            // 光标可能早就停在它身上
            RequestHoverRefresh();

            // 从空闲列表 获取  动画动作播放器列表UI 实例
            UIAnimActionList uiAnimActionListInstance = null;
            if (_animActionListInstanceListFree.Count > 0)
            {
                uiAnimActionListInstance = _animActionListInstanceListFree[0];
                _animActionListInstanceListFree.RemoveAt(0);
            }
            else if (animSimulatorConfig)
            {
                // 创建一个新的 实例
                if (animSimulatorConfig.uiAnimActionListPrefab)
                    uiAnimActionListInstance = Instantiate(animSimulatorConfig.uiAnimActionListPrefab, uiAnimActionListRoot);
            }
            // 关联 动画动作播放器 与 列表UI实例
            if (uiAnimActionListInstance)
            {
                // 换算世界坐标 → UI 坐标要用到的两样：画布（决定 RenderMode 与换算基准）与相机（决定投影）。
                // 两者都必须在 SetAnimActionPlayer 之前交出去——那一步内部就会立刻定位一次。
                // 空闲列表复用来的实例也要重设：相机可能在这期间换过。
                uiAnimActionListInstance.UICanvas = uiCanvas;
                uiAnimActionListInstance.WorldCamera = PlayerCamera;
                // 设置 动画动作播放器
                uiAnimActionListInstance.SetAnimActionPlayer(animActionPlayer);
                // 添加到 使用中列表
                _animActionPlayerToUIListDic.Add(animActionPlayer, uiAnimActionListInstance);

                return true;
            }

            return false;
        }

        /// <summary>
        /// 注销 动画动作播放器
        /// </summary>
        /// <param name="animActionPlayer"></param>
        public bool UnregisterAnimActionPlayer(AnimActionPlayer animActionPlayer)
        {
            // 注销 动画动作播放器
            if (!animActionPlayer) return false;
            // 不再算悬停着：否则它再启用时，光标下还是它，列表就不会重新展开
            if (_animActionPlayerHover == animActionPlayer) ReplaceAnimActionPlayer(null);
            // 光标没动，它后面可能还有别的
            RequestHoverRefresh();
            
            // 从 注册列表 移除。重名时登记的可能是另一个，不能连它一起去掉
            if (_animActionPlayerRegisterDic.TryGetValue(animActionPlayer.ActionPlayerName, out var registered) &&
                registered == animActionPlayer)
                _animActionPlayerRegisterDic.Remove(animActionPlayer.ActionPlayerName);
            
            // 从 列表UI使用中列表 移除
            if (_animActionPlayerToUIListDic.TryGetValue(animActionPlayer, out var animActionListInstance))
            {
                // 获取 对应的 动画动作播放器 列表实例
                if (animActionListInstance)
                {
                    // 隐藏 列表实例
                    animActionListInstance.SetAnimActionPlayer(null);
                    // 添加到 空闲列表
                    _animActionListInstanceListFree.Add(animActionListInstance);
                }
                // 从 使用中列表 移除
                _animActionPlayerToUIListDic.Remove(animActionPlayer);
            }
            
            return true;
        }
        #endregion

        #region 动画播放器 操作
        /// <summary>
        /// 替换 当前悬停的 动画动作播放器 组件
        /// </summary>
        /// <param name="animActionPlayerReplace"></param>
        /// <param name="isForceCanOperate">强制设置为 允许操作</param>
        public void ReplaceAnimActionPlayer(AnimActionPlayer animActionPlayerReplace, bool isForceCanOperate = false)
        {
            // 当 AnimActionPlayerHover组件变化时，进行替换
            if (_animActionPlayerHover != animActionPlayerReplace)
            {
                // 关闭 旧的动画动作播放器
                if (_animActionPlayerHover)
                {
                    OpenCloseAnimActionList(_animActionPlayerHover, false); // 旧的 淡出
                    _animActionPlayerHover.SetIsCanOperate(false); // 旧的 设置为不可操作
                }
                
                // 更新 当前悬停的 动画动作播放器
                _animActionPlayerHover = animActionPlayerReplace;
                
                // 打开 新的动画动作播放器。检查 拖拽中状态。
                if (_animActionPlayerHover && _isDragging == false)
                {
                    _animActionPlayerHover.SetIsCanOperate(true); // 新的 设置为可操作
                    OpenCloseAnimActionList(_animActionPlayerHover, true); // 新的 淡入
                }
            }
            
            // 强制设置为 允许操作时，再次进行设置
            if (isForceCanOperate && _animActionPlayerHover)
            {
                _animActionPlayerHover.SetIsCanOperate(true, true);
                _selectUi = GetCursorUi();
                _isHoverBlockedByUi = false; // 光标下的界面从现在起不算挡着它，见 IsCursorOnUi
            }
        }
        
        /// <summary>
        /// 播放 动画动作
        /// </summary>
        /// <param name="animActionPlayerName">动画动作播放器 名称</param>
        /// <param name="animActionSelectType">动画动作 选择类型</param>
        /// <param name="onActionStart">动画动作 开始的回调</param>
        /// <param name="canPlaySelected">仅「选择」类型：玩家挑中动作的那一刻再问一次能不能播，不能则不播</param>
        public void PlayAnimActionPlayerByType
        (
            string animActionPlayerName, 
            EAnimActionSelectType animActionSelectType,
            Action<AnimActionPlayer> onActionStart = null,
            Func<bool> canPlaySelected = null
        )
        {
            // 获取 指定的 动画动作播放器
            if (_animActionPlayerRegisterDic.TryGetValue(animActionPlayerName, out var animActionPlayer))
                // 播放 动画动作
                animActionPlayer.PlayAnimActionByType(animActionSelectType, null, onActionStart, canPlaySelected);
            else
                AnimSimLog.Warn(this, $"未找到名称为 '{animActionPlayerName}' 的 动画动作播放器，请检查 注册情况。");
        }
        
        // 已就「查无此播放器」告警过的名称。进度条每帧都会来问，同名只报一次
        private readonly HashSet<string> _unknownPlayerNameWarned = new HashSet<string>();

        /// <summary>指定的 动画动作播放器 现在能否由进度条自动起播：在场、没隐藏且不忙，见 <see cref="AnimActionPlayer.IsBusy"/>。不在场时给出的播放器为空。</summary>
        internal bool CanAutoPlay(string animActionPlayerName, out AnimActionPlayer animActionPlayer)
        {
            animActionPlayerName ??= string.Empty; // 用代码建的配置可能没填
            if (_animActionPlayerRegisterDic.TryGetValue(animActionPlayerName, out animActionPlayer))
                return animActionPlayer && !animActionPlayer.IsBusy;

            // 一个播放器都没有，是角色还没加载或正隐藏着，不算名字写错
            if (_animActionPlayerRegisterDic.Count > 0 && _unknownPlayerNameWarned.Add(animActionPlayerName))
                AnimSimLog.Warn(this, $"进度条要自动触发的 动画动作播放器 '{animActionPlayerName}' 不在当前角色上，等它出现后再触发。" +
                                      "若角色上本该有它，请核对名称。（同名只报一次）");
            return false;
        }

        /// <summary>指定的 动画动作播放器 是否在场，但所属角色正隐藏着。</summary>
        internal bool IsActorHiding(string animActionPlayerName)
            => _animActionPlayerRegisterDic.TryGetValue(animActionPlayerName, out var animActionPlayer) && animActionPlayer && animActionPlayer.IsActorHiding;

        /// <summary>
        /// 将 动画动作播放器 移动到光标位置。离相机的远近不变
        /// </summary>
        /// <param name="animActionPlayerName"></param>
        public void MoveAnimActionPlayerToCursor(string animActionPlayerName)
        {
            // 获取 指定的 动画动作播放器
            if (_animActionPlayerRegisterDic.TryGetValue(animActionPlayerName, out var animActionPlayer))
            {
                // 将AnimActionPlayer移动到鼠标的位置。不能直接用 _cursorWorldPos：它是射线打中碰撞体的那一点，
                // 打中的就是这个播放器时，每次都会朝相机挪近一个半径
                Camera cam = PlayerCamera;
                float depth = cam ? cam.WorldToScreenPoint(animActionPlayer.transform.position).z : 0f;
                // 在相机背后的看不见，仍放到光标处。零值是还没收到过光标位置
                if (depth > 0f && _cursorScreenPos != Vector2.zero) _cursorWorldPos = cam.ScreenToWorldPoint(new Vector3(_cursorScreenPos.x, _cursorScreenPos.y, depth));
                animActionPlayer.transform.position = _cursorWorldPos;
                // 碰撞体默认要等下一次物理更新才跟上，这之前光标一动，射线就打不中它，列表会当场收起
                Physics.SyncTransforms();
                // 将对应的 动画动作列表UI 也移动到光标位置
                if (_animActionPlayerToUIListDic != null &&
                    _animActionPlayerToUIListDic.TryGetValue(animActionPlayer, out var animActionListInstance))
                    animActionListInstance.SetToCanvasSpacePosition(_cursorWorldPos);
            }
            else
                AnimSimLog.Warn(this, $"未找到名称为 '{animActionPlayerName}' 的 动画动作播放器，请检查 注册情况。");
        }
        
        /// <summary>
        /// 淡入或淡出 动画动作列表
        /// </summary>
        /// <param name="animActionPlayer"></param>
        /// <param name="isFadeIn"></param>
        /// <param name="isForceFadeIn">强制淡入。不判断AnimActionPlayer的设定。</param>
        public void FadeAnimActionList(AnimActionPlayer animActionPlayer, bool isFadeIn, bool isForceFadeIn = false)
        {
            if (!animActionPlayer) return;
            if (!isFadeIn) animActionPlayer.CancelSelect(); // 列表收起，就挑不了了

            // 获取 对应的 动画动作播放器 列表实例
            if (_animActionPlayerToUIListDic == null ||
                !_animActionPlayerToUIListDic.TryGetValue(animActionPlayer, out var animActionListInstance)) return;

            // 执行 淡入或淡出 动画
            if (animActionListInstance)
                animActionListInstance.FadeAnimActionList(isFadeIn, isForceFadeIn);
        }
        
        /// <summary>
        /// 按动作的操作类型，在该播放器的动作列表 UI 上播一次操作提示动画。
        ///
        /// <para><b>只在玩家真正按下时调用</b>（见 <c>HandleLeftClick</c> 的按下分支）。刻意不放在
        /// <c>AnimActionPlayer</c> 内部的起播汇合点上——那里也会被进度条驱动的自动播放走到，
        /// 而自动播放没有操作者，画一只手反而令人困惑。</para>
        /// </summary>
        /// <param name="animActionPlayer"></param>
        /// <param name="animAction">本次真正播放的那一条动作。</param>
        public void PlayOperationTip(AnimActionPlayer animActionPlayer, AnimAction animAction)
        {
            if (!animActionPlayer || animAction == null) return;

            // 获取 对应的 动画动作播放器 列表实例
            if (_animActionPlayerToUIListDic == null ||
                !_animActionPlayerToUIListDic.TryGetValue(animActionPlayer, out var animActionListInstance)) return;

            if (animActionListInstance)
                animActionListInstance.PlayOperationTip(animAction);
        }

        /// <summary>
        /// 打开或关闭 动画动作列表
        /// </summary>
        /// <param name="animActionPlayer"></param>
        /// <param name="isOpen"></param>
        /// <param name="isForceOpen">强制打开。不判断AnimActionPlayer的设定。</param>
        public void OpenCloseAnimActionList(AnimActionPlayer animActionPlayer, bool isOpen, bool isForceOpen = false)
        {
            if (!animActionPlayer) return;
            if (!isOpen) animActionPlayer.CancelSelect(); // 列表收起，就挑不了了

            // 获取 对应的 动画动作播放器 列表实例
            if (_animActionPlayerToUIListDic.TryGetValue(animActionPlayer, out var animActionListInstance))
            {
                // 执行 打开或关闭 动画
                if (animActionListInstance)
                    animActionListInstance.OpenCloseAnimActionList(isOpen, isForceOpen);
            }
        }
        #endregion
        #endregion
        
        #region 动画角色皮肤组 管理
        [Header("动画角色皮肤组")]
        [Tooltip("UI皮肤组列表 根节点")]
        [SerializeField] private RectTransform uiAnimActorSkinGroupListRoot;
        
        // 角色皮肤组 列表UI 实例
        private UIAnimActorSkinGroupList _uiAnimActorSkinGroupListInstance;
        
        /// <summary>
        /// 初始化 角色皮肤
        /// </summary>
        private void InitActorSkin()
        {
            if (!animSimulatorConfig) return;
            
            // 初始化 进度条UI
            // 清理旧的 角色皮肤组 列表UI 实例
            if (_uiAnimActorSkinGroupListInstance)
            {
                Destroy(_uiAnimActorSkinGroupListInstance.gameObject);
                _uiAnimActorSkinGroupListInstance = null;
            }
            // 实例化新的 角色皮肤组 列表UI 实例
            if (!animSimulatorConfig.uiAnimActorSkinGroupListPrefab)
            {
                AnimSimLog.Warn(this, "AnimSimulatorConfig 中 未配置 UIAnimActorSkinGroupListPrefab，角色皮肤功能无法使用！");
            }
            else
            {
                // 实例化 进度条UI预制体
                if (animSimulatorConfig.uiAnimActorSkinGroupListPrefab)
                    _uiAnimActorSkinGroupListInstance = Instantiate(animSimulatorConfig.uiAnimActorSkinGroupListPrefab, uiAnimActorSkinGroupListRoot);
            }
            if (!_uiAnimActorSkinGroupListInstance)
            {
                AnimSimLog.Warn(this, "角色皮肤组 列表UI实例化失败，角色皮肤功能无法使用！");
            }
        }
        
        /// <summary>
        /// 刷新 角色皮肤组 列表UI。没有角色时清空。
        /// </summary>
        private void RefreshUIAnimActorSkinGroupList()
        {
            if (_uiAnimActorSkinGroupListInstance)
                _uiAnimActorSkinGroupListInstance.SetAnimActor(AnimActorCurrent);
        }
        #endregion
        
        #region 进度条 管理
        [Header("进度条")]
        [Tooltip("UI进度条视口 根节点")]
        [SerializeField] private RectTransform uiProgressBarViewRoot;
        
        // UI进度条视口 实例
        private UIProgressBarView _uiProgressBarViewInstance;
        // 进度条实例 字典（Key：进度条名称）
        private Dictionary<string, UIBaseProgressBar> _progressBarInstanceDic = new Dictionary<string, UIBaseProgressBar>();
        // 已就「查无此进度条」告警过的名称。进度条修改是高频调用（每完成一次动作都会来一遍），
        // 不去重会把控制台刷爆，反而淹掉真正有用的信息。
        private readonly HashSet<string> _unknownProgressNameWarned = new HashSet<string>();

        #region 初始化
        /// <summary>
        /// 初始化 进度条管理器
        /// </summary>
        private void InitProgressBar()
        {
            // 初始化 进度条管理器
            if (!animSimulatorConfig) return;
            
            // 初始化 进度条UI
            // 清理旧的 进度条UI实例
            if (_uiProgressBarViewInstance)
            {
                Destroy(_uiProgressBarViewInstance.gameObject);
                _uiProgressBarViewInstance = null;
            }
            // 实例化新的 进度条UI实例
            if (!animSimulatorConfig.uiProgressBarViewPrefab)
            {
                AnimSimLog.Warn(this, "AnimSimulatorConfig 中 未配置 ProgressBarUI，进度条功能无法使用！");
            }
            else
            {
                // 实例化 进度条UI预制体
                _uiProgressBarViewInstance = Instantiate(animSimulatorConfig.uiProgressBarViewPrefab, uiProgressBarViewRoot);
            }
            if (!_uiProgressBarViewInstance)
            {
                AnimSimLog.Warn(this, "进度条UI实例化失败，进度条功能无法使用！");
                return;
            }
            
            // 等级进度条 与 动作进度条 走同一套流程，差异（用哪个预制体、怎么写初始值）
            // 由 ProgressBarConfig 的 ResolvePrefab / ApplyTo 两个虚方法承担。
            InitProgressBarGroup(animSimulatorConfig.levelProgressBarConfigs, "等级进度条");
            InitProgressBarGroup(animSimulatorConfig.actionProgressBarConfigs, "动作进度条");
        }

        /// <summary>
        /// 按一组配置实例化进度条。
        /// </summary>
        /// <param name="progressBarConfigs">进度条配置数组。为 <c>null</c> 时直接返回
        /// ——新建的 AnimSimulatorConfig 里这些数组默认就是 <c>null</c> 而非空数组。
        /// 取 <see cref="IReadOnlyList{T}"/> 而非 <c>ProgressBarConfig[]</c>：调用方传进来的是
        /// <c>LevelProgressBarConfig[]</c> / <c>ActionProgressBarConfig[]</c> 这样的派生类数组，
        /// 数组的协变是<b>不安全</b>的（经基类型引用写入会在运行期抛 <c>ArrayTypeMismatchException</c>），
        /// 而 <c>IReadOnlyList&lt;out T&gt;</c> 的协变因只读而安全，同时也如实表明本方法不会写回。</param>
        /// <param name="label">日志用的中文名。</param>
        private void InitProgressBarGroup(IReadOnlyList<ProgressBarConfig> progressBarConfigs, string label)
        {
            if (progressBarConfigs == null) return;

            foreach (var progressBarConfig in progressBarConfigs)
            {
                if (progressBarConfig == null) continue;

                // 获取 进度条 预制体
                var progressBarPrefab = progressBarConfig.ResolvePrefab(animSimulatorConfig);
                if (!progressBarPrefab)
                {
                    AnimSimLog.Warn(this, $"'{progressBarConfig.progressName}' 自身与全局默认都未配置 {label} 预制体，该条已跳过。");
                    continue;
                }

                // 实例化 进度条
                var progressBarInstance = InstantiateProgressBar(progressBarConfig, progressBarPrefab);
                if (!progressBarInstance) continue;

                // 设置信息
                if (!progressBarConfig.ApplyTo(progressBarInstance))
                    AnimSimLog.Warn(this, $"'{progressBarConfig.progressName}' 配的预制体类型不对（拿到的是 {progressBarInstance.GetType().Name}，期望 {label}），初始值未写入。");
            }
        }

        /// <summary>
        /// 实例化 进度条 并登记到名称字典。
        /// </summary>
        /// <param name="progressBarConfig">进度条 配置</param>
        /// <param name="progressBarPrefab">进度条 预制体</param>
        /// <returns>实例；实例化失败时返回 <c>null</c>。</returns>
        private UIBaseProgressBar InstantiateProgressBar(ProgressBarConfig progressBarConfig, UIBaseProgressBar progressBarPrefab)
        {
            // 获取 UI分组 根节点
            Transform uiGroupRoot = _uiProgressBarViewInstance.GetUiGroupRoot(progressBarConfig.uiGroupName);
            // 实例化 进度条
            var progressBarInstance = Instantiate(progressBarPrefab, uiGroupRoot);
            if (!progressBarInstance) return null;

            progressBarInstance.gameObject.SetActive(true); // 确保激活
            progressBarInstance.gameObject.name = progressBarConfig.progressName; // 设置名称

            // 检查是否重名 并添加到字典
            if (!_progressBarInstanceDic.TryAdd(progressBarConfig.progressName, progressBarInstance))
                AnimSimLog.Warn(this, $"进度条名称 '{progressBarConfig.progressName}' 重复，请确保名称唯一。");

            return progressBarInstance;
        }
        #endregion

        #region 进度条操作
        /// <summary>
        /// 修改 进度条数值
        /// </summary>
        /// <param name="progressName"></param>
        /// <param name="valueModify">变化的进度值。不是进度的百分比。</param>
        public void ModifyProgressBars(string progressName, float valueModify) => ModifyProgressBars(progressName, valueModify, null);

        /// <summary>同上。<paramref name="autoPlayBar"/>：这份进度由它自动触发的动作加来，不是的为 <c>null</c>。</summary>
        internal void ModifyProgressBars(string progressName, float valueModify, UIActionProgressBar autoPlayBar)
        {
            // 获取 进度条实例
            if (!_progressBarInstanceDic.TryGetValue(progressName, out var progressBarInstance))
            {
                // 此前这里是静默 return。名字打错一个字的后果是「进度条永远不动」，而动作照播、
                // 不报任何错——使用者只能看到「攒了半天没反应」，无从判断是配置错了还是逻辑没走到。
                // 名字来自动作的「进度条 配置组」，是纯手填字符串，拼错是常态，必须报出来。
                if (_unknownProgressNameWarned.Add(progressName))
                    AnimSimLog.Warn(this, $"进度条 '{progressName}' 不存在，本次修改（{valueModify:+0.##;-0.##;0}）已丢弃。" +
                                          $"请核对动作的「进度条 配置组」与 AnimSimulatorConfig 里的进度条名称是否一致。" +
                                          $"（同名只报一次）");
                return;
            }

            // 修改 进度值
            if (autoPlayBar && progressBarInstance == autoPlayBar) autoPlayBar.ModifyProgressValueByAutoPlayed(valueModify);
            else progressBarInstance.ModifyProgressValue(valueModify);
        }

        // 补判悬停，驱动 动作进度条 的自动触发。没在运行时先等着，开始后补上
        private void Update()
        {
            RefreshHoverIfPending();
            // 逐条都要看：前一条播出来的动作，外部事件里可能就把模拟器结束了
            foreach (var progressBar in _progressBarInstanceDic.Values)
                if (_isAnimSimulatorStarted && progressBar is UIActionProgressBar actionProgressBar && actionProgressBar)
                    actionProgressBar.TickAutoPlay(this);
        }
        
        /// <summary>
        /// 获取 进度条实例
        /// </summary>
        /// <param name="progressName"></param>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public T GetProgressBar<T>(string progressName) where T : UIBaseProgressBar
        {
            // 获取 进度条实例
            if (_progressBarInstanceDic.TryGetValue(progressName, out var progressBarInstance))
            {
                return progressBarInstance as T;
            }

            return null;
        }
        
        #region 等级进度条
        /// <summary>
        /// 获取 指定等级 所需的经验值
        /// </summary>
        /// <param name="levelProgressBarConfig">等级进度条配置</param>
        /// <param name="levelCurrent">当前等级。</param>
        /// <returns>升级到 下一级 所需的经验值。</returns>
        public int GetExpRequireForLevel(LevelProgressBarConfig levelProgressBarConfig, int levelCurrent)
        {
            // 检查 配置有效性
            if (!animSimulatorConfig)
            {
                AnimSimLog.Warn(this, "AnimSimulatorConfig 未设置，无法获取经验值！");
                return 0;
            }
            
            // 调用 配置的接口 获取经验值
            return animSimulatorConfig.GetExpForLevel(levelProgressBarConfig, levelCurrent);
        }
        #endregion
        #endregion
        #endregion

        #region 背景 管理
        [Header("背景-测试用")]
        [Tooltip("背景名称-测试用。按 AnimSimulatorConfig 的背景文件夹拼出地址。")]
        [SerializeField] private string testBackgroundName;
#if ATK_ADDRESSABLE
        [Tooltip("背景资产引用-测试用。直接挂载背景预制体即可，无需依赖配置里的文件夹与命名约定。\n" +
                 "与上方的名称二选一，本引用优先。")]
        [SerializeField] private AssetReference testBackgroundReference;
#endif

        /// <summary>是否配置了测试用背景（名称或资产引用任一）。</summary>
        private bool HasTestBackground
        {
            get
            {
#if ATK_ADDRESSABLE
                if (testBackgroundReference != null && testBackgroundReference.RuntimeKeyIsValid()) return true;
#endif
                return !string.IsNullOrEmpty(testBackgroundName);
            }
        }

        /// <summary>
        /// 重新加载 测试用背景
        /// </summary>
        [ContextMenu("背景-测试用-重新加载")]
        private void ReloadTestBackground()
        {
#if ATK_ADDRESSABLE
            // 资产引用优先：RuntimeKey 即该资产的 GUID，Addressables 可直接作为地址使用，
            // 因此不必再走「配置文件夹 + 名称」拼地址那条路。
            if (testBackgroundReference != null && testBackgroundReference.RuntimeKeyIsValid())
            {
                BackgroundSlot.LoadByAddress(testBackgroundReference.RuntimeKey.ToString());
                return;
            }
#endif
            BackgroundSlot.LoadByName(testBackgroundName);
        }
        
        // 背景 资产槽
        private AnimAssetSlot _backgroundSlot;
        private AnimAssetSlot BackgroundSlot => _backgroundSlot ??= new AnimAssetSlot(
            "背景", this,
            () => animSimulatorConfig ? animSimulatorConfig.backgroundAddressableFolder : null);
        #endregion
        
        #region 角色 管理
        [Header("角色-测试用")]
        [Tooltip("角色名称-测试用。按 AnimSimulatorConfig 的角色文件夹拼出地址。")]
        [SerializeField] private string testActorName;
#if ATK_ADDRESSABLE
        [Tooltip("角色资产引用-测试用。直接挂载角色预制体即可，无需依赖配置里的文件夹与命名约定。\n" +
                 "与上方的名称二选一，本引用优先。")]
        [SerializeField] private AssetReference testActorReference;
#endif

        /// <summary>是否配置了测试用角色（名称或资产引用任一）。</summary>
        private bool HasTestActor
        {
            get
            {
#if ATK_ADDRESSABLE
                if (testActorReference != null && testActorReference.RuntimeKeyIsValid()) return true;
#endif
                return !string.IsNullOrEmpty(testActorName);
            }
        }

        /// <summary>
        /// 重新加载 测试用角色
        /// </summary>
        [ContextMenu("角色-测试用-重新加载")]
        private void ReloadTestActor()
        {
#if ATK_ADDRESSABLE
            // 资产引用优先：RuntimeKey 即该资产的 GUID，Addressables 可直接作为地址使用。
            if (testActorReference != null && testActorReference.RuntimeKeyIsValid())
            {
                ActorSlot.LoadByAddress(testActorReference.RuntimeKey.ToString());
                return;
            }
#endif
            ActorSlot.LoadByName(testActorName);
        }
        
        // 角色 资产槽。比背景多两件事：加载时穿上、卸载前记下它的穿着；初始化完成后与卸载后刷新皮肤组列表 UI。
        private AnimAssetSlot _actorSlot;
        private AnimAssetSlot ActorSlot => _actorSlot ??= new AnimAssetSlot(
            "角色", this,
            () => animSimulatorConfig ? animSimulatorConfig.actorAddressableFolder : null,
            onLoaded: animActor =>
            {
                // 赶在角色的 Start 之前穿好，免得先闪一下默认皮肤
                if (_actorSkinDic.TryGetValue(ActorSlot.PrefabName, out var skinData)) animActor.LoadData(skinData);

                // 订阅 初始化完成事件。在Start中完成初始化后的回调。
                animActor.OnInitComplete += loadedActor =>
                {
                    // 仍是当前这一位角色时才刷新——期间可能已经换过人了
                    if (ActorSlot.Actor == loadedActor)
                        RefreshUIAnimActorSkinGroupList();
                };
            },
            onUnloading: RecordActorSkin,
            onUnloaded: RefreshUIAnimActorSkinGroupList);

        /// <summary>
        /// 由本管理器加载的当前角色。没有角色、还在加载、已经卸载，或预制体的根物体没挂 <see cref="AnimActor"/> 时为 <c>null</c>；
        /// 加载途中就暂时隐藏的，再次开始时才有。
        /// <para>实例化后就有值，那时它可能还没初始化完，要等的话订阅它的 <see cref="AnimActor.OnInitComplete"/>
        /// （已经完成的立即回调）。暂时隐藏时仍是它；<see cref="StopAnimSimulator"/> 要卸载的，界面淡出完才变空。
        /// 换角色时先变空，新角色加载好再指向新的，不会指着正要销毁的旧角色。</para>
        /// </summary>
        public AnimActor AnimActorCurrent => ActorSlot.Actor;

        /// <summary>
        /// 初始化 角色
        /// </summary>
        private void InitActor()
        {
            // 初始化 角色皮肤
            InitActorSkin();
        }
        #endregion

        #region 存档
        // 每个出现过的角色的穿着（Key：角色预制体名）。当前这一位以身上的为准，卸载或存档时才记进来
        private readonly Dictionary<string, AnimActorSaveData> _actorSkinDic = new Dictionary<string, AnimActorSaveData>();

        /// <summary>每次读档加一。动作起播时记下，对不上说明中途读过档，它的进度不能加到新存档上。</summary>
        internal int LoadVersion { get; private set; }

        // 记下 当前角色的穿着
        private void RecordActorSkin()
        {
            if (AnimActorCurrent) _actorSkinDic[ActorSlot.PrefabName] = AnimActorCurrent.SaveData();
        }

        /// <summary>
        /// 导出整体存档：全部进度条的等级、进度与已播放次数，以及每个出现过的角色的穿着。
        /// 存到哪、什么时候存由外部决定。
        /// </summary>
        public AnimSimulatorSaveData SaveData()
        {
            var data = new AnimSimulatorSaveData();
            foreach (var pair in _progressBarInstanceDic)
            {
                if (pair.Value is UILevelProgressBar levelBar)
                    data.levelProgressBars.Add(new AnimSimulatorSaveData.LevelProgressBarData
                    {
                        progressName = pair.Key, level = levelBar.LevelNumber, exp = levelBar.ProgressValueCurrent,
                    });
                else if (pair.Value is UIActionProgressBar actionBar)
                    data.actionProgressBars.Add(new AnimSimulatorSaveData.ActionProgressBarData
                    {
                        progressName = pair.Key, progressValue = actionBar.ProgressValueCurrent,
                        actionPlayedCounts = actionBar.GetActionPlayedCounts(),
                    });
            }

            RecordActorSkin();
            foreach (var actor in _actorSkinDic)
            {
                var actorData = new AnimSimulatorSaveData.ActorData { actorName = actor.Key };
                foreach (var skinGroup in actor.Value.skinGroupToSelectedSkinMap)
                    actorData.skinGroups.Add(new AnimSimulatorSaveData.SkinGroupData
                    {
                        skinGroupName = skinGroup.Key, skinNames = new List<string>(skinGroup.Value),
                    });
                data.actors.Add(actorData);
            }
            return data;
        }

        /// <summary>
        /// 读回整体存档，整份替换现在的状态：存档里没有的进度条归零，没有的角色换回默认穿着。
        /// 现在的配置里已经删掉的进度条与皮肤会跳过。
        /// <para>角色在场的立刻换装，还没加载的等它出现时穿上。不触发 <see cref="UILevelProgressBar.OnLevelNumberChanged"/>。</para>
        /// </summary>
        /// <param name="data">存档数据。为 <c>null</c> 或里面什么都没有时警告一条，现有状态不变。</param>
        public void LoadData(AnimSimulatorSaveData data)
        {
            // 还没初始化时一条进度条都没有，读了等于丢掉，下次存档还会把玩家的文件覆盖成零
            if (Instance != this)
            {
                AnimSimLog.Warn(this, "管理器还没初始化，已忽略本次读档。请在 Start 或更晚的时候调用。");
                return;
            }

            // 数据来自玩家的文件，外部的序列化库可能给出 null 的列表与元素
            var levelBars = data?.levelProgressBars ?? new List<AnimSimulatorSaveData.LevelProgressBarData>();
            var actionBars = data?.actionProgressBars ?? new List<AnimSimulatorSaveData.ActionProgressBarData>();
            var actors = data?.actors ?? new List<AnimSimulatorSaveData.ActorData>();
            if (levelBars.Count + actionBars.Count + actors.Count == 0)
            {
                AnimSimLog.Warn(this, "传入的存档是空的，已忽略，现有进度不变。");
                return;
            }

            LoadVersion++;
            // 正等玩家挑动作的作废：那是按旧存档的进度打开的
            if (_animActionPlayerHover) _animActionPlayerHover.CancelSelectAndResetList();
            foreach (var pair in _progressBarInstanceDic)
            {
                if (pair.Value is UILevelProgressBar levelBar)
                {
                    var barData = levelBars.Find(x => x?.progressName == pair.Key);
                    levelBar.LoadProgress(this, barData?.level ?? 0, FiniteOrZero(barData?.exp));
                }
                else if (pair.Value is UIActionProgressBar actionBar)
                {
                    var barData = actionBars.Find(x => x?.progressName == pair.Key);
                    actionBar.LoadProgress(FiniteOrZero(barData?.progressValue), barData?.actionPlayedCounts);
                }
            }

            _actorSkinDic.Clear();
            foreach (var actorData in actors)
            {
                if (string.IsNullOrEmpty(actorData?.actorName)) continue;
                var skinData = new AnimActorSaveData();
                foreach (var skinGroup in actorData.skinGroups ?? new List<AnimSimulatorSaveData.SkinGroupData>())
                    if (skinGroup?.skinGroupName != null && skinGroup.skinNames != null)
                        skinData.skinGroupToSelectedSkinMap[skinGroup.skinGroupName] = skinGroup.skinNames.ToArray();
                _actorSkinDic[actorData.actorName] = skinData;
            }
            if (AnimActorCurrent)
            {
                // 先取出：下面脱换时外部可能在换装回调里存档，会把字典里的这一份盖掉
                bool hasSkinData = _actorSkinDic.TryGetValue(ActorSlot.PrefabName, out var skinData);
                // 先回到默认：存档里没提到的皮肤组，AnimActor.LoadData 会保持原样
                AnimActorCurrent.ResetSkin();
                if (hasSkinData) AnimActorCurrent.LoadData(skinData);
            }

            // 全部恢复完再刷新一次：条件可能同时看好几条进度条
            NotifyConditionInputsChanged();
        }

        // NaN 收不进任何范围，而且一旦读进来，之后怎么加都还是 NaN
        private static float FiniteOrZero(float? value)
            => value == null || float.IsNaN(value.Value) || float.IsInfinity(value.Value) ? 0f : value.Value;
        #endregion

        #region 资产槽
        /// <summary>
        /// 「按地址加载 → 实例化 → 持有 → 卸载」的资产槽，同一时刻只持有一份实例。
        ///
        /// <para>角色与背景走的是同一条链路。抽出本类之前，那是六对逐字重复的方法
        /// （加载 / 按地址加载 / 加载完成 / 卸载 / 淡入淡出）外加六个孪生字段，
        /// 差别只有名字，以及角色侧在「加载完成」「卸载前」「卸载后」多做的事
        /// ——这几处差异由构造时传入的可选回调承担。</para>
        /// </summary>
        private sealed class AnimAssetSlot
        {
            private readonly string _label;                 // 日志用的中文名（"角色" / "背景"）
            private readonly AnimSimulatorManager _owner;   // 实例化时的父节点来源
            private readonly Func<string> _folderGetter;    // 从配置取 Addressable 文件夹；配置缺失时返回 null
            private readonly Action<AnimActor> _onLoaded;   // 加载完成且拿到 AnimActor 后的附加处理
            private readonly Action _onUnloading;           // 实例被销毁前的附加处理
            private readonly Action _onUnloaded;            // 实例被销毁后的附加处理

            /// <summary>当前实例所用的资产地址；无实例时为 <c>null</c>。卸载时按同一地址释放。</summary>
            public string Address { get; private set; }
            // 名字不叫 Instance：本类嵌套在 AnimSimulatorManager 里，而后者是 ToolkitMonoSingleton，
            // 自带一个静态的 Instance。同名会把外层那个遮住——本类内部写 Instance 拿到的是这个
            // GameObject，而写的人多半以为拿到的是管理器单例，且编译器不会有任何提示。
            /// <summary>当前实例。</summary>
            public GameObject InstanceGo { get; private set; }
            /// <summary>当前实例上的动画演员组件；实例没挂该组件时为 <c>null</c>。</summary>
            public AnimActor Actor { get; private set; }
            /// <summary>当前实例所用预制体的名称。</summary>
            public string PrefabName { get; private set; }

            // 每次加载或卸载加一。加载完成时对不上，说明那次加载已经作废
            private int _version;
            // 是否被淡出了。加载途中淡出的，加载完成后先不实例化
            private bool _isHidden;
            // 淡出期间加载完成的预制体，等淡入时再实例化
            private GameObject _prefabWaiting;

            public AnimAssetSlot(string label, AnimSimulatorManager owner, Func<string> folderGetter,
                                 Action<AnimActor> onLoaded = null, Action onUnloading = null, Action onUnloaded = null)
            {
                _label = label;
                _owner = owner;
                _folderGetter = folderGetter;
                _onLoaded = onLoaded;
                _onUnloading = onUnloading;
                _onUnloaded = onUnloaded;
            }

            /// <summary>按名称加载：用配置里的 Addressable 文件夹拼出地址。</summary>
            public void LoadByName(string name)
            {
                if (string.IsNullOrEmpty(name)) return;

                string folder = _folderGetter?.Invoke();
                if (folder == null)
                {
                    AnimSimLog.Warn(_owner, $"AnimSimulatorConfig 未设置，无法加载{_label}资产！");
                    return;
                }

                LoadByAddress($"{folder}{name}.prefab");
            }

            /// <summary>
            /// 按 Addressable 地址 加载。
            /// <para>地址可以是「文件夹 + 名称」拼出的路径，也可以是资产 GUID——Addressables 两者都认。</para>
            /// </summary>
            public void LoadByAddress(string address)
            {
                if (string.IsNullOrEmpty(address)) return;

                // 卸载 旧的
                Unload();

                // 记录 当前地址（卸载时按同一地址释放）
                Address = address;
                _isHidden = false;
                int version = _version;
                // 不用门面的「加载并实例化」：作废的那次不能实例化，否则角色身上的动作播放器会先登记进管理器
                ToolkitAssets.LoadByAddress<GameObject>(Address, prefab =>
                {
                    // 作废的直接丢弃。它的句柄在 Unload 里已按地址释放过，再释放会扣到同地址的下一次加载头上
                    if (version == _version) OnLoadComplete(prefab);
                });
            }

            /// <summary>卸载：销毁实例并释放资产句柄。两者是两件事，缺一不可。</summary>
            public void Unload()
            {
                _version++;
                _prefabWaiting = null;

                if (InstanceGo)
                {
                    _onUnloading?.Invoke();
                    // 本类不是 MonoBehaviour，Destroy 不在继承链上，需显式限定
                    UnityEngine.Object.Destroy(InstanceGo);
                    InstanceGo = null;
                    Actor = null;
                    _onUnloaded?.Invoke();
                }

                if (!string.IsNullOrEmpty(Address))
                {
                    ToolkitAssets.ReleaseAddress(Address);
                    Address = null;
                }
            }

            /// <summary>
            /// 淡入 / 淡出。挂了 <see cref="AnimActor"/> 就走它的淡入淡出，否则退化为直接激活 / 禁用物体。
            /// <para>还没初始化完的角色也直接激活 / 禁用，再次激活时接着初始化。</para>
            /// </summary>
            public void Fade(bool fadeIn)
            {
                _isHidden = !fadeIn;
                if (fadeIn && _prefabWaiting)
                {
                    Spawn(_prefabWaiting);
                    return;
                }

                // 初始化到一半时停用过的，等到再淡入时可能已算初始化完，也要重新激活
                if (fadeIn && InstanceGo) InstanceGo.SetActive(true);

                if (Actor && Actor.IsReadyToFade)
                {
                    if (fadeIn) Actor.FadeIn();
                    else Actor.FadeOut();
                }
                else if (InstanceGo && !fadeIn)
                {
                    InstanceGo.SetActive(false);
                }
            }

            private void OnLoadComplete(GameObject prefab)
            {
                // 加载失败，或管理器已被销毁：立刻卸载（把已记录的地址一并释放掉）
                if (!prefab || !_owner)
                {
                    Unload();
                    return;
                }

                if (_isHidden) _prefabWaiting = prefab;
                else Spawn(prefab);
            }

            private void Spawn(GameObject prefab)
            {
                _prefabWaiting = null;
                // 直接挂到管理器下，实例化时即完成父子关系，免得先建到场景根部再重挂一次
                // （其组件的 Awake 也就能在已挂好父节点的状态下执行）。
                InstanceGo = UnityEngine.Object.Instantiate(prefab, _owner.transform);
                // 从实例上 获取 AnimActor组件
                Actor = InstanceGo.GetComponent<AnimActor>();
                PrefabName = prefab.name;
                if (Actor) _onLoaded?.Invoke(Actor);
            }
        }
        #endregion

        #region 测试功能
        [Header("测试功能")] 
        [Tooltip("启用时自动开始模拟器，并加载上面的测试用角色与背景。打包后同样生效。")]
        [SerializeField] private bool autoStartTest;
        #endregion
    }
}

