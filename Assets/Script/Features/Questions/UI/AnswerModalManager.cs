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
    private RectTransform closeHandle;
    private Button closeButton;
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
            ? "Tempo esgotado. Feche para continuar"
            : "Arraste a alça para a direita para fechar";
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
        rect.sizeDelta = new Vector2(780, 100);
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
        CreateCloseControls();
    }

    private void CreateCloseControls()
    {
        // A alça fica na faixa inferior, fora da área das alternativas.
        closeHandle = new GameObject("CloseHandle", typeof(RectTransform), typeof(Image))
            .GetComponent<RectTransform>();
        closeHandle.SetParent(panel, false);
        closeHandle.anchorMin = closeHandle.anchorMax = new Vector2(1, 0);
        closeHandle.sizeDelta = new Vector2(100, 110);
        closeHandle.anchoredPosition = new Vector2(-60, 105);
        var handleImage = closeHandle.GetComponent<Image>();
        handleImage.color = new Color(0.31f, 0.23f, 0.48f, .16f);
        AddControlLabel(closeHandle, "›", 58);

        var close = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
        var closeRect = close.GetComponent<RectTransform>();
        closeRect.SetParent(panel, false);
        closeRect.anchorMin = closeRect.anchorMax = Vector2.one;
        closeRect.sizeDelta = new Vector2(90, 90);
        closeRect.anchoredPosition = new Vector2(-55, -55);
        close.GetComponent<Image>().color = new Color(0.31f, 0.23f, 0.48f, .16f);
        closeButton = close.GetComponent<Button>();
        closeButton.targetGraphic = close.GetComponent<Image>();
        closeButton.interactable = false;
        closeButton.onClick.AddListener(RequestClose);
        AddControlLabel(closeRect, "×", 58);
    }

    private void AddControlLabel(RectTransform parent, string value, float fontSize)
    {
        var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        Stretch(label.rectTransform, parent);
        label.font = instruction.font;
        label.text = value;
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = instruction.color;
        label.raycastTarget = false;
    }

    private async void RequestClose()
    {
        if (!CanSelect) return;
        try { await Slide(false); }
        catch (System.OperationCanceledException) when (!this) { }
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
        if (closeButton) closeButton.interactable = false;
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
        // Desloca o painel pela largura da área visível, inclusive ao redimensionar.
        var shift = Vector2.right * (1 - progress);
        panel.anchorMin = shift;
        panel.anchorMax = Vector2.one + shift;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
    }

    public void OnBeginDrag(PointerEventData data)
    {
        if (!CanSelect || data.button != PointerEventData.InputButton.Left) return;
        // A transferência do gesto para o painel não deve acionar uma alternativa.
        var pressed = data.pointerPress;
        if (pressed && pressed.TryGetComponent<ButtonPressEffect>(out var effect))
        {
            ExecuteEvents.Execute(pressed, data, ExecuteEvents.pointerUpHandler);
            effect.ForceStopAnimation();
            data.pointerPress = null;
            data.eligibleForClick = false;
        }
        if (!closeHandle ||
            !RectTransformUtility.RectangleContainsScreenPoint(closeHandle, data.pressPosition, data.pressEventCamera)) return;

        pointer = data.pointerId;
        data.eligibleForClick = false;
        EventSystem.current?.SetSelectedGameObject(null);
    }

    public void OnDrag(PointerEventData data)
    {
        if (pointer != data.pointerId) return;
        float width = Mathf.Max(1, viewport.rect.width * canvas.scaleFactor);
        Pose(1 - Mathf.Clamp01((data.position.x - data.pressPosition.x) / width));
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
        if (closeButton) closeButton.interactable = false;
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
        if (closeButton) closeButton.interactable = opening;
        if (!opening)
        {
            Release();
            Dismissed?.Invoke();
        }
    }
}
