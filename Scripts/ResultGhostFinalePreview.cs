using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// AI-ASSISTED START: クラス全体の役割と演出順序の説明。
/// <summary>
/// リザルトのお化け演出を、本編と単独プレビューの両方で制御します。
/// 登場 → 行動アイコンの吸収・巨大化 → 振り上げ → 溜め → 振り下ろし → 暗転の順で進みます。
/// ポーズの計算はResultFinaleMotion、粒子などの演出はResultFinaleEffectsに任せます。
/// </summary>
// AI-ASSISTED END
public sealed class ResultGhostFinalePreview : MonoBehaviour
{
    // AI-ASSISTED START: Inspectorの設定分類と各変数の用途。値と参照名は維持します。
    [Header("プレビュー用の行動回数")]
    // 単独プレビューの初期回数です。本編ではConfigureForGameから実際の回数を受け取ります。
    // graveCount＝墓破壊、decorationCount＝デコレーション、ghostCount＝幽霊成仏。
    [Range(0, 20)] public int graveCount = 12;
    [Range(0, 20)] public int decorationCount = 8;
    [Range(0, 20)] public int ghostCount = 6;
    [Header("吸収・攻撃の演出時間（秒）")]
    // アイコンの出現間隔の基準値。後半ほど間隔を短くする計算に使用します。
    [Min(0.02f)] public float emissionInterval = 0.09f;
    // アイコン1個が出現してから、お化けに到着するまでの時間。
    [Min(0.1f)] public float flightDuration = 1.05f;
    // 全アイコンの吸収完了から、腕を振り上げ始めるまでの時間。
    [Min(0.1f)] public float growthDuration = 0.55f;
    // 腕を振り上げる時間、振り上げた後の溜め、振り下ろす時間。
    [Min(0.1f)] public float liftDuration = 1.25f;
    [Min(0f)] public float anticipationDuration = 0.7f;
    [Min(0.05f)] public float slamDuration = 0.28f;
    [Header("演出用カメラ・お化けの各部位")]
    // 本編ではBeginWorldFinaleでゲームカメラに差し替えます。
    public Camera previewCamera;
    // お化け全体、本体、攻撃する手、待機する手、吸収位置のリングを指定します。
    public Transform ghostRoot, body, strikingHand, idleHand, absorptionRing;
    [Header("お化けのアニメーション")]
    // 待機用と攻撃用のクリップ。タイムラインの時刻に合わせてポーズを再現します。
    public AnimationClip idleClip, attackClip;
    [Header("吸収アイコンの出現位置・画像")]
    // 配列の並びは「墓破壊・デコレーション・幽霊成仏」の順です。
    public Transform[] launchPoints;
    public Sprite[] iconSprites;
    // デコレーションの飛行だけに使う画像。集計のお札はiconSpritesの代表画像を使う。
    public Sprite[] decorationFlightSprites;
    [Header("Growth")]
    [Min(1f)] public float maximumGhostScale = 4.5f;
    [Min(.001f)] public float growthPerAction = .045f;
    [Header("説明・集計を表示するUI")]
    // 演出段階、補足説明、吸収数と倍率、最終集計を表示するテキスト。
    public UnityEngine.UI.Text stageLabel, detailLabel, sizeLabel, scoreLabel;
    // 3種類の回数ラベルと、単独プレビューで回数を調整するスライダー。
    public UnityEngine.UI.Text[] counterLabels;
    public UnityEngine.UI.Slider[] countSliders;
    [Header("暗転・衝撃・吸収進捗のUI")]
    // 黒い暗転画像、衝撃時のフラッシュ画像、吸収率に応じて伸びるゲージ。
    public UnityEngine.UI.Image blackout, impactFlash, progressFill;
    // 最終集計と回数表示の透明度・操作可否をまとめて切り替えます。
    public CanvasGroup scoreGroup, countersGroup;
    [Header("お化けを照らすライト")]
    // アイコンを吸収した瞬間に明るさを増やします。
    public Light ghostLight;
    [Header("本編での配置・登場設定")]
    // 本編の墓場で再生する場合はtrue。単独プレビューの操作UIや座標処理を切り替える。
    public bool inGameWorld;
    // 本編の配置・向きの基準。待機位置やカメラ位置をこの座標系から変換します。
    public Transform stageSpace;
    // 柵の外で待機する位置（stageSpace基準のローカル座標）。
    public Vector3 outsideWaitingPosition = new(0, 3.6f, 19);
    // 柵の外から演出場所へ移動してくる時間（秒）。
    [Min(.2f)] public float entranceDuration = 2.2f;
    // AI-ASSISTED END
    // 試作のローカル座標を、墓場に配置したStage基準のワールド座標へ変換する。
    public Vector3 StagePoint(Vector3 point) => stageSpace != null ? stageSpace.TransformPoint(point) : point;
    public Vector3 StageDirection(Vector3 direction) => stageSpace != null ? stageSpace.TransformDirection(direction) : direction;
    public Quaternion StageRotation => stageSpace != null ? stageSpace.rotation : Quaternion.identity;
    public Vector3 StageLocalPoint(Vector3 point) => stageSpace != null ? stageSpace.InverseTransformPoint(point) : point;
    public Vector3 FramingPosition => StagePoint(new Vector3(0, 2.8f, -1));
    public Vector3 IdleFocus => StagePoint(new Vector3(0, 2.32f, 5));
    public Vector3 EntranceLookPoint => StagePoint(outsideWaitingPosition) + Vector3.up * .65f;
    public Vector3 ArrivalFocus => ghostRoot.position + Vector3.up * .6f;

