using UnityEngine;

/// <summary>
/// 子の「壊れるオブジェクト」に付ける当たり判定中継コンポーネントです。
/// 破壊判定とデコ装着を親のBreakableEnemyContainerへ通知します。
/// </summary>
public sealed class BreakableObjectPart : MonoBehaviour
{
    public BreakableEnemyContainer Owner { get; private set; }

    public void Configure(BreakableEnemyContainer owner)
    {
        Owner = owner;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (Owner != null)
            Owner.HandleBreakableCollision(collision);
    }
}
