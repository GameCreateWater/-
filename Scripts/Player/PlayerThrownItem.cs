using System.Collections.Generic;
using UnityEngine;

/// <summary>プレイヤーが投げたアイテムの投擲情報を、着弾判定まで保持します。</summary>
[DisallowMultipleComponent]
public sealed class PlayerThrownItem : MonoBehaviour
{
    private const float DamageWindow = 5f;

    private readonly HashSet<int> hitEnemies = new();
    private Vector3 throwVelocity;
    private float expiresAt;

    public void Arm(Vector3 velocity)
    {
        throwVelocity = velocity;
        expiresAt = Time.time + DamageWindow;
        hitEnemies.Clear();
    }

    public void Disarm()
    {
        expiresAt = 0f;
        hitEnemies.Clear();
    }

    public bool TryConsumeHit(int enemyInstanceId, out Vector3 velocity)
    {
        velocity = throwVelocity;
        if (Time.time > expiresAt || hitEnemies.Contains(enemyInstanceId))
            return false;

        hitEnemies.Add(enemyInstanceId);
        return true;
    }
}
