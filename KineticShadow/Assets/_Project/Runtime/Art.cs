using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Procedural high-resolution silhouette shape & sculpted anatomical limb library
    /// driving the Vector/Limbo articulated character rig, world silhouettes, and neon-purple FX.
    /// </summary>
    public sealed class Art : MonoBehaviour
    {
        public static Transform Node(Transform parent, string label, float x = 0, float y = 0)
        {
            var t = new GameObject(label).transform;
            t.SetParent(parent, false);
            t.localPosition = new Vector3(x, y, 0);
            return t;
        }

        public static SpriteRenderer Shape(Transform parent, Sprite shape, float x, float y,
            float width, float height, Color color, int order, float angle = 0, Material material = null)
        {
            var t = Node(parent, "Silhouette", x, y);
            t.localScale = new Vector3(width, height, 1);
            t.localRotation = Quaternion.Euler(0, 0, angle);
            var r = t.gameObject.AddComponent<SpriteRenderer>();
            r.sprite = shape;
            r.color = color;
            r.sortingOrder = order;
            if (material) r.sharedMaterial = material;
            return r;
        }

        public Sprite box, oval, taper, glow, beam;
        // Sculpted anatomical silhouettes for the Vector/Limbo hooded runner & enforcers
        public Sprite hood, torso, coatTail, thigh, shin, boot, upperArm, forearm;
        public Texture2D soft;
        public Material streak;

        public static Color Ink => Color.black;
        public static Color Signal => new(1f, 0.18f, 0.34f);
        public static Color NeonPurple => new(0.76f, 0.26f, 1f);
        public static Color NeonLavender => new(0.89f, 0.70f, 1f);
        public static Color DeepInk => new(0.035f, 0.022f, 0.06f);
        public static Color Grey(float v) => new(v * 0.84f, v * 0.76f, v);

        public void Init(Material unlit)
        {
            soft = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            soft.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float d = new Vector2(x - 63.5f, y - 63.5f).magnitude / 64f;
                soft.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - d), 2)));
            }
            soft.Apply();
            glow = Sprite.Create(soft, new Rect(0, 0, 128, 128), Vector2.one * 0.5f, 128, 0, SpriteMeshType.FullRect);

            box = Polygon(new[] { new Vector2(0, 0), new Vector2(0, 1), Vector2.one, Vector2.right });
            beam = Polygon(new[] { new Vector2(0.48f, 0), Vector2.up, Vector2.one, new Vector2(0.52f, 0) });
            taper = Polygon(new[] {
                new Vector2(0.26f, 0), new Vector2(0.07f, 0.43f), new Vector2(0, 0.82f),
                new Vector2(0.18f, 1), new Vector2(0.82f, 1), new Vector2(1, 0.82f),
                new Vector2(0.92f, 0.48f), new Vector2(0.74f, 0)
            });

            Vector2[] circle = new Vector2[24];
            for (int i = 0; i < circle.Length; i++)
            {
                float a = i * Mathf.PI / 12f;
                circle[i] = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 0.5f + Vector2.one * 0.5f;
            }
            oval = Polygon(circle);

            // Sleek pointed cyberpunk parka hood silhouette (facing +X)
            hood = Polygon(new[] {
                new Vector2(0.16f, 0.04f), new Vector2(0.04f, 0.36f), new Vector2(0.08f, 0.72f),
                new Vector2(0.32f, 0.96f), new Vector2(0.72f, 0.94f), new Vector2(0.96f, 0.68f),
                new Vector2(0.92f, 0.34f), new Vector2(0.76f, 0.06f)
            }, 96);

            // Athletic tapered parkour torso / jacket
            torso = Polygon(new[] {
                new Vector2(0.24f, 0.00f), new Vector2(0.12f, 0.45f), new Vector2(0.06f, 0.85f),
                new Vector2(0.24f, 1.00f), new Vector2(0.78f, 1.00f), new Vector2(0.94f, 0.82f),
                new Vector2(0.86f, 0.44f), new Vector2(0.74f, 0.00f)
            }, 96);

            // Flowing jacket coattail wedge
            coatTail = Polygon(new[] {
                new Vector2(0.05f, 0.02f), new Vector2(0.18f, 0.98f),
                new Vector2(0.82f, 0.98f), new Vector2(0.96f, 0.20f), new Vector2(0.54f, 0.00f)
            }, 96);

            // Sculpted athletic thigh (wider at hip, tapered cleanly to knee)
            thigh = Polygon(new[] {
                new Vector2(0.26f, 0.00f), new Vector2(0.14f, 0.35f), new Vector2(0.08f, 0.78f),
                new Vector2(0.26f, 1.00f), new Vector2(0.74f, 1.00f), new Vector2(0.92f, 0.74f),
                new Vector2(0.84f, 0.34f), new Vector2(0.72f, 0.00f)
            }, 96);

            // Sculpted athletic calf/shin (muscular upper calf tapering to crisp ankle)
            shin = Polygon(new[] {
                new Vector2(0.30f, 0.00f), new Vector2(0.14f, 0.56f), new Vector2(0.20f, 0.94f),
                new Vector2(0.45f, 1.00f), new Vector2(0.80f, 0.92f), new Vector2(0.86f, 0.52f),
                new Vector2(0.68f, 0.00f)
            }, 96);

            // Sleek tactical parkour combat boot (facing +X)
            boot = Polygon(new[] {
                new Vector2(0.04f, 0.06f), new Vector2(0.06f, 0.88f), new Vector2(0.42f, 0.96f),
                new Vector2(0.88f, 0.54f), new Vector2(0.98f, 0.24f), new Vector2(0.94f, 0.02f)
            }, 96);

            // Tapered sleeve upper arm & forearm
            upperArm = Polygon(new[] {
                new Vector2(0.24f, 0.00f), new Vector2(0.12f, 0.52f), new Vector2(0.20f, 0.96f),
                new Vector2(0.80f, 0.96f), new Vector2(0.88f, 0.52f), new Vector2(0.76f, 0.00f)
            }, 96);

            forearm = Polygon(new[] {
                new Vector2(0.28f, 0.00f), new Vector2(0.16f, 0.62f), new Vector2(0.24f, 0.98f),
                new Vector2(0.76f, 0.98f), new Vector2(0.84f, 0.62f), new Vector2(0.70f, 0.00f)
            }, 96);

            streak = new Material(unlit);
            streak.mainTexture = Texture2D.whiteTexture;
        }

        static Sprite Polygon(Vector2[] vertices, int resolution = 128)
        {
            int s = resolution;
            var texture = new Texture2D(s, s, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[s * s];
            float aa = 1.5f / s;

            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) / s;
                float minSignedDist = float.MaxValue;
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector2 a = vertices[i];
                    Vector2 b = vertices[(i + 1) % vertices.Length];
                    Vector2 e = b - a;
                    float len = e.magnitude;
                    if (len < 0.0001f) continue;
                    // Clockwise winding: interior has positive cross (a->b) x (a->p) <= 0
                    float signed = (e.y * (p.x - a.x) - e.x * (p.y - a.y)) / len;
                    if (signed < minSignedDist) minSignedDist = signed;
                }
                // Soft anti-aliased edge (razor-crisp silhouettes at every scale)
                float alpha = Mathf.Clamp01((minSignedDist + aa * 0.5f) / aa);
                pixels[y * s + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, s, s), Vector2.one * 0.5f, s, 0, SpriteMeshType.FullRect);
        }

        void OnDestroy()
        {
            var all = new[] { box, oval, taper, beam, hood, torso, coatTail, thigh, shin, boot, upperArm, forearm };
            foreach (var shape in all)
            {
                if (!shape) continue;
                if (shape.texture) Destroy(shape.texture);
                Destroy(shape);
            }
            if (soft) Destroy(soft);
            if (glow) Destroy(glow);
            if (streak) Destroy(streak);
        }
    }
}
