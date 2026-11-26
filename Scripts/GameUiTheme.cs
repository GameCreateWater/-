using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Webにも同梱する日本語フォントと、お札UIの素材を共有する。</summary>
public sealed class GameUiTheme : ScriptableObject
{
    public Sprite paper, spirit;
    private static GameUiTheme theme;
    private static Font font;
    public static GameUiTheme Current => theme != null ? theme : theme = Resources.Load<GameUiTheme>("GameUiTheme");
    public static Font Font => font != null ? font : font = Resources.Load<Font>("Fonts/MPLUSRounded1c-Bold");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InstallFonts()
    {
        SceneManager.sceneLoaded -= ApplyFonts;
        SceneManager.sceneLoaded += ApplyFonts;
    }
    private static void ApplyFonts(Scene scene, LoadSceneMode mode)
    {
        // OSフォントを参照せず、非表示の設定画面や結果画面にも同じFontを割り当てる。
        foreach (var root in scene.GetRootGameObjects())
            foreach (var text in root.GetComponentsInChildren<UnityEngine.UI.Text>(true)) text.font = Font;
    }
}
