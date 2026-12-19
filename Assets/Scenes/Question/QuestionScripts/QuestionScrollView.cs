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
    private readonly RectTransform content;
    private readonly RectTransform textContainer;
    private readonly RectTransform imageContainer;
    private readonly TextMeshProUGUI questionText;
    private readonly Image questionImage;

    private const float TextHorizontalPadding = 70f;
    private const float TextVerticalPadding = 30f;
    private const float ImagePadding = 20f;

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
        scroll.movementType = ScrollRect.MovementType.Elastic;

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

    public void Refresh(bool isImage, bool resetPosition)
    {
        Canvas.ForceUpdateCanvases();
        float minHeight = Mathf.Max(1f, viewport.rect.height);
        float width = Mathf.Max(1f, viewport.rect.width);
        float height = minHeight;

        if (isImage)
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
            float textWidth = Mathf.Max(1f, width - 2f * TextHorizontalPadding);
            var preferred = questionText.GetPreferredValues(questionText.text, textWidth, float.MaxValue);
            height = Mathf.Max(minHeight, preferred.y + 2f * TextVerticalPadding);
        }

        var visibleContainer = isImage ? imageContainer : textContainer;
        visibleContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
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
