using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "EnemyScaleUpStatus", menuName = "Scriptable Objects/EnemyScaleUpStatus")]
public sealed class EnemyScaleUpStatus : ScriptableObject
{
    [Header("Special Enemy")]
    [FormerlySerializedAs("spawnPersent")]
    [SerializeField, Range(0f, 1f)] private float spawnChance = 0.05f;

    [Header("Absorption Growth")]
    [FormerlySerializedAs("upScale")]
    [SerializeField, Min(0f)] private float scaleIncrease = 1f;
    [SerializeField, Min(0.01f)] private float maximumScale = 5f;

    [Header("Life")]
    [SerializeField, Min(1)] private int absorberLife = 3;

    public float SpawnChance => spawnChance;
    public float ScaleIncrease => scaleIncrease;
    public float MaximumScale => maximumScale;
    public int AbsorberLife => absorberLife;
}
