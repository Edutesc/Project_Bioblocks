using System.Collections.Generic;
using QuestionSystem;
using BioBlocks.Content;

public class ProteinQuestionDatabase : IQuestionDatabase
{
    private bool databaseInDevelopment = false;
    
    private List<Question> questions = new List<Question>
    {
        new Question
        {
            questionDatabankName = "ProteinQuestionDatabase",

            questionText = "Qual o nome do método cromatográfico que separa proteínas de acordo com o seu tamanho?",

            questionContent = new ContentDocument
            {
                schemaVersion = 1,
                blocks = new List<ContentBlock>
                {
                    new ContentBlock
                    {
                        blockId = "texto_01",
                        type = ContentBlockType.Text,
                        text = "Observe a coluna cromatográfica abaixo."
                    },
                    new ContentBlock
                    {
                        blockId = "imagem_01",
                        type = ContentBlockType.Image,
                        imagePath = "QuestionImages/ProteinDB/coluna_cromatografica",
                        widthPercent = 25f,
                        alternativeText = "Coluna cromatográfica"
                    },
                    new ContentBlock
                    {
                        blockId = "texto_02",
                        type = ContentBlockType.Text,
                        text = "Qual o nome do método cromatográfico que separa proteínas de acordo com o seu tamanho?"
                    }
                }
            },

            answers = new string[]
            {
                "Cromatografia de exclusão molecular, Cromatografia de exclusão molecular, Cromatografia de exclusão molecular, Cromatografia de exclusão molecular, Cromatografia de exclusão molecular, Cromatografia de exclusão molecular, Cromatografia de exclusão molecular, Cromatografia de exclusão molecular,",
                "Cromatografia de troca iônica",
                "Cromatografia de afinidade",
                "Cromatografia de interação hidrofóbica"
            },

            correctIndex = 0,
            questionNumber = 1,
            answerType = AnswerType.Text,
            questionType = QuestionType.Text,
            questionImagePath = "",
            questionLevel = 2,
            questionInDevelopment = false,
            globalId = "proteins_001",
            topic = "proteins",
            subtopic = null,
            displayName = "Proteínas",
            bloomLevel = BloomLevel.Analyze,
            conceptTags = null,
            prerequisites = null,
            questionHint = null
        },
        new Question
        {
            questionDatabankName = "ProteinQuestionDatabase",
            questionText = "Que tipo de ligação une os aminoácidos na estrutura primária de uma proteína?",
            answers = new string[] {
                "Ligações de hidrogênio",
                "Ligações iônicas",
                "Ligações peptídicas",
                "Pontes dissulfeto"
            },
            correctIndex = 2,
            questionNumber = 2,
            answerType = AnswerType.Text,
            questionType = QuestionType.Text,
            questionImagePath = "",
            questionLevel = 1,
            questionInDevelopment = false,
            globalId = "proteins_002",
            topic = "proteins",
            subtopic = "primary_structure",
            displayName = "Proteínas",
            bloomLevel = BloomLevel.Remember,
            conceptTags = new List<string> { "peptide_bond", "amino_acid_sequence" },
            prerequisites = null,
            questionHint = new QuestionHint { text = "Identifique primeiro o tema central apresentado no enunciado e relacione-o aos princípios de estrutura e função das proteínas. Compare cuidadosamente o mecanismo sugerido por cada alternativa, procurando incompatibilidades conceituais. Em questões com dados, organize as informações antes de calcular ou inferir. Escolha somente após justificar por que as demais opções não se aplicam." }
        },
    };

    public List<Question> GetQuestions() => questions;
    public QuestionSet GetQuestionSetType() => QuestionSet.proteins;
    public string GetDatabankName()  => "ProteinQuestionDatabase";
    public string GetDisplayName()   => "Proteínas";
    public bool IsDatabaseInDevelopment() => databaseInDevelopment;
}
