using System;
using System.Collections.Generic;
using System.Linq;
using Ale.Toolkit.Runtime;
using UnityEngine;
using UnityEngine.Serialization;

namespace Ale.AnimSimulatorSystem
{
    /// <summary>
    /// 动画角色。
    /// 不一定要是人形角色，可以是 洗衣机、摇摆的植物等 任何可执行动画 的对象。
    /// </summary>
    public class AnimActor : MonoBehaviour
    {
        [Header("动画设置")]
        // 面向基类编程：挂 SpineAnimator 还是 Live2DAnimator 由角色预制体决定，本类对后端无感。
        // FormerlySerializedAs 保住旧字段名 spineAnimator 上已配置的引用。
        [FormerlySerializedAs("spineAnimator")]
        [Tooltip("动画控制器：Spine Animator 或 Live2D Animator。留空时自动从自身或子物体查找。")]
        [SerializeField] private AnimatorBase animator;

        // 「初始状态」与「基础皮肤」自 2.1.2 起统一由 AnimatorBase 持有；本组件曾各存一份，
        // 那两个隐藏字段与配套的迁移入口已在 2.6.0 移除。


        /// <summary>
        /// 初始化完成 事件。上层若要在「皮肤已初始化」之后才下发指令，订阅本事件即可。
        ///
        /// <para><b>迟到订阅立即补发</b>：订阅时若已经完成初始化，只对<b>本次新增</b>的这个委托同步回调一次，
        /// 已在链上的其它委托不会被重复触发。</para>
        ///
        /// <para><b>幂等</b>：广播恰好一次。<c>Start</c> 每个组件实例只跑一次，
        /// <see cref="MarkInitComplete"/> 自身另有开关守卫。</para>
        ///
        /// <para>用 event 而非公开的 <c>Action</c> 属性：外部只能 <c>+=</c> / <c>-=</c>，
        /// 既不会用 <c>=</c> 把别人的订阅整条盖掉，也无法从外部代播。与
        /// <see cref="AnimatorBase.OnInitComplete"/> 同形。</para>
        /// </summary>
        public event Action<AnimActor> OnInitComplete
        {
            add
            {
                if (value == null) return;
                _onInitComplete += value;
                // 已完成初始化：只补发给本次新增的这一个委托
                if (_isInitComplete) value.Invoke(this);
            }
            remove => _onInitComplete -= value;
        }
        // 初始化完成 回调链
        private Action<AnimActor> _onInitComplete;

        /// <summary>是否已完成初始化：<c>Start</c> 应用完皮肤之后为 <c>true</c>。</summary>
        public bool IsInitComplete => _isInitComplete;

        // 动画组件也得初始化完：它可能比本组件晚。没完的由资产槽直接停用物体，激活后接着初始化
        internal bool IsReadyToFade => _isInitComplete && (!animator || animator.IsInitComplete);

        // 是否完成初始化
        private bool _isInitComplete;

        /// <summary>标记初始化完成并广播。幂等：只有第一次会广播。</summary>
        private void MarkInitComplete()
        {
            if (_isInitComplete) return;
            _isInitComplete = true;
            // 广播期间订阅者自我退订是安全的：Invoke 走的是取值瞬间那个不可变的委托实例
            _onInitComplete?.Invoke(this);
        }

#if UNITY_EDITOR
        private void Reset()
        {
            // 从自身 / 子树 / 父级链上获取动画控制器。多态查找天然认得两种后端，无需按宏分支。
            if (!animator) animator = AnimatorBase.FindFor(this);
        }
#endif

        private void Start()
        {
            // 初始化 皮肤
            InitSkin();

            // 初始状态由 AnimatorBase 自己在 Start 里应用，本组件不再插手
            // ——两处各应用一次会形成顺序未定义的竞争。

            // 广播 初始化完成
            MarkInitComplete();
        }

        #region 淡入淡出
        /// <summary>
        /// 淡入（恢复显示）。
        /// 有动画控制器则淡入被 FadeOut() 隐藏的那些模型；否则直接激活对象。
        /// </summary>
        public void FadeIn()
        {
            if (animator)
            {
                animator.ShowRenderers();
                return;
            }
            // 无淡入淡出，直接激活对象
            gameObject.SetActive(true);
        }

        /// <summary>
        /// 淡出（临时隐藏，不销毁）。
        /// 有动画控制器则淡出并禁用正在显示的全部模型，同时保留动画数据以便 FadeIn() 恢复；
        /// 否则直接非激活对象。
        /// </summary>
        public void FadeOut()
        {
            if (animator)
            {
                animator.HideRenderers();
                return;
            }
            // 无淡入淡出，直接非激活对象
            gameObject.SetActive(false);
        }
        #endregion

