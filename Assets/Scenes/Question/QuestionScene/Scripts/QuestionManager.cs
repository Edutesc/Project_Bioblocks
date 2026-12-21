using UnityEngine;
using System;
using System.Threading.Tasks;
using QuestionSystem;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Collections;
using System.Linq;

public class QuestionManager : MonoBehaviour
{
    [Header("UI Managers")]
    [SerializeField] private QuestionBottomUIManager questionBottomBarManager;
    [SerializeField] private QuestionUIManager questionUIManager;
    [SerializeField] private QuestionCanvasGroupManager questionCanvasGroupManager;
    [SerializeField] private FeedbackUIElements feedbackElements;
    [SerializeField] private QuestionTransitionManager transitionManager;
    [SerializeField] private QuestionHintButtonManager hintButtonManager;

    [Header("Game Logic Managers")]
    [SerializeField] private QuestionTimerManager timerManager;
    [SerializeField] private QuestionLoadManager loadManager;
    private QuestionAnswerManager answerManager;
    private AnswerSceneController answers;
    public enum QuestionState { Loading, Reading, OpeningAnswers, Answering, ProcessingResult, Answered, Transitioning }
    public QuestionState State { get; private set; }
    private Task<bool> preparation;
    [SerializeField] private QuestionScoreManager scoreManager;

    private QuestionSession currentSession;
    private Question nextQuestionToShow;
    private List<Question> allDatabaseQuestions;
    private INavigationService _navigation;
    private ISceneDataService _sceneData;

    // -------------------------------------------------------
    // Ciclo de vida
    // -------------------------------------------------------
    private void Start()
    {
        _navigation = AppContext.Navigation;
        _sceneData  = AppContext.SceneData;

        if (!ValidateManagers())
        {
            Debug.LogError("Falha na validação dos managers necessários.");
            return;
        }

        InitializeAndStartSession();
    }

    private async void InitializeAndStartSession()
    {
        await InitializeSession();
        if (!this) return;

        if (currentSession != null)
        {
            answers = await AnswerSceneController.Load();
            if (!this) return;
            answerManager = answers.Answers;
            questionUIManager.ConfigureReading(hintButtonManager, questionCanvasGroupManager.BottomBar, Reveal);
            SetupEventHandlers();
            StartQuestion();
        }
        else
        {
            Debug.LogError("QuestionManager: currentSession é null após InitializeSession");
        }
    }

    private void OnDestroy()
    {
        if (timerManager != null)
            timerManager.OnTimerComplete -= HandleTimeUp;

        if (answerManager != null)
            answerManager.OnAnswerSelected -= CheckAnswer;
        if (answers && answers.Modal)
            answers.Modal.Dismissed -= OnAnswersDismissed;

        if (transitionManager != null)
        {
            transitionManager.OnBeforeTransitionStart -= PrepareNextQuestion;
            transitionManager.OnTransitionMidpoint    -= ApplyPreparedQuestion;
        }
    }

    // -------------------------------------------------------
    // Validação
    // -------------------------------------------------------
    private bool ValidateManagers()
    {
        if (questionBottomBarManager == null)
            Debug.LogError("QuestionManager: questionBottomBarManager é null");
        if (questionUIManager == null)
            Debug.LogError("QuestionManager: questionUIManager é null");
        if (questionCanvasGroupManager == null)
            Debug.LogError("QuestionManager: questionCanvasGroupManager é null");
        if (timerManager == null)
            Debug.LogError("QuestionManager: timerManager é null");
        if (loadManager == null)
            Debug.LogError("QuestionManager: loadManager é null");
        if (scoreManager == null)
            Debug.LogError("QuestionManager: scoreManager é null");
        if (feedbackElements == null)
            Debug.LogError("QuestionManager: feedbackElements é null");
        if (transitionManager == null)
            Debug.LogError("QuestionManager: transitionManager é null");
        if (hintButtonManager == null)
            Debug.LogWarning("QuestionManager: hintButtonManager não atribuído");
        return questionBottomBarManager != null &&
               questionUIManager        != null &&
               questionCanvasGroupManager != null &&
               timerManager             != null &&
               loadManager              != null &&
               hintButtonManager        != null &&
               scoreManager             != null &&
               feedbackElements         != null &&
               transitionManager        != null;
    }

