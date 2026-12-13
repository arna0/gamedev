using UnityEngine;

namespace KineticShadow.Escape
{
    public sealed class RelaySwitch : MonoBehaviour
    {
        public KineticProp Source;
        public EscapeGame Game;
        void OnTriggerEnter2D(Collider2D other)
        {
            if (!Source || other.attachedRigidbody!=Source.Body) return;
            var body=Source.Body;
            Game.PowerBypass(.5f*body.mass*60f*body.linearVelocity.sqrMagnitude/1000f);
        }
    }
}
