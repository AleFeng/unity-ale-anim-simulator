using Ale.Toolkit.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ale.AnimSimulatorSystem
{
    public class UIBaseProgressBar : MonoBehaviour
    {
        [Header("UI组件")]
        [Tooltip("文本：进度条名称。内容取自配置的「UI中显示的名称」。")]
        [SerializeField] private TMP_Text txtName;
        [Tooltip("滑动条 经验进度")]
        [SerializeField] private Slider sliderProgress;

        // 进度值逐帧用小数累加，凑满时可能差一点点
        protected const float ProgressEpsilon = 0.001f;

        // 进度条 配置
        private ProgressBarConfig _progressBarConfig;

        /// <summary>
        /// 初始化
        /// </summary>
        protected virtual void Awake()
        {

        }

        protected virtual void OnEnable()
        {
            AnimLocale.OnLocaleChanged += RefreshDisplayName;
            RefreshDisplayName(); // 隐藏期间可能切换过语言
        }
        protected virtual void OnDisable() { AnimLocale.OnLocaleChanged -= RefreshDisplayName; }

        /// <summary>按当前语言重取一次名称。语言切换时由 <see cref="AnimLocale"/> 触发。</summary>
        protected virtual void RefreshDisplayName()
        {
            if (!txtName) return;
            txtName.text = _progressBarConfig != null && _progressBarConfig.uiDisplayName != null
                ? _progressBarConfig.uiDisplayName.ResolveText()
                : string.Empty;
        }

        /// <summary>
        /// 设置信息
        /// </summary>
        /// <param name="progressBarConfigNew">进度条配置</param>
        protected void SetInfo(ProgressBarConfig progressBarConfigNew)
        {
            // 记录 配置
            _progressBarConfig = progressBarConfigNew;
            if (_progressBarConfig == null)
            {
                AnimSimLog.Warn(this, "传入的 ProgressBarConfig 为空，请检查调用。");
                return;
            }

            // 设置 名称
            RefreshDisplayName();
        }

        #region 进度条
        #region 设置 进度值
        /// <summary>
        /// 当前 进度值
        /// </summary>
        public float ProgressValueCurrent => _progressValueCurrent;
        private float _progressValueCurrent;
        /// <summary>
        /// 最大 进度值
        /// </summary>
        public float ProgressValueMax => _progressValueMax;
        private float _progressValueMax = 100;
        
        /// <summary>
        /// 初始化 进度值
        /// </summary>
        /// <param name="progressValue">当前 进度值</param>
        /// <param name="progressValueMax">最大 进度值</param>
        protected void InitProgressValue(float progressValue, float progressValueMax)
        {
            // 设置 进度值
            _progressValueCurrent = progressValue;
            // 设置 最大值
            _progressValueMax = progressValueMax;
            
            // 设置 进度百分比。最大值为0时按满值处理，避免除零。
            SetProgressPercent(_progressValueMax > 0f ? _progressValueCurrent / _progressValueMax : 1f, true);
        }
        
        /// <summary>
        /// 修改 进度值
        /// </summary>
        /// <param name="valueModify">增加或减少的进度值。</param>
        public virtual void ModifyProgressValue(float valueModify)
        {
            // 修改 进度值
            _progressValueCurrent += valueModify;
            // 钳制 进度值（子类可覆盖，例如动作进度条的上限限制）
            _progressValueCurrent = ClampProgressValue(_progressValueCurrent);
            // 设置 进度百分比。最大值为0时按满值处理，避免除零。
            SetProgressPercent(_progressValueMax > 0f ? _progressValueCurrent / _progressValueMax : 1f);

            // 调用 进度值修改回调
            OnProgressValueModified(_progressValueCurrent, _progressValueMax);

            // 进度条读数是动作解锁条件的输入，改完广播一次让使用方重新求值。
            // 等级变化也走这条路——升级结算是由进度值变化触发的。
            AnimSimulatorManager.NotifyConditionInputsChanged();
        }

        /// <summary>
        /// 钳制 进度值。基类不做限制，子类可覆盖以施加上下限。
        /// </summary>
        /// <param name="value">待钳制的进度值</param>
        /// <returns>钳制后的进度值</returns>
        protected virtual float ClampProgressValue(float value) => value;

        /// <summary>
        /// 进度值 修改回调
        /// </summary>
        /// <param name="progressValueCurrent">当前 进度值</param>
        /// <param name="progressValueMax">最大 进度值</param>
        protected virtual void OnProgressValueModified(float progressValueCurrent, float progressValueMax)
        {
            
        }
        #endregion

        #region 设置 进度百分比
        [Tooltip("滑动条 数值平滑过渡的基础时长（秒）：实际时长会根据变化幅度进行调整。")]
        [SerializeField] private float sliderTweenBaseDuration = 0.5f;
        
        // 平滑过渡 slider 值的补间句柄
        private ToolkitTweenHandle _sliderTweenHandle;

        /// <summary>
        /// 设置 进度百分比
        /// </summary>
        /// <param name="progressPercent">进度百分比</param>
        /// <param name="isImmediate">立即设置</param>
        protected void SetProgressPercent(float progressPercent, bool isImmediate = false)
        {
            if (!sliderProgress) return;

            // 限制 进度百分比 在[0,1]
            progressPercent = Mathf.Clamp01(progressPercent);

            // 记录 起始值
            float progressPercentStart = sliderProgress.value;

            // 无论立即设置还是重新过渡，都先打断在途的那次
            _sliderTweenHandle.Kill();

            // 立即设置，或起止几乎相等：直接写目标值
            if (isImmediate || Mathf.Approximately(progressPercentStart, progressPercent))
            {
                sliderProgress.value = progressPercent;
                return;
            }

            // 计算 过渡时长：变化幅度越大越久
            float modify = Mathf.Abs(progressPercent - progressPercentStart);
            float duration = Mathf.Clamp(
                sliderTweenBaseDuration * (0.6f + modify), sliderTweenBaseDuration * 0.1f, sliderTweenBaseDuration * 2f);

            // 缓动刻意手写在回调里、而不是交给 EToolkitEase：原先用的是 OutCubic（1-(1-t)^3），
            // 而 toolkit 只提供到 Quad 一档，换成 OutQuad 手感会变。让补间走线性、曲线仍在此处施加，
            // 观感与改造前完全一致。
            // unscaled: false —— 原先用的是 Time.deltaTime（受 timeScale 影响），保持一致。
            _sliderTweenHandle = ToolkitTween.To(
                0f, 1f, duration,
                t =>
                {
                    if (!sliderProgress) return;
                    float eased = 1f - Mathf.Pow(1f - t, 3f); // 先快后慢（f(t) = 1 - (1 - t)^3）
                    sliderProgress.value = Mathf.Lerp(progressPercentStart, progressPercent, eased);
                },
                EToolkitEase.Linear, unscaled: false,
                onComplete: () =>
                {
                    // 确保 最终值正确
                    if (sliderProgress) sliderProgress.value = progressPercent;
                    _sliderTweenHandle = default;
                },
                // owner 传 this：组件销毁后补间自动作废，不再向已失效的 Slider 写值
                owner: this);
        }
        #endregion
        #endregion
    }
}