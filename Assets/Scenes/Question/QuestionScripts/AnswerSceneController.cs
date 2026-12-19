using System.Threading.Tasks;
using QuestionSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class AnswerSceneController : MonoBehaviour
{
    public QuestionAnswerManager Answers { get; private set; }
    public AnswerModalManager Modal { get; private set; }
    private CanvasGroup text, images;

    public static async Task<AnswerSceneController> Load()
    {
        const string sceneName = "AnswerScene";
        if (!SceneManager.GetSceneByName(sceneName).isLoaded)
            await SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);

        var roots = SceneManager.GetSceneByName(sceneName).GetRootGameObjects();
        var canvas = System.Array.Find(roots, root => root.GetComponent<Canvas>() != null);
        if (canvas.TryGetComponent(out AnswerSceneController existing)) return existing;
        var controller = canvas.AddComponent<AnswerSceneController>();
        controller.Answers = System.Array.Find(roots, root => root.GetComponent<QuestionAnswerManager>())
            .GetComponent<QuestionAnswerManager>();
        controller.text = canvas.transform.Find("AnswerTextCanvasGroup").GetComponent<CanvasGroup>();
        controller.images = canvas.transform.Find("AnswerImageCanvasGroup").GetComponent<CanvasGroup>();
        controller.Modal = canvas.AddComponent<AnswerModalManager>();
        controller.Modal.Initialize(controller.text, controller.images);
        return controller;
    }

    public Task<bool> Prepare(Question question)
    {
        bool image = question.answerType == AnswerType.Image;
        text.gameObject.SetActive(!image);
        images.gameObject.SetActive(image);
        var active = image ? images : text;
        active.alpha = 1;
        active.blocksRaycasts = active.interactable = true;
        Answers.ResetButtonBackgrounds();
        return Answers.PrepareAsync(question);
    }
}
