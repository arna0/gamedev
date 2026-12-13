using UnityEngine;

namespace KineticShadow.Escape
{
    public sealed partial class ParallaxController
    {
        static readonly Color[] SkyLight = {
            new(.58f,.56f,.65f,.68f), new(.83f,.34f,.43f,.78f), new(.28f,.58f,.82f,.75f),
            new(.66f,.40f,.85f,.73f), new(.37f,.31f,.51f,.71f)
        };
        Color sectorLight,sectorMist;
        float power;
        Transform steam;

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
            Color light=SkyLight[area];
            if(!game.Story && area<SkyLight.Length-1)
            {
                float next=Course.Sectors[area+1];
                light=Color.Lerp(light,SkyLight[area+1],Mathf.InverseLerp(next-16,next,x));
            }
            light=Color.Lerp(light,new Color(.98f,.68f,.54f,.85f),power);
            horizonGlow.color=Color.Lerp(sectorLight,light,.84f);
            corridorGlow.color=Color.Lerp(sectorMist,new Color(light.r,light.g,light.b,.43f),.58f);
            if(steam && !game.ReducedFX && viewX>120 && viewX<275)
                steam.localPosition=new Vector3(.54f*Mathf.Sin(worldTime*.83f),.19f*Mathf.Cos(worldTime*1.18f),0);
        }
    }
}
