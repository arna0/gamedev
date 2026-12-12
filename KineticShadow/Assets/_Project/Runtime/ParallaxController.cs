using UnityEngine;

namespace KineticShadow.Escape
{
    public sealed class ParallaxController : MonoBehaviour
    {
        EscapeGame game;
        Art art;
        Transform far,near,sky,train,search,mist,front;
        ParticleSystem rain;
        SpriteRenderer sun;
        public void Init(EscapeGame owner)
        {
            game=owner; art=game.fx.art;
            sky=Art.Node(transform,"Sky");
            far=Art.Node(transform,"Distant skyline");
            near=Art.Node(transform,"Rail district");
            mist=Art.Node(transform,"Low cloud");
            front=Art.Node(transform,"Passing cables");
            var random=new System.Random(715);
            float Rand(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            // Layers are separate world-space sets, translated by camera travel.
            Art.Shape(sky,art.glow,2,0,32,19,new Color(1,.94f,.81f,.95f),-94);
            sun=Art.Shape(sky,art.oval,2.1f,.78f,3.18f,3.18f,new Color(1,.95f,.83f),-91);
            for(int tier=0;tier<2;tier++)
            {
                var group=tier==0?far:near;
                for(float x=-16;x< (tier==0?28:51);)
                {
                    float w=Rand(.8f,3.4f);
                    float h=Rand(-1.8f,5.5f);
                    if(Mathf.Abs(x)<3.8f) h-=tier==0?2.6f:4.5f;
                    if(tier==1 && x>0 && x<6) h-=1.8f;
                    int z=tier==0?-80:-53;
                    Color ink=Art.Grey(tier==0?Rand(.55f,.68f):Rand(.28f,.46f));
                    Rect(group,x,h-6,w,12,ink,z);
                    Rect(group,x-w*.23f,h+.18f,w*.44f,.38f,ink,z);
                    Rect(group,x-w*.4f,h+.55f,.032f,1.13f,ink,z);
                    Rect(group,x+w*.32f,h-6,w*.23f,11.96f,Color.Lerp(ink,Color.black,.09f),z+1);
                    if(tier==1)
                    {
                        for(int j=0;j<8;j++)
                        {
                            float line=h-.24f-j*.35f;
                            Rect(group,x,line,w*.94f,.055f,Art.Grey(.25f),z+2);
                            if(random.Next(3)==0)
                                Rect(group,x-w*.16f,line,w*.29f,.043f,new Color(.86f,.79f,.66f,.6f),z+3);
                        }
                        Rect(group,x-w*.4f,h+1.12f,.059f,.055f,Art.Signal,z+2);
                    }
                    x+=w+Rand(.2f,1.65f);
                }
            }
            for(int i=0;i<9;i++)
            {
                float x=-10+i*7;
                var crane=Art.Node(near,"Crane",x,2.1f+Rand(-1,2));
                Color c=Art.Grey(.26f);
                Rect(crane,0,-3,.16f,6,c,-45);
                Rect(crane,1,0,4.7f,.085f,c,-45);
                Rect(crane,0,.27f,.056f,.7f,c,-45);
                Rect(crane,1.42f,.31f,2.92f,.026f,c,-45,-12);
                Rect(crane,2.94f,-.6f,.021f,1.25f,c,-45);
                Rect(crane,2.94f,-1.23f,.13f,.18f,c,-45);
                Rect(crane,-.94f,-.1f,.5f,.22f,c,-45);
            }
            for(int i=0;i<14;i++)
                Art.Shape(mist,art.glow,-18+i*4, Rand(-3,2),Rand(15,28),Rand(3,8),
                    new Color(.89f,.93f,.95f,.31f),i%2==0?-65:-39);
            Rect(near,15,-1.16f,72,.17f,Art.Grey(.18f),-35,3);
            train=Art.Node(near,"Monorail");
            for(int i=0;i<4;i++)
            {
                Rect(train,i*1.7f,0,1.65f,.31f,Art.Grey(.17f),-34);
                Rect(train,i*1.7f,.036f,1.48f,.075f,new Color(.94f,.8f,.6f),-32);
            }
            search=Art.Node(sky,"Searchlight",4,-4);
            Art.Shape(search,art.beam,0,6,2.1f,12,new Color(1,1,.92f,.16f),-38);
            for(int i=0;i<11;i++)
            {
                float x=i*15-5;
                Rect(front,x,-3,.28f,6,Color.black,20,5);
                Cable(front,x,-1.75f,15,2.4f,20);
            }
            for(int i=0;i<3;i++) Cable(near,-6,4.3f+i*.17f,11,1.12f+i*.16f,-24);
            SetupRain();
        }

        void SetupRain()
        {
            rain=Art.Node(transform,"Rain").gameObject.AddComponent<ParticleSystem>();
            rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=rain.main;
            main.startSpeed=0;
            main.startSize=.018f;
            main.startLifetime=1.2f;
            main.maxParticles=1000;
            main.startColor=new Color(.86f,.92f,1,.42f);
            main.simulationSpace=ParticleSystemSimulationSpace.Local;
            var shape=rain.shape;
            shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=new Vector3(32,14,.01f);
            var emission=rain.emission;
            emission.rateOverTime=710;
            var velocity=rain.velocityOverLifetime;
            velocity.enabled=true;
            velocity.x=-4; velocity.y=-14; velocity.z=0;
            var renderer=rain.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Stretch;
            renderer.velocityScale=.018f;
            renderer.lengthScale=2;
            renderer.sharedMaterial=art.streak;
            renderer.sortingOrder=15;
            rain.Play();
        }

        void Rect(Transform t,float x,float y,float w,float h,Color c,int z,float angle=0)
            => Art.Shape(t,art.box,x,y,w,h,c,z,angle,z>=-53 && z<=-10 ? game.lit:game.unlit);
        void Cable(Transform t,float x,float y,float span,float sag,int order)
        {
            var line=game.fx.Line(t,.023f,Color.black);
            line.useWorldSpace=false;
            line.enabled=true; line.positionCount=19;
            line.sortingOrder=order;
            for(int i=0;i<19;i++)
            {
                float u=i/18f;
                line.SetPosition(i,new Vector3(x+span*u,y-4*u*(1-u)*sag,0));
            }
        }

        public void BuildRoute(Transform t,int district)
        {
            game.view.backgroundColor=district switch {
                1=>new Color(.53f,.65f,.72f),2=>new Color(.68f,.52f,.47f),_=>new Color(.68f,.71f,.73f)};
            sun.color=district==2?new Color(1,.54f,.34f):new Color(1,.96f,.83f);
            float shift=district*1.25f;
            // Roof edges and drainage girders, with three gaps.
            float start=-17;
            foreach(float end in new[]{24+shift,59+shift,86+shift,120})
            {
                float width=end-start;
                Block(t,"Roof",(end+start)/2,-2,width,4);
                Rect(t,(end+start)/2,-.27f,width,.035f,Art.Grey(.15f),2);
                for(float j=start+.5f;j<end;j+=1.7f)
                {
                    Rect(t,j,-.12f,.05f,.05f,Art.Grey(.27f),3);
                    Rect(t,j,-1.65f,.04f,2.6f,Art.Grey(.08f),2);
                }
                if(end<110)
                {
                    float gap=2.15f+district*.35f;
                    Cable(t,end-.3f,-.45f,gap+.6f,1.1f,2);
                    start=end+gap;
                }
            }
            // Suspended trusses support the tether without blocking a jump.
            for(int i=0;i<5;i++)
            {
                float x=i*24+8;
                Block(t,"Tether truss",x,5.75f,24,.18f,Layers.Anchor);
                Rect(t,x,6.12f,24,.1f,Color.black,2);
                for(int j=-12;j<12;j++)
                    Rect(t,x+j,5.94f,.68f,.062f,Color.black,2,j%2==0?35:-35);
            }
            foreach(float x in new[]{6f,36f,68f,101f})
            {
                Block(t,"Vent",x+shift,.38f,1.05f,.76f);
                Rect(t,x+shift,.75f,1.19f,.095f,Color.black,3);
                for(int j=0;j<4;j++) Rect(t,x+shift,.2f+.11f*j,.66f,.03f,Art.Grey(.24f),4);
            }
            foreach(float x in new[]{13f,49f,78f})
            {
                Block(t,"Slide gate",x,3.32f,1.34f,4.55f);
                for(int i=0;i<4;i++) Rect(t,x-.46f+i*.3f,1.22f,.1f,.24f,Art.Signal,3,-28);
            }
            Block(t,"Glass",32+shift,1.35f,.15f,2.7f,Layers.Destructible);
            Block(t,"Glass",91,1.35f,.15f,2.7f,Layers.Destructible);
            Block(t,"Service wall",64,1.35f,2.3f,2.7f);
            Block(t,"Weak mezzanine",73,1.9f,4,.19f,Layers.Destructible);
            Block(t,"Mount",55,4.6f,.43f,2.5f);
            for(int i=0;i<10;i++)
            {
                float x=40+i*2.1f;
                Rect(t,x,2.8f,2.06f,5.6f,new Color(.55f,.63f,.66f,.66f),-16);
                Rect(t,x-1,2.8f,.13f,5.6f,Art.Grey(.14f),-15);
                Rect(t,x,4.7f,2.12f,.08f,Art.Grey(.16f),-13);
                Rect(t,x,5.15f,1.45f,.046f,Color.white,-12);
                Rect(t,x,.85f,1.55f,.13f,Art.Grey(.22f),-12);
                Rect(t,x-.6f,.38f,.085f,.82f,Art.Grey(.22f),-12);
            }
            Rect(t,108,2,.15f,4,Art.Signal,0);
            Rect(t,109.1f,4,2.36f,.15f,Art.Signal,0);
        }

        void Block(Transform t,string label,float x,float y,float w,float h,int layer=Layers.Ground)
        {
            var r=Art.Shape(t,art.box,x,y,w,h,Color.black,1);
            r.name=label;
            r.gameObject.layer=layer;
            r.gameObject.AddComponent<BoxCollider2D>();
            if(layer==Layers.Destructible)
            {
                r.gameObject.AddComponent<Breakable>().game=game;
                Rect(r.transform,0,.03f,.3f,.83f,Art.Grey(.56f),2);
            }
        }
        void LateUpdate()
        {
            var c=game.view.transform.position;
            float t=Time.time;
            sky.position=new Vector3(c.x,c.y,0);
            far.position=new Vector3(c.x*.91f,c.y*.82f,0);
            near.position=new Vector3(c.x*.71f,c.y*.62f,0);
            mist.position=new Vector3(c.x*.85f+Mathf.Sin(t*.18f),c.y*.65f,0);
            front.position=new Vector3(-c.x*.18f,-.16f,0);
            float railX=Mathf.Repeat(t*4,48)-12;
            train.localPosition=new Vector3(railX,-1.75f+railX*.0524f,0);
            train.localRotation=Quaternion.Euler(0,0,3);
            search.localRotation=Quaternion.Euler(0,0,28+Mathf.Sin(t*.47f)*19);
            rain.transform.position=new Vector3(c.x,c.y+6,0);
            if(game.rain!=rain.gameObject.activeSelf) rain.gameObject.SetActive(game.rain);
        }
    }
}
