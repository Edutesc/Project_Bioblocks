using System.Threading.Tasks;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class AnswerModalManager : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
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

    private TextMeshProUGUI instruction;
    private float progress;
    private int? pointer;
    private bool settled;
    public bool IsOpen => canvas && canvas.enabled;
    public bool CanSelect => IsOpen && settled && !pointer.HasValue;
    public event System.Action Dismissed;

    public void SetTimeout(bool timedOut)
    {
        instruction.text = timedOut
            ? "Tempo esgotado. Arraste para cima para fechar"
            : "Arraste para cima para fechar";
    }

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

        var prompt = new GameObject("SwipeInstruction", typeof(RectTransform), typeof(TextMeshProUGUI));
        prompt.layer = gameObject.layer;
        instruction = prompt.GetComponent<TextMeshProUGUI>();
        var rect = instruction.rectTransform;
        rect.SetParent(panel, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
        rect.sizeDelta = new Vector2(930, 80);
        rect.anchoredPosition = Vector2.up * 105;
        instruction.font = text.GetComponentInChildren<TextMeshProUGUI>(true).font;
        instruction.fontSize = 34;
        instruction.alignment = TextAlignmentOptions.Center;
        instruction.color = new Color32(78, 59, 118, 255);
        instruction.raycastTarget = false;
        SetTimeout(false);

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
        settled = false;
        pointer = null;
        if (canvas) canvas.enabled = false;
        if (suspended == null) return;
        foreach (var raycaster in suspended)
            if (raycaster) raycaster.enabled = true;
        suspended = null;
    }

    private void OnDisable() => Release();

    private void Pose(float progress)
    {
        this.progress = progress;
        blocker.color = new Color(0, 0, 0, .16f * progress);
        // Desloca o painel inteiro por uma altura da área recortada, inclusive ao redimensionar.
        var shift = Vector2.up * (1 - progress);
        panel.anchorMin = shift;
        panel.anchorMax = Vector2.one + shift;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
    }

    public void OnBeginDrag(PointerEventData data)
    {
        if (!CanSelect || data.button != PointerEventData.InputButton.Left ||
            !RectTransformUtility.RectangleContainsScreenPoint(viewport, data.pressPosition)) return;

        // ButtonPressEffect também dispara onClick ao terminar a animação de soltura.
        // O EventSystem envia PointerUp ao botão quando transfere o gesto ao painel.
        var pressed = data.pointerPress;
        if (pressed && pressed.TryGetComponent<ButtonPressEffect>(out var effect))
        {
            ExecuteEvents.Execute(pressed, data, ExecuteEvents.pointerUpHandler);
            effect.ForceStopAnimation();
            data.pointerPress = null;
        }
        pointer = data.pointerId;
        data.eligibleForClick = false;
        EventSystem.current?.SetSelectedGameObject(null);
    }

    public void OnDrag(PointerEventData data)
    {
        if (pointer != data.pointerId) return;
        float height = Mathf.Max(1, viewport.rect.height * canvas.scaleFactor);
        Pose(1 - Mathf.Clamp01((data.position.y - data.pressPosition.y) / height));
    }

    public async void OnEndDrag(PointerEventData data)
    {
        if (pointer != data.pointerId) return;
        OnDrag(data);
        pointer = null;
        try
        {
            // Um gesto curto devolve o painel à posição de leitura.
            await Slide(progress > .85f);
        }
        catch (System.OperationCanceledException) when (!this) { }
    }

    public async Task Slide(bool opening)
    {
        settled = false;
        float start = progress;
        float target = opening ? 1 : 0;
        float duration = (opening ? .46f : .34f) * Mathf.Sqrt(Mathf.Abs(target - start));
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            float t = elapsed / duration;
            float eased = opening ? 1 - Mathf.Pow(1 - t, 3) : t * t;
            Pose(Mathf.Lerp(start, target, eased));
            await Awaitable.NextFrameAsync(destroyCancellationToken);
        }
        Pose(target);
        settled = opening;
        if (!opening)
        {
            Release();
            Dismissed?.Invoke();
        }
    }
}
