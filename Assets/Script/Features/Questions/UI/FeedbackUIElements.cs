using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Sistema de feedback REFATORADO para usar imagens estáticas
/// Mantém compatibilidade com código existente
/// </summary>
public class FeedbackUIElements : MonoBehaviour
{
    [Header("Feedback Simples (Respostas) - NOVO SISTEMA COM SPRITES")]
    [SerializeField] private Image feedbackPanel;
    
    [Header("Sprites de Feedback")]
    [SerializeField] private Sprite feedbackCorrect5Points;
    [Tooltip("Imagem: 'Resposta correta! +5 pontos'")]
    
    [SerializeField] private Sprite feedbackCorrect10PointsBonus;
    [Tooltip("Imagem: 'Resposta correta! +10 pontos (Bônus ativo!)'")]
    
    [SerializeField] private Sprite feedbackWrong;
    [Tooltip("Imagem: 'Resposta errada! -2 pontos'")]
    
    [SerializeField] private Sprite feedbackTimeout;
    [Tooltip("Imagem: 'Tempo Esgotado! -1 ponto'")]

    [Header("Feedback de Questões Completas")]
    [SerializeField] private TextMeshProUGUI questionsCompletedFeedbackText;

    [Header("Configurações")]
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private bool useAnimation = true;

    // OBSOLETO: Mantido por compatibilidade, mas não usado mais
    [Header("OBSOLETO - Será removido")]
    [SerializeField] private TextMeshProUGUI feedbackText;

    // Propriedades públicas (mantém compatibilidade)
    public Image FeedbackPanel => feedbackPanel;
    public TextMeshProUGUI QuestionsCompletedFeedbackText => questionsCompletedFeedbackText;
    public float FadeDuration => fadeDuration;

    private Coroutine currentFeedbackCoroutine;

    // O painel pertence à AnswerScene, carregada de forma aditiva.
    public void BindPanel(Image panel)
    {
        if (!panel) return;
        feedbackPanel = panel;
        feedbackPanel.raycastTarget = false;
        feedbackPanel.gameObject.SetActive(false);
        ValidateComponents();
    }

    public float AnchorAbove(CanvasGroup bar)
    {
        const float gap = 24f;
        var rect = feedbackPanel.rectTransform;
        rect.SetParent(bar.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
        rect.pivot = new Vector2(.5f, 0);
        rect.anchoredPosition = Vector2.up * gap;
        feedbackPanel.raycastTarget = false;
        return rect.rect.height + 2 * gap;
    }

    private void Awake()
    {
        ValidateComponents();

        // Esconde feedback simples no início
        if (feedbackPanel != null)
        {
            feedbackPanel.gameObject.SetActive(false);
        }

        // Esconde o texto antigo (obsoleto)
        if (feedbackText != null)
        {
            feedbackText.gameObject.SetActive(false);
        }
    }

    // ========================================
    // NOVOS MÉTODOS - SISTEMA COM SPRITES
    // ========================================

    /// <summary>
    /// Mostra feedback de resposta correta
    /// </summary>
    /// <param name="bonusActive">Se true, mostra imagem de +10 pontos (bônus). Se false, mostra +5 pontos</param>
    public void ShowCorrectAnswer(bool bonusActive)
    {
        Sprite sprite = bonusActive ? feedbackCorrect10PointsBonus : feedbackCorrect5Points;
        ShowFeedbackSprite(sprite);
    }

    /// <summary>
    /// Mostra feedback de resposta errada
    /// </summary>
    public void ShowWrongAnswer()
    {
        ShowFeedbackSprite(feedbackWrong);
    }

    /// <summary>
    /// Mostra feedback de tempo esgotado
    /// </summary>
    public void ShowTimeout()
    {
        ShowFeedbackSprite(feedbackTimeout);
    }

    /// <summary>
    /// Método interno para exibir um sprite de feedback
    /// </summary>
    private void ShowFeedbackSprite(Sprite sprite)
    {
        if (sprite == null)
        {
            Debug.LogError("[FeedbackUIElements] Sprite de feedback não atribuído!");
            return;
        }

        if (feedbackPanel == null)
        {
            Debug.LogError("[FeedbackUIElements] FeedbackPanel não atribuído!");
            return;
        }

        // Para a coroutine anterior se existir
        if (currentFeedbackCoroutine != null)
        {
            StopCoroutine(currentFeedbackCoroutine);
        }

        // Define o sprite
        feedbackPanel.sprite = sprite;
        feedbackPanel.color = Color.white; // Remove qualquer tint de cor

        // Mostra o feedback
        feedbackPanel.gameObject.SetActive(true);

        // Inicia a animação se estiver habilitada
        if (useAnimation)
        {
            currentFeedbackCoroutine = StartCoroutine(AnimateFeedbackSprite());
        }
    }

    /// <summary>
    /// Animação de fade para o feedback com sprite
    /// </summary>
    private IEnumerator AnimateFeedbackSprite()
    {
        // Fade in
        Color color = feedbackPanel.color;
        color.a = 0f;
        feedbackPanel.color = color;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            color.a = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
            feedbackPanel.color = color;
            yield return null;
        }

        color.a = 1f;
        feedbackPanel.color = color;

        currentFeedbackCoroutine = null;
    }

