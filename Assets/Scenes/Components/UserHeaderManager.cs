using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Linq;
using System.Threading.Tasks;

public class UserHeaderManager : BarsManager
{
    [Header("Elementos da User TopBar")]
    [SerializeField] private RawImage avatarImage;
    [SerializeField] private Image avatarImageBackground;
    [SerializeField] private ProfileImageLoader avatarManager;
    [SerializeField] private TMP_Text userNameText;
    [SerializeField] private Image starImage;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private Image bonusBarImage;
    [SerializeField] private Image fireIcon;
    [SerializeField] private TMP_Text bonusText;

    [Header("Avatar Catalog")]
    [SerializeField] private AvatarCatalogPanelController avatarCatalogPanel;

    [Header("Player Level UI")]
    [SerializeField] private Image playerLevelContainer;
    [SerializeField] private TextMeshProUGUI playerLevelText;
    [SerializeField] private Image playerLevelBackground;
    [SerializeField] private Image playerLevelProgressBar;
    [SerializeField] private TextMeshProUGUI playerLevelProgressText;
    [SerializeField] private ProgressBarManager playerLevelProgressBarManager;

    public static readonly Color[] LevelColors = new Color[]
    {
        HexToColor("#B000FF"),  // Level 1 - Roxo claro
        HexToColor("#FF0097"),  // Level 2 - Azul ciano vibrante
        HexToColor("#FF5900"),  // Level 3 - Azul turquesa brilhante
        HexToColor("#E29717"),  // Level 4 - Verde limão
        HexToColor("#7CE228"),  // Level 5 - Amarelo brilhante
        HexToColor("#849509"),  // Level 6 - Laranja vibrante (CORRIGIDO)
        HexToColor("#207E24"),  // Level 7 - Laranja forte
        HexToColor("#0BBB95"),  // Level 8 - Vermelho coral
        HexToColor("#006AFF"),  // Level 9 - Rosa pink
        HexToColor("#2520E5")   // Level 10 - Dourado brilhante
    };

    [Header("Elementos de Bônus Timer")]
    [SerializeField] private GameObject bonusTimerContainer;
    [SerializeField] private TextMeshProUGUI bonusTimerText;
    [SerializeField] private Image bonusTimerBackgroundImage;

    [Header("Configurações de Bônus")]
    [SerializeField] private float updateInterval = 1f;
    [SerializeField] private float firestoreSyncInterval = 30f;

    [Header("Persistência")]
    [SerializeField]
    private List<string> scenesWithoutUserTopBar = new List<string>()
    {
        "LoginView",
        "RegisterView",
        "ResetDatabaseView",
        "Initialization"
    };

    [Header("Cenas com User TopBar")]
    [SerializeField]
    private List<string> scenesWithUserTopBar = new List<string>()
    {
        "PathwayScene",
        "ProfileScene",
        "QuestionScene",
        "HomeScene"
    };

    // Bonus Management
    private UserBonusManager userBonusManager;
    private QuestionSceneBonusManager questionSceneBonusManager;
    private List<BonusInfo> activeBonuses = new List<BonusInfo>();
    private string userId;
    private bool isBonusSystemInitialized = false;
    private float lastFirestoreUpdateTime = 0f;
    private Coroutine timerCoroutine;
    private Coroutine scoreChangeCoroutine;
    private TextMeshProUGUI scoreChangeText;

    // Bonus display names
    private Dictionary<string, string> bonusDisplayNames = new Dictionary<string, string>()
    {
        { "specialBonus", "Bônus XP Triplicada" },
        { "listCompletionBonus", "Bônus XP Triplicada" },
        { "persistenceBonus", "Bônus XP Triplicada" },
        { "correctAnswerBonus", "Bônus XP Dobrada" },
        { "specialBonusPro", "Bônus XP Triplicada" },
        { "listCompletionBonusPro", "Bônus XP Triplicada" },
        { "persistenceBonusPro", "Bônus XP Triplicada" }
    };


    private float lastVerificationTime = 0f;
    private string pendingAvatarUrl = null;
    protected override string BarName => "PersistentUserTopBar";
    protected override string BarChildName => "TopBar";

    // Events
    public event Action<int> OnBonusMultiplierUpdated;
    #region Unity Lifecycle

