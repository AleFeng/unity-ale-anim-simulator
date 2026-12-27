using System;
using System.Collections.Generic;

namespace Ale.AnimSimulatorSystem
{
    /// <summary>
    /// 整体存档数据。由 <see cref="AnimSimulatorManager.SaveData"/> 导出、<see cref="AnimSimulatorManager.LoadData"/> 读回。
    /// <para>⚠️ 字段名就是玩家存档里的键，改名会让旧存档读不回来。只用列表与基本类型，<c>JsonUtility</c> 能直接序列化。</para>
    /// </summary>
    [Serializable]
    public class AnimSimulatorSaveData
    {
        /// <summary>每条等级进度条。</summary>
        public List<LevelProgressBarData> levelProgressBars = new List<LevelProgressBarData>();
        /// <summary>每条动作进度条。</summary>
        public List<ActionProgressBarData> actionProgressBars = new List<ActionProgressBarData>();
        /// <summary>每个出现过的角色。</summary>
        public List<ActorData> actors = new List<ActorData>();

        /// <summary>等级进度条 数据</summary>
        [Serializable]
        public class LevelProgressBarData
        {
            /// <summary>进度条名称。</summary>
            public string progressName;
            /// <summary>等级。</summary>
            public int level;
            /// <summary>当前这一级已有的经验。</summary>
            public float exp;
        }

        /// <summary>动作进度条 数据</summary>
        [Serializable]
        public class ActionProgressBarData
        {
            /// <summary>进度条名称。</summary>
            public string progressName;
            /// <summary>进度值。</summary>
            public float progressValue;
            /// <summary>各条动作播放配置已播放的次数，按 <see cref="ActionProgressBarConfig.actionPlayConfigs"/> 的先后排列。</summary>
            public List<int> actionPlayedCounts = new List<int>();
        }

        /// <summary>角色 数据</summary>
        [Serializable]
        public class ActorData
        {
            /// <summary>角色预制体的名称。</summary>
            public string actorName;
            /// <summary>各皮肤组的穿着。</summary>
            public List<SkinGroupData> skinGroups = new List<SkinGroupData>();
        }

        /// <summary>皮肤组 数据</summary>
        [Serializable]
        public class SkinGroupData
        {
            /// <summary>皮肤组名称。</summary>
            public string skinGroupName;
            /// <summary>已选择的皮肤名称，按选择的先后排列。</summary>
            public List<string> skinNames = new List<string>();
        }
    }
}
