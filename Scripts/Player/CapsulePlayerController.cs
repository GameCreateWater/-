using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

/// <summary>
/// カプセル型プレイヤーの移動、ジャンプ、FPSカメラ、押し出し攻撃をまとめて制御します。
/// キーボードとゲームパッドの両方に対応しています。
/// </summary>
[RequireComponent(typeof(CharacterController))]
public sealed class PlayerController : MonoBehaviour
{
    // Inspectorから歩行速度と走行速度を調整できます。
    [Header("Movement")]
    [SerializeField, Min(0f)] private float walkSpeed = 4f;
    [SerializeField, Min(0f)] private float sprintSpeed = 7f;
    private bool sprintOn = false;

    [Header("Knockback")]
    [SerializeField, Min(0.01f)] private float knockbackDeceleration = 14f;

    [Header("Footsteps")]
    [SerializeField] private AudioClip walkClip;
    [SerializeField] private AudioMixerGroup seMixerGroup;
    [SerializeField, Range(0f, 1f)] private float walkVolume = 0.7f;

    // CharacterControllerは重力を自動適用しないため、このスクリプト内で計算します。
    [Header("Jump")]
    [SerializeField, Min(0f)] private float jumpHeight = 1.5f;
    [SerializeField] private float gravity = -24f;
    [SerializeField, Min(0f)] private float groundedForce = 2f;

    // FPS視点の高さと、マウス／右スティックの感度設定です。
    [Header("Camera")]
    [SerializeField, Range(0.5f, 2f)] private float eyeHeight = 0.75f;
    [SerializeField, Min(0f)] private float mouseSensitivity = 0.12f;
    [SerializeField, Min(0f)] private float gamepadLookSpeed = 160f;
    [SerializeField, Range(1f, 89f)] private float maxLookAngle = 85f;
    [SerializeField, Range(0.5f, 2f)] private float _cameraSpeed;

    private CharacterController controller;
    private Camera mainCamera;
    private Vector3 planarVelocity;
    private Vector3 knockbackVelocity;
    private float verticalVelocity;
    private float yaw;
    private float pitch;
    private float stunnedUntil;
    private PlayerStunFeedback stunFeedback;
    private AudioSource walkAudio;
    public static bool isStunned =false;

    public static GameObject player;

    /// <summary>現在プレイヤーが獲得しているスコアです。</summary>
    public int Score = 0;

    /// <summary>スコアが変化したとき、実際の増減値を画面演出へ通知します。</summary>
    public event System.Action<int> ScoreAdded;

    /// <summary>コンテナ破壊などで獲得したスコアを加算します。</summary>
    public void AddScore(int amount)
    {
        int previousScore = Score;
        Score = Mathf.Max(0, Score + amount);
        int changedAmount = Score - previousScore;
        if (changedAmount != 0)
            ScoreAdded?.Invoke(changedAmount);
    }

    /// <summary>敵に捕まったとき、指定秒数だけプレイヤーの操作を停止します。</summary>
    public void ApplyStun(float duration)
    {
        if (duration <= 0f)
            return;

        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
        planarVelocity = Vector3.zero;
        isStunned = true;
        stunFeedback?.PlayUntil(stunnedUntil);
    }

    // AI-ASSISTED START: 敵の攻撃を受けた際の演出を再生します。
    /// <summary>操作を止めず、指定秒数だけ青い炎と効果音を再生します。</summary>
    public void PlayHitFeedback(float duration)
    {
        if (duration <= 0f)
            return;

        stunFeedback?.PlayUntil(Time.time + duration);
    }
    // AI-ASSISTED END

    /// <summary>操作を止めず、指定方向へプレイヤーを吹き飛ばします。</summary>
    public void ApplyKnockback(Vector3 direction, float horizontalPower, float upwardPower)
    {
        Vector3 horizontalDirection = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
        if (horizontalDirection.sqrMagnitude < 0.001f)
            horizontalDirection = transform.forward;

        knockbackVelocity = horizontalDirection * Mathf.Max(0f, horizontalPower) +
                            Vector3.up * Mathf.Max(0f, upwardPower);
    }

    private void Awake()
    {
        player = this.gameObject;
        // 同じGameObjectに付いているCharacterControllerと、Main Cameraを取得します。
        controller = GetComponent<CharacterController>();
        walkAudio = gameObject.AddComponent<AudioSource>();
        walkAudio.clip = walkClip;
        walkAudio.outputAudioMixerGroup = seMixerGroup;
        walkAudio.playOnAwake = false;
        walkAudio.loop = true;
        walkAudio.volume = walkVolume;
        _cameraSpeed = PlayerPrefs.GetInt("cameraSpeed", 1);
        stunFeedback = GetComponent<PlayerStunFeedback>();
        if (stunFeedback == null)
            stunFeedback = gameObject.AddComponent<PlayerStunFeedback>();
        mainCamera = Camera.main;
        yaw = transform.eulerAngles.y;
        ResumeCursor();
    }

