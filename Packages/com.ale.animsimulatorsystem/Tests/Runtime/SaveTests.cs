using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Ale.Toolkit.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Ale.AnimSimulatorSystem.Tests.ProgressBarTests;
using Object = UnityEngine.Object;

namespace Ale.AnimSimulatorSystem.Tests
{
    /// <summary>整体存档与读档：等级、进度、已播放次数、每个角色的穿着。</summary>
    public class SaveTests
    {
        private IAssetLoader _loaderPrev;
        private ManagerTests.ManualLoader _loader;
        private AnimSimulatorConfig _config;
        private GameObject _templates;
        private AnimSimulatorManager _manager;
        private FakeAnimator _animator;
        private readonly List<string> _logs = new List<string>();
        private readonly List<string> _started = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _logs.Clear();
            _started.Clear();
            Application.logMessageReceived += RecordLog;
            AnimActionPlayer.OnAnimActionStarted += RecordStart;
            _templates = new GameObject("Templates");
            _templates.SetActive(false);
            _loaderPrev = ToolkitAssets.Loader;
            ToolkitAssets.Loader = _loader = new ManagerTests.ManualLoader
            {
                PrefabRoot = _templates.transform, IsSync = true, CreatePrefab = CreateActorPrefab,
                GetPrefabName = Path.GetFileNameWithoutExtension, // 与真实资产一样：文件名就是预制体名
            };
            _config = ScriptableObject.CreateInstance<AnimSimulatorConfig>();
            _config.actorAddressableFolder = "actor/";
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= RecordLog;
            AnimActionPlayer.OnAnimActionStarted -= RecordStart;
            ToolkitAssets.Loader = _loaderPrev;
            DestroyScene();
            Object.DestroyImmediate(_templates);
            Object.DestroyImmediate(_config);
        }

        private void RecordLog(string message, string stackTrace, LogType type)
        {
            if (type != LogType.Log) _logs.Add(message);
        }

        private void RecordStart(AnimActionPlayer player, AnimAction action) => _started.Add(action.animName);

        private void DestroyScene()
        {
            if (_animator) Object.DestroyImmediate(_animator.gameObject);
            if (_manager) Object.DestroyImmediate(_manager.gameObject);
        }

        // 衣服必选、默认绿裙；饰品可不选
        private static GameObject CreateActorPrefab()
        {
            var animator = FakeAnimator.Create();
            var actor = animator.gameObject.AddComponent<AnimActor>();
            Set(actor, "animator", animator);
            Set(actor, "animActorSkinGroups", SkinTests.CreateSkinGroups());
            return animator.gameObject;
        }

        // 相当于重新启动游戏：旧的全部销毁，再建一套
        private void Restart(bool withActionList = false)
        {
            DestroyScene();
            _manager = CreateManager(_config, _templates.transform, withActionList);
            _logs.Clear();
        }

        // 场上那位角色（刚换下的要到帧末才销毁，取最后一个）
        private AnimActor Actor => _manager.GetComponentsInChildren<AnimActor>().Last();
        private string[] Worn => Actor.GetComponent<FakeAnimator>().Worn;

        private void Wear(int groupIndex, string skinName)
        {
            var group = Actor.AnimActorSkinGroups[groupIndex];
            Actor.AddSkin(group, group.animActorSkins.First(x => x.skinName == skinName));
        }

        private float Value(string progressName)
        {
            Assert.IsTrue(_manager.TryGetProgressValue(progressName, out var value));
            return value;
        }

        private int Level(string progressName)
        {
            Assert.IsTrue(_manager.TryGetLevel(progressName, out var level));
            return level;
        }

        private static LevelProgressBarConfig LevelBar(string name, int levelMax = 99)
            => new LevelProgressBarConfig { progressName = name, uiGroupName = "main", levelMax = levelMax };

        // 经 JsonUtility 转成文本再读回，与宿主存进文件一样
        private AnimSimulatorSaveData SaveAsText()
            => JsonUtility.FromJson<AnimSimulatorSaveData>(JsonUtility.ToJson(_manager.SaveData()));

        private static AnimSimulatorSaveData.LevelProgressBarData LevelData(string name, int level, float exp)
            => new AnimSimulatorSaveData.LevelProgressBarData { progressName = name, level = level, exp = exp };

        private static AnimSimulatorSaveData.ActionProgressBarData ActionData(string name, float value, params int[] counts)
            => new AnimSimulatorSaveData.ActionProgressBarData { progressName = name, progressValue = value, actionPlayedCounts = counts.ToList() };

