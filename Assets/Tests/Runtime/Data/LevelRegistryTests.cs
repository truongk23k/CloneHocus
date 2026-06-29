using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Hocus.Runtime.Data;

namespace Hocus.Tests.Data
{
    [TestFixture]
    public sealed class LevelRegistryTests
    {
        private LevelRegistry _registry;
        private LevelData     _level1;   // ch1_lv001 — chapter 1, order 1
        private LevelData     _level2;   // ch1_lv002 — chapter 1, order 2
        private LevelData     _level3;   // ch2_lv001 — chapter 2, order 1

        [SetUp]
        public void SetUp()
        {
            _level1   = CreateLevelData("ch1_lv001", chapter: 1, orderInChapter: 1);
            _level2   = CreateLevelData("ch1_lv002", chapter: 1, orderInChapter: 2);
            _level3   = CreateLevelData("ch2_lv001", chapter: 2, orderInChapter: 1);
            _registry = CreateRegistry(new[] { _level1, _level2, _level3 });
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_registry);
            Object.DestroyImmediate(_level1);
            Object.DestroyImmediate(_level2);
            Object.DestroyImmediate(_level3);
        }

        // ── GetLevel(int) ─────────────────────────────────────────────────────

        [Test]
        public void GetLevel_ValidIndex_ReturnsCorrectLevel()
        {
            Assert.AreEqual(_level1, _registry.GetLevel(0));
            Assert.AreEqual(_level2, _registry.GetLevel(1));
            Assert.AreEqual(_level3, _registry.GetLevel(2));
        }

        [Test]
        public void GetLevel_InvalidIndex_ReturnsNull()
        {
            Assert.IsNull(_registry.GetLevel(-1),              "Negative index must return null.");
            Assert.IsNull(_registry.GetLevel(_registry.Count), "Index == Count must return null.");
        }

        // ── GetLevel(string) ──────────────────────────────────────────────────

        [Test]
        public void GetLevel_ById_ReturnsCorrectLevel()
        {
            LevelData result = _registry.GetLevel("ch1_lv002");

            Assert.AreEqual(_level2, result);
        }

        // ── GetNextLevel ──────────────────────────────────────────────────────

        [Test]
        public void GetNextLevel_MiddleLevel_ReturnsNext()
        {
            // _level2 is at index 1; the next registered level is _level3.
            LevelData next = _registry.GetNextLevel(_level2);

            Assert.AreEqual(_level3, next);
        }

        [Test]
        public void GetNextLevel_LastLevel_ReturnsNull()
        {
            // _level3 is the last entry — there is no following level.
            Assert.IsNull(_registry.GetNextLevel(_level3));
        }

        // ── GetLevelIndex ─────────────────────────────────────────────────────

        [Test]
        public void GetLevelIndex_ExistingLevel_ReturnsCorrectIndex()
        {
            Assert.AreEqual(0, _registry.GetLevelIndex(_level1));
            Assert.AreEqual(1, _registry.GetLevelIndex(_level2));
            Assert.AreEqual(2, _registry.GetLevelIndex(_level3));
        }

        // ── SortLevels ────────────────────────────────────────────────────────

        [Test]
        public void SortLevels_UnorderedInput_SortsCorrectly()
        {
            // Input order is intentionally wrong:
            //   levelA → ch2 ord1   (should end up last)
            //   levelB → ch1 ord2   (should end up second)
            //   levelC → ch1 ord1   (should end up first)
            LevelData levelA = CreateLevelData("ch2_lv001", chapter: 2, orderInChapter: 1);
            LevelData levelB = CreateLevelData("ch1_lv002", chapter: 1, orderInChapter: 2);
            LevelData levelC = CreateLevelData("ch1_lv001", chapter: 1, orderInChapter: 1);

            LevelRegistry registry = CreateRegistry(new[] { levelA, levelB, levelC });

            registry.SortLevels();

            Assert.AreEqual(levelC, registry.GetLevel(0), "ch1 ord1 must be first");
            Assert.AreEqual(levelB, registry.GetLevel(1), "ch1 ord2 must be second");
            Assert.AreEqual(levelA, registry.GetLevel(2), "ch2 must be last");

            Object.DestroyImmediate(registry);
            Object.DestroyImmediate(levelA);
            Object.DestroyImmediate(levelB);
            Object.DestroyImmediate(levelC);
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        /// <summary>
        /// Creates a <see cref="LevelData"/> ScriptableObject and populates its
        /// private serialized fields via <see cref="JsonUtility.FromJsonOverwrite"/>.
        /// JsonUtility accesses [SerializeField] fields by their field name — no
        /// reflection needed for scalar values.
        /// </summary>
        private static LevelData CreateLevelData(string id, int chapter, int orderInChapter)
        {
            var data = ScriptableObject.CreateInstance<LevelData>();
            JsonUtility.FromJsonOverwrite(
                $"{{\"_id\":\"{id}\",\"_chapter\":{chapter},\"_orderInChapter\":{orderInChapter}}}",
                data);
            return data;
        }

        /// <summary>
        /// Creates a <see cref="LevelRegistry"/> and injects <paramref name="levels"/>
        /// into its private <c>_levels</c> array via reflection.
        /// Reflection is used only here because JsonUtility cannot serialize
        /// ScriptableObject references by value.
        /// </summary>
        private static LevelRegistry CreateRegistry(LevelData[] levels)
        {
            var registry = ScriptableObject.CreateInstance<LevelRegistry>();
            typeof(LevelRegistry)
                .GetField("_levels", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(registry, levels);
            return registry;
        }
    }
}
