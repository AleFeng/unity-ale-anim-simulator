using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ale.AnimSimulatorSystem
{
    /// <summary>
    /// 动作进度条 UI
    /// </summary>
    public class UIActionProgressBar : UIBaseProgressBar
    {
        [Header("动作进度条")]
        [SerializeField] private Button button;

        // 当前使用的 动作进度条 配置
        private ActionProgressBarConfig _actionProgressBarConfig;
        // 本地记录每个 actionPlayConfig 已播放的次数（与 actionPlayConfigs 索引一一对应）
        private Dictionary<ActionPlayConfig, int> _dicActionPlayCounter = new Dictionary<ActionPlayConfig, int>();
        
        /// <summary>
        /// 初始化
        /// </summary>
        protected override void Awake()
        {
            base.Awake();
            
            // 注册 按钮点击事件
            if (button != null)
            {
                button.onClick.AddListener(OnButtonClick);
            }
        }

        private void OnDestroy()
        {
            AnimSimulatorManager.OnConditionInputsChanged -= RefreshAvailable;
        }

        #region 条件
        // 条件是否满足。不满足时隐藏并停止累积。
        private bool _isAvailable = true;

        // 重新判定条件，并据此显示或隐藏
        private void RefreshAvailable()
        {
            // 从未激活过的物体销毁时不会走 OnDestroy，订阅会留在静态事件上，这里自己摘掉。
            if (!this) { AnimSimulatorManager.OnConditionInputsChanged -= RefreshAvailable; return; }

            var conditions = _actionProgressBarConfig?.conditions;
            _isAvailable = conditions == null || conditions.IsEmpty ||
                           conditions.Evaluate(AnimSimulatorManager.ConditionContext).Passed;
            if (gameObject.activeSelf != _isAvailable) gameObject.SetActive(_isAvailable);

            // 动作可能解锁了，再试一次
            _autoPlayLockedPlayer = null;
        }

        /// <summary>修改 进度值。条件不满足期间不增加；消耗不受影响。</summary>
        public override void ModifyProgressValue(float valueModify)
        {
            if (valueModify > 0f && !_isAvailable) return;
            base.ModifyProgressValue(valueModify);
        }
        #endregion
        
        /// <summary>
        /// 设置信息
        /// </summary>
        /// <param name="actionProgressBarConfigNew"></param>
        /// <param name="progressValue">当前的进度值</param>
        public void SetInfo(ActionProgressBarConfig actionProgressBarConfigNew, int progressValue)
        {
            // 设置 基类信息
            SetInfo(actionProgressBarConfigNew);
            
            // 记录 配置
            _actionProgressBarConfig = actionProgressBarConfigNew;
            // 检查 配置有效性
            if (_actionProgressBarConfig == null)
            {
                _dicActionPlayCounter.Clear();
                SetProgressPercent(0f, true);
                AnimSimLog.Warn(this, "传入的 ActionProgressBarConfig 为空，请检查调用。");
                return;
            }

            // 初始化 播放计数器
            if (_actionProgressBarConfig.actionPlayConfigs != null)
            {
                foreach (var actionPlayConfig in _actionProgressBarConfig.actionPlayConfigs)
                    _dicActionPlayCounter[actionPlayConfig] = 0;
            }

            // 初始化 进度值与最大值（使 progressValueMax 生效）
            float max = Mathf.Max(1f, _actionProgressBarConfig.progressValueMax);
            InitProgressValue(progressValue, max);

            // 订阅放在这里而不是 Awake：管理器初始化时 Canvas 是隐藏的，Awake 不会执行；
            // 条件不满足又会把本物体隐藏，Awake 就永远等不到，进度条再也不会出现。
            AnimSimulatorManager.OnConditionInputsChanged -= RefreshAvailable;
            AnimSimulatorManager.OnConditionInputsChanged += RefreshAvailable;
            RefreshAvailable();
        }

        #region 存档
        // 每次读档加一。起播前后对不上，说明中途读过档，那次起播与现在的进度无关
        private int _loadVersion;

        /// <summary>读档。条件不满足、正隐藏着的也照样恢复；够自动触发门槛的，随后照常触发。</summary>
        /// <param name="progressValue">进度值，按现在的配置收进范围</param>
        /// <param name="actionPlayedCounts">各条动作播放配置已播放的次数。缺的按 0 次算</param>
        internal void LoadProgress(float progressValue, List<int> actionPlayedCounts)
        {
            InitProgressValue(ClampProgressValue(progressValue), ProgressValueMax);

            var actionPlayConfigs = _actionProgressBarConfig?.actionPlayConfigs;
            for (int i = 0; i < (actionPlayConfigs?.Length ?? 0); i++)
                _dicActionPlayCounter[actionPlayConfigs[i]] =
                    actionPlayedCounts != null && i < actionPlayedCounts.Count ? Mathf.Max(0, actionPlayedCounts[i]) : 0;

            _loadVersion++;
            _isAutoPlayPending = true;
            _autoPlayRetryTime = 0f;
        }

        /// <summary>各条动作播放配置已播放的次数，与配置的先后一致。</summary>
        internal List<int> GetActionPlayedCounts()
        {
            var actionPlayedCounts = new List<int>();
            foreach (var actionPlayConfig in _actionProgressBarConfig?.actionPlayConfigs ?? new ActionPlayConfig[0])
                actionPlayedCounts.Add(_dicActionPlayCounter.TryGetValue(actionPlayConfig, out int playedCount) ? playedCount : 0);
            return actionPlayedCounts;
        }
        #endregion

        /// <summary>
        /// 钳制 进度值：限制在 [0, 进度限制值] 内。
        /// 进度限制值 &lt;= 0 表示不限制上限。
        /// </summary>
        /// <param name="value">待钳制的进度值</param>
        /// <returns>钳制后的进度值</returns>
        protected override float ClampProgressValue(float value)
        {
            // 施加 进度限制值 上限
            if (_actionProgressBarConfig != null && _actionProgressBarConfig.progressValueLimit > 0f)
                value = Mathf.Min(value, _actionProgressBarConfig.progressValueLimit);
            // 进度值 不低于 0
            return Mathf.Max(0f, value);
        }

        /// <summary>
        /// 进度值 修改回调
        /// </summary>
        /// <param name="progressValueCurrent">当前 进度值</param>
        /// <param name="progressValueMax">最大 进度值</param>
        protected override void OnProgressValueModified(float progressValueCurrent, float progressValueMax)
        {
            base.OnProgressValueModified(progressValueCurrent, progressValueMax);
            
            // 只记下来，由 TickAutoPlay 触发：此刻往往正处在某个动作加进度的半途，当场起播会顶掉它
            _isAutoPlayPending = true;
        }

        #region 自动触发
        // 起播失败后隔多久才能再试（秒）。进度可能逐帧在涨，动画名写错时不隔开会每帧警告一条
        private const float AutoPlayRetryInterval = 1f;

        // 进度变过，还没试过自动触发
        private bool _isAutoPlayPending;
        // 早于此时刻不再试
        private float _autoPlayRetryTime;
        // 要自动触发、动作却全锁着的播放器。条件变化时清空，换了播放器也对不上，那时再判定
        private AnimActionPlayer _autoPlayLockedPlayer;

        /// <summary>
        /// 自动触发。由管理器每帧调用——本物体可能是隐藏的，自己的 Update 不会执行。
        /// <para>够门槛而播放器正忙、不在场，或动作全锁着时一直等着；试过一次没播成的，等进度再变才重试。</para>
        /// </summary>
        internal void TickAutoPlay(AnimSimulatorManager manager)
        {
            if (!_isAutoPlayPending || !_isAvailable || Time.time < _autoPlayRetryTime) return;

            // 消耗值最大且可播放的 动画动作播放配置
            bool canPlay = GetAnimActionConfigMaxConsumeCanPlay(out var actionPlayConfig, EAnimActionPlayType.Auto);
            AnimActionPlayer animActionPlayer = null;
            if (canPlay)
            {
                if (!manager.CanAutoPlay(actionPlayConfig.actionPlayerName, out animActionPlayer)) return;
                // 全锁着的不逐帧判定
                if (animActionPlayer == _autoPlayLockedPlayer) return;
                if (animActionPlayer.GetAnimActionsMeetConditions().Count == 0)
                {
                    _autoPlayLockedPlayer = animActionPlayer;
                    return;
                }
            }

            _isAutoPlayPending = false;
            if (!canPlay) return;

            // 播成时在开始回调里清零
            _autoPlayRetryTime = Time.time + AutoPlayRetryInterval;
            float progressValuePrev = ProgressValueCurrent;
            int loadVersion = _loadVersion;
            PlayAnimAction(actionPlayConfig);
            // 进度没有减少（消耗配成 0，或动作又加回来了）时不接着触发，否则会没完没了地连播
            if (loadVersion == _loadVersion && ProgressValueCurrent >= progressValuePrev) _isAutoPlayPending = false;
            // 没播成，而且被顶掉的动作在完成回调里结束了模拟器，或换了角色：留到重新开始、新角色出现后
            if (_autoPlayRetryTime > 0f && !(manager.IsAnimSimulatorStarted && animActionPlayer && animActionPlayer.isActiveAndEnabled))
                _isAutoPlayPending = true;
        }
        #endregion

        /// <summary>
        /// 按钮点击事件
        /// </summary>
        private void OnButtonClick()
        {
            // 检查 配置有效性
            // 尝试播放 消耗值最大且可播放的 动画动作播放配置。手动播放
            if (GetAnimActionConfigMaxConsumeCanPlay(out var actionPlayConfig, EAnimActionPlayType.Manual))
                PlayAnimAction(actionPlayConfig);
        }

        #region 播放动作
        /// <summary>
        /// 获取 消耗值最大且可播放的 动画动作播放配置
        /// </summary>
        /// <param name="selectedActionPlayConfig"></param>
        /// <param name="animActionPlayType"></param>
        /// <returns></returns>
        private bool GetAnimActionConfigMaxConsumeCanPlay
        (
            out ActionPlayConfig selectedActionPlayConfig, 
            EAnimActionPlayType animActionPlayType
        )
        {
            selectedActionPlayConfig = null;
            // 检查 配置有效性
            if (_actionProgressBarConfig == null || _actionProgressBarConfig.actionPlayConfigs == null) return false;
            // 遍历检查 所有动作播放配置
            for (int i = 0; i < _actionProgressBarConfig.actionPlayConfigs.Length; i++)
            {
                // 获取 当前动作播放配置
                var actionPlayConfig = _actionProgressBarConfig.actionPlayConfigs[i];
                if (actionPlayConfig == null) continue;
                // 检查 播放类型 是否匹配
                if (actionPlayConfig.animActionPlayType != animActionPlayType) continue;
                // 检查 是否可播放
                if (CheckAnimActionCanPlay(actionPlayConfig))
                {
                    // 选择 消耗值最大 的配置
                    if (selectedActionPlayConfig == null ||
                        actionPlayConfig.progressValueConsumed >= selectedActionPlayConfig.progressValueConsumed)
                    {
                        // 记录 选中的配置
                        selectedActionPlayConfig = actionPlayConfig;
                    }
                }
            }
            
            return selectedActionPlayConfig != null;
        }
        
        /// <summary>
        /// 检查 动画动作 是否可播放
        /// </summary>
        /// <param name="actionPlayConfig"></param>
        /// <returns></returns>
        private bool CheckAnimActionCanPlay(ActionPlayConfig actionPlayConfig)
        {
            // 检查 是否已经达到 最大播放次数（0表示不限制）
            if (actionPlayConfig.actionPlayCount > 0)
            {
                // 获取 已播放次数
                if (_dicActionPlayCounter.TryGetValue(actionPlayConfig, out int playedCount))
                {
                    // 已达到最大播放次数，跳过
                    if (playedCount >= actionPlayConfig.actionPlayCount) return false;
                }
            }
            // 检查 进度值 是否达到要求
            if (ProgressValueCurrent >= actionPlayConfig.progressValueRequired - ProgressEpsilon)
                return true;

            return false;
        }
        
        /// <summary>
        /// 播放 动画动作
        /// </summary>
        /// <param name="actionPlayConfig"></param>
        /// <returns></returns>
        private void PlayAnimAction(ActionPlayConfig actionPlayConfig)
        {
            // 检查 进度值 是否达到要求
            if (CheckAnimActionCanPlay(actionPlayConfig))
            {
                // AnimActionPlayer 由管理器按名字查找与驱动，没有管理器则整段无从执行。
                var manager = AnimSimulatorManager.Instance;
                if (!manager)
                {
                    AnimSimLog.Warn(this, "场景中没有 AnimSimulatorManager，无法播放动画动作。");
                    return;
                }

                // 获取 选择类型
                EAnimActionSelectType actionSelectType = actionPlayConfig.animActionSelectType;

                // 判断 播放类型
                switch (actionPlayConfig.animActionPlayType)
                {
                    case EAnimActionPlayType.Auto:
                        // Auto自动 模式下，选择类型不能是 手动选择。
                        if (actionPlayConfig.animActionSelectType == EAnimActionSelectType.Select)
                            // 强制改为 随机选择
                            actionSelectType = EAnimActionSelectType.Random;
                        break;
                    case EAnimActionPlayType.Manual:
                        // 将AnimActionPlayer移动到鼠标的位置。
                        manager.MoveAnimActionPlayerToCursor(actionPlayConfig.actionPlayerName);
                        break;
                }

                int loadVersion = _loadVersion;
                // 自动播放动作
                manager.PlayAnimActionPlayerByType
                (
                    actionPlayConfig.actionPlayerName,
                    actionSelectType,
                    (animActionPlayer) =>
                    {
                        if (!animActionPlayer)
                        {
                            AnimSimLog.Warn(this, $"无法找到名为 {actionPlayConfig.actionPlayerName} 的 AnimActionPlayer，请检查配置。");
                            return;
                        }
                        
                        // 被顶掉的动作在完成回调里读了档的，不能扣新存档的进度
                        if (loadVersion != _loadVersion) return;

                        _autoPlayRetryTime = 0f;
                        // 累计 播放次数。要赶在消耗之前：消耗会发出通知，外部可能就在那时存档
                        if (!_dicActionPlayCounter.TryAdd(actionPlayConfig, 1))
                            _dicActionPlayCounter[actionPlayConfig] += 1;
                        // 消耗 进度值
                        ModifyProgressValue(-actionPlayConfig.progressValueConsumed);
                    },
                    () => CheckAnimActionCanPlay(actionPlayConfig)
                );
            }
        }
        #endregion
    }
}