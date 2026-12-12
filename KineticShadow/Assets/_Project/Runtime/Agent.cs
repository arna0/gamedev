using UnityEngine;

namespace KineticShadow.Escape
{
    public sealed class Agent : MonoBehaviour
    {
        public Role role;
        public Rigidbody2D Body { get; private set; }
        public bool Dead { get; private set; }
        public bool Heavy => role==Role.Shield && !disarmed;
        EscapeGame game;
        FluidKineticAnimator rig;
        EnforcerRagdoll ragdoll;
        Collider2D hull;
        LineRenderer sight;
        Transform shield;
        SpriteRenderer eye, machineSprite;
        bool disarmed;
        float health, nextAction, stagger, hoverY, jumpReady, lockAt, firedUntil;
        public const float KineticThreshold=12;

        public void Init(EscapeGame owner,Role species)
        {
            role=species;
            game=owner;
            gameObject.layer=Layers.Squad;
            Body=gameObject.AddComponent<Rigidbody2D>();
            Body.freezeRotation=true;
            Body.gravityScale=KineticRunner.Gravity;
            Body.mass=Heavy?4:1;
            health=role==Role.Chaser?100:Heavy?90:42;
            var art=owner.fx.art;
            if(role==Role.Drone || role==Role.Turret)
            {
                Body.bodyType=RigidbodyType2D.Kinematic;
                hoverY=Body.position.y;
                hull=gameObject.AddComponent<BoxCollider2D>();
                ((BoxCollider2D)hull).size=new Vector2(1,.5f);
                var v = owner.sprites;
                Sprite initial = v ? (role==Role.Drone ? (v.sniperDrone!=null && v.sniperDrone.Length>0 ? v.sniperDrone[0] : null)
                    : (v.autoTurret!=null && v.autoTurret.Length>0 ? v.autoTurret[0] : null)) : null;
                if (initial)
                {
                    // Subtle neon-purple backlight halo behind Drone/Turret so #000000 silhouettes pop crisply
                    Art.Shape(transform, art.glow, 0f, 0f, 2.8f, 2.2f, new Color(0.76f, 0.28f, 1.0f, 0.34f), 4);
                    var node = Art.Node(transform, role==Role.Drone ? "SniperDroneSprite" : "AutoTurretSprite");
                    float sc = role==Role.Drone ? 2.20f : 2.40f;
                    node.localScale = new Vector3(-sc, sc, 1f);
                    machineSprite = node.gameObject.AddComponent<SpriteRenderer>();
                    machineSprite.sprite = initial;
                    machineSprite.color = Color.black;
                    machineSprite.sortingOrder = 6;
                    if (owner.unlit) machineSprite.sharedMaterial = owner.unlit;
                }
                else
                {
                    Art.Shape(transform,art.taper,0,0,.96f,.5f,Color.black,5);
                }
                eye=Art.Shape(transform,art.glow,-.32f,0,.36f,.36f,Art.Signal,7);
                sight=owner.fx.Line(transform,.025f,Art.Signal);
                return;
            }
            var box=gameObject.AddComponent<CapsuleCollider2D>();
            hull=box;
            box.size=new Vector2(.65f,1.8f);
            if(role==Role.Chaser) box.excludeLayers=1<<Layers.Destructible;
            if(Heavy)
            {
                gameObject.layer=Layers.Destructible;
                box.size=new Vector2(.76f,.88f);
                box.offset=Vector2.up*.46f;
                Body.bodyType=RigidbodyType2D.Kinematic;
                // Neon-purple glowing riot-shield energy rim
                shield=Art.Shape(transform,art.box,-.42f,.42f,.055f,1.18f,new Color(.78f,.28f,1f,.92f),8,-6).transform;
            }
            rig=gameObject.AddComponent<FluidKineticAnimator>();
            rig.Init(game,Body,role!=Role.Chaser);
            ragdoll=gameObject.AddComponent<EnforcerRagdoll>();
            ragdoll.Bind(Body,rig);
        }

