using UnityEngine;

namespace KineticShadow.Escape
{
    public sealed partial class ParallaxController
    {
        static readonly Color[] SkyLight = {
            new(.53f,.42f,.76f,.73f), new(.83f,.34f,.43f,.78f), new(.28f,.58f,.82f,.75f),
            new(.66f,.40f,.85f,.73f), new(.37f,.31f,.51f,.71f)
        };
        Color sectorLight,sectorMist;
        float power;
        Transform steam;

        readonly SpriteRenderer[] embers=new SpriteRenderer[9];
        readonly SpriteRenderer[] traffic=new SpriteRenderer[7];
        readonly SpriteRenderer[] cityLights=new SpriteRenderer[24];
        Transform airLanes, exhaust;
        LineRenderer liveWire;
        ParticleSystem rainVeil;
        Sprite facade;
        float lastRestored=-1;

        void BuildCityDetails()
        {
            airLanes=Art.Node(transform,"Air traffic");
            for(int i=0;i<traffic.Length;i++)
            {
                var light=traffic[i]=Art.Shape(airLanes,art.box,0,0,.46f,.03f,Art.NeonLavender,-68);
                Art.Shape(light.transform,art.glow,0,0,4f,18f,Art.NeonPurple*.55f,-69);
            }
            exhaust=Art.Node(transform,"Steam");
            for(int i=0;i<embers.Length;i++)
                embers[i]=Art.Shape(exhaust,art.glow,0,0,1,1,Art.NeonLavender,-40);
            liveWire=game.fx.Line(transform,.024f,Art.NeonLavender);
            liveWire.positionCount=12;
            liveWire.sortingOrder=-39;
            // Lamps are attached to generated buildings in the far parallax layer.
            // One repeating texture for every cutaway face. It has no collider.
            var tex=new Texture2D(256,96,TextureFormat.RGBA32,false);
            var pixels=new Color32[256*96];
            for(int y=0;y<96;y++)
            for(int x=0;x<256;x++)
            {
                int u=x%64;
                float f=.16f*(y/96f);
                if (y==92 || y==82 || u==2 && y<80) f=.34f;
                if (u>9 && u<55 && y<63 && y>13) f=.06f;
                if (x<64 && u>15 && u<48 && y>28 && y<55 && y%5==0) f=.36f;
                if (x>=128 && x<192 && y>66 && y<69 && u>8 && u<42 && u%8<6) f=.73f;
                if (x>207 && x<241 && y>17 && y<63 && (x+y)%12<3) f=.24f;
                pixels[x+256*y]=new Color(f*.53f,f*.43f,f*.87f,1);
            }
            tex.SetPixels32(pixels);
            tex.filterMode=FilterMode.Bilinear;
            tex.wrapMode=TextureWrapMode.Repeat;
            tex.Apply(false,true);
            facade=Sprite.Create(tex,new Rect(0,0,256,96),new Vector2(.5f,.5f),32,0,SpriteMeshType.FullRect);
        }

        void RoofFace(Transform parent,float a,float b)
        {
            if(!facade || b-a<.5f) return;
            var panel=Art.Shape(parent,facade,(a+b)*.5f,-1.59f,1,1,Color.white,2,0,game.unlit);
            panel.drawMode=SpriteDrawMode.Tiled;
            panel.size=new Vector2(b-a,3);
        }

