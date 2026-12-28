using System.Collections.Generic;
using UnityEngine;
using Ale.Toolkit.Runtime;
using Ale.Toolkit.Runtime.UI;

namespace Ale.AnimSimulatorSystem
{
    /// <summary>
    /// 动画动作 UI列表。
    /// 显示所有的动画动作，允许玩家选择播放。
    /// </summary>
    public class UIAnimActionList : MonoBehaviour
    {
        [Header("基础设置")]
        [Tooltip("Animator 组件")]
        [SerializeField] private Animator animator;
        [Tooltip("RectTransform")]
        [SerializeField] private RectTransform rectTrans;
        
        [Header("点击提示")]
        [Tooltip("点击提示 CanvasGroup组件：整个提示圈的透明度，由「操作点」显示配置驱动。\n" +
                 "动画从不写这个 alpha（淡入淡出走的是子物体 Image 的 m_Color.a），故这条通道归代码独占。")]
        [SerializeField] private CanvasGroup clickTipCanvasGroup;
        [Tooltip("点击提示 空闲缩放根节点：指向提示圈内的图片节点（ImgCircleClickTip）。\n" +
                 "「操作点」关掉显示时缩到 0，让它在空闲态消失；悬停展开时照常放大。\n" +
                 "为什么是图片节点而不是提示圈本身：提示圈的 localScale 被动画占着" +
                 "（A_FadeIn/Out、A_ListOpen/Close、A_TipOnly 都写），代码写进去当帧就被覆盖。")]
        [SerializeField] private RectTransform clickTipIdleRoot;
        
        [Header("动画动作")]
        [Tooltip("动画动作 列表 CanvasGroup组件")]
        [SerializeField] private CanvasGroup animActionListCanvasGroup;
        [Tooltip("动画动作 列表组件")]
        [SerializeField] private UIAnimActionScrollList animActionList;

        [Header("操作提示")]
        [Tooltip("操作提示 Animator 组件：独立于本界面的主 Animator。\n" +
                 "动作一开始，管理器就会把整个列表淡出，而提示恰恰要在那一刻播——" +
                 "所以它必须挂在不参与淡出的独立节点上，用自己的控制器。")]
        [SerializeField] private Animator operationTipAnimator;
        [Tooltip("拖拽提示的分组根节点：按动作的方向配置绕 Z 旋转。")]
        [SerializeField] private RectTransform operationTipDragRoot;
        [Tooltip("旋转提示的分组根节点：逆时针的动作会把它按 X 镜像。")]
        [SerializeField] private RectTransform operationTipRotateRoot;
        [Tooltip("旋转提示分组里的那只手指：分组被镜像时，它要反向再镜像一次，免得手形翻成左手。\n" +
                 "四个提示分组各有各的手指，故这里只需要指旋转分组的那一只。")]
        [SerializeField] private RectTransform operationTipRotateFinger;
        [Tooltip("操作提示 根节点的 CanvasGroup：整套提示的透明度，由「操作提示」显示配置驱动。\n" +
                 "四个分组各自的 CanvasGroup 由剪辑逐帧写死，只有根节点这一层是空的，故加在这里。")]
        [SerializeField] private CanvasGroup operationTipCanvasGroup;

        /// <summary>
        /// 获取 UI Canvas 组件
        /// </summary>
        public Canvas UICanvas { get; set; }

        /// <summary>
        /// 把 <see cref="AnimActionPlayer"/> 的世界坐标投影到屏幕所用的相机。
        ///
        /// <para>必须与 <see cref="AnimSimulatorManager"/> 做射线检测的那台是同一个，
        /// 否则提示圈会飘到射线打不到的地方——看着能点，点下去没反应。由管理器统一下发。</para>
        /// </summary>
        public Camera WorldCamera { get; set; }

        // 当前关联的 AnimActionPlayer 组件
        private AnimActionPlayer _animActionPlayerCurrent;
        // 动画动作数据 列表。作为滚动列表的数据源，索引与列表条目一一对应——
        // 焦点索引即可直接查到对应的 AnimAction，无需依赖格子实例。
        private readonly List<UIAnimActionListBoxContent> _animActionContentList =
            new List<UIAnimActionListBoxContent>();

        private void Awake()
        {
            // 隐藏 动画动作 列表
            if (animActionListCanvasGroup)
                animActionListCanvasGroup.alpha = 0f;
            // 界面隐藏再显示时，动画机默认会回到淡出状态，与下面的 _isFadeIn / _isOpen 对不上，提示圈就再也不出现
            if (animator) animator.keepAnimatorStateOnDisable = true;
        }

        // 相机或部位一动，提示圈与列表就要跟着走。放在 LateUpdate：部位多半由动画在此之前移好。
        private void LateUpdate()
        {
            if (_isTriggerLost && animator.isInitialized)
            {
                _isTriggerLost = false;
                // 不复位其余的：显示出来的同一帧里可能已经触发了展开
                if (_isFadeIn) TrySetTrigger(AnimatorTriggerFadeIn);
            }

            if (!_animActionPlayerCurrent) return;

            // 角色隐藏与恢复没有事件，每帧比一次
            if (_isActorHiding != _animActionPlayerCurrent.IsActorHiding) RefreshFade();

            // 没指定相机的管理器取 Camera.main，它可能中途换了，要与点击射线保持同一台
            var manager = AnimSimulatorManager.Instance;
            if (manager) WorldCamera = manager.PlayerCamera;

            SetToCanvasSpacePosition(_animActionPlayerCurrent.transform.position);
        }

