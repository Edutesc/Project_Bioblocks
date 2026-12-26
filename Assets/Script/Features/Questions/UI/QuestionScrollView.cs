using BioBlocks.Content;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Scroll vertical apenas para o enunciado. Na fase inicial, usa a mesma
/// área da pergunta no layout antigo; as alternativas e a barra ficam fora.
/// </summary>
public sealed class QuestionScrollView
{
    private readonly ScrollRect scroll;
    private readonly RectTransform viewport;
    public RectTransform Viewport => viewport;
    private readonly RectTransform content;
    private readonly RectTransform textContainer;
    private readonly RectTransform imageContainer;
    private readonly TextMeshProUGUI questionText;
    private readonly Image questionImage;
    private ContentRenderer structuredReader;

    private const float TextHorizontalPadding = 70f;
    private const float TextVerticalPadding = 56f;
    private const float ImagePadding = 54f;

    private QuestionScrollView(ScrollRect scroll, RectTransform viewport,
        RectTransform content, RectTransform textContainer, RectTransform imageContainer,
        TextMeshProUGUI questionText, Image questionImage)
    {
        this.scroll = scroll;
        this.viewport = viewport;
        this.content = content;
        this.textContainer = textContainer;
        this.imageContainer = imageContainer;
        this.questionText = questionText;
        this.questionImage = questionImage;
    }

    /// <summary>
    /// Reaproveita os containers existentes para manter referências e temas.
    /// Não altera a cena serializada nem move os controles de resposta.
    /// </summary>
    public static QuestionScrollView Create(TextMeshProUGUI text, Image image)
    {
        if (text == null || image == null)
            return null;

        var textContainer = text.rectTransform.parent as RectTransform;
        var imageContainer = image.rectTransform.parent as RectTransform;
        if (textContainer == null || imageContainer == null ||
            textContainer == imageContainer || textContainer.parent != imageContainer.parent)
        {
            Debug.LogError("[QuestionScrollView] Containers de pergunta incompatíveis.");
            return null;
        }

        var root = CreateRect("QuestionScrollView", textContainer.parent);
        root.SetSiblingIndex(textContainer.GetSiblingIndex());
        root.anchorMin = textContainer.anchorMin;
        root.anchorMax = textContainer.anchorMax;
        root.pivot = textContainer.pivot;
        root.sizeDelta = textContainer.sizeDelta;
        root.anchoredPosition = textContainer.anchoredPosition;

        var scroll = root.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.inertia = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        var viewport = CreateRect("Viewport", root);
        Stretch(viewport, Vector2.zero, Vector2.zero);
        viewport.gameObject.AddComponent<RectMask2D>();
        // Os fundos existentes recebem o drag e respeitam o CanvasGroup
        // da pergunta (inclusive durante loading e feedback de conclusão).

        var content = CreateRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, root.rect.height);

        scroll.viewport = viewport;
        scroll.content = content;

        PrepareContainer(textContainer, content, text.rectTransform);
        PrepareContainer(imageContainer, content, image.rectTransform);
        Stretch(text.rectTransform,
            new Vector2(TextHorizontalPadding, TextVerticalPadding),
            new Vector2(-TextHorizontalPadding, -TextVerticalPadding));

        // Mantém altura dinâmica em vez de reduzir a fonte.
        text.enableAutoSizing = false;
        image.preserveAspect = true;
        Stretch(image.rectTransform, Vector2.one * ImagePadding, -Vector2.one * ImagePadding);

