#if UNITY_EDITOR
using UnityEditor;
#endif

using System;
using System.Collections;
using System.Collections.Generic;
using Ale.Condition;
using Ale.Toolkit.Runtime;
using UnityEngine;
using UnityEngine.Serialization;

namespace Ale.AnimSimulatorSystem
{
    /// <summary>
    /// 动作播放器。
    /// 配置 可供播放的 动画动作组，响应玩家的交互操作，播放对应的动画动作。
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public sealed class AnimActionPlayer : MonoBehaviour
    {
#if UNITY_EDITOR
        /// <summary>
        /// 在编辑器中绘制 Gizmos可视化
        /// </summary>
        private void OnDrawGizmos()
        {
            // 绘制 动画动作组的Gizmos可视化
            OnDrawGizmosAnimActionGroup();
        }

        /// <summary>
        /// 选中时额外画出<b>点击范围</b>（<see cref="SphereCollider"/>）。
        ///
        /// <para><b>为什么单独画这一个球</b>：本组件有两个「范围」，语义完全不同却极易混为一谈——
        /// <list type="bullet">
        ///   <item>点击范围＝<c>SphereCollider.radius</c>，决定<b>点不点得到</b>；</item>
        ///   <item>交互行程＝动作上的 <c>actionRange</c>，只在拖拽 / 旋转里把光标位移映射成播放进度，
        ///         与能否点中<b>毫无关系</b>，而且它是<b>直径</b>。</item>
        /// </list>
        /// 而此前 Gizmos <b>只画了后者</b>，于是「照着线框调半径却怎么都点不准」成了高频困惑。
        /// 把两者用不同颜色一起画出来并标注，这个误解就不成立了——比写在文档里管用。</para>
        ///
        /// <para>放在 <c>OnDrawGizmosSelected</c> 而非 <c>OnDrawGizmos</c>：角色身上通常有好几个播放器，
        /// 常驻绘制会把场景糊满，选中时才画既够用又干净。</para>
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            var sphere = GetComponent<SphereCollider>();
            if (!sphere) return;

            Vector3 center = transform.TransformPoint(sphere.center);
            float radius = WorldRadiusOf(sphere);

            // 橙色，与动作交互范围的青色明显区分
            var colorClick = new Color(1f, 0.55f, 0.1f, 1f);
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = colorClick;
            Gizmos.DrawWireSphere(center, radius);

            Handles.color = colorClick;
            Handles.Label(center + Vector3.up * radius, $"点击范围 {radius:F3}（SphereCollider）");

            // 顺带标注同处的交互行程，让两个球当场对得上号。取第一条开了 Gizmos 的动作即可——
            // 它们共用同一个中心点，逐条标注会互相压字。
            if (animActions == null) return;
            foreach (var animAction in animActions)
            {
                if (animAction == null || animAction.showGizmos == false) continue;
                Handles.color = Color.cyan;
                Handles.Label(center - Vector3.up * (animAction.actionRange * 0.5f),
                    $"交互行程 {animAction.actionRange}（actionRange，直径，仅拖拽/旋转用）");
                break;
            }
        }

        /// <summary>
        /// 绘制 动画动作组的Gizmos可视化
        /// </summary>
        private void OnDrawGizmosAnimActionGroup()
        {
            if (animActions == null) return;

            // 场景视图未必存在（Game 视图最大化、或尚未打开任何 Scene 视图时 lastActiveSceneView 为 null）。
            // 在循环外取一次即可：这一帧里它对所有动作都是同一个。
            var sceneView = SceneView.lastActiveSceneView;
            Camera sceneCamera = sceneView ? sceneView.camera : null;

            foreach (var animAction in animActions)
            {
                // 如果不显示Gizmos，则跳过
                if (animAction == null || animAction.showGizmos == false) continue;

                // 计算动作区域的方向
                Quaternion actionRotation = Quaternion.Euler
                (
                    animAction.actionDirectionX, 
                    animAction.actionDirectionY, 
                    animAction.actionDirectionZ
                );
                // 绘制动作区域的Gizmos
                Gizmos.color = Color.cyan;
                Matrix4x4 rotationMatrix = Matrix4x4.TRS(transform.position, actionRotation, Vector3.one);
                Gizmos.matrix = rotationMatrix;
                Gizmos.DrawWireSphere(Vector3.zero, animAction.actionRange * 0.5f);
                // 绘制一个圆形，始终面向摄像机 以增强球形边缘的可视化
                if (sceneCamera)
                {
                    Vector3 toCamera = (sceneCamera.transform.position - transform.position).normalized;
                    Quaternion toCameraRotation = Quaternion.LookRotation(toCamera);
                    Matrix4x4 toCameraMatrix = Matrix4x4.TRS(transform.position, toCameraRotation, Vector3.one);
                    Gizmos.matrix = toCameraMatrix;
                    Gizmos.DrawWireSphere(Vector3.zero, animAction.actionRange * 0.5f);
                }
                    
                // 绘制动作类型的箭头
                Vector3 actionDirWs = actionRotation * Vector3.up; // 箭头默认指向上方
                float directionLength = animAction.actionRange * 0.6f; // 箭头长度为动作范围的70%
                Gizmos.color = Color.yellow;
                // 在世界空间绘制箭头
                Gizmos.matrix = Matrix4x4.identity;
                Gizmos.DrawLine(transform.position, transform.position + actionDirWs * directionLength); // 绘制 箭杆
                // 圆锥作为箭头头部
                Vector3 conePosition = transform.position + actionDirWs * directionLength;
                Quaternion coneRotation = Quaternion.FromToRotation(Vector3.up, actionDirWs);
                float coneHeight = Mathf.Max(0.01f, animAction.actionRange * 0.1f); // 圆锥高度为动作范围的10%
                float coneRadius = coneHeight * 0.5f; // 圆锥底部半径为高度的一半
                Vector3 coneScale = new Vector3(coneRadius * 2f, coneHeight, coneRadius * 2f); // mesh 基准半径为0.5
                Gizmos.DrawMesh(GetConeMesh(), conePosition, coneRotation, coneScale); // 绘制 圆锥
                
                // 动作类型
                float size = coneRadius * 0.2f;
                switch (animAction.actionOperationType)
                {
                    case EAnimActionOperationType.Click:
                        // 绘制 点击 动作的标识
                        Gizmos.color = Color.green;
                        Gizmos.DrawCube
                        (
                            transform.position + actionDirWs * (directionLength + coneHeight),
                            new Vector3(size, size, size)
                        );
                        break;
                    case EAnimActionOperationType.Drag:
                        // 绘制 拖拽 动作的标识
                        Gizmos.color = Color.blue;
                        Gizmos.DrawCube
                        (
                            transform.position + actionDirWs * (directionLength + coneHeight),
                            new Vector3(size, size, size)
                        );
                        break;
                    case EAnimActionOperationType.Rotate:
                        // 绘制 旋转 动作的标识
                        Gizmos.color = Color.magenta;
                        Gizmos.DrawCube
                        (
                            transform.position + actionDirWs * (directionLength + coneHeight),
                            new Vector3(size, size, size)
                        );
                        
                        // 绘制 旋转方向的环形范围
                        // 最大角度范围
                        float radiusOuter = animAction.actionRange * 0.5f; // 环形半径为动作范围的一半
                        float radiusInner = radiusOuter * 0.7f; // 内环半径为外环的70%
                        // 绘制 环形区域
                        Vector3 centerPosWs = transform.position; // 中心锚点
                        // 摄像机向量。环形所在的平面是由它定的，没有场景视图就无从确定，整段跳过。
                        if (!sceneCamera) break;
                        Vector3 cameraDirWs = (sceneCamera.transform.position - centerPosWs).normalized;
                        // 计算 旋转平面的 法向量 轴心
                        Vector3 rotateAxisWs = Vector3.Cross(actionDirWs, Vector3.Cross(actionDirWs, cameraDirWs).normalized).normalized;

                        // 旋转方向。默认为 顺时针方向。isAntiClockwise为true 则为 逆时针方向
                        // 通过 AngleAxis 的角度乘以 dirSign 来控制旋转方向
                        float isAnticlockwise = animAction.isAntiClockwise ? 1f : -1f;

                        // 显示 角度扇形：绕 rotateAxisWs 以 actionDirWs 为 0 度方向绘制
                        Gizmos.color = new Color(1f, 0.1f, 1f, 1f);
                        // 三角形填充颜色
                        Handles.color = new Color(1f, 0.5f, 1f, 0.5f);
                        int steps = 36;
                        for (int i = 0; i < steps; i++)
                        {
                            // 夹角向量（使用 dirSign 控制旋转方向）
                            float angleDeg0 = isAnticlockwise * Mathf.Lerp(0, animAction.rotateModeAngleRangeMax, (float)i / steps);
                            Vector3 angleDir0 = Quaternion.AngleAxis(angleDeg0, rotateAxisWs) * actionDirWs;
                            float angleDeg1 = isAnticlockwise * Mathf.Lerp(0, animAction.rotateModeAngleRangeMax, (float)(i + 1) / steps);
                            Vector3 angleDir1 = Quaternion.AngleAxis(angleDeg1, rotateAxisWs) * actionDirWs;

                            // 内线
                            Vector3 inner0 = centerPosWs + angleDir0 * radiusInner;
                            Vector3 inner1 = centerPosWs + angleDir1 * radiusInner;
                            Gizmos.DrawLine(inner0, inner1);
                            // 外线
                            Vector3 outer0 = centerPosWs + angleDir0 * radiusOuter;
                            Vector3 outer1 = centerPosWs + angleDir1 * radiusOuter;
                            Gizmos.DrawLine(outer0, outer1);
                            // 夹角线
                            Gizmos.DrawLine(inner1, outer1);
                            
                            // 绘制两个三角形填充。复用同一个缓冲：DrawAAConvexPolygon 立即绘制、不持有传入的数组。
                            _gizmoTriBuffer[0] = outer0; _gizmoTriBuffer[1] = outer1; _gizmoTriBuffer[2] = inner1;
                            Handles.DrawAAConvexPolygon(_gizmoTriBuffer);
                            _gizmoTriBuffer[0] = outer0; _gizmoTriBuffer[1] = inner1; _gizmoTriBuffer[2] = inner0;
                            Handles.DrawAAConvexPolygon(_gizmoTriBuffer);
                        }
                        // 头部绘制 圆锥箭头
                        // 末端方向和位置
                        Vector3 fromDirPlane = Vector3.ProjectOnPlane(actionDirWs.normalized, rotateAxisWs);
                        Vector3 endDir = Quaternion.AngleAxis(isAnticlockwise * animAction.rotateModeAngleRangeMax, rotateAxisWs) * fromDirPlane;
                        Vector3 endPos = centerPosWs + endDir * radiusOuter;
                        // 圆锥朝向：将 Mesh 的 +Y 对齐到 切线方向
                        // 切线方向 考虑 旋转方向
                        Vector3 tangent = Quaternion.AngleAxis(90f * isAnticlockwise, rotateAxisWs) * endDir;
                        if (tangent.sqrMagnitude < 1e-6f) tangent = Vector3.Cross(rotateAxisWs, endDir).normalized;
                        Quaternion arrowRot = Quaternion.FromToRotation(Vector3.up, tangent.normalized);
                        float arrowH = Mathf.Max(0.01f, animAction.actionRange * 0.1f);
                        float arrowR = arrowH;
                        Vector3 arrowScale = new Vector3(arrowR, arrowH, arrowR);
                        // 绘制 圆锥箭头
                        Gizmos.DrawMesh(GetConeMesh(), endPos, arrowRot, arrowScale);
                        
                        break;
                    case EAnimActionOperationType.Press:
                        // 绘制 按压 动作的标识
                        Gizmos.color = Color.red;
                        Gizmos.DrawCube
                        (
                            transform.position + actionDirWs * (directionLength + coneHeight),
                            new Vector3(size, size, size)
                        );
                        break;
                }
            }
        }

        #region Gizmos Mesh生成
        // 缓存的圆锥 Mesh（仅编辑器使用）
        private static Mesh _coneMesh;

        // 扇形填充用的三角形顶点缓冲。原先在 36 次的循环里各 new 一个数组，
        // 每个「旋转」动作每帧就是 72 个短命数组——Gizmo 是每帧重绘的，累积起来相当可观。
        private static readonly Vector3[] _gizmoTriBuffer = new Vector3[3];

        /// <summary>
        /// 获取一个通用的单位圆锥 Mesh，轴向为 +Y（顶点在 y=1，基底在 y=0，基底半径为 0.5）
        /// 缓存以避免频繁创建。
        /// </summary>
        /// <param name="segments">基底圆的细分数</param>
        /// <returns></returns>
        private static Mesh GetConeMesh(int segments = 20)
        {
            if (_coneMesh != null) return _coneMesh;

            if (segments < 3) segments = 3;

            Mesh m = new Mesh();
            var verts = new List<Vector3>();
            var tris = new List<int>();

            // 顶点（顶点位于 y=1）
            verts.Add(new Vector3(0f, 1f, 0f)); // index 0

            // 基底圆上的顶点（y=0，半径=0.5）
            for (int i = 0; i < segments; i++)
            {
                float ang = (float)i / segments * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(ang) * 0.5f, 0f, Mathf.Sin(ang) * 0.5f));
            }

            // 侧面三角形（顶点, i+1, i）
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                tris.Add(0);
                tris.Add(1 + next);
                tris.Add(1 + i);
            }

            // 基底中心点，用于填充底面
            int baseCenterIndex = verts.Count;
            verts.Add(new Vector3(0f, 0f, 0f));

            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                tris.Add(baseCenterIndex);
                tris.Add(1 + i);
                tris.Add(1 + next);
            }

            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            m.hideFlags = HideFlags.HideAndDontSave;

            _coneMesh = m;
            return _coneMesh;
        }
        #endregion