        /// <summary>
        /// 设置 AnimActionPlayer
        /// </summary>
        /// <param name="animActionPlayer"></param>
        public void SetAnimActionPlayer(AnimActionPlayer animActionPlayer)
        {
            // animActionPlayer为空时，隐藏列表 并清空数据
            _animActionPlayerCurrent = animActionPlayer;
            if (!_animActionPlayerCurrent)
            {
                // 动画机 淡出
                FadeAnimActionList(false);
                // 清空数据
                RebuildListContents();
                // 退订焦点监听，清理状态
                UnsubscribeFocusListener();
            }
            else
            {
                // 设置 UI空间的位置
                SetToCanvasSpacePosition(_animActionPlayerCurrent.transform.position);
                // 填充 列表的数据内容。要在淡入之前：一条可用动作都没有的不淡入
                RebuildListContents();
                // 这个播放器关了点击提示的，不等补间，免得淡入时闪一下
                RefreshClickTipIdleScale(isInstant: true);
                // 动画机 淡入。
                FadeAnimActionList(true);
                // 订阅 焦点变化监听
                EnsureSubscribeFocusListener();
            }
        }

        #region 列表 数据构建
        /// <summary>
        /// 依据当前 AnimActionPlayer 重建列表数据并推给列表组件。
        /// 当前播放器为空时即为清空。
        /// </summary>
        private void RebuildListContents(bool preserveScroll = false)
        {
            // 清空 现有数据
            _animActionContentList.Clear();

            // 检查 角色动作播放器
            if (_animActionPlayerCurrent)
            {
                // 获取 所有满足条件的动画动作
                var allAnimActions = _animActionPlayerCurrent.GetAnimActionsMeetConditions();
                if (allAnimActions != null)
                {
                    // 填充 动画动作 数据列表
                    // 数据一律按配置的自然顺序装填。「倒序显示」是呈现层的事，交给滚动列表自己的
                    // reverseContentOrder（在 UIAnimActionScrollList 上勾选）——它只是把条目排到
                    // 另一个槽位上，数据索引不变。此前是在这里把数据翻过来，于是「第几条」在数据层
                    // 与配置层含义相反，读代码时得时刻记着这层反转。
                    for (int i = 0; i < allAnimActions.Count; i++)
                        _animActionContentList.Add(new UIAnimActionListBoxContent(allAnimActions[i], _animActionPlayerCurrent));
                }
            }

            if (!animActionList) return;

            // preserveScroll=true 时用 UpdateItems：保留当前滚动位置，
            // 不因为解锁了一个新动作就把玩家正在浏览的位置弹回起点。
            // 否则用 SetItems——换了播放器就该回到起点并重算焦点。
            if (preserveScroll) animActionList.UpdateItems(_animActionContentList);
            else                animActionList.SetItems(_animActionContentList);

            // 内容换了、焦点序号却可能没变，那样不会有焦点事件，必须主动同步一次选中项
            ApplySelectedAnimAction(animActionList.FocusedIndex);
        }

        private void OnEnable()
        {
            AnimSimulatorManager.OnConditionInputsChanged += OnConditionInputsChanged;
            AnimSimulatorManager.OnUiDisplayConfigChanged += PullUiDisplayConfig;
            // 本实例可能是刚从空闲池里复用出来的，期间配置或许已经变过；进场先自己拉一次。
            PullUiDisplayConfig();
            // 隐藏期间收不到条件变化的通知，重新显示时补判一次。
            OnConditionInputsChanged();
        }

        private void OnDisable()
        {
            AnimSimulatorManager.OnConditionInputsChanged -= OnConditionInputsChanged;
            AnimSimulatorManager.OnUiDisplayConfigChanged -= PullUiDisplayConfig;
        }

        /// <summary>
        /// 条件所依赖的输入发生变化：重新求值一遍，可见的动作变了就刷新列表。
        ///
        /// <para>取代了旧的「条件不满足时登记回调、满足后把该条增量插进来」——那套以活着的 UI 组件的
        /// <c>GetHashCode()</c> 为字典键，且每次检查都会把回调置空再只留最新一个订阅者。
        /// 改为统一广播 + 重新求值后，多个列表 UI 同时在用也各自正确。</para>
        /// </summary>
        private void OnConditionInputsChanged()
        {
            if (!_animActionPlayerCurrent) return;

            // 可见的动作没变就不动列表，避免每次进度条跳动都重建一遍
            if (!IsSameActions(_animActionContentList, _animActionPlayerCurrent.GetAnimActionsMeetConditions()))
                RebuildListContents(preserveScroll: true);
            // 可用动作从无到有、从有到无：提示跟着出现、消失。随机类型的次数用完时动作没变，也要判定
            RefreshFade();
        }

