using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class AnswerModalManager : MonoBehaviour
{
    private RectTransform panel;
    private Image blocker;
    private Canvas canvas;
    private GraphicRaycaster[] suspended;

    public void Initialize(CanvasGroup text, CanvasGroup images)
    {
        canvas = GetComponent<Canvas>();
        canvas.enabled = false;
        var background = new GameObject("ModalBlocker", typeof(RectTransform), typeof(Image));
        blocker = background.GetComponent<Image>();
        Stretch(blocker.rectTransform);
        blocker.rectTransform.SetAsFirstSibling();
        panel = new GameObject("AnswerModalPanel", typeof(RectTransform)).GetComponent<RectTransform>();
        Stretch(panel);
        text.transform.SetParent(panel, false);
        images.transform.SetParent(panel, false);
        ((RectTransform)text.transform).anchoredPosition = new Vector2(0, 65);
        ((RectTransform)images.transform).anchoredPosition = new Vector2(-222, 172);
    }

    private void Stretch(RectTransform rect)
    {
        rect.gameObject.layer = gameObject.layer;
        rect.SetParent(transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    public void Block()
    {
        EventSystem.current?.SetSelectedGameObject(null);
        suspended = System.Array.FindAll(FindObjectsByType<GraphicRaycaster>(FindObjectsSortMode.None),
            r => r.isActiveAndEnabled && r.gameObject.scene != gameObject.scene);
        foreach (var raycaster in suspended) raycaster.enabled = false;
        canvas.enabled = true;
        Pose(0);
    }

    public void Release()
    {
        if (canvas) canvas.enabled = false;
        if (suspended == null) return;
        foreach (var raycaster in suspended)
            if (raycaster) raycaster.enabled = true;
        suspended = null;
    }

    private void OnDisable() => Release();

    private void Pose(float progress)
    {
        blocker.color = new Color(0, 0, 0, .55f * progress);
        panel.anchoredPosition = Vector2.up * ((RectTransform)transform).rect.height * (1 - progress);
    }

    public async Task Slide(bool opening)
    {
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .32f)
        {
            Pose(Mathf.SmoothStep(0, 1, opening ? t : 1 - t));
            await Awaitable.NextFrameAsync(destroyCancellationToken);
        }
        Pose(opening ? 1 : 0);
        if (!opening) Release();
    }
}
