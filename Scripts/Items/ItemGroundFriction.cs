using UnityEngine;

/// <summary>接地中のアイテムだけを減速し、投げた物の飛距離は維持します。</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public sealed class ItemGroundFriction : MonoBehaviour
{
    [SerializeField, Min(0)] private float groundDeceleration = 6f;
    [SerializeField, Min(0)] private float rollingDeceleration = 10f;
    private Rigidbody body;
    private Vector3 groundNormal = Vector3.up;
    private float lastGroundedAt = float.NegativeInfinity;
    private FireworkProjectile firework;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        firework = GetComponent<FireworkProjectile>();
    }

    public void ResetContact() => lastGroundedAt = float.NegativeInfinity;

    private void OnCollisionStay(Collision collision)
    {
        // Other loose items and walls are not supporting ground.
        if (collision.rigidbody != null && !collision.rigidbody.isKinematic) return;
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal = collision.GetContact(i).normal;
            if (Vector3.Dot(normal, Vector3.up) < .55f) continue;
            groundNormal = normal;
            lastGroundedAt = Time.fixedTime;
            return;
        }
    }

    private void FixedUpdate()
    {
        if (body.isKinematic || body.IsSleeping() || (firework != null && firework.IsLaunched)
            || Time.fixedTime - lastGroundedAt > Time.fixedDeltaTime * 1.5f)
            return;

        Vector3 normalVelocity = Vector3.Project(body.linearVelocity, groundNormal);
        Vector3 surfaceVelocity = body.linearVelocity - normalVelocity;
        surfaceVelocity *= Mathf.Exp(-groundDeceleration * Time.fixedDeltaTime);
        body.linearVelocity = normalVelocity + surfaceVelocity;
        body.angularVelocity *= Mathf.Exp(-rollingDeceleration * Time.fixedDeltaTime);
        if (surfaceVelocity.sqrMagnitude < .01f && normalVelocity.sqrMagnitude < .01f
            && body.angularVelocity.sqrMagnitude < .04f)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.Sleep();
        }
    }
}