        #region 皮肤组管理
        [Header("皮肤组")]
        // 基础皮肤列表已移到 AnimatorBase（动画组件的 Inspector 上），本组件只管皮肤组。
        [Tooltip("皮肤组 列表：用于定义角色 可切换的皮肤组。")]
        [SerializeField] private AnimActorSkinGroup[] animActorSkinGroups;
        
        /// <summary>
        /// 皮肤组 列表
        /// </summary>
        public AnimActorSkinGroup[] AnimActorSkinGroups => animActorSkinGroups;
        
        /// <summary>
        /// 添加或移除 皮肤 回调。参数：是否添加、皮肤组、角色皮肤
        /// </summary>
        public Action<AnimActorSkinGroup, AnimActorSkin, bool> onSkinAddOrRemove;
        
        // 皮肤组:已选择皮肤 映射表
        private Dictionary<AnimActorSkinGroup, List<AnimActorSkin>> _skinGroupToSelectedSkinListMap = 
            new Dictionary<AnimActorSkinGroup, List<AnimActorSkin>>();
        
        /// <summary>
        /// 初始化 皮肤
        /// </summary>
        private void InitSkin()
        {
            // 初始化 皮肤组:已选择皮肤 映射表
            if (animActorSkinGroups != null && animActorSkinGroups.Length > 0)
            {
                foreach (var animActorSkinGroup in animActorSkinGroups)
                {
                    // 初始化 皮肤组:已选择皮肤 队列
                    List<AnimActorSkin> selectedSkinList;
                    if (_skinGroupToSelectedSkinListMap.TryGetValue(animActorSkinGroup, out selectedSkinList) == false)
                    {
                        selectedSkinList = new List<AnimActorSkin>();
                        _skinGroupToSelectedSkinListMap[animActorSkinGroup] = selectedSkinList;
                    }
                    
                    // 检查 是否必须选择皮肤，且 当前未选择任何皮肤
                    if (animActorSkinGroup.isMustSelectSkin &&
                        selectedSkinList.Count == 0 &&
                        animActorSkinGroup.animActorSkins != null &&
                        animActorSkinGroup.animActorSkins.Length > 0)
                    {
                        // 获取 默认皮肤：序号从1开始，钳制到有效范围 [1, Length]，避免 0/负数/越界
                        int defaultSkinIndex = Mathf.Clamp(animActorSkinGroup.defaultSkinNumber, 1, animActorSkinGroup.animActorSkins.Length) - 1;
                        AnimActorSkin defaultSkin = animActorSkinGroup.animActorSkins[defaultSkinIndex];
                        // 添加 皮肤
                        AddSkin(animActorSkinGroup, defaultSkin, false);
                    }
                }
            }
            
            // 基础皮肤由 AnimatorBase 自己在 Start 的 InitSkin 里应用，本组件不再推送
            // ——两处各设一次会互相覆盖，且顺序未定义。这里只需把上面添加的皮肤组默认皮肤刷出来。
            if (animator)
            {
                // 刷新 皮肤
                animator.RefreshSkin();
                // 所有皮肤添加完成后，可重新打包皮肤（Spine 专有优化）：
                // (animator as SpineAnimator)?.RepackedSkin();
            }
        }
        
        /// <summary>换回默认的穿着。</summary>
        internal void ResetSkin()
        {
            foreach (var pair in _skinGroupToSelectedSkinListMap)
                foreach (var animActorSkin in pair.Value.ToArray())
                    RemoveSkin(pair.Key, animActorSkin, false, true);
            InitSkin();
        }

        /// <summary>
        /// 检查 皮肤是否已选择
        /// </summary>
        /// <param name="animActorSkinGroup"></param>
        /// <param name="animActorSkin"></param>
        /// <returns></returns>
        public bool CheckIsSelectedSkin(AnimActorSkinGroup animActorSkinGroup, AnimActorSkin animActorSkin)
        {
            // 获取 皮肤组:已选择皮肤 列表
            if (_skinGroupToSelectedSkinListMap.TryGetValue(animActorSkinGroup, out var selectedSkinList) == false)
                return false;

            // 检查 皮肤是否已选择
            return selectedSkinList.Contains(animActorSkin);
        }
        