    protected override void OnAwake()
    {
        EnsureHiddenSceneConfigured("LoginView");
        EnsureHiddenSceneConfigured("RegisterView");
        EnsureHiddenSceneConfigured("ResetDatabaseView");
        EnsureHiddenSceneConfigured("Initialization");
        EnsureVisibleSceneConfigured("PathwayScene");
        EnsureVisibleSceneConfigured("ProfileScene");
        EnsureVisibleSceneConfigured("QuestionScene");
        EnsureVisibleSceneConfigured("HomeScene");

        base.scenesWithoutBar = new List<string>(scenesWithoutUserTopBar);

        InitializeAvatarManager();
        InitializeBonusSystem();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void EnsureHiddenSceneConfigured(string sceneName)
    {
        if (!scenesWithoutUserTopBar.Contains(sceneName))
        {
            scenesWithoutUserTopBar.Add(sceneName);
        }
    }

    private void EnsureVisibleSceneConfigured(string sceneName)
    {
        if (!scenesWithUserTopBar.Contains(sceneName))
        {
            scenesWithUserTopBar.Add(sceneName);
        }
    }

    protected override void SetBarVisibility(bool visible)
    {
        Transform barChild = transform.Find(BarChildName);
        if (barChild != null)
        {
            barChild.gameObject.SetActive(visible);
        }

        UpdateCanvasElements(visible);
    }

    protected override void OnStart()
    {
        _navigation = AppContext.Navigation;
        UserDataStore.OnUserDataChanged += OnUserDataChanged;
        UpdateFromCurrentUserData();
        InitializeBonusManagement();

        if (AppContext.PlayerLevel != null)
        {
            AppContext.PlayerLevel.OnLevelChanged += OnPlayerLevelChanged;
            AppContext.PlayerLevel.OnLevelProgressUpdated += OnPlayerLevelProgressUpdated;
            UpdatePlayerLevelUI();
        }
    }

    protected override void OnCleanup()
    {
        if (_navigation != null)
        {
            _navigation.OnNavigationComplete -= OnNavigationComplete;
        }

        SceneManager.sceneLoaded -= OnSceneLoaded;
        UserDataStore.OnUserDataChanged -= OnUserDataChanged;

        StopBonusTimer();
        SaveBonusStateToFirestore();

        if (AppContext.PlayerLevel != null)
        {
            AppContext.PlayerLevel.OnLevelChanged -= OnPlayerLevelChanged;
            AppContext.PlayerLevel.OnLevelProgressUpdated -= OnPlayerLevelProgressUpdated;
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        if (_navigation != null)
        {
            _navigation.OnNavigationComplete += OnNavigationComplete;
        }

        RefreshPendingAvatar();

        if (isBonusSystemInitialized)
        {
            RefreshActiveBonuses();
        }
    }

    private void OnDisable()
    {
        ClearScoreChange();

        if (_navigation != null)
        {
            _navigation.OnNavigationComplete -= OnNavigationComplete;
        }

        SaveBonusStateToFirestore();
    }

    private static Color HexToColor(string hex)
    {
        if (ColorUtility.TryParseHtmlString(hex, out Color color))
            return color;
        return Color.white;
    }

    #endregion

    #region Bonus System Initialization

    private void InitializeBonusSystem()
    {
        userBonusManager = new UserBonusManager();
        questionSceneBonusManager = new QuestionSceneBonusManager();

        if (bonusTimerContainer != null)
        {
            bonusTimerContainer.SetActive(false);
        }

        isBonusSystemInitialized = true;
        Debug.Log("UserTopBarManager: Sistema de bônus inicializado");
    }

    private async void InitializeBonusManagement()
    {
        if (UserDataStore.CurrentUserData != null && !string.IsNullOrEmpty(UserDataStore.CurrentUserData.UserId))
        {
            userId = UserDataStore.CurrentUserData.UserId;
            await FetchAndDisplayAllActiveBonuses();

            if (activeBonuses.Count > 0)
            {
                StartBonusTimer();
            }
        }
        else
        {
            Debug.LogWarning("UserTopBarManager: Usuário não está logado");
        }
    }

    #endregion

    #region Bonus Fetching and Display

    public async void RefreshActiveBonuses()
    {
        if (isBonusSystemInitialized && !string.IsNullOrEmpty(userId))
        {
            await FetchAndDisplayAllActiveBonuses();
        }
    }

    private async Task FetchAndDisplayAllActiveBonuses()
    {
        if (string.IsNullOrEmpty(userId))
        {
            Debug.LogWarning("UserTopBarManager: UserId não definido");
            return;
        }

        try
        {
            activeBonuses.Clear();
            List<Dictionary<string, object>> activeSceneBonuses = await questionSceneBonusManager.GetActiveBonuses(userId);
            long currentTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            foreach (var bonusDict in activeSceneBonuses)
            {
                if (bonusDict.ContainsKey("BonusType") &&
                    bonusDict.ContainsKey("ExpirationTimestamp") &&
                    bonusDict.ContainsKey("BonusMultiplier"))
                {
                    string bonusType = bonusDict["BonusType"].ToString();
                    long expirationTimestamp = Convert.ToInt64(bonusDict["ExpirationTimestamp"]);
                    int multiplier = Convert.ToInt32(bonusDict["BonusMultiplier"]);

                    if (expirationTimestamp > currentTimestamp)
                    {
                        float remainingTime = expirationTimestamp - currentTimestamp;
                        string displayName = bonusDisplayNames.ContainsKey(bonusType) ? bonusDisplayNames[bonusType] : bonusType;

                        activeBonuses.Add(new BonusInfo
                        {
                            bonusName = bonusType,
                            remainingTime = remainingTime,
                            multiplier = multiplier,
                            displayName = displayName
                        });
                    }
                }
            }

            UpdateBonusUI();
            OnBonusMultiplierUpdated?.Invoke(GetTotalMultiplier());

            if (activeBonuses.Count > 0 && timerCoroutine == null)
            {
                StartBonusTimer();
            }
            else if (activeBonuses.Count == 0 && timerCoroutine != null)
            {
                StopBonusTimer();
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"UserTopBarManager: Erro ao buscar bônus ativos: {e.Message}");
        }
    }

    private void UpdateBonusUI()
    {
        if (activeBonuses.Count == 0)
        {
            if (bonusTimerContainer != null)
            {
                bonusTimerContainer.SetActive(false);
            }
            return;
        }

        if (bonusTimerContainer != null)
        {
            bonusTimerContainer.SetActive(true);
        }

        int totalMultiplier = GetTotalMultiplier();
        BonusInfo earliestExpiringBonus = activeBonuses.OrderBy(b => b.remainingTime).FirstOrDefault();

        if (earliestExpiringBonus != null && bonusTimerText != null)
        {
            int minutes = Mathf.FloorToInt(earliestExpiringBonus.remainingTime / 60);
            int seconds = Mathf.FloorToInt(earliestExpiringBonus.remainingTime % 60);

            if (activeBonuses.Count > 1)
            {
                bonusTimerText.text = $"{minutes:00}:{seconds:00}";
            }
            else
            {
                string bonusName = earliestExpiringBonus.displayName;
                if (bonusName.StartsWith("Bônus "))
                {
                    bonusName = bonusName.Substring(6);
                }

                bonusTimerText.text = $"{minutes:00}:{seconds:00}";
            }
        }
    }

    #endregion

    #region Bonus Timer Management

    private void StartBonusTimer()
    {
        if (timerCoroutine != null)
        {
            StopCoroutine(timerCoroutine);
        }

        timerCoroutine = StartCoroutine(UpdateTimersCoroutine());
        Debug.Log("UserTopBarManager: Timer de bônus iniciado");
    }

    private void StopBonusTimer()
    {
        if (timerCoroutine != null)
        {
            StopCoroutine(timerCoroutine);
            timerCoroutine = null;
            Debug.Log("UserTopBarManager: Timer de bônus parado");
        }
    }

    private IEnumerator UpdateTimersCoroutine()
    {
        while (true)
        {
            bool anyBonusActive = false;
            List<BonusInfo> expiredBonuses = new List<BonusInfo>();

            foreach (var bonus in activeBonuses)
            {
                bonus.remainingTime -= updateInterval;

                if (bonus.remainingTime <= 0)
                {
                    expiredBonuses.Add(bonus);
                }
                else
                {
                    anyBonusActive = true;
                }
            }

            foreach (var expiredBonus in expiredBonuses)
            {
                activeBonuses.Remove(expiredBonus);
                Debug.Log($"UserTopBarManager: Bônus {expiredBonus.bonusName} expirou");
            }

            UpdateBonusUI();

            if (expiredBonuses.Count > 0)
            {
                OnBonusMultiplierUpdated?.Invoke(GetTotalMultiplier());
            }

            if (!anyBonusActive && activeBonuses.Count == 0)
            {
                if (bonusTimerContainer != null)
                {
                    bonusTimerContainer.SetActive(false);
                }
                timerCoroutine = null;
                yield break;
            }

            if (Time.time - lastFirestoreUpdateTime > firestoreSyncInterval)
            {
                SaveBonusStateToFirestore();
                lastFirestoreUpdateTime = Time.time;
            }

            yield return new WaitForSeconds(updateInterval);
        }
    }

    #endregion

    #region Firestore Synchronization

    private async void SaveBonusStateToFirestore()
    {
        if (string.IsNullOrEmpty(userId) || activeBonuses.Count == 0)
        {
            return;
        }

        try
        {
            List<BonusType> bonusList = await userBonusManager.GetUserBonuses(userId);
            bool hasUserBonusChanges = false;

            foreach (var bonus in activeBonuses)
            {
                BonusType bonusToUpdate = bonusList.FirstOrDefault(b => b.BonusName == bonus.bonusName && b.IsBonusActive);
                if (bonusToUpdate != null)
                {
                    bonusToUpdate.SetExpirationFromDuration(bonus.remainingTime);
                    hasUserBonusChanges = true;
                }
            }

            if (hasUserBonusChanges)
            {
                await userBonusManager.SaveBonusList(userId, bonusList);
            }

            List<string> questionSceneBonusTypes = activeBonuses
                .Where(b => b.bonusName == "correctAnswerBonus" || b.bonusName == "specialBonus")
                .Select(b => b.bonusName)
                .ToList();

            foreach (string bonusType in questionSceneBonusTypes)
            {
                BonusInfo bonusInfo = activeBonuses.FirstOrDefault(b => b.bonusName == bonusType);
                if (bonusInfo != null)
                {
                    await questionSceneBonusManager.UpdateExpirationTimestamp(userId, bonusInfo.remainingTime);
                }
            }

            Debug.Log("UserTopBarManager: Estado de bônus salvo no Firestore");
        }
        catch (Exception e)
        {
            Debug.LogError($"UserTopBarManager: Erro ao salvar estado no Firestore: {e.Message}");
        }
    }

    #endregion

    #region Public Bonus Methods

    public int GetTotalMultiplier()
    {
        if (activeBonuses.Count == 0)
        {
            return 1;
        }

        int totalMultiplier = 0;

        foreach (var bonus in activeBonuses)
        {
            totalMultiplier += bonus.multiplier;
        }

        return totalMultiplier;
    }

    public int ApplyTotalBonus(int baseValue)
    {
        return baseValue * GetTotalMultiplier();
    }

    public bool IsAnyBonusActive()
    {
        return activeBonuses.Count > 0;
    }

    public bool IsBonusActive(string bonusType)
    {
        return activeBonuses.Any(b => b.bonusName == bonusType);
    }

    public void AddActiveBonus(string bonusType, float durationInSeconds, int multiplier)
    {
        if (string.IsNullOrEmpty(bonusType) || durationInSeconds <= 0 || multiplier <= 0)
        {
            return;
        }

        string displayName = bonusDisplayNames.ContainsKey(bonusType) ? bonusDisplayNames[bonusType] : bonusType;

        activeBonuses.Add(new BonusInfo
        {
            bonusName = bonusType,
            remainingTime = durationInSeconds,
            multiplier = multiplier,
            displayName = displayName
        });

        UpdateBonusUI();
        OnBonusMultiplierUpdated?.Invoke(GetTotalMultiplier());

        if (timerCoroutine == null)
        {
            StartBonusTimer();
        }

        Debug.Log($"UserTopBarManager: Bônus {bonusType} adicionado (duração: {durationInSeconds}s, multiplicador: {multiplier}x)");
    }

    #endregion

    #region Avatar Management

    private void InitializeAvatarManager()
    {
        if (avatarManager == null)
        {
            avatarManager = GetComponentInChildren<ProfileImageLoader>();
            if (avatarManager == null)
            {
                Debug.LogWarning("ProfileImageLoader não encontrado! Procurando RawImage para criar...");

                if (avatarImage != null)
                {
                    var avatarParent = avatarImage.transform.parent;
                    if (avatarParent != null)
                    {
                        avatarManager = avatarParent.gameObject.AddComponent<ProfileImageLoader>();
                        avatarManager.SetImageContent(avatarImage);
                        Debug.Log("ProfileImageLoader criado e configurado automaticamente");
                    }
                }
            }
        }

        if (avatarManager != null && avatarImage != null)
        {
            avatarManager.SetImageContent(avatarImage);
        }
    }

    #endregion

    #region Scene Management

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive && scene.name == "AnswerScene") return;
        isSceneBeingLoaded = true;
        currentScene = scene.name;
        Invoke(nameof(HandleSceneLoadComplete), 0.1f);
    }

