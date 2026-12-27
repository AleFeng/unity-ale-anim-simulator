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

        // 语言事件只有 AnimLocale 能触发，测试里用反射代发
        private static void RaiseLocaleChanged()
        {
            var field = typeof(AnimLocale).GetField("OnLocaleChanged", BindingFlags.Static | BindingFlags.NonPublic);
            ((Action)field.GetValue(null))?.Invoke();
        }
    }
}
