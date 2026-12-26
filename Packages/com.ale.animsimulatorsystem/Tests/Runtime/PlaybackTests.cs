using System.Collections;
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