        private static AnimSimulatorSaveData.ActorData ActorData(string name, params (string group, string[] skins)[] groups)
            => new AnimSimulatorSaveData.ActorData
            {
                actorName = name,
                skinGroups = groups.Select(x => new AnimSimulatorSaveData.SkinGroupData { skinGroupName = x.group, skinNames = x.skins.ToList() }).ToList(),
            };

        // 只能自动播一次的进度条，外加一个听它使唤的播放器
        private static ActionProgressBarConfig OnceBar(string name)
        {
            var once = Play(EAnimActionPlayType.Auto);
            once.actionPlayCount = 1;
            return ActionBar(name, once);
        }

        private void CreatePlayer(params AnimAction[] actions)
        {
            _animator = FakeAnimator.Create();
            FakeActionPlayer.Create(_animator, actions);
        }

        #region 存下再读回

        [UnityTest]
        public IEnumerator RoundTrip_ThroughText_RestoresEverything()
        {
            _config.levelProgressBarConfigs = new[] { LevelBar("lv") };
            _config.actionProgressBarConfigs = new[] { OnceBar("exp"), ActionBar("other") };
            Restart(true);
            CreatePlayer(Action("auto"));
            _manager.ModifyProgressBars("lv", 130.25f);
            _manager.ModifyProgressBars("other", 100f / 3f);
            _manager.ModifyProgressBars("exp", 100f);
            yield return WaitUntil(() => _started.Count > 0);
            _manager.ModifyProgressBars("exp", 20.75f);
            _manager.StartAnimSimulatorWithParam("B");
            yield return null;
            Wear(1, "glasses");
            _manager.StartAnimSimulatorWithParam("A");
            yield return null;
            Wear(0, "blue");
            Wear(1, "hat");
            var data = SaveAsText();

            _config.actorAddressableFolder = "moved/"; // 换了文件夹照样认得
            Restart(true);
            CreatePlayer(Action("auto"));
            _manager.LoadData(data);

            Assert.AreEqual(1, Level("lv"));
            Assert.AreEqual(30.25f, Value("lv"));
            Assert.AreEqual(100f / 3f, Value("other"));
            Assert.AreEqual(70.75f, Value("exp"));
            _manager.StartAnimSimulatorWithParam("A");
            CollectionAssert.AreEquivalent(new[] { "blue", "hat" }, Worn);
            yield return Frames(5);
            CollectionAssert.AreEquivalent(new[] { "blue", "hat" }, Worn);
            _manager.StartAnimSimulatorWithParam("B");
            yield return null;
            CollectionAssert.AreEquivalent(new[] { "green", "glasses" }, Worn);
            Assert.AreEqual(1, _started.Count, "只能播一次的，读档后不能再播");
            Assert.AreEqual(1, _manager.SaveData().actionProgressBars[0].actionPlayedCounts[0]);
        }

        #endregion

        #region 读档之后

        [UnityTest]
        public IEnumerator Load_UnlockedAction_InListSameFrame()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp") };
            Restart(true);
            CreatePlayer(Action("free"), LockedAction("locked", "exp", 50f));
            yield return Frames(2);
            var contents = (List<UIAnimActionListBoxContent>)typeof(UIAnimActionList)
                .GetField("_animActionContentList", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(_manager.GetComponentInChildren<UIAnimActionList>());
            Assert.AreEqual(1, contents.Count);

            _manager.LoadData(new AnimSimulatorSaveData { actionProgressBars = { ActionData("exp", 50f) } });

            CollectionAssert.AreEqual(new[] { "free", "locked" }, contents.Select(x => x.AnimAction.animName));
        }

        [UnityTest]
        public IEnumerator Load_EnoughForAuto_Plays()
        {
            _config.actionProgressBarConfigs = new[] { OnceBar("exp") };
            Restart();
            CreatePlayer(Action("auto"));

            _manager.LoadData(new AnimSimulatorSaveData { actionProgressBars = { ActionData("exp", 60f, 0) } });
            yield return WaitUntil(() => _started.Count > 0);
            Assert.AreEqual(10f, Value("exp"));
        }

