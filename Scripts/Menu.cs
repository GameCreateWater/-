using UnityEngine;
using UnityEngine.InputSystem;

public class Menu : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;

    private bool isOpen = false;
    private GameTimer gameTimer;

    void Start()
    {
        gameTimer = FindFirstObjectByType<GameTimer>();
        GamepadMenuNavigation.EnsureEventSystem();
        if (pausePanel != null)
            pausePanel.SetActive(false);
        MenuButtonFocus.Install(pausePanel);
    }

    void Update()
    {
        if(gameTimer!=null && gameTimer.IsStarting)return;
        // リザルト中はEscでポーズ状態を切り替えず、停止状態を維持します。
        if (gameTimer != null && gameTimer.IsResultActive)
        {
            isOpen = false;
            if (pausePanel != null && pausePanel.activeSelf)
                pausePanel.SetActive(false);
            if (gameTimer.IsScoreResultVisible && Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
                gameTimer.BackToTitle();
            return;
        }

        bool pausePressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        if (isOpen && Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
        {
            ResumeGame();
            return;
        }
        if (pausePressed)
        {
            isOpen = !isOpen;

            if (pausePanel != null)
                pausePanel.SetActive(isOpen);

            if (isOpen)
            {
                Time.timeScale = 0f;           // ゲーム停止
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                GamepadMenuNavigation.SelectFirst(pausePanel);
            }
            else
            {
                Time.timeScale = 1f;           // ゲーム再開
                PlayerController.ResumeCursor();
                GamepadMenuNavigation.BlockGameplayInput();
                if (UnityEngine.EventSystems.EventSystem.current != null)
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            }
        }
        if (isOpen) GamepadMenuNavigation.MaintainSelection(pausePanel);
    }

    public void TitleBack(string name)
    {
        SceneLoader.instance.SceneChange(name);
    }
    public void ResumeGame()
    {
        // リザルト画面とポーズ画面が同時に存在してもゲームを再開させません。
        if (gameTimer != null && gameTimer.IsResultActive)
            return;

        isOpen = false;
        if (pausePanel != null)
            pausePanel.SetActive(false);

        Time.timeScale = 1f;
        GamepadMenuNavigation.BlockGameplayInput();
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);

        PlayerController.ResumeCursor();
    }
}
