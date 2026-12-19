using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BioBlocks.Content
{
    public sealed class ImageBlockView : ContentBlockView
    {
        [SerializeField] private Image image;
        [SerializeField] private TextMeshProUGUI caption;
        private float fraction;
        private float gap;

        public void Bind(ContentBlock block, ContentStyleConfig style, Sprite sprite)
        {
            fraction = block.widthPercent / 100;
            gap = style.captionSpacing;
            image.sprite = sprite;
            image.preserveAspect = true;
            image.gameObject.SetActive(sprite != null);
            string description = block.caption;
            if (!sprite)
                description = string.IsNullOrWhiteSpace(block.alternativeText)
                    ? "Imagem indisponível" : block.alternativeText;
            caption.gameObject.SetActive(!string.IsNullOrWhiteSpace(description));
            SetText(caption, ChemicalFormatter.Format(description ?? ""), style, style.captionSize, style.captionColor);
        }

        public override float Layout(float width)
        {
            float height = 0;
            if (image.sprite)
            {
                Rect source = image.sprite.rect;
                float imageWidth = width * fraction;
                height = imageWidth * source.height / source.width;
                Place(image.rectTransform, imageWidth, height, 0);
            }
            if (!caption.gameObject.activeSelf) return height;
            float top = height > 0 ? height + gap : 0;
            return top + Fit(caption, width, top);
        }
    }
}
