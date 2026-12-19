using TMPro;
using UnityEngine;

namespace BioBlocks.Content
{
    public sealed class TextBlockView : ContentBlockView
    {
        [SerializeField] private TextMeshProUGUI label;

        public void Bind(ContentBlock block, ContentStyleConfig style)
        {
            bool heading = block.type == ContentBlockType.Heading;
            SetText(label, ChemicalFormatter.Format(block.text), style,
                heading ? style.headingSizes[block.headingLevel - 1] : style.fontSize,
                heading ? style.headingColor : style.textColor);
        }

        public override float Layout(float width) => Fit(label, width, 0);
    }
}
