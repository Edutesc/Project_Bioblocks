using QuestionSystem;
using BioBlocks.Content;
using NUnit.Framework;
using UnityEngine;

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
}
