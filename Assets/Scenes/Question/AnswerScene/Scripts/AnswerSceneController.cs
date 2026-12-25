using System.Threading.Tasks;
using QuestionSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class AnswerSceneController : MonoBehaviour
{
    public QuestionAnswerManager Answers { get; private set; }
    public AnswerModalManager Modal { get; private set; }
    private CanvasGroup text, images;
    private bool hasQuestion, imageMode;
    private float lastWidth;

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
        controller.Modal = canvas.GetComponent<AnswerModalManager>();
        controller.Modal.Initialize(controller.text, controller.images);
        return controller;
    }

    public async Task<bool> Prepare(Question question)
    {
        bool image = question.answerType == AnswerType.Image;
        text.gameObject.SetActive(!image);
        images.gameObject.SetActive(image);
        var active = image ? images : text;
        active.alpha = 1;
        active.blocksRaycasts = active.interactable = true;
        Answers.ResetButtonBackgrounds();
        bool ready = await Answers.PrepareAsync(question);
        if (!this || !ready) return false;
        imageMode = image;
        hasQuestion = true;
        LayoutSheet();
        return true;
    }

    private void LayoutSheet()
    {
        if (!Modal || !Modal.Content) return;
        float width = Modal.Content.rect.width;
        if (width <= 0) return;
        lastWidth = width;
        float height = Answers.LayoutSheet(width, imageMode);
        var group = (RectTransform)(imageMode ? images : text).transform;
        group.anchorMin = new Vector2(0, 1);
        group.anchorMax = Vector2.one;
        group.pivot = new Vector2(.5f, 1);
        group.anchoredPosition = Vector2.zero;
        group.sizeDelta = new Vector2(0, height);
        Modal.SetContentHeight(height);
    }

    private void LateUpdate()
    {
        if (hasQuestion && Modal && Modal.Content && !Mathf.Approximately(lastWidth, Modal.Content.rect.width))
            LayoutSheet();
    }
}
