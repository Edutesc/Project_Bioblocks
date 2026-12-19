using System.Collections;
using System.Linq;
using NUnit.Framework;
using QuestionSystem;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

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
        var buttons = controller.GetComponentsInChildren<Button>();
        Assert.AreEqual(4, buttons.Length);
        controller.Modal.Block();
        var open = controller.Modal.Slide(true);
        Assert.IsTrue(canvas.enabled);
        Assert.IsTrue(buttons.All(button => !button.interactable));
        while (!open.IsCompleted) yield return null;
        open.GetAwaiter().GetResult();
        controller.Answers.EnableAllButtons();
        Assert.IsTrue(buttons.All(button => button.IsInteractable()));
        int selection = Click(controller.Answers, buttons[0]);
        controller.Answers.DisableAllButtons();
        controller.Answers.MarkSelectedButton(selection, true);
        var close = controller.Modal.Slide(false);
        while (!close.IsCompleted) yield return null;
        close.GetAwaiter().GetResult();
        Assert.IsFalse(canvas.enabled);
        Assert.AreSame(controller, AnswerSceneController.Load().GetAwaiter().GetResult());
        yield return new ExitPlayMode();
    }
}