    // -------------------------------------------------------
    // Inicialização da sessão
    // -------------------------------------------------------
    private async Task InitializeSession()
    {
        try
        {
            QuestionSet currentSet      = QuestionSetManager.GetCurrentQuestionSet();
            string currentDatabaseName  = TopicToDatabankName(currentSet);
            loadManager.databankName    = currentDatabaseName;

            // Lê as questões via IQuestionSource — HardcodedQuestionSource em preview mode,
            // FirestoreQuestionSource (LiteDB) em Prod/Dev.
            allDatabaseQuestions = AppContext.QuestionSource?
                                       .GetQuestionsForDatabankName(currentDatabaseName)
                                   ?? new List<Question>();

            if (allDatabaseQuestions.Count == 0)
            {
                Debug.LogError($"[QuestionManager] Nenhuma questão no LiteDB para: {currentDatabaseName}");
                _sceneData.SetData(new Dictionary<string, object>
                    { { "databankName", currentDatabaseName } });
                SceneManager.LoadScene("ResetDatabaseView");
                return;
            }

            Debug.Log($"[QuestionManager] Banco: {currentDatabaseName} | " +
                      $"Questões: {allDatabaseQuestions.Count}");

            List<string> answeredQuestions = await AppContext.AnsweredQuestions?
                .FetchUserAnsweredQuestionsInTargetDatabase(currentDatabaseName);

            int answeredCount  = answeredQuestions?.Count ?? 0;
            int totalQuestions = QuestionBankStatistics.GetTotalQuestions(currentDatabaseName);

            if (totalQuestions <= 0)
            {
                totalQuestions = allDatabaseQuestions.Count;
                QuestionBankStatistics.SetTotalQuestions(currentDatabaseName, totalQuestions);
            }

            bool allQuestionsAnswered =
                QuestionBankStatistics.AreAllQuestionsAnswered(currentDatabaseName, answeredCount);

            if (allQuestionsAnswered)
            {
                _sceneData.SetData(new Dictionary<string, object>
                    { { "databankName", currentDatabaseName } });
                SceneManager.LoadScene("ResetDatabaseView");
                return;
            }

            var questions = await loadManager.LoadQuestionsForSet(currentSet);
            if (questions == null || questions.Count == 0)
            {
                Debug.LogError("[QuestionManager] Nenhuma questão disponível após LoadQuestionsForSet");
                _sceneData.SetData(new Dictionary<string, object>
                    { { "databankName", currentDatabaseName } });
                SceneManager.LoadScene("ResetDatabaseView");
                return;
            }

            currentSession = new QuestionSession(questions);
        }
        catch (Exception e)
        {
            Debug.LogError($"[QuestionManager] Erro em InitializeSession: {e.Message}\n{e.StackTrace}");
            string currentDatabaseName = loadManager.DatabankName;
            _sceneData.SetData(new Dictionary<string, object>
                { { "databankName", currentDatabaseName } });
            SceneManager.LoadScene("ResetDatabaseView");
        }
    }

    // Converte QuestionSet → databankName para manter compatibilidade com AnsweredQuestions
    private static string TopicToDatabankName(QuestionSet set) => set switch
    {
        QuestionSet.acidsBase      => "AcidBaseBufferQuestionDatabase",
        QuestionSet.aminoacids     => "AminoacidQuestionDatabase",
        QuestionSet.biochem        => "BiochemistryIntroductionQuestionDatabase",
        QuestionSet.carbohydrates  => "CarbohydratesQuestionDatabase",
        QuestionSet.enzymes        => "EnzymeQuestionDatabase",
        QuestionSet.lipids         => "LipidsQuestionDatabase",
        QuestionSet.membranes      => "MembranesQuestionDatabase",
        QuestionSet.nucleicAcids   => "NucleicAcidsQuestionDatabase",
        QuestionSet.proteins       => "ProteinQuestionDatabase",
        QuestionSet.water          => "WaterQuestionDatabase",
        _                          => set.ToString()
    };

