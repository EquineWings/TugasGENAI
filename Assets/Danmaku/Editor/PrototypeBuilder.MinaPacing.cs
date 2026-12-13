using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        [MenuItem("Danmaku/Apply Mina Pacing")]
        public static void ApplyMinaPacing()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var scene = EditorSceneManager.OpenScene(StageTwoPath);
            var data = new SerializedObject(FindComponent<MinaEncounter>(scene));
            data.FindProperty("slow").floatValue = .72f;
            data.FindProperty("stasis").floatValue = .36f;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the Stage 2 pacing update.");
        }
    }
}
