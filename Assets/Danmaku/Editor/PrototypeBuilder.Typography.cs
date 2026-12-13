using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Role = CrownOfFeathers.Danmaku.StageOneTypography.Role;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        private const string StageFonts = "Assets/Danmaku/Art/Typography/Resources/Fonts & Materials";
        private const string SourceFonts = "Assets/Danmaku/Fonts/";
        private const string PreviousUi = "Stage One UI";

        [MenuItem("Danmaku/Apply Crown Typography")]
        public static void ApplyCrownTypography()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var uiSource = LoadSourceFont("PixelifySans-VariableFont_wght.ttf");
            var previous = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(StageFonts + "/" + PreviousUi + ".asset");
            var ui = StageFont(StageOneTypography.UiFontName, uiSource, 32, previous ?? TMP_Settings.defaultFontAsset);
            var display = StageFont(StageOneTypography.DisplayFontName, LoadSourceFont("PressStart2P-Regular.ttf"), 32, ui);
            var numbers = StageFont(StageOneTypography.NumberFontName, LoadSourceFont("Silkscreen-Regular.ttf"), 32, ui);
            UseTabularDigits(numbers);
            AssetDatabase.SaveAssets();

            foreach (string path in new[] { MenuPath, StageOnePath, StageTwoPath })
            {
                var scene = EditorSceneManager.OpenScene(path);
                var roots = scene.GetRootGameObjects();
                var labels = roots.SelectMany(root => root.GetComponentsInChildren<TMP_Text>(true)).ToArray();
                foreach (var label in labels)
                    SetTypeFace(label, ui);
                foreach (var label in roots.SelectMany(root => root.GetComponentsInChildren<Text>(true)))
                    label.font = uiSource;

                if (path == MenuPath)
                {
                    var title = labels.Single(label => label.name == "Title");
                    SetTypeFace(title, display);
                    title.fontSize = 52f;
                    title.characterSpacing = 2f;
                    title.lineSpacing = -6f;
                    title.text = title.text.Replace("<size=50>", "<size=42>");
                    var controls = labels.Single(label => label.name == "Heading");
                    SetTypeFace(controls, display);
                    controls.fontSize = 29f;
                    controls.characterSpacing = 2f;
                    labels.Single(label => label.name == "Subtitle").characterSpacing = 6f;
                }
                else
                {
                    var hud = new SerializedObject(FindComponent<PrototypeHud>(scene));
                    StageOneTypography.Apply(BoundText(hud, "scoreLabel"), ui, Role.Score);
                    var attack = BoundText(hud, "spellBanner");
                    FitOneLine(attack, 7.5f, 12f);

                    var dialogue = new SerializedObject(FindComponent<DialoguePresenter>(scene));
                    StageOneTypography.Apply(BoundText(dialogue, "speaker"), ui, Role.Nameplate);
                    StageOneTypography.Apply(BoundText(dialogue, "body"), ui, Role.Dialogue);
                    dialogue.FindProperty("bossIntroFont").objectReferenceValue = display;
                    dialogue.ApplyModifiedPropertiesWithoutUndo();

                    var feedback = new SerializedObject(FindComponent<StageOneCombatFeedback>(scene));
                    var spell = BoundText(feedback, "spellTitle");
                    StageOneTypography.Apply(spell, display, Role.SpellTitle);
                    FitOneLine(spell, 9f, 17f);

                    var title = labels.Single(label => label.name == "Title");
                    StageOneTypography.Apply(title, display, Role.Title);
                    string titleCopy = title.text.Replace($"<font=\"{PreviousUi}\">", $"<font=\"{StageOneTypography.UiFontName}\">");
                    if (!titleCopy.Contains("<font=", StringComparison.Ordinal))
                    {
                        int newline = titleCopy.IndexOf('\n');
                        if (newline >= 0)
                            titleCopy = titleCopy.Insert(newline + 1,
                                $"<font=\"{StageOneTypography.UiFontName}\"><size=19><color=#C7DCD0>") + "</color></size></font>";
                    }
                    title.text = titleCopy;

                    var result = new SerializedObject(FindComponent<StageResultsView>(scene));
                    var heading = BoundText(result, "heading");
                    SetTypeFace(heading, display);
                    heading.fontSize = 32f;
                    heading.characterSpacing = 2f;
                    var score = BoundText(result, "score");
                    SetTypeFace(score, numbers);
                    score.fontSize = 37f;
                    score.fontStyle &= ~FontStyles.Bold;
                }

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save typography in " + path);
            }
        }

        private static TMP_Text BoundText(SerializedObject owner, string field) =>
            (TMP_Text)owner.FindProperty(field).objectReferenceValue;

        private static void SetTypeFace(TMP_Text label, TMP_FontAsset font)
        {
            label.font = font;
            label.fontSharedMaterial = font.material;
        }

        private static void FitOneLine(TMP_Text text, float minimum, float maximum)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = minimum;
            text.fontSizeMax = maximum;
            text.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static TMP_Text ConvertLabel(GameObject target)
        {
            if (target.TryGetComponent(out TextMeshProUGUI alreadyConverted))
                return alreadyConverted;
            var legacy = target.GetComponent<Text>();
            string copy = legacy.text;
            bool visible = legacy.enabled;
            UnityEngine.Object.DestroyImmediate(legacy);
            var label = target.AddComponent<TextMeshProUGUI>();
            label.text = copy;
            label.enabled = visible;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private static Font LoadSourceFont(string filename) =>
            AssetDatabase.LoadAssetAtPath<Font>(SourceFonts + filename) ??
            throw new InvalidOperationException("Missing licensed font at " + SourceFonts + filename);

        private static void UseTabularDigits(TMP_FontAsset font)
        {
            var digits = "0123456789".Select(digit => font.characterLookupTable[digit].glyph).ToArray();
            float width = digits.Max(glyph => glyph.metrics.horizontalAdvance);
            foreach (var glyph in digits)
            {
                var metrics = glyph.metrics;
                float shift = Mathf.Round((width - metrics.horizontalAdvance) * .5f);
                glyph.metrics = new GlyphMetrics(metrics.width, metrics.height, metrics.horizontalBearingX + shift,
                    metrics.horizontalBearingY, width);
            }
            EditorUtility.SetDirty(font);
        }

        private static TMP_FontAsset StageFont(string name, Font source, int size, TMP_FontAsset fallback)
        {
            string path = StageFonts + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null)
                return existing;

            var font = TMP_FontAsset.CreateFontAsset(source, size, 3, GlyphRenderMode.RASTER_HINTED,
                1024, 1024, AtlasPopulationMode.Dynamic, enableMultiAtlasSupport: false);
            if (font == null)
                throw new InvalidOperationException("Unity could not create a TMP atlas from " + source.name);
            font.name = name;
            var coverage = new List<uint>();
            for (uint cp = 0x20; cp <= 0x7e; cp++)
                coverage.Add(cp);
            for (uint cp = 0xa0; cp <= 0x17f; cp++)
                coverage.Add(cp);
            coverage.AddRange(new uint[] { 0x2010, 0x2011, 0x2013, 0x2014, 0x2018, 0x2019,
                0x201c, 0x201d, 0x2022, 0x2026, 0x2032, 0x2033, 0x2212, 0x25a1 });
            font.TryAddCharacters(coverage.ToArray());
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            if (!font.HasCharacters("ABCabc0123456789"))
                throw new InvalidOperationException("Could not bake basic characters from " + source.name);

            font.atlasTexture.name = name + " Atlas";
            font.atlasTexture.filterMode = FilterMode.Point;
            font.atlasTexture.wrapMode = TextureWrapMode.Clamp;
            font.material.name = name + " Material";
            AssetDatabase.CreateAsset(font, path);
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            EditorUtility.SetDirty(font);
            return font;
        }
    }
}