    // ========================================
    // MÉTODOS ANTIGOS - MANTIDOS POR COMPATIBILIDADE
    // ========================================

    /// <summary>
    /// [OBSOLETO] Mostra feedback simples com texto
    /// NOTA: Este método ainda funciona mas não é mais usado com o novo sistema de sprites
    /// Mantido apenas para compatibilidade com código antigo
    /// </summary>
    [System.Obsolete("Use ShowCorrectAnswer(), ShowWrongAnswer() ou ShowTimeout() em vez disso")]
    public void ShowSimpleFeedback(string message, bool isCorrect)
    {
        Debug.LogWarning("[FeedbackUIElements] ShowSimpleFeedback está obsoleto. Use ShowCorrectAnswer/ShowWrongAnswer/ShowTimeout");
        
        // Fallback: Se ainda for chamado, mostra o sprite apropriado
        if (isCorrect)
        {
            ShowCorrectAnswer(bonusActive: false);
        }
        else
        {
            ShowWrongAnswer();
        }
    }

    /// <summary>
    /// Esconde feedback simples
    /// </summary>
    public void HideSimpleFeedback()
    {
        if (currentFeedbackCoroutine != null)
        {
            StopCoroutine(currentFeedbackCoroutine);
            currentFeedbackCoroutine = null;
        }

        if (feedbackPanel != null)
        {
            feedbackPanel.gameObject.SetActive(false);
        }
    }

    // ========================================
    // VALIDAÇÃO
    // ========================================

    public void ValidateComponents()
    {
        bool hasErrors = false;

        // Sprites de feedback
        if (feedbackCorrect5Points == null)
        {
            Debug.LogError("[FeedbackUIElements] Sprite 'feedbackCorrect5Points' não atribuído!");
            hasErrors = true;
        }

        if (feedbackCorrect10PointsBonus == null)
        {
            Debug.LogError("[FeedbackUIElements] Sprite 'feedbackCorrect10PointsBonus' não atribuído!");
            hasErrors = true;
        }

        if (feedbackWrong == null)
        {
            Debug.LogError("[FeedbackUIElements] Sprite 'feedbackWrong' não atribuído!");
            hasErrors = true;
        }

        if (feedbackTimeout == null)
        {
            Debug.LogError("[FeedbackUIElements] Sprite 'feedbackTimeout' não atribuído!");
            hasErrors = true;
        }

        // Componentes opcionais
        if (questionsCompletedFeedbackText == null)
            Debug.LogWarning("[FeedbackUIElements] QuestionsCompletedFeedbackText não atribuído");

        if (hasErrors)
        {
            Debug.LogError("[FeedbackUIElements] Configure os sprites de feedback no Inspector!");
        }
    }

    // ========================================
    // UTILITÁRIOS
    // ========================================

    private Color HexToColor(string hex)
    {
        Color color = Color.white;
        ColorUtility.TryParseHtmlString(hex, out color);
        return color;
    }

    /// <summary>
    /// Configura o tempo de entrada
    /// </summary>
    public void SetFadeDuration(float duration)
    {
        fadeDuration = duration;
    }

    /// <summary>
    /// Ativa ou desativa as animações
    /// </summary>
    public void SetAnimationEnabled(bool enabled)
    {
        useAnimation = enabled;
    }
}
