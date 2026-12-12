using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KineticShadow.Escape
{
    public sealed class KineticFXManager : MonoBehaviour
    {
        public Art art;
        EscapeGame game;
        Volume volume;
        Bloom bloom;
        ChromaticAberration fringe;
        Vignette vignette;
        Light2D flash;
        SpriteRenderer halo;
        float impact, pulse;
        public Vector3 Shake => game.shake ? (Vector3)Random.insideUnitCircle*impact*.1f:Vector3.zero;
        public void Init(EscapeGame owner)
        {
            game=owner;
            art=gameObject.AddComponent<Art>();
            art.Init(game.unlit);
            var sky=Art.Node(transform,"Overcast").gameObject.AddComponent<Light2D>();
            sky.lightType=Light2D.LightType.Global;
            sky.intensity=.82f;
            flash=Art.Node(transform,"Pulse").gameObject.AddComponent<Light2D>();
            flash.lightType=Light2D.LightType.Point;
            flash.pointLightOuterRadius=4;
            flash.intensity=0;
            halo=Art.Shape(flash.transform,art.glow,0,0,2,2,Color.clear,7);
            volume=gameObject.AddComponent<Volume>();
            volume.isGlobal=true;
            volume.priority=10;
            volume.profile=ScriptableObject.CreateInstance<VolumeProfile>();
            bloom=volume.profile.Add<Bloom>(true);
            bloom.threshold.value=.88f;
            vignette=volume.profile.Add<Vignette>(true);
            vignette.smoothness.value=.65f;
            fringe=volume.profile.Add<ChromaticAberration>(true);
        }
        public void Impact(Vector2 position,float impulse)
        {
            impact=Mathf.Max(impact,Mathf.Clamp01(impulse/18));
            if(impulse>8) Flash(position,Art.Signal);
        }
        public void Flash(Vector2 position,Color tint)
        {
            flash.transform.position=position;
            flash.color=tint;
            pulse=1;
        }
        public LineRenderer Line(Transform t,float width,Color color)
        {
            var line=Art.Node(t,"Trace").gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial=art.streak;
            line.startWidth=line.endWidth=width;
            line.startColor=line.endColor=color;
            line.sortingOrder=9;
            line.positionCount=2;
            line.enabled=false;
            return line;
        }
        public TrailRenderer Trail(Transform t,float seconds,float width)
        {
            var tr=t.gameObject.AddComponent<TrailRenderer>();
            tr.sharedMaterial=art.streak;
            tr.time=seconds;
            tr.startWidth=width;
            tr.endWidth=0;
            tr.startColor=Art.Signal;
            tr.endColor=Color.clear;
            tr.sortingOrder=3;
            tr.minVertexDistance=.07f;
            return tr;
        }
        void Update()
        {
            float dt=Time.unscaledDeltaTime;
            impact=Mathf.MoveTowards(impact,0,dt*4);
            pulse=Mathf.MoveTowards(pulse,0,dt*6);
            flash.intensity=pulse*3;
            halo.color=flash.color*(pulse*1.5f);
            float surge=Mathf.Max(impact,game.clock.Slow?.62f:0);
            bloom.intensity.value=.24f+surge*.5f;
            fringe.intensity.value=surge*.46f;
            vignette.intensity.value=.22f+.13f*surge;
            if(!game.runner) return;
            var tr=game.runner.GetComponent<TrailRenderer>();
            float speed=Mathf.InverseLerp(5,18,game.runner.Body.linearVelocity.magnitude);
            tr.startWidth=.14f*speed;
            tr.startColor=Color.Lerp(Color.clear,Art.Signal*2,speed);
        }
    }
}
