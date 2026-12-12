using UnityEngine;
using UnityEngine.U2D.IK;

namespace KineticShadow.Escape
{
    public sealed class FluidKineticAnimator : MonoBehaviour
    {
        public readonly Transform[] bones=new Transform[8];
        public readonly float[] lengths={.47f,.46f,.47f,.46f,.32f,.29f,.32f,.29f};
        readonly Transform[] targets=new Transform[2];
        Transform pelvis,spine,root,strap;
        IKManager2D manager;
        Rigidbody2D body;
        EscapeGame game;
        Art art;
        public bool low,rolling,wall,airborne;
        float phase,attackUntil;
        int strike;
        Vector2 aim;
        public void Init(EscapeGame owner,Rigidbody2D rb,bool flipped)
        {
            game=owner; body=rb; art=game.fx.art;
            root=Art.Node(transform,"Skeleton");
            if(flipped) root.localScale=new Vector3(-1,1,1);
            pelvis=Art.Node(root,"Pelvis");
            spine=Art.Node(pelvis,"Spine");
            manager=root.gameObject.AddComponent<IKManager2D>();
            manager.alwaysUpdate=true;
            Part(pelvis,art.oval,0,.015f,.36f,.29f);
            Part(spine,art.taper,0,.295f,.43f,.62f);
            Part(spine,art.oval,0,.47f,.42f,.32f);
            Part(spine,art.box,.015f,.61f,.16f,.22f);
            var head=Art.Node(spine,"Head",.05f,.755f);
            Part(head,art.oval,0,.025f,.293f,.32f);
            Part(head,art.taper,.055f,-.05f,.225f,.235f,9);
            Part(head,art.taper,.14f,-.02f,.06f,.082f,15);
            if(rb.GetComponent<Agent>())
            {
                Part(head,art.oval,0,.075f,.365f,.27f);
                Part(head,art.box,.12f,.025f,.21f,.05f);
                Part(spine,art.box,-.19f,.39f,.18f,.43f);
            }
            else
            {
                strap=Art.Node(spine,"Jacket tab",-.14f,.56f);
                Part(strap,art.taper,-.22f,0,.07f,.52f,-83);
                Part(strap,art.taper,-.14f,-.046f,.05f,.37f,-65);
            }
            for(int i=0;i<4;i++)
            {
                bool leg=i<2;
                int j=i*2;
                Transform top=bones[j]=Art.Node(leg?pelvis:spine,leg?"Hip":"Shoulder",0,leg?0:.47f);
                Transform mid=bones[j+1]=Art.Node(top,leg?"Knee":"Elbow",0,-lengths[j]);
                Part(top,art.taper,0,-lengths[j]*.44f,leg?.217f:.153f,lengths[j]+.1f);
                Part(mid,art.oval,0,0,leg?.148f:.113f,leg?.15f:.12f);
                Part(mid,art.taper,0,-lengths[j+1]*.46f,leg?.157f:.126f,lengths[j+1]+.05f);
                var end=Art.Node(mid,leg?"Ankle":"Hand",0,-lengths[j+1]);
                if(leg)
                {
                    Part(end,art.oval,.064f,-.02f,.285f,.108f,-6);
                    Part(end,art.box,.07f,-.044f,.26f,.053f);
                    var goal=targets[i]=Art.Node(root,"Foot plant",i==0?.23f:-.24f,-.825f);
                    var solver=Art.Node(root,"Leg IK").gameObject.AddComponent<LimbSolver2D>();
                    solver.GetChain(0).effector=end;
                    solver.GetChain(0).target=goal;
                    solver.constrainRotation=true;
                    solver.Initialize();
                    manager.AddSolver(solver);
                }
                else Part(end,art.oval,0,-.023f,.11f,.159f);
            }
        }
        void Part(Transform t,Sprite sprite,float x,float y,float w,float h,float angle=0)
            => Art.Shape(t,sprite,x,y,w,h,Color.black,5,angle);
        public void Attack(Vector2 axis,int pose)
        {
            aim=axis; strike=pose; attackUntil=Time.time+.22f;
        }
        public void StopPose() { enabled=false; manager.enabled=false; }
        void Update()
        {
            if(game.Paused) return;
            float vx=Mathf.Abs(body.linearVelocity.x);
            float speed=Mathf.Clamp01(vx/7);
            phase+=Time.deltaTime*(2+speed*13);
            float cycle=Mathf.Sin(phase);
            float blend=Mathf.Clamp01((attackUntil-Time.time)*10);
            float y=low?-.59f:-.028f+Mathf.Abs(cycle)*.055f*speed;
            pelvis.localPosition=new Vector3(0,y,0);
            float lean=low?-66:wall?-10:-8-Mathf.Clamp(vx*1.8f,0,28);
            spine.localRotation=Quaternion.Euler(0,0,lean+Mathf.Sin(Time.time*2)*1.8f);
            if(strap) strap.localRotation=Quaternion.Euler(0,0,-lean+Mathf.Sin(Time.time*9)*8);
            root.localRotation=Quaternion.Euler(0,0,rolling?-Time.time*930:0);
            for(int i=0;i<2;i++)
            {
                float sign=i==0?1:-1;
                float swing=sign*cycle;
                float x=Mathf.Lerp(sign*.245f,swing*.52f,speed);
                float lift=Mathf.Max(0,sign*Mathf.Cos(phase))*.39f*speed;
                if(airborne) { x=sign*.43f; lift=i==0?.46f:.22f; }
                if(low) { x=i==0?.75f:.3f; lift=0; }
                Vector3 foot=root.TransformPoint(new Vector3(x,-.828f+lift,0));
                var floor=Physics2D.Raycast((Vector2)foot+Vector2.up*.48f,Vector2.down,.88f,Layers.Solid);
                if(floor && !airborne)
                {
                    foot.y=floor.point.y+.075f+lift;
                    targets[i].up=floor.normal;
                }
                targets[i].position=foot;
                if(i==0 && strike>0 && blend>0)
                {
                    Vector3 kick=new Vector3(strike==1?.5f:.84f,low?-.72f:strike==1?-.31f:-.48f,0);
                    targets[i].localPosition=Vector3.Lerp(targets[i].localPosition,kick,blend);
                }
                float arm=Mathf.Lerp(sign*24-6,-swing*58-7,speed);
                float bend=Mathf.Lerp(i==0?34:24,86,speed);
                if(wall) arm=140+sign*24;
                if(strike==0 && blend>0)
                {
                    float reach=Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg+90-lean;
                    arm=Mathf.LerpAngle(arm,reach-(i==0?6:26),blend);
                    bend=Mathf.Lerp(bend,i==0?8:46,blend);
                }
                bones[4+i*2].localRotation=Quaternion.Euler(0,0,arm);
                bones[5+i*2].localRotation=Quaternion.Euler(0,0,bend);
            }
        }
    }
}
