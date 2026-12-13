using System.Globalization;
using TMPro;
using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    public static class StageOneTypography
    {
        public const string UiFontName = "Crown UI";
        public const string DisplayFontName = "Crown Display";
        public const string NumberFontName = "Crown Numbers";
        public static readonly Color Gold = new Color32(251, 185, 84, 255);
        public static readonly Color Paper = new Color32(199, 220, 208, 255);

        public enum Role { Title, BossIntro, SpellTitle, Score, Primary, Secondary, Nameplate, Dialogue, Hint, Result }

        public static void Apply(TMP_Text label, TMP_FontAsset font, Role role)
        {
            label.font = font;
            label.fontSharedMaterial = font.material;
            label.enableAutoSizing = false;
            label.fontSize = role switch
            {
                Role.Title => 24f,
                Role.BossIntro => 15f,
                Role.SpellTitle => 17f,
                Role.Score => 13f,
                Role.Primary => 15f,
                Role.Secondary => 13f,
                Role.Nameplate => 16f,
                Role.Dialogue => 15f,
                Role.Hint => 12f,
                _ => 15f
            };
            label.characterSpacing = role is Role.Title or Role.BossIntro or Role.SpellTitle ? 1f : 0f;
            label.lineSpacing = role == Role.Dialogue ? 2f : role == Role.Score ? -4f : 0f;
            var flags = label.fontStyle & ~FontStyles.Bold;
            label.fontStyle = role is Role.Nameplate or Role.Primary ? flags | FontStyles.Bold : flags;
            if (role == Role.Dialogue)
                label.margin = new Vector4(5f, 3f, 5f, 1f);
            if (role is Role.Score or Role.Nameplate or Role.BossIntro)
                label.textWrappingMode = TextWrappingModes.NoWrap;
            if (role is Role.Nameplate or Role.BossIntro)
            {
                label.enableAutoSizing = true;
                label.fontSizeMin = role == Role.BossIntro ? 10f : 11f;
                label.fontSizeMax = label.fontSize;
            }
        }

        internal static string Score(long value)
        {
            string digits = value.ToString("D8", CultureInfo.InvariantCulture);
            int size = Mathf.Min(28, 280 / digits.Length);
            return $"<size=12>SCORE</size>\n<size={size}>{Number(digits)}</size>";
        }

        internal static string Number(string value) => $"<font=\"{NumberFontName}\">{value}</font>";

        internal static string Result(string heading, string details) =>
            $"<font=\"{DisplayFontName}\"><size=21><color=#FBB954>{heading}</color></size></font>\n{details}";
    }
}