#endif
        [Header("基础设置")]
        [Tooltip("动画动作播放器 名称：唯一标识，用于配置和查找。")]
        [SerializeField] private string actionPlayerName;
#if UNITY_EDITOR
        [Tooltip("备注：仅用于编辑器查看。")]
        [SerializeField] private string comment;
#endif
        
        /// <summary>
        /// 动画动作播放器 名称
        /// </summary>
        public string ActionPlayerName => actionPlayerName;
        
#if UNITY_EDITOR
        private void OnValidate()
        {
            // 多态查找天然认得两种后端，无需按宏分支。
            // 动作播放器通常挂在角色的子物体上，播放器本体又不带动画组件，
            // 所以 FindFor 的「自身 → 子树 → 父级链」里真正命中的一般是最后一段。
            if (!animator) animator = AnimatorBase.FindFor(this);

            ValidateConfig();
        }

        /// <summary>
        /// 编辑期配置体检。
        ///
        /// <para><b>为什么这些要在运行前报</b>：本组件的配置错误几乎全部是<b>静默失效</b>——
        /// 不抛异常、不打日志，只是「点了没反应」或「拖了不动」。而症状出现的位置离配错的位置很远
        /// （例如轨道混合权重配在播放器上、失效却表现在某一条动作的观感上），单靠玩一遍很难回溯到配置项。
        /// 这里把每一条都在 Inspector 改动的当下就报出来，并在文案里写明<b>配错后的具体症状</b>，
        /// 免得使用者拿着「没反应」这个唯一线索去大海捞针。</para>
        ///
        /// <para>一律只提示、<b>绝不改写</b>使用者填的值——自动纠正会让人以为自己配对了。</para>
        /// </summary>
        private void ValidateConfig()
        {
            // 名称是注册进管理器字典的 Key。留空则以空串注册，多个空名播放器互相覆盖，
            // 且进度条配置里的 Action Player Name 永远匹配不上它。
            if (string.IsNullOrEmpty(actionPlayerName))
                AnimSimLog.Warn(this, $"「动画动作播放器 名称」为空：它是注册进管理器的唯一 Key，" +
                                      $"留空会与其它空名播放器互相覆盖，进度条配置也无法指向它。" +
                                      $"GameObject={gameObject.name}");

            // 点击范围由 SphereCollider 决定，不是 actionRange。半径为 0 的碰撞体射线打不中，
            // 表现为「这个播放器怎么点都没反应」，而 Gizmos 画的却是 actionRange，看上去一切正常。
            var sphere = GetComponent<SphereCollider>();
            if (sphere && sphere.radius <= 0f)
                AnimSimLog.Warn(this, $"SphereCollider 的 Radius 为 {sphere.radius}：" +
                                      $"点击范围由它决定（不是「动作的交互范围」），半径不为正则永远点不到本播放器。" +
                                      $"GameObject={gameObject.name}");

            ValidateAnimActions();
            ValidateColliderOverlap(sphere);
        }

        /// <summary>逐条动作的编辑期体检。</summary>
        private void ValidateAnimActions()
        {
            if (animActions == null) return;

            // 轨道混合权重只作用于「原生播放」通道。拖拽 / 旋转 / 按压由玩家写入进度，
            // 走的是逐帧采样通道，不经过各后端的层混合器，权重对它们<b>完全无效</b>且不报错——
            // 于是「把权重调小让动作轻一点」这个意图会静默落空。
            bool hasNonClickAction = false;

            foreach (var animAction in animActions)
            {
                if (animAction == null) continue;

                if (animAction.actionOperationType != EAnimActionOperationType.Click)
                    hasNonClickAction = true;

                // 动画名是三个后端统一的查找键。留空则直到运行期真去播时才报，
                // 而那时错误信息里只有一个空名字，回不到是哪一条动作配漏了。
                if (string.IsNullOrEmpty(animAction.animName))
                    AnimSimLog.Warn(this, $"动作 '{animAction.actionName}' 的「动画名称」为空：" +
                                          $"该动作触发时找不到动画，直到运行期才会暴露。" +
                                          $"GameObject={gameObject.name}");

                // 拖拽 / 旋转把光标位移映射成播放进度时，动作向量的长度取自 actionRange * 0.5。
                // 长度为 0 时映射恒等于 0，表现为「按下去了但怎么拖 / 怎么转动画都不动」，全程无任何报错。
                bool needsRange = animAction.actionOperationType == EAnimActionOperationType.Drag
                               || animAction.actionOperationType == EAnimActionOperationType.Rotate;
                if (needsRange && animAction.actionRange <= 0f)
                    AnimSimLog.Warn(this, $"动作 '{animAction.actionName}' 是 " +
                                          $"{animAction.actionOperationType} 型，但「动作的交互范围」为 {animAction.actionRange}：" +
                                          $"交互向量长度为 0，播放进度会恒为 0，拖不动也转不动。一般设为 2 左右。" +
                                          $"GameObject={gameObject.name}");

                // 联动动画与主动画同轨时，后起播的那条压栈顶替前一条，主动画等于没播。
                if (animAction.linkedAnims == null) continue;
                int mainTrack = animAction.AnimTrack >= 0 ? animAction.AnimTrack : AnimTrackDefault;
                foreach (var linked in animAction.linkedAnims)
                {
                    if (string.IsNullOrEmpty(linked.animName))
                        AnimSimLog.Warn(this, $"动作 '{animAction.actionName}' 有一条联动动画的「动画名称」为空，播放时会被跳过。" +
                                              $"GameObject={gameObject.name}");
                    else if (linked.AnimTrack == mainTrack)
                        AnimSimLog.Warn(this, $"动作 '{animAction.actionName}' 的联动动画 '{linked.animName}' 与主动画同在轨道 {mainTrack}：" +
                                              $"两者会互相顶替，请给联动动画换一条轨道。" +
                                              $"GameObject={gameObject.name}");
                }
            }

            if (hasNonClickAction && animTrackBlendWeight < 1f)
                AnimSimLog.Warn(this, $"「轨道混合权重」为 {animTrackBlendWeight}，但本播放器含" +
                                      $"拖拽 / 旋转 / 按压型动作：这三种由玩家驱动进度，走逐帧采样通道、" +
                                      $"不经层混合器，权重对它们无效（仅对点击型生效）。" +
                                      $"GameObject={gameObject.name}");
        }

        /// <summary>
        /// 同级播放器的命中球重叠体检。
        ///
        /// <para>命中判定取射线的<b>第一个</b>命中体，两个球重叠时落在交叠区的点击归谁完全取决于
        /// 物理系统的返回顺序——表现为「点某个部位有时触发 A、有时触发 B」，是最难复现的一类问题。</para>
        /// </summary>
        private void ValidateColliderOverlap(SphereCollider selfSphere)
        {
            if (!selfSphere || selfSphere.radius <= 0f) return;
            var parent = transform.parent;
            if (!parent) return;

            Vector3 selfCenter = transform.TransformPoint(selfSphere.center);
            float selfRadius = WorldRadiusOf(selfSphere);

            foreach (Transform sibling in parent)
            {
                if (sibling == transform) continue;
                var other = sibling.GetComponent<AnimActionPlayer>();
                if (!other) continue;
                // 每对只报一次，否则两侧各报一条、控制台里成双出现
                if (GetInstanceID() > other.GetInstanceID()) continue;

                var otherSphere = other.GetComponent<SphereCollider>();
                if (!otherSphere || otherSphere.radius <= 0f) continue;

                Vector3 otherCenter = other.transform.TransformPoint(otherSphere.center);
                float otherRadius = WorldRadiusOf(otherSphere);
                float gap = Vector3.Distance(selfCenter, otherCenter) - (selfRadius + otherRadius);
                if (gap >= 0f) continue;

                AnimSimLog.Warn(this, $"命中球与 '{other.gameObject.name}' 重叠（相交 {(-gap):F3} 米）：" +
                                      $"射线只取第一个命中体，交叠区域的点击归属不确定。" +
                                      $"请拉开两者距离或调小 SphereCollider 的 Radius。" +
                                      $"GameObject={gameObject.name}");
            }
        }

        /// <summary>SphereCollider 的世界半径。Unity 按 lossyScale 三轴绝对值的最大值缩放球体。</summary>
        private static float WorldRadiusOf(SphereCollider sphere)
        {
            Vector3 scale = sphere.transform.lossyScale;
            float maxScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            return sphere.radius * maxScale;
        }
