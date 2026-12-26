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
    }
}
