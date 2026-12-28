#if ASS_UNITY_ANIM && UNITY_EDITOR // 换图曲线只能用编辑器接口造
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using static Ale.AnimSimulatorSystem.Tests.ProgressBarTests;
using Object = UnityEngine.Object;

namespace Ale.AnimSimulatorSystem.Tests
{
    /// <summary>Unity 后端切换、停止、恢复动画时的过渡。</summary>
    public class UnityFadeTests
    {
        private const float Dt = 0.02f;       // 每帧固定走这么多，过渡 0.2 秒正好 10 帧
        private const int   Low = 10, High = 20;

        private readonly List<Object> _created = new List<Object>();
        private readonly List<UnityAnimator.FUnityAnimClip> _clips = new List<UnityAnimator.FUnityAnimClip>();
        private GameObject _root, _model;
        private SpriteRenderer _sprite;
        private UnityAnimator _animator;
        private UnityAnimator.FUnityStateData[] _states;

        [SetUp]
        public void SetUp()
        {
            Time.captureDeltaTime = Dt;
            _root = new GameObject("UnityActor");
            _root.SetActive(false); // 组件的字段要赶在 Awake 之前填好
            _model = new GameObject("model");
            _model.transform.SetParent(_root.transform);
            _model.AddComponent<Animator>();
            _sprite = _model.AddComponent<SpriteRenderer>();
            _sprite.sprite = NewSprite("setup");
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            LogAssert.ignoreFailingMessages = false;
            if (_root) Object.DestroyImmediate(_root);
            foreach (var item in _created) Object.DestroyImmediate(item);
            _created.Clear();
            _clips.Clear();
            _states = null;
        }

        #region 搭建

        private Sprite NewSprite(string name)
        {
            var texture = new Texture2D(1, 1);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.zero);
            sprite.name = name;
            _created.Add(sprite);
            _created.Add(texture);
            return sprite;
        }

        // 位置从 from 匀速走到 to；填了 sprite 的同时全程显示那张图
        private void AddClip(string name, float from, float to, float length = 1f, Sprite sprite = null)
        {
            var clip = new AnimationClip { name = name };
            _created.Add(clip);
            clip.SetCurve("", typeof(Transform), "localPosition.x",
                length > 0f ? AnimationCurve.Linear(0f, from, length, to) : new AnimationCurve(new Keyframe(0f, from)));
            if (sprite)
                AnimationUtility.SetObjectReferenceCurve(clip,
                    EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"),
                    new[]
                    {
                        new ObjectReferenceKeyframe { time = 0f, value = sprite },
                        new ObjectReferenceKeyframe { time = length, value = sprite },
                    });
            _clips.Add(new UnityAnimator.FUnityAnimClip { animName = name, clip = clip });
        }

