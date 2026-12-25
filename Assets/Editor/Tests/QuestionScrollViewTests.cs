using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using BioBlocks.Content;
using QuestionSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TestTools;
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
            UnityEngine.Object.DestroyImmediate(root);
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

    private sealed class DelayedImages : IImageSyncService
    {
        public readonly Queue<TaskCompletionSource<Texture2D>> Pending = new();
        public CancellationToken LastToken;
        public Task<Texture2D> GetImageAsync(string key, CancellationToken ct = default)
        {
            LastToken = ct;
            var promise = new TaskCompletionSource<Texture2D>();
            Pending.Enqueue(promise);
            return promise.Task;
        }
        public Task PrewarmAsync(IEnumerable<Question> questions, IProgress<float> progress = null,
            Action<string> onTopicReady = null, CancellationToken ct = default) => Task.CompletedTask;
        public bool IsSyncing => false;
        public bool IsCacheReady => true;
        public string LastError => null;
        public bool IsTopicReady(string topic) => true;
    }

    [UnityTest]
    public IEnumerator StructuredQuestionsResizeOnImageArrivalAndReturnToLegacy()
    {
        yield return new EnterPlayMode();
        var root = new GameObject("ReadingTest", typeof(RectTransform), typeof(Canvas));
        var fake = new DelayedImages();
        var property = typeof(AppContext).GetProperty(nameof(AppContext.ImageSync), BindingFlags.Static | BindingFlags.Public);
        var previous = property.GetValue(null);
        property.SetValue(null, fake);
        try
        {
            ((RectTransform)root.transform).sizeDelta = new Vector2(1080, 1800);
            var textContainer = CreateChild(root.transform, "QuestionTextContainer");
            var imageContainer = CreateChild(root.transform, "QuestionImageContainer");
            var text = CreateChild(textContainer, "QuestionText").gameObject.AddComponent<TextMeshProUGUI>();
            var image = CreateChild(imageContainer, "QuestionImage").gameObject.AddComponent<Image>();
            var bar = CreateChild(root.transform, "BottomBar").gameObject.AddComponent<CanvasGroup>();
            var hintRect = CreateChild(root.transform, "Hint");
            hintRect.gameObject.AddComponent<CanvasGroup>();
            hintRect.gameObject.AddComponent<Button>();
            var hint = hintRect.gameObject.AddComponent<QuestionHintButtonManager>();
            var ui = root.AddComponent<QuestionUIManager>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Content/QuestionContentReader.prefab").GetComponent<ContentRenderer>();
            var serialized = new SerializedObject(ui);
            serialized.FindProperty("questionText").objectReferenceValue = text;
            serialized.FindProperty("questionImage").objectReferenceValue = image;
            serialized.FindProperty("structuredReaderPrefab").objectReferenceValue = prefab;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            ui.ConfigureReading(hint, bar, () => { });

            var question = new Question
            {
                questionType = QuestionType.Image,
                questionText = "Legado",
                questionContent = new ContentDocument
                {
                    blocks =
                    {
                        new ContentBlock { blockId = "before", text = "Observe a figura." },
                        new ContentBlock { blockId = "figure", type = ContentBlockType.Image, imagePath = "proteins/example", widthPercent = 50 },
                        new ContentBlock { blockId = "after", text = "Qual método cromatográfico separa as proteínas?" }
                    }
                }
            };
            Assert.IsFalse(ui.UsesLegacyImage(question));
            ui.ShowQuestion(question);
            ui.SetControls(true, false);
            var scroll = root.GetComponentInChildren<ScrollRect>();
            var reader = root.GetComponentInChildren<ContentRenderer>();
            Assert.IsNotNull(reader);
            Assert.AreSame(textContainer, reader.transform.parent);
            Assert.IsFalse(text.gameObject.activeSelf);
            Assert.AreEqual(3, reader.transform.childCount);
            float initialHeight = scroll.content.rect.height;
            var loaded = new Texture2D(40, 80);
            fake.Pending.Dequeue().SetResult(loaded);
            yield return null;
            yield return null;
            var graphic = reader.GetComponentInChildren<ImageBlockView>().GetComponentInChildren<Image>();
            Assert.IsNotNull(graphic.sprite);
            Assert.AreEqual(0.5f, graphic.rectTransform.rect.width / graphic.rectTransform.rect.height, .01f);
            Assert.Greater(scroll.content.rect.height, initialHeight);
            var after = (RectTransform)reader.transform.Find("after");
            var figure = (RectTransform)reader.transform.Find("figure");
            Assert.GreaterOrEqual(-after.anchoredPosition.y, figure.rect.height - figure.anchoredPosition.y);
            var reveal = (RectTransform)scroll.content.Find("RevealAnswersButton");
            Assert.IsFalse(reveal.gameObject.activeSelf);
            Assert.GreaterOrEqual(scroll.content.rect.height, ((RectTransform)reader.transform).rect.height);

            ui.ShowQuestion(question);
            var cancelled = fake.LastToken;
            var lateLoad = fake.Pending.Dequeue();
            var legacy = new Question { questionText = "Questão antiga", questionType = QuestionType.Text };
            ui.ShowQuestion(legacy);
            Assert.IsTrue(cancelled.IsCancellationRequested);
            Assert.IsTrue(text.gameObject.activeSelf);
            Assert.IsFalse(reader.gameObject.activeSelf);
            Assert.AreEqual("Questão antiga", text.text);
            var staleTexture = new Texture2D(20, 20);
            lateLoad.SetResult(staleTexture);
            yield return null;
            yield return null;
            Assert.IsTrue(staleTexture == null, "Textura de resposta obsoleta deve ser liberada.");
            Assert.IsTrue(loaded == null, "Textura da pergunta anterior deve ser liberada.");
            Assert.IsTrue(text.gameObject.activeSelf);

            var legacyImage = new Question
            {
                questionType = QuestionType.Image,
                questionImagePath = "proteins/legacy",
                questionContent = new ContentDocument() // conteúdo inválido recai no formato antigo
            };
            Assert.IsTrue(ui.UsesLegacyImage(legacyImage));
            ui.ShowQuestion(legacyImage);
            var legacyTexture = new Texture2D(20, 40);
            fake.Pending.Dequeue().SetResult(legacyTexture);
            yield return null;
            yield return null;
            Assert.IsFalse(reader.gameObject.activeSelf);
            Assert.IsTrue(image.gameObject.activeSelf);
            Assert.AreSame(legacyTexture, image.sprite.texture);
        }
        finally
        {
            property.SetValue(null, previous);
            UnityEngine.Object.Destroy(root);
        }
        yield return new ExitPlayMode();
    }

}