        // 逐条比较而不是只比条数：条件互斥的两条动作此消彼长时，条数不变但内容换了。
        private static bool IsSameActions(List<UIAnimActionListBoxContent> shown, List<AnimAction> actions)
        {
            if (shown.Count != actions.Count) return false;
            for (int i = 0; i < actions.Count; i++)
                if (shown[i].AnimAction != actions[i]) return false;
            return true;
        }
        #endregion
        
        #region UI操作
        // 当前的淡入淡出状态
        private bool _isFadeIn;
        // 当前的打开关闭状态
        private bool _isOpen;
        
        // Animator 参数 Hash 值
        private static readonly int AnimatorTriggerFadeIn = Animator.StringToHash("TriggerFadeIn"); // 触发 淡入
        private static readonly int AnimatorTriggerFadeOut = Animator.StringToHash("TriggerFadeOut"); // 触发 淡出
        private static readonly int AnimatorTriggerListOpen = Animator.StringToHash("TriggerListOpen"); // 触发 列表打开
        private static readonly int AnimatorTriggerListClose = Animator.StringToHash("TriggerListClose"); // 触发 列表关闭
        // 触发 「只有点击提示进入展开态、列表不铺开」。Random 类型专用，见 OpenCloseAnimActionList。
        private static readonly int AnimatorTriggerTipOnly = Animator.StringToHash("TriggerTipOnly");
        
        /// <summary>
        /// 淡入或淡出 动画动作列表
        /// </summary>
        /// <param name="isFadeIn"></param>
        /// <param name="isForceFadeIn">强制淡入。不判断AnimActionListPlayer的设定。</param>
        public void FadeAnimActionList(bool isFadeIn, bool isForceFadeIn = false)
        {
            _isFadeInWanted = isFadeIn;
            // 强制淡入一直算数，到淡出为止：强制打开的列表（进度条按钮让玩家挑动作）期间，
            // 管理器还会照常来要一次不带强制的淡入，那一次不该把它收掉
            _isFadeInForced = isFadeIn && (isForceFadeIn || _isFadeInForced);
            if (!isFadeIn) _isOpenWanted = false;
            RefreshFade();
        }

        // 外部最近一次要的是淡入还是淡出，以及是不是强制淡入。
        // 要了淡入却暂时不能淡入的（一条可用动作都没有），先记着，条件变化后由 RefreshFade 补上。
        private bool _isFadeInWanted;
        private bool _isFadeInForced;
        // 外部最近一次要的是不是展开。光标停在上面、动作却全锁着或角色正隐藏时先记着，之后与淡入一起补上
        private bool _isOpenWanted;
        // 上次判定淡入淡出时 角色是不是隐藏着
        private bool _isActorHiding;

        /// <summary>
        /// 按「外部要的状态」与「现在能不能淡入」重算淡入淡出。
        /// <para>只有 接受玩家点击且有可用动作的播放器 或 强制操作 时，才淡入；角色隐藏期间都不淡入。淡出不设此限制。</para>
        /// </summary>
        private void RefreshFade()
        {
            bool isActorHiding = _animActionPlayerCurrent && _animActionPlayerCurrent.IsActorHiding;
            if (_isActorHiding != isActorHiding)
            {
                _isActorHiding = isActorHiding;
                // 隐藏着的不挡后面的角色，光标没动，点中的也可能换了一个
                var manager = AnimSimulatorManager.Instance;
                if (manager) manager.RequestHoverRefresh();
            }
            bool isFadeIn = _isFadeInWanted && (CanFadeIn || _isFadeInForced) && !_isActorHiding;
            // 状态未变化，不重复触发
            if (_isFadeIn == isFadeIn) return;

            // 触发对应的触发器，并复位其余的——它们互斥，留着旧的会让状态机跳错。
            // 上一次反方向的动画机还没响应的，当它没发过：展开着的只要收起，那里没有通往淡入的过渡；还没淡入的不用淡出
            if (IsTriggerPending(isFadeIn ? AnimatorTriggerFadeOut : AnimatorTriggerFadeIn))
            {
                foreach (var trigger in TriggersPresent) animator.ResetTrigger(trigger);
                if (isFadeIn) TrySetTrigger(AnimatorTriggerListClose);
            }
            else SetTriggerExclusive(isFadeIn ? AnimatorTriggerFadeIn : AnimatorTriggerFadeOut);
            _isFadeIn = isFadeIn;
            // 重置 打开状态
            _isOpen = false;
            // 展开着起播、期间光标又移开的，提示圈还留着展开时的大小。当场摆好，免得淡入时闪一下
            if (_isFadeIn) RefreshClickTipIdleScale(isInstant: true);
            if (_isFadeIn && _isOpenWanted) OpenCloseAnimActionList(true, _isFadeInForced);
        }