    private void HandleSceneLoadComplete()
    {
        UpdateBarState(currentScene);
        isSceneBeingLoaded = false;
        RefreshPendingAvatar();
    }

    protected override void OnSceneChangedSpecific(string sceneName)
    {
        if (scenesWithUserTopBar.Contains(sceneName))
        {
            EnsureUserTopBarVisibilityInScene(sceneName);
        }
    }

    private void OnNavigationComplete(string sceneName)
    {
        if (Time.time - lastVerificationTime < 0.5f) return;
        lastVerificationTime = Time.time;
        UpdateBarState(sceneName);
        RefreshPendingAvatar();
    }

    protected override void RegisterWithNavigationManager()
    {
        base.RegisterWithNavigationManager();

        if (_navigation != null)
        {
            _navigation.OnNavigationComplete += OnNavigationComplete;
        }
    }

    #endregion

    #region User Data Management

    private void OnUserDataChanged(UserData userData)
    {
        if (userData != null)
        {
            UpdateUserInfoDisplay(userData);
            if (!isBonusSystemInitialized || string.IsNullOrEmpty(userId))
            {
                InitializeBonusManagement();
            }
        }
    }

    private void UpdateUserInfoDisplay(UserData userData)
    {
        if (userNameText != null)
        {
            userNameText.text = userData.NickName;
        }

        if (scoreText)
            scoreText.text = $"{userData.WeekScore} pontos essa semana";
        PositionScoreChange();

        if (avatarManager != null)
        {
            if (avatarManager.gameObject.activeInHierarchy)
            {
                avatarManager.LoadProfileImage(userData.ProfileImageUrl);
                pendingAvatarUrl = null;
            }
            else
            {
                Debug.Log($"[UserTopBarManager] AvatarManager inativo. Armazenando URL para carregar quando ativado: {userData.ProfileImageUrl}");
                pendingAvatarUrl = userData.ProfileImageUrl;
            }
        }
        else
        {
            Debug.LogWarning("ProfileImageLoader não está disponível para carregar a imagem");
        }

        if (bonusText != null)
        {
            int streak = 2;
            bonusText.text = $"x{streak}";
        }

        UpdatePlayerLevelUI();
    }

