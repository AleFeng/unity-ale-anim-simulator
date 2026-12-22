using Ale.Toolkit.Runtime;
using UnityEngine;

namespace Ale.AnimSimulatorSystem
{
    /// <summary>
    /// 动画动作 UI列表项目的内容。一条动画动作在列表里所需的全部展示数据。
    /// <para>由 <see cref="UIAnimActionList"/> 从 <see cref="AnimActionPlayer"/> 组装，
    /// 喂给 <see cref="UIAnimActionScrollList"/> 作为虚拟滚动的数据源。</para>
    /// </summary>
    public class UIAnimActionListBoxContent
    {
        /// <summary>UI中显示的动作名称。直接引用动作上那一份，不复制。</summary>
        public readonly TextValue uiDisplayActionName;

        /// <summary>
        /// 动画动作 图标
        /// </summary>
        public readonly Sprite actionIcon;

        /// <summary>
        /// 动画动作
        /// </summary>
        public AnimAction AnimAction => _animAction;
        private AnimAction _animAction;
        private readonly AnimActionPlayer _animActionPlayer;

        /// <summary>是否显示新动作角标。每次读取都现查，见 <see cref="AnimSimulatorManager.IsAnimActionNew"/>。</summary>
        public bool IsNew => AnimSimulatorManager.IsAnimActionNew?.Invoke(_animActionPlayer, _animAction) ?? false;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="animAction">动画动作</param>
        /// <param name="animActionPlayer">动作所属的播放器</param>
        public UIAnimActionListBoxContent(AnimAction animAction, AnimActionPlayer animActionPlayer = null)
        {
            // 设置 关联的 动画动作
            _animAction = animAction;
            _animActionPlayer = animActionPlayer;

            // 设置 动画动作 名称
            uiDisplayActionName = animAction.uiDisplayActionName;
            // 设置 动画动作 图标
            actionIcon = _animAction.actionIcon;
        }
    }
}
