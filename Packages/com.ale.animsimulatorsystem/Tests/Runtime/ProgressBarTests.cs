using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Ale.Condition;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Ale.AnimSimulatorSystem.Tests
{
    /// <summary>条件与进度条：动作列表的选中项、消耗后的刷新、自动触发、等级条下限、不显示的分组。</summary>
    public class ProgressBarTests
    {
        private AnimSimulatorConfig _config;
        private GameObject _templates;
        private AnimSimulatorManager _manager;
        private FakeAnimator _animator;
        private readonly List<string> _logs = new List<string>();
        private readonly List<string> _started = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<AnimSimulatorConfig>();
            // 模板挂在不激活的节点下，充当预制体
            _templates = new GameObject("Templates");
            _templates.SetActive(false);
            _logs.Clear();
            _started.Clear();
            Application.logMessageReceived += RecordLog;
            AnimActionPlayer.OnAnimActionStarted += RecordStart;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= RecordLog;
            AnimActionPlayer.OnAnimActionStarted -= RecordStart;
            if (_animator) Object.DestroyImmediate(_animator.gameObject);
            if (_manager) Object.DestroyImmediate(_manager.gameObject);
            Object.DestroyImmediate(_templates);
            Object.DestroyImmediate(_config);
        }

        private void RecordLog(string message, string stackTrace, LogType type)
        {
            if (type != LogType.Log) _logs.Add(message);
        }

        private void RecordStart(AnimActionPlayer player, AnimAction action) => _started.Add(action.animName);

        #region 搭建

        internal static void Set(object target, string field, object value)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var info = type.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (info == null) continue;
                info.SetValue(target, value);
                return;
            }
            Assert.Fail($"没有字段 {field}");
        }

        internal static RectTransform NewRect(string name, Transform parent, float width = 100f, float height = 100f)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        // 建管理器。进度条界面只有一个名为 main 的分组
        private void CreateManager(bool withActionList = false)
        {
            _manager = CreateManager(_config, _templates.transform, withActionList);
            _logs.Clear();
        }

        internal static AnimSimulatorManager CreateManager(AnimSimulatorConfig config, Transform templates, bool withActionList)
        {
            var view = NewRect("View", templates).gameObject.AddComponent<UIProgressBarView>();
            Set(view, "uiGroups", new[]
                { new UIProgressBarView.FUiGroup { uiGroupName = "main", uiGroupRoot = NewRect("Main", view.transform) } });
            config.uiProgressBarViewPrefab = view;
            config.uiLevelProgressBarDefault = NewRect("LevelBar", templates).gameObject.AddComponent<UILevelProgressBar>();
            config.levelExpCurveConfigsDefault = new[] { new ExpCurveConfig { expBase = 100, expGrowthRate = 0f } };
            var actionBar = NewRect("ActionBar", templates).gameObject.AddComponent<UIActionProgressBar>();
            Set(actionBar, "button", actionBar.gameObject.AddComponent<Button>());
            config.uiActionProgressBarDefault = actionBar;
            if (withActionList) config.uiAnimActionListPrefab = CreateActionListTemplate(templates);

            var go = new GameObject("FakeManager");
            go.SetActive(false);
            var manager = go.AddComponent<AnimSimulatorManager>();
            Set(manager, "animSimulatorConfig", config);
            Set(manager, "uiProgressBarViewRoot", NewRect("BarRoot", go.transform));
            Set(manager, "uiAnimActionListRoot", NewRect("ListRoot", go.transform));
            go.SetActive(true);
            manager.StartAnimSimulator(); // 没开始时不自动触发
            return manager;
        }

        // 视口高 150、行高 50，焦点线在正中
        private static UIAnimActionList CreateActionListTemplate(Transform templates)
        {
            var cell = NewRect("Cell", templates, 100f, 50f).gameObject.AddComponent<UIAnimActionListBox>();
            var root = NewRect("ActionList", templates);
            var scroll = NewRect("Scroll", root, 100f, 150f);
            var viewport = NewRect("Viewport", scroll, 100f, 150f);
            var content = NewRect("Content", viewport);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 1f);
            var scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.viewport = viewport;
            scrollRect.content = content;
            scrollRect.horizontal = false;
            var list = scroll.gameObject.AddComponent<UIAnimActionScrollList>();
            list.cellPrefab = cell;
            list.scrollRect = scrollRect;
            list.content = content;
            list.spawnPerSecond = 0f; // 与演示预制体一致：当场生成格子
            var actionList = root.gameObject.AddComponent<UIAnimActionList>();
            Set(actionList, "animActionList", list);
            return actionList;
        }

        internal static ActionProgressBarConfig ActionBar(string name, params ActionPlayConfig[] plays)
            => new ActionProgressBarConfig { progressName = name, uiGroupName = "main", actionPlayConfigs = plays };

        internal static ActionPlayConfig Play(EAnimActionPlayType type, float required = 60f, float consumed = 50f)
            => new ActionPlayConfig
            {
                actionPlayerName = "fake", animActionPlayType = type, animActionSelectType = EAnimActionSelectType.Order,
                progressValueRequired = required, progressValueConsumed = consumed,
            };

        internal static AnimAction Action(string animName, EAnimActionOperationType type = EAnimActionOperationType.Click)
            => new AnimAction { actionName = animName, animName = animName, actionOperationType = type };

        // 条件：进度条的进度值大于等于 value
        internal static ConditionExpression Need(string progressName, float value)
        {
            var progress = new ConditionParam("progress", ConditionParamType.String);
            progress.SetString(progressName);
            var required = new ConditionParam("value", ConditionParamType.Float);
            required.SetFloat(value);
            var item = new ConditionItem("AnimSim.ActionProgress") { parameters = { progress, required } };
            return new ConditionExpression { groups = { new ConditionGroup { items = { item } } } };
        }

        internal static AnimAction LockedAction(string animName, string progressName, float value)
        {
            var action = Action(animName);
            Set(action, "conditions", Need(progressName, value));
            return action;
        }

        private AnimActionPlayer CreatePlayer(params AnimAction[] actions)
        {
            _animator = FakeAnimator.Create();
            return FakeActionPlayer.Create(_animator, actions);
        }

        private void PlayBusy(AnimActionPlayer player, AnimAction action)
        {
            player.SetSelectedAnimAction(action);
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
        }

        private float Value(string progressName)
        {
            Assert.IsTrue(_manager.TryGetProgressValue(progressName, out var value));
            return value;
        }

        internal static IEnumerator WaitUntil(Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "等待超时");
        }

        internal static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        #endregion

        #region 动作列表的选中项

        [UnityTest]
        public IEnumerator Locked_OnlyAction_ClickDoesNothing_UntilUnlocked()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp") };
            CreateManager(true);
            _manager.ModifyProgressBars("exp", 10f);
            var player = CreatePlayer(LockedAction("a", "exp", 10f));
            yield return Frames(2);

            _manager.ModifyProgressBars("exp", -5f);
            Assert.IsFalse(player.OnLeftClickDown(Vector3.zero), "锁上的当帧");
            yield return Frames(2);
            Assert.IsFalse(player.OnLeftClickDown(Vector3.zero), "锁上之后");

            _manager.ModifyProgressBars("exp", 5f);
            yield return Frames(2);
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero), "重新解锁");
            CollectionAssert.AreEqual(new[] { "a" }, _started);
        }

        // focus：锁之前选中第几条。a 锁上后列表剩 b、c、d，滚动位置不动，仍是第 focus 条正对着（最后一条往前夹）
        [UnityTest]
        public IEnumerator Locked_OthersLeft_ClickPlaysFocusedOne([Values(0, 1, 2, 3)] int focus, [Values(false, true)] bool isSameFrame)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp") };
            CreateManager(true);
            _manager.ModifyProgressBars("exp", 10f);
            var player = CreatePlayer(LockedAction("a", "exp", 10f), Action("b"), Action("c"), Action("d"));
            yield return Frames(2);
            _manager.GetComponentInChildren<UIAnimActionScrollList>().FocusIndex(focus);
            yield return Frames(2);

            _manager.ModifyProgressBars("exp", -5f);
            if (!isSameFrame) yield return Frames(2);

            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
            CollectionAssert.AreEqual(new[] { new[] { "b", "c", "d", "d" }[focus] }, _started);
        }

        [UnityTest]
        public IEnumerator Locked_WhileUiHidden_ShownAgain_ClickDoesNothing()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp") };
            CreateManager(true);
            _manager.ModifyProgressBars("exp", 10f);
            var player = CreatePlayer(LockedAction("a", "exp", 10f));
            yield return Frames(2);

            var ui = _manager.transform.Find("ListRoot").gameObject;
            ui.SetActive(false);
            _manager.ModifyProgressBars("exp", -5f);
            ui.SetActive(true);

            Assert.IsFalse(player.OnLeftClickDown(Vector3.zero));
        }

        [UnityTest]
        public IEnumerator ButtonConsumes_DependentActionGoneSameFrame()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Manual, 100f, 100f)) };
            CreateManager(true);
            _manager.ModifyProgressBars("exp", 121f);
            CreatePlayer(Action("free"), LockedAction("locked", "exp", 100f));
            yield return Frames(2);
            var contents = (List<UIAnimActionListBoxContent>)typeof(UIAnimActionList)
                .GetField("_animActionContentList", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(_manager.GetComponentInChildren<UIAnimActionList>());
            Assert.AreEqual(2, contents.Count);

            _manager.GetProgressBar<UIActionProgressBar>("exp").GetComponent<Button>().onClick.Invoke();

            Assert.AreEqual(21f, Value("exp"));
            Assert.AreEqual(1, contents.Count);
            Assert.AreEqual("free", contents[0].AnimAction.animName);
        }

        #endregion

        #region 自动触发

        [UnityTest]
        public IEnumerator Auto_WhileBusy_WaitsThenOnce()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var player = CreatePlayer(Action("auto"));
            _animator.Duration = 1f;
            PlayBusy(player, Action("busy"));

            _manager.ModifyProgressBars("exp", 100f);
            yield return Frames(3);
            Assert.AreEqual("busy", player.AnimActionCurrent?.animName, "不打断正在做的动作");
            Assert.AreEqual(100f, Value("exp"));

            yield return WaitUntil(() => _started.Count > 1);
            Assert.AreEqual("auto", player.AnimActionCurrent?.animName);
            Assert.AreEqual(50f, Value("exp"));
            yield return new WaitForSeconds(1.2f);
            CollectionAssert.AreEqual(new[] { "busy", "auto" }, _started);
            Assert.AreEqual(50f, Value("exp"));
        }

        // 消耗后仍够门槛的，做完一次接着下一次，每次各消耗一份；不消耗的只播一次，免得没完没了
        [UnityTest]
        public IEnumerator Auto_StillEnough_PlaysOneByOne([Values(50f, 0f)] float consumed, [Values(false, true)] bool isLoop)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto, 60f, consumed)) };
            CreateManager();
            var action = Action("auto");
            action.isLoop = isLoop;
            CreatePlayer(action);

            _manager.ModifyProgressBars("exp", 120f);
            yield return new WaitForSeconds(0.6f);

            Assert.AreEqual(consumed > 0f ? 2 : 1, _started.Count);
            Assert.AreEqual(consumed > 0f ? 20f : 120f, Value("exp"));
        }

        [UnityTest]
        public IEnumerator Auto_LoopIsNotBusy()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var player = CreatePlayer(Action("auto"));
            var loop = Action("loop");
            loop.isLoop = true;
            // 刚开播、还没过最小间隔时够门槛，也不能漏
            FakeActionPlayer.Set(player, "playAnimActionIntervalTime", 0.3f);
            PlayBusy(player, loop);

            _manager.ModifyProgressBars("exp", 100f);
            yield return WaitUntil(() => _started.Count > 1);
            CollectionAssert.AreEqual(new[] { "loop", "auto" }, _started);
        }

        // 自动播出来的拖拽、旋转、按压没有人松手，永远做不完，不能把后面的自动触发一直堵住
        [UnityTest]
        public IEnumerator Auto_DrivenActionNobodyHolds_IsNotBusy(
            [Values(EAnimActionOperationType.Drag, EAnimActionOperationType.Rotate, EAnimActionOperationType.Press)] EAnimActionOperationType type)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            CreatePlayer(Action("driven", type), Action("auto"));

            _manager.ModifyProgressBars("exp", 60f);
            yield return WaitUntil(() => _started.Count > 0);
            yield return Frames(3);
            _manager.ModifyProgressBars("exp", 60f);
            yield return WaitUntil(() => _started.Count > 1);
            CollectionAssert.AreEqual(new[] { "driven", "auto" }, _started);
        }

        // 自动播出来的按压会自己按到底，按到底之前算忙，免得扣了进度却不「生效」
        [UnityTest]
        public IEnumerator Auto_Press_ReachesEndBeforeNext()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var press = Action("press", EAnimActionOperationType.Press);
            press.pressModeAnimPressSpeed = 3f;
            CreatePlayer(press);
            int effects = 0;
            Action<AnimActionPlayer, AnimAction> onTakeEffect = (_, __) => effects++;
            AnimActionPlayer.OnAnimActionTakeEffect += onTakeEffect;
            try
            {
                _manager.ModifyProgressBars("exp", 120f);
                yield return WaitUntil(() => _started.Count > 1);
                Assert.AreEqual(1, effects, "第二次起播时第一次已经生效");
                yield return WaitUntil(() => effects > 1);
                Assert.AreEqual(20f, Value("exp"));
            }
            finally { AnimActionPlayer.OnAnimActionTakeEffect -= onTakeEffect; }
        }

        // 自动播出来的按压再也拿不回轨道（被循环动画盖住，或切换状态时被清掉），不能把后面的自动触发一直堵住
        [UnityTest]
        public IEnumerator Auto_PressLostTrack_IsNotBusy([Values(false, true)] bool isCleared)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var press = Action("press", EAnimActionOperationType.Press);
            press.pressModeAnimPressSpeed = 1f;
            var player = CreatePlayer(press, Action("auto"));
            _manager.ModifyProgressBars("exp", 60f);
            yield return WaitUntil(() => _started.Count > 0);
            yield return Frames(3);

            if (isCleared) _animator.ClearAllAnim();
            else _animator.PlayAnim(new AnimData("loop", player.AnimTrackDefault, true));
            _manager.ModifyProgressBars("exp", 60f);
            yield return WaitUntil(() => _started.Count > 1);
            CollectionAssert.AreEqual(new[] { "press", "auto" }, _started);
        }

        // 只是被会播完的动画盖一下，或还在等起播延时的，等它按到底
        [UnityTest]
        public IEnumerator Auto_PressBrieflyCoveredOrDelayed_StillBusy([Values(false, true)] bool isDelayed)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var press = Action("press", EAnimActionOperationType.Press);
            press.pressModeAnimPressSpeed = 5f;
            if (isDelayed) press.startDelayTime = 0.3f;
            var player = CreatePlayer(press, Action("auto"));
            int effects = 0;
            Action<AnimActionPlayer, AnimAction> onTakeEffect = (_, __) => effects++;
            AnimActionPlayer.OnAnimActionTakeEffect += onTakeEffect;
            try
            {
                _manager.ModifyProgressBars("exp", 60f);
                yield return WaitUntil(() => _started.Count > 0);
                if (!isDelayed) _animator.PlayAnim(new AnimData("once", player.AnimTrackDefault));
                _manager.ModifyProgressBars("exp", 60f);
                yield return WaitUntil(() => _started.Count > 1);
                Assert.AreEqual(1, effects - 1, "第二次起播时按压已经生效（另一次是点击动作自己的）");
            }
            finally { AnimActionPlayer.OnAnimActionTakeEffect -= onTakeEffect; }
        }

        // 触发的动作又给这条进度条加回同样多：只播一次，免得没完没了
        [UnityTest]
        public IEnumerator Auto_ActionRefillsBar_PlaysOnce()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var action = Action("auto");
            action.progressBarConfigs = new[]
                { new AnimAction.AnimActionProgressBarConfig { progressName = "exp", progressModifyValue = 50f } };
            CreatePlayer(action);

            _manager.ModifyProgressBars("exp", 60f);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(1, _started.Count);
            Assert.AreEqual(60f, Value("exp"));
        }

        // 等待期间点了不消耗进度的手动按钮，等着的自动触发不能丢
        [UnityTest]
        public IEnumerator Auto_Waiting_ManualWithoutCost_StillPlays()
        {
            var manual = Play(EAnimActionPlayType.Manual, 60f, 0f);
            manual.actionPlayerName = "other";
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto), manual) };
            CreateManager();
            var player = CreatePlayer(Action("auto"));
            var other = FakeActionPlayer.Create(_animator, Action("manual"));
            other.gameObject.SetActive(false);
            FakeActionPlayer.Set(other, "actionPlayerName", "other");
            FakeActionPlayer.Set(other, "animTrackSubDefault", 1);
            // 建 other 时同名顶掉了 player，重新登记一次
            player.gameObject.SetActive(false);
            player.gameObject.SetActive(true);
            other.gameObject.SetActive(true);
            _animator.Duration = 0.5f;
            PlayBusy(player, Action("busy"));
            _manager.ModifyProgressBars("exp", 100f);
            yield return Frames(2);

            _manager.GetProgressBar<UIActionProgressBar>("exp").GetComponent<Button>().onClick.Invoke();
            yield return WaitUntil(() => _started.Count > 2);
            CollectionAssert.AreEqual(new[] { "busy", "manual", "auto" }, _started);
        }

        [UnityTest]
        public IEnumerator Auto_MissingAnim_DoesNotFloodConsole()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var player = CreatePlayer(Action("typo"));
            _animator.MissingAnims.Add("typo");
            PlayBusy(player, Action("busy"));
            _logs.Clear();

            _manager.ModifyProgressBars("exp", 100f);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(1, _logs.Count, "进度不变就不再重试");

            // 进度逐帧在涨（例如正在拖拽）时也不能每帧报一条
            for (float end = Time.time + 0.4f; Time.time < end;)
            {
                _manager.ModifyProgressBars("exp", 0.1f);
                yield return null;
            }
            Assert.LessOrEqual(_logs.Count, 2);

            // 名字改对后，进度再变一次就能播
            _animator.MissingAnims.Clear();
            _manager.ModifyProgressBars("exp", 0.1f);
            yield return WaitUntil(() => _started.Count > 1);
            CollectionAssert.AreEqual(new[] { "busy", "typo" }, _started);
        }

        // 够门槛时动作全锁着：解锁后不等进度变化就触发，只触发一次，不消耗进度的也一样。
        // isOtherPlayer：不解锁，换上来的同名播放器有能播的动作
        [UnityTest]
        public IEnumerator Auto_AllLocked_PlaysOnceWhenUnlocked([Values(50f, 0f)] float consumed, [Values(false, true)] bool isOtherPlayer)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("gate"), ActionBar("exp", Play(EAnimActionPlayType.Auto, 60f, consumed)) };
            CreateManager();
            CreatePlayer(LockedAction("auto", "gate", 10f));
            _manager.ModifyProgressBars("exp", 100f);
            yield return Frames(5);
            CollectionAssert.IsEmpty(_started);

            if (isOtherPlayer) FakeActionPlayer.Create(_animator, Action("auto"));
            else _manager.ModifyProgressBars("gate", 10f);
            yield return Frames(3);
            CollectionAssert.AreEqual(new[] { "auto" }, _started);
            Assert.AreEqual(100f - consumed, Value("exp"));

            for (int i = 0; i < 6; i++)
            {
                _manager.ModifyProgressBars("gate", 1f);
                yield return new WaitForSeconds(0.2f);
            }
            CollectionAssert.AreEqual(new[] { "auto" }, _started);
            Assert.AreEqual(100f - consumed, Value("exp"));
        }

        [UnityTest]
        public IEnumerator Auto_BarUnavailable_WaitsUntilAvailable()
        {
            var bar = ActionBar("exp", Play(EAnimActionPlayType.Auto));
            bar.conditions = Need("gate", 10f);
            _config.actionProgressBarConfigs = new[] { ActionBar("gate"), bar };
            CreateManager();
            var player = CreatePlayer(Action("auto"));
            _manager.ModifyProgressBars("gate", 10f);
            PlayBusy(player, Action("busy"));
            _manager.ModifyProgressBars("exp", 100f);
            _manager.ModifyProgressBars("gate", -5f);

            yield return new WaitForSeconds(0.4f);
            CollectionAssert.AreEqual(new[] { "busy" }, _started, "隐藏期间不触发");

            _manager.ModifyProgressBars("gate", 5f);
            yield return WaitUntil(() => _started.Count > 1);
            Assert.AreEqual(50f, Value("exp"));
        }

        // 角色隐藏期间不报“找不到播放器”，重新出现后补触发
        [UnityTest]
        public IEnumerator Auto_ActorHidden_WaitsUntilShown()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var player = CreatePlayer(Action("auto"));
            PlayBusy(player, Action("busy"));
            _manager.ModifyProgressBars("exp", 100f);
            _logs.Clear();

            _animator.gameObject.SetActive(false);
            yield return Frames(5);
            Assert.AreEqual(100f, Value("exp"));
            CollectionAssert.IsEmpty(_logs);

            _animator.gameObject.SetActive(true);
            yield return WaitUntil(() => _started.Count > 1);
            CollectionAssert.AreEqual(new[] { "busy", "auto" }, _started);
            Assert.AreEqual(50f, Value("exp"));
        }

        [UnityTest]
        public IEnumerator Auto_WrongPlayerName_WarnsOnce()
        {
            var play = Play(EAnimActionPlayType.Auto);
            play.actionPlayerName = "typo";
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", play) };
            CreateManager();
            CreatePlayer(Action("auto"));
            _logs.Clear();

            _manager.ModifyProgressBars("exp", 100f);
            for (float end = Time.time + 1.5f; Time.time < end;)
            {
                _manager.ModifyProgressBars("exp", 0.1f);
                yield return null;
            }

            Assert.AreEqual(1, _logs.Count);
            Assert.Greater(Value("exp"), 100f);
        }

        // 拉到头那一下把进度加到了门槛：原动作的「生效」照常触发，松手做完后才轮到自动动作
        [UnityTest]
        public IEnumerator Auto_ReachedAtFullProgress_TakeEffectKept(
            [Values(EAnimActionOperationType.Drag, EAnimActionOperationType.Press)] EAnimActionOperationType type,
            [Values(0f, 0.05f)] float dampingTime)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var player = CreatePlayer(Action("auto"));
            var driven = Action("driven", type);
            driven.dampingTime = dampingTime;
            driven.pressModeAnimPressSpeed = 3f;
            driven.pressModeAnimReleaseSpeed = 3f;
            driven.pressModeAnimActionStopDelay = 0f;
            driven.progressBarConfigs = new[]
                { new AnimAction.AnimActionProgressBarConfig { progressName = "exp", progressModifyValue = 60f } };
            var effects = new List<string>();
            Action<AnimActionPlayer, AnimAction> onTakeEffect = (_, action) => effects.Add(action.animName);
            AnimActionPlayer.OnAnimActionTakeEffect += onTakeEffect;
            try
            {
                PlayBusy(player, driven);
                if (type == EAnimActionOperationType.Drag) player.OnDragMoveWS(Vector3.up, Vector3.zero);
                yield return WaitUntil(() => Value("exp") > 59.99f); // 逐帧累加，不一定正好 60
                yield return Frames(3);
                CollectionAssert.AreEqual(new[] { "driven" }, effects);
                Assert.AreEqual("driven", player.AnimActionCurrent?.animName, "按着不放时不抢");

                player.OnLeftClickUp(Vector3.zero);
                yield return WaitUntil(() => _started.Count > 1);
                CollectionAssert.AreEqual(new[] { "driven", "auto" }, _started);
                CollectionAssert.AreEqual(new[] { "driven", "auto" }, effects);
            }
            finally { AnimActionPlayer.OnAnimActionTakeEffect -= onTakeEffect; }
        }

        // 会给 exp 加进度的动作。按压的边按边加，点击的起播时一次加完
        private static AnimAction Refill(string animName, EAnimActionOperationType type, float value, bool isLoop = false)
        {
            var action = Action(animName, type);
            action.isLoop = isLoop;
            action.pressModeAnimPressSpeed = 10f;
            action.progressBarConfigs = new[]
                { new AnimAction.AnimActionProgressBarConfig { progressName = "exp", progressModifyValue = value } };
            return action;
        }

        // 动作给自己这条加的不少于消耗：喂一次只播一次，扣完还够门槛的也一样；之后别处再加，才有下一次
        [UnityTest]
        public IEnumerator Auto_RefillsAllCost_PlaysOncePerFeed(
            [Values(EAnimActionOperationType.Click, EAnimActionOperationType.Press)] EAnimActionOperationType type,
            [Values(false, true)] bool isLoop, [Values(50f, 60f)] float refill, [Values(60f, 200f)] float feed)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            CreatePlayer(Refill("auto", type, refill, isLoop));

            _manager.ModifyProgressBars("exp", feed);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1, _started.Count);
            Assert.AreEqual(feed - 50f + refill, Value("exp"), 0.01f);

            _manager.ModifyProgressBars("exp", 1f);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(2, _started.Count);
        }

        // 播放期间别处加的又够一次：做完再播一次，只多一次
        [UnityTest]
        public IEnumerator Auto_RefillsAllCost_FedWhilePlaying_PlaysAgain(
            [Values(EAnimActionOperationType.Click, EAnimActionOperationType.Press)] EAnimActionOperationType type)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var action = Refill("auto", type, 60f);
            action.pressModeAnimPressSpeed = 1f;
            CreatePlayer(action);
            _animator.Duration = 1f;

            _manager.ModifyProgressBars("exp", 60f);
            yield return WaitUntil(() => _started.Count > 0);
            yield return Frames(3);
            _manager.ModifyProgressBars("exp", 60f);
            yield return Frames(3);
            Assert.AreEqual(1, _started.Count, "不打断");
            yield return new WaitForSeconds(2.8f);
            Assert.AreEqual(2, _started.Count);
            Assert.AreEqual(140f, Value("exp"), 0.01f);
        }

        // 只加回一部分的照常接着播，直到不够门槛：120 → 100 → 80 → 60 → 40。扣完不够、靠自己加回来才够的也算
        [UnityTest]
        public IEnumerator Auto_RefillsPartOfCost_ContinuesUntilNotEnough(
            [Values(EAnimActionOperationType.Click, EAnimActionOperationType.Press)] EAnimActionOperationType type)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            CreatePlayer(Refill("auto", type, 30f));

            _manager.ModifyProgressBars("exp", 120f);
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(4, _started.Count);
            Assert.AreEqual(40f, Value("exp"), 0.01f);
        }

        // 同一条动作由玩家来做，加的进度算别处的
        [UnityTest]
        public IEnumerator Auto_RefillsAllCost_PlayerDoesSameAction_PlaysAgain()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var press = Refill("press", EAnimActionOperationType.Press, 60f);
            press.pressModeAnimReleaseSpeed = 10f;
            press.pressModeAnimActionStopDelay = 0f;
            var player = CreatePlayer(press);
            _manager.ModifyProgressBars("exp", 60f);
            yield return new WaitForSeconds(0.5f);

            PlayBusy(player, press);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(2, _started.Count, "按着不放时不抢");
            player.OnLeftClickUp(Vector3.zero);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(3, _started.Count);
        }

        // 外部在动作「开始」或「生效」的事件里把进度补满，与动作自己加的一样对待，免得没完没了
        [UnityTest]
        public IEnumerator Auto_RefilledInEvent_PlaysOnce([Values(false, true)] bool isTakeEffect,
            [Values(EAnimActionOperationType.Click, EAnimActionOperationType.Press)] EAnimActionOperationType type)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            CreatePlayer(Refill("auto", type, 0f));
            Action<AnimActionPlayer, AnimAction> refill = (_, __) => _manager.ModifyProgressBars("exp", 60f);
            if (isTakeEffect) AnimActionPlayer.OnAnimActionTakeEffect += refill;
            else AnimActionPlayer.OnAnimActionStarted += refill;
            try
            {
                _manager.ModifyProgressBars("exp", 60f);
                yield return new WaitForSeconds(0.6f);
                Assert.AreEqual(1, _started.Count);
                Assert.AreEqual(70f, Value("exp"));
            }
            finally
            {
                AnimActionPlayer.OnAnimActionTakeEffect -= refill;
                AnimActionPlayer.OnAnimActionStarted -= refill;
            }
        }

        // 别处来改、改的却是 0（拖到头还按着晃光标）：不算改过
        [UnityTest]
        public IEnumerator Auto_RefillsAllCost_ModifiedByZero_StaysOnce()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            CreatePlayer(Refill("auto", EAnimActionOperationType.Click, 60f));
            _manager.ModifyProgressBars("exp", 60f);
            for (float end = Time.time + 0.6f; Time.time < end;)
            {
                yield return null;
                _manager.ModifyProgressBars("exp", 0f);
            }
            Assert.AreEqual(1, _started.Count);
        }

        // 读档算别处：读回来的进度够门槛就播一次，与读档前播到哪无关
        [UnityTest]
        public IEnumerator Auto_RefillsAllCost_LoadData_PlaysAgainOnce()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            CreatePlayer(Refill("press", EAnimActionOperationType.Press, 60f));
            _manager.ModifyProgressBars("exp", 60f);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, _started.Count);

            _manager.LoadData(_manager.SaveData());
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(2, _started.Count);
            Assert.AreEqual(80f, Value("exp"), 0.01f);
        }

        // 用公开的 SetInfo 从外面直接写进度，也算别处：播放途中写的，做完再播一次；播完后写的，马上播一次
        [UnityTest]
        public IEnumerator Auto_SetInfoByOthers_PlaysAgainOnce([Values(false, true)] bool isWhilePlaying,
            [Values(EAnimActionOperationType.Click, EAnimActionOperationType.Press)] EAnimActionOperationType type)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var player = CreatePlayer(Refill("auto", type, 0f));
            _animator.Duration = 0.3f;
            _manager.ModifyProgressBars("exp", 60f);
            yield return WaitUntil(() => _started.Count > 0);
            if (!isWhilePlaying) yield return WaitUntil(() => !player.IsBusy);

            _manager.GetProgressBar<UIActionProgressBar>("exp").SetInfo(_config.actionProgressBarConfigs[0], 90);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(2, _started.Count);
            Assert.AreEqual(40f, Value("exp"), 0.01f);
        }

        // 带结算的拖拽松手后自动补完，把进度加到了门槛：先生效、做完，再轮到自动触发，只播一次
        [UnityTest]
        public IEnumerator Auto_ReachedByDragSettle_PlaysOnceAfterIt()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var player = CreatePlayer(Refill("auto", EAnimActionOperationType.Press, 60f));
            var drag = Refill("drag", EAnimActionOperationType.Drag, 60f);
            drag.dampingTime = 0f;
            drag.dragSettleThreshold = 0.5f;
            drag.dragSettleOnRelease = true;
            drag.dragSettleSpeed = 5f;
            var log = new List<string>();
            Action<AnimActionPlayer, AnimAction> onStart = (_, action) => log.Add("start " + action.animName);
            Action<AnimActionPlayer, AnimAction> onTakeEffect = (_, action) => log.Add("effect " + action.animName);
            AnimActionPlayer.OnAnimActionStarted += onStart;
            AnimActionPlayer.OnAnimActionTakeEffect += onTakeEffect;
            try
            {
                PlayBusy(player, drag);
                player.OnDragMoveWS(Vector3.up * (drag.actionRange * 0.35f), Vector3.zero);
                player.OnLeftClickUp(Vector3.zero);
                yield return new WaitForSeconds(0.8f);
                CollectionAssert.AreEqual(new[] { "start drag", "effect drag", "start auto", "effect auto" }, log);
                Assert.AreEqual(70f, Value("exp"), 0.01f);
            }
            finally
            {
                AnimActionPlayer.OnAnimActionStarted -= onStart;
                AnimActionPlayer.OnAnimActionTakeEffect -= onTakeEffect;
            }
        }

        // 顺带数条件判定了几次
        private sealed class CountingSource : IAnimSimConditionSource
        {
            public int Count;
            public float Gate;
            public bool TryGetLevel(string progressName, out int level) { level = 0; return true; }
            public bool TryGetProgressValue(string progressName, out float value) { Count++; value = Gate; return true; }
        }

        // 两条自动触发：消耗高的由 hi 来播，消耗低的由 fake 来播。高的配在前面，免得靠先后蒙对
        private static ActionPlayConfig[] HighLow(float lowConsumed = 50f)
        {
            var high = Play(EAnimActionPlayType.Auto, 100f, 100f);
            high.actionPlayerName = "hi";
            return new[] { high, Play(EAnimActionPlayType.Auto, 60f, lowConsumed) };
        }

        // 名为 hi 的播放器，自带一个角色。启用前就改好名字，不会顶掉 fake
        private AnimActionPlayer CreateHighPlayer(params AnimAction[] actions)
        {
            var animator = FakeAnimator.Create();
            animator.transform.SetParent(_animator.transform);
            animator.gameObject.SetActive(false);
            var player = FakeActionPlayer.Create(animator, actions);
            FakeActionPlayer.Set(player, "actionPlayerName", "hi");
            animator.gameObject.SetActive(true);
            return player;
        }

        // 高的锁着（播放器闲着或正忙）或不在场：播低的，只扣低的那份。高的能播了、进度又够它的门槛时，轮到高的
        [UnityTest]
        public IEnumerator Auto_HighCannotPlay_PlaysLow([Values("locked", "lockedBusy", "absent")] string reason)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("gate"), ActionBar("exp", HighLow()) };
            CreateManager();
            CreatePlayer(Action("low"));
            AnimActionPlayer high = null;
            if (reason != "absent") high = CreateHighPlayer(LockedAction("high", "gate", 10f));
            yield return Frames(3);
            if (reason == "lockedBusy") PlayBusy(high, Action("busy", EAnimActionOperationType.Drag));
            _started.Clear();

            _manager.ModifyProgressBars("exp", 105f);
            yield return new WaitForSeconds(0.5f);
            CollectionAssert.AreEqual(new[] { "low" }, _started);
            Assert.AreEqual(55f, Value("exp"));

            if (reason == "absent") CreateHighPlayer(Action("high"));
            if (reason == "lockedBusy") high.StopCurrentAnimAction();
            _manager.ModifyProgressBars("gate", 10f);
            yield return new WaitForSeconds(0.3f);
            CollectionAssert.AreEqual(new[] { "low" }, _started, "进度不够");
            _manager.ModifyProgressBars("exp", 60f);
            yield return new WaitForSeconds(0.5f);
            CollectionAssert.AreEqual(new[] { "low", "high" }, _started);
            Assert.AreEqual(15f, Value("exp"));
        }

        // 高的只是正忙，或角色正隐藏着：等它，不改播低的，也不逐帧判定条件
        [UnityTest]
        public IEnumerator Auto_HighBusyOrHidden_WaitsForIt([Values(false, true)] bool isHidden)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", HighLow()) };
            CreateManager();
            var source = new CountingSource { Gate = 10f };
            _manager.RegisterConditionService<IAnimSimConditionSource>(source);
            CreatePlayer(LockedAction("low", "gate", 10f));
            var high = CreateHighPlayer(LockedAction("high", "gate", 10f));
            var animatorHigh = high.GetComponentInParent<FakeAnimator>();
            var actor = animatorHigh.gameObject.AddComponent<AnimActor>();
            Set(actor, "animator", animatorHigh);
            yield return Frames(3);
            if (isHidden) actor.FadeOut();
            else PlayBusy(high, Action("busy", EAnimActionOperationType.Drag));
            _started.Clear();

            _manager.ModifyProgressBars("exp", 120f);
            yield return Frames(3);
            int count = source.Count;
            yield return Frames(20);
            Assert.AreEqual(count, source.Count, "等着的时候不逐帧判定");
            CollectionAssert.IsEmpty(_started);
            Assert.AreEqual(120f, Value("exp"));

            if (isHidden) actor.FadeIn();
            else high.StopCurrentAnimAction();
            yield return new WaitForSeconds(0.5f);
            CollectionAssert.AreEqual(new[] { "high" }, _started);
            Assert.AreEqual(20f, Value("exp"));
        }

        // 几条都锁着：不播，也不逐帧判定；任何一条解锁后，不用等进度变化就播
        [UnityTest]
        public IEnumerator Auto_HighLowBothLocked_PlaysWhicheverUnlocks([Values(false, true)] bool isHigh)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", HighLow()) };
            CreateManager();
            var source = new CountingSource();
            _manager.RegisterConditionService<IAnimSimConditionSource>(source);
            CreatePlayer(LockedAction("low", "gate", isHigh ? 20f : 10f));
            CreateHighPlayer(LockedAction("high", "gate", isHigh ? 10f : 20f));
            _manager.ModifyProgressBars("exp", 105f);
            yield return Frames(5);
            int count = source.Count;
            yield return Frames(20);
            Assert.AreEqual(count, source.Count, "没有能播的时不逐帧判定");
            CollectionAssert.IsEmpty(_started);

            source.Gate = 10f;
            AnimSimulatorManager.NotifyConditionInputsChanged();
            yield return new WaitForSeconds(0.4f);
            CollectionAssert.AreEqual(new[] { isHigh ? "high" : "low" }, _started);
            Assert.AreEqual(isHigh ? 5f : 55f, Value("exp"));
        }

        // 低的不消耗进度：只播一次，不连播；高的解锁后，进度一直没变也轮到它，同样只播一次
        [UnityTest]
        public IEnumerator Auto_LowWithoutCost_HighPlaysWhenUnlocked()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("gate"), ActionBar("exp", HighLow(0f)) };
            CreateManager();
            CreatePlayer(Action("low"));
            CreateHighPlayer(LockedAction("high", "gate", 10f));
            _manager.ModifyProgressBars("exp", 250f);
            yield return new WaitForSeconds(0.6f);
            CollectionAssert.AreEqual(new[] { "low" }, _started);

            _manager.ModifyProgressBars("gate", 10f);
            yield return new WaitForSeconds(0.8f);
            // 250 → 150 → 50：高的每次都真的消耗了，够一次播一次
            CollectionAssert.AreEqual(new[] { "low", "high", "high" }, _started);
            Assert.AreEqual(50f, Value("exp"));
        }

        // 高的锁着、低的又播不出来（动画名写错）：高的解锁后不用等进度变化就播；低的不会每秒重试
        [UnityTest]
        public IEnumerator Auto_LowMissingAnim_HighPlaysWhenUnlocked()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("gate"), ActionBar("exp", HighLow()) };
            CreateManager();
            CreatePlayer(Action("typo"));
            _animator.MissingAnims.Add("typo");
            CreateHighPlayer(LockedAction("high", "gate", 10f));
            yield return Frames(2);
            _logs.Clear();
            _manager.ModifyProgressBars("exp", 105f);
            yield return new WaitForSeconds(2.3f);
            Assert.AreEqual(1, _logs.Count, "进度不变就不再重试");
            CollectionAssert.IsEmpty(_started);

            _manager.ModifyProgressBars("gate", 10f);
            yield return new WaitForSeconds(0.3f);
            CollectionAssert.AreEqual(new[] { "high" }, _started);
            Assert.AreEqual(5f, Value("exp"));
        }

        // 两条用同一个播放器、选择方式不同：随机的次数用完了，按顺序的那条照样能播
        [UnityTest]
        public IEnumerator Auto_SamePlayer_RandomUsedUp_PlaysOrder()
        {
            var plays = HighLow();
            plays[0].actionPlayerName = "fake";
            plays[0].animActionSelectType = EAnimActionSelectType.Random;
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", plays) };
            CreateManager();
            var action = Action("a");
            action.randomTypePlayLimit = 1;
            CreatePlayer(action);
            _manager.ModifyProgressBars("exp", 255f);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(3, _started.Count); // 255 → 155 → 105 → 55
            Assert.AreEqual(55f, Value("exp"));
        }

        // 高的那条是随机类型、次数用完了：接着播低的，它的提示圈当场消失
        [UnityTest]
        public IEnumerator Auto_HighRandomUsedUp_PlaysLow_HidesTip()
        {
            var plays = HighLow();
            plays[0].animActionSelectType = EAnimActionSelectType.Random;
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", plays) };
            CreateManager(true);
            CreatePlayer(Action("low"));
            var action = Action("high");
            action.randomTypePlayLimit = 1;
            var high = CreateHighPlayer(action);
            FakeActionPlayer.Set(high, "animActionPlayerType", EAnimActionPlayerType.Random);
            yield return Frames(3);
            // 用满的那次广播时、「开始」事件里都再通知一次条件变化：不能多播或漏播
            Action<AnimActionPlayer, AnimAction> onStarted = (_, __) => AnimSimulatorManager.NotifyConditionInputsChanged();
            AnimActionPlayer.OnAnimActionStarted += onStarted;
            try
            {
                _manager.ModifyProgressBars("exp", 255f);
                yield return new WaitForSeconds(1f);
            }
            finally { AnimActionPlayer.OnAnimActionStarted -= onStarted; }
            CollectionAssert.AreEqual(new[] { "high", "low", "low" }, _started);
            Assert.AreEqual(55f, Value("exp"));

            var lists = (Dictionary<AnimActionPlayer, UIAnimActionList>)typeof(AnimSimulatorManager)
                .GetField("_animActionPlayerToUIListDic", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_manager);
            var isFadeIn = typeof(UIAnimActionList).GetField("_isFadeIn", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var pair in lists)
                Assert.AreEqual(pair.Key != high, isFadeIn.GetValue(pair.Value), pair.Key.ActionPlayerName);
        }

        // 扣进度会发出条件通知，外部在那时停掉、再随机播：这一次已经算进次数了
        [UnityTest]
        public IEnumerator Auto_RandomReplayedWhileConsuming_StaysWithinLimit()
        {
            var play = Play(EAnimActionPlayType.Auto);
            play.animActionSelectType = EAnimActionSelectType.Random;
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", play) };
            CreateManager();
            var action = Action("a");
            action.randomTypePlayLimit = 1;
            var player = CreatePlayer(action);
            yield return Frames(3);
            bool isReplayed = false;
            Action onChanged = () =>
            {
                if (isReplayed || player.AnimActionCurrent == null) return;
                isReplayed = true;
                player.StopCurrentAnimAction();
                player.PlayAnimActionByType(EAnimActionSelectType.Random);
                Assert.IsNull(player.AnimActionCurrent);
            };
            AnimSimulatorManager.OnConditionInputsChanged += onChanged;
            try
            {
                _manager.ModifyProgressBars("exp", 60f);
                yield return WaitUntil(() => isReplayed);
            }
            finally { AnimSimulatorManager.OnConditionInputsChanged -= onChanged; }
            Assert.AreEqual(1, _started.Count);
            Assert.AreEqual(10f, Value("exp"));
        }

        // 角色隐藏期间几条都等着：恢复后按消耗从大到小，各播一次
        [UnityTest]
        public IEnumerator Auto_SeveralWaitWhileHidden_PlayInOrderOfCost([Values(false, true)] bool isSamePlayer)
        {
            var names = new[] { "60", "100", "30" }; // 故意不按大小配
            var plays = new List<ActionPlayConfig>();
            foreach (string cost in names)
            {
                var play = Play(EAnimActionPlayType.Auto, float.Parse(cost), float.Parse(cost));
                play.actionPlayerName = isSamePlayer ? "fake" : cost;
                play.actionPlayCount = 1;
                plays.Add(play);
            }
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", plays.ToArray()) };
            CreateManager();
            _animator = FakeAnimator.Create();
            if (isSamePlayer) FakeActionPlayer.Create(_animator, Action("a"));
            else
                foreach (string cost in names)
                {
                    var player = FakeActionPlayer.Create(_animator, Action(cost));
                    player.gameObject.SetActive(false);
                    FakeActionPlayer.Set(player, "actionPlayerName", cost);
                    player.gameObject.SetActive(true);
                }
            var actor = _animator.gameObject.AddComponent<AnimActor>();
            Set(actor, "animator", _animator);
            yield return Frames(3);
            var values = new List<float>();
            Action<AnimActionPlayer, AnimAction> onStarted = (_, __) => values.Add(Value("exp"));
            AnimActionPlayer.OnAnimActionStarted += onStarted;
            try
            {
                actor.FadeOut();
                _manager.ModifyProgressBars("exp", 190f);
                yield return new WaitForSeconds(0.3f);
                CollectionAssert.IsEmpty(_started);
                actor.FadeIn();
                yield return new WaitForSeconds(1f);
            }
            finally { AnimActionPlayer.OnAnimActionStarted -= onStarted; }
            CollectionAssert.AreEqual(new[] { 90f, 30f, 0f }, values);
            if (!isSamePlayer) CollectionAssert.AreEqual(new[] { "100", "60", "30" }, _started);
        }

        // 等着的时候每帧都要问一遍，不能产生内存分配：全锁着、正忙、隐藏着、不在场，两条进度条一起等
        [UnityTest]
        public IEnumerator Auto_Waiting_DoesNotAllocate([Values("locked", "busy", "hidden", "absent")] string reason)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", HighLow()), ActionBar("exp2", HighLow()) };
            CreateManager();
            CreatePlayer(reason == "locked" ? LockedAction("low", "none", 1f) : Action("low"));
            var actor = _animator.gameObject.AddComponent<AnimActor>();
            Set(actor, "animator", _animator);
            yield return Frames(3);
            if (reason == "busy") PlayBusy(_animator.GetComponentInChildren<AnimActionPlayer>(), Action("busy", EAnimActionOperationType.Drag));
            if (reason == "hidden") actor.FadeOut();
            if (reason == "absent") Object.DestroyImmediate(_animator.GetComponentInChildren<AnimActionPlayer>().gameObject);
            _started.Clear();
            _manager.ModifyProgressBars("exp", 105f);
            _manager.ModifyProgressBars("exp2", 105f);
            yield return Frames(5);
            CollectionAssert.IsEmpty(_started);

            var bar = _manager.GetProgressBar<UIActionProgressBar>("exp");
            var bar2 = _manager.GetProgressBar<UIActionProgressBar>("exp2");
            Assert.That(() => { bar.TickAutoPlay(_manager); bar2.TickAutoPlay(_manager); },
                UnityEngine.TestTools.Constraints.ConstraintExtensions.AllocatingGCMemory(Is.Not));
        }

        // 等正忙的播放器期间，条件悄悄变成不满足（SetInfo 写进度不通知）：不算试过，之后解锁了照样触发
        [UnityTest]
        public IEnumerator Auto_LockedSilentlyWhileWaiting_PlaysWhenUnlocked()
        {
            var gate = ActionBar("gate");
            _config.actionProgressBarConfigs = new[] { gate, ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var player = CreatePlayer(LockedAction("auto", "gate", 10f));
            yield return Frames(2);
            PlayBusy(player, Action("busy", EAnimActionOperationType.Drag));
            _started.Clear();
            _manager.ModifyProgressBars("gate", 10f);
            _manager.ModifyProgressBars("exp", 60f);
            yield return Frames(3);
            _manager.GetProgressBar<UIActionProgressBar>("gate").SetInfo(gate, 0);
            player.StopCurrentAnimAction();
            yield return new WaitForSeconds(1.2f);
            CollectionAssert.IsEmpty(_started);

            _manager.ModifyProgressBars("gate", 10f);
            yield return new WaitForSeconds(0.3f);
            CollectionAssert.AreEqual(new[] { "auto" }, _started);
            Assert.AreEqual(10f, Value("exp"));
        }

        // 顶在上限时再加，读数没变，不算改过；先降下来再加上去的算
        [UnityTest]
        public IEnumerator Auto_AtLimit_AddedMore_StaysOnce()
        {
            var bar = ActionBar("exp", Play(EAnimActionPlayType.Auto, 60f, 0f));
            bar.progressValueLimit = 100f;
            _config.actionProgressBarConfigs = new[] { bar };
            CreateManager();
            CreatePlayer(Action("auto"));
            _manager.ModifyProgressBars("exp", 100f);
            yield return new WaitForSeconds(0.3f);
            for (int i = 0; i < 3; i++)
            {
                _manager.ModifyProgressBars("exp", 10f);
                yield return new WaitForSeconds(0.3f);
            }
            Assert.AreEqual(1, _started.Count);
            Assert.AreEqual(100f, Value("exp"));

            _manager.ModifyProgressBars("exp", -50f);
            yield return new WaitForSeconds(0.3f);
            _manager.ModifyProgressBars("exp", 60f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(2, _started.Count);
        }

        // 点击动作播到一半被 ClearAllAnim 清掉：不再占着播放器，等着的自动触发照常进行
        [UnityTest]
        public IEnumerator Auto_ClickCleared_StillPlays()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var player = CreatePlayer(Action("auto"));
            _animator.Duration = 0.3f;
            yield return Frames(2);
            PlayBusy(player, Action("busy"));
            _manager.ModifyProgressBars("exp", 60f);
            yield return Frames(2);
            _animator.ClearAllAnim();
            yield return new WaitForSeconds(0.2f);
            CollectionAssert.AreEqual(new[] { "busy", "auto" }, _started);
            Assert.AreEqual(10f, Value("exp"));
        }

        // 随机动作里没锁的次数用完、另一条还锁着：解锁就触发。都用完后不再触发，也不逐帧判定
        [UnityTest]
        public IEnumerator Auto_RandomLimitUsedUp_PlaysWhenOtherUnlocked(
            [Values(EAnimActionSelectType.Random, EAnimActionSelectType.Select)] EAnimActionSelectType selectType)
        {
            var play = Play(EAnimActionPlayType.Auto);
            play.animActionSelectType = selectType; // 自动触发时「选择」按随机算
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", play) };
            CreateManager();
            var source = new CountingSource();
            _manager.RegisterConditionService<IAnimSimConditionSource>(source);
            var free = Action("free");
            var locked = LockedAction("locked", "gate", 10f);
            free.randomTypePlayLimit = locked.randomTypePlayLimit = 1;
            CreatePlayer(free, locked);

            _manager.ModifyProgressBars("exp", 200f);
            yield return new WaitForSeconds(1.5f);
            CollectionAssert.AreEqual(new[] { "free" }, _started);
            Assert.AreEqual(150f, Value("exp"));

            source.Gate = 10f;
            AnimSimulatorManager.NotifyConditionInputsChanged();
            yield return new WaitForSeconds(0.5f);
            CollectionAssert.AreEqual(new[] { "free", "locked" }, _started);
            Assert.AreEqual(100f, Value("exp"));

            int count = source.Count;
            yield return Frames(20);
            Assert.AreEqual(count, source.Count, "没有能播的时不逐帧判定");
            AnimSimulatorManager.NotifyConditionInputsChanged();
            _manager.ModifyProgressBars("exp", 10f);
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(2, _started.Count);
            Assert.AreEqual(110f, Value("exp"));
        }

        // 只淡出角色、模拟器没停：看不见时不播也不扣，恢复显示后补一次
        [UnityTest]
        public IEnumerator Auto_ActorFadedOut_WaitsUntilFadedIn()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            CreatePlayer(Action("auto"));
            var actor = _animator.gameObject.AddComponent<AnimActor>();
            Set(actor, "animator", _animator);
            yield return Frames(2);
            actor.FadeIn();
            yield return new WaitForSeconds(0.1f);

            actor.FadeOut();
            _manager.ModifyProgressBars("exp", 100f);
            yield return new WaitForSeconds(0.5f);
            CollectionAssert.IsEmpty(_started);
            Assert.AreEqual(100f, Value("exp"));

            actor.FadeIn();
            yield return new WaitForSeconds(0.6f);
            CollectionAssert.AreEqual(new[] { "auto" }, _started);
            Assert.AreEqual(50f, Value("exp"));
        }

        // 进度条上的手动按钮也一样：看不见时点了不播、不扣、不挪播放器，恢复后照常
        [UnityTest]
        public IEnumerator Manual_ActorFadedOut_DoesNothing()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Manual)) };
            CreateManager();
            var player = CreatePlayer(Action("manual"));
            player.transform.position = Vector3.right;
            var actor = _animator.gameObject.AddComponent<AnimActor>();
            Set(actor, "animator", _animator);
            _manager.ModifyProgressBars("exp", 100f);
            yield return Frames(2);
            var button = _manager.GetProgressBar<UIActionProgressBar>("exp").GetComponent<Button>();

            actor.FadeOut();
            button.onClick.Invoke();
            CollectionAssert.IsEmpty(_started);
            Assert.AreEqual(100f, Value("exp"));
            Assert.AreEqual(Vector3.right, player.transform.position);

            actor.FadeIn();
            button.onClick.Invoke();
            CollectionAssert.AreEqual(new[] { "manual" }, _started);
            Assert.AreEqual(50f, Value("exp"));
        }

        // 退场后留着不销毁的，也算隐藏着，之后又清一遍动画的、还没初始化完就退场的也一样：不自动触发，也点不动
        [UnityTest]
        public IEnumerator Auto_ActorExited_WaitsUntilUsedAgain([Values(false, true)] bool isCleared, [Values(false, true)] bool isBeforeStart)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var player = CreatePlayer(Action("auto"));
            player.SetSelectedAnimAction(Action("click"));
            if (!isBeforeStart) yield return Frames(2);

            _animator.DestroyAnim(out _);
            if (isCleared) _animator.ClearAllAnim();
            if (isBeforeStart) yield return Frames(2);
            Assert.IsFalse(player.OnLeftClickDown(Vector3.zero));
            _manager.ModifyProgressBars("exp", 100f);
            yield return new WaitForSeconds(0.3f);
            CollectionAssert.IsEmpty(_started);
            Assert.AreEqual(100f, Value("exp"));

            _animator.AddAnimState("idle");
            yield return new WaitForSeconds(0.3f);
            CollectionAssert.AreEqual(new[] { "auto" }, _started);
        }

        // 进度按 0 ~ 1 配、每次只消耗一点点的：照样接着播到不够；加回同样多的仍只播一次
        [UnityTest]
        public IEnumerator Auto_SmallCost_ContinuesUntilNotEnough([Values(0f, 0.04f)] float refill)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto, 0.9f, 0.04f)) };
            CreateManager();
            CreatePlayer(Refill("auto", EAnimActionOperationType.Click, refill));
            _manager.ModifyProgressBars("exp", 1f);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(refill > 0f ? 1 : 3, _started.Count);
        }

        // 「生效」事件里加了进度，另一个订阅者又抛了异常：仍不算别处改的
        [UnityTest]
        public IEnumerator Auto_RefilledInEventThatThrows_PlaysOnce()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            CreateManager();
            var player = CreatePlayer(Refill("auto", EAnimActionOperationType.Press, 0f));
            LogAssert.ignoreFailingMessages = true;
            Action<AnimActionPlayer, AnimAction> refill = (p, __) =>
            {
                if (p != player) return;
                _manager.ModifyProgressBars("exp", 60f);
                throw new InvalidOperationException("host");
            };
            AnimActionPlayer.OnAnimActionTakeEffect += refill;
            try
            {
                _manager.ModifyProgressBars("exp", 60f);
                yield return new WaitForSeconds(0.6f);
                Assert.AreEqual(1, _started.Count);
            }
            finally
            {
                AnimActionPlayer.OnAnimActionTakeEffect -= refill;
                LogAssert.ignoreFailingMessages = false;
            }
        }

        #endregion

        [Test]
        public void LevelBar_StopsAtZero_NeverLevelsDown()
        {
            _config.levelProgressBarConfigs = new[] { new LevelProgressBarConfig { progressName = "lv", uiGroupName = "main" } };
            CreateManager();
            _manager.ModifyProgressBars("lv", 150f);
            Assert.IsTrue(_manager.TryGetLevel("lv", out int level));
            Assert.AreEqual(1, level);

            _manager.ModifyProgressBars("lv", -500f);
            Assert.AreEqual(0f, Value("lv"));
            _manager.ModifyProgressBars("lv", 30f);
            Assert.AreEqual(30f, Value("lv"));
            _manager.TryGetLevel("lv", out level);
            Assert.AreEqual(1, level);
        }

        [UnityTest]
        public IEnumerator EmptyGroupName_HiddenButWorks([Values("", null)] string groupName)
        {
            var bar = ActionBar("exp", Play(EAnimActionPlayType.Auto));
            bar.uiGroupName = groupName;
            _config.actionProgressBarConfigs = new[] { bar };
            _config.levelProgressBarConfigs = new[] { new LevelProgressBarConfig { progressName = "lv", uiGroupName = groupName } };
            CreateManager(true);
            var player = CreatePlayer(Action("auto"), LockedAction("locked", "lv", 10f));
            yield return null;
            _logs.Clear();

            Assert.IsFalse(_manager.GetProgressBar<UIActionProgressBar>("exp").gameObject.activeInHierarchy);
            Assert.IsFalse(_manager.GetProgressBar<UILevelProgressBar>("lv").gameObject.activeInHierarchy);
            _manager.ModifyProgressBars("lv", 10f);
            Assert.AreEqual(2, player.GetAnimActionsMeetConditions().Count);
            _manager.ModifyProgressBars("exp", 100f);
            yield return WaitUntil(() => _started.Count > 0);
            Assert.AreEqual(50f, Value("exp"));
            CollectionAssert.IsEmpty(_logs);
        }

        [Test]
        public void GroupName_WarnsOnlyWhenWrong([Values("main", "", "typo")] string groupName)
        {
            var view = NewRect("View", _templates.transform).gameObject.AddComponent<UIProgressBarView>();
            var main = NewRect("Main", view.transform);
            Set(view, "uiGroups", new[] { new UIProgressBarView.FUiGroup { uiGroupName = "main", uiGroupRoot = main } });

            var root = view.GetUiGroupRoot(groupName);

            Assert.AreEqual(groupName == "typo" ? 1 : 0, _logs.Count);
            Assert.AreEqual(groupName != "", root.gameObject.activeSelf);
            if (groupName == "") Assert.AreSame(root, view.GetUiGroupRoot(""), "共用一个节点");
        }
    }
}