        //
        // 本界面有两级状态：**淡入**（显示「这里可以点」的提示）与**展开**（铺开动画动作列表让玩家挑）。
        // 三种播放器类型各取所需，故两级各有各的判定，不能共用一个「是不是 Operate」：
        //
        //   Operate      淡入 + 展开   —— 玩家滚动列表选中一条再点
        //   Random       淡入 + 展开   —— 但只有点击提示进入展开态，列表不铺开：点了就随机播，
        //                                没什么可挑的，铺开列表反而误导。提示圈的表现与 Operate 一致，
        //                                否则同样「能点」的两种播放器给出的视觉反馈会不一样。
        //   ProgressBar  两者皆无      —— 根本不接受点击
        //
        // 判定一律先判播放器非空：本类的这几个方法都是 public，外部在没有播放器时调用即空引用。
        //

        /// <summary>当前播放器是否接受玩家点击。没有播放器时视为否。</summary>
        private bool AcceptsClick => _animActionPlayerCurrent && _animActionPlayerCurrent.IsPlayerOperable;

        /// <summary>
        /// 当前播放器是否需要显示「可点击」的提示：接受玩家点击，而且此刻至少有一条满足条件的动作；随机类型的还要有次数没用完的。
        /// <para>动作全锁着的播放器点了也没反应，提示「这里能点」只会误导；解锁后由 <see cref="OnConditionInputsChanged"/> 补上淡入。</para>
        /// </summary>
        private bool CanFadeIn => AcceptsClick && _animActionContentList.Count > 0 &&
                                  (CanExpandList || _animActionPlayerCurrent.HasPlayableAnimAction(EAnimActionSelectType.Random));

        /// <summary>当前播放器是否需要铺开 动画动作列表 让玩家挑一条。没有播放器时视为否。</summary>
        private bool CanExpandList => _animActionPlayerCurrent && _animActionPlayerCurrent.IsAnimActionSelectable;

        /// <summary>
        /// 触发一个 Animator 触发器，并把其余的复位。
        /// <para>仅用于淡入淡出这一对：打开 / 关闭那一对必须<b>保留</b>已置位的淡入触发器
        /// （打开流程会先淡入再打开），故不走这里。</para>
        /// </summary>
        private void SetTriggerExclusive(int trigger)
        {
            if (!TrySetTrigger(trigger)) return;

            foreach (var other in TriggersPresent)
                if (other != trigger) animator.ResetTrigger(other);
        }

        /// <summary>
        /// 触发一个 Animator 触发器；控制器上没有该参数时返回 <c>false</c> 而不去触发。
        /// <para>Unity 的 <c>SetTrigger</c> / <c>ResetTrigger</c> 遇到不存在的参数会往控制台刷错误，
        /// 而 <c>TriggerTipOnly</c> 是后加到动作列表 UI 上的——沿用旧 UI 预制体的工程没有这个参数。</para>
        /// </summary>
        private bool TrySetTrigger(int trigger)
        {
            if (!animator) return false;

            // 激活过的不算：停用期间照样收得到，重新激活后生效
            if (_triggersPresent == null && !animator.isInitialized)
            {
                _isTriggerLost = true;
                return false;
            }

            if (System.Array.IndexOf(TriggersPresent, trigger) < 0)
            {
                if (trigger == AnimatorTriggerTipOnly && !_tipOnlyMissingWarned)
                {
                    _tipOnlyMissingWarned = true;
                    AnimSimLog.Warn(this,
                        "动作列表 UI 的 Animator 上没有 TriggerTipOnly 参数，Random(点击随机) 类型的点击提示" +
                        "将停在「已淡入但未展开」的形态，而不是与 Operate 一致的展开态。" +
                        "请更新动作列表 UI 预制体（新增 A_TipOnly 状态与同名触发器）。" +
                        $"GameObject={gameObject.name}");
                }
                return false;
            }

            animator.SetTrigger(trigger);
            // 淡入已经发出去了，不用再补：多发的那次没有人响应，会一直攒着，让之后的淡出误以为还没淡入
            if (trigger == AnimatorTriggerFadeIn) _isTriggerLost = false;
            return true;
        }

        // 触发器发出去了，动画机还没响应
        private bool IsTriggerPending(int trigger)
            => animator && System.Array.IndexOf(TriggersPresent, trigger) >= 0 && animator.GetBool(trigger);

        // 复位一个触发器；控制器上没有的不管，理由同 TrySetTrigger
        private void ResetTrigger(int trigger)
        {
            if (System.Array.IndexOf(TriggersPresent, trigger) >= 0) animator.ResetTrigger(trigger);
        }

        // 五个互斥触发器。实际存在哪些由 TriggersPresent 探测——见那里的说明。
        private static readonly int[] AnimatorTriggersAll =
        {
            AnimatorTriggerFadeIn, AnimatorTriggerFadeOut,
            AnimatorTriggerListOpen, AnimatorTriggerListClose, AnimatorTriggerTipOnly,
        };

        // 控制器上确实存在的那些触发器。null = 尚未探测成功。
        private int[] _triggersPresent;
        private bool _tipOnlyMissingWarned;
        // 有触发器因为动画机还没初始化而没发出去：绑定播放器时画布从没激活过。显示出来后由 LateUpdate 补发淡入
        private bool _isTriggerLost;

