using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        private static bool ConfigureSangkara(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            GameObject boss = roots.Single(root => root.GetComponent<BossTarget>() != null);
            BulletPool playerShots = roots.Single(root => root.name == "Player Bullet Pool").GetComponent<BulletPool>();
            var player = roots.Single(root => root.GetComponent<DanmakuPlayerController>() != null);
            var controller = boss.GetComponent<SangkaraBossController>();
            if (controller != null)
            {
                var existing = new SerializedObject(controller);
                if (existing.FindProperty("phaseTwoAimLine").objectReferenceValue != null)
                    return false;

                var spellHp = existing.FindProperty("spellHealth");
                if (existing.FindProperty("aimMarker").objectReferenceValue == null && Mathf.Approximately(spellHp.floatValue, 250f))
                {
                    spellHp.floatValue = 540f;
                    existing.ApplyModifiedPropertiesWithoutUndo();
                }
                Assign(controller, ("playerShots", playerShots));
                Transform oldMarker = boss.transform.Find("Crown Spear Lock");
                if (oldMarker != null)
                    Object.DestroyImmediate(oldMarker.gameObject);
            }
            else
            {

                var game = roots.Single(root => root.GetComponent<GameManager>() != null);
                var hud = roots.Single(root => root.GetComponent<PrototypeHud>() != null).GetComponent<PrototypeHud>();
                controller = boss.AddComponent<SangkaraBossController>();
                boss.name = "Sangkara Boss";

                Assign(controller, ("health", boss.GetComponent<BossTarget>()), ("emitter", boss.GetComponent<BulletEmitter>()),
                    ("game", game.GetComponent<GameManager>()), ("skills", player.GetComponent<PlayerSkills>()),
                    ("upgrades", game.GetComponent<RunUpgrades>()), ("playerShots", playerShots));

                var spellBanner = HudText((RectTransform)hud.transform, "Spell Card", string.Empty, new Vector2(0, 284),
                    new Vector2(330, 50), 15);
                spellBanner.color = new Color32(255, 232, 167, 255);
                spellBanner.enabled = false;
                var outline = spellBanner.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color32(22, 17, 38, 255);
                outline.effectDistance = new Vector2(1f, -1f);
                Assign(hud, ("encounter", controller), ("spellBanner", spellBanner));

                var layout = roots.Single(root => root.GetComponent<SideHudLayout>() != null);
                var label = layout.transform.Find("Run Stats/Boss Health").GetComponent<Text>();
                label.fontSize = 15;
                label.text = "SANGKARA  ·  PHASE 1\nHP  300 / 300\nFeather Fan";
            }

            var visual = boss.transform.Find("BossVisual").GetComponent<SpriteRenderer>();
            Transform existingMarker = boss.transform.Find("Waltz Aim Marker");
            SpriteRenderer marker;
            if (existingMarker != null)
            {
                marker = existingMarker.GetComponent<SpriteRenderer>();
            }
            else
            {
                var core = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/FocusCore.png");
                marker = Draw("Waltz Aim Marker", core, new Color32(255, 205, 113, 255), 7, visual.sharedMaterial);
                marker.transform.SetParent(boss.transform, false);
                marker.transform.localScale = Vector3.one * 1.6f;
                marker.enabled = false;
            }

            var line = new GameObject("Crown Spear Direction").AddComponent<LineRenderer>();
            line.transform.SetParent(boss.transform, false);
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = 0.055f;
            line.endWidth = 0.025f;
            line.startColor = new Color32(255, 205, 113, 180);
            line.endColor = new Color32(255, 205, 113, 40);
            line.sharedMaterial = visual.sharedMaterial;
            line.sortingOrder = 7;
            line.enabled = false;
            Assign(controller, ("player", player.transform), ("aimMarker", marker), ("phaseTwoAimLine", line));

            var hostile = roots.Single(root => root.name == "Enemy Bullet Pool").GetComponent<BulletPool>();
            var serializedPool = new SerializedObject(hostile);
            var prewarmCount = serializedPool.FindProperty("prewarmCount");
            prewarmCount.intValue = Mathf.Max(prewarmCount.intValue, 160);
            serializedPool.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("Sangkara Step 3 scene configured.");
            return true;
        }
    }
}
