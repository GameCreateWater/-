using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>デコ1種類分の名前、EnemyType、Prefabをまとめたテーブル行です。</summary>
[Serializable]
public sealed class DecoItemEntry
{
    [SerializeField] private string displayName;
    [SerializeField] private EnemyType type;
    [SerializeField] private GameObject prefab;

    // AI-ASSISTED START: ユーザー提案の3段階の抽選重みを設定します。
    [Header("出現確率の重み（合計に対する比率）")]
    [Tooltip("ノーマル時の重み。0なら出現しません。")]
    [SerializeField, Min(0f)] private float normalWeight = 1f;
    [Tooltip("BGM変化後（MidGame）の重み。0なら出現しません。")]
    [SerializeField, Min(0f)] private float bgmChangedWeight = 1f;
    [Tooltip("背景変化後（Endgame）の重み。0なら出現しません。")]
    [SerializeField, Min(0f)] private float backgroundChangedWeight = 1f;

    /// <summary>現在の演出段階の重みを返し、負数や無効な数値は抽選から除外します。</summary>
    public float GetSpawnWeight(DecorationBgmController.GameMode mode)
    {
        float weight = mode switch
        {
            DecorationBgmController.GameMode.MidGame => bgmChangedWeight,
            DecorationBgmController.GameMode.Endgame => backgroundChangedWeight,
            _ => normalWeight
        };
        return float.IsNaN(weight) || float.IsInfinity(weight) || weight <= 0f ? 0f : weight;
    }
    // AI-ASSISTED END

    public string DisplayName => displayName;
    public EnemyType Type => type;
    public GameObject Prefab => prefab;
}

/// <summary>
/// EnemyTypeから対応するデコItem Prefabを検索できるScriptableObjectテーブルです。
/// ProjectウィンドウのCreateメニューから追加することもできます。
/// </summary>
[CreateAssetMenu(fileName = "DecoItemTable", menuName = "HakaArashi/Deco Item Table")]
public sealed class DecoItemTable : ScriptableObject
{
    [SerializeField] private List<DecoItemEntry> entries = new();

    public IReadOnlyList<DecoItemEntry> Entries => entries;

    /// <summary>指定typeと一致する最初の有効なデコPrefabを返します。</summary>
    public bool TryGetPrefab(EnemyType type, out GameObject prefab)
    {
        foreach (DecoItemEntry entry in entries)
        {
            if (entry != null && entry.Type == type && entry.Prefab != null)
            {
                prefab = entry.Prefab;
                return true;
            }
        }

        prefab = null;
        return false;
    }

    /// <summary>登録済みの有効なデコPrefabから、ランダムに1つ返します。</summary>
    public bool TryGetRandomPrefab(out GameObject prefab)
    {
        List<GameObject> validPrefabs = new();
        foreach (DecoItemEntry entry in entries)
        {
            if (entry != null && entry.Prefab != null)
                validPrefabs.Add(entry.Prefab);
        }

        if (validPrefabs.Count == 0)
        {
            prefab = null;
            return false;
        }

        prefab = validPrefabs[UnityEngine.Random.Range(0, validPrefabs.Count)];
        return true;
    }
}