        /// <summary>
        /// <see cref="AnimatorTriggersAll"/> 中在当前控制器上<b>确实存在</b>的那些。
        /// <para>Animator 尚未初始化时不缓存结果，留到下次再探——此时 <c>parameters</c> 返回空数组，
        /// 缓存下来会让后续所有触发器都被误判为不存在。</para>
        /// </summary>
        private int[] TriggersPresent
        {
            get
            {
                if (_triggersPresent != null) return _triggersPresent;
                if (!animator || !animator.isInitialized) return System.Array.Empty<int>();

                var parameters = animator.parameters;
                var present = new List<int>(AnimatorTriggersAll.Length);
                foreach (var hash in AnimatorTriggersAll)
                    foreach (var p in parameters)
                        if (p.type == AnimatorControllerParameterType.Trigger && p.nameHash == hash)
                        {
                            present.Add(hash);
                            break;
                        }

                _triggersPresent = present.ToArray();
                return _triggersPresent;
            }
        }
        
        /// <summary>
        /// 打开或关闭 动画动作列表
        /// </summary>
        /// <param name="isOpen"></param>
        /// <param name="isForceOpen">强制打开。不判断AnimActionListPlayer的设定。</param>
        public void OpenCloseAnimActionList(bool isOpen, bool isForceOpen = false)
        {
            if (!animator) return;

            _isOpenWanted = isOpen;
            // 强制打开到此为止：玩家不挑了，光标移开或还停在上面都一样。动作全锁着的，提示也跟着消失
            if (_isFadeInForced && !isForceOpen && AcceptsClick && !_animActionPlayerCurrent.IsSelecting)
            {
                _isFadeInForced = false;
                RefreshFade();
            }

            // 打开列表
            if (isOpen)
            {
                // 【第一级：淡入】只看「是否接受玩家点击」。必须走在下面那个 _isOpen 守卫之前——
                // Random 类型永远不展开、_isOpen 恒为 false，把守卫提到方法开头会把它的淡入一起挡掉。
                // 注意这里不能用 SetTriggerExclusive——淡入刚置位的触发器必须留着，两个触发器是叠加生效的。
                // 已经淡入的，强制打开也要记下来，动作全锁上时才不会被收掉。
                if (CanFadeIn && !_isFadeIn || isForceOpen)
                    FadeAnimActionList(true, isForceOpen);

                // 【第二级：进入展开态】接受玩家点击的播放器都要走这一级——点击提示的表现
                // （放大 + 旋转）对 Operate 与 Random 必须一致，差别只在列表铺不铺开，
                // 故只是触发器不同：
                //   Operate / 强制  → TriggerListOpen  提示圈展开态 + 列表铺开
                //   Random          → TriggerTipOnly   提示圈展开态，列表保持隐藏且不吃射线
                // ProgressBar 与「没有播放器」在上一级就被 CanFadeIn 挡住，到不了这里。
                if (!CanFadeIn && !isForceOpen) return;
                // 角色隐藏着的没淡入，强制打开也一样：先记着，恢复时由 RefreshFade 补上
                if (!_isFadeIn) return;
                // 状态未变化，不重复触发
                if (_isOpen) return;

                // 触发失败（旧 UI 预制体没有 TriggerTipOnly）时不置位状态，退回「已淡入未展开」的旧表现
                if (!TrySetTrigger((CanExpandList || isForceOpen) ? AnimatorTriggerListOpen : AnimatorTriggerTipOnly))
                    return;
                // 淡入播完之前动画机不理会展开与收起，触发器都攒着。只留最后一次要的，否则淡入完两个接连生效
                ResetTrigger(AnimatorTriggerListClose);
                _isOpen = true;
                // 展开态要盖过「空闲隐藏」：否则关掉「操作点」后悬停放大会被缩放归零抵消。
                RefreshClickTipIdleScale();
            }
            // 关闭列表
            else
            {
                // 状态未变化，不重复触发关闭动画。Random 的展开态同样由这里收回——
                // 它进的是 A_TipOnly，与 A_ListOpen 一样接受 TriggerListClose。
                if (_isOpen)
                {
                    TrySetTrigger(AnimatorTriggerListClose);
                    ResetTrigger(AnimatorTriggerListOpen);
                    ResetTrigger(AnimatorTriggerTipOnly);
                    _isOpen = false;
                    // 收回展开态，重新回到「空闲隐藏」的管辖范围
                    RefreshClickTipIdleScale();
                }

                // 光标离开后停在 idle 形态（A_ListClose：提示圈缩回 1.0 倍、子物体继续慢转），
                // Operate 与 Random 一致——「这里能点」这件事在光标离开后仍要提示，不该整个消失。
                //
                // 只有**根本不接受点击**的播放器才在这里淡出。判据是 AcceptsClick 而不是 CanExpandList：
                // 后者对 Random 也为假，用它会把 Random 的提示圈一起淡掉。也不是 CanFadeIn：动作暂时全锁着的
                // 播放器本来就没淡入，在这里淡出只会把「要淡入」抹掉，解锁后提示就出不来了。ProgressBar 与「没有播放器」
                // 本就没淡入过，此处是空操作（被 FadeAnimActionList 自身的状态守卫挡掉）；真正会走到的
                // 是播放器类型在运行期从 Operate/Random 切成 ProgressBar 的场合——已淡入的提示得收掉。
                //
                // 提示圈整体的淡入淡出归 SetAnimActionPlayer 管（绑定播放器时淡入、解绑时淡出）。
                if (!AcceptsClick)
                    FadeAnimActionList(false);
            }
        }
        
