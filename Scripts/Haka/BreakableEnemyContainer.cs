using System.Collections;
using UnityEngine;

/// <summary>
/// Itemタグの物体が一定速度以上で衝突すると、派手な破片演出とともに壊れます。
/// 破壊後はシーン内のEnemyChaserを複製し、コンテナの中から新しい敵を出現させます。
/// </summary>
public sealed class BreakableEnemyContainer : EnemyContainerBase
{
    [Header("破壊できるオブジェクト")]
    [SerializeField, Min(0f)] private float requiredImpactSpeed = 8f;
    [SerializeField] private GameObject objectToDestroy;
    [SerializeField] private GameObject decorationOnlyObject;

    // AI-ASSISTED START: 破壊時の敵生成だけをInspectorで切り替えます。
    [Header("破壊時の敵生成")]
    [Tooltip("OFFでも破壊演出とスコア加算は行います。デコレーション時の敵生成には影響しません。")]
    [SerializeField] private bool spawnEnemyOnBreak = true;
    // AI-ASSISTED END

    [Header("破壊エフェクト")]
    [SerializeField, Range(4, 40)] private int fragmentCount = 18;
    [SerializeField, Min(0f)] private float fragmentForce = 8f;
    [SerializeField, Min(0.1f)] private float fragmentLifetime = 3f;
    [SerializeField, Min(0f)] private float explosionRadius = 4f;
    [SerializeField, Min(0f)] private float explosionForce = 10f;

    [Header("回復")]
    [SerializeField, Min(0.1f)] private float regenerationDuration = 1.5f;
    [SerializeField, Min(0f)] private float regenerationRiseDistance = 3f;


    private bool broken;
    private bool regenerating;
    private Vector3 breakableLocalPosition;

    public bool IsBroken => broken && !regenerating;

    // AI-ASSISTED START: 壊れる部分に当たったデコをGrave_DF_Underの表面へ移します。
    public bool TryGetStableDecorationAttachment(
        Vector3 contactPosition, float surfaceOffset,
        out Vector3 position, out Vector3 normal, out Transform parent)
    {
        position = contactPosition;
        normal = Vector3.up;
        parent = null;
        if (decorationOnlyObject == null)
            return false;

        // 既存の下部参照を利用し、接触点に最も近い有効な表面を選びます。
        float nearestDistance = float.PositiveInfinity;
        foreach (Collider target in decorationOnlyObject.GetComponentsInChildren<Collider>())
        {
            if (!target.enabled || target.isTrigger)
                continue;

            Vector3 closest = target.ClosestPoint(contactPosition);
            Vector3 outward = contactPosition - closest;
            if (outward.sqrMagnitude < 0.000001f)
                outward = decorationOnlyObject.transform.up;
            outward.Normalize();

            // Colliderの外側から調べ、表面の正確な位置と法線を取得します。
            float rayLength = target.bounds.size.magnitude + 1f;
            Ray ray = new Ray(closest + outward * rayLength, -outward);
            if (!target.Raycast(ray, out RaycastHit hit, rayLength * 2f))
                continue;

            float distance = (hit.point - contactPosition).sqrMagnitude;
            if (distance >= nearestDistance)
                continue;

            nearestDistance = distance;
            normal = hit.normal;
            position = hit.point + normal * Mathf.Max(0f, surfaceOffset);
            parent = decorationOnlyObject.transform;
        }

        // 下部に装着できない場合は成功扱いにせず、浮いたデコを残しません。
        return parent != null;
    }
    // AI-ASSISTED END