        // 点了按钮、还没挑动作就读了另一个存档位：随后挑的动作不能扣新存档的进度与次数
        [UnityTest]
        public IEnumerator Load_WhileWaitingForSelect_DoesNotConsume()
        {
            var manual = Play(EAnimActionPlayType.Manual, 100f, 100f);
            manual.animActionSelectType = EAnimActionSelectType.Select;
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", manual) };
            Restart(true);
            CreatePlayer(Action("a"));
            yield return Frames(2);
            _manager.ModifyProgressBars("exp", 120f);
            _manager.GetProgressBar<UIActionProgressBar>("exp").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();

            _manager.LoadData(new AnimSimulatorSaveData { actionProgressBars = { ActionData("exp", 30f, 0) } });
            Assert.IsTrue(_animator.GetComponentInChildren<AnimActionPlayer>().OnLeftClickDown(Vector3.zero));

            CollectionAssert.AreEqual(new[] { "a" }, _started);
            Assert.AreEqual(30f, Value("exp"));
            Assert.AreEqual(0, _manager.SaveData().actionProgressBars[0].actionPlayedCounts[0]);
        }

        // 角色还在加载、或加载完正隐藏着时读档，出现的那一刻就穿好
        [UnityTest]
        public IEnumerator Load_BeforeActorAppears_WearsAtOnce([Values(false, true)] bool isHidden)
        {
            Restart();
            _loader.IsSync = false;
            _manager.StartAnimSimulatorWithParam("A");
            if (isHidden)
            {
                _manager.StopAnimSimulator(false);
                _loader.Complete(0);
            }
            _manager.LoadData(new AnimSimulatorSaveData { actors = { ActorData("A", ("clothes", new[] { "blue" })) } });
            if (isHidden) _manager.StartAnimSimulator();
            else _loader.Complete(0);

            CollectionAssert.AreEqual(new[] { "blue" }, Worn);
            yield return null;
            CollectionAssert.AreEqual(new[] { "blue" }, Worn);
        }

        // 角色刚出来、还没初始化就存的档，里面没有任何皮肤组：读回来是默认穿着，不留着后来换的
        [UnityTest]
        public IEnumerator Load_SavedBeforeActorInit_BackToDefault()
        {
            Restart();
            _manager.StartAnimSimulatorWithParam("A");
            var data = SaveAsText();
            yield return null;
            Wear(0, "blue");
            Wear(1, "hat");

            _manager.LoadData(data);

            CollectionAssert.AreEqual(new[] { "green" }, Worn);
        }

        // 管理器还没初始化：没有进度条可恢复，不能悄悄丢掉，否则下次存档会把玩家的文件覆盖成零
        [Test]
        public void Load_BeforeManagerAwake_Warns()
        {
            var go = new GameObject("NotReady");
            go.SetActive(false);
            try
            {
                go.AddComponent<AnimSimulatorManager>().LoadData(new AnimSimulatorSaveData { levelProgressBars = { LevelData("lv", 1, 1f) } });
                Assert.AreEqual(1, _logs.Count);
            }
            finally { Object.DestroyImmediate(go); }
        }

        // 条件在另一条进度条上：先后顺序不影响，隐藏着的也恢复
        [Test]
        public void Load_BarWithConditions_ValueAndVisibility([Values(5f, 10f)] float gate)
        {
            var bar = ActionBar("exp");
            bar.conditions = Need("gate", 10f);
            _config.actionProgressBarConfigs = new[] { bar, ActionBar("gate") };
            Restart();

            _manager.LoadData(new AnimSimulatorSaveData { actionProgressBars = { ActionData("exp", 33.5f), ActionData("gate", gate) } });

            Assert.AreEqual(33.5f, Value("exp"));
            Assert.AreEqual(gate >= 10f, _manager.GetProgressBar<UIActionProgressBar>("exp").gameObject.activeSelf);
        }

        // 读另一个存档位：在场的当场换装；存档里没有的进度条与角色回到初始，不带着上一个存档位的内容
        [UnityTest]
        public IEnumerator Load_ReplacesWholeState()
        {
            _config.levelProgressBarConfigs = new[] { LevelBar("lv"), LevelBar("lvNew") };
            _config.actionProgressBarConfigs = new[] { ActionBar("exp") };
            Restart();
            _manager.StartAnimSimulatorWithParam("B");
            yield return null;
            Wear(0, "blue");
            _manager.StartAnimSimulatorWithParam("A");
            yield return null;
            Wear(1, "hat");
            foreach (var name in new[] { "lv", "lvNew", "exp" }) _manager.ModifyProgressBars(name, 150f);

            _manager.LoadData(new AnimSimulatorSaveData
            {
                levelProgressBars = { LevelData("lv", 3, 20f) },
                actors = { ActorData("A", ("clothes", new[] { "blue" }), ("accessory", new string[0])) },
            });

            Assert.AreEqual(3, Level("lv"));
            Assert.AreEqual(20f, Value("lv"));
            Assert.AreEqual(0, Level("lvNew"));
            Assert.AreEqual(0f, Value("lvNew"));
            Assert.AreEqual(0f, Value("exp"));
            CollectionAssert.AreEqual(new[] { "blue" }, Worn);

            _manager.LoadData(new AnimSimulatorSaveData { levelProgressBars = { LevelData("lv", 3, 20f) } });
            CollectionAssert.AreEqual(new[] { "green" }, Worn, "在场、但存档里没有的角色");
            _manager.StartAnimSimulatorWithParam("B");
            yield return null;
            CollectionAssert.AreEqual(new[] { "green" }, Worn, "不在场、存档里也没有的角色");
        }

