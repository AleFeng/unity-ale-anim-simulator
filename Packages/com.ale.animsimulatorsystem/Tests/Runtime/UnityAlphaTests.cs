#if ASS_UNITY_ANIM
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Ale.AnimSimulatorSystem.Tests.ProgressBarTests;
using Object = UnityEngine.Object;

namespace Ale.AnimSimulatorSystem.Tests
{
    /// <summary>Unity 后端的淡入淡出保留美术设定的透明度与启用状态。</summary>
    public class UnityAlphaTests
    {
        private const float Tolerance = 0.001f;

        private readonly List<Object> _created = new List<Object>();
        private GameObject _root, _model;
        private UnityAnimator _animator;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("UnityActor");
            _root.SetActive(false); // 组件的字段要赶在 Awake 之前填好
            _model = AddChild(_root, "model");
            _model.AddComponent<Animator>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_root) Object.DestroyImmediate(_root);
            foreach (var item in _created) Object.DestroyImmediate(item);
            _created.Clear();
        }

        private static GameObject AddChild(GameObject parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform);
            return child;
        }

        private SpriteRenderer AddSprite(GameObject parent, string name, float alpha)
        {
            var sprite = AddChild(parent, name).AddComponent<SpriteRenderer>();
            sprite.color = new Color(1f, 1f, 1f, alpha);
            return sprite;
        }

        private MeshRenderer AddMesh(string name, params Material[] materials)
        {
            var mesh = AddChild(_model, name).AddComponent<MeshRenderer>();
            mesh.sharedMaterials = materials;
            return mesh;
        }

        // Sprites/Default 任何管线都在，颜色属性是 _Color（顺带走到 _BaseColor 的兜底）
        private Material NewMaterial(Color color)
        {
            var material = new Material(Shader.Find("Sprites/Default")) { color = color };
            _created.Add(material);
            return material;
        }

        private static UnityAnimSkinData Skin(string name, Renderer renderer, Material material = null,
                                              Texture texture = null)
            => new UnityAnimSkinData
            {
                skinName = name,
                materials = new[]
                {
                    new FUnitySkinMaterialOverride
                    {
                        renderer = renderer, material = material, texture = texture, texturePropertyName = "_MainTex",
                    },
                },
            };

        // 建组件、激活，并等 Start 跑完
        private IEnumerator Activate(UnityAnimator.FUnityStateData[] states = null, params UnityAnimSkinData[] skins)
        {
            _animator = _root.AddComponent<UnityAnimator>();
            Set(_animator, "unityAnimator", _model.GetComponent<Animator>());
            Set(_animator, "unityStateData", states);
            Set(_animator, "unitySkins", skins);
            Set(_animator, "animFadeDuration", 0.02f);
            _animator.StateInitList = Array.Empty<string>();
            _root.SetActive(true);
            yield return null;
        }

        private IEnumerator Fade(bool isFadeIn, Component renderer = null)
        {
            _animator.FadeAnimator(isFadeIn, renderer);
            yield return new WaitForSeconds(0.05f);
            yield return null; // 补间在 LateUpdate 推进：卡顿的那一帧里协程先走，补间还没走完
        }

        private float Progress()
            => (float)typeof(UnityAnimator)
                .GetMethod("GetRendererAlpha", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_animator, new object[] { _model.GetComponent<Animator>() });

        private static Color BlockColor(Renderer renderer, int slot = -1)
        {
            var block = new MaterialPropertyBlock();
            if (slot < 0) renderer.GetPropertyBlock(block);
            else renderer.GetPropertyBlock(block, slot);
            return block.GetColor("_Color");
        }

        private static void AssertAlpha(float expected, float actual, string what)
            => Assert.AreEqual(expected, actual, Tolerance, what);

        [UnityTest]
        public IEnumerator Sprite_TenFades_KeepArtAlpha()
        {
            var shadow = AddSprite(_model, "shadow", 0.4f); // 放在第一个：读回进度不能看它
            var body = AddSprite(_model, "body", 1f);
            yield return Activate();

            for (int i = 0; i < 10; i++)
            {
                yield return Fade(true);
                AssertAlpha(0.4f, shadow.color.a, "淡入后的影子 " + i);
                AssertAlpha(1f, body.color.a, "淡入后的身体 " + i);
                AssertAlpha(1f, Progress(), "淡入后读回的进度");

                yield return Fade(false);
                AssertAlpha(0f, shadow.color.a, "淡出后的影子 " + i);
                AssertAlpha(0f, body.color.a, "淡出后的身体 " + i);
                AssertAlpha(0f, Progress(), "淡出后读回的进度");
            }
        }

        [UnityTest]
        public IEnumerator Mesh_TenFades_KeepMaterialAlphaAndDisabledRenderer()
        {
            var shadow = AddMesh("shadow", NewMaterial(new Color(1f, 1f, 1f, 0.4f)));
            var body = AddMesh("body", NewMaterial(Color.white));
            var off = AddMesh("off", NewMaterial(Color.white));
            off.enabled = false;
            var combo = AddMesh("combo", NewMaterial(Color.white), NewMaterial(new Color(1f, 0f, 0f, 0.4f)));
            var same = AddMesh("same", NewMaterial(Color.white), NewMaterial(Color.white));
            yield return Activate();

            for (int i = 0; i < 10; i++)
            {
                yield return Fade(true);
                AssertAlpha(0.4f, BlockColor(shadow).a, "淡入后的影子 " + i);
                AssertAlpha(1f, BlockColor(body).a, "淡入后的身体 " + i);
                Assert.IsTrue(shadow.enabled && body.enabled && combo.enabled, "淡入后应当开着");
                Assert.IsFalse(off.enabled, "美术关掉的渲染器应当仍然关着");
                Assert.AreEqual(Color.white, BlockColor(combo, 0), "多材质的第 0 槽");
                Assert.AreEqual(new Color(1f, 0f, 0f, 0.4f), BlockColor(combo, 1), "多材质的第 1 槽");
                var slotBlock = new MaterialPropertyBlock();
                same.GetPropertyBlock(slotBlock, 0);
                Assert.IsTrue(slotBlock.isEmpty, "各槽同色的不该用槽位块，否则别处设的渲染器属性块会失效");

                yield return Fade(false);
                AssertAlpha(0f, BlockColor(shadow).a, "淡出后的影子 " + i);
                AssertAlpha(0f, BlockColor(combo, 1).a, "淡出后的第 1 槽 " + i);
                Assert.IsFalse(shadow.enabled || body.enabled || combo.enabled || off.enabled, "淡出后应当都关着");
            }
        }

        // 状态专用模型嵌在默认模型里：它的透明度在默认模型被隐藏之后才第一次解析到
        [UnityTest]
        public IEnumerator NestedStateModel_KeepsArtAlpha()
        {
            var extra = AddChild(_model, "extra");
            var extraAnimator = extra.AddComponent<Animator>();
            var shadow = AddSprite(extra, "shadow", 0.4f);
            yield return Activate(new[]
            {
                new UnityAnimator.FUnityStateData { stateName = "extra", unityAnimator = extraAnimator },
            });

            yield return Fade(true);
            yield return Fade(true, extraAnimator);
            AssertAlpha(0.4f, shadow.color.a, "嵌套模型的影子");
        }

        // 外层模型与组件同体（淡出后不会被停用），内层模型嵌在它下面，两边管着同一个渲染器
        [UnityTest]
        public IEnumerator NestedMesh_SkinChange_KeepsEachRenderersProgress()
        {
            var rootAnimator = _root.AddComponent<Animator>();
            var extraAnimator = _model.GetComponent<Animator>();
            var shadow = AddMesh("shadow", NewMaterial(new Color(1f, 1f, 1f, 0.4f)));
            var off = AddMesh("off", NewMaterial(Color.white));
            off.enabled = false;
            var other = AddChild(_root, "other"); // 不能带渲染器：外层模型要走 Renderer 模式
            yield return Activate(new[]
            {
                new UnityAnimator.FUnityStateData { stateName = "extra", unityAnimator = extraAnimator },
            }, new UnityAnimSkinData { skinName = "other", objects = new[] { other } });

            yield return Fade(false, rootAnimator);
            yield return Fade(true, extraAnimator);
            _animator.AddSkin("other");

            AssertAlpha(0.4f, BlockColor(shadow).a, "换装不该把内层模型写回外层模型的进度");
            Assert.IsTrue(shadow.enabled);
            Assert.IsFalse(off.enabled, "嵌套模型里美术关掉的渲染器");
        }

        [UnityTest]
        public IEnumerator Sprite_SkinReplacesMaterial_FadesStillKeepArtAlpha()
        {
            var shadow = AddSprite(_model, "shadow", 0.4f);
            var original = shadow.sharedMaterial;
            var red = NewMaterial(Color.red);
            yield return Activate(null, Skin("red", shadow, red));

            yield return Fade(true);
            _animator.AddSkin("red");
            Assert.AreSame(red, shadow.sharedMaterial);
            AssertAlpha(0.4f, shadow.color.a, "换装后");

            yield return Fade(false);
            AssertAlpha(0f, shadow.color.a, "换装后淡出");
            yield return Fade(true);
            AssertAlpha(0.4f, shadow.color.a, "换装后淡入");

            _animator.RemoveSkin("red");
            Assert.AreSame(original, shadow.sharedMaterial);
            AssertAlpha(0.4f, shadow.color.a, "脱下后");
        }

        [UnityTest]
        public IEnumerator Mesh_SkinReplacesMaterial_UsesNewMaterialColorAndAlpha()
        {
            var shadow = AddMesh("shadow", NewMaterial(new Color(1f, 1f, 1f, 0.4f)));
            var body = AddMesh("body", NewMaterial(new Color(1f, 1f, 1f, 0.4f)));
            var red = NewMaterial(new Color(1f, 0f, 0f, 0.8f));
            var pair = AddMesh("pair", NewMaterial(Color.white), NewMaterial(Color.white));
            var texture = new Texture2D(1, 1);
            _created.Add(texture);
            yield return Activate(null, Skin("red", shadow, red), Skin("pattern", body, texture: texture),
                Skin("pairRed", pair, red));
            var custom = new MaterialPropertyBlock();

            yield return Fade(true);
            _animator.AddSkin("red");
            Assert.AreEqual(new Color(1f, 0f, 0f, 0.8f), BlockColor(shadow), "显示中换材质应当立刻生效");

            yield return Fade(false);
            AssertAlpha(0f, BlockColor(shadow).a, "换装后淡出");
            _animator.AddSkin("pattern"); // 隐藏中换装不能把角色显出来
            Assert.IsFalse(shadow.enabled || body.enabled, "隐藏中换装后应当仍然关着");
            AssertAlpha(0f, BlockColor(shadow).a, "隐藏中换装");

            yield return Fade(true);
            AssertAlpha(0.8f, BlockColor(shadow).a, "换装后淡入");
            AssertAlpha(0.4f, BlockColor(body).a, "换了贴图的槽位淡入");
            Assert.AreSame(texture, body.sharedMaterial.GetTexture("_MainTex"));

            _animator.RemoveSkin("red");
            Assert.AreEqual(new Color(1f, 1f, 1f, 0.4f), BlockColor(shadow), "脱下后");

            // 换装让两个槽位变得不同色：别处设在渲染器块上的键要跟进槽位块
            pair.GetPropertyBlock(custom);
            custom.SetFloat("_Custom", 3f);
            pair.SetPropertyBlock(custom);
            _animator.AddSkin("pairRed");
            pair.GetPropertyBlock(custom, 0);
            Assert.AreEqual(new Color(1f, 0f, 0f, 0.8f), BlockColor(pair, 0));
            Assert.AreEqual(Color.white, BlockColor(pair, 1));
            Assert.AreEqual(3f, custom.GetFloat("_Custom"));
        }
    }
}
#endif
