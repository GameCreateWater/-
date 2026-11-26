using UnityEngine;

/// <summary>
/// 投げて墓へ取り付ける特殊なItemです。
/// 墓を物理的に壊さず、EnemyTypeを変更して敵生成とスコア獲得を成立させます。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class DecoItem : MonoBehaviour
{
    [SerializeField] private EnemyType enemyType = EnemyType.halloween;
    [SerializeField, Min(0f)] private float surfaceOffset = 0.15f;
    [Header("Lifetime")]
    [SerializeField, Min(0f)] private float untouchedLifetime = 45f;
    [SerializeField, Min(0f)] private float touchedLifetime = 30f;

    public bool used;
    private bool hasBeenThrown;
    private bool hasBeenTouched;
    private float spawnedAt;
    private float lastTouchedAt;
    private Renderer[] expiryRenderers;
    public float RemainingLifetime => used ? float.PositiveInfinity
        : (hasBeenTouched ? lastTouchedAt+touchedLifetime : spawnedAt+untouchedLifetime)-Time.time;


    private void Awake()
    {
        spawnedAt = Time.time;
        expiryRenderers = GetComponentsInChildren<Renderer>();
    }

    private void Update()
    {
        // 寿命は変えず、消える直前の3秒だけ短く点滅させて予告する。
        bool blink=!used && RemainingLifetime<3f && Mathf.Repeat(Time.time,.4f)>.28f;
        foreach(var renderer in expiryRenderers) if(renderer!=null)renderer.forceRenderingOff=blink;
        // 墓に固定されたデコは、アイテムの寿命では削除しません。
        if (!used)
        {
            float expiresAt = hasBeenTouched
                ? lastTouchedAt + touchedLifetime
                : spawnedAt + untouchedLifetime;
            if (Time.time >= expiresAt)
                Destroy(gameObject);
        }
    }

    /// <summary>プレイヤーがアイテムを掴んだ、または手放した時刻を記録します。</summary>
    public void MarkPlayerTouched()
    {
        hasBeenTouched = true;
        lastTouchedAt = Time.time;
    }

    /// <summary>プレイヤーが投げた後だけ、墓への接着を許可します。</summary>
    public void MarkThrownByPlayer()
    {
        MarkPlayerTouched();
        hasBeenThrown = true;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (used || !hasBeenThrown)
            return;

        // BreakableObjectPartが付いた「壊れるオブジェクト」への衝突だけを装着対象にします。
        BreakableObjectPart breakablePart = collision.collider.GetComponent<BreakableObjectPart>();
        DecorationOnlyPart decorationOnlyPart = collision.collider.GetComponent<DecorationOnlyPart>();
        BreakableEnemyContainer owner = breakablePart != null
            ? breakablePart.Owner
            : decorationOnlyPart != null
                ? decorationOnlyPart.Owner
                : null;
        if (owner == null)
            return;

        // 接触点から少し面の外側へずらし、デコが墓の内部へ埋まりすぎないようにします。
        ContactPoint contact = collision.GetContact(0);
        Vector3 attachmentPosition = contact.point + contact.normal * surfaceOffset;

        // AI-ASSISTED START: 壊れる部分への接触は、壊れない下部への装着に切り替えます。
        Vector3 attachmentNormal = contact.normal;
        Transform attachmentParent = null;
        if (breakablePart != null && decorationOnlyPart == null &&
            !owner.TryGetStableDecorationAttachment(
                contact.point, surfaceOffset,
                out attachmentPosition, out attachmentNormal, out attachmentParent))
            return;

        // 墓側へtype、接触位置、面の向きを渡し、成立した場合だけデコを固定します。
        if (!owner.ApplyDecoration(
                enemyType,
                transform,
                attachmentPosition,
                attachmentNormal,
                attachmentParent))
            return;
        // AI-ASSISTED END

        used = true;
        Rigidbody body = GetComponent<Rigidbody>();
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.useGravity = false;
        body.isKinematic = true;
        body.detectCollisions = false;

        // 取り付け後にプレイヤーが再び拾わないよう、Colliderを無効化します。
        foreach (Collider itemCollider in GetComponentsInChildren<Collider>())
            itemCollider.enabled = false;
    }
}