        /// <summary>
        /// 设置 UI空间的位置。
        ///
        /// <para>换算基准是 <c>rectTrans</c> 的<b>父级</b>（由 <see cref="UIUtility.PositionAtWorldPos"/> 内部取），
        /// 不是 Canvas——赋的是 <c>localPosition</c>，原点得跟父级走。</para>
        /// </summary>
        /// <param name="worldPos"></param>
        public void SetToCanvasSpacePosition(Vector3 worldPos)
        {
            UIUtility.PositionAtWorldPos(rectTrans, worldPos, UICanvas, WorldCamera);
        }
        #endregion

        #region 操作提示

        // 操作提示的触发器。它们在**独立的** operationTipAnimator 上，故不进 AnimatorTriggersAll、
        // 也不走 SetTriggerExclusive / TrySetTrigger——那几样都是绑在主 animator 上的。
        private static readonly int AnimatorTriggerTipClick = Animator.StringToHash("TriggerTipClick");
        private static readonly int AnimatorTriggerTipDrag = Animator.StringToHash("TriggerTipDrag");
        private static readonly int AnimatorTriggerTipRotate = Animator.StringToHash("TriggerTipRotate");
        private static readonly int AnimatorTriggerTipPress = Animator.StringToHash("TriggerTipPress");

        private bool _operationTipMissingWarned;

        /// <summary>
        /// 按动作的操作类型播一次操作提示动画（点击 / 拖拽 / 旋转 / 按压）。
        ///
        /// <para>由 <see cref="AnimSimulatorManager"/> 在<b>玩家按下、动作真正开始</b>的那一刻调用。
        /// 刻意不放在 <c>AnimActionPlayer</c> 内部的起播汇合点上——那里也会被进度条驱动的自动播放走到，
        /// 而自动播放没有操作者，画一只手反而令人困惑。</para>
        ///
        /// <para>提示的方向跟随动作已有的配置：拖拽按 <c>actionDirectionX/Y/Z</c> 摆角度，
        /// 旋转按 <c>isAntiClockwise</c> 决定顺 / 逆时针。</para>
        /// </summary>
        public void PlayOperationTip(AnimAction animAction)
        {
            if (animAction == null) return;

            // 「操作提示」被玩家关掉：不播，也不摆方向。透明度压到 0 也能看不见，
            // 但那样动画仍在跑、方向仍在算——关掉就该是真的不做事。
            if (!_operationTipShow) return;

            // 旧 UI 预制体没有这棵子树。告警一次即可，不必每次操作都刷。
            if (!operationTipAnimator)
            {
                if (!_operationTipMissingWarned)
                {
                    _operationTipMissingWarned = true;
                    AnimSimLog.Warn(this,
                        "动作列表 UI 上没有接「操作提示 Animator」，按下动作时不会播放操作提示动画。" +
                        "请更新动作列表 UI 预制体（新增 OperationTip 子树与 AC_OperationTip 控制器）。" +
                        $"GameObject={gameObject.name}");
                }
                return;
            }

            switch (animAction.actionOperationType)
            {
                case EAnimActionOperationType.Drag:
                    ApplyTipDragDirection(animAction);
                    operationTipAnimator.SetTrigger(AnimatorTriggerTipDrag);
                    break;

                case EAnimActionOperationType.Rotate:
                    ApplyTipRotateDirection(animAction);
                    operationTipAnimator.SetTrigger(AnimatorTriggerTipRotate);
                    break;

                case EAnimActionOperationType.Press:
                    operationTipAnimator.SetTrigger(AnimatorTriggerTipPress);
                    break;

                default: // Click
                    operationTipAnimator.SetTrigger(AnimatorTriggerTipClick);
                    break;
            }
        }

