using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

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

        // state：换到另一个模型的状态，还是同一个模型的另一个状态。isSettled：隐藏的淡出走完了才切，还是同一帧就切
        [UnityTest]
        public IEnumerator Actor_SwitchStateWhileHidden_NothingShowsUntilFadeIn(
            [Values("ride", "run")] string state, [Values(false, true)] bool isSettled, [Values(false, true)] bool isBack)
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "idle");
            _animator.FadeDuration = 0.1f;
            yield return new WaitForSeconds(0.3f);

            actor.FadeOut();
            if (isSettled) yield return new WaitForSeconds(0.3f);
            _animator.SwitchAnimStateArray(new[] { state });
            if (isBack) _animator.SwitchAnimStateArray(new[] { "idle" });

            // 只会越来越淡，没有哪个模型又亮起来
            float bodyAlpha = _animator.AlphaOf(_animator.Body);
            Assert.AreEqual(isSettled ? 0f : 1f, bodyAlpha, "淡出途中切换状态，模型不能突然消失");
            for (float time = 0f; time < 0.3f; time += Time.deltaTime)
            {
                yield return null;
                Assert.LessOrEqual(_animator.AlphaOf(_animator.Body), bodyAlpha);
                Assert.AreEqual(0f, _animator.AlphaOf(part));
                bodyAlpha = _animator.AlphaOf(_animator.Body);
            }
            yield return null; // 卡顿的那一帧里，协程比补间先走
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            Assert.IsFalse(_animator.Body.gameObject.activeSelf);
            Assert.IsFalse(part.gameObject.activeSelf);

            actor.FadeIn();
            yield return new WaitForSeconds(0.3f);
            bool isPart = state == "ride" && !isBack;
            Assert.AreEqual(isPart ? 0f : 1f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(isPart ? 1f : 0f, _animator.AlphaOf(part));
            // 动画也在播，没有被旧状态的淡出收尾清掉
            string anim = isBack ? "body:10:idle" : isPart ? "part:11:ride" : "body:10:run";
            Assert.AreEqual("Play:" + anim, _animator.Calls[_animator.Calls.Count - 1]);
        }

        // 隐藏期间加进来又移除的，恢复时不出现也不播
        [UnityTest]
        public IEnumerator Actor_AddThenRemoveWhileHidden_NeverShows([Values(false, true)] bool isClearAll)
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "idle");
            yield return new WaitForSeconds(0.2f);

            actor.FadeOut();
            _animator.AddAnimState("ride");
            if (isClearAll) _animator.ClearAllAnim();
            else _animator.RemoveAnimState("ride");
            yield return new WaitForSeconds(0.2f);
            actor.FadeIn();
            yield return new WaitForSeconds(0.2f);

            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(0f, _animator.AlphaOf(part));
            Assert.IsFalse(part.gameObject.activeSelf);
            CollectionAssert.DoesNotContain(_animator.Calls, "Play:part:11:ride");
        }

        // 两个状态共用一个等着恢复的模型，恢复时两边的动画都要播；移除其中一个，模型仍要出现
        [UnityTest]
        public IEnumerator Actor_AddTwoStatesOnPartWhileHidden_BothPlayOnFadeIn([Values(false, true)] bool isRemoveOne)
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part);
            yield return new WaitForSeconds(0.2f);

            actor.FadeOut();
            _animator.AddAnimState("ride");
            _animator.AddAnimState("wave");
            if (isRemoveOne) _animator.RemoveAnimState("ride");
            _animator.Log.Clear();
            actor.FadeIn();
            yield return new WaitForSeconds(0.2f);

            Assert.AreEqual(1f, _animator.AlphaOf(part));
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            CollectionAssert.AreEqual(isRemoveOne ? new[] { "Play:part:12:wave" } : new[] { "Play:part:11:ride", "Play:part:12:wave" }, _animator.Calls);
        }

        // 默认模型本来就在显示（没有状态），隐藏期间才加上用它的状态：恢复时照常淡入，不是直接跳到全显
        [UnityTest]
        public IEnumerator Actor_AddStateOnHiddenBody_FadesInAndPlays()
        {
            _animator = FakeAnimator.Create(true, new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } });
            _animator.FadeDuration = 0.3f;
            var actor = AddActor();
            yield return null;
            actor.FadeOut();
            yield return new WaitForSeconds(0.5f);
            _animator.AddAnimState("idle");
            CollectionAssert.IsEmpty(_animator.Calls);

            actor.FadeIn();
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
            CollectionAssert.AreEqual(new[] { "Play:body:10:idle" }, _animator.Calls);
        }

        // 动画组件还没初始化就隐藏：初始状态也等恢复时才出现
        [UnityTest]
        public IEnumerator Actor_HideBeforeStart_InitialStateWaitsForFadeIn()
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "ride");
            actor.FadeOut();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, _animator.AlphaOf(part));

            actor.FadeIn();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, _animator.AlphaOf(part));
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            CollectionAssert.AreEqual(new[] { "Play:part:11:ride" }, _animator.Calls);
        }

        // 刚实例化就 FadeIn，初始状态还没应用：没有状态在用的默认模型不能跟着冒出来
        [UnityTest]
        public IEnumerator Actor_FadeInBeforeStart_OnlyInitialStateShows([Values(false, true)] bool isHiddenFirst)
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "ride");
            if (isHiddenFirst) actor.FadeOut();
            actor.FadeIn();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, _animator.AlphaOf(part));
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            CollectionAssert.AreEqual(new[] { "Play:part:11:ride" }, _animator.Calls);
        }

        // 隐藏的淡出收尾停用模型时，挂在模型下面的组件在 OnDisable 里换了状态：随后恢复显示，模型不能又自己消失
        [UnityTest]
        public IEnumerator Actor_SwitchStateInHideFinish_StaysShownAfterFadeIn()
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "idle");
            _animator.FadeDuration = 0.2f;
            yield return new WaitForSeconds(0.4f);

            bool isSwitched = false;
            var probe = new GameObject("Probe").AddComponent<DisableProbe>();
            probe.transform.SetParent(_animator.Body.transform);
            probe.Disabled = () =>
            {
                if (isSwitched) return;
                isSwitched = true;
                _animator.SwitchAnimStateArray(new[] { "run" });
            };
            actor.FadeOut();
            while (!isSwitched) yield return null;
            actor.FadeIn();
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(_animator.Body.gameObject.activeSelf);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
        }

        private sealed class DisableProbe : MonoBehaviour
        {
            public Action Disabled;
            private void OnDisable() => Disabled?.Invoke();
        }

        // 用 FadeOut 隐藏、却直接用 FadeAnimator 恢复的：照样出现并播放，之后加的状态也不再等
        [UnityTest]
        public IEnumerator Actor_HiddenThenFadeAnimator_EndsHiding()
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "idle");
            yield return new WaitForSeconds(0.2f);

            actor.FadeOut();
            _animator.SwitchAnimStateArray(new[] { "run" });
            _animator.FadeAnimator(true);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual("Play:body:10:run", _animator.Calls[_animator.Calls.Count - 1]);

            _animator.AddAnimState("ride");
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, _animator.AlphaOf(part));
        }

        // 直接用 FadeAnimator 恢复的是另一个模型：等着的也一起出现，不会卡住
        [UnityTest]
        public IEnumerator Actor_HiddenThenFadeAnimatorOther_WaitingShowsToo()
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "idle");
            yield return new WaitForSeconds(0.2f);

            actor.FadeOut();
            _animator.SwitchAnimStateArray(new[] { "ride" });
            _animator.FadeAnimator(true);
            _animator.AddAnimState("wave");
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, _animator.AlphaOf(part));
            CollectionAssert.IsSubsetOf(new[] { "Play:part:11:ride", "Play:part:12:wave" }, _animator.Calls);
        }

        // 等着显示的模型又被单独淡出过，恢复时动画仍要补播
        [UnityTest]
        public IEnumerator Actor_WaitingFadedOutByHost_StillPlaysOnFadeIn()
        {
            var actor = CreateActorWithPart(FakeAnimator.NewRenderer("part"), "idle");
            yield return new WaitForSeconds(0.2f);

            actor.FadeOut();
            _animator.SwitchAnimStateArray(new[] { "run" });
            _animator.FadeAnimator(false, null, clearAnimOnFadeOut: false);
            yield return new WaitForSeconds(0.2f);
            actor.FadeIn();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual("Play:body:10:run", _animator.Calls[_animator.Calls.Count - 1]);
        }

        // 隐藏期间换完状态接着播的动画，不能被旧状态的淡出收尾清掉
        [UnityTest]
        public IEnumerator Actor_PlayAnimAfterSwitchWhileHidden_NotCleared([Values(false, true)] bool isSettled)
        {
            var actor = CreateActorWithPart(FakeAnimator.NewRenderer("part"), "idle");
            yield return new WaitForSeconds(0.2f);

            actor.FadeOut();
            if (isSettled) yield return new WaitForSeconds(0.2f);
            _animator.SwitchAnimStateArray(new[] { "run" });
            _animator.PlayAnim(new AnimData("act", 20, isLoop: true));
            yield return new WaitForSeconds(0.2f);
            actor.FadeIn();
            yield return new WaitForSeconds(0.2f);
            var calls = _animator.Calls;
            Assert.Less(calls.LastIndexOf("Clear:body"), calls.IndexOf("Play:body:20:act"));
            Assert.AreEqual("Play:body:10:run", calls[calls.Count - 1]);
        }

        // 退场：正在显示的模型一起淡出。withBody：默认模型也在显示
        [UnityTest]
        public IEnumerator DestroyAnim_FadesAllShown([Values(false, true)] bool withBody)
        {
            var part = FakeAnimator.NewRenderer("part");
            CreateActorWithPart(part, withBody ? new[] { "idle", "ride" } : new[] { "ride" });
            _animator.FadeDuration = 0.3f;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1f, _animator.AlphaOf(part));

            Assert.IsTrue(_animator.DestroyAnim(out float delay));
            Assert.AreEqual(0.3f, delay);
            yield return new WaitForSeconds(0.1f);
            Assert.That(_animator.AlphaOf(part), Is.GreaterThan(0f).And.LessThan(1f)); // 正在淡，不是突然消失
            Assert.That(_animator.AlphaOf(_animator.Body), withBody ? Is.GreaterThan(0f).And.LessThan(1f) : Is.EqualTo(0f));
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0f, _animator.AlphaOf(part));
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            Assert.IsFalse(part.gameObject.activeSelf);
            CollectionAssert.IsSubsetOf(new[] { "Clear:part", "Clear:body" }, _animator.Calls);
        }

        // 刚换了模型就退场：旧模型还在淡出，要接着淡，不能突然消失
        [UnityTest]
        public IEnumerator DestroyAnim_WhileCrossFading_OldRendererKeepsFading()
        {
            var part = FakeAnimator.NewRenderer("part");
            CreateActorWithPart(part, "idle");
            _animator.FadeDuration = 0.3f;
            yield return new WaitForSeconds(0.5f);
            _animator.SwitchAnimStateArray(new[] { "ride" });
            yield return new WaitForSeconds(0.1f);
            float alpha = _animator.AlphaOf(_animator.Body);
            Assert.That(alpha, Is.GreaterThan(0f).And.LessThan(1f));

            _animator.DestroyAnim(out _);
            Assert.AreEqual(alpha, _animator.AlphaOf(_animator.Body));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(0f, _animator.AlphaOf(part));
        }

        // 退场等待期间又要求同样的淡出（移除状态、切走状态、再退场一次）：不重新计时，到时间已经全透明
        [UnityTest]
        public IEnumerator DestroyAnim_FadeAskedAgain_KeepsTiming([Values("remove", "switch", "destroy")] string how)
        {
            _animator = FakeAnimator.Create(new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } });
            _animator.StateInitList = new[] { "idle" };
            yield return new WaitForSeconds(0.2f);
            _animator.FadeDuration = 0.5f;
            Assert.IsTrue(_animator.DestroyAnim(out float delay));
            float end = Time.time + delay;
            yield return new WaitForSeconds(0.3f);
            float alpha = HalfAlpha(_animator.Body);

            if (how == "remove") _animator.RemoveAnimState("idle");
            else if (how == "switch") _animator.SwitchAnimStateArray(new string[0]);
            else _animator.DestroyAnim(out _);
            Assert.AreEqual(alpha, _animator.AlphaOf(_animator.Body));
            while (Time.time < end) yield return null;
            yield return null; // 补间与计时差一帧
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            Assert.IsFalse(_animator.Body.gameObject.activeSelf);
            Assert.AreEqual(1, _animator.Calls.Count(x => x == "Clear:body"));
        }

        // 淡出途中又淡入，清动画触发的事件里还要求了一次淡出：以外层的淡入为准，之后再要求淡出的照常淡出
        [UnityTest]
        public IEnumerator FadeAnimator_FadeOutAskedInClearEvent_NextFadeOutWorks()
        {
            _animator = FakeAnimator.Create();
            yield return null;
            _animator.FadeAnimator(true);
            yield return new WaitForSeconds(0.1f);
            _animator.FadeDuration = 0.3f;
            _animator.FadeAnimator(false);
            _animator.OnClear = () => { _animator.OnClear = null; _animator.FadeAnimator(false); };
            _animator.FadeAnimator(true);
            Assert.IsNull(_animator.OnClear);
            _animator.FadeAnimator(false);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            Assert.IsFalse(_animator.Body.gameObject.activeSelf);
        }

        // 临时隐藏到一半退场：改成淡完清掉动画
        [UnityTest]
        public IEnumerator DestroyAnim_WhileHiding_ClearsAnim()
        {
            _animator = FakeAnimator.Create(new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } });
            _animator.StateInitList = new[] { "idle" };
            var actor = AddActor();
            yield return new WaitForSeconds(0.2f);
            _animator.FadeDuration = 0.3f;
            actor.FadeOut();
            yield return new WaitForSeconds(0.1f);
            _animator.DestroyAnim(out _);
            yield return new WaitForSeconds(0.5f);
            CollectionAssert.Contains(_animator.Calls, "Clear:body");
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
        }

        // 只有默认模型的角色：淡出、清动画、停用。不管当时是不是在显示都返回真与淡出时长
        [UnityTest]
        public IEnumerator DestroyAnim_SingleRenderer([Values(false, true)] bool isShown)
        {
            _animator = FakeAnimator.Create(new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } });
            if (isShown) _animator.StateInitList = new[] { "idle" };
            _animator.FadeDuration = 0.3f;
            yield return new WaitForSeconds(0.5f);
            _animator.Log.Clear();

            Assert.IsTrue(_animator.DestroyAnim(out float delay));
            Assert.AreEqual(0.3f, delay);
            yield return new WaitForSeconds(0.1f);
            Assert.That(_animator.AlphaOf(_animator.Body), isShown ? Is.GreaterThan(0f).And.LessThan(1f) : Is.EqualTo(0f));
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            Assert.IsFalse(_animator.Body.gameObject.activeSelf);
            CollectionAssert.AreEqual(new[] { "Clear:body" }, _animator.Calls);
        }

        // 没有默认模型：专用模型在显示的照样淡出并要求等待；什么都没有的返回假
        [UnityTest]
        public IEnumerator DestroyAnim_NoDefaultRenderer([Values(false, true)] bool isPartShown)
        {
            var part = FakeAnimator.NewRenderer("part");
            CreateActorWithPart(part, isPartShown ? new[] { "ride" } : new string[0]);
            yield return new WaitForSeconds(0.2f);
            Object.DestroyImmediate(_animator.Body.gameObject);

            Assert.AreEqual(isPartShown, _animator.DestroyAnim(out float delay));
            Assert.AreEqual(isPartShown ? 0.02f : -1f, delay);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, _animator.AlphaOf(part));
        }

        // 接下来的淡入淡出要从现在的透明度接着走：当场不变，之后只朝一个方向走，直到终点
        private IEnumerator AssertFades(Component renderer, float alpha, bool isFadeIn, float time = 0.8f)
        {
            Assert.AreEqual(alpha, _animator.AlphaOf(renderer), "透明度不能当场跳变");
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                yield return null;
                float alphaNew = _animator.AlphaOf(renderer);
                Assert.That(alphaNew, isFadeIn ? Is.GreaterThanOrEqualTo(alpha) : Is.LessThanOrEqualTo(alpha));
                alpha = alphaNew;
            }
            Assert.AreEqual(isFadeIn ? 1f : 0f, alpha);
        }

        // 等到某个渲染器淡到一半，返回当时的透明度
        private float HalfAlpha(Component renderer)
        {
            float alpha = _animator.AlphaOf(renderer);
            Assert.That(alpha, Is.GreaterThan(0f).And.LessThan(1f), "应当正淡到一半");
            return alpha;
        }

        // 淡入到一半反过来：从当时的透明度降到 0。isBodySelf：渲染器与动画组件同体，不能停用
        [UnityTest]
        public IEnumerator FadeInReversed_FallsFromCurrentAlpha([Values("DestroyAnim", "FadeOut", "RemoveState")] string exit, [Values(false, true)] bool isBodySelf)
        {
            _animator = FakeAnimator.Create(false, isBodySelf, new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } });
            _animator.StateInitList = new[] { "idle" };
            _animator.FadeDuration = 0.6f;
            var actor = AddActor();
            yield return new WaitForSeconds(0.2f);

            float alpha = HalfAlpha(_animator.Body);
            if (exit == "FadeOut") actor.FadeOut();
            else if (exit == "RemoveState") _animator.RemoveAnimState("idle");
            else Assert.IsTrue(_animator.DestroyAnim(out float delay) && delay == 0.6f);
            yield return AssertFades(_animator.Body, alpha, false);
            Assert.AreEqual(isBodySelf, _animator.Body.gameObject.activeSelf);
            Assert.AreEqual(exit == "FadeOut" ? 0 : 1, _animator.Calls.Count(x => x.StartsWith("Clear:")));
        }

        // 淡入到一半又要求淡入：照原来的走完，不跳到全显，也不重新计时。之后反过来照常从当时的透明度降
        [UnityTest]
        public IEnumerator FadeInAskedAgain_KeepsTiming([Values(false, true)] bool isReversed, [Values(false, true)] bool isBodySelf)
        {
            _animator = FakeAnimator.Create(false, isBodySelf, new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } });
            _animator.FadeDuration = 0.8f;
            yield return new WaitForSeconds(0.1f); // 躲开刚加载完卡顿的那一帧
            _animator.AddAnimState("idle");
            yield return new WaitForSeconds(0.4f);

            float alpha = HalfAlpha(_animator.Body);
            _animator.FadeAnimator(true);
            _animator.FadeAnimator(true);
            if (isReversed) _animator.DestroyAnim(out _);
            // 只剩一半：重新计时的话，到这时还没淡完
            yield return AssertFades(_animator.Body, alpha, !isReversed, isReversed ? 1f : 0.6f);
            Assert.AreEqual(isReversed ? 1 : 0, _animator.Calls.Count(x => x.StartsWith("Clear:")));
        }

        // 淡出到一半反过来：从当时的透明度升到 1，物体不停用。原本要清动画的当场清掉，只是隐藏的留着
        [UnityTest]
        public IEnumerator FadeOutReversed_RisesFromCurrentAlpha([Values(false, true)] bool isClear, [Values(false, true)] bool isBodySelf)
        {
            _animator = FakeAnimator.Create(false, isBodySelf, new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } });
            _animator.StateInitList = new[] { "idle" };
            yield return new WaitForSeconds(0.2f);
            _animator.FadeDuration = 0.6f;
            bool isDisabled = false;
            _animator.Body.gameObject.AddComponent<DisableProbe>().Disabled = () => isDisabled = true;

            _animator.FadeAnimator(false, clearAnimOnFadeOut: isClear);
            yield return new WaitForSeconds(0.2f);
            float alpha = HalfAlpha(_animator.Body);
            _animator.Log.Clear();
            _animator.FadeAnimator(true);
            Assert.AreEqual(isClear ? 1 : 0, _animator.Calls.Count);
            yield return AssertFades(_animator.Body, alpha, true);
            Assert.IsFalse(isDisabled, "没有真的隐藏过，物体不该停用");
            Assert.AreEqual(isClear ? 1 : 0, _animator.Calls.Count);
        }

        // 反复隐藏、恢复：每次都接着走，动画一直留着
        [UnityTest]
        public IEnumerator Actor_HideShowRepeatedly_NeverJumps()
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "idle", "ride");
            yield return new WaitForSeconds(0.2f);
            _animator.FadeDuration = 0.6f;
            _animator.Log.Clear();

            for (int i = 0; i < 6; i++)
            {
                float body = _animator.AlphaOf(_animator.Body), ride = _animator.AlphaOf(part);
                if (i % 2 == 0) actor.FadeOut();
                else actor.FadeIn();
                Assert.AreEqual(i % 2 == 0, _animator.IsHiding);
                Assert.AreEqual(body, _animator.AlphaOf(_animator.Body));
                Assert.AreEqual(ride, _animator.AlphaOf(part));
                yield return new WaitForSeconds(0.1f);
                HalfAlpha(part);
            }
            actor.FadeOut();
            actor.FadeIn();
            yield return AssertFades(part, _animator.AlphaOf(part), true);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
            CollectionAssert.IsEmpty(_animator.Calls);
        }

        // 换到另一个模型又马上换回来：两个模型都从当时的透明度接着走，旧动画先清掉，再播新的
        [UnityTest]
        public IEnumerator SwitchState_ThereAndBack_ContinuesAndClearsOldAnim([Values("idle", "run")] string stateBack)
        {
            var part = FakeAnimator.NewRenderer("part");
            CreateActorWithPart(part, "idle");
            yield return new WaitForSeconds(0.2f);
            _animator.FadeDuration = 0.6f;
            _animator.PlayAnim(new AnimData("act", 20, isLoop: true)); // 不属于状态的动画，换状态时靠淡出收尾清

            _animator.SwitchAnimStateArray(new[] { "ride" });
            yield return new WaitForSeconds(0.2f);
            float alpha = HalfAlpha(_animator.Body), alphaPart = HalfAlpha(part);
            _animator.Log.Clear();
            _animator.SwitchAnimStateArray(new[] { stateBack });
            Assert.AreEqual(alphaPart, _animator.AlphaOf(part));
            Assert.IsTrue(_animator.Body.gameObject.activeSelf);
            yield return AssertFades(_animator.Body, alpha, true);
            Assert.AreEqual(0f, _animator.AlphaOf(part));
            Assert.IsFalse(part.gameObject.activeSelf);
            CollectionAssert.AreEqual(new[] { "Stop:part:11", "Clear:body", "Play:body:10:" + stateBack, "Clear:part" }, _animator.Calls);
        }

        // 隐藏到一半换状态，又马上恢复：接着当时的透明度升回来，只播新状态的动画
        [UnityTest]
        public IEnumerator Actor_SwitchWhileHidingThenShow_Continues([Values("ride", "run")] string state)
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "idle");
            yield return new WaitForSeconds(0.2f);
            _animator.FadeDuration = 0.6f;

            actor.FadeOut();
            yield return new WaitForSeconds(0.1f);
            _animator.Log.Clear();
            float alpha = HalfAlpha(_animator.Body);
            _animator.SwitchAnimStateArray(new[] { state });
            Assert.AreEqual(alpha, _animator.AlphaOf(_animator.Body));
            yield return new WaitForSeconds(0.1f);
            alpha = HalfAlpha(_animator.Body);
            actor.FadeIn();
            Assert.IsFalse(_animator.IsHiding);
            bool isPart = state == "ride";
            yield return AssertFades(_animator.Body, alpha, !isPart);
            Assert.AreEqual(isPart ? 1f : 0f, _animator.AlphaOf(part));
            CollectionAssert.AreEqual(isPart
                ? new[] { "Stop:body:10", "Play:part:11:ride", "Clear:body" }
                : new[] { "Stop:body:10", "Clear:body", "Play:body:10:run" }, _animator.Calls);
        }

        // 还没 Start 就退场：画面上始终什么都没有；「初始化时显示」的从显示的样子淡出。之后再加状态照常显示
        [UnityTest]
        public IEnumerator DestroyAnim_BeforeStart_NothingAppears([Values(false, true)] bool isDisplayOnInit, [Values(false, true)] bool isAddedBefore)
        {
            var part = FakeAnimator.NewRenderer("part");
            _animator = FakeAnimator.Create(isDisplayOnInit,
                new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } },
                new FAnimStateData { stateName = "ride", renderer = part, animDatas = new[] { new AnimData("ride", 11, isLoop: true) } });
            _animator.StateInitList = new[] { "idle", "ride" };
            if (isAddedBefore) _animator.AddAnimState("ride");
            _animator.FadeDuration = 0.2f;

            Assert.AreEqual(isDisplayOnInit, _animator.DestroyAnim(out float delay));
            Assert.AreEqual(isDisplayOnInit ? 0.2f : -1f, delay);
            for (float time = 0f; time < 0.3f; time += Time.deltaTime)
            {
                yield return null;
                Assert.AreEqual(0f, _animator.AlphaOf(part));
                Assert.IsFalse(part.gameObject.activeSelf);
                if (!isDisplayOnInit) Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            }
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            Assert.IsFalse(_animator.Body.gameObject.activeSelf);
            Assert.IsEmpty(_animator.Calls.Where(x => x.StartsWith("Play:")));

            _animator.AddAnimState("idle");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual("Play:body:10:idle", _animator.Calls.Last());
        }

        // 还没 Start 就退场，又在 Start 之前重新加了状态：只出现新加的
        [UnityTest]
        public IEnumerator DestroyAnim_BeforeStartThenAdd_OnlyNewStateShows()
        {
            var part = FakeAnimator.NewRenderer("part");
            CreateActorWithPart(part, "idle");
            Assert.IsFalse(_animator.DestroyAnim(out _));
            Assert.IsTrue(_animator.IsHiding);
            _animator.AddAnimState("ride");
            Assert.IsFalse(_animator.IsHiding, "重新使用了，不算退场");
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(1f, _animator.AlphaOf(part));
        }

        // 退场后又重新使用同一个角色：加的是原来的状态、同一个模型的另一个状态，都照常显示并播放
        [UnityTest]
        public IEnumerator DestroyAnim_ThenAddState_ShowsAgain(
            [Values("idle", "run", "ride")] string state, [Values(false, true)] bool isSwitch, [Values(false, true)] bool isSettled)
        {
            var part = FakeAnimator.NewRenderer("part");
            CreateActorWithPart(part, "idle");
            yield return new WaitForSeconds(0.2f);
            _animator.FadeDuration = 0.6f;

            _animator.DestroyAnim(out _);
            yield return new WaitForSeconds(isSettled ? 0.8f : 0.2f);
            _animator.Log.Clear();
            float alpha = _animator.AlphaOf(_animator.Body);
            if (isSwitch) _animator.SwitchAnimStateArray(new[] { state });
            else _animator.AddAnimState(state);
            bool isPart = state == "ride";
            yield return AssertFades(_animator.Body, alpha, !isPart);
            Assert.AreEqual(isPart ? 1f : 0f, _animator.AlphaOf(part));
            Assert.AreEqual(1, _animator.Calls.Count(x => x.StartsWith("Play:")));
            CollectionAssert.Contains(_animator.Calls, isPart ? "Play:part:11:ride" : "Play:body:10:" + state);
        }

        // 退场后又直接恢复显示的，不算退场了：再加状态时，已经恢复的模型不受影响
        [UnityTest]
        public IEnumerator DestroyAnim_ThenFadeIn_AddStateKeepsShown([Values(false, true)] bool isByActor)
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "idle");
            yield return new WaitForSeconds(0.2f);
            _animator.DestroyAnim(out _);
            yield return new WaitForSeconds(0.2f);
            if (isByActor) actor.FadeIn();
            else _animator.FadeAnimator(true);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));

            _animator.AddAnimState("ride");
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(1f, _animator.AlphaOf(part));
        }

        // 视觉小说的固定次序：先切到空状态，紧接着淡入。角色一直全显
        [UnityTest]
        public IEnumerator SwitchToNoneThenFadeIn_StaysShown()
        {
            CreateActorWithPart(FakeAnimator.NewRenderer("part"), "idle");
            yield return new WaitForSeconds(0.2f);
            _animator.SwitchAnimStateArray(new string[0]);
            _animator.FadeAnimator(true);
            yield return AssertFades(_animator.Body, 1f, true, 0.1f);
        }

        // 随淡出清掉的动画，不能在同一条轨道上播完别的动作后又恢复出来
        [UnityTest]
        public IEnumerator ClearedAnim_NotResumedByLaterAction([Values(false, true)] bool isSettled)
        {
            CreateActorWithPart(FakeAnimator.NewRenderer("part"), "idle");
            yield return new WaitForSeconds(0.2f);
            _animator.PlayAnim(new AnimData("act", 20, isLoop: true));
            _animator.SwitchAnimStateArray(new[] { "ride" });
            if (isSettled) yield return new WaitForSeconds(0.2f);
            _animator.SwitchAnimStateArray(new[] { "idle" });

            _animator.PlayAnim(new AnimData("wave", 20));
            yield return new WaitForSeconds(0.3f);
            CollectionAssert.DoesNotContain(_animator.Calls, "Resume:body:20:act");
            CollectionAssert.Contains(_animator.Calls, "Stop:body:20");
        }

        // 动作播放器挂在模型下面：换走又马上换回，动画已经清掉，正在播的动作要跟着结束
        [UnityTest]
        public IEnumerator SwitchState_ThereAndBack_EndsActionUnderModel()
        {
            CreateActorWithPart(FakeAnimator.NewRenderer("part"), "idle");
            yield return new WaitForSeconds(0.2f);
            _animator.FadeDuration = 0.6f;
            var player = FakeActionPlayer.Create(_animator, new AnimAction { animName = "wave", isLoop = true });
            player.transform.SetParent(_animator.Body.transform);
            player.PlayAnimActionByType(EAnimActionSelectType.Order, null);
            Assert.IsNotNull(player.AnimActionCurrent);

            _animator.SwitchAnimStateArray(new[] { "ride" });
            yield return null;
            _animator.SwitchAnimStateArray(new[] { "idle" });
            Assert.IsNull(player.AnimActionCurrent);
        }

        // 切走又切回时停掉的动作，在完成回调里又切了状态、隐藏或退场：以回调里的为准，不能两个模型都留着
        [UnityTest]
        public IEnumerator SwitchState_ThereAndBack_CompleteCallbackWins([Values("switch", "hide", "exit")] string inCallback)
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "idle");
            yield return new WaitForSeconds(0.2f);
            _animator.FadeDuration = 0.4f;
            var player = FakeActionPlayer.Create(_animator, new AnimAction { animName = "wave" });
            player.transform.SetParent(_animator.Body.transform);
            _animator.Duration = 60f;
            player.PlayAnimActionByType(EAnimActionSelectType.Order, _ =>
            {
                if (inCallback == "switch") _animator.SwitchAnimStateArray(new[] { "ride" });
                else if (inCallback == "hide") actor.FadeOut();
                else _animator.DestroyAnim(out float _);
            });
            Assert.IsNotNull(player.AnimActionCurrent);

            _animator.SwitchAnimStateArray(new[] { "ride" });
            yield return null;
            _animator.SwitchAnimStateArray(new[] { "idle" });
            Assert.IsNull(player.AnimActionCurrent);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(inCallback == "switch" ? 1f : 0f, _animator.AlphaOf(part));
        }

        // 退场后直接淡入恢复的：动画也接着播。再加同一个状态不重播
        [UnityTest]
        public IEnumerator DestroyAnim_ThenFadeIn_PlaysAgain([Values(false, true)] bool isByActor, [Values(false, true)] bool isSettled)
        {
            var actor = CreateActorWithPart(FakeAnimator.NewRenderer("part"), "idle");
            yield return new WaitForSeconds(0.2f);
            _animator.DestroyAnim(out _);
            if (isSettled) yield return new WaitForSeconds(0.2f);
            if (isByActor) actor.FadeIn();
            else _animator.FadeAnimator(true);
            _animator.AddAnimState("idle");
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(2, _animator.Calls.Count(x => x == "Play:body:10:idle"));
            Assert.Greater(_animator.Calls.LastIndexOf("Play:body:10:idle"), _animator.Calls.LastIndexOf("Clear:body"));
        }

        // 两个模型一起退场后，只淡入其中一个：另一个也一起恢复。恢复途中回调里又隐藏的，都不留下
        [UnityTest]
        public IEnumerator DestroyAnim_TwoRenderers_ReturnTogether([Values(false, true)] bool isHiddenAgain)
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "idle", "ride");
            yield return new WaitForSeconds(0.2f);
            _animator.FadeDuration = 0.4f;
            foreach (var renderer in new[] { _animator.Body, part })
            {
                var player = FakeActionPlayer.Create(_animator, new AnimAction { animName = "wave", isLoop = false });
                player.transform.SetParent(renderer.transform);
                _animator.Duration = 60f;
                if (isHiddenAgain) player.PlayAnimActionByType(EAnimActionSelectType.Order, _ => actor.FadeOut());
            }
            _animator.DestroyAnim(out _);
            yield return null;
            if (isHiddenAgain) actor.FadeIn();
            else _animator.FadeAnimator(true);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(isHiddenAgain ? 0f : 1f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(isHiddenAgain ? 0f : 1f, _animator.AlphaOf(part));
            if (!isHiddenAgain) CollectionAssert.Contains(_animator.Calls.Skip(_animator.Calls.IndexOf("Clear:part")).ToList(), "Play:part:11:ride");
        }

        // 两个模型一起恢复，途中被停掉的动作在完成回调里移除了另一个模型的状态：另一个不再出现
        [UnityTest]
        public IEnumerator DestroyAnim_TwoRenderers_StateRemovedInCallback([Values(false, true)] bool isByActor)
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "idle", "ride");
            yield return new WaitForSeconds(0.2f);
            _animator.FadeDuration = 0.4f;
            _animator.Duration = 60f;
            var player = FakeActionPlayer.Create(_animator, new AnimAction { animName = "wave" });
            player.transform.SetParent(_animator.Body.transform);
            player.PlayAnimActionByType(EAnimActionSelectType.Order, _ => _animator.RemoveAnimState("ride"));
            _animator.DestroyAnim(out _);
            yield return null;
            if (isByActor) actor.FadeIn();
            else _animator.FadeAnimator(true);
            Assert.IsNull(player.AnimActionCurrent);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(0f, _animator.AlphaOf(part));
        }

        // 循环动画还在等起播延时就退场，再直接恢复：照样会播
        [UnityTest]
        public IEnumerator DestroyAnim_BeforeIntervalLoopPlayed_ThenFadeIn_Plays()
        {
            _animator = FakeAnimator.Create(new FAnimStateData
            {
                stateName = "idle",
                animDatas = new[] { new AnimData("idle", 10, isLoop: true) { startDelayTime = 0.3f, loopIntervalTimeRange = new Vector2(0.1f, 0.1f) } },
            });
            _animator.StateInitList = new[] { "idle" };
            var actor = AddActor();
            yield return new WaitForSeconds(0.1f);
            _animator.DestroyAnim(out _);
            yield return null;
            actor.FadeIn();
            yield return new WaitForSeconds(0.7f);
            CollectionAssert.Contains(_animator.Calls, "Play:body:10:idle");
        }

        // 隐藏期间切回同一个模型，被停掉的动作在完成回调里又切到别的模型：恢复时只出现最后那个
        [UnityTest]
        public IEnumerator Actor_SwitchWhileHidden_CompleteCallbackWins()
        {
            var part = FakeAnimator.NewRenderer("part");
            var actor = CreateActorWithPart(part, "idle");
            yield return new WaitForSeconds(0.2f);
            _animator.FadeDuration = 0.6f;
            _animator.Duration = 60f;
            var player = FakeActionPlayer.Create(_animator, new AnimAction { animName = "wave" });
            player.transform.SetParent(_animator.Body.transform);
            player.PlayAnimActionByType(EAnimActionSelectType.Order, _ => _animator.SwitchAnimStateArray(new[] { "ride" }));
            _animator.SwitchAnimStateArray(new string[0]);
            yield return null;
            actor.FadeOut();
            _animator.SwitchAnimStateArray(new[] { "run" });
            Assert.IsNull(player.AnimActionCurrent);
            yield return new WaitForSeconds(0.8f);
            actor.FadeIn();
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(1f, _animator.AlphaOf(part));
        }

        // 没有默认模型的角色，正淡出时退场：仍要等它淡完
        [UnityTest]
        public IEnumerator DestroyAnim_NoDefaultRenderer_WaitsForFadingOut()
        {
            var actor = CreateActorWithPart(FakeAnimator.NewRenderer("part"), "ride");
            Object.DestroyImmediate(_animator.Body.gameObject);
            yield return new WaitForSeconds(0.2f);
            _animator.FadeDuration = 0.4f;
            actor.FadeOut();
            yield return null;
            Assert.IsTrue(_animator.DestroyAnim(out float delay));
            Assert.AreEqual(0.4f, delay);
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

        // 模型正淡出时清掉，挂在它下面的动作在完成回调里加了状态：照常显示并播放，之后移除它也照常淡出
        [UnityTest]
        public IEnumerator ClearAllAnim_WhileFadingOut_StateAddedInCallback_ShowsAndFadesOut([Values(false, true)] bool isBodySelf)
        {
            var part = FakeAnimator.NewRenderer("part");
            _animator = FakeAnimator.Create(false, isBodySelf,
                new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } },
                new FAnimStateData { stateName = "ride", renderer = part, animDatas = new[] { new AnimData("ride", 11, isLoop: true) } });
            _animator.StateInitList = new[] { "ride" };
            yield return new WaitForSeconds(0.2f);
            int completes = 0;
            PlayUnder(part, _ => { completes++; _animator.AddAnimState("idle"); });
            _animator.FadeDuration = 60f; // 卡顿的一帧里也淡不完
            _animator.RemoveAnimState("ride");
            yield return null;

            _animator.FadeDuration = 0.4f;
            _animator.ClearAllAnim();
            Assert.AreEqual(1, completes);
            Assert.AreEqual(0f, _animator.AlphaOf(part));
            yield return AssertFades(_animator.Body, 0f, true, 0.6f);
            Assert.AreEqual($"Play:{_animator.Body.name}:10:idle", _animator.Calls.Last());
            Assert.AreNotEqual(0, _animator.GetAnimPlayToken(10), "动画的登记也要留着");

            _animator.RemoveAnimState("idle");
            yield return AssertFades(_animator.Body, 1f, false, 0.6f);
            Assert.AreEqual(0, _animator.GetAnimPlayToken(10));
        }

        // 两个模型都在淡出时清掉，前一个的完成回调里又加了后一个的状态：后一个照常淡入，不被推到终点后停用
        [UnityTest]
        public IEnumerator ClearAllAnim_TwoFadingOut_OtherStateAddedInCallback_Shows([Values(false, true)] bool isPartFirst)
        {
            var part = FakeAnimator.NewRenderer("part");
            CreateActorWithPart(part, "idle", "ride");
            yield return new WaitForSeconds(0.2f);
            var shown = isPartFirst ? _animator.Body : part;
            float alphaInCallback = 0f;
            PlayUnder(isPartFirst ? part : _animator.Body, _ =>
            {
                alphaInCallback = _animator.AlphaOf(shown);
                _animator.AddAnimState(isPartFirst ? "idle" : "ride");
            });
            _animator.FadeDuration = 60f;
            // 登记表里空出来的位置后进先出，后移除的反而先推到终点
            _animator.RemoveAnimState(isPartFirst ? "idle" : "ride");
            _animator.RemoveAnimState(isPartFirst ? "ride" : "idle");
            yield return null;

            _animator.FadeDuration = 0.4f;
            _animator.ClearAllAnim();
            Assert.Greater(alphaInCallback, 0f, "回调来的时候，后一个还没推到终点");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(1f, _animator.AlphaOf(shown));
            Assert.IsTrue(shown.gameObject.activeSelf);
            Assert.AreEqual(0f, _animator.AlphaOf(isPartFirst ? part : _animator.Body));
            Assert.AreEqual(isPartFirst ? "Play:body:10:idle" : "Play:part:11:ride", _animator.Calls.Last());
        }

        // 完成回调里加了状态又清一次：不报错，什么都不剩。两个模型都在淡出，里外两次要结清的是同一批
        [UnityTest]
        public IEnumerator ClearAllAnim_ClearedAgainInCallback_NothingLeft([Values(false, true)] bool isAddedBefore)
        {
            var part = FakeAnimator.NewRenderer("part");
            CreateActorWithPart(part, "idle", "ride");
            yield return new WaitForSeconds(0.2f);
            int completes = 0;
            foreach (var model in new[] { part, _animator.Body })
                PlayUnder(model, _ =>
                {
                    if (++completes > 2) return;
                    if (isAddedBefore && model == part) _animator.AddAnimState("run");
                    _animator.ClearAllAnim();
                });
            _animator.FadeDuration = 60f;
            _animator.SwitchAnimStateArray(new string[0]);
            yield return null;

            _animator.FadeDuration = 0.4f;
            _animator.ClearAllAnim();
            Assert.AreEqual(2, completes);
            _animator.Log.Clear();
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(2, completes);
            CollectionAssert.IsEmpty(_animator.Log, "没有还在走的淡入淡出，也没有动画");
            foreach (int track in new[] { 10, 11 }) Assert.AreEqual(0, _animator.GetAnimPlayToken(track));

            // 状态名单也是空的：同一个状态加得上，照常显示
            _animator.AddAnimState("run");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
            CollectionAssert.AreEqual(new[] { "Play:body:10:run" }, _animator.Calls);
        }

        // 清动画触发的后端事件里又加了状态：不报错，照样清完，正在播的点击动作也收到通知
        [UnityTest]
        public IEnumerator ClearAllAnim_StateAddedInClearEvent_StillFinishes([Values(false, true)] bool isFadingOut)
        {
            var part = FakeAnimator.NewRenderer("part");
            CreateActorWithPart(part, "ride");
            yield return new WaitForSeconds(0.2f);
            int completes = 0;
            PlayUnder(_animator.transform, _ => completes++);
            _animator.FadeDuration = 60f;
            if (isFadingOut) _animator.RemoveAnimState("ride");
            yield return null;
            int clears = 0;
            _animator.OnClear = () =>
            {
                if (++clears == 2) _animator.AddAnimState("idle"); // 第一次是默认模型，第二次是 part
            };
            _animator.ClearAllAnim();
            Assert.GreaterOrEqual(clears, 2);
            Assert.AreEqual(1, completes);
            Assert.AreEqual(0, _animator.GetAnimPlayToken(11));
        }

        // 没有动作在播：正淡出的直接隐藏，正淡入的直接全显，不留状态与动画
        [UnityTest]
        public IEnumerator ClearAllAnim_WhileFading_SnapsToEnd([Values(false, true)] bool isFadeIn)
        {
            CreateActorWithPart(FakeAnimator.NewRenderer("part"));
            yield return null;
            _animator.FadeDuration = isFadeIn ? 60f : 0.02f;
            _animator.AddAnimState("idle");
            yield return new WaitForSeconds(0.1f);
            _animator.FadeDuration = 60f;
            if (!isFadeIn) _animator.RemoveAnimState("idle");
            yield return null;

            _animator.ClearAllAnim();
            Assert.AreEqual(isFadeIn ? 1f : 0f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual(isFadeIn, _animator.Body.gameObject.activeSelf);
            Assert.AreEqual(0, _animator.GetAnimPlayToken(10));
            Assert.IsTrue(_animator.Calls.Last().StartsWith("Clear:"));
            _animator.Log.Clear();
            yield return new WaitForSeconds(0.6f);
            CollectionAssert.IsEmpty(_animator.Log);

            _animator.AddAnimState("idle");
            CollectionAssert.AreEqual(new[] { "Play:body:10:idle" }, _animator.Calls, "状态已清空，重新加得上");
        }

        // 还没 Start 就退场再清：始终不出现，之后再加状态照常显示。只清不退场的，照常应用初始状态
        [UnityTest]
        public IEnumerator ClearAllAnim_BeforeStart_OnlyExitedStaysHidden([Values(false, true)] bool isExited, [Values(false, true)] bool isDisplayOnInit)
        {
            _animator = FakeAnimator.Create(isDisplayOnInit, new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } });
            _animator.StateInitList = new[] { "idle" };
            if (isExited) _animator.DestroyAnim(out _);
            _animator.ClearAllAnim();
            if (isExited)
                for (float time = 0f; time < 0.2f; time += Time.deltaTime)
                {
                    Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
                    Assert.IsFalse(_animator.Body.gameObject.activeSelf);
                    yield return null;
                }
            else yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(isExited ? 0 : 1, _animator.Calls.Count(x => x.StartsWith("Play:")));
            if (isExited) _animator.AddAnimState("idle");
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual("Play:body:10:idle", _animator.Calls.Last());
        }

        // 还没 Start 时没有退场、只是把状态移空：再清一遍，照常应用初始状态
        [UnityTest]
        public IEnumerator ClearAllAnim_BeforeStart_StatesEmptied_InitialStateShows([Values(false, true)] bool isSwitch)
        {
            _animator = CreateIdleRun();
            if (isSwitch) _animator.SwitchAnimStateArray(Array.Empty<string>());
            else _animator.RemoveAnimState("idle");
            _animator.ClearAllAnim();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual("Play:body:10:idle", _animator.Calls.Last());
        }

        // 清动画触发的后端事件里加了「循环 + 随机间隔」的状态，还在等起播延时：不能留下停不掉的循环
        [UnityTest]
        public IEnumerator ClearAllAnim_IntervalLoopAddedInClearEvent_CanBeStopped()
        {
            _animator = FakeAnimator.Create(
                new FAnimStateData { stateName = "idle", animDatas = new[] { new AnimData("idle", 10, isLoop: true, startDelayTime: 0.1f, loopIntervalTimeRange: new Vector2(0.05f, 0.05f)) } },
                new FAnimStateData { stateName = "ride", renderer = FakeAnimator.NewRenderer("part"), animDatas = new[] { new AnimData("ride", 11, isLoop: true) } });
            _animator.StateInitList = new[] { "ride" };
            yield return new WaitForSeconds(0.1f);
            int clears = 0;
            _animator.OnClear = () =>
            {
                if (++clears == 2) _animator.AddAnimState("idle"); // 第一次是默认模型，第二次是 part
            };
            _animator.ClearAllAnim();
            Assert.GreaterOrEqual(clears, 2);
            _animator.RemoveAnimState("idle");
            _animator.Log.Clear();
            yield return new WaitForSeconds(0.6f);
            CollectionAssert.DoesNotContain(_animator.Calls, "Play:body:10:idle");
        }

        // 「循环 + 随机间隔」的动画在它自己起播触发的后端事件里被停掉：不再播，重新加上状态后照常循环。at：第几次起播时
        [UnityTest]
        public IEnumerator IntervalLoop_StoppedInOwnPlayEvent_Stops(
            [Values("clear", "remove", "switch", "switchEmpty")] string how, [Values(1, 2)] int at)
        {
            _animator = FakeAnimator.Create(
                new FAnimStateData { stateName = "idle", animDatas = new[] { new AnimData("idle", 10, isLoop: true, loopIntervalTimeRange: new Vector2(0.05f, 0.05f)) } },
                new FAnimStateData { stateName = "run", animDatas = new[] { new AnimData("run", 20, isLoop: true) } });
            yield return null; // 等 Start 跑完
            int plays = 0;
            _animator.OnPlay = animName =>
            {
                if (animName != "idle" || ++plays != at) return;
                if (how == "clear") _animator.ClearAllAnim();
                else if (how == "remove") _animator.RemoveAnimState("idle");
                else _animator.SwitchAnimStateArray(how == "switch" ? new[] { "run" } : new string[0]);
            };
            _animator.AddAnimState("idle");
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(at, plays);

            // 模型又被别的状态显示出来，也不接着播
            if (how != "switch") _animator.AddAnimState("run");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(at, plays);
            Assert.AreEqual("Play:body:20:run", _animator.Calls.Last());

            _animator.AddAnimState("idle");
            yield return new WaitForSeconds(0.8f);
            Assert.Greater(plays, at + 2, "重新加上照常循环");
            _animator.RemoveAnimState("idle");
            int playsEnd = plays;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(playsEnd, plays, "移除照常停下");
        }

        // 在自己的起播事件里切到同一条轨道、不同模型的状态：旧模型淡出清动画时，不能把新状态的播放记录也清掉
        [UnityTest]
        public IEnumerator SwitchedInOwnPlayEvent_ToOtherModelOnSameTrack_NewStateResumes([Values(false, true)] bool isInterval)
        {
            _animator = FakeAnimator.Create(
                new FAnimStateData { stateName = "ride", renderer = FakeAnimator.NewRenderer("part"), animDatas = new[]
                    { new AnimData("ride", 10, isLoop: true, loopIntervalTimeRange: isInterval ? new Vector2(0.05f, 0.05f) : Vector2.zero) } },
                new FAnimStateData { stateName = "run", animDatas = new[] { Loop("run") } });
            yield return null; // 等 Start 跑完
            _animator.OnPlay = animName => { if (animName == "ride") _animator.SwitchAnimStateArray(new[] { "run" }); };
            _animator.AddAnimState("ride");
            yield return new WaitForSeconds(0.3f);
            CollectionAssert.Contains(_animator.Calls, "Clear:part");

            _animator.PlayAnim(new AnimData("act", 10));
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual("Resume:body:10:run", _animator.Calls.Last());
        }

        // 不循环的点击动作，在它自己（或联动动画）起播触发的后端事件里清空、停掉：当场结束，不报错，也不会到时间去停掉下一条动作
        [UnityTest]
        public IEnumerator ClickAction_EndedInOwnPlayEvent_LeavesNextAlone([Values(false, true)] bool isClear, [Values("act", "linked", "linked2")] string at)
        {
            _animator = FakeAnimator.Create();
            _animator.Duration = 0.5f;
            yield return null; // 等 Start 跑完
            var player = FakeActionPlayer.Create(_animator, new AnimAction
            {
                animName = "act",
                linkedAnims = new[]
                {
                    new AnimAction.LinkedAnim { animName = "linked", animTrack = EAnimTrack.Body, animTrackSub = 1 },
                    new AnimAction.LinkedAnim { animName = "linked2", animTrack = EAnimTrack.Body, animTrackSub = 2 },
                },
            });
            _animator.OnPlay = animName =>
            {
                if (animName != at) return;
                if (isClear) _animator.ClearAllAnim();
                else player.StopCurrentAnimAction();
            };
            int completes = 0;
            player.PlayAnimActionByType(EAnimActionSelectType.Order, _ => completes++);
            Assert.AreEqual(1, completes);
            Assert.IsNull(player.AnimActionCurrent);
            for (int track = 11; track <= 12; track++) Assert.AreEqual(0, _animator.GetAnimPlayToken(track), "联动的也停了");
            Assert.AreEqual(0, _animator.GetAnimPlayToken(player.AnimTrackDefault));

            var drag = new AnimAction { animName = "drag", actionOperationType = EAnimActionOperationType.Drag };
            player.SetSelectedAnimAction(drag);
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
            yield return new WaitForSeconds(1.2f);
            Assert.AreSame(drag, player.AnimActionCurrent, "还按着，不该被上一条的计时停掉");
            Assert.AreEqual(1, completes);
        }

        // 按压动作在它自己起播触发的后端事件里停掉：不报错，之后照常能播
        [UnityTest]
        public IEnumerator PressAction_StoppedInOwnPlayEvent_Ends()
        {
            _animator = FakeAnimator.Create();
            yield return null; // 等 Start 跑完
            var player = FakeActionPlayer.Create(_animator);
            _animator.OnPlay = _ => player.StopCurrentAnimAction();
            int completes = 0;
            player.SetSelectedAnimAction(new AnimAction { animName = "press", actionOperationType = EAnimActionOperationType.Press });
            player.OnLeftClickDown(Vector3.zero, _ => completes++);
            yield return ProgressBarTests.Frames(3);
            Assert.AreEqual(1, completes);
            Assert.IsNull(player.AnimActionCurrent);

            _animator.OnPlay = null;
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
            Assert.IsNotNull(player.AnimActionCurrent);
        }

        // 循环动画在它自己起播触发的后端事件里，同一条轨道又插播一条：插播的播完，循环的接着来
        [UnityTest]
        public IEnumerator PlayedOverInOwnPlayEvent_ResumesAfterwards()
        {
            _animator = FakeAnimator.Create();
            yield return null; // 等 Start 跑完
            _animator.OnPlay = animName => { if (animName == "idle") _animator.PlayAnim(new AnimData("greet", 10)); };
            _animator.PlayAnim(Loop("idle"));
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual("Resume:body:10:idle", _animator.Calls.Last());
        }

        // 倒放的拖拽在它自己起播触发的后端事件里，同一条轨道又插播一条：播完恢复时停在结尾，不跳到开头
        [UnityTest]
        public IEnumerator ReverseDrag_PlayedOverInOwnPlayEvent_ResumesAtEnd()
        {
            _animator = FakeAnimator.Create();
            yield return null; // 等 Start 跑完
            var player = FakeActionPlayer.Create(_animator);
            int track = player.AnimTrackDefault;
            _animator.OnPlay = animName => { if (animName == "drag") _animator.PlayAnim(new AnimData("greet", track)); };
            player.SetSelectedAnimAction(new AnimAction { animName = "drag", actionOperationType = EAnimActionOperationType.Drag, isReverse = true });
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual($"Resume:body:{track}:drag", _animator.Calls.Last());
            Assert.AreEqual(1f, _animator.GetAnimProgress(track));
        }

        // 指定渲染器播的，在它自己起播触发的后端事件里清空：也要清到它
        [Test]
        public void PlayOnOtherRenderer_ClearedInOwnPlayEvent_IsCleared()
        {
            _animator = FakeAnimator.Create();
            var extra = FakeAnimator.NewRenderer("extra");
            extra.transform.SetParent(_animator.transform);
            _animator.OnPlay = _ => _animator.ClearAllAnim();
            _animator.PlayAnim(extra, Loop("spin"));
            CollectionAssert.Contains(_animator.Calls, "Clear:extra");
        }

        // 动画在自己的起播事件里被 StopAnim 停掉：轨道上不留下它，完成回调不来，被它盖住的照常恢复
        [UnityTest]
        public IEnumerator StopAnim_InOwnPlayEvent_Stops(
            [Values(0f, 0.05f)] float delay, [Values(false, true)] bool isLoop, [Values(false, true)] bool isOver)
        {
            _animator = FakeAnimator.Create();
            yield return null; // 等 Start 跑完
            if (isOver) _animator.PlayAnim(Loop("idle"));
            var data = new AnimData("act", 10, isLoop: isLoop, startDelayTime: delay);
            int completes = 0;
            _animator.OnPlay = animName => { if (animName == "act") _animator.StopAnim(data); };
            Assert.IsTrue(_animator.PlayAnim(data, _ => completes++));
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(isOver ? "Resume:body:10:idle" : "Stop:body:10", _animator.Calls.Last());
            Assert.AreEqual(1, _animator.Calls.Count(x => x == "Play:body:10:act"));
            Assert.IsFalse(_animator.IsAnimCurrent(data));
            Assert.AreEqual(isOver, _animator.GetAnimPlayToken(10) != 0);
            Assert.AreEqual(0, completes);

            // 同一条数据之后照常能播、能停
            _animator.OnPlay = null;
            _animator.PlayAnim(data);
            yield return new WaitForSeconds(0.08f);
            if (isLoop) Assert.IsTrue(_animator.IsAnimCurrent(data));
            _animator.StopAnim(data);
            Assert.IsFalse(_animator.IsAnimCurrent(data));
            Assert.AreEqual(isOver ? "Resume:body:10:idle" : "Stop:body:10", _animator.Calls.Last());
        }

        // 在自己的起播事件里停掉、当场又播别的（或同一条）：后播的留着，照常播完
        [UnityTest]
        public IEnumerator StopAnim_InOwnPlayEvent_ThenPlayAgain_NewOneStays([Values(false, true)] bool isSame)
        {
            _animator = FakeAnimator.Create();
            yield return null; // 等 Start 跑完
            _animator.PlayAnim(Loop("idle"));
            var data = new AnimData("act", 10);
            var next = isSame ? data : new AnimData("next", 10);
            var completed = new List<string>();
            _animator.OnPlay = _ =>
            {
                _animator.OnPlay = null;
                _animator.StopAnim(data);
                _animator.PlayAnim(next, x => completed.Add("next"));
            };
            _animator.PlayAnim(data, _ => completed.Add("act"));
            Assert.IsTrue(_animator.IsAnimCurrent(next));
            yield return new WaitForSeconds(0.4f);
            CollectionAssert.AreEqual(new[] { "next" }, completed);
            Assert.AreEqual("Resume:body:10:idle", _animator.Calls.Last());
            Assert.AreEqual(1, _animator.Calls.Count(x => x.StartsWith("Resume:")));
        }

        // 动画的起播事件里停掉同一条轨道上别的动画（被它盖住的，或刚插播上去的）：它自己接着播，之后停得掉，底下的照常恢复。
        // self：插播的那条在自己的起播事件里停掉自己
        [UnityTest]
        public IEnumerator StopAnim_OtherInPlayEvent_KeepsPlaying([Values("covered", "over", "self")] string which, [Values(false, true)] bool isLoop)
        {
            _animator = FakeAnimator.Create();
            yield return null; // 等 Start 跑完
            var other = Loop("other");
            _animator.PlayAnim(Loop("idle"));
            if (which == "covered") _animator.PlayAnim(other);
            var data = new AnimData("act", 10, isLoop: isLoop);
            int completes = 0;
            _animator.OnPlay = _ =>
            {
                _animator.OnPlay = null;
                if (which == "self") _animator.OnPlay = x => _animator.StopAnim(other);
                if (which != "covered") _animator.PlayAnim(other);
                _animator.StopAnim(other);
            };
            _animator.PlayAnim(data, _ => completes++);
            _animator.OnPlay = null;
            Assert.IsTrue(_animator.IsAnimCurrent(data));
            Assert.AreEqual(which == "covered" ? "Play:body:10:act" : "Resume:body:10:act", _animator.Calls.Last(), "画面上也是它");
            Assert.AreNotEqual(0, _animator.GetAnimPlayToken(10));

            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(isLoop ? 0 : 1, completes);
            _animator.StopAnim(data);
            Assert.AreEqual("Resume:body:10:idle", _animator.Calls.Last());
        }

        // 起播事件里先移除同一条轨道的状态（轨道跟着清掉）、再停掉自己：完成回调不来
        [UnityTest]
        public IEnumerator StopAnim_InOwnPlayEvent_AfterStateRemoved_NoComplete()
        {
            _animator = FakeAnimator.Create(new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } });
            yield return null; // 等 Start 跑完
            _animator.AddAnimState("idle");
            var data = new AnimData("act", 10);
            int completes = 0;
            _animator.OnPlay = _ => { _animator.RemoveAnimState("idle"); _animator.StopAnim(data); };
            _animator.PlayAnim(data, _ => completes++);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, completes);
        }

        // 在自己的起播事件里停掉、又播同一条，接着抛异常：后播的那条仍停得掉
        [UnityTest]
        public IEnumerator StopAnim_InOwnPlayEvent_ReplayedThenThrows_CanBeStopped()
        {
            _animator = FakeAnimator.Create();
            yield return null; // 等 Start 跑完
            var data = Loop("act");
            _animator.OnPlay = _ =>
            {
                _animator.OnPlay = null;
                _animator.StopAnim(data);
                _animator.PlayAnim(data);
                throw new InvalidOperationException("host");
            };
            Assert.Throws<InvalidOperationException>(() => _animator.PlayAnim(data));
            Assert.IsTrue(_animator.IsAnimCurrent(data));
            _animator.StopAnim(data);
            Assert.AreEqual("Stop:body:10", _animator.Calls.Last());
        }

        // 在自己的起播事件里又播同一条（没停）：不重复登记，完成回调照常来一次
        [UnityTest]
        public IEnumerator PlayAnim_SameAgainInOwnPlayEvent_CompletesOnce()
        {
            _animator = FakeAnimator.Create();
            yield return null; // 等 Start 跑完
            var data = new AnimData("act", 10);
            int completes = 0;
            _animator.OnPlay = _ => { _animator.OnPlay = null; _animator.PlayAnim(data); };
            _animator.PlayAnim(data, _ => completes++);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, completes);
            CollectionAssert.AreEqual(new[] { "Play:body:10:act", "Stop:body:10" }, _animator.Calls);
        }

        // 状态的动画在自己的起播事件里，清空或移除后又加回同一个状态：照常在播，之后停得掉
        [UnityTest]
        public IEnumerator StateReaddedInOwnPlayEvent_Plays([Values("clear", "remove", "switch")] string how, [Values(0f, 0.05f)] float delay)
        {
            _animator = FakeAnimator.Create(new FAnimStateData { stateName = "run", animDatas = new[] { new AnimData("run", 10, isLoop: true, startDelayTime: delay) } });
            yield return null; // 等 Start 跑完
            _animator.OnPlay = _ =>
            {
                _animator.OnPlay = null;
                if (how == "clear") _animator.ClearAllAnim();
                else if (how == "remove") _animator.RemoveAnimState("run");
                else _animator.SwitchAnimStateArray(new string[0]);
                _animator.AddAnimState("run");
            };
            _animator.AddAnimState("run");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(2, _animator.Calls.Count(x => x == "Play:body:10:run"));
            Assert.AreEqual("Play:body:10:run", _animator.Calls.Last());
            Assert.AreNotEqual(0, _animator.GetAnimPlayToken(10));
            yield return ProgressBarTests.WaitUntil(() => _animator.AlphaOf(_animator.Body) == 1f);

            _animator.RemoveAnimState("run");
            Assert.AreEqual(0, _animator.GetAnimPlayToken(10));
            yield return ProgressBarTests.WaitUntil(() => _animator.AlphaOf(_animator.Body) == 0f);
        }

        // 状态移除时连带清掉了轨道，动画的完成计时还在；再播同一条、在起播事件里停掉：两次的完成回调都不来
        [UnityTest]
        public IEnumerator StopAnim_InOwnPlayEvent_CancelsEarlierComplete()
        {
            _animator = FakeAnimator.Create(new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle") } });
            yield return null; // 等 Start 跑完
            _animator.AddAnimState("idle");
            var data = new AnimData("act", 10);
            int completes = 0;
            _animator.PlayAnim(data, _ => completes++);
            _animator.RemoveAnimState("idle");
            _animator.OnPlay = _ => _animator.StopAnim(data);
            _animator.PlayAnim(data, _ => completes++);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, completes);
        }

        // 清空触发的后端事件里起播、又清空一遍：等着起播的不再播，完成回调不来
        [UnityTest]
        public IEnumerator ClearAllAnim_AgainInClearEvent_CancelsPending()
        {
            _animator = FakeAnimator.Create();
            yield return null; // 等 Start 跑完
            int completes = 0;
            _animator.OnClear = () =>
            {
                _animator.OnClear = null;
                _animator.PlayAnim(new AnimData("late", 10, startDelayTime: 0.05f));
                _animator.PlayAnim(new AnimData("act", 11), _ => completes++);
                _animator.ClearAllAnim();
            };
            _animator.ClearAllAnim();
            yield return new WaitForSeconds(0.3f);
            CollectionAssert.DoesNotContain(_animator.Calls, "Play:body:10:late");
            Assert.AreEqual(0, completes);
        }

        // 动作在自己（或联动动画）的起播事件里停掉，配了起播延时的也一样：轨道上不留下它，完成回调来一次
        [UnityTest]
        public IEnumerator ClickAction_StoppedInOwnPlayEvent_CompletesOnce(
            [Values(0f, 0.05f)] float delay, [Values(false, true)] bool isLoop, [Values("act", "linked")] string at)
        {
            _animator = FakeAnimator.Create();
            yield return null; // 等 Start 跑完
            var player = FakeActionPlayer.Create(_animator, new AnimAction
            {
                animName = "act", isLoop = isLoop, startDelayTime = delay,
                linkedAnims = new[] { new AnimAction.LinkedAnim { animName = "linked", animTrack = EAnimTrack.Body, animTrackSub = 1 } },
            });
            if (isLoop) FakeActionPlayer.Set(player, "stopAnimActionDelayTime", 5f); // 循环的到时间就算完成，别抢在前面
            _animator.OnPlay = animName => { if (animName == at) player.StopCurrentAnimAction(); };
            int completes = 0;
            player.PlayAnimActionByType(EAnimActionSelectType.Order, _ => completes++);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1, completes);
            Assert.IsNull(player.AnimActionCurrent);
            Assert.AreEqual(0, _animator.GetAnimPlayToken(player.AnimTrackDefault));
            Assert.AreEqual(0, _animator.GetAnimPlayToken(11));
            Assert.AreEqual($"Stop:body:{(at == "act" ? player.AnimTrackDefault : 11)}", _animator.Calls.Last());
        }

        // 清空触发的后端事件里加状态：照常淡入、播放，之后移除它照常淡出。how：清空时正在淡出，或加完接着又切换、又清空
        [UnityTest]
        public IEnumerator ClearAllAnim_StateAddedInClearEvent_ShowsAndFadesOut(
            [Values("run", "ride")] string added, [Values("", "fadingOut", "switch", "clear")] string how)
        {
            var part = FakeAnimator.NewRenderer("part");
            CreateActorWithPart(part, "idle", "ride");
            yield return new WaitForSeconds(0.2f);
            var shown = added == "ride" ? part : _animator.Body;
            _animator.FadeDuration = 60f;
            if (how == "fadingOut") _animator.SwitchAnimStateArray(new string[0]);
            yield return null;
            _animator.FadeDuration = 0.1f;
            _animator.OnClear = () =>
            {
                _animator.OnClear = null;
                if (how == "switch") { _animator.AddAnimState("wave"); _animator.SwitchAnimStateArray(new[] { added }); }
                else if (how == "clear") { _animator.AddAnimState("wave"); _animator.ClearAllAnim(); _animator.AddAnimState(added); }
                else _animator.AddAnimState(added);
            };
            _animator.ClearAllAnim();
            yield return new WaitForSeconds(0.3f);
            yield return ProgressBarTests.WaitUntil(() => _animator.AlphaOf(shown) == 1f);
            Assert.IsTrue(shown.gameObject.activeSelf);
            Assert.AreEqual($"Play:{shown.name}:{(added == "ride" ? 11 : 10)}:{added}", _animator.Calls.Last(x => !x.StartsWith("Clear:")), "加的在播，别的没加上");
            Assert.AreNotEqual(0, _animator.GetAnimPlayToken(added == "ride" ? 11 : 10));

            _animator.RemoveAnimState(added);
            yield return ProgressBarTests.WaitUntil(() => _animator.AlphaOf(shown) == 0f);
        }

        // 清空触发的后端事件里加了状态又移除、又退场，或抛异常：不出现，之后再加照常显示
        [UnityTest]
        public IEnumerator ClearAllAnim_StateAddedThenDroppedInClearEvent_NotShown([Values("remove", "exit", "throw")] string how)
        {
            CreateActorWithPart(FakeAnimator.NewRenderer("part"));
            yield return new WaitForSeconds(0.1f);
            _animator.OnClear = () =>
            {
                _animator.OnClear = null;
                _animator.AddAnimState("run");
                if (how == "remove") _animator.RemoveAnimState("run");
                else if (how == "exit") _animator.DestroyAnim(out _);
                else throw new InvalidOperationException("host");
            };
            if (how == "throw") Assert.Throws<InvalidOperationException>(() => _animator.ClearAllAnim());
            else _animator.ClearAllAnim();
            yield return new WaitForSeconds(0.2f);
            CollectionAssert.DoesNotContain(_animator.Calls, "Play:body:10:run");
            Assert.AreEqual(how == "exit", _animator.IsHiding);

            _animator.AddAnimState("run");
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, _animator.AlphaOf(_animator.Body));
            Assert.AreEqual("Play:body:10:run", _animator.Calls.Last());
            _animator.RemoveAnimState("run");
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, _animator.AlphaOf(_animator.Body));
        }

        // 切换状态途中，动作的完成回调里退场：剩下的状态不再加，照常淡出，之后点不动、不自动触发，再加状态照常显示。
        // isAddAfter：退场后当场又加了状态，那一个留着
        [UnityTest]
        public IEnumerator SwitchState_ExitedInCallback_StaysExited([Values("run", "wave")] string rest, [Values(false, true)] bool isAddAfter)
        {
            var part = FakeAnimator.NewRenderer("part");
            CreateActorWithPart(part, "idle", "ride");
            yield return new WaitForSeconds(0.2f);
            int completes = 0;
            var other = FakeActionPlayer.Create(_animator, new AnimAction { animName = "other" });
            other.SetSelectedAnimAction(new AnimAction { animName = "other" });
            PlayUnder(part, _ =>
            {
                completes++;
                _animator.DestroyAnim(out float _);
                if (isAddAfter) _animator.AddAnimState("idle");
            });
            _animator.FadeDuration = 60f; // 卡顿的一帧里也淡不完
            _animator.RemoveAnimState("ride");
            yield return null;

            _animator.FadeDuration = 0.1f;
            _animator.SwitchAnimStateArray(new[] { "ride", rest });
            Assert.AreEqual(1, completes);
            yield return new WaitForSeconds(0.4f);
            CollectionAssert.DoesNotContain(_animator.Calls, rest == "run" ? "Play:body:10:run" : "Play:part:12:wave");
            // 退场后又加的照常显示
            yield return ProgressBarTests.WaitUntil(() => _animator.AlphaOf(part) == 0f && _animator.AlphaOf(_animator.Body) == (isAddAfter ? 1f : 0f));
            if (isAddAfter) Assert.IsTrue(_animator.GetAnimPlayToken(10) != 0, "也在播");
            Assert.AreEqual(!isAddAfter, _animator.IsHiding);
            Assert.AreEqual(isAddAfter, other.OnLeftClickDown(Vector3.zero));
            if (!isAddAfter) Assert.IsTrue(other.IsBusy);

            _animator.AddAnimState(rest);
            yield return ProgressBarTests.WaitUntil(() => _animator.AlphaOf(rest == "run" ? _animator.Body : part) == 1f);
            Assert.IsFalse(_animator.IsHiding);
        }

