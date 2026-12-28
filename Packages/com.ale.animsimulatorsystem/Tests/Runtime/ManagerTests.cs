using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Ale.Toolkit.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Ale.AnimSimulatorSystem.Tests.ProgressBarTests;
using Object = UnityEngine.Object;
#if ATK_INPUT_SYSTEM
using Ale.Toolkit.Runtime.InputSupport;
using UnityEngine.InputSystem;
#endif

namespace Ale.AnimSimulatorSystem.Tests
{
    /// <summary>管理器：连续加载只留最后一个、隐藏期间不响应点击与自动触发、结束时的卸载与复位。</summary>
    public class ManagerTests
    {
        /// <summary>手动控制完成时机与先后的加载器，并按地址记句柄的引用数。</summary>
        internal sealed class ManualLoader : IAssetLoader
        {
            public readonly List<(string address, Action<Object> onLoaded)> Requests = new List<(string, Action<Object>)>();
            public readonly Dictionary<string, int> Refs = new Dictionary<string, int>();
            public Transform PrefabRoot;
            public Func<GameObject> CreatePrefab = () => new GameObject("Prefab", typeof(AnimActor));
            public bool IsSync;
            /// <summary>由地址得出预制体名。</summary>
            public Func<string, string> GetPrefabName = address => address;

            /// <summary>让第 index 次请求完成。</summary>
            public void Complete(int index, bool isSuccess = true)
            {
                GameObject prefab = null;
                if (isSuccess)
                {
                    prefab = CreatePrefab();
                    prefab.name = GetPrefabName(Requests[index].address);
                    prefab.transform.SetParent(PrefabRoot);
                }
                Requests[index].onLoaded(prefab);
            }

            public void LoadByAddress<T>(string address, GameObject owner, Action<T> onLoaded) where T : Object
            {
                Refs.TryGetValue(address, out int count);
                Refs[address] = count + 1;
                Requests.Add((address, asset => onLoaded(asset as T)));
                if (IsSync) Complete(Requests.Count - 1);
            }

            public void ReleaseAddress(string address) => Refs[address]--;
            public void Load<T>(AttributeValue value, int index, GameObject owner, Action<T> onLoaded) where T : Object => throw new NotSupportedException();
            public void Load<T>(Object liveRef, string address, GameObject owner, Action<T> onLoaded) where T : Object => throw new NotSupportedException();
            public void Release(GameObject owner) => throw new NotSupportedException();
        }

        private const float FadeTime = 0.8f; // 比界面淡出（0.5 秒）长一点

        private readonly List<string> _started = new List<string>();
        private IAssetLoader _loaderPrev;
        private ManualLoader _loader;
        private AnimSimulatorConfig _config;
        private GameObject _templates;
        private AnimSimulatorManager _manager;
        private Canvas _canvas;
        private Camera _camera;
        private FakeAnimator _animator;
        private Canvas _hostCanvas;
        private IDisposable _input; // 用例可能中途失败，由 TearDown 收拾

        [SetUp]
        public void SetUp()
        {
            _started.Clear();
            AnimActionPlayer.OnAnimActionStarted += RecordStart;
            _loaderPrev = ToolkitAssets.Loader;
            _templates = new GameObject("Templates");
            _templates.SetActive(false);
            ToolkitAssets.Loader = _loader = new ManualLoader { PrefabRoot = _templates.transform };
            _config = ScriptableObject.CreateInstance<AnimSimulatorConfig>();
            _config.actorAddressableFolder = "actor/";
            _config.backgroundAddressableFolder = "background/";
        }

        [TearDown]
        public void TearDown()
        {
            AnimActionPlayer.OnAnimActionStarted -= RecordStart;
            ToolkitAssets.Loader = _loaderPrev;
            _input?.Dispose();
            _input = null;
            if (_animator) Object.DestroyImmediate(_animator.gameObject);
            if (_manager) Object.DestroyImmediate(_manager.gameObject);
            if (_camera) Object.DestroyImmediate(_camera.gameObject);
            if (_hostCanvas) Object.DestroyImmediate(_hostCanvas.gameObject);
            Object.DestroyImmediate(_templates);
            Object.DestroyImmediate(_config);
        }

        private void RecordStart(AnimActionPlayer player, AnimAction action) => _started.Add(action.animName);

        private void CreateManager(bool withCanvasGroup = true)
        {
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.transform.position = new Vector3(0f, 0f, -10f);

            var go = new GameObject("FakeManager");
            go.SetActive(false);
            _canvas = new GameObject("Canvas").AddComponent<Canvas>();
            _canvas.transform.SetParent(go.transform);
            _manager = go.AddComponent<AnimSimulatorManager>();
            Set(_manager, "animSimulatorConfig", _config);
            Set(_manager, "playerCamera", _camera);
            Set(_manager, "uiCanvas", _canvas);
            Set(_manager, "uiProgressBarViewRoot", NewRect("BarRoot", _canvas.transform));
            Set(_manager, "uiAnimActorSkinGroupListRoot", NewRect("SkinRoot", _canvas.transform));
            Set(_manager, "uiDisplayConfigRoot", NewRect("ConfigRoot", _canvas.transform));
            if (withCanvasGroup) Set(_manager, "uiCanvasGroup", _canvas.gameObject.AddComponent<CanvasGroup>());
            go.SetActive(true);
        }

        // 场上由管理器加载出来的角色与背景
        private string[] Loaded(bool onlyActive = false)
            => _manager.GetComponentsInChildren<AnimActor>(!onlyActive).Select(x => x.name.Replace("(Clone)", "")).ToArray();

        private AnimActionPlayer CreatePlayer(params AnimAction[] actions)
        {
            _animator = FakeAnimator.Create();
            var player = FakeActionPlayer.Create(_animator, actions);
            player.SetSelectedAnimAction(actions[0]);
            return player;
        }

        private static AnimAction Action(string animName, EAnimActionOperationType type = EAnimActionOperationType.Click)
            => new AnimAction { actionName = animName, animName = animName, actionOperationType = type };

        // 每个名称一条动作进度条：够 60 时自动播一次，消耗 50
        private void UseAutoBars(params string[] names)
        {
            var view = NewRect("View", _templates.transform).gameObject.AddComponent<UIProgressBarView>();
            Set(view, "uiGroups", new UIProgressBarView.FUiGroup[0]);
            _config.uiProgressBarViewPrefab = view;
            _config.uiActionProgressBarDefault = NewRect("Bar", _templates.transform).gameObject.AddComponent<UIActionProgressBar>();
            _config.actionProgressBarConfigs = names.Select(x => new ActionProgressBarConfig
            {
                progressName = x, uiGroupName = "",
                actionPlayConfigs = new[]
                {
                    new ActionPlayConfig
                    {
                        actionPlayerName = "fake", animActionPlayType = EAnimActionPlayType.Auto,
                        animActionSelectType = EAnimActionSelectType.Order, progressValueRequired = 60f, progressValueConsumed = 50f,
                    },
                },
            }).ToArray();
        }

        private void PointAt(Vector3 worldPos) => _manager.HandlePointMove(_camera.WorldToScreenPoint(worldPos));

        private void Click()
        {
            _manager.HandleLeftClick(true);
            _manager.HandleLeftClick(false);
        }

        #region 动作列表界面

        [UnityTest]
        public IEnumerator ActionList_FollowsCameraAndPlayer()
        {
            var template = NewRect("ActionList", _templates.transform);
            var list = template.gameObject.AddComponent<UIAnimActionList>();
            Set(list, "rectTrans", template);
            _config.uiAnimActionListPrefab = list;
            CreateManager();
            // Overlay 画布下 UI 的世界坐标就是屏幕像素
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Set(_manager, "uiAnimActionListRoot", NewRect("ListRoot", _canvas.transform));
            _manager.StartAnimSimulator(); // 没开始时列表界面是隐藏的
            yield return null; // 画布改渲染模式后，下一帧尺寸才对
            var player = CreatePlayer(Action("a"));
            yield return Frames(2);
            var ui = (RectTransform)_manager.GetComponentInChildren<UIAnimActionList>().transform;

            AssertOnPlayer("刚绑定");

            _camera.transform.position += new Vector3(1.5f, 0.5f, 0f);
            yield return Frames(2);
            AssertOnPlayer("相机平移");

            _camera.orthographicSize *= 0.5f;
            yield return Frames(2);
            AssertOnPlayer("相机缩放");

            player.transform.position += new Vector3(1f, 1f, 0f);
            yield return Frames(2);
            AssertOnPlayer("播放器移动");

            Object.Destroy(player.gameObject);
            yield return Frames(2);

            void AssertOnPlayer(string what) => Assert.LessOrEqual(
                Vector2.Distance(_camera.WorldToScreenPoint(player.transform.position), ui.position), 1f, what);
        }

#if UNITY_EDITOR
        // 与演示预制体的动画机同构：默认淡出，淡入后自动进平时的样子
        private static readonly string[] ListTriggers = { "TriggerFadeIn", "TriggerFadeOut", "TriggerListOpen", "TriggerListClose", "TriggerTipOnly" };

        private void UseAnimatedActionList()
        {
            var controller = new UnityEditor.Animations.AnimatorController();
            controller.AddLayer("Base");
            foreach (var trigger in ListTriggers) controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
            var machine = controller.layers[0].stateMachine;
            var hidden = machine.AddState("Hidden");
            var idle = machine.AddState("Idle");
            var open = machine.AddState("Open");
            void Link(UnityEditor.Animations.AnimatorState from, UnityEditor.Animations.AnimatorState to, string trigger)
            {
                var transition = from.AddTransition(to);
                transition.duration = 0f;
                transition.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, trigger);
            }
            Link(hidden, idle, "TriggerFadeIn");
            Link(idle, hidden, "TriggerFadeOut");
            Link(idle, open, "TriggerListOpen");
            Link(open, idle, "TriggerListClose");
            Link(open, hidden, "TriggerFadeOut");
            var tip = machine.AddState("Tip");
            Link(idle, tip, "TriggerTipOnly");
            Link(tip, idle, "TriggerListClose");
            Link(tip, hidden, "TriggerFadeOut");

            var template = NewRect("ActionList", _templates.transform);
            var animator = template.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            var list = template.gameObject.AddComponent<UIAnimActionList>();
            Set(list, "rectTrans", template);
            Set(list, "animator", animator);
            _config.uiAnimActionListPrefab = list;
        }

        private string ListState() => ListState(_manager.GetComponentInChildren<UIAnimActionList>());

        private string ListState(AnimActionPlayer player)
            => ListState(((Dictionary<AnimActionPlayer, UIAnimActionList>)typeof(AnimSimulatorManager)
                .GetField("_animActionPlayerToUIListDic", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_manager))[player]);

