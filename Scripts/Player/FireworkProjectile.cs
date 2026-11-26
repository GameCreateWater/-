using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>投げた花火を直進させ、着弾または時間経過で爆発させます。</summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class FireworkProjectile : MonoBehaviour
{
    [Header("花火が直進する速度")]
    [SerializeField, Min(1f)] private float flightSpeed = 24f;
    [Header("発射から自動で爆発するまでの秒数")]
    [SerializeField, Min(0.1f)] private float fuseSeconds = 3f;
    [Header("爆発が敵・墓・物体に届く半径")]
    [SerializeField, Min(0.1f)] private float explosionRadius = 5f;
    [Header("爆発で敵を吹き飛ばす強さ")]
    [SerializeField, Min(0f)] private float enemyKnockback = 18f;
    [Header("爆発で物理オブジェクトを押す力")]
    [SerializeField, Min(0f)] private float physicsExplosionForce = 900f;
    [Header("吹き飛ばしを上向きに補正する値")]
    [SerializeField, Min(0f)] private float upwardModifier = 1.5f;
    [Header("発射直後に接触で爆発しない猶予時間（秒）")]
    [SerializeField, Min(0f)] private float armingDelay = 0.08f;

    [Header("爆発音の参照元（音声・音量・出力先を使用）")]
    [SerializeField] private AudioSource explosionSoundSource;
    [Header("爆発音の出力先（参照元の出力先より優先）")]
    [SerializeField] private AudioMixerGroup seMixerGroup;
    [Header("爆発音の音量倍率（参照元の音量に掛ける）")]
    [SerializeField, Range(0f, 1f)] private float explosionVolume = 0.9f;

    // 飛行用の物理情報と、発射・爆発の状態を保持します。
    private Rigidbody body;
    private Vector3 flightDirection;
    private float launchedAt;
    private bool launched;
    private bool exploded;
    // 自動生成した爆発音を、すべての花火で再利用します。
    private static AudioClip explosionClip;

    // 発射済みで、まだ爆発していない間だけtrueになります。
    public bool IsLaunched => launched && !exploded;

    // 移動に使うRigidbodyを取得します。
    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    // 指定方向へ発射し、直進用の物理設定と炎の軌跡を準備します。
    public void Launch(Vector3 direction)
    {
        if (exploded)
            return;

        // 方向がほぼゼロなら、このオブジェクトの正面を使います。
        flightDirection = direction.sqrMagnitude > 0.001f
            ? direction.normalized
            : transform.forward;
        launchedAt = Time.time;
        launched = true;

        // 重力・減速・回転を抑え、高速移動時の衝突判定を設定します。
        body.useGravity = false;
        body.linearDamping = 0f;
        body.angularDamping = 0f;
        body.constraints = RigidbodyConstraints.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.rotation = Quaternion.LookRotation(flightDirection, Vector3.up);
        body.linearVelocity = flightDirection * flightSpeed;
        CreateFireTrail();
    }

    // 物理更新ごとに直進速度を維持し、導火線の時間が来たら爆発します。
    private void FixedUpdate()
    {
        if (!IsLaunched)
            return;

        body.linearVelocity = flightDirection * flightSpeed;
        if (Time.time - launchedAt >= fuseSeconds)
            Explode();
    }

    // 発射直後の猶予時間を過ぎてから、物体との衝突で爆発します。
    private void OnCollisionEnter(Collision _)
    {
        if (IsArmed())
            Explode();
    }

    // 敵のトリガーに入った場合も、猶予時間を過ぎていれば爆発します。
    private void OnTriggerEnter(Collider other)
    {
        if (IsArmed() && other.GetComponentInParent<EnemyChaser>() != null)
            Explode();
    }

    // 範囲内の敵へのダメージ、物体の吹き飛ばし、墓の破壊と爆発演出を行います。
    public void Explode()
    {
        if (!IsLaunched)
            return;

        // 爆発済みにして二重実行を防ぎ、範囲内のトリガーも含めて検索します。
        exploded = true;
        Vector3 explosionPosition = transform.position;
        HashSet<EnemyChaser> damagedEnemies = new();
        HashSet<BreakableEnemyContainer> hitGraves = new();
        Collider[] hits = Physics.OverlapSphere(
            explosionPosition,
            explosionRadius,
            ~0,
            QueryTriggerInteraction.Collide);

        foreach (Collider hit in hits)
        {
            // 同じ墓や敵に複数のColliderがあっても、破壊・ダメージは一度にします。
            BreakableEnemyContainer grave = hit.GetComponentInParent<BreakableEnemyContainer>();
            if (grave != null)
                hitGraves.Add(grave);

            EnemyChaser enemy = hit.GetComponentInParent<EnemyChaser>();
            if (enemy != null && damagedEnemies.Add(enemy))
                enemy.TryTakeExplosionDamage(explosionPosition, enemyKnockback, upwardModifier);

            // 自分自身・動かせない物体・Itemタグを除いて、爆発の力を加えます。
            Rigidbody hitBody = hit.attachedRigidbody;
            if (hitBody != null && hitBody != body && !hitBody.isKinematic
                && !hitBody.CompareTag("Item"))
            {
                hitBody.AddExplosionForce(
                    physicsExplosionForce,
                    explosionPosition,
                    explosionRadius,
                    upwardModifier,
                    ForceMode.Impulse);
            }
        }

        // 墓ごとに通常の破壊処理を一度呼び、破片・スコア・破壊数・敵生成を処理します。
        foreach (BreakableEnemyContainer grave in hitGraves)
            if (grave != null)
                grave.BreakContainer(explosionPosition, null, Vector3.zero);

        // 本体とは別に爆発演出を作り、花火本体を削除します。
        CreateExplosionEffect(explosionPosition);
        Destroy(gameObject);
    }

    // 発射中で、接触による爆発を許可する時間になったかを返します。
    private bool IsArmed()
    {
        return IsLaunched && Time.time - launchedAt >= armingDelay;
    }

    // 花火の子に炎の粒子を作り、通過した位置に軌跡を残します。
    private void CreateFireTrail()
    {
        GameObject trailObject = new("Fire Trail");
        trailObject.transform.SetParent(transform, false);
        ParticleSystem trail = trailObject.AddComponent<ParticleSystem>();
        trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // 炎の寿命・速度・大きさ・色を設定し、粒子をワールド座標に残します。
        ParticleSystem.MainModule main = trail.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.2f, 0.02f, 0.9f),
            new Color(1f, 0.9f, 0.1f, 1f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 100;

        // 小さな球から粒子を出し、寿命に合わせて縮めます。
        ParticleSystem.EmissionModule emission = trail.emission;
        emission.rateOverTime = 70f;
        ParticleSystem.ShapeModule shape = trail.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.08f;
        ParticleSystem.SizeOverLifetimeModule size = trail.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

        // 共通の粒子用マテリアルを設定して、炎の表示を開始します。
        ParticleSystemRenderer trailRenderer = trailObject.GetComponent<ParticleSystemRenderer>();
        trailRenderer.material = BlueFlameEffect.GetParticleMaterial();
        trail.Play();
    }

    // 着弾位置に爆発音・粒子・光を作り、1.5秒後に演出全体を削除します。
    private void CreateExplosionEffect(Vector3 position)
    {
        GameObject effectObject = new("Firework Explosion");
        effectObject.transform.position = position;

        // 指定されたミキサーを優先し、未指定なら参照元の出力先を使います。
        AudioSource explosionAudio = effectObject.AddComponent<AudioSource>();
        explosionAudio.outputAudioMixerGroup = seMixerGroup != null
            ? seMixerGroup
            : explosionSoundSource != null
                ? explosionSoundSource.outputAudioMixerGroup
                : null;
        explosionAudio.playOnAwake = false;
        explosionAudio.spatialBlend = 0.75f;
        explosionAudio.minDistance = 3f;
        explosionAudio.maxDistance = 35f;
        explosionAudio.volume = explosionVolume *
                                (explosionSoundSource != null ? explosionSoundSource.volume : 1f);
        // 参照元に音声がなければ、自動生成した爆発音を使います。
        explosionAudio.clip = explosionSoundSource != null && explosionSoundSource.clip != null
            ? explosionSoundSource.clip
            : GetExplosionClip();
        explosionAudio.Play();

        ParticleSystem particles = effectObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // 爆発粒子の寿命・広がる速度・大きさ・色を設定します。
        ParticleSystem.MainModule main = particles.main;
        main.duration = 0.7f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(15f, 20f);
        main.startSize = new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.15f, 0.05f),
            new Color(0.1f, 0.65f, 1f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 180;

        // 球状に100個の粒子を一度だけ放出します。
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 100) });
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;
        // 粒子を白から橙、青へ変え、寿命の後半で透明にします。
        ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(1f, 0.25f, 0.05f), 0.5f),
                new GradientColorKey(new Color(0.15f, 0.3f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = gradient;

        ParticleSystemRenderer particleRenderer =
            effectObject.GetComponent<ParticleSystemRenderer>();
        particleRenderer.material = BlueFlameEffect.GetParticleMaterial();

        // 爆発位置に橙色の点光源を追加します。
        Light flash = effectObject.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.color = new Color(1f, 0.35f, 0.1f);
        flash.intensity = 7f;
        flash.range = 9f;

        particles.Play();
        Object.Destroy(effectObject, 1.5f);
    }

    // ノイズと低音を合成して爆発音を作り、次回以降は同じ音声を返します。
    private static AudioClip GetExplosionClip()
    {
        if (explosionClip != null)
            return explosionClip;

        // 0.9秒分の音声データを用意し、乱数の種を固定します。
        const int sampleRate = 44100;
        const float duration = 0.9f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        System.Random random = new(7319);
        float filteredNoise = 0f;
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            // 時間とともに音量を減衰させ、低音の周波数を下げます。
            float time = i / (float)sampleRate;
            float progress = time / duration;
            float envelope = Mathf.Exp(-5.2f * progress);
            float frequency = Mathf.Lerp(82f, 34f, progress);
            phase += 2f * Mathf.PI * frequency / sampleRate;

            // 破裂音・低音・余韻を混ぜ、波形の値を有効範囲に収めます。
            float rawNoise = (float)(random.NextDouble() * 2.0 - 1.0);
            filteredNoise = Mathf.Lerp(filteredNoise, rawNoise, 0.16f);
            float initialCrack = rawNoise * Mathf.Exp(-42f * time);
            float lowBoom = Mathf.Sin(phase) * 0.72f;
            float rumble = filteredNoise * 0.85f;
            samples[i] = Mathf.Clamp((lowBoom + rumble) * envelope + initialCrack, -1f, 1f);
        }

        // 合成した波形をモノラルのAudioClipに保存します。
        explosionClip = AudioClip.Create(
            "Generated Firework Explosion",
            sampleCount,
            1,
            sampleRate,
            false);
        explosionClip.SetData(samples, 0);
        return explosionClip;
    }
}
