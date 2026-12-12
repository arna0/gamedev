using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Real SI Kinetic-Energy Breakable Glass:
    /// Computes E_k = 0.5 * massKg * v^2 (in kJ). Only shatters if incoming kinetic energy
    /// meets or exceeds shatterThresholdKJ (default 2.4 kJ), preserving player momentum on breakthrough
    /// and displaying floating SI energy telemetry!
    /// </summary>
    public sealed class Breakable : MonoBehaviour
    {
        public EscapeGame game;
        public float shatterThresholdKJ = 2.4f;

        public bool TryShatter(float massKg, Vector2 velocity, bool forceBreak = false)
        {
            if (!gameObject.activeSelf) return false;
            float ekKJ = 0.5f * massKg * velocity.sqrMagnitude / 1000f;
            if (!forceBreak && ekKJ < shatterThresholdKJ)
            {
                game.fx.Sparks(transform.position, Art.NeonLavender, 6);
                game.fx.Popup(transform.position + Vector3.up * 0.7f, $"{ekKJ:0.1} / {shatterThresholdKJ:0.1} kJ", Art.NeonLavender);
                return false;
            }

            Shatter(velocity, Mathf.Max(ekKJ, shatterThresholdKJ));
            return true;
        }

        public void Shatter(Vector2 momentum, float measuredKJ = 0f)
        {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            if (game.audioFx) game.audioFx.PlayGlass();
            game.fx.Impact(transform.position, 10f, momentum);
            game.fx.Shockwave(transform.position, Art.NeonPurple, 3.6f);
            game.fx.Sparks(transform.position, Art.NeonLavender, 16);
            if (measuredKJ > 0.1f)
                game.fx.Popup(transform.position + Vector3.up * 0.8f, $"{measuredKJ:0.1} kJ SHATTER", Art.NeonPurple);

            for (int i = 0; i < 12; i++)
            {
                Color tint = i % 3 == 0 ? Art.NeonPurple : (i % 3 == 1 ? Art.NeonLavender : Color.black);
                var shard = Art.Shape(game.stage, game.fx.art.taper, transform.position.x, transform.position.y,
                    0.07f, 0.24f, tint, 12, i * 31).gameObject;
                shard.layer = Layers.Debris;
                var rb = shard.AddComponent<Rigidbody2D>();
                rb.linearVelocity = momentum * 0.35f + Random.insideUnitCircle * 6f;
                rb.angularVelocity = Random.Range(-540f, 540f);
                Destroy(shard, 1.4f);
            }
        }
    }
}
