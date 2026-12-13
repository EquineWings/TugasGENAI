using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        [MenuItem("Danmaku/Apply Stage 1 Combat Feedback")]
        public static void ApplyStageOneCombatFeedback()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene scene = EditorSceneManager.OpenScene(StageOnePath);
            BindStageOneCombatFeedback(scene);
            SaveStageOneArt(scene);
        }

        private static void BindStageOneCombatFeedback(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            var root = roots.SingleOrDefault(item => item.name == "Stage 1 Combat Feedback") ??
                new GameObject("Stage 1 Combat Feedback");
            if (!root.TryGetComponent(out StageOneCombatFeedback feedback))
                feedback = root.AddComponent<StageOneCombatFeedback>();

            var controller = FindComponent<DanmakuPlayerController>(scene);
            var player = new SerializedObject(controller);
            var marker = (GameObject)player.FindProperty("focusMarker").objectReferenceValue;
            var visual = (SpriteRenderer)player.FindProperty("body").objectReferenceValue;
            ReplaceAtExistingSize(marker.GetComponent<SpriteRenderer>(), GameplaySprite("VFX/focus_marker_luminous"));
            var focus = ArtLayer(controller.transform, "Focus Aura", visual, 1);
            focus.sprite = GameplaySprite("VFX/focus_aura");
            focus.color = new Color(1f, 1f, 1f, .57f);
            focus.transform.localScale = Vector3.one * 1.8f;
            focus.enabled = false;

            var grace = ArtLayer(controller.transform, "Guardian's Grace Aura", visual, 1);
            grace.sprite = GameplaySprite("VFX/grace_shield");
            grace.color = new Color(1f, 1f, 1f, .63f);
            grace.transform.localScale = Vector3.one * 2.6f;
            grace.enabled = false;

            var playfield = roots.Single(item => item.name == "Playfield").GetComponent<SpriteRenderer>();
            var chrono = ArtLayer(root.transform, "Chrono Field Tint", playfield, -4);
            chrono.sprite = playfield.sprite;
            chrono.transform.position = playfield.transform.position;
            chrono.transform.localScale = playfield.transform.localScale;
            chrono.color = new Color(.26f, .69f, .76f, .10f);
            chrono.enabled = false;

            var hud = (RectTransform)FindComponent<PrototypeHud>(scene).transform;
            var title = hud.Find("Spell Activation Title")?.GetComponent<TMP_Text>() ??
                CreateArcadeText(hud, TMP_Settings.defaultFontAsset, "Spell Activation Title", string.Empty, 17f,
                    new Color32(251, 185, 84, 255));
            PlaceFieldHeader(title.rectTransform, hud, 259f, new Vector2(420f, 24f));
            title.alignment = TextAlignmentOptions.Center;
            title.enabled = false;

            var boss = FindComponent<SangkaraBossController>(scene);
            var midboss = FindComponent<SangkaraMidboss>(scene);
            Shader silhouette = AssetDatabase.LoadAssetAtPath<Shader>(GameplayArtPath + "VFX/CombatSilhouette.shader");
            if (silhouette == null)
                throw new InvalidOperationException("Missing combat flash shader.");
            Assign(feedback, ("game", FindComponent<GameManager>(scene)), ("upgrades", FindComponent<RunUpgrades>(scene)),
                ("skills", FindComponent<PlayerSkills>(scene)), ("shooter", FindComponent<PlayerShooter>(scene)),
                ("detector", FindComponent<GrazeDetector>(scene)), ("enemies", FindComponent<SmallEnemyPool>(scene)),
                ("focusMarker", marker), ("mainBoss", boss), ("midboss", midboss),
                ("mainVisual", BossVisual(boss)), ("midVisual", BossVisual(midboss)), ("playerVisual", visual),
                ("focusAura", focus), ("graceAura", grace), ("chronoTint", chrono), ("spellTitle", title),
                ("silhouetteShader", silhouette), ("muzzle", GameplaySprite("VFX/muzzle_flash")),
                ("impact", GameplaySprite("VFX/player_impact_spark")), ("burst", GameplaySprite("VFX/enemy_burst_particle")),
                ("pulse", GameplaySprite("VFX/graze_ring")), ("featherArc", GameplaySprite("VFX/nova_feather_arc")),
                ("phaseSpark", GameplaySprite("VFX/royal_sparkle")));
        }

        private static SpriteRenderer BossVisual(Component actor) =>
            actor.GetComponentsInChildren<SpriteRenderer>(true).Single(renderer => renderer.name == "BossVisual");
    }
}
