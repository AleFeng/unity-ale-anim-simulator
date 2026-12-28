using System;
using System.Collections;
using System.Reflection;
using Ale.Toolkit.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Ale.AnimSimulatorSystem.Tests.ProgressBarTests;
using Object = UnityEngine.Object;

namespace Ale.AnimSimulatorSystem.Tests
{
    /// <summary>界面显示：没配图时不露白方块；「等级:」随语言重取。</summary>
    public class UiDisplayTests
    {
        private GameObject _root;
        private Sprite _sprite;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Root", typeof(RectTransform));
            _sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), Vector2.zero);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_sprite);
        }

        private Image NewImage() => NewRect("Icon", _root.transform).gameObject.AddComponent<Image>();

        [Test]
        public void ActionBox_HidesIconWithoutSprite_AcrossReuse()
        {
            var box = _root.AddComponent<UIAnimActionListBox>();
            var image = NewImage();
            Set(box, "imageActionIcon", image);
            var withIcon = new UIAnimActionListBoxContent(new AnimAction { actionIcon = _sprite });
            var without = new UIAnimActionListBoxContent(new AnimAction());

            box.Bind(without);
            Assert.IsFalse(image.enabled, "没有图标");
            box.Bind(withIcon);
            Assert.IsTrue(image.enabled, "有图标");
            Assert.AreSame(_sprite, image.sprite);
            box.Clear();
            Assert.IsFalse(image.enabled, "回收");
            box.Bind(withIcon);
            box.Bind(without);
            Assert.IsFalse(image.enabled, "复用给没图标的动作");
            Assert.IsNull(image.sprite);
        }

        [Test]
        public void SkinBox_HidesImageWithoutSprite_AcrossReuse()
        {
            var box = _root.AddComponent<UIAnimActorSkinBox>();
            var image = NewImage();
            Set(box, "imgSkin", image);
            var group = new AnimActorSkinGroup();
            var withImage = new UIAnimActorSkinBoxContent(null, group, new AnimActorSkin { skinImage = _sprite });
            var without = new UIAnimActorSkinBoxContent(null, group, new AnimActorSkin());

            box.Bind(without);
            Assert.IsFalse(image.enabled, "没有图");
            box.Bind(withImage);
            Assert.IsTrue(image.enabled, "有图");
            box.Clear();
            Assert.IsFalse(image.enabled, "回收");
        }

        [Test]
        public void SkinGroupTab_HidesIconWithoutSprite()
        {
            var tab = _root.AddComponent<UIAnimActorSkinGroupTab>();
            var image = NewImage();
            Set(tab, "imgSkinGroupIcon", image);

            tab.SetAnimActorSkinGroup(new AnimActorSkinGroup());
            Assert.IsFalse(image.enabled, "没有图标");
            tab.SetAnimActorSkinGroup(new AnimActorSkinGroup { skinGroupIcon = _sprite });
            Assert.IsTrue(image.enabled, "有图标");
        }

        [Test]
        public void LevelLabel_RefreshesOnLocaleChange()
        {
            _root.SetActive(false);
            var bar = _root.AddComponent<UILevelProgressBar>();
            var label = NewRect("TxtLevel", _root.transform).gameObject.AddComponent<TextMeshProUGUI>();
            var text = new TextValue { Fallback = "等级:" };
            Set(bar, "txtLevel", label);
            Set(bar, "uiDisplayLevel", text);
            _root.SetActive(true);
            Assert.AreEqual("等级:", label.text);

            text.Fallback = "Level:";
            RaiseLocaleChanged();
            Assert.AreEqual("Level:", label.text);
        }

        [Test]
        public void ActionList_ShowsOnlyWhileActionsAvailable()
        {
            var list = NewActionList(out _);
            var player = NewPlayer(); // 一条动作都没有
            list.SetAnimActionPlayer(player);
            Assert.IsFalse(IsFadeIn(list), "没有可用动作");
            list.OpenCloseAnimActionList(true);
            Assert.IsFalse(IsFadeIn(list), "悬停也不出现");
            list.OpenCloseAnimActionList(false);

            SetActions(player, new AnimAction());
            Assert.IsTrue(IsFadeIn(list), "解锁后补上");

            list.FadeAnimActionList(false); // 动作播放期间管理器会让它淡出
            SetActions(player, new AnimAction(), new AnimAction());
            Assert.IsFalse(IsFadeIn(list), "外部要的是淡出，条件变化不擅自淡入");

            list.FadeAnimActionList(true);
            Assert.IsTrue(IsFadeIn(list), "动作播完");
            SetActions(player);
            Assert.IsFalse(IsFadeIn(list), "动作又全锁上");
        }

        // 光标一直停在上面：动作解锁时直接展开，锁上又解锁的也一样。移开过、或动作正播着的不展开
        [Test]
        public void ActionList_UnlockedWhileHovered_Opens()
        {
            var list = NewActionList(out _);
            UseTriggers(list);
            var player = NewPlayer();
            list.SetAnimActionPlayer(player);
            list.OpenCloseAnimActionList(true);
            Assert.IsFalse(IsOpen(list), "没有可用动作");
            SetActions(player, new AnimAction());
            Assert.IsTrue(IsOpen(list), "解锁后展开");
            SetActions(player);
            Assert.IsFalse(IsOpen(list), "又锁上");
            SetActions(player, new AnimAction());
            Assert.IsTrue(IsOpen(list), "再解锁");

            SetActions(player);
            list.OpenCloseAnimActionList(false);
            SetActions(player, new AnimAction());
            Assert.IsTrue(IsFadeIn(list));
            Assert.IsFalse(IsOpen(list), "光标已经移开");

            list.OpenCloseAnimActionList(true);
            list.FadeAnimActionList(false);
            list.FadeAnimActionList(true);
            Assert.IsFalse(IsOpen(list), "播完动作后开不开，由管理器按光标在不在定");
        }

        // 全锁着的播放器被进度条按钮强制打开过列表，玩家移开放弃：提示跟着消失
        [Test]
        public void ActionList_ForcedOpenThenClosed_LockedPlayerHidesTip()
        {
            var list = NewActionList(out _);
            UseTriggers(list);
            list.SetAnimActionPlayer(NewPlayer());
            list.OpenCloseAnimActionList(true, true);
            Assert.IsTrue(IsOpen(list));
            list.OpenCloseAnimActionList(false);
            Assert.IsFalse(IsFadeIn(list));
        }

        // 不再等玩家挑了、光标还停在上面（例如读档）：列表回到平时的样子，动作全锁上就消失
        [Test]
        public void ActionList_ForcedOpenThenOrdinary_LockedHides()
        {
            var list = NewActionList(out _);
            UseTriggers(list);
            var player = NewPlayer(new AnimAction());
            list.SetAnimActionPlayer(player);
            list.OpenCloseAnimActionList(true, true);
            list.OpenCloseAnimActionList(true);
            Assert.IsTrue(IsOpen(list));
            SetActions(player);
            Assert.IsFalse(IsFadeIn(list));
        }

        // 等玩家挑动作期间，动作短暂全锁上：强制打开的列表留着，即使原本已经淡入
        [Test]
        public void ActionList_ForcedOpen_StaysWhileLocked()
        {
            var list = NewActionList(out _);
            UseTriggers(list);
            var player = NewPlayer(new AnimAction());
            list.SetAnimActionPlayer(player);
            list.OpenCloseAnimActionList(true, true);
            SetActions(player);
            Assert.IsTrue(IsOpen(list));
        }

        [Test]
        public void ActionList_HidesClickTip_WhenPlayerTurnsItOff()
        {
            var list = NewActionList(out var tip);
            var hidden = NewPlayer(new AnimAction());
            FakeActionPlayer.Set(hidden, "showClickTip", false);

            list.SetAnimActionPlayer(hidden);
            Assert.IsTrue(IsFadeIn(list), "界面照常淡入，操作提示还要用它");
            Assert.AreEqual(Vector3.zero, tip.localScale, "提示圈不显示");

            list.SetAnimActionPlayer(NewPlayer(new AnimAction()));
            Assert.AreEqual(Vector3.one, tip.localScale, "复用给没关提示的播放器");
        }

        // 关着「操作点」：悬停放大之后起播，动作期间光标离开，做完提示圈不出现；再悬停照常放大。开着的一直在
        [UnityTest]
        public IEnumerator ActionList_CursorLeftWhilePlaying_TipBackToIdle([Values(false, true)] bool isShowOnIdle)
        {
            float idle = isShowOnIdle ? 1f : 0f;
            var list = NewActionList(out var tip);
            UseTriggers(list);
            list.SetAnimActionPlayer(NewPlayer(new AnimAction()));
            list.ApplyClickTipDisplay(isShowOnIdle, 1f);
            yield return WaitTween();
            Assert.AreEqual(idle, tip.localScale.x, "空闲");
            list.OpenCloseAnimActionList(true);
            yield return WaitTween();
            Assert.AreEqual(1f, tip.localScale.x, "悬停");

            list.FadeAnimActionList(false); // 起播
            list.OpenCloseAnimActionList(false); // 离开
            list.FadeAnimActionList(true); // 做完
            Assert.AreEqual(idle, tip.localScale.x, "做完，淡入时不能先闪一下");
            yield return WaitTween();
            Assert.AreEqual(idle, tip.localScale.x, "做完之后");

            list.OpenCloseAnimActionList(true);
            yield return WaitTween();
            Assert.AreEqual(1f, tip.localScale.x, "再悬停");
            list.OpenCloseAnimActionList(false);
            yield return WaitTween();
            Assert.AreEqual(idle, tip.localScale.x, "再移开");
        }

        // 随机类型的次数全用完：点了也没反应，提示当场消失，不管最后一次是玩家点的还是进度条播的；另一条解锁后又出现
        [UnityTest]
        public IEnumerator ActionList_RandomUsedUp_HidesTip([Values(false, true)] bool isByBar)
        {
            var list = NewActionList(out _);
            var limited = new AnimAction { animName = "a", randomTypePlayLimit = 2 };
            var player = NewPlayer(limited);
            FakeActionPlayer.Set(player, "animActionPlayerType", EAnimActionPlayerType.Random);
            list.SetAnimActionPlayer(player);
            yield return null;

            void PlayOnce()
            {
                if (isByBar) player.PlayAnimActionByType(EAnimActionSelectType.Random);
                else Assert.IsTrue(player.OnLeftClickDown(Vector3.zero));
            }

            PlayOnce();
            Assert.IsTrue(IsFadeIn(list), "还剩一次");
            PlayOnce();
            Assert.IsFalse(IsFadeIn(list), "用完了");
            Assert.IsFalse(player.OnLeftClickDown(Vector3.zero));
            list.FadeAnimActionList(false);
            list.FadeAnimActionList(true); // 动作做完，管理器会要一次淡入
            list.OpenCloseAnimActionList(true);
            Assert.IsFalse(IsFadeIn(list), "做完之后也不出现");
            list.OpenCloseAnimActionList(false);

            SetActions(player, limited, new AnimAction { animName = "b" });
            Assert.IsTrue(IsFadeIn(list), "另一条解锁后");
        }

