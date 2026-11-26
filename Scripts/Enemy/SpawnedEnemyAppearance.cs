using UnityEngine;

/// <summary>
/// 敵がどの墓から生成されたかを保持し、墓の現在のデコ状態に合わせて見た目を更新します。
/// AIは維持したまま、対応Prefabのメッシュ・マテリアル・サイズだけを反映します。
/// </summary>
public sealed class SpawnedEnemyAppearance : MonoBehaviour
{
    public EnemyContainerBase SourceContainer { get; private set; }
    public int SourceContainerInstanceId { get; private set; }
    public EnemyType CurrentType { get; private set; }
    public int CurrentLevel { get; private set; }

    public void Initialize(EnemyContainerBase sourceContainer)
    {
        SourceContainer = sourceContainer;
        SourceContainerInstanceId = sourceContainer != null ? sourceContainer.GetInstanceID() : 0;
    }

    public void ApplyAppearance(EnemyType type, int level)
    {
        CurrentType = type;
        CurrentLevel = Mathf.Clamp(level, 1, 3);

        SetPartActive("Hand Appearance", CurrentLevel >= 1);
        SetPartActive("Head Appearance", CurrentLevel >= 2);
        SetPartActive("Body Appearance", CurrentLevel >= 3);

        name = $"Released Enemy ({CurrentType} Lv{CurrentLevel})";
    }

    private void SetPartActive(string partName, bool partVisible)
    {
        Transform partRoot = FindChild(partName);
        if (partRoot == null)
        {
            Debug.LogWarning($"敵 '{name}' に {partName} オブジェクトがありません。", this);
            return;
        }

        partRoot.gameObject.SetActive(partVisible);

        // 敵の種類が変わる場合はEnemyContainerBaseが種類別Prefabへ差し替えます。
        // そのため子の名前で種類を判定せず、このPrefabに入っている見た目を有効化します。
        // 親だけを有効化しても、Prefabで非アクティブ保存された子は戻らないため明示的に切り替えます。
        foreach (Transform visualRoot in partRoot)
            visualRoot.gameObject.SetActive(partVisible);
    }

    private Transform FindChild(string childName)
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child != transform && child.name.Equals(childName, System.StringComparison.OrdinalIgnoreCase))
                return child;
        }

        return null;
    }
}
