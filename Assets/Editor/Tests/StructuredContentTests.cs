using QuestionSystem;
using BioBlocks.Content;
using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using LiteDB;

public class StructuredContentTests
{
    private static ContentDocument Sample() => new()
    {
        blocks = {
            new ContentBlock { blockId = "title", type = ContentBlockType.Heading, text = "Estrutura" },
            new ContentBlock { blockId = "image", type = ContentBlockType.Image, imagePath = "db/a", widthPercent = 65 },
            new ContentBlock { blockId = "body", text = "Observe a figura." }
        }
    };

    [Test]
    public void UnitySerializationPreservesOrderAndWidth()
    {
        var copy = JsonUtility.FromJson<ContentDocument>(JsonUtility.ToJson(Sample()));
        Assert.IsTrue(ContentDocumentValidator.TryValidate(copy, out var error), error);
        CollectionAssert.AreEqual(new[] { "title", "image", "body" }, copy.blocks.ConvertAll(b => b.blockId));
        Assert.AreEqual(65, copy.blocks[1].widthPercent);
    }

    [TestCase(0f)]
    [TestCase(-1f)]
    [TestCase(float.NaN)]
    [TestCase(101f)]
    public void RejectsInvalidWidth(float value)
    {
        var doc = Sample();
        doc.blocks[1].widthPercent = value;
        Assert.IsFalse(ContentDocumentValidator.TryValidate(doc, out var error));
        StringAssert.Contains("image", error);
    }

    [Test]
    public void RejectsIncompleteAmbiguousAndFutureDocuments()
    {
        void Reject(ContentDocument doc) => Assert.IsFalse(ContentDocumentValidator.TryValidate(doc, out _));
        Reject(null);
        Reject(new ContentDocument());
        var doc = Sample();
        doc.schemaVersion++;
        Reject(doc);
        doc = Sample();
        doc.blocks[2].blockId = "title";
        Reject(doc);
        doc = Sample();
        doc.blocks[0].headingLevel = 4;
        Reject(doc);
        doc = Sample();
        doc.blocks[1].imagePath = " ";
        Reject(doc);
        doc = Sample();
        doc.blocks[2].type = (ContentBlockType)99;
        Reject(doc);
        doc.blocks[2] = null;
        Reject(doc);
    }

    [TestCase(QuestionType.Text, ContentBlockType.Text)]
    [TestCase(QuestionType.Image, ContentBlockType.Image)]
    public void AdaptsOriginalAndOfflineCopyWithoutMutatingEither(QuestionType type, ContentBlockType expected)
    {
        var question = new Question
        {
            globalId = "db_01", questionText = "H₂O", questionImagePath = "db/water",
            questionType = type, questionLevel = 3, answers = new[] { "A", "B", "C", "D" },
            correctIndex = 2, questionHint = new QuestionHint { text = "Dica" }
        };
        var cached = QuestionDB.FromDomain(question).ToDomain();
        foreach (var original in new[] { question, cached })
        {
            string before = JsonUtility.ToJson(original);
            Assert.IsTrue(QuestionContentAdapter.TryCreate(original, out var doc, out var error), error);
            Assert.AreEqual(1, doc.blocks.Count);
            var block = doc.blocks[0];
            Assert.AreEqual(expected, block.type);
            if (type == QuestionType.Text) Assert.AreEqual("H₂O", block.text);
            else Assert.AreEqual("db/water", block.imagePath);
            block.text = "Edição isolada";
            Assert.AreEqual(before, JsonUtility.ToJson(original));
        }
    }

    [Test]
    public void MissingImageDoesNotSilentlySwitchToText()
    {
        var q = new Question { questionType = QuestionType.Image, questionText = "Título" };
        Assert.IsFalse(QuestionContentAdapter.TryCreate(q, out var doc, out _));
        Assert.IsNull(doc);
    }

