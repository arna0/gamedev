using UnityEngine;

namespace KineticShadow.Escape
{
    public sealed partial class EscapeGame
    {
        // Optional objectives use existing inputs. Missing one never locks a route.
        public int WardLamps { get; private set; }
        public bool SteamJump { get; private set; }
        public float TrainX { get; private set; }
        public bool BridgeDown { get; private set; }
        public int Pulses { get; private set; }
        public const float SignalX=68;
        public float VentCenter => InRoom ? 52 : 178;
        public bool AtVent => Level==1 && Mathf.Abs(Distance-VentCenter)<=2.35f;
        public float FlightWind => airborneField ? airborneField.Wind : 0;
        bool raceStarted, signalPassed;
        int lampMask;
        static readonly float[] Bulbs={14,34,57};

        void PrepareChapter()
        {
            if(Retries==0 && !InRoom) { SteamJump=false; Pulses=0; }
            if(Level==0 && InRoom)
            {
                WardLamps=0;
                for(int i=0;i<Bulbs.Length;i++)
                    if((lampMask & (1<<i))!=0) WardLamps++;
            }
            if(Level==3)
            {
                raceStarted=signalPassed=BridgeDown=false;
                TrainX=InRoom ? Checkpoint+(HighLine ? -3 : 0) : Checkpoint-3;
                if(InRoom && Checkpoint>0) TrainX=roomSave.Train;
            }
            if(Level==Last && !InRoom && Checkpoint==LevelStart && !Reserve)
                Reserve=true;
            if(Story) city.BuildChallenge(stage);
        }

        void TickChapter(float x)
        {
            if(Level==0 && InRoom)
            {
                for(int i=0;i<Bulbs.Length;i++)
                {
                    if((lampMask & (1<<i))!=0 || Mathf.Abs(x-Bulbs[i])>1.05f) continue;
                    bool reached=i==0 ? runner.Low : i==1 ? runner.Body.position.y>1.65f :
                        runner.KineticEnergyKJ>=2.4f;
                    if(!reached) continue;
                    lampMask|=1<<i;
                    WardLamps++;
                    city.LightWard(i);
                    audioFx.PlayTune();
                    if(WardLamps==3)
                    {
                        BankDash();
                        Notify(GuideKind.Result,"All three beds powered. Spare dash ready.",2);
                    }
                }
            }
            if(Level==3)
            {
                if(runner.MoveInput>0 || x>Checkpoint+.1f) raceStarted=true;
                if(!raceStarted) return;
                TrainX+=Time.deltaTime*(InRoom ? 11.3f : 11);
                if(InRoom && !signalPassed && x>=SignalX)
                {
                    signalPassed=true;
                    BridgeDown=TrainX<SignalX;
                    if(BridgeDown)
                    {
                        city.ExtendBridge();
                        audioFx.PlayStored();
                        Notify(GuideKind.Result,"Signal green. Run across the bridge.",2);
                    }
                    else Notify(GuideKind.Result,"Train passed. Jump the gap.",1);
                }
            }
        }

        public void FireVent()
        {
            SteamJump=true;
            audioFx.PlayDash();
            fx.Shockwave(runner.Body.position-Vector2.up*.8f,city.Heat,2.4f);
            Notify(GuideKind.Physics,"Steam lift",.8f);
        }

        public bool RepelBlackout()
        {
            if(Level!=Last || !Active || InputBlocked || reflex.Live || !Reserve || !outage) return false;
            Reserve=false;
            Pulses++;
            Blackout-=15;
            outage.localPosition=new Vector3(Blackout,0);
            audioFx.PlayStored();
            fx.Shockwave(runner.Body.position,Art.SafeGreen,5f);
            Notify(GuideKind.Result,"Grid pulse    /    15 m more lead",1.4f);
            return true;
        }

        public bool LampLit(int i) => (lampMask & (1<<i))!=0;
        public string ChapterOutcome => Level switch {
            0=>$"Ward lamps    {WardLamps} / 3",
            1=>SteamJump ? "Steam lift used" : "Ground route",
            2=>RoomHigh ? "Ferry powered by upper cable" : "Ferry powered by lower cable",
            3=>BridgeDown ? "Signal won    /    Bridge extended" : "Train passed first",
            _=>$"Grid pulses    {Pulses}"
        };
    }

