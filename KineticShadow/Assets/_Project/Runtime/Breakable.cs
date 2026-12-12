using UnityEngine;

namespace KineticShadow.Escape
{
    public sealed class Breakable : MonoBehaviour
    {
        public EscapeGame game;
        public void Shatter(Vector2 momentum)
        {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            game.fx.Impact(transform.position,8);
            for(int i=0;i<9;i++)
            {
                var shard = Art.Shape(game.stage,game.fx.art.taper,transform.position.x,transform.position.y,
                    .07f,.22f,Color.black,12,i*41).gameObject;
                shard.layer = Layers.Debris;
                var rb = shard.AddComponent<Rigidbody2D>();
                rb.linearVelocity = momentum*.3f + Random.insideUnitCircle*5;
                rb.angularVelocity = Random.Range(-480f,480f);
                Destroy(shard,1.2f);
            }
        }
    }
}
