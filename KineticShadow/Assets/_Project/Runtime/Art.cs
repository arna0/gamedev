using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Procedural high-resolution anti-aliased silhouette sprites & palette for KINETIC SHADOW.
    /// Sculpted organic anatomical parts seamlessly overlap into a razor-sharp Vector/Limbo human silhouette
    /// matching the exact Hooded Runner & Tactical Enforcer designs (128x256 smooth Bezier profiles).
    /// </summary>
    public sealed class Art : MonoBehaviour
    {
        public static readonly Color Ink = Color.black;
        public static readonly Color NeonPurple = new(0.76f, 0.26f, 1.00f, 1f);
        public static readonly Color NeonLavender = new(0.88f, 0.64f, 1.00f, 1f);
        public static readonly Color Signal = new(1.00f, 0.16f, 0.34f, 1f);
        public static readonly Color SafeGreen = new(0.32f, 0.96f, 0.64f, 1f);
        public static readonly Color Steel = new(0.18f, 0.16f, 0.22f, 1f);

        public Sprite box, oval, taper, glow, beam;

        // High-resolution anatomical silhouette segments (seamless Vector/Limbo character rig)
        public Sprite hood, enforcerHelmet, torso, armorTorso, coatTail;
        public Sprite thigh, shin, boot, upperArm, forearm, bladeArm;

        public Material streak;
        Sprite[] owned;

        public void Init(Material unlit)
        {
            box = Make(16, 16, (u, v) => 1f);
            oval = Make(64, 64, (u, v) => Smooth(1f - new Vector2(u * 2f - 1f, v * 2f - 1f).magnitude, 0.08f));
            taper = Make(32, 96, (u, v) =>
            {
                float halfW = Mathf.Lerp(0.28f, 0.48f, v);
                float dx = Mathf.Abs(u - 0.5f) / halfW;
                float dy = Mathf.Max(0f, 0.14f - v) * 7f + Mathf.Max(0f, v - 0.86f) * 7f;
                return Smooth(1f - Mathf.Max(dx, dy), 0.10f);
            });
            glow = Make(128, 128, (u, v) => Mathf.Pow(Mathf.Clamp01(1f - new Vector2(u * 2f - 1f, v * 2f - 1f).magnitude), 2.2f));
            beam = Make(64, 128, (u, v) =>
            {
                float span = Mathf.Lerp(0.14f, 0.50f, v);
                return Mathf.Clamp01(1f - Mathf.Abs(u - 0.5f) / span) * (1f - v) * 0.9f;
            });

            // 1. Sleek pointed Hooded Runner silhouette (facing +X, exact profile of MainMenuKeyArt / parkour_expansion_v3!)
            hood = Make(128, 128, (u, v) =>
            {
                // Cranium + pointed rear cowl + draped collar neck
                Vector2 p = new Vector2((u - 0.52f) * 2.1f, (v - 0.48f) * 2.1f);
                float skull = 1f - new Vector2(p.x / 0.68f, (p.y - 0.08f) / 0.72f).magnitude;
                // Pointed back hood peak draping rearward (-X)
                float hoodPeak = 1f - new Vector2((p.x + 0.42f) / 0.62f, (p.y - 0.14f - Mathf.Max(0f, -p.x) * 0.25f) / 0.52f).magnitude;
                // Hood visor brim jutting slightly forward (+X, top)
                float brim = 1f - new Vector2((p.x - 0.34f) / 0.42f, (p.y - 0.34f) / 0.26f).magnitude;
                // Collar & chin guard wrapping neck cleanly down to bottom pivot
                float collar = 1f - Mathf.Max(Mathf.Abs(p.x + 0.06f) / 0.58f, Mathf.Abs(p.y + 0.62f) / 0.38f);
                // Crisp recessed visor slit notch on front face (+X) so head direction reads razor-sharp!
                float visorCut = (p.x > 0.36f && p.y > -0.14f && p.y < 0.22f) ? (p.x - 0.36f) * 3.2f : 0f;
                float shape = Mathf.Max(Mathf.Max(skull, hoodPeak), Mathf.Max(brim, collar)) - visorCut;
                return Smooth(shape, 0.06f);
            }, 0.50f, 0.18f);

            // 2. Tactical Enforcer combat helmet (rounded visor helmet with chin strap)
            enforcerHelmet = Make(128, 128, (u, v) =>
            {
                Vector2 p = new Vector2((u - 0.50f) * 2.1f, (v - 0.50f) * 2.1f);
                float dome = 1f - new Vector2(p.x / 0.70f, (p.y - 0.10f) / 0.74f).magnitude;
                float jaw = 1f - new Vector2((p.x - 0.12f) / 0.62f, (p.y + 0.28f) / 0.42f).magnitude;
                float neck = 1f - Mathf.Max(Mathf.Abs(p.x) / 0.46f, Mathf.Abs(p.y + 0.68f) / 0.32f);
                return Smooth(Mathf.Max(dome, Mathf.Max(jaw, neck)), 0.06f);
            }, 0.50f, 0.16f);

            // 3. Athletic tapered runner torso (broad shoulders -> slim waist -> hip saddle, pivot at pelvis bottom)
            torso = Make(128, 192, (u, v) =>
            {
                float halfW = v < 0.28f ? Mathf.Lerp(0.28f, 0.26f, v / 0.28f)
                    : v < 0.78f ? Mathf.Lerp(0.26f, 0.44f, Mathf.SmoothStep(0f, 1f, (v - 0.28f) / 0.50f))
                    : Mathf.Lerp(0.44f, 0.22f, (v - 0.78f) / 0.22f);
                // Slight athletic chest thrust (+X) and back curve (-X)
                float centerX = 0.50f + Mathf.Sin(v * Mathf.PI) * 0.055f;
                float dx = Mathf.Abs(u - centerX) / halfW;
                float capBot = v < 0.14f ? (0.14f - v) / 0.14f : 0f;
                float capTop = v > 0.90f ? (v - 0.90f) / 0.10f : 0f;
                return Smooth(1f - Mathf.Sqrt(dx * dx + capBot * capBot + capTop * capTop), 0.06f);
            }, 0.50f, 0.08f);

            // 4. Heavy armored Enforcer torso (bulky tactical vest + broad shoulder pauldrons)
            armorTorso = Make(128, 192, (u, v) =>
            {
                float halfW = v < 0.30f ? Mathf.Lerp(0.32f, 0.34f, v / 0.30f)
                    : v < 0.84f ? Mathf.Lerp(0.34f, 0.48f, (v - 0.30f) / 0.54f)
                    : Mathf.Lerp(0.48f, 0.26f, (v - 0.84f) / 0.16f);
                float dx = Mathf.Abs(u - 0.50f) / halfW;
                float capBot = v < 0.12f ? (0.12f - v) / 0.12f : 0f;
                float capTop = v > 0.91f ? (v - 0.91f) / 0.09f : 0f;
                return Smooth(1f - Mathf.Sqrt(dx * dx + capBot * capBot + capTop * capTop), 0.06f);
            }, 0.50f, 0.08f);

            // 5. Flowing open cyberpunk runner jacket/coat tail (pivots from lower back)
            coatTail = Make(96, 160, (u, v) =>
            {
                // Tapered flared hem narrower at waist (top v=1), flaring cleanly toward hem (v=0)
                float center = Mathf.Lerp(0.38f, 0.62f, v);
                float halfW = Mathf.Lerp(0.30f, 0.18f, v);
                float dx = Mathf.Abs(u - center) / halfW;
                float ends = (v < 0.08f ? (0.08f - v) * 10f : 0f) + (v > 0.92f ? (v - 0.92f) * 10f : 0f);
                return Smooth(1f - Mathf.Max(dx, ends), 0.08f);
            }, 0.60f, 0.92f);

            // 6. Sculpted athletic Thigh (quadriceps bulge forward, rounded hip top, tapered knee bottom; pivot at top hip!)
            thigh = Make(96, 192, (u, v) =>
            {
                float halfW = Mathf.Lerp(0.24f, 0.40f, Mathf.Pow(v, 0.65f)) + Mathf.Sin(v * Mathf.PI) * 0.04f;
                float centerX = 0.50f + Mathf.Sin(v * Mathf.PI) * 0.045f;
                float dx = Mathf.Abs(u - centerX) / halfW;
                float capBot = v < 0.10f ? (0.10f - v) / 0.10f : 0f;
                float capTop = v > 0.88f ? (v - 0.88f) / 0.12f : 0f;
                return Smooth(1f - Mathf.Sqrt(dx * dx + capBot * capBot + capTop * capTop), 0.06f);
            }, 0.50f, 0.90f);

            // 7. Sculpted athletic Shin / Calf (gastrocnemius curve rearward, crisp narrow ankle; pivot at top knee!)
            shin = Make(96, 192, (u, v) =>
            {
                float calfBulge = Mathf.Exp(-Mathf.Pow((v - 0.68f) / 0.22f, 2f)) * 0.11f;
                float halfW = Mathf.Lerp(0.16f, 0.27f, v) + calfBulge;
                float centerX = 0.50f - calfBulge * 0.55f;
                float dx = Mathf.Abs(u - centerX) / halfW;
                float capBot = v < 0.08f ? (0.08f - v) / 0.08f : 0f;
                float capTop = v > 0.90f ? (v - 0.90f) / 0.10f : 0f;
                return Smooth(1f - Mathf.Sqrt(dx * dx + capBot * capBot + capTop * capTop), 0.06f);
            }, 0.50f, 0.92f);

            // 8. Detailed Parkour Boot / Sneaker silhouette (heel + arch + forward toe box; pivot at ankle top-back!)
            boot = Make(128, 80, (u, v) =>
            {
                // Sole flat along bottom (v = 0.08..0.28), ankle collar at left-top (u=0.28), tapered toe at right (u=0.92)
                float topLine = u < 0.42f ? 0.90f : Mathf.Lerp(0.76f, 0.36f, (u - 0.42f) / 0.52f);
                float insideX = (u > 0.10f && u < 0.94f) ? 1f : 0f;
                float distTop = (topLine - v) * 3.5f;
                float distBot = (v - 0.08f) * 5.0f;
                float distL = (u - 0.10f) * 5.0f;
                float distR = (0.94f - u) * 5.0f;
                float d = Mathf.Min(Mathf.Min(distTop, distBot), Mathf.Min(distL, distR));
                return Smooth(d * insideX, 0.14f);
            }, 0.28f, 0.80f);

            // 9. Tapered muscular Upper Arm (deltoid shoulder round -> sleek elbow; pivot at top shoulder!)
            upperArm = Make(80, 160, (u, v) =>
            {
                float halfW = Mathf.Lerp(0.22f, 0.36f, Mathf.Pow(v, 0.6f));
                float dx = Mathf.Abs(u - 0.50f) / halfW;
                float capBot = v < 0.10f ? (0.10f - v) / 0.10f : 0f;
                float capTop = v > 0.86f ? (v - 0.86f) / 0.14f : 0f;
                return Smooth(1f - Mathf.Sqrt(dx * dx + capBot * capBot + capTop * capTop), 0.06f);
            }, 0.50f, 0.88f);

            // 10. Tapered Forearm + clenched Parkour Hand/Fist (pivot at top elbow!)
            forearm = Make(80, 160, (u, v) =>
            {
                float fist = v < 0.22f ? 0.26f : Mathf.Lerp(0.18f, 0.29f, (v - 0.22f) / 0.78f);
                float dx = Mathf.Abs(u - 0.50f) / fist;
                float capBot = v < 0.08f ? (0.08f - v) / 0.08f : 0f;
                float capTop = v > 0.90f ? (v - 0.90f) / 0.10f : 0f;
                return Smooth(1f - Mathf.Sqrt(dx * dx + capBot * capBot + capTop * capTop), 0.06f);
            }, 0.50f, 0.92f);

            // 11. Cyber-Interceptor curved mantis blade forearm
            bladeArm = Make(80, 192, (u, v) =>
            {
                float halfW = v < 0.45f ? Mathf.Lerp(0.05f, 0.22f, v / 0.45f) : Mathf.Lerp(0.22f, 0.28f, (v - 0.45f) / 0.55f);
                float cx = v < 0.45f ? 0.50f + (0.45f - v) * 0.22f : 0.50f;
                float dx = Mathf.Abs(u - cx) / halfW;
                float capTop = v > 0.90f ? (v - 0.90f) / 0.10f : 0f;
                return Smooth(1f - Mathf.Max(dx, capTop), 0.06f);
            }, 0.50f, 0.92f);

            owned = new[] { box, oval, taper, glow, beam, hood, enforcerHelmet, torso, armorTorso, coatTail, thigh, shin, boot, upperArm, forearm, bladeArm };
            streak = new Material(unlit);
        }

        static float Smooth(float value, float edge) => Mathf.SmoothStep(0f, 1f, value / Mathf.Max(0.001f, edge));

        void OnDestroy()
        {
            if (owned != null)
                foreach (var s in owned)
                {
                    if (!s) continue;
                    Destroy(s.texture);
                    Destroy(s);
                }
            if (streak) Destroy(streak);
        }

        Sprite Make(int width, int height, System.Func<float, float, float> alpha, float pivotX = 0.5f, float pivotY = 0.5f)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha((x + 0.5f) / width, (y + 0.5f) / height) * 255f), 0, 255);
                px[y * width + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(pivotX, pivotY), Mathf.Max(width, height), 0, SpriteMeshType.FullRect);
        }

        public static Transform Node(Transform parent, string label, float x = 0, float y = 0)
        {
            var t = new GameObject(label).transform;
            t.SetParent(parent, false);
            t.localPosition = new Vector3(x, y, 0);
            return t;
        }

        public static SpriteRenderer Shape(Transform parent, Sprite sprite, float x, float y, float w, float h,
            Color color, int order, float angle = 0, Material mat = null)
        {
            var t = Node(parent, "Shape", x, y);
            t.localScale = new Vector3(w, h, 1);
            t.localRotation = Quaternion.Euler(0, 0, angle);
            var r = t.gameObject.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.color = color;
            r.sortingOrder = order;
            if (mat) r.sharedMaterial = mat;
            return r;
        }
    }
}