    private void RefreshPendingAvatar()
    {
        if (!string.IsNullOrEmpty(pendingAvatarUrl) && avatarManager != null)
        {
            if (avatarManager.gameObject.activeInHierarchy)
            {
                Debug.Log($"[UserTopBarManager] Carregando avatar pendente: {pendingAvatarUrl}");
                string urlToLoad = pendingAvatarUrl;
                pendingAvatarUrl = null;
                avatarManager.LoadProfileImage(urlToLoad);
            }
        }
    }

    protected override void UpdateBarState(string sceneName)
    {
        base.UpdateBarState(sceneName);
        RefreshPendingAvatar();
    }

    private void UpdateFromCurrentUserData()
    {
        UserData currentUserData = UserDataStore.CurrentUserData;
        if (currentUserData != null)
        {
            UpdateUserInfoDisplay(currentUserData);
        }
    }

    protected override void UpdateButtonVisibility(string sceneName)
    {
    }

    #endregion

    #region Public User Info Methods

    public void EnsureUserTopBarVisibilityInScene(string sceneName)
    {
        RemoveSceneWithoutBar(sceneName);

        if (currentScene == sceneName)
        {
            gameObject.SetActive(true);
            EnsureBarIntegrity();
            RefreshPendingAvatar();
        }
    }

