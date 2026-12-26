using QuestionSystem;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuestionAnswerManager : MonoBehaviour
{
    [Header("Answer Buttons")]
    [SerializeField] private Button[] textAnswerButtons;
    [SerializeField] private Button[] imageAnswerButtons;

    [Header("Theme Configuration")]
    [SerializeField] private QuestionLevelConfig levelConfig;
    [SerializeField] private AnswerButtonThemeManager answerButtonThemeManager;

    [Header("Text Button Components")]
    [SerializeField] private Image[] textButtonBackgrounds;
    [SerializeField] private TextMeshProUGUI[] letterTexts;

    [Header("Image Button Components")]
    [SerializeField] private Image[] imageButtonBackgrounds;
    [SerializeField] private Image[] imageButtonContents;

    private TextMeshProUGUI[] buttonTexts;
    private int currentQuestionLevel = 1;
    private bool currentIsImageAnswer = false;

    private CancellationTokenSource _activeLoadCts;
    private Sprite[] _ownedAnswerSprites;
    private bool[] _ownedAnswerSpriteTextures;

    public event System.Action<int> OnAnswerSelected;

    // Organiza os controles existentes dentro do conteúdo rolável do painel.
    public float LayoutSheet(float width, bool imageAnswers)
    {
        const float padding = 22f, gap = 18f;
        if (imageAnswers)
        {
            float cell = Mathf.Max(1, Mathf.Min(420f, (width - 2 * padding - gap) / 2));
            float left = (width - 2 * cell - gap) / 2;
            for (int i = 0; i < imageAnswerButtons.Length; i++)
            {
                if (!imageAnswerButtons[i]) continue;
                var button = (RectTransform)imageAnswerButtons[i].transform;
                var wrapper = (RectTransform)button.parent;
                wrapper.anchorMin = wrapper.anchorMax = new Vector2(0, 1);
                wrapper.pivot = new Vector2(0, 1);
                wrapper.sizeDelta = new Vector2(cell, cell);
                wrapper.anchoredPosition = new Vector2(left + (i % 2) * (cell + gap), -padding - (i / 2) * (cell + gap));
                StretchRect(button, Vector2.zero, Vector2.zero);
                StretchRect(imageButtonBackgrounds[i].rectTransform, Vector2.zero, Vector2.zero);
                StretchRect(imageButtonContents[i].rectTransform, Vector2.one * 15, -Vector2.one * 15);
            }
            return 2 * padding + 2 * cell + gap;
        }

        const float letterSize = 80f, letterGap = 24f, textRightInset = 20f;
        const float textLeftInset = AnswerButtonThemeManager.TextLegendCenter
            + AnswerButtonThemeManager.TextLegendSize / 2f + letterGap;
        float textWidth = Mathf.Max(1, width - 2 * padding - textLeftInset - textRightInset);
        float y = padding;
        for (int i = 0; i < textAnswerButtons.Length; i++)
        {
            if (!textAnswerButtons[i] || !buttonTexts[i]) continue;
            var row = (RectTransform)textAnswerButtons[i].transform;
            var answerText = buttonTexts[i];
            answerText.margin = Vector4.zero;
            answerText.alignment = TextAlignmentOptions.MidlineLeft;
            answerText.enableAutoSizing = false;
            float h = Mathf.Max(125, answerText.GetPreferredValues(answerText.text, textWidth, float.MaxValue).y + 32);
            row.anchorMin = new Vector2(0, 1);
            row.anchorMax = Vector2.one;
            row.pivot = new Vector2(.5f, 1);
            row.offsetMin = new Vector2(padding, -y - h);
            row.offsetMax = new Vector2(-padding, -y);
            StretchRect(textButtonBackgrounds[i].rectTransform, Vector2.zero, Vector2.zero);
            StretchRect(answerText.rectTransform, new Vector2(textLeftInset, 12), new Vector2(-textRightInset, -12));
            if (letterTexts[i])
            {
                var letter = letterTexts[i].rectTransform;
                letter.anchorMin = letter.anchorMax = new Vector2(0, .5f);
                letter.sizeDelta = new Vector2(letterSize, letterSize);
                letter.anchoredPosition = new Vector2(AnswerButtonThemeManager.TextLegendCenter, 0);
                letterTexts[i].alignment = TextAlignmentOptions.Center;
                letterTexts[i].raycastTarget = false;
            }
            y += h + gap;
        }
        return y - gap + padding;
    }

    private static void StretchRect(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }

    private void Awake()
    {
        InitializeButtons();
    }

    private void InitializeButtons()
    {
        buttonTexts = new TextMeshProUGUI[textAnswerButtons.Length];
        for (int i = 0; i < textAnswerButtons.Length; i++)
        {
            if (textAnswerButtons[i] != null)
            {
                buttonTexts[i] = textAnswerButtons[i].GetComponentInChildren<TextMeshProUGUI>(true);
                int index = i;
                textAnswerButtons[i].onClick.AddListener(() => HandleAnswerClick(index));

                if (buttonTexts[i] == null)
                {
                    Debug.LogError($"TextMeshProUGUI não encontrado no botão {i}");
                }
            }
            else
            {
                Debug.LogError($"Botão de texto {i} não está atribuído no QuestionAnswerManager");
            }
        }

        for (int i = 0; i < imageAnswerButtons.Length; i++)
        {
            if (imageAnswerButtons[i] != null)
            {
                int index = i;
                imageAnswerButtons[i].onClick.AddListener(() => HandleAnswerClick(index));
            }
            else
            {
                Debug.LogError($"Botão de imagem {i} não está atribuído no QuestionAnswerManager");
            }
        }
    }

    private void HandleAnswerClick(int selectedIndex)
    {
        Debug.Log($"Botão {selectedIndex} clicado");
        OnAnswerSelected?.Invoke(selectedIndex);
    }

    public async Task<bool> PrepareAsync(Question question)
    {
        if (question == null || question.answers == null)
        {
            Debug.LogError("Question ou answers é null em PrepareAsync");
            return false;
        }

        CancelActiveLoad();
        DisableAllButtons();
        if (question.answers.Length != 4) return false;
        currentQuestionLevel = question.questionLevel;
        currentIsImageAnswer = question.answerType == AnswerType.Image;
        ApplyTheme(question.questionLevel, question.answerType == AnswerType.Image);

        if (question.answerType == AnswerType.Image)
            return await SetupImageAnswers(question);

        DisposeOwnedSprites();
        SetupTextAnswers(question);
        return true;
    }

    public void MarkSelectedButton(int buttonIndex, bool isCorrect)
    {
        if (answerButtonThemeManager == null)
        {
            Debug.LogWarning("AnswerButtonThemeManager não está atribuído! Não é possível marcar o botão.");
            return;
        }

        answerButtonThemeManager.MarkButtonAsAnswered(buttonIndex, isCorrect, currentQuestionLevel, currentIsImageAnswer);
    }

    public void ResetButtonBackgrounds()
    {
        if (answerButtonThemeManager == null)
        {
            Debug.LogWarning("AnswerButtonThemeManager não está atribuído! Não é possível resetar os botões.");
            return;
        }

        answerButtonThemeManager.ResetAllButtonBackgrounds(currentQuestionLevel, currentIsImageAnswer);
    }

    private void ApplyTheme(int questionLevel, bool isImageAnswer)
    {
        if (answerButtonThemeManager != null)
        {
            answerButtonThemeManager.ApplyTheme(questionLevel, isImageAnswer);
            return;
        }

        if (levelConfig == null)
        {
            Debug.LogError("QuestionLevelConfig não está atribuído no QuestionAnswerManager!");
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
            ApplyImageButtonTheme(theme);
        }
        else
        {
            ApplyTextButtonTheme(theme);
        }
    }

    private void ApplyTextButtonTheme(QuestionLevelConfig.LevelTheme theme)
    {
        Debug.Log($"Aplicando tema nos botões de texto - Level {theme.level} ({theme.levelName})");

        for (int i = 0; i < textButtonBackgrounds.Length; i++)
        {
            if (textButtonBackgrounds[i] != null)
            {
                AnswerButtonThemeManager.ApplyLegend(
                    textButtonBackgrounds[i], levelConfig.answerButtons.ForLevel(theme.level), false);
            }
        }

        for (int i = 0; i < letterTexts.Length; i++)
        {
            if (letterTexts[i] != null)
            {
                letterTexts[i].color = theme.letterTextColor;
            }
        }

        for (int i = 0; i < buttonTexts.Length; i++)
        {
            if (buttonTexts[i] != null)
            {
                buttonTexts[i].color = theme.answerTextColor;
            }
        }
    }

    private void ApplyImageButtonTheme(QuestionLevelConfig.LevelTheme theme)
    {
        Debug.Log($"Aplicando tema nos botões de imagem - Level {theme.level} ({theme.levelName})");

        for (int i = 0; i < imageButtonBackgrounds.Length; i++)
        {
            if (imageButtonBackgrounds[i] != null)
            {
                AnswerButtonThemeManager.ApplyLegend(
                    imageButtonBackgrounds[i], levelConfig.answerButtons.ForLevel(theme.level), true);
                Debug.Log($"Background do botão de imagem {i} aplicado");
            }
            else
            {
                Debug.LogWarning($"imageButtonBackgrounds[{i}] é null!");
            }
        }
    }

    private async Task<bool> SetupImageAnswers(Question question)
    {
        // Cancela qualquer carga anterior e libera as sprites próprias antes de
        // disparar as novas requisições assíncronas.
        CancelActiveLoad();
        DisposeOwnedSprites();

        _activeLoadCts = new CancellationTokenSource();
        _ownedAnswerSprites = new Sprite[imageAnswerButtons.Length];
        _ownedAnswerSpriteTextures = new bool[imageAnswerButtons.Length];

        var loads = new System.Collections.Generic.List<Task>();
        var token = _activeLoadCts.Token;
        int count = Mathf.Min(imageAnswerButtons.Length, question.answers?.Length ?? 0);

        for (int i = 0; i < count; i++)
        {
            if (imageAnswerButtons[i] == null)
            {
                Debug.LogError($"imageAnswerButtons[{i}] é null!");
                continue;
            }
            if (imageButtonContents[i] == null)
            {
                Debug.LogError($"imageButtonContents[{i}] é null!");
                continue;
            }

            string imagePath = question.answers[i];
            if (!QuestionStorageKeys.LooksLikeImagePath(imagePath))
            {
                Debug.LogWarning($"Resposta {i} não parece um path de imagem: '{imagePath}'.");
                continue;
            }

            // imagePath já é:
            //   - Preview mode: path legado do C# database (ex: "AnswerImages/AminoacidsDB/.../isoleucina")
            //   - Dev/Prod mode: storage key do Firestore (ex: "aminoacids/isoleucina")
            // LoadAnswerImageAsync distingue os dois casos via AppContext.ImageSync.
            int buttonIndex = i;  // captura para o lambda
            imageAnswerButtons[i].interactable = false;
            loads.Add(LoadAnswerImageAsync(buttonIndex, imagePath, token));
        }
        await Task.WhenAll(loads);
        return !token.IsCancellationRequested && loads.Count == 4 &&
               System.Array.TrueForAll(_ownedAnswerSprites, sprite => sprite != null);
    }

    private async Task LoadAnswerImageAsync(int buttonIndex, string imagePath, CancellationToken ct)
    {
        Texture2D texture = null;
        bool ownsTexture = false;

        try
        {
            // Preview mode: AppContext.ImageSync é null — lê direto de Resources.
            // imagePath é o path legado do C# database (ex: "AnswerImages/AminoacidsDB/.../isoleucina").
            if (AppContext.ImageSync == null)
            {
                texture = Resources.Load<Texture2D>(imagePath);
                if (texture == null)
                {
                    Debug.LogWarning($"[QuestionAnswerManager] Preview mode — imagem não encontrada em Resources: '{imagePath}'.");
                    return;
                }
            }
            else
            {
                // Dev/Prod mode: imagePath é storage key (ex: "aminoacids/isoleucina").
                texture = await AppContext.ImageSync.GetImageAsync(imagePath, ct);
                ownsTexture = true;
                if (ct.IsCancellationRequested || texture == null)
                {
                    if (texture != null) Destroy(texture);
                    return;
                }
            }

            // Pode ter caído fora do range se a UI foi reconfigurada nesse meio tempo.
            if (buttonIndex >= imageButtonContents.Length || imageButtonContents[buttonIndex] == null)
            {
                if (AppContext.ImageSync != null) Destroy(texture); // não destruir textures de Resources
                return;
            }

            var sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);

            // Limpa a sprite anterior (se a tivermos criado nós mesmos)
            if (_ownedAnswerSprites != null &&
                buttonIndex < _ownedAnswerSprites.Length &&
                _ownedAnswerSprites[buttonIndex] != null)
            {
                bool destroyTexture = _ownedAnswerSpriteTextures != null &&
                                      buttonIndex < _ownedAnswerSpriteTextures.Length &&
                                      _ownedAnswerSpriteTextures[buttonIndex];
                DestroySpriteAndTexture(_ownedAnswerSprites[buttonIndex], destroyTexture);
            }

            imageButtonContents[buttonIndex].sprite = sprite;
            if (_ownedAnswerSprites != null && buttonIndex < _ownedAnswerSprites.Length)
            {
                _ownedAnswerSprites[buttonIndex] = sprite;
                if (_ownedAnswerSpriteTextures != null && buttonIndex < _ownedAnswerSpriteTextures.Length)
                    _ownedAnswerSpriteTextures[buttonIndex] = ownsTexture;
            }

            Debug.Log($"Imagem carregada para o botão {buttonIndex}: {imagePath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Erro ao carregar imagem da resposta '{imagePath}': {e.Message}");
        }
    }

    private void CancelActiveLoad()
    {
        if (_activeLoadCts == null) return;
        try { _activeLoadCts.Cancel(); } catch { /* noop */ }
        _activeLoadCts.Dispose();
        _activeLoadCts = null;
    }

    private void DisposeOwnedSprites()
    {
        if (_ownedAnswerSprites == null) return;
        for (int i = 0; i < _ownedAnswerSprites.Length; i++)
        {
            if (_ownedAnswerSprites[i] != null)
            {
                bool destroyTexture = _ownedAnswerSpriteTextures != null &&
                                      i < _ownedAnswerSpriteTextures.Length &&
                                      _ownedAnswerSpriteTextures[i];
                DestroySpriteAndTexture(_ownedAnswerSprites[i], destroyTexture);
            }
            _ownedAnswerSprites[i] = null;
            if (_ownedAnswerSpriteTextures != null && i < _ownedAnswerSpriteTextures.Length)
                _ownedAnswerSpriteTextures[i] = false;
        }
        _ownedAnswerSprites = null;
        _ownedAnswerSpriteTextures = null;
    }

    private void DestroySpriteAndTexture(Sprite sprite, bool destroyTexture)
    {
        if (sprite == null) return;
        var tex = sprite.texture;
        Destroy(sprite);
        if (destroyTexture && tex != null) Destroy(tex);
    }

    private void OnDestroy()
    {
        CancelActiveLoad();
        DisposeOwnedSprites();
    }

    private void SetupTextAnswers(Question question)
    {
        for (int i = 0; i < textAnswerButtons.Length && i < question.answers.Length; i++)
        {
            if (textAnswerButtons[i] != null && buttonTexts[i] != null)
            {
                buttonTexts[i].text = ChemicalFormatter.Format(question.answers[i]);

                Debug.Log($"Botão {i} configurado com texto: {question.answers[i]}");
            }
        }
    }

    public void DisableAllButtons()
    {
        foreach (var button in textAnswerButtons)
        {
            if (button != null)
            {
                button.interactable = false;
            }
        }

        foreach (var button in imageAnswerButtons)
        {
            if (button != null)
            {
                button.interactable = false;
            }
        }
    }

    public void EnableAllButtons()
    {
        foreach (var button in textAnswerButtons)
        {
            if (button != null)
            {
                button.interactable = true;
            }
        }

        foreach (var button in imageAnswerButtons)
        {
            if (button != null)
            {
                button.interactable = true;
            }
        }
    }

    private void OnValidate()
    {
        if (letterTexts != null && letterTexts.Length == 4)
        {
            string[] letters = { "A", "B", "C", "D" };
            for (int i = 0; i < letterTexts.Length; i++)
            {
                if (letterTexts[i] != null && string.IsNullOrEmpty(letterTexts[i].text))
                {
                    letterTexts[i].text = letters[i];
                }
            }
        }
    }
}
