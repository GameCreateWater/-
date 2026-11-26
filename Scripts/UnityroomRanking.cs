using System.Reflection;
using UnityEngine;
using unityroom.Api;

/// <summary>unityroomのボードNo.1へゲーム終了時のスコアを送信します。</summary>
public static class UnityroomRanking
{
    private const int BoardNo = 1;
    private const string KeyResourceName = "UnityroomHmacKey";

    public static void SendScore(int score)
    {
        if (!EnsureClient())
            return;

        UnityroomApiClient.Instance.SendScore(
            BoardNo,
            score,
            ScoreboardWriteMode.HighScoreDesc);
    }

    private static bool EnsureClient()
    {
        if (Object.FindFirstObjectByType<UnityroomApiClient>() != null)
            return true;

        TextAsset keyAsset = Resources.Load<TextAsset>(KeyResourceName);
        if (keyAsset == null || string.IsNullOrWhiteSpace(keyAsset.text))
        {
            Debug.LogWarning("[unityroom] Assets/Resources/UnityroomHmacKey.txt がありません。スコア送信をスキップします。");
            return false;
        }

        GameObject clientObject = new("UnityroomApiClient");
        clientObject.SetActive(false);
        UnityroomApiClient client = clientObject.AddComponent<UnityroomApiClient>();

        FieldInfo hmacKeyField = typeof(UnityroomApiClient).GetField(
            "HmacKey",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (hmacKeyField == null)
        {
            Object.Destroy(clientObject);
            Debug.LogError("[unityroom] HMACキー設定欄が見つかりません。ライブラリのバージョンを確認してください。");
            return false;
        }

        hmacKeyField.SetValue(client, keyAsset.text.Trim());
        clientObject.SetActive(true);
        return true;
    }
}