    public string Stage { get; private set; }
    public int AbsorbedCount { get; private set; }
    public float CurrentTime => elapsed;
    public float CurrentGhostScale => ghostRoot.localScale.x;
    public bool Paused { get; private set; }
    public float Duration => ImpactTime + 2.5f;
    public float CollectionEnd => tokens.Count == 0 ? 1.2f : tokens[tokens.Count - 1].start + flightDuration;
    public int TokenCount => tokens.Count;
    public float TokenStart(int index) => tokens[index].start;
    public int TokenKind(int index) => tokens[index].kind;
    public float LiftStart => CollectionEnd + growthDuration;
    public float ImpactTime => LiftStart + liftDuration + anticipationDuration + slamDuration;

    // AI-ASSISTED START: 吸収アイコンの内部データの説明。
    // 画面上を飛ぶアイコン1個の情報です。kindは行動の種類、startは出現時刻。
    // weightはその1個が表す行動回数で、表示数を抑えても実際の合計回数を保持します。
    // AI-ASSISTED END
    private sealed class Token
    {
        public Transform transform;
        public SpriteRenderer renderer;
        public int kind;
        public float start;
        public int weight = 1;
    }
    private readonly List<Token> tokens = new();
    private readonly int[] sampleCounts = new int[3];
    private readonly Color[] colors = { new(0.25f, 0.8f, 1f), new(1f, 0.65f, 0.2f), new(1f, 0.4f, 0.65f) };
    private readonly string[] countNames = { "墓破壊", "デコレーション", "幽霊成仏" };
    // AI-ASSISTED START: エフェクト参照の設定見出し。
    [Header("粒子・光などの追加エフェクト")]
    // 吸収や攻撃に合わせたエフェクトを担当するコンポーネント。
    public ResultFinaleEffects effects;
    // AI-ASSISTED END
    private ResultFinaleMotion motion;
    public float ArmLengthError => motion?.ArmLengthError ?? 0;
    public float ElbowBend => motion?.ElbowBend ?? 0;
    private float elapsed;
    private bool initialized, priorBackground;
    private CanvasGroup headerGroup;
    private SpriteRenderer[] sourceEmblems;
    private Font previewFont;
    private Canvas presentationCanvas;
    private bool gameplay, completionSent;
    private bool worldStarted;
    private bool entering;
    private GameObject entranceSign;
    private ParticleSystem entranceParticles;
    private Light entranceLight;
    // AI-ASSISTED START: 待機・登場・本編開始を担当するクラスを必要時に生成します。
    private ResultGhost resultGhost;
    private ResultGhost Ghost => resultGhost ??= new ResultGhost(this);
    // AI-ASSISTED END
    private System.Action onImpactComplete;
    public int TotalActionCount => sampleCounts[0] + sampleCounts[1] + sampleCounts[2];

    // AI-ASSISTED START: 本編との接続方法の説明。
    /// <summary>本編の行動回数と、攻撃後に結果表示へ進むためのコールバックを設定します。</summary>
    // AI-ASSISTED END
    // ゲーム中の実際の行動回数と、天罰後に結果を開く通知先を受け取る。
    public void ConfigureForGame(int graves, int decorations, int ghosts, System.Action completed)
    {
        gameplay = true;
        graveCount = Mathf.Max(0, graves); decorationCount = Mathf.Max(0, decorations); ghostCount = Mathf.Max(0, ghosts);
        onImpactComplete = completed;
    }

