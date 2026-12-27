#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Ale.AnimSimulatorSystem.Tests
{
    /// <summary>演示样例的动作列表项：各语言的动作名都不压到圆圈、不超出底图。只在带样例的开发工程里跑。</summary>
    public class ActionNameLayoutTests
    {
        private const string Prefab = "Assets/Demo/Assets/UI/AnimActionList/UIAnimActionListBox.prefab";
        private const string Tables = "Assets/Demo/Localization/AnimSimulatorSystem_Basic";
        private static readonly string[] Locales = { "zh-Hans", "zh-Hant", "en", "ja", "ko", "fr", "ru" };

        private GameObject _canvas;

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_canvas);

        [Test]
        public void ActionNames_StayBetweenCircleAndBackground()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            if (!prefab) Assert.Ignore("本工程没有演示样例");
            _canvas = new GameObject("Canvas", typeof(Canvas));
            var box = Object.Instantiate(prefab, _canvas.transform).transform;
            var text = box.Find("TxtActionName").GetComponent<TMP_Text>();
            var circleRight = ((RectTransform)box.Find("Button")).rect.width / 2f;
            var background = (RectTransform)box.Find("ImgNameLabel");
            var backgroundRight = background.anchoredPosition.x + background.rect.width;

            // 短中文：字号与居中位置不变
            Measure(text, "下蹲", out var left, out var right);
            Assert.AreEqual(18f, text.fontSize, "短名字的字号");
            Assert.AreEqual(75f, (left + right) / 2f, 1f, "短名字的中心");

            var names = ActionNames();
            Assert.Greater(names.Count, 7 * 10, "读到的动作名");
            foreach (var name in names)
            {
                Measure(text, name, out left, out right);
                Assert.GreaterOrEqual(left, circleRight, name);
                Assert.LessOrEqual(right, backgroundRight, name);
                Assert.IsFalse(text.isTextTruncated, name + " 被截断");
            }

            Measure(text, new string('Щ', 40), out left, out right);
            Assert.IsTrue(text.isTextTruncated, "缩到最小仍放不下时显示省略号");
            Assert.GreaterOrEqual(left, circleRight, "超长名字");
            Assert.LessOrEqual(right, backgroundRight, "超长名字");
        }

        // 可见字符在列表项坐标系里的左右边界
        private static void Measure(TMP_Text text, string value, out float left, out float right)
        {
            text.text = value;
            LayoutRebuilder.ForceRebuildLayoutImmediate(text.rectTransform);
            text.ForceMeshUpdate();
            var bounds = text.textBounds;
            var x = text.rectTransform.localPosition.x;
            left = x + bounds.min.x;
            right = x + bounds.max.x;
        }

        private static List<string> ActionNames()
        {
            var ids = new HashSet<long>();
            var shared = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(Tables + " Shared Data.asset"))
                .FindProperty("m_Entries");
            for (var i = 0; i < shared.arraySize; i++)
            {
                var entry = shared.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("m_Key").stringValue.Contains("Action_")
                    && !entry.FindPropertyRelative("m_Key").stringValue.StartsWith("ProgressBar"))
                    ids.Add(entry.FindPropertyRelative("m_Id").longValue);
            }

            var names = new List<string>();
            foreach (var locale in Locales)
            {
                var table = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(Tables + "_" + locale + ".asset"))
                    .FindProperty("m_TableData");
                for (var i = 0; i < table.arraySize; i++)
                {
                    var entry = table.GetArrayElementAtIndex(i);
                    if (ids.Contains(entry.FindPropertyRelative("m_Id").longValue))
                        names.Add(entry.FindPropertyRelative("m_Localized").stringValue);
                }
            }

            return names;
        }
    }
}
#endif
