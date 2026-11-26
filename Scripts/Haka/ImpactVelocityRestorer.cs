using UnityEngine;

/// <summary>
/// 壊せるオブジェクトへ当たる直前のItem速度を短時間だけ維持し、反射を防ぎます。
/// 役目を終えたら、このコンポーネントだけを自動削除します。
/// </summary>
public sealed class ImpactVelocityRestorer : MonoBehaviour
{
    private Rigidbody targetBody;
    private Vector3 preservedVelocity;
    private int remainingFixedFrames;

    public void Initialize(Rigidbody body, Vector3 velocity, int fixedFrames = 2)
    {
        targetBody = body;
        preservedVelocity = velocity;
        remainingFixedFrames = Mathf.Max(1, fixedFrames);
    }

    private void FixedUpdate()
    {
        if (targetBody == null)
        {
            Destroy(this);
            return;
        }

        // 衝突解決で逆向きになった速度を、衝突前の進行方向へ戻します。
        targetBody.linearVelocity = preservedVelocity;
        remainingFixedFrames--;
        if (remainingFixedFrames <= 0)
            Destroy(this);
    }
}
