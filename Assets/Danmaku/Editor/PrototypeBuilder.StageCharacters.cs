using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        private const string CharacterSprites = Root + "/Sprites/Character/";

        [MenuItem("Danmaku/Repair Stage 1 Portraits")]
        public static void RepairStagePortraits()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            // Load the existing Sprite sub-assets. Nadia's portraits currently use cropped slices.
            Sprite neutral = LoadPortrait("Nadia/spr_MC_neutral");
            Sprite smile = LoadPortrait("Nadia/spr_MC_smile");
            Sprite surprised = LoadPortrait("Nadia/spr_MC_surprised");
            Sprite worried = LoadPortrait("Nadia/spr_MC_worried");
            Sprite himeNeutral = LoadPortrait("HimeSama/spr_boss1_neutral");
            Sprite himeSpeaking = LoadPortrait("HimeSama/spr_boss1_open mouth");
            Sprite himeAngry = LoadPortrait("HimeSama/spr_boss1_angry");
            Sprite himeFlustered = LoadPortrait("HimeSama/spr_boss1_flustered");

            Scene stage = EditorSceneManager.OpenScene(StageOnePath);
            StageOneFlow flow = FindComponent<StageOneFlow>(stage);
            Assign(flow, ("nadiaNeutral", neutral), ("nadiaSmile", smile), ("nadiaSurprised", surprised),
                ("nadiaWorried", worried));
            var data = new SerializedObject(flow);
            RestoreMissingPortraits(data, "midbossIntro", himeAngry, neutral, himeFlustered);
            RestoreMissingPortraits(data, "preBoss", himeSpeaking, smile, himeNeutral, smile);
            RestoreMissingPortraits(data, "closing", himeNeutral, smile, himeFlustered);
            RestoreMissingPortraits(data, "ending", worried, neutral);
            data.ApplyModifiedPropertiesWithoutUndo();

            var presenter = new SerializedObject(FindComponent<DialoguePresenter>(stage));
            LayoutPortrait((Image)presenter.FindProperty("leftPortrait").objectReferenceValue, neutral, -82f);
            LayoutPortrait((Image)presenter.FindProperty("rightPortrait").objectReferenceValue, himeNeutral, 82f);
            EditorSceneManager.MarkSceneDirty(stage);
            if (!EditorSceneManager.SaveScene(stage))
                throw new InvalidOperationException("Could not save the repaired Stage 1 portraits.");
        }

        private static Sprite LoadPortrait(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(CharacterSprites + name + ".png").OfType<Sprite>().Single();

        private static void RestoreMissingPortraits(SerializedObject data, string field, params Sprite[] sprites)
        {
            SerializedProperty array = data.FindProperty(field);
            if (array.arraySize != sprites.Length)
                throw new InvalidOperationException($"Portrait mapping needs review for {field}.");
            for (int i = 0; i < sprites.Length; i++)
            {
                var portrait = array.GetArrayElementAtIndex(i).FindPropertyRelative("portrait");
                if (portrait.objectReferenceValue == null)
                    portrait.objectReferenceValue = sprites[i];
            }
        }

        private static void LayoutPortrait(Image image, Sprite sprite, float x)
        {
            SetPortrait(image, sprite, new Vector2(150f, 165f));
            var frame = (RectTransform)image.transform.parent;
            frame.anchoredPosition = new Vector2(x, 174f);
            image.enabled = true;
            image.gameObject.SetActive(true);
        }

        [MenuItem("Danmaku/Integrate Stage 1 Characters")]
        public static void IntegrateStageCharacters()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Sprite neutral = ImportPortrait("Nadia/spr_MC_neutral");
            Sprite smile = ImportPortrait("Nadia/spr_MC_smile");
            Sprite surprised = ImportPortrait("Nadia/spr_MC_surprised");
            Sprite worried = ImportPortrait("Nadia/spr_MC_worried");
            Sprite himeNeutral = ImportPortrait("HimeSama/spr_boss1_neutral");
            Sprite himeSpeaking = ImportPortrait("HimeSama/spr_boss1_open mouth");
            Sprite himeAngry = ImportPortrait("HimeSama/spr_boss1_angry");
            Sprite himeFlustered = ImportPortrait("HimeSama/spr_boss1_flustered");

            Scene stage = EditorSceneManager.OpenScene(StageOnePath);
            StageOneFlow flow = FindComponent<StageOneFlow>(stage);
            Assign(flow, ("nadiaNeutral", neutral), ("nadiaSmile", smile), ("nadiaSurprised", surprised),
                ("nadiaWorried", worried));
            var data = new SerializedObject(flow);
            const string Nadia = "Nadia Pramesti";
            const string Hime = "Hime-sama";
            WriteLines(data, "midbossIntro",
                (Hime, "Berhenti! Siapa yang berani menyusup ke gerbang kerajaan?", himeAngry),
                (Nadia, "Nadia Pramesti. Aku menyelidiki hawa dingin dari barat. Mau lihat surat tugasku?", neutral),
                (Hime, "Su-surat? Tak perlu! Penyusup harus lulus ujian Hime-sama!", himeFlustered));
            WriteLines(data, "preBoss",
                (Hime, "Gerbang ini tanggung jawabku. Kalau aku lalai, pengangkatanku sebagai putri bisa batal!", himeSpeaking),
                (Nadia, "Calon putri yang rajin, ya. Tapi desa-desa di barat sudah mulai membeku.", smile),
                (Hime, "Aku tahu. Karena itulah aku tak boleh lengah. Buktikan kau sanggup melewati gerbang ini!", himeNeutral),
                (Nadia, "Baiklah. Setelah itu, boleh kita bicara tanpa saling melempar bulu?", smile));
            WriteLines(data, "closing",
                (Hime, "Baiklah, aku mengaku kalah. Gerbang kubuka. Selidiki dari mana dingin itu datang.", himeNeutral),
                (Nadia, "Terima kasih, Hime-sama. Boleh kutulis di laporanku bahwa calon putri membantu penyelidikan?", smile),
                (Hime, "T-tulis yang penting saja! Dan hati-hati. Embun bekunya makin tebal ke arah barat.", himeFlustered));
            WriteLines(data, "ending",
                (Nadia, "Makin jauh ke barat, makin dingin. Napasku sudah beruap, padahal matahari masih tinggi.", worried),
                (Nadia, "Aku lanjut. Semoga desa berikutnya masih punya perapian yang menyala.", neutral));
            data.ApplyModifiedPropertiesWithoutUndo();

            var presenter = new SerializedObject(FindComponent<DialoguePresenter>(stage));
            SetPortrait((Image)presenter.FindProperty("leftPortrait").objectReferenceValue, neutral,
                new Vector2(92f, 94f));
            SetPortrait((Image)presenter.FindProperty("rightPortrait").objectReferenceValue, himeNeutral,
                new Vector2(84f, 90f));
            EditorSceneManager.MarkSceneDirty(stage);
            if (!EditorSceneManager.SaveScene(stage))
                throw new InvalidOperationException("Could not save the Stage 1 dialogue.");

            Scene menu = EditorSceneManager.OpenScene(MenuPath);
            Image illustration = menu.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Image>(true))
                .Single(image => image.name == "Character Illustration Slot");
            illustration.sprite = neutral;
            illustration.preserveAspect = true;
            EditorSceneManager.MarkSceneDirty(menu);
            if (!EditorSceneManager.SaveScene(menu))
                throw new InvalidOperationException("Could not save the Main Menu portrait.");
            Debug.Log("PASS Imported all eight portraits and saved Stage 1 dialogue and Main Menu illustration.");
        }

        private static T FindComponent<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

        private static void SetPortrait(Image image, Sprite sprite, Vector2 size)
        {
            image.sprite = sprite;
            image.preserveAspect = true;
            image.rectTransform.sizeDelta = size;
            ((RectTransform)image.transform.parent).sizeDelta = size + Vector2.one * 8f;
        }

        private static Sprite ImportPortrait(string name)
        {
            string path = CharacterSprites + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException("Missing portrait " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = GameManager.PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path) ??
                throw new InvalidOperationException("Unable to load portrait " + path);
        }

        private static void WriteLines(SerializedObject data, string field,
            params (string speaker, string text, Sprite portrait)[] lines)
        {
            SerializedProperty array = data.FindProperty(field);
            array.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                var line = array.GetArrayElementAtIndex(i);
                line.FindPropertyRelative("speaker").stringValue = lines[i].speaker;
                line.FindPropertyRelative("side").enumValueIndex = (int)(lines[i].speaker == "Hime-sama"
                    ? DialoguePresenter.Side.Right : DialoguePresenter.Side.Left);
                line.FindPropertyRelative("text").stringValue = lines[i].text;
                line.FindPropertyRelative("portrait").objectReferenceValue = lines[i].portrait;
            }
        }
    }
}
