using System;
using UnityEngine;

namespace BioBlocks.Content
{
    public sealed class ContentBlockFactory : MonoBehaviour
    {
        [SerializeField] private TextBlockView textPrefab;
        [SerializeField] private TextBlockView headingPrefab;
        [SerializeField] private ImageBlockView imagePrefab;

        public ContentBlockView Create(ContentBlock block, ContentStyleConfig style,
            Transform parent, Func<string, Sprite> resolveImage)
        {
            if (block.type == ContentBlockType.Image)
            {
                var sprite = resolveImage?.Invoke(block.imagePath);
                var image = Instantiate(imagePrefab, parent, false);
                image.Bind(block, style, sprite);
                return image;
            }

            var prefab = block.type == ContentBlockType.Heading ? headingPrefab : textPrefab;
            var text = Instantiate(prefab, parent, false);
            text.Bind(block, style);
            return text;
        }
    }
}
