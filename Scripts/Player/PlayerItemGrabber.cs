using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 視点中央のItemを左クリック／RT（R2）で掴み、同じボタンでもう一度押すと投げます。
/// 保持中は物体をカメラ前方の少し下へ固定し、視界を塞ぎにくくします。
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerItemGrabber : MonoBehaviour
{
    [Header("Grab")]
    [SerializeField, Min(0.1f)] private float grabDistance = 5f;
    [SerializeField, Min(0.01f)] private float aimAssistRadius = 0.65f;
    [SerializeField, Min(0.5f)] private float holdDistance = 2.2f;
    [SerializeField] private float holdVerticalOffset = -0.35f;
    private Rigidbody candidate;
    private readonly RaycastHit[] grabHits = new RaycastHit[64];
    public Rigidbody CandidateBody => candidate;
    public bool IsHolding => heldBody != null;

    [Header("Throw")]
    [SerializeField, Min(0f)] private float throwForce = 30f;
    [SerializeField, Min(0f)] private float throwUpwardBoost = 0.08f;

    private Camera mainCamera;
    private PlayerController playerController;
    //磯田
    [Header("Flash Light")]
    [SerializeField] private Light flashLight;
    [SerializeField] private float normalIntensity = 10f;
    [SerializeField] private float carryingIntensity = 4f;

    private Rigidbody heldBody;
    private bool originalUseGravity;
    private bool originalIsKinematic;
    private Collider[] heldColliders;
    private Quaternion heldRotationOffset = Quaternion.identity;


    private void Awake()
    {
        mainCamera = Camera.main;
        playerController = GetComponent<PlayerController>();
        if (playerController == null)
        {
            Debug.LogWarning(
                "PlayerItemGrabberはCapsulePlayerControllerと同じオブジェクトに配置してください。",
                this);
            enabled = false;
            return;
        }
        //磯田
        if (flashLight != null)
            flashLight.intensity = normalIntensity;
    }

    private void Update()
    {
        // リザルト画面中はクリックをGUIへ渡し、掴む・投げる操作を行いません。
        if (Time.timeScale <= 0f || GamepadMenuNavigation.GameplayInputBlocked)
        {
            candidate = null;
            return;
        }

        if (mainCamera == null)
            mainCamera = Camera.main;
        if (mainCamera == null)
            return;

        bool padPressed = Gamepad.current != null && Gamepad.current.rightTrigger.wasPressedThisFrame;
        bool mousePressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
            && Cursor.lockState == CursorLockMode.Locked;
        if (heldBody != null && (mousePressed || padPressed))
        {
            ThrowHeldItem();
            return;
        }

        // PADはマウスのカーソルロック状態に依存せず操作できます。
        if (heldBody == null && TryGrab() && (padPressed || (mousePressed && Cursor.lockState == CursorLockMode.Locked)))
            HaveItem();
    }

    private void LateUpdate()
    {
        if (heldBody == null || mainCamera == null)
            return;

        DecoItem decoItem = heldBody.GetComponent<DecoItem>();
        if (decoItem != null)
            decoItem.MarkPlayerTouched();

        // 視点中央より少し下に置き、移動中もItemを同じ位置へ追従させます。
        Vector3 holdPosition = mainCamera.transform.position +
                               mainCamera.transform.forward * holdDistance +
                               mainCamera.transform.up * holdVerticalOffset;
        heldBody.position = holdPosition;
        Quaternion cameraFacingRotation =
            Quaternion.LookRotation(mainCamera.transform.forward, Vector3.up);
        heldBody.rotation = cameraFacingRotation * heldRotationOffset;
    }

    public bool TryGrab()
    {
        candidate = null;
        if (mainCamera == null || heldBody != null) return false;
        Ray ray = new(mainCamera.transform.position, mainCamera.transform.forward);
        int count = Physics.SphereCastNonAlloc(ray,aimAssistRadius,grabHits,grabDistance,~0,QueryTriggerInteraction.Ignore);
        float best = float.PositiveInfinity;
        for(int i=0;i<count;i++)
        {
            var hit=grabHits[i];var body=hit.rigidbody;
            if(body==null || !body.CompareTag("Item"))continue;
            var deco=body.GetComponent<DecoItem>();if(deco!=null && deco.used)continue;
            float centerDepth=Vector3.Dot(hit.collider.bounds.center-ray.origin,ray.direction);
            Vector3 center=hit.collider.ClosestPoint(ray.GetPoint(centerDepth));
            Vector3 delta=center-ray.origin;
            float depth=Vector3.Dot(delta,ray.direction);
            if(depth<=0)continue;
            // 太い探索範囲で候補を集めても、墓や他の物を透かして拾わせない。
            if(Physics.Raycast(ray.origin,delta.normalized,out var obstruction,delta.magnitude+.01f,~0,QueryTriggerInteraction.Ignore)
                && obstruction.rigidbody!=body)continue;
            float aimError=(delta-ray.direction*depth).magnitude/depth;
            float score=aimError+depth*.0005f;
            if(score<best){best=score;candidate=body;}
        }
        return candidate!=null;
    }

    //持つ処理
    private void HaveItem()
    {
        heldBody = candidate;
        heldBody.GetComponent<ItemGroundFriction>()?.ResetContact();
        candidate = null;
        PlayerThrownItem previousThrow = heldBody.GetComponent<PlayerThrownItem>();
        if (previousThrow != null)
            previousThrow.Disarm();
        HoldableItemPose itemPose = heldBody.GetComponent<HoldableItemPose>();
        if (itemPose == null)
            itemPose = heldBody.GetComponentInChildren<HoldableItemPose>();
        heldRotationOffset = itemPose != null
            ? itemPose.HeldRotationOffset
            : Quaternion.identity;
        DecoItem decoItem = heldBody.GetComponent<DecoItem>();
        if (decoItem != null)
            decoItem.MarkPlayerTouched();
        originalUseGravity = heldBody.useGravity;
        originalIsKinematic = heldBody.isKinematic;
        heldColliders = heldBody.GetComponentsInChildren<Collider>();

        // 保持中は物理演算を止め、プレイヤーや地形と衝突して暴れないようにします。
        heldBody.constraints = RigidbodyConstraints.None;
        heldBody.linearVelocity = Vector3.zero;
        heldBody.angularVelocity = Vector3.zero;
        heldBody.useGravity = false;
        heldBody.isKinematic = true;
        heldBody.detectCollisions = false;

        // CharacterControllerはRigidbody設定だけでは塞がれる場合があるため、Colliderも明示的に止めます。
        SetHeldCollidersEnabled(false);
        //磯田
        if (flashLight != null)
            flashLight.intensity = carryingIntensity;
        Debug.Log("ライトを暗くしました");
    }

    private void ThrowHeldItem()
    {
        Rigidbody body = heldBody;
        heldBody = null;
        heldRotationOffset = Quaternion.identity;

        // Itemを再び物理演算へ戻してから、視点方向へ瞬間的な力を加えます。
        body.detectCollisions = true;
        body.isKinematic = false;
        body.useGravity = true;
        body.GetComponent<ItemGroundFriction>()?.ResetContact();
        SetHeldCollidersEnabled(true);
        DecoItem decoItem = body.GetComponent<DecoItem>();
        if (decoItem != null)
            decoItem.MarkThrownByPlayer();
        Vector3 throwDirection =
            (mainCamera.transform.forward + Vector3.up * throwUpwardBoost).normalized;
        body.AddForce(throwDirection * throwForce, ForceMode.Impulse);
        FireworkProjectile firework = body.GetComponent<FireworkProjectile>();
        if (firework != null)
            firework.Launch(throwDirection);
        PlayerThrownItem thrownItem = body.GetComponent<PlayerThrownItem>();
        if (thrownItem == null)
            thrownItem = body.gameObject.AddComponent<PlayerThrownItem>();
        thrownItem.Arm(throwDirection * throwForce);
        heldColliders = null;
        //磯田
        if (flashLight != null)
        {
            flashLight.intensity = normalIntensity;
            Debug.Log("離したのでライトを戻しました");

        }
    }

    private void OnDisable()
    {
        if (heldBody == null)
            return;

        // Play Mode終了などで無効化された場合は、Itemの元の物理設定を復元します。
        heldBody.detectCollisions = true;
        heldBody.useGravity = originalUseGravity;
        heldBody.isKinematic = originalIsKinematic;
        SetHeldCollidersEnabled(true);
        DecoItem decoItem = heldBody.GetComponent<DecoItem>();
        if (decoItem != null)
            decoItem.MarkPlayerTouched();
        heldBody = null;
        heldColliders = null;
        heldRotationOffset = Quaternion.identity;
        //磯田
        if (flashLight != null)
        {
            flashLight.intensity = normalIntensity;
        }
    }

    private void SetHeldCollidersEnabled(bool enabled)
    {
        if (heldColliders == null)
            return;

        foreach (Collider itemCollider in heldColliders)
        {
            if (itemCollider != null)
                itemCollider.enabled = enabled;
        }
    }
}
