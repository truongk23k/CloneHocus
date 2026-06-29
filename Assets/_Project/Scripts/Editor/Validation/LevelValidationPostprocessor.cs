using UnityEditor;
using UnityEngine;
using Hocus.Runtime.Data;

namespace Hocus.Editor.Validation
{
    /// <summary>
    /// Runs <see cref="LevelValidator"/> automatically whenever a
    /// <see cref="LevelData"/> asset is imported (created or saved).
    /// <list type="bullet">
    ///   <item>Fatal errors are logged via <see cref="Debug.LogError"/>.</item>
    ///   <item>Warnings (prefix <c>"Warning: "</c>) are logged via <see cref="Debug.LogWarning"/>.</item>
    ///   <item>Clicking a console entry selects the offending asset in the Project window.</item>
    ///   <item>The save is never blocked — validation is advisory only.</item>
    /// </list>
    /// </summary>
    public sealed class LevelValidationPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            foreach (string path in importedAssets)
            {
                // Skip non-.asset files early — avoids loading overhead on every
                // texture, script, or prefab that passes through the pipeline.
                if (!path.EndsWith(".asset")) continue;

                var levelData = AssetDatabase.LoadAssetAtPath<LevelData>(path);
                if (levelData == null) continue;

                ValidateAndLog(levelData, path);
            }
        }

        private static void ValidateAndLog(LevelData levelData, string assetPath)
        {
            var validator = new LevelValidator();
            var messages  = validator.Validate(levelData);

            foreach (string message in messages)
            {
                // Warnings carry the "Warning: " prefix set by LevelValidator.
                if (message.StartsWith("Warning: "))
                    Debug.LogWarning($"[LevelValidator] {assetPath}: {message}", levelData);
                else
                    Debug.LogError($"[LevelValidator] {assetPath}: {message}", levelData);
            }
        }
    }
}