    public void SetUserName(string name)
    {
        if (userNameText != null)
        {
            userNameText.text = name;
        }
    }

    public void SetScore(int score)
    {
        if (scoreText)
            scoreText.text = $"{score} pontos";
        PositionScoreChange();
    }

    public void ShowScoreChange(int change)
    {
        if (change == 0 || !scoreText || !isActiveAndEnabled) return;

        if (scoreChangeCoroutine != null)
            StopCoroutine(scoreChangeCoroutine);

        if (!scoreChangeText)
        {
            var label = new GameObject("ScoreChange", typeof(RectTransform));
            label.layer = scoreText.gameObject.layer;
            label.transform.SetParent(scoreText.transform, false);
            scoreChangeText = label.AddComponent<TextMeshProUGUI>();
            scoreChangeText.font = scoreText.font;
            scoreChangeText.fontSharedMaterial = scoreText.fontSharedMaterial;
            scoreChangeText.alignment = TextAlignmentOptions.MidlineLeft;
            scoreChangeText.fontStyle = FontStyles.Bold;
            scoreChangeText.raycastTarget = false;
            scoreChangeText.textWrappingMode = TextWrappingModes.NoWrap;

            var rect = scoreChangeText.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, .5f);
            rect.pivot = new Vector2(0f, .5f);
        }