        /// <summary>
        /// 把拖拽方向摆到提示上。
        ///
        /// <para>方向的算法与 <c>AnimActionPlayer.GetCursorAndActionDirection</c> 一致：
        /// <c>Quaternion.Euler(X, Y, Z) * Vector3.up</c>，即基准方向是 <b>+Y</b>——
        /// <c>tip_arrow</c> 这张图也正是朝 +Y 画的，于是 0° 就等于「向上拖」，不需要额外偏移。</para>
        ///
        /// <para><b>在屏幕空间取角度</b>，不是世界空间：旋转操作在运行期就是按屏幕空间判定的
        /// （见 <c>AnimActionPlayer.PlayAnimRotateMode</c>），提示跟着屏幕空间走才与实际手感一致；
        /// 而且 UI 本就画在屏幕上，透视相机下世界空间的角度会与玩家看到的对不上。</para>
        /// </summary>
        private void ApplyTipDragDirection(AnimAction animAction)
        {
            if (!operationTipDragRoot) return;

            float angleDeg = 0f;
            var player = _animActionPlayerCurrent;
            if (player && WorldCamera)
            {
                Vector3 dirWs = Quaternion.Euler(
                    animAction.actionDirectionX,
                    animAction.actionDirectionY,
                    animAction.actionDirectionZ) * Vector3.up;

                Vector3 originSs = WorldCamera.WorldToScreenPoint(player.transform.position);
                Vector3 targetSs = WorldCamera.WorldToScreenPoint(player.transform.position + dirWs);
                Vector2 deltaSs = (targetSs - originSs);

                // 方向在屏幕上退化成一个点（正对/背对相机）时保持默认的向上，别让 Atan2 返回随机角
                if (deltaSs.sqrMagnitude > 0.0001f)
                    angleDeg = Mathf.Atan2(deltaSs.y, deltaSs.x) * Mathf.Rad2Deg - 90f;
            }

            operationTipDragRoot.localEulerAngles = new Vector3(0f, 0f, angleDeg);
        }

        /// <summary>
        /// 把旋转方向摆到提示上。
        ///
        /// <para>逆时针时把整条轨迹按 X 镜像，手指便沿反方向走；<b>同时把手指自身再镜像一次</b>，
        /// 否则镜像会把手形翻成左手。<c>rotateModeAngleRangeMax</c> 不参与——提示固定画一段示意弧，
        /// 它只表达「往哪个方向转」，不表达「要转多少度」。</para>
        /// </summary>
        private void ApplyTipRotateDirection(AnimAction animAction)
        {
            float mirror = animAction.isAntiClockwise ? -1f : 1f;

            if (operationTipRotateRoot)
            {
                var scale = operationTipRotateRoot.localScale;
                scale.x = Mathf.Abs(scale.x) * mirror;
                operationTipRotateRoot.localScale = scale;
            }

            if (operationTipRotateFinger)
            {
                var scale = operationTipRotateFinger.localScale;
                scale.x = Mathf.Abs(scale.x) * mirror;
                operationTipRotateFinger.localScale = scale;
            }
        }

        #endregion

        #region 显示配置
        // 「操作点」是否在空闲态显示。关闭后空闲时缩到看不见，悬停展开仍照常放大。
        private bool _clickTipShowOnIdle = true;
        // 「操作提示」是否显示并播放。
        private bool _operationTipShow = true;

        // 缺组件的一次性告警旗标。照本类既有的 _tipOnlyMissingWarned / _operationTipMissingWarned 那套。
        private bool _clickTipIdleRootMissingWarned;
        private bool _operationTipCanvasGroupMissingWarned;

        // 空闲显隐的缩放时长（秒）。比展开动画（0.333 秒转一圈）短，收放不拖泥带水。
        private const float ClickTipIdleScaleDuration = 0.15f;

        /// <summary>
        /// 从管理器拉一次当前的显示配置。
        ///
        /// <para>订阅 <see cref="AnimSimulatorManager.OnUiDisplayConfigChanged"/> 而不是由管理器遍历下发，
        /// 是因为**回收进空闲池的实例不在管理器的字典里**——遍历字典会漏掉它们，等它们被复用出来
        /// 就是一个带着旧设置的僵尸。池中实例是 enabled 的，广播能覆盖到。</para>
        /// </summary>
        private void PullUiDisplayConfig()
        {
            var manager = AnimSimulatorManager.Instance;
            // 管理器尚未 Awake（Instance 不做惰性创建）时保持默认值，等它起来后的第一次广播来补。
            if (!manager) return;

            ApplyClickTipDisplay(manager.ClickTipDisplayOn, manager.ClickTipDisplayAlpha);
            ApplyOperationTipDisplay(manager.OperationTipDisplayOn, manager.OperationTipDisplayAlpha);
        }

        /// <summary>
        /// 应用「操作点」（点击提示圈）的显示配置。
        /// </summary>
        /// <param name="isShowOnIdle">空闲态是否显示。关闭时空闲缩至消失，<b>悬停放大与快速旋转不受影响</b>。</param>
        /// <param name="alpha">整个提示圈的透明度。</param>
        public void ApplyClickTipDisplay(bool isShowOnIdle, float alpha)
        {
            _clickTipShowOnIdle = isShowOnIdle;

            // 透明度是**相乘**的：A_FadeIn 会把圈图自身的 m_Color.a 压到 0.78，这里的 alpha 叠在它上面。
            // 所以滑条 1.0 = 维持现有观感，而不是「变成全不透明」。
            if (clickTipCanvasGroup)
                clickTipCanvasGroup.alpha = Mathf.Clamp01(alpha);

            RefreshClickTipIdleScale();
        }