#if UNITY_EDITOR
        /// <summary>接到真的后端的开始事件上。测试程序集不引用 Spine 与 Cubism，用反射接。</summary>
        private sealed class StartHook
        {
            public Action Call;
            /// <summary>只认这条动画的开始事件，只对 Spine 有用。</summary>
            public string Only;
            private readonly Component _backend;

            public StartHook(GameObject actor)
            {
                foreach (var component in actor.GetComponentsInChildren<Component>(true))
                {
                    var type = component.GetType();
                    if (type.Name == "SkeletonAnimation")
                    {
                        _backend = component;
                        var start = SpineState.GetType().GetEvent("Start");
                        start.AddEventHandler(SpineState, Delegate.CreateDelegate(start.EventHandlerType, this,
                            GetType().GetMethod(nameof(OnSpineStart), BindingFlags.Instance | BindingFlags.NonPublic)));
                    }
                    else if (type.Name == "CubismMotionController")
                    {
                        _backend = component;
                        type.GetField("AnimationBeginHandler").SetValue(component, (Action<int>)OnCubismBegin);
                    }
                }
            }

            private object SpineState => _backend.GetType().GetProperty("AnimationState").GetValue(_backend);
            private void OnSpineStart(object entry)
            {
                object animation = entry.GetType().GetProperty("Animation").GetValue(entry);
                if (Only == null || Only == (string)animation.GetType().GetProperty("Name").GetValue(animation)) Raise();
            }
            private void OnCubismBegin(int id) => Raise();

            private void Raise()
            {
                var call = Call;
                Call = null; // 只来一次
                call?.Invoke();
            }

            /// <summary>各轨道上在播的动画名。Cubism 只查得到有几层在播。</summary>
            public string Playing
            {
                get
                {
                    var type = _backend.GetType();
                    if (type.Name == "SkeletonAnimation") return SpineState.ToString();
                    int count = 0;
                    for (int i = 0; i < (int)type.GetField("LayerCount").GetValue(_backend); i++)
                        if ((bool)type.GetMethod("IsPlayingAnimation").Invoke(_backend, new object[] { i })) count++;
                    return $"{count} 层";
                }
            }
        }

        // 真的后端（演示的 Spine 与 Live2D 角色）：动画自己的开始事件里清空、移除同轨道的状态、又播别的，都不报错，也不留下停不掉的
        [UnityTest]
        public IEnumerator RealBackend_ChangedInOwnStartEvent(
            [Values("Actor_Test_1", "Koharu")] string actorName, [Values("clear", "remove", "playOther")] string how)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Demo/Assets/Actors/{actorName}/{actorName}.prefab");
            if (!prefab) Assert.Ignore("本工程没有演示样例");
            bool isSpine = actorName == "Actor_Test_1";
            string once = isSpine ? "aware" : "face01", other = isSpine ? "dance" : "face02";
            var actor = Object.Instantiate(prefab);
            try
            {
                var animator = actor.GetComponentInChildren<AnimatorBase>(true);
                yield return new WaitForSeconds(0.5f);
                var hook = new StartHook(actor);
                int raised = 0, completes = 0;
                hook.Call = () =>
                {
                    raised++;
                    if (how == "clear") animator.ClearAllAnim();
                    else if (how == "remove") animator.RemoveAnimState("idle");
                    else animator.PlayAnim(new AnimData(other, 10, isLoop: true));
                };
                Assert.IsTrue(animator.PlayAnim(new AnimData(once, 10), _ => completes++));
                Assert.AreEqual(1, raised);
                yield return new WaitForSeconds(0.5f);
                if (isSpine)
                {
                    StringAssert.DoesNotContain(once, hook.Playing);
                    StringAssert.DoesNotContain("idle", hook.Playing);
                    if (how == "playOther") StringAssert.Contains(other, hook.Playing);
                }
                else Assert.AreEqual(how == "playOther" ? "1 层" : "0 层", hook.Playing);

                for (float t = 0f; t < 10f && completes == 0 && how != "clear"; t += Time.deltaTime) yield return null;
                Assert.AreEqual(how == "clear" ? 0 : 1, completes);

                // 播完恢复下面那条时也一样
                animator.ClearAllAnim();
                animator.PlayAnim(new AnimData(other, 10, isLoop: true));
                yield return null;
                var cover = new AnimData(once, 10, isLoop: true);
                animator.PlayAnim(cover);
                yield return null;
                hook.Call = () => { raised++; animator.ClearAllAnim(); };
                animator.StopAnim(cover);
                Assert.AreEqual(2, raised);
                yield return new WaitForSeconds(0.5f);
                if (isSpine) StringAssert.DoesNotContain(other, hook.Playing);
                else Assert.AreEqual("0 层", hook.Playing);
            }
            finally { Object.DestroyImmediate(actor); }
        }

        // 真的后端：动画的开始事件里停掉被它盖住的，或插播一条又停掉：它自己接着播，之后停得掉
        [UnityTest]
        public IEnumerator RealBackend_OtherStoppedInStartEvent_KeepsPlaying(
            [Values("Actor_Test_1", "Koharu")] string actorName, [Values("covered", "over", "self")] string which)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Demo/Assets/Actors/{actorName}/{actorName}.prefab");
            if (!prefab) Assert.Ignore("本工程没有演示样例");
            bool isSpine = actorName == "Actor_Test_1";
            string main = isSpine ? "aware" : "face01", otherName = isSpine ? "dance" : "face02";
            var actor = Object.Instantiate(prefab);
            try
            {
                var animator = actor.GetComponentInChildren<AnimatorBase>(true);
                yield return new WaitForSeconds(0.5f);
                animator.ClearAllAnim();
                yield return new WaitForSeconds(0.3f);
                var hook = new StartHook(actor);
                int track = FakeActionPlayer.Create(animator, new AnimAction { animName = main }).AnimTrackDefault;
                var other = new AnimData(otherName, track, isLoop: true);
                var data = new AnimData(main, track, isLoop: true);
                if (which == "covered") animator.PlayAnim(other);
                hook.Call = () =>
                {
                    if (which == "self") hook.Call = () => animator.StopAnim(other);
                    if (which != "covered") animator.PlayAnim(other);
                    animator.StopAnim(other);
                };
                animator.PlayAnim(data);
                yield return new WaitForSeconds(1f);
                Assert.IsTrue(animator.IsAnimCurrent(data));
                if (isSpine) StringAssert.Contains(main, hook.Playing);
                else Assert.AreEqual("1 层", hook.Playing);

                animator.StopAnim(data);
                yield return new WaitForSeconds(1f);
                if (isSpine) StringAssert.DoesNotContain(main, hook.Playing);
                else Assert.AreEqual("0 层", hook.Playing);
            }
            finally { Object.DestroyImmediate(actor); }
        }

        // 真的后端：开始事件的处理函数一直订阅着，每次都插播一条又停掉。恢复也会再来一次开始事件，不能没完没了
        [UnityTest]
        public IEnumerator RealBackend_AlwaysInterruptsInStartEvent_Ends([Values("Actor_Test_1", "Koharu")] string actorName)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Demo/Assets/Actors/{actorName}/{actorName}.prefab");
            if (!prefab) Assert.Ignore("本工程没有演示样例");
            bool isSpine = actorName == "Actor_Test_1";
            var actor = Object.Instantiate(prefab);
            try
            {
                var animator = actor.GetComponentInChildren<AnimatorBase>(true);
                yield return new WaitForSeconds(0.5f);
                animator.ClearAllAnim();
                yield return new WaitForSeconds(0.3f);
                var hook = new StartHook(actor);
                int track = FakeActionPlayer.Create(animator, new AnimAction { animName = "any" }).AnimTrackDefault;
                var data = new AnimData(isSpine ? "aware" : "face01", track, isLoop: true);
                int raised = 0;
                void Interrupt()
                {
                    if (++raised > 30) return; // 修坏了也不卡死编辑器
                    var other = new AnimData(isSpine ? "dance" : "face02", track, isLoop: true);
                    animator.PlayAnim(other);
                    hook.Call = Interrupt;
                    animator.StopAnim(other);
                }
                hook.Call = Interrupt;
                hook.Only = "aware"; // 插播那条自己的开始事件不算
                animator.PlayAnim(data);
                hook.Call = null;
                Assert.Less(raised, 30);

                animator.StopAnim(data);
                yield return new WaitForSeconds(1f);
                if (isSpine) Assert.AreEqual("<none>", hook.Playing);
                else Assert.AreEqual("0 层", hook.Playing);
            }
            finally { Object.DestroyImmediate(actor); }
        }

        // 真的 Spine 角色：由玩家驱动进度的反向动画，在开始事件里就被盖住。恢复时仍在起播时该在的结尾，不是开头
        [UnityTest]
        public IEnumerator RealBackend_ReverseDriven_CoveredInStartEvent_ResumesAtEnd([Values(false, true)] bool isStoppedLater)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Demo/Assets/Actors/Actor_Test_1/Actor_Test_1.prefab");
            if (!prefab) Assert.Ignore("本工程没有演示样例");
            var actor = Object.Instantiate(prefab);
            try
            {
                var animator = actor.GetComponentInChildren<AnimatorBase>(true);
                yield return new WaitForSeconds(0.5f);
                animator.ClearAllAnim();
                var hook = new StartHook(actor);
                int track = FakeActionPlayer.Create(animator, new AnimAction { animName = "aware" }).AnimTrackDefault;
                var data = new AnimData("aware", track, isLoop: false, isReverse: true, speed: 0f) { isProgressDriven = true, progressCovered = 1f };
                var other = new AnimData("dance", track, isLoop: true);
                hook.Call = () =>
                {
                    animator.PlayAnim(other);
                    if (!isStoppedLater) animator.StopAnim(other);
                };
                animator.PlayAnim(data);
                yield return null;
                if (isStoppedLater) animator.StopAnim(other);
                yield return null;
                Assert.IsTrue(animator.IsAnimCurrent(data));
                Assert.AreEqual(1f, animator.GetAnimProgress(track), 0.01f);
            }
            finally { Object.DestroyImmediate(actor); }
        }

        // 真的后端：动画在自己的开始事件里被停掉，轨道上不留下它，盖住的照常恢复。isAction：停的是动作，否则直接 StopAnim
        [UnityTest]
        public IEnumerator RealBackend_StoppedInOwnStartEvent(
            [Values("Actor_Test_1", "Koharu")] string actorName, [Values(0f, 0.1f)] float delay,
            [Values(false, true)] bool isLoop, [Values(false, true)] bool isOver, [Values(false, true)] bool isAction)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Demo/Assets/Actors/{actorName}/{actorName}.prefab");
            if (!prefab) Assert.Ignore("本工程没有演示样例");
            bool isSpine = actorName == "Actor_Test_1";
            string once = isSpine ? "aware" : "face01", other = isSpine ? "dance" : "face02";
            var actor = Object.Instantiate(prefab);
            try
            {
                var animator = actor.GetComponentInChildren<AnimatorBase>(true);
                yield return new WaitForSeconds(0.5f);
                animator.ClearAllAnim();
                var hook = new StartHook(actor);
                var action = new AnimAction { animName = once, isLoop = isLoop, startDelayTime = delay };
                var player = FakeActionPlayer.Create(animator, action);
                FakeActionPlayer.Set(player, "stopAnimActionDelayTime", 5f);
                int track = player.AnimTrackDefault;
                var covered = new AnimData(other, track, isLoop: true);
                if (isOver) animator.PlayAnim(covered);
                yield return new WaitForSeconds(0.3f);

                int raised = 0, completes = 0;
                var data = new AnimData(once, track, isLoop: isLoop, startDelayTime: delay);
                hook.Call = () =>
                {
                    raised++;
                    if (isAction) player.StopCurrentAnimAction();
                    else animator.StopAnim(data);
                };
                if (isAction) player.PlayAnimActionByType(EAnimActionSelectType.Order, _ => completes++);
                else Assert.IsTrue(animator.PlayAnim(data, _ => completes++));
                yield return new WaitForSeconds(1f);
                Assert.AreEqual(1, raised);
                Assert.AreEqual(isAction ? 1 : 0, completes);
                Assert.IsNull(player.AnimActionCurrent);
                Assert.IsFalse(animator.IsAnimCurrent(data));
                Assert.AreEqual(isOver, animator.GetAnimPlayToken(track) != 0);
                Assert.AreEqual(isOver, animator.IsAnimCurrent(covered));
                if (isSpine)
                {
                    StringAssert.DoesNotContain(once, hook.Playing);
                    if (isOver) StringAssert.Contains(other, hook.Playing);
                }
                else Assert.AreEqual(isOver ? "1 层" : "0 层", hook.Playing);

                yield return new WaitForSeconds(isLoop ? 0f : 0.5f); // 加上前面的 1 秒，比动画（最长 1.07 秒）长：到时间也不再来一次
                Assert.AreEqual(isAction ? 1 : 0, completes);
            }
            finally { Object.DestroyImmediate(actor); }
        }
