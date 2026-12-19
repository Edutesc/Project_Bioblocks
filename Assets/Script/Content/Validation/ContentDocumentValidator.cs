using System;
using System.Collections.Generic;

namespace BioBlocks.Content
{
    public static class ContentDocumentValidator
    {
        public static bool TryValidate(ContentDocument document, out string error)
        {
            error = "Documento ausente.";
            if (document == null) return false;
            error = $"Versão de conteúdo incompatível ({document.schemaVersion}).";
            if (document.schemaVersion != ContentDocument.CurrentVersion) return false;
            error = "Documento sem blocos.";
            if (document.blocks == null || document.blocks.Count == 0) return false;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < document.blocks.Count; i++)
            {
                var block = document.blocks[i];
                string problem = Check(block, ids);
                if (problem == null) continue;
                error = $"Bloco {i + 1} ({block?.blockId}): {problem}";
                return false;
            }
            error = null;
            return true;
        }

        private static string Check(ContentBlock block, HashSet<string> ids)
        {
            if (block == null) return "Bloco ausente.";
            if (string.IsNullOrWhiteSpace(block.blockId)) return "Identificador ausente.";
            if (!ids.Add(block.blockId)) return "Identificador repetido.";
            switch (block.type)
            {
                case ContentBlockType.Heading:
                    if (block.headingLevel < 1 || block.headingLevel > 3) return "Use um título de nível 1 a 3.";
                    goto case ContentBlockType.Text;
                case ContentBlockType.Text:
                    return string.IsNullOrWhiteSpace(block.text) ? "Texto ausente." : null;
                case ContentBlockType.Image:
                    if (string.IsNullOrWhiteSpace(block.imagePath)) return "Referência de imagem ausente.";
                    return block.widthPercent > 0 && block.widthPercent <= 100
                        ? null : "A largura deve ser maior que 0 e até 100%.";
                default:
                    return "Tipo desconhecido.";
            }
        }
    }
}