    // -------------------------------------------------------
    // Event handlers
    // -------------------------------------------------------

    private void SetupEventHandlers()
    {
        answers.Modal.Dismissed += OnAnswersDismissed;
        timerManager.OnTimerComplete             += HandleTimeUp;
        answerManager.OnAnswerSelected           += CheckAnswer;
        transitionManager.OnBeforeTransitionStart += PrepareNextQuestion;
        transitionManager.OnTransitionMidpoint   += ApplyPreparedQuestion;
    }

    // -------------------------------------------------------
    // Resposta
    // -------------------------------------------------------
    private async void Reveal()
    {
        if (answers.Modal.IsOpen || questionCanvasGroupManager.BonusModalOpen) return;
        bool firstOpen = State == QuestionState.Reading;
        if (!firstOpen && State != QuestionState.Answering && State != QuestionState.Answered) return;

        if (firstOpen) State = QuestionState.OpeningAnswers;
        questionUIManager.LockReading();
        questionBottomBarManager.DisableNavigationButtons();
        answers.Modal.Block(questionUIManager.ReadingArea, (RectTransform)questionCanvasGroupManager.BottomBar.transform);
        var question = currentSession.GetCurrentQuestion();
        try
        {
            if (firstOpen)
            {
                if (!await preparation)
                {
                    if (!this) return;
                    answers.Modal.Release();
                    BeginReading();
                    questionUIManager.ShowRetry();
                    preparation = answers.Prepare(question);
                    return;
                }
                if (!this) return;
                questionUIManager.SetTimedLayout();
                timerManager.PrepareDisplay(question);
                questionCanvasGroupManager.SetBottomVisible(true);
            }

            await answers.Modal.Slide(true);
            if (!this) return;
            if (firstOpen)
            {
                State = QuestionState.Answering;
                timerManager.StartTimerForQuestion(question);
            }
            // O tempo pode se esgotar durante a reabertura.
            if (State == QuestionState.Answering) answerManager.EnableAllButtons();
        }
        catch (OperationCanceledException) when (!this) { }
    }

    private void OnAnswersDismissed()
    {
        answerManager.DisableAllButtons();
        questionUIManager.UnlockReading();
        if (State == QuestionState.Answered) questionBottomBarManager.EnableNavigationButtons();
    }

    private void CheckAnswer(int index)
    {
        if (answers.Modal.CanSelect) Resolve(index);
    }

    private void HandleTimeUp() => Resolve(null);

    private async void Resolve(int? selection)
    {
        if (State != QuestionState.Answering) return;
        State = QuestionState.ProcessingResult;
        timerManager.StopTimer();
        answerManager.DisableAllButtons();
        var question = currentSession.GetCurrentQuestion();
        bool correct = selection == question.correctIndex;
        bool bonus = correct && scoreManager.HasBonusActive();
        if (selection.HasValue)
            answerManager.MarkSelectedButton(selection.Value, correct);
        answers.Modal.SetTimeout(!selection.HasValue);

        if (selection.HasValue)
            FindFirstObjectByType<QuestionBonusManager>()?.RecordSelection(correct);
        try
        {
            await scoreManager.UpdateScore(correct ? 5 : selection.HasValue ? -2 : -1, correct, question);
        }
        catch (Exception error) { Debug.LogException(error); }
        if (!this) return;
        State = QuestionState.Answered;
        float feedbackHeight = feedbackElements.AnchorAbove(questionCanvasGroupManager.BottomBar);
        if (!selection.HasValue) feedbackElements.ShowTimeout();
        else if (correct) feedbackElements.ShowCorrectAnswer(bonus);
        else feedbackElements.ShowWrongAnswer();
        questionUIManager.SetControls(true, true, feedbackHeight);
        hintButtonManager.ShowForQuestion(question);
        questionUIManager.RefreshControls();
        if (answers.Modal.IsOpen) questionUIManager.LockReading();
        SetupNavigationButtons();
        if (!answers.Modal.IsOpen) questionBottomBarManager.EnableNavigationButtons();
    }

