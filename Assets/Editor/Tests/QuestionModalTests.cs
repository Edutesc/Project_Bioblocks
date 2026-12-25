using System.Collections;
using System.Linq;
using NUnit.Framework;
using QuestionSystem;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class QuestionModalTests
{
    [UnityTest]
    public IEnumerator AnswersStayLockedUntilSheetExpands()
    {
        yield return new EnterPlayMode();
        var load = AnswerSceneController.Load();
        while (!load.IsCompleted) yield return null;
        var controller = load.GetAwaiter().GetResult();
        var canvas = controller.GetComponent<Canvas>();
        Assert.IsFalse(canvas.enabled);

        var area = new GameObject("ReadingArea", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(canvas.transform, false);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = Vector2.zero;
        area.offsetMax = new Vector2(0, -406);
        var bar = new GameObject("BottomBar", typeof(RectTransform)).GetComponent<RectTransform>();
        bar.SetParent(canvas.transform, false);
        bar.anchorMin = Vector2.zero;
        bar.anchorMax = Vector2.right;
        bar.offsetMin = Vector2.zero;
        bar.offsetMax = new Vector2(0, 235);
        controller.Modal.Block(area, bar);

        var question = new Question { questionLevel = 1, answers = new[] { "A", "B", "C", "D" } };
        var prepare = controller.Prepare(question);
        while (!prepare.IsCompleted) yield return null;
        Assert.IsTrue(prepare.GetAwaiter().GetResult());
        Assert.IsTrue(canvas.enabled);
        Assert.IsFalse(controller.Modal.CanSelect);
        var panel = canvas.transform.Find("AnswerSheet").GetComponent<RectTransform>();
        Assert.IsTrue(bar.IsChildOf(panel));
        float collapsedHeight = panel.rect.height;

        var open = controller.Modal.Slide(true);
        while (!open.IsCompleted) yield return null;
        open.GetAwaiter().GetResult();
        Assert.IsTrue(controller.Modal.CanSelect);
        Assert.Greater(panel.rect.height, collapsedHeight);
        controller.Answers.EnableAllButtons();
        var buttons = controller.GetComponentsInChildren<Button>().ToArray();
        Assert.AreEqual(4, buttons.Length);
        Assert.IsTrue(buttons.All(button => button.IsInteractable()));

        var drag = new PointerEventData(EventSystem.current)
        {
            pressPosition = Vector2.zero,
            position = Vector2.down * 100,
            eligibleForClick = true
        };
        controller.Modal.OnBeginDrag(drag);
        controller.Modal.OnDrag(drag);
        Assert.IsFalse(controller.Modal.CanSelect);
        controller.Modal.OnEndDrag(drag);
        float deadline = Time.realtimeSinceStartup + 3;
        while (controller.Modal.IsOpen && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsFalse(controller.Modal.IsOpen);
        Assert.IsTrue(canvas.enabled);
        Assert.AreEqual(collapsedHeight, panel.rect.height, .1f);
        yield return new ExitPlayMode();
    }
}
