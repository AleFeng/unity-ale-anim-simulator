using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Ale.AnimSimulatorSystem.Tests
{
    /// <summary>
    /// 测试用假后端：不依赖任何动画运行时，只把基类下发的指令按先后记进 <see cref="Log"/>。
    /// <para>记录格式：<c>Play:渲染器:轨道:动画</c>、<c>Resume:渲染器:轨道:动画</c>、<c>Stop:渲染器:轨道</c>、
    /// <c>Clear:渲染器</c>、<c>Alpha:渲染器:值</c>。</para>
    /// </summary>
    public sealed class FakeAnimator : AnimatorBase
    {
        /// <summary>全部记录（含透明度写入）。</summary>
        public readonly List<string> Log = new List<string>();

        /// <summary>只看起播、恢复、停止、清除。淡入淡出逐帧写透明度，断言次序时用这个。</summary>
        public List<string> Calls => Log.Where(x => !x.StartsWith("Alpha:")).ToList();

        /// <summary>当作不存在的动画名：起播失败并警告一条、时长为 -1。</summary>
        public readonly HashSet<string> MissingAnims = new HashSet<string>();

        /// <summary>动画存在，但后端播不出来（例如缺组件）。</summary>
        public bool FailPlay;

        /// <summary>清掉某个渲染器的动画时触发。Spine 后端会在这时同步发结束事件。</summary>
        public Action OnClear;

        /// <summary>某条动画起播时触发，参数是动画名。Spine 后端会在这时同步发开始事件。</summary>
        public Action<string> OnPlay;

        /// <summary>每条动画的时长（秒）。</summary>
        public float Duration = 0.1f;

        /// <summary>淡入淡出的时长（秒），默认 0.02。要看淡到一半的样子时调长。</summary>
        public float FadeDuration { set => animFadeDuration = value; }

        /// <summary>第一个带专用渲染器的状态所用的渲染器。</summary>
        public Component Part => _part;

        /// <summary>默认渲染器（名为 body 的子物体）。</summary>
        public Component Body => _body;

        [SerializeField] private Component _body; // 序列化：充当预制体时随实例化一起复制
        [SerializeField] private Component _part;
        private FAnimStateData[] _states;
        private readonly Dictionary<Component, float> _alphas = new Dictionary<Component, float>();
        private readonly Dictionary<(Component, int), float> _progress = new Dictionary<(Component, int), float>();

        /// <summary>
        /// 建一个假角色。状态表在 <c>Awake</c> 时读取，所以只能在创建时给。
        /// 初始状态列表为空；状态要用专用渲染器时传 <see cref="NewRenderer"/> 的结果。
        /// <para><c>Start</c> 之前加的状态要等到 <c>Start</c> 才应用，用例要看结果时先等一帧。</para>
        /// </summary>
        public static FakeAnimator Create(params FAnimStateData[] states) => Create(false, states);

        /// <summary>同上，另可指定是否「初始化时显示」。</summary>
        public static FakeAnimator Create(bool isDisplayOnInit, params FAnimStateData[] states) => Create(isDisplayOnInit, false, states);

        /// <summary>同上，另可指定默认渲染器是不是与动画组件同体（同体的不能停用）。</summary>
        public static FakeAnimator Create(bool isDisplayOnInit, bool isBodySelf, params FAnimStateData[] states)
        {
            var go = new GameObject("FakeActor");
            go.SetActive(false);
            var body = isBodySelf ? go.transform : NewRenderer("body");
            if (!isBodySelf) body.transform.SetParent(go.transform);
            foreach (var state in states)
                if (state.renderer) state.renderer.transform.SetParent(go.transform);

            var animator = go.AddComponent<FakeAnimator>();
            animator._part = Array.Find(states, x => x.renderer).renderer;
            animator._body = body;
            animator._states = states;
            animator.StateInitList = Array.Empty<string>();
            animator.animFadeDuration = 0.02f;
            animator.isDisplayOnInit = isDisplayOnInit;
            go.SetActive(true);
            return animator;
        }

        /// <summary>建一个渲染器替身，名字会出现在记录里。</summary>
        public static Component NewRenderer(string name) => new GameObject(name).transform;

        /// <summary>某渲染器当前的透明度。</summary>
        public float AlphaOf(Component renderer) => GetRendererAlpha(renderer);

        /// <summary>应用到身上的皮肤（不含基础皮肤），按叠加顺序。任何非空名字都算存在。</summary>
        public string[] Worn = Array.Empty<string>();

        protected override bool HasSkin(string skinName) => !string.IsNullOrEmpty(skinName);

        protected override void ApplySkins(IReadOnlyList<string> baseSkinNames, IReadOnlyList<string> applySkinNames)
            => Worn = applySkinNames.ToArray();

        protected override Component ResolveDefaultRenderer() => Body;

        protected override IEnumerable<FAnimStateData> EnumerateStateDatas()
            // 实例化出来的副本带不过状态表，给两个默认的：idle 用默认渲染器，ride 用专用的
            => _states ?? new[] { new FAnimStateData { stateName = "idle" }, new FAnimStateData { stateName = "ride", renderer = _part } };

        protected override bool PlayAnimOnRenderer(Component rendererParam, AnimData animData, int trackIndex)
        {
            if (FailPlay || MissingAnims.Contains(animData.animName))
            {
                AnimSimLog.Warn(this, $"假后端播不出动画 '{animData.animName}'");
                return false;
            }
            Log.Add($"Play:{rendererParam.name}:{trackIndex}:{animData.animName}");
            _progress[(rendererParam, trackIndex)] = animData.isReverse ? 1f : 0f; // 与三个后端一致：反向从结尾起
            OnPlay?.Invoke(animData.animName);
            return true;
        }

        protected override void StopAnimOnRenderer(Component rendererParam, int trackIndex, AnimData resumeAnimData)
        {
            if (resumeAnimData != null)
            {
                Log.Add($"Resume:{rendererParam.name}:{trackIndex}:{resumeAnimData.animName}");
                _progress[(rendererParam, trackIndex)] = resumeAnimData.isReverse ? 1f : 0f;
                return;
            }
            Log.Add($"Stop:{rendererParam.name}:{trackIndex}");
            _progress.Remove((rendererParam, trackIndex));
        }

        protected override void ClearRendererAnim(Component rendererParam)
        {
            Log.Add($"Clear:{rendererParam.name}");
            foreach (var key in _progress.Keys.Where(k => k.Item1 == rendererParam).ToList())
                _progress.Remove(key);
            OnClear?.Invoke();
        }

        protected override float GetAnimDuration(Component rendererParam, string animName)
            => MissingAnims.Contains(animName) ? -1f : Duration;

        protected override float GetRendererAlpha(Component rendererParam)
            => _alphas.TryGetValue(rendererParam, out var alpha) ? alpha : 1f;

        protected override void SetRendererAlpha(Component rendererParam, float alpha)
        {
            _alphas[rendererParam] = alpha;
            Log.Add($"Alpha:{rendererParam.name}:{alpha.ToString("0.##", CultureInfo.InvariantCulture)}");
        }

        protected override float GetAnimProgressOnRenderer(Component rendererParam, int trackIndex)
            => _progress.TryGetValue((rendererParam, trackIndex), out var progress) ? progress : 0f;

        protected override bool SetAnimProgressOnRenderer(Component rendererParam, int trackIndex, float progress)
        {
            if (!_progress.ContainsKey((rendererParam, trackIndex))) return false;
            _progress[(rendererParam, trackIndex)] = progress;
            return true;
        }
    }
}
