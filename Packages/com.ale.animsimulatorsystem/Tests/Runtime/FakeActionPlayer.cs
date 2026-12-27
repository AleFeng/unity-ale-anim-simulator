using System.Reflection;
using UnityEngine;

namespace Ale.AnimSimulatorSystem.Tests
{
    /// <summary>在角色（一般是假角色）上搭一个动作播放器。场景里没有管理器，只会多一条注册失败的警告。</summary>
    public static class FakeActionPlayer
    {
        /// <summary>两次起播的最小间隔与停止延迟都设为 0，免得测试干等。</summary>
        public static AnimActionPlayer Create(AnimatorBase animator, params AnimAction[] actions)
        {
            var go = new GameObject("FakeActionPlayer");
            go.SetActive(false);
            go.transform.SetParent(animator.transform);
            var player = go.AddComponent<AnimActionPlayer>();
            Set(player, "actionPlayerName", "fake");
            Set(player, "animator", animator);
            Set(player, "animActions", actions);
            Set(player, "playAnimActionIntervalTime", 0f);
            Set(player, "stopAnimActionDelayTime", 0f);
            go.SetActive(true);
            return player;
        }

        /// <summary>写播放器的私有序列化字段。</summary>
        public static void Set(AnimActionPlayer player, string field, object value)
            => typeof(AnimActionPlayer).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, value);
    }
}