    private void ShowAnswerFeedback(string message, bool isCorrect, bool isCompleted = false)
    {
        if (isCompleted)
        {
            feedbackElements.QuestionsCompletedFeedbackText.text = message;
            questionCanvasGroupManager.ShowCompletionFeedback();
            questionBottomBarManager.SetupNavigationButtons(
                () => _navigation.NavigateTo("PathwayScene"), null);
        }
    }

    // -------------------------------------------------------
    // Navegação entre questões
    // -------------------------------------------------------
    private async void PrepareNextQuestion()
    {
        if (!currentSession.IsLastQuestion())
        {
            currentSession.NextQuestion();
            nextQuestionToShow = currentSession.GetCurrentQuestion();
            await PreloadQuestionResources(nextQuestionToShow);
        }
        else
        {
            var envCfg = EnvironmentConfig.Load();
            if (envCfg != null && envCfg.QuestionPreviewMode)
            {
                // Preview Mode: reinicia do início em looping infinito.
                currentSession.Reset();
                nextQuestionToShow = currentSession.GetCurrentQuestion();
                await PreloadQuestionResources(nextQuestionToShow);
                Debug.Log("[QuestionManager] Preview Mode — sessão reiniciada em looping.");
            }
            else
            {
                nextQuestionToShow = null;
            }
        }
    }

    private async Task PreloadQuestionResources(Question question)
    {
        if (question.questionType == QuestionType.Image)
            await questionUIManager.PreloadQuestionImage(question);
    }

    private void ApplyPreparedQuestion()
    {
        if (nextQuestionToShow == null) return;
        Present(nextQuestionToShow);
        nextQuestionToShow = null;
    }

    private void Present(Question question)
    {
        questionCanvasGroupManager.ShowQuestion(question.questionType == QuestionType.Image,
            question.questionLevel);
        questionUIManager.ShowQuestion(question);
        preparation = answers.Prepare(question);
    }

    private void StartQuestion()
    {
        Present(currentSession.GetCurrentQuestion());
        BeginReading();
    }

    private void BeginReading()
    {
        answers.Modal.SetTimeout(false);
        State = QuestionState.Reading;
        questionUIManager.SetControls(true, false);
    }

    private async Task Advance()
    {
        preparation = null;
        await transitionManager.TransitionToNextQuestion();
        if (!this) return;
        if (preparation == null) await CheckAndLoadMoreQuestions();
        else BeginReading();
    }

    private void SetupNavigationButtons()
    {
        questionBottomBarManager.SetupNavigationButtons(
            () => { HideAnswerFeedback(); _navigation.NavigateTo("PathwayScene"); },
            async () => { HideAnswerFeedback(); await HandleNextQuestion(); }
        );
    }

    public void ReturnToPathway() => _navigation.NavigateTo("PathwayScene");

    private void HideAnswerFeedback() => questionCanvasGroupManager.HideAnswerFeedback();

