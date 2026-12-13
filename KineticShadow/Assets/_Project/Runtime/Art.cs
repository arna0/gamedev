using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// High-resolution procedural silhouette & multi-tone techwear character parts for KINETIC SHADOW.
    /// Faithfully builds the exact Main Character design (Hooded Runner — Cybernetic Core & Parkour Kinetics):
    /// - Angular tactical hood with slanted glowing neon-purple visor slit & wrapped neck scarf
    /// - Fitted cropped matte-black techwear zip-hoodie with charcoal seams & 7 glowing neon-purple spine vertebrae
    /// - Muscular jacket sleeves + glowing neon-purple cyber-bracer forearms + tactical armored gloves
    /// - Baggy-athletic cargo jogger thighs + tapered calves with glowing neon-purple hydraulic shin struts
    /// - Chunky high-top tactical parkour boots
    /// Plus thick, solid athletic silhouettes for Enforcer/Shield/Interceptor enemies.
    /// </summary>
    public sealed class Art : MonoBehaviour
    {
        public static readonly Color Ink = Color.black;
        public static readonly Color NeonPurple = new(0.76f, 0.26f, 1.00f, 1f);
        public static readonly Color NeonLavender = new(0.88f, 0.64f, 1.00f, 1f);
        public static readonly Color Signal = new(1.00f, 0.16f, 0.34f, 1f);
        public static readonly Color SafeGreen = new(0.32f, 0.96f, 0.64f, 1f);
        public static readonly Color Steel = new(0.18f, 0.16f, 0.22f, 1f);

        static readonly Color BodyBlack = new(0.032f, 0.030f, 0.045f, 1f);
        static readonly Color SeamGray = new(0.24f, 0.23f, 0.29f, 1f);
        static readonly Color GloveGray = new(0.20f, 0.19f, 0.25f, 1f);
        static readonly Color CyberPurple = new(0.78f, 0.24f, 1.00f, 1f);
        static readonly Color CyberCore = new(0.95f, 0.72f, 1.00f, 1f);

        public Sprite box, oval, taper, glow, beam;

        // Main Character exact concept-art articulated parts (rendered with Color.white so seams & purple glow shine!)
        public Sprite mcHead, mcTorso, mcUpperArm, mcForearm, mcThigh, mcShin, mcBoot;

        // Enemy athletic silhouette parts (tinted pure #000000 Ink)
        public Sprite hood, enforcerHelmet, torso, armorTorso, thigh, shin, boot, upperArm, forearm, bladeArm;

        public Material streak;
        Sprite[] owned;

        public void Init(Material unlit)
        {
            box = MakeAlpha(16, 16, (u, v) => 1f);
            oval = MakeAlpha(64, 64, (u, v) => Smooth(1f - new Vector2(u * 2f - 1f, v * 2f - 1f).magnitude, 0.08f));
            taper = MakeAlpha(32, 96, (u, v) =>
            {
                float halfW = Mathf.Lerp(0.28f, 0.48f, v);
                float dx = Mathf.Abs(u - 0.5f) / halfW;
                float dy = Mathf.Max(0f, 0.14f - v) * 7f + Mathf.Max(0f, v - 0.86f) * 7f;
                return Smooth(1f - Mathf.Max(dx, dy), 0.10f);
            });
            glow = MakeAlpha(128, 128, (u, v) => Mathf.Pow(Mathf.Clamp01(1f - new Vector2(u * 2f - 1f, v * 2f - 1f).magnitude), 2.2f));
            beam = MakeAlpha(64, 128, (u, v) =>
            {
                float span = Mathf.Lerp(0.14f, 0.50f, v);
                return Mathf.Clamp01(1f - Mathf.Abs(u - 0.5f) / span) * (1f - v) * 0.9f;
            });

            // =========================================================================
            // MAIN CHARACTER: EXACT CONCEPT ART PARTS (256px resolution, crisp seams & purple glow!)
            // =========================================================================

            // 1. MC Hooded Head + Wrapped Neck Scarf + Slanted Glowing Purple Visor Slit
            mcHead = MakeColor(192, 192, (u, v) =>
            {
                // Crisp sleek angular hood profile matching Panel 01 & Panel 02 (slightly taller/sharper crown!)
                float px = (u - 0.50f) * 2.0f;
                float py = (v - 0.46f) * 2.0f;

                // Angular deep cyberpunk hood (flat sloped crown, sharp front brow overhang, clean rear drape)
                float dTop = (0.82f - 0.14f * px) - py;
                float dBack = px - (-0.58f + 0.14f * Mathf.Max(0f, py + 0.15f));
                float dFrontTop = (0.56f - 0.20f * Mathf.Max(0f, py - 0.20f)) - px;
                float dFrontFace = (0.46f - 0.26f * Mathf.Max(0f, -py)) - px;
                float dFront = py > 0.20f ? dFrontTop : dFrontFace;
                float dBot = py - (-0.42f);
                float hoodD = Mathf.Min(Mathf.Min(dTop, dBot), Mathf.Min(dBack, dFront));

                // Inner mask contour & thick wrapped multi-fold neck scarf collar
                float face = 0.50f - new Vector2((px - 0.08f) / 0.84f, (py - 0.04f) / 0.94f).magnitude;
                float scarf = 1f - new Vector2((px + 0.02f) / 0.56f, (py + 0.54f) / 0.30f).magnitude;

                float shape = Mathf.Max(Mathf.Max(hoodD * 2.4f, face * 2.2f), scarf);
                float a = Smooth(shape, 0.06f);
                if (a <= 0.001f) return Color.clear;

                Color col = BodyBlack;

                // Narrow light-catching edge keeps the hood legible against ironwork.
                float rim=Mathf.Min(dTop,dBack);
                if (py>-.3f && rim>=0 && rim<.087f)
                    col=Color.Lerp(SeamGray,NeonLavender,.42f*(1-rim/.087f));

                // Crisp charcoal hood rim & wrapped scarf folds
                float hoodEdge = Mathf.Abs((px - (0.18f + 0.22f * py))) < 0.032f && py > -0.25f && py < 0.58f ? 1f : 0f;
                float scarfFold1 = Mathf.Abs(py + 0.44f + px * 0.18f) < 0.030f && Mathf.Abs(px) < 0.52f ? 1f : 0f;
                float scarfFold2 = Mathf.Abs(py + 0.58f + px * 0.14f) < 0.026f && Mathf.Abs(px) < 0.48f ? 1f : 0f;
                if (hoodEdge > 0f || scarfFold1 > 0f || scarfFold2 > 0f)
                    col = Color.Lerp(col, SeamGray, 0.85f);

                // SHARP HIGH-CONTRAST SLANTED NEON-PURPLE VISOR SLIT (reads clearly even at full camera distance!)
                float slitY = 0.18f - (px - 0.28f) * 0.38f;
                float slitDist = Mathf.Abs(py - slitY);
                if (px > 0.14f && px < 0.48f && slitDist < 0.078f)
                {
                    float core = Smooth(0.052f - slitDist, 0.026f);
                    col = Color.Lerp(col, Color.Lerp(CyberPurple, CyberCore, core * 0.78f), Smooth(0.078f - slitDist, 0.024f));
                }

                col.a = a;
                return col;
            }, 0.48f, 0.20f);

            // 2. MC Fitted Techwear Zip-Hoodie Torso + 7 Segmented Glowing Purple Sandevistan Spine Vertebrae!
            mcTorso = MakeColor(192, 224, (u, v) =>
            {
                // Broad athletic chest/shoulders tapering cleanly to waist hem (pivot at pelvis bottom 0.50, 0.08)
                float halfW = v < 0.18f ? Mathf.Lerp(0.32f, 0.34f, v / 0.18f)
                    : v < 0.80f ? Mathf.Lerp(0.34f, 0.44f, Mathf.SmoothStep(0f, 1f, (v - 0.18f) / 0.62f))
                    : Mathf.Lerp(0.44f, 0.24f, (v - 0.80f) / 0.20f);
                float cx = 0.50f + Mathf.Sin(v * Mathf.PI) * 0.04f;
                float dx = Mathf.Abs(u - cx) / halfW;
                float capBot = v < 0.08f ? (0.08f - v) / 0.08f : 0f;
                float capTop = v > 0.90f ? (v - 0.90f) / 0.10f : 0f;
                float a = Smooth(1f - Mathf.Sqrt(dx * dx + capBot * capBot + capTop * capTop), 0.06f);
                if (a <= 0.001f) return Color.clear;

                Color col = BodyBlack;

                // Crisp charcoal techwear hoodie seams (waistband, chest diagonal panel, pocket line)
                bool hemSeam = Mathf.Abs(v - 0.14f) < 0.014f;
                bool chestSeam = Mathf.Abs((v - 0.58f) + (u - 0.52f) * 0.65f) < 0.013f && u > 0.42f;
                bool pocketSeam = Mathf.Abs((u - 0.60f) - (v - 0.26f) * 0.45f) < 0.013f && v > 0.16f && v < 0.36f;
                bool zipSeam = Mathf.Abs(u - (cx + halfW * 0.68f)) < 0.012f && v > 0.14f && v < 0.84f;
                if (hemSeam || chestSeam || pocketSeam || zipSeam)
                    col = Color.Lerp(col, SeamGray, 0.78f);

                // ICONIC 7 SEGMENTED GLOWING NEON-PURPLE SANDEVISTAN VERTEBRAE ALONG REAR SPINE EDGE (-X)!
                float spineX = cx - halfW * 0.76f;
                if (v > 0.16f && v < 0.80f && Mathf.Abs(u - spineX) < 0.13f)
                {
                    float segF = (v - 0.16f) / (0.64f / 7f);
                    float localSeg = Mathf.Repeat(segF, 1f) - 0.5f;
                    float vertDist = new Vector2((u - spineX) / 0.105f, localSeg / 0.37f).magnitude;
                    if (vertDist < 1.15f)
                    {
                        float glowVal = Smooth(1.15f - vertDist, 0.32f);
                        float coreVal = Smooth(0.68f - vertDist, 0.24f);
                        col = Color.Lerp(col, Color.Lerp(CyberPurple, CyberCore, coreVal * 0.78f), glowVal);
                    }
                }

                col.a = a;
                return col;
            }, 0.50f, 0.08f);

            // 3. MC Muscular Techwear Upper Arm Sleeve (with shoulder seam & bicep strap)
            mcUpperArm = MakeColor(144, 192, (u, v) =>
            {
                float halfW = Mathf.Lerp(0.32f, 0.44f, Mathf.Pow(v, 0.55f));
                float dx = Mathf.Abs(u - 0.50f) / halfW;
                float capBot = v < 0.10f ? (0.10f - v) / 0.10f : 0f;
                float capTop = v > 0.86f ? (v - 0.86f) / 0.14f : 0f;
                float a = Smooth(1f - Mathf.Sqrt(dx * dx + capBot * capBot + capTop * capTop), 0.06f);
                if (a <= 0.001f) return Color.clear;

                Color col = BodyBlack;
                // Subtle tactical sleeve strap & elbow seam
                if (Mathf.Abs(v - 0.62f) < 0.022f || Mathf.Abs(v - 0.24f) < 0.016f)
                    col = Color.Lerp(col, SeamGray, 0.72f);
                col.a = a;
                return col;
            }, 0.50f, 0.88f);

            // 4. MC Cyber-Bracer Forearm + Glowing Purple Gauntlet Strip + Armored Tactical Glove!
            mcForearm = MakeColor(144, 208, (u, v) =>
            {
                float halfW = v < 0.26f ? Mathf.Lerp(0.34f, 0.38f, v / 0.26f) // Clenched gloved fist!
                    : Mathf.Lerp(0.28f, 0.39f, (v - 0.26f) / 0.74f);
                float dx = Mathf.Abs(u - 0.50f) / halfW;
                float capBot = v < 0.08f ? (0.08f - v) / 0.08f : 0f;
                float capTop = v > 0.90f ? (v - 0.90f) / 0.10f : 0f;
                float a = Smooth(1f - Mathf.Sqrt(dx * dx + capBot * capBot + capTop * capTop), 0.06f);
                if (a <= 0.001f) return Color.clear;

                Color col = BodyBlack;
                // Armored gray glove knuckle plate & wrist cuff
                if (v < 0.24f && u > 0.36f && u < 0.76f)
                    col = Color.Lerp(col, GloveGray, 0.65f);
                if (Mathf.Abs(v - 0.29f) < 0.018f)
                    col = Color.Lerp(col, SeamGray, 0.80f);

                // ICONIC GLOWING NEON-PURPLE CYBER-BRACER STRIP ALONG OUTER FOREARM!
                if (v > 0.34f && v < 0.82f)
                {
                    float bracerW = Mathf.Lerp(0.065f, 0.095f, Mathf.Sin((v - 0.34f) / 0.48f * Mathf.PI));
                    float bd = Mathf.Abs(u - 0.42f) / bracerW;
                    if (bd < 1.35f)
                    {
                        float g = Smooth(1.35f - bd, 0.45f);
                        float c = Smooth(0.75f - bd, 0.30f);
                        col = Color.Lerp(col, Color.Lerp(CyberPurple, CyberCore, c * 0.65f), g);
                    }
                }

                col.a = a;
                return col;
            }, 0.50f, 0.91f);

            // 5. MC Baggy-Athletic Tactical Cargo-Jogger Thigh (broad silhouette + cargo pocket seam!)
            mcThigh = MakeColor(160, 224, (u, v) =>
            {
                // Full athletic cargo pant profile (wide at quad & hip, structured knee taper)
                float cargoBulge = Mathf.Exp(-Mathf.Pow((v - 0.52f) / 0.28f, 2f)) * 0.06f;
                float halfW = Mathf.Lerp(0.32f, 0.45f, Mathf.Pow(v, 0.50f)) + cargoBulge;
                float cx = 0.50f + Mathf.Sin(v * Mathf.PI) * 0.03f;
                float dx = Mathf.Abs(u - cx) / halfW;
                float capBot = v < 0.09f ? (0.09f - v) / 0.09f : 0f;
                float capTop = v > 0.89f ? (v - 0.89f) / 0.11f : 0f;
                float a = Smooth(1f - Mathf.Sqrt(dx * dx + capBot * capBot + capTop * capTop), 0.06f);
                if (a <= 0.001f) return Color.clear;

                Color col = BodyBlack;
                // Subtle charcoal tactical cargo side-pocket outline matching Panel 01 & 02!
                bool pocketBox = v > 0.34f && v < 0.62f && u > 0.24f && u < 0.64f &&
                    (Mathf.Abs(v - 0.62f) < 0.015f || Mathf.Abs(v - 0.34f) < 0.013f || Mathf.Abs(u - 0.24f) < 0.016f || Mathf.Abs(u - 0.64f) < 0.016f);
                if (pocketBox) col = Color.Lerp(col, SeamGray, 0.68f);

                col.a = a;
                return col;
            }, 0.50f, 0.90f);

            // 6. MC Tapered Jogger Calf + Glowing Neon-Purple Hydraulic Shin Strut!
            mcShin = MakeColor(144, 224, (u, v) =>
            {
                // Jogger fabric puff at upper calf tapering sharply into sleek shin cuff at bottom!
                float calf = Mathf.Exp(-Mathf.Pow((v - 0.68f) / 0.24f, 2f)) * 0.11f;
                float halfW = Mathf.Lerp(0.24f, 0.34f, v) + calf;
                float cx = 0.50f - calf * 0.40f;
                float dx = Mathf.Abs(u - cx) / halfW;
                float capBot = v < 0.08f ? (0.08f - v) / 0.08f : 0f;
                float capTop = v > 0.90f ? (v - 0.90f) / 0.10f : 0f;
                float a = Smooth(1f - Mathf.Sqrt(dx * dx + capBot * capBot + capTop * capTop), 0.06f);
                if (a <= 0.001f) return Color.clear;

                Color col = BodyBlack;
                // Jogger ankle cuff seam
                if (Mathf.Abs(v - 0.44f) < 0.016f)
                    col = Color.Lerp(col, SeamGray, 0.72f);

                // ICONIC GLOWING NEON-PURPLE SHIN HYDRAULIC STRUT above the high-top boot!
                if (v > 0.10f && v < 0.46f)
                {
                    float strutX = 0.52f + (v - 0.10f) * 0.12f;
                    float sd = Mathf.Abs(u - strutX) / 0.072f;
                    if (sd < 1.35f)
                    {
                        float g = Smooth(1.35f - sd, 0.45f);
                        float c = Smooth(0.70f - sd, 0.30f);
                        col = Color.Lerp(col, Color.Lerp(CyberPurple, CyberCore, c * 0.65f), g);
                    }
                }

                col.a = a;
                return col;
            }, 0.50f, 0.91f);

            // 7. MC Chunky High-Top Tactical Parkour Boot!
            mcBoot = MakeColor(176, 120, (u, v) =>
            {
                // Chunky high-top collar at left (u=0.14..0.52), sloped laces, bold rounded toe box to u=0.94, flat sole!
                float topLine = u < 0.46f ? 0.92f : Mathf.Lerp(0.84f, 0.44f, Mathf.SmoothStep(0f, 1f, (u - 0.46f) / 0.48f));
                float insideX = (u > 0.08f && u < 0.95f) ? 1f : 0f;
                float dTop = (topLine - v) * 3.8f;
                float dBot = (v - 0.08f) * 5.0f;
                float dL = (u - 0.08f) * 5.0f;
                float dR = (0.95f - u) * 5.0f;
                float a = Smooth(Mathf.Min(Mathf.Min(dTop, dBot), Mathf.Min(dL, dR)) * insideX, 0.14f);
                if (a <= 0.001f) return Color.clear;

                Color col = BodyBlack;
                // Subtle sole tread seam
                if (Mathf.Abs(v - 0.24f) < 0.025f)
                    col = Color.Lerp(col, SeamGray, 0.55f);
                col.a = a;
                return col;
            }, 0.30f, 0.82f);

            // =========================================================================
            // ENEMY ATHLETIC SILHOUETTE PARTS (thick, solid, heroic proportions!)
            // =========================================================================
            hood = MakeAlpha(128, 128, (u, v) =>
            {
                Vector2 p = new Vector2((u - 0.52f) * 2.0f, (v - 0.48f) * 2.0f);
                float skull = 1f - new Vector2(p.x / 0.72f, (p.y - 0.08f) / 0.74f).magnitude;
                float back = 1f - new Vector2((p.x + 0.38f) / 0.62f, (p.y - 0.14f) / 0.54f).magnitude;
                float collar = 1f - Mathf.Max(Mathf.Abs(p.x) / 0.58f, Mathf.Abs(p.y + 0.60f) / 0.38f);
                return Smooth(Mathf.Max(Mathf.Max(skull, back), collar), 0.06f);
            }, 0.50f, 0.18f);

            enforcerHelmet = MakeAlpha(128, 128, (u, v) =>
            {
                Vector2 p = new Vector2((u - 0.50f) * 2.0f, (v - 0.50f) * 2.0f);
                float dome = 1f - new Vector2(p.x / 0.74f, (p.y - 0.10f) / 0.76f).magnitude;
                float jaw = 1f - new Vector2((p.x - 0.12f) / 0.64f, (p.y + 0.28f) / 0.44f).magnitude;
                float neck = 1f - Mathf.Max(Mathf.Abs(p.x) / 0.50f, Mathf.Abs(p.y + 0.66f) / 0.34f);
                return Smooth(Mathf.Max(dome, Mathf.Max(jaw, neck)), 0.06f);
            }, 0.50f, 0.16f);

            torso = MakeAlpha(128, 192, (u, v) =>
            {
                float halfW = v < 0.25f ? 0.34f : Mathf.Lerp(0.34f, 0.46f, (v - 0.25f) / 0.55f);
                if (v > 0.82f) halfW = Mathf.Lerp(0.46f, 0.26f, (v - 0.82f) / 0.18f);
                float dx = Mathf.Abs(u - 0.50f) / halfW;
                float cap = (v < 0.10f ? (0.10f - v) / 0.10f : 0f) + (v > 0.90f ? (v - 0.90f) / 0.10f : 0f);
                return Smooth(1f - Mathf.Sqrt(dx * dx + cap * cap), 0.06f);
            }, 0.50f, 0.08f);

            armorTorso = MakeAlpha(144, 192, (u, v) =>
            {
                float halfW = v < 0.28f ? 0.36f : Mathf.Lerp(0.36f, 0.48f, (v - 0.28f) / 0.56f);
                if (v > 0.84f) halfW = Mathf.Lerp(0.48f, 0.28f, (v - 0.84f) / 0.16f);
                float dx = Mathf.Abs(u - 0.50f) / halfW;
                float cap = (v < 0.10f ? (0.10f - v) / 0.10f : 0f) + (v > 0.91f ? (v - 0.91f) / 0.09f : 0f);
                return Smooth(1f - Mathf.Sqrt(dx * dx + cap * cap), 0.06f);
            }, 0.50f, 0.08f);

            thigh = MakeAlpha(128, 192, (u, v) =>
            {
                float halfW = Mathf.Lerp(0.32f, 0.45f, Mathf.Pow(v, 0.55f));
                float dx = Mathf.Abs(u - 0.50f) / halfW;
                float cap = (v < 0.10f ? (0.10f - v) / 0.10f : 0f) + (v > 0.89f ? (v - 0.89f) / 0.11f : 0f);
                return Smooth(1f - Mathf.Sqrt(dx * dx + cap * cap), 0.06f);
            }, 0.50f, 0.90f);

            shin = MakeAlpha(128, 192, (u, v) =>
            {
                float calf = Mathf.Exp(-Mathf.Pow((v - 0.68f) / 0.24f, 2f)) * 0.10f;
                float halfW = Mathf.Lerp(0.24f, 0.34f, v) + calf;
                float dx = Mathf.Abs(u - (0.50f - calf * 0.4f)) / halfW;
                float cap = (v < 0.08f ? (0.08f - v) / 0.08f : 0f) + (v > 0.90f ? (v - 0.90f) / 0.10f : 0f);
                return Smooth(1f - Mathf.Sqrt(dx * dx + cap * cap), 0.06f);
            }, 0.50f, 0.91f);

            boot = MakeAlpha(160, 110, (u, v) =>
            {
                float topLine = u < 0.45f ? 0.92f : Mathf.Lerp(0.84f, 0.42f, (u - 0.45f) / 0.50f);
                float insideX = (u > 0.08f && u < 0.95f) ? 1f : 0f;
                return Smooth(Mathf.Min(Mathf.Min((topLine - v) * 4f, (v - 0.08f) * 5f), Mathf.Min((u - 0.08f) * 5f, (0.95f - u) * 5f)) * insideX, 0.14f);
            }, 0.30f, 0.82f);

            upperArm = MakeAlpha(128, 176, (u, v) =>
            {
                float halfW = Mathf.Lerp(0.30f, 0.42f, Mathf.Pow(v, 0.55f));
                float dx = Mathf.Abs(u - 0.50f) / halfW;
                float cap = (v < 0.10f ? (0.10f - v) / 0.10f : 0f) + (v > 0.88f ? (v - 0.88f) / 0.12f : 0f);
                return Smooth(1f - Mathf.Sqrt(dx * dx + cap * cap), 0.06f);
            }, 0.50f, 0.88f);

            forearm = MakeAlpha(128, 176, (u, v) =>
            {
                float halfW = v < 0.24f ? 0.34f : Mathf.Lerp(0.26f, 0.36f, (v - 0.24f) / 0.76f);
                float dx = Mathf.Abs(u - 0.50f) / halfW;
                float cap = (v < 0.08f ? (0.08f - v) / 0.08f : 0f) + (v > 0.90f ? (v - 0.90f) / 0.10f : 0f);
                return Smooth(1f - Mathf.Sqrt(dx * dx + cap * cap), 0.06f);
            }, 0.50f, 0.91f);

            bladeArm = MakeAlpha(112, 208, (u, v) =>
            {
                float halfW = v < 0.45f ? Mathf.Lerp(0.06f, 0.28f, v / 0.45f) : Mathf.Lerp(0.28f, 0.36f, (v - 0.45f) / 0.55f);
                float cx = v < 0.45f ? 0.50f + (0.45f - v) * 0.20f : 0.50f;
                float dx = Mathf.Abs(u - cx) / halfW;
                float cap = v > 0.90f ? (v - 0.90f) / 0.10f : 0f;
                return Smooth(1f - Mathf.Max(dx, cap), 0.06f);
            }, 0.50f, 0.92f);

            owned = new[]
            {
                box, oval, taper, glow, beam,
                mcHead, mcTorso, mcUpperArm, mcForearm, mcThigh, mcShin, mcBoot,
                hood, enforcerHelmet, torso, armorTorso, thigh, shin, boot, upperArm, forearm, bladeArm
            };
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

        Sprite MakeAlpha(int width, int height, System.Func<float, float, float> alpha, float pivotX = 0.5f, float pivotY = 0.5f)
            => MakeColor(width, height, (u, v) => new Color(1f, 1f, 1f, alpha(u, v)), pivotX, pivotY);

        Sprite MakeColor(int width, int height, System.Func<float, float, Color> pixel, float pivotX = 0.5f, float pivotY = 0.5f)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                Color c = pixel((x + 0.5f) / width, (y + 0.5f) / height);
                px[y * width + x] = (Color32)c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            // IMPORTANT: use 'height' as PPU so vertical bone lengths scale 1:1 and aspect widths stay TRUE athletic!
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(pivotX, pivotY), height, 0, SpriteMeshType.FullRect);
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
