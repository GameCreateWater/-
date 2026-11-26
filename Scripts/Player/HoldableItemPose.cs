using UnityEngine;

/// <summary>プレイヤーがアイテムを保持している間の固有の向きを設定します。</summary>
[DisallowMultipleComponent]
public sealed class HoldableItemPose : MonoBehaviour
{
    [Header("Held Pose")]
    [Tooltip("カメラ正面を基準に加える、保持中の回転角度です。")]
    [SerializeField] private Vector3 heldEulerAngles;

    public Quaternion HeldRotationOffset => Quaternion.Euler(heldEulerAngles);
}
