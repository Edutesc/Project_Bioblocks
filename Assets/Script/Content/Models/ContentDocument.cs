using System;
using System.Collections.Generic;

namespace BioBlocks.Content
{
    [Serializable]
    public sealed class ContentDocument
    {
        public const int CurrentVersion = 1;
        public int schemaVersion = CurrentVersion;
        // A ordem de leitura é a da lista. O identificador permanece estável ao reordenar.
        public List<ContentBlock> blocks = new();
    }
}
