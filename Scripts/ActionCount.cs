using UnityEngine;

// AI-ASSISTED START: プレイ中の各アクション回数を単一の管理先へ集計します。
[DefaultExecutionOrder(-100)]
public sealed class ActionCount : MonoBehaviour
{
    public static ActionCount Instance { get; private set; }

    [Header("アクション回数")]
    [Tooltip("墓を破壊した回数です。")]
    public int breakCount;
    [Tooltip("デコレーションを装着した回数です。")]
    public int decoCount;
    [Tooltip("幽霊を成仏させた数です。")]
    public int killEnemy;

    private void Awake()
    {
        // 重複したコンポーネントだけを削除し、既存の管理先を維持します。
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        // シーンを開始するたびに、今回のプレイの回数を0から数えます。
        breakCount = 0;
        decoCount = 0;
        killEnemy = 0;
    }

    private void OnDestroy()
    {
        // シーン終了時に参照を解除し、次のプレイで再登録できるようにします。
        if (Instance == this)
            Instance = null;
    }
}
// AI-ASSISTED END