        void DistrictMotion(float viewX,int area)
        {
            bool quiet=game.Editing || game.reflex.Live || game.LessonPaused || game.ReducedFX;
            bool moving=!quiet && (area==0 || area==4);
            if(airLanes.gameObject.activeSelf!=moving) airLanes.gameObject.SetActive(moving);
            if(moving)
            {
                airLanes.position=new Vector3(viewX,0,0);
                for(int i=0;i<traffic.Length;i++)
                {
                    float x=Mathf.Repeat(i*12.7f+worldTime*(i%2==0 ? 2.5f : -3.5f)-viewX*.18f,32)-16;
                    traffic[i].transform.localPosition=new Vector3(x,3.7f+i*.42f,0);
                }
            }
            bool steamOn=area==1 && !quiet;
            if(exhaust.gameObject.activeSelf!=steamOn) exhaust.gameObject.SetActive(steamOn);
            if(steamOn)
            {
                float vent=151+21*Mathf.Round((viewX-151)/21f);
                float height=3.4f+vent%5*.46f;
                if(game.InRoom) { vent=2+8*Mathf.Round((viewX-2)/8); height=3.7f; }
                for(int i=0;i<embers.Length;i++)
                {
                    float f=Mathf.Repeat(worldTime*.36f+i/9f,1);
                    var puff=embers[i];
                    puff.transform.position=new Vector3(vent+f*(.75f+.38f*Mathf.Sin(7*f+worldTime)),height+f*3,0);
                    puff.transform.localScale=new Vector3(1+3*f,1.5f+f*2,1);
                    puff.color=new Color(.89f,.62f,.76f,.33f*(1-f));
                }
            }
            liveWire.enabled=area==2 && !quiet;
            if(liveWire.enabled)
            {
                float x=game.InRoom ? 8*Mathf.Floor(viewX/8) : 256+28*Mathf.Floor((viewX-256)/28);
                float width=game.InRoom ? 8 : 28;
                float t=Mathf.Repeat(worldTime*.45f,1);
                for(int i=0;i<12;i++)
                {
                    float u=Mathf.Clamp01(t+(i-6)*.011f);
                    float y=5-4*u*(1-u)*1.55f+.093f*Mathf.Sin(i*17+worldTime*16);
                    liveWire.SetPosition(i,new Vector3(x+u*width,y,0));
                }
            }
            float restored=area==4 ? power : 0;
            if(Mathf.Approximately(restored,lastRestored)) return;
            lastRestored=restored;
            for(int i=0;i<cityLights.Length;i++)
                if(cityLights[i]) cityLights[i].color=Color.Lerp(Art.Steel,Art.NeonLavender,Mathf.Clamp01(restored*8-i/3));
        }

        void PrepareAtmosphere(Transform stage)
        {
            sectorLight=horizonGlow.color;
            sectorMist=corridorGlow.color;
            power=0;
            steam=Art.Node(stage,"Foundry haze");
            for(int x=151;x<=235;x+=21)
            {
                float h=3.4f+x%5*.46f;
                Rect(stage,x,h-4,.74f,8,Art.Ink,-42);
                Rect(stage,x,h,.97f,.15f,Art.Signal,-41);
                Art.Shape(steam,art.glow,x,h+.45f,5,4,Art.Signal*.78f,-43);
            }
            for(int x=256;x<=368;x+=28)
            {
                if(x<368) Cable(stage,x,5,28,1.55f,-44);
                Rect(stage,x,1,.17f,8.45f,Art.Ink,-42);
                for(int i=0;i<4;i++)
                    Rect(stage,x,5-i*.21f,.65f,.12f,Art.Ink,-41);
            }
            Rect(stage,437,3.44f,102,.22f,Art.Ink,-42);
            for(int x=389;x<=485;x+=12)
            {
                Rect(stage,x,0,.32f,7,Art.Ink,-42);
                for(int side=-1;side<=1;side+=2)
                    Rect(stage,x+side,2.38f,2.9f,.15f,Art.Ink,-42,side*45);
            }
            Art.Shape(stage,art.glow,Course.Finish,5,3,15,Art.NeonLavender*.75f,-43);
        }

        void UpdateAtmosphere(float viewX)
        {
            float x=game.Story ? Mathf.Clamp(game.Distance,game.LevelStart,game.LevelEnd-1) : game.Distance;
            int area=game.InRoom ? game.Level : Course.Area(x);
            DistrictMotion(viewX,area);
            Color light=SkyLight[area];
            if(!game.Story && area<SkyLight.Length-1)
            {
                float next=Course.Sectors[area+1];
                light=Color.Lerp(light,SkyLight[area+1],Mathf.InverseLerp(next-16,next,x));
            }
            light=Color.Lerp(light,new Color(.98f,.68f,.54f,.85f),power);
            horizonGlow.color=Color.Lerp(sectorLight,light,.84f);
            corridorGlow.color=Color.Lerp(sectorMist,new Color(light.r,light.g,light.b,game.reflex.Live ? .70f : .49f),.58f);
            if(steam && !game.ReducedFX && viewX>120 && viewX<275)
                steam.localPosition=new Vector3(.54f*Mathf.Sin(worldTime*.83f),.19f*Mathf.Cos(worldTime*1.18f),0);
        }
    }
}
