using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Painel inferior permanente durante a sessão de perguntas.
public sealed class AnswerModalManager : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Fundo do painel")]
    [Tooltip("Sprite do painel. Use bordas de 9-slice para preservar os cantos ao expandir.")]
    [SerializeField] private Sprite sheetBackground;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private RectTransform sheetPanel;
    [SerializeField] private CanvasGroup navigationBar;
    [SerializeField, Range(.01f, .95f)] private float headerTextureFraction = 374f / 2048f;
    [SerializeField, Min(1)] private float cornerTexturePixels = 100f;
    [SerializeField, Min(0)] private float bottomRadius = 120f;
    [SerializeField, Min(0)] private float sideInset = 35f;
    [SerializeField, Min(0)] private float bottomInset = 35f;
    [SerializeField, Min(0)] private float handleHeight = 42f;
    [SerializeField, Min(0)] private float barPadding = 12f;

    private Canvas canvas;
    private SheetBackgroundGraphic artworkGraphic;
    private RectTransform panel, header, body, content, readingArea, bar;
    private RectTransform originalParent;
    private RectTransform feedback, feedbackParent;
    private int feedbackSibling;
    private int originalSibling;
    private Vector2 originalMin, originalMax, originalPivot, originalSize, originalPosition;
    private ScrollRect scroll;
    private bool initialized, bound, dragging, animating, expanded, completion;
    private int? pointer;
    private float height, startHeight, minHeight, maxHeight, baseHeaderHeight;
    private Vector2 dragStart;
    private int animationVersion;

    public bool IsOpen => expanded;
    public bool CanSelect => bound && expanded && !dragging && !animating;
    public RectTransform Content => content;
    public CanvasGroup NavigationBar => navigationBar;
    public event System.Action Expanded;
    public event System.Action<RectTransform> SheetMoved;
    public event System.Action Dismissed;

    public void Initialize(CanvasGroup text, CanvasGroup images)
    {
        if (initialized) return;
        initialized = true;
        canvas = GetComponent<Canvas>();
        canvas.enabled = false;
        panel = sheetPanel ? sheetPanel : CreateRect("AnswerSheet", transform);
        panel.anchorMin = new Vector2(0, 0);
        panel.anchorMax = new Vector2(1, 0);
        panel.pivot = new Vector2(.5f, 0);
        panel.offsetMin = new Vector2(sideInset, bottomInset);
        panel.offsetMax = new Vector2(-sideInset, bottomInset);

        if (!backgroundImage)
        {
            var bg = CreateRect("Background", panel);
            backgroundImage = bg.gameObject.AddComponent<Image>();
        }
        Stretch(backgroundImage.rectTransform, panel);
        backgroundImage.rectTransform.SetAsFirstSibling();
        backgroundImage.raycastTarget = false;
        if (sheetBackground) backgroundImage.sprite = sheetBackground;
        var artwork = sheetBackground ? sheetBackground : backgroundImage.sprite;
        backgroundImage.enabled = false;
        if (artwork)
        {
            var artRect = CreateRect("SheetArtwork", panel);
            Stretch(artRect, panel);
            artRect.SetAsFirstSibling();
            artworkGraphic = artRect.gameObject.AddComponent<SheetBackgroundGraphic>();
            artworkGraphic.sprite = artwork;
            artworkGraphic.color = Color.white;
            artworkGraphic.raycastTarget = false;
            artworkGraphic.HeaderFraction = headerTextureFraction;
            artworkGraphic.CornerPixels = cornerTexturePixels;
        }
        else
        {
            var surface = panel.gameObject.AddComponent<AnswerPanelImage>();
            surface.Radius = bottomRadius;
            surface.RoundTop = true;
            surface.color = new Color32(250, 196, 0, 255);
            surface.raycastTarget = false;
        }

        header = CreateRect("SheetHeader", panel);
        header.anchorMin = new Vector2(0, 1);
        header.anchorMax = Vector2.one;
        header.pivot = new Vector2(.5f, 1);
        var headerHit = header.gameObject.AddComponent<Image>();
        headerHit.color = Color.clear;
        var handle = CreateRect("Handle", header);
        handle.anchorMin = handle.anchorMax = new Vector2(.5f, 1);
        handle.sizeDelta = new Vector2(100, 10);
        handle.anchoredPosition = new Vector2(0, -handleHeight / 2);
        var handleImage = handle.gameObject.AddComponent<Image>();
        handleImage.color = new Color32(110, 95, 80, 180);
        handleImage.raycastTarget = false;

        var scrollRoot = CreateRect("AnswerScroll", panel);
        scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        body = CreateRect("Viewport", scrollRoot);
        body.gameObject.AddComponent<RectMask2D>();
        body.gameObject.AddComponent<Image>().color = Color.clear;
        var relay = body.gameObject.AddComponent<AnswerSheetScrollRelay>();
        relay.Initialize(this, scroll);
        Stretch(body, scrollRoot);
        content = CreateRect("Content", body);
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(.5f, 1);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        scroll.viewport = body;
        scroll.content = content;

        Stretch(text.GetComponent<RectTransform>(), content);
        Stretch(images.GetComponent<RectTransform>(), content);
        text.GetComponent<RectTransform>().anchorMin = new Vector2(0, 1);
        text.GetComponent<RectTransform>().pivot = new Vector2(.5f, 1);
        images.GetComponent<RectTransform>().anchorMin = new Vector2(0, 1);
        images.GetComponent<RectTransform>().pivot = new Vector2(.5f, 1);
    }

    // Vincula a área da pergunta e move a barra existente, preservando seus listeners.
    public void Block(RectTransform area = null, RectTransform bottomBar = null)
    {
        if (!initialized || !area || !bottomBar) return;
        readingArea = area;
        if (!bound)
        {
            bar = bottomBar;
            originalParent = bar.parent as RectTransform;
            originalSibling = bar.GetSiblingIndex();
            originalMin = bar.anchorMin;
            originalMax = bar.anchorMax;
            originalPivot = bar.pivot;
            originalSize = bar.sizeDelta;
            originalPosition = bar.anchoredPosition;
            float barHeight = bar.rect.height;
            minHeight = baseHeaderHeight = handleHeight + barHeight + 2 * barPadding;
            bar.SetParent(header, false);
            bar.anchorMin = new Vector2(0, 0);
            bar.anchorMax = Vector2.one;
            bar.pivot = new Vector2(.5f, .5f);
            bar.offsetMin = new Vector2(barPadding, barPadding);
            bar.offsetMax = new Vector2(-barPadding, -handleHeight - barPadding);
            header.sizeDelta = new Vector2(0, minHeight);
            bound = true;
        }
        canvas.enabled = true;
        RefreshBounds();
        SetHeight(minHeight);
    }

    private void RefreshBounds()
    {
        if (!readingArea || !bound) return;
        var root = (RectTransform)transform;
        float top = root.InverseTransformPoint(readingArea.TransformPoint(0, readingArea.rect.yMax, 0)).y;
        maxHeight = Mathf.Max(minHeight, top - root.rect.yMin - bottomInset);
        var scrollRect = (RectTransform)scroll.transform;
        scrollRect.anchorMin = Vector2.zero;
        scrollRect.anchorMax = Vector2.one;
        scrollRect.offsetMin = Vector2.zero;
        scrollRect.offsetMax = new Vector2(0, -minHeight);
        if (artworkGraphic) artworkGraphic.SetHeaderHeight(baseHeaderHeight);
    }

    private void SetHeight(float value)
    {
        height = Mathf.Clamp(value, minHeight, maxHeight);
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        scroll.enabled = expanded && !dragging && !animating;
        SheetMoved?.Invoke(panel);
    }

    private void OnRectTransformDimensionsChange()
    {
        if (!bound || !canvas || !canvas.enabled) return;
        RefreshBounds();
        SetHeight(expanded ? maxHeight : minHeight);
    }

    public void OnBeginDrag(PointerEventData data) => BeginSheetDrag(data);
    public void OnDrag(PointerEventData data) => DragSheet(data);
    public void OnEndDrag(PointerEventData data) => EndSheetDrag(data);

    public void BeginSheetDrag(PointerEventData data)
    {
        if (!bound || completion || animating || data.button != PointerEventData.InputButton.Left) return;
        pointer = data.pointerId;
        dragging = true;
        dragStart = data.pressPosition;
        startHeight = height;
        scroll.StopMovement();
        scroll.enabled = false;
        data.eligibleForClick = false;
    }

    public void DragSheet(PointerEventData data)
    {
        if (!dragging || pointer != data.pointerId) return;
        SetHeight(startHeight + (data.position.y - dragStart.y) / Mathf.Max(.01f, canvas.scaleFactor));
    }

    public async void EndSheetDrag(PointerEventData data)
    {
        if (!dragging || pointer != data.pointerId) return;
        DragSheet(data);
        dragging = false;
        pointer = null;
        float delta = height - startHeight;
        bool open = Mathf.Abs(delta) < 35 ? expanded : delta > 0;
        try { await Slide(open); }
        catch (System.OperationCanceledException) when (!this) { }
    }

    public async Task Slide(bool opening)
    {
        if (!bound) return;
        int version = ++animationVersion;
        animating = true;
        scroll.enabled = false;
        scroll.StopMovement();
        float start = height;
        float target = opening ? maxHeight : minHeight;
        float duration = .28f * Mathf.Sqrt(Mathf.Abs(target - start) / Mathf.Max(1, maxHeight - minHeight));
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            if (version != animationVersion) return;
            float t = 1 - Mathf.Pow(1 - elapsed / duration, 3);
            SetHeight(Mathf.Lerp(start, target, t));
            await Awaitable.NextFrameAsync(destroyCancellationToken);
        }
        if (version != animationVersion) return;
        bool changed = expanded != opening;
        expanded = opening;
        animating = false;
        SetHeight(target);
        if (changed && opening) Expanded?.Invoke();
        if (changed && !opening) Dismissed?.Invoke();
    }

    public void ResetSheet()
    {
        ++animationVersion;
        dragging = animating = expanded = false;
        pointer = null;
        if (!bound) return;
        ClearFeedback();
        RefreshBounds();
        scroll.StopMovement();
        content.anchoredPosition = Vector2.zero;
        SetHeight(minHeight);
    }

    public void ShowCompletion()
    {
        ResetSheet();
        completion = true;
        var handle = header.Find("Handle");
        if (handle) handle.gameObject.SetActive(false);
    }

    public void SetContentHeight(float value)
    {
        if (!content) return;
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(0, value));
    }

    public void PlaceFeedback(RectTransform item)
    {
        if (!bound || !item) return;
        ClearFeedback();
        feedback = item;
        feedbackParent = item.parent as RectTransform;
        feedbackSibling = item.GetSiblingIndex();
        float feedbackHeight = item.rect.height;
        float feedbackWidth = Mathf.Min(item.rect.width, Mathf.Max(1, panel.rect.width - 2 * barPadding));
        item.SetParent(header, false);
        item.anchorMin = item.anchorMax = new Vector2(.5f, 1);
        item.pivot = new Vector2(.5f, 1);
        item.anchoredPosition = new Vector2(0, -baseHeaderHeight - barPadding);
        item.sizeDelta = new Vector2(feedbackWidth, feedbackHeight);
        minHeight = baseHeaderHeight + feedbackHeight + 2 * barPadding;
        header.sizeDelta = new Vector2(0, minHeight);
        RefreshBounds();
        SetHeight(expanded ? maxHeight : minHeight);
    }

    private void ClearFeedback()
    {
        if (feedback && feedbackParent)
        {
            feedback.SetParent(feedbackParent, false);
            feedback.SetSiblingIndex(feedbackSibling);
        }
        feedback = feedbackParent = null;
        minHeight = baseHeaderHeight;
        if (header) header.sizeDelta = new Vector2(0, minHeight);
    }

    private void OnDestroy()
    {
        ClearFeedback();
        if (!bound || !bar || !originalParent) return;
        bar.SetParent(originalParent, false);
        bar.SetSiblingIndex(originalSibling);
        bar.anchorMin = originalMin;
        bar.anchorMax = originalMax;
        bar.pivot = originalPivot;
        bar.sizeDelta = originalSize;
        bar.anchoredPosition = originalPosition;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.layer = parent.gameObject.layer;
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Stretch(RectTransform rect, Transform parent)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}

// Encaminha a rolagem vertical ao conteúdo quando o painel já está expandido.
public sealed class AnswerSheetScrollRelay : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private AnswerModalManager sheet;
    private ScrollRect scroll;
    private bool movingSheet;

    public void Initialize(AnswerModalManager owner, ScrollRect scrollRect)
    {
        sheet = owner;
        scroll = scrollRect;
    }

    public void OnBeginDrag(PointerEventData data)
    {
        float dy = data.position.y - data.pressPosition.y;
        movingSheet = !sheet.IsOpen || (dy < 0 && scroll.verticalNormalizedPosition >= .999f);
        if (movingSheet) sheet.BeginSheetDrag(data);
        else scroll.OnBeginDrag(data);
    }

    public void OnDrag(PointerEventData data)
    {
        if (movingSheet) sheet.DragSheet(data);
        else scroll.OnDrag(data);
    }

    public void OnEndDrag(PointerEventData data)
    {
        if (movingSheet) sheet.EndSheetDrag(data);
        else scroll.OnEndDrag(data);
    }
}
