using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuestionScrollViewTests
{
    [Test]
    public void ScrollViewContainsOnlyQuestionContainers()
    {
        var root = new GameObject("QuestionsObjects", typeof(RectTransform));
        try
        {
            var textContainer = CreateChild(root.transform, "QuestionTextContainer");
            var imageContainer = CreateChild(root.transform, "QuestionImageContainer");
            var answers = CreateChild(root.transform, "AnswerTextCanvasGroup");
            var bottomBar = CreateChild(root.transform, "QuestionBottomBar");
            var text = CreateChild(textContainer, "QuestionText").gameObject.AddComponent<TextMeshProUGUI>();
            var image = CreateChild(imageContainer, "QuestionImage").gameObject.AddComponent<Image>();

            Assert.NotNull(QuestionScrollView.Create(text, image));
            var scroll = root.transform.Find("QuestionScrollView").GetComponent<ScrollRect>();
            Assert.NotNull(scroll);
            Assert.IsTrue(scroll.vertical);
            Assert.IsFalse(scroll.horizontal);
            Assert.NotNull(scroll.viewport.GetComponent<RectMask2D>());
            Assert.AreEqual(scroll.content, textContainer.parent);
            Assert.AreEqual(scroll.content, imageContainer.parent);
            Assert.AreEqual(root.transform, answers.parent);
            Assert.AreEqual(root.transform, bottomBar.parent);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static RectTransform CreateChild(Transform parent, string name)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(1080f, 420f);
        return rect;
    }

    [TestCase(420f, 1080f, 1040f, 100f, 20f, 420f)]
    [TestCase(420f, 1080f, 1040f, 2080f, 20f, 2120f)]
    [TestCase(420f, 1080f, 0f, 100f, 20f, 420f)]
    public void ImageHeightPreservesAspectAndMinimumViewport(
        float viewportHeight, float width, float imageWidth, float imageHeight,
        float padding, float expected)
    {
        Assert.AreEqual(expected, QuestionScrollView.CalculateImageHeight(
            viewportHeight, width, imageWidth, imageHeight, padding), 0.01f);
    }
}
