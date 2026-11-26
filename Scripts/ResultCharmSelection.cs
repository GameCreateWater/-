using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>PADの選択先を、お札の明るさ・縁・人魂で常に明示する。</summary>
public sealed class ResultCharmSelection : MonoBehaviour, IPointerEnterHandler
{
    private UnityEngine.UI.Button button;
    private UnityEngine.UI.Image paper, spirit;
    private UnityEngine.UI.Outline outline;
    private UnityEngine.UI.Text label;
    private string caption;
    public void Initialize(UnityEngine.UI.Button target,UnityEngine.UI.Image image,UnityEngine.UI.Outline border,UnityEngine.UI.Image soul)
    {
        button=target;paper=image;outline=border;spirit=soul;
        label=transform.Find("Charm Label").GetComponent<UnityEngine.UI.Text>();caption=label.text;
    }
    public void OnPointerEnter(PointerEventData data)
    {if(button!=null && button.IsInteractable())EventSystem.current?.SetSelectedGameObject(gameObject);}
    private void Update()
    {
        if(button==null)return;
        bool selected=EventSystem.current!=null && EventSystem.current.currentSelectedGameObject==gameObject;
        outline.enabled=selected; spirit.enabled=selected;
        label.text=selected?"▶ "+caption:caption;
        paper.color=selected?new Color(1,1,.95f):new Color(.64f,.61f,.57f);
        transform.localScale=Vector3.Lerp(transform.localScale,Vector3.one*(selected?1.045f:1),1-Mathf.Exp(-18*Time.unscaledDeltaTime));
        spirit.rectTransform.anchoredPosition=new Vector2(0,Mathf.Sin(Time.unscaledTime*3)*5);
    }
}
