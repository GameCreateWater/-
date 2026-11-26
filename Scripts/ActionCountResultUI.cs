using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// AI-ASSISTED START: アクション回数の表示更新とパネル表示を個別に操作します。
public sealed class ActionCountResultUI : MonoBehaviour
{
    [Header("カウント表示先")]
    [SerializeField] private Text breakCountText;
    [SerializeField] private Text decoCountText;
    [SerializeField] private Text killEnemyText;

    [Header("カウントリザルトの切り替わり時間")]
    [SerializeField] private float countResultTime = 5f;

    /// <summary>現在の回数を読み込みます。パネルの表示状態は変更しません。</summary>
    public void RefreshCounts()
    {
        ActionCount counts = ActionCount.Instance;
        // 管理先がない場合は0を表示し、単独でのUI確認にも対応します。
        if (breakCountText != null)
            breakCountText.text = $"墓破壊回数　　　：　{(counts != null ? counts.breakCount : 0)}";
        if (decoCountText != null)
            decoCountText.text = $"デコレーション回数：{(counts != null ? counts.decoCount : 0)}";
        if (killEnemyText != null)
            killEnemyText.text = $"幽霊成仏回数　　　：{(counts != null ? counts.killEnemy : 0)}";
    }

    /// <summary>表示だけを切り替えます。回数の更新はRefreshCountsで別途行います。</summary>
    public void Show()
    {
        gameObject.SetActive(true);
        StartCoroutine(CountResultTime());
        RefreshCounts();
    }

    /// <summary>表示値を維持したままパネルを非表示にします。</summary>
    public void Hide()
    {
        gameObject.SetActive(false);
    }
    // AI-ASSISTED END


    private IEnumerator CountResultTime()
    {
        yield return new WaitForSeconds(countResultTime);
        GetComponent<CountResultAnimation>().StartAnimation();
    }
}

