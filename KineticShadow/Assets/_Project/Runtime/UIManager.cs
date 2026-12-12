using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace KineticShadow.Escape
{
    public sealed class UIManager : MonoBehaviour
    {
        public enum Page { Main, Sectors, Implants, Arsenal, Settings, Run, Pause, Result, Exit }
        public Page Current { get; private set; }
        public string result;
        EscapeGame game;
        RectTransform canvas, panel, cross;
        CanvasGroup group;
        TMP_Text speed,gap,health,loadout,prompt;
        readonly Image[] cooldowns=new Image[6];
        Image energy;
        float transition;
        readonly string[] districts={"01   The Floodline","02   Civic Heights","03   Furnace District"};
        static Color White => new(.96f,.965f,.95f);
        static Color Muted => new(.7f,.74f,.75f);
        public void Init(EscapeGame owner)
        {
            game=owner;
            var go=new GameObject("Display",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas=(RectTransform)go.transform;
            canvas.SetParent(transform,false);
            go.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            var events=Art.Node(transform,"EventSystem").gameObject;
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();
        }
        RectTransform Rect(Transform parent,string label,float x,float y,float width,float height)
        {
            var rt=(RectTransform)new GameObject(label,typeof(RectTransform)).transform;
            rt.SetParent(parent,false);
            rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.up;
            rt.anchoredPosition=new Vector2(x,-y);
            rt.sizeDelta=new Vector2(width,height);
            return rt;
        }
        Image Band(Transform parent,float x,float y,float w,float h,Color tint)
        {
            var image=Rect(parent,"Bar",x,y,w,h).gameObject.AddComponent<Image>();
            image.color=tint; image.raycastTarget=false;
            return image;
        }
        TMP_Text Label(string text,float x,float y,float w,float h,int size,Color color,bool bold=false)
        {
            var label=Rect(panel,"Text",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font=game.font;
            label.fontSize=size; label.color=color; label.text=text;
            label.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;
            label.alignment=TextAlignmentOptions.MidlineLeft;
            label.raycastTarget=false;
            return label;
        }
        void Link(string caption,float y,Action onClick,bool selected=false,int size=34)
        {
            var text=Label(caption,86,y,545,66,size,selected?White:Muted,true);
            text.gameObject.name=caption;
            text.raycastTarget=true;
            var button=text.gameObject.AddComponent<Button>();
            button.targetGraphic=text;
            button.transition=Selectable.Transition.None;
            button.onClick.AddListener(()=>onClick());
            text.gameObject.AddComponent<MenuHover>().Bind(text);
            if(selected) Band(panel,58,y+21,6,25,Art.Signal);
        }

        public void Show(Page page)
        {
            if(panel) { panel.gameObject.SetActive(false); Destroy(panel.gameObject); }
            Current=page;
            panel=Rect(canvas,page.ToString(),0,0,1920,1080);
            group=panel.gameObject.AddComponent<CanvasGroup>();
            transition=page==Page.Run?1:0;
            Cursor.visible=page!=Page.Run;
            if(page==Page.Run) { Hud(); return; }
            Band(panel,0,0,656,1080,new Color(.023f,.026f,.03f,.985f));
            if(page==Page.Main)
            {
                Label("KINETIC",76,90,580,120,116,White,true);
                Label("SHADOW",76,194,580,120,116,White,true);
                Band(panel,86,352,80,6,Art.Signal);
                Link("START RUN",426,()=>game.ResetStage(true),true,40);
                Link("SECTORS",505,()=>Show(Page.Sectors));
                Link("IMPLANTS",575,()=>Show(Page.Implants));
                Link("ARSENAL",645,()=>Show(Page.Arsenal));
                Link("SETTINGS",715,()=>Show(Page.Settings));
                Link("QUIT",785,Quit);
                Label(districts[game.sector],86,953,520,48,25,Muted);
                return;
            }
            string title=page switch {
                Page.Pause=>"PAUSED",Page.Exit=>"OFFLINE",Page.Result=>result,
                _=>page.ToString().ToUpperInvariant()};
            Label(title,80,98,550,171,page==Page.Result?49:74,White,true);
            Band(panel,86,296,84,6,Art.Signal);
            switch(page)
            {
                case Page.Sectors:
                    for(int i=0;i<3;i++)
                    {
                        int index=i;
                        Link(districts[i],385+i*88,()=>{game.sector=index;game.ResetStage(false);},index==game.sector);
                    }
                    Label("Reach the extraction point 108 m away.\nEach district changes the gaps and route.",86,712,525,124,25,Muted);
                    break;
                case Page.Implants:
                    Label("Choose the implant bound to E.",86,328,520,50,26,Muted);
                    for(int i=0;i<6;i++)
                    {
                        int index=i;
                        Link((i+1)+"    "+game.runner.core.modules[i].Name,396+i*70,
                            ()=>{game.implant=index;Show(page);},i==game.implant,30);
                    }
                    Label(game.runner.core.modules[game.implant].Hint,86,820,515,88,24,White);
                    break;
                case Page.Arsenal:
                    for(int i=0;i<5;i++)
                    {
                        int index=i;
                        Link(game.runner.combat.kit[i].Name,374+i*80,
                            ()=>{game.weapon=index;Show(page);},i==game.weapon,30);
                    }
                    Label("Q switches weapons during a run.",86,795,510,72,24,Muted);
                    break;
                case Page.Settings:
                    Link("Rain    "+(game.rain?"On":"Off"),340,()=>{game.rain=!game.rain;Show(page);});
                    Link("Camera shake    "+(game.shake?"On":"Off"),411,()=>{game.shake=!game.shake;Show(page);});
                    Label("Space / W    Jump or kick off a wall\nS / Down    Slide or roll before landing\nLeft click    Use weapon\nF / Right click    Strike or parry\n1–6    Activate implant     E    Favorite\nShift    Overclock     G    Release tether\nEsc    Pause",86,516,540,350,26,White);
                    break;
                case Page.Pause:
                    Link("RESUME",392,()=>game.Pause(false),true);
                    Link("RESTART",480,()=>game.ResetStage(true));
                    break;
                case Page.Result:
                    Label($"{Mathf.Max(0,game.Distance):0} m   /   {game.runner.Chain} moves chained",86,352,530,55,29,Muted);
                    Link("RUN AGAIN",490,()=>game.ResetStage(true),true);
                    break;
                case Page.Exit:
                    Label("You can close this tab.",86,370,520,80,30,Muted);
                    break;
            }
            Link("BACK TO MENU",946,()=>game.ResetStage(false),false,26);
        }

        void Quit()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            Show(Page.Exit);
#else
            Application.Quit();
#endif
        }
        void Hud()
        {
            Band(panel,0,0,1920,88,new Color(0,0,0,.8f));
            speed=Label("",48,12,348,64,32,White,true);
            health=Label("",389,12,370,64,28,White,true);
            loadout=Label("",755,12,565,64,27,Muted);
            gap=Label("",1460,12,448,64,29,White,true);
            Band(panel,0,976,1920,104,new Color(0,0,0,.8f));
            for(int i=0;i<6;i++)
            {
                float x=48+i*173;
                Label((i+1)+"   "+new[]{"Slow","Phase","Siphon","Anchor","Tether","Repel"}[i],x,987,173,42,23,White);
                Band(panel,x,1039,149,6,Art.Grey(.28f));
                cooldowns[i]=Band(panel,x,1039,149,6,White);
            }
            energy=Band(panel,48,1058,1014,4,Art.Signal);
            prompt=Label("",1110,990,800,70,26,White,true);
            cross=Rect(panel,"Aim",0,0,0,0);
            Band(cross,-13,-1.5f,26,3,Art.Signal);
            Band(cross,-1.5f,-13,3,26,Art.Signal);
        }
        void Update()
        {
            if(!panel) return;
            transition=Mathf.Clamp01(transition+Time.unscaledDeltaTime*5);
            group.alpha=transition;
            panel.anchoredPosition=Vector2.left*(76*Mathf.Pow(1-transition,3));
            if(Current!=Page.Run) return;
            var r=game.runner;
            speed.SetText("VEL: {0:1} m/s",r.Body.linearVelocity.magnitude);
            health.SetText("CORE   {0} / 3",r.Integrity);
            gap.SetText("CHASER   {0:1} m",Mathf.Max(0,game.director.Gap));
            gap.color=game.director.Gap<4?Art.Signal:White;
            loadout.text=r.combat.kit[game.weapon].Name;
            float x=game.Distance;
            prompt.text=x<8?"Auto-run    /    Space to jump":x<14?"Hold S to slide":x<21?"F to strike or parry":
                x<25+game.sector*1.25f?"Jump the gap    /    5 to swing":x<33+game.sector*1.25f?"2 to phase through glass":
                x<44?"Slide under the shield":x<50?"Hold S to slide":x<61?"Jump the gap":x<68?"Run up the wall":x<79?"Slide under the gate":x<89?"Jump the gap":"Reach extraction";
            for(int i=0;i<6;i++)
            {
                cooldowns[i].rectTransform.localScale=new Vector3(r.core.Charge(i),1,1);
                cooldowns[i].color=r.core.Live(i)?Art.Signal:i==game.implant?Color.white:Muted;
            }
            energy.rectTransform.localScale=new Vector3(r.core.Energy/100,1,1);
            if(Mouse.current!=null) PlaceCrosshair(Mouse.current.position.ReadValue());
        }

        public void PlaceCrosshair(Vector2 screenPoint)
        {
            // The HUD pivots at its top left. Its parent canvas pivots at the center.
            if(cross && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                panel,screenPoint,null,out var point)) cross.localPosition=point;
        }
    }
}
