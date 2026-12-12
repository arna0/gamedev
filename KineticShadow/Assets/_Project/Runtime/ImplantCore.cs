using UnityEngine;
using UnityEngine.InputSystem;

namespace KineticShadow.Escape
{
    public interface IImplant
    {
        string Name { get; }
        string Hint { get; }
        float Cooldown { get; }
        float Cost { get; }
        float Duration { get; }
        bool Engage(ImplantCore core);
        void Release(ImplantCore core);
    }

    public sealed class ImplantCore : MonoBehaviour
    {
        public sealed class Module : IImplant
        {
            public string Name { get; }
            public string Hint { get; }
            public float Cooldown { get; }
            public float Cost { get; }
            public float Duration { get; }
            readonly System.Func<ImplantCore,bool> start;
            readonly System.Action<ImplantCore> stop;
            public Module(string title,string hint,float cost,float cooldown,float duration,
                System.Func<ImplantCore,bool> begin,System.Action<ImplantCore> end)
            {
                Name=title; Hint=hint; Cost=cost; Cooldown=cooldown; Duration=duration;
                start=begin; stop=end;
            }
            public bool Engage(ImplantCore core) => start(core);
            public void Release(ImplantCore core) => stop(core);
        }

        public readonly IImplant[] modules = {
            new Module("Synaptic Overclock","Slow time to line up your next move.",25,5,1.8f,
                c=>c.runner.game.clock.Slow=true,c=>c.runner.game.clock.Slow=false),
            new Module("Phase-Shift","Pass through barriers and projectiles.",25,4,1.05f,
                c=>c.Phase(true),c=>c.Phase(false)),
            new Module("Momentum Siphon","Turn a collision into forward speed.",20,4,1.6f,
                c=>c.Siphoning=true,c=>c.Siphoning=false),
            new Module("Density Anchor","Slam down in midair to break weak floors.",20,3,1.2f,
                c=>c.Anchor(),c=>c.ReleaseAnchor()),
            new Module("Grav-Tether","Swing from an overhead crane.",20,3,1.1f,
                c=>c.Hook(),c=>c.Unhook()),
            new Module("Kinetic Repulsor","Reflect incoming fire in the aim cone.",25,4,.15f,
                c=>c.Repulse(),c=>c.wave.enabled=false)
        };
        readonly float[] ready = new float[6], ends = new float[6];
        public float Energy { get; private set; } = 100;
        public bool Phased { get; private set; }
        public bool Siphoning { get; private set; }
        public bool Anchored { get; private set; }
        public bool Tethered => joint && joint.enabled;
        KineticRunner runner;
        SpringJoint2D joint;
        LineRenderer cable, wave;
        SpriteRenderer aura;
        float baseMass, timer;
        int priorMask;

        public void Init(KineticRunner owner)
        {
            runner=owner;
            baseMass=runner.Body.mass;
            priorMask=runner.Hull.excludeLayers;
            cable=runner.game.fx.Line(transform,.032f,Color.black);
            wave=runner.game.fx.Line(transform,.045f,Color.white);
            wave.positionCount=17;
            aura=Art.Shape(transform,runner.game.fx.art.glow,0,0,4.2f,4.2f,new Color(.76f,.26f,1f,.85f),-1);
            aura.enabled=false;
        }
        public float Charge(int i) => Mathf.Clamp01(1-(ready[i]-timer)/modules[i].Cooldown);
        public bool Live(int i) => ends[i]>0;

        public bool Trigger(int i)
        {
            if (!runner.game.Active || i<0 || i>=modules.Length || timer<ready[i] || Live(i)) return false;
            var m=modules[i];
            if (Energy<m.Cost || !m.Engage(this)) return false;
            Energy-=m.Cost;
            ready[i]=timer+m.Cooldown;
            ends[i]=timer+m.Duration;
            runner.game.fx.Flash(transform.position,Art.NeonPurple);
            return true;
        }
        public void Tick(float dt)
        {
            timer+=dt;
            Energy=Mathf.Min(100,Energy+dt*9);
            for(int i=0;i<modules.Length;i++)
                if(Live(i) && timer>=ends[i]) End(i);
        }

