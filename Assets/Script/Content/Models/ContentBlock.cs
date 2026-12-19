using System;

namespace BioBlocks.Content
{
    public enum ContentBlockType { Text = 0, Image = 1, Heading = 2 }

    [Serializable]
    public sealed class ContentBlock
    {
        public string blockId;
        public ContentBlockType type;
        public string text;
        public string imagePath;
        public string caption;
        public string alternativeText;
        public float widthPercent = 100f;
        public int headingLevel = 1;
    }
}
