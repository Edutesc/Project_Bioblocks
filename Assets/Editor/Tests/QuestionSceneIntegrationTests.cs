using System.Linq;
using BioBlocks.Content;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class QuestionSceneIntegrationTests
{
    [TestCase("QuestionScene")]
    [TestCase("AnswerScene")]
    public void SceneHasExpectedComponentsAndValidBindings(string name)
    {
        string path = $"Assets/Scenes/Question/{name}/{name}.unity";
        Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == path));
        var scene = EditorSceneManager.OpenPreviewScene(path);
        try
        {
            var roots = scene.GetRootGameObjects();
            T[] Find<T>() where T : Component =>
                roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
            foreach (var node in Find<Transform>())
                Assert.Zero(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject), node.name);

            if (name == "QuestionScene")
            {
                Assert.IsEmpty(Find<QuestionAnswerManager>());
                Assert.IsEmpty(Find<QuestionBackgroundThemeManager>());
                var hint = Find<QuestionHintButtonManager>().Single();
                var graphic = hint.GetComponent<QuestionHintGraphic>();
                Assert.IsNotNull(graphic);
                Assert.AreSame(graphic, hint.GetComponent<Button>().targetGraphic);
                Assert.IsNull(hint.GetComponent<Image>());
                Assert.IsTrue(Find<QuestionCanvasGroupManager>().Single().AreAllCanvasGroupsAssigned());
                var ui = new SerializedObject(Find<QuestionUIManager>().Single());
                var reader = ui.FindProperty("structuredReaderPrefab").objectReferenceValue as ContentRenderer;
                Assert.IsNotNull(reader);
                Assert.IsTrue(reader.IsConfigured);
                var manager = new SerializedObject(Find<QuestionManager>().Single());
                foreach (var field in new[] { "hintButtonManager", "questionUIManager", "timerManager",
                    "questionBottomBarManager", "scoreManager", "transitionManager", "feedbackElements" })
                    Assert.IsNotNull(manager.FindProperty(field).objectReferenceValue, field);
                return;
            }

            Assert.IsEmpty(Find<QuestionManager>());
            Assert.IsEmpty(Find<Camera>());
            Assert.IsEmpty(Find<EventSystem>());
            Assert.IsFalse(Find<Canvas>().Single().enabled);
            Assert.AreEqual(1, Find<AnswerButtonThemeManager>().Length);
            var answers = new SerializedObject(Find<QuestionAnswerManager>().Single());
            foreach (var field in new[] { "textAnswerButtons", "imageAnswerButtons", "imageButtonContents" })
            {
                var items = answers.FindProperty(field);
                Assert.AreEqual(4, items.arraySize);
                for (int i = 0; i < 4; i++)
                    Assert.IsNotNull(items.GetArrayElementAtIndex(i).objectReferenceValue, field);
            }
            Assert.AreEqual(8, Find<Button>().Length);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