    private void Awake()
    {
        // 指定された壊れるオブジェクト配下の全Colliderへ、親への中継を自動設定します。
        GameObject breakableTarget = objectToDestroy != null ? objectToDestroy : gameObject;
        breakableLocalPosition = breakableTarget.transform.localPosition;
        Collider[] breakableColliders = breakableTarget.GetComponentsInChildren<Collider>(true);
        foreach (Collider breakableCollider in breakableColliders)
        {
            // デコ専用オブジェクト配下は、破壊判定の対象から明示的に除外します。
            if (decorationOnlyObject != null &&
                breakableCollider.transform.IsChildOf(decorationOnlyObject.transform))
                continue;

            BreakableObjectPart part =
                breakableCollider.GetComponent<BreakableObjectPart>() ??
                breakableCollider.gameObject.AddComponent<BreakableObjectPart>();
            part.Configure(this);
        }

        if (breakableColliders.Length == 0)
            Debug.LogWarning("Object To DestroyにColliderがないため、破壊判定を受け取れません。", this);

        // デコ専用の子へは破壊中継を付けず、デコだけを受け付ける中継を設定します。
        if (decorationOnlyObject != null)
        {
            Collider[] decorationOnlyColliders =
                decorationOnlyObject.GetComponentsInChildren<Collider>(true);
            foreach (Collider decorationCollider in decorationOnlyColliders)
            {
                DecorationOnlyPart part =
                    decorationCollider.GetComponent<DecorationOnlyPart>() ??
                    decorationCollider.gameObject.AddComponent<DecorationOnlyPart>();
                part.Configure(this);
            }

            if (decorationOnlyColliders.Length == 0)
                Debug.LogWarning("Decoration Only ObjectにColliderがないため、デコを受け取れません。", this);
        }
    }

    /// <summary>壊れる子オブジェクトから転送された衝突だけを処理します。</summary>
    public void HandleBreakableCollision(Collision collision)
    {
        if (broken)
            return;

        // Rigidbody本体にItemタグがあり、十分な相対速度で当たった場合だけ破壊します。
        Rigidbody impactBody = collision.rigidbody;
        if (impactBody == null || !impactBody.CompareTag("Item"))
            return;

        // デコは墓を壊さず専用処理を行うため、通常の速度破壊から除外します。
        if (impactBody.GetComponent<DecoItem>() != null)
            return;
        if (collision.relativeVelocity.magnitude < requiredImpactSpeed)
            return;

        Vector3 incomingVelocity = impactBody.linearVelocity;
        BreakContainer(collision.GetContact(0).point, impactBody, incomingVelocity);
    }

    public void BreakContainer(Vector3 impactPoint, Rigidbody impactBody, Vector3 incomingVelocity)
    {
        // AI-ASSISTED START: 破壊済みの墓への重複通知を除外し、再生後は再び数えます。
        if (broken)
            return;

        broken = true;
        if (ActionCount.Instance != null)
            ActionCount.Instance.breakCount++;
        // AI-ASSISTED END

        // 見た目のマテリアルは、コンテナを消す前に取得します。
        // 指定された子オブジェクトを削除対象にし、未設定時だけ本体を対象にします。
        GameObject destructionTarget = objectToDestroy != null ? objectToDestroy : gameObject;
        Renderer targetRenderer = destructionTarget.GetComponentInChildren<Renderer>();
        Material fragmentMaterial = targetRenderer != null ? targetRenderer.sharedMaterial : null;

        CreateFragments(fragmentMaterial, impactPoint);
        CreateFlash();
        // 破壊に使ったItem自身は爆発力から除外し、衝突前の速度を維持して反射を防ぎます。
        if (impactBody != null)
        {
            ApplyExplosionForce(impactBody);
            ImpactVelocityRestorer velocityRestorer =
                impactBody.GetComponent<ImpactVelocityRestorer>() ??
                impactBody.gameObject.AddComponent<ImpactVelocityRestorer>();
            velocityRestorer.Initialize(impactBody, incomingVelocity);
        }
        // AI-ASSISTED START: 敵生成の可否を渡し、スコアは設定にかかわらず加算します。
        SpawnEnemyAndAwardScore(spawnEnemyOnBreak);
        // AI-ASSISTED END

        //効果音
        var breakenAudoi = GetComponent<AudioSource>();
        breakenAudoi.Stop();
        breakenAudoi.Play();

        // 元の箱は演出用破片へ置き換わるため削除します。
        if (destructionTarget != gameObject)
            destructionTarget.SetActive(false);
        else
            Debug.LogWarning("再生するには Object To Destroy に墓の破壊部分を指定してください。", this);
    }

