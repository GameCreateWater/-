using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 敵入りコンテナに共通する処理を持つ親クラスです。
/// 派生クラス側では破壊条件や演出だけを実装し、成功時に共通メソッドを呼びます。
/// </summary>
public abstract class EnemyContainerBase : MonoBehaviour
{
    [Header("Enemy Selection")]
    [SerializeField] private EnemySpawnTable spawnTable;
    [SerializeField] private EnemyType enemyType = EnemyType.surfer;
    [SerializeField] private Vector2Int enemySpawnCountRange = new(1, 3);

    [Header("デコレーション時に幽霊を生成する")]
    [SerializeField] private bool spawnEnemyOnDecoration = true;

    [Header("Common Reward")]
    [SerializeField, Min(0)] private int scoreReward = 100;
    private readonly Dictionary<EnemyType, int> decorationCounts = new();
    private readonly Dictionary<EnemyType, int> lastAttachedOrders = new();
    private readonly List<SpawnedEnemyAppearance> spawnedEnemies = new();
    private int attachmentOrder;
    private int enemyLevel = 1;
    private bool hasSpawnedFromDecoration;

    [Header("デコアイテムが移動する場所")]
    [SerializeField] private GameObject decoCatchObj;

    //[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]

    /// <summary>
    /// デコのtypeを墓へ反映し、指定ポイントへデコを配置して敵生成とスコア加算を行います。
    /// 墓本体は破壊せず、その場へ残します。
    /// </summary>
    // AI-ASSISTED START: 下部へ移す場合は、その固定先Transformも受け取ります。
    public bool ApplyDecoration(
        EnemyType decorationType,
        Transform decoration,
        Vector3 attachmentPosition,
        Vector3 surfaceNormal,
        Transform attachmentParent = null)
    // AI-ASSISTED END
    {
        // デコの装着数に上限はなく、Transformが有効なら何個でも受け付けます。
        if (decoration == null)
            return false;

        decorationCounts.TryGetValue(decorationType, out int sameTypeCount);
        sameTypeCount++;
        decorationCounts[decorationType] = sameTypeCount;
        lastAttachedOrders[decorationType] = ++attachmentOrder;

        // 最多のtypeを採用し、同数なら最後に装着されたtypeを優先します。
        UpdateDominantEnemyType();

        // AI-ASSISTED START: 指定された固定先と表面の位置・向きを使って装着します。
        Vector3 rotationUp = Mathf.Abs(Vector3.Dot(surfaceNormal, Vector3.up)) > 0.95f
            ? Vector3.forward
            : Vector3.up;
        decoration.SetParent(attachmentParent != null ? attachmentParent : transform, true);
        decoration.SetPositionAndRotation(
            attachmentPosition,
            Quaternion.LookRotation(surfaceNormal, rotationUp));
        // AI-ASSISTED END

        // この墓からすでに出現している敵も、最新のデコ状態へ即座に更新します。
        RefreshSpawnedEnemyAppearances();

        // デコによる敵生成とスコア獲得は、この墓で最初にデコが付いた1回だけです。
        if (!hasSpawnedFromDecoration)
        {
            hasSpawnedFromDecoration = true;
            if (spawnEnemyOnDecoration)
            {
                SpawnEnemyAndAwardScore();
            }
            else
            {
                SpawnEnemyAndAwardScore(false);
            }
        }
        // AI-ASSISTED START: 初回の敵生成とは別に、装着成功ごとにデコ回数を加算します。
        if (ActionCount.Instance != null)
            ActionCount.Instance.decoCount++;
        // AI-ASSISTED END
        return true;
    }

    private void UpdateDominantEnemyType()
    {
        int highestCount = -1;
        int newestOrder = -1;

        foreach (KeyValuePair<EnemyType, int> pair in decorationCounts)
        {
            int order = lastAttachedOrders[pair.Key];
            if (pair.Value > highestCount || pair.Value == highestCount && order > newestOrder)
            {
                enemyType = pair.Key;
                highestCount = pair.Value;
                newestOrder = order;
            }
        }

        // 採用された最多typeの個数を、敵の進化レベルへ変換します。
        enemyLevel = Mathf.Clamp(highestCount, 1, 3);
    }

