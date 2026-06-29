using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hocus.Runtime.Data
{
    /// <summary>
    /// Single source of truth for all <see cref="LevelData"/> assets in the game.
    /// Provides ordered access and sequential navigation between levels.
    /// Populate and sort this asset via the Level Editor tool (P6).
    /// </summary>
    [CreateAssetMenu(fileName = "LevelRegistry", menuName = "Hocus/Level Registry", order = 1)]
    public sealed class LevelRegistry : ScriptableObject
    {
        [Tooltip("All levels in play order. Use 'Sort Levels' from the context menu after adding entries.")]
        [SerializeField] private LevelData[] _levels = Array.Empty<LevelData>();

        // Cached static delegate — avoids one allocation per SortLevels() call.
        private static readonly Comparison<LevelData> LevelComparison = CompareLevelData;

        // ── Properties ────────────────────────────────────────────────────────

        /// <summary>
        /// All registered levels in sorted play order.
        /// The returned reference is the internal array — do not cast and mutate.
        /// </summary>
        public IReadOnlyList<LevelData> Levels => _levels;

        /// <summary>Total number of registered levels.</summary>
        public int Count => _levels != null ? _levels.Length : 0;

        // ── Queries ───────────────────────────────────────────────────────────

        /// <summary>
        /// Returns the level at <paramref name="index"/>, or <c>null</c> if out of range.
        /// O(1).
        /// </summary>
        public LevelData GetLevel(int index)
        {
            if (_levels == null || index < 0 || index >= _levels.Length) return null;
            return _levels[index];
        }

        /// <summary>
        /// Finds the first level whose <see cref="LevelData.Id"/> matches
        /// <paramref name="levelId"/>.
        /// Returns <c>null</c> if not found. O(n) linear scan.
        /// </summary>
        public LevelData GetLevel(string levelId)
        {
            if (_levels == null || string.IsNullOrEmpty(levelId)) return null;

            for (int i = 0; i < _levels.Length; i++)
            {
                LevelData level = _levels[i];
                if (level != null && level.Id == levelId) return level;
            }

            return null;
        }

        /// <summary>
        /// Returns the level immediately after <paramref name="currentLevel"/>
        /// in registry order, or <c>null</c> if it is the last level.
        /// Returns <c>null</c> if <paramref name="currentLevel"/> is not found.
        /// O(n).
        /// </summary>
        public LevelData GetNextLevel(LevelData currentLevel)
        {
            int index = GetLevelIndex(currentLevel);
            if (index < 0 || index >= Count - 1) return null;
            return _levels[index + 1];
        }

        /// <summary>
        /// Returns the zero-based index of <paramref name="levelData"/>
        /// in the registry, or <c>-1</c> if not found.
        /// Uses reference equality. O(n).
        /// </summary>
        public int GetLevelIndex(LevelData levelData)
        {
            if (_levels == null || levelData == null) return -1;

            for (int i = 0; i < _levels.Length; i++)
            {
                if (_levels[i] == levelData) return i;
            }

            return -1;
        }

        // ── Sorting ───────────────────────────────────────────────────────────

        /// <summary>
        /// Sorts <see cref="Levels"/> in-place: chapter ascending,
        /// then <see cref="LevelData.OrderInChapter"/> ascending.
        /// Call from the Level Editor tool after modifying the array.
        /// Mark the asset dirty with <c>EditorUtility.SetDirty</c> afterward
        /// to persist the new order to disk.
        /// </summary>
        [ContextMenu("Sort Levels")]
        public void SortLevels()
        {
            if (_levels == null || _levels.Length < 2) return;
            Array.Sort(_levels, LevelComparison);
        }

        // ── Private ───────────────────────────────────────────────────────────

        private static int CompareLevelData(LevelData a, LevelData b)
        {
            if (a == null && b == null) return 0;
            if (a == null) return 1;   // push nulls to end
            if (b == null) return -1;

            int chapterCompare = a.Chapter.CompareTo(b.Chapter);
            if (chapterCompare != 0) return chapterCompare;

            return a.OrderInChapter.CompareTo(b.OrderInChapter);
        }
    }
}
