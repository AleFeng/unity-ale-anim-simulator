using System;
using System.Collections.Generic;
using Ale.Condition;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ale.AnimSimulatorSystem.Tests
{
    public class ExpCurveTests
    {
        private AnimSimulatorConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<AnimSimulatorConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        private static ExpCurveConfig Curve(int start, ExpCurveConfig.EExpCurveType type, int expBase, float rate)
            => new ExpCurveConfig { levelRangeStart = start, expCurveType = type, expBase = expBase, expGrowthRate = rate };

        private int Exp(int level, params ExpCurveConfig[] curves)
            => _config.GetExpForLevel(new LevelProgressBarConfig { expCurveConfigs = curves }, level);

        [Test]
        public void Linear() => Assert.AreEqual(160, Exp(2, Curve(0, ExpCurveConfig.EExpCurveType.Linear, 100, 20f)));

        [Test]
        public void Exponent() => Assert.AreEqual(90, Exp(2, Curve(0, ExpCurveConfig.EExpCurveType.Exponent, 10, 2f)));

        [Test]
        public void Segmented_PicksHighestStartNotAboveNextLevel()
        {
            var curves = new[]
            {
                Curve(5, ExpCurveConfig.EExpCurveType.Linear, 1000, 0f),
                Curve(2, ExpCurveConfig.EExpCurveType.Linear, 500, 0f),
            };
            Assert.AreEqual(500, Exp(0, curves), "都够不着时回退到起始值最小的一段");
            Assert.AreEqual(500, Exp(3, curves));
            Assert.AreEqual(1000, Exp(4, curves));
        }

        [Test]
        public void MissingConfig()
        {
            Assert.AreEqual(0, _config.GetExpForLevel(null, 1));
            Assert.AreEqual(0, Exp(1));
            _config.levelExpCurveConfigsDefault = new[] { Curve(0, ExpCurveConfig.EExpCurveType.Linear, 7, 0f) };
            Assert.AreEqual(7, Exp(1), "条目没配曲线时用默认曲线");
        }
    }

    public class TrackOrdinalTests
    {
        [Test]
        public void KeepsEnumOrder()
        {
            int previous = -1;
            foreach (EAnimTrack track in Enum.GetValues(typeof(EAnimTrack)))
            {
                int ordinal = AnimTrackOrdinal.OrdinalOfTrack((int)track * 10 + 9);
                Assert.Greater(ordinal, previous, track.ToString());
                previous = ordinal;
            }
        }

        [Test]
        public void OutOfEnum_StaysInRange()
        {
            foreach (int main in new[] { 100, 899, 901, 100000 })
            {
                int ordinal = AnimTrackOrdinal.OrdinalOfMainTrack(main);
                Assert.GreaterOrEqual(ordinal, AnimTrackOrdinal.CountInEnum);
                Assert.Less(ordinal, AnimTrackOrdinal.CountInEnum + AnimTrackOrdinal.SlotsOutOfEnum);
            }
            Assert.AreEqual(-1, AnimTrackOrdinal.OrdinalOfTrack(-1));
        }
    }

    public class ConditionEvaluatorTests : IAnimSimConditionSource, IConditionContext
    {
        public object Subject => null;
        public T GetService<T>() where T : class => this as T;

        public bool TryGetLevel(string progressName, out int level)
        {
            level = 3;
            return progressName == "bar";
        }

        public bool TryGetProgressValue(string progressName, out float value)
        {
            value = 50f;
            return progressName == "bar";
        }

        private bool Level(string progressName, long required)
        {
            var progress = new ConditionParam("progress", ConditionParamType.String);
            progress.SetString(progressName);
            var level = new ConditionParam("level", ConditionParamType.Int);
            level.SetInt(required);
            return new AnimSimLevelProgressEvaluator().Evaluate(new List<ConditionParam> { progress, level }, this);
        }

        private bool Value(string progressName, double required)
        {
            var progress = new ConditionParam("progress", ConditionParamType.String);
            progress.SetString(progressName);
            var value = new ConditionParam("value", ConditionParamType.Float);
            value.SetFloat(required);
            return new AnimSimProgressValueEvaluator().Evaluate(new List<ConditionParam> { progress, value }, this);
        }

        [Test]
        public void Level_MetNotMetUnknown()
        {
            Assert.IsTrue(Level("bar", 3));
            Assert.IsFalse(Level("bar", 4));
            Assert.IsFalse(Level("nope", 0));
        }

        [Test]
        public void ProgressValue_MetNotMetUnknown()
        {
            Assert.IsTrue(Value("bar", 50));
            Assert.IsFalse(Value("bar", 51));
            Assert.IsFalse(Value("nope", 0));
        }
    }
}
