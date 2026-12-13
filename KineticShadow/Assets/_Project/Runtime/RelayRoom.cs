using UnityEngine;

namespace KineticShadow.Escape
{
    // Short interiors use local metres. No exterior spawn or checkpoint tables.
    public sealed partial class ParallaxController
    {
        GameObject bypassPane;
        SpriteRenderer switchLamp;

        SpriteRenderer upperCable,lowerCable;
        public void LightCable(bool high)
        {
            if (upperCable && lowerCable)
            {
                upperCable.color=high ? Art.SafeGreen : Art.Ink;
                lowerCable.color=high ? Art.Ink : Color.cyan;
            }
        }

        public void OpenBypass()
        {
            if(bypassPane) bypassPane.SetActive(false);
            if(switchLamp) switchLamp.color=Art.SafeGreen;
        }

        public void BuildRoom(Transform stage,RoomSpec room)
        {
            power=0;
            bypassPane=null;
            switchLamp=null;
            express=steam=null;
            game.curvePlatforms.Clear();
            game.launcher=null;
            var ink=Art.Ink;
            Color accent=game.Level switch {
                1=>Art.Signal, 2=>Color.cyan, 3=>Art.NeonLavender, 4=>Art.SafeGreen, _=>Art.NeonPurple
            };
            int length=room.Length;

            // Recessed spans, conduits and backlit windows frame the route.
            for(int x=-8;x<=length+8;x+=8)
            {
                Rect(stage,x,1,.45f,13,ink,-27);
                Rect(stage,x+.3f,3,.035f,5,accent*.68f,-26);
                Rect(stage,x+4,5.75f,8,.29f,ink,-26);
                Rect(stage,x+4,5.5f,6,.052f,accent,-25);
                Rect(stage,x+4,-1.7f,7.6f,2.8f,ink,-24);
                if(game.Level==0 || game.Level==4)
                {
                    for(int i=1;i<6;i++)
                        Rect(stage,x+i*1.25f,3.2f,.96f,2.2f,ink*.6f,-32);
                    Rect(stage,x+4,3.6f,7,.07f,ink,-30);
                }
                else if(game.Level==1)
                {
                    Rect(stage,x+2,3.7f,.55f,5,ink,-28);
                    Rect(stage,x+4,2,4,.58f,ink,-28);
                    Art.Shape(stage,art.glow,x+4,2.5f,6,5,accent*.38f,-29);
                }
                else if(game.Level==2) Cable(stage,x,5.2f,8,1.4f,-29);
                else
                {
                    Rect(stage,x+4,4.2f,8,1.48f,ink,-27);
                    for(int j=0;j<5;j++) Rect(stage,x+1+j*1.5f,4.22f,1.19f,.76f,accent*.6f,-26);
                }
                Block(stage,"Ceiling anchor",x+4,5.9f,8,.14f,Layers.Anchor);
            }
            void Deck(float a,float b)
            {
                float x=(a+b)*.5f;
                Block(stage,"Relay floor",x,-2,b-a,4);
                RoofFace(stage,a,b);
                Rect(stage,x,-.035f,b-a,.065f,Art.NeonLavender,2);
                for(float stripe=a+.35f;stripe<b;stripe+=1.5f)
                    Rect(stage,stripe,-.23f,.32f,.035f,ink,2);
            }
            if (room.HasField)
            {
                Deck(-14,room.Field+1);
                Deck(room.Field+room.Gap,length+14);
                var start=new Vector2(room.Field,-.16f);
                var field=KineticCurvePlatform.Spawn(game,stage,room.Name,start,start+new Vector2(4,3),
                    new Vector2(2.6f,.32f),1.6f,.5f,.82f);
                field.ConfigureLauncher(room.Gap);
                game.fields[0]=game.launcher=field;
                game.curvePlatforms.Add(field);
                WorldMeasureTag(stage,room.Field,-.7f,"LAUNCH",Art.NeonLavender);
                Rect(stage,field.Target,.02f,2.5f,.08f,Art.SafeGreen,5);
                for(int j=-2;j<=2;j++) Rect(stage,field.ReserveTarget+j*.5f,.02f,.36f,.10f,Color.cyan,5);
                WorldMeasureTag(stage,field.Target,-.76f,"BOOST",Art.SafeGreen);
                WorldMeasureTag(stage,field.ReserveTarget,-.76f,"DASH",Color.cyan);
                Cable(stage,room.Field+1,-.4f,room.Gap-1,2,-4);
            }
            else if(room.Edge>0)
            {
                Deck(-14,room.Edge);
                Deck(room.Edge+4,length+14);
                Rect(stage,room.Edge-1,.02f,2,.065f,Art.NeonPurple,4);
                WorldMeasureTag(stage,room.Edge-1,-.7f,"JUMP",Art.NeonLavender);
            }
            else Deck(-14,length+14);

            if (room.Gate>0)
            {
                float h=game.Level==3 ? .65f : 3.7f;
                Block(stage,"Slide gate",room.Gate,1.06f+h*.5f,1.35f,h);
                Rect(stage,room.Gate,1.06f,1.35f,.06f,Art.NeonPurple,4);
                for(int i=-2;i<=2;i++) Rect(stage,room.Gate+i*.22f,1.31f,.10f,.29f,Art.Signal,4,-30);
                WorldMeasureTag(stage,room.Gate,1.6f,"S",Art.NeonLavender);
            }
            if(room.Pane>0)
            {
                float h=game.Level==2 ? 2 : 2.85f;
                bypassPane=Block(stage,"Relay glass",room.Pane,h*.5f,.18f,h,Layers.Destructible,
                    game.Level==0 ? 2.4f : 5f).gameObject;
            }
            if(game.Level==1)
            {
                var weight=KineticPendulum.Spawn(game,stage,34,4.62f,3.1f);
                var node=Art.Node(stage,"Switch",36.2f,2.32f);
                switchLamp=Art.Shape(node,art.oval,0,0,.62f,.62f,Art.Signal,4);
                WorldMeasureTag(stage,36.2f,3.1f,"0.65 kJ",Art.NeonLavender);
                node.gameObject.layer=Layers.Rail;
                var sensor=node.gameObject.AddComponent<CircleCollider2D>();
                sensor.radius=.48f;
                sensor.isTrigger=true;
                var relay=node.gameObject.AddComponent<RelaySwitch>();
                relay.Source=weight;
                relay.Game=game;
            }
            if(game.Level==2 || game.Level==3)
            {
                float x=game.Level==2 ? 60 : 42;
                float span=game.Level==2 ? 29 : 34;
                MagneticAcceleratorRail.Spawn(game,stage,x,2.2f,span,RailRole.Relay);
                WorldMeasureTag(stage,x-span*.5f+2,3,"HIGH LINE",Art.NeonLavender);
                Rect(stage,x,2.06f,span,.06f,accent,-3);
                if(game.Level==2)
                {
                    upperCable=Art.Shape(stage,art.box,80,3.6f,16,.09f,Art.Ink,-3);
                    lowerCable=Art.Shape(stage,art.box,80,.52f,16,.09f,Art.Ink,-3);
                }
                if(game.Level==3)
                {
                    var ferry=KineticCurvePlatform.Spawn(game,stage,"Train platform",new Vector2(79,-.16f),
                        new Vector2(81,-.16f),new Vector2(1.96f,.3f),2.8f,.50f,1);
                    game.curvePlatforms.Add(ferry);
                    // The window lights travel with the physical platform.
                    Rect(ferry.transform,0,-.85f,1.9f,1.2f,ink,-3);
                    for(int i=-1;i<=1;i++) Rect(ferry.transform,i*.53f,-.6f,.35f,.43f,accent,-2);
                }
            }
            WorldMeasureTag(stage,3,3.2f,room.Name,Art.NeonLavender);
            WorldMeasureTag(stage,room.Save,-.62f,"SAVE",Art.SafeGreen);
            for(int i=0;i<lamps.Length;i++)
            {
                float x=length-10+i*.86f;
                float h=2.2f+.6f*Mathf.Cos(i*1.7f);
                Rect(stage,x,h*.5f,.7f,h,ink,-8);
                lamps[i]=Art.Shape(stage,art.box,x,h-.24f,.42f,.18f,accent,-6);
            }
            Rect(stage,length,2.55f,.12f,5.1f,Art.NeonPurple,1);
            Rect(stage,length+.7f,5.1f,1.55f,.14f,Art.NeonPurple,1);
            Art.Shape(stage,art.glow,length,2.5f,4,7,accent*.45f,-10);
            WorldMeasureTag(stage,length,4.3f,game.Level==4 ? "MAST" : "RELAY",Art.NeonLavender);
        }
    }
}
