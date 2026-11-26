using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>結果をお札の集計と選択が分かるボタンで表示する。既存ボタンのイベントは保持する。</summary>
public sealed class ResultCharmPresentation : MonoBehaviour
{
    private Font font;
    private UnityEngine.UI.Text scoreText;
    private int score;
    private float opened;
    private UnityEngine.UI.Graphic[] graphics;

    public void Build(Sprite paper, Sprite[] icons, int finalScore, int best, int[] counts)
    {
        font = GameUiTheme.Font;
        score = finalScore; opened = Time.unscaledTime;
        var background = GetComponent<UnityEngine.UI.Image>();
        if (background != null) { background.sprite = null; background.color = new Color(.025f,.045f,.085f,.97f); }
        Label(transform,"Result Heading","仕 返 し の 記 録",new Vector2(.2f,.85f),new Vector2(.8f,.94f),40,new Color(.65f,.9f,1));
        var sheet = Image(transform,"Score Charm",paper,new Vector2(.19f,.48f),new Vector2(.81f,.83f));
        Label(sheet.transform,"Score Caption","今回のスコア",new Vector2(.1f,.7f),new Vector2(.9f,.91f),32,Ink);
        scoreText = Label(sheet.transform,"Main Score","0",new Vector2(.1f,.31f),new Vector2(.9f,.73f),112,Ink);
        Label(sheet.transform,"Best Score","最高記録  " + best.ToString("N0"),new Vector2(.1f,.15f),new Vector2(.9f,.32f),30,new Color(.25f,.1f,.035f));
        string[] names = { "墓破壊", "デコレーション", "成仏" };
        for (int i = 0; i < 3; i++)
        {
            float x = .19f+i*.21f;
            var card = Image(transform,"Record "+i,paper,new Vector2(x,.29f),new Vector2(x+.2f,.46f));
            var icon = Image(card.transform,"Icon",icons != null && i<icons.Length ? icons[i] : null,new Vector2(.09f,.2f),new Vector2(.32f,.8f));
            icon.preserveAspect = true;
            Label(card.transform,"Caption",names[i],new Vector2(.33f,.57f),new Vector2(.94f,.87f),28,Ink);
            Label(card.transform,"Count","× "+counts[i],new Vector2(.34f,.13f),new Vector2(.94f,.6f),48,Ink);
        }
        var buttons = GetComponentsInChildren<UnityEngine.UI.Button>(true);
        for (int i=0;i<buttons.Length;i++)
        {
            var b=buttons[i]; bool again=b.name.Contains("Again");
            Place(b.GetComponent<RectTransform>(),new Vector2(again?.21f:.53f,.105f),new Vector2(again?.47f:.79f,.23f));
            foreach(var old in b.GetComponentsInChildren<UnityEngine.UI.Text>(true)) old.gameObject.SetActive(false);
            var image=b.GetComponent<UnityEngine.UI.Image>(); image.sprite=paper; image.color=Color.white;
            b.targetGraphic=image; b.transition=UnityEngine.UI.Selectable.Transition.None;
            image.CrossFadeColor(Color.white,0,true,true);
            Label(b.transform,"Charm Label",again?"もう一度":"タイトルへ",new Vector2(.14f,.15f),new Vector2(.86f,.85f),38,Ink);
            var soul=Image(b.transform,"Selection Spirit",icons != null && icons.Length>2?icons[2]:null,new Vector2(-.1f,.28f),new Vector2(.06f,.72f));
            soul.preserveAspect=true; soul.color=new Color(.4f,.95f,1);
            var outline=b.gameObject.AddComponent<UnityEngine.UI.Outline>(); outline.effectColor=new Color(.2f,.85f,1,.95f); outline.effectDistance=new Vector2(7,-7);
            b.gameObject.AddComponent<ResultCharmSelection>().Initialize(b,image,outline,soul);
        }
        Label(transform,"Navigation Hint","十字キー / 左スティック  選択     決定ボタン  決定",new Vector2(.15f,.025f),new Vector2(.85f,.075f),23,new Color(.65f,.76f,.85f));
        graphics = GetComponentsInChildren<UnityEngine.UI.Graphic>();
    }

    private static Color Ink => new Color(.1f,.045f,.025f);
    private static void Place(RectTransform rect,Vector2 min,Vector2 max)
    {
        rect.anchorMin=min; rect.anchorMax=max; rect.pivot=Vector2.one*.5f;
        rect.offsetMin=rect.offsetMax=Vector2.zero;
    }
    private static UnityEngine.UI.Image Image(Transform parent,string name,Sprite sprite,Vector2 min,Vector2 max)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image));
        go.transform.SetParent(parent,false); Place(go.GetComponent<RectTransform>(),min,max);
        // 数字の更新とボタンの点滅が、静的な集計カードの描画を巻き込まないようにする。
        if (name == "Score Charm" || name.StartsWith("Record ")) go.AddComponent<Canvas>();
        var image=go.GetComponent<UnityEngine.UI.Image>();image.sprite=sprite;image.raycastTarget=false;return image;
    }
    private UnityEngine.UI.Text Label(Transform parent,string name,string value,Vector2 min,Vector2 max,int size,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Text));go.transform.SetParent(parent,false);
        var text=go.GetComponent<UnityEngine.UI.Text>();Place(text.rectTransform,min,max);
        text.font=font;text.text=value;text.fontSize=size;text.fontStyle=FontStyle.Bold;text.color=color;
        text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
        text.resizeTextForBestFit=true;text.resizeTextMinSize=16;text.resizeTextMaxSize=size;return text;
    }
    private void Update()
    {
        if(scoreText==null)return;
        float t=Mathf.Clamp01((Time.unscaledTime-opened-.25f)/.85f);
        scoreText.text=Mathf.RoundToInt(Mathf.Lerp(0,score,1-Mathf.Pow(1-t,3))).ToString("N0");
    }
    private void LateUpdate()
    {
        // スケール・選択演出と同時に、集計の静的な文字やアイコンも確実に再描画する。
        if (graphics == null) return;
        foreach (var graphic in graphics) if (graphic != null && graphic.isActiveAndEnabled) graphic.SetVerticesDirty();
    }
    // フォントはResourcesの共有アセット。ここでは破棄しない。
}