    /// <summary>
    /// コンテナ位置へ敵を出現させ、同時にプレイヤーへスコアを与えます。
    /// 新しい破壊方法を作る場合も、破壊成功時にこのメソッドだけを呼び出します。
    /// </summary>
    // AI-ASSISTED START: 引数を省略するデコレーション処理では従来どおり敵を生成します。
    protected void SpawnEnemyAndAwardScore(bool spawnEnemy = true)
    // AI-ASSISTED END
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();

        // AI-ASSISTED START: 敵生成OFFなら生成処理を省略し、末尾のスコア加算へ進みます。
        if (spawnEnemy && spawnTable != null && spawnTable.TryGetPrefab(enemyType, out GameObject enemyPrefab))
        // AI-ASSISTED END
        {
            int minimum = Mathf.Max(1, enemySpawnCountRange.x);
            int maximum = Mathf.Max(minimum, enemySpawnCountRange.y);
            int spawnCount = Random.Range(minimum, maximum + 1);

            // 1～3体を墓の周囲へ少しずつずらし、同じ位置で重ならないよう同時生成します。
            for (int i = 0; i < spawnCount; i++)
            {
                Vector2 randomOffset = Random.insideUnitCircle * 1.2f;
                Vector3 spawnPosition = transform.position +
                                        new Vector3(randomOffset.x, 1f, randomOffset.y);
                GameObject releasedEnemy = Instantiate(
                    enemyPrefab,
                    spawnPosition,
                    Quaternion.identity);
                ConfigureEnemyMotions(releasedEnemy, enemyType);

                // 生成元の墓を敵へ記録し、今後のデコ変更通知を受け取れるようにします。
                SpawnedEnemyAppearance appearance =
                    releasedEnemy.GetComponent<SpawnedEnemyAppearance>() ??
                    releasedEnemy.AddComponent<SpawnedEnemyAppearance>();
                appearance.Initialize(this);
                appearance.ApplyAppearance(enemyType, enemyLevel);
                spawnedEnemies.Add(appearance);
            }
        }
        // AI-ASSISTED START: 意図的に生成しない場合はPrefab未設定の警告を出しません。
        else if (spawnEnemy)
        // AI-ASSISTED END
        {
            Debug.LogWarning($"EnemyType '{enemyType}' Lv{enemyLevel} に対応する敵Prefabがありません。", this);
        }

        if (player != null)
            player.AddScore(scoreReward);
    }

    private void RefreshSpawnedEnemyAppearances()
    {
        if (spawnTable == null || !spawnTable.TryGetPrefab(enemyType, out GameObject enemyPrefab))
            return;

        // 倒されて消えた敵を除外し、生存中の敵だけ見た目を更新します。
        for (int i = spawnedEnemies.Count - 1; i >= 0; i--)
        {
            SpawnedEnemyAppearance enemy = spawnedEnemies[i];
            if (enemy == null)
            {
                spawnedEnemies.RemoveAt(i);
                continue;
            }

            if (enemy.CurrentType == enemyType)
            {
                enemy.ApplyAppearance(enemyType, enemyLevel);
                continue;
            }

            Transform previousTransform = enemy.transform;
            GameObject replacement = Instantiate(
                enemyPrefab,
                previousTransform.position,
                previousTransform.rotation);
            ConfigureEnemyMotions(replacement, enemyType);
            SpawnedEnemyAppearance replacementAppearance =
                replacement.GetComponent<SpawnedEnemyAppearance>() ??
                replacement.AddComponent<SpawnedEnemyAppearance>();
            replacementAppearance.Initialize(this);
            replacementAppearance.ApplyAppearance(enemyType, enemyLevel);
            spawnedEnemies[i] = replacementAppearance;
            Destroy(enemy.gameObject);
        }
    }

    private void ConfigureEnemyMotions(GameObject enemy, EnemyType type)
    {
        if (enemy == null || spawnTable == null ||
            !spawnTable.TryGetMotions(type, out Avatar avatar, out AnimationClip walk,
                out AnimationClip attack, out AnimationClip ascend))
            return;

        EnemyMotionPlayer motionPlayer =
            enemy.GetComponent<EnemyMotionPlayer>() ?? enemy.AddComponent<EnemyMotionPlayer>();
        motionPlayer.Configure(avatar, walk, attack, ascend);
    }
}