        void FixedUpdate()
        {
            if(Dead || !game.Active) return;
            Vector2 p=Body.position;
            var runner=game.runner;
            Vector2 delta=runner.Body.position-p;
            if(p.y < -5)
            {
                if(role==Role.Chaser) Recover();
                else Strike(999,Vector2.down*13);
                return;
            }
            if(Time.time<stagger || Heavy) return;
            if(sight)
            {
                if(!disarmed) Track(runner,delta);
                return;
            }
            if(role==Role.Shield || role==Role.Interceptor && Mathf.Abs(delta.x)>12) return;
            bool chase=role==Role.Chaser;
            float chaseSign = delta.x >= 0 ? 1f : -1f;
            float speed=chase? chaseSign * Mathf.Clamp(6.2f+(Mathf.Abs(delta.x)-8)*.75f, 4.8f, 13.5f) : chaseSign * 5.2f;
            Vector2 v=Body.linearVelocity;
            Body.AddForce(Vector2.right*Mathf.Clamp((speed-v.x)*10,-40,40));
            int mask=chase ? 1<<Layers.Ground : Layers.Solid;
            bool landed=Physics2D.Raycast(p,Vector2.down,1.02f,mask);
            rig.airborne=!landed;
            var direction=Vector2.right*chaseSign;
            bool obstacle=Physics2D.Raycast(p-Vector2.up*.5f,direction,1.7f,mask);
            bool gap=!Physics2D.Raycast(p+direction*1.6f,Vector2.down,2,mask);
            bool overhead=Physics2D.Raycast(p+Vector2.up*.5f,direction,2,mask);
            var cap=(CapsuleCollider2D)hull;
            bool slide=overhead && !obstacle || rig.low &&
                Physics2D.OverlapBox(p+Vector2.up*.45f,new Vector2(.7f,.88f),0,mask);
            if(slide!=rig.low)
            {
                rig.low=slide;
                cap.size=new Vector2(.65f,slide?.8f:1.8f);
                cap.offset=slide ? Vector2.down*.5f:Vector2.zero;
            }
            // A capsule can balance on a vent corner with the floor probe
            // over empty space and the shin probe just above the vent.
            bool pinned=chase && delta.x>2 && Mathf.Abs(v.x)<1.2f && Mathf.Abs(v.y)<.45f && !overhead;
            bool climb=pinned || chase && !landed && obstacle && v.x<2 && v.y<2;
            if(!slide && (landed && (obstacle||gap) || climb) && Time.time>jumpReady)
            {
                float launch=pinned ? 9 : overhead || gap || climb ? 14.3f:9;
                Body.AddForce(Vector2.up*(launch-v.y),ForceMode2D.Impulse);
                jumpReady=Time.time+.5f;
            }
            if(chase && Mathf.Abs(delta.x)<.7f && Mathf.Abs(delta.y)<1.1f && !runner.core.Phased) Contact(runner,null);
            if(!chase && Mathf.Abs(delta.x)<1.2f) rig.Attack(Vector2.left,1);
        }

        void Track(KineticRunner runner,Vector2 delta)
        {
            if(role==Role.Drone)
                Body.linearVelocity=new Vector2(0,(hoverY+Mathf.Sin(Time.time*2)*.4f-Body.position.y)*4);
            if(Mathf.Abs(delta.x)>11 || Time.time<nextAction)
            {
                sight.enabled=false;
                lockAt=0;
                UpdateMachineFrame(Time.time < firedUntil ? 2 : 0);
                return;
            }
            if(lockAt==0) lockAt=Time.time+(role==Role.Drone?1.05f:.68f);
            Vector2 aim=delta+Vector2.up*.38f;
            if(role==Role.Turret) aim+=runner.Body.linearVelocity*delta.magnitude/21;
            sight.enabled=true;
            sight.SetPosition(0,Body.position);
            sight.SetPosition(1,Body.position+aim.normalized*18);
            eye.color=Time.time>lockAt-.2f ? Color.white:Art.Signal;
            UpdateMachineFrame(Time.time < firedUntil ? 2 : 1);
            if(Time.time<lockAt) return;
            KineticBolt.Spawn(game,Body.position,aim,Shot.Hostile,this);
            game.fx.Flash(Body.position,Art.Signal);
            firedUntil = Time.time + .18f;
            UpdateMachineFrame(2);
            nextAction=Time.time+1.25f;
            lockAt=0;
            sight.enabled=false;
        }

