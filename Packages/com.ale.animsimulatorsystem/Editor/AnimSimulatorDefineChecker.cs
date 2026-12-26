using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ale.AnimSimulatorSystem.Editor
{
    /// <summary>
    /// 动画模拟器系统 编辑器加载检查器（<c>[InitializeOnLoad]</c>）。每次启动 / 域重载后延迟执行三件事：
    /// ① <b>运行时 / 宏一致性提示</b>：开了宏却没装对应动画运行时时在 Console 警告；
    /// ② <b>Live2D 的 URP 必需设置提示</b>：漏配时模型不显示或满屏漆黑，且 Unity 与 Cubism 都不报错；
    /// ③ <b>首次自动弹窗</b>：本会话尚未显示过欢迎窗口且未禁用自动显示时，弹出
    ///    <see cref="AnimSimulatorWelcomeWindow"/>。
    ///
    /// <para><b>只提示，绝不改写 PlayerSettings。</b><c>ASS_*</c> 的增删一律由用户经
    /// <see cref="AnimSimulatorWelcomeWindow"/> 显式操作——自动改写会与别的插件对同名宏的管理逻辑
    /// 互相覆盖（例如 Fs 框架会按 Spine 命名空间存在与否写 <c>HAS_SPINE</c>），每次写入触发一次重编译，
    /// 编辑器会陷入「Compiling Scripts」死循环。<c>HAS_SPINE</c> 归其定义方管，本包不干涉。</para>
    ///
    /// <para><c>ATK_*</c> 宏属项目级全局设定，其一致性检查由 toolkit 的 <c>ToolkitDefineChecker</c>
    /// 负责，本类只管本插件自有的 <c>ASS_*</c>。</para>
    /// </summary>
    [InitializeOnLoad]
    public static class AnimSimulatorDefineChecker
    {
        static AnimSimulatorDefineChecker()
        {
            // 延迟到编辑器完全就绪后执行，避免在域初始化期间操作 PlayerSettings / UI。
            EditorApplication.delayCall += OnDelayedInit;
        }

        private static void OnDelayedInit()
        {
            EditorApplication.delayCall -= OnDelayedInit;

            CheckRuntimeConsistency();
            if (AnimSimulatorDefines.IsLive2DEnabled())
                foreach (string problem in FindLive2DUrpProblems())
                    Debug.LogWarning($"[Anim Simulator System] {problem}\n（README「URP 工程的三项必需设置」）");
            CheckWelcomeWindow();
        }

        /// <summary>动画运行时 / 宏一致性检查（仅提示，不自动修改）。</summary>
        private static void CheckRuntimeConsistency()
        {
            if (AnimSimulatorDefines.IsSpineEnabled() && !AnimSimulatorDefines.IsSpinePackageInstalled())
                Debug.LogWarning(
                    $"[Anim Simulator System] Spine 宏 '{AnimSimulatorDefines.Spine}' 已启用，但未检测到 " +
                    $"{AnimSimulatorDefines.PackageSpine}。\n" +
                    "SpineAnimator 将无法编译。请通过 Package Manager 安装 Spine Unity 运行时，" +
                    "或在欢迎窗口中关闭该宏。\n（Tools > Ale Toolkit > Anim Simulator System > Welcome）");

            if (AnimSimulatorDefines.IsLive2DEnabled() && !AnimSimulatorDefines.IsLive2DPackageInstalled())
                Debug.LogWarning(
                    $"[Anim Simulator System] Live2D 宏 '{AnimSimulatorDefines.Live2D}' 已启用，但未检测到 " +
                    $"{AnimSimulatorDefines.PackageLive2D}。\n" +
                    "Live2DAnimator 将无法编译。它不是 UPM 包，需从官网下载 .unitypackage 导入，" +
                    "或在欢迎窗口中关闭该宏。\n（Tools > Ale Toolkit > Anim Simulator System > Welcome）");

            // Unity 后端没有「装没装」这一维（引擎内置），故不需要与上面两条对应的一致性检查。

            // 三个后端都没开：插件的动画播放能力整体不可用，值得提示一次。
            if (!AnimSimulatorDefines.IsSpineEnabled()
                && !AnimSimulatorDefines.IsLive2DEnabled()
                && !AnimSimulatorDefines.IsUnityAnimEnabled())
                Debug.LogWarning(
                    "[Anim Simulator System] 尚未启用任何动画后端宏" +
                    $"（'{AnimSimulatorDefines.Spine}' / '{AnimSimulatorDefines.Live2D}' / " +
                    $"'{AnimSimulatorDefines.UnityAnim}'）。\n" +
                    "角色动画将无法播放。请在欢迎窗口中按实际使用的动画运行时启用对应的宏。\n" +
                    $"（用 Unity 自带的 Animator / AnimationClip 时启用 '{AnimSimulatorDefines.UnityAnim}' 即可，" +
                    "它不需要安装任何外部运行时。）\n" +
                    "（Tools > Ale Toolkit > Anim Simulator System > Welcome）");
        }

        /// <summary>
        /// Live2D 在 URP 下的必需设置体检：当前构建平台用得到的每个 URP Asset，默认渲染器上要有 Cubism 的渲染通道，
        /// 开了 HDR 的精度要是 64 位。返回发现的问题，每条一句话；都没问题时为空。
        ///
        /// <para>不引用 URP 程序集（本包不依赖它），按资产里的序列化字段名读取；读不到字段就跳过，不误报。</para>
        /// </summary>
        public static List<string> FindLive2DUrpProblems()
        {
            var problems = new List<string>();

            // Cubism 5 SDK R5 之前没有这个渲染通道，也就没有这些要求
            var featureType = Type.GetType("Live2D.Cubism.Rendering.URP.CubismRenderPassFeature, Live2D.Cubism");
            if (featureType == null) return problems;

            string platform = NamedBuildTarget.FromBuildTargetGroup(
                BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget)).TargetName;
            var pipelines = new HashSet<RenderPipelineAsset>();
            foreach (int level in QualitySettings.GetActiveQualityLevelsForPlatform(platform))
            {
                // 画质档没有单独指定时用 Graphics 设置里的默认管线
                var pipeline = QualitySettings.GetRenderPipelineAssetAt(level);
                if (!pipeline) pipeline = GraphicsSettings.defaultRenderPipeline;
                if (pipeline) pipelines.Add(pipeline);
            }

            foreach (var pipeline in pipelines)
            {
                var asset = new SerializedObject(pipeline);

                var renderers = asset.FindProperty("m_RendererDataList");
                var defaultIndex = asset.FindProperty("m_DefaultRendererIndex");
                if (renderers != null && defaultIndex != null && defaultIndex.intValue >= 0 && defaultIndex.intValue < renderers.arraySize)
                {
                    var renderer = renderers.GetArrayElementAtIndex(defaultIndex.intValue).objectReferenceValue;
                    if (renderer && !HasActiveFeature(renderer, featureType))
                        problems.Add($"渲染管线 '{pipeline.name}' 的默认渲染器 '{renderer.name}' 上没有启用 Cubism Render Pass Feature，" +
                                     "Live2D 模型不会显示。请选中该渲染器资产，点 Add Renderer Feature 添加。");
                }

                var hdr = asset.FindProperty("m_SupportsHDR");
                var precision = asset.FindProperty("m_HDRColorBufferPrecision"); // 0 = 32 位，1 = 64 位
                // 开了「保留帧缓冲 alpha」时 URP 会改用带 alpha 的格式，32 位也不受影响
                if (hdr != null && precision != null && hdr.boolValue && precision.intValue == 0 && !PlayerSettings.preserveFramebufferAlpha)
                    problems.Add($"渲染管线 '{pipeline.name}' 开了 HDR 但精度是 32 位，除 Live2D 模型外会满屏漆黑。" +
                                 "请选中该管线资产，把 Quality > HDR Precision 改为 64 Bits，或关掉 HDR。");
            }

            return problems;
        }

        private static bool HasActiveFeature(UnityEngine.Object renderer, Type featureType)
        {
            var features = new SerializedObject(renderer).FindProperty("m_RendererFeatures");
            if (features == null) return true; // 不是 URP 的渲染器资产，判断不了
            for (int i = 0; i < features.arraySize; i++)
            {
                var feature = features.GetArrayElementAtIndex(i).objectReferenceValue;
                if (feature && featureType.IsInstanceOfType(feature) &&
                    new SerializedObject(feature).FindProperty("m_Active")?.boolValue != false) return true;
            }
            return false;
        }

        /// <summary>判断是否需要自动弹出欢迎窗口并弹出。</summary>
        private static void CheckWelcomeWindow()
        {
            // 本会话已经显示过则跳过（SessionState 在重启 Unity 后重置）。
            if (SessionState.GetBool(AnimSimulatorEditorPrefs.WelcomeShownThisSession, false))
                return;

            SessionState.SetBool(AnimSimulatorEditorPrefs.WelcomeShownThisSession, true);

            // 用户禁用了自动显示则跳过。
            if (!EditorPrefs.GetBool(AnimSimulatorEditorPrefs.WelcomeAutoShow, true))
                return;

            AnimSimulatorWelcomeWindow.Open();
        }
    }
}
