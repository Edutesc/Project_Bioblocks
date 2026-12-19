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
}