        return new QuestionScrollView(scroll, viewport, content, textContainer,
            imageContainer, text, image);
    }

    private Button reveal;
    private TextMeshProUGUI answerSheetTip;
    private RectTransform hintSlot;
    private RectTransform bottom;
    private RectTransform hintButton;
    private Vector2 lastSize;

    public ContentRenderer CreateStructuredReader(ContentRenderer prefab)
    {
        if (!structuredReader)
            structuredReader = Object.Instantiate(prefab, textContainer, false);
        structuredReader.gameObject.name = "StructuredQuestionContent";
        return structuredReader;
    }

    public void SetStructuredVisible(bool visible)
    {
        if (structuredReader) structuredReader.gameObject.SetActive(visible);
        if (questionText) questionText.gameObject.SetActive(!visible);
    }

    public void SetAnswerSheetTipVisible(bool visible)
    {
        if (!answerSheetTip && visible)
        {
            var rect = CreateRect("AnswerSheetTip", content);
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, 1);
            answerSheetTip = rect.gameObject.AddComponent<TextMeshProUGUI>();
            answerSheetTip.font = questionText.font;
            answerSheetTip.fontSize = questionText.fontSize;
            answerSheetTip.fontStyle = FontStyles.Bold;
            answerSheetTip.color = QuestionHintGraphic.Ink;
            answerSheetTip.alignment = TextAlignmentOptions.TopLeft;
            answerSheetTip.raycastTarget = false;
            answerSheetTip.text = "Arraste a barra inferior para cima para ver as alternativas.";
        }

        if (answerSheetTip)
            answerSheetTip.gameObject.SetActive(visible);
    }

    public void Configure(RectTransform hint, RectTransform bar, UnityEngine.Events.UnityAction clicked)
    {
        bottom = bar;
        hintButton = hint;
        Stretch((RectTransform)scroll.transform, Vector2.zero, Vector2.zero);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        var rect = CreateRect("RevealAnswersButton", content);
        rect.sizeDelta = new Vector2(720, 132);
        var background = rect.gameObject.AddComponent<Image>();
        background.color = new Color32(16, 84, 125, 255);
        reveal = rect.gameObject.AddComponent<Button>();
        reveal.targetGraphic = background;
        reveal.onClick.AddListener(clicked);
        var label = CreateRect("Label", rect).gameObject.AddComponent<TextMeshProUGUI>();
        Stretch(label.rectTransform, Vector2.zero, Vector2.zero);
        label.font = questionText.font;
        label.fontSize = 46;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.text = "Ver alternativas";
        hintSlot = CreateRect("HintSlot", content);
        hintSlot.sizeDelta = new Vector2(-2f * TextHorizontalPadding, 148f);
        hintSlot.anchorMin = new Vector2(0, 1);
        hintSlot.anchorMax = new Vector2(1, 1);
        hint.SetParent(hintSlot, false);
        Stretch(hint, Vector2.zero, Vector2.zero);
        var explanation = CreateRect("ExplanationLabel", hint).gameObject.AddComponent<TextMeshProUGUI>();
        Stretch(explanation.rectTransform, new Vector2(154, 0), new Vector2(-112, 0));
        explanation.font = questionText.font;
        explanation.fontSize = 44;
        explanation.fontStyle = FontStyles.Bold;
        explanation.color = QuestionHintGraphic.Ink;
        explanation.alignment = TextAlignmentOptions.MidlineLeft;
        explanation.raycastTarget = false;
        explanation.text = "Entenda a resposta";
        hint.anchoredPosition = Vector2.zero;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
    }

    public void SetControls(bool reading, bool review, bool image, float feedbackHeight = 0)
    {
        reveal.gameObject.SetActive(false);
        hintSlot.gameObject.SetActive(review);
        scroll.StopMovement();
        scroll.enabled = reading || review;
        Refresh(image, false);
    }

    public void SetSheetTop(RectTransform sheet)
    {
        if (!sheet) return;
        var root = (RectTransform)viewport.parent;
        float top = root.InverseTransformPoint(sheet.TransformPoint(0, sheet.rect.yMax, 0)).y;
        viewport.offsetMin = Vector2.up * Mathf.Clamp(top - root.rect.yMin, 0, root.rect.height);
    }

    public void SetLocked(bool locked)
    {
        scroll.StopMovement();
        scroll.enabled = !locked;
        reveal.interactable = !locked;
    }

    public void ReserveBottom(float extra)
    {
        var parent = (RectTransform)viewport.parent;
        var top = bottom.TransformPoint(0, bottom.rect.yMax, 0);
        float inset = parent.InverseTransformPoint(top).y - parent.rect.yMin + extra;
        viewport.offsetMin = Vector2.up * Mathf.Max(0, inset);
    }

    public void SetLabel(string value) =>
        reveal.GetComponentInChildren<TextMeshProUGUI>(true).text = value;

    public void CheckSize(bool image)
    {
        if (lastSize != viewport.rect.size) Refresh(image, false);
    }

    public void Refresh(bool isImage, bool resetPosition)
    {
        Canvas.ForceUpdateCanvases();
        lastSize = viewport.rect.size;
        float minHeight = 180f;
        float width = Mathf.Max(1f, viewport.rect.width);
        float height = minHeight;

        bool structured = structuredReader && structuredReader.gameObject.activeSelf;
        if (structured)
        {
            structuredReader.RefreshLayout();
            height = Mathf.Max(minHeight, ((RectTransform)structuredReader.transform).rect.height);
        }
        else if (isImage)
        {
            if (questionImage.gameObject.activeSelf && questionImage.sprite != null)
            {
                var spriteRect = questionImage.sprite.rect;
                height = CalculateImageHeight(minHeight, width, spriteRect.width,
                    spriteRect.height, ImagePadding);
            }
        }
        else
        {
            var margin = questionText.margin;
            float textWidth = Mathf.Max(1f, width - 2f * TextHorizontalPadding - margin.x - margin.z);
            var preferred = questionText.GetPreferredValues(questionText.text, textWidth, float.MaxValue);
            height = Mathf.Max(minHeight, preferred.y + margin.y + margin.w + 2f * TextVerticalPadding);
        }

        var visibleContainer = isImage && !structured ? imageContainer : textContainer;
        visibleContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        if (answerSheetTip && answerSheetTip.gameObject.activeSelf)
        {
            const float gap = 24f;
            float tipWidth = Mathf.Max(1f, width - 2f * TextHorizontalPadding);
            float tipHeight = answerSheetTip.GetPreferredValues(answerSheetTip.text, tipWidth, float.MaxValue).y;
            var rect = answerSheetTip.rectTransform;
            rect.anchoredPosition = Vector2.down * (height + gap);
            rect.sizeDelta = new Vector2(-2f * TextHorizontalPadding, tipHeight);
            height += gap + tipHeight + TextVerticalPadding;
        }
        if (reveal != null)
        {
            hintSlot.anchoredPosition = Vector2.down * (height + 60);
            if (hintSlot.gameObject.activeSelf && hintButton.gameObject.activeSelf)
                height += 220;
        }
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);

        if (resetPosition)
        {
            scroll.StopMovement();
            content.anchoredPosition = Vector2.zero;
        }

        Canvas.ForceUpdateCanvases();
        if (resetPosition)
            scroll.verticalNormalizedPosition = 1f;
    }

    public static float CalculateImageHeight(float minimumHeight, float availableWidth,
        float imageWidth, float imageHeight, float padding)
    {
        if (imageWidth <= 0f || imageHeight <= 0f)
            return minimumHeight;

        float innerWidth = Mathf.Max(1f, availableWidth - 2f * padding);
        return Mathf.Max(minimumHeight, innerWidth * imageHeight / imageWidth + 2f * padding);
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.layer = parent.gameObject.layer;
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void PrepareContainer(RectTransform container, RectTransform parent,
        RectTransform foreground)
    {
        container.SetParent(parent, false);
        container.anchorMin = new Vector2(0f, 1f);
        container.anchorMax = new Vector2(1f, 1f);
        container.pivot = new Vector2(0.5f, 1f);
        container.anchoredPosition = Vector2.zero;
        container.sizeDelta = new Vector2(0f, container.sizeDelta.y);

        // O fundo temático acompanha a altura do container.
        foreach (Transform child in container)
        {
            if (child == foreground || !(child is RectTransform rect))
                continue;
            if (child.TryGetComponent<Image>(out _))
                Stretch(rect, Vector2.zero, Vector2.zero);
        }
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }
}
