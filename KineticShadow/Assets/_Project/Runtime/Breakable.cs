using TMPro;
using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Real SI Kinetic-Energy Breakable Glass with live world-space diegetic threshold indicator:
    /// Computes E_k = 0.5 * massKg * v^2 (in kJ). Displays a live floating "2.4 kJ" or "5.0 kJ" tag
    /// that turns neon-green when the runner's current kinetic energy is sufficient to smash straight through,
    /// and crimson when more momentum / recoil / Density Anchor / Phase-Shift is needed!
    /// </summary>
    public sealed class Breakable : MonoBehaviour
    {
        public EscapeGame game;
        public float shatterThresholdKJ = 2.4f;
        TextMeshPro tagText;

        void Start()
        {
            if (!game || !game.font) return;
            var go = Art.Node(transform, "EnergyTag", 0f, 1.65f).gameObject;
            tagText = go.AddComponent<TextMeshPro>();
            tagText.font = game.font;
            tagText.fontSize = 2.4f;
            tagText.fontStyle = FontStyles.Bold;
            tagText.alignment = TextAlignmentOptions.Center;
            tagText.textWrappingMode = TextWrappingModes.NoWrap;
            tagText.sortingOrder = 22;
            tagText.raycastTarget = false;
            tagText.text = $"{shatterThresholdKJ:0.1} kJ";
            tagText.color = Art.NeonLavender;
        }

        void Update()
        {
            if (!tagText || !game || !game.runner) return;
            float dist = Mathf.Abs(game.runner.Body.position.x - transform.position.x);
            bool visible = game.Active && dist < 16f;
            tagText.enabled = visible;
            if (!visible) return;

            bool ready = game.runner.KineticEnergyKJ >= shatterThresholdKJ
                || (game.runner.core && (game.runner.core.Anchored || game.runner.core.Phased))
                || game.runner.Motion == KineticRunner.Move.Dash;
            tagText.color = ready ? Art.SafeGreen : Art.Signal;
        }

        public bool TryShatter(float massKg, Vector2 velocity, bool forceBreak = false)
        {
            if (!gameObject.activeSelf) return false;
            float ekKJ = 0.5f * massKg * velocity.sqrMagnitude / 1000f;
            if (!forceBreak && ekKJ < shatterThresholdKJ)
            {
                game.fx.Sparks(transform.position, Art.Signal, 8);
                game.fx.Popup(transform.position + Vector3.up * 0.9f, $"BLOCKED {ekKJ:0.1} / {shatterThresholdKJ:0.1} kJ", Art.Signal);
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
            game.fx.Shockwave(transform.position, Art.NeonPurple, 3.8f);
            game.fx.Sparks(transform.position, Art.NeonLavender, 18);
            if (measuredKJ > 0.1f)
                game.fx.Popup(transform.position + Vector3.up * 0.85f, $"{measuredKJ:0.1} kJ SHATTER!", Art.SafeGreen);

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
