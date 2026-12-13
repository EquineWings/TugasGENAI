using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        private const string PatternPalettePrefix = "Assets/Danmaku/Art/GameplayGenerated/Bullets/PatternPalette";

        [MenuItem("Danmaku/Apply Stage 1 Pattern Colors and Waves")]
        public static void ApplyStageOneDanmaku()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var scene = EditorSceneManager.OpenScene(StageOnePath);
            var hostile = scene.GetRootGameObjects().Single(root => root.name == "Enemy Bullet Pool").GetComponent<BulletPool>();
            var palette = AssetDatabase.LoadAssetAtPath<Material>(PatternPalettePrefix + ".mat");
            if (palette == null)
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(PatternPalettePrefix + ".shader");
                if (shader == null)
                    throw new InvalidOperationException("Missing Stage 1 pattern palette shader.");
                palette = new Material(shader) { name = "Pattern Palette" };
                AssetDatabase.CreateAsset(palette, PatternPalettePrefix + ".mat");
            }
            Assign(hostile, ("patternPalette", palette));

            // Copy only the updated formation data. Keep all assigned scene references and scheduler settings.
            var defaults = new GameObject("Stage 1 Wave Defaults") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var source = new SerializedObject(defaults.AddComponent<StageOneWaves>());
                var target = new SerializedObject(FindComponent<StageOneWaves>(scene));
                target.CopyFromSerializedProperty(source.FindProperty("wavePlan"));
                target.ApplyModifiedPropertiesWithoutUndo();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(defaults);
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save Stage 1 danmaku tuning.");
        }
    }
}
