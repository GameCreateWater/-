using System.Collections;
using UnityEngine;

/// <summary>
/// CharacterControllerを使って地形に沿いながらプレイヤーを追跡する敵です。
/// プレイヤーへ十分近づくと、CapsulePlayerControllerのスタン処理を呼び出します。
/// </summary>
[RequireComponent(typeof(CharacterController))]
public sealed class EnemyChaser : MonoBehaviour
{
    [Header("Chase")]
    [SerializeField, Min(0f)] private float moveSpeed = 3.2f;
    [SerializeField, Min(0f)] private float acceleration = 10f;
    [SerializeField, Min(0f)] private float rotationSpeed = 10f;
    [SerializeField, Min(0f)] private float stopDistance = 0.8f;

    [Header("Detection")]
    [SerializeField, Min(0f)] private float detectionDistance = 10f;
    [SerializeField, Min(0f)] private float loseDistance = 14f;
    [SerializeField, Range(1f, 360f)] private float fieldOfView = 120f;

    [Header("Wander")]
    [SerializeField, Min(0f)] private float wanderSpeed = 1.6f;
    [SerializeField, Min(0.1f)] private float wanderDirectionInterval = 2.5f;

    [Header("Terrain")]
    [SerializeField] private float gravity = -24f;
    [SerializeField, Min(0f)] private float groundedForce = 2f;

    [Header("Ghost Hover")]
    [SerializeField, Min(0f)] private float visualHoverHeight = 0.35f;
    [SerializeField, Min(0f)] private float hoverAmplitude = 0.08f;
    [SerializeField, Min(0f)] private float hoverSpeed = 1.5f;

    [Header("Catch")]
    [SerializeField, Min(0f)] private float catchDistance = 1.25f;
    [SerializeField, Min(0f)] private float recoveryDuration = 3.5f;
    [SerializeField, Min(0f)] private float playerKnockbackPower = 10f;
    [SerializeField, Min(0f)] private float playerKnockbackUpwardPower = 2.5f;

    // AI-ASSISTED START: 攻撃命中時の演出時間を調整できます。
    [Tooltip("プレイヤーに攻撃が当たったとき、青い炎と効果音を再生する秒数です。")]
    [SerializeField, Min(0f)] private float playerHitFeedbackDuration = 1.75f;
    // AI-ASSISTED END
    [Header("攻撃後の消滅時間"),SerializeField,Min(0.1f)] private float attackDeleteTime;

    [Header("Life")]
    //磯田が追加した
    [Header("Effect")]
    [SerializeField] private GameObject deathEffect;
    [Tooltip("敵の最大体力です。現在は2回当てると成仏します。")]
    [SerializeField, Min(1)] private int maxLife = 2;
    [Tooltip("この速度以上の通常Itemが当たったときだけ、Lifeを1減らします。")]
    [SerializeField, Min(0f)] private float requiredItemSpeed = 8f;
    [Tooltip("被弾後、次のダメージを受けない時間です。")]
    [SerializeField, Min(0f)] private float invincibleDuration = 0.75f;
    [Tooltip("Lifeが0になった敵が上へ飛んで消えるまでの時間です。")]
    [SerializeField, Range(0.05f, 5f)] private float ascendDuration = 0.9f;
    [Tooltip("成仏演出で上へ移動する距離です。")]
    [SerializeField, Min(0f)] private float ascendDistance = 4f;
    [Tooltip("浮遊")]
    [SerializeField, Min(0f)] private float upPos = 4f;

    [Header("成仏スコア")]
    [SerializeField, Min(0)] private int defeatScore = 100;

    [Header("Absorber Enemy")]
    [SerializeField] private EnemyScaleUpStatus status;
    [SerializeField, Min(1f)] private float absorberMoveSpeedMultiplier = 1.2f;
    [SerializeField, Min(0.1f)] private float absorptionRadius = 3f;
    [SerializeField, Min(0.1f)] private float absorptionInterval = 1f;

