using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

/// <summary>PADでメニューへ入り、決定・キャンセル後に安全にゲームへ戻るための共通処理。</summary>
public static class GamepadMenuNavigation
{
    private static int blockInputThroughFrame = -1;
    public static bool GameplayInputBlocked => Time.frameCount <= blockInputThroughFrame;
    // UIを閉じた決定入力が、そのままゲーム中の操作として使われるのを防ぐ。
    public static void BlockGameplayInput() => blockInputThroughFrame = Time.frameCount + 1;

    // PADでUIを操作するためのEventSystemを用意する。
    public static void EnsureEventSystem()
    {
        var events = EventSystem.current;
        if (events == null)
            events = new GameObject("EventSystem").AddComponent<EventSystem>();
        var module = events.GetComponent<InputSystemUIInputModule>();
        if (module == null)
        {
            foreach (var oldModule in events.GetComponents<BaseInputModule>()) oldModule.enabled = false;
            module = events.gameObject.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }
        else if (module.actionsAsset == null) module.AssignDefaultActions();
        module.deselectOnBackgroundClick = false;
        events.sendNavigationEvents = true;
    }

    // パネルを開いたときに、操作できる最初の選択先へフォーカスする。
    public static void SelectFirst(GameObject panel)
    {
        if (panel == null || !panel.activeInHierarchy || EventSystem.current == null) return;
        foreach (var selectable in panel.GetComponentsInChildren<UnityEngine.UI.Selectable>())
            if (selectable.IsActive() && selectable.IsInteractable())
            {
                EventSystem.current.SetSelectedGameObject(selectable.gameObject);
                return;
            }
    }

    // マウス操作などで選択が外れても、PAD操作を再開できるように選択先を補う。
    public static void MaintainSelection(GameObject panel)
    {
        if (Gamepad.current == null || panel == null || EventSystem.current == null) return;
        var selected = EventSystem.current.currentSelectedGameObject;
        if (selected == null || !selected.activeInHierarchy || !selected.transform.IsChildOf(panel.transform))
            SelectFirst(panel);
    }
}