    // 本編では待機状態に入り、単独試作では操作UIと仮の回数で再生を開始する。
    private void Start()
    {
        priorBackground = Application.runInBackground;
        if (!inGameWorld) Application.runInBackground = true;
        initialized = true;
        presentationCanvas = stageLabel.GetComponentInParent<Canvas>(true);
        headerGroup = stageLabel.transform.parent.GetComponent<CanvasGroup>();
        if (headerGroup == null) headerGroup = stageLabel.transform.parent.gameObject.AddComponent<CanvasGroup>();
        sourceEmblems = new SpriteRenderer[3];
        for (int i=0;i<3;i++) sourceEmblems[i] = GameObject.Find($"Result Emblem {i}")?.GetComponent<SpriteRenderer>();
        // Preview-only OS font avoids adding a large font asset to the game.
        previewFont = GameUiTheme.Font;
        foreach (UnityEngine.UI.Text label in presentationCanvas.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            label.font = previewFont;
        for (int i = 0; i < countSliders.Length; i++)
        {
            int kind = i;
            countSliders[i].onValueChanged.AddListener(_ => UpdateCountLabel(kind));
        }
        if (inGameWorld) gameplay = true;
        if (!inGameWorld)
        {
            motion = new ResultFinaleMotion(this);
            if (effects != null) effects.Initialize(this);
        }
        if (gameplay)
        {
            headerGroup.gameObject.SetActive(false);
            scoreGroup.gameObject.SetActive(false);
            presentationCanvas.transform.Find("Playback Toolbar")?.gameObject.SetActive(false);
            foreach (var slider in countSliders) slider.gameObject.SetActive(false);
        }
        else SetSampleCounts(graveCount, decorationCount, ghostCount);
        if (inGameWorld)
        {
            countersGroup.gameObject.SetActive(false);
            presentationCanvas.enabled = false;
            foreach (var emblem in sourceEmblems) if (emblem != null) emblem.enabled = false;
            foreach (var light in stageSpace.GetComponentsInChildren<Light>(true)) light.enabled = false;
            ghostLight.enabled = true; ghostLight.intensity = .8f;
            IdleInWorld();
            return;
        }
        Replay();
    }

    // AI-ASSISTED START: 既存の待機処理の呼び出し口を保ち、実処理をResultGhostへ渡します。
    private void IdleInWorld()
    {
        Ghost.IdleInWorld();
    }
    // AI-ASSISTED END

    // 終了後の予兆として、柵の向こうに光と粒子を生成する。
    public void PrepareEntrance()
    {
        entering = true;
        entranceSign = new GameObject("Ghost beyond the fence");
        entranceSign.transform.SetParent(stageSpace, false);
        entranceSign.transform.position = EntranceLookPoint;
        entranceLight = entranceSign.AddComponent<Light>();
        entranceLight.type = LightType.Point; entranceLight.range = 12;
        entranceLight.color = new Color(.35f,.4f,1); entranceLight.intensity = 4;
        if (effects == null || effects.particleMaterial == null) return;
        entranceParticles = entranceSign.AddComponent<ParticleSystem>();
        entranceParticles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = entranceParticles.main;
        main.useUnscaledTime = true; main.startLifetime = .7f;
        main.startSize = new ParticleSystem.MinMaxCurve(.08f,.22f);
        main.startSpeed = .3f; main.maxParticles = 40;
        main.startColor = new Color(.4f,.55f,1,.7f);
        var shape = entranceParticles.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .45f;
        var emission = entranceParticles.emission; emission.rateOverTime = 35;
        entranceParticles.GetComponent<ParticleSystemRenderer>().sharedMaterial = effects.particleMaterial;
        entranceParticles.Play();
    }

    // AI-ASSISTED START: GameTimerの呼び出し口を維持し、登場制御を委譲します。
    /// <summary>進行率と、このクラスが生成した予兆の参照をResultGhostへ渡します。</summary>
    public void SampleEntrance(float progress)
    {
        Ghost.SampleEntrance(progress, entranceLight, entranceParticles);
    }
    // AI-ASSISTED END

    // AI-ASSISTED START: ResultGhostから登場用リソースを片付けられるようにします。
    internal void FinishEntrance()
    {
        // AI-ASSISTED START: 登場演出の後片付け。
        // 柵の外に生成した予兆の光と粒子を、親オブジェクトごと片付けます。
        // AI-ASSISTED END
        entering = false;
        if (entranceSign != null) { entranceSign.SetActive(false); Destroy(entranceSign); }
    }
    // AI-ASSISTED END

    // AI-ASSISTED START: 本編開始を委譲し、所有元の内部状態は専用メソッドで更新します。
    // GameTimerからの既存の呼び出し方法を保ちます。
    public void BeginWorldFinale(Camera camera, int graves, int decorations, int ghosts, System.Action completed)
    {
        Ghost.BeginWorldFinale(camera, graves, decorations, ghosts, completed);
    }

    // ResultGhostが生成したモーションを受け取り、演出更新と状態取得に使います。
    internal void SetWorldFinaleMotion(ResultFinaleMotion worldMotion)
    {
        motion = worldMotion;
    }

    // このクラスが管理するUIを表示し、Updateで進行するタイムラインを開始します。
    internal void ActivateWorldFinale()
    {
        presentationCanvas.enabled = true;
        foreach (var emblem in sourceEmblems) if (emblem != null) emblem.enabled = true;
        worldStarted = true;
        Replay();
    }
    // AI-ASSISTED END

    public void SetSampleCounts(int graves, int decorations, int ghosts)
    {
        // AI-ASSISTED START: プレビューの回数入力の説明。
        // 試作用の回数を0〜20へ制限し、変更通知を再発生させずスライダーと表示を同期します。
        // AI-ASSISTED END
        graveCount = Mathf.Clamp(graves, 0, 20);
        decorationCount = Mathf.Clamp(decorations, 0, 20);
        ghostCount = Mathf.Clamp(ghosts, 0, 20);
        int[] counts = { graveCount, decorationCount, ghostCount };
        for (int i = 0; i < 3; i++)
        {
            countSliders[i].SetValueWithoutNotify(counts[i]);
            UpdateCountLabel(i);
        }
    }

    private void UpdateCountLabel(int kind)
    {
        counterLabels[kind].text = $"{countNames[kind]}  {Mathf.RoundToInt(countSliders[kind].value):00}";
    }

    // 前回のアイコンを片付けて再生成し、吸収から殴打までの共通タイムラインを初期化する。
    public void Replay()
    {
        if (!initialized) return;
        foreach (Token token in tokens)
        {
            token.transform.gameObject.SetActive(false);
            Destroy(token.transform.gameObject);
        }
        tokens.Clear();
        if (gameplay)
        {
            sampleCounts[0] = graveCount; sampleCounts[1] = decorationCount; sampleCounts[2] = ghostCount;
            for (int i = 0; i < 3; i++) counterLabels[i].text = $"{countNames[i]}  {sampleCounts[i]}";
        }
        else for (int i = 0; i < 3; i++) sampleCounts[i] = Mathf.RoundToInt(countSliders[i].value);
        graveCount = sampleCounts[0]; decorationCount = sampleCounts[1]; ghostCount = sampleCounts[2];
        // AI-ASSISTED START: 吸収アイコンの生成順序の説明。
        // 墓・デコ・成仏を1個ずつ交互に生成し、特定の種類だけが先に流れないようにします。
        // 各種類の表示は最大20個に抑え、超過分はアイコンのweightで集計します。
        // AI-ASSISTED END
        for (int row = 0; row < 20; row++)
            for (int kind = 0; kind < 3; kind++)
                if (row < sampleCounts[kind])
                {
                    GameObject go = new($"Result icon {tokens.Count + 1}");
                    go.transform.SetParent(transform, false);
                    SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
                    renderer.sprite = kind == 1 && decorationFlightSprites != null && decorationFlightSprites.Length > 0
                        ? decorationFlightSprites[row % decorationFlightSprites.Length] : iconSprites[kind];
                    if(effects!=null && effects.iconMaterial!=null)renderer.sharedMaterial=effects.iconMaterial;
                    renderer.color = Color.Lerp(colors[kind], Color.white, 0.55f);
                    renderer.sortingOrder = 5;
                    int visualCount = Mathf.Min(20, sampleCounts[kind]);
                    // 大量の行動を少数の表示アイコンにまとめても、この重みで実際の吸収回数を保つ。
                    int weight = (int)((long)(row + 1) * sampleCounts[kind] / visualCount)
                        - (int)((long)row * sampleCounts[kind] / visualCount);
                    tokens.Add(new Token { transform = go.transform, renderer = renderer, kind = kind, weight = weight });
                }
        // AI-ASSISTED START: 吸収開始時刻の計算の説明。
        // 開始1.2秒後から出現させ、後半ほど間隔を詰めます。この時刻を吸収完了判定にも使います。
        // AI-ASSISTED END
        for (int i = 0; i < tokens.Count; i++)
            tokens[i].start = 1.2f + emissionInterval * (1.65f * i - .55f * i * i / Mathf.Max(1, tokens.Count - 1));
        elapsed = 0f;
        completionSent = false;
        Paused = false;
        EvaluateAt(0f);
    }

    public void TogglePause() => Paused = !Paused;

    private void Update()
    {
        // AI-ASSISTED START: 再生制御と本編への完了通知の説明。
        // 本編は登場完了まで待機します。単独プレビューのみRキーで再生し直し、Spaceで一時停止します。
        // Time.timeScaleが0でも進行し、攻撃が当たって1秒後に結果表示への通知を一度だけ送ります。
        // AI-ASSISTED END
        if (inGameWorld && !worldStarted) { if (!entering) IdleInWorld(); return; }
        if (!gameplay && Keyboard.current != null)
        {
            if (Keyboard.current.rKey.wasPressedThisFrame) Replay();
            if (Keyboard.current.spaceKey.wasPressedThisFrame) TogglePause();
        }
        if (!Paused) elapsed = Mathf.Min(Duration, elapsed + Time.unscaledDeltaTime);
        EvaluateAt(elapsed);
        if (gameplay && !completionSent && elapsed >= ImpactTime + 1f)
        {
            completionSent = true;
            onImpactComplete?.Invoke();
        }
    }

    // AI-ASSISTED START: プレビューの時刻指定機能の説明。
    /// <summary>再生中と同じ計算を使って、指定時刻のポーズと表示を確認します。</summary>
    // AI-ASSISTED END
    // 指定時刻の見た目を再現して一時停止する。演出の途中を確認するための機能。
    public void Seek(float seconds)
    {
        Paused = true;
        elapsed = Mathf.Clamp(seconds, 0f, Duration);
        EvaluateAt(elapsed);
    }

    // 指定時刻から吸収数・サイズ・ポーズ・エフェクト・UIをまとめて再計算する。
    private void EvaluateAt(float time)
    {
        int absorbed = 0;
        float visualAbsorbed = 0;
        float pulse = 0f;
        foreach (Token token in tokens)
        {
            float sinceArrival = time - token.start - flightDuration;
            visualAbsorbed += token.weight * Smooth(sinceArrival / .18f);
            if (sinceArrival >= 0f)
            {
                absorbed += token.weight;
                pulse += Mathf.Exp(-sinceArrival * 12f) * 0.035f;
            }
        }
        AbsorbedCount = absorbed;
        // 総回数に応じた成長量を最後の吸収まで配分し、途中で上限に張り付かせない。
        float progress = TotalActionCount > 0 ? Mathf.Clamp01(visualAbsorbed / TotalActionCount) : 0;
        float growth = Mathf.Min(TotalActionCount * growthPerAction, Mathf.Max(0,maximumGhostScale-1));
        float scale = (inGameWorld ? Mathf.Lerp(.65f, 1, Smooth(time / .8f)) : 1)
            + growth * progress * (.7f + .3f * progress);
        motion.Evaluate(time, scale, pulse);
        float slamStart = ImpactTime - slamDuration;
        Vector3 target = ghostRoot.TransformPoint(new Vector3(0f, -0.05f, -0.75f));
        if (inGameWorld)
        {
            // Spawn in front of the ending camera, with room for the full icon and its swirl.
            // カメラと同じ奥行きで出現させると見切れるため、吸収点より手前の画面内へ置く。
            float depth = Mathf.Max(3f,previewCamera.WorldToViewportPoint(target).z*.65f);
            for (int i = 0; i < launchPoints.Length; i++)
                launchPoints[i].position = previewCamera.ViewportToWorldPoint(new Vector3(.22f+i*.28f,.24f,depth));
        }
        foreach (Token token in tokens)
        {
            float u = (time - token.start) / flightDuration;
            token.transform.gameObject.SetActive(u >= 0f && u < 1f);
            if (u < 0f || u >= 1f) continue;
            Vector3 start = launchPoints[token.kind].position;
            token.transform.position = ResultFinaleEffects.Flight(start, target, token.kind, u, StageRotation);
            float tilt=Mathf.Sin(u*Mathf.PI*2)*3f + Mathf.SmoothStep(0,1,Mathf.Clamp01((u-.85f)/.15f))*18f;
            token.transform.rotation = previewCamera.transform.rotation * Quaternion.Euler(0, 0, tilt);
            Vector3 iconSize = token.renderer.sprite != null ? token.renderer.sprite.bounds.size : Vector3.one;
            // 墓場内では縦長の靴下なども長辺を基準に揃え、巨大な表示になるのを防ぐ。
            float extent = inGameWorld ? Mathf.Max(iconSize.x,iconSize.y) : iconSize.x;
            token.transform.localScale = Vector3.one * (0.85f / Mathf.Max(extent, 0.01f)) * Mathf.Lerp(1f, 0.25f, Mathf.Pow(u, 3));
        }

        if (effects != null) effects.Evaluate(time, target, scale, pulse, tokens.Count);
        absorptionRing.position = target;
        absorptionRing.localScale = Vector3.one * (0.5f + Mathf.Min(pulse * 10f, 0.5f));
        absorptionRing.gameObject.SetActive(time >= 1.2f && time < CollectionEnd && tokens.Count > 0);
        ghostLight.intensity = 1.2f + pulse * 16f;
        sizeLabel.text = $"吸収  {absorbed:00} / {TotalActionCount:00}     お化け  ×{scale:0.00}";
        float ratio = TotalActionCount > 0 ? (float)absorbed / TotalActionCount : 0f;
        progressFill.rectTransform.anchorMax = new Vector2(ratio, 1f);
        progressFill.rectTransform.offsetMin = progressFill.rectTransform.offsetMax = Vector2.zero;
        progressFill.enabled = ratio > 0f;
        // AI-ASSISTED START: 衝撃後の画面切り替えの説明。
        // 衝撃のフラッシュから暗転へ進めます。本編の結果画面は完了通知先で開くため、
        // ここでscoreGroupを表示するのは単独プレビューの場合だけです。
        // AI-ASSISTED END
        float afterImpact = time - ImpactTime;
        SetAlpha(impactFlash, afterImpact >= 0 ? Mathf.Clamp01(1f - afterImpact / 0.13f) * 0.82f : 0f);
        SetAlpha(blackout, Mathf.Clamp01((afterImpact - 0.26f) / 0.45f));
        scoreGroup.alpha = gameplay ? 0 : Mathf.Clamp01((afterImpact - 1f) / 0.5f);
        scoreGroup.interactable = scoreGroup.blocksRaycasts = scoreGroup.alpha > 0.9f;
        countersGroup.alpha = Mathf.Max(1f - Mathf.Clamp01((time - CollectionEnd) / 0.5f), scoreGroup.alpha);
        countersGroup.interactable = countersGroup.blocksRaycasts = countersGroup.alpha > 0.9f;
        headerGroup.alpha = 1f-Mathf.Clamp01((time-CollectionEnd)/growthDuration);
        foreach (var emblem in sourceEmblems)
            if (emblem != null) { var c=emblem.color; c.a=headerGroup.alpha; emblem.color=c; }
        scoreLabel.text = $"仕返し完了！\n\n吸収した行動  {TotalActionCount} 回\nお化けの大きさ  ×{scale:0.00}\n\n墓 {sampleCounts[0]}   ／   デコレーション {sampleCounts[1]}   ／   成仏 {sampleCounts[2]}";
        if (time < 1.2f) SetStage("01  リザルト", "暴れた分だけ、仕返しが大きくなる。");
        else if (time < CollectionEnd) SetStage("02  吸収・巨大化", "３種類の行動が、お化けの力に変わっていく。");
        else if (time < LiftStart) SetStage("03  巨大化", "力が満ちていく……");
        else if (time < LiftStart + liftDuration) SetStage("03  振り上げ", "……あれ、こっちを見てる？");
        else if (time < slamStart) SetStage("04  溜め", "来る……！");
        else if (time < ImpactTime) SetStage("05  振り下ろし", "");
        else SetStage("06  インパクト → 暗転", "");
    }

    private void SetStage(string label, string detail)
    {
        Stage = label;
        stageLabel.text = label;
        detailLabel.text = detail;
    }
    private static float Smooth(float t) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t));
    private static void SetAlpha(UnityEngine.UI.Image image, float alpha)
    {
        Color color = image.color; color.a = alpha; image.color = color;
    }
    private void OnDestroy()
    {
        // AI-ASSISTED START: 一時設定と生成リソースの後片付け。
        // バックグラウンド実行設定を開始前に戻し、実行時に用意したフォントを解放します。
        // AI-ASSISTED END
        if (initialized) Application.runInBackground = priorBackground;
        // 同梱フォントは共有アセットなので、演出終了時に破棄しない。
    }
}