        private IEnumerator Activate(EUnityAlphaMode alphaMode = EUnityAlphaMode.None)
        {
            _animator = _root.AddComponent<UnityAnimator>();
            Set(_animator, "unityAnimator", _model.GetComponent<Animator>());
            Set(_animator, "unityAnimClips", _clips.ToArray());
            Set(_animator, "unityStateData", _states);
            Set(_animator, "unityAlphaMode", alphaMode);
            Set(_animator, "animFadeDuration", 0.1f);
            typeof(UnityAnimator).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_animator, null); // 编辑器里载入预制体时会自己来一次
            _animator.StateInitList = Array.Empty<string>();
            _root.SetActive(true);
            yield return null;
            _animator.FadeAnimator(true);
        }

        private AnimData Play(string name, int track = High, bool isLoop = true, float speed = 1f, float weight = 1f)
        {
            var data = new AnimData(name, track, isLoop, speed: speed, blendWeight: weight);
            Assert.IsTrue(_animator.PlayAnim(data));
            return data;
        }

        private float X => _model.transform.localPosition.x;

        // 协程醒来时本帧还没求值，读到的是上一帧画面上的姿势
        private IEnumerator Frames(int count, List<float> samples = null)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
                samples?.Add(X);
            }
        }

        private static void AssertSmooth(List<float> samples, float maxStep)
        {
            string text = string.Join(", ", samples.Select(x => x.ToString("F2")));
            for (int i = 1; i < samples.Count; i++)
                Assert.LessOrEqual(Mathf.Abs(samples[i] - samples[i - 1]), maxStep, "第 " + i + " 帧跳变：" + text);
        }

        private int PlayableCount()
        {
            var graphs = (IDictionary)typeof(UnityAnimator)
                .GetField("_graphs", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_animator);
            int count = 0;
            foreach (var entry in graphs.Values)
                count += ((PlayableGraph)entry.GetType().GetField("graph").GetValue(entry)).GetPlayableCount();
            return count;
        }

        #endregion

        [UnityTest]
        public IEnumerator SwitchClip_BlendsSmoothly_AndReleasesOldClip()
        {
            AddClip("a", 10f, 10f);
            AddClip("b", 20f, 20f);
            yield return Activate();
            Play("a");
            yield return Frames(20);
            int single = PlayableCount();
            var samples = new List<float> { X };

            Play("b");
            Assert.AreEqual(single + 1, PlayableCount(), "过渡中新旧两条都在");
            yield return Frames(15, samples);

            AssertSmooth(samples, 1.01f);
            Assert.AreEqual(20f, X, 0.001f);
            Assert.Less(samples[3], 15f, "过渡应当用满 0.2 秒");
            Assert.AreEqual(single, PlayableCount(), "过渡完只剩一条剪辑");
        }

        [UnityTest]
        public IEnumerator OnceClipEnds_ResumesLoopSmoothly()
        {
            AddClip("idle", 0f, 0f);
            AddClip("act", 0f, 10f, 0.5f);
            yield return Activate();
            Play("idle");
            yield return Frames(20);
            int single = PlayableCount();
            var samples = new List<float> { X };

            var act = new AnimData("act", High);
            Assert.IsTrue(_animator.PlayAnim(act, data => _animator.StopAnim(data)));
            yield return Frames(45, samples);

            Assert.Greater(samples.Max(), 9f);
            AssertSmooth(samples, 1.5f);
            Assert.AreEqual(0f, X, 0.001f);
            Assert.AreEqual(single, PlayableCount());
        }

        [UnityTest]
        public IEnumerator EmptyTrack_FadesInOverLowerTrack_AndStopFadesBack()
        {
            AddClip("low", 1f, 1f);
            AddClip("up", 11f, 11f);
            yield return Activate();
            Play("low", Low);
            yield return Frames(20);
            int single = PlayableCount();
            var samples = new List<float> { X };
            Assert.AreEqual(1f, X, 0.001f);

            var up = Play("up");
            yield return Frames(15, samples);
            Assert.AreEqual(11f, X, 0.001f);

            _animator.StopAnim(up);
            Assert.AreEqual(0f, _animator.GetAnimProgress(High), "停下的轨道不再有进度");
            Assert.IsFalse(_animator.SetAnimProgress(High, 0.5f), "停下的轨道不能再写进度");
            yield return Frames(15, samples);
            AssertSmooth(samples, 1.01f);
            Assert.AreEqual(1f, X, 0.001f);
            Assert.AreEqual(single, PlayableCount());
        }

        [UnityTest]
        public IEnumerator InterruptedFades_StaySmooth_AndDoNotLeak()
        {
            AddClip("a", 10f, 10f);
            AddClip("b", 20f, 20f);
            AddClip("c", 0f, 0f);
            yield return Activate();
            Play("a");
            yield return Frames(20);
            int single = PlayableCount();
            var samples = new List<float> { X };

            Play("b");
            yield return Frames(5, samples);
            Play("c");
            yield return Frames(15, samples);
            AssertSmooth(samples, 1.6f);
            Assert.AreEqual(0f, X, 0.001f);
            Assert.AreEqual(single, PlayableCount());

            // 停到一半又起播
            _animator.ClearAllAnim();
            yield return Frames(3);
            int empty = PlayableCount();
            var a = Play("a");
            yield return Frames(15);
            samples.Clear();
            samples.Add(X);
            _animator.StopAnim(a);
            yield return Frames(5, samples);
            a = Play("a");
            yield return Frames(15, samples);
            AssertSmooth(samples, 1.01f);
            Assert.AreEqual(10f, X, 0.001f);

            // 每帧、同一帧里反复换，都不越积越多
            string[] names = { "a", "b", "c" };
            var playing = new List<AnimData>();
            int peak = 0;
            for (int i = 0; i < 300; i++)
            {
                playing.Add(Play(names[i % 3]));
                if (i % 2 == 0) playing.Add(Play(names[(i + 1) % 3]));
                yield return null;
                peak = Mathf.Max(peak, PlayableCount());
            }
            Assert.Less(peak, 100, "连续换动画时淡完的剪辑应当及时释放");
            foreach (var data in playing) _animator.StopAnim(data);
            _animator.StopAnim(a);
            yield return Frames(15);
            Assert.AreEqual(empty, PlayableCount(), "全部停下后应当一条不剩");
        }

        [UnityTest]
        public IEnumerator ProgressDriven_StartsSmoothly_ThenFollowsWithoutDelay()
        {
            AddClip("idle", 5f, 5f);
            AddClip("drag", 0f, 10f);
            yield return Activate();
            Play("idle");
            yield return Frames(20);
            var samples = new List<float> { X };

            var drag = new AnimData("drag", High, speed: 0f) { isProgressDriven = true, isLoop = true };
            Assert.IsTrue(_animator.PlayAnim(drag));
            for (int i = 0; i < 15; i++)
            {
                Assert.IsTrue(_animator.SetAnimProgress(High, 0f)); // 每帧都写，过渡照样要往前走
                yield return null;
                samples.Add(X);
            }
            AssertSmooth(samples, 0.51f);
            Assert.AreEqual(0f, X, 0.001f);

            _animator.SetAnimProgress(High, 0.8f);
            Assert.AreEqual(0.8f, _animator.GetAnimProgress(High), 0.001f);
            yield return Frames(2); // 写入那一帧求值，下一帧读到
            Assert.AreEqual(8f, X, 0.01f, "跟手不延迟");

            _animator.StopAnim(drag);
            samples.Clear();
            samples.Add(X);
            yield return Frames(15, samples);
            AssertSmooth(samples, 0.51f);
            Assert.AreEqual(5f, X, 0.001f);
        }

        [UnityTest]
        public IEnumerator ActionPlayer_DragAndPress_StartFollowAndEndSmoothly(
            [Values(EAnimActionOperationType.Drag, EAnimActionOperationType.Press)] EAnimActionOperationType type)
        {
            AddClip("idle", 5f, 5f);
            AddClip("act", 0f, 10f);
            yield return Activate();
            var player = FakeActionPlayer.Create(_animator);
            int track = player.AnimTrackDefault;
            Play("idle", track);
            yield return Frames(20);
            player.SetSelectedAnimAction(new AnimAction
            {
                actionName = "act", animName = "act", actionOperationType = type, dampingTime = 0f,
                pressModeAnimPressSpeed = 1f, pressModeAnimReleaseSpeed = 1f, pressModeAnimActionStopDelay = 0f,
            });
            var samples = new List<float> { X };

            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
            yield return Frames(15, samples);
            AssertSmooth(samples, 0.76f);
            if (type == EAnimActionOperationType.Drag)
            {
                player.OnDragMoveWS(Vector3.up * 0.8f, Vector3.zero);
                yield return Frames(2);
                Assert.AreEqual(8f, X, 0.01f, "跟手不延迟");
            }
            else
            {
                // 按住时每帧涨 0.02，画面上就是 0.2
                Assert.AreEqual(0.2f, samples[14] - samples[13], 0.001f);
                Assert.Greater(X, 2f);
            }

            samples.Clear();
            samples.Add(X);
            player.OnLeftClickUp(Vector3.zero);
            yield return Frames(60, samples);
            AssertSmooth(samples, 0.76f);
            Assert.AreEqual(5f, X, 0.001f);
        }

        [UnityTest]
        public IEnumerator FadeZero_CutsAtOnce()
        {
            AddClip("low", 1f, 1f);
            AddClip("a", 10f, 10f);
            AddClip("b", 20f, 20f);
            yield return Activate();
            Set(_animator, "unityFadeDuration", 0f);
            Play("low", Low);
            yield return Frames(2);
            int low = PlayableCount();
            var a = Play("a");
            yield return Frames(2);
            Assert.AreEqual(10f, X, 0.001f);
            int single = PlayableCount();
            var b = Play("b");
            Assert.AreEqual(single, PlayableCount(), "旧剪辑当场释放");
            yield return Frames(2);
            Assert.AreEqual(20f, X, 0.001f);
            _animator.StopAnim(b);
            yield return Frames(2);
            Assert.AreEqual(10f, X, 0.001f);
            _animator.StopAnim(a);
            Assert.AreEqual(low, PlayableCount());
            yield return Frames(2);
            Assert.AreEqual(1f, X, 0.001f);
        }

        [UnityTest]
        public IEnumerator RestartSameClip_BlendsBackToStart()
        {
            AddClip("act", 0f, 10f);
            yield return Activate();
            Play("act", isLoop: false);
            yield return Frames(40);
            Assert.Greater(X, 7f);
            var samples = new List<float> { X };

            Play("act", isLoop: false);
            yield return Frames(15, samples);
            AssertSmooth(samples, 1.01f);
            Assert.Less(X, 4f, "应当回到开头重播");
        }

        [UnityTest]
        public IEnumerator FirstPlay_ShowsPoseAtOnce()
        {
            AddClip("low", 10f, 10f);
            AddClip("up", 20f, 20f);
            yield return Activate();
            for (int i = 0; i < 2; i++)
            {
                Play("low", Low);
                Play("up");
                yield return Frames(2);
                Assert.AreEqual(20f, X, 0.001f, "角色出现时不该先露出初始姿势 " + i);
                _animator.ClearAllAnim(); // 清掉再起播也一样
            }
        }

        [UnityTest]
        public IEnumerator TimeStopped_SwitchesAtOnce()
        {
            AddClip("a", 10f, 10f);
            AddClip("b", 20f, 20f);
            yield return Activate();
            Play("a");
            yield return Frames(5);
            Time.timeScale = 0f;
            try
            {
                Play("b");
                yield return Frames(3);
                Assert.AreEqual(20f, X, 0.001f);
            }
            finally
            {
                Time.timeScale = 1f;
            }
        }

        [UnityTest]
        public IEnumerator SetProgress_DuringNormalPlay_WinsThatFrame()
        {
            AddClip("a", 0f, 10f);
            yield return Activate();
            Play("a");
            yield return null;
            var update = typeof(UnityAnimator).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsTrue(_animator.SetAnimProgress(High, 0.5f));
            update.Invoke(_animator, null); // 同一帧里先写进度、后轮到后端推进
            Assert.AreEqual(0.5f, _animator.GetAnimProgress(High), 1e-4f, "写进度的这一帧不该再推进");
            yield return null;
            Assert.AreEqual(0.52f, _animator.GetAnimProgress(High), 1e-3f);
        }

        // 主轨道 210 与 218 都不在枚举里，会撞到同一个混合器输入上
        [UnityTest]
        public IEnumerator CollidingTracks_RecoverAfterOtherStops()
        {
            AddClip("a", 10f, 10f);
            AddClip("b", 20f, 20f);
            yield return Activate();
            Play("a", 2100);
            yield return Frames(3);
            LogAssert.ignoreFailingMessages = true;
            var other = Play("b", 2180);
            yield return Frames(3);
            _animator.StopAnim(other);
            yield return Frames(15);
            var own = Play("b", 2100);
            yield return Frames(15);
            Assert.AreEqual(20f, X, 0.001f);

            // 被顶掉的那条停下，不能把顶掉它的带没
            Play("a", 2180);
            yield return Frames(15);
            _animator.StopAnim(own);
            yield return Frames(15);
            Assert.AreEqual(10f, X, 0.001f);
        }

        [UnityTest]
        public IEnumerator Duration_CappedByShortClip_AndFollowsPlaybackRate()
        {
            AddClip("a", 0f, 0f);
            AddClip("b", 10f, 10f);
            AddClip("short", 10f, 10f, 0.2f);
            AddClip("pose", 10f, 10f, 0f);
            yield return Activate();
            Play("a");
            yield return Frames(20);

            var shortData = Play("short"); // 时长的 30% = 0.06 秒 = 3 帧
            yield return Frames(3);
            Assert.Less(X, 9.9f);
            yield return Frames(2);
            Assert.AreEqual(10f, X, 0.001f);
            _animator.StopAnim(shortData);
            yield return Frames(15);

            shortData = Play("b", speed: 5f); // 一遍只播 0.2 秒，同样是 3 帧
            yield return Frames(5);
            Assert.AreEqual(10f, X, 0.001f);
            _animator.StopAnim(shortData);
            yield return Frames(15);

            _animator.PlaybackRate = 2f;
            var fast = Play("b"); // 0.2 秒按两倍速走 = 5 帧
            yield return Frames(4);
            Assert.AreEqual(6f, X, 0.01f);
            yield return Frames(3);
            Assert.AreEqual(10f, X, 0.001f);
            _animator.StopAnim(fast);
            _animator.PlaybackRate = 1f;
            yield return Frames(15);

            Play("pose"); // 单帧姿势没有时长可比，用满过渡时长
            yield return Frames(6);
            Assert.AreEqual(5f, X, 0.01f);
            yield return Frames(10);
            Assert.AreEqual(10f, X, 0.001f);
        }

        [UnityTest]
        public IEnumerator BlendWeight_KeptAfterFade()
        {
            AddClip("low", 0f, 0f);
            AddClip("a", 10f, 10f);
            yield return Activate();
            Play("low", Low);
            Play("a");
            yield return Frames(20);
            var samples = new List<float> { X };
            Play("a", weight: 0.4f);
            yield return Frames(15, samples);
            AssertSmooth(samples, 1.01f);
            Assert.AreEqual(4f, X, 0.01f);
        }

        [UnityTest]
        public IEnumerator Hidden_PausesFade_AndInvisibleSkipsIt()
        {
            AddClip("a", 0f, 0f);
            AddClip("b", 10f, 10f);
            yield return Activate(EUnityAlphaMode.SpriteRenderer);
            Play("a"); // 刚开始淡入，还看不见
            Play("b", Low);
            yield return Frames(2);
            Assert.AreEqual(0f, X, 0.001f, "看不见时直接就位，不从初始姿势过渡");
            yield return new WaitForSecondsRealtime(0.2f); // 透明度的补间走真实时间
            Play("b");
            yield return Frames(6);
            Assert.AreEqual(5f, X, 0.01f);
            _model.SetActive(false);
            yield return Frames(20);
            _model.SetActive(true);
            yield return Frames(2);
            Assert.AreEqual(6.5f, X, 1.01f, "藏起来的时候过渡不走");
            yield return Frames(15);
            Assert.AreEqual(10f, X, 0.001f);

            _animator.FadeAnimator(false, clearAnimOnFadeOut: false);
            yield return new WaitForSecondsRealtime(0.2f);
            yield return null;
            Assert.IsFalse(_model.activeSelf);
            int count = PlayableCount();
            Play("a");
            Assert.AreEqual(count, PlayableCount(), "看不见时换动画不用过渡");
            _animator.FadeAnimator(true);
            yield return Frames(2);
            Assert.AreEqual(0f, X, 0.001f, "再出现时就是新动画的姿势");
        }

        // 要清动画的淡出途中又淡入并起播：角色还看得见，不能露出初始姿势
        [UnityTest]
        public IEnumerator FadeOutReversed_NeverShowsSetupPose()
        {
            AddClip("a", 10f, 10f);
            AddClip("b", 20f, 20f);
            yield return Activate(EUnityAlphaMode.SpriteRenderer);
            Play("a");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(10f, X, 0.001f);

            Set(_animator, "animFadeDuration", 1f);
            _animator.FadeAnimator(false);
            yield return new WaitForSecondsRealtime(0.1f);
            float alpha = _sprite.color.a;
            Assert.That(alpha, Is.GreaterThan(0f).And.LessThan(1f));

            _animator.FadeAnimator(true);
            Play("b");
            Assert.AreEqual(20f, X, 0.001f, "在 LateUpdate 里起播的，本帧就按这个姿势画出来");
            Assert.AreEqual(alpha, _sprite.color.a, 0.001f);
            for (int i = 0; i < 5; i++)
            {
                yield return null;
                Assert.AreEqual(20f, X, 0.001f);
                Assert.GreaterOrEqual(_sprite.color.a, alpha);
            }
        }

        // 另一个模型正淡出时清掉，挂在它下面的动作在完成回调里加了状态：默认模型照常淡入并播放，移除后照常淡出
        [UnityTest]
        public IEnumerator ClearAllAnim_WhileFadingOut_StateAddedInCallback_ShowsAndFadesOut()
        {
            AddClip("a", 10f, 10f);
            AddClip("act", 5f, 5f, 60f);
            var part = new GameObject("part");
            part.transform.SetParent(_root.transform);
            var partSprite = part.AddComponent<SpriteRenderer>();
            partSprite.sprite = _sprite.sprite;
            _states = new[]
            {
                new UnityAnimator.FUnityStateData { stateName = "idle", unityAnimDatas = new[] { new AnimData("a", Low, isLoop: true) } },
                new UnityAnimator.FUnityStateData { stateName = "ride", unityAnimator = part.AddComponent<Animator>(), unityAnimDatas = new AnimData[0] },
            };
            yield return Activate(EUnityAlphaMode.SpriteRenderer);
            _animator.FadeAnimator(false);
            _animator.AddAnimState("ride");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return null;
            Assert.IsFalse(_model.activeSelf);
            Assert.AreEqual(1f, partSprite.color.a, 0.001f);

            var player = FakeActionPlayer.Create(_animator);
            player.transform.SetParent(part.transform);
            player.SetSelectedAnimAction(new AnimAction { actionName = "act", animName = "act" });
            int completes = 0;
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero, _ => { completes++; _animator.AddAnimState("idle"); }));
            Set(_animator, "animFadeDuration", 60f);
            _animator.RemoveAnimState("ride");
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(partSprite.color.a, Is.GreaterThan(0f).And.LessThan(1f));

            Set(_animator, "animFadeDuration", 0.1f);
            _animator.ClearAllAnim();
            Assert.AreEqual(1, completes);
            Assert.IsFalse(part.activeSelf);
            Assert.AreEqual(0f, _animator.GetAnimProgress(player.AnimTrackDefault), "被清掉的动作不留在轨道上");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return null;
            Assert.IsTrue(_model.activeSelf);
            Assert.AreEqual(1f, _sprite.color.a, 0.001f);
            Assert.AreEqual(10f, X, 0.001f, "状态的动画在播");

            _animator.RemoveAnimState("idle");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return null;
            Assert.AreEqual(0f, _sprite.color.a, 0.001f);
            Assert.IsFalse(_model.activeSelf);
        }

        [UnityTest]
        public IEnumerator SpriteSwap_SwitchesOnce_NeverShowsSetupOrBlank()
        {
            AddClip("low", 0f, 0f, sprite: NewSprite("low"));
            AddClip("a", 10f, 10f, sprite: NewSprite("a"));
            AddClip("b", 20f, 20f, sprite: NewSprite("b"));
            AddClip("move", 5f, 5f); // 同一条轨道上不换图的动画
            yield return Activate();
            Play("low", Low);
            yield return Frames(3);
            var seen = new List<string>();
            IEnumerator Watch(int frames)
            {
                for (int i = 0; i < frames; i++)
                {
                    yield return null;
                    string name = _sprite.sprite ? _sprite.sprite.name : "空白";
                    if (seen.Count == 0 || seen[seen.Count - 1] != name) seen.Add(name);
                }
            }

            yield return Watch(3);
            var a = Play("a");
            yield return Watch(15);
            var b = Play("b");
            yield return Watch(15);
            _animator.StopAnim(b);
            yield return Watch(6);
            b = Play("b"); // 过渡途中又换
            yield return Watch(15);
            var move = Play("move");
            yield return Watch(15);
            _animator.StopAnim(move);
            yield return Watch(15);
            _animator.StopAnim(b);
            yield return Watch(15);
            _animator.StopAnim(a);
            yield return Watch(15);
            // 不换图的在淡出，换图的接上来
            move = Play("move");
            yield return Watch(15);
            _animator.StopAnim(move);
            yield return Watch(5);
            Play("a");
            yield return Watch(15);

            Assert.AreEqual("low,a,b,a,b,low,b,a,low,a", string.Join(",", seen));
        }

        [UnityTest]
        public IEnumerator SpriteSwap_CutsPose_WithoutDroppingToLowerTrack()
        {
            AddClip("low", 0f, 0f, sprite: NewSprite("low"));
            AddClip("a", 10f, 10f, sprite: NewSprite("a"));
            AddClip("move", 5f, 5f);
            yield return Activate();
            Play("low", Low);
            yield return Frames(3);
            var a = Play("a");
            yield return Frames(3);
            var samples = new List<float> { X };
            Assert.AreEqual(10f, X, 0.001f);

            // 动作播放器换动作就是这样：同一帧里先停旧的，再播新的
            _animator.StopAnim(a);
            var move = Play("move", weight: 0.4f);
            yield return Frames(5, samples);
            CollectionAssert.AreEqual(new[] { "10", "2", "2", "2", "2", "2" }, samples.Select(x => x.ToString("0.##")).ToArray(),
                "应当直接切到新动画，不掉到下层的姿势");
            Assert.AreEqual("low", _sprite.sprite.name, "不该露出初始图");

            int count = PlayableCount();
            a = Play("a");
            _animator.StopAnim(a); // 恢复 move
            _animator.StopAnim(move);
            yield return Frames(15);
            Assert.AreEqual(0f, X, 0.001f);
            Assert.Less(PlayableCount(), count);
        }

        [UnityTest]
        public IEnumerator SpriteSwap_ReplacedInSameFrame_DoesNotShowResumedClip()
        {
            AddClip("idle", 0f, 0f);
            AddClip("a", 10f, 10f, sprite: NewSprite("a"));
            AddClip("b", 5f, 5f);
            yield return Activate();
            Play("idle");
            yield return Frames(3);
            var a = Play("a");
            yield return Frames(3);
            var samples = new List<float> { X };

            _animator.StopAnim(a); // 恢复同一条轨道上垫着的 idle
            Play("b");
            yield return Frames(3, samples);
            CollectionAssert.AreEqual(new[] { "10", "5", "5", "5" }, samples.Select(x => x.ToString("0.##")).ToArray(),
                "一帧都没显示过的 idle 不该露出来");
        }

        [UnityTest]
        public IEnumerator TogglingParts_NeverShowsBoth()
        {
            var faces = new[] { "face1", "face2" }.Select(name =>
            {
                var face = new GameObject(name);
                face.transform.SetParent(_model.transform);
                return face;
            }).ToArray();
            faces[1].SetActive(false);
            for (int i = 0; i < 2; i++)
            {
                AddClip("clip" + i, 0f, 0f);
                for (int j = 0; j < 2; j++)
                    _clips[i].clip.SetCurve(faces[j].name, typeof(GameObject), "m_IsActive",
                        AnimationCurve.Constant(0f, 1f, i == j ? 1f : 0f));
            }
            yield return Activate();
            Play("clip0", Low);
            yield return Frames(3);

            var data = Play("clip1", Low);
            for (int i = 0; i < 40; i++)
            {
                if (i == 10) _animator.StopAnim(data);
                if (i == 20) data = Play("clip1");
                if (i == 30) _animator.StopAnim(data);
                yield return null;
                Assert.IsTrue(faces[0].activeSelf ^ faces[1].activeSelf, "两张脸应当只显示一张，第 " + i + " 帧");
            }
            Assert.IsTrue(faces[0].activeSelf);
        }
    }
}
#endif
