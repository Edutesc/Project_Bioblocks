using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AnswerButtonThemeManager : MonoBehaviour
{
    [System.Serializable]
    public class AnswerButton
    {
        public Image buttonBackground;
        public TextMeshProUGUI letterText;
        public TextMeshProUGUI answerText;
    }

    [System.Serializable]
    public class ImageAnswerButton
    {
        public Image buttonBackground;
    }

    [Header("Configuration")]
    [SerializeField] private QuestionLevelConfig levelConfig;

    [Header("Text Answer Buttons")]
    [SerializeField] private AnswerButton[] textAnswerButtons = new AnswerButton[4];

    [Header("Image Answer Buttons")]
    [SerializeField] private ImageAnswerButton[] imageAnswerButtons = new ImageAnswerButton[4];

    public void ApplyTheme(int questionLevel, bool isImageAnswer)
    {
        if (levelConfig == null)
        {
            Debug.LogError("QuestionLevelConfig não está atribuído no AnswerButtonThemeManager!");
            return;
        }

        if (isImageAnswer)
        {
            ApplyImageButtonTheme(questionLevel);
        }
        else
        {
            ApplyTextButtonTheme(questionLevel);
        }
    }

    private void ApplyTextButtonTheme(int questionLevel)
    {
        var theme = levelConfig.GetThemeForLevel(questionLevel);

        if (theme == null)
        {
            Debug.LogError($"Theme não encontrado para level {questionLevel}");
            return;
        }

        Debug.Log($"Aplicando tema nos botões de texto - Level {questionLevel} ({theme.levelName})");

        for (int i = 0; i < textAnswerButtons.Length; i++)
        {
            var button = textAnswerButtons[i];

            if (button.buttonBackground != null)
            {
                ApplyLegend(button.buttonBackground, levelConfig.answerButtons.ForLevel(questionLevel), false);
            }

            if (button.letterText != null)
            {
                button.letterText.color = theme.letterTextColor;
            }

            if (button.answerText != null)
            {
                button.answerText.color = theme.answerTextColor;
            }
        }
    }

    private void ApplyImageButtonTheme(int questionLevel)
    {
        var theme = levelConfig.GetThemeForLevel(questionLevel);

        if (theme == null)
        {
            Debug.LogError($"Theme não encontrado para level {questionLevel}");
            return;
        }

        Debug.Log($"Aplicando tema nos botões de imagem - Level {questionLevel} ({theme.levelName})");

        for (int i = 0; i < imageAnswerButtons.Length; i++)
        {
            if (imageAnswerButtons[i].buttonBackground != null)
            {
                var background = imageAnswerButtons[i].buttonBackground;
                ApplyLegend(background, levelConfig.answerButtons.ForLevel(questionLevel), true);
                var letter = background.transform.parent.GetComponentInChildren<TextMeshProUGUI>(true);
                if (letter)
                {
                    letter.color = theme.letterTextColor;
                    string[] labels = { "A", "B", "C", "D" };
                    letter.text = labels[i];
                    letter.alignment = TextAlignmentOptions.Center;
                    letter.margin = Vector4.zero;
                    letter.raycastTarget = false;
                    var rect = letter.rectTransform;
                    rect.anchorMin = rect.anchorMax = new Vector2(.14f, .86f);
                    rect.anchoredPosition = Vector2.zero;
                    rect.sizeDelta = new Vector2(80, 80);
                }
            }
        }
    }

    internal const float TextLegendCenter = 116f;
    internal const float TextLegendSize = 100f;

    public static void ApplyLegend(Image background, Sprite sprite, bool imageAnswer)
    {
        var child = background.transform.Find("AnswerLegend");
        Image legend;
        if (child) legend = child.GetComponent<Image>();
        else
        {
            var obj = new GameObject("AnswerLegend", typeof(RectTransform), typeof(Image));
            legend = obj.GetComponent<Image>();
            var rect = legend.rectTransform;
            rect.SetParent(background.transform, false);
            obj.layer = background.gameObject.layer;
            // Posições das legendas nas artes de texto e de imagem.
            rect.anchorMin = imageAnswer ? new Vector2(.035f, .755f) : new Vector2(0, .5f);
            rect.anchorMax = imageAnswer ? new Vector2(.245f, .965f) : new Vector2(0, .5f);
            if (imageAnswer) rect.offsetMin = rect.offsetMax = Vector2.zero;
            else
            {
                rect.sizeDelta = new Vector2(TextLegendSize, TextLegendSize);
                rect.anchoredPosition = new Vector2(TextLegendCenter, 0);
            }
            legend.raycastTarget = false;
        }
        legend.sprite = sprite;
        legend.color = Color.white;
        legend.gameObject.SetActive(sprite != null);
        background.sprite = null;
        background.color = new Color(1, 1, 1, 0);
        background.raycastTarget = true;
    }

    private void SetLegendFeedback(Image background, bool isCorrect)
    {
        var legend = background.transform.Find("AnswerLegend");
        if (!legend) return;
        var image = legend.GetComponent<Image>();
        image.sprite = isCorrect ? levelConfig.answerButtons.correct : levelConfig.answerButtons.wrong;
        image.gameObject.SetActive(image.sprite != null);
    }

    public void MarkButtonAsAnswered(int buttonIndex, bool isCorrect, int questionLevel, bool isImageAnswer)
    {
        if (levelConfig == null)
        {
            Debug.LogError("QuestionLevelConfig não está atribuído!");
            return;
        }

        if (buttonIndex < 0 || buttonIndex >= 4)
        {
            Debug.LogError($"Índice de botão inválido: {buttonIndex}");
            return;
        }

        if (isImageAnswer)
        {
            MarkImageButtonAsAnswered(buttonIndex, isCorrect);
        }
        else
        {
            MarkTextButtonAsAnswered(buttonIndex, isCorrect);
        }
    }

    private void MarkTextButtonAsAnswered(int buttonIndex, bool isCorrect)
    {
        var button = textAnswerButtons[buttonIndex];

        if (button.buttonBackground == null) return;
        SetLegendFeedback(button.buttonBackground, isCorrect);
        Debug.Log($"Botão de texto {buttonIndex} marcado como {(isCorrect ? "CORRETO" : "INCORRETO")}");
    }

    private void MarkImageButtonAsAnswered(int buttonIndex, bool isCorrect)
    {
        var button = imageAnswerButtons[buttonIndex];

        if (button.buttonBackground == null) return;
        SetLegendFeedback(button.buttonBackground, isCorrect);
        Debug.Log($"Botão de imagem {buttonIndex} marcado como {(isCorrect ? "CORRETO" : "INCORRETO")}");
    }

    public void ResetAllButtonBackgrounds(int questionLevel, bool isImageAnswer)
    {
        ApplyTheme(questionLevel, isImageAnswer);
    }

    private void OnValidate()
    {
        if (textAnswerButtons.Length != 4)
        {
            Debug.LogWarning("TextAnswerButtons deve ter exatamente 4 elementos (A, B, C, D)!");
        }

        if (imageAnswerButtons.Length != 4)
        {
            Debug.LogWarning("ImageAnswerButtons deve ter exatamente 4 elementos!");
        }

        string[] letters = { "A", "B", "C", "D" };
        for (int i = 0; i < Mathf.Min(textAnswerButtons.Length, 4); i++)
        {
            if (textAnswerButtons[i].letterText != null)
            {
                textAnswerButtons[i].letterText.text = letters[i];
            }
        }
    }
}