#if UNITY_EDITOR
        // 演示的列表预制体，淡入要播 0.4 秒左右，播完之前动画机不理会展开与收起。这期间光标进进出出，淡入完按最后一次来
        [UnityTest]
        public IEnumerator ActionList_HoverWhileFadingIn_LastOneWins(
            [Values(0.05f, 0.15f, 0.25f)] float at, [Values(false, true)] bool isRandom, [Values(false, true)] bool isBack)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Demo/Assets/UI/AnimActionList/UIAnimActionList.prefab");
            if (!prefab) Assert.Ignore("本工程没有演示样例");
            _root.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var list = Object.Instantiate(prefab, _root.transform).GetComponent<UIAnimActionList>();
            var animator = (Animator)typeof(UIAnimActionList).GetField("animator", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(list);
            yield return Frames(3);
            var player = NewPlayer(new AnimAction());
            if (isRandom) FakeActionPlayer.Set(player, "animActionPlayerType", EAnimActionPlayerType.Random);
            string open = isRandom ? "A_TipOnly" : "A_ListOpen";
            list.SetAnimActionPlayer(player);
            yield return new WaitForSeconds(at);

            list.OpenCloseAnimActionList(true);
            yield return Frames(2);
            list.OpenCloseAnimActionList(false);
            yield return Frames(2);
            if (isBack) list.OpenCloseAnimActionList(true);
            bool isOpened = false;
            for (float end = Time.time + 1.5f; Time.time < end;)
            {
                isOpened |= animator.GetCurrentAnimatorStateInfo(0).IsName(open) || animator.GetNextAnimatorStateInfo(0).IsName(open);
                yield return null;
            }
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName(isBack ? open : "A_ListClose"), "最后");
            Assert.AreEqual(isBack, isOpened, "移开了的，中间不能闪一下展开");
        }

        // 演示的列表预制体，同一帧里解绑又绑上播放器：展开着的收起来，还没淡入的照常淡入；停用期间换的，重新激活后也一样
        [UnityTest]
        public IEnumerator ActionList_UnboundAndBoundInSameFrame_EndsClosed(
            [Values("open", "inactive", "fadingIn", "hidden")] string from, [Values(false, true)] bool isUnboundAgain)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Demo/Assets/UI/AnimActionList/UIAnimActionList.prefab");
            if (!prefab) Assert.Ignore("本工程没有演示样例");
            _root.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var list = Object.Instantiate(prefab, _root.transform).GetComponent<UIAnimActionList>();
            var animator = (Animator)typeof(UIAnimActionList).GetField("animator", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(list);
            yield return Frames(3);
            var player = NewPlayer(new AnimAction());
            list.SetAnimActionPlayer(player);
            if (from != "hidden") yield return new WaitForSeconds(from == "fadingIn" ? 0.1f : 0.8f);
            if (from == "open" || from == "inactive")
            {
                list.OpenCloseAnimActionList(true);
                yield return new WaitForSeconds(0.3f);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("A_ListOpen"));
            }
            if (from == "inactive") list.gameObject.SetActive(false);

            list.SetAnimActionPlayer(null);
            list.SetAnimActionPlayer(player);
            if (isUnboundAgain) list.SetAnimActionPlayer(null);
            if (from == "inactive") list.gameObject.SetActive(true);
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName(isUnboundAgain ? "A_FadeOut" : "A_ListClose"));

            // 没有留下攒着的触发器：再换一次照常
            list.SetAnimActionPlayer(isUnboundAgain ? player : null);
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName(isUnboundAgain ? "A_ListClose" : "A_FadeOut"), "再换一次");
        }
