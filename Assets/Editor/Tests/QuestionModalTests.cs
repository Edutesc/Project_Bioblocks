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
    private static int Click(QuestionAnswerManager answers, Button button)
    {
        int selection = -1;
        void Record(int index) => selection = index;
        answers.OnAnswerSelected += Record;
        button.onClick.Invoke();
        answers.OnAnswerSelected -= Record;
        Assert.That(selection, Is.InRange(0, 3));
        return selection;
    }

    private static void CheckPanelCorners(RectTransform panel)
    {
        Canvas.ForceUpdateCanvases();
        var background = panel.Find("Background").GetComponent<Image>();
        var surface = background.sprite ? background : panel.GetComponent<Image>();
        if (surface.sprite)
        {
            if (surface.hasBorder) Assert.AreEqual(Image.Type.Sliced, surface.type);
            return;
        }
        var radius = panel.GetComponent<AnswerPanelImage>().Radius;
        var vertices = surface.canvasRenderer.GetMesh().vertices;
        var r = panel.rect;
        foreach (float x in new[] { r.xMin, r.xMax })
        {
            Assert.IsTrue(vertices.Any(v => Mathf.Abs(v.x - x) < .01f && Mathf.Abs(v.y - r.yMax) < .01f));
            float inset = vertices.Where(v => Mathf.Abs(v.y - r.yMin) < .01f).Min(v => Mathf.Abs(v.x - x));
            Assert.AreEqual(radius, inset, .01f);
        }
    }

    private static void Swipe(AnswerModalManager modal, RectTransform viewport, float fraction)
    {
        var start = RectTransformUtility.WorldToScreenPoint(null, viewport.TransformPoint(viewport.rect.center));
        var drag = new PointerEventData(EventSystem.current)
        {
            pressPosition = start,
            position = start + Vector2.right * viewport.rect.width * modal.GetComponent<Canvas>().scaleFactor * fraction,
            eligibleForClick = true
        };
        modal.OnBeginDrag(drag);
        modal.OnDrag(drag);
        Assert.IsFalse(drag.eligibleForClick);
        Assert.IsFalse(modal.CanSelect);
        Assert.AreEqual(fraction, viewport.Find("AnswerModalPanel").GetComponent<RectTransform>().anchorMin.x, .01f);
        modal.OnEndDrag(drag);
    }

    [UnityTest]
    public IEnumerator AnswersStayLockedUntilOpeningEnds()
    {
        yield return new EnterPlayMode();
        var load = AnswerSceneController.Load();
        while (!load.IsCompleted) yield return null;
        var controller = load.GetAwaiter().GetResult();
        var canvas = controller.GetComponent<Canvas>();
        Assert.IsFalse(canvas.enabled);
        var question = new Question { questionLevel = 1, answers = new[] { "A", "B", "C", "D" } };
        Assert.IsTrue(controller.Prepare(question).GetAwaiter().GetResult());
        var buttons = controller.GetComponentsInChildren<Button>().Where(b => b.name != "CloseButton").ToArray();
        Assert.AreEqual(4, buttons.Length);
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
        var viewport = canvas.transform.Find("AnswerViewport").GetComponent<RectTransform>();
        var panel = viewport.Find("AnswerModalPanel").GetComponent<RectTransform>();
        Assert.IsNotNull(viewport.GetComponent<RectMask2D>());
        var background = panel.Find("Background").GetComponent<Image>();
        Assert.AreEqual(0, background.transform.GetSiblingIndex());
        Assert.IsFalse(background.raycastTarget);
        Assert.AreEqual(background.sprite != null, background.enabled);
        if (!background.sprite) Assert.AreEqual(1, panel.GetComponent<AnswerPanelImage>().color.a);
        foreach (var button in buttons) Assert.IsTrue(button.transform.IsChildOf(panel));
        Assert.AreEqual(2, panel.GetComponentsInChildren<CanvasGroup>(true).Length);
        Assert.AreEqual(1, panel.anchorMin.x);
        var open = controller.Modal.Slide(true);
        Assert.IsTrue(canvas.enabled);
        Assert.IsTrue(buttons.All(button => !button.interactable));
        while (!open.IsCompleted) yield return null;
        open.GetAwaiter().GetResult();
        Assert.AreEqual(0, panel.anchorMin.x);
        Assert.AreEqual(-406, viewport.offsetMax.y, .1f);
        Assert.AreEqual(235, viewport.offsetMin.y, .1f);
        Assert.AreEqual(viewport.rect.height, panel.rect.height, .1f);
        CheckPanelCorners(panel);
        var bodyStart = RectTransformUtility.WorldToScreenPoint(null, viewport.TransformPoint(viewport.rect.center));
        var bodyDrag = new PointerEventData(EventSystem.current) { pressPosition = bodyStart, position = bodyStart + Vector2.up * 100 };
        controller.Modal.OnBeginDrag(bodyDrag);
        controller.Modal.OnDrag(bodyDrag);
        Assert.IsFalse(controller.Modal.CanSelect);
        controller.Modal.OnEndDrag(bodyDrag);
        Assert.IsTrue(controller.Modal.CanSelect);
        Assert.IsNotNull(panel.Find("CloseButton").GetComponent<Button>());
        Swipe(controller.Modal, viewport, .05f);
        float deadline = Time.realtimeSinceStartup + 3;
        while (!controller.Modal.CanSelect && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsTrue(controller.Modal.CanSelect);
        Assert.AreEqual(0, panel.anchorMin.x);
        controller.Answers.EnableAllButtons();
        Assert.IsTrue(buttons.All(button => button.IsInteractable()));
        int selection = Click(controller.Answers, buttons[0]);
        controller.Answers.DisableAllButtons();
        controller.Answers.MarkSelectedButton(selection, true);
        Swipe(controller.Modal, viewport, .3f);
        deadline = Time.realtimeSinceStartup + 3;
        while (canvas.enabled && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.AreEqual(1, panel.anchorMin.x);
        Assert.IsFalse(canvas.enabled);
        Assert.AreSame(controller, AnswerSceneController.Load().GetAwaiter().GetResult());
        yield return new ExitPlayMode();
    }
}
