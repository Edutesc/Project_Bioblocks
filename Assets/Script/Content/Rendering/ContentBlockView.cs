using TMPro;
using UnityEngine;

namespace BioBlocks.Content
{
    [RequireComponent(typeof(RectTransform))]
    public abstract class ContentBlockView : MonoBehaviour
    {
        public abstract float Layout(float width);

        protected static void SetText(TextMeshProUGUI label, string value, ContentStyleConfig style,
            float size, Color color)
        {
            if (style.font) label.font = style.font;
            label.fontSize = size;
            label.color = color;
            label.lineSpacing = style.lineSpacing;
            label.enableAutoSizing = false;
            label.raycastTarget = false;
            label.text = value;
        }

        protected static float Fit(TextMeshProUGUI label, float width, float top)
        {
            float height = Mathf.Ceil(label.GetPreferredValues(label.text, width, Mathf.Infinity).y);
            Place(label.rectTransform, width, height, top);
            return height;
        }

        internal static void Place(RectTransform rect, float width, float height, float top)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = Vector2.down * top;
        }
    }
}