    private void Update()
    {
        // リザルトなどでゲームが停止中の場合は、視点を含む全プレイヤー入力を無効化します。
        // これによりGUIボタンのクリックでカーソルが再ロックされることを防ぎます。
        if (Time.timeScale <= 0f || GamepadMenuNavigation.GameplayInputBlocked)
        {
            if (walkAudio != null && walkAudio.isPlaying)
                walkAudio.Stop();
            return;
        }

        // 視点と押し出し入力は毎フレーム先に処理します。
        UpdateLook();

        // スタン中も重力は適用しますが、移動・ジャンプ・押し出し入力は受け付けません。
        isStunned = Time.time < stunnedUntil;

        // 入力方向をプレイヤーの向き（FPS視点の左右・前後）へ変換します。
        Vector2 input = isStunned ? Vector2.zero : ReadMoveInput();
        bool sprinting = IsSprintHeld();
        sprintOn = sprintOn ? true : sprinting;
        if (input.x == 0 && input.y ==0)
        {
            sprintOn = false;
        }
        float targetSpeed = sprintOn ? sprintSpeed : walkSpeed;
        Vector3 targetVelocity = (transform.right * input.x + transform.forward * input.y) * targetSpeed;

        // 補間を使わず入力速度を直接反映し、キーを離した瞬間にピタッと停止させます。
        planarVelocity = targetVelocity;

        if (controller.isGrounded)
        {
            // 接地中にわずかな下向き速度を残し、坂や段差でも接地を安定させます。
            if (verticalVelocity < 0f)
                verticalVelocity = -groundedForce;

            if (!isStunned && WasJumpPressed())
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;
        controller.Move(
            (planarVelocity + Vector3.up * verticalVelocity + knockbackVelocity) * Time.deltaTime);
        knockbackVelocity = Vector3.MoveTowards(
            knockbackVelocity,
            Vector3.zero,
            knockbackDeceleration * Time.deltaTime);
        UpdateWalkAudio();
    }

    private void UpdateWalkAudio()
    {
        if (walkAudio == null || walkAudio.clip == null)
            return;

        bool isWalking = !isStunned && controller.isGrounded &&
                         planarVelocity.sqrMagnitude > 0.01f;
        if (isWalking && !walkAudio.isPlaying)
        {
            walkAudio.pitch = Random.Range(0.95f, 1.05f);
            walkAudio.Play();
        }
        else if (!isWalking && walkAudio.isPlaying)
        {
            walkAudio.Stop();
        }
    }

    private void OnDisable()
    {
        if (walkAudio != null)
            walkAudio.Stop();
    }

    private void LateUpdate()
    {
        // プレイヤー移動後にカメラ位置を更新し、カメラのガタつきを抑えます。
        if (mainCamera == null)
            mainCamera = Camera.main;
        if (mainCamera == null)
            return;

        mainCamera.transform.SetPositionAndRotation(
            transform.position + Vector3.up * eyeHeight,
            Quaternion.Euler(pitch * _cameraSpeed, yaw * _cameraSpeed, 0f));
    }

    private void UpdateLook()
    {
        // Escでマウスカーソルを解放し、左クリックでゲーム画面へ戻します。
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            bool wasUnlocked=Cursor.lockState!=CursorLockMode.Locked;
            LockCursor();
            if(wasUnlocked)GamepadMenuNavigation.BlockGameplayInput();
        }

        // マウス移動量と右スティック入力を同じ視点回転量へまとめます。
        Vector2 look = Vector2.zero;
        if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
            look += Mouse.current.delta.ReadValue() * mouseSensitivity;

        if (Gamepad.current != null)
            look += Gamepad.current.rightStick.ReadValue() * gamepadLookSpeed * Time.deltaTime;

        yaw += look.x;
        pitch = Mathf.Clamp(pitch - look.y, -maxLookAngle, maxLookAngle);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private static void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    /// <summary>Webのマウスロックはユーザーのクリックで要求する。PADはロックなしでも操作できる。</summary>
    public static void ResumeCursor()
    {
        if(Application.platform==RuntimePlatform.WebGLPlayer)
        {
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        else LockCursor();
    }

    private static Vector2 ReadMoveInput()
    {
        // WASD／矢印キーと左スティックを比較し、強い方の入力を使用します。
        Vector2 input = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1f;
        }

        if (Gamepad.current != null)
        {
            Vector2 stick = Gamepad.current.leftStick.ReadValue();
            if (stick.sqrMagnitude > input.sqrMagnitude)
                input = stick;
        }

        return Vector2.ClampMagnitude(input, 1f);
    }

    private static bool IsSprintHeld()
    {
        // Shiftまたは左スティック押し込み中は走行します。
        bool keyboard = Keyboard.current != null &&
                        (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
        bool gamepad = Gamepad.current != null && Gamepad.current.leftStickButton.isPressed;
        return keyboard || gamepad;
    }

    private static bool WasJumpPressed()
    {
        // Spaceまたはゲームパッド南ボタンを押したフレームだけジャンプします。
        bool keyboard = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        bool gamepad = Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;
        return keyboard || gamepad;
    }
}