    /// <summary>壊れた墓を下からせり上げて再生します。</summary>
    public bool TryRegenerate()
    {
        if (!IsBroken || objectToDestroy == null)
            return false;

        StartCoroutine(RegenerateRoutine());
        return true;
    }

    private IEnumerator RegenerateRoutine()
    {
        regenerating = true;
        CreateRegenerationEffect();

        Transform target = objectToDestroy.transform;
        Vector3 startPosition = breakableLocalPosition - Vector3.up * regenerationRiseDistance;
        target.localPosition = startPosition;
        objectToDestroy.SetActive(true);
        objectToDestroy.transform.rotation = Quaternion.Euler(90,0,0);

        Collider[] colliders = objectToDestroy.GetComponentsInChildren<Collider>(true);
        foreach (Collider targetCollider in colliders)
            targetCollider.enabled = false;

        float elapsed = 0f;
        while (elapsed < regenerationDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / regenerationDuration);
            target.localPosition = Vector3.Lerp(startPosition, breakableLocalPosition, progress);
            yield return null;
        }

        target.localPosition = breakableLocalPosition;
        foreach (Collider targetCollider in colliders)
            targetCollider.enabled = true;

        broken = false;
        regenerating = false;
    }

    private void CreateRegenerationEffect()
    {
        BlueFlameEffect.Play(
            transform.position + Vector3.up * 0.5f,
            regenerationDuration,
            1.5f);
    }
    
    private void CreateFragments(Material material, Vector3 impactPoint)
    {
        for (int i = 0; i < fragmentCount; i++)
        {
            GameObject fragment = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fragment.name = "Container Fragment";
            fragment.transform.position = transform.position + Random.insideUnitSphere * 0.6f;
            fragment.transform.localScale = new Vector3(
                Random.Range(0.12f, 0.35f),
                Random.Range(0.12f, 0.35f),
                Random.Range(0.12f, 0.35f));
            fragment.transform.rotation = Random.rotation;
            if (material != null)
                fragment.GetComponent<Renderer>().sharedMaterial = material;

            Rigidbody body = fragment.AddComponent<Rigidbody>();
            body.mass = 0.15f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            // 衝突点から外側へ飛ばし、上方向も加えて破裂したような動きにします。
            Vector3 outward = (fragment.transform.position - impactPoint).normalized;
            Vector3 launchDirection = (outward + Vector3.up * 0.8f + Random.insideUnitSphere * 0.4f).normalized;
            body.AddForce(launchDirection * fragmentForce, ForceMode.Impulse);
            body.AddTorque(Random.insideUnitSphere * fragmentForce, ForceMode.Impulse);
            Destroy(fragment, fragmentLifetime);
        }
    }

    private void CreateFlash()
    {
        // 短時間だけ強いオレンジ色の光を出し、破壊の瞬間を目立たせます。
        GameObject flashObject = new("Break Flash");
        flashObject.transform.position = transform.position;
        Light flash = flashObject.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.color = new Color(1f, 0.3f, 0.05f);
        flash.intensity = 12f;
        flash.range = 8f;
        Destroy(flashObject, 0.18f);
    }

    private void ApplyExplosionForce(Rigidbody ignoredBody)
    {
        // 周囲の物理オブジェクトにも爆発力を与え、Itemや破片をまとめて吹き飛ばします。
        Collider[] nearbyColliders = Physics.OverlapSphere(transform.position, explosionRadius);
        foreach (Collider nearbyCollider in nearbyColliders)
        {
            Rigidbody body = nearbyCollider.attachedRigidbody;
            if (body != null && body != ignoredBody && !body.isKinematic)
                body.AddExplosionForce(explosionForce, transform.position, explosionRadius, 0.5f, ForceMode.Impulse);
        }
    }

}