    [Test]
    public void StructuredContentRoundTripsThroughRealLiteDBAndAdapter()
    {
        var question = new Question
        {
            globalId = "structured_001",
            questionText = "Enunciado legado",
            questionContent = Sample(),
            questionLevel = 3,
            correctIndex = 2,
            answers = new[] { "A", "B", "C", "D" },
            questionHint = new QuestionHint { text = "Dica" }
        };

        using var stream = new MemoryStream();
        using var db = new LiteDatabase(stream, new BsonMapper());
        db.GetCollection<QuestionDB>("questions").Insert(QuestionDB.FromDomain(question));
        var restored = db.GetCollection<QuestionDB>("questions").FindById(question.globalId).ToDomain();

        Assert.AreEqual(JsonUtility.ToJson(question.questionContent), JsonUtility.ToJson(restored.questionContent));
        Assert.AreEqual("Enunciado legado", restored.questionText);
        Assert.AreEqual(2, restored.correctIndex);
        Assert.AreEqual(3, restored.questionLevel);
        CollectionAssert.AreEqual(question.answers, restored.answers);
        Assert.AreEqual("Dica", restored.questionHint.text);
        Assert.IsTrue(QuestionContentAdapter.TryCreate(restored, out var doc, out var error), error);
        Assert.AreEqual(3, doc.blocks.Count);
        doc.blocks[1].widthPercent = 25;
        Assert.AreEqual(65, restored.questionContent.blocks[1].widthPercent);
    }

    [Test]
    public void ExistingLiteDBDocumentWithoutContentStillLoads()
    {
        using var stream = new MemoryStream();
        using var db = new LiteDatabase(stream, new BsonMapper());
        db.GetCollection<BsonDocument>("questions").Insert(new BsonDocument
        {
            ["_id"] = "old_001",
            ["QuestionText"] = "Pergunta antiga",
            ["QuestionLevel"] = 2
        });
        var question = db.GetCollection<QuestionDB>("questions").FindById("old_001").ToDomain();
        Assert.IsNull(question.questionContent);
        Assert.IsTrue(QuestionContentAdapter.TryCreate(question, out var doc, out var error), error);
        Assert.AreEqual("Pergunta antiga", doc.blocks[0].text);
        Assert.AreEqual(2, question.questionLevel);
    }

    [Test]
    public void InvalidContentFallsBackToLegacy()
    {
        var question = new Question { questionText = "Legado", questionContent = new ContentDocument() };
        Assert.IsTrue(QuestionContentAdapter.TryCreate(question, out var doc, out var error), error);
        Assert.AreEqual("Legado", doc.blocks[0].text);
        var cached = new QuestionDB { QuestionText = "Legado", QuestionContentJson = "{ inválido" }.ToDomain();
        Assert.IsNull(cached.questionContent);
        Assert.AreEqual("Legado", cached.questionText);
    }

    [Test]
    public void FirestoreMapReadsOrderedBlocksWithNumericValues()
    {
        var map = new Dictionary<string, object>
        {
            ["questionContent"] = new Dictionary<string, object>
            {
                ["schemaVersion"] = 1L,
                ["blocks"] = new List<object>
                {
                    new Dictionary<string, object> { ["blockId"] = "b1", ["type"] = 0L, ["text"] = "Observe." },
                    new Dictionary<string, object> { ["blockId"] = "b2", ["type"] = 1L, ["imagePath"] = "proteins/column", ["widthPercent"] = 45.5, ["caption"] = "Coluna" },
                    new Dictionary<string, object> { ["blockId"] = "b3", ["type"] = "text", ["text"] = "Qual método?" }
                }
            }
        };
        Assert.IsTrue(FirestoreQuestionRepository.TryReadQuestionContent(map, out var doc, out var error), error);
        CollectionAssert.AreEqual(new[] { "b1", "b2", "b3" }, doc.blocks.ConvertAll(b => b.blockId));
        Assert.AreEqual(45.5f, doc.blocks[1].widthPercent);
        Assert.AreEqual("Coluna", doc.blocks[1].caption);
        Assert.AreEqual(100f, doc.blocks[0].widthPercent);
    }

    [Test]
    public void FirestoreAbsentAndMalformedContentAreIsolated()
    {
        var map = new Dictionary<string, object>();
        Assert.IsTrue(FirestoreQuestionRepository.TryReadQuestionContent(map, out var doc, out _));
        Assert.IsNull(doc);
        map["questionContent"] = null;
        Assert.IsTrue(FirestoreQuestionRepository.TryReadQuestionContent(map, out doc, out _));
        Assert.IsNull(doc);
        map["questionContent"] = new Dictionary<string, object> { ["schemaVersion"] = 99L, ["blocks"] = new List<object>() };
        Assert.IsFalse(FirestoreQuestionRepository.TryReadQuestionContent(map, out doc, out _));
        Assert.IsNull(doc);
    }

    [Test]
    public void StructuredImageKeysAreIncludedInOfflinePrewarm()
    {
        var question = new Question { topic = "proteins", questionContent = Sample(), questionType = QuestionType.Image, questionImagePath = "proteins/legacy" };
        CollectionAssert.AreEqual(new[] { "db/a", "proteins/legacy" }, QuestionStorageKeys.AllForQuestion(question));
    }
}
