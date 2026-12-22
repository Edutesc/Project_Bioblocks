using BioBlocks.Content;
using UnityEngine;

namespace QuestionSystem
{
    public static class QuestionContentAdapter
    {
        // Mantém a escolha de apresentação do QuestionUIManager mesmo quando ambos os campos existem.
        public static bool TryCreate(Question source, out ContentDocument document, out string error)
        {
            document = null;
            error = "Questão ausente ou tipo de enunciado desconhecido.";
            if (source == null) return false;
            if (ContentDocumentValidator.TryValidate(source.questionContent, out _))
            {
                // O leitor recebe uma cópia independente, como na adaptação legada.
                document = JsonUtility.FromJson<ContentDocument>(JsonUtility.ToJson(source.questionContent));
                error = null;
                return true;
            }

            var block = new ContentBlock { blockId = "prompt" };
            switch (source.questionType)
            {
                case QuestionType.Text:
                    block.text = source.questionText;
                    break;
                case QuestionType.Image:
                    block.type = ContentBlockType.Image;
                    block.imagePath = source.questionImagePath;
                    block.alternativeText = source.questionText;
                    break;
                default:
                    return false;
            }

            var candidate = new ContentDocument { blocks = { block } };
            if (!ContentDocumentValidator.TryValidate(candidate, out error)) return false;
            document = candidate;
            return true;
        }
    }
}