        void Update()
        {
            if (!runner.game.Active) return;
            Tick(Time.unscaledDeltaTime);
            var k=Keyboard.current;
            if(k!=null)
            {
                for(int i=0;i<6;i++)
                    if(k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame) Trigger(i);
                if(k.eKey.wasPressedThisFrame) Trigger(runner.game.implant);
                if(k.leftShiftKey.wasPressedThisFrame) Trigger(0);
                if(k.gKey.wasPressedThisFrame && Tethered) End(4);
            }
            aura.enabled=Siphoning || Phased;
            if(Tethered)
            {
                cable.SetPosition(0,transform.position);
                cable.SetPosition(1,joint.connectedAnchor);
            }
        }

        void End(int i)
        {
            if(!Live(i)) return;
            ends[i]=0;
            modules[i].Release(this);
        }
        void OnDisable()
        {
            if (!runner) return;
            for(int i=0;i<modules.Length;i++) End(i);
        }
        bool Phase(bool on)
        {
            Phased=on;
            runner.Hull.excludeLayers = on ? priorMask | (1<<Layers.Destructible) | (1<<Layers.Projectile) : priorMask;
            return true;
        }

        public void Siphon(Agent target,float impulse)
        {
            target.Body.linearVelocity = Vector2.zero;
            runner.Body.AddForce(Vector2.right*impulse,ForceMode2D.Impulse);
            target.Strike(999,Vector2.zero);
            End(2);
        }

        bool Anchor()
        {
            if(runner.Grounded || Tethered) return false;
            Anchored=true;
            runner.Body.mass=baseMass*10;
            runner.Body.gravityScale=KineticRunner.Gravity*5;
            runner.Impulse(Vector2.down*(8+Mathf.Max(0,runner.Body.linearVelocity.y)));
            return true;
        }
        void ReleaseAnchor()
        {
            Anchored=false;
            runner.Body.mass=baseMass;
            runner.Body.gravityScale=KineticRunner.Gravity;
        }
        public void Slam()
        {
            if (!Anchored) return;
            End(3);
            CombatSystem.Pulse(runner.game,runner.Body.position,4.5f,22);
        }
        bool Hook()
        {
            if (Anchored) return false;
            var hit=Physics2D.Raycast(runner.Body.position,Vector2.one.normalized,14,1<<Layers.Anchor);
            if (!hit) return false;
            joint=gameObject.AddComponent<SpringJoint2D>();
            joint.autoConfigureConnectedAnchor=false;
            joint.connectedAnchor=hit.point;
            joint.autoConfigureDistance=false;
            joint.distance=hit.distance*.72f;
            joint.frequency=2;
            joint.dampingRatio=.55f;
            cable.enabled=true;
            runner.Impulse(new Vector2(2,3));
            return true;
        }
        void Unhook()
        {
            if(joint) { joint.enabled=false; Destroy(joint); }
            cable.enabled=false;
        }
        bool Repulse()
        {
            Vector2 origin=runner.Body.position, axis=runner.game.aim;
            var hits=Physics2D.OverlapCircleAll(origin,6,(1<<Layers.Projectile)|(1<<Layers.Squad)|(1<<Layers.Destructible));
            foreach(var hit in hits)
            {
                Vector2 delta=((Vector2)hit.bounds.center-origin).normalized;
                if(Vector2.Dot(delta,axis)<.6f) continue;
                if(hit.TryGetComponent(out KineticBolt bolt)) bolt.Reflect();
                if(hit.GetComponentInParent<Agent>() is Agent npc) npc.Strike(40,delta*24+Vector2.up*5);
            }
            wave.enabled=true;
            for(int i=0;i<17;i++)
                wave.SetPosition(i,(Vector3)origin + Quaternion.Euler(0,0,(i-8)*6.6f)*(Vector3)axis*5.8f);
            return true;
        }
    }
}
