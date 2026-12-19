using TMPro;
using UnityEngine;

namespace BioBlocks.Content
{
    [CreateAssetMenu(menuName = "BioBlocks/Content Style")]
    public sealed class ContentStyleConfig : ScriptableObject
    {
        public TMP_FontAsset font;
        [Min(1)] public float fontSize = 40;
        public float lineSpacing = 10;
        public Color textColor = new Color32(44, 38, 57, 255);
        public Vector3 headingSizes = new(64, 52, 44);
        public Color headingColor = new Color32(82, 50, 140, 255);
        [Min(1)] public float captionSize = 32;
        public Color captionColor = new Color32(94, 84, 111, 255);
        [Min(0)] public float horizontalPadding = 72;
        [Min(0)] public float verticalPadding = 56;
        [Min(0)] public float blockSpacing = 36;
        [Min(0)] public float captionSpacing = 18;
    }
}
