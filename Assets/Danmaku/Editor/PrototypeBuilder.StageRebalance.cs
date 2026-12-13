using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        private static bool ConfigureStageWaveRebalance(Scene scene)
        {
            var pool = scene.GetRootGameObjects().Select(root => root.GetComponent<SmallEnemyPool>())
                .Single(component => component != null);
            var serialized = new SerializedObject(pool);
            if (serialized.FindProperty("featherSpritePrefab").objectReferenceValue != null)
                return false;

            var material = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            var sprite = MakeSmallEnemy("Feather Sprite", SmallEnemy.Kind.FeatherSprite, "Guardian",
                new Color32(150, 233, 255, 255), 0.62f, 5f, 2.75f, 3f, material);
            TuneEnemy(sprite, 2.75f, 3f, 0.95f, 1);
            TuneEnemy((SmallEnemy)serialized.FindProperty("featherWispPrefab").objectReferenceValue, 1.7f, 2.1f, 1.65f, 2);
            TuneEnemy((SmallEnemy)serialized.FindProperty("crownSentinelPrefab").objectReferenceValue, 2f, 1.05f, 0.48f, 2);
            TuneEnemy((SmallEnemy)serialized.FindProperty("royalFeatherPrefab").objectReferenceValue, 1.95f, 2.3f, 1.45f, 2);

            var waves = pool.GetComponent<StageOneWaves>();
            if (new SerializedObject(waves).FindProperty("wavePlan").arraySize != 5)
                throw new InvalidOperationException("The Stage 1 formation plan must contain five waves.");

            Assign(pool, ("featherSpritePrefab", sprite));
            Debug.Log("Stage 1 wave rebalance configured.");
            return true;
        }

        private static void TuneEnemy(SmallEnemy enemy, float speed, float interval, float initialDelay, int maxVolleys)
        {
            var tuning = new SerializedObject(enemy);
            tuning.FindProperty("moveSpeed").floatValue = speed;
            tuning.FindProperty("shotInterval").floatValue = interval;
            tuning.FindProperty("initialShotDelay").floatValue = initialDelay;
            tuning.FindProperty("maxVolleys").intValue = maxVolleys;
            tuning.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
