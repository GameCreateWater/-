using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>元のイラストを保ち、選択中のボタンに枠とお化けを表示する。</summary>
public sealed class MenuButtonFocus : MonoBehaviour, IPointerEnterHandler
{
    private UnityEngine.UI.Button button;
    private UnityEngine.UI.Outline border;
    private UnityEngine.UI.Image spirit;
    private Vector3 restScale;

    public static void Install(GameObject panel)
    {
        if (panel == null) return;
        foreach (var b in panel.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            if (b.GetComponent<MenuButtonFocus>() == null && b.GetComponent<ResultCharmSelection>() == null)
                b.gameObject.AddComponent<MenuButtonFocus>().Configure(b);
    }
    private void Configure(UnityEngine.UI.Button target)
    {
        button=target; restScale=transform.localScale;
        // 元のボタン画像と子のイラストをそのまま表示する。
        border=gameObject.AddComponent<UnityEngine.UI.Outline>();
        border.effectColor=new Color(.25f,.9f,1);border.effectDistance=new Vector2(5,-5);
        if(gameObject.scene.name=="TitleScene" && GameUiTheme.Current!=null && GameUiTheme.Current.spirit!=null)
        {
            var soul=new GameObject("Selection Spirit",typeof(RectTransform),typeof(UnityEngine.UI.Image));
            soul.transform.SetParent(transform,false);spirit=soul.GetComponent<UnityEngine.UI.Image>();
            spirit.sprite=GameUiTheme.Current.spirit;spirit.preserveAspect=true;spirit.raycastTarget=false;
            spirit.color=new Color(.4f,.95f,1);spirit.enabled=false;
            var r=spirit.rectTransform;r.anchorMin=new Vector2(-.13f,.22f);r.anchorMax=new Vector2(.03f,.78f);
            r.offsetMin=r.offsetMax=Vector2.zero;
        }
    }
    public void OnPointerEnter(PointerEventData data)
    {if(button!=null&&button.IsInteractable())EventSystem.current?.SetSelectedGameObject(gameObject);}
    private void Update()
    {
        if(button==null)return;
        bool selected=EventSystem.current!=null&&EventSystem.current.currentSelectedGameObject==gameObject;
        border.enabled=selected;
        if(spirit!=null)
        {
            spirit.enabled=selected;
            spirit.rectTransform.anchoredPosition=Vector2.up*(Mathf.Sin(Time.unscaledTime*3)*5);
        }
        transform.localScale=Vector3.Lerp(transform.localScale,restScale*(selected?1.035f:1),1-Mathf.Exp(-18*Time.unscaledDeltaTime));
    }
}