    private async Task HandleNextQuestion()
    {
        if (State != QuestionState.Answered || answers.Modal.IsOpen) return;
        State = QuestionState.Transitioning;
        hintButtonManager.HideInstant();
        feedbackElements.HideSimpleFeedback();
        questionUIManager.SetControls(false, false);
        questionCanvasGroupManager.SetBottomVisible(false);
        questionBottomBarManager.DisableNavigationButtons();

        if (currentSession.IsLastQuestion())
        {
            string userId              = UserDataStore.CurrentUserData?.UserId;
            string currentDatabaseName = loadManager.DatabankName;

            if (string.IsNullOrEmpty(userId))
            {
                // Preview Mode: sem usuário logado → transiciona normalmente;
                // o loop é gerenciado em PrepareNextQuestion().
                await Advance();
                return;
            }

            List<string> answeredQuestions = await AppContext.AnsweredQuestions?
                .FetchUserAnsweredQuestionsInTargetDatabase(currentDatabaseName);

            if (QuestionBankStatistics.AreAllQuestionsAnswered(
                    allDatabaseQuestions, answeredQuestions))
            {
                int totalQuestions = allDatabaseQuestions.Count(question =>
                    question != null && !question.questionInDevelopment);

                try
                {
                    await HandleDatabaseCompletion(currentDatabaseName);
                    ShowAnswerFeedback(
                        $"CONQUISTA DESBLOQUEADA!\n" +
                        $"Você completou todas as {totalQuestions} questões!\n" +
                        $"Bônus das Listas desbloqueado!",
                        true, true);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Erro ao processar bônus: {ex.Message}");
                    ShowAnswerFeedback(
                        $"Parabéns! Você completou todas as {totalQuestions} questões!",
                        true, true);
                }

                return;
            }
        }

        await Advance();
    }

    private async Task CheckAndLoadMoreQuestions()
    {
        try
        {
            QuestionSet currentSet         = QuestionSetManager.GetCurrentQuestionSet();
            string currentDatabaseName     = loadManager.DatabankName;
            var newQuestions               = await loadManager.LoadQuestionsForSet(currentSet);

            if (newQuestions == null || newQuestions.Count == 0)
            {
                ShowAnswerFeedback("Não há mais questões disponíveis. Volte ao menu principal.",
                    false, true);
                return;
            }

            // Lê do UserDataStore — sem rede
            List<string> answeredQuestionsIds = await AppContext.AnsweredQuestions?
                .FetchUserAnsweredQuestionsInTargetDatabase(currentDatabaseName);

            var unansweredQuestions = newQuestions
                .Where(q => !answeredQuestionsIds.Contains(q.questionNumber.ToString()))
                .ToList();

            if (unansweredQuestions.Count > 0)
            {
                currentSession = new QuestionSession(unansweredQuestions);
                StartQuestion();
            }
            else
            {
                ShowAnswerFeedback(
                    "Não há mais questões não respondidas. Volte ao menu principal.",
                    false, true);
            }
        }
        catch (Exception)
        {
            ShowAnswerFeedback(
                "Ocorreu um erro ao buscar mais questões. Volte ao menu principal.",
                false, true);
        }
    }

    // -------------------------------------------------------
    // Conclusão de banco de questões
    // Operação rara — só acontece quando todas as questões são respondidas
    // -------------------------------------------------------
    private async Task HandleDatabaseCompletion(string databankName)
    {
        try
        {
            string userId = UserDataStore.CurrentUserData?.UserId;
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(databankName)) return;

            // Sem internet — registra localmente e sincroniza depois
            if (Application.internetReachability == NetworkReachability.NotReachable)
            {
                Debug.LogWarning("[QuestionManager] Offline — conclusão de banco registrada localmente.");
                AppContext.UserDataLocal?.MarkAsDirty(userId);
                return;
            }

            bool isEligible = await AppContext.Firestore.IsDatabankEligibleForBonus(userId, databankName);

            if (isEligible)
            {
                await AppContext.Firestore.MarkDatabankAsCompleted(userId, databankName);
                var userBonusManager = new UserBonusManager();
                await userBonusManager.IncrementBonusCount(userId, "listCompletionBonus", 1, true);
            }
            else
            {
                Debug.LogWarning($"[QuestionManager] Databank '{databankName}' já foi completado anteriormente.");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[QuestionManager] Erro ao processar conclusão do database: {e.Message}");
        }
    }
}
