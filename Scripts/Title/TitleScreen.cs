using UnityEngine;
using UnityEngine.UI;

/// <summary>タイトル画面の初期化とゲーム開始処理を担当します。</summary>
public sealed class TitleScreen : MonoBehaviour
{
    [SerializeField] private string sceneName;
    [SerializeField] private Text bestScoreText;
    [SerializeField] private GameObject setei;
    private GameObject MenuRoot => bestScoreText != null ? bestScoreText.canvas.gameObject
        : setei != null && setei.transform.parent != null ? setei.transform.parent.gameObject : gameObject;
    private GameObject settingsOpener;

    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (bestScoreText != null)
            bestScoreText.text = $"BEST SCORE  {PlayerPrefs.GetInt(GameTimer.BestScoreKey, 0)}";
    }

    public void StartGame()
    {
        GamepadMenuNavigation.BlockGameplayInput();
        SceneLoader.instance.SceneChange(sceneName);
    }

    private void Start()
    {
        GamepadMenuNavigation.EnsureEventSystem();
        MenuButtonFocus.Install(MenuRoot);
        SelectStartButton();
    }

    private void Update()
    {
        bool settingsOpen = setei != null && setei.activeInHierarchy;
        if (settingsOpen && UnityEngine.InputSystem.Gamepad.current != null
            && UnityEngine.InputSystem.Gamepad.current.buttonEast.wasPressedThisFrame)
        {
            Settei();
            return;
        }
        GamepadMenuNavigation.MaintainSelection(settingsOpen ? setei : MenuRoot);
    }

    public void Settei()
    {
        if (!setei.activeSelf && UnityEngine.EventSystems.EventSystem.current != null)
            settingsOpener = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
        setei.SetActive(!setei.activeInHierarchy);
        if (setei.activeInHierarchy) GamepadMenuNavigation.SelectFirst(setei);
        else if (settingsOpener != null && settingsOpener.activeInHierarchy
            && UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(settingsOpener);
        else SelectStartButton();
    }

    private void SelectStartButton()
    {
        foreach (var button in MenuRoot.GetComponentsInChildren<UnityEngine.UI.Button>())
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                if (button.onClick.GetPersistentTarget(i) == this
                    && button.onClick.GetPersistentMethodName(i) == nameof(StartGame))
                {
                    button.Select();
                    return;
                }
        GamepadMenuNavigation.SelectFirst(MenuRoot);
    }
}
