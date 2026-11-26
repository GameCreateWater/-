using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>ランダムな間隔でフィーバーを開始し、壊れた墓を各フィーバー1回だけ再生します。</summary>
public sealed class GraveFeverManager : MonoBehaviour
{
    [Header("Fever Timing")]
    [SerializeField, Min(0.1f)] private float minimumInterval = 12f;
    [SerializeField, Min(0.1f)] private float maximumInterval = 25f;
    [SerializeField, Min(0.1f)] private float feverDuration = 8f;
    [SerializeField, Min(0.05f)] private float regenerationCheckInterval = 0.25f;

    public bool IsFeverActive { get; private set; }

    private readonly HashSet<BreakableEnemyContainer> regeneratedThisFever = new();

    private void Start()
    {
        StartCoroutine(FeverLoop());
    }

    private IEnumerator FeverLoop()
    {
        while (true)
        {
            float minimum = Mathf.Max(0.1f, minimumInterval);
            float maximum = Mathf.Max(minimum, maximumInterval);
            yield return new WaitForSeconds(Random.Range(minimum, maximum));
            yield return RunFever();
        }
    }

    private IEnumerator RunFever()
    {
        IsFeverActive = true;
        regeneratedThisFever.Clear();
        float endsAt = Time.time + feverDuration;
        WaitForSeconds wait = new(Mathf.Max(0.05f, regenerationCheckInterval));

        while (Time.time < endsAt)
        {
            BreakableEnemyContainer[] graves =
                FindObjectsByType<BreakableEnemyContainer>(FindObjectsSortMode.None);
            foreach (BreakableEnemyContainer grave in graves)
            {
                if (grave == null || regeneratedThisFever.Contains(grave) || !grave.IsBroken)
                    continue;

                if (grave.TryRegenerate())
                    regeneratedThisFever.Add(grave);
            }

            yield return wait;
        }

        IsFeverActive = false;
    }
}
