using System;
using System.Reflection;
using Ale.Toolkit.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEngine;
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
