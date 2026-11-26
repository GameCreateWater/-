using UnityEngine;

/// <summary>
/// 破壊判定を持たず、デコだけを受け付ける子オブジェクト用コンポーネントです。
/// デコの個数・type・敵参照はOwnerの親コンテナが管理します。
/// </summary>
public sealed class DecorationOnlyPart : MonoBehaviour
{
    public BreakableEnemyContainer Owner { get; private set; }

    public void Configure(BreakableEnemyContainer owner)
    {
        Owner = owner;
    }
}