#endif

        // 是否已向管理器登记
        private bool _isRegistered;
        // Start 是否已经跑过
        private bool _isStarted;

        private void OnEnable()
        {
            if (animator)
            {
                animator.OnAllAnimCleared -= OnAllAnimCleared; // Start 里可能再调一次本方法
                animator.OnAllAnimCleared += OnAllAnimCleared;
            }
            // 注册到 动画模拟器管理器
            var manager = AnimSimulatorManager.Instance;
            if (manager)
            {
                manager.RegisterAnimActionPlayer(this);
                _isRegistered = true;
            }
            // 与管理器摆在同一个场景里时，可能比它先启用，等 Start 再试一次
            else if (_isStarted)
            {
                // 管理器不会被自动创建：必须先在场景中存在 AnimSimulatorManager，本组件才能注册进去。
                // 常规流程下角色是由管理器自己加载并实例化的，不会走到这里；
                // 手动把 AnimActionPlayer 摆进场景、却没有管理器时才会命中。
                // 此处不静默跳过——注册失败意味着该播放器整个不受管理器驱动，必须让它可被发现。
                AnimSimLog.Warn(this,
                    $"场景中没有 AnimSimulatorManager，'{name}' 未能注册，将不受管理器驱动。");
            }
        }

        private void Start()
        {
            _isStarted = true;
            if (!_isRegistered) OnEnable();
        }

        private void OnDisable()
        {
            _isRegistered = false;
            if (animator) animator.OnAllAnimCleared -= OnAllAnimCleared;
            // 先收尾再注销：本物体停用后协程不再走，动作会永远停在「播放中」；
            // 而完成回调里管理器还要按本播放器找它的动作列表。
            try { StopCurrentAnimAction(); }
            finally
            {
                CancelSelect();
                // 注销出 动画模拟器管理器。外部回调抛异常也要注销，否则重新启用时会重复登记
                if (AnimSimulatorManager.Instance)
                    AnimSimulatorManager.Instance.UnregisterAnimActionPlayer(this);
            }
        }

        #region 操作事件
        // 是否允许操作。没人设置过时，看这个类型的播放器接不接受点击
        private bool? _isCanOperate;
        
        // 记录播放开始时间（Time.time）
        private float _animActionStartTime = -1f;
        // 延迟停止的协程句柄
        private Coroutine _delayStopAnimActionCor;
        // 是否正在播放 动画动作
        private bool _isAnimActionPlaying;
        // 当前动作是否由玩家按下起播
        private bool _isStartedByPlayer;
        
        /// <summary>
        /// 动作完成事件
        /// </summary>
        private Action<AnimActionPlayer> _onActionCompleteEvent;

        /// <summary>任一播放器的动作开始播放。玩家操作与进度条驱动都会触发，每次播放一次。</summary>
        public static event Action<AnimActionPlayer, AnimAction> OnAnimActionStarted;

        /// <summary>
        /// 任一播放器的动作<b>生效</b>，用来结算「衣服脱掉了」这类结果。每次播放最多触发一次：
        /// <list type="bullet">
        /// <item>点击：开始播放时。</item>
        /// <item>拖拽 / 按压：进度第一次到达 100% 时。没拉到头、没按到底就松手则不触发。</item>
        /// <item>旋转：没有终点，不触发。</item>
        /// </list>
        /// </summary>
        public static event Action<AnimActionPlayer, AnimAction> OnAnimActionTakeEffect;

        // 本次播放是否已经触发过「生效」。点击动作开播时直接触发，不用它
        private bool _isTakeEffectRaised;

        /// <summary>
        /// 由玩家驱动进度的动作是否拉到头 / 按到底了。
        /// <para>目标与当前进度都要到终点：倒放的动作终点是 0，而它起播时的进度正好也是 0，只看当前进度会一开始就误判。</para>
        /// </summary>
        private static bool IsProgressAtEnd(EAnimActionOperationType operationType, float target, float current, bool isReverse)
        {
            if (operationType != EAnimActionOperationType.Drag && operationType != EAnimActionOperationType.Press) return false;
            float end = isReverse ? 0f : 1f;
            return Mathf.Approximately(target, end) && Mathf.Abs(current - end) < 0.001f;
        }

        // 进度写入之后、加进度之前调用，到终点则触发「生效」。加进度的回调里可能停掉动作，放在后面就来不了了
        private void CheckProgressTakeEffect(float current)
        {
            // 带结算的拖拽：玩家拖着的时候哪怕拖到了头也不生效，拖回去松手还能反悔
            if (IsDragSettleAction(_animActionCurrent) && !_isDragSettling) return;
            if (_isTakeEffectRaised || _animActionCurrent == null ||
                !IsProgressAtEnd(_animActionCurrent.actionOperationType, _animProgressDampingTarget, current, _animActionCurrent.isReverse)) return;
            _isTakeEffectRaised = true;
            if (_progressSource.autoPlayBar) _progressSource.autoPlayBar.RaiseByAutoPlayed(() => OnAnimActionTakeEffect?.Invoke(this, _animActionCurrent));
            else OnAnimActionTakeEffect?.Invoke(this, _animActionCurrent);
        }

        /// <summary>
        /// 设置 是否允许操作
        /// </summary>
        /// <param name="isCanOperate"></param>
        /// <param name="isForceCanOperate">强制设置为 允许操作</param>
        public void SetIsCanOperate(bool isCanOperate, bool isForceCanOperate = false)
        {
            if (isCanOperate)
            {
                // 仅当 动画动作播放器 接受玩家点击时，才允许操作。
                // Operate 与 Random 都接受点击，区别只在「播哪一条」由谁决定；ProgressBar 不接受。
                if (isForceCanOperate || IsPlayerOperable)
                    _isCanOperate = true;
            }
            else
            {
                // 设置为 禁止操作
                _isCanOperate = false;
            }
        }
        
        /// <summary>
        /// 光标左键按下/开始拖拽
        /// </summary>
        /// <param name="cursorWorldPos">光标当前的世界坐标</param>
        /// <param name="onActionComplete">动作完成的回调</param>
        /// <param name="onActionStart">动作开始的回调</param>
        public bool OnLeftClickDown
        (
            Vector3 cursorWorldPos, 
            Action<AnimActionPlayer> onActionComplete = null,
            Action<AnimActionPlayer> onActionStart = null
        )
        {
            // 检查 是否允许操作
            if (!(_isCanOperate ?? IsPlayerOperable)) return false;
            // 角色看不见，碰撞体却还在
            if (IsActorHiding) return false;
            // 正在自动补完：玩家已经拖过线了，不能被再按一下打断
            if (_isDragSettlingToEnd && !_isTakeEffectRaised) return false;

            // 兑现「选择」：门槛可能在等待期间又不够了，不够时留着，等补回来或玩家离开
            if (_isSelecting)
            {
                if (_canPlaySelected != null && !_canPlaySelected()) return false;
                onActionComplete += _onSelectedComplete;
                onActionStart += _onSelectedStart;
            }

            // 随机模式：播哪一条不由玩家挑，当场随机抽一条。
            // 这类播放器的动作列表从不铺开，_animActionSelected（由列表焦点同步而来）自然也就不该参与。
            // 其余播放 当前选中的 动画动作，没有选中时播不成。
            bool isPlayed = animActionPlayerType == EAnimActionPlayerType.Random
                ? PlayRandomAnimAction(onActionComplete, onActionStart)
                : PlayAnimAction(_animActionSelected, onActionComplete, onActionStart);
            if (isPlayed)
            {
                _isStartedByPlayer = true;
                _dragPressWorldPos = ToPlayerDepth(cursorWorldPos);
            }
            return isPlayed;
        }
    
        /// <summary>
        /// 光标左键抬起/结束拖拽
        /// </summary>
        /// <param name="cursorWorldPos">光标当前的世界坐标</param>
        public void OnLeftClickUp(Vector3 cursorWorldPos)
        {
            // 不检查 是否允许操作，确保能 停止动画动作
            // 停止 动画动作
            StopAnimAction();
        }
        
        /// <summary>
        /// 拖拽移动（世界空间）
        /// </summary>
        /// <param name="cursorWorldPos">光标当前的世界坐标</param>
        /// <param name="cursorDeltaDir">光标增量移动向量</param>
        public void OnDragMoveWS(Vector3 cursorWorldPos, Vector3 cursorDeltaDir)
        {
            // 已经松手了：动作要过一会儿才停，这期间在别处按住移动，不能带着它走
            if (!_isAnimActionPlaying) return;
            // 不检查 是否允许操作，确保操作中的 动画动作 能够响应拖拽
            // 这一下写不进去的先记着，见 CorDragCatchUp
            _dragCursorWorldPos = IsDrivingAnim() ? (Vector3?)null : cursorWorldPos;
            // 拖拽 动画动作
            DragAnimAction(cursorWorldPos);
        }

        // 这里原本还有 OnDragMoveSS（屏幕空间拖拽）与 OnRightClickDown / OnRightClickUp 三个方法，
        // 方法体是空的，却由管理器在每次指针移动 / 每次右键时照常调用。本类是 sealed 的，
        // 空实现也不可能作为子类的扩展点，故一并删除，管理器侧的调用同时移除。
        #endregion

        #region 动画 控制
        [Header("动画设置")]
        // 面向基类编程；FormerlySerializedAs 保住旧字段名 spineAnimator 上已配置的引用
        [FormerlySerializedAs("spineAnimator")]
        [Tooltip("动画播放器：Spine Animator 或 Live2D Animator")]
        [SerializeField] private AnimatorBase animator;
        [Tooltip("动画轨道 默认：用于不同类型的动画的区分。不同轨道的动画 可以同时播放。")]
        [SerializeField] private EAnimTrack animTrackDefault = EAnimTrack.Other;
        [Tooltip("动画子轨道 默认：用于同一类型动画的区分。不同子轨道的动画 可以同时播放。"), Range(0, 9)]
        [SerializeField] private int animTrackSubDefault;
        [Tooltip("轨道混合权重：本播放器的动作 压在更低轨道之上 的强度。\n" +
                 "1 = 完全覆盖低轨道（默认）；小于 1 时与低轨道的姿势按此比例混合，0 则完全看不出本动作。\n" +
                 "覆盖的「方向」仍由轨道号决定——枚举值大的轨道盖枚举值小的，本值只决定盖得有多实。")]
        [Range(0f, 1f)]
        [SerializeField] private float animTrackBlendWeight = 1f;

        /// <summary>
        /// 动画轨道 默认：主轨道 * 10 + 子轨道，主轨道间隔10，子轨道0-9，保证不同 子轨道的动画 可以同时播放。
        /// </summary>
        public int AnimTrackDefault => (int)animTrackDefault * 10 + animTrackSubDefault;

        /// <summary>
        /// 轨道混合权重（0~1）：本播放器的动作压在更低轨道之上的强度。1 = 完全覆盖。
        /// </summary>
        public float AnimTrackBlendWeight => Mathf.Clamp01(animTrackBlendWeight);

        [Tooltip("最小间隔时间：连续播放 动画动作的 最小间隔时间。单位：秒。")]
        [SerializeField] private float playAnimActionIntervalTime = 0.5f;
        [Tooltip("停止动画动作 延迟时间：在动画动作 播放完成后，等待一段时间 再结束。单位：秒。")]
        [SerializeField] private float stopAnimActionDelayTime = 0.5f;
        
        #region 播放动画-普通模式
        // 播放 动画-普通模式（非循环）时，等待动画完成后调用 动作完成事件回调 的协程。
        private Coroutine _corPlayAnimNormalModeIsLoopOnComplete;
        // 当前动作的联动动画数据，与 _animDataCurrent 同起同停
        private readonly List<AnimData> _linkedAnimDatasCurrent = new List<AnimData>();
                
        /// <summary>
        /// 播放 动画-普通模式
        /// </summary>
        /// <returns>主动画是否播成</returns>
        private bool PlayAnimNormalMode()
        {
            // 播放动画
            var animData = _animDataCurrent;
            bool isPlayed = animator.PlayAnim
            (
                animData,
                _ =>
                {
                    // 已经停止播放、换了别的动作、或正在延迟停止中，忽略本次回调
                    if (_delayStopAnimActionCor == null && _animDataCurrent == animData)
                    {
                        // 停止 当前选中的 动画动作
                        StopAnimActionCheckDelayTime();
                    }
                }
            );
            if (!isPlayed) return false;
            if (IsEndedWhilePlaying(animData, animData)) return true;
            // 联动动画同时起播。不挂完成回调：动作何时结束只由主动画决定。
            foreach (var linkedData in _linkedAnimDatasCurrent.ToArray())
            {
                animator.PlayAnim(linkedData);
                if (IsEndedWhilePlaying(animData, linkedData)) return true;
            }

            // 如果是 循环模式，启动 协程 在动画完成后调用 动作完成事件回调
            if (_animActionCurrent.isLoop)
            {
                // 停止 旧的协程
                KillCor(ref _corPlayAnimNormalModeIsLoopOnComplete);
                // 启动 新的协程
                _corPlayAnimNormalModeIsLoopOnComplete = StartCoroutine(CorPlayAnimNormalModeIsLoopOnComplete(stopAnimActionDelayTime));
            }
            
            return true;
        }
        
        /// <summary>
        /// 动作是否在刚才那条动画起播触发的后端事件里就结束或换掉了。那时动画还没登记，停不到，在这里补停。
        /// </summary>
        private bool IsEndedWhilePlaying(AnimData animDataMain, AnimData animDataPlayed)
        {
            if (_animDataCurrent == animDataMain) return false;
            if (animator) animator.StopAnim(animDataPlayed);
            return true;
        }

        /// <summary>
        /// 协程 播放动画-普通模式（循环）延迟后调用 动作完成事件回调。
        /// 循环动画 会持续播放，不会自动调用 动作完成事件回调。因此，等待延迟时间后，直接调用 动作完成事件回调。
        /// </summary>
        /// <returns></returns>
        private IEnumerator CorPlayAnimNormalModeIsLoopOnComplete(float delayTime = 0.1f)
        {
            // 等待 延迟时间
            yield return new WaitForSeconds(delayTime);
            
            _corPlayAnimNormalModeIsLoopOnComplete = null;
            // 动作算完成了，回调里接播不该再受最小间隔限制
            _animActionStartTime = -1f;
            RaiseActionComplete();
        }
        #endregion
        
        #region 轨道拿回来时补位
        // 协程 拖拽、旋转的补位
        private Coroutine _dragCatchUpCor;
        // 轨道不归本动作期间，光标拖到的世界坐标。没动过为 null，那样不补：进度会按部位现在的位置重算，白白跳一下
        private Vector3? _dragCursorWorldPos;

        /// <summary>
        /// 协程 拖拽、旋转：等起播延时、或被别的动画盖住期间，光标的移动写不进去。
        /// 轨道拿回来的那一刻，按光标停着的位置补一次，不用等它再动。已经松手的不补。
        /// </summary>
        private IEnumerator CorDragCatchUp()
        {
            while (true)
            {
                while (IsDrivingAnim()) yield return null;
                while (!IsDrivingAnim()) yield return null;
                if (!_isAnimActionPlaying || !_dragCursorWorldPos.HasValue) continue;
                var cursorWorldPos = _dragCursorWorldPos.Value;
                _dragCursorWorldPos = null;
                DragAnimAction(cursorWorldPos);
            }
        }
        #endregion

        #region 播放动画-拖拽模式
        /// <summary>
        /// 设置 动画-拖拽模式
        /// </summary>
        /// <returns>主动画是否播成</returns>
        private bool SetAnimDragMode()
        {
            // 设置为 动画-进度控制模式。等待 光标拖拽 控制 动画播放进度
            return SetAnimProgressMode();
        }

        /// <summary>
        /// 播放 动画-拖拽模式
        /// </summary>
        /// <param name="cursorWorldPos"></param>
        private void PlayAnimDragMode(Vector3 cursorWorldPos)
        {
            // 正在自动补完或退回：不再跟手
            if (_isDragSettling) return;

            // 半径不为正时映射无从谈起，一直停在起点（OnValidate 已就此告警）
            if (_animActionCurrent.actionRange * 0.5f <= Mathf.Epsilon) return;
            float progress = GetDragProgress(cursorWorldPos);

            // 拖过结算阈值：不等松手，从现在的位置自动补到头
            if (IsDragSettleAction(_animActionCurrent) && !_animActionCurrent.dragSettleOnRelease &&
                progress >= _animActionCurrent.dragSettleThreshold)
            {
                StartDragSettle(true);
                return;
            }

            // 播放 动画-拖拽模式。设置动画进度值，带阻尼效果, 非循环模式
            SetAnimProgress(progress, false, _animActionCurrent.isReverse, _animActionCurrent.dampingTime);
        }

        /// <summary>光标拖到这里时，拖拽动作的进度（0~1，不管是不是倒放）。</summary>
        private float GetDragProgress(Vector3 cursorWorldPos)
        {
            // 获取 光标向量 和 动作向量。光标正好在中心点时投影为 0，就是起点，不必另外处理
            GetCursorAndActionDirection(cursorWorldPos, out var cursorDirWs, out var actionDirWs);
            // 从按下的位置起算：按在哪里都从起点开始，光标挪多远动画走多远。不是玩家按下起播的没有按下位置，照旧
            if (_animActionCurrent.dragFromPressPos && _dragPressWorldPos.HasValue)
                cursorDirWs = ToPlayerDepth(cursorWorldPos) - _dragPressWorldPos.Value;

            // 交互半径：actionRange 是<b>直径</b>，从中心拖到球边缘算满进度（与 Gizmos 画的青色线框一致）。
            float actionHalfRange = _animActionCurrent.actionRange * 0.5f;
            if (actionHalfRange <= Mathf.Epsilon) return 0f;

            // 动作轴在 XY 平面上的单位方向。本系统的操作都发生在 XY 平面上，Z 分量不参与
            // （与旋转模式同一口径）；动作轴整个指向屏幕深处时它退化为零向量，投影随之为 0。
            Vector2 actionAxis = ((Vector2)actionDirWs).normalized;
            // 光标向量 在 动作轴 上的投影长度（单位：米）
            float projection = Vector2.Dot(cursorDirWs, actionAxis);
            // 将投影长度规范化到 [0,1]（负值裁剪为 0，超过半径裁剪为 1）
            //
            // <b>必须除以交互半径，不能除以动作向量的模</b>：动作向量的模恰好就是交互半径，
            // 除以它等于先把动作向量归一化，得到的是投影的绝对长度（米），actionRange 被整个约掉——
            // 表现为无论把「动作的交互范围」调成多少，都固定拖满 1 米才涨到 100%。
            // 而默认值 2（半径 1）下两种算法恰好等价，所以这处失效一直没有暴露。
            return Mathf.Clamp01(projection / actionHalfRange);
        }

        // 光标的世界坐标有时在碰撞体表面，有时在角色所在的平面上。透视相机下两处的 XY 对不上，
        // 要比较「挪了多远」就得先换到同一深度：沿视线挪到播放器所在的深度
        private Vector3 ToPlayerDepth(Vector3 cursorWorldPos)
        {
            var manager = AnimSimulatorManager.Instance;
            Camera cam = manager ? manager.PlayerCamera : Camera.main;
            if (!cam) return cursorWorldPos;
            Vector3 screenPos = cam.WorldToScreenPoint(cursorWorldPos);
            float depth = cam.WorldToScreenPoint(transform.position).z;
            // 在相机背后的换算不了
            if (screenPos.z <= 0f || depth <= 0f) return cursorWorldPos;
            screenPos.z = depth;
            return cam.ScreenToWorldPoint(screenPos);
        }

        // 从按下的位置起算时用：玩家按下起播那一刻光标的世界坐标。不是玩家按下起播的为 null
        private Vector3? _dragPressWorldPos;
        // 协程 拖拽结算
        private Coroutine _dragSettleCor;
        // 正在自动补完或退回。不看协程句柄：协程的第一步在句柄赋值之前就跑了
        private bool _isDragSettling;
        // 上面那个是不是在补完
        private bool _isDragSettlingToEnd;

        /// <summary>这条动作是不是带结算的拖拽（见 <see cref="AnimAction.dragSettleThreshold"/>）。</summary>
        private static bool IsDragSettleAction(AnimAction animAction) =>
            animAction != null && animAction.actionOperationType == EAnimActionOperationType.Drag && animAction.dragSettleThreshold > 0f;

        /// <summary>
        /// 开始拖拽结算：从现在的进度自动走到头（补完）或走回起点（退回），之后动作照常结束。
        /// </summary>
        /// <param name="isToEnd">true 补完并生效；false 退回，不生效。</param>
        private void StartDragSettle(bool isToEnd)
        {
            _isDragSettling = true;
            _isDragSettlingToEnd = isToEnd;
            // 之后的松手不用再处理
            _isAnimActionPlaying = false;
            // 跟手的阻尼到此为止，起点就是它走到的地方
            _animProgressDampingHandle.Kill();
            _animProgressDampingHandle = default;
            _dragSettleCor = StartCoroutine(CorDragSettle(isToEnd));
        }

        /// <summary>
        /// 协程 拖拽结算。补完的那一段照常加进度条、到头触发「生效」；退回是自动的，不加进度条。
        /// </summary>
        private IEnumerator CorDragSettle(bool isToEnd)
        {
            var animAction = _animActionCurrent;
            var animData = _animDataCurrent;
            var progressSource = _progressSource;
            // 补完去动画的结尾，退回去开头；倒放的反过来
            float progressTarget = isToEnd != animAction.isReverse ? 1f : 0f;
            // 新加的数组元素可能是 0
            float speed = animAction.dragSettleSpeed > 0f ? animAction.dragSettleSpeed : 1f;
            _animProgressDampingTarget = progressTarget;

            while (true)
            {
                // 只等起播延时。被别的动画盖住、或已经清掉的不等，当场走到头：盖住它的可能一直不结束，动作也就一直结束不了
                bool isDriving = IsDrivingAnim();
                if (isDriving || !animator || !animator.IsAnimStartPending(animData))
                {
                    float progressPrev = _animProgressDampingCurrent;
                    float progressNew = isDriving ? Mathf.MoveTowards(progressPrev, progressTarget, speed * Time.deltaTime) : progressTarget;
                    if (isDriving) animator.SetAnimProgress(GetCurrentAnimActionTrackIndex(), progressNew);
                    else animData.progressCovered = progressNew; // 收尾前又露出来时，直接落在该在的地方
                    if (animator) SetLinkedAnimsProgress(progressNew);
                    _animProgressDampingCurrent = progressNew;
                    if (isToEnd)
                    {
                        // 外部回调抛异常时照样往下走，否则协程就此中断，动作再也结束不了
                        try
                        {
                            CheckProgressTakeEffect(progressNew);
                            // 上一句里外部可能停掉或换掉了动作，这份进度仍算给本动作
                            ModifyProgressBarsValue(animAction, progressSource, progressNew - progressPrev);
                        }
                        catch (Exception e) { Debug.LogException(e, this); }
                        // 被停掉的协程要到下一次 yield 才真的停，这里自己退出
                        if (_animDataCurrent != animData) yield break;
                    }
                    if (Mathf.Approximately(progressNew, progressTarget)) break;
                }
                yield return null;
            }

            _dragSettleCor = null;
            // 与不带结算的拖拽松手后一样结束
            StopAnimActionCheckDelayTime();
        }
        #endregion
        
        #region 播放动画-旋转模式
        /// <summary>
        /// 设置 动画-旋转模式
        /// </summary>
        /// <returns>主动画是否播成</returns>
        private bool SetAnimRotateMode()
        {
            // 设置为 动画-进度控制模式。等待 光标旋转 控制 动画播放进度
            return SetAnimProgressMode();
        }
        
        /// <summary>
        /// 播放 动画-旋转模式
        /// </summary>
        /// <param name="cursorWorldPos"></param>
        private void PlayAnimRotateMode(Vector3 cursorWorldPos)
        {
            // 获取 光标向量 和 动作向量（世界空间）。光标正好在中心点时没有角度可言，保持原进度
            if (!GetCursorAndActionDirection(cursorWorldPos, out _, out var actionDirWs)) return;
            
            // 使用摄像机 将 世界空间向量 转换到 屏幕空间 再计算角度
            // 与点击射线用同一台相机
            var manager = AnimSimulatorManager.Instance;
            Camera cam = manager ? manager.PlayerCamera : Camera.main;
            if (cam == null) cam = Camera.current;
            // 检查 摄像机有效性
            if (cam == null) return;
            
            // 计算 屏幕空间的 动作点（中心点 + 动作向量）
            actionDirWs.z = 0f; // 忽略 z分量
            Vector3 actionPosWs = transform.position + actionDirWs.normalized;
            Vector3 actionPosSs = cam.WorldToScreenPoint(actionPosWs); // 动作点 转换为 屏幕空间
            // 计算 屏幕空间的 中心点 和 光标点
            Vector3 centerPosSc = cam.WorldToScreenPoint(transform.position);
            Vector3 cursorPosSc = cam.WorldToScreenPoint(cursorWorldPos);
            // 计算 光标向量 与 动作向量（屏幕空间）
            Vector2 cursorDirSs = cursorPosSc - centerPosSc;
            Vector2 actionDisSs = actionPosSs - centerPosSc;
            // 检查有效性
            if (cursorDirSs.sqrMagnitude < Mathf.Epsilon || actionDisSs.sqrMagnitude < Mathf.Epsilon) return;

            // 计算 光标向量 与 动作向量 之间的 夹角。
            float signedAngleDeg = Vector2.SignedAngle(cursorDirSs, actionDisSs);
            // 规范化到 [0,360]。
            signedAngleDeg %= 360f;
            if (signedAngleDeg < 0f) signedAngleDeg += 360f;

            // 检查 是否为 逆时针选择。若不是，默认为 顺时针旋转。
            if (_animActionCurrent.isAntiClockwise)
                signedAngleDeg = (360f - signedAngleDeg) % 360f;
            // 限制在 允许的角度范围 内。
            var rotateModeAngleRangeMax = _animActionCurrent.rotateModeAngleRangeMax;
            signedAngleDeg = Mathf.Min(signedAngleDeg, rotateModeAngleRangeMax);
            // 将角度映射到进度 0~1。
            float progress = Mathf.Clamp01(signedAngleDeg / rotateModeAngleRangeMax);
            
            // 播放 Sp动画-旋转模式。设置动画进度值，带阻尼效果，循环模式。
            SetAnimProgress(progress, true, _animActionCurrent.isReverse, _animActionCurrent.dampingTime);
        }
        #endregion
        
        #region 播放动画-按压模式
        // 协程 按压模式：按下
        private Coroutine _pressModeAnimPressCor;
        // 协程 按压模式：松开
        private Coroutine _pressModeAnimReleaseCor;
        
        /// <summary>
        /// 设置 动画-按压模式
        /// </summary>
        /// <returns>主动画是否播成</returns>
        private bool SetAnimPressMode()
        {
            // 设置为 动画-进度控制模式。等待 光标按压 控制 动画播放进度
            return SetAnimProgressMode();
        }
        
        /// <summary>
        /// 播放 动画-按压模式
        /// </summary>
        private void PlayAnimPressMode()
        {
            // 停止 松开协程
            KillCor(ref _pressModeAnimReleaseCor);
            // 启动 按下协程
            if (_pressModeAnimPressCor == null)
                _pressModeAnimPressCor = StartCoroutine(CorPressModeAnimPress());
        }
        
        /// <summary>
        /// 停止 动画-按压模式
        /// </summary>
        private void StopAnimPressMode()
        {
            // 停止 按下协程
            KillCor(ref _pressModeAnimPressCor);
            // 启动 松开协程
            if (_pressModeAnimReleaseCor == null)
                _pressModeAnimReleaseCor = StartCoroutine(CorPressModeAnimRelease());
        }
        
        /// <summary>
        /// 协程 动画-按压模式：按下
        /// </summary>
        /// <returns></returns>
        private IEnumerator CorPressModeAnimPress()
        {
            float progress = _animProgressDampingCurrent;
            // 如果反转，则进度也反转
            progress = _animActionCurrent.isReverse ? (1f - progress) : progress;
            
            // 先让一帧：加进度的回调里可能停掉动作，要等句柄登记好了才停得掉本协程
            yield return null;

            // 从当前进度开始，逐渐增加到 1
            while (progress < 1f)
            {
                // 轨道还不归本动作时停在原处等：在等起播延时，或被别的动画盖住了
                if (!IsDrivingAnim())
                {
                    yield return null;
                    continue;
                }

                // 增加进度，速度由 pressModeAnimPressSpeed 控制（单位：进度/秒）
                progress += _animActionCurrent.pressModeAnimPressSpeed * Time.deltaTime;
                progress = Mathf.Clamp01(progress);
                // 直接应用进度（不阻尼，立即反映）
                SetAnimProgress(progress, false, _animActionCurrent.isReverse);

                yield return null;
            }

            _pressModeAnimPressCor = null;
        }
        
        /// <summary>
        /// 协程 Sp动画-按压模式：松开
        /// </summary>
        /// <returns></returns>
        private IEnumerator CorPressModeAnimRelease()
        {
            float progress = _animProgressDampingCurrent;
            // 如果反转，则进度也反转
            progress = _animActionCurrent.isReverse ? (1f - progress) : progress;
            
            // 先让一帧，理由同按下协程
            yield return null;

            // 从当前进度开始，逐渐下降到 0。被别的动画盖住时也照常走完，否则动作会一直结束不了
            while (progress > 0f)
            {
                // 下降进度，速度由 pressModeAnimReleaseSpeed 控制（单位：进度/秒）
                progress -= _animActionCurrent.pressModeAnimReleaseSpeed * Time.deltaTime;
                progress = Mathf.Clamp01(progress);
                // 直接应用进度（不阻尼，立即反映）
                if (IsDrivingAnim())
                    SetAnimProgress(progress, false, _animActionCurrent.isReverse);
                else if (animator)
                {
                    // 被盖住：不计进度，只挪位置，恢复时直接落在该在的地方
                    _animProgressDampingCurrent = _animActionCurrent.isReverse ? 1f - progress : progress;
                    _animDataCurrent.progressCovered = _animProgressDampingCurrent;
                    SetLinkedAnimsProgress(_animProgressDampingCurrent);
                }

                yield return null;
            }

            // 等待 延迟时间后 结束动作
            yield return new WaitForSeconds(_animActionCurrent.pressModeAnimActionStopDelay);

            // 先摘掉自己的句柄再收尾：StopAnimActionImmediate 现在会停掉本播放器全部在途协程，
            // 句柄还挂着的话那就是「协程停自己」——能跑通只是因为后面恰好没有 yield 了，太脆。
            _pressModeAnimReleaseCor = null;
            // 立即停止 当前动画动作
            StopAnimActionImmediate();
        }
        #endregion

        #region 动画进度控制
        // 拖拽阻尼 补间句柄
        private ToolkitTweenHandle _animProgressDampingHandle;
        // 拖拽阻尼 起始进度值
        private float _animProgressDampingStart;
        // 拖拽阻尼 目标进度值
        private float _animProgressDampingTarget;
        // 拖拽阻尼 当前进度值：本动作自己写到了哪里。不从轨道上读，那里可能是别的动画
        private float _animProgressDampingCurrent;

        // 是否为 循环进度模式（头尾相连）
        private bool _animProgressIsLoop;
        // 循环模式下的进度增量（可能为负），表示从 start 到 target 的最短环绕增量（单位：0..1）
        private float _animProgressDampingDeltaLoop;
        
        /// <summary>
        /// 设置 动画-进度控制模式。作用对象是 <see cref="_animDataCurrent"/>。
        /// <para>原先带一个 <c>AnimAction</c> 入参，但方法体从不使用它，三个调用点又都传的
        /// <c>_animActionCurrent</c>——徒增「传进去的会被用到」的错觉，故去掉。</para>
        /// </summary>
        /// <returns>主动画是否播成</returns>
        private bool SetAnimProgressMode()
        {
            // 不循环，播放速度为0。由玩家操作 直接设置动画进度。
            _animDataCurrent.isLoop = false;
            _animDataCurrent.speed = 0f;
            _animDataCurrent.isProgressDriven = true;
            // 反向的从结尾起。目标值一并复位，免得留着上一个动作的
            _animProgressDampingCurrent = _animProgressDampingTarget = _animDataCurrent.isReverse ? 1f : 0f;
            _animDataCurrent.progressCovered = _animProgressDampingCurrent; // 一起播就被盖住的，恢复时从这里接着
            // 播放动画
            var animData = _animDataCurrent;
            if (!animator.PlayAnim(animData)) return false;
            if (IsEndedWhilePlaying(animData, animData)) return true;
            // 联动动画同样交给玩家驱动进度
            foreach (var linkedData in _linkedAnimDatasCurrent.ToArray())
            {
                linkedData.isLoop = false;
                linkedData.speed = 0f;
                linkedData.isProgressDriven = true;
                linkedData.progressCovered = _animProgressDampingCurrent;
                animator.PlayAnim(linkedData);
                if (IsEndedWhilePlaying(animData, linkedData)) return true;
            }
            return true;
        }

        /// <summary>当前动作的主动画此刻是否归玩家驱动。被盖住或还没起播时，轨道上是别的动画，不能写也不能计进度。</summary>
        private bool IsDrivingAnim() => animator && animator.IsAnimCurrent(_animDataCurrent);

        /// <summary>把同一个进度写入全部联动动画的轨道。被别的动画盖住的只记下位置，恢复时用。</summary>
        private void SetLinkedAnimsProgress(float progress)
        {
            foreach (var linkedData in _linkedAnimDatasCurrent)
            {
                linkedData.progressCovered = progress;
                if (animator.IsAnimCurrent(linkedData)) animator.SetAnimProgress(linkedData.AnimTrack, progress);
            }
        }

        /// <summary>
        /// 设置 动画进度值。轨道此刻不归本动作时什么也不做，见 <see cref="IsDrivingAnim"/>。
        /// </summary>
        /// <param name="progress">进度值</param>
        /// <param name="isProgressLoop">进度循环模式，头尾相接地进度值变化。例如，从0.9到0.1，会从 0.9 → 1.0 → 0.0 →0.1 就近变化</param>
        /// <param name="isReverse">是否反转进度映射（true 时 progress 映射为 1 - progress）。</param>
        /// <param name="dampingTime">阻尼的持续时间。时间越长，动画变化越缓慢。</param>
        private void SetAnimProgress(float progress, bool isProgressLoop = false, bool isReverse = false, float dampingTime = 0f)
        {
            if (!IsDrivingAnim()) return;

            // 记录 开始进度值
            _animProgressDampingStart = _animProgressDampingCurrent;
            // 记录 目标进度值
            _animProgressDampingTarget = Mathf.Clamp01(progress);
            // 是否 反转进度映射
            if (isReverse)
                _animProgressDampingTarget = 1f - _animProgressDampingTarget;
            // 记录 是否为循环模式
            _animProgressIsLoop = isProgressLoop;
            // 若为循环模式，计算从当前进度到目标进度的最短环绕增量（单位：0..1，可能为负）
            if (_animProgressIsLoop)
            {
                // 使用角度的 Delta 计算最短环绕距离
                float startAngleDeg = _animProgressDampingStart * 360f;
                float targetAngleDeg = _animProgressDampingTarget * 360f;
                float deltaAngleDeg = Mathf.DeltaAngle(startAngleDeg, targetAngleDeg); // -180..180
                _animProgressDampingDeltaLoop = deltaAngleDeg / 360f; // -0.5 .. 0.5
            }
            // 设置了阻尼时间，启动阻尼补间
            if (dampingTime > 0f)
            {
                StartAnimProgressDamping(dampingTime);
            }
            else
            {
                // 无阻尼时间，直接设置进度，但遵守最小帧阈值，避免小幅更新导致抖动
                _animProgressDampingCurrent = _animProgressDampingTarget; // 直接设置为目标进度值
                // 直接设置 动画进度值
                animator.SetAnimProgress(GetCurrentAnimActionTrackIndex(), _animProgressDampingTarget);
                SetLinkedAnimsProgress(_animProgressDampingTarget);
                // 修改 进度条的值。循环模式用环绕增量，直接相减会在绕回起点时多算一整份。
                // 先取出再触发「生效」：外部在那里停掉或换掉动作时，这份进度仍算给本动作
                var animAction = _animActionCurrent;
                var progressSource = _progressSource;
                float progressDelta = _animProgressIsLoop
                    ? _animProgressDampingDeltaLoop
                    : _animProgressDampingTarget - _animProgressDampingStart;
                CheckProgressTakeEffect(_animProgressDampingTarget);
                ModifyProgressBarsValue(animAction, progressSource, progressDelta);
            }
        }

        /// <summary>
        /// 启动 拖拽阻尼：动画进度值 平滑变化到目标值。
        ///
        /// <para>起止值与循环增量在调用前已由 <see cref="SetAnimProgress"/> 算好，这里按快照捕获——
        /// 拖拽期间每次指针移动都会重新发起，届时会打断在途的这一次并以当前实际进度为新起点，
        /// 与改造前「重置经过时间、重写起止值」的效果一致。</para>
        /// </summary>
        /// <param name="dampingTime">阻尼的持续时间。</param>
        private void StartAnimProgressDamping(float dampingTime)
        {
            // 打断在途的：起点已经重新取过（就是当前实际进度），继续用旧作业只会把插值算错
            _animProgressDampingHandle.Kill();
            _animProgressDampingHandle = default;

            int trackIndex = GetCurrentAnimActionTrackIndex();
            var animData = _animDataCurrent;
            var animAction = _animActionCurrent;
            var progressSource = _progressSource;

            // 快照本次的插值参数，避免回调里读到后续调用改写过的字段
            float progressStart = _animProgressDampingStart;
            float progressTarget = _animProgressDampingTarget;
            bool isProgressLoop = _animProgressIsLoop;
            float deltaLoop = _animProgressDampingDeltaLoop;
            // 上一帧的补间参数，仅循环模式用
            float tPrev = 0f;

            // 走线性、由回调自行算进度：本处需要的不是缓动曲线，而是「循环模式下沿最短环绕路径插值」。
            // unscaled: false —— 原先协程用的是 Time.deltaTime（受 timeScale 影响），保持一致。
            // owner 传 this：组件销毁后补间自动作废。
            _animProgressDampingHandle = ToolkitTween.To(
                0f, 1f, dampingTime,
                t =>
                {
                    // 途中可能被别的动画盖住。也可能换了动作：补间到头那一帧会回调两次，第一次里停掉它也挡不住第二次
                    if (_animDataCurrent != animData || !IsDrivingAnim()) return;

                    float progressNew;
                    // 循环模式：沿最短环绕路径插值，然后规整到 [0,1]
                    if (isProgressLoop)
                    {
                        // 计算 新的进度值。只保留小数部分，将结果规整到 [0,1]。
                        progressNew = progressStart + deltaLoop * t;
                        progressNew -= Mathf.Floor(progressNew);
                    }
                    // 非循环模式：线性插值
                    else
                    {
                        // 计算 新的进度值。到 目标值 的线性插值。
                        progressNew = Mathf.Lerp(progressStart, progressTarget, t);
                    }

                    // 设置 动画进度值
                    animator.SetAnimProgress(trackIndex, progressNew);
                    SetLinkedAnimsProgress(progressNew);
                    // 更新 当前进度值。先记后加：加进度的回调里可能换了动作，之后再写会盖掉新动作的起点
                    float progressPrev = _animProgressDampingCurrent;
                    _animProgressDampingCurrent = progressNew;
                    CheckProgressTakeEffect(progressNew);
                    // 修改 进度条的值。上一句里外部可能停掉或换掉了动作，这份进度仍算给本动作
                    if (isProgressLoop)
                    {
                        // 进度绕回起点时，规整后的两个进度相减约为 ±1，会多算一整份。改用这一帧沿环绕路径走过的量。
                        float tDelta = t - tPrev;
                        tPrev = t;
                        ModifyProgressBarsValue(animAction, progressSource, deltaLoop * tDelta);
                    }
                    else
                    {
                        ModifyProgressBarsValue(animAction, progressSource, progressNew - progressPrev);
                    }
                },
                EToolkitEase.Linear, unscaled: false,
                onComplete: () => _animProgressDampingHandle = default,
                owner: this);
        }
        #endregion
        #endregion
        
        #region 动画动作 播放
        [Header("动作列表")]
        [Tooltip("动画动作播放器 类型：用于区分不同的 动画动作播放器类别。\n" +
                 "Operate 玩家操作：悬停铺开动作列表，玩家滚动选中一条后点击播放。\n" +
                 "ProgressBar 进度条控制：不接受玩家点击，由进度条驱动。\n" +
                 "Random 点击随机：悬停只显示点击提示、不铺开列表，点击时按权重随机抽一条播放。")]
        [SerializeField] private EAnimActionPlayerType animActionPlayerType;
        // 这里原本还有一个序列化的「动画动作 选择类型」字段，但全包无人读取——实际生效的是
        // ActionPlayConfig.animActionSelectType（由进度条配置给出，见 UIActionProgressBar），
        // 以及 PlayAnimActionByType 的入参。留着只会让人在 Inspector 上配了却不起作用，故删除。
        [Tooltip("显示点击提示：关掉后这个播放器的点击提示圈始终不显示，光标悬停时也不出现；动作列表、操作提示不受影响。\n" +
                 "给靠别的方式提示「这里能点」的播放器用，例如悬停时换光标图标的热区。")]
        [SerializeField] private bool showClickTip = true;
        [Tooltip("动画动作列表：包含的动画动作。")]
        [SerializeField] private AnimAction[] animActions;

        /// <summary>
        /// 是否显示点击提示圈。关掉后空闲与悬停都不显示；与管理器的「操作点」显示配置是两回事——
        /// 那个是玩家的全局开关，只管空闲时的常驻提示。
        /// </summary>
        public bool ShowClickTip => showClickTip;

        /// <summary>
        /// 动画动作播放器 类型。
        /// [Operate玩家操作 / ProgressBar进度条控制 / Random点击随机]。
        /// </summary>
        public EAnimActionPlayerType AnimActionPlayerType => animActionPlayerType;

        /// <summary>
        /// 本播放器是否接受玩家的点击操作。<see cref="EAnimActionPlayerType.Operate"/> 与
        /// <see cref="EAnimActionPlayerType.Random"/> 都接受，区别只在「播哪一条」由谁决定。
        /// </summary>
        public bool IsPlayerOperable =>
            animActionPlayerType == EAnimActionPlayerType.Operate ||
            animActionPlayerType == EAnimActionPlayerType.Random;

        /// <summary>
        /// 本播放器是否需要玩家在 动画动作列表 里挑一条。仅 <see cref="EAnimActionPlayerType.Operate"/> 需要——
        /// 随机模式点了就播、进度条模式根本不接受点击，两者的列表都不铺开。
        /// </summary>
        public bool IsAnimActionSelectable => animActionPlayerType == EAnimActionPlayerType.Operate;
        
        // 当前正在播放的 动画动作
        private AnimAction _animActionCurrent;

        /// <summary>
        /// 当前正在播放的动画动作；没有在播则为 <c>null</c>。
        ///
        /// <para>单次、拖拽、旋转、按压动作的完成回调执行时已经是 <c>null</c>；
        /// 循环动作回调之后还在播，仍是那一条。</para>
        ///
        /// <para>供 UI 层读取本次播放的操作类型与方向配置（动作列表 UI 的操作提示就靠它）。
        /// 本字段在起播的类型分派<b>之前</b>就已赋值，而 <c>PlayAnimAction</c> 只有走到最后才返回
        /// <c>true</c>——故调用方在「起播成功」分支里读到的必定是本次这一条。</para>
        /// </summary>
        public AnimAction AnimActionCurrent => _animActionCurrent;

        /// <summary>起播过几次。同一条动作重新起播，只看 <see cref="AnimActionCurrent"/> 分不出来。</summary>
        internal int PlayCount { get; private set; }

        // 当前动作加进度时用的来历。每次播放新建一份：停掉或换掉之后，先取出来的那份仍指着原来那次
        private ProgressSource _progressSource;

        // 一次播放所加进度的来历
        private sealed class ProgressSource
        {
            // 起播时的 AnimSimulatorManager.LoadVersion
            public int loadVersion;
            // 自动触发它的进度条。不是自动触发的为 null
            public UIActionProgressBar autoPlayBar;
        }

        /// <summary>由进度条在动作开始的回调里调用：这次播放是它自动触发的，加给它的进度不能再引出下一次。</summary>
        internal void MarkAutoPlayed(UIActionProgressBar progressBar) => _progressSource.autoPlayBar = progressBar;
        // 当前正在播放的 动画数据
        private AnimData _animDataCurrent;
        // 顺序播放时，当前的 动画动作索引
        private int _animActionIndexOrder;
        // 随机播放时，各动画动作 已播放次数（用于 randomTypePlayLimit 次数限制）
        private readonly Dictionary<AnimAction, int> _animActionRandomPlayCountMap = new Dictionary<AnimAction, int>();
        
        /// <summary>
        /// 获取 当前动画动作 的 轨道索引
        /// </summary>
        /// <returns></returns>
        private int GetCurrentAnimActionTrackIndex()
        {
            if (_animActionCurrent != null && _animActionCurrent.AnimTrack >= 0)
                // 使用 动画动作 指定的轨道
                return _animActionCurrent.AnimTrack;
            else
                // 使用默认轨道
                return AnimTrackDefault;
        }

        /// <summary>
        /// 播放 动画动作 通过类型
        /// </summary>
        /// <param name="selectType">选择类型。[Select选择/Order顺序/Random随机]</param>
        /// <param name="onActionComplete">动作完成的回调</param>
        /// <param name="onActionStart">动作开始的回调</param>
        /// <param name="canPlaySelected">仅「选择」类型：玩家挑中动作的那一刻再问一次能不能播，不能则不播</param>
        public void PlayAnimActionByType
        (
            EAnimActionSelectType selectType, 
            Action<AnimActionPlayer> onActionComplete = null,
            Action<AnimActionPlayer> onActionStart = null,
            Func<bool> canPlaySelected = null
        )
        {
            // 判断 选择类型
            switch (selectType)
            {
                // 选择
                case EAnimActionSelectType.Select:
                {
                    var manager = AnimSimulatorManager.Instance;
                    if (!manager)
                    {
                        AnimSimLog.Warn(this, "场景中没有 AnimSimulatorManager，无法打开动画动作列表。");
                        break;
                    }
                    // 替换 当前悬停的 动画动作播放器。强制设置为 允许操作。
                    manager.ReplaceAnimActionPlayer(this, true);
                    // 打开 动画动作列表 界面，等待玩家选择动作
                    manager.OpenCloseAnimActionList(this, true, true);
                    // 记下来，等玩家挑
                    _isSelecting = true;
                    _onSelectedComplete = onActionComplete;
                    _onSelectedStart = onActionStart;
                    _canPlaySelected = canPlaySelected;
                    break;
                }
                // 顺序
                case EAnimActionSelectType.Order:
                {
                    // 仅在 满足条件的动作 中 按顺序选择
                    var candidatesOrder = GetAnimActionsMeetConditions();
                    // 还不能播时不推进次序；动画播不出来的照样推进，免得次序卡死在那一条上
                    if (candidatesOrder.Count == 0 || !CanStartAnimAction()) break;
                    // 修正 越界的顺序索引
                    if (_animActionIndexOrder < 0 || _animActionIndexOrder >= candidatesOrder.Count)
                        _animActionIndexOrder = 0;
                    // 获取 当前顺序的动画动作
                    var animAction = candidatesOrder[_animActionIndexOrder];
                    // 更新 顺序播放 的当前索引
                    _animActionIndexOrder = (_animActionIndexOrder + 1) % candidatesOrder.Count;
                    // 播放 动画动作
                    PlayAnimAction(animAction, onActionComplete, onActionStart);
                    break;
                }
                // 随机
                case EAnimActionSelectType.Random:
                {
                    PlayRandomAnimAction(onActionComplete, onActionStart);
                    break;
                }
            }
        }

        #region 等玩家挑动作
        // 「选择」类型打开了列表、玩家还没挑。与平时的回调分开存，免得被别的动作用掉
        private bool _isSelecting;
        private Action<AnimActionPlayer> _onSelectedComplete;
        private Action<AnimActionPlayer> _onSelectedStart;
        private Func<bool> _canPlaySelected;

        /// <summary>是否由「选择」类型打开了列表，正等玩家挑动作。</summary>
        internal bool IsSelecting => _isSelecting;

        /// <summary>不再等玩家挑动作：已经挑了，或光标移开、列表关上、播了别的动作等。没在等时什么也不做。</summary>
        internal void CancelSelect()
        {
            if (!_isSelecting) return;
            _isSelecting = false;
            _onSelectedComplete = _onSelectedStart = null;
            _canPlaySelected = null;
            // 本来不接受点击的，只为挑这一次才放开
            if (!IsPlayerOperable) _isCanOperate = false;
        }

        /// <summary>光标没离开就不再等了：列表也回到平时悬停时的样子，本来不接受点击的收起。</summary>
        internal void CancelSelectAndResetList()
        {
            if (!_isSelecting) return;
            CancelSelect();
            var manager = AnimSimulatorManager.Instance;
            if (manager) manager.OpenCloseAnimActionList(this, IsPlayerOperable);
        }
        #endregion

        /// <summary>
        /// 随机播放一条 动画动作：在 满足条件的动作 中按权重抽样（含次数上限），抽中即播。
        ///
        /// <para>两条入口共用：进度条驱动的 <see cref="PlayAnimActionByType"/>（选择类型为 随机 时），
        /// 以及 <see cref="EAnimActionPlayerType.Random"/> 类型播放器的玩家点击。</para>
        /// </summary>
        /// <param name="onActionComplete">动作完成的回调</param>
        /// <param name="onActionStart">动作开始的回调</param>
        /// <returns>是否成功播放</returns>
        private bool PlayRandomAnimAction
        (
            Action<AnimActionPlayer> onActionComplete = null,
            Action<AnimActionPlayer> onActionStart = null
        )
        {
            // 仅在 满足条件的动作 中 按随机权重选择（含次数限制）
            var candidatesRandom = GetAnimActionsMeetConditions();
            var animActionRandom = SelectRandomAnimActionByWeight(candidatesRandom);
            if (animActionRandom == null) return false;

            // 播放 动画动作
            try
            {
                return PlayAnimAction(animActionRandom, onActionComplete, CountAndStart);
            }
            finally
            {
                // 次数用完等于又锁上了一条：起播途中不一定有通知，这里补一次。外部事件抛了异常的，次数也已经记上
                if (IsRandomLimitReached(animActionRandom)) AnimSimulatorManager.NotifyConditionInputsChanged();
            }

            // 播成了才会来。赶在外部的回调与事件之前累计 随机播放次数：它们可能停掉这一次、马上再抽一次
            void CountAndStart(AnimActionPlayer player)
            {
                _animActionRandomPlayCountMap.TryGetValue(animActionRandom, out int playedCount);
                _animActionRandomPlayCountMap[animActionRandom] = playedCount + 1;
                onActionStart?.Invoke(player);
            }
        }

        // 正在为新动作让位。此时旧动作的完成回调里再起播不成立，否则新旧两条会互相顶替
        private bool _isReplacingAnimAction;

        /// <summary>现在能否起播：本组件启用中、没有在为别的动作让位、已过最小间隔。</summary>
        private bool CanStartAnimAction()
            => isActiveAndEnabled && !_isReplacingAnimAction &&
               Time.time - _animActionStartTime >= playAnimActionIntervalTime;

        /// <summary>所属角色是否正隐藏着（退场后还没重新使用的也算）。这期间点不动，提示圈与动作列表也不显示。</summary>
        internal bool IsActorHiding => animator && animator.IsHiding;

        /// <summary>
        /// 进度条要自动触发时，是否得再等等：还不能起播、角色正隐藏着、正等玩家挑动作，或手上的动作没做完。
        /// <para>不会自己结束的不算没做完，否则永远等不到：循环的点击动作，以及不是玩家按下的拖拽、旋转、按压（没有人松手）。
        /// 其中按压会自己按到底，生效之前仍算没做完；轨道再也拿不回来的除外。</para>
        /// </summary>
        internal bool IsBusy
        {
            get
            {
                // 角色刚出现、还没应用初始状态时起播，会被随后应用的初始状态盖掉
                if (!CanStartAnimAction() || _isSelecting || IsActorHiding || animator && !animator.IsInitComplete) return true;
                if (_animActionCurrent == null) return false;
                switch (_animActionCurrent.actionOperationType)
                {
                    case EAnimActionOperationType.Click: return !_animActionCurrent.isLoop;
                    case EAnimActionOperationType.Press: return _isStartedByPlayer || !_isTakeEffectRaised && animator && animator.WillAnimContinue(_animDataCurrent);
                    default:                             return _isStartedByPlayer;
                }
            }
        }

        /// <summary>
        /// 播放 动画动作
        /// </summary>
        /// <param name="animAction">播放的 动画动作</param>
        /// <param name="onActionComplete">动作完成的回调</param>
        /// <param name="onActionStart">动作开始的回调</param>
        /// <returns>是否播成。主动画播不出来时返回 false：不加进度、不发「开始」与「生效」，传入的回调也不会来。</returns>
        private bool PlayAnimAction
        (
            AnimAction animAction, 
            Action<AnimActionPlayer> onActionComplete = null,
            Action<AnimActionPlayer> onActionStart = null
        )
        {
            if (animAction == null) return false;
            
            // 限制短时间内连续播放
            if (!CanStartAnimAction()) return false;

            if (!animator)
            {
                AnimSimLog.Warn(this, $"{gameObject.name} 的动画控制器 未设置。");
                return false;
            }
            
            // 名字写错的在停掉旧动作之前就拦下
            if (!animator.CheckAnimExists(animAction.ResolveAnimName())) return false;

            // 要赶在停旧动作之前记：它的完成回调里可能读档，那样触发本动作的代价不会算进新存档，收益也不能算
            var manager = AnimSimulatorManager.Instance;
            var progressSource = new ProgressSource { loadVersion = manager ? manager.LoadVersion : 0 };

            // 立即停止 当前正在播放的 动画动作。
            if (_animActionCurrent != null)
            {
                bool isSimulatorStarted = manager && manager.IsAnimSimulatorStarted;
                _isReplacingAnimAction = true;
                try { StopAnimActionImmediate(); }
                finally { _isReplacingAnimAction = false; }
                // 旧动作的完成回调里可能把本组件停用、或把角色销毁了
                if (!isActiveAndEnabled || !animator) return false;
                // 也可能结束了模拟器。本来就没开始的不管：外部可以在结束后自己播
                if (isSimulatorStarted && !(manager && manager.IsAnimSimulatorStarted)) return false;
            }
            // 清除 延迟停止 动画动作 的协程
            ClearCorDelayStopAnimAction();
            
            // 标记为正在播放 动画动作
            _isAnimActionPlaying = true;
            _isStartedByPlayer = false;
            _isTakeEffectRaised = false;
            _isDragSettling = _isDragSettlingToEnd = false;
            _dragCursorWorldPos = null;
            _dragPressWorldPos = null;
            // 记录 当前正在播放的 动画动作
            _animActionCurrent = animAction; 
            PlayCount++;
            _progressSource = progressSource;
            // 记录 当前正在播放的 动画数据
            _animDataCurrent = new AnimData
            (
                _animActionCurrent.ResolveAnimName(),
                GetCurrentAnimActionTrackIndex(),
                _animActionCurrent.isLoop,
                _animActionCurrent.isReverse,
                _animActionCurrent.clickModeAnimPlaySpeed,
                _animActionCurrent.startDelayTime,
                blendWeight: AnimTrackBlendWeight
            );
            // 联动动画：播放参数跟随主动画，只换动画名与轨道。每次 new 一份，基类以引用作身份标识。
            _linkedAnimDatasCurrent.Clear();
            if (_animActionCurrent.linkedAnims != null)
                foreach (var linked in _animActionCurrent.linkedAnims)
                    if (!string.IsNullOrEmpty(linked.animName))
                        _linkedAnimDatasCurrent.Add(new AnimData
                        (
                            linked.animName,
                            linked.AnimTrack,
                            _animActionCurrent.isLoop,
                            _animActionCurrent.isReverse,
                            _animActionCurrent.clickModeAnimPlaySpeed,
                            _animActionCurrent.startDelayTime,
                            blendWeight: AnimTrackBlendWeight
                        ));
            // 记录动作完成的回调
            _onActionCompleteEvent = onActionComplete;
            // 记录播放开始时间
            _animActionStartTime = Time.time;
            
            // 根据 动画动作的类型 处理不同的交互方式
            bool isPlayed = false;
            switch (_animActionCurrent.actionOperationType)
            {
                // 点击
                case EAnimActionOperationType.Click:
                    // 播放动画-普通模式
                    isPlayed = PlayAnimNormalMode();
                    break;
                // 拖拽
                case EAnimActionOperationType.Drag:
                    // 设置动画-拖拽模式。等待光标拖拽 控制 动画播放进度
                    isPlayed = SetAnimDragMode();
                    break;
                // 旋转
                case EAnimActionOperationType.Rotate:
                    // 设置动画-旋转模式。等待光标旋转 控制 动画播放进度
                    isPlayed = SetAnimRotateMode();
                    break;
                // 按压
                case EAnimActionOperationType.Press:
                    // 设置动画-按压模式。等待光标按压 控制 动画播放进度
                    isPlayed = SetAnimPressMode();
                    // 立刻播放 按压动画。动画进度会逐渐上升到100%。
                    if (isPlayed && _animActionCurrent == animAction) PlayAnimPressMode();
                    break;
            }

            // 主动画没播成（后端缺组件等，后端已警告）：撤回，当作没有播过
            if (!isPlayed)
            {
                _isAnimActionPlaying = false;
                ClearCurrentAnimAction();
                _onActionCompleteEvent = null;
                return false;
            }

            // 拖拽、旋转：轨道现在不归它的话，等拿到了补一次位置
            if (_animActionCurrent == animAction && (animAction.actionOperationType == EAnimActionOperationType.Drag ||
                                                     animAction.actionOperationType == EAnimActionOperationType.Rotate))
                _dragCatchUpCor = StartCoroutine(CorDragCatchUp());

            // 等玩家挑动作到此为止：挑的就是这一条，或者播了别的。赶在回调之前，回调里可能又打开一次
            CancelSelectAndResetList();
            
            // 触发 动作开始的回调
            onActionStart?.Invoke(this);
            // 点击一次加满。要赶在上面的回调（进度条在那里扣进度、记次数）之后：外部可能在升级时存档，
            // 先加后扣的话，存下的是经验已到手、代价还没付。回调里动作可能已被停掉，所以认这次的 animAction
            if (animAction.actionOperationType == EAnimActionOperationType.Click)
                ModifyProgressBarsValue(animAction, progressSource, 1f);

            var animData = _animDataCurrent;
            OnAnimActionStarted?.Invoke(this, animAction);
            // 点击开播即生效；拖拽、按压要等进度到头，见 CheckProgressTakeEffect。
            // 在「开始」事件里停掉或换掉的不生效；更早在加进度的回调里停掉的照样生效，所以认这次的 animAction
            if (animAction.actionOperationType == EAnimActionOperationType.Click && _animDataCurrent == animData)
                OnAnimActionTakeEffect?.Invoke(this, animAction);
            
            return true;
        }
        
        /// <summary>
        /// 停止 动画动作
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        private void StopAnimAction()
        {
            // 如果没有正在播放 动画动作，则直接返回
            if (!_isAnimActionPlaying)
                return;
            _isAnimActionPlaying = false;
            
            // 检查 当前正在播放的 动画动作 是否有效
            if (_animActionCurrent == null) return;
            // 根据 动画动作的类型 处理不同的停止方式
            switch (_animActionCurrent.actionOperationType)
            {
                // 点击
                case EAnimActionOperationType.Click:
                    // 单次播放完成后会自动停止，无需处理
                    // 若为循环播放模式，则需要 玩家播放其他动画动作 来停止当前动画。
                    break;
                // 拖拽
                case EAnimActionOperationType.Drag:
                    if (IsDragSettleAction(_animActionCurrent))
                    {
                        // 带结算的：按松手时光标拖到的进度定去向，结算完再停。已经在自动补完的不用管。
                        // 等起播延时、被别的动画盖住期间拖的没写进动画，按记下的光标位置算
                        float progress = _dragCursorWorldPos.HasValue ? GetDragProgress(_dragCursorWorldPos.Value)
                            : _animActionCurrent.isReverse ? 1f - _animProgressDampingTarget : _animProgressDampingTarget;
                        if (!_isDragSettling) StartDragSettle(progress >= _animActionCurrent.dragSettleThreshold);
                        break;
                    }
                    // 停止 当动画动作
                    StopAnimActionCheckDelayTime();
                    break;
                // 旋转
                case EAnimActionOperationType.Rotate:
                    // 停止 动画动作
                    StopAnimActionCheckDelayTime();
                    break;
                // 按压
                case EAnimActionOperationType.Press:
                    // 停止 Sp动画-按压模式
                    StopAnimPressMode();
                    break;
            }
        }
        
        /// <summary>
        /// 立即停止当前动作及其联动动画，循环动作与操作到一半的动作都会停。没有在播时什么也不做。
        /// </summary>
        public void StopCurrentAnimAction()
        {
            if (_animActionCurrent == null) return;
            _isAnimActionPlaying = false;
            StopAnimActionImmediate();
        }
        
        /// <summary>
        /// 动画全被清掉时：不循环的点击动作等不到播完的通知，当场结束。别的不会卡住，不动它们。
        /// 还会接着播的是刚在别的播放器的完成回调里起播的，也不动。
        /// </summary>
        private void OnAllAnimCleared()
        {
            if (_animActionCurrent != null && _animActionCurrent.actionOperationType == EAnimActionOperationType.Click &&
                !_animActionCurrent.isLoop && !animator.WillAnimContinue(_animDataCurrent))
                // 外部回调抛异常时，排在后面的播放器照样要收到通知
                try { StopCurrentAnimAction(); }
                catch (Exception e) { Debug.LogException(e, this); }
        }

        #region 动画动作 停止：快速连点保护，限制最小时长。
        /// <summary>
        /// 停止 动画动作
        /// </summary>
        private void StopAnimActionCheckDelayTime()
        {
            // 如果尚未开始播放（未调用 OnLeftClickDown），或最小时间已到，立即停止
            if (_animActionStartTime < 0f)
            {
                StopAnimActionImmediate();
                return;
            }

            // 清除 延迟停止 动画动作 的协程
            ClearCorDelayStopAnimAction();
            
            // 最小间隔的 剩余时间
            float remainTime = Mathf.Max(0f, playAnimActionIntervalTime - (Time.time - _animActionStartTime));
            // 延迟时间
            float delayTime = Mathf.Max(0f, stopAnimActionDelayTime);
            // 启动 延迟停止 动画动作 的协程
            _delayStopAnimActionCor = StartCoroutine(CorDelayStopAnimAction(remainTime + delayTime));
        }

        /// <summary>
        /// 延迟停止 动画动作
        /// </summary>
        /// <param name="delay"></param>
        /// <returns></returns>
        private IEnumerator CorDelayStopAnimAction(float delay)
        {
            yield return new WaitForSeconds(delay);
            _delayStopAnimActionCor = null;
            StopAnimActionImmediate();
        }
        
        /// <summary>
        /// 立即停止 动画动作
        /// </summary>
        private void StopAnimActionImmediate()
        {
            // 必须最先做：下面会把 _animActionCurrent / _animDataCurrent 置空，而按压、松开、进度阻尼、
            // 循环完成这几类每帧都在解引用它们。原先这里只停了「延迟停止」一条，于是
            // 「按着不放时切换到另一个动作」（PlayAnimAction 会先调本方法）必然抛空引用。
            StopAllAnimActionRoutines();

            if (animator)
            {
                // 停止动画。单次播放的联动动画可能已自行播完，此时 StopAnim 查不到它，什么也不做。
                animator.StopAnim(_animDataCurrent);
                foreach (var linkedData in _linkedAnimDatasCurrent)
                    animator.StopAnim(linkedData);
            }

            // 回调必须放在最后：回调里可能接着播下一个动作，状态没清干净的话会再走进本方法，无限递归
            ClearCurrentAnimAction();
            RaiseActionComplete();
        }

        /// <summary>清掉「当前动作」的全部记录。不停动画、不触发回调。</summary>
        private void ClearCurrentAnimAction()
        {
            _linkedAnimDatasCurrent.Clear();
            // 清除 当前正在播放的 动画动作
            _animActionCurrent = null;
            // 清除 当前正在播放的 动画数据
            _animDataCurrent = null;
            _isDragSettling = _isDragSettlingToEnd = false;
            // 重置计时
            _animActionStartTime = -1f;
        }

        /// <summary>触发 动作完成的回调。先摘下再调用，回调里接着播时登记的新回调才不会被清掉。</summary>
        private void RaiseActionComplete()
        {
            var onActionComplete = _onActionCompleteEvent;
            _onActionCompleteEvent = null;
            onActionComplete?.Invoke(this);
        }
        
        /// <summary>
        /// 清除 延迟停止 动画动作 的协程
        /// </summary>
        private void ClearCorDelayStopAnimAction() => KillCor(ref _delayStopAnimActionCor);

        /// <summary>
        /// 停止本播放器全部在途的协程与补间。
        ///
        /// <para>按压 / 松开 / 阻尼 / 循环完成 这几类都会逐帧解引用 <see cref="_animActionCurrent"/>
        /// 或 <see cref="_animDataCurrent"/>，所以必须在清空这两个字段之前先把它们停掉。</para>
        /// </summary>
        private void StopAllAnimActionRoutines()
        {
            KillCor(ref _delayStopAnimActionCor);
            KillCor(ref _corPlayAnimNormalModeIsLoopOnComplete);
            KillCor(ref _pressModeAnimPressCor);
            KillCor(ref _pressModeAnimReleaseCor);
            KillCor(ref _dragCatchUpCor);
            KillCor(ref _dragSettleCor);

            // 阻尼已改用 ToolkitTween，不再是协程
            _animProgressDampingHandle.Kill();
            _animProgressDampingHandle = default;
        }

        /// <summary>
        /// 停止一条协程并置空其句柄；句柄为空时什么也不做。
        ///
        /// <para>原先四处都写成 <c>try { StopCoroutine(...) } catch</c>——传入一个活着的
        /// <see cref="Coroutine"/> 句柄时 <c>StopCoroutine</c> 不会抛异常，那几个 catch 是无效防御，
        /// 反而掩盖了「句柄该不该置空」这件真正要紧的事。</para>
        /// </summary>
        private void KillCor(ref Coroutine cor)
        {
            if (cor == null) return;
            StopCoroutine(cor);
            cor = null;
        }
        #endregion
        
        /// <summary>
        /// 拖拽 动画动作
        /// </summary>
        /// <param name="cursorWorldPos">光标当前的世界坐标</param>
        private void DragAnimAction(Vector3 cursorWorldPos)
        {
            if (_animActionCurrent == null) return;
            
            switch (_animActionCurrent.actionOperationType)
            {
                // 点击
                case EAnimActionOperationType.Click:
                    break;
                // 拖拽
                case EAnimActionOperationType.Drag:
                    // 播放 Sp动画-拖拽模式
                    PlayAnimDragMode(cursorWorldPos);
                    break;
                // 旋转
                case EAnimActionOperationType.Rotate:
                    // 播放 Sp动画-旋转模式
                    PlayAnimRotateMode(cursorWorldPos);
                    break;
                // 按压
                case EAnimActionOperationType.Press:
                    break;
            }
        }
        
        #region 动画动作 获取与设置
        // 当前选中的 动画动作 索引
        private AnimAction _animActionSelected;
        
        /// <summary>
        /// 获取 满足条件的 动画动作 列表。
        ///
        /// <para>本方法是<b>纯查询</b>：只按当前状态求值，不登记任何回调。条件所依赖的输入发生变化时，
        /// 由 <see cref="AnimSimulatorManager.OnConditionInputsChanged"/> 统一广播，调用方收到后再查一次即可。
        /// 旧实现在这里顺带登记「条件满足后回调我」，两个列表 UI 同时使用时只有最后一个登记的收得到通知。</para>
        /// </summary>
        public List<AnimAction> GetAnimActionsMeetConditions()
        {
            List<AnimAction> animActionList = new List<AnimAction>();
            if (animActions == null) return animActionList;

            // 遍历所有 动画动作
            foreach (var animAction in animActions)
            {
                // 检查 是否满足所有条件
                if (animAction != null && animAction.CheckConditionsIsMet())
                    animActionList.Add(animAction);
            }

            return animActionList;
        }

        /// <summary>按指定的选择类型，现在有没有能播的动作：随机的还要排除次数用完的。</summary>
        internal bool HasPlayableAnimAction(EAnimActionSelectType selectType)
        {
            var candidates = GetAnimActionsMeetConditions();
            return selectType == EAnimActionSelectType.Random ? candidates.Exists(x => !IsRandomLimitReached(x)) : candidates.Count > 0;
        }

        // 是否已达随机播放次数上限（0 表示不限制）
        private bool IsRandomLimitReached(AnimAction animAction)
            => animAction.randomTypePlayLimit > 0 &&
               _animActionRandomPlayCountMap.TryGetValue(animAction, out int playedCount) &&
               playedCount >= animAction.randomTypePlayLimit;

        /// <summary>
        /// 从候选动作中 按随机权重 选择一个。
        /// 排除 已达随机播放次数上限（randomTypePlayLimit）的动作；按 randomTypeWeight 加权抽样。
        /// </summary>
        /// <param name="candidates">候选动画动作列表（一般为满足条件的动作）</param>
        /// <returns>选中的动画动作；无可用候选时返回 null</returns>
        private AnimAction SelectRandomAnimActionByWeight(List<AnimAction> candidates)
        {
            if (candidates == null || candidates.Count == 0) return null;

            // 过滤 已达次数上限的动作，并累计权重
            int totalWeight = 0;
            var picks = new List<AnimAction>();
            var weights = new List<int>();
            foreach (var candidate in candidates)
            {
                if (candidate == null || IsRandomLimitReached(candidate)) continue;
                // 权重最小为 0
                int weight = Mathf.Max(0, candidate.randomTypeWeight);
                picks.Add(candidate);
                weights.Add(weight);
                totalWeight += weight;
            }
            if (picks.Count == 0) return null;

            // 全部权重为 0，退化为 均匀随机
            if (totalWeight <= 0)
                return picks[UnityEngine.Random.Range(0, picks.Count)];

            // 加权随机：在 [0, totalWeight) 内取一点，落入对应权重区间
            int roll = UnityEngine.Random.Range(0, totalWeight);
            for (int i = 0; i < picks.Count; i++)
            {
                roll -= weights[i];
                if (roll < 0) return picks[i];
            }
            return picks[picks.Count - 1];
        }

        /// <summary>
        /// 设置 选中的动画动作
        /// </summary>
        /// <param name="animAction"></param>
        public void SetSelectedAnimAction(AnimAction animAction)
        {
            _animActionSelected = animAction;
        }
        
        /// <summary>
        /// 获取 光标向量 和 动作向量
        /// </summary>
        /// <param name="cursorWorldPos"></param>
        /// <param name="cursorDirWs"></param>
        /// <param name="actionDirWs"></param>
        /// <returns></returns>
        private bool GetCursorAndActionDirection(Vector3 cursorWorldPos, out Vector3 cursorDirWs, out Vector3 actionDirWs)
        {
            // 计算 光标向量
            // 计算从 中心点 到 光标 的向量，忽略Z轴。中心点 为AnimActionPlayer的世界位置
            cursorDirWs = cursorWorldPos - transform.position;
            
            // 计算 动作向量
            Quaternion actionDirRotationWs = Quaternion.Euler
            (
                _animActionCurrent.actionDirectionX, 
                _animActionCurrent.actionDirectionY, 
                _animActionCurrent.actionDirectionZ
            );
            // 动作向量 初始方向为 世界空间的Up方向。计算 旋转后的方向向量
            actionDirWs = (actionDirRotationWs * Vector3.up).normalized;
            // 计算 动作区域的半径 获取 动作向量 的 长度
            actionDirWs *= _animActionCurrent.actionRange * 0.5f;

            // 检查向量有效性
            if (cursorDirWs.sqrMagnitude < Mathf.Epsilon || actionDirWs.magnitude < Mathf.Epsilon)
                return false;
            else
                return true;
        }
        #endregion
        #endregion

        #region 进度条 关联
        /// <summary>
        /// 修改 进度条的值
        /// </summary>
        /// <param name="animAction">按哪条动作的配置修改。</param>
        /// <param name="progressSource">那次播放的来历。</param>
        /// <param name="progressValueModify">进度值的修改差值。</param>
        private void ModifyProgressBarsValue(AnimAction animAction, ProgressSource progressSource, float progressValueModify)
        {
            // 动作已被停止时 _animActionCurrent 为 null（StopAnimActionImmediate 会清掉它），
            // 而本方法有从协程与回调里调用的路径，两者未必与停止同帧。
            if (animAction == null) return;
            if (animAction.progressBarConfigs == null || animAction.progressBarConfigs.Length == 0)
                return;

            // 进度条由管理器统管，没有管理器则整段无从谈起。在循环外取一次并判空。
            var manager = AnimSimulatorManager.Instance;
            if (!manager) return;

            // 遍历所有 进度条 配置
            foreach (var progressBarConfig in animAction.progressBarConfigs)
            {
                // 逐条都要看：加上一条时外部可能就在回调里读了档
                if (progressSource.loadVersion != manager.LoadVersion) return;
                // 计算 本次变化值。变化值可以是负数。
                float valueModify = progressBarConfig.progressModifyValue * Mathf.Abs(progressValueModify);
                // 应用 进度变化值
                manager.ModifyProgressBars(progressBarConfig.progressName, valueModify, progressSource.autoPlayBar);
            }
        }
        #endregion
    }
    
    #region 枚举定义
    /// <summary>
    /// 动画动作播放器 类型。
    ///
    /// <para><b>新增类型请一律追加在末尾</b>：本枚举按 int 序列化，在中间插入会让既有预制体上配好的类型整体错位。</para>
    /// </summary>
    [Serializable]
    public enum EAnimActionPlayerType
    {
        /// <summary>
        /// 操作模式。
        /// 由玩家 手动操作。
        /// <para>光标悬停时铺开 动画动作列表，玩家滚动列表选中一条，点击播放选中的那条。</para>
        /// </summary>
        Operate,

        /// <summary>
        /// 进度条模式。
        /// 由进度条 进行操作。
        /// <para>不接受玩家的点击，光标悬停时也不显示 动画动作列表。</para>
        /// </summary>
        ProgressBar,

        /// <summary>
        /// 随机模式。
        /// 由玩家点击触发，播放哪一条由系统随机决定。
        /// <para>光标悬停时<b>只淡入点击提示、不铺开列表</b>；点击时从 满足解锁条件的动作 中按
        /// <c>randomTypeWeight</c> 加权随机抽一条播放（同样受 <c>randomTypePlayLimit</c> 次数上限约束）。
        /// 适合「这里可以点，但点出什么不由玩家挑」的轻交互。</para>
        /// </summary>
        Random,
    }
    
    /// <summary>
    /// 动画动作 播放类型。
    /// </summary>
    [Serializable]
    public enum EAnimActionPlayType
    {
        /// <summary>
        /// 自动播放。
        /// </summary>
        Auto,
        
        /// <summary>
        /// 手动播放。
        /// </summary>
        Manual,
    }
    
    /// <summary>
    /// 动画动作 选择类型。
    /// </summary>
    [Serializable]
    public enum EAnimActionSelectType
    {
        /// <summary>
        /// 选择播放。
        /// 由玩家 手动选择 播放 指定动作。
        /// </summary>
        Select,

        /// <summary>
        /// 顺序播放。
        /// 自动播放。按照 动作列表的顺序 依次播放。
        /// </summary>
        Order,

        /// <summary>
        /// 随机播放。
        /// 自动播放。从动作列表中 随机选择 一个动作进行播放。
        /// </summary>
        Random,
    }
    #endregion
    
    #region 类定义-动画动作
    /// <summary>
    /// 动作配置
    /// </summary>
    [Serializable]
    public class AnimAction
    {
        [Header("基础设置")] 
        [Tooltip("动作名称")] 
        public string actionName = "新动画动作";
#if UNITY_EDITOR
        [Tooltip("备注：仅用于编辑器查看。")] 
        public string comment;
#endif
        [Tooltip("UI中显示的动作名称：填纯文本；启用本地化后还可另选多语言条目，取不到时回退到纯文本。")]
        public TextValue uiDisplayActionName = new TextValue();
        [Tooltip("动作图标")] 
        public Sprite actionIcon;
        [Tooltip("动画轨道：用于不同类型的动画的区分。不同轨道的动画 可以同时播放。")]
        [SerializeField] private EAnimTrack animTrack;
        [Tooltip("动画子轨道：用于同一类型动画的区分。不同子轨道的动画 可以同时播放。"), Range(0, 9)]
        [SerializeField] private int animTrackSub;

        /// <summary>
        /// 动画轨道：主轨道 + 子轨道。
        /// </summary>
        public int AnimTrack
        {
            get
            {
                if (animTrack == EAnimTrack.None)
                    return -1;
                else
                    // 主轨道 * 10 + 子轨道，主轨道间隔10，子轨道0-9，保证不同 子轨道的动画 可以同时播放。
                    return (int)animTrack * 10 + animTrackSub; 
            }
        }
        
        [Header("动作设置")]
#if UNITY_EDITOR
        [Tooltip("显示Gizmos：在编辑器中显示相关Gizmos")]
        public bool showGizmos;
#endif
        [FormerlySerializedAs("actionType")] [Tooltip("动作类型：操作交互的类型")] 
        public EAnimActionOperationType actionOperationType = EAnimActionOperationType.Click;
        [Tooltip("动作的交互范围：拖拽行程的直径（单位：米）。它不是点击范围——点不点得到由 SphereCollider 决定。\n" +
                 "拖拽：沿动作方向从中心拖到球边缘（即行程的一半）时，动画进度涨到 100%。\n" +
                 "旋转：进度由转过的角度决定（见「允许的角度范围」），本值只需大于 0。\n" +
                 "点击 / 按压：不使用本值。")]
        public float actionRange = 2f;
        [Tooltip("动作交互方向 X轴：动作交互区域的朝向，X轴的旋转角度。(单位：度)"), Range(0f, 360f)]
        public float actionDirectionX;
        [Tooltip("动作交互方向 Y轴：动作交互区域的朝向，Y轴的旋转角度。(单位：度)"), Range(0f, 360f)]
        public float actionDirectionY;
        [Tooltip("动作交互方向 Z轴：动作交互区域的朝向，Z轴的旋转角度。(单位：度)"), Range(0f, 360f)]
        public float actionDirectionZ;
        
        [Header("动画设置")]
        [Tooltip("动画名称：在动画软件中制作时的名称。Spine 与 Live2D 使用相同的命名规则。")]
        public string animName;

        /// <summary>
        /// 解析实际要播放的动画名。未填写 <see cref="animName"/> 时返回 <c>null</c>。
        /// </summary>
        public string ResolveAnimName() => string.IsNullOrEmpty(animName) ? null : animName;

        [Tooltip("动画阻尼时间：用于平滑过渡动画变化的时间（秒）")]
        public float dampingTime = 0.06f;
        [Tooltip("是否 循环播放")]
        public bool isLoop;
        [Tooltip("是否 反向播放动画。")]
        public bool isReverse;
        [Tooltip("动画动作开始的延迟时间（秒）：在玩家操作后，等待一段时间 再开始播放动画。")]
        public float startDelayTime;

        [Tooltip("联动动画：与主动画同时起播、同时停止，各走各的轨道。\n" +
                 "用于把一个互动拆成「部位 + 躯干」等多条动画制作的场合。\n" +
                 "循环 / 反向 / 速度 / 延时跟随本动作；拖拽 / 旋转 / 按压时进度也同步写入。")]
        public LinkedAnim[] linkedAnims;

        /// <summary>
        /// 联动动画：随主动画一起起播、停止的另一条动画。
        /// </summary>
        [Serializable]
        public struct LinkedAnim
        {
            [Tooltip("动画名称：与主动画的「动画名称」规则相同。")]
            public string animName;
            [Tooltip("动画轨道：须与主动画的轨道不同，否则两者在同一轨道上互相顶替。")]
            public EAnimTrack animTrack;
            [Tooltip("动画子轨道。"), Range(0, 9)]
            public int animTrackSub;

            /// <summary>完整轨道号：主轨道 * 10 + 子轨道。</summary>
            public int AnimTrack => (int)animTrack * 10 + animTrackSub;
        }

        [Header("选择类型-随机")]
        [Tooltip("随机权重：当选择类型为 随机时，权重较高的动作被选择的概率更大。")]
        public int randomTypeWeight = 100;
        [Tooltip("限制播放次数：当选择类型为 随机时，限制动作的播放次数。0表示不限制。")]
        public int randomTypePlayLimit;
        
        [Header("点击模式 设置")]
        [Tooltip("动画播放速度：速度倍率。"), Range(0.01f, 3f)]
        public float clickModeAnimPlaySpeed = 1f;
        
        [Header("拖拽模式 设置")]
        [Tooltip("结算阈值：0 = 不结算，拉到头才生效，松手就原样结束（原有行为）。\n" +
                 "大于 0 时：进度达到阈值就自动补到头并生效；没到就松手的，自动退回起点后结束，不生效。\n" +
                 "勾了「结算时机」的，拖着的时候哪怕拖到了头也不生效，要等松手。"), Range(0f, 1f)]
        public float dragSettleThreshold;
        [Tooltip("结算时机：勾选 = 松手时才看进度够不够；不勾 = 拖过阈值立刻自动补完，不用等松手。结算阈值大于 0 时才有用。")]
        public bool dragSettleOnRelease;
        [Tooltip("结算速度：自动补完、退回时每秒走多少进度（1 = 一秒走完整段动画）。结算阈值大于 0 时才有用。"), Range(0.01f, 10f)]
        public float dragSettleSpeed = 1f;
        [Tooltip("从按下的位置起算：进度按光标相对按下位置、沿动作方向挪了多远来算，按在播放器的哪里都从起点开始。\n" +
                 "不勾 = 按光标到播放器中心的距离算（原有行为），按偏了进度会先跳一下。")]
        public bool dragFromPressPos;

        [Header("旋转模式 设置")]
        [Tooltip("允许的角度范围-最大值"), Range(1f, 360f)]
        public float rotateModeAngleRangeMax = 360f;
        [Tooltip("是否 逆时针方向旋转。")]
        public bool isAntiClockwise;
        
        [Header("按压模式 设置")]
        [Tooltip("按压模式。动画按压速度（倍率）。"), Range(0.01f, 3f)]
        public float pressModeAnimPressSpeed = 1f;
        [Tooltip("按压模式。动画松开速度（倍率）。"), Range(0.01f, 3f)]
        public float pressModeAnimReleaseSpeed = 1.5f;
        [Tooltip("按压模式。动画动作停止延迟时间（秒），按压松开后 等待一段时间 再停止动作。")]
        public float pressModeAnimActionStopDelay = 0.5f;
        
        #region 进度条 设置
        [Header("进度条 设置")]
        [Tooltip("进度条 配置组：动作关联的 进度条 配置组，对进度条 进行操作。")]
        public AnimActionProgressBarConfig[] progressBarConfigs;

        /// <summary>
        /// 动画动作 进度条 配置
        /// </summary>
        [Serializable]
        public struct AnimActionProgressBarConfig
        {
            [Tooltip("进度条 名称：对指定的进度条 进行操作。")]
            public string progressName;

            [Tooltip("进度条 修改值：完成一次动画动作，对进度条 进行增加或减少的值。")]
            public float progressModifyValue;
        }
        #endregion
        
        #region 条件 设置
        [Header("条件 设置")]
        [Tooltip("条件：全部满足时，本动作才会出现在 动画动作列表 中。留空即为无条件。")]
        [SerializeField] private ConditionExpression conditions = new ConditionExpression();

        /// <summary>
        /// 检查 条件 是否满足。
        ///
        /// <para>判定交给 toolkit 的条件系统（<see cref="ConditionEngine"/>），数据源由
        /// <see cref="AnimSimulatorManager"/> 以 <see cref="IAnimSimConditionSource"/> 提供。
        /// 空表达式视为「无条件」，直接通过。</para>
        ///
        /// <para><b>与 2.2.0 之前的差异</b>：旧实现只有「大于等于」一种比较、只能 AND、没有分组与取反；
        /// 且在参数解析失败 / 取不到管理器 / 查不到进度条时一律<b>判为满足</b>，配错名字的条件会静默失效。
        /// 现在这些情况一律判否。</para>
        /// </summary>
        public bool CheckConditionsIsMet()
        {
            if (conditions == null || conditions.IsEmpty) return true;

            var context = AnimSimulatorManager.ConditionContext;
            if (context == null)
            {
                AnimSimLog.Warn(nameof(AnimAction), $"'{actionName}' 配了条件，但场景中没有 AnimSimulatorManager，条件无从判定，按不满足处理。");
                return false;
            }

            return conditions.Evaluate(context).Passed;
        }
        #endregion
    }

    /// <summary>
    /// 动画动作 操作类型。
    /// 操作方式 建议与动画的表现相匹配。
    /// 例如，来回拖拽模拟 锯木头 的动作。
    /// </summary>
    [Serializable]
    public enum EAnimActionOperationType
    {
        /// <summary>
        /// 点击。
        /// 点击后，直接播放动画。
        /// </summary>
        Click,
        /// <summary>
        /// 拖拽。
        /// 沿着指定方向来回拖拽，作为动画播放的进度参数。
        /// </summary>
        Drag,
        /// <summary>
        /// 旋转。
        /// 绕指定中心拖拽旋转，作为动画播放的进度参数。
        /// </summary>
        Rotate,
        /// <summary>
        /// 按压。
        /// 长按时，动画进度涨到100%。松开时，动画进度落到0%。
        /// </summary>
        Press,
    }
    #endregion
}
