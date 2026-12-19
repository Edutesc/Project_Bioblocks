using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using QuestionSystem;

public class QuestionUIManager : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField] private TextMeshProUGUI questionText;
    [SerializeField] private Image questionImage;

    [Header("Theme Management")]
    [SerializeField] private QuestionBackgroundThemeManager questionBackgroundThemeManager;

    private string preloadedPath;
    private Sprite preloadedQuestionImage;
    private bool isPreloading = false;

    private CancellationTokenSource _activeLoadCts;
    private QuestionScrollView questionScrollView;
    private bool showingImageQuestion;

    private void Start()
    {
        ValidateComponents();
    }

    private void ValidateComponents()
    {
        if (questionText == null) Debug.LogError("QuestionText não atribuído");
        if (questionImage == null) Debug.LogError("QuestionImage não atribuído");
        if (questionBackgroundThemeManager == null) Debug.LogWarning("QuestionBackgroundThemeManager não atribuído");
    }

    public void ConfigureReading(QuestionHintButtonManager hint, CanvasGroup bar, UnityEngine.Events.UnityAction reveal)
    {
        questionScrollView = QuestionScrollView.Create(questionText, questionImage);
        questionScrollView.Configure((RectTransform)hint.transform, (RectTransform)bar.transform, reveal);
        hint.CenterInSlot();
        SetControls(false, false);
    }

    public void SetControls(bool reading, bool review) =>
        questionScrollView.SetControls(reading, review, showingImageQuestion);

    private void LateUpdate() => questionScrollView?.CheckSize(showingImageQuestion);

    public void ShowRetry() => questionScrollView.SetLabel("Falha nas imagens. Tentar de novo");

    public void ShowQuestion(Question question)
    {
        // A estrutura é criada uma vez e reaproveitada em toda a sessão.
        questionScrollView ??= QuestionScrollView.Create(questionText, questionImage);
        CancelActiveLoad();
        questionScrollView?.SetLabel("Ver alternativas");
        showingImageQuestion = question.questionType == QuestionType.Image;
        ApplyTheme(question);

        if (showingImageQuestion)
        {
            ShowImageQuestion(question);
        }
        else
        {
            ShowTextQuestion(question);
        }

        questionScrollView?.Refresh(showingImageQuestion, resetPosition: true);
    }

    private void ApplyTheme(Question question)
    {
        {
        }

        if (questionBackgroundThemeManager != null)
        {
            questionBackgroundThemeManager.ApplyTheme(question.questionLevel, question.questionType == QuestionType.Image);
        }
    }

    private void ShowImageQuestion(Question question)
    {
        questionText.text = ChemicalFormatter.Format(question.questionText);

        if (preloadedQuestionImage != null && preloadedPath == question.questionImagePath)
        {
            AssignSprite(preloadedQuestionImage);
            preloadedQuestionImage = null;
            return;
        }

        if (string.IsNullOrEmpty(question.questionImagePath))
        {
            questionImage.gameObject.SetActive(false);
            return;
        }

        questionImage.gameObject.SetActive(false);
        _ = LoadQuestionImageAsync(question);
    }

    private void ShowTextQuestion(Question question)
    {
        Debug.Log("ChemicalFormatter.Format(question.questionText)");
        Debug.Log(ChemicalFormatter.Format(question.questionText));
        questionText.text = ChemicalFormatter.Format(question.questionText);
        questionImage.gameObject.SetActive(false);
    }

    private async Task LoadQuestionImageAsync(Question question)
    {
        CancelActiveLoad();
        _activeLoadCts = new CancellationTokenSource();
        var ct = _activeLoadCts.Token;

        string imagePath = question.questionImagePath;

        if (AppContext.ImageSync == null)
        {
            Texture2D resourceTexture = Resources.Load<Texture2D>(imagePath);
            if (resourceTexture == null)
            {
                Debug.LogWarning($"[QuestionUIManager] Preview mode — imagem não encontrada em Resources: '{imagePath}'.");
                return;
            }
            var resourceSprite = Sprite.Create(
                resourceTexture,
                new Rect(0, 0, resourceTexture.width, resourceTexture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            AssignSprite(resourceSprite);
            return;
        }

        try
        {
            Texture2D texture = await AppContext.ImageSync.GetImageAsync(imagePath, ct);
            if (ct.IsCancellationRequested || texture == null)
            {
                if (texture != null) Destroy(texture);
                return;
            }

            var sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);

            AssignSprite(sprite);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[QuestionUIManager] Erro ao carregar imagem da questão '{imagePath}': {e.Message}");
        }
    }

    public async Task PreloadQuestionImage(Question questionToPreload)
    {
        if (questionToPreload.questionType != QuestionType.Image || string.IsNullOrEmpty(questionToPreload.questionImagePath))
        {
            preloadedQuestionImage = null;
            return;
        }

        if (isPreloading) return;
        ClearPreloadedResources();
        preloadedPath = questionToPreload.questionImagePath;
        isPreloading = true;

        string imagePath = questionToPreload.questionImagePath;

        try
        {
            // Preview mode: lê de Resources usando o path legado do C# database.
            if (AppContext.ImageSync == null)
            {
                Texture2D resourceTexture = Resources.Load<Texture2D>(imagePath);
                if (resourceTexture == null)
                {
                    Debug.LogWarning($"[QuestionUIManager] Preload preview mode — imagem não encontrada em Resources: '{imagePath}'.");
                    preloadedQuestionImage = null;
                    return;
                }
                preloadedQuestionImage = Sprite.Create(
                    resourceTexture,
                    new Rect(0, 0, resourceTexture.width, resourceTexture.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
                return;
            }

            // Dev/Prod mode: imagePath é storage key, já armazenada assim no Firestore.
            Texture2D texture = await AppContext.ImageSync.GetImageAsync(imagePath);
            if (texture == null)
            {
                Debug.LogWarning($"[QuestionUIManager] Preload: imagem '{imagePath}' não disponível.");
                preloadedQuestionImage = null;
                return;
            }

            preloadedQuestionImage = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[QuestionUIManager] Erro no preload: {e.Message}");
            preloadedQuestionImage = null;
        }
        finally
        {
            isPreloading = false;
        }
    }

    public void ClearPreloadedResources()
    {
        if (preloadedQuestionImage != null)
        {
            DestroySpriteAndTexture(preloadedQuestionImage);
            preloadedQuestionImage = null;
        }
    }

    // ── Atribuição/limpeza segura de sprites próprios ──────────────────────────

    private void AssignSprite(Sprite sprite)
    {
        if (questionImage == null) return;

        var previous = questionImage.sprite;
        questionImage.sprite = sprite;
        questionImage.gameObject.SetActive(true);
        questionScrollView?.Refresh(showingImageQuestion, resetPosition: false);

        if (previous != null && previous != sprite)
            DestroySpriteAndTexture(previous);
    }

    private void DestroySpriteAndTexture(Sprite sprite)
    {
        if (sprite == null) return;
        var tex = sprite.texture;
        Destroy(sprite);
        if (tex != null) Destroy(tex);
    }

    private void CancelActiveLoad()
    {
        if (_activeLoadCts == null) return;
        try { _activeLoadCts.Cancel(); } catch { /* noop */ }
        _activeLoadCts.Dispose();
        _activeLoadCts = null;
    }

    private void OnDestroy()
    {
        CancelActiveLoad();
        ClearPreloadedResources();

        if (questionImage != null && questionImage.sprite != null)
            DestroySpriteAndTexture(questionImage.sprite);
    }
}