        #endregion

        #region 对不上的存档

        [UnityTest]
        public IEnumerator Load_DeletedBarsAndSkins_AreSkipped()
        {
            _config.levelProgressBarConfigs = new[] { LevelBar("lv") };
            _config.actionProgressBarConfigs = new[] { OnceBar("exp") };
            Restart();

            _manager.LoadData(new AnimSimulatorSaveData
            {
                levelProgressBars = { LevelData("gone", 5, 1f), LevelData("exp", 7, 7f), LevelData("lv", 2, 3.5f) },
                actionProgressBars = { ActionData("gone", 9f, 1, 2), ActionData("exp", 40f, 1, 5, 6) },
                actors = { ActorData("gone"), ActorData("A", ("gone", new[] { "x" }), ("clothes", new[] { "gone", "blue" }), ("accessory", new[] { "gone" })) },
            });
            _manager.StartAnimSimulatorWithParam("A");
            yield return null;

            Assert.AreEqual(2, Level("lv"));
            Assert.AreEqual(3.5f, Value("lv"));
            Assert.AreEqual(40f, Value("exp"));
            CollectionAssert.AreEqual(new[] { "blue" }, Worn);
            CollectionAssert.IsEmpty(_logs);
        }

        // 每级 100 经验，5 级封顶
        [TestCase(9, 30f, 5, 30f)]
        [TestCase(9, 999f, 5, 100f)]
        [TestCase(2, 250.5f, 4, 50.5f)]
        [TestCase(2, 9999f, 5, 100f)]
        [TestCase(-3, -5f, 0, 0f)]
        public void Load_LevelOutOfRange_FitsConfig_WithoutEvent(int level, float exp, int levelExpected, float expExpected)
        {
            _config.levelProgressBarConfigs = new[] { LevelBar("lv", 5) };
            Restart();
            int events = 0;
            _manager.GetProgressBar<UILevelProgressBar>("lv").OnLevelNumberChanged += (_, __) => events++;

            _manager.LoadData(new AnimSimulatorSaveData { levelProgressBars = { LevelData("lv", level, exp) } });

            Assert.AreEqual(levelExpected, Level("lv"));
            Assert.AreEqual(expExpected, Value("lv"));
            Assert.AreEqual(0, events, "读档不触发等级变更");
            CollectionAssert.IsEmpty(_logs);
            if (levelExpected == 5) return;
            _manager.ModifyProgressBars("lv", 100f);
            Assert.AreEqual(levelExpected + 1, Level("lv"));
            Assert.AreEqual(1, events, "之后照常触发");
        }

