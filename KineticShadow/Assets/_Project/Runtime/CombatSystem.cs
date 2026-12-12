using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

namespace KineticShadow.Escape
{
    public interface IWeapon
    {
        string Name { get; }
        float Recovery { get; }
        float Recoil { get; }
        void Fire(CombatSystem owner,Vector2 direction);
    }

    public sealed class CombatSystem : MonoBehaviour
    {
        sealed class Weapon : IWeapon
        {
            public string Name { get; }
            public float Recovery { get; }
            public float Recoil { get; }
            readonly System.Action<CombatSystem,Vector2> action;
            public Weapon(string label,float recovery,float recoil,System.Action<CombatSystem,Vector2> use)
            { Name=label; Recovery=recovery; Recoil=recoil; action=use; }
            public void Fire(CombatSystem owner,Vector2 direction)
            {
                action(owner,direction);
                owner.runner.Impulse(-direction*Recoil);
            }
        }
        public readonly IWeapon[] kit = {
            new Weapon("Pneumatic Burst-Pistol",.32f,.35f,(c,d)=>c.StartCoroutine(c.Burst(d))),
            new Weapon("Arc-Shotgun",.7f,6,(c,d)=>{
                for(int i=-2;i<=2;i++)
                    c.Shoot(Quaternion.Euler(0,0,i*5)*(Vector3)d,Shot.Arc);
            }),
            new Weapon("Rail-Slug Carbine",.88f,2,(c,d)=>c.Shoot(d,Shot.Rail)),
            new Weapon("Monowire Whip",.52f,.4f,(c,d)=>c.Whip(d)),
            new Weapon("Kinetic Disruptor Charge",1.15f,.5f,(c,d)=>c.Shoot(d,Shot.Charge))
        };
        KineticRunner runner;
        LineRenderer wire;
        float next,meleeReady,wireUntil,parryUntil;
        public bool Parrying => Time.time<parryUntil;
        public void Init(KineticRunner owner)
        {
            runner=owner;
            wire=owner.game.fx.Line(transform,.035f,Color.white);
            wire.positionCount=10;
        }
        void Update()
        {
            if(!runner.game.Active) return;
            if(Time.time>=wireUntil) wire.enabled=false;
            var k=Keyboard.current;
            var mouse=Mouse.current;
            if(k!=null && k.qKey.wasPressedThisFrame) runner.game.weapon=(runner.game.weapon+1)%kit.Length;
            if(k!=null && k.fKey.wasPressedThisFrame || mouse!=null && mouse.rightButton.wasPressedThisFrame) Melee();
            if(mouse!=null && mouse.leftButton.isPressed) Fire(runner.game.aim);
        }
        public bool Fire(Vector2 direction)
        {
            if(Time.time<next || !runner.game.Active) return false;
            var weapon=kit[runner.game.weapon];
            weapon.Fire(this,direction.normalized);
            next=Time.time+weapon.Recovery;
            runner.rig.Attack(direction,0);
            return true;
        }
        IEnumerator Burst(Vector2 dir)
        {
            for(int i=0;i<3;i++)
            {
                Shoot(dir,Shot.Burst);
                yield return new WaitForSeconds(.065f);
            }
        }
        Vector2 Origin => runner.Body.position + Vector2.up*(runner.Low ? -.46f : .36f);
        void Shoot(Vector2 dir,Shot kind)
        {
            runner.game.fx.Flash(Origin+dir*.5f,Art.Signal);
            KineticBolt.Spawn(runner.game,Origin+dir*.42f,dir,kind,null);
        }
        public static float Momentum(float mass, Vector2 velocity) => 9 + mass*velocity.magnitude;
        public void Melee()
        {
            if(Time.time<meleeReady || !runner.game.Active) return;
            meleeReady=Time.time+.32f;
            parryUntil=Time.time+.2f;
            int style=runner.Low ? 2 : runner.Grounded ? 1 : 3;
            runner.rig.Attack(Vector2.right,style);
            float impulse=Momentum(runner.Body.mass,runner.Body.linearVelocity);
            foreach(var a in runner.game.director.units)
            {
                if(!a || a.Dead) continue;
                Vector2 delta=a.Body.position-runner.Body.position;
                if(delta.x<-.3f || delta.x>2.35f || Mathf.Abs(delta.y)>1.65f) continue;
                if(runner.core.Siphoning) runner.core.Siphon(a,impulse);
                else
                {
                    float resistance=a.Heavy ? .2f : 1;
                    a.Strike(impulse*3*resistance,new Vector2(impulse,style==3 ? -5:5)*resistance,style==2);
                    if(a.Heavy || impulse>18) runner.Impulse(Vector2.left*Mathf.Min(5,impulse*.18f));
                }
            }
        }
        void Whip(Vector2 dir)
        {
            wire.enabled=true; wireUntil=Time.time+.16f;
            for(int i=0;i<10;i++)
            {
                float t=i/9f;
                wire.SetPosition(i,Origin+dir*6*t+Vector2.up*Mathf.Sin(t*6)*.36f);
            }
            foreach(var a in runner.game.director.units)
            {
                if(!a || a.Dead) continue;
                Vector2 delta=a.Body.position-Origin;
                if(delta.magnitude>6 || Vector2.Dot(delta.normalized,dir)<.55f) continue;
                a.Disarm();
                a.Strike(24,-delta.normalized*6+Vector2.down*10);
            }
        }
        public static void Pulse(EscapeGame game,Vector2 origin,float radius,float force)
        {
            game.fx.Impact(origin,force);
            foreach(var a in game.director.units)
            {
                if(!a || a.Dead) continue;
                Vector2 delta=a.Body.position-origin;
                if(delta.magnitude<radius) a.Strike(80,(delta.normalized+Vector2.up)*force);
            }
            foreach(var c in Physics2D.OverlapCircleAll(origin,radius,1<<Layers.Destructible))
                if(c.TryGetComponent(out Breakable glass)) glass.Shatter(Vector2.up*force*.4f);
        }
    }
}