    [Header("Audio")]
    [SerializeField] private AudioSource audio;
    [Tooltip("成仏時になる音")]
    [SerializeField] private AudioClip dead;
    [Tooltip("消滅ジになる音")]
    [SerializeField] private AudioClip attackedAudio;
    [Header("Knockback")]
    [Tooltip("通常Itemが命中したとき、Itemの進行方向へ敵を飛ばす強さです。")]
    [SerializeField, Min(0f)] private float knockbackPower = 9f;
    [Tooltip("ノックバックへ加える上向きの強さです。")]
    [SerializeField, Min(0f)] private float knockbackUpwardPower = 2.5f;
    [Tooltip("ノックバック速度が毎秒どれだけ弱くなるかです。")]
    [SerializeField, Min(0.01f)] private float knockbackDeceleration = 14f;

    private CharacterController controller;
    private PlayerController player;
    private Vector3 planarVelocity;
    private float verticalVelocity;
    private Vector3 wanderDirection;
    private static float nextWanderDirectionTime;
    private float recoveryUntil;
    private bool isChasing;
    private int currentLife;
    private float invincibleUntil;
    private bool isAscending;
    private Vector3 knockbackVelocity;
    private bool isAbsorber;
    private bool isBeingAbsorbed;
    private int absorbedEnemyCount;
    private EnemyMotionPlayer motionPlayer;
    private Transform[] hoverVisuals;
    private Vector3[] hoverVisualStartPositions;
    private float hoverPhase;

