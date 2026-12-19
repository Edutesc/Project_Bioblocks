using System.Collections;
using System.Linq;
using BioBlocks.Content;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class ContentRendererTests
{
    private const string Path = "Assets/Scenes/ContentPreview/ContentPreviewScene.unity";

    [Test]
    public void PreviewIsIsolatedFromBuildAndQuestionSession()
    {
        Assert.IsFalse(EditorBuildSettings.scenes.Any(item => item.path == Path));
        var scene = EditorSceneManager.OpenPreviewScene(Path);
        try
        {
            var roots = scene.GetRootGameObjects();
            Assert.IsEmpty(roots.SelectMany(r => r.GetComponentsInChildren<QuestionManager>(true)));
            Assert.IsEmpty(roots.SelectMany(r => r.GetComponentsInChildren<QuestionScoreManager>(true)));
            Assert.IsEmpty(roots.SelectMany(r => r.GetComponentsInChildren<AppContext>(true)));
            foreach (var node in roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
                Assert.Zero(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject), node.name);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    [UnityTest]
    public IEnumerator PreviewRendersReflowsAndReplacesDocuments()
    {
        yield return new EnterPlayMode();
        var operation = EditorSceneManager.LoadSceneAsyncInPlayMode(Path,
            new LoadSceneParameters(LoadSceneMode.Additive));
        while (!operation.isDone) yield return null;
        yield return null;
        var preview = Object.FindFirstObjectByType<ContentPreviewController>();
        var reader = preview.GetComponentInChildren<ContentRenderer>();
        var scroll = preview.GetComponentInChildren<ScrollRect>();
        var root = scroll.content;
        Assert.IsTrue(scroll.vertical);
        Assert.IsFalse(scroll.horizontal);
        Assert.AreEqual(4, root.childCount);
        Assert.IsFalse(reader.TryRender(new ContentDocument(), null, out _));
        Assert.AreEqual(4, root.childCount);
        int[] counts = { 4, 1, 1, 4, 3, 14 };
        for (int i = 0; i < counts.Length; i++)
        {
            preview.Show(i);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(counts[i], root.childCount);
            Assert.AreEqual(0, root.anchoredPosition.y, 1);
            float bottom = 0;
            foreach (RectTransform child in root)
            {
                Assert.Greater(child.rect.height, 0);
                Assert.GreaterOrEqual(-child.anchoredPosition.y, bottom);
                bottom = child.rect.height - child.anchoredPosition.y;
            }
            Assert.GreaterOrEqual(root.rect.height, bottom);
            foreach (var image in reader.GetComponentsInChildren<Image>())
            {
                Assert.NotNull(image.sprite);
                Rect rect = image.rectTransform.rect;
                Assert.AreEqual(image.sprite.rect.width / image.sprite.rect.height, rect.width / rect.height, .001f);
            }
            if (i == 0)
            {
                var image = reader.GetComponentInChildren<ImageBlockView>();
                Assert.IsNotNull(image);
                StringAssert.Contains("Figura 1", image.GetComponentInChildren<TextMeshProUGUI>().text);
            }
        }
        root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 1080);
        reader.RefreshLayout();
        float height = root.rect.height;
        Assert.Greater(height, 2280);
        root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 540);
        reader.RefreshLayout();
        Assert.Greater(root.rect.height, height);
        var missing = new ContentDocument
        {
            blocks = { new ContentBlock { blockId = "missing", type = ContentBlockType.Image,
                imagePath = "unknown", alternativeText = "Descrição acessível" } }
        };
        Assert.IsTrue(reader.TryRender(missing, null, out _));
        yield return null;
        Assert.AreEqual("Descrição acessível", reader.GetComponentInChildren<TextMeshProUGUI>().text);
        yield return new ExitPlayMode();
    }
}
