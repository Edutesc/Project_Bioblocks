using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class AnswerModalManager : MonoBehaviour
{
    [Header("Fundo do painel")]
    [Tooltip("Defina o sprite no campo Source Image do objeto Background.")]
    [SerializeField] private Image backgroundImage;
    [Tooltip("Raio inferior em unidades do Canvas, usado quando não há sprite.")]
    [SerializeField, Min(0)] private float bottomRadius = 120f;

    private RectTransform viewport;
    private RectTransform panel;
    private RectTransform readingArea;
    private RectTransform bottomBar;
    private Image blocker;
    private Canvas canvas;
    private GraphicRaycaster[] suspended;

    public void Initialize(CanvasGroup text, CanvasGroup images)
    {
        canvas = GetComponent<Canvas>();
        canvas.enabled = false;
        var background = new GameObject("ModalBlocker", typeof(RectTransform), typeof(Image));
        blocker = background.GetComponent<Image>();
        Stretch(blocker.rectTransform, transform);
        blocker.rectTransform.SetAsFirstSibling();
        viewport = new GameObject("AnswerViewport", typeof(RectTransform), typeof(RectMask2D))
            .GetComponent<RectTransform>();
        Stretch(viewport, transform);
        panel = new GameObject("AnswerModalPanel", typeof(RectTransform)).GetComponent<RectTransform>();
        Stretch(panel, viewport);
        Stretch(backgroundImage.rectTransform, panel);
        backgroundImage.raycastTarget = false;
        backgroundImage.enabled = backgroundImage.sprite != null;
        if (backgroundImage.enabled)
        {
            backgroundImage.type = backgroundImage.hasBorder ? Image.Type.Sliced : Image.Type.Simple;
        }
        else
        {
            var surface = panel.gameObject.AddComponent<AnswerPanelImage>();
            surface.Radius = bottomRadius;
            surface.color = new Color32(235, 230, 248, 255);
            surface.raycastTarget = false;
        }

        text.transform.SetParent(panel, false);
        images.transform.SetParent(panel, false);
        ((RectTransform)text.transform).anchoredPosition = new Vector2(0, 65);
        ((RectTransform)images.transform).anchoredPosition = new Vector2(-222, 172);
    }

    private void Stretch(RectTransform rect, Transform parent)
    {
        rect.gameObject.layer = gameObject.layer;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    // Os dois Canvas usam Screen Space Overlay. Projeta a área de leitura no Canvas do modal.
    private void FitViewport()
    {
        if (!readingArea || !bottomBar) return;
        var root = (RectTransform)transform;
        float top = root.InverseTransformPoint(readingArea.TransformPoint(0, readingArea.rect.yMax, 0)).y;
        float bottom = root.InverseTransformPoint(bottomBar.TransformPoint(0, bottomBar.rect.yMax, 0)).y;
        viewport.offsetMin = new Vector2(0, bottom - root.rect.yMin);
        viewport.offsetMax = new Vector2(0, top - root.rect.yMax);
    }

    private void OnRectTransformDimensionsChange()
    {
        if (viewport && canvas.enabled) FitViewport();
    }

    public void Block(RectTransform area = null, RectTransform bar = null)
    {
        readingArea = area;
        bottomBar = bar;
        EventSystem.current?.SetSelectedGameObject(null);
        suspended = System.Array.FindAll(FindObjectsByType<GraphicRaycaster>(FindObjectsSortMode.None),
            r => r.isActiveAndEnabled && r.gameObject.scene != gameObject.scene);
        foreach (var raycaster in suspended) raycaster.enabled = false;
        canvas.enabled = true;
        FitViewport();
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
        blocker.color = new Color(0, 0, 0, .16f * progress);
        // Desloca o painel inteiro por uma altura da área recortada, inclusive ao redimensionar.
        var shift = Vector2.up * (1 - progress);
        panel.anchorMin = shift;
        panel.anchorMax = Vector2.one + shift;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
    }

    public async Task Slide(bool opening)
    {
        float duration = opening ? .46f : .34f;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / duration)
        {
            float progress = opening ? t : 1 - t;
            Pose(1 - Mathf.Pow(1 - progress, 3));
            await Awaitable.NextFrameAsync(destroyCancellationToken);
        }
        Pose(opening ? 1 : 0);
        if (!opening) Release();
    }
}
