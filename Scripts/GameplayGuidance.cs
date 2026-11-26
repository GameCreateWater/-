using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>開始案内、拾う対象、投げる操作、命中を、同梱フォントのUIで伝える。</summary>
public sealed class GameplayGuidance : MonoBehaviour
{
    public static GameplayGuidance Instance { get; private set; }
    private PlayerItemGrabber grabber;
    private GameTimer timer;
    private Canvas canvas;
    private UnityEngine.UI.Text reticle,prompt;
    private bool introducing;

    public void Initialize(GameTimer owner)
    {
        Instance=this;timer=owner;grabber=FindFirstObjectByType<PlayerItemGrabber>();
        var root=new GameObject("Gameplay Guidance",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,gameObject.scene);
        canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=150;
        var scaler=root.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
        reticle=Label(canvas.transform,"Aim","＋",new Vector2(.47f,.46f),new Vector2(.53f,.54f),36);
        var border=reticle.gameObject.AddComponent<UnityEngine.UI.Outline>();border.effectColor=Color.black;border.effectDistance=new Vector2(2,-2);
        prompt=Label(canvas.transform,"Item Action","",new Vector2(.25f,.36f),new Vector2(.75f,.43f),29);
        var shadow=prompt.gameObject.AddComponent<UnityEngine.UI.Outline>();shadow.effectColor=Color.black;shadow.effectDistance=new Vector2(2,-2);
    }

    public IEnumerator BeginRound()
    {
        introducing=true;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        var panel=new GameObject("How To Play",typeof(RectTransform),typeof(UnityEngine.UI.Image));panel.transform.SetParent(canvas.transform,false);
        Place(panel.GetComponent<RectTransform>(),new Vector2(.12f,.32f),new Vector2(.88f,.68f));
        panel.GetComponent<UnityEngine.UI.Image>().color=new Color(.025f,.045f,.085f,.98f);
        Label(panel.transform,"Goal","デコって、荒らして、成仏させて！",new Vector2(.05f,.43f),new Vector2(.95f,.85f),54);
        // シーン移動後は追加の決定操作を要求せず、文言と3秒の予告から自動開始する。
        var start=Label(panel.transform,"Begin","3",new Vector2(.06f,.1f),new Vector2(.94f,.36f),60);
        for(int n=3;n>0;n--){start.text=n.ToString();yield return new WaitForSecondsRealtime(1);}
        Destroy(panel);introducing=false;
        GamepadMenuNavigation.BlockGameplayInput();Time.timeScale=1;
        PlayerController.ResumeCursor();
    }
    private void LateUpdate()
    {
        if(canvas==null)return;
        bool playing=!introducing && timer!=null && !timer.IsStarting && !timer.IsResultActive && Time.timeScale>0;
        reticle.enabled=prompt.enabled=playing;
        if(!playing)return;
        string key=Gamepad.current!=null?"RT":"左クリック";
        bool target=grabber!=null && grabber.CandidateBody!=null;
        reticle.text=target?"〇":"＋";reticle.color=target?new Color(.35f,1,1):Color.white;
        prompt.text=grabber!=null&&grabber.IsHolding ? key+"  投げる" : target ? key+"  拾う" : "";
        if(Application.platform==RuntimePlatform.WebGLPlayer && Cursor.lockState!=CursorLockMode.Locked && Gamepad.current==null)
            prompt.text="クリックして視点操作";
        if(target){var deco=grabber.CandidateBody.GetComponent<DecoItem>();if(deco!=null&&deco.RemainingLifetime<3)prompt.text+="  （まもなく消える）";}
    }
    private static void Place(RectTransform r,Vector2 min,Vector2 max)
    {r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;}
    private static UnityEngine.UI.Text Label(Transform parent,string name,string value,Vector2 min,Vector2 max,int size)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Text));go.transform.SetParent(parent,false);
        var text=go.GetComponent<UnityEngine.UI.Text>();Place(text.rectTransform,min,max);text.font=GameUiTheme.Font;text.fontSize=size;
        text.text=value;text.alignment=TextAnchor.MiddleCenter;text.color=Color.white;text.raycastTarget=false;return text;
    }
    private void OnDestroy(){if(Instance==this)Instance=null;if(canvas!=null)Destroy(canvas.gameObject);}
}