        /// <summary>
        /// 添加 皮肤
        /// </summary>
        /// <param name="animActorSkinGroup">添加到的皮肤组</param>
        /// <param name="animActorSkin">添加的角色皮肤</param>
        /// <param name="isRefresh">是否 立刻刷新</param>
        /// <returns>是否 成功添加</returns>
        public bool AddSkin(AnimActorSkinGroup animActorSkinGroup, AnimActorSkin animActorSkin, bool isRefresh = true)
        {
            // 获取 皮肤组:已选择皮肤 列表（不存在则懒创建，避免外部以未初始化的皮肤组调用时抛 KeyNotFoundException）
            if (!_skinGroupToSelectedSkinListMap.TryGetValue(animActorSkinGroup, out var selectedSkinList))
            {
                selectedSkinList = new List<AnimActorSkin>();
                _skinGroupToSelectedSkinListMap[animActorSkinGroup] = selectedSkinList;
            }
            // 检查 皮肤是否 未选择
            if (selectedSkinList.Contains(animActorSkin)) return false;
            
            // 检查 是否超过 皮肤选择数量上限
            if (animActorSkinGroup.skinSelectCountMax > 0)
            {
                // 超过上限时，移除 最早选择的 皮肤
                if (selectedSkinList.Count >= animActorSkinGroup.skinSelectCountMax)
                {
                    // 移除 最早选择的 皮肤
                    var removedSkin = selectedSkinList[0];
                    // 移除 动画播放器中的 皮肤。等待操作全部完成后 刷新。
                    RemoveSkin(animActorSkinGroup, removedSkin, false, true);
                }
            }
            
            // 记录到 皮肤组:已选择皮肤 列表
            selectedSkinList.Add(animActorSkin);
            
            // 添加皮肤到 动画播放器
            if (animator)
                animator.AddSkin(animActorSkin.skinName, isRefresh);
            // 调用 添加皮肤 回调
            onSkinAddOrRemove?.Invoke(animActorSkinGroup, animActorSkin, true);
            
            return true;
        }

        /// <summary>
        /// 移除 皮肤
        /// </summary>
        /// <param name="animActorSkinGroup">添加到的皮肤组</param>
        /// <param name="animActorSkin">添加的角色皮肤</param>
        /// <param name="isRefresh">是否 立刻刷新</param>
        /// <param name="isForce">是否 强制移除</param>
        public bool RemoveSkin
        (
            AnimActorSkinGroup animActorSkinGroup, 
            AnimActorSkin animActorSkin, 
            bool isRefresh = true, 
            bool isForce = false
        )
        {
            // 获取 皮肤组:已选择皮肤 列表。不存在则无可移除。
            if (!_skinGroupToSelectedSkinListMap.TryGetValue(animActorSkinGroup, out var selectedSkinList)) return false;
            // 检查 皮肤是否 已选择
            if (selectedSkinList.Contains(animActorSkin) == false) return false;
            
            // 检查 是否必须选择皮肤，且 当前仅选择了该皮肤
            if (isForce == false &&
                animActorSkinGroup.isMustSelectSkin &&
                selectedSkinList.Count == 1 &&
                selectedSkinList[0] == animActorSkin)
            {
                // 不允许移除
                return false;
            }
            
            // 从 皮肤组:已选择皮肤 列表 移除
            selectedSkinList.Remove(animActorSkin);
            
            // 从 动画播放器中 移除皮肤
            if (animator)
                animator.RemoveSkin(animActorSkin.skinName, isRefresh);
            // 调用 移除皮肤 回调
            onSkinAddOrRemove?.Invoke(animActorSkinGroup, animActorSkin, false);
            
            return true;
        }
        #endregion
        
