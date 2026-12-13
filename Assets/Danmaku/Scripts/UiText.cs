using TMPro;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku
{
    internal static class UiText
    {
        internal static void SetCopy(this MaskableGraphic graphic, string value)
        {
            if (graphic is TMP_Text tmp)
                tmp.text = value;
            else if (graphic is Text legacy)
                legacy.text = value;
        }
    }
}
