using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A single overlay serves both the title scene and the in-game menus.
public sealed class NoDawnMenuScreen : MonoBehaviour
{
    public enum Page { Pause, Death, Options }
    Page page;
    Action back, options, retry, title;
    RectTransform[] rows = new RectTransform[3];
    Image[] highlights = new Image[3];
    TextMeshProUGUI[] labels = new TextMeshProUGUI[3];
    TextMeshProUGUI heading, hint;
    Image veil;
    readonly Image[] segments = new Image[10];
    readonly Outline[] outlines = new Outline[3];
    TextMeshProUGUI displayValue;
    Texture2D grain;
    int selected, openedAt;
    Vector3 mouse;
    bool visibleCursor;
    CursorLockMode cursorLock;
    static readonly Color paper = new Color(.84f,.82f,.73f);
    static readonly Color rust = new Color(.68f,.26f,.19f);

    public static NoDawnMenuScreen Create(Transform owner)
    {
        var obj = new GameObject("No Dawn Menu Screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        obj.transform.SetParent(owner, false);
        var canvas = obj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        if (owner.GetComponentInParent<Canvas>() != null)
        {
            var rect = (RectTransform)obj.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        canvas.overrideSorting = true;
        canvas.sortingOrder = 1000;
        var scaler = obj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960,540);
        scaler.matchWidthOrHeight = .5f;
        var menu = obj.AddComponent<NoDawnMenuScreen>();
        menu.Build();
        obj.SetActive(false);
        return menu;
    }

    static RectTransform Rect(string name, Transform parent, Vector2 anchor, float x,float y,float w,float h)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent,false); r.anchorMin=r.anchorMax=anchor;
        r.pivot=new Vector2(0,1); r.anchoredPosition=new Vector2(x,y); r.sizeDelta=new Vector2(w,h);
        return r;
    }
    static Image Ink(RectTransform r, Color c)
    {
        var img=r.gameObject.AddComponent<Image>();img.color=c; img.raycastTarget=false;return img;
    }
    static TextMeshProUGUI Type(RectTransform r,float size,Color color)
    {
        var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=GameFonts.UI;t.fontSize=size;
        t.alignment=TextAlignmentOptions.MidlineLeft;t.color=color;t.raycastTarget=false;return t;
    }
    void Build()
    {
        var bg=Rect("Shade",transform,Vector2.zero,0,0,0,0);
        bg.anchorMax=Vector2.one; bg.offsetMin=bg.offsetMax=Vector2.zero;
        veil=Ink(bg,Color.black);
        // Bake the edge falloff and paper grain once. Keep the middle clear for the scene.
        grain=new Texture2D(160,90,TextureFormat.RGBA32,false);
        var pixels=new Color32[160*90];
        var random=new System.Random(408);
        for(int y=0;y<90;y++) for(int x=0;x<160;x++){
            float u=(x-79.5f)/80, v=(y-44.5f)/45;
            float edge=Mathf.Clamp01((u*u+v*v)*.60f);
            pixels[y*160+x]=new Color32(9,6,8,(byte)(14+edge*190+random.Next(18)));
        }
        grain.SetPixels32(pixels);grain.filterMode=FilterMode.Point;grain.Apply(false,true);
        var patina=Rect("Edge shadow",transform,Vector2.zero,0,0,0,0);
        patina.anchorMax=Vector2.one;patina.offsetMin=patina.offsetMax=Vector2.zero;
        var texture=patina.gameObject.AddComponent<RawImage>();texture.texture=grain;texture.raycastTarget=false;
        var a=new Vector2(.5f,.5f);
        heading=Type(Rect("Heading",transform,a,-225,145,450,96),48,paper);
        heading.alignment=TextAlignmentOptions.Center;
        heading.fontStyle=FontStyles.Bold;
        var shadow=heading.gameObject.AddComponent<Shadow>();
        shadow.effectColor=new Color(.17f,.035f,.04f,.78f);shadow.effectDistance=new Vector2(2,-3);
        for(int i=0;i<3;i++){
            rows[i]=Rect("Choice "+i,transform,a,-170,34-45*i,340,37);
            highlights[i]=Ink(rows[i],Color.clear);
            outlines[i]=rows[i].gameObject.AddComponent<Outline>();
            outlines[i].effectColor=new Color(.57f,.22f,.18f,.9f);outlines[i].effectDistance=new Vector2(1,-1);
            outlines[i].useGraphicAlpha=false;
            labels[i]=Type(Rect("Label",rows[i],Vector2.up,12,0,316,37),23,paper);
        }
        for(int i=0;i<segments.Length;i++)
            segments[i]=Ink(Rect("Volume segment",rows[0],Vector2.up,168+15*i,-11,10,15),paper);
        displayValue=Type(Rect("Display mode",rows[1],Vector2.up,168,0,150,37),22,paper);
        var footer=Rect("Footer",transform,Vector2.zero,0,0,0,46);
        footer.anchorMax=Vector2.right;footer.pivot=new Vector2(0,0);
        Ink(footer,new Color(.016f,.016f,.019f,.74f));
        hint=Type(Rect("Controls",footer,a,-210,19,420,38),17,paper);
        hint.alignment=TextAlignmentOptions.Center;
    }
    void OnDestroy(){if(grain!=null)Destroy(grain);}
    public void Show(Page next,Action onBack,Action onOptions,Action onRetry,Action onTitle)
    {
        if(!gameObject.activeSelf){visibleCursor=Cursor.visible;cursorLock=Cursor.lockState;}
        page=next;back=onBack;options=onOptions;retry=onRetry;title=onTitle;
        selected=0; openedAt=Time.frameCount; mouse=Input.mousePosition;
        gameObject.SetActive(true);Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        Refresh();
    }
    public void Hide(){gameObject.SetActive(false);Cursor.lockState=cursorLock;Cursor.visible=visibleCursor;}
    int Count => page==Page.Death?2:3;
    void Refresh()
    {
        bool dead=page==Page.Death, settings=page==Page.Options;
        heading.text=dead?"死亡":settings?"設定":"一時停止";
        heading.characterSpacing=dead?22:12;
        heading.fontSize=dead?66:44;
        heading.color=dead?new Color(.71f,.22f,.18f):new Color(.73f,.73f,.83f);
        heading.rectTransform.anchoredPosition=new Vector2(-225,dead?147:177);
        veil.color=new Color(.015f,.012f,.018f,dead?.86f:.56f);
        labels[0].text=dead?"やり直す":settings?"音量":"再開";
        labels[1].text=dead?"タイトルへ":settings?"全画面":"設定";
        labels[2].text=settings?"戻る":"タイトルへ";
        displayValue.gameObject.SetActive(settings);
        displayValue.text=PlayerPrefs.GetInt("NoDawn.Fullscreen",Screen.fullScreen?1:0)==1?"オン":"オフ";
        int level=Mathf.RoundToInt(AudioListener.volume*10);
        for(int i=0;i<segments.Length;i++){
            segments[i].gameObject.SetActive(settings);
            segments[i].color=i<level?new Color(.65f,.75f,.53f):new Color(.20f,.23f,.18f);
        }
        UpdateControlsHint();
        for(int i=0;i<rows.Length;i++){
            bool focus=i==selected;
            rows[i].gameObject.SetActive(i<Count);
            rows[i].anchoredPosition=new Vector2(-170,(dead?30:52)-45*i);
            outlines[i].enabled=focus&&!settings;
            highlights[i].color=focus&&!settings?new Color(.22f,.068f,.065f,.76f):Color.clear;
            labels[i].alignment=settings&&i<2?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.Center;
            labels[i].fontStyle=FontStyles.Bold;
            labels[i].color=focus&&settings?new Color(.95f,.48f,.39f):paper;
        }
    }
    private void UpdateControlsHint()
    {
        bool settings = page == Page.Options;
        hint.text = GamepadControls.UsingPad
            ? (settings ? "← →  調整      A 決定      B 戻る" : "↑ ↓  選択      A 決定")
            : (settings ? "← →  調整      Esc  戻る" : "↑ ↓  選択      Enter  決定");
    }

    void Adjust(int delta)
    {
        AudioListener.volume=Mathf.Clamp(Mathf.RoundToInt(AudioListener.volume*10)+delta,0,10)/10f;
        PlayerPrefs.SetFloat("NoDawn.Volume",AudioListener.volume);PlayerPrefs.Save();Refresh();
    }
    void Choose(int direction)
    {
        if(page==Page.Options){
            if(selected==0){Adjust(direction);return;}
            if(selected==1){bool full=PlayerPrefs.GetInt("NoDawn.Fullscreen",Screen.fullScreen?1:0)==0;
                Screen.fullScreen=full;PlayerPrefs.SetInt("NoDawn.Fullscreen",full?1:0);PlayerPrefs.Save();Refresh();return;}
            back?.Invoke();return;
        }
        if(page==Page.Death){if(selected==0)retry?.Invoke();else title?.Invoke();return;}
        if(selected==0)back?.Invoke();else if(selected==1)options?.Invoke();else title?.Invoke();
    }
    void Update()
    {
        if(Time.frameCount==openedAt)return;
        UpdateControlsHint();
        if(Input.GetKeyDown(KeyCode.Escape)||GamepadControls.Back||GamepadControls.Pause){if(page!=Page.Death)back?.Invoke();return;}
        int step=(Input.GetKeyDown(KeyCode.DownArrow)||GamepadControls.Down)?1:(Input.GetKeyDown(KeyCode.UpArrow)||GamepadControls.Up)?-1:0;
        if(step!=0){selected=(selected+Count+step)%Count;Refresh();}
        bool click=Input.GetMouseButtonDown(0);
        if(click||mouse!=Input.mousePosition){
            mouse=Input.mousePosition;
            for(int i=0;i<Count;i++)if(RectTransformUtility.RectangleContainsScreenPoint(rows[i],mouse)){
                selected=i;Refresh();
                if(click){RectTransformUtility.ScreenPointToLocalPointInRectangle(rows[i],mouse,null,out var point);
                    Choose(point.x<rows[i].rect.width*.55f?-1:1);return;}break;
            }
        }
        if(page==Page.Options&&selected<2&&(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.RightArrow)||GamepadControls.Left||GamepadControls.Right)){
            Choose((Input.GetKeyDown(KeyCode.LeftArrow)||GamepadControls.Left)?-1:1);return;}
        if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space)||GamepadControls.Accept)Choose(1);
    }
}