        /// <summary>
        /// 按当前的空闲显隐设置与展开状态，重算提示圈图片的缩放。
        ///
        /// <para>展开态（<c>_isOpen</c>）一律显示——「关掉操作点」关的是空闲时的常驻提示，
        /// 不是悬停时的反馈。</para>
        ///
        /// <para>播放器自己关了点击提示（<see cref="AnimActionPlayer.ShowClickTip"/>）的例外：空闲与悬停都不显示。</para>
        /// </summary>
        /// <param name="isInstant">不做补间，当场摆好。换播放器时用。</param>
        private void RefreshClickTipIdleScale(bool isInstant = false)
        {
            bool isHiddenByPlayer = _animActionPlayerCurrent && !_animActionPlayerCurrent.ShowClickTip;

            if (!clickTipIdleRoot)
            {
                // 关着的时候没接引用才值得报：开着（默认值）时本方法什么都不需要做。
                if ((!_clickTipShowOnIdle || isHiddenByPlayer) && !_clickTipIdleRootMissingWarned)
                {
                    _clickTipIdleRootMissingWarned = true;
                    AnimSimLog.Warn(this,
                        "动作列表 UI 上没有接「点击提示 空闲缩放根节点」，关闭「操作点」显示、或播放器关掉「显示点击提示」时提示圈不会消失。" +
                        "请更新动作列表 UI 预制体（把该字段指向 CircleClickTip/ImgCircleClickTip）。" +
                        $"GameObject={gameObject.name}");
                }
                return;
            }

            float target = !isHiddenByPlayer && (_clickTipShowOnIdle || _isOpen) ? 1f : 0f;
            ToolkitTween.Kill(clickTipIdleRoot);
            if (isInstant) clickTipIdleRoot.localScale = Vector3.one * target;
            else ToolkitTween.ScaleTransform(clickTipIdleRoot, Vector3.one * target, ClickTipIdleScaleDuration);
        }

        /// <summary>
        /// 应用「操作提示」（按下时的手指提示）的显示配置。
        /// </summary>
        /// <param name="isShow">是否显示并播放。关闭后 <see cref="PlayOperationTip"/> 直接不做事。</param>
        /// <param name="alpha">整套提示的透明度。</param>
        public void ApplyOperationTipDisplay(bool isShow, float alpha)
        {
            _operationTipShow = isShow;

            if (operationTipCanvasGroup)
            {
                operationTipCanvasGroup.alpha = Mathf.Clamp01(alpha);
            }
            else if (!_operationTipCanvasGroupMissingWarned)
            {
                _operationTipCanvasGroupMissingWarned = true;
                AnimSimLog.Warn(this,
                    "动作列表 UI 上没有接「操作提示 根节点的 CanvasGroup」，操作提示的透明度设置不会生效" +
                    "（显示开关仍然有效）。请更新动作列表 UI 预制体（给 OperationTip 节点加一个 CanvasGroup）。" +
                    $"GameObject={gameObject.name}");
            }
        }
        #endregion

        #region 列表 选中项目监听
        // 是否 已订阅焦点变化事件
        private bool _isFocusListenerSubscribed;

        /// <summary>
        /// 订阅 列表焦点变化监听
        /// </summary>
        private void EnsureSubscribeFocusListener()
        {
            // 已订阅则跳过
            if (_isFocusListenerSubscribed) return;
            if (!animActionList) return;

            // 订阅 焦点变化 事件
            animActionList.OnFocusChanged += OnFocusedItemChanged;
            // 记录状态
            _isFocusListenerSubscribed = true;
        }

        /// <summary>
        /// 退订 列表焦点变化监听
        /// </summary>
        private void UnsubscribeFocusListener()
        {
            // 未订阅则跳过
            if (!_isFocusListenerSubscribed) return;

            // 退订 焦点变化 事件
            if (animActionList)
                animActionList.OnFocusChanged -= OnFocusedItemChanged;

            // 清理状态
            _isFocusListenerSubscribed = false;
        }

        /// <summary>
        /// 焦点变化 处理函数
        /// </summary>
        /// <param name="previousIndex">上一个焦点索引</param>
        /// <param name="currentIndex">当前焦点索引</param>
        private void OnFocusedItemChanged(int previousIndex, int currentIndex)
        {
            ApplySelectedAnimAction(currentIndex);
        }

        /// <summary>
        /// 把指定索引的动画动作同步为 AnimActionPlayer 的选中项。
        /// <para>按<b>数据索引</b>而非格子实例取动作：格子是限速逐帧生成的，
        /// 数据推入后当帧未必已有对应实例，按索引查数据则始终可靠。</para>
        /// <para>没有可选的动作时清空选中。</para>
        /// </summary>
        /// <param name="index">数据索引</param>
        private void ApplySelectedAnimAction(int index)
        {
            // 无关联的播放器时跳过
            if (!_animActionPlayerCurrent) return;

            // 增减条目后，列表要到本帧末才重算焦点，此刻的索引可能越界，先夹进范围
            int count = _animActionContentList.Count;
            _animActionPlayerCurrent.SetSelectedAnimAction(
                count > 0 ? _animActionContentList[Mathf.Clamp(index, 0, count - 1)].AnimAction : null);
        }
        #endregion
    }
}

