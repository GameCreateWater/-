using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>ロード表示を最低時間だけ見せた後、GameSceneを非同期で読み込みます。</summary>
public sealed class LoadingScreen : MonoBehaviour
{
    [SerializeField, Min(0f)] private float minimumDisplaySeconds = 0.8f;
    private GUIStyle loadingStyle;

    private void Start()
    {
        EnsureCamera();
        StartCoroutine(LoadGame());
    }

    private static void EnsureCamera()
    {
        // ロードシーンのカメラ参照が欠けた場合も、暗色背景を描画して自動復旧します。
        if (Camera.main != null)
            return;

        GameObject cameraObject = new("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.01f, 0.015f, 0.03f);
        cameraObject.AddComponent<AudioListener>();
    }

    private IEnumerator LoadGame()
    {
        // 短すぎるロードでも画面が一瞬で消えないよう、最低表示時間を設けます。
        yield return new WaitForSecondsRealtime(minimumDisplaySeconds);
        AsyncOperation operation = SceneManager.LoadSceneAsync(SceneLoader.instance.nextSceneName);
        while (!operation.isDone)
            yield return null;
    }

    private void OnGUI()
    {
        loadingStyle ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            font = GameUiTheme.Font,
            fontSize = 42,
            fontStyle = FontStyle.Bold
        };
        GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height), "LOADING...", loadingStyle);
    }
}