        [TestCase(999f, 300f)]
        [TestCase(-5f, 0f)]
        public void Load_ActionProgressOutOfRange_FitsConfig(float value, float expected)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp") };
            Restart();
            _manager.LoadData(new AnimSimulatorSaveData { actionProgressBars = { ActionData("exp", value) } });
            Assert.AreEqual(expected, Value("exp"));
        }

        // 存档文件被改坏、混进了不是数的值：按 0 算，之后照常能加
        [Test]
        public void Load_NotANumber_TreatedAsZero([Values(float.NaN, float.PositiveInfinity)] float broken)
        {
            var unlimited = ActionBar("unlimited");
            unlimited.progressValueLimit = 0f;
            _config.levelProgressBarConfigs = new[] { LevelBar("lv") };
            _config.actionProgressBarConfigs = new[] { ActionBar("exp"), unlimited };
            Restart();

            _manager.LoadData(new AnimSimulatorSaveData
            {
                levelProgressBars = { LevelData("lv", 2, broken) },
                actionProgressBars = { ActionData("exp", broken), ActionData("unlimited", broken) },
            });
            foreach (var name in new[] { "lv", "exp", "unlimited" }) _manager.ModifyProgressBars(name, 5f);

            Assert.AreEqual(2, Level("lv"));
            CollectionAssert.AreEqual(new[] { 5f, 5f, 5f }, new[] { Value("lv"), Value("exp"), Value("unlimited") });
        }

        [UnityTest]
        public IEnumerator Load_Empty_WarnsOnce_KeepsState([Values(false, true)] bool isNull)
        {
            _config.levelProgressBarConfigs = new[] { LevelBar("lv") };
            _config.actionProgressBarConfigs = new[] { ActionBar("exp") };
            Restart();
            _manager.StartAnimSimulatorWithParam("A");
            yield return null;
            Wear(0, "blue");
            _manager.ModifyProgressBars("lv", 130f);
            _manager.ModifyProgressBars("exp", 40f);

            _manager.LoadData(isNull ? null : new AnimSimulatorSaveData());

            Assert.AreEqual(1, _logs.Count);
            Assert.AreEqual(1, Level("lv"));
            Assert.AreEqual(30f, Value("lv"));
            Assert.AreEqual(40f, Value("exp"));
            CollectionAssert.AreEqual(new[] { "blue" }, Worn);
        }

        // 别的序列化库会给出 null：列表、元素、名称都可能
        [Test]
        public void Load_NullParts_AreSkipped()
        {
            _config.levelProgressBarConfigs = new[] { LevelBar("lv") };
            _config.actionProgressBarConfigs = new[] { OnceBar("exp") };
            Restart();
            _manager.LoadData(new AnimSimulatorSaveData
            {
                levelProgressBars = null,
                actionProgressBars = { null, new AnimSimulatorSaveData.ActionProgressBarData { progressName = "exp", progressValue = 5f, actionPlayedCounts = null } },
                actors = { null, ActorData(null), new AnimSimulatorSaveData.ActorData { actorName = "x", skinGroups = null }, ActorData("A", ("clothes", new[] { "blue" })) },
            });
            _manager.StartAnimSimulatorWithParam("A");
            Assert.AreEqual(5f, Value("exp"));
            CollectionAssert.AreEqual(new[] { "blue" }, Worn);
        }

        [Test]
        public void Load_NegativePlayedCount_TreatedAsZero()
        {
            _config.actionProgressBarConfigs = new[] { OnceBar("exp") };
            Restart();
            _manager.LoadData(new AnimSimulatorSaveData { actionProgressBars = { ActionData("exp", 60f, -5) } });
            Assert.AreEqual(0, _manager.SaveData().actionProgressBars[0].actionPlayedCounts[0]);
        }

        #endregion

        #region 切换角色

        // 读档后紧接着换角色：自动触发要等新角色，不能落到正要销毁的旧角色上，白扣进度与次数
        [UnityTest]
        public IEnumerator Load_ThenSwitchActor_AutoWaitsForNewActor()
        {
            _config.actionProgressBarConfigs = new[] { OnceBar("exp") };
            _loader.CreatePrefab = () =>
            {
                var go = CreateActorPrefab();
                FakeActionPlayer.Create(go.GetComponent<FakeAnimator>(), Action("auto"));
                return go;
            };
            Restart();
            _manager.StartAnimSimulatorWithParam("A");
            yield return Frames(3);
            _loader.IsSync = false;

            _manager.LoadData(new AnimSimulatorSaveData { actionProgressBars = { ActionData("exp", 60f, 0) } });
            _manager.StartAnimSimulatorWithParam("B");
            typeof(AnimSimulatorManager).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_manager, null); // 宿主在 Start 或输入回调里换角色时，管理器这一帧的 Update 还在后面
            yield return Frames(3);
            CollectionAssert.IsEmpty(_started);
            Assert.AreEqual(60f, Value("exp"));

            _loader.Complete(_loader.Requests.Count - 1);
            yield return WaitUntil(() => _started.Count > 0);
            Assert.AreEqual(10f, Value("exp"));
        }

        // 循环动作被自动触发顶掉、它的完成回调里换了角色：不能在正要销毁的旧角色上起播，白扣进度
        [UnityTest]
        public IEnumerator SwitchActor_InReplacedCallback_AutoWaitsForNewActor()
        {
            _config.actionProgressBarConfigs = new[] { OnceBar("exp") };
            _loader.CreatePrefab = () =>
            {
                var go = CreateActorPrefab();
                var loop = Action("loop");
                loop.isLoop = true;
                FakeActionPlayer.Create(go.GetComponent<FakeAnimator>(), loop);
                return go;
            };
            Restart();
            _manager.StartAnimSimulatorWithParam("A");
            yield return Frames(3);
            _loader.IsSync = false;

            _manager.GetComponentInChildren<AnimActionPlayer>()
                .PlayAnimActionByType(EAnimActionSelectType.Order, _ => _manager.StartAnimSimulatorWithParam("B"));
            _manager.ModifyProgressBars("exp", 60f);
            yield return WaitUntil(() => _loader.Requests.Count > 1);
            yield return Frames(3);
            CollectionAssert.AreEqual(new[] { "loop" }, _started);
            Assert.AreEqual(60f, Value("exp"));

            _loader.Complete(_loader.Requests.Count - 1);
            yield return WaitUntil(() => _started.Count > 1);
            Assert.AreEqual(10f, Value("exp"));
        }

        [UnityTest]
        public IEnumerator SwitchActor_AndBack_KeepsClothes()
        {
            Restart();
            _manager.StartAnimSimulatorWithParam("A");
            yield return null;
            Wear(0, "blue");
            Wear(1, "hat");

            _manager.StartAnimSimulatorWithParam("B");
            yield return null;
            CollectionAssert.AreEqual(new[] { "green" }, Worn, "B 不受影响");

            _manager.StartAnimSimulatorWithParam("A");
            CollectionAssert.AreEquivalent(new[] { "blue", "hat" }, Worn, "出现的那一刻");
            yield return null;
            CollectionAssert.AreEquivalent(new[] { "blue", "hat" }, Worn, "初始化之后");
        }

        #endregion

        #region 在回调里存档

        // 换装就自动存档的：读档自己也会换装，途中存的那几次不能反过来盖掉正在读的内容
        [UnityTest]
        public IEnumerator SaveOnSkinChanged_WhileLoading_WearsLoaded()
        {
            Restart();
            _manager.StartAnimSimulatorWithParam("A");
            yield return null;
            Wear(1, "hat");
            AnimSimulatorSaveData saved = null;
            Actor.onSkinAddOrRemove += (_, __, ___) => saved = _manager.SaveData();

            _manager.LoadData(new AnimSimulatorSaveData { actors = { ActorData("A", ("clothes", new[] { "blue" }), ("accessory", new[] { "glasses" })) } });

            CollectionAssert.AreEquivalent(new[] { "blue", "glasses" }, Worn);
            CollectionAssert.AreEqual(new[] { "glasses" }, saved.actors[0].skinGroups.Find(x => x.skinGroupName == "accessory").skinNames);
        }

        // 扣进度的通知里换播另一条：进度与次数只算一次
        [UnityTest]
        public IEnumerator ReplacedWhenConsumed_CountsOnce()
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp", Play(EAnimActionPlayType.Auto)) };
            Restart();
            CreatePlayer(Action("auto"));
            var player = _animator.GetComponentInChildren<AnimActionPlayer>();
            bool isReplaced = false;
            void Replace()
            {
                if (isReplaced || Value("exp") >= 60f) return;
                isReplaced = true;
                player.StopCurrentAnimAction();
                player.PlayAnimActionByType(EAnimActionSelectType.Order);
            }
            _manager.ModifyProgressBars("exp", 105f);
            AnimSimulatorManager.OnConditionInputsChanged += Replace;
            try
            {
                yield return WaitUntil(() => isReplaced);
                Assert.AreEqual(55f, Value("exp"));
                Assert.AreEqual(1, _manager.SaveData().actionProgressBars[0].actionPlayedCounts[0]);
            }
            finally { AnimSimulatorManager.OnConditionInputsChanged -= Replace; }
        }

        // 升级时自动存档：等级和经验要对得上，否则读回来会多升一级
        [Test]
        public void LevelChangedEvent_SeesSettledExp()
        {
            _config.levelProgressBarConfigs = new[] { LevelBar("lv") };
            Restart();
            var seen = new List<(int, float)>();
            _manager.GetProgressBar<UILevelProgressBar>("lv").OnLevelNumberChanged +=
                (bar, level) => seen.Add((level, bar.ProgressValueCurrent));

            _manager.ModifyProgressBars("lv", 130.5f);

            CollectionAssert.AreEqual(new[] { (1, 30.5f) }, seen);
        }

        // 在升级事件里再送经验：送的那份不能丢
        [Test]
        public void LevelChangedEvent_AddsExp_IsKept()
        {
            _config.levelProgressBarConfigs = new[] { LevelBar("lv") };
            Restart();
            var bar = _manager.GetProgressBar<UILevelProgressBar>("lv");
            bar.OnLevelNumberChanged += (_, level) => { if (level < 3) bar.ModifyProgressValue(90f); };

            _manager.ModifyProgressBars("lv", 120f);

            Assert.AreEqual(3, Level("lv"));
            Assert.AreEqual(0f, Value("lv"));
        }

        // 自动触发的动作让等级条升级，宿主在升级时存档：触发的代价也得记进去，否则读档可以反复拿经验
        [UnityTest]
        public IEnumerator SaveOnLevelUp_IncludesCostOfTheAction()
        {
            _config.levelProgressBarConfigs = new[] { LevelBar("lv") };
            _config.actionProgressBarConfigs = new[] { OnceBar("exp") };
            Restart();
            var action = Action("auto");
            action.progressBarConfigs = new[]
                { new AnimAction.AnimActionProgressBarConfig { progressName = "lv", progressModifyValue = 100f } };
            CreatePlayer(action);
            AnimSimulatorSaveData data = null;
            _manager.GetProgressBar<UILevelProgressBar>("lv").OnLevelNumberChanged += (_, __) => data = _manager.SaveData();

            _manager.ModifyProgressBars("exp", 60f);
            yield return WaitUntil(() => data != null);

            Assert.AreEqual(1, data.levelProgressBars[0].level);
            Assert.AreEqual(10f, data.actionProgressBars[0].progressValue);
            Assert.AreEqual(1, data.actionProgressBars[0].actionPlayedCounts[0]);
        }

        // 扣进度的通知里把动作停掉：收益照样给，不能给到别的动作或丢掉
        [UnityTest]
        public IEnumerator StoppedWhenConsumed_StillGains()
        {
            _config.levelProgressBarConfigs = new[] { LevelBar("lv") };
            _config.actionProgressBarConfigs = new[] { OnceBar("exp") };
            Restart();
            var action = Action("auto");
            action.progressBarConfigs = new[]
                { new AnimAction.AnimActionProgressBarConfig { progressName = "lv", progressModifyValue = 20f } };
            CreatePlayer(action);
            var player = _animator.GetComponentInChildren<AnimActionPlayer>();
            void Stop() { if (Value("exp") < 60f) player.gameObject.SetActive(false); }
            _manager.ModifyProgressBars("exp", 60f);
            AnimSimulatorManager.OnConditionInputsChanged += Stop;
            try { yield return WaitUntil(() => Value("exp") < 60f); }
            finally { AnimSimulatorManager.OnConditionInputsChanged -= Stop; }

            Assert.AreEqual(20f, Value("lv"));
        }

        // 消耗进度时会通知条件变化，外部可能就在那时存档：进度扣了、次数也得记上
        [UnityTest]
        public IEnumerator SaveWhenConsumed_CountsThePlay()
        {
            _config.actionProgressBarConfigs = new[] { OnceBar("exp") };
            Restart();
            CreatePlayer(Action("auto"));
            var seen = new List<(float, int)>();
            void Save()
            {
                var bar = _manager.SaveData().actionProgressBars[0];
                seen.Add((bar.progressValue, bar.actionPlayedCounts[0]));
            }
            AnimSimulatorManager.OnConditionInputsChanged += Save;
            try
            {
                _manager.ModifyProgressBars("exp", 60f);
                yield return WaitUntil(() => _started.Count > 0);
                yield return null;
            }
            finally { AnimSimulatorManager.OnConditionInputsChanged -= Save; }

            CollectionAssert.AreEqual(new[] { (60f, 0), (10f, 1) }, seen);
        }

        #endregion

        #region 在回调里读档

        private static AnimAction.AnimActionProgressBarConfig Gain(string progressName, float value)
            => new AnimAction.AnimActionProgressBarConfig { progressName = progressName, progressModifyValue = value };

        // 升级时读档：同一个动作还没加上的那几条，不能加到读进来的存档上
        [UnityTest]
        public IEnumerator LoadOnLevelUp_RestOfGainsDropped()
        {
            _config.levelProgressBarConfigs = new[] { LevelBar("lv") };
            _config.actionProgressBarConfigs = new[] { ActionBar("exp") };
            Restart();
            var action = Action("a");
            action.progressBarConfigs = new[] { Gain("lv", 100f), Gain("exp", 20f) };
            CreatePlayer(action);
            yield return null;
            _manager.GetProgressBar<UILevelProgressBar>("lv").OnLevelNumberChanged += (_, __) =>
                _manager.LoadData(new AnimSimulatorSaveData { levelProgressBars = { LevelData("lv", 3, 7f) }, actionProgressBars = { ActionData("exp", 5f) } });

            _manager.PlayAnimActionPlayerByType("fake", EAnimActionSelectType.Order);

            CollectionAssert.AreEqual(new[] { "a" }, _started);
            Assert.AreEqual(3, Level("lv"));
            Assert.AreEqual(7f, Value("lv"));
            Assert.AreEqual(5f, Value("exp"));
        }

        // 扣进度的通知里读档：代价没算进新存档，收益也不能算
        [UnityTest]
        public IEnumerator LoadWhenConsumed_GainsDropped()
        {
            _config.levelProgressBarConfigs = new[] { LevelBar("lv") };
            _config.actionProgressBarConfigs = new[] { OnceBar("exp") };
            Restart();
            var action = Action("auto");
            action.progressBarConfigs = new[] { Gain("lv", 20f) };
            CreatePlayer(action);
            bool isLoaded = false;
            void Load()
            {
                if (isLoaded || Value("exp") >= 60f) return;
                isLoaded = true;
                _manager.LoadData(new AnimSimulatorSaveData { levelProgressBars = { LevelData("lv", 0, 7f) } });
            }
            _manager.ModifyProgressBars("exp", 60f);
            AnimSimulatorManager.OnConditionInputsChanged += Load;
            try { yield return WaitUntil(() => isLoaded); }
            finally { AnimSimulatorManager.OnConditionInputsChanged -= Load; }

            yield return null;
            Assert.AreEqual(7f, Value("lv"));
        }

        // 自动触发的动作顶掉旧动作，旧动作的完成回调里读了档：代价没算进新存档，收益也不能算
        [UnityTest]
        public IEnumerator LoadInReplacedActionCallback_GainsDropped()
        {
            _config.levelProgressBarConfigs = new[] { LevelBar("lv") };
            _config.actionProgressBarConfigs = new[] { OnceBar("exp") };
            Restart();
            var loop = Action("loop");
            loop.isLoop = true;
            var auto = Action("auto");
            auto.progressBarConfigs = new[] { Gain("lv", 20f) };
            CreatePlayer(loop, auto);
            var player = _animator.GetComponentInChildren<AnimActionPlayer>();
            FakeActionPlayer.Set(player, "stopAnimActionDelayTime", 60f); // 循环动作一直没回调过，被顶掉时才来
            yield return null;
            bool isLoaded = false;
            player.PlayAnimActionByType(EAnimActionSelectType.Order, _ =>
            {
                isLoaded = true;
                _manager.LoadData(new AnimSimulatorSaveData { levelProgressBars = { LevelData("lv", 0, 7f) } });
            });
            _manager.ModifyProgressBars("exp", 60f);
            yield return WaitUntil(() => isLoaded);
            yield return null;

            Assert.AreEqual(7f, Value("lv"));
            Assert.AreEqual(0f, Value("exp"));
        }

        // 拖到、按到一半或到头时读档：这个动作之后的进度都不再加，下一个动作照常加
        [UnityTest]
        public IEnumerator LoadWhileDriven_NothingMoreAdded(
            [Values(EAnimActionOperationType.Drag, EAnimActionOperationType.Press)] EAnimActionOperationType type,
            [Values(0f, 0.05f)] float dampingTime, [Values(false, true)] bool isInEffect)
        {
            _config.actionProgressBarConfigs = new[] { ActionBar("exp") };
            Restart();
            var action = Action("a", type);
            action.dampingTime = dampingTime;
            action.pressModeAnimPressSpeed = 10f;
            action.progressBarConfigs = new[] { Gain("exp", 10f) };
            CreatePlayer(action);
            _animator.Duration = 60f;
            var player = _animator.GetComponentInChildren<AnimActionPlayer>();
            player.SetSelectedAnimAction(action);
            yield return null;
            int effects = 0;
            void Load() => _manager.LoadData(new AnimSimulatorSaveData { actionProgressBars = { ActionData("exp", 5f) } });
            void OnEffect(AnimActionPlayer _, AnimAction __)
            {
                effects++;
                if (isInEffect && effects == 1) Load();
            }
            AnimActionPlayer.OnAnimActionTakeEffect += OnEffect;
            try
            {
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
                if (!isInEffect)
                {
                    if (type == EAnimActionOperationType.Drag) player.OnDragMoveWS(Vector3.up * 0.5f, Vector3.zero);
                    yield return WaitUntil(() => Value("exp") > 0f);
                    Load();
                }
                if (type == EAnimActionOperationType.Drag) player.OnDragMoveWS(Vector3.up, Vector3.zero);
                yield return WaitUntil(() => effects > 0);
                yield return Frames(3);
                Assert.AreEqual(5f, Value("exp"));

                player.StopCurrentAnimAction();
                var next = Action("next");
                next.progressBarConfigs = action.progressBarConfigs;
                player.SetSelectedAnimAction(next);
                Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
                Assert.AreEqual(15f, Value("exp"));
            }
            finally { AnimActionPlayer.OnAnimActionTakeEffect -= OnEffect; }
        }

        #endregion
    }
}
