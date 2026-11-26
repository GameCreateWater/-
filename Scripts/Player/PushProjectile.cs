using UnityEngine;

/// <summary>
/// プレイヤーの視点方向へ進む、透明な球形の押し出し判定です。
/// Rigidbodyを持つ物体に当たると衝撃を与え、最大距離まで進むと自動消滅します。
/// </summary>
public sealed class PushProjectile : MonoBehaviour
{
    private Vector3 direction;
    private float speed;
    private float force;
    private float upwardBoost;
    private float remainingDistance;
    private Vector3 previousPosition;

    /// <summary>指定位置に押し出し判定を生成し、移動に必要な値を設定します。</summary>
    public static void Create(
        Vector3 position,
        Vector3 direction,
        float radius,
        float speed,
        float range,
        float force,
        float upwardBoost,
        Collider playerCollider)
    {
        // PrimitiveのSphereを利用すると、メッシュとColliderをコードだけで生成できます。
        GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        projectile.name = "Push Hitbox";
        projectile.transform.position = position;
        projectile.transform.localScale = Vector3.one * radius * 2f;

        // 通常衝突ではなくTriggerにして、対象を物理的にせき止めないようにします。
        SphereCollider collider = projectile.GetComponent<SphereCollider>();
        collider.isTrigger = true;
        if (playerCollider != null)
            Physics.IgnoreCollision(collider, playerCollider);

        // Kinematic Rigidbodyで重力の影響を受けず、視点方向へ正確に進ませます。
        Rigidbody body = projectile.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        // 当たり判定だけを残し、球の見た目は完全に非表示にします。
        projectile.GetComponent<Renderer>().enabled = false;

        PushProjectile push = projectile.AddComponent<PushProjectile>();
        push.direction = direction.normalized;
        push.speed = speed;
        push.force = force;
        push.upwardBoost = upwardBoost;
        push.remainingDistance = range;
        push.previousPosition = position;
    }

    private void FixedUpdate()
    {
        // 1回の物理更新で進める距離を計算します。
        float distance = Mathf.Min(speed * Time.fixedDeltaTime, remainingDistance);
        Vector3 nextPosition = transform.position + direction * distance;

        // 高速移動で薄い物体をすり抜けないよう、前の位置からSphereCastも行います。
        Vector3 movement = nextPosition - previousPosition;
        if (Physics.SphereCast(previousPosition, transform.lossyScale.x * 0.5f, direction,
                out RaycastHit hit, movement.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            Push(hit.rigidbody, hit.point);
            Destroy(gameObject);
            return;
        }

        transform.position = nextPosition;
        previousPosition = nextPosition;
        remainingDistance -= distance;
        if (remainingDistance <= 0f)
            Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        // 動かせるRigidbodyだけを対象にし、床やKinematic物体は無視します。
        if (other.attachedRigidbody == null || other.attachedRigidbody.isKinematic)
            return;

        Push(other.attachedRigidbody, transform.position);
        Destroy(gameObject);
    }

    private void Push(Rigidbody body, Vector3 point)
    {
        if (body == null || body.isKinematic)
            return;

        // 少し上方向を加えることで、対象が床を滑るだけでなく勢いよく吹き飛びます。
        Vector3 launchDirection = (direction + Vector3.up * upwardBoost).normalized;
        body.AddForceAtPosition(launchDirection * force, point, ForceMode.Impulse);
    }
}
