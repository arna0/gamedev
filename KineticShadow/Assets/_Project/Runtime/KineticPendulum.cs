using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Hanging physics wrecking pendulum suspended by a real HingeJoint2D chain under overhead trusses.
    /// Shoot, kick, or swing it into enemies and barriers!
    /// </summary>
    public sealed class KineticPendulum : MonoBehaviour
    {
        public static KineticProp Spawn(EscapeGame owner, Transform parent, float anchorX, float anchorY, float chainLen)
        {
            var art = owner.fx.art;
            var anchor = Art.Node(parent, "PendulumAnchor", anchorX, anchorY).gameObject;
            var anchorRb = anchor.AddComponent<Rigidbody2D>();
            anchorRb.bodyType = RigidbodyType2D.Static;
            Art.Shape(anchor.transform, art.oval, 0f, 0f, 0.24f, 0.24f, Art.NeonPurple, 4);

            var bob = Art.Node(parent, "WreckingWeight", anchorX + 0.8f, anchorY - chainLen).gameObject;
            bob.layer = Layers.Destructible;
            var bobRb = bob.AddComponent<Rigidbody2D>();
            bobRb.mass = 3.2f;
            bobRb.gravityScale = 2.4f;
            bobRb.linearDamping = 0.08f;
            bobRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = bob.AddComponent<CircleCollider2D>();
            col.radius = 0.48f;

            var joint = bob.AddComponent<HingeJoint2D>();
            joint.connectedBody = anchorRb;
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = new Vector2(0f, chainLen);
            joint.connectedAnchor = Vector2.zero;

            var prop = bob.AddComponent<KineticProp>();
            prop.game = owner;
            prop.explosive = false;

            Art.Shape(bob.transform, art.oval, 0f, 0f, 0.96f, 0.96f, Art.Ink, 5);
            Art.Shape(bob.transform, art.oval, 0f, 0f, 0.34f, 0.34f, Art.NeonPurple, 6);
            Art.Shape(bob.transform, art.box, 0f, chainLen * 0.5f, 0.055f, chainLen, Color.black, 3);
            return prop;
        }
    }
}
