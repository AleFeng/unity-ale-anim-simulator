using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Ale.AnimSimulatorSystem.Tests.ProgressBarTests;

namespace Ale.AnimSimulatorSystem.Tests
{
    /// <summary>换装的存档与读档。</summary>
    public class SkinTests
    {
        private FakeAnimator _animator;
        private AnimActor _actor;
        private AnimActorSkinGroup _clothes, _accessory;
        private readonly List<string> _events = new List<string>();

        [TearDown]
        public void TearDown()
        {
            if (_animator) Object.DestroyImmediate(_animator.gameObject);
        }

        // 衣服：必选，单选，默认绿裙。饰品：可不选，不限数量
        internal static AnimActorSkinGroup[] CreateSkinGroups() => new[]
        {
            Group("clothes", 1, true, "green", "blue"),
            Group("accessory", 0, false, "hat", "glasses"),
        };

        private static AnimActorSkinGroup Group(string name, int countMax, bool isMust, params string[] skins)
            => new AnimActorSkinGroup
            {
                skinGroupName = name, skinSelectCountMax = countMax, isMustSelectSkin = isMust,
                animActorSkins = skins.Select(x => new AnimActorSkin { skinName = x }).ToArray(),
            };

        // 建出来时还没跑 Start，默认皮肤要等一帧
        private void CreateActor(AnimActorSkinGroup[] groups)
        {
            _events.Clear();
            _animator = FakeAnimator.Create();
            _actor = _animator.gameObject.AddComponent<AnimActor>();
            Set(_actor, "animator", _animator);
            Set(_actor, "animActorSkinGroups", groups);
            _clothes = groups?[0];
            _accessory = groups?[1];
            _actor.onSkinAddOrRemove = (_, skin, isAdd) => _events.Add((isAdd ? "+" : "-") + skin.skinName);
        }

        private void Add(AnimActorSkinGroup group, string skinName)
            => _actor.AddSkin(group, group.animActorSkins.First(x => x.skinName == skinName));

        private string[] Selected(AnimActorSkinGroup group)
            => group.animActorSkins.Where(x => _actor.CheckIsSelectedSkin(group, x)).Select(x => x.skinName).ToArray();

        private static AnimActorSaveData Save(string groupName, params string[] skins)
            => new AnimActorSaveData { skinGroupToSelectedSkinMap = { { groupName, skins } } };

        [UnityTest]
        public IEnumerator LoadData_WearsSavedSkin([Values(false, true)] bool isBeforeStart)
        {
            CreateActor(CreateSkinGroups());
            if (!isBeforeStart) yield return null;

            _actor.LoadData(Save("clothes", "blue"));
            yield return null;

            CollectionAssert.AreEqual(new[] { "blue" }, _animator.Worn);
            CollectionAssert.AreEqual(new[] { "blue" }, Selected(_clothes));
            if (!isBeforeStart) CollectionAssert.AreEqual(new[] { "+green", "-green", "+blue" }, _events);
        }

        [UnityTest]
        public IEnumerator LoadData_DeletedSkinName_IsSkipped()
        {
            CreateActor(CreateSkinGroups());
            yield return null;
            Add(_accessory, "glasses");

            var data = Save("accessory", "gone", "hat");
            data.skinGroupToSelectedSkinMap.Add("clothes", new[] { "gone" }); // 必选组一个都找不回来：保持原样
            data.skinGroupToSelectedSkinMap.Add("noSuchGroup", new[] { "hat" });
            _actor.LoadData(data);

            CollectionAssert.AreEqual(new[] { "green", "hat" }, _animator.Worn);
            CollectionAssert.AreEqual(new[] { "hat" }, Selected(_accessory));
            CollectionAssert.AreEqual(new[] { "green" }, Selected(_clothes));
        }

        [UnityTest]
        public IEnumerator LoadData_EmptyGroup_TakesOff()
        {
            CreateActor(CreateSkinGroups());
            yield return null;
            Add(_accessory, "hat");

            _actor.LoadData(Save("accessory"));

            CollectionAssert.AreEqual(new[] { "green" }, _animator.Worn);
            CollectionAssert.IsEmpty(Selected(_accessory));
        }

        // 穿的先后决定叠加顺序，读回自己刚存的档不该把它打乱
        [UnityTest]
        public IEnumerator LoadData_AfterSave_ChangesNothing()
        {
            CreateActor(CreateSkinGroups());
            yield return null;
            Add(_accessory, "hat");
            Add(_clothes, "blue");
            var worn = _animator.Worn;
            _events.Clear();

            _actor.LoadData(_actor.SaveData());

            CollectionAssert.AreEqual(worn, _animator.Worn);
            CollectionAssert.IsEmpty(_events);
        }

        [UnityTest]
        public IEnumerator LoadData_NoSkinGroups_DoesNothing()
        {
            CreateActor(null);
            yield return null;
            _actor.LoadData(Save("clothes", "blue"));
            CollectionAssert.IsEmpty(_events);
        }
    }
}