#endif

        // 不循环的点击动作，在它自己起播触发的后端事件里移除了同一条轨道上的状态：照常到时间结束
        [UnityTest]
        public IEnumerator ClickAction_StateOnItsTrackRemovedInOwnPlayEvent_StillCompletes()
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator, new AnimAction { animName = "act" });
            int track = player.AnimTrackDefault;
            Object.DestroyImmediate(_animator.gameObject);

            _animator = FakeAnimator.Create(new FAnimStateData { stateName = "idle", animDatas = new[] { new AnimData("idle", track, isLoop: true) } });
            player = FakeActionPlayer.Create(_animator, new AnimAction { animName = "act" });
            yield return null; // 等 Start 跑完
            _animator.AddAnimState("idle");
            _animator.OnPlay = animName => { if (animName == "act") _animator.RemoveAnimState("idle"); };
            int completes = 0;
            player.PlayAnimActionByType(EAnimActionSelectType.Order, _ => completes++);
            Assert.IsNotNull(player.AnimActionCurrent);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(1, completes);
            Assert.IsNull(player.AnimActionCurrent);
        }

        // 状态配了几条动画，在第一条的起播事件里就移除、清空、切走：后面几条不播
        [UnityTest]
        public IEnumerator StateRemovedInItsFirstOwnPlayEvent_RestNotPlayed([Values("clear", "remove", "switch")] string how, [Values(false, true)] bool isInterval)
        {
            var interval = isInterval ? new Vector2(0.05f, 0.05f) : Vector2.zero;
            _animator = FakeAnimator.Create(
                new FAnimStateData { stateName = "idle", animDatas = new[] { Loop("idle"), new AnimData("blink", 40, isLoop: true, loopIntervalTimeRange: interval) } },
                new FAnimStateData { stateName = "run", animDatas = new[] { new AnimData("run", 20, isLoop: true) } });
            yield return null; // 等 Start 跑完
            _animator.OnPlay = animName =>
            {
                if (animName != "idle") return;
                if (how == "clear") _animator.ClearAllAnim();
                else if (how == "remove") _animator.RemoveAnimState("idle");
                else _animator.SwitchAnimStateArray(new[] { "run" });
            };
            _animator.AddAnimState("idle");
            yield return new WaitForSeconds(0.3f);
            CollectionAssert.DoesNotContain(_animator.Calls, "Play:body:40:blink");
        }

        // 间隔短于一帧：「播完」与「下一轮」同一帧到期，也要接着播，不能空过一轮
        [UnityTest]
        public IEnumerator IntervalLoop_ShorterThanFrame_NoRoundSkipped()
        {
            _animator = FakeAnimator.Create(new FAnimStateData
                { stateName = "idle", animDatas = new[] { new AnimData("idle", 10, isLoop: true, loopIntervalTimeRange: new Vector2(0.001f, 0.001f)) } });
            _animator.Duration = 0.4f;
            yield return null; // 等 Start 跑完
            var times = new List<float>();
            _animator.OnPlay = _ => times.Add(Time.time);
            _animator.AddAnimState("idle");
            yield return new WaitForSeconds(2.2f);
            Assert.GreaterOrEqual(times.Count, 4);
            for (int i = 1; i < times.Count; i++)
                Assert.Less(times[i] - times[i - 1], 0.75f, $"第 {i} 轮之后空过了一轮");
        }

        // 切换状态途中，动作的完成回调里先清空再加状态：加的模型照常显示，之后移除它照常淡出。added：加的状态用默认模型还是专用的
        [UnityTest]
        public IEnumerator SwitchState_ClearedAndAddedInCallback_ShowsAndFadesOut([Values("run", "ride")] string added)
        {
            var part = FakeAnimator.NewRenderer("part");
            CreateActorWithPart(part, "idle", "ride");
            yield return new WaitForSeconds(0.2f);
            int completes = 0;
            PlayUnder(part, _ =>
            {
                completes++;
                _animator.ClearAllAnim();
                _animator.AddAnimState(added);
            });
            _animator.FadeDuration = 60f; // 卡顿的一帧里也淡不完
            _animator.RemoveAnimState("ride");
            yield return null;

            _animator.FadeDuration = 0.1f;
            _animator.SwitchAnimStateArray(new[] { "idle", "ride" });
            Assert.AreEqual(1, completes);
            var shown = added == "ride" ? part : _animator.Body;
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1f, _animator.AlphaOf(shown));
            Assert.IsTrue(shown.gameObject.activeSelf);

            _animator.RemoveAnimState(added);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0f, _animator.AlphaOf(shown));
        }

        // 在挂到模型下面的播放器上播一条很长的点击动作
        private void PlayUnder(Component model, Action<AnimActionPlayer> onComplete)
        {
            var player = FakeActionPlayer.Create(_animator, new AnimAction { animName = "act" });
            FakeActionPlayer.Set(player, "animTrackSubDefault", _animator.GetComponentsInChildren<AnimActionPlayer>(true).Length); // 各用各的轨道
            player.transform.SetParent(model.transform);
            _animator.Duration = 60f;
            player.PlayAnimActionByType(EAnimActionSelectType.Order, onComplete);
            Assert.IsNotNull(player.AnimActionCurrent);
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
                new FAnimStateData { stateName = "run", animDatas = new[] { Loop("run") } },
                new FAnimStateData { stateName = "ride", renderer = part, animDatas = new[] { new AnimData("ride", 11, isLoop: true) } },
                new FAnimStateData { stateName = "wave", renderer = part, animDatas = new[] { new AnimData("wave", 12, isLoop: true) } });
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
            yield return new WaitForSeconds(0.1f); // 单独跑时排在最前，躲开刚加载完卡顿的那一帧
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
