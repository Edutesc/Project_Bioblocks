using System;
using System.Collections.Generic;
using BioBlocks.Content;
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
    [SerializeField] private ContentRenderer structuredReaderPrefab;

    private ContentRenderer structuredReader;
    private readonly List<(Sprite sprite, Texture2D ownedTexture)> structuredImages = new();


    private string preloadedPath;
    private Sprite preloadedQuestionImage;
    private bool isPreloading = false;

    private CancellationTokenSource _activeLoadCts;
    private QuestionScrollView questionScrollView;
    public RectTransform ReadingArea => questionScrollView.Viewport;
    private bool showingImageQuestion;

    private void Start()
    {
        ValidateComponents();
    }

    private void ValidateComponents()
    {
        if (questionText == null) Debug.LogError("QuestionText não atribuído");
        if (questionImage == null) Debug.LogError("QuestionImage não atribuído");
    }

    public void ConfigureReading(QuestionHintButtonManager hint, CanvasGroup bar, UnityEngine.Events.UnityAction reveal)
    {
        questionScrollView = QuestionScrollView.Create(questionText, questionImage);
        questionScrollView.Configure((RectTransform)hint.transform, (RectTransform)bar.transform, reveal);
        hint.CenterInSlot();
        SetControls(false, false);
    }

    public void LockReading() => questionScrollView.SetLocked(true);
    public void UnlockReading() => questionScrollView.SetLocked(false);
    public void SetTimedLayout() => questionScrollView.ReserveBottom(0);
    public void SetSheetTop(RectTransform sheet) => questionScrollView?.SetSheetTop(sheet);

    public void SetControls(bool reading, bool review, float feedbackHeight = 0) =>
        questionScrollView.SetControls(reading, review, showingImageQuestion, feedbackHeight);

    public void RefreshControls() => questionScrollView.Refresh(showingImageQuestion, false);

    public void SetAnswerSheetTipVisible(bool visible)
    {
        questionScrollView.SetAnswerSheetTipVisible(visible);
        RefreshControls();
    }

    private void LateUpdate() => questionScrollView?.CheckSize(showingImageQuestion);

    public void ShowRetry() => questionScrollView.SetLabel("Falha nas imagens. Tentar de novo");

    public bool UsesStructuredContent(Question question) =>
        structuredReaderPrefab && structuredReaderPrefab.IsConfigured &&
        question != null && ContentDocumentValidator.TryValidate(question.questionContent, out _);

    public bool UsesLegacyImage(Question question) =>
        !UsesStructuredContent(question) && question.questionType == QuestionType.Image;

    public void ShowQuestion(Question question)
    {
        // A estrutura é criada uma vez e reaproveitada em toda a sessão.
        questionScrollView ??= QuestionScrollView.Create(questionText, questionImage);
        CancelActiveLoad();
        ClearStructuredContent();
        questionScrollView?.SetLabel("Ver alternativas");
        showingImageQuestion = UsesLegacyImage(question);

        if (UsesStructuredContent(question) && QuestionContentAdapter.TryCreate(question, out var document, out _))
        {
            structuredReader = questionScrollView.CreateStructuredReader(structuredReaderPrefab);
            questionScrollView.SetStructuredVisible(true);
            if (structuredReader.TryRender(document, null, out var error, loadingImages: true))
            {
                questionImage.gameObject.SetActive(false);
                questionScrollView.Refresh(false, resetPosition: true);
                _activeLoadCts = new CancellationTokenSource();
                _ = LoadStructuredImagesAsync(document, _activeLoadCts.Token);
                return;
            }
            Debug.LogWarning($"[QuestionUIManager] {error}. Usando enunciado legado.");
            ClearStructuredContent();
            showingImageQuestion = question.questionType == QuestionType.Image;
        }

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

    private async Task LoadStructuredImagesAsync(ContentDocument document, CancellationToken ct)
    {
        foreach (var block in document.blocks)
        {
            if (block.type != ContentBlockType.Image) continue;
            if (ct.IsCancellationRequested || !this) return;

            Sprite sprite = null;
            Texture2D ownedTexture = null;
            bool ownsSprite = false;
            try
            {
                if (AppContext.ImageSync == null)
                {
                    sprite = Resources.Load<Sprite>(block.imagePath);
                    if (!sprite)
                    {
                        var resource = Resources.Load<Texture2D>(block.imagePath);
                        if (resource)
                        {
                            sprite = CreateSprite(resource);
                            ownsSprite = true;
                        }
                    }
                }
                else
                {
                    ownedTexture = await AppContext.ImageSync.GetImageAsync(block.imagePath, ct);
                    if (ct.IsCancellationRequested || !this)
                    {
                        if (ownedTexture) Destroy(ownedTexture);
                        return;
                    }
                    if (ownedTexture)
                    {
                        sprite = CreateSprite(ownedTexture);
                        ownsSprite = true;
                    }
                }
            }
            catch (Exception e)
            {
                if (!ct.IsCancellationRequested)
                    Debug.LogWarning($"[QuestionUIManager] Imagem de conteúdo '{block.imagePath}': {e.Message}");
            }

            if (ct.IsCancellationRequested || !this || !structuredReader ||
                !structuredReader.SetImage(block.blockId, sprite))
            {
                if (ownsSprite && sprite) Destroy(sprite);
                if (ownedTexture) Destroy(ownedTexture);
                return;
            }
            if (ownsSprite || ownedTexture)
                structuredImages.Add((ownsSprite ? sprite : null, ownedTexture));

            questionScrollView.Refresh(false, resetPosition: false);
        }
    }

    private static Sprite CreateSprite(Texture2D texture) => Sprite.Create(texture,
        new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);

    private void ClearStructuredContent()
    {
        if (structuredReader) structuredReader.Clear();
        questionScrollView?.SetStructuredVisible(false);
        ReleaseStructuredImages();
    }

    private void ReleaseStructuredImages()
    {
        foreach (var (sprite, texture) in structuredImages)
        {
            if (sprite) Destroy(sprite);
            if (texture) Destroy(texture);
        }
        structuredImages.Clear();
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
        if (!UsesLegacyImage(questionToPreload) || string.IsNullOrEmpty(questionToPreload.questionImagePath))
        {
            ClearPreloadedResources();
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
        ReleaseStructuredImages();
        ClearPreloadedResources();

        if (questionImage != null && questionImage.sprite != null)
            DestroySpriteAndTexture(questionImage.sprite);
    }
}
