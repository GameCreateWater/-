using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>開始時に1個生成し、終盤ほど短い間隔でランダムアイテムを生成します。</summary>
public sealed class RandomDecoItemSpawner : MonoBehaviour
{
    [SerializeField] private DecoItemTable decoItemTable;
    [SerializeField] private Transform spawnPoint;

    // AI-ASSISTED START: 抽選に使う演出段階の参照先です。未設定ならシーンから取得します。
    [SerializeField] private DecorationBgmController decorationBgmController;
    // AI-ASSISTED END

    [Header("Spawn Pace")]
    [FormerlySerializedAs("maximumSpawnInterval")]
    [SerializeField, Min(0.1f)] private float initialSpawnInterval = 20f;
    [FormerlySerializedAs("minimumSpawnInterval")]
    [SerializeField, Min(0.1f)] private float finalSpawnInterval = 5f;
    [SerializeField, Range(0f, 0.5f)] private float intervalVariation = 0.15f;
    [Header("初期生成回数"), SerializeField] private int spawnCount;

    private GameTimer gameTimer;

    private void Start()
    {
        gameTimer = FindFirstObjectByType<GameTimer>();
        for (int i = 0; i < spawnCount; i++)
        {
            SpawnRandomItem();
        }
        StartCoroutine(SpawnLoop());
    }

    private IEnumerator SpawnLoop()
    {
        while (gameTimer == null || !gameTimer.IsResultActive)
        {
            float progress = gameTimer != null ? gameTimer.ElapsedRatio : 0f;
            float interval = Mathf.Lerp(
                Mathf.Max(0.1f, initialSpawnInterval),
                Mathf.Max(0.1f, finalSpawnInterval),
                progress);
            interval *= Random.Range(1f - intervalVariation, 1f + intervalVariation);

            yield return new WaitForSeconds(Mathf.Max(0.1f, interval));

            if (gameTimer == null)
                gameTimer = FindFirstObjectByType<GameTimer>();
            if (gameTimer != null && gameTimer.IsResultActive)
                yield break;

            SpawnRandomItem();
        }
    }

    public GameObject SpawnRandomItem()
    {
        // AI-ASSISTED START: 現在の段階の重みに基づいて生成対象を選びます。
        if (!TrySelectWeightedPrefab(out GameObject prefab))
        {
            Debug.LogWarning("生成可能なアイテムがないか、現在の段階の重みの合計が0です。", this);
            return null;
        }
        // AI-ASSISTED END

        Transform target = spawnPoint != null ? spawnPoint : transform;
        return Instantiate(prefab, target.position, target.rotation);
    }

    // AI-ASSISTED START: ユーザー提案の累積重みによる抽選を実装します。
    private bool TrySelectWeightedPrefab(out GameObject prefab)
    {
        prefab = null;
        if (decoItemTable == null)
            return false;

        if (decorationBgmController == null)
            decorationBgmController = FindFirstObjectByType<DecorationBgmController>();
        DecorationBgmController.GameMode mode = decorationBgmController != null
            ? decorationBgmController.CurrentMode
            : DecorationBgmController.GameMode.Nomal;

        // 同じ段階の重みを合計します。doubleで加算し、大きなfloat値の合計にも対応します。
        double totalWeight = 0d;
        foreach (DecoItemEntry entry in decoItemTable.Entries)
        {
            if (entry != null && entry.Prefab != null)
                totalWeight += entry.GetSpawnWeight(mode);
        }
        if (totalWeight <= 0d)
            return false;

        // 整数版Rangeの上限除外を利用し、0以上・合計未満の小数を作ります。
        const int randomSteps = 1 << 24;
        double roll = Random.Range(0, randomSteps) / (double)randomSteps * totalWeight;
        double cumulativeWeight = 0d;
        GameObject lastValidPrefab = null;
        foreach (DecoItemEntry entry in decoItemTable.Entries)
        {
            if (entry == null || entry.Prefab == null)
                continue;
            float weight = entry.GetSpawnWeight(mode);
            if (weight <= 0f)
                continue;

            lastValidPrefab = entry.Prefab;
            cumulativeWeight += weight;
            if (roll < cumulativeWeight)
            {
                prefab = entry.Prefab;
                return true;
            }
        }

        // 浮動小数点の丸めで末尾に到達した場合も、重みが正のアイテムだけを返します。
        prefab = lastValidPrefab;
        return prefab != null;
    }
    // AI-ASSISTED END
}