        #region 存档与加载
        /// <summary>
        /// 加载 数据：存档里提到的皮肤组换成存档记录的皮肤，没提到的组保持原样。
        /// <para>记录里已经删掉的皮肤名会跳过；必选组一个都找不回来时，该组保持原样。</para>
        /// </summary>
        /// <param name="animActorSaveData">存档数据</param>
        public void LoadData(AnimActorSaveData animActorSaveData)
        {
            if (animActorSkinGroups == null) return;

            bool isChanged = false;
            // 加载 皮肤组:已选择皮肤 映射表
            foreach (var skinGroupToSelectedSkinNameList in animActorSaveData.skinGroupToSelectedSkinMap)
            {
                // 查找 皮肤组
                var skinGroupName = skinGroupToSelectedSkinNameList.Key;
                var animActorSkinGroup = Array.Find(animActorSkinGroups,
                    group => group.skinGroupName == skinGroupName);
                var savedSkinNames = skinGroupToSelectedSkinNameList.Value;
                if (animActorSkinGroup?.animActorSkins == null || savedSkinNames == null) continue;

                // 按存档的顺序查找 角色皮肤
                var savedSkins = new List<AnimActorSkin>();
                foreach (var savedSkinName in savedSkinNames)
                {
                    var animActorSkin = Array.Find(animActorSkinGroup.animActorSkins,
                        skin => skin.skinName == savedSkinName);
                    if (animActorSkin != null) savedSkins.Add(animActorSkin);
                }
                if (savedSkins.Count == 0 && animActorSkinGroup.isMustSelectSkin) continue;

                if (_skinGroupToSelectedSkinListMap.TryGetValue(animActorSkinGroup, out var selectedSkinList))
                {
                    // 相同就不动：脱下重穿会打乱各组之间的叠加顺序
                    if (selectedSkinList.SequenceEqual(savedSkins)) continue;
                    foreach (var animActorSkin in selectedSkinList.ToArray())
                        RemoveSkin(animActorSkinGroup, animActorSkin, false, true);
                }
                foreach (var animActorSkin in savedSkins)
                    AddSkin(animActorSkinGroup, animActorSkin, false);
                isChanged = true;
            }

            if (isChanged && animator) animator.RefreshSkin();
        }
        
        /// <summary>
        /// 保存 数据
        /// </summary>
        public AnimActorSaveData SaveData()
        {
            AnimActorSaveData animActorSaveData = new AnimActorSaveData();
            
            // 保存 皮肤组:已选择皮肤名称 列表 映射表
            Dictionary<string, string[]> skinGroupToSelectedSkinListNameMap = new Dictionary<string, string[]>();
            foreach (var skinGroupToSelectedSkin in _skinGroupToSelectedSkinListMap)
            {
                // 皮肤组 名称
                var animActorSkinGroupName = skinGroupToSelectedSkin.Key;
                // 记录 皮肤组:已选择皮肤名称 列表
                var selectedSkinNameList = skinGroupToSelectedSkin.Value;
                skinGroupToSelectedSkinListNameMap[animActorSkinGroupName.skinGroupName] = 
                    Array.ConvertAll(selectedSkinNameList.ToArray(), skin => skin.skinName);
            }
            animActorSaveData.skinGroupToSelectedSkinMap = skinGroupToSelectedSkinListNameMap;

            return animActorSaveData;
        }
        #endregion
    }
    
    #region 类定义-角色皮肤
    /// <summary>
    /// 角色皮肤组
    /// </summary>
    [Serializable]
    public class AnimActorSkinGroup
    {
        [Tooltip("皮肤组 名称")]
        public string skinGroupName;
        [Tooltip("皮肤组 图标:页签上显示的图标。例如，衣服、裤子、饰品等皮肤组的图标。")]
        public Sprite skinGroupIcon;
        [Tooltip("皮肤选择 最大数量：同时可应用的皮肤 最大数量，0则不限制。例如，饰品的皮肤组，可以同时选择多个饰品皮肤。")] 
        public int skinSelectCountMax = 1;
        [Tooltip("必须选择皮肤：是否 必须选择 至少一个皮肤。例如，眼睛的皮肤组，必须选择一个眼睛皮肤。")]
        public bool isMustSelectSkin;
        [Tooltip("默认皮肤序号：在必须选择皮肤时，默认选择的皮肤序号。从1开始计数。")]
        public int defaultSkinNumber = 1;
        [Tooltip("皮肤列表")]
        public AnimActorSkin[] animActorSkins;
    }
    
    /// <summary>
    /// 角色皮肤 数据定义
    /// </summary>
    [Serializable]
    public class AnimActorSkin
    {
        // 皮肤名对 Spine 与 Live2D 使用相同的命名规则；下拉选择由 Editor 程序集的 Drawer 按后端提供。
        [Tooltip("皮肤: 在动画软件中制作时的名称，用于指定皮肤。有文件夹路径时，一般使用 '/' 进行分隔。")]
        [AnimSkinName] public string skinName;
        [Tooltip("UI中显示的皮肤名称：填纯文本；启用本地化后还可另选多语言条目，取不到时回退到纯文本。")]
        public TextValue uiDisplaySkinName = new TextValue();
        [Tooltip("皮肤图片")]
        public Sprite skinImage;
    }
    #endregion
    
    #region 类定义-角色数据
    /// <summary>
    /// 角色 存档数据
    /// </summary>
    public class AnimActorSaveData
    {
        /// <summary>
        /// 皮肤组名称:已选择皮肤名称 映射表
        /// </summary>
        public Dictionary<string, string[]> skinGroupToSelectedSkinMap =
            new Dictionary<string, string[]>();
    }
    #endregion
}