    public sealed partial class ParallaxController
    {
        readonly SpriteRenderer[] bedLamps=new SpriteRenderer[3];
        readonly SpriteRenderer[] bedLights=new SpriteRenderer[3];
        public Color Heat => new Color(1,.47f,.16f);
        Transform liftSteam;
        GameObject raceBridge;
        SpriteRenderer trainSignal;
        public void LightWard(int i)
        {
            bedLamps[i].color=Art.SafeGreen;
            bedLights[i].color=Art.SafeGreen*.58f;
        }
        public void ExtendBridge()
        {
            raceBridge.SetActive(true);
            trainSignal.color=Art.SafeGreen;
        }
        public void BuildChallenge(Transform parent)
        {
            liftSteam=null;
            if(game.Level==0 && game.InRoom)
            {
                for(int i=0;i<3;i++)
                {
                    float x=i==0 ? 14 : i==1 ? 34 : 57;
                    float y=i==0 ? .45f : i==1 ? 2.55f : .9f;
                    var lantern=Art.Node(parent,"Ward circuit "+(i+1),x,y);
                    bedLights[i]=Art.Shape(lantern,art.glow,0,0,2.1f,2.1f,Art.NeonPurple*.48f,3);
                    bedLamps[i]=Art.Shape(lantern,art.box,0,0,.57f,.57f,Art.NeonLavender,4,45);
                    Rect(lantern,0,0,.38f,.38f,Art.Ink,5,45);
                    Rect(lantern,0,0,.27f,.09f,Color.white,6);
                    Rect(lantern,0,0,.09f,.27f,Color.white,6);
                    if(game.LampLit(i)) LightWard(i);
                }
            }
            if(game.Level==1)
            {
                float x=game.VentCenter;
                WorldMeasureTag(parent,x,-.78f,"SPACE   /   STEAM",Heat);
                liftSteam=Art.Node(parent,"Pressure grille",x,0);
                for(int i=-4;i<=4;i++)
                {
                    Rect(parent,x+i*.52f,.025f,.39f,.08f,Heat,3);
                    float h=1.5f+.8f*Mathf.Cos(i*3.1f);
                    Art.Shape(liftSteam,art.glow,i*.52f,h*.36f,.77f,h,Heat*.48f,1);
                    Rect(liftSteam,i*.52f,.29f,.04f,.46f,Heat*.8f,2);
                }
            }
            if(game.Level==2)
            {
                foreach(var f in game.fields)
                {
                    if(!f || f.startPos.x<game.LevelStart || f.startPos.x>=game.LevelEnd) continue;
                    float side=Mathf.Sign(f.Wind);
                    float x=f.startPos.x+f.Gap*.5f;
                    WorldMeasureTag(parent,x,-.6f,side>0 ? "TAILWIND" : "HEADWIND",Color.cyan);
                    for(int i=-1;i<=1;i++)
                    {
                        Rect(parent,x+i*1.15f,3.2f,.75f,.045f,Color.cyan*.75f,-5);
                        for(int j=-1;j<=1;j++)
                            Rect(parent,x+i*1.15f+side*.25f,3.2f+.086f*j,.31f,.056f,Color.cyan,-5,-j*side*34);
                    }
                }
            }
            if(game.Level==3 && game.InRoom)
            {
                BuildTrain(parent);
                float x=EscapeGame.SignalX;
                Rect(parent,x,1.6f,.11f,3.2f,Art.Ink,-3);
                trainSignal=Art.Shape(parent,art.oval,x,3.2f,.42f,.42f,Art.Signal,4);
                WorldMeasureTag(parent,x,3.95f,"SIGNAL",Art.NeonLavender);
                var bridge=Block(parent,"Express bridge",game.Room.Edge+2,-.11f,4,.22f);
                raceBridge=bridge.gameObject;
                // Block carries sprite scale. Keep the green rail in world metres.
                var stripe=Art.Shape(parent,art.box,game.Room.Edge+2,0,4,.085f,Art.SafeGreen,4);
                stripe.transform.SetParent(bridge.transform,true);
                raceBridge.SetActive(false);
            }
        }
    }
}
