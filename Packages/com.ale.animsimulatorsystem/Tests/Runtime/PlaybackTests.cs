using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ale.AnimSimulatorSystem.Tests
{
    public class PlaybackTests
    {
        private FakeAnimator _animator;

        private static AnimData Loop(string name) => new AnimData(name, 10, isLoop: true);

        [TearDown]
        public void TearDown()
        {
            if (_animator) Object.DestroyImmediate(_animator.gameObject);
        }

        [Test]
        public void Play_Cover_Stop_ResumesPrevious()
        {
            _animator = FakeAnimator.Create();
            var idle = Loop("idle");
            var wave = Loop("wave");
            _animator.Log.Clear();

            _animator.PlayAnim(idle);
            int tokenIdle = _animator.GetAnimPlayToken(10);
            _animator.PlayAnim(wave);
            _animator.StopAnim(wave);
            _animator.StopAnim(idle);

            CollectionAssert.AreEqual(
                new[] { "Play:body:10:idle", "Play:body:10:wave", "Resume:body:10:idle", "Stop:body:10" },
                _animator.Calls);
            Assert.AreNotEqual(0, tokenIdle);
            Assert.AreEqual(0, _animator.GetAnimPlayToken(10));
        }

        [UnityTest]
        public IEnumerator PlayOnce_Completes_ResumesPreviousAndCallsBack()
        {
            _animator = FakeAnimator.Create();
            _animator.PlayAnim(Loop("idle"));
            _animator.Log.Clear();
            int completed = 0;

            _animator.PlayAnim(new AnimData("wave", 10), _ => completed++);
            yield return new WaitForSeconds(0.3f);

            Assert.AreEqual(1, completed);
            CollectionAssert.AreEqual(new[] { "Play:body:10:wave", "Resume:body:10:idle" }, _animator.Calls);
        }

        [UnityTest]
        public IEnumerator CoveredOnce_Completes_KeepsCurrentPlaying()
        {
            _animator = FakeAnimator.Create();
            var idle = Loop("idle");
            _animator.Log.Clear();
            int completed = 0;

            _animator.PlayAnim(new AnimData("wave", 10), _ => completed++);
            _animator.PlayAnim(idle);
            int tokenIdle = _animator.GetAnimPlayToken(10);
            yield return new WaitForSeconds(0.3f);

            Assert.AreEqual(1, completed);
            CollectionAssert.AreEqual(new[] { "Play:body:10:wave", "Play:body:10:idle" }, _animator.Calls);
            Assert.AreEqual(tokenIdle, _animator.GetAnimPlayToken(10));

            // 被压住的那条已经摘掉，停掉当前这条后轨道应当空出来，而不是把它恢复回来
            _animator.StopAnim(idle);
            Assert.AreEqual("Stop:body:10", _animator.Calls[2]);
        }

        [UnityTest]
        public IEnumerator LoopInterval_HideThenShow_KeepsPlaying()
        {
            var blink = Loop("blink");
            blink.loopIntervalTimeRange = new Vector2(0.05f, 0.05f);
            _animator = FakeAnimator.Create(
                new FAnimStateData { stateName = "idle", animDatas = new[] { blink } },
                new FAnimStateData { stateName = "stay" });
            yield return null; // 等 Start 跑完
            _animator.AddAnimState("stay");
            _animator.AddAnimState("idle");

            _animator.FadeAnimator(false, null, clearAnimOnFadeOut: false);
            yield return new WaitUntil(() => !_animator.Body.gameObject.activeSelf);
            _animator.Log.Clear();
            yield return new WaitForSeconds(0.4f);
            CollectionAssert.DoesNotContain(_animator.Calls, "Play:body:10:blink");

            _animator.FadeAnimator(true);
            yield return new WaitForSeconds(0.4f);
            CollectionAssert.Contains(_animator.Calls, "Play:body:10:blink");

            // 状态移除后调度必须停下。stay 还占着渲染器，物体保持显示，调度没停就会被看到
            _animator.RemoveAnimState("idle");
            _animator.Log.Clear();
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(_animator.Body.gameObject.activeSelf);
            CollectionAssert.DoesNotContain(_animator.Calls, "Play:body:10:blink");
        }

        [UnityTest]
        public IEnumerator State_AddRemove_FadesAndPlays()
        {
            _animator = FakeAnimator.Create(new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } });
            yield return null; // 等 Start 跑完
            _animator.Log.Clear();

            _animator.AddAnimState("idle");
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));

            _animator.RemoveAnimState("idle");
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));

            CollectionAssert.AreEqual(new[] { "Play:body:10:idle", "Stop:body:10", "Clear:body" }, _animator.Calls);
            CollectionAssert.Contains(_animator.Log, "Alpha:body:1");
        }

        // 初始状态在前、后加的在后：同一条轨道上后加的盖住初始的
        [UnityTest]
        public IEnumerator State_AddBeforeStart_KeepsInitialAndAdded()
        {
            _animator = CreateIdleRun();
            _animator.AddAnimState("run");
            yield return null;

            CollectionAssert.AreEqual(new[] { "Play:body:10:idle", "Play:body:10:run" }, _animator.Calls);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator State_SwitchBeforeStart_ReplacesInitial([Values(false, true)] bool isAddAfter)
        {
            _animator = CreateIdleRun();
            _animator.SwitchAnimStateArray(new[] { "run" });
            if (isAddAfter) _animator.AddAnimState("stay");
            yield return null;

            CollectionAssert.AreEqual(isAddAfter ? new[] { "Play:body:10:run", "Play:body:30:stay" } : new[] { "Play:body:10:run" }, _animator.Calls);
        }

        [UnityTest]
        public IEnumerator State_RemoveBeforeStart_DropsInitial()
        {
            _animator = CreateIdleRun();
            _animator.RemoveAnimState("idle");
            yield return null;

            CollectionAssert.IsEmpty(_animator.Calls);
            CollectionAssert.AreEqual(new[] { "idle" }, _animator.StateInitList); // 配置本身不能被改
        }

        private static FakeAnimator CreateIdleRun()
        {
            var animator = FakeAnimator.Create(
                new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } },
                new FAnimStateData { stateName = "run", animDatas = new[] { Loop("run") } },
                new FAnimStateData { stateName = "stay", animDatas = new[] { new AnimData("stay", 30, isLoop: true) } });
            animator.StateInitList = new[] { "idle" };
            return animator;
        }

        [UnityTest]
        public IEnumerator Actor_HideThenShow_OnlyShownRenderersReturn([Values(false, true)] bool isBodyShown)
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, isBodyShown ? new[] { "idle", "ride" } : new[] { "ride" });
            float bodyAlpha = isBodyShown ? 1f : 0f;
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(bodyAlpha, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(1f, _animator.AlphaOf(part));
            _animator.Log.Clear();

            actor.FadeOut();
            actor.FadeOut(); // 重复隐藏不能把记住的冲掉
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(0f, _animator.AlphaOf(part));
            Assert.IsFalse(part.gameObject.activeSelf);

            actor.FadeIn();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(bodyAlpha, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(1f, _animator.AlphaOf(part));
            CollectionAssert.IsEmpty(_animator.Calls); // 只是隐藏，动画没有清掉重播
        }

        // 隐藏期间换了状态的，恢复时不能把旧状态的模型带回来
        [UnityTest]
        public IEnumerator Actor_SwitchStateWhileHidden_OldRendererStaysHidden()
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "idle");
            yield return new WaitForSeconds(0.2f);

            actor.FadeOut();
            yield return new WaitForSeconds(0.2f);
            _animator.SwitchAnimStateArray(new[] { "ride" });
            actor.FadeIn();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(1f, _animator.AlphaOf(part));
        }

        // 隐藏期间状态都移除了：没有要显示的，默认模型也不该冒出来
        [UnityTest]
        public IEnumerator Actor_RemoveStateWhileHidden_NothingReturns()
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "ride");
            yield return new WaitForSeconds(0.2f);

            actor.FadeOut();
            _animator.RemoveAnimState("ride");
            actor.FadeIn();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(0f, _animator.AlphaOf(part));
        }

        [UnityTest]
        public IEnumerator ClearAllAnim_ClearsRendererWithoutState()
        {
            _animator = FakeAnimator.Create();
            var part = FakeAnimator.NewRenderer("part");
            part.transform.SetParent(_animator.transform);
            yield return null;
            _animator.PlayAnim(part, Loop("idle"));
            _animator.ClearAllAnim();
            CollectionAssert.Contains(_animator.Calls, "Clear:part");
        }

        // 没有状态、靠「初始化时显示」露面的角色
        [UnityTest]
        public IEnumerator Actor_DisplayOnInitWithoutState_HidesAndReturns()
        {
            _animator = FakeAnimator.Create(true);
            var actor = AddActor();
            yield return null;
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));

            actor.FadeOut();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            actor.FadeIn();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
        }

        private AnimActor CreateActorWithPart(Component part, params string[] states)
        {
            _animator = FakeAnimator.Create(
                new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } },
                new FAnimStateData { stateName = "ride", renderer = part, animDatas = new[] { new AnimData("ride", 11, isLoop: true) } });
            _animator.StateInitList = states;
            return AddActor();
        }

        private AnimActor AddActor()
        {
            var actor = _animator.gameObject.AddComponent<AnimActor>();
            typeof(AnimActor).GetField("animator", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(actor, _animator);
            return actor;
        }

        [UnityTest]
        public IEnumerator SwitchState_SameRenderer_KeepsAlpha()
        {
            _animator = FakeAnimator.Create(
                new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } },
                new FAnimStateData { stateName = "run", animDatas = new[] { Loop("run") } });
            yield return null; // 等 Start 跑完
            _animator.SwitchAnimStateArray(new[] { "idle" });
            yield return new WaitForSeconds(0.2f);
            _animator.Log.Clear();

            _animator.SwitchAnimStateArray(new[] { "run" });
            yield return new WaitForSeconds(0.2f);

            // 透明度一次都没写过，自然也没有淡出收尾的 Clear
            CollectionAssert.AreEqual(new[] { "Stop:body:10", "Play:body:10:run" }, _animator.Log);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));

            // 占住的计数要还清：移除最后一个状态时仍会淡出
            _animator.RemoveAnimState("run");
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
        }

        [UnityTest]
        public IEnumerator SwitchState_Hidden_ShowsAgain()
        {
            _animator = FakeAnimator.Create(
                new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } },
                new FAnimStateData { stateName = "run", animDatas = new[] { Loop("run") } });
            yield return null; // 等 Start 跑完
            _animator.SwitchAnimStateArray(new[] { "idle" });
            yield return new WaitForSeconds(0.2f);

            // 淡出还没走完就切状态
            _animator.FadeAnimator(false);
            _animator.SwitchAnimStateArray(new[] { "run" });
            yield return new WaitForSeconds(0.2f);

            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual("Play:body:10:run", _animator.Calls[_animator.Calls.Count - 1]);
        }

        [UnityTest]
        public IEnumerator SwitchState_OtherRenderer_CrossFades()
        {
            var part = FakeAnimator.NewRenderer("part");
            _animator = FakeAnimator.Create(
                new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } },
                new FAnimStateData { stateName = "ride", renderer = part, animDatas = new[] { Loop("ride") } });
            yield return null; // 等 Start 跑完
            _animator.SwitchAnimStateArray(new[] { "idle" });
            yield return new WaitForSeconds(0.2f);

            // 前后两个状态用的是同一条轨道，但旧的已经让出，不该警告
            _animator.SwitchAnimStateArray(new[] { "ride" });
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body)); // 刚开始淡，不是瞬间切换
            Assert.AreEqual(0f, _animator.AlphaOf(part));
            yield return new WaitForSeconds(0.2f);

            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(1f, _animator.AlphaOf(part));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator SwitchState_KeptStateLostItsRenderer_StillFadesOut()
        {
            var part = FakeAnimator.NewRenderer("part");
            _animator = FakeAnimator.Create(
                new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } },
                new FAnimStateData { stateName = "ride", renderer = part });
            yield return null; // 等 Start 跑完
            _animator.SwitchAnimStateArray(new[] { "idle", "ride" });
            yield return new WaitForSeconds(0.2f);

            // ride 的模型没了，会回退到 body，但它从没给 body 计过数
            Object.DestroyImmediate(part.gameObject);
            _animator.SwitchAnimStateArray(new[] { "ride" });
            yield return new WaitForSeconds(0.2f);

            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
        }

        [UnityTest]
        public IEnumerator SwitchState_UnknownName_WarnsWithAvailableNames()
        {
            _animator = FakeAnimator.Create(
                new FAnimStateData { stateName = "idle" }, new FAnimStateData { stateName = "run" });
            yield return null; // 等 Start 跑完

            LogAssert.Expect(LogType.Warning, new Regex("rnu.*FakeActor.*idle.*run"));
            _animator.SwitchAnimStateArray(new[] { "rnu" });
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator TwoRenderers_SameTrack_WarnsOnce()
        {
            var blink = Loop("blink");
            blink.startDelayTime = 0.05f; // 还没起播也算占用
            _animator = FakeAnimator.Create(
                new FAnimStateData { stateName = "body", animDatas = new[] { blink } },
                new FAnimStateData { stateName = "part", renderer = FakeAnimator.NewRenderer("part"), animDatas = new[] { Loop("blink"), Loop("blink") } });
            yield return null; // 等 Start 跑完

            LogAssert.Expect(LogType.Warning, new Regex("轨道 10 .*body.*part"));
            _animator.SwitchAnimStateArray(new[] { "body", "part" });
            _animator.PlayAnim(Loop("wave"));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator TwoRenderers_ActionOnPartTrack_Warns()
        {
            _animator = FakeAnimator.Create(new FAnimStateData
                { stateName = "part", renderer = FakeAnimator.NewRenderer("part"), animDatas = new[] { Loop("idle") } });
            yield return null; // 等 Start 跑完
            _animator.AddAnimState("part");

            LogAssert.Expect(LogType.Warning, new Regex("轨道 10 .*part.*body"));
            _animator.PlayAnim(new AnimData("wave", 10));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator TwoRenderers_StateOnActionTrack_Warns()
        {
            _animator = FakeAnimator.Create(new FAnimStateData
                { stateName = "part", renderer = FakeAnimator.NewRenderer("part"), animDatas = new[] { Loop("idle") } });
            yield return null; // 等 Start 跑完
            _animator.PlayAnim(Loop("wave"));

            LogAssert.Expect(LogType.Warning, new Regex("轨道 10 .*body.*part"));
            _animator.AddAnimState("part");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator TwoRenderers_OwnTracks_BothPlayWithoutWarning()
        {
            _animator = FakeAnimator.Create(
                new FAnimStateData { stateName = "body", animDatas = new[] { Loop("idle") } },
                new FAnimStateData { stateName = "part", renderer = FakeAnimator.NewRenderer("part"), animDatas = new[] { new AnimData("idle", 11, isLoop: true) } });
            yield return null; // 等 Start 跑完

            _animator.SwitchAnimStateArray(new[] { "body", "part" });

            CollectionAssert.AreEqual(new[] { "Play:body:10:idle", "Play:part:11:idle" }, _animator.Calls);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ActionPlayer_ClickAction_PlaysAndCompletes()
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator, new AnimAction { animName = "wave" });
            int completed = 0;
            _animator.Log.Clear();

            player.PlayAnimActionByType(EAnimActionSelectType.Order, _ => completed++);
            Assert.IsNotNull(player.AnimActionCurrent);
            yield return new WaitForSeconds(0.3f);

            Assert.IsNull(player.AnimActionCurrent);
            Assert.AreEqual(1, completed);
            int track = player.AnimTrackDefault;
            CollectionAssert.AreEqual(new[] { $"Play:body:{track}:wave", $"Stop:body:{track}" }, _animator.Calls);
        }
    }
}