        void UpdateMachineFrame(int idx)
        {
            if(!machineSprite || !game || !game.sprites) return;
            var arr = role==Role.Drone ? game.sprites.sniperDrone : game.sprites.autoTurret;
            if(arr!=null && arr.Length>0)
                machineSprite.sprite = arr[Mathf.Clamp(idx, 0, arr.Length-1)];
            if (role == Role.Drone)
            {
                float bank = Mathf.Sin(Time.time * 3.2f) * 6f;
                machineSprite.transform.localRotation = Quaternion.Euler(0f, 0f, bank);
            }
        }

        public void Contact(KineticRunner r,Collision2D hit)
        {
            if(Dead || r.core.Phased || Time.time<stagger) return;
            if(r.core.Siphoning)
            {
                float impulse=hit!=null ? hit.GetContact(0).normalImpulse : Body.mass*Body.linearVelocity.magnitude;
                r.core.Siphon(this,Mathf.Abs(impulse));
            }
            else if(r.combat.Parrying && !Heavy) Strike(55,new Vector2(18,5));
            else if(role==Role.Chaser) game.FinishRun("RETRIEVAL SQUAD CAUGHT UP");
            else if(Heavy && r.Low) return;
            else if(!Heavy && r.Low) Strike(50,new Vector2(12,2),true);
            else r.Hurt(Heavy?5:3);
        }
        public void Disarm()
        {
            disarmed=true;
            if(shield)
            {
                shield.gameObject.SetActive(false);
                gameObject.layer=Layers.Squad;
                Body.mass=1;
                var cap=(CapsuleCollider2D)hull;
                cap.offset=Vector2.zero;
                cap.size=new Vector2(.65f,1.8f);
            }
            if(sight) sight.enabled=false;
            Body.bodyType=RigidbodyType2D.Dynamic;
        }
        public void Strike(float damage,Vector2 impulse,bool trip=false)
        {
            if(Dead) return;
            health-=damage;
            stagger=Time.time+.28f;
            if(sight) sight.enabled=false;
            game.fx.Impact(transform.position,impulse.magnitude*.6f);
            bool topple=health<=0 || impulse.magnitude>=KineticThreshold || trip && !Heavy;
            if(topple)
            {
                Dead=true;
                hull.enabled=false;
                if(ragdoll)
                {
                    if(shield) shield.gameObject.SetActive(false);
                    ragdoll.Release(impulse);
                }
                else
                {
                    Body.bodyType=RigidbodyType2D.Dynamic;
                    Body.freezeRotation=false;
                    Body.angularVelocity=380;
                    Body.AddForce(impulse,ForceMode2D.Impulse);
                }
                if(role==Role.Chaser) Invoke(nameof(Recover),2.6f);
                else Destroy(gameObject,3);
            }
            else if(Body.bodyType==RigidbodyType2D.Dynamic) Body.AddForce(impulse,ForceMode2D.Impulse);
        }
        void Recover()
        {
            if(!game.Active) return;
            float x=game.Distance-10;
            var roof=Physics2D.Raycast(new Vector2(x,6),Vector2.down,12,1<<Layers.Ground);
            game.director.chaser=game.director.Spawn(Role.Chaser,x,roof ? roof.point.y+1:2);
            Destroy(gameObject);
        }
    }
}