#endif

        // 等缩放补间走完。卡顿的那一帧里协程比补间先走，多等一帧
        private static IEnumerator WaitTween()
        {
            yield return new WaitForSeconds(0.3f);
            yield return null;
        }

        // 动作列表界面，带一个没有控制器的动画机（没有它悬停展开直接不做事）与提示圈的图片节点
        private UIAnimActionList NewActionList(out RectTransform clickTipIdleRoot)
        {
            var rect = NewRect("ActionList", _root.transform);
            rect.gameObject.SetActive(false);
            var list = rect.gameObject.AddComponent<UIAnimActionList>();
            clickTipIdleRoot = NewRect("ImgCircleClickTip", rect);
            Set(list, "rectTrans", rect);
            Set(list, "animator", rect.gameObject.AddComponent<Animator>());
            Set(list, "clickTipIdleRoot", clickTipIdleRoot);
            rect.gameObject.SetActive(true);
            return list;
        }

        private AnimActionPlayer NewPlayer(params AnimAction[] actions)
        {
            var animator = FakeAnimator.Create();
            animator.transform.SetParent(_root.transform);
            return FakeActionPlayer.Create(animator, actions);
        }

        // 换掉播放器的动作再广播，相当于条件变化后可用的动作变了
        private static void SetActions(AnimActionPlayer player, params AnimAction[] actions)
        {
            FakeActionPlayer.Set(player, "animActions", actions);
            AnimSimulatorManager.NotifyConditionInputsChanged();
        }

        // 测试里的动画机没有控制器，当作五个触发器都有，否则展开不了
        private static void UseTriggers(UIAnimActionList list) => Set(list, "_triggersPresent",
            typeof(UIAnimActionList).GetField("AnimatorTriggersAll", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null));

        private static bool IsOpen(UIAnimActionList list) =>
            (bool)typeof(UIAnimActionList).GetField("_isOpen", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(list);

        private static bool IsFadeIn(UIAnimActionList list) =>
            (bool)typeof(UIAnimActionList).GetField("_isFadeIn", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(list);

        // 语言事件只有 AnimLocale 能触发，测试里用反射代发
        private static void RaiseLocaleChanged()
        {
            var field = typeof(AnimLocale).GetField("OnLocaleChanged", BindingFlags.Static | BindingFlags.NonPublic);
            ((Action)field.GetValue(null))?.Invoke();
        }
    }
}
