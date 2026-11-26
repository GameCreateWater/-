using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// 制限時間を画面上部中央へ表示し、終了時に今回スコアと最高スコアを表示します。
/// 結果画面から再挑戦またはタイトルへの帰還を選択できます。
/// </summary>
public sealed class GameTimer : MonoBehaviour
{
    public const string BestScoreKey = "BestScore";
    public static GameTimer instance;
    [Header("Timer")]
    [SerializeField, Min(1f)] private float timeLimitSeconds = 60f;
    [SerializeField, Min(0f)] private float warningSeconds = 10f;

    [Header("Placed UI")]
    [SerializeField] private Text timerText;
    [SerializeField] private Image timerBackground;
    [SerializeField] private Text scoreText;

    [Header("Placed Result UI")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Text resultSummaryText;
    [SerializeField] private Image resultBackground;

    [Header("Appearance")]
    [SerializeField] private Sprite timerBackgroundSprite;
    [SerializeField] private Sprite resultBackgroundSprite;

    [Header("リザルト1")]
    [SerializeField] private GameObject _countResult;
    [Header("墓場内の天罰演出")]
    [SerializeField] private ResultGhostFinalePreview worldFinale;
    [SerializeField] private Sprite entranceCountFrame;
    private RectTransform entranceCounts;
    private readonly CanvasGroup[] entranceCards = new CanvasGroup[3];

    public float remainingTime;
    public bool IsStarting { get; private set; } = true;
    private bool timeUp;
    private int finalScore;
    private int bestScore;
    private PlayerController player;
    private bool scoreShown;
    private bool resultOpening;

    /// <summary>タイムアップ後のリザルト画面を表示しているかどうかです。</summary>
    public bool IsResultActive => timeUp;
    public bool IsScoreResultVisible => scoreShown;
    public float ElapsedRatio => timeLimitSeconds <= 0f
        ? 1f
        : Mathf.Clamp01(1f - remainingTime / timeLimitSeconds);

    private void Awake()
    {
        if(instance != null)
        {
            Destroy(instance.gameObject);
        }

        instance = this;
        EnsureUiEventSystem();
        Time.timeScale = 1f;
        remainingTime = timeLimitSeconds;
        if (resultPanel != null)
            resultPanel.SetActive(false);
        if (_countResult != null)
            _countResult.SetActive(false);
        UpdateTimerDisplay();
    }

    private void Start()
    {
        player = FindFirstObjectByType<PlayerController>();
        if (player != null)
            player.ScoreAdded += OnScoreAdded;

        UpdateScoreDisplay();
        StartCoroutine(BeginRound());
    }

    private IEnumerator BeginRound()
    {
        var guidance=gameObject.AddComponent<GameplayGuidance>();
        guidance.Initialize(this);
        yield return guidance.BeginRound();
        IsStarting=false;
    }

    /// <summary>
    /// GameSceneにEventSystemが置かれていない場合でも、停止中のリザルトボタンを
    /// マウスとゲームパッドで操作できるよう入力モジュールを生成します。
    /// </summary>
    private static void EnsureUiEventSystem()
    {
        GamepadMenuNavigation.EnsureEventSystem();
    }

    private void Update()
    {
        if (scoreShown) GamepadMenuNavigation.MaintainSelection(resultPanel);
        if (timeUp || IsStarting)
            return;

        remainingTime = Mathf.Max(0f, remainingTime - Time.deltaTime);
        UpdateTimerDisplay();
        if (remainingTime <= 0f)
        {
            FinishGame();
        }
    }

    private void FinishGame()
    {
        timeUp = true;
        finalScore = player != null ? player.Score : 0;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        StartCoroutine(PlayFinale());
    }

    private IEnumerator PlayFinale()
    {
        if (_countResult != null) _countResult.SetActive(false);
        var popup = FindFirstObjectByType<ScorePopupUI>();
        if (popup != null) popup.enabled = false;
        if (player != null)
        {
            player.enabled = false;
            var grabber = player.GetComponent<PlayerItemGrabber>();
            if (grabber != null) grabber.enabled = false;
            var stunFeedback = player.GetComponent<PlayerStunFeedback>();
            if (stunFeedback != null) stunFeedback.enabled = false;
        }
        // Loose items can be frozen in mid-air at time-up; keep them out of the ending shot.
        foreach (var item in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            if (item.CompareTag("Item"))
                foreach (var renderer in item.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
        Camera camera = Camera.main;
        if (camera != null)
        {
            var sky = camera.GetComponent<BackGroundChanger>();
            if (sky != null) sky.enabled = false;
        }
        // Hide the HUD, not the cemetery. The result panel remains ready for the final beat.
        foreach (var root in gameObject.scene.GetRootGameObjects())
        foreach (var graphic in root.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
        {
            if (resultPanel != null && graphic.transform.IsChildOf(resultPanel.transform)) continue;
            if (worldFinale != null && graphic.transform.IsChildOf(worldFinale.stageSpace)) continue;
            graphic.enabled = false;
        }
        var cueObject = new GameObject("Time Up Cue", typeof(RectTransform), typeof(UnityEngine.UI.Text));
        var cue = cueObject.GetComponent<UnityEngine.UI.Text>();
        cue.transform.SetParent(timerText.GetComponentInParent<Canvas>(true).transform, false);
        cue.rectTransform.anchorMin = cue.rectTransform.anchorMax = cue.rectTransform.pivot = Vector2.one * .5f;
        cue.rectTransform.sizeDelta = new Vector2(500,100);
        cue.rectTransform.anchoredPosition = Vector2.zero;
        cue.font = timerText.font; cue.fontSize = 42; cue.fontStyle = FontStyle.Bold;
        cue.alignment = TextAnchor.MiddleCenter; cue.text = "TIME UP"; cue.raycastTarget = false;
        // AI-ASSISTED START: TIME UPを中央から拡大し、合計0.8秒間表示します。
        // 中央のピボットを基準に、0.4秒で元の5倍まで拡大し、残り0.4秒はその大きさを保ちます。
        cue.rectTransform.localScale = Vector3.one * .05f;
        float cueElapsed = 0f;
        while (cueElapsed < .8f)
        {
            // タイムアップ時はゲームが停止するため、時間倍率に影響されない時間を使います。
            float progress = Mathf.Clamp01(cueElapsed / .4f);
            float easedProgress = 1f - Mathf.Pow(1f - progress, 3f);
            cue.rectTransform.localScale = Vector3.one * Mathf.Lerp(.05f, 5f, easedProgress);
            yield return null;
            cueElapsed += Time.unscaledDeltaTime;
        }
        // AI-ASSISTED END
        Destroy(cueObject);
        if (worldFinale == null || camera == null)
        {
            ScoreResult();
            yield break;
        }
        Vector3 start = camera.transform.position;
        Quaternion rotation = camera.transform.rotation;
        float fieldOfView = camera.fieldOfView;
        float elapsed = 0;
        worldFinale.PrepareEntrance();
        CreateEntranceCounts();
        while (elapsed < 1.3f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed / 1.3f));
            camera.transform.position = Vector3.Lerp(start,worldFinale.FramingPosition,t)
                + Vector3.up * Mathf.Sin(t*Mathf.PI) * .7f;
            camera.transform.rotation = Quaternion.Slerp(rotation,
                Quaternion.LookRotation(worldFinale.EntranceLookPoint-camera.transform.position),t);
            camera.fieldOfView = Mathf.Lerp(fieldOfView,52,t);
            SampleEntranceCounts(elapsed);
            yield return null;
        }
        elapsed = 0;
        while (elapsed < worldFinale.entranceDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            worldFinale.SampleEntrance(elapsed/worldFinale.entranceDuration);
            SampleEntranceCounts(1.3f + elapsed);
            camera.transform.rotation = Quaternion.Slerp(camera.transform.rotation,
                Quaternion.LookRotation(worldFinale.ArrivalFocus-camera.transform.position),
                1-Mathf.Exp(-8*Time.unscaledDeltaTime));
            yield return null;
        }
        worldFinale.SampleEntrance(1);
        // Let all three final totals remain readable before the absorption begins.
        yield return new WaitForSecondsRealtime(.6f);
        for (float fade = 0; fade < .3f; fade += Time.unscaledDeltaTime)
        {
            entranceCounts.GetComponent<CanvasGroup>().alpha = 1 - fade/.3f;
            yield return null;
        }
        Destroy(entranceCounts.gameObject);
        ActionCount counts = ActionCount.Instance;
        worldFinale.BeginWorldFinale(camera, counts != null ? counts.breakCount : 0,
            counts != null ? counts.decoCount : 0, counts != null ? counts.killEnemy : 0, ScoreResult);
    }

    private void CreateEntranceCounts()
    {
        var root = new GameObject("Entrance Action Counts", typeof(RectTransform), typeof(CanvasGroup));
        entranceCounts = root.GetComponent<RectTransform>();
        entranceCounts.SetParent(timerText.GetComponentInParent<Canvas>(true).transform, false);
        entranceCounts.anchorMin = new Vector2(.07f,.06f);
        entranceCounts.anchorMax = new Vector2(.93f,.24f);
        entranceCounts.offsetMin = entranceCounts.offsetMax = Vector2.zero;
        var rootGroup = root.GetComponent<CanvasGroup>();
        rootGroup.blocksRaycasts = rootGroup.interactable = false;
        var counts = ActionCount.Instance;
        int[] values = { counts != null ? counts.breakCount : 0, counts != null ? counts.decoCount : 0, counts != null ? counts.killEnemy : 0 };
        string[] labels = { "墓破壊", "デコレーション", "成仏" };
        Font font = timerText.font;
        if (_countResult != null)
            foreach (var label in _countResult.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                if (label.font != null) { font = label.font; break; }
        // Webでも同じ日本語を表示するため、同梱のフォントを使う。
        Font charmFont = GameUiTheme.Font;
        if (charmFont != null) font = charmFont;
        for (int i = 0; i < 3; i++)
        {
            var card = new GameObject(labels[i], typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(CanvasGroup));
            var rect = card.GetComponent<RectTransform>();
            rect.SetParent(entranceCounts,false);
            rect.anchorMin = new Vector2(i/3f+.008f,0);
            rect.anchorMax = new Vector2((i+1)/3f-.008f,1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var frame = card.GetComponent<UnityEngine.UI.Image>();
            frame.sprite = entranceCountFrame != null ? entranceCountFrame : resultBackgroundSprite;
            frame.raycastTarget = false;
            entranceCards[i] = card.GetComponent<CanvasGroup>();
            entranceCards[i].alpha = 0;
            var iconObject = new GameObject("Action Icon",typeof(RectTransform),typeof(UnityEngine.UI.Image));
            var icon = iconObject.GetComponent<UnityEngine.UI.Image>();
            icon.transform.SetParent(rect,false);
            icon.rectTransform.anchorMin = new Vector2(.09f,.2f);
            icon.rectTransform.anchorMax = new Vector2(.34f,.8f);
            icon.rectTransform.offsetMin = icon.rectTransform.offsetMax = Vector2.zero;
            if (worldFinale != null && i < worldFinale.iconSprites.Length) icon.sprite = worldFinale.iconSprites[i];
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var labelObject = new GameObject("Action Label",typeof(RectTransform),typeof(UnityEngine.UI.Text));
            var title = labelObject.GetComponent<UnityEngine.UI.Text>();
            title.transform.SetParent(rect,false);
            title.rectTransform.anchorMin = new Vector2(.33f,.57f);
            title.rectTransform.anchorMax = new Vector2(.94f,.87f);
            title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;
            title.font = font; title.fontSize = 34; title.fontStyle = FontStyle.Bold;
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 20; title.resizeTextMaxSize = 34;
            title.alignment = TextAnchor.MiddleCenter;
            title.color = new Color(.09f,.035f,.015f);
            title.text = labels[i]; title.raycastTarget = false;
            var textObject = new GameObject("Final Total",typeof(RectTransform),typeof(UnityEngine.UI.Text));
            var text = textObject.GetComponent<UnityEngine.UI.Text>();
            text.transform.SetParent(rect,false);
            text.rectTransform.anchorMin = new Vector2(.37f,.14f);
            text.rectTransform.anchorMax = new Vector2(.91f,.59f);
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.font = font; text.fontSize = 54; text.fontStyle = FontStyle.Bold;
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 24; text.resizeTextMaxSize = 54;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(.09f,.035f,.015f);
            text.text = "× " + values[i];
            text.raycastTarget = false;
        }
    }

    private void SampleEntranceCounts(float time)
    {
        for (int i = 0; i < entranceCards.Length; i++)
        {
            float t = Mathf.Clamp01((time - .25f - i*.5f)/.3f);
            entranceCards[i].alpha = t;
            float scale = t < .7f ? Mathf.Lerp(.78f,1.06f,t/.7f) : Mathf.Lerp(1.06f,1,(t-.7f)/.3f);
            entranceCards[i].transform.localScale = Vector3.one*scale;
        }
    }

    public void ScoreResult()
    {
        if (scoreShown || resultOpening) return;
        resultOpening = true;
        // 終了時点のスコアを確定し、過去最高ならPlayerPrefsへ永続保存します。
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();
        if (!timeUp) finalScore = player != null ? player.Score : 0;
        bestScore = Mathf.Max(finalScore, PlayerPrefs.GetInt(BestScoreKey, 0));
        PlayerPrefs.SetInt(BestScoreKey, bestScore);
        PlayerPrefs.Save();
        // Editor previews must not submit test scores to the live leaderboard.
        if (!Application.isEditor) UnityroomRanking.SendScore(finalScore);

        if (timerBackground != null)
            timerBackground.enabled = false;
        if (timerText != null)
            timerText.gameObject.SetActive(false);
        if (resultSummaryText != null)
        {
            ActionCount counts = ActionCount.Instance;
            resultSummaryText.text = $"RESULT\nSCORE  {finalScore}     BEST  {bestScore}\n\n墓破壊  {(counts != null ? counts.breakCount : 0)}\nデコレーション  {(counts != null ? counts.decoCount : 0)}\n成仏  {(counts != null ? counts.killEnemy : 0)}";
            if (_countResult != null)
            {
                var labels = _countResult.GetComponentsInChildren<UnityEngine.UI.Text>(true);
                if (labels.Length > 0) resultSummaryText.font = labels[0].font;
            }
            resultSummaryText.resizeTextForBestFit = true;
            resultSummaryText.resizeTextMinSize = 22; resultSummaryText.resizeTextMaxSize = 40;
        }
        if (resultBackground != null && resultBackgroundSprite != null)
            resultBackground.sprite = resultBackgroundSprite;
        if (resultPanel != null)
        {
            var canvas = resultPanel.GetComponentInParent<Canvas>();
            if (canvas != null) { canvas.enabled = true; canvas.sortingOrder = 200; }
            resultPanel.transform.SetAsLastSibling();
            resultPanel.SetActive(true);
            StartCoroutine(RevealResult());
        }
    }

    private IEnumerator RevealResult()
    {
        if (resultPanel.GetComponent<ResultCharmPresentation>() == null)
        {
            if (resultSummaryText != null) resultSummaryText.gameObject.SetActive(false);
            var counts = ActionCount.Instance;
            resultPanel.AddComponent<ResultCharmPresentation>().Build(
                entranceCountFrame != null ? entranceCountFrame : resultBackgroundSprite,
                worldFinale != null ? worldFinale.iconSprites : null, finalScore,bestScore,
                new[] { counts != null ? counts.breakCount : 0, counts != null ? counts.decoCount : 0, counts != null ? counts.killEnemy : 0 });
        }
        RectTransform rect = resultPanel.GetComponent<RectTransform>();
        CanvasGroup group = resultPanel.GetComponent<CanvasGroup>();
        if (group == null) group = resultPanel.AddComponent<CanvasGroup>();
        group.interactable = group.blocksRaycasts = false;
        rect.pivot = Vector2.one * .5f;
        float elapsed = 0;
        while (elapsed < .4f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / .4f);
            float scale = t < .75f ? Mathf.Lerp(.05f,1.04f,1-Mathf.Pow(1-t/.75f,3))
                : Mathf.Lerp(1.04f,1,Mathf.SmoothStep(0,1,(t-.75f)/.25f));
            rect.localScale = Vector3.one * scale;
            group.alpha = Mathf.Clamp01(t * 5);
            yield return null;
        }
        rect.localScale = Vector3.one; group.alpha = 1;
        group.interactable = group.blocksRaycasts = true;
        scoreShown = true;
        GamepadMenuNavigation.SelectFirst(resultPanel);
    }

    public void PlayAgain()
    {
        if (SceneLoader.instance != null)
            SceneLoader.instance.SceneChange("GameScene");
    }

    public void BackToTitle()
    {
        if (SceneLoader.instance != null)
            SceneLoader.instance.SceneChange("TitleScene");
    }

    private void UpdateTimerDisplay()
    {
        if (timerText == null)
            return;

        timerText.text = FormatTime(remainingTime);
        timerText.color = remainingTime <= warningSeconds ? Color.red : Color.white;

        if (timerBackground != null && timerBackgroundSprite != null)
            timerBackground.sprite = timerBackgroundSprite;
    }

    private static string FormatTime(float seconds)
    {
        int totalSeconds = Mathf.CeilToInt(seconds);
        return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }

    private void OnScoreAdded(int _)
    {
        UpdateScoreDisplay();
    }

    private void UpdateScoreDisplay()
    {
        if (scoreText != null)
            scoreText.text = $"SCORE  {(player != null ? player.Score : 0)}";
    }

    private void OnDisable()
    {
        if (timeUp)
            Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        if (player != null)
            player.ScoreAdded -= OnScoreAdded;
    }
}
