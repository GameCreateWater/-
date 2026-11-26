using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>敵1種類分の表示名、Prefab、EnemyTypeをまとめたテーブル行です。</summary>
[Serializable]
public sealed class EnemySpawnEntry
{
    [SerializeField] private string displayName;
    [SerializeField] private EnemyType type;
    [FormerlySerializedAs("level1Prefab")]
    [SerializeField] private GameObject enemyPrefab;
    [Header("Motions")]
    [SerializeField] private Avatar targetAvatar;
    [SerializeField] private AnimationClip walkMotion;
    [SerializeField] private AnimationClip attackMotion;
    [SerializeField] private AnimationClip ascendMotion;

    public string DisplayName => displayName;
    public EnemyType Type => type;

    public GameObject EnemyPrefab => enemyPrefab;
    public AnimationClip WalkMotion => walkMotion;
    public Avatar TargetAvatar => targetAvatar;
    public AnimationClip AttackMotion => attackMotion;
    public AnimationClip AscendMotion => ascendMotion;
}

/// <summary>
/// 墓のEnemyTypeから、生成すべき敵Prefabを検索するScriptableObjectテーブルです。
/// ProjectウィンドウのCreateメニューから同じ形式のテーブルを追加できます。
/// </summary>
[CreateAssetMenu(fileName = "EnemySpawnTable", menuName = "HakaArashi/Enemy Spawn Table")]
public sealed class EnemySpawnTable : ScriptableObject
{
    [SerializeField] private List<EnemySpawnEntry> entries = new();

    /// <summary>指定typeと一致する最初の有効な敵Prefabを返します。</summary>
    public bool TryGetPrefab(EnemyType type, out GameObject prefab)
    {
        foreach (EnemySpawnEntry entry in entries)
        {
            if (entry != null && entry.Type == type)
            {
                prefab = entry.EnemyPrefab;
                return prefab != null;
            }
        }

        prefab = null;
        return false;
    }

    public bool TryGetMotions(
        EnemyType type,
        out Avatar avatar,
        out AnimationClip walk,
        out AnimationClip attack,
        out AnimationClip ascend)
    {
        foreach (EnemySpawnEntry entry in entries)
        {
            if (entry == null || entry.Type != type)
                continue;

            avatar = entry.TargetAvatar;
            walk = entry.WalkMotion;
            attack = entry.AttackMotion;
            ascend = entry.AscendMotion;
            return true;
        }

        avatar = null;
        walk = null;
        attack = null;
        ascend = null;
        return false;
    }
}
