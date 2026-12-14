using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace KineticShadow.Escape
{
    public sealed partial class EscapeGame
    {
        public void ApplyQuality()
        {
            view.GetUniversalAdditionalCameraData().renderPostProcessing=!ReducedFX;
            Application.targetFrameRate=ReducedFX ? 30 : Application.platform==RuntimePlatform.WebGLPlayer ? -1 : 60;
        }
    }

    public sealed partial class ParallaxController
    {
        readonly Transform[] turbines=new Transform[4];
        readonly SpriteRenderer[] lamps=new SpriteRenderer[12];
        Transform express;
        void BuildLandmarks(Transform t)
        {
            if (game.Story && game.Level<4)
            {
                float exit=game.LevelEnd;
                Rect(t,exit,2.8f,.12f,5.6f,Art.NeonPurple,0);
                Rect(t,exit+.9f,5.6f,1.9f,.12f,Art.NeonPurple,0);
                Art.Shape(t,art.glow,exit,2.5f,4,7,Art.NeonPurple*.5f,-1);
                WorldMeasureTag(t,exit,4.5f,"RELAY",Art.NeonLavender);
            }
            for(int i=0;i<turbines.Length;i++)
            {
                bool mill=i<2;
                var hub=Art.Node(t,"Rotor",mill ? 155+56*i : 264+79*(i-2),3.4f);
                turbines[i]=hub;
                Art.Shape(hub,art.oval,0,0,4.8f,4.8f,Art.Ink,-10);
                Art.Shape(hub,art.oval,0,0,4.4f,4.4f,mill ? Art.Signal*.62f : Art.NeonPurple*.74f,-9);
                Art.Shape(hub,art.oval,0,0,4.1f,4.1f,Art.Ink,-8);
                for(int j=0;j<6;j++)
                    Rect(hub,0,0,mill ? 5.1f : 3.95f,mill ? .38f : .085f,
                        mill ? Art.Ink : Art.NeonPurple,-7,j*30);
                Art.Shape(hub,art.oval,0,0,1,1,Art.Ink,-6);
                Art.Shape(hub,art.oval,0,0,.51f,.51f,mill ? Art.Signal : Art.NeonLavender,-5);
            }
            BuildTrain(t);
            for(int x=506;x<640;x+=24)
            {
                Rect(t,x,2,.23f,12,Art.Ink,-8,-8);
                Rect(t,x,2,.23f,12,Art.Ink,-8,8);
                for(int j=0;j<3;j++)
                    Rect(t,x,3+j*1.4f,4-j*.8f,.18f,Art.Ink,-8);
                Cable(t,x,5.7f,24,2.3f,-9);
            }
            for(int i=0;i<lamps.Length;i++)
            {
                float x=631+i*.76f;
                float y=1.45f+.65f*Mathf.Sin(i*1.7f);
                Rect(t,x,y,.69f,2*y,Art.Ink,-8);
                lamps[i]=Art.Shape(t,art.box,x,2*y-.24f,.44f,.20f,Art.Signal,-6);
            }
        }

        void BuildTrain(Transform t)
        {
            express=Art.Node(t,"Last train",408,4);
            for(int i=0;i<4;i++)
            {
                float x=i*7;
                Rect(express,x,0,6.85f,1.55f,Art.Ink,-8);
                Rect(express,x,.81f,5.43f,.085f,Art.Steel,-7);
                Rect(express,x,-.61f,6.7f,.04f,Art.Steel,-7);
                for(int side=-1;side<=1;side+=2)
                {
                    Rect(express,x+side*1.75f,-.07f,.09f,1.2f,Art.Steel,-6);
                    Art.Shape(express,art.oval,x+side*2.5f,-.74f,.4f,.4f,Art.Ink,-8);
                }
                if(i==0) Art.Shape(express,art.glow,x-3.4f,0,2,1.35f,Art.NeonLavender,-6);
                Rect(express,x,-.38f,6.85f,.07f,Art.NeonPurple,-7);
                for(int j=-3;j<=3;j++)
                    Rect(express,x+j*.87f,.18f,.68f,.48f,j==0 ? Art.Signal*.72f : Art.NeonLavender*.59f,-7);
            }
            if(game.Level==3)
            {
                express.localScale=new Vector3(-1,1,1);
                Art.Shape(express,art.glow,-3.52f,0,2.1f,1.25f,new Color(1,.76f,.34f,.8f),-4);
                Rect(express,-3.46f,0,.12f,.46f,Color.white,-4);
            }
        }

        public void LightMast(float progress)
        {
            power=progress;
            for(int i=0;i<lamps.Length;i++)
                if(lamps[i]) lamps[i].color=progress*lamps.Length>i ? Art.SafeGreen : Art.Signal;
        }

        void AnimateLandmarks()
        {
            // The lit cab is the race marker, including with ambient motion off.
            if(game.Level==3 && express) express.localPosition=new Vector3(game.TrainX-3.46f,4.18f,0);
            if(game.ReducedFX) return;
            if(liftSteam) liftSteam.localScale=new Vector3(1,1+.2f*Mathf.Sin(8*worldTime),1);
            foreach(var rotor in turbines)
                if (rotor) rotor.localRotation=Quaternion.Euler(0,0,worldTime*22);
            if(game.Level!=3 && express) express.localPosition=new Vector3(485-Mathf.Repeat(worldTime*11,128),4.25f,0);
        }
    }
}