        private static string ListState(UIAnimActionList list)
        {
            var info = list.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0);
            return new[] { "Hidden", "Idle", "Open", "Tip" }.First(x => info.IsName(x));
        }

        // 同一帧里停用列表展开着的播放器、又启用另一个（或它自己），没有空闲列表时接手的是刚收回来的那个：
        // 没人悬停的收着，提示圈回到平时的大小；光标停在上面的照常展开。用演示的预制体测
        [UnityTest]
        public IEnumerator ActionList_SwappedInSameFrame_OpenOnlyWhenHovered(
            [Values(false, true)] bool isSelf, [Values(false, true)] bool isRandom, [Values(false, true)] bool isHovered)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Demo/Assets/UI/AnimActionList/UIAnimActionList.prefab");
            if (!prefab) Assert.Ignore("本工程没有演示样例");
            _config.uiAnimActionListPrefab = prefab.GetComponent<UIAnimActionList>();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            _manager.StartAnimSimulator();
            var first = CreatePlayer(Action("a"), Action("a2"));
            // 另一个从没启用过，没登记过列表
            var actorNext = FakeAnimator.Create();
            actorNext.transform.SetParent(_animator.transform);
            actorNext.gameObject.SetActive(false);
            var next = isSelf ? first : FakeActionPlayer.Create(actorNext, Action("b"), Action("b2"));
            if (!isSelf && !isHovered) next.transform.position = Vector3.right * 4f;
            if (isRandom)
                foreach (var player in new[] { first, next }) FakeActionPlayer.Set(player, "animActionPlayerType", EAnimActionPlayerType.Random);
            string open = isRandom ? "A_TipOnly" : "A_ListOpen";
            yield return new WaitForSeconds(0.8f);
            var list = _manager.GetComponentInChildren<UIAnimActionList>();
            var animator = (Animator)typeof(UIAnimActionList).GetField("animator", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(list);
            var circle = animator.transform.Find("CircleClickTip");
            PointAt(Vector3.zero);
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(IsIn(open), "换之前展开着");
            Assert.AreEqual(1.55f, circle.localScale.x, 0.01f);

            first.gameObject.SetActive(false);
            if (isSelf) first.gameObject.SetActive(true);
            else actorNext.gameObject.SetActive(true);
            if (isSelf && !isHovered) PointAt(Vector3.left * 4f);
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(1, _manager.GetComponentsInChildren<UIAnimActionList>(true).Length, "用的是同一个列表");
            AssertState(isHovered, "换过之后");

            PointAt(next.transform.position);
            yield return new WaitForSeconds(0.6f);
            AssertState(true, "悬停");
            PointAt(Vector3.up * 4f);
            yield return new WaitForSeconds(0.6f);
            AssertState(false, "移开");

            bool IsIn(string state) => animator.GetCurrentAnimatorStateInfo(0).IsName(state);
            void AssertState(bool isOpen, string when)
            {
                Assert.IsTrue(IsIn(isOpen ? open : "A_ListClose"), when);
                Assert.AreEqual(isOpen ? 1.55f : 1f, circle.localScale.x, 0.01f, when);
            }
        }

        // 画布从没激活过时登记又注销过，留下的列表在画布刚显示的那一帧交给另一个播放器：之后照常淡出、淡入
        [UnityTest]
        public IEnumerator ActionList_FreedBeforeStart_ReusedOnStart_StillFadesOut()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Demo/Assets/UI/AnimActionList/UIAnimActionList.prefab");
            if (!prefab) Assert.Ignore("本工程没有演示样例");
            _config.uiAnimActionListPrefab = prefab.GetComponent<UIAnimActionList>();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            var player = CreatePlayer(Action("a"));
            yield return Frames(2);
            player.gameObject.SetActive(false);
            yield return Frames(2);

            _manager.StartAnimSimulator();
            player.gameObject.SetActive(true);
            yield return new WaitForSeconds(0.8f);
            var list = _manager.GetComponentInChildren<UIAnimActionList>();
            var animator = (Animator)typeof(UIAnimActionList).GetField("animator", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(list);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("A_ListClose"));

            foreach (bool isFadeIn in new[] { false, true, false })
            {
                list.FadeAnimActionList(isFadeIn);
                yield return new WaitForSeconds(0.8f);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName(isFadeIn ? "A_ListClose" : "A_FadeOut"));
            }
        }

        // 角色自己摆在场景里的，播放器登记时画布还没激活
        [UnityTest]
        public IEnumerator ActionList_RegisteredBeforeStart_ShowsOnStart([Values(false, true)] bool isHovered)
        {
            UseAnimatedActionList();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            CreatePlayer(Action("a"));
            yield return Frames(2);
            if (isHovered) PointAt(Vector3.zero);

            _manager.StartAnimSimulator();
            yield return Frames(5);
            Assert.AreEqual(isHovered ? "Open" : "Idle", ListState());
        }

        [UnityTest]
        public IEnumerator ActionList_HideAndRestart_ShowsAgain()
        {
            UseAnimatedActionList();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            _manager.StartAnimSimulator();
            CreatePlayer(Action("a"));
            yield return Frames(5);
            Assert.AreEqual("Idle", ListState());

            _manager.StopAnimSimulator(false);
            yield return new WaitForSeconds(FadeTime);
            _manager.StartAnimSimulator();
            yield return Frames(5);
            Assert.AreEqual("Idle", ListState());
        }

        // 只淡出角色、模拟器没停：看不见时点不动，提示圈与列表收起；恢复后自己回来，光标停在上面的照常展开
        [UnityTest]
        public IEnumerator ActorFadedOut_ClickDoesNothing_ListHidden([Values(false, true)] bool isHovered, [Values(false, true)] bool isRandom)
        {
            UseAnimatedActionList();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            _manager.StartAnimSimulator();
            var player = CreatePlayer(Action("a"));
            if (isRandom) FakeActionPlayer.Set(player, "animActionPlayerType", EAnimActionPlayerType.Random);
            var actor = AddActor();
            if (isHovered) PointAt(Vector3.zero);
            yield return Frames(5);
            string shown = !isHovered ? "Idle" : isRandom ? "Tip" : "Open";
            Assert.AreEqual(shown, ListState());

            actor.FadeOut();
            yield return Frames(5);
            Assert.AreEqual("Hidden", ListState());
            Click();
            Assert.IsFalse(player.OnLeftClickDown(Vector3.zero));
            AnimSimulatorManager.NotifyConditionInputsChanged();
            yield return Frames(5);
            CollectionAssert.IsEmpty(_started);
            Assert.AreEqual("Hidden", ListState());

            actor.FadeIn();
            yield return Frames(5);
            Assert.AreEqual(shown, ListState());
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
        }

        // 隐藏期间光标才移上来、或才移走：恢复后按光标现在在不在来
        [UnityTest]
        public IEnumerator ActorFadedOut_CursorMovedMeanwhile([Values(false, true)] bool isMovedOnto)
        {
            UseAnimatedActionList();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            _manager.StartAnimSimulator();
            CreatePlayer(Action("a"));
            var actor = AddActor();
            PointAt(isMovedOnto ? Vector3.right * 3f : Vector3.zero);
            yield return Frames(5);

            actor.FadeOut();
            yield return Frames(5);
            PointAt(isMovedOnto ? Vector3.zero : Vector3.right * 3f);
            yield return Frames(5);
            Assert.AreEqual("Hidden", ListState());

            actor.FadeIn();
            yield return Frames(5);
            Assert.AreEqual(isMovedOnto ? "Open" : "Idle", ListState());
        }

        // 前面的角色隐藏着：正后方看得见的角色收得到悬停与点击，前面有几个部位叠着也一样。
        // 中间隔着普通碰撞体的照旧点不到。恢复后又点中前面的
        [UnityTest]
        public IEnumerator ActorFadedOut_VisibleOneBehind_GetsHoverAndClick([Values(1, 2)] int partCount, [Values(false, true)] bool isBlocked)
        {
            UseAnimatedActionList();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            _manager.StartAnimSimulator();
            var back = CreatePlayer(Action("back"));
            _animator.transform.SetParent(_manager.transform); // 随管理器一起收拾
            var front = CreatePlayer(Action("front"));
            front.transform.position = Vector3.back * 4f;
            if (partCount > 1) FakeActionPlayer.Create(_animator, Action("part")).transform.position = Vector3.back * 3f;
            var actor = AddActor();
            if (isBlocked)
            {
                var wall = new GameObject("Wall", typeof(BoxCollider)).transform;
                wall.SetParent(_manager.transform);
                wall.position = Vector3.back * 1.5f;
            }
            Physics.SyncTransforms();
            yield return Frames(3);
            PointAt(Vector3.zero);
            yield return Frames(5);
            Assert.AreEqual("Open", ListState(front));
            Assert.AreEqual("Idle", ListState(back));

            actor.FadeOut();
            yield return Frames(5);
            Assert.AreEqual("Hidden", ListState(front));
            Assert.AreEqual(isBlocked ? "Idle" : "Open", ListState(back), "光标没动");
            PointAt(Vector3.right * 0.01f);
            yield return Frames(5);
            Assert.AreEqual(isBlocked ? "Idle" : "Open", ListState(back), "光标动过");
            Click();
            CollectionAssert.AreEqual(isBlocked ? new string[0] : new[] { "back" }, _started);
            yield return WaitUntil(() => back.AnimActionCurrent == null);

            _started.Clear();
            actor.FadeIn();
            yield return Frames(5);
            Assert.AreEqual("Open", ListState(front), "恢复后");
            Assert.AreEqual("Idle", ListState(back), "恢复后");
            Click();
            CollectionAssert.AreEqual(new[] { "front" }, _started);
        }

        // 光标没动，上面弹出了能操作的界面：之后别的播放器登记进来、角色隐藏又恢复，列表都不能留在界面下面展开着
        [UnityTest]
        public IEnumerator HoverCoveredByUi_RefreshedInPlace_ListCloses([Values(false, true)] bool isActorHidden)
        {
            UseAnimatedActionList();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            _manager.StartAnimSimulator();
            var player = CreatePlayer(Action("a"));
            var actor = AddActor();
            yield return Frames(3);
            PointAt(Vector3.zero);
            yield return Frames(5);
            Assert.AreEqual("Open", ListState(player));

            CreateHostUi<Button>();
            yield return Frames(2);
            if (isActorHidden)
            {
                actor.FadeOut();
                yield return Frames(5);
                actor.FadeIn();
            }
            else FakeActionPlayer.Create(_animator, Action("far")).transform.position = Vector3.right * 3f;
            yield return Frames(5);
            Assert.AreEqual("Idle", ListState(player));
        }

        // 前面的播放器停用、或角色没接动画组件时用 FadeOut 隐藏：光标没动，后面的也展开
        [UnityTest]
        public IEnumerator FrontPlayerDisabled_OneBehindGetsHover([Values(false, true)] bool isFadeOut)
        {
            UseAnimatedActionList();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            _manager.StartAnimSimulator();
            var back = CreatePlayer(Action("back"));
            _animator.transform.SetParent(_manager.transform); // 随管理器一起收拾
            var front = CreatePlayer(Action("front"));
            front.transform.position = Vector3.back * 4f;
            yield return Frames(3);
            PointAt(Vector3.zero);
            yield return Frames(5);
            Assert.AreEqual("Open", ListState(front));
            Assert.AreEqual("Idle", ListState(back));

            if (isFadeOut) _animator.gameObject.AddComponent<AnimActor>().FadeOut();
            else front.gameObject.SetActive(false);
            yield return Frames(5);
            Assert.AreEqual("Open", ListState(back));
        }

        // 只停用播放器组件，碰撞体还在：光标没动，停用期间不算悬停着，再启用时列表照样展开
        [UnityTest]
        public IEnumerator PlayerComponentDisabled_ReEnabled_ListOpensAgain()
        {
            UseAnimatedActionList();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            _manager.StartAnimSimulator();
            var player = CreatePlayer(Action("a"));
            yield return Frames(3);
            PointAt(Vector3.zero);
            yield return Frames(5);
            Assert.AreEqual("Open", ListState(player));

            player.enabled = false;
            yield return Frames(5);
            player.enabled = true;
            yield return Frames(5);
            Assert.AreEqual("Open", ListState(player));
        }

        // 部位随角色动画挪开了一点，光标没动：隐藏再恢复后列表照样展开，原地点得动
        [UnityTest]
        public IEnumerator ActorFadedOut_PlayerDrifted_StillHovered()
        {
            UseAnimatedActionList();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            _manager.StartAnimSimulator();
            var player = CreatePlayer(Action("a"));
            var actor = AddActor();
            yield return Frames(3);
            PointAt(Vector3.zero);
            player.transform.position += Vector3.right * 2f;
            actor.FadeOut();
            yield return Frames(5);
            actor.FadeIn();
            yield return Frames(5);
            Assert.AreEqual("Open", ListState());
            Click();
            Assert.AreEqual(1, _started.Count);
        }

        // 隐藏与恢复挨在同一帧、中间又来了条件通知：提示圈照样在
        [UnityTest]
        public IEnumerator ActorFadedOut_BackInSameFrame_ListStays([Values(false, true)] bool isHovered)
        {
            UseAnimatedActionList();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            _manager.StartAnimSimulator();
            CreatePlayer(Action("a"));
            var actor = AddActor();
            if (isHovered) PointAt(Vector3.zero);
            yield return Frames(5);

            actor.FadeOut();
            AnimSimulatorManager.NotifyConditionInputsChanged();
            actor.FadeIn();
            yield return Frames(5);
            Assert.AreEqual(isHovered ? "Open" : "Idle", ListState());
        }

        // 给当前的假角色挂上演员组件
        private AnimActor AddActor()
        {
            var actor = _animator.gameObject.AddComponent<AnimActor>();
            Set(actor, "animator", _animator);
            return actor;
        }

        // 结束时画布先停用、角色后卸载。回收的列表再次显示时不能还亮着，那里已经没有播放器了
        [UnityTest]
        public IEnumerator ActionList_ReleasedWhileHidden_StaysHiddenOnRestart()
        {
            UseAnimatedActionList();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            _manager.StartAnimSimulator();
            var player = CreatePlayer(Action("a"));
            yield return Frames(5);
            Assert.AreEqual("Idle", ListState());

            _manager.StopAnimSimulator();
            yield return new WaitForSeconds(FadeTime);
            Object.Destroy(player.gameObject);
            yield return null;
            _manager.StartAnimSimulator();
            yield return Frames(5);
            Assert.AreEqual("Hidden", ListState());
        }

        // 在「开始」事件里停掉刚播的、给同一个播放器换播另一条：做完后提示圈照常回来
        [UnityTest]
        public IEnumerator ActionList_ReplacedInStartedEvent_ShowsAgain()
        {
            UseAnimatedActionList();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            _manager.StartAnimSimulator();
            var player = CreatePlayer(Action("a"), Action("b"));
            yield return Frames(5);
            PointAt(Vector3.zero);
            yield return Frames(2);
            Action<AnimActionPlayer, AnimAction> onStarted = (_, action) =>
            {
                if (_started.Count > 1) return;
                player.StopCurrentAnimAction();
                player.PlayAnimActionByType(EAnimActionSelectType.Order);
            };
            AnimActionPlayer.OnAnimActionStarted += onStarted;
            try { Click(); }
            finally { AnimActionPlayer.OnAnimActionStarted -= onStarted; }
            Assert.AreEqual(2, _started.Count);

            yield return WaitUntil(() => player.AnimActionCurrent == null);
            yield return Frames(5);
            Assert.AreEqual("Open", ListState());
        }

        // 同上，换播的是拖拽：玩家还按着，拖动照样驱动它；移到外面再松手也要收得到
        [UnityTest]
        public IEnumerator ReplacedByDragInStartedEvent_FollowsCursorAndRelease()
        {
            UseAnimatedActionList();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            _manager.StartAnimSimulator();
            var player = CreatePlayer(Action("drag", EAnimActionOperationType.Drag));
            player.SetSelectedAnimAction(Action("a"));
            yield return Frames(5);
            PointAt(Vector3.zero);
            player.SetSelectedAnimAction(Action("a"));
            Action<AnimActionPlayer, AnimAction> onStarted = (_, action) =>
            {
                if (_started.Count > 1) return;
                player.StopCurrentAnimAction();
                player.PlayAnimActionByType(EAnimActionSelectType.Order);
            };
            AnimActionPlayer.OnAnimActionStarted += onStarted;
            try { _manager.HandleLeftClick(true); }
            finally { AnimActionPlayer.OnAnimActionStarted -= onStarted; }
            Assert.AreEqual("drag", player.AnimActionCurrent?.animName);

            PointAt(Vector3.up * 0.8f);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0.8f, _animator.GetAnimProgress(player.AnimTrackDefault), 0.01f);
            _manager.HandleLeftClick(false);
            yield return WaitUntil(() => player.AnimActionCurrent == null);
            yield return Frames(5);
            Assert.AreEqual("Idle", ListState());

            PointAt(Vector3.zero);
            yield return Frames(2);
            Assert.AreEqual("Open", ListState());
        }
