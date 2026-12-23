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
                button.buttonBackground.sprite = levelConfig.sharedAnswerButtonBackground;
                ApplyLegend(button.buttonBackground, theme.answerLegend, false);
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
                background.sprite = levelConfig.sharedAnswerImageButtonBackground;
                ApplyLegend(background, theme.answerLegend, true);
                var letter = background.transform.parent.GetComponentInChildren<TextMeshProUGUI>(true);
                if (letter) letter.color = theme.letterTextColor;
            }
        }
    }

    private static void ApplyLegend(Image background, Sprite sprite, bool imageAnswer)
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
            rect.anchorMin = imageAnswer ? new Vector2(19f / 431, 330f / 430) : new Vector2(56f / 1080, 48f / 210);
            rect.anchorMax = imageAnswer ? new Vector2(103f / 431, 414f / 430) : new Vector2(170f / 1080, 162f / 210);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            legend.raycastTarget = false;
        }
        legend.sprite = sprite;
        legend.gameObject.SetActive(sprite != null);
    }

    private static void HideLegend(Image background)
    {
        var legend = background.transform.Find("AnswerLegend");
        if (legend) legend.gameObject.SetActive(false);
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

        var theme = levelConfig.GetThemeForLevel(questionLevel);

        if (theme == null)
        {
            Debug.LogError($"Theme não encontrado para level {questionLevel}");
            return;
        }

        if (isImageAnswer)
        {
            MarkImageButtonAsAnswered(buttonIndex, isCorrect, theme);
        }
        else
        {
            MarkTextButtonAsAnswered(buttonIndex, isCorrect, theme);
        }
    }

    private void MarkTextButtonAsAnswered(int buttonIndex, bool isCorrect, QuestionLevelConfig.LevelTheme theme)
    {
        var button = textAnswerButtons[buttonIndex];

        if (button.buttonBackground != null)
        {
            Sprite feedbackSprite = isCorrect ? theme.correctAnswerBackground : theme.incorrectAnswerBackground;

            if (feedbackSprite != null)
            {
                HideLegend(button.buttonBackground);
                button.buttonBackground.sprite = feedbackSprite;
                Debug.Log($"Botão de texto {buttonIndex} marcado como {(isCorrect ? "CORRETO" : "INCORRETO")}");
            }
            else
            {
                Debug.LogWarning($"Sprite de feedback {(isCorrect ? "correto" : "incorreto")} não está atribuído no level {theme.level}!");
            }
        }
    }

    private void MarkImageButtonAsAnswered(int buttonIndex, bool isCorrect, QuestionLevelConfig.LevelTheme theme)
    {
        var button = imageAnswerButtons[buttonIndex];

        if (button.buttonBackground != null)
        {
            Sprite feedbackSprite = isCorrect ? theme.correctAnswerImageBackground : theme.incorrectAnswerImageBackground;

            if (feedbackSprite != null)
            {
                HideLegend(button.buttonBackground);
                button.buttonBackground.sprite = feedbackSprite;
                Debug.Log($"Botão de imagem {buttonIndex} marcado como {(isCorrect ? "CORRETO" : "INCORRETO")}");
            }
            else
            {
                Debug.LogWarning($"Sprite de feedback de imagem {(isCorrect ? "correto" : "incorreto")} não está atribuído no level {theme.level}!");
            }
        }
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