        scoreChangeText.fontSize = scoreText.fontSize;
        scoreChangeText.color = change > 0
            ? new Color32(197, 255, 145, 255)
            : new Color32(255, 170, 166, 255);
        scoreChangeText.text = change.ToString("+0;-0");
        scoreChangeText.gameObject.SetActive(true);
        PositionScoreChange();
        scoreChangeCoroutine = StartCoroutine(HideScoreChangeAfterDelay());
    }

    private IEnumerator HideScoreChangeAfterDelay()
    {
        yield return new WaitForSecondsRealtime(1.5f);
        scoreChangeCoroutine = null;
        ClearScoreChange();
    }

    private void ClearScoreChange()
    {
        if (scoreChangeCoroutine != null)
        {
            StopCoroutine(scoreChangeCoroutine);
            scoreChangeCoroutine = null;
        }

        if (scoreChangeText)
            scoreChangeText.gameObject.SetActive(false);
    }

    private void PositionScoreChange()
    {
        if (!scoreText || !scoreChangeText || !scoreChangeText.gameObject.activeSelf) return;

        scoreText.ForceMeshUpdate();
        var rect = scoreChangeText.rectTransform;
        Vector3 textEnd = scoreText.textBounds.max;
        rect.localPosition = new Vector3(textEnd.x + 12f, scoreText.textBounds.center.y, 0f);
        rect.sizeDelta = scoreChangeText.GetPreferredValues();
    }

    public void SetStreak(int streak)
    {
        if (bonusText != null)
        {
            bonusText.text = $"x{streak}";
        }
    }

    public void UpdateAvatarFromUrl(string imageUrl)
    {
        if (avatarManager != null)
        {
            if (avatarManager.gameObject.activeInHierarchy)
            {
                avatarManager.LoadProfileImage(imageUrl);
            }
            else
            {
                Debug.Log($"[UserTopBarManager] Armazenando URL para carregar quando ativado: {imageUrl}");
                pendingAvatarUrl = imageUrl;
            }
        }
        else
        {
            Debug.LogWarning("ProfileImageLoader não está disponível");
        }
    }

    public void RefreshUserAvatar()
    {
        if (avatarManager != null)
        {
            avatarManager.LoadFromCurrentUser();
        }
    }

    /// <summary>
    /// Abre o modal de seleção de avatar. Chamado pelo OnClick do botão que
    /// envolve o avatar no PersistentUserTopBar (configurado no Inspector).
    /// </summary>
    public void OpenAvatarCatalog()
    {
        if (avatarCatalogPanel != null)
        {
            avatarCatalogPanel.Show();
        }
        else
        {
            Debug.LogWarning("[UserHeaderManager] avatarCatalogPanel não atribuído no Inspector. " +
                             "Arraste o GameObject do modal para o campo 'Avatar Catalog Panel'.");
        }
    }

    #endregion

    #region Scene Configuration Methods

    public void AddSceneWithUserTopBar(string sceneName)
    {
        if (!scenesWithUserTopBar.Contains(sceneName))
        {
            scenesWithUserTopBar.Add(sceneName);
        }
        RemoveSceneWithoutBar(sceneName);
    }

    public void RemoveSceneWithUserTopBar(string sceneName)
    {
        if (scenesWithUserTopBar.Contains(sceneName))
        {
            scenesWithUserTopBar.Remove(sceneName);
        }
        AddSceneWithoutBar(sceneName);
    }

    public void AddSceneWithoutUserTopBar(string sceneName)
    {
        AddSceneWithoutBar(sceneName);
    }

    public void RemoveSceneWithoutUserTopBar(string sceneName)
    {
        RemoveSceneWithoutBar(sceneName);
    }

    private void OnPlayerLevelChanged(int oldLevel, int newLevel)
    {
        Debug.Log($"[UserHeaderManager] Level mudou: {oldLevel} → {newLevel}");
        int awardedPoints = 0;
        for (int level = oldLevel + 1; level <= newLevel; level++)
            awardedPoints += PlayerLevelConfig.GetBonusForLevel(level);
        levelUpMessage = $"Nível {newLevel}! +{awardedPoints:N0} pontos";
        levelUpMessageUntil = Time.unscaledTime + 8f;
        if (levelUpMessageCoroutine != null) StopCoroutine(levelUpMessageCoroutine);
        if (isActiveAndEnabled)
            levelUpMessageCoroutine = StartCoroutine(ClearLevelUpMessage());
        UpdatePlayerLevelUI();
    }

    private void OnPlayerLevelProgressUpdated(int questionsAnswered)
    {
        UpdatePlayerLevelUI();
    }

    private string levelUpMessage;
    private float levelUpMessageUntil;
    private Coroutine levelUpMessageCoroutine;

    private IEnumerator ClearLevelUpMessage()
    {
        yield return new WaitForSecondsRealtime(8f);
        levelUpMessage = null;
        levelUpMessageCoroutine = null;
        UpdatePlayerLevelUI();
    }

    private void UpdatePlayerLevelUI()
    {
        var levelService = AppContext.PlayerLevel;
        if (levelService == null) return;

        int currentLevel = levelService.GetCurrentLevel();
        float progress = levelService.GetProgressInCurrentLevel();
        int remaining = levelService.GetQuestionsUntilNextLevel();
        bool isMaxLevel = currentLevel >= PlayerLevelConfig.MaxLevel;
        string progressLabel = isMaxLevel
            ? "MÁXIMO!"
            : $"{remaining} questão(ões) para o nível {currentLevel + 1}";

        if (!string.IsNullOrEmpty(levelUpMessage) && Time.unscaledTime < levelUpMessageUntil)
            progressLabel = levelUpMessage;

        if (playerLevelText != null)
            playerLevelText.text = currentLevel.ToString();

        if (playerLevelBackground != null)
            playerLevelBackground.color = LevelColors[Mathf.Clamp(currentLevel - 1, 0, 9)];

        if (playerLevelProgressBarManager != null)
        {
            playerLevelProgressBarManager.ApplyLevelGradient(currentLevel);
            // A razão vem do snapshot usado pelo serviço, sem recalcular thresholds na UI.
            playerLevelProgressBarManager.UpdateProgress(
                Mathf.RoundToInt((isMaxLevel ? 1f : progress) * 10000f),
                10000,
                progressLabel
            );
        }
        else if (playerLevelProgressBar != null)
        {
            playerLevelProgressBar.fillAmount = isMaxLevel ? 1f : progress;
        }

        if (playerLevelProgressText != null)
            playerLevelProgressText.text = progressLabel;
    }

    #endregion
}