#endif

        #endregion

        #region 加载

        // 完成的先后与请求的先后无关，留下的始终是最后要求的那个
        [UnityTest]
        public IEnumerator Load_Twice_OnlyLastRemains([Values(false, true)] bool isLastDoneFirst)
        {
            CreateManager();
            _manager.StartAnimSimulatorWithParam("A");
            _manager.StartAnimSimulatorWithParam("B");
            _loader.Complete(isLastDoneFirst ? 1 : 0);
            _loader.Complete(isLastDoneFirst ? 0 : 1);
            yield return null;

            CollectionAssert.AreEqual(new[] { "actor/B.prefab" }, Loaded());
            Assert.AreEqual(0, _loader.Refs["actor/A.prefab"]);
            Assert.AreEqual(1, _loader.Refs["actor/B.prefab"]);

            // 管理器认的也是 B：结束时卸载的就是它
            _manager.StopAnimSimulator();
            yield return new WaitForSeconds(FadeTime);
            CollectionAssert.IsEmpty(Loaded());
            Assert.AreEqual(0, _loader.Refs["actor/B.prefab"]);
        }

        [UnityTest]
        public IEnumerator Load_BackAndForth_OnlyLastRemains()
        {
            CreateManager();
            foreach (var name in new[] { "A", "B", "A", "B", "A" }) _manager.StartAnimSimulatorWithParam(name);
            foreach (int index in new[] { 2, 4, 1, 0, 3 }) _loader.Complete(index);
            yield return null;

            CollectionAssert.AreEqual(new[] { "actor/A.prefab" }, Loaded());
            Assert.AreEqual(1, _loader.Refs["actor/A.prefab"]);
            Assert.AreEqual(0, _loader.Refs["actor/B.prefab"]);
        }

        [UnityTest]
        public IEnumerator Load_StaleFailure_KeepsCurrent()
        {
            CreateManager();
            _manager.StartAnimSimulatorWithParam("A");
            _manager.StartAnimSimulatorWithParam("B");
            _loader.Complete(1);
            _loader.Complete(0, false);
            yield return null;

            CollectionAssert.AreEqual(new[] { "actor/B.prefab" }, Loaded());
            Assert.AreEqual(1, _loader.Refs["actor/B.prefab"]);
        }

        [UnityTest]
        public IEnumerator Load_Failure_ReleasesHandle()
        {
            CreateManager();
            _manager.StartAnimSimulatorWithParam("A");
            _loader.Complete(0, false);
            yield return null;

            CollectionAssert.IsEmpty(Loaded());
            Assert.AreEqual(0, _loader.Refs["actor/A.prefab"]);
        }

        // isDuringFade：加载在界面淡出途中完成，还是淡出之后才完成
        [UnityTest]
        public IEnumerator Stop_WhileLoading_ActorNeverShows([Values(false, true)] bool clearAllData, [Values(false, true)] bool isDuringFade)
        {
            CreateManager();
            _manager.StartAnimSimulatorWithParam("A|bg");
            _manager.StopAnimSimulator(clearAllData);
            if (!isDuringFade) yield return new WaitForSeconds(FadeTime);
            _loader.Complete(0);
            _loader.Complete(1);
            CollectionAssert.IsEmpty(Loaded(true));
            yield return new WaitForSeconds(FadeTime);
            CollectionAssert.IsEmpty(Loaded(true));
            Assert.AreEqual(clearAllData ? 0 : 1, _loader.Refs["actor/A.prefab"]);

            // 只是暂时隐藏的，重新开始时照常出现
            _manager.StartAnimSimulator();
            yield return null;
            CollectionAssert.AreEquivalent(clearAllData ? new string[0] : new[] { "actor/A.prefab", "background/bg.prefab" }, Loaded(true));
        }

        [UnityTest]
        public IEnumerator AnimActorCurrent_FollowsLoadedActor()
        {
            CreateManager();
            Assert.IsNull(_manager.AnimActorCurrent);
            _manager.StartAnimSimulatorWithParam("A");
            Assert.IsNull(_manager.AnimActorCurrent); // 还在加载
            _loader.Complete(0);
            var actorA = _manager.AnimActorCurrent;
            Assert.AreEqual("actor/A.prefab(Clone)", actorA.name);
            yield return null;
            Assert.IsTrue(actorA.IsInitComplete);

            // 暂时隐藏的仍是它
            _manager.StopAnimSimulator(false);
            yield return new WaitForSeconds(FadeTime);
            Assert.AreSame(actorA, _manager.AnimActorCurrent);

            // 换角色：旧的同一帧还没真正销毁，但已经不是当前角色
            _manager.StartAnimSimulatorWithParam("B");
            Assert.IsTrue(actorA);
            Assert.IsNull(_manager.AnimActorCurrent);
            _loader.Complete(1);
            Assert.AreEqual("actor/B.prefab(Clone)", _manager.AnimActorCurrent.name);

            // 加载途中就隐藏的，加载完也没有，再次开始时才有
            _manager.StartAnimSimulatorWithParam("C");
            _manager.StopAnimSimulator(false);
            _loader.Complete(2);
            Assert.IsNull(_manager.AnimActorCurrent);
            _manager.StartAnimSimulator();
            Assert.AreEqual("actor/C.prefab(Clone)", _manager.AnimActorCurrent.name);

            // 卸载要等界面淡出完
            _manager.StopAnimSimulator();
            yield return null;
            Assert.IsNotNull(_manager.AnimActorCurrent);
            yield return new WaitForSeconds(FadeTime);
            Assert.IsNull(_manager.AnimActorCurrent);
        }

        // isInitComplete 为假：刚加载出来就隐藏，角色随后应用初始状态时会自己淡入，不能让它冒出来
        [UnityTest]
        public IEnumerator Stop_AfterLoaded_ActorStaysHidden_ThenShows([Values(false, true)] bool isInitComplete)
        {
            _loader.CreatePrefab = () =>
            {
                var animator = FakeAnimator.Create();
                animator.StateInitList = new[] { "idle" };
                Set(animator.gameObject.AddComponent<AnimActor>(), "animator", animator);
                return animator.gameObject;
            };
            CreateManager();
            _manager.StartAnimSimulatorWithParam("A");
            _loader.Complete(0);
            var body = _manager.GetComponentInChildren<FakeAnimator>().Body.gameObject;
            if (isInitComplete)
            {
                yield return new WaitForSeconds(0.1f);
                Assert.IsTrue(body.activeInHierarchy);
            }

            _manager.StopAnimSimulator(false);
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(body.activeInHierarchy);

            _manager.StartAnimSimulator();
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(body.activeInHierarchy);
            Assert.AreEqual(1f, _manager.GetComponentInChildren<FakeAnimator>().AlphaOf(body.transform));
        }

        // 在角色的初始化完成事件里就隐藏：此时动画组件可能还没应用初始状态，随后不能自己冒出来
        [UnityTest]
        public IEnumerator Stop_InActorInitEvent_ActorStaysHidden_ThenShows()
        {
            _loader.CreatePrefab = () =>
            {
                var animator = FakeAnimator.Create();
                animator.StateInitList = new[] { "idle" };
                animator.gameObject.SetActive(false);
                // 角色组件放在父物体上，先于动画组件初始化
                var root = new GameObject("Root");
                Set(root.AddComponent<AnimActor>(), "animator", animator);
                animator.transform.SetParent(root.transform);
                animator.gameObject.SetActive(true);
                return root;
            };
            CreateManager();
            _manager.StartAnimSimulatorWithParam("A");
            _loader.Complete(0);
            var animatorLoaded = _manager.GetComponentInChildren<FakeAnimator>();
            var body = animatorLoaded.Body.gameObject;
            bool isBeforeAnimator = false;
            _manager.GetComponentInChildren<AnimActor>().OnInitComplete += _ =>
            {
                isBeforeAnimator = !animatorLoaded.IsInitComplete;
                _manager.StopAnimSimulator(false);
            };
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(isBeforeAnimator, "用例要测的先后没有搭出来");
            Assert.IsFalse(body.activeInHierarchy);

            _manager.StartAnimSimulator();
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(body.activeInHierarchy);
        }

        // 穿默认皮肤的回调里就隐藏：角色此时初始化到一半，物体被停用；重新开始时要能再出现
        [UnityTest]
        public IEnumerator Stop_WhileActorInitializing_ShowsOnRestart()
        {
            _loader.CreatePrefab = () =>
            {
                var animator = FakeAnimator.Create();
                animator.StateInitList = new[] { "idle" };
                var actor = animator.gameObject.AddComponent<AnimActor>(); // 排在动画组件后面，后初始化
                Set(actor, "animator", animator);
                Set(actor, "animActorSkinGroups", SkinTests.CreateSkinGroups());
                return animator.gameObject;
            };
            CreateManager();
            _manager.StartAnimSimulatorWithParam("A");
            _loader.Complete(0);
            var animatorLoaded = _manager.GetComponentInChildren<FakeAnimator>();
            var body = animatorLoaded.Body.gameObject;
            bool isStopped = false;
            _manager.GetComponentInChildren<AnimActor>().onSkinAddOrRemove += (_, __, ___) =>
            {
                if (isStopped) return;
                isStopped = animatorLoaded.IsInitComplete;
                _manager.StopAnimSimulator(false);
            };
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(isStopped, "用例要测的先后没有搭出来");
            Assert.IsFalse(body.activeInHierarchy);

            _manager.StartAnimSimulator();
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(body.activeInHierarchy);
        }

        // 角色正用着专用模型：隐藏时一个都不剩，恢复时只有专用模型出现
        [UnityTest]
        public IEnumerator Stop_DedicatedRenderer_HidesAll_ThenShowsOnlyIt()
        {
            _loader.CreatePrefab = () =>
            {
                var animator = FakeAnimator.Create(new FAnimStateData { stateName = "ride", renderer = FakeAnimator.NewRenderer("part") });
                animator.StateInitList = new[] { "ride" };
                Set(animator.gameObject.AddComponent<AnimActor>(), "animator", animator);
                return animator.gameObject;
            };
            CreateManager();
            _manager.StartAnimSimulatorWithParam("A");
            _loader.Complete(0);
            yield return new WaitForSeconds(0.2f);
            var actor = _manager.GetComponentInChildren<FakeAnimator>();
            Assert.AreEqual(1f, actor.AlphaOf(actor.Part));

            _manager.StopAnimSimulator(false);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, actor.AlphaOf(actor.Part));
            Assert.AreEqual(0f, actor.AlphaOf(actor.Body));

            _manager.StartAnimSimulator();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1f, actor.AlphaOf(actor.Part));
            Assert.AreEqual(0f, actor.AlphaOf(actor.Body));
        }

        // 加载器当场完成（没装 Addressables 时）：先加载后开始，也照常出现
        [UnityTest]
        public IEnumerator Load_Sync_Shows()
        {
            _loader.IsSync = true;
            CreateManager();
            _manager.StartAnimSimulatorWithParam("A");
            _manager.StartAnimSimulatorWithParam("B");
            yield return null;
            CollectionAssert.AreEqual(new[] { "actor/B.prefab" }, Loaded(true));
        }

        [UnityTest]
        public IEnumerator Stop_RestartWhileFading_KeepsActor()
        {
            CreateManager();
            _manager.StartAnimSimulatorWithParam("A");
            _loader.Complete(0);
            yield return null;
            _manager.StopAnimSimulator();
            yield return null;
            _manager.StartAnimSimulator();
            yield return new WaitForSeconds(FadeTime);
            CollectionAssert.AreEqual(new[] { "actor/A.prefab" }, Loaded(true));
            Assert.IsTrue(_canvas.GetComponent<CanvasGroup>().blocksRaycasts);
        }

        [UnityTest]
        public IEnumerator Stop_Unloads([Values(false, true)] bool withCanvasGroup)
        {
            CreateManager(withCanvasGroup);
            _manager.StartAnimSimulatorWithParam("A|bg");
            _loader.Complete(0);
            _loader.Complete(1);
            yield return null;
            Assert.AreEqual(2, Loaded().Length);

            _manager.StopAnimSimulator();
            yield return new WaitForSeconds(FadeTime);
            CollectionAssert.IsEmpty(Loaded());
            CollectionAssert.AreEqual(new[] { 0, 0 }, _loader.Refs.Values);
            Assert.IsFalse(_canvas.gameObject.activeSelf);
        }

        // 已经结束时再要求卸载。isDuringFade：界面还在淡出，等它淡完再卸载，角色不会突然消失
        [UnityTest]
        public IEnumerator Stop_HiddenThenUnload_Unloads(
            [Values(false, true)] bool isHiddenFirst, [Values(false, true)] bool isDuringFade, [Values(false, true)] bool withCanvasGroup)
        {
            CreateManager(withCanvasGroup);
            _manager.StartAnimSimulatorWithParam("A|bg");
            _loader.Complete(0);
            _loader.Complete(1);
            yield return null;

            _manager.StopAnimSimulator(!isHiddenFirst);
            yield return isDuringFade ? null : new WaitForSeconds(FadeTime);
            _manager.StopAnimSimulator();
            yield return null;
            if (isDuringFade && withCanvasGroup)
            {
                Assert.AreEqual(2, Loaded().Length, "淡出途中");
                yield return new WaitForSeconds(FadeTime);
            }
            CollectionAssert.IsEmpty(Loaded());
            CollectionAssert.AreEqual(new[] { 0, 0 }, _loader.Refs.Values);
        }

        // 画布在管理器外面，淡出途中随场景销毁：淡出的完成回调不会来了，再要求一次照样能卸载
        [UnityTest]
        public IEnumerator Stop_CanvasDestroyedWhileFading_UnloadsOnNextStop()
        {
            CreateManager();
            _canvas.transform.SetParent(null);
            _manager.StartAnimSimulatorWithParam("A");
            _loader.Complete(0);
            yield return null;
            _manager.StopAnimSimulator();
            Object.DestroyImmediate(_canvas.gameObject);
            yield return new WaitForSeconds(FadeTime);

            _manager.StopAnimSimulator();
            yield return null;
            CollectionAssert.IsEmpty(Loaded());
            Assert.AreEqual(0, _loader.Refs["actor/A.prefab"]);
        }

        // “动作做完就结束”：结束时停动作会触发完成回调，回调里又来结束一次
        [UnityTest]
        public IEnumerator Stop_AgainInCompleteCallback_FadesThenUnloads([Values(false, true)] bool clearAllData)
        {
            CreateManager();
            _manager.StartAnimSimulatorWithParam("A");
            _loader.Complete(0);
            var player = CreatePlayer(Action("a"));
            yield return null;
            player.PlayAnimActionByType(EAnimActionSelectType.Order, _ => _manager.StopAnimSimulator());

            _manager.StopAnimSimulator(clearAllData);
            yield return null;
            Assert.AreEqual(1, Loaded().Length, "淡出途中");
            yield return new WaitForSeconds(FadeTime);
            CollectionAssert.IsEmpty(Loaded());
            Assert.AreEqual(0, _loader.Refs["actor/A.prefab"]);
        }

        // 换场景等：角色已出现、还在加载、正隐藏着
        [UnityTest]
        public IEnumerator Destroy_ReleasesHandles([Values("shown", "loading", "hidden")] string when, [Values(false, true)] bool isComponentOnly)
        {
            CreateManager();
            _manager.StartAnimSimulatorWithParam("A|bg");
            if (when != "loading")
            {
                _loader.Complete(0);
                _loader.Complete(1);
            }
            yield return null;
            if (when == "hidden")
            {
                _manager.StopAnimSimulator(false);
                yield return new WaitForSeconds(FadeTime);
            }

            var go = _manager.gameObject;
            Object.Destroy(isComponentOnly ? (Object)_manager : go);
            yield return null;
            CollectionAssert.AreEqual(new[] { 0, 0 }, _loader.Refs.Values);
            if (when == "loading")
            {
                _loader.Complete(0);
                _loader.Complete(1);
            }
            yield return new WaitForSeconds(FadeTime);
            CollectionAssert.AreEqual(new[] { 0, 0 }, _loader.Refs.Values);
            if (!isComponentOnly) yield break;
            CollectionAssert.IsEmpty(go.GetComponentsInChildren<AnimActor>(true));
            Object.Destroy(go);
        }

        #endregion

        // 换装列表跟着当前角色走：换了人指向新角色并选中第一个页签，没有角色或没有皮肤组时清空
        [UnityTest]
        public IEnumerator SkinList_FollowsCurrentActor()
        {
            var listTemplate = NewRect("SkinList", _templates.transform).gameObject.AddComponent<UIAnimActorSkinGroupList>();
            var tab = NewRect("Tab", _templates.transform).gameObject.AddComponent<UIAnimActorSkinGroupTab>();
            Set(tab, "goIsSelected", NewRect("Selected", tab.transform).gameObject);
            Set(listTemplate, "uiAnimActorSkinGroupTabPrefab", tab);
            Set(listTemplate, "uiAnimActorSkinGroupTabRoot", listTemplate.transform);
            _config.uiAnimActorSkinGroupListPrefab = listTemplate;
            bool hasGroups = true;
            _loader.CreatePrefab = () =>
            {
                var go = new GameObject("Prefab");
                var actor = go.AddComponent<AnimActor>();
                if (hasGroups) Set(actor, "animActorSkinGroups", SkinTests.CreateSkinGroups());
                return go;
            };
            CreateManager();
            yield return null;
            var list = _manager.GetComponentInChildren<UIAnimActorSkinGroupList>(true);
            var contents = (List<UIAnimActorSkinBoxContent>)typeof(UIAnimActorSkinGroupList)
                .GetField("_uiAnimActorSkinBoxContentList", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(list);
            // 页签的选中标记，按显示出来的页签排
            bool[] Tabs() => list.GetComponentsInChildren<UIAnimActorSkinGroupTab>()
                .Select(x => x.transform.GetChild(0).gameObject.activeSelf).ToArray();

            void AssertShows(string actorName)
            {
                CollectionAssert.AreEqual(new[] { true, false }, Tabs());
                Assert.AreEqual(2, contents.Count);
                Assert.IsTrue(contents[0].animActor, "列表指着已经销毁的角色");
                Assert.AreEqual(actorName + "(Clone)", contents[0].animActor.name);
            }

            _manager.StartAnimSimulatorWithParam("A");
            _loader.Complete(0);
            yield return null;
            AssertShows("actor/A.prefab");

            _manager.StartAnimSimulatorWithParam("B");
            _loader.Complete(1);
            yield return null;
            AssertShows("actor/B.prefab");

            _manager.StopAnimSimulator();
            yield return new WaitForSeconds(FadeTime);
            CollectionAssert.IsEmpty(contents);

            _manager.StartAnimSimulatorWithParam("A");
            _loader.Complete(2);
            yield return null;
            AssertShows("actor/A.prefab");

            hasGroups = false;
            _manager.StartAnimSimulatorWithParam("C");
            _loader.Complete(3);
            yield return null;
            CollectionAssert.IsEmpty(contents);
            CollectionAssert.IsEmpty(Tabs());
        }

        #region 隐藏期间

        [UnityTest]
        public IEnumerator Click_OnlyWhileStarted()
        {
            CreateManager();
            CreatePlayer(Action("a"));
            yield return null;

            PointAt(Vector3.zero);
            Click();
            CollectionAssert.IsEmpty(_started, "没有开始过");

            _manager.StartAnimSimulator();
            Click();
            Assert.AreEqual(1, _started.Count, "开始后光标不动也能点");
            yield return new WaitForSeconds(0.3f);

            _manager.StopAnimSimulator(false);
            PointAt(Vector3.right * 100f);
            PointAt(Vector3.zero);
            Click();
            Assert.AreEqual(1, _started.Count, "隐藏期间");

            _manager.StartAnimSimulator();
            Click();
            Assert.AreEqual(2, _started.Count, "重新开始后");
        }

        // isReleasedWhileHidden：隐藏期间松手，还是重新开始之后才松手
        [UnityTest]
        public IEnumerator Stop_WhileDragging_StopsAction_NextClickWorks([Values(false, true)] bool isReleasedWhileHidden)
        {
            CreateManager();
            var player = CreatePlayer(Action("drag", EAnimActionOperationType.Drag));
            yield return null;
            _manager.StartAnimSimulator();
            PointAt(Vector3.zero);
            _manager.HandleLeftClick(true);
            PointAt(Vector3.up * 0.1f);
            Assert.IsNotNull(player.AnimActionCurrent);

            _manager.StopAnimSimulator(false);
            Assert.IsNull(player.AnimActionCurrent);
            if (isReleasedWhileHidden) _manager.HandleLeftClick(false);
            yield return null;

            _manager.StartAnimSimulator();
            if (!isReleasedWhileHidden) _manager.HandleLeftClick(false);
            _manager.HandleLeftClick(true);
            Assert.AreEqual(2, _started.Count);
        }

        // 进度条自动播出来的、循环的，都不在“玩家正在操作”的名单里，结束时也要停
        [UnityTest]
        public IEnumerator Stop_StopsLoopAndAutoPlayed()
        {
            CreateManager();
            var loop = Action("loop");
            loop.isLoop = true;
            var player = CreatePlayer(loop);
            yield return null;
            _manager.StartAnimSimulator();
            _manager.PlayAnimActionPlayerByType("fake", EAnimActionSelectType.Order);
            Assert.IsNotNull(player.AnimActionCurrent);

            _manager.StopAnimSimulator(false);
            Assert.IsNull(player.AnimActionCurrent);
        }

        // 例如“做完这个动作就转场”：外部在动作事件里结束模拟器
        [UnityTest]
        public IEnumerator Stop_InsideStartedEvent_NoError([Values(false, true)] bool isRestart)
        {
            CreateManager();
            var player = CreatePlayer(Action("a"));
            yield return null;
            _manager.StartAnimSimulator();
            PointAt(Vector3.zero);
            Action<AnimActionPlayer, AnimAction> onStarted = (_, __) =>
            {
                _manager.StopAnimSimulator(false);
                if (isRestart) _manager.StartAnimSimulator();
            };
            AnimActionPlayer.OnAnimActionStarted += onStarted;
            try { Click(); }
            finally { AnimActionPlayer.OnAnimActionStarted -= onStarted; }
            Assert.IsNull(player.AnimActionCurrent);
            var playing = (List<AnimActionPlayer>)typeof(AnimSimulatorManager)
                .GetField("_animActionPlayerPlayingList", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_manager);
            CollectionAssert.IsEmpty(playing, "已经停掉的不算正在播，否则它的动作列表不再打开");

            _manager.StartAnimSimulator();
            Click();
            Assert.AreEqual(2, _started.Count);
        }

        // 停动作时会触发外部的完成回调：抛异常不影响结束，在回调里重新开始则以它为准
        [UnityTest]
        public IEnumerator Stop_CompleteCallback([Values(false, true)] bool isRestart)
        {
            CreateManager();
            var player = CreatePlayer(Action("a"));
            yield return null;
            _manager.StartAnimSimulator();
            player.PlayAnimActionByType(EAnimActionSelectType.Order, _ =>
            {
                if (!isRestart) throw new Exception("来自回调");
                _manager.StartAnimSimulator();
            });
            if (!isRestart) LogAssert.Expect(LogType.Exception, "Exception: 来自回调");

            _manager.StopAnimSimulator();
            yield return new WaitForSeconds(FadeTime);
            Assert.AreEqual(isRestart, _canvas.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Auto_WhileHidden_WaitsUntilStarted()
        {
            UseAutoBars("exp");
            CreateManager();
            var player = CreatePlayer(Action("busy"), Action("auto"));
            yield return null;
            _manager.StartAnimSimulator();
            player.PlayAnimActionByType(EAnimActionSelectType.Order);
            _manager.ModifyProgressBars("exp", 60f);

            _manager.StopAnimSimulator(false);
            yield return new WaitForSeconds(0.4f);
            CollectionAssert.AreEqual(new[] { "busy" }, _started);
            _manager.TryGetProgressValue("exp", out float value);
            Assert.AreEqual(60f, value);

            _manager.StartAnimSimulator();
            yield return WaitUntil(() => _started.Count > 1);
            _manager.TryGetProgressValue("exp", out value);
            Assert.AreEqual(10f, value);
        }

        // 前一条进度条自动播的动作在「开始」事件里结束了模拟器，同一帧里后面的进度条不能再播
        [UnityTest]
        public IEnumerator Auto_StoppedByFirstBar_SecondBarWaits()
        {
            UseAutoBars("first", "second");
            CreateManager();
            CreatePlayer(Action("auto"));
            yield return null;
            _manager.StartAnimSimulator();
            Action<AnimActionPlayer, AnimAction> onStarted = (_, __) => _manager.StopAnimSimulator(false);
            AnimActionPlayer.OnAnimActionStarted += onStarted;
            try
            {
                _manager.ModifyProgressBars("first", 60f);
                _manager.ModifyProgressBars("second", 60f);
                yield return Frames(3);
            }
            finally { AnimActionPlayer.OnAnimActionStarted -= onStarted; }
            Assert.AreEqual(1, _started.Count);
        }

        // 按住左键时停用管理器：当作松手，重新启用后第一次点击就有效。
        // isPlayerInside：播放器在管理器下面，停用管理器物体时跟着停用
        [UnityTest]
        public IEnumerator Disable_WhilePressed_ReleasesAndNextClickWorks(
            [Values(EAnimActionOperationType.Drag, EAnimActionOperationType.Press)] EAnimActionOperationType type,
            [Values(false, true)] bool isComponentOnly, [Values(false, true)] bool isPlayerInside)
        {
            CreateManager();
            var player = CreatePlayer(Action("a", type));
            if (isPlayerInside) _animator.transform.SetParent(_manager.transform);
            yield return null;
            _manager.StartAnimSimulator();
            PointAt(Vector3.zero);
            _manager.HandleLeftClick(true);
            yield return null;
            Assert.IsNotNull(player.AnimActionCurrent);

            if (isComponentOnly) _manager.enabled = false;
            else _manager.gameObject.SetActive(false);
            yield return WaitUntil(() => player.AnimActionCurrent == null);
            _manager.enabled = true;
            _manager.gameObject.SetActive(true);
            yield return null;

            _manager.HandleLeftClick(true);
            Assert.AreEqual(2, _started.Count);
        }

        // 在「开始」事件里停用管理器，这时动作还没记进「正在播放」：照样当作松手。停用前换播了另一条、停用后抛异常的也一样。
        // restart：不停用，而是结束后马上重新开始，再播一条
        [UnityTest]
        public IEnumerator Disable_InStartedEvent_ReleasesAndNextClickWorks(
            [Values(EAnimActionOperationType.Drag, EAnimActionOperationType.Rotate, EAnimActionOperationType.Press)] EAnimActionOperationType type,
            [Values("plain", "replace", "throw", "restart")] string how)
        {
            UseAutoBars("exp");
            CreateManager();
            var action = Action("a", type);
            action.dampingTime = 0f;
            action.pressModeAnimPressSpeed = 5f;
            var player = CreatePlayer(action);
            yield return Frames(3);
            _manager.StartAnimSimulator();
            PointAt(Vector3.zero);
            int completed = 0;
            player.PlayAnimActionByType(EAnimActionSelectType.Select, _ => completed++);
            Action<AnimActionPlayer, AnimAction> onStarted = (_, __) =>
            {
                if (how == "replace" && _started.Count == 1)
                {
                    player.StopCurrentAnimAction();
                    player.PlayAnimActionByType(EAnimActionSelectType.Order);
                    return;
                }
                if (how == "restart")
                {
                    if (_started.Count > 1) return;
                    _manager.StopAnimSimulator(false);
                    _manager.StartAnimSimulator();
                    player.PlayAnimActionByType(EAnimActionSelectType.Order);
                    return;
                }
                _manager.enabled = false;
                if (how == "throw") throw new InvalidOperationException("host");
            };
            AnimActionPlayer.OnAnimActionStarted += onStarted;
            try
            {
                if (how == "throw") Assert.Throws<InvalidOperationException>(() => _manager.HandleLeftClick(true));
                else _manager.HandleLeftClick(true);
            }
            finally { AnimActionPlayer.OnAnimActionStarted -= onStarted; }
            Assert.AreEqual(how == "restart", _manager.enabled);
            Assert.IsNotNull(player.AnimActionCurrent);
            yield return WaitUntil(() => player.AnimActionCurrent == null);
            Assert.AreEqual(1, completed);

            _manager.enabled = true;
            yield return null;
            _started.Clear();
            _manager.HandleLeftClick(false); // 没停用过的，玩家这时才真的松手
            Click();
            Assert.AreEqual(1, _started.Count, "点击");
            yield return WaitUntil(() => player.AnimActionCurrent == null);
            _manager.ModifyProgressBars("exp", 60f);
            yield return WaitUntil(() => _started.Count == 2);
        }

        // 例如“衣服脱掉就离开”：没有阻尼的拖拽，在「生效」里当场停用管理器
        [UnityTest]
        public IEnumerator Disable_InTakeEffectWhileDragging_NoError()
        {
            CreateManager();
            var action = Action("a", EAnimActionOperationType.Drag);
            action.dampingTime = 0f;
            var player = CreatePlayer(action);
            yield return null;
            _manager.StartAnimSimulator();
            PointAt(Vector3.zero);
            _manager.HandleLeftClick(true);
            Action<AnimActionPlayer, AnimAction> onEffect = (_, __) => _manager.enabled = false;
            AnimActionPlayer.OnAnimActionTakeEffect += onEffect;
            try { PointAt(Vector3.up * 2f); }
            finally { AnimActionPlayer.OnAnimActionTakeEffect -= onEffect; }
            Assert.IsFalse(_manager.enabled);
            yield return WaitUntil(() => player.AnimActionCurrent == null);
        }

        // 配置面板展开时隐藏再开始：面板是收起的，角色照常能点
        [UnityTest]
        public IEnumerator ConfigPanel_ExpandedThenHidden_CollapsedOnRestart()
        {
            var template = NewRect("Panel", _templates.transform).gameObject.AddComponent<UIDisplayConfigPanel>();
            var button = NewRect("Toggle", template.transform).gameObject.AddComponent<UnityEngine.UI.Button>();
            var listGroup = NewRect("List", template.transform).gameObject.AddComponent<CanvasGroup>();
            Set(template, "btnToggle", button);
            Set(template, "listRoot", listGroup.transform);
            Set(template, "listCanvasGroup", listGroup);
            _config.uiDisplayConfigPanelPrefab = template;
            CreateManager();
            CreatePlayer(Action("a"));
            _manager.StartAnimSimulator();
            yield return null;
            var panel = _manager.GetComponentInChildren<UIDisplayConfigPanel>();
            panel.GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.IsTrue(panel.IsExpanded);
            Assert.IsTrue(_manager.IsUiCapturingInput);

            _manager.StopAnimSimulator(false);
            yield return new WaitForSeconds(FadeTime);
            _manager.StartAnimSimulator();
            yield return null;
            Assert.IsFalse(panel.IsExpanded);
            Assert.AreEqual(0f, panel.GetComponentInChildren<CanvasGroup>().alpha);
            Assert.IsFalse(panel.GetComponentInChildren<CanvasGroup>().blocksRaycasts);
            PointAt(Vector3.zero);
            Click();
            Assert.AreEqual(1, _started.Count);
        }

        #endregion

        #region 选择按钮

#if UNITY_EDITOR
        private static readonly Vector3 ButtonPos = Vector3.up * 2f;

        // 搭好带「选择」按钮的场景：进度条 exp 满 100 可点，消耗 100，现有 120。播放器在原点，按钮在它上方 2 个单位
        private IEnumerator CreateSelectScene(EAnimActionPlayerType type, Action<AnimActionPlayer> onCreated, params string[] autoBars)
        {
            UseAnimatedActionList();
            UseAutoBars(autoBars.Prepend("exp").ToArray());
            _config.actionProgressBarConfigs[0].uiGroupName = "main";
            var play = _config.actionProgressBarConfigs[0].actionPlayConfigs[0];
            play.animActionPlayType = EAnimActionPlayType.Manual;
            play.animActionSelectType = EAnimActionSelectType.Select;
            play.progressValueRequired = play.progressValueConsumed = 100f;
            var view = _config.uiProgressBarViewPrefab;
            Set(view, "uiGroups", new[]
                { new UIProgressBarView.FUiGroup { uiGroupName = "main", uiGroupRoot = NewRect("Main", view.transform) } });
            var bar = _config.uiActionProgressBarDefault;
            bar.gameObject.AddComponent<Image>();
            Set(bar, "button", bar.gameObject.AddComponent<Button>());
            // 列表里能点的那一格，在播放器上方 0.3 个单位，盖不到正下方的按钮
            var cell = NewRect("Cell", _config.uiAnimActionListPrefab.transform);
            cell.gameObject.AddComponent<Image>();
            cell.gameObject.AddComponent<Button>();

            CreateManager();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.gameObject.AddComponent<GraphicRaycaster>();
            Set(_manager, "uiAnimActionListRoot", NewRect("ListRoot", _canvas.transform));
            CreateHostUi<Button>().gameObject.SetActive(false); // 只借它的 EventSystem
            _manager.StartAnimSimulator();
            _manager.ModifyProgressBars("exp", 120f);
            var player = CreatePlayer(Action("a"));
            FakeActionPlayer.Set(player, "animActionPlayerType", type);
            yield return Frames(3);
            PlaceSmall(SelectButton, ButtonPos);
            var cellShown = (RectTransform)_manager.GetComponentInChildren<UIAnimActionList>().transform.Find("Cell");
            float pixelsPerUnit = _camera.pixelHeight / (_camera.orthographicSize * 2f);
            cellShown.sizeDelta = Vector2.one * (0.2f * pixelsPerUnit);
            cellShown.anchoredPosition = Vector2.up * (0.3f * pixelsPerUnit);
            yield return Frames(2);
            onCreated(player);
        }

        private Button SelectButton => _manager.GetProgressBar<UIActionProgressBar>("exp").GetComponent<Button>();

        private float Exp
        {
            get
            {
                Assert.IsTrue(_manager.TryGetProgressValue("exp", out float value));
                return value;
            }
        }

        private int PlayedCount => _manager.SaveData().actionProgressBars[0].actionPlayedCounts[0];

        // 正等玩家挑动作时角色隐藏了：列表收起、挑不了；恢复后列表回来，照常挑、照常扣一次
        [UnityTest]
        public IEnumerator Select_ActorFadedOut_WaitsUntilFadedIn([Values(false, true)] bool isOpenedWhileHidden)
        {
            AnimActionPlayer player = null;
            yield return CreateSelectScene(EAnimActionPlayerType.ProgressBar, x => player = x);
            var actor = AddActor();
            if (isOpenedWhileHidden)
            {
                // 按钮点不动；外部直接要求打开的，等恢复后再打开
                actor.FadeOut();
                var pos = player.transform.position;
                PointAndClick(ButtonPos);
                Assert.IsFalse(player.IsSelecting);
                Assert.AreEqual(pos, player.transform.position);
                _manager.MoveAnimActionPlayerToCursor("fake");
                _manager.PlayAnimActionPlayerByType("fake", EAnimActionSelectType.Select, _ => _manager.ModifyProgressBars("exp", -100f));
            }
            else
            {
                PointAndClick(ButtonPos);
                yield return Frames(5);
                Assert.AreEqual("Open", ListState());
                actor.FadeOut();
            }
            yield return Frames(5);
            Assert.AreEqual("Hidden", ListState());
            Click();
            CollectionAssert.IsEmpty(_started);
            Assert.AreEqual(120f, Exp);
            Assert.IsTrue(player.IsSelecting);

            actor.FadeIn();
            yield return Frames(5);
            Assert.AreEqual("Open", ListState());
            Click();
            CollectionAssert.AreEqual(new[] { "a" }, _started);
            Assert.AreEqual(20f, Exp);
        }

        // 移过去点一下：管理器与 EventSystem 各收各的。返回点中的界面元素
        private string PointAndClick(Vector3 worldPos)
        {
            PointAt(worldPos);
            var pointer = new PointerEventData(EventSystem.current) { position = _camera.WorldToScreenPoint(worldPos) };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Click();
            if (hits.Count == 0) return null;
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
            return hits[0].gameObject.name;
        }

        // 点按钮、移到列表上、挑动作：扣一次、记一次。挑完光标不动再点，不再是按钮的那一下
        [UnityTest]
        public IEnumerator Select_Picked_ConsumesOnce([Values(EAnimActionPlayerType.Operate, EAnimActionPlayerType.ProgressBar)] EAnimActionPlayerType type)
        {
            AnimActionPlayer player = null;
            yield return CreateSelectScene(type, x => player = x);

            Assert.AreEqual("exp", PointAndClick(ButtonPos));
            // 同一帧里光标就动了一下，仍在按钮上
            PointAt(ButtonPos + Vector3.right * 0.02f);
            yield return Frames(5);
            Assert.AreEqual("Open", ListState());
            PointAt(ButtonPos + Vector3.up * 0.05f);
            yield return Frames(5);
            Assert.AreEqual("Open", ListState());
            CollectionAssert.IsEmpty(_started);
            Assert.AreEqual(120f, Exp);

            Assert.AreEqual("Cell", PointAndClick(ButtonPos + Vector3.up * 0.3f));
            CollectionAssert.AreEqual(new[] { "a" }, _started);
            Assert.AreEqual(20f, Exp);
            Assert.AreEqual(1, PlayedCount);

            yield return WaitUntil(() => player.AnimActionCurrent == null);
            yield return Frames(3);
            _manager.ModifyProgressBars("exp", 100f);
            Click();
            Assert.AreEqual(type == EAnimActionPlayerType.Operate ? 2 : 1, _started.Count);
            Assert.AreEqual(120f, Exp);
            Assert.AreEqual(1, PlayedCount);
        }

        // 按钮底下就是播放器：点完按钮，光标不动再点一下，就是挑。
        // isEnoughForTwo：按钮也收到了这一下，进度还够，列表会再打开一次，但不多扣；移开就作废
        [UnityTest]
        public IEnumerator Select_PickedInPlace_ConsumesOnce([Values(false, true)] bool isEnoughForTwo)
        {
            yield return CreateSelectScene(EAnimActionPlayerType.ProgressBar, _ => { });
            float extra = isEnoughForTwo ? 120f : 0f;
            _manager.ModifyProgressBars("exp", extra);
            PointAndClick(ButtonPos);
            yield return Frames(3);
            Assert.AreEqual("exp", PointAndClick(ButtonPos));
            PointAt(Vector3.down * 2f);
            yield return WaitUntil(() => _animator.GetComponentInChildren<AnimActionPlayer>().AnimActionCurrent == null);
            PointAt(ButtonPos + Vector3.up * 0.3f);
            yield return Frames(2);
            Click();
            Assert.AreEqual(1, _started.Count);
            Assert.AreEqual(20f + extra, Exp);
            Assert.AreEqual(1, PlayedCount);
        }

        // 没挑就作废：之后再点同一个播放器，只是普通的点击；本来不接受点击的，仍然点不动
        [UnityTest]
        public IEnumerator Select_GivenUp_NextClickIsOrdinary(
            [Values(EAnimActionPlayerType.Operate, EAnimActionPlayerType.ProgressBar)] EAnimActionPlayerType type,
            [Values("away", "otherButton", "close", "hide", "disable", "load")] string how)
        {
            AnimActionPlayer player = null;
            yield return CreateSelectScene(type, x => player = x);
            PointAndClick(ButtonPos);
            yield return Frames(3);
            var pickPos = ButtonPos + Vector3.up * 0.3f;

            switch (how)
            {
                case "away": PointAt(Vector3.down * 2f); break;
                case "otherButton": // 紧挨着的另一个按钮，还在播放器的点击范围里
                    var other = _hostCanvas.GetComponentInChildren<Button>(true);
                    other.gameObject.SetActive(true);
                    PlaceSmall(other, ButtonPos + Vector3.right * 0.3f);
                    yield return Frames(2);
                    Assert.AreEqual("HostUi", PointAndClick(ButtonPos + Vector3.right * 0.3f));
                    CollectionAssert.IsEmpty(_started);
                    break;
                case "close": _manager.OpenCloseAnimActionList(player, false); break;
                case "hide":
                    _manager.StopAnimSimulator(false);
                    yield return new WaitForSeconds(FadeTime);
                    _manager.StartAnimSimulator();
                    break;
                case "disable":
                    player.gameObject.SetActive(false);
                    player.gameObject.SetActive(true);
                    break;
                case "load": _manager.LoadData(_manager.SaveData()); break;
            }
            yield return Frames(3);
            PointAt(pickPos);
            yield return Frames(2);
            Click();

            Assert.AreEqual(type == EAnimActionPlayerType.Operate ? 1 : 0, _started.Count);
            Assert.AreEqual(120f, Exp);
            Assert.AreEqual(0, PlayedCount);
        }

        // 等挑动作时进度降到门槛以下：挑了不播也不扣；补回来后再挑，照常
        [UnityTest]
        public IEnumerator Select_ProgressDropped_PickDoesNothing()
        {
            yield return CreateSelectScene(EAnimActionPlayerType.ProgressBar, _ => { });
            PointAndClick(ButtonPos);
            yield return Frames(3);

            _manager.ModifyProgressBars("exp", -50f);
            PointAndClick(ButtonPos + Vector3.up * 0.3f);
            CollectionAssert.IsEmpty(_started);
            Assert.AreEqual(70f, Exp);
            Assert.AreEqual(0, PlayedCount);

            _manager.ModifyProgressBars("exp", 50f);
            yield return Frames(2);
            Click();
            Assert.AreEqual(1, _started.Count);
            Assert.AreEqual(20f, Exp);
        }

        // 外部用「选择」类型传入的回调与管理器自己的都执行
        [UnityTest]
        public IEnumerator Select_HostCallbacks_EachOnce()
        {
            AnimActionPlayer player = null;
            yield return CreateSelectScene(EAnimActionPlayerType.Operate, x => player = x);
            int started = 0, completed = 0;
            player.PlayAnimActionByType(EAnimActionSelectType.Select, _ => completed++, _ => started++);
            yield return Frames(3);

            PointAndClick(Vector3.zero);
            Assert.AreEqual(1, started);
            Assert.AreEqual(0, completed);
            yield return WaitUntil(() => player.AnimActionCurrent == null);
            yield return Frames(5);
            Assert.AreEqual(1, completed);
            Assert.AreEqual("Open", ListState(), "管理器自己的回调也来过，列表重新展开");

            Click();
            yield return WaitUntil(() => player.AnimActionCurrent == null);
            Assert.AreEqual(2, _started.Count);
            Assert.AreEqual(1, started);
            Assert.AreEqual(1, completed);
        }

        // 等挑动作时，同一个播放器的自动触发先等着；挑的那条照常扣进度，做完再轮到自动的
        [UnityTest]
        public IEnumerator Select_AutoWaitsUntilPicked()
        {
            yield return CreateSelectScene(EAnimActionPlayerType.ProgressBar, _ => { }, "auto");
            PointAndClick(ButtonPos);
            _manager.ModifyProgressBars("auto", 60f);
            yield return new WaitForSeconds(0.3f);
            CollectionAssert.IsEmpty(_started);

            PointAndClick(ButtonPos + Vector3.up * 0.3f);
            Assert.AreEqual(1, _started.Count);
            Assert.AreEqual(20f, Exp);
            yield return WaitUntil(() => _started.Count > 1);
            Assert.IsTrue(_manager.TryGetProgressValue("auto", out float auto));
            Assert.AreEqual(10f, auto);
            Assert.AreEqual(20f, Exp);
        }

        // 等挑动作时，外部让同一个播放器播了别的：按钮的那一下作废，不扣
        [UnityTest]
        public IEnumerator Select_OtherPlayed_GivenUp([Values(EAnimActionPlayerType.Operate, EAnimActionPlayerType.ProgressBar)] EAnimActionPlayerType type)
        {
            AnimActionPlayer player = null;
            yield return CreateSelectScene(type, x => player = x);
            PointAndClick(ButtonPos);
            yield return Frames(3);

            _manager.PlayAnimActionPlayerByType("fake", EAnimActionSelectType.Order);
            Assert.AreEqual(1, _started.Count);
            Assert.AreEqual(120f, Exp);
            yield return WaitUntil(() => player.AnimActionCurrent == null);
            yield return Frames(5);
            PointAt(ButtonPos + Vector3.up * 0.3f);
            yield return Frames(5);
            bool isOperable = type == EAnimActionPlayerType.Operate;
            Assert.AreEqual(isOperable, ListState() == "Open");
            Click();
            Assert.AreEqual(isOperable ? 2 : 1, _started.Count);
            Assert.AreEqual(120f, Exp);
        }

        // 平时不铺开列表的随机播放器：没挑就作废，光标还停在上面，提示圈回到悬停时的样子
        [UnityTest]
        public IEnumerator Select_GivenUpOnRandomPlayer_TipStaysHovered()
        {
            yield return CreateSelectScene(EAnimActionPlayerType.Random, _ => { });
            PointAndClick(ButtonPos);
            yield return Frames(3);
            Assert.AreEqual("Tip", ListState());

            _manager.LoadData(_manager.SaveData());
            yield return Frames(5);
            Assert.AreEqual("Tip", ListState());
        }

        // 完成回调里接着让玩家挑，而动作正是被「隐藏」停掉的：这次等待也作废
        [UnityTest]
        public IEnumerator Select_InCompleteCallbackOfHide_GivenUp()
        {
            AnimActionPlayer player = null;
            yield return CreateSelectScene(EAnimActionPlayerType.Operate, x => player = x);
            PointAt(Vector3.zero);
            int picked = 0;
            player.PlayAnimActionByType(EAnimActionSelectType.Order,
                x => x.PlayAnimActionByType(EAnimActionSelectType.Select, null, _ => picked++));
            Assert.AreEqual(1, _started.Count);

            _manager.StopAnimSimulator(false);
            Assert.IsFalse(player.IsSelecting);
            yield return new WaitForSeconds(FadeTime);
            _manager.StartAnimSimulator();
            yield return Frames(3);
            Click();
            Assert.AreEqual(2, _started.Count);
            Assert.AreEqual(0, picked);
        }

        // 光标不动、播放器随角色动画挪开了一点：原地再点一下照样是挑。
        // isAgain：播放器上一次就留在按钮底下
        [UnityTest]
        public IEnumerator Select_PlayerDrifted_PickedInPlace([Values(false, true)] bool isAgain)
        {
            AnimActionPlayer player = null;
            yield return CreateSelectScene(EAnimActionPlayerType.ProgressBar, x => player = x);
            if (isAgain) _manager.MoveAnimActionPlayerToCursor("fake");
            if (isAgain) player.transform.position = ButtonPos;
            Physics.SyncTransforms();
            PointAndClick(ButtonPos);
            yield return Frames(3);
            CollectionAssert.IsEmpty(_started);

            player.transform.position += Vector3.right * 2f;
            Physics.SyncTransforms();
            Click();
            Assert.AreEqual(1, _started.Count);
            Assert.AreEqual(20f, Exp);
        }

        // 反复用按钮打开列表：播放器的深度不变，始终在光标正下方，光标动一点列表不收起。
        // isCovered：光标底下还有另一个更靠前的播放器
        [UnityTest]
        public IEnumerator Select_ManyTimes_PlayerKeepsDepth([Values(true, false)] bool isOrthographic, [Values(false, true)] bool isCovered)
        {
            AnimActionPlayer player = null;
            yield return CreateSelectScene(EAnimActionPlayerType.ProgressBar, x => player = x);
            // 透视时让 z = 0 处的画面与正交一样大
            _camera.fieldOfView = 2f * Mathf.Rad2Deg * Mathf.Atan(_camera.orthographicSize / 10f);
            _camera.orthographic = isOrthographic;
            player.transform.position = new Vector3(0f, 0f, 1f);
            if (isCovered)
            {
                var other = FakeActionPlayer.Create(_animator, Action("other"));
                other.transform.position = ButtonPos;
                // 建出来都叫 fake：改名后各自重新登记
                other.gameObject.SetActive(false);
                FakeActionPlayer.Set(other, "actionPlayerName", "other");
                other.gameObject.SetActive(true);
                player.gameObject.SetActive(false);
                player.gameObject.SetActive(true);
                // 它的列表别盖住按钮
                _manager.GetComponentsInChildren<UIAnimActionList>().Last().transform.Find("Cell").gameObject.SetActive(false);
            }
            Physics.SyncTransforms();
            yield return Frames(2);

            Vector2 cursor = _camera.WorldToScreenPoint(ButtonPos);
            for (int i = 0; i < 30; i++)
            {
                Assert.AreEqual("exp", PointAndClick(ButtonPos));
                Assert.AreEqual(1f, player.transform.position.z, 0.001f, $"第 {i + 1} 次");
                Assert.LessOrEqual(Vector2.Distance(_camera.WorldToScreenPoint(player.transform.position), cursor), 1f, $"第 {i + 1} 次");
                PointAt(ButtonPos + Vector3.right * 0.05f);
                Assert.IsTrue(player.IsSelecting, $"第 {i + 1} 次");
                PointAt(Vector3.down * 3f);
                Assert.IsFalse(player.IsSelecting);
            }
            CollectionAssert.IsEmpty(_started);
        }

        // 「开始」的回调里又让玩家挑一次：列表留着，再挑的那条照样算数
        [UnityTest]
        public IEnumerator Select_AgainInStartCallback_StillWaits()
        {
            AnimActionPlayer player = null;
            yield return CreateSelectScene(EAnimActionPlayerType.ProgressBar, x => player = x);
            int second = 0;
            player.PlayAnimActionByType(EAnimActionSelectType.Select, null,
                x => x.PlayAnimActionByType(EAnimActionSelectType.Select, null, _ => second++));
            PointAndClick(Vector3.zero);
            yield return WaitUntil(() => player.AnimActionCurrent == null);
            yield return Frames(3);
            Assert.AreEqual("Open", ListState());
            Assert.AreEqual(0, second);

            Click();
            Assert.AreEqual(2, _started.Count);
            Assert.AreEqual(1, second);
        }
#endif

        #endregion

        #region 顶替时结束、拖拽补位

        // 循环动作被顶掉时才来完成回调，回调里结束了模拟器：新动作不起播、不扣进度。自动触发的留到重新开始后
        [UnityTest]
        public IEnumerator Stop_InReplacedCallback_NewOneNotPlayed([Values(false, true)] bool isAuto)
        {
            UseAutoBars("exp");
            CreateManager();
            var loop = Action("loop");
            loop.isLoop = true;
            var player = CreatePlayer(loop, Action("next"));
            FakeActionPlayer.Set(player, "stopAnimActionDelayTime", 60f);
            yield return null;
            _manager.StartAnimSimulator();
            player.PlayAnimActionByType(EAnimActionSelectType.Order, _ => _manager.StopAnimSimulator(false));

            if (isAuto)
            {
                _manager.ModifyProgressBars("exp", 60f);
                yield return WaitUntil(() => !_manager.IsAnimSimulatorStarted);
            }
            else
            {
                player.SetSelectedAnimAction(Action("next"));
                PointAt(Vector3.zero);
                Click();
            }
            Assert.IsFalse(_manager.IsAnimSimulatorStarted);
            yield return Frames(3);
            CollectionAssert.AreEqual(new[] { "loop" }, _started);
            Assert.IsNull(player.AnimActionCurrent);
            _manager.TryGetProgressValue("exp", out float value);
            Assert.AreEqual(isAuto ? 60f : 0f, value);
            if (!isAuto) yield break;

            _manager.StartAnimSimulator();
            yield return WaitUntil(() => _started.Count > 1);
            yield return Frames(5);
            Assert.AreEqual(2, _started.Count);
            _manager.TryGetProgressValue("exp", out value);
            Assert.AreEqual(10f, value);
        }

        // 起播延时、或轨道被别的动画占用期间把光标拖到位就停住：动画拿到轨道后自己走到对应位置
        [UnityTest]
        public IEnumerator Drag_CursorStoppedBeforeTrackOwned_CatchesUp([Values(false, true)] bool isCovered, [Values(0f, 0.06f)] float dampingTime)
        {
            CreateManager();
            var action = Action("drag", EAnimActionOperationType.Drag);
            action.dampingTime = dampingTime;
            if (!isCovered) action.startDelayTime = 1f;
            var player = CreatePlayer(action);
            yield return null;
            _manager.StartAnimSimulator();
            PointAt(Vector3.zero);
            _manager.HandleLeftClick(true);
            yield return Frames(2);
            var other = new AnimData("other", player.AnimTrackDefault, true);
            if (isCovered) _animator.PlayAnim(other);

            PointAt(Vector3.up * 0.8f);
            yield return Frames(3);
            Assert.AreEqual(0f, _animator.GetAnimProgress(player.AnimTrackDefault));
            if (isCovered) _animator.StopAnim(other);
            yield return WaitUntil(() => Mathf.Abs(_animator.GetAnimProgress(player.AnimTrackDefault) - 0.8f) < 0.01f);

            _manager.HandleLeftClick(false);
            yield return WaitUntil(() => player.AnimActionCurrent == null);
        }

        // 轨道被占用期间光标没动过：拿回来后停在原处，进度条不变，不能凭空再引出一次自动触发
        [UnityTest]
        public IEnumerator Drag_CursorNotMovedWhileCovered_NothingChanges()
        {
            UseAutoBars("exp");
            CreateManager();
            var action = Action("drag", EAnimActionOperationType.Drag);
            action.dampingTime = 0f;
            action.progressBarConfigs = new[] { new AnimAction.AnimActionProgressBarConfig { progressName = "exp", progressModifyValue = 10f } };
            var player = CreatePlayer(action);
            yield return null;
            _manager.StartAnimSimulator();
            PointAt(Vector3.zero);
            _manager.HandleLeftClick(true);
            PointAt(Vector3.up * 0.5f);
            yield return Frames(2);
            _manager.TryGetProgressValue("exp", out float before);
            Assert.AreEqual(5f, before, 0.01f);
            int changed = 0;
            Action onChanged = () => changed++;
            AnimSimulatorManager.OnConditionInputsChanged += onChanged;
            try
            {
                var other = new AnimData("other", player.AnimTrackDefault, true);
                _animator.PlayAnim(other);
                yield return Frames(3);
                player.transform.position += Vector3.up * 0.2f; // 部位随骨骼挪了一点
                _animator.StopAnim(other);
                yield return Frames(5);
            }
            finally { AnimSimulatorManager.OnConditionInputsChanged -= onChanged; }
            Assert.AreEqual(0, changed);
            Assert.AreEqual(0.5f, _animator.GetAnimProgress(player.AnimTrackDefault), 0.01f);
        }

        // 「开始」事件的订阅者抛异常：动作已经起播了，松手照样结束它
        [UnityTest]
        public IEnumerator Drag_StartedEventThrows_ReleaseStillEnds()
        {
            CreateManager();
            var player = CreatePlayer(Action("drag", EAnimActionOperationType.Drag));
            yield return null;
            _manager.StartAnimSimulator();
            PointAt(Vector3.zero);
            Action<AnimActionPlayer, AnimAction> onStarted = (_, __) => throw new InvalidOperationException("host");
            AnimActionPlayer.OnAnimActionStarted += onStarted;
            try { Assert.Throws<InvalidOperationException>(() => _manager.HandleLeftClick(true)); }
            finally { AnimActionPlayer.OnAnimActionStarted -= onStarted; }
            Assert.IsNotNull(player.AnimActionCurrent);
            _manager.HandleLeftClick(false);
            yield return WaitUntil(() => player.AnimActionCurrent == null);
        }

        // 「开始」事件的订阅者抛异常、玩家还按着：进度条够了也不顶掉它，进度不扣；松手做完再触发，到那时才扣
        [UnityTest]
        public IEnumerator Driven_StartedEventThrows_AutoWaitsUntilReleased(
            [Values(EAnimActionOperationType.Drag, EAnimActionOperationType.Rotate, EAnimActionOperationType.Press)] EAnimActionOperationType type,
            [Values(false, true)] bool isThrow)
        {
            UseAutoBars("exp");
            CreateManager();
            var held = Action("held", type);
            held.pressModeAnimPressSpeed = 10f;
            var player = CreatePlayer(Action("auto"));
            player.SetSelectedAnimAction(held);
            yield return null;
            _manager.StartAnimSimulator();
            PointAt(Vector3.zero);
            Action<AnimActionPlayer, AnimAction> onStarted = (_, __) => { if (isThrow) throw new InvalidOperationException("host"); };
            AnimActionPlayer.OnAnimActionStarted += onStarted;
            try
            {
                if (isThrow) Assert.Throws<InvalidOperationException>(() => _manager.HandleLeftClick(true));
                else _manager.HandleLeftClick(true);
            }
            finally { AnimActionPlayer.OnAnimActionStarted -= onStarted; }
            yield return new WaitForSeconds(0.3f); // 按压的已经按到底、生效了
            _manager.ModifyProgressBars("exp", 60f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreSame(held, player.AnimActionCurrent, "还按着");
            _manager.TryGetProgressValue("exp", out float value);
            Assert.AreEqual(60f, value);

            _manager.HandleLeftClick(false);
            yield return WaitUntil(() => _started.Count > 1);
            CollectionAssert.AreEqual(new[] { "held", "auto" }, _started);
            _manager.TryGetProgressValue("exp", out value);
            Assert.AreEqual(10f, value);
        }

        // 按下时顶替旧动作，旧动作的完成回调里又按了一次同一个播放器：新动作仍算玩家按着的
        [UnityTest]
        public IEnumerator Drag_PressedAgainInReplacedCallback_StillHeld()
        {
            CreateManager();
            var player = CreatePlayer(Action("loop"));
            var drag = Action("drag", EAnimActionOperationType.Drag);
            player.SetSelectedAnimAction(drag);
            yield return null;
            player.PlayAnimActionByType(EAnimActionSelectType.Order, x => Assert.IsFalse(x.OnLeftClickDown(Vector3.zero)));
            Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
            Assert.AreSame(drag, player.AnimActionCurrent);
            Assert.IsTrue(player.IsBusy);
        }

        // 松手后还没收尾完，又在同一条动作上按下，这时抛异常：这次松手也收得到，完成回调来一次
        [UnityTest]
        public IEnumerator StartedEventThrows_WhilePreviousEnding_ReleaseStillEnds(
            [Values(EAnimActionOperationType.Drag, EAnimActionOperationType.Rotate, EAnimActionOperationType.Press)] EAnimActionOperationType type)
        {
            CreateManager();
            var action = Action("a", type);
            action.dampingTime = 0f;
            action.pressModeAnimPressSpeed = 1f;
            var player = CreatePlayer(action);
            _animator.Duration = 1f;
            FakeActionPlayer.Set(player, "stopAnimActionDelayTime", 0.5f);
            yield return null;
            _manager.StartAnimSimulator();
            PointAt(Vector3.zero);
            _manager.HandleLeftClick(true);
            yield return new WaitForSeconds(0.2f);
            _manager.HandleLeftClick(false);
            yield return new WaitForSeconds(0.1f);
            Assert.AreSame(action, player.AnimActionCurrent, "还在收尾");

            Action<AnimActionPlayer, AnimAction> onStarted = (_, __) => throw new InvalidOperationException("host");
            AnimActionPlayer.OnAnimActionStarted += onStarted;
            try { Assert.Throws<InvalidOperationException>(() => _manager.HandleLeftClick(true)); }
            finally { AnimActionPlayer.OnAnimActionStarted -= onStarted; }
            int completes = 0;
            var field = typeof(AnimActionPlayer).GetField("_onActionCompleteEvent", BindingFlags.Instance | BindingFlags.NonPublic);
            field.SetValue(player, (Action<AnimActionPlayer>)field.GetValue(player) + (_ => completes++));
            yield return new WaitForSeconds(0.2f);
            Assert.AreSame(action, player.AnimActionCurrent, "还按着");
            _manager.HandleLeftClick(false);
            yield return new WaitForSeconds(2f);
            Assert.IsNull(player.AnimActionCurrent);
            Assert.AreEqual(1, completes);

            Click();
            Assert.AreEqual(3, _started.Count, "照常能再播");
        }

        // 同上，抛异常之前还换播了另一条：松手后不留记录，列表照样能展开
        [UnityTest]
        public IEnumerator Drag_StartedEventReplacesAndThrows_NothingLeft()
        {
            CreateManager();
            var player = CreatePlayer(Action("next", EAnimActionOperationType.Drag));
            player.SetSelectedAnimAction(Action("drag", EAnimActionOperationType.Drag));
            yield return null;
            _manager.StartAnimSimulator();
            PointAt(Vector3.zero);
            Action<AnimActionPlayer, AnimAction> onStarted = (p, a) =>
            {
                if (a.animName != "drag") return;
                p.StopCurrentAnimAction();
                p.PlayAnimActionByType(EAnimActionSelectType.Order);
                throw new InvalidOperationException("host");
            };
            AnimActionPlayer.OnAnimActionStarted += onStarted;
            try { Assert.Catch(() => _manager.HandleLeftClick(true)); }
            finally { AnimActionPlayer.OnAnimActionStarted -= onStarted; }
            _manager.HandleLeftClick(false);
            yield return WaitUntil(() => player.AnimActionCurrent == null);
            var playing = (List<AnimActionPlayer>)typeof(AnimSimulatorManager)
                .GetField("_animActionPlayerPlayingList", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_manager);
            CollectionAssert.IsEmpty(playing);
        }

        // 拖过线自动补完，加够了进度又引出自动触发的按压，玩家这时才松手：那条按压不是玩家按的，照样按到底
        [UnityTest]
        public IEnumerator Drag_SettledWhileHeld_ReleaseKeepsAutoPlayed()
        {
            UseAutoBars("exp");
            CreateManager();
            var drag = Action("drag", EAnimActionOperationType.Drag);
            drag.dampingTime = 0f;
            drag.dragSettleThreshold = 0.3f;
            drag.dragSettleSpeed = 10f;
            drag.progressBarConfigs = new[] { new AnimAction.AnimActionProgressBarConfig { progressName = "exp", progressModifyValue = 60f } };
            var press = Action("press", EAnimActionOperationType.Press);
            press.pressModeAnimPressSpeed = 3f;
            var player = CreatePlayer(press);
            player.SetSelectedAnimAction(drag);
            var effects = new List<string>();
            Action<AnimActionPlayer, AnimAction> onEffect = (_, action) => effects.Add(action.animName);
            AnimActionPlayer.OnAnimActionTakeEffect += onEffect;
            try
            {
                yield return null;
                _manager.StartAnimSimulator();
                PointAt(Vector3.zero);
                _manager.HandleLeftClick(true);
                PointAt(Vector3.up * 0.4f);
                yield return WaitUntil(() => _started.Count > 1);
                yield return Frames(2);
                _manager.HandleLeftClick(false);
                yield return new WaitForSeconds(0.6f);
                CollectionAssert.AreEqual(new[] { "drag", "press" }, effects);
            }
            finally { AnimActionPlayer.OnAnimActionTakeEffect -= onEffect; }
        }

        // 松手后、动作还没停的那一会儿里，在别处按住移动：停在松手的位置（阻尼照常走完），不加进度、不生效
        [UnityTest]
        public IEnumerator Driven_ReleasedThenPressElsewhere_Stays(
            [Values(EAnimActionOperationType.Drag, EAnimActionOperationType.Rotate)] EAnimActionOperationType type, [Values(0f, 0.2f)] float dampingTime)
        {
            UseAutoBars("exp"); // 到 60 才触发，这里最多加到 40
            CreateManager();
            var action = Action("driven", type);
            action.dampingTime = dampingTime;
            action.progressBarConfigs = new[] { new AnimAction.AnimActionProgressBarConfig { progressName = "exp", progressModifyValue = 40f } };
            var player = CreatePlayer(action);
            FakeActionPlayer.Set(player, "stopAnimActionDelayTime", 5f);
            int effects = 0;
            Action<AnimActionPlayer, AnimAction> onEffect = (_, __) => effects++;
            AnimActionPlayer.OnAnimActionTakeEffect += onEffect;
            try
            {
                yield return null;
                _manager.StartAnimSimulator();
                PointAt(Vector3.up * 0.3f);
                _manager.HandleLeftClick(true);
                // 拖拽到一半；旋转转四分之一圈
                bool isDrag = type == EAnimActionOperationType.Drag;
                PointAt(isDrag ? Vector3.up * 0.5f : Vector3.right * 0.3f);
                _manager.HandleLeftClick(false);

                PointAt(new Vector3(-3f, 2f, 0f));
                _manager.HandleLeftClick(true);
                PointAt(new Vector3(-3f, 2.1f, 0f));
                yield return new WaitForSeconds(0.4f);
                float expected = isDrag ? 0.5f : 0.25f;
                Assert.AreEqual(expected, _animator.GetAnimProgress(player.AnimTrackDefault), 0.01f);
                _manager.TryGetProgressValue("exp", out float exp);
                Assert.AreEqual(40f * expected, exp, 0.1f);
                Assert.AreEqual(0, effects);
                _manager.HandleLeftClick(false);
            }
            finally { AnimActionPlayer.OnAnimActionTakeEffect -= onEffect; }
        }

        // 松手后、动作还没停的那一会儿里，动画被全清掉、角色隐藏、退场或换掉：动作照样结束，等着的自动触发不被堵住
        [UnityTest]
        public IEnumerator Driven_InterruptedWhileEnding_EndsAndAutoPlays(
            [Values("clear", "hide", "exit", "replace")] string how, [Values("drag", "settle", "rotate", "press")] string kind)
        {
            UseAutoBars("exp");
            CreateManager();
            var action = Action("driven", kind == "rotate" ? EAnimActionOperationType.Rotate :
                kind == "press" ? EAnimActionOperationType.Press : EAnimActionOperationType.Drag);
            action.dampingTime = 0.2f;
            if (kind == "settle") action.dragSettleThreshold = 0.5f;
            var player = CreatePlayer(Action("auto"), action);
            player.SetSelectedAnimAction(action);
            FakeActionPlayer.Set(player, "stopAnimActionDelayTime", 0.4f);
            var actor = AddActor();
            yield return null;
            _manager.StartAnimSimulator();
            PointAt(Vector3.up * 0.3f);
            _manager.HandleLeftClick(true);
            PointAt(kind == "rotate" ? Vector3.right * 0.3f : Vector3.up * 0.6f);
            yield return Frames(2);
            _manager.HandleLeftClick(false);
            PointAt(Vector3.right * 3f);
            CollectionAssert.AreEqual(new[] { "driven" }, _started);
            Assert.IsNotNull(player.AnimActionCurrent, "还在收尾");
            _manager.ModifyProgressBars("exp", 60f);
            yield return Frames(2);

            if (how == "clear") _animator.ClearAllAnim();
            else if (how == "hide") actor.FadeOut();
            else if (how == "exit") _animator.DestroyAnim(out _);
            else
            {
                Object.DestroyImmediate(_animator.gameObject);
                CreatePlayer(Action("auto"));
            }
            if (how == "hide" || how == "exit")
            {
                yield return new WaitForSeconds(2.5f);
                Assert.IsNull(player.AnimActionCurrent, "隐藏期间也照常结束");
                CollectionAssert.AreEqual(new[] { "driven" }, _started);
                if (how == "hide") actor.FadeIn();
                else _animator.AddAnimState("idle");
            }
            yield return WaitUntil(() => _started.Count > 1);
            yield return new WaitForSeconds(0.8f);
            CollectionAssert.AreEqual(new[] { "driven", "auto" }, _started);
            _manager.TryGetProgressValue("exp", out float exp);
            Assert.AreEqual(10f, exp);
            CollectionAssert.IsEmpty((ICollection)typeof(AnimSimulatorManager)
                .GetField("_animActionPlayerPlayingList", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_manager));
        }

        // 松手后马上又按在同一个播放器上：离上次起播不到最小间隔的没有反应，过了的重新起播，都不接着拖原来那次
        [UnityTest]
        public IEnumerator Drag_PressedAgainWhileEnding_NotContinued()
        {
            CreateManager();
            var action = Action("drag", EAnimActionOperationType.Drag);
            action.dampingTime = 0f;
            var player = CreatePlayer(action);
            FakeActionPlayer.Set(player, "playAnimActionIntervalTime", 0.5f);
            FakeActionPlayer.Set(player, "stopAnimActionDelayTime", 5f);
            yield return null;
            _manager.StartAnimSimulator();

            void DragTo(float height)
            {
                PointAt(Vector3.zero);
                _manager.HandleLeftClick(true);
                PointAt(Vector3.up * height);
                _manager.HandleLeftClick(false);
            }

            DragTo(0.5f);
            DragTo(0.9f);
            Assert.AreEqual(1, _started.Count);
            Assert.AreEqual(0.5f, _animator.GetAnimProgress(player.AnimTrackDefault), 0.01f);

            yield return new WaitForSeconds(0.6f);
            DragTo(0.8f);
            Assert.AreEqual(2, _started.Count);
            Assert.AreEqual(0.8f, _animator.GetAnimProgress(player.AnimTrackDefault), 0.01f);
        }

        // 起播前就松手了的不补：没有人在拖
        [UnityTest]
        public IEnumerator Drag_ReleasedBeforeTrackOwned_StaysAtStart()
        {
            CreateManager();
            var action = Action("drag", EAnimActionOperationType.Drag);
            action.startDelayTime = 0.1f;
            var player = CreatePlayer(action);
            FakeActionPlayer.Set(player, "stopAnimActionDelayTime", 5f);
            yield return null;
            _manager.StartAnimSimulator();
            PointAt(Vector3.zero);
            _manager.HandleLeftClick(true);
            PointAt(Vector3.up * 0.8f);
            _manager.HandleLeftClick(false);

            yield return new WaitForSeconds(0.4f);
            Assert.IsNotNull(player.AnimActionCurrent);
            Assert.AreEqual(1, _animator.Calls.Count(x => x.EndsWith(":drag")), "动画已经起播");
            Assert.AreEqual(0f, _animator.GetAnimProgress(player.AnimTrackDefault));
        }

        #endregion

        #region 点击与悬停的时机

#if ATK_INPUT_SYSTEM
        // 用虚拟手柄的按键触发真实的输入动作：按住能一直操作，松手才结束
        [UnityTest]
        public IEnumerator Input_AnyActionType_HoldsUntilReleased(
            [Values] InputActionType inputType,
            [Values(EAnimActionOperationType.Drag, EAnimActionOperationType.Rotate, EAnimActionOperationType.Press)] EAnimActionOperationType type)
        {
            CreateManager();
            var player = CreatePlayer(Action("a", type));
            _manager.StartAnimSimulator();
            var input = new FakeClickInput(inputType);
            _input = input;
            yield return Frames(2);
            PointAt(Vector3.zero);
            input.Press(true);
            Assert.AreEqual(1, _started.Count);
            yield return new WaitForSeconds(0.2f);
            PointAt(new Vector3(0.4f, 0.4f, 0f));
            yield return WaitUntil(() => _animator.GetAnimProgress(player.AnimTrackDefault) > 0.1f);
            yield return new WaitForSeconds(0.2f);
            Assert.IsNotNull(player.AnimActionCurrent, "还按着");

            input.Press(false);
            yield return WaitUntil(() => player.AnimActionCurrent == null);
            PointAt(Vector3.zero);
            input.Press(true);
            Assert.AreEqual(2, _started.Count, "松手后能接着点");
        }

        // 按下触发的外部事件里结束又重新开始：同一次按下不能再播一条
        [UnityTest]
        public IEnumerator Input_RestartedInStartedEvent_PlaysOnce([Values] InputActionType inputType)
        {
            CreateManager();
            CreatePlayer(Action("a"));
            _manager.StartAnimSimulator();
            Action<AnimActionPlayer, AnimAction> onStarted = (_, __) =>
            {
                _manager.StopAnimSimulator(false);
                _manager.StartAnimSimulator();
            };
            var input = new FakeClickInput(inputType);
            _input = input;
            yield return Frames(2);
            PointAt(Vector3.zero);
            AnimActionPlayer.OnAnimActionStarted += onStarted;
            try { input.Press(true); }
            finally { AnimActionPlayer.OnAnimActionStarted -= onStarted; }
            Assert.AreEqual(1, _started.Count);

            input.Press(false);
            input.Press(true);
            Assert.AreEqual(2, _started.Count);
        }

        /// <summary>一个指定类型的左键动作，由虚拟手柄的按键触发。</summary>
        private sealed class FakeClickInput : IDisposable
        {
            private readonly InputSettings.BackgroundBehavior _backgroundBehaviorPrev = InputSystem.settings.backgroundBehavior;
            private readonly InputSettings.EditorInputBehaviorInPlayMode _editorInputPrev = InputSystem.settings.editorInputBehaviorInPlayMode;
            private readonly Gamepad _gamepad;
            private readonly InputActionAsset _actions = ScriptableObject.CreateInstance<InputActionAsset>();

            public FakeClickInput(InputActionType type)
            {
                // 编辑器窗口没有焦点时（例如批处理），要两项都设，输入才会交给游戏
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                _gamepad = InputSystem.AddDevice<Gamepad>();
                _actions.AddActionMap("UI").AddAction("Click", type, _gamepad.buttonSouth.path);
                _actions.Enable();
                ToolkitInputBinder.Actions = _actions;
            }

            public void Press(bool isDown)
            {
                InputSystem.QueueStateEvent(_gamepad, isDown
                    ? new UnityEngine.InputSystem.LowLevel.GamepadState(UnityEngine.InputSystem.LowLevel.GamepadButton.South)
                    : new UnityEngine.InputSystem.LowLevel.GamepadState());
                InputSystem.Update();
            }

            public void Dispose()
            {
                ToolkitInputBinder.Actions = null;
                Object.DestroyImmediate(_actions);
                InputSystem.RemoveDevice(_gamepad);
                InputSystem.settings.backgroundBehavior = _backgroundBehaviorPrev;
                InputSystem.settings.editorInputBehaviorInPlayMode = _editorInputPrev;
            }
        }
#endif

        // 不接受点击的播放器，第一次悬停也点不动；绕过管理器直接按下也一样
        [UnityTest]
        public IEnumerator ProgressBarPlayer_FirstClick_DoesNothing([Values(false, true)] bool isDirect)
        {
            CreateManager();
            var player = CreatePlayer(Action("a"));
            FakeActionPlayer.Set(player, "animActionPlayerType", EAnimActionPlayerType.ProgressBar);
            yield return null;
            _manager.StartAnimSimulator();
            if (isDirect) Assert.IsFalse(player.OnLeftClickDown(Vector3.zero));
            else
            {
                PointAt(Vector3.zero);
                Click();
            }
            CollectionAssert.IsEmpty(_started);
        }

#if UNITY_EDITOR
        // 光标早就停在那里，角色之后才出现：不动光标，列表自己展开，也能直接点。
        // isMoved：跟随骨骼的播放器，实例化的下一帧才被带到别处，碰撞体还没跟上
        [UnityTest]
        public IEnumerator CursorStill_ActorAppears_Reacts(
            [Values("created", "loaded", "loadedWhileHidden", "reenabled")] string how, [Values(false, true)] bool isMoved, [Values(false, true)] bool isClickAtOnce)
        {
            UseAnimatedActionList();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            _manager.StartAnimSimulator();
            var cursorPos = isMoved ? Vector3.right * 3f : Vector3.zero;
            PointAt(cursorPos);
            yield return Frames(3);

            if (how == "created") CreatePlayer(Action("a"));
            else if (how == "reenabled")
            {
                // 光标停在它上面时停用，过一会儿又启用
                CreatePlayer(Action("a")).transform.position = cursorPos;
                Physics.SyncTransforms();
                PointAt(cursorPos);
                yield return Frames(3);
                Assert.AreEqual("Open", ListState());
                _animator.gameObject.SetActive(false);
                yield return Frames(3);
                _animator.GetComponentInChildren<AnimActionPlayer>(true).transform.position = Vector3.zero;
                _animator.gameObject.SetActive(true);
            }
            else
            {
                _loader.CreatePrefab = () =>
                {
                    var prefab = CreatePlayer(Action("a")).GetComponentInParent<FakeAnimator>().gameObject;
                    _animator = null; // 随模板一起销毁
                    return prefab;
                };
                _manager.StartAnimSimulatorWithParam("x");
                if (how == "loadedWhileHidden") _manager.StopAnimSimulator(false);
                _loader.Complete(0);
                if (how == "loadedWhileHidden")
                {
                    yield return new WaitForSeconds(FadeTime);
                    _manager.StartAnimSimulator();
                }
            }
            var player = _animator ? _animator.GetComponentInChildren<AnimActionPlayer>() : _manager.GetComponentInChildren<AnimActionPlayer>();
            player.SetSelectedAnimAction(player.GetAnimActionsMeetConditions()[0]);
            if (isMoved && !isClickAtOnce) player.gameObject.AddComponent<FakeFollower>().Target = cursorPos;
            else player.transform.position = cursorPos;
            if (isClickAtOnce)
            {
                Click();
                Assert.AreEqual(1, _started.Count);
                yield break;
            }
            yield return Frames(5);
            Assert.AreEqual("Open", ListState());
            Click();
            Assert.AreEqual(1, _started.Count);
        }
#endif

        /// <summary>像骨骼跟随组件那样，从 Start 的那一帧起在 LateUpdate 里摆好位置。</summary>
        private sealed class FakeFollower : MonoBehaviour
        {
            public Vector3 Target;
            private bool _isReady;
            private void Start() => _isReady = true;
            private void LateUpdate() { if (_isReady) transform.position = Target; }
        }

        // 正悬停着的播放器随角色动画挪开了一点，光标没动：列表还开着，点下去照样播。
        // isOtherUnder：光标下换成了另一个播放器，播它的
        [UnityTest]
        public IEnumerator CursorStill_HoveredPlayerDrifted_ClickPlays([Values(false, true)] bool isOtherUnder)
        {
            CreateManager();
            var player = CreatePlayer(Action("a"));
            var other = FakeActionPlayer.Create(_animator, Action("b"));
            other.SetSelectedAnimAction(other.GetAnimActionsMeetConditions()[0]);
            other.transform.position = Vector3.left * 2f;
            Physics.SyncTransforms();
            _manager.StartAnimSimulator();
            yield return Frames(3);
            PointAt(Vector3.zero);
            player.transform.position += Vector3.right * 2f;
            if (isOtherUnder) other.transform.position = Vector3.zero;
            Click();
            CollectionAssert.AreEqual(new[] { isOtherUnder ? "b" : "a" }, _started);
        }

        // 还没收到过光标位置（例如用手柄按的进度条按钮）：不能按零值把播放器挪到屏幕角落
        [UnityTest]
        public IEnumerator MoveToCursor_CursorUnknown_StaysInView()
        {
            CreateManager();
            var player = CreatePlayer(Action("a"));
            yield return null;
            _manager.StartAnimSimulator();
            _manager.MoveAnimActionPlayerToCursor("fake");
            Assert.AreEqual(Vector3.zero, player.transform.position);
        }

        #endregion

        #region 界面盖住角色

        // 接入方自己的界面：正中一个 100 像素见方的元素，正好盖住摆在原点的角色。EventSystem 挂在画布上，随它一起销毁
        private T CreateHostUi<T>(bool withEventSystem = true) where T : Component
        {
            _hostCanvas = new GameObject("HostCanvas", typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            _hostCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            if (withEventSystem) _hostCanvas.gameObject.AddComponent<EventSystem>();
            var rect = NewRect("HostUi", _hostCanvas.transform);
            rect.gameObject.AddComponent<Image>();
            var ui = rect.GetComponent<T>();
            return ui ? ui : rect.gameObject.AddComponent<T>();
        }

        // 挪到世界坐标 worldPos 处，边长 0.2 个单位：不管游戏画面多大，都不会盖到原点
        private void PlaceSmall(Component ui, Vector3 worldPos)
        {
            ui.transform.position = _camera.WorldToScreenPoint(worldPos);
            ((RectTransform)ui.transform).sizeDelta = Vector2.one * (0.2f * _camera.pixelHeight / (_camera.orthographicSize * 2f));
        }

        // 一次完整的点击：管理器与 EventSystem 各收各的
        private void ClickBoth()
        {
            var pointer = new PointerEventData(EventSystem.current) { position = _camera.WorldToScreenPoint(Vector3.zero) };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Click();
            if (hits.Count > 0) ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        // isCursorStill：光标已经停在角色上，按钮之后才弹出来；点完按钮收起，光标也没动过
        [UnityTest]
        public IEnumerator HostUi_Button_OnlyButtonReacts([Values(false, true)] bool isCursorStill, [Values(false, true)] bool isOnChild)
        {
            UseAutoBars("bar");
            CreateManager();
            var action = Action("a");
            action.progressBarConfigs = new[] { new AnimAction.AnimActionProgressBarConfig { progressName = "bar", progressModifyValue = 10f } };
            CreatePlayer(action);
            _manager.StartAnimSimulator();
            yield return Frames(2);
            if (isCursorStill) PointAt(Vector3.zero);
            var button = CreateHostUi<Button>();
            if (isOnChild) NewRect("Label", button.transform).gameObject.AddComponent<Image>();
            int clickCount = 0;
            button.onClick.AddListener(() => clickCount++);
            yield return Frames(2);
            if (!isCursorStill) PointAt(Vector3.zero);

            ClickBoth();
            yield return Frames(2);
            Assert.AreEqual(1, clickCount);
            CollectionAssert.IsEmpty(_started);
            Assert.IsTrue(_manager.TryGetProgressValue("bar", out float progress));
            Assert.AreEqual(0f, progress);

            button.gameObject.SetActive(false);
            yield return null;
            Click();
            Assert.AreEqual(1, _started.Count, "按钮收起后，光标不动也能点到角色");
        }

        // 只是挡着的图片不算；场景里没有 EventSystem 时按钮本来就点不了，也不算
        [UnityTest]
        public IEnumerator HostUi_ImageOrNoEventSystem_ActorReacts([Values(false, true)] bool isButton)
        {
            CreateManager();
            CreatePlayer(Action("a"));
            _manager.StartAnimSimulator();
            if (isButton) CreateHostUi<Button>(withEventSystem: false);
            else CreateHostUi<Image>();
            yield return Frames(2);
            PointAt(Vector3.zero);
            Click();
            Assert.AreEqual(1, _started.Count);
        }

        // 按住角色拖到按钮上（按钮下面仍是角色）再松手：拖的过程与收尾都不受影响。
        // isBack：先划回角色上再松手，之后还能接着点
        [UnityTest]
        public IEnumerator HostUi_DragFromActorOntoButton_FollowsAndCompletes([Values(false, true)] bool isBack)
        {
            CreateManager();
            var player = CreatePlayer(Action("drag", EAnimActionOperationType.Drag));
            _manager.StartAnimSimulator();
            PlaceSmall(CreateHostUi<Button>(), Vector3.up * 0.3f);
            yield return Frames(2);
            PointAt(Vector3.zero);
            _manager.HandleLeftClick(true);
            Assert.IsNotNull(player.AnimActionCurrent);

            PointAt(Vector3.up * 0.3f);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0.3f, _animator.GetAnimProgress(player.AnimTrackDefault), 0.01f);
            if (isBack) PointAt(Vector3.up * 0.1f);
            _manager.HandleLeftClick(false);
            yield return WaitUntil(() => player.AnimActionCurrent == null);
            Assert.AreEqual(1, _started.Count);

            Click();
            Assert.AreEqual(isBack ? 2 : 1, _started.Count);
        }

        // 拖拽动作松手后还在收尾时去拖滑条：不能带着它一起动
        [UnityTest]
        public IEnumerator HostUi_DragSliderWhileActionEnding_ActionStays()
        {
            CreateManager();
            var player = CreatePlayer(Action("drag", EAnimActionOperationType.Drag));
            FakeActionPlayer.Set(player, "stopAnimActionDelayTime", 5f);
            _manager.StartAnimSimulator();
            PlaceSmall(CreateHostUi<Slider>(), Vector3.right);
            yield return Frames(2);
            PointAt(Vector3.zero);
            _manager.HandleLeftClick(true);
            PointAt(Vector3.up * 0.3f);
            yield return new WaitForSeconds(0.2f);
            _manager.HandleLeftClick(false);
            float progress = _animator.GetAnimProgress(player.AnimTrackDefault);

            PointAt(Vector3.right);
            _manager.HandleLeftClick(true);
            PointAt(Vector3.right + Vector3.up * 0.8f);
            yield return new WaitForSeconds(0.2f);
            _manager.HandleLeftClick(false);
            Assert.IsNotNull(player.AnimActionCurrent);
            Assert.AreEqual(progress, _animator.GetAnimProgress(player.AnimTrackDefault), 0.001f);
        }

#if UNITY_EDITOR
        // 光标停在按钮上：下面的动作列表不展开；按着按钮划到角色上，松手前也不展开
        [UnityTest]
        public IEnumerator HostUi_HoverButton_ListStaysClosed()
        {
            UseAnimatedActionList();
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            _manager.StartAnimSimulator();
            CreatePlayer(Action("a"));
            var button = CreateHostUi<Button>();
            yield return Frames(5);
            PointAt(Vector3.zero);
            yield return Frames(5);
            Assert.AreEqual("Idle", ListState());

            _manager.HandleLeftClick(true);
            button.gameObject.SetActive(false);
            PointAt(Vector3.up * 0.1f);
            yield return Frames(5);
            Assert.AreEqual("Idle", ListState());
            _manager.HandleLeftClick(false);
            yield return Frames(5);
            Assert.AreEqual("Open", ListState());
            CollectionAssert.IsEmpty(_started);

            button.gameObject.SetActive(true);
            yield return Frames(2);
            PointAt(Vector3.zero);
            yield return Frames(5);
            Assert.AreEqual("Idle", ListState());
        }

        // 动作列表自己盖在角色上：不算界面，悬停与点击照旧
        [UnityTest]
        public IEnumerator HostUi_ActionListOnTop_ActorReacts()
        {
            UseAnimatedActionList();
            var cell = NewRect("Cell", _config.uiAnimActionListPrefab.transform);
            cell.gameObject.AddComponent<Image>();
            cell.gameObject.AddComponent<Button>();
            CreateManager();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.gameObject.AddComponent<GraphicRaycaster>();
            Set(_manager, "uiAnimActionListRoot", NewRect("ListRoot", _canvas.transform));
            CreateHostUi<Button>().gameObject.SetActive(false); // 只借它的 EventSystem
            _manager.StartAnimSimulator();
            CreatePlayer(Action("a"));
            yield return Frames(5);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(
                new PointerEventData(EventSystem.current) { position = _camera.WorldToScreenPoint(Vector3.zero) }, hits);
            Assert.AreEqual("Cell", hits[0].gameObject.name, "列表确实盖在角色上");

            PointAt(Vector3.zero);
            yield return Frames(5);
            Assert.AreEqual("Open", ListState());
            Click();
            Assert.AreEqual(1, _started.Count);
        }
#endif

        #endregion

        // 角色与管理器摆在同一个场景里时，谁先启用不一定。isByHost：外部已经手动登记过
        [UnityTest]
        public IEnumerator Register_PlayerEnabledBeforeManager([Values(false, true)] bool isByHost)
        {
            var template = NewRect("ActionList", _templates.transform);
            _config.uiAnimActionListPrefab = template.gameObject.AddComponent<UIAnimActionList>();
            Set(_config.uiAnimActionListPrefab, "rectTrans", template);
            var player = CreatePlayer(Action("a"));
            CreateManager();
            Set(_manager, "uiAnimActionListRoot", _canvas.transform);
            if (isByHost) _manager.RegisterAnimActionPlayer(player);
            yield return null;
            Assert.AreEqual(1, _manager.GetComponentsInChildren<UIAnimActionList>(true).Length);
            _manager.PlayAnimActionPlayerByType("fake", EAnimActionSelectType.Order);
            Assert.IsNotNull(player.AnimActionCurrent);
        }

        [UnityTest]
        public IEnumerator Unregister_SameName_KeepsTheOther()
        {
            CreateManager();
            var first = CreatePlayer(Action("first"));
            var second = FakeActionPlayer.Create(_animator, Action("second")); // 同名，顶掉 first
            yield return null;

            first.gameObject.SetActive(false);
            _manager.PlayAnimActionPlayerByType("fake", EAnimActionSelectType.Order);
            Assert.IsNotNull(second.AnimActionCurrent);
        }
    }
}