    /// <summary>UIなどから参照できる、現在の残りLifeです。</summary>
    public int CurrentLife => currentLife;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        EnsureItemHitTrigger();
        CacheHoverVisuals();
        hoverPhase = Random.Range(0f, Mathf.PI * 2f);
        isAbsorber = status != null && Random.value < status.SpawnChance;
        currentLife = isAbsorber ? status.AbsorberLife : maxLife;
    }

    private void EnsureItemHitTrigger()
    {
        CapsuleCollider hitTrigger = GetComponent<CapsuleCollider>();
        if (hitTrigger == null)
            hitTrigger = gameObject.AddComponent<CapsuleCollider>();

        hitTrigger.isTrigger = true;
        hitTrigger.center = controller.center;
        // 本体へ接触するより先に投擲Itemを検知し、物理衝突を無効化します。
        hitTrigger.radius = controller.radius + 0.25f;
        hitTrigger.height = controller.height + 0.5f;
    }

    private void Start()
    {
        // シーン内のプレイヤーを自動検索するため、Inspectorで参照設定する必要はありません。
        player = FindFirstObjectByType<PlayerController>();
        motionPlayer = GetComponent<EnemyMotionPlayer>();
        ChooseWanderDirection();

        if (isAbsorber)
            StartCoroutine(AbsorbNearbyEnemies());
    }

    private void Update()
    {
        // 成仏中は追跡・徘徊・プレイヤーへのスタンを停止します。
        if (isAscending)
            return;

        // プレイヤーが未生成、または削除済みの場合は追跡処理を行いません。
        if (player == null)
        {
            player = FindFirstObjectByType<PlayerController>();
            ApplyGravityOnly();
            return;
        }

        // 高低差はCharacterControllerと重力に任せ、水平面上の距離を調べます。
        Vector3 offset = player.transform.position - transform.position;
        Vector3 horizontalOffset = Vector3.ProjectOnPlane(offset, Vector3.up);
        float distance = horizontalOffset.magnitude;

        // 捕獲直後はプレイヤーを完全に無視し、一定時間自由に徘徊します。
        if (Time.time < recoveryUntil)
        {
            isChasing = false;
            UpdateWander();
            return;
        }

        // 未発見時は視野角・距離・遮蔽物を確認し、見つけたときだけ追跡を始めます。
        if (!isChasing && CanSeePlayer(horizontalOffset, distance))
            isChasing = true;

        // 一度発見した後は少し遠くまで追い、距離が開きすぎたら再び徘徊へ戻ります。
        if (isChasing && distance > loseDistance)
            isChasing = false;

        if (!isChasing)
        {
            UpdateWander();
            return;
        }

        float speedMultiplier = isAbsorber ? absorberMoveSpeedMultiplier : 1f;
        Vector3 chaseVelocity = distance > stopDistance
            ? horizontalOffset.normalized * moveSpeed * speedMultiplier
            : Vector3.zero;
        MoveAlongTerrain(chaseVelocity);

        // 接近判定には3D距離を使い、上下階にいるプレイヤーを誤って捕まえないようにします。
        if (offset.magnitude <= catchDistance)
        {
            motionPlayer?.PlayAttack();
            // AI-ASSISTED START: 攻撃命中時に既存の被弾演出を呼び出します。
            player.PlayHitFeedback(playerHitFeedbackDuration);
            // AI-ASSISTED END
            //player.AddScore(-50);
            Vector3 knockbackDirection = horizontalOffset.sqrMagnitude > 0.001f
                ? horizontalOffset.normalized
                : transform.forward;
            player.ApplyKnockback(
                knockbackDirection,
                playerKnockbackPower,
                playerKnockbackUpwardPower);
            recoveryUntil = Time.time + recoveryDuration;
            isChasing = false;
            planarVelocity = Vector3.zero;
            ChooseWanderDirection();

            StartCoroutine(AttackDeleteAnimation());
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        HandleItemHit(other);
    }

    private void LateUpdate()
    {
        if (hoverVisuals == null)
            return;

        float bob = visualHoverHeight +
                    Mathf.Sin(Time.time * hoverSpeed + hoverPhase) * hoverAmplitude;
        for (int i = 0; i < hoverVisuals.Length; i++)
        {
            if (hoverVisuals[i] != null)
                hoverVisuals[i].localPosition = hoverVisualStartPositions[i] + Vector3.up * bob;
        }
    }

    private void CacheHoverVisuals()
    {
        System.Collections.Generic.List<Transform> visuals = new();
        foreach (Transform child in transform)
        {
            bool isEmptyAppearanceRoot = child.childCount == 0 &&
                                         (child.name == "Hand Appearance" ||
                                          child.name == "Head Appearance" ||
                                          child.name == "Body Appearance");
            if (isEmptyAppearanceRoot)
                continue;

            visuals.Add(child);
        }

        hoverVisuals = visuals.ToArray();
        hoverVisualStartPositions = new Vector3[hoverVisuals.Length];
        for (int i = 0; i < hoverVisuals.Length; i++)
            hoverVisualStartPositions[i] = hoverVisuals[i].localPosition;
    }

    private void OnTriggerStay(Collider other)
    {
        // 投げた直後はTriggerへ入ったフレームより次の物理更新で速度が反映される場合があるため、
        // 滞在中も確認して被弾の取りこぼしを防ぎます。
        HandleItemHit(other);
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.rigidbody != null)
            TryTakeItemDamage(hit.rigidbody);
    }

    private void HandleItemHit(Collider other)
    {
        Rigidbody itemBody = other.attachedRigidbody;
        if (itemBody == null || !itemBody.CompareTag("Item"))
            return;

        // 先にダメージを確定します。速度不足のフレームでは衝突を無効化せず、
        // OnTriggerStayまたはCharacterController側の接触で再判定します。
        if (!TryTakeItemDamage(itemBody))
            return;

        // 命中後は敵本体にItemが引っ掛からないよう貫通させます。
        foreach (Collider itemCollider in itemBody.GetComponentsInChildren<Collider>())
            Physics.IgnoreCollision(controller, itemCollider, true);
    }

    private IEnumerator AbsorbNearbyEnemies()
    {
        WaitForSeconds wait = new(absorptionInterval);

        while (!isAscending)
        {
            yield return wait;

            EnemyChaser nearestEnemy = FindNearestAbsorbableEnemy();
            if (nearestEnemy == null || !nearestEnemy.TryBeAbsorbed())
                continue;

            absorbedEnemyCount++;
            float scaleIncrease = status != null ? status.ScaleIncrease : 1f;
            ApplyScaleGrowth(scaleIncrease);
        }
    }

    private EnemyChaser FindNearestAbsorbableEnemy()
    {
        Collider[] nearbyColliders = Physics.OverlapSphere(
            transform.position,
            absorptionRadius,
            ~0,
            QueryTriggerInteraction.Ignore);

        EnemyChaser nearestEnemy = null;
        float nearestSqrDistance = float.PositiveInfinity;

        foreach (Collider nearbyCollider in nearbyColliders)
        {
            EnemyChaser candidate = nearbyCollider.GetComponentInParent<EnemyChaser>();
            if (candidate == null || candidate == this || candidate.isAscending || candidate.isBeingAbsorbed)
                continue;

            float sqrDistance = (candidate.transform.position - transform.position).sqrMagnitude;
            if (sqrDistance >= nearestSqrDistance)
                continue;

            nearestEnemy = candidate;
            nearestSqrDistance = sqrDistance;
        }

        return nearestEnemy;
    }

    private bool TryBeAbsorbed()
    {
        if (isAscending || isBeingAbsorbed)
            return false;

        isBeingAbsorbed = true;
        isChasing = false;
        StopAllCoroutines();
        Destroy(gameObject);
        return true;
    }

    /// <summary>見た目の更新で基準Scaleへ戻された後、吸収済みの成長量を戻します。</summary>
    public void ReapplyAbsorptionGrowth()
    {
        if (absorbedEnemyCount > 0)
        {
            float scaleIncrease = status != null ? status.ScaleIncrease : 1f;
            ApplyScaleGrowth(absorbedEnemyCount * scaleIncrease);
        }
    }

    private void ApplyScaleGrowth(float amount)
    {
        float maximumScale = status != null ? status.MaximumScale : 5f;
        Vector3 grownScale = transform.localScale + Vector3.one * amount;
        transform.localScale = new Vector3(
            Mathf.Min(grownScale.x, maximumScale),
            Mathf.Min(grownScale.y, maximumScale),
            Mathf.Min(grownScale.z, maximumScale));
    }

    /// <summary>
    /// 一定速度以上のItemからダメージを受けます。墓の装飾用Itemも対象です。
    /// </summary>
    public bool TryTakeItemDamage(Rigidbody itemBody)
    {
        if (isAscending || itemBody == null || Time.time < invincibleUntil)
            return false;
        if (!itemBody.CompareTag("Item"))
            return false;
        FireworkProjectile firework = itemBody.GetComponent<FireworkProjectile>();
        if (firework != null && firework.IsLaunched)
        {
            firework.Explode();
            return true;
        }
        // AI-ASSISTED START: 通常アイテムの被弾は接触時の実速度で判定します。
        // 投擲時の保存速度は使わず、停止・減速したアイテムによるダメージを防ぎます。
        Vector3 impactVelocity = itemBody.linearVelocity;
        if (impactVelocity.magnitude < requiredItemSpeed)
            return false;
        // AI-ASSISTED END

        currentLife = Mathf.Max(0, currentLife - 1);
        invincibleUntil = Time.time + invincibleDuration;

        // Itemが飛んできた水平方向へ押し出し、少しだけ上にも跳ねさせます。
        Vector3 itemDirection = impactVelocity.normalized;
        Vector3 horizontalDirection = Vector3.ProjectOnPlane(itemDirection, Vector3.up).normalized;
        if (horizontalDirection.sqrMagnitude < 0.001f)
            horizontalDirection = (transform.position - itemBody.position).normalized;
        knockbackVelocity = horizontalDirection * knockbackPower +
                            Vector3.up * knockbackUpwardPower;

        if (currentLife <= 0)
            StartCoroutine(AscendAndDisappear());

        return true;
    }

    /// <summary>花火の爆風から1ダメージと放射状ノックバックを受けます。</summary>
    public bool TryTakeExplosionDamage(Vector3 explosionPosition, float power, float upwardPower)
    {
        if (isAscending || Time.time < invincibleUntil)
            return false;

        currentLife = Mathf.Max(0, currentLife - 1);
        invincibleUntil = Time.time + invincibleDuration;
        Vector3 direction = Vector3.ProjectOnPlane(
            transform.position - explosionPosition,
            Vector3.up).normalized;
        if (direction.sqrMagnitude < 0.001f)
            direction = transform.forward;
        knockbackVelocity = direction * Mathf.Max(0f, power) +
                            Vector3.up * Mathf.Max(0f, upwardPower);

        if (currentLife <= 0)
            StartCoroutine(AscendAndDisappear());

        return true;
    }

    /// <summary>追跡を止め、上空へ飛ばしながら1秒以内に敵を消します。</summary>
    private IEnumerator AscendAndDisappear()
    {
        isAscending = true;
        // AI-ASSISTED START: 成仏開始時に1体分だけ記録します。
        if (ActionCount.Instance != null)
            ActionCount.Instance.killEnemy++;
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();
        if (player != null)
            player.AddScore(defeatScore);
        // AI-ASSISTED END
        isChasing = false;
        planarVelocity = Vector3.zero;
        motionPlayer?.PlayAscend();

        if(dead != null)
        {
            audio.pitch = Random.Range(0.7f, 1.3f);
            audio.PlayOneShot(dead);
        }

        // 地形との衝突を切り、成仏中にCharacterControllerへ押し戻されないようにします。
        controller.enabled = false;
        Vector3 startPosition = transform.position;
        Vector3 endPosition = startPosition + Vector3.up * ascendDistance;
        float elapsed = 0f;
        float actualAscendDuration = Mathf.Max(
            ascendDuration,
            motionPlayer != null ? motionPlayer.AscendDuration : 0f);

        //エフェクト出す
        BlueFlameEffect.Play(transform.position + Vector3.up * 0.5f, 1.2f, 1.1f);

        // 旧エフェクトは互換性のため参照を残しますが、Shader破損を避けるため再生しません。
        if (false && deathEffect != null)
        {
            Debug.Log("エフェクト生成");
            Debug.Log(deathEffect);
            Instantiate(deathEffect, transform.position, Quaternion.identity,transform );
        }
        else
        {
            Debug.Log("生成してない");
        }
        while (elapsed < actualAscendDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / actualAscendDuration);
            transform.position = Vector3.Lerp(startPosition + transform.up * upPos, endPosition + transform.up * upPos, progress);
            yield return null;
        }

        Destroy(gameObject);
    }

    private bool CanSeePlayer(Vector3 horizontalOffset, float distance)
    {
        if (distance > detectionDistance || horizontalOffset.sqrMagnitude < 0.001f)
            return false;

        // 敵の正面を中心とした視野角の外側にいるプレイヤーは発見しません。
        if (Vector3.Angle(transform.forward, horizontalOffset) > fieldOfView * 0.5f)
            return false;

        // 敵とプレイヤーの目線をRaycastで結び、壁などに遮られていないか確認します。
        Vector3 eyePosition = transform.position + Vector3.up * 0.7f;
        Vector3 playerPosition = player.transform.position + Vector3.up * 0.7f;
        Vector3 sightDirection = playerPosition - eyePosition;
        if (!Physics.Raycast(eyePosition, sightDirection.normalized, out RaycastHit hit,
                sightDirection.magnitude, ~0, QueryTriggerInteraction.Ignore))
            return false;

        return hit.collider.GetComponentInParent<PlayerController>() == player;
    }

    private void UpdateWander()
    {
        // 一定時間ごと、または壁へぶつかったときに新しい徘徊方向を選びます。
        if (Time.time >= nextWanderDirectionTime ||
            (controller.collisionFlags & CollisionFlags.Sides) != 0)
            ChooseWanderDirection();

        float speedMultiplier = isAbsorber ? absorberMoveSpeedMultiplier : 1f;
        MoveAlongTerrain(wanderDirection * wanderSpeed * speedMultiplier);
    }

    private void ChooseWanderDirection()
    {
        Vector2 randomDirection = Random.insideUnitCircle.normalized;
        wanderDirection = new Vector3(randomDirection.x, 0f, randomDirection.y);
        nextWanderDirectionTime = Time.time + wanderDirectionInterval;
    }

    private void MoveAlongTerrain(Vector3 targetVelocity)
    {
        planarVelocity = Vector3.MoveTowards(
            planarVelocity,
            targetVelocity,
            acceleration * Time.deltaTime);

        // 追跡中・徘徊中のどちらでも、実際の移動方向へ滑らかに振り向きます。
        if (targetVelocity.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(targetVelocity.normalized);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime);
        }

        ApplyGravity();
        controller.Move((planarVelocity + Vector3.up * verticalVelocity + knockbackVelocity) * Time.deltaTime);
        ReduceKnockback();
    }

    private void ApplyGravityOnly()
    {
        planarVelocity = Vector3.zero;
        ApplyGravity();
        controller.Move((Vector3.up * verticalVelocity + knockbackVelocity) * Time.deltaTime);
        ReduceKnockback();
    }

    /// <summary>急停止ではなく短時間だけ飛び、その後すばやく止まるよう減速します。</summary>
    private void ReduceKnockback()
    {
        knockbackVelocity = Vector3.MoveTowards(
            knockbackVelocity,
            Vector3.zero,
            knockbackDeceleration * Time.deltaTime);
    }

    private void ApplyGravity()
    {
        // CharacterControllerは重力を持たないため、接地状態を見ながら手動適用します。
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -groundedForce;

        verticalVelocity += gravity * Time.deltaTime;
    }

    private void OnDrawGizmosSelected()
    {
        // Sceneビューで敵を選択すると、黄色い円でプレイヤー探知距離を表示します。
        Gizmos.color = new Color(1f, 0.8f, 0.1f, 0.75f);
        Gizmos.DrawWireSphere(transform.position, detectionDistance);

        // 視野角の左右端を線で表示し、敵が見つけられる正面範囲を確認できます。
        Vector3 leftEdge = Quaternion.AngleAxis(-fieldOfView * 0.5f, Vector3.up) * transform.forward;
        Vector3 rightEdge = Quaternion.AngleAxis(fieldOfView * 0.5f, Vector3.up) * transform.forward;
        Gizmos.DrawLine(transform.position, transform.position + leftEdge * detectionDistance);
        Gizmos.DrawLine(transform.position, transform.position + rightEdge * detectionDistance);

        // 発見後に見失う距離は、外側の赤い円として表示します。
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.45f);
        Gizmos.DrawWireSphere(transform.position, loseDistance);
    }

    //攻撃時の縮小時間と消滅
    private IEnumerator AttackDeleteAnimation()
    {
        if (attackedAudio != null)
        {
            audio.pitch = Random.Range(0.7f, 1.3f);
            audio.PlayOneShot(attackedAudio);
        }
        while (true && transform.localScale.x > 0.1f)
        {
            yield return new WaitForSeconds(0.1f);
            float removeScale = transform.localScale.x - transform.localScale.x / (attackDeleteTime * 10);
            transform.localScale = new Vector3(removeScale, removeScale, removeScale);

        }
        Destroy(gameObject);

    }
}
