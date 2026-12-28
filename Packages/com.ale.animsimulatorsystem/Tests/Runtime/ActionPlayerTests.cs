using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Ale.AnimSimulatorSystem.Tests
{
    /// <summary>动作播放器的起播失败与收尾。在回调里接播的用例都带次数上限：收尾次序改错时会无限递归，没有上限会让编辑器崩溃。</summary>
    public class ActionPlayerTests
    {
        private FakeAnimator _animator;
        private GameObject _manager;
        private readonly List<string> _logs = new List<string>();

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= RecordLog;
            if (_animator) Object.DestroyImmediate(_animator.gameObject);
            if (_manager) Object.DestroyImmediate(_manager);
        }

        // 从此刻起记录控制台里的警告与错误
        private void StartRecordLog()
        {
            _logs.Clear();
            Application.logMessageReceived -= RecordLog;
            Application.logMessageReceived += RecordLog;
        }

        private void RecordLog(string message, string stackTrace, LogType type)
        {
            if (type != LogType.Log) _logs.Add(message);
        }

        private static AnimAction Action(string animName, EAnimActionOperationType type = EAnimActionOperationType.Click)
            => new AnimAction { actionName = animName, animName = animName, actionOperationType = type };

        // 搭一个只有一条进度条的管理器。
        private UIBaseProgressBar CreateManagerWithBar(string barName)
        {
            _manager = new GameObject("FakeManager");
            var manager = _manager.AddComponent<AnimSimulatorManager>();
            var barObject = new GameObject(barName);
            barObject.transform.SetParent(_manager.transform);
            var bar = barObject.AddComponent<UIBaseProgressBar>();
            var bars = (Dictionary<string, UIBaseProgressBar>)typeof(AnimSimulatorManager)
                .GetField("_progressBarInstanceDic", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager);
            bars[barName] = bar;
            return bar;
        }

        [UnityTest]
        public IEnumerator MissingAnim_NotStarted_NoProgress_OneWarning()
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            _animator.MissingAnims.Add("typo");
            var player = FakeActionPlayer.Create(_animator);
            yield return null;

            int raised = 0;
            Action<AnimActionPlayer, AnimAction> onRaised = (_, __) => raised++;
            AnimActionPlayer.OnAnimActionStarted += onRaised;
            AnimActionPlayer.OnAnimActionTakeEffect += onRaised;
            try
            {
                foreach (EAnimActionOperationType type in Enum.GetValues(typeof(EAnimActionOperationType)))
                foreach (float startDelay in new[] { 0f, 0.02f })
                {
                    var action = Action("typo", type);
                    action.startDelayTime = startDelay;
                    action.linkedAnims = new[] { new AnimAction.LinkedAnim { animName = "wave", animTrack = EAnimTrack.Body } };
                    action.progressBarConfigs = new[]
                        { new AnimAction.AnimActionProgressBarConfig { progressName = "exp", progressModifyValue = 10f } };
                    player.SetSelectedAnimAction(action);
                    _animator.Log.Clear();
                    StartRecordLog();
                    int completed = 0;

                    Assert.IsFalse(player.OnLeftClickDown(Vector3.zero, _ => completed++, _ => raised++), $"{type} {startDelay}");
                    Assert.IsNull(player.AnimActionCurrent);
                    player.OnLeftClickUp(Vector3.zero);
                    yield return new WaitForSeconds(0.1f);

                    Assert.AreEqual(0, completed);
                    Assert.AreEqual(0, raised);
                    Assert.AreEqual(0f, bar.ProgressValueCurrent);
                    Assert.AreEqual(1, _logs.Count, string.Join("\n", _logs));
                    CollectionAssert.IsEmpty(_animator.Calls);
                }

                // 对照：名字写对时进度照加
                var ok = Action("wave");
                ok.progressBarConfigs = new[]
                    { new AnimAction.AnimActionProgressBarConfig { progressName = "exp", progressModifyValue = 10f } };
                player.SetSelectedAnimAction(ok);
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
                Assert.AreEqual(10f, bar.ProgressValueCurrent);
                Assert.AreEqual(2, raised);
            }
            finally
            {
                AnimActionPlayer.OnAnimActionStarted -= onRaised;
                AnimActionPlayer.OnAnimActionTakeEffect -= onRaised;
            }
        }

        [Test]
        public void MissingAnim_WhileOtherPlaying_KeepsPlaying()
        {
            _animator = FakeAnimator.Create();
            _animator.MissingAnims.Add("typo");
            var player = FakeActionPlayer.Create(_animator, Action("wave"));
            int completed = 0;
            player.PlayAnimActionByType(EAnimActionSelectType.Order, _ => completed++);
            _animator.Log.Clear();

            player.SetSelectedAnimAction(Action("typo"));
            Assert.IsFalse(player.OnLeftClickDown(Vector3.zero));

            Assert.AreEqual("wave", player.AnimActionCurrent?.animName);
            Assert.AreEqual(0, completed);
            CollectionAssert.IsEmpty(_animator.Calls);
        }

        [UnityTest]
        public IEnumerator BackendFails_RollsBack_KeepsSelectCallback()
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            int started = 0, completed = 0;
            player.PlayAnimActionByType(EAnimActionSelectType.Select, null, _ => started++);

            _animator.FailPlay = true;
            foreach (EAnimActionOperationType type in Enum.GetValues(typeof(EAnimActionOperationType)))
            {
                var action = Action("wave", type);
                action.progressBarConfigs = new[]
                    { new AnimAction.AnimActionProgressBarConfig { progressName = "exp", progressModifyValue = 10f } };
                player.SetSelectedAnimAction(action);
                Assert.IsFalse(player.OnLeftClickDown(Vector3.zero, _ => completed++), type.ToString());
                Assert.IsNull(player.AnimActionCurrent);
                player.OnLeftClickUp(Vector3.zero);
                yield return new WaitForSeconds(0.05f);
            }
            Assert.AreEqual(0, started);
            Assert.AreEqual(0, completed);
            Assert.AreEqual(0f, bar.ProgressValueCurrent);

            // 玩家改挑一条能播的，「选择」时存下的开始回调还在
            _animator.FailPlay = false;
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
            Assert.AreEqual(1, started);
        }

        [Test]
        public void MissingAnim_InOrder_NextOneStillPlays()
        {
            _animator = FakeAnimator.Create();
            _animator.MissingAnims.Add("typo");
            var player = FakeActionPlayer.Create(_animator, Action("typo"), Action("wave"));

            player.PlayAnimActionByType(EAnimActionSelectType.Order);
            Assert.IsNull(player.AnimActionCurrent);
            player.PlayAnimActionByType(EAnimActionSelectType.Order);
            Assert.AreEqual("wave", player.AnimActionCurrent?.animName);
        }

        [UnityTest]
        public IEnumerator PlayNextInCompleteCallback_OneAtATime([ValueSource(nameof(LoopOrNot))] bool isLoop)
        {
            _animator = FakeAnimator.Create();
            var action = Action("wave");
            action.isLoop = isLoop;
            var player = FakeActionPlayer.Create(_animator, action);
            // 循环动作开播后过这么久就回调，单次动作要先播完 0.1 秒
            FakeActionPlayer.Set(player, "stopAnimActionDelayTime", isLoop ? 0.1f : 0f);
            // 循环动作回调时可能还没过最小间隔，接播照样要成立
            FakeActionPlayer.Set(player, "playAnimActionIntervalTime", isLoop ? 0.5f : 0f);
            _animator.Log.Clear();

            const int max = 4;
            var times = new List<float> { Time.time };
            bool isCurrentCleared = true;
            Action<AnimActionPlayer> onComplete = null;
            onComplete = p =>
            {
                times.Add(Time.time);
                isCurrentCleared &= p.AnimActionCurrent == null;
                if (times.Count <= max) p.PlayAnimActionByType(EAnimActionSelectType.Order, onComplete);
            };
            player.PlayAnimActionByType(EAnimActionSelectType.Order, onComplete);
            float deadline = Time.realtimeSinceStartup + 10f;
            while (times.Count <= max && Time.realtimeSinceStartup < deadline) yield return null;
            yield return new WaitForSeconds(0.2f); // 不该再多来

            Assert.AreEqual(max + 1, times.Count);
            // 应隔 0.1 秒。补间会把起播前那一帧的时长也算进去，下限留宽
            for (int i = 1; i < times.Count; i++)
                Assert.GreaterOrEqual(times[i] - times[i - 1], 0.05f, $"第 {i} 次");
            Assert.AreEqual(max, _animator.Calls.Count(x => x.StartsWith("Play:")));
            // 循环动作回调之后还在播，单次的已经收尾
            Assert.AreEqual(!isLoop, isCurrentCleared);
        }

        private static readonly bool[] LoopOrNot = { false, true };

        [UnityTest]
        public IEnumerator ReplacedAction_CallbackPlaysAgain_NewOneWins()
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator, Action("wave"));
            int completed = 0;
            Action<AnimActionPlayer> onComplete = null;
            onComplete = p =>
            {
                if (++completed < 10) p.PlayAnimActionByType(EAnimActionSelectType.Order, onComplete);
            };
            player.PlayAnimActionByType(EAnimActionSelectType.Order, onComplete);

            player.SetSelectedAnimAction(Action("jump"));
            int completedJump = 0;
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero, _ => completedJump++));

            Assert.AreEqual(1, completed);
            Assert.AreEqual("jump", player.AnimActionCurrent.animName);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, completed);
            Assert.AreEqual(1, completedJump);
            Assert.IsNull(player.AnimActionCurrent);
        }

        [UnityTest]
        public IEnumerator ReplacedAction_CallbackDisablesPlayer_NothingPlays()
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator, Action("wave"));
            player.PlayAnimActionByType(EAnimActionSelectType.Order, p => p.gameObject.SetActive(false));
            _animator.Log.Clear();
            StartRecordLog();

            player.SetSelectedAnimAction(Action("jump"));
            Assert.IsFalse(player.OnLeftClickDown(Vector3.zero));
            yield return new WaitForSeconds(0.2f);

            Assert.IsNull(player.AnimActionCurrent);
            CollectionAssert.AreEqual(new[] { $"Stop:body:{player.AnimTrackDefault}" }, _animator.Calls);
            CollectionAssert.IsEmpty(_logs);
        }

        [UnityTest]
        public IEnumerator PoseChain_InPlayAnimCallback_OnePerFrame()
        {
            _animator = FakeAnimator.Create();
            _animator.Duration = 0f;
            int completed = 0, depth = 0, maxDepth = 0;
            Action<AnimData> onComplete = null;
            onComplete = data =>
            {
                maxDepth = Mathf.Max(maxDepth, ++depth);
                _animator.StopAnim(data);
                if (++completed < 5) _animator.PlayAnim(new AnimData("pose", 10), onComplete);
                depth--;
            };
            Assert.IsTrue(_animator.PlayAnim(new AnimData("pose", 10), onComplete));
            Assert.AreEqual(0, completed);
            yield return new WaitForSeconds(0.3f);

            Assert.AreEqual(5, completed);
            Assert.AreEqual(1, maxDepth);
        }

        [UnityTest]
        public IEnumerator DisabledWhilePlaying_CompletesOnce_NoLogs()
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            foreach (EAnimActionOperationType type in Enum.GetValues(typeof(EAnimActionOperationType)))
            foreach (bool isComponentOnly in new[] { false, true })
            {
                int completed = 0;
                Action<AnimActionPlayer> onComplete = null;
                onComplete = p =>
                {
                    // 停用时接播不成立，也不该报错
                    if (++completed < 10) p.OnLeftClickDown(Vector3.zero, onComplete);
                };
                player.SetSelectedAnimAction(Action("wave", type));
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero, onComplete));
                yield return null;
                _animator.Log.Clear();
                StartRecordLog();

                if (isComponentOnly) player.enabled = false;
                else player.gameObject.SetActive(false);

                string label = $"{type} {isComponentOnly}";
                Assert.AreEqual(1, completed, label);
                Assert.IsNull(player.AnimActionCurrent, label);
                CollectionAssert.AreEqual(new[] { $"Stop:body:{player.AnimTrackDefault}" }, _animator.Calls, label);
                yield return new WaitForSeconds(0.2f);
                CollectionAssert.IsEmpty(_logs, label);

                // 重新启用后照常能播
                Application.logMessageReceived -= RecordLog; // 场景里没有管理器，启用时会多一条注册失败的警告
                player.enabled = true;
                player.gameObject.SetActive(true);
                Assert.AreEqual(1, completed, label);
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero), label);
                player.StopCurrentAnimAction();
            }
        }

        [UnityTest]
        public IEnumerator DestroyedWhilePlaying_CompletesOnce_NoLogs()
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator, Action("wave"));
            int completed = 0;
            player.PlayAnimActionByType(EAnimActionSelectType.Order, _ => completed++);
            yield return null;
            StartRecordLog();

            Object.Destroy(_animator.gameObject);
            yield return new WaitForSeconds(0.2f);

            Assert.AreEqual(1, completed);
            CollectionAssert.IsEmpty(_logs);
        }

        [UnityTest]
        public IEnumerator ComponentDestroyed_CallbackPlaysAgain_NothingLeftPlaying()
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator, Action("wave"));
            int completed = 0;
            Action<AnimActionPlayer> onComplete = null;
            onComplete = p =>
            {
                if (++completed < 10) p.PlayAnimActionByType(EAnimActionSelectType.Order, onComplete);
            };
            player.PlayAnimActionByType(EAnimActionSelectType.Order, onComplete);
            int track = player.AnimTrackDefault;
            StartRecordLog();

            Object.Destroy(player);
            yield return new WaitForSeconds(0.2f);

            Assert.AreEqual(1, completed);
            Assert.AreEqual(0, _animator.GetAnimPlayToken(track));
            CollectionAssert.IsEmpty(_logs);
        }

        [UnityTest]
        public IEnumerator AnimatorDestroyedFirst_ThenPlayer_NoLogs()
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator, Action("wave"));
            player.transform.SetParent(null);
            int completed = 0;
            player.PlayAnimActionByType(EAnimActionSelectType.Order, _ => completed++);
            StartRecordLog();

            Object.DestroyImmediate(_animator.gameObject);
            Object.DestroyImmediate(player.gameObject);
            yield return null;

            Assert.AreEqual(1, completed);
            CollectionAssert.IsEmpty(_logs);
        }

        [UnityTest]
        public IEnumerator ZeroDuration_CompletesAfterStopDelay()
        {
            _animator = FakeAnimator.Create();
            _animator.Duration = 0f;
            foreach (float startDelay in new[] { 0f, 0.05f })
            {
                var action = Action("pose");
                action.startDelayTime = startDelay;
                var player = FakeActionPlayer.Create(_animator, action);
                FakeActionPlayer.Set(player, "stopAnimActionDelayTime", 0.1f);
                _animator.Log.Clear();
                float timeStart = Time.time, timeComplete = -1f;
                int completed = 0;

                player.PlayAnimActionByType(EAnimActionSelectType.Order, _ => { completed++; timeComplete = Time.time; });
                Assert.AreEqual(0, completed);
                yield return new WaitForSeconds(0.5f);

                Assert.AreEqual(1, completed);
                Assert.GreaterOrEqual(timeComplete - timeStart, startDelay + 0.05f);
                int track = player.AnimTrackDefault;
                CollectionAssert.AreEqual(new[] { $"Play:body:{track}:pose", $"Stop:body:{track}" }, _animator.Calls);
            }
        }

        #region 由玩家驱动进度的动作

        // 建一条带进度条的动作：走满一遍加 10
        private static AnimAction DrivenAction(EAnimActionOperationType type, bool isReverse = false)
        {
            var action = Action("driven", type);
            action.isReverse = isReverse;
            action.pressModeAnimPressSpeed = 2f;
            action.pressModeAnimReleaseSpeed = 2f;
            action.pressModeAnimActionStopDelay = 0f;
            action.progressBarConfigs = new[]
                { new AnimAction.AnimActionProgressBarConfig { progressName = "exp", progressModifyValue = 10f } };
            return action;
        }

        // 等到条件成立，最多等 5 秒
        private static IEnumerator WaitUntil(Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "等待超时");
        }

        // 在轨道上播一条别的动画，进度停在 0.3
        private AnimData PlayOther(int track, bool isLoop)
        {
            var other = new AnimData("other", track, isLoop);
            Assert.IsTrue(_animator.PlayAnim(other));
            Assert.IsTrue(_animator.SetAnimProgress(track, 0.3f));
            return other;
        }

        [UnityTest]
        public IEnumerator Press_TrackTaken_PausesThenContinues([Values(false, true)] bool isReverse)
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            _animator.Duration = 60f; // 占用轨道的那条由测试自己停，不靠时长
            var player = FakeActionPlayer.Create(_animator);
            int track = player.AnimTrackDefault;
            var action = DrivenAction(EAnimActionOperationType.Press, isReverse);
            action.pressModeAnimPressSpeed = 1f;
            const int linkedTrack = (int)EAnimTrack.Body * 10;
            action.linkedAnims = new[] { new AnimAction.LinkedAnim { animName = "linked", animTrack = EAnimTrack.Body } };
            player.SetSelectedAnimAction(action);
            Func<int, float> progressOf = t => isReverse ? 1f - _animator.GetAnimProgress(t) : _animator.GetAnimProgress(t);
            int effects = 0;
            Action<AnimActionPlayer, AnimAction> onEffect = (_, __) => effects++;
            AnimActionPlayer.OnAnimActionTakeEffect += onEffect;
            try
            {
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
                yield return WaitUntil(() => progressOf(track) > 0.3f);

                // 按到一半，主动画与联动动画的轨道都被别的单次动画盖住
                float progressHeld = progressOf(track), barHeld = bar.ProgressValueCurrent;
                Assert.Less(progressHeld, 0.9f);
                var otherLinked = PlayOther(linkedTrack, false);
                var other = PlayOther(track, false);
                float timeEnd = Time.time + 0.2f;
                while (Time.time < timeEnd)
                {
                    yield return null;
                    Assert.AreEqual(0.3f, _animator.GetAnimProgress(track));
                    Assert.AreEqual(0.3f, _animator.GetAnimProgress(linkedTrack));
                    Assert.AreEqual(barHeld, bar.ProgressValueCurrent);
                }

                // 停掉后当场就在原来的位置，再接着涨到头
                _animator.StopAnim(other);
                Assert.AreEqual(progressHeld, progressOf(track), 1e-4f);
                yield return WaitUntil(() => progressOf(track) >= 1f);
                Assert.AreEqual(10f, bar.ProgressValueCurrent, 0.01f);
                Assert.AreEqual(1, effects);
                // 联动动画这时才让出来，直接落在主动画的位置
                Assert.AreEqual(0.3f, _animator.GetAnimProgress(linkedTrack));
                _animator.StopAnim(otherLinked);
                Assert.AreEqual(1f, progressOf(linkedTrack), 1e-4f);

                // 按到底不松手时再被盖一次，恢复后仍停在底
                other = PlayOther(track, false);
                yield return null;
                _animator.StopAnim(other);
                Assert.AreEqual(1f, progressOf(track), 1e-4f);
                yield return null;
                Assert.AreEqual(1f, progressOf(track), 1e-4f);
                Assert.AreEqual(10f, bar.ProgressValueCurrent, 0.01f);
            }
            finally
            {
                AnimActionPlayer.OnAnimActionTakeEffect -= onEffect;
            }
        }

        [UnityTest]
        public IEnumerator PressRelease_TrackTaken_OtherUntouched_StillCompletes()
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            int track = player.AnimTrackDefault;
            player.SetSelectedAnimAction(DrivenAction(EAnimActionOperationType.Press));
            int completed = 0;
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero, _ => completed++));
            yield return WaitUntil(() => _animator.GetAnimProgress(track) >= 1f);

            player.OnLeftClickUp(Vector3.zero);
            yield return WaitUntil(() => _animator.GetAnimProgress(track) < 0.8f);
            float barHeld = bar.ProgressValueCurrent;
            PlayOther(track, true);
            _animator.Log.Clear();
            yield return WaitUntil(() => completed > 0);

            Assert.AreEqual(1, completed);
            Assert.AreEqual(0.3f, _animator.GetAnimProgress(track));
            Assert.AreEqual(barHeld, bar.ProgressValueCurrent);
            CollectionAssert.IsEmpty(_animator.Calls); // 收尾时没有动到盖在上面的那条
        }

        [UnityTest]
        public IEnumerator PressRelease_TrackGivenBack_ContinuesWithoutJump()
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            _animator.Duration = 60f;
            var player = FakeActionPlayer.Create(_animator);
            int track = player.AnimTrackDefault;
            var action = DrivenAction(EAnimActionOperationType.Press);
            action.pressModeAnimReleaseSpeed = 0.5f;
            player.SetSelectedAnimAction(action);
            int completed = 0;
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero, _ => completed++));
            yield return WaitUntil(() => _animator.GetAnimProgress(track) >= 1f);

            player.OnLeftClickUp(Vector3.zero);
            yield return null;
            float barHeld = bar.ProgressValueCurrent;
            var other = PlayOther(track, false);
            yield return new WaitForSeconds(0.3f);
            _animator.StopAnim(other);

            // 被盖住时回退照走：恢复后就在该在的位置，那一段不计进度
            float progress = _animator.GetAnimProgress(track);
            Assert.Less(progress, 0.9f);
            yield return WaitUntil(() => completed > 0);
            Assert.AreEqual(barHeld + progress * 10f, bar.ProgressValueCurrent, 0.01f);
        }

        // 加进度的回调里停掉或换掉本动作：旧动作剩下的写入不能落到新动作上，也不能报错
        [UnityTest]
        public IEnumerator ProgressCallback_ReplacesOrStops_OldOneWritesNoMore(
            [Values(EAnimActionOperationType.Drag, EAnimActionOperationType.Press)] EAnimActionOperationType type,
            [Values(false, true)] bool isReplace)
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            _animator.Duration = 60f;
            var player = FakeActionPlayer.Create(_animator);
            int track = player.AnimTrackDefault;
            var action = DrivenAction(type);
            action.dampingTime = 0.05f;
            player.SetSelectedAnimAction(action);
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));

            // 拖拽在阻尼的最后一拍触发，按压在松手后第一次加进度时触发
            float threshold = type == EAnimActionOperationType.Drag ? 9.999f : 10.001f;
            int fired = 0;
            Action onChanged = () =>
            {
                if (fired > 0 || bar.ProgressValueCurrent < threshold) return;
                fired++;
                player.SetSelectedAnimAction(Action("next"));
                if (isReplace) Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
                else player.StopCurrentAnimAction();
            };
            AnimSimulatorManager.OnConditionInputsChanged += onChanged;
            try
            {
                if (type == EAnimActionOperationType.Drag) player.OnDragMoveWS(Vector3.up, Vector3.zero);
                else
                {
                    yield return WaitUntil(() => _animator.GetAnimProgress(track) >= 1f);
                    player.OnLeftClickUp(Vector3.zero);
                }
                yield return WaitUntil(() => fired > 0);
                StartRecordLog();
                float barHeld = bar.ProgressValueCurrent;
                Assert.AreEqual(0f, _animator.GetAnimProgress(track));
                for (int i = 0; i < 5; i++) yield return null;

                Assert.AreEqual(0f, _animator.GetAnimProgress(track));
                Assert.AreEqual(barHeld, bar.ProgressValueCurrent);
                Assert.AreEqual(isReplace ? "next" : null, player.AnimActionCurrent?.animName);
                CollectionAssert.IsEmpty(_logs);
            }
            finally
            {
                AnimSimulatorManager.OnConditionInputsChanged -= onChanged;
            }
        }

        [UnityTest]
        public IEnumerator Driven_StartDelay_NothingWrittenUntilPlayed(
            [Values(EAnimActionOperationType.Drag, EAnimActionOperationType.Press)] EAnimActionOperationType type,
            [Values(0f, 0.05f)] float dampingTime)
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            int track = player.AnimTrackDefault;
            PlayOther(track, true);
            var action = DrivenAction(type);
            action.startDelayTime = 0.5f;
            action.dampingTime = dampingTime;
            player.SetSelectedAnimAction(action);
            int effects = 0;
            Action<AnimActionPlayer, AnimAction> onEffect = (_, __) => effects++;
            AnimActionPlayer.OnAnimActionTakeEffect += onEffect;
            try
            {
                _animator.Log.Clear();
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
                bool isUp = false;
                while (_animator.Calls.Count == 0)
                {
                    // 来回拖到头
                    player.OnDragMoveWS((isUp = !isUp) ? Vector3.up * 5f : Vector3.down * 5f, Vector3.zero);
                    Assert.AreEqual(0.3f, _animator.GetAnimProgress(track));
                    Assert.AreEqual(0f, bar.ProgressValueCurrent);
                    Assert.AreEqual(0, effects);
                    yield return null;
                }

                // 起播之后照常
                player.OnDragMoveWS(Vector3.up * 5f, Vector3.zero);
                yield return WaitUntil(() => _animator.GetAnimProgress(track) >= 1f);
                Assert.AreEqual(10f, bar.ProgressValueCurrent, 0.01f);
                Assert.AreEqual(1, effects);
            }
            finally
            {
                AnimActionPlayer.OnAnimActionTakeEffect -= onEffect;
            }
        }

        [UnityTest]
        public IEnumerator Drag_TrackTaken_OtherUntouched([Values(0f, 0.2f)] float dampingTime)
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            int track = player.AnimTrackDefault;
            var action = DrivenAction(EAnimActionOperationType.Drag);
            action.dampingTime = dampingTime;
            player.SetSelectedAnimAction(action);
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
            player.OnDragMoveWS(Vector3.up * 0.5f, Vector3.zero);
            yield return null;

            float barHeld = bar.ProgressValueCurrent;
            var other = PlayOther(track, true);
            for (int i = 0; i < 5; i++)
            {
                player.OnDragMoveWS(Vector3.up * (0.1f + i * 0.2f), Vector3.zero);
                yield return null;
                Assert.AreEqual(0.3f, _animator.GetAnimProgress(track));
                Assert.AreEqual(barHeld, bar.ProgressValueCurrent);
            }

            _animator.StopAnim(other);
            player.OnDragMoveWS(Vector3.up, Vector3.zero);
            yield return WaitUntil(() => _animator.GetAnimProgress(track) >= 1f);
            Assert.AreEqual(10f, bar.ProgressValueCurrent, 0.01f);
        }

        // 只指定在管理器上、没打 MainCamera 标签的相机
        private Camera CreatePlayerCamera()
        {
            var camera = new GameObject("PlayerCamera").AddComponent<Camera>();
            camera.transform.SetParent(_manager.transform);
            camera.transform.position = new Vector3(0f, 0f, -10f);
            typeof(AnimSimulatorManager).GetField("playerCamera", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(_manager.GetComponent<AnimSimulatorManager>(), camera);
            return camera;
        }

        [Test]
        public void Rotate_UsesManagerCamera()
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            CreatePlayerCamera();

            var action = DrivenAction(EAnimActionOperationType.Rotate);
            action.rotateModeAngleRangeMax = 360f;
            action.dampingTime = 0f;
            player.SetSelectedAnimAction(action);
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
            player.OnDragMoveWS(Vector3.right, Vector3.zero); // 从正上方顺时针转 90 度

            Assert.AreEqual(0.25f, _animator.GetAnimProgress(player.AnimTrackDefault), 0.001f);
            Assert.AreEqual(2.5f, bar.ProgressValueCurrent, 0.01f);
        }

        // 光标正好停在中心点：拖拽回到起点，旋转没有角度可言、停在原处。反向的不能当成“播完了”
        [UnityTest]
        public IEnumerator Drag_ThroughCenter_BackToStart([Values(false, true)] bool isReverse, [Values(0f, 0.05f)] float dampingTime)
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            int track = player.AnimTrackDefault;
            var action = DrivenAction(EAnimActionOperationType.Drag, isReverse);
            action.dampingTime = dampingTime;
            player.SetSelectedAnimAction(action);
            float start = isReverse ? 1f : 0f;
            int effects = 0;
            Action<AnimActionPlayer, AnimAction> onEffect = (_, __) => effects++;
            AnimActionPlayer.OnAnimActionTakeEffect += onEffect;
            try
            {
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
                player.OnDragMoveWS(Vector3.up * 0.5f, Vector3.zero);
                yield return new WaitForSeconds(0.1f);
                Assert.AreEqual(0.5f, _animator.GetAnimProgress(track), 1e-4f);
                player.OnDragMoveWS(Vector3.zero, Vector3.zero);
                yield return new WaitForSeconds(0.1f);
                Assert.AreEqual(start, _animator.GetAnimProgress(track), 1e-4f);
                player.OnDragMoveWS(Vector3.down * 0.5f, Vector3.zero);
                yield return new WaitForSeconds(0.1f);

                Assert.AreEqual(start, _animator.GetAnimProgress(track), 1e-4f);
                Assert.AreEqual(10f, bar.ProgressValueCurrent, 0.01f); // 去一半、回一半，合起来一份
                Assert.AreEqual(0, effects);
            }
            finally { AnimActionPlayer.OnAnimActionTakeEffect -= onEffect; }
        }

        // 带结算的拖拽，松手时结算：过阈值自动补完并生效，没过自动退回、不生效。拖着的时候哪怕拖到头也不生效
        [UnityTest]
        public IEnumerator Drag_SettleOnRelease(
            [Values(false, true)] bool isReverse, [Values(0.4f, 0.5f, 1f)] float dragged, [Values(0f, 0.05f)] float dampingTime)
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            int track = player.AnimTrackDefault;
            var action = SettleAction(isReverse, threshold: 0.5f, isOnRelease: true);
            action.dampingTime = dampingTime;
            player.SetSelectedAnimAction(action);
            bool isPassed = dragged >= 0.5f;
            int effects = 0, completes = 0;
            Action<AnimActionPlayer, AnimAction> onEffect = (_, __) => effects++;
            AnimActionPlayer.OnAnimActionTakeEffect += onEffect;
            try
            {
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero, _ => completes++));
                player.OnDragMoveWS(Vector3.up * dragged, Vector3.zero);
                yield return new WaitForSeconds(0.1f);
                Assert.AreEqual(0, effects, "拖着的时候不生效");
                Assert.AreEqual(0, completes);

                player.OnLeftClickUp(Vector3.up * dragged);
                player.OnDragMoveWS(Vector3.zero, Vector3.zero); // 结算期间不再跟手
                float progressLast = -1f;
                yield return WaitUntil(() =>
                {
                    if (player.AnimActionCurrent != null) progressLast = _animator.GetAnimProgress(track);
                    return player.AnimActionCurrent == null;
                });

                Assert.AreEqual(isPassed != isReverse ? 1f : 0f, progressLast, 1e-4f, "停在哪一头");
                Assert.AreEqual(isPassed ? 1 : 0, effects);
                Assert.AreEqual(1, completes);
                // 补完的那一段照常算；自动退回的不算
                Assert.AreEqual(isPassed ? 10f : dragged * 10f, bar.ProgressValueCurrent, 0.01f);
            }
            finally { AnimActionPlayer.OnAnimActionTakeEffect -= onEffect; }
        }

        // 带结算的拖拽，拖过线就结算：不用松手，之后光标怎么动都不管；没过线就松手的退回
        [UnityTest]
        public IEnumerator Drag_SettleOnCross([Values(false, true)] bool isReverse, [Values(false, true)] bool isCrossed)
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            int track = player.AnimTrackDefault;
            player.SetSelectedAnimAction(SettleAction(isReverse, threshold: 0.2f, isOnRelease: false));
            int effects = 0, completes = 0;
            Action<AnimActionPlayer, AnimAction> onEffect = (_, __) => effects++;
            AnimActionPlayer.OnAnimActionTakeEffect += onEffect;
            try
            {
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero, _ => completes++));
                player.OnDragMoveWS(Vector3.up * 0.1f, Vector3.zero);
                yield return null;
                Assert.AreEqual(isReverse ? 0.9f : 0.1f, _animator.GetAnimProgress(track), 1e-4f, "没过线时跟手");

                if (isCrossed) player.OnDragMoveWS(Vector3.up * 0.3f, Vector3.zero);
                else player.OnLeftClickUp(Vector3.up * 0.1f);
                float progressLast = -1f;
                yield return WaitUntil(() =>
                {
                    if (player.AnimActionCurrent == null) return true;
                    player.OnDragMoveWS(Vector3.zero, Vector3.zero);
                    progressLast = _animator.GetAnimProgress(track);
                    return false;
                });
                player.OnLeftClickUp(Vector3.zero); // 结束之后才松手，不出错

                Assert.AreEqual(isCrossed != isReverse ? 1f : 0f, progressLast, 1e-4f, "停在哪一头");
                Assert.AreEqual(isCrossed ? 1 : 0, effects);
                Assert.AreEqual(1, completes);
                Assert.AreEqual(isCrossed ? 10f : 1f, bar.ProgressValueCurrent, 0.01f);
            }
            finally { AnimActionPlayer.OnAnimActionTakeEffect -= onEffect; }
        }

        // 自动补完途中又按了一下：结果不能丢，补完了才能再按。退回途中的可以马上重新拖
        [UnityTest]
        public IEnumerator Drag_PressedAgainWhileSettling([Values(false, true)] bool isPassed)
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            var action = SettleAction(false, threshold: 0.5f, isOnRelease: true);
            action.dragSettleSpeed = 1f;
            player.SetSelectedAnimAction(action);
            int effects = 0, completes = 0;
            Action<AnimActionPlayer, AnimAction> onEffect = (_, __) => effects++;
            AnimActionPlayer.OnAnimActionTakeEffect += onEffect;
            try
            {
                float dragged = isPassed ? 0.6f : 0.4f;
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero, _ => completes++));
                player.OnDragMoveWS(Vector3.up * dragged, Vector3.zero);
                player.OnLeftClickUp(Vector3.zero);
                yield return null;

                Assert.AreEqual(!isPassed, player.OnLeftClickDown(Vector3.zero));
                player.OnLeftClickUp(Vector3.zero);
                yield return WaitUntil(() => player.AnimActionCurrent == null);
                Assert.AreEqual(isPassed ? 1 : 0, effects);
                Assert.AreEqual(1, completes);
                Assert.AreEqual(isPassed ? 10f : 4f, bar.ProgressValueCurrent, 0.01f);
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero), "补完之后");
            }
            finally { AnimActionPlayer.OnAnimActionTakeEffect -= onEffect; }
        }

        // 动画被循环动画盖住、或被清掉，再也轮不到它：照样当场结算完，不能一直结束不了
        [UnityTest]
        public IEnumerator Drag_SettleTrackLost_StillEnds(
            [Values(false, true)] bool isPassed, [Values(false, true)] bool isCleared, [Values(false, true)] bool isWhileSettling)
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            var action = SettleAction(false, threshold: 0.5f, isOnRelease: true);
            action.dragSettleSpeed = 1f;
            player.SetSelectedAnimAction(action);
            int effects = 0, completes = 0;
            Action<AnimActionPlayer, AnimAction> onEffect = (_, __) => effects++;
            AnimActionPlayer.OnAnimActionTakeEffect += onEffect;
            try
            {
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero, _ => completes++));
                player.OnDragMoveWS(Vector3.up * (isPassed ? 0.6f : 0.4f), Vector3.zero);
                if (isWhileSettling)
                {
                    player.OnLeftClickUp(Vector3.zero);
                    yield return null;
                }
                if (isCleared) _animator.ClearAllAnim();
                else _animator.PlayAnim(new AnimData("cover", player.AnimTrackDefault, isLoop: true));
                player.OnLeftClickUp(Vector3.zero);

                yield return WaitUntil(() => player.AnimActionCurrent == null);
                Assert.AreEqual(isPassed ? 1 : 0, effects);
                Assert.AreEqual(1, completes);
                Assert.AreEqual(isPassed ? 10f : 4f, bar.ProgressValueCurrent, 0.01f);
                Assert.IsFalse(player.IsBusy);
            }
            finally { AnimActionPlayer.OnAnimActionTakeEffect -= onEffect; }
        }

        // 不循环的点击动作播到一半（或还在等起播延时）被 ClearAllAnim 清掉：当场结束，完成回调来一次
        [UnityTest]
        public IEnumerator Click_ClearAllAnim_EndsAtOnce([Values(0f, 0.2f)] float startDelay)
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            var action = Action("a");
            action.startDelayTime = startDelay;
            player.SetSelectedAnimAction(action);
            yield return null;
            int completes = 0;
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero, _ => completes++));
            yield return null;

            _animator.ClearAllAnim();
            Assert.AreEqual(1, completes);
            Assert.IsNull(player.AnimActionCurrent);
            Assert.IsFalse(player.IsBusy);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1, completes);
        }

        // 在那个完成回调里又起播的，照常播完，不被清掉：自己接播的，以及换掉另一个也在播的播放器的
        [UnityTest]
        public IEnumerator Click_ClearAllAnim_ReplayInCallback_Plays([Values(false, true)] bool isOther)
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            var other = FakeActionPlayer.Create(_animator);
            FakeActionPlayer.Set(other, "animTrackSubDefault", 1);
            var next = Action("next");
            player.SetSelectedAnimAction(Action("a"));
            other.SetSelectedAnimAction(Action("b"));
            var target = isOther ? other : player;
            yield return null;
            int completes = 0, nextCompletes = 0;
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero, _ =>
            {
                if (++completes > 1) return;
                target.SetSelectedAnimAction(next);
                Assert.IsTrue(target.OnLeftClickDown(Vector3.zero, __ => nextCompletes++));
            }));
            Assert.IsTrue(other.OnLeftClickDown(Vector3.zero));

            _animator.ClearAllAnim();
            Assert.AreEqual(1, completes);
            Assert.AreSame(next, target.AnimActionCurrent);
            Assert.AreEqual(0, nextCompletes);
            Assert.AreNotEqual(0, _animator.GetAnimPlayToken(target.AnimTrackDefault), "新动作的动画没有被清掉");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, nextCompletes);
            Assert.IsNull(player.AnimActionCurrent);
            Assert.IsNull(other.AnimActionCurrent);
        }

        // 清掉时播放器所在的模型正淡出，停用它触发的完成回调里又让别的播放器起播：照常播完
        [UnityTest]
        public IEnumerator Click_ClearAllAnim_WhileModelFadingOut_OtherPlayedInCallback_Completes([Values(0f, 0.1f)] float startDelay)
        {
            var part = FakeAnimator.NewRenderer("part");
            _animator = FakeAnimator.Create(new FAnimStateData { stateName = "idle" }, new FAnimStateData { stateName = "ride", renderer = part });
            var player = FakeActionPlayer.Create(_animator);
            var other = FakeActionPlayer.Create(_animator);
            player.transform.SetParent(part.transform);
            player.SetSelectedAnimAction(Action("a"));
            var next = Action("next");
            next.startDelayTime = startDelay;
            other.SetSelectedAnimAction(next);
            yield return null;
            _animator.SwitchAnimStateArray(new[] { "idle", "ride" });
            yield return new WaitForSeconds(0.1f);
            _animator.Duration = 0.4f;
            int completes = 0, nextCompletes = 0;
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero, _ =>
            {
                completes++;
                Assert.IsTrue(other.OnLeftClickDown(Vector3.zero, __ => nextCompletes++));
            }));
            _animator.FadeDuration = 60f; // 卡顿的一帧里也淡不完
            _animator.RemoveAnimState("ride");
            yield return null;

            _animator.ClearAllAnim();
            Assert.AreEqual(1, completes);
            Assert.AreSame(next, other.AnimActionCurrent);
            Assert.AreEqual(0, nextCompletes);
            yield return new WaitForSeconds(0.2f);
            Assert.AreNotEqual(0, _animator.GetAnimPlayToken(other.AnimTrackDefault), "新动作的动画没有被清掉");
            Assert.AreEqual(0, nextCompletes);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, completes);
            Assert.AreEqual(1, nextCompletes);
            Assert.IsNull(other.AnimActionCurrent);
        }

        // 几个播放器都在播时清掉，前一个的完成回调抛了异常：报出来，后面的照样结束
        [UnityTest]
        public IEnumerator Click_ClearAllAnim_CallbackThrows_OthersStillEnd()
        {
            _animator = FakeAnimator.Create();
            var players = new[] { FakeActionPlayer.Create(_animator), FakeActionPlayer.Create(_animator) };
            for (int i = 0; i < players.Length; i++)
            {
                FakeActionPlayer.Set(players[i], "animTrackSubDefault", i);
                players[i].SetSelectedAnimAction(Action("a" + i));
            }
            yield return null;
            foreach (var player in players)
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero, _ => throw new InvalidOperationException("host")));

            LogAssert.Expect(LogType.Exception, "InvalidOperationException: host");
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: host");
            _animator.ClearAllAnim();
            foreach (var player in players) Assert.IsNull(player.AnimActionCurrent);
        }

        // 循环的点击动作不会卡住，清掉时不动它：完成回调照原来的时间来
        [UnityTest]
        public IEnumerator LoopClick_ClearAllAnim_NotEnded()
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            FakeActionPlayer.Set(player, "stopAnimActionDelayTime", 0.2f);
            var action = Action("loop");
            action.isLoop = true;
            player.SetSelectedAnimAction(action);
            yield return null;
            int completes = 0;
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero, _ => completes++));
            _animator.ClearAllAnim();
            Assert.AreEqual(0, completes);
            Assert.AreSame(action, player.AnimActionCurrent);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1, completes);
        }

        // 盖住它的是没有人松手的按压（自动触发的就是这样）：按到底后一直占着轨道，不能跟着一直等
        [UnityTest]
        public IEnumerator Drag_SettleCoveredByAutoPress_StillEnds()
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            var other = FakeActionPlayer.Create(_animator, DrivenAction(EAnimActionOperationType.Press));
            var action = SettleAction(false, threshold: 0.5f, isOnRelease: true);
            action.dragSettleSpeed = 1f;
            player.SetSelectedAnimAction(action);
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
            player.OnDragMoveWS(Vector3.up * 0.6f, Vector3.zero);
            player.OnLeftClickUp(Vector3.zero);
            yield return null;
            other.PlayAnimActionByType(EAnimActionSelectType.Order);
            yield return WaitUntil(() => player.AnimActionCurrent == null);
            Assert.IsNotNull(other.AnimActionCurrent);
        }

        // 松手时动画正被别的盖着、写不进去：仍按松手时光标拖到的位置定去向，不按盖住之前的
        [UnityTest]
        public IEnumerator Drag_SettleOnRelease_Covered_UsesReleasedPos([Values(false, true)] bool isPassed, [Values(false, true)] bool isReverse)
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            player.SetSelectedAnimAction(SettleAction(isReverse, threshold: 0.5f, isOnRelease: true));
            int effects = 0;
            Action<AnimActionPlayer, AnimAction> onEffect = (_, __) => effects++;
            AnimActionPlayer.OnAnimActionTakeEffect += onEffect;
            try
            {
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
                player.OnDragMoveWS(Vector3.up * (isPassed ? 0.1f : 0.8f), Vector3.zero);
                _animator.PlayAnim(new AnimData("cover", player.AnimTrackDefault));
                player.OnDragMoveWS(Vector3.up * (isPassed ? 0.8f : 0.1f), Vector3.zero);
                player.OnLeftClickUp(Vector3.zero);
                yield return WaitUntil(() => player.AnimActionCurrent == null);
                Assert.AreEqual(isPassed ? 1 : 0, effects);
            }
            finally { AnimActionPlayer.OnAnimActionTakeEffect -= onEffect; }
        }

        // 自动补完时外部的回调抛异常：报出来，动作照样结束
        [UnityTest]
        public IEnumerator Drag_SettleCallbackThrows_StillEnds()
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            player.SetSelectedAnimAction(SettleAction(false, threshold: 0.5f, isOnRelease: false));
            int completes = 0;
            // 只认自己的播放器：用例中途失败时 finally 不会执行，留着的订阅不能搅乱后面的用例
            Action<AnimActionPlayer, AnimAction> onEffect = (p, __) => { if (p == player) throw new InvalidOperationException("host"); };
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: host");
            AnimActionPlayer.OnAnimActionTakeEffect += onEffect;
            try
            {
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero, _ => completes++));
                player.OnDragMoveWS(Vector3.up * 0.6f, Vector3.zero);
                yield return WaitUntil(() => player.AnimActionCurrent == null);
                Assert.AreEqual(1, completes);
            }
            finally { AnimActionPlayer.OnAnimActionTakeEffect -= onEffect; }
        }

        // 透视相机下，光标的世界坐标有时在碰撞球面上、有时在后面的平面上。光标没动，进度就不能变
        [Test]
        public void Drag_FromPressPos_Perspective_IgnoresDepth()
        {
            CreateManagerWithBar("exp");
            var camera = CreatePlayerCamera();
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            player.transform.position = Vector3.up * 4f;
            var action = DrivenAction(EAnimActionOperationType.Drag);
            action.dragFromPressPos = true;
            action.dampingTime = 0f;
            player.SetSelectedAnimAction(action);
            Vector3 cameraPos = camera.transform.position;

            Assert.IsTrue(player.OnLeftClickDown(Vector3.LerpUnclamped(cameraPos, player.transform.position, 0.95f)));
            player.OnDragMoveWS(player.transform.position, Vector3.zero);
            Assert.AreEqual(0f, _animator.GetAnimProgress(player.AnimTrackDefault), 1e-3f, "光标没动");
            player.OnDragMoveWS(Vector3.LerpUnclamped(cameraPos, player.transform.position + Vector3.up * 0.5f, 1.3f), Vector3.zero);
            Assert.AreEqual(0.5f, _animator.GetAnimProgress(player.AnimTrackDefault), 1e-3f, "在播放器的深度上挪了 0.5");
        }

        // 从按下的位置起算：按偏了也从起点开始，挪多远走多远。不开的照旧按到中心的距离算
        [Test]
        public void Drag_FromPressPos([Values(false, true)] bool isFromPress)
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            int track = player.AnimTrackDefault;
            var action = DrivenAction(EAnimActionOperationType.Drag);
            action.dragFromPressPos = isFromPress;
            action.dampingTime = 0f;
            player.SetSelectedAnimAction(action);

            Assert.IsTrue(player.OnLeftClickDown(Vector3.up * 0.5f));
            player.OnDragMoveWS(Vector3.up * 0.5f, Vector3.zero);
            Assert.AreEqual(isFromPress ? 0f : 0.5f, _animator.GetAnimProgress(track), 1e-4f, "还没挪");
            player.OnDragMoveWS(Vector3.up * 0.75f, Vector3.zero);
            Assert.AreEqual(isFromPress ? 0.25f : 0.75f, _animator.GetAnimProgress(track), 1e-4f, "挪了 0.25");
            player.OnDragMoveWS(Vector3.up * 0.25f, Vector3.zero);
            Assert.AreEqual(isFromPress ? 0f : 0.25f, _animator.GetAnimProgress(track), 1e-4f, "往回挪过了按下的位置");
        }

        // 带结算的拖拽动作：一秒走 10 份进度，免得测试干等
        private static AnimAction SettleAction(bool isReverse, float threshold, bool isOnRelease)
        {
            var action = DrivenAction(EAnimActionOperationType.Drag, isReverse);
            action.dragSettleThreshold = threshold;
            action.dragSettleOnRelease = isOnRelease;
            action.dragSettleSpeed = 10f;
            action.dampingTime = 0f;
            return action;
        }

        [Test]
        public void Rotate_NoAngle_KeepsProgress([Values(false, true)] bool isReverse, [Values(false, true)] bool isCameraLost)
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator);
            int track = player.AnimTrackDefault;
            var camera = CreatePlayerCamera();
            var action = DrivenAction(EAnimActionOperationType.Rotate, isReverse);
            action.dampingTime = 0f;
            player.SetSelectedAnimAction(action);
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
            player.OnDragMoveWS(Vector3.right, Vector3.zero);
            float progress = isReverse ? 0.75f : 0.25f;
            Assert.AreEqual(progress, _animator.GetAnimProgress(track), 0.001f);

            if (isCameraLost) Object.DestroyImmediate(camera.gameObject);
            player.OnDragMoveWS(isCameraLost ? Vector3.down : Vector3.zero, Vector3.zero);

            Assert.AreEqual(progress, _animator.GetAnimProgress(track), 0.001f);
            Assert.AreEqual(2.5f, bar.ProgressValueCurrent, 0.01f);
        }

        // 到头（点击是开播）那一刻，加进度与「生效」的回调里都可能停掉或换掉动作：另一样照样要来，且只来一次
        [UnityTest]
        public IEnumerator ReachEnd_StoppedInCallback_EffectAndProgressBothCount(
            [Values(EAnimActionOperationType.Click, EAnimActionOperationType.Drag, EAnimActionOperationType.Press)] EAnimActionOperationType type,
            [Values(0f, 0.05f)] float dampingTime, [Values(false, true)] bool isInEffect, [Values(false, true)] bool isReplace)
        {
            var bar = CreateManagerWithBar("exp");
            _animator = FakeAnimator.Create();
            _animator.Duration = 60f;
            var player = FakeActionPlayer.Create(_animator);
            var action = DrivenAction(type);
            action.dampingTime = dampingTime;
            player.SetSelectedAnimAction(action);
            int effects = 0, fired = 0;
            void Interrupt()
            {
                if (fired++ > 0) return;
                player.SetSelectedAnimAction(Action("next", EAnimActionOperationType.Drag));
                if (isReplace) Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
                else player.StopCurrentAnimAction();
            }
            Action<AnimActionPlayer, AnimAction> onEffect = (_, a) =>
            {
                Assert.AreSame(action, a, "换播的那条没有拉到头");
                effects++;
                if (isInEffect) Interrupt();
            };
            // 按动画的进度判断到没到头：进度条的读数有误差，差一点点到头的那一帧也会被当成到头
            int track = player.AnimTrackDefault;
            Action onChanged = () =>
            {
                if (!isInEffect && (type == EAnimActionOperationType.Click || _animator.GetAnimProgress(track) >= 1f)) Interrupt();
            };
            AnimActionPlayer.OnAnimActionTakeEffect += onEffect;
            AnimSimulatorManager.OnConditionInputsChanged += onChanged;
            try
            {
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
                if (type == EAnimActionOperationType.Drag) player.OnDragMoveWS(Vector3.up, Vector3.zero);
                yield return WaitUntil(() => fired > 0);
                for (int i = 0; i < 5; i++) yield return null;

                Assert.AreEqual(1, effects);
                Assert.AreEqual(10f, bar.ProgressValueCurrent, 0.02f);
                Assert.AreEqual(isReplace ? "next" : null, player.AnimActionCurrent?.animName);
            }
            finally
            {
                AnimActionPlayer.OnAnimActionTakeEffect -= onEffect;
                AnimSimulatorManager.OnConditionInputsChanged -= onChanged;
            }
        }

        // 在「开始」事件里停掉随机动作、马上再随机播：总次数不超过上限
        [Test]
        public void Random_ReplayedInStarted_StaysWithinLimit([Values(1, 2)] int limit)
        {
            _animator = FakeAnimator.Create();
            var action = Action("a");
            action.randomTypePlayLimit = limit;
            var player = FakeActionPlayer.Create(_animator, action);
            int started = 0;
            Action<AnimActionPlayer, AnimAction> onStarted = (p, _) =>
            {
                if (++started > 5) return;
                p.StopCurrentAnimAction();
                p.PlayAnimActionByType(EAnimActionSelectType.Random);
            };
            AnimActionPlayer.OnAnimActionStarted += onStarted;
            try { player.PlayAnimActionByType(EAnimActionSelectType.Random); }
            finally { AnimActionPlayer.OnAnimActionStarted -= onStarted; }
            Assert.AreEqual(limit, started);
        }

        // 最后一次用掉时「开始」事件抛了异常：照样通知条件变了，否则提示圈一直留着
        [Test]
        public void Random_UsedUpWhileStartedThrows_StillNotifies()
        {
            _animator = FakeAnimator.Create();
            var action = Action("a");
            action.randomTypePlayLimit = 1;
            var player = FakeActionPlayer.Create(_animator, action);
            int notified = 0;
            Action onChanged = () => notified++;
            Action<AnimActionPlayer, AnimAction> onStarted = (_, __) => throw new InvalidOperationException("host");
            AnimSimulatorManager.OnConditionInputsChanged += onChanged;
            AnimActionPlayer.OnAnimActionStarted += onStarted;
            try { Assert.Throws<InvalidOperationException>(() => player.PlayAnimActionByType(EAnimActionSelectType.Random)); }
            finally
            {
                AnimActionPlayer.OnAnimActionStarted -= onStarted;
                AnimSimulatorManager.OnConditionInputsChanged -= onChanged;
            }
            Assert.AreEqual(1, notified);
        }

        // 动画播不出来的不占次数
        [Test]
        public void Random_BackendFails_NotCounted()
        {
            _animator = FakeAnimator.Create();
            var action = Action("a");
            action.randomTypePlayLimit = 1;
            var player = FakeActionPlayer.Create(_animator, action);
            _animator.FailPlay = true;
            player.PlayAnimActionByType(EAnimActionSelectType.Random);
            Assert.IsNull(player.AnimActionCurrent);

            _animator.FailPlay = false;
            player.PlayAnimActionByType(EAnimActionSelectType.Random);
            Assert.IsNotNull(player.AnimActionCurrent);
            player.StopCurrentAnimAction();
            player.PlayAnimActionByType(EAnimActionSelectType.Random);
            Assert.IsNull(player.AnimActionCurrent, "用完了");
        }

        // 在「开始」事件里取消点击动作：它不生效，也不能让换播的那条提前生效
        [Test]
        public void Click_CancelledInStarted_NoEffect([Values(false, true)] bool isReplace)
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator, Action("next", EAnimActionOperationType.Drag));
            player.SetSelectedAnimAction(Action("wave"));
            int effects = 0;
            Action<AnimActionPlayer, AnimAction> onEffect = (_, __) => effects++;
            Action<AnimActionPlayer, AnimAction> onStarted = (p, a) =>
            {
                if (a.animName != "wave") return;
                p.StopCurrentAnimAction();
                if (isReplace) p.PlayAnimActionByType(EAnimActionSelectType.Order);
            };
            AnimActionPlayer.OnAnimActionTakeEffect += onEffect;
            AnimActionPlayer.OnAnimActionStarted += onStarted;
            try
            {
                player.OnLeftClickDown(Vector3.zero);
                Assert.AreEqual(0, effects);
            }
            finally
            {
                AnimActionPlayer.OnAnimActionTakeEffect -= onEffect;
                AnimActionPlayer.OnAnimActionStarted -= onStarted;
            }
        }

        #endregion
    }
}
