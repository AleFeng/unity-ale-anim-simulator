using System;
using Ale.Toolkit.Runtime;
using UnityEngine;
using TMPro;

namespace Ale.AnimSimulatorSystem
{
    /// <summary>
    /// 等级进度条 UI
    /// </summary>
    public class UILevelProgressBar : UIBaseProgressBar
    {
        [Header("等级进度条")]
        [Tooltip("文字 等级数字")]
        [SerializeField] private TextMeshProUGUI txtLevelNumber;
        [Tooltip("文字 等级数字前的「等级:」（可选）")]
        [SerializeField] private TMP_Text txtLevel;
        [Tooltip("「等级:」的内容：填纯文本；启用本地化后还可另选多语言条目。两者都没填时保留文本框原有文字。")]
        [SerializeField] private TextValue uiDisplayLevel = new TextValue();

        /// <summary>按当前语言重取进度条名称与「等级:」。</summary>
        protected override void RefreshDisplayName()
        {
            base.RefreshDisplayName();
            if (!txtLevel || uiDisplayLevel == null) return;
            var text = uiDisplayLevel.ResolveText();
            if (!string.IsNullOrEmpty(text)) txtLevel.text = text;
        }

        // 当前使用的 等级进度条 配置
        private LevelProgressBarConfig _levelProgressBarConfig;
        
        /// <summary>
        /// 当前 等级数
        /// </summary>
        public int LevelNumber => _levelNumber;
        private int _levelNumber = -1;
        
        /// <summary>
        /// 事件 等级数字 变更
        /// </summary>
        public event Action<UILevelProgressBar, int> OnLevelNumberChanged;
        
        /// <summary>
        /// 设置信息
        /// </summary>
        /// <param name="levelProgressBarConfigNew">等级进度条 配置</param>
        /// <param name="levelNumber">当前 等级数</param>
        /// <param name="expCurrent">当前 经验值</param>
        public void SetInfo(LevelProgressBarConfig levelProgressBarConfigNew, int levelNumber,  int expCurrent)
        {
            if (levelProgressBarConfigNew == null)
            {
                AnimSimLog.Warn(this, "传入的 LevelProgressBarConfig 为空，请检查调用。");
                return;
            }
            
            // 设置 基类信息
            SetInfo(levelProgressBarConfigNew);
            
            // 记录 配置。上面已在入口判过空并 return，这里不必再判一次
            // ——原先那段重复判空不可达，日志文案还与入口那条一字不差。
            _levelProgressBarConfig = levelProgressBarConfigNew;

            // 设置 等级数字
            SetLevelNumber(levelNumber);

            // 升级曲线由管理器提供，没有管理器就算不出升级所需经验值。
            var manager = AnimSimulatorManager.Instance;
            if (!manager)
            {
                AnimSimLog.Warn(this, "场景中没有 AnimSimulatorManager，无法取得升级所需经验值。");
                return;
            }

            // 获取 升级所需经验值
            int expRequire = manager.GetExpRequireForLevel(_levelProgressBarConfig, levelNumber);
            // 设置 当前经验值 与 最大经验值
            InitProgressValue(expCurrent, expRequire);
        }
        
        /// <summary>
        /// 设置 等级数
        /// </summary>
        /// <param name="levelNumber"></param>
        private void SetLevelNumber(int levelNumber = -1)
        {
            // 设置 等级数字
            if (levelNumber >= 0 && levelNumber != _levelNumber)
            {
                // 更新 等级数字
                _levelNumber = levelNumber;
                // 刷新 等级数字UI显示
                if (txtLevelNumber != null)
                    txtLevelNumber.text = _levelNumber.ToString();
                // 触发 等级数字 变更 事件。读档不算升级：外部可能在这个事件里发奖励，会重复发
                if (!_isLoadingSave) OnLevelNumberChanged?.Invoke(this, _levelNumber);
            }
        }

        // 是否 正在读档
        private bool _isLoadingSave;

        // 最大等级：达到后视为满级，不再升级
        private int LevelMax => _levelProgressBarConfig?.levelMax ?? int.MaxValue;

        /// <summary>读档。等级与经验都按现在的配置收进范围，经验够升级的照常升级。</summary>
        internal void LoadProgress(AnimSimulatorManager manager, int levelNumber, float expCurrent)
        {
            _isLoadingSave = true;
            try
            {
                SetLevelNumber(Mathf.Clamp(levelNumber, 0, LevelMax));
                InitProgressValue(ClampProgressValue(expCurrent), manager.GetExpRequireForLevel(_levelProgressBarConfig, _levelNumber));
                OnProgressValueModified(ProgressValueCurrent, ProgressValueMax);
            }
            finally { _isLoadingSave = false; }
        }
        
        /// <summary>经验以 0 为下限：减到 0 为止，不欠账，也不降级。</summary>
        protected override float ClampProgressValue(float value) => Mathf.Max(0f, value);

        /// <summary>
        /// 进度值 被修改
        /// </summary>
        /// <param name="expCurrent">当前 经验值</param>
        /// <param name="expRequire">最大 经验值</param>
        protected override void OnProgressValueModified(float expCurrent, float expRequire)
        {
            base.OnProgressValueModified(expCurrent, expRequire);

            // 未达到升级所需经验，直接返回（进度条已由基类更新）
            if (expCurrent < expRequire - ProgressEpsilon) return;

            // 到这里说明确实要结算升级，而升级曲线由管理器提供。在循环外取一次并判空——
            // 若放进循环里退化为 expRequire = 0，会被下方的「所需经验不可小于等于 0」误报为配置错误。
            var manager = AnimSimulatorManager.Instance;
            if (!manager)
            {
                AnimSimLog.Warn(this, "场景中没有 AnimSimulatorManager，无法计算升级所需经验值，已跳过本次升级结算。");
                return;
            }

            int levelMax = LevelMax;
            int levelNumberNew = _levelNumber;
            while (expCurrent >= expRequire - ProgressEpsilon)
            {
                if (expRequire <= 0)
                {
                    AnimSimLog.Warn(this, "升级所需经验值 不可小于等于0，请检查设置。");
                    break;
                }

                // 已达最大等级：满级，清空溢出经验、进度条显示为满，并停止升级
                if (levelNumberNew >= levelMax)
                {
                    levelNumberNew = levelMax;
                    expCurrent = expRequire;
                    break;
                }

                // 消耗 升级所需经验值
                expCurrent = Mathf.Max(0f, expCurrent - expRequire);
                // 升级
                levelNumberNew += 1;
                // 获取新的升级所需经验值（按升级后的等级计算）
                expRequire = manager.GetExpRequireForLevel(_levelProgressBarConfig, levelNumberNew);
            }
            // 设置 当前经验值 与 最大经验值。要赶在等级变更事件之前：外部在事件里存档时，等级与经验得对得上
            InitProgressValue(expCurrent, expRequire);
            // 更新 等级数
            SetLevelNumber(levelNumberNew);
        }
    }
}