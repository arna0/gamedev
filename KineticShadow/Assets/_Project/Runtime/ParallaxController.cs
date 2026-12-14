using TMPro;
using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Three districts share an extraction route with different gravity and gap widths.
    /// </summary>
    public sealed partial class ParallaxController : MonoBehaviour
    {
        public float SectorGravityMs2 { get; private set; } = 9.81f;

        EscapeGame game;
        Art art;
        Transform far, near, sky, train, search, mist, playfieldMist, front;
        ParticleSystem rain;
        SpriteRenderer sun, horizonGlow, corridorGlow;
        float worldTime;
        PhysicsMaterial2D roof, grip, slick;

        void OnDestroy()
        {
            if(facade) { Destroy(facade.texture); Destroy(facade); }
            if (roof) Destroy(roof);
            if (grip) Destroy(grip);
            if (slick) Destroy(slick);
        }

        public void Init(EscapeGame owner)
        {
            roof = new PhysicsMaterial2D("Concrete") { friction = 0.65f };
            grip = new PhysicsMaterial2D("Grip") { friction = 1.4f };
            slick = new PhysicsMaterial2D("Wet steel") { friction = 0.03f };
            game = owner;
            art = game.fx.art;
            sky = Art.Node(transform, "Sky");
            far = Art.Node(transform, "Distant skyline");
            near = Art.Node(transform, "Rail district");
            mist = Art.Node(transform, "Low cloud");
            playfieldMist = Art.Node(transform, "PlayfieldBacklight");
            front = Art.Node(transform, "Passing cables");

            var random = new System.Random(715);
            float Rand(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

            horizonGlow = Art.Shape(sky, art.glow, 1.5f, 0.4f, 46f, 22f, new Color(0.56f, 0.54f, 0.62f, 0.68f), -95);
            sun = Art.Shape(sky, art.oval, 2.8f, 2.5f, 2.6f, 2.6f, new Color(0.86f, 0.84f, 0.90f, 0.34f), -92);
            Art.Shape(sky, art.glow, 2.8f, 2.5f, 12.0f, 12.0f, new Color(0.68f, 0.64f, 0.74f, 0.30f), -93);

            int block=0;
            for (int tier = 0; tier < 2; tier++)
            {
                var group = tier == 0 ? far : near;
                for (float x = -16; x < (tier == 0 ? 38 : 68);)
                {
                    float w = Rand(0.95f, 3.6f);
                    float h = Rand(-1.6f, 5.8f);
                    if (Mathf.Abs(x) < 3.6f) h -= tier == 0 ? 2.2f : 4.2f;
                    if (tier == 1 && x > 0 && x < 6) h -= 1.6f;

                    int z = tier == 0 ? -80 : -53;
                    Color ink = tier == 0
                        ? new Color(Rand(0.24f, 0.30f), Rand(0.25f, 0.30f), Rand(0.30f, 0.36f), 1f)
                        : new Color(Rand(0.11f, 0.15f), Rand(0.11f, 0.15f), Rand(0.15f, 0.19f), 1f);

                    Rect(group, x, h - 6, w, 12, ink, z);
                    Rect(group, x - w * 0.22f, h + 0.2f, w * 0.44f, 0.42f, ink, z);
                    Rect(group, x - w * 0.38f, h + 0.65f, 0.032f, 1.3f, ink, z);
                    Rect(group, x + w * 0.32f, h - 6, w * 0.23f, 11.96f, Color.Lerp(ink, Color.black, 0.28f), z + 1);

                    if(tier==0 && x>3*block && block<8)
                    {
                        for(int j=0;j<3;j++)
                            cityLights[block*3+j]=Art.Shape(group,art.box,x,h-.21f-j*.26f,w*.58f,.075f,Art.Steel,z+2);
                        block++;
                    }
                    if (tier == 1)
                    {
                        for (int j = 0; j < 7; j++)
                        {
                            float line = h - 0.28f - j * 0.42f;
                            Rect(group, x, line, w * 0.92f, 0.04f, new Color(0.06f, 0.06f, 0.09f, 0.85f), z + 2);
                            if (random.Next(5) == 0)
                            {
                                Color winCol = random.Next(3) != 0
                                    ? new Color(0.76f, 0.36f, 1.0f, 0.50f)
                                    : new Color(0.95f, 0.24f, 0.42f, 0.44f);
                                Rect(group, x - w * Rand(-0.22f, 0.22f), line, w * 0.24f, 0.036f, winCol, z + 3);
                            }
                        }
                        if (random.Next(3) == 0)
                        {
                            Color neon = random.Next(3) != 0
                                ? new Color(0.76f, 0.28f, 1f, 0.62f)
                                : new Color(1f, 0.20f, 0.38f, 0.52f);
                            float barH = Rand(1.0f, 2.4f);
                            float edgeX = x + (random.Next(2) == 0 ? -w * 0.44f : w * 0.44f);
                            Rect(group, edgeX, h - barH * 0.6f, 0.048f, barH, neon, z + 3);
                        }
                        Rect(group, x - w * 0.38f, h + 1.32f, 0.065f, 0.065f, Art.Signal, z + 3);
                    }
                    x += w + Rand(0.25f, 1.55f);
                }
            }

            for (int i = 0; i < 11; i++)
            {
                float x = -10 + i * 7.2f;
                var crane = Art.Node(near, "Crane", x, 2.1f + Rand(-1, 2));
                Color c = new Color(0.09f, 0.095f, 0.125f, 1f);
                Rect(crane, 0, -3, 0.16f, 6, c, -45);
                Rect(crane, 1, 0, 4.7f, 0.085f, c, -45);
                Rect(crane, 0, 0.27f, 0.056f, 0.7f, c, -45);
                Rect(crane, 1.42f, 0.31f, 2.92f, 0.026f, c, -45, -12);
                Rect(crane, 2.94f, -0.6f, 0.021f, 1.25f, c, -45);
                Rect(crane, 2.94f, -1.23f, 0.13f, 0.18f, c, -45);
                Rect(crane, -0.94f, -0.1f, 0.5f, 0.22f, c, -45);
                Rect(crane, 0, 0.62f, 0.058f, 0.058f, Art.NeonPurple, -44);
            }

            for (int i = 0; i < 14; i++)
            {
                Color fogCol = i % 2 == 0
                    ? new Color(0.62f, 0.60f, 0.68f, 0.26f)
                    : new Color(0.46f, 0.44f, 0.54f, 0.28f);
                Art.Shape(mist, art.glow, -18 + i * 4.5f, Rand(-2.2f, 2.2f), Rand(16, 28), Rand(4.0f, 9.0f),
                    fogCol, i % 2 == 0 ? -65 : -39);
            }

            corridorGlow = Art.Shape(playfieldMist, art.glow, 0f, 1.2f, 36f, 10.5f,
                new Color(0.68f, 0.66f, 0.76f, 0.44f), -8);
            Art.Shape(playfieldMist, art.glow, -4f, 0.7f, 24f, 6.2f,
                new Color(0.80f, 0.78f, 0.86f, 0.24f), -7);

            Rect(near, 18, -1.16f, 86, 0.19f, new Color(0.08f, 0.085f, 0.11f, 1f), -35, 3);
            train = Art.Node(near, "Monorail");
            for (int i = 0; i < 4; i++)
            {
                Rect(train, i * 1.7f, 0, 1.65f, 0.32f, new Color(0.04f, 0.045f, 0.06f, 1f), -34);
                Rect(train, i * 1.7f, 0.036f, 1.48f, 0.062f, new Color(0.82f, 0.48f, 1f, 0.86f), -32);
            }

            search = Art.Node(sky, "Searchlight", 4, -4);
            Art.Shape(search, art.beam, 0, 6, 2.4f, 13.5f, new Color(0.84f, 0.78f, 0.96f, 0.13f), -38);

            for (int i = 0; i < 13; i++)
            {
                float x = i * 15 - 5;
                Rect(front, x, -3, 0.28f, 6, Color.black, 20, 5);
                Cable(front, x, -1.75f, 15, 2.4f, 20);
            }
            for (int i = 0; i < 3; i++) Cable(near, -6, 4.3f + i * 0.17f, 11, 1.12f + i * 0.16f, -24);

            BuildCityDetails();
            SetupRain();
        }

        void SetupRain()
        {
            rain = Art.Node(transform, "Rain").gameObject.AddComponent<ParticleSystem>();
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = rain.main;
            main.startSpeed = 0;
            main.startSize = 0.017f;
            main.startLifetime = 1.15f;
            main.maxParticles = 520;
            main.startColor = new Color(0.88f, 0.86f, 0.94f, 0.34f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var shape = rain.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(32, 14, 0.01f);
            var emission = rain.emission; emission.rateOverTime = 420;
            var velocity = rain.velocityOverLifetime; velocity.enabled = true; velocity.x = -4.6f; velocity.y = -15.5f; velocity.z = 0;
            var renderer = rain.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch; renderer.velocityScale = 0.02f; renderer.lengthScale = 2.2f;
            renderer.sharedMaterial = art.streak; renderer.sortingOrder = 15;
            rain.Play();
            rainVeil=Instantiate(rain,transform);
            rainVeil.name="Distant drizzle";
            var back=rainVeil.main;
            back.startColor=new Color(.71f,.67f,.86f,.22f);
            back.startSize=.011f;
            back.maxParticles=165;
            var drizzle=rainVeil.emission;
            drizzle.rateOverTime=135;
            rainVeil.GetComponent<ParticleSystemRenderer>().sortingOrder=-30;
            rainVeil.Play();
        }

        void Rect(Transform t, float x, float y, float w, float h, Color c, int z, float angle = 0)
            => Art.Shape(t, art.box, x, y, w, h, c, z, angle, z >= -53 && z <= -10 ? game.lit : game.unlit);

        void Cable(Transform t, float x, float y, float span, float sag, int order)
        {
            var line = game.fx.Line(t, 0.024f, Color.black);
            line.useWorldSpace = false;
            line.enabled = true;
            line.positionCount = 19;
            line.sortingOrder = order;
            for (int i = 0; i < 19; i++)
            {
                float u = i / 18f;
                line.SetPosition(i, new Vector3(x + span * u, y - 4 * u * (1 - u) * sag, 0));
            }
        }

        void WorldMeasureTag(Transform t, float x, float y, string caption, Color tint)
        {
            if (!game.font) return;
            var go = Art.Node(t, "MeasureTag", x, y).gameObject;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = game.font;
            tmp.fontSize = 2.15f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.color = tint;
            tmp.text = caption;
            tmp.sortingOrder = 18;
            tmp.raycastTarget = false;
        }

        void SurfaceStrip(Transform t, string kind, float x, float width, Color tint, string tag)
        {
            var r = Art.Shape(t, art.box, x, 0.02f, width, 0.07f, tint, 3);
            r.name = kind;
            r.gameObject.layer = Layers.Ground;
            // The matching portion of the roof carries the material. No raised edge to catch the capsule.
            WorldMeasureTag(t, x, -0.34f, tag, tint);
        }

        void JumpRamp(Transform t, float x, float y, float width, float angleDeg)
        {
            var r = Art.Shape(t, art.box, x, y, width, 0.24f, Color.black, 2, angleDeg);
            r.name = "LaunchRamp";
            r.gameObject.layer = Layers.Ground;
            r.gameObject.AddComponent<BoxCollider2D>().sharedMaterial = grip;
            Rect(r.transform, 0f, 0.11f, width, 0.04f, Art.NeonPurple, 3);
            Rect(t, x + width * 0.34f, y - 0.35f, 0.14f, 0.85f, Color.black, 1);
        }

        void Catwalk(Transform t, float x, float y, float width)
        {
            Block(t, "Catwalk", x, y, width, 0.20f);
            Rect(t, x, y + 0.10f, width, 0.036f, new Color(0.76f, 0.42f, 1f, 0.72f), 3);
            Rect(t, x, y + 0.56f, width, 0.035f, new Color(0.06f, 0.06f, 0.09f, 0.9f), -4);
            for (float j = -width * 0.45f; j <= width * 0.45f; j += 1.6f)
                Rect(t, x + j, y + 0.28f, 0.045f, 0.56f, new Color(0.06f, 0.06f, 0.09f, 0.9f), -4);
        }

        void Billboard(Transform t, float x, float baseY)
        {
            Rect(t, x - 1.3f, baseY + 1.4f, 0.12f, 2.8f, new Color(0.05f, 0.05f, 0.08f, 1f), -6);
            Rect(t, x + 1.3f, baseY + 1.4f, 0.12f, 2.8f, new Color(0.05f, 0.05f, 0.08f, 1f), -6);
            Rect(t, x, baseY + 3.0f, 3.4f, 1.55f, new Color(0.06f, 0.06f, 0.10f, 0.96f), -5);
            Rect(t, x, baseY + 3.74f, 3.4f, 0.05f, new Color(0.78f, 0.30f, 1f, 0.65f), -4);
            Rect(t, x, baseY + 2.26f, 3.4f, 0.04f, new Color(0.78f, 0.30f, 1f, 0.45f), -4);
        }

        public void BuildRoute(Transform t, int district)
        {
            SectorGravityMs2 = district switch { 1 => 7.85f, 2 => 12.26f, _ => 9.81f };
            Physics2D.gravity = new Vector2(0f, -SectorGravityMs2);

            game.view.backgroundColor = district switch
            {
                1 => new Color(0.16f, 0.15f, 0.22f, 1f),
                2 => new Color(0.20f, 0.13f, 0.17f, 1f),
                _ => new Color(0.18f, 0.18f, 0.22f, 1f)
            };
            if (sun) sun.color = district == 1 ? new Color(0.84f, 0.78f, 0.96f, 0.38f) : district == 2 ? new Color(0.96f, 0.66f, 0.70f, 0.36f) : new Color(0.88f, 0.86f, 0.90f, 0.36f);
            if (horizonGlow) horizonGlow.color = district == 1 ? new Color(0.52f, 0.46f, 0.68f, 0.66f) : district == 2 ? new Color(0.60f, 0.38f, 0.46f, 0.64f) : new Color(0.58f, 0.56f, 0.62f, 0.68f);
            if (corridorGlow) corridorGlow.color = district == 1 ? new Color(0.66f, 0.60f, 0.80f, 0.44f) : district == 2 ? new Color(0.72f, 0.54f, 0.60f, 0.42f) : new Color(0.72f, 0.70f, 0.76f, 0.46f);

            float shift = district * 1.25f;

            // === 5 MULTI-TIER ROOFTOP SEGMENTS + MEASURED CHASM RANGEFINDERS ===
            float[] gates = { 14.5f, 110.5f, 132.0f };
            float start = -17f;
            float[] roofEnds = { 23.5f + shift, 56f, 86f + shift, 117f + shift, 156f };
            for (int rIdx = 0; rIdx < roofEnds.Length; rIdx++)
            {
                float end = roofEnds[rIdx];
                float width = end - start;
                // Flush segments prevent the leading edge of a thin strip from launching a sliding body.
                float cursor = start;
                void Segment(float to, PhysicsMaterial2D material)
                {
                    if (to <= cursor) return;
                    var part = Block(t, "Roof", (cursor + to) * 0.5f, -2f, to - cursor, 4f);
                    part.sharedMaterial = material;
                    cursor = to;
                }
                foreach (float gate in gates)
                {
                    if (gate <= start || gate >= end) continue;
                    Segment(gate - 2.1f, roof);
                    Segment(gate + 2.1f, slick);
                }
                if (rIdx == 0 || rIdx == 2 || rIdx == 3)
                {
                    Segment(end - 5.8f, roof);
                    Segment(end - 2.6f, grip);
                }
                Segment(end, roof);
                RoofFace(t,start,end);
                Rect(t, (end + start) / 2f, -0.02f, width, 0.032f, new Color(0.64f, 0.60f, 0.74f, 0.68f), 2);
                Rect(t, (end + start) / 2f, -0.27f, width, 0.035f, new Color(0.10f, 0.10f, 0.14f, 1f), 2);
                for (float j = start + 0.5f; j < end; j += 1.7f)
                {
                    Rect(t, j, -0.12f, 0.05f, 0.05f, new Color(0.24f, 0.24f, 0.30f, 0.8f), 3);
                    Rect(t, j, -1.65f, 0.04f, 2.6f, new Color(0.05f, 0.05f, 0.07f, 1f), 2);
                }
                if (rIdx < roofEnds.Length - 1)
                {
                    float gap = rIdx switch
                    {
                        0 => 7f,
                        1 => game.LandingX - end,
                        _ => 4.2f + district * 0.35f
                    };
                    Cable(t, end - 0.3f, -0.45f, gap + 0.6f, 1.15f, 2);
                    if (rIdx == 1)
                    {
                        WorldMeasureTag(t, end - 3, -.58f, $"RUN UP   /   {game.GapAt(0):0.#} m", Art.NeonLavender);
                        for(int stripe=0;stripe<9;stripe++)
                            Rect(t,end-10+stripe,-.16f,.10f+.06f*stripe,.12f,Art.NeonLavender,3,-20);
                        WorldMeasureTag(t, end + gap + 1, -0.55f, "LAND", Art.SafeGreen);
                    }
                    else
                    {
                        SurfaceStrip(t, "GripStrip", end - 4.2f, 3.2f, new Color(0.95f, 0.65f, 0.22f, 0.78f), "GRIP  1.40");
                        if (rIdx > 1) JumpRamp(t, end - 1.35f, 0.32f, 2.4f, 16f);
                        float vx = KineticRunner.LevelJumpSpeed(gap, SectorGravityMs2 * KineticRunner.Gravity);
                        WorldMeasureTag(t, end + gap * 0.5f, -0.55f, $"GAP {gap:0.0} m  /  FULL JUMP ~{vx:0.0} m/s", Art.NeonLavender);
                    }
                    start = end + gap;
                }
            }

            // Overhead Tether Trusses
            for (int i = 0; i < 7; i++)
            {
                float x = i * 24 + 8;
                Block(t, "Tether truss", x, 5.85f, 24, 0.18f, Layers.Anchor);
                Rect(t, x, 6.22f, 24, 0.1f, Color.black, 2);
                Rect(t, x, 5.74f, 24, 0.032f, new Color(0.76f, 0.32f, 1f, 0.65f), 3);
                for (int j = -12; j < 12; j++)
                    Rect(t, x + j, 6.04f, 0.68f, 0.062f, Color.black, 2, j % 2 == 0 ? 35 : -35);
            }

            // Elevated Parkour Catwalks (optional upper grab/mantle & grapple routes — full ground headroom preserved!)
            Catwalk(t, 102.8f, 2.80f, 5.0f);
            Catwalk(t, 128.0f, 2.55f, 7.6f);
            WorldMeasureTag(t, 19.0f, 5.25f, "E   GRAPPLE", Art.NeonLavender);

            Billboard(t, 7.5f, 0f);
            Billboard(t, 33.0f, 0f);
            Billboard(t, 75.5f, 0f);
            Billboard(t, 118.0f, 0f);

            // AC Vent Speed-Vault Chains
            foreach (float x in new[] { 41.5f, 94.5f, 135.5f })
            {
                Block(t, "Vent", x + shift, 0.38f, 1.05f, 0.76f);
                Rect(t, x + shift, 0.75f, 1.19f, 0.095f, Color.black, 3);
                Rect(t, x + shift, 0.79f, 1.15f, 0.025f, new Color(0.78f, 0.44f, 1f, 0.68f), 4);
                for (int j = 0; j < 4; j++) Rect(t, x + shift, 0.2f + 0.11f * j, 0.66f, 0.03f, new Color(0.20f, 0.20f, 0.26f, 0.9f), 4);
            }

            // Security Slide-Under Gates + Cryo-Slick Low-Friction Slide Strips (mu = 0.03)!
            foreach (float x in gates)
            {
                Block(t, "Slide gate", x, 3.32f, 1.34f, 4.55f);
                Rect(t, x, 1.05f, 1.34f, 0.036f, new Color(0.78f, 0.28f, 1f, 0.78f), 3);
                for (int i = 0; i < 4; i++) Rect(t, x - 0.46f + i * 0.3f, 1.22f, 0.1f, 0.24f, Art.Signal, 3, -28);
                SurfaceStrip(t, "SlickStrip", x, 4.2f, new Color(0.68f, 0.84f, 1.0f, 0.72f), "SLICK μ=0.03");
            }

            // Standard (2.4 kJ) & Heavy Reinforced (5.0 kJ) Kinetic Glass Barriers!
            Block(t, "Glass", 36.5f + shift, 1.35f, 0.15f, 2.7f, Layers.Destructible, 2.4f);
            Block(t, "ReinforcedGlass", 91.5f, 1.35f, 0.20f, 2.7f, Layers.Destructible, 5.0f);
            Block(t, "ReinforcedGlass", 123.5f, 1.35f, 0.20f, 2.7f, Layers.Destructible, 5.0f);

            Block(t, "Service wall", 100.5f, 1.45f, 1.8f, 2.9f);
            for (int i = 0; i < 11; i++)
            {
                float x = 39.5f + i * 2.1f;
                Rect(t, x, 2.8f, 2.06f, 5.6f, new Color(0.16f, 0.15f, 0.21f, 0.44f), -16);
                Rect(t, x - 1, 2.8f, 0.13f, 5.6f, new Color(0.04f, 0.04f, 0.06f, 1f), -15);
                Rect(t, x, 4.7f, 2.12f, 0.08f, new Color(0.06f, 0.06f, 0.09f, 1f), -13);
                Rect(t, x, 5.15f, 1.45f, 0.042f, new Color(0.84f, 0.56f, 1f, 0.78f), -12);
                Rect(t, x, 0.85f, 1.55f, 0.13f, new Color(0.06f, 0.06f, 0.09f, 1f), -12);
                Rect(t, x - 0.6f, 0.38f, 0.085f, 0.82f, new Color(0.06f, 0.06f, 0.09f, 1f), -12);
            }

            Rect(t, EscapeGame.Finish, 2.2f, 0.16f, 4.4f, Art.NeonPurple, 2);
            Rect(t, EscapeGame.Finish + 1.2f, 4.4f, 2.5f, 0.16f, Art.NeonPurple, 2);
            Art.Shape(t, art.glow, EscapeGame.Finish + 0.5f, 2.6f, 4.4f, 6.8f, new Color(0.76f, 0.26f, 1f, 0.32f), 0);

            game.curvePlatforms.Clear();
            var origin = new Vector2(EscapeGame.LaunchX, -0.16f);
            game.launcher = KineticCurvePlatform.Spawn(game, t, "SPINE LINK", origin,
                origin + new Vector2(4f, 3f), new Vector2(2.6f, 0.32f), 1.6f, 0.42f, 0.9f);
            game.launcher.ConfigureLauncher(game.GapAt(0));
            game.fields[0] = game.launcher;
            game.curvePlatforms.Add(game.launcher);
            game.curvePlatforms.Add(KineticCurvePlatform.Spawn(
                game, t, "CURVE LIFT 02",
                new Vector2(98.3f, 0.15f), new Vector2(98.3f, 3.2f), new Vector2(2.4f, 0.34f),
                2.1f, 0.4f, 1.05f));
            game.curvePlatforms.Add(KineticCurvePlatform.Spawn(
                game, t, "CURVE SHUTTLE 03",
                new Vector2(117.0f + shift, 0.18f), new Vector2(121.2f + shift, 2.80f), new Vector2(2.6f, 0.34f),
                2.2f, 0.35f, 1.18f));

            MagneticAcceleratorRail.Spawn(game, t, 82.0f, 2.95f, 5.5f);
            MagneticAcceleratorRail.Spawn(game, t, 129.0f, 3.55f, 7.0f);

            KineticProp.Spawn(game, t, new Vector2(93.5f, 0.65f), new Vector2(0.72f, 1.05f), 1.5f, true);
            KineticPendulum.Spawn(game, t, 96.5f, 5.75f, 3.2f);
            BuildExtension(t);
            BuildLandmarks(t);
            PrepareAtmosphere(t);
        }

        void BuildExtension(Transform t)
        {
            // Use a single set of skyline layers and inexpensive silhouetted industrial landmarks.
            float cursor = 156;
            void Deck(float end)
            {
                if (end <= cursor) return;
                float x = (end + cursor) * .5f;
                Block(t, "Roof", x, -2, end-cursor, 4);
                RoofFace(t,cursor,end);
                Rect(t,x,-.03f,end-cursor,.055f,Art.NeonLavender,2);
                cursor = end;
            }
            void Chasm(float edge, float width)
            {
                Deck(edge);
                Cable(t,edge,-.55f,width,1.3f,1);
                cursor += width;
            }
            int field = 1, jump = 0;
            while (jump < Course.Edges.Length || field < Course.Pads.Length)
            {
                if (field < Course.Pads.Length && (jump == Course.Edges.Length || Course.Pads[field] < Course.Edges[jump]))
                {
                    float x = Course.Pads[field], distance = game.GapAt(field);
                    Chasm(x+1,distance-1);
                    var origin = new Vector2(x,-.16f);
                    bool furnace=x==Course.FurnaceX;
                    if(furnace)
                    {
                        WorldMeasureTag(t,x-3,-.62f,"FURNACE   /   HIGH GRAVITY",Art.Signal);
                        for(int stripe=0;stripe<13;stripe++)
                            Rect(t,x-5.8f+.5f*stripe,-.19f,.19f,.26f,Art.Signal,3,-20);
                    }
                    var pad = KineticCurvePlatform.Spawn(game,t,furnace ? "FURNACE" : "SPINE LINK "+field,origin,
                        origin+new Vector2(4,3),new Vector2(2.6f,.32f),1.6f,.5f,.82f);
                    game.fields[field] = pad;
                    game.curvePlatforms.Add(pad);
                    pad.ConfigureLauncher(distance);
                    field++;
                }
                else
                {
                    float x = Course.Edges[jump++];
                    Chasm(x, 5.4f);
                    WorldMeasureTag(t,x+2.7f,-.42f,"5.4 m   /   JUMP",Art.NeonLavender);
                    Rect(t,x-1f,.02f,2,.055f,Art.NeonPurple,3);
                }
            }
            Deck(Course.Finish + 16);
            foreach (var pad in game.fields)
            {
                Rect(t,pad.Target,.025f,2.5f,.06f,Art.SafeGreen,5);
                Art.Shape(t,art.glow,pad.Target,0,3,1.2f,Art.SafeGreen * .55f,3);
                WorldMeasureTag(t,pad.Target,-.92f,"BOOST +6",Art.SafeGreen);
                for(int j=-2;j<=2;j++) Rect(t,pad.ReserveTarget+j*.5f,.025f,.36f,.10f,Color.cyan,5);
                WorldMeasureTag(t,pad.ReserveTarget,-.92f,"DASH",Color.cyan);
            }

            foreach (float x in Course.Gates)
            {
                Block(t,"Slide gate",x,3.32f,1.34f,4.55f);
                Rect(t,x,1.05f,1.34f,.055f,Art.NeonPurple,3);
                for (int i=-2;i<=2;i++) Rect(t,x+i*.22f,1.25f,.09f,.26f,Art.Signal,3,-28);
                WorldMeasureTag(t,x,2.25f,"S",Art.NeonLavender);
            }
            foreach (float x in Course.Panes)
                Block(t,"ReinforcedGlass",x,1.55f,.18f,3.1f,Layers.Destructible,5);
            foreach (float x in Course.Rails)
                MagneticAcceleratorRail.Spawn(game,t,x,2.65f,x==446 ? 21f : x==174 ? 14f : 10f,
                    x==446 ? RailRole.Express : RailRole.Standard);
            WorldMeasureTag(t,174,3.28f,"SPACE   /   KICK",Art.NeonLavender);

            // Leave the entire Furnace crossing open for ballistic landings.
            // The lower gravity in Civic Heights extends the preceding jump.
            // Leave a second takeoff zone before the express platform.
            if (game.sector==1) Catwalk(t,449,2.35f,9);
            else Catwalk(t,446,2.35f,15);
            Catwalk(t,204f,2.45f,6.0f);
            Catwalk(t,342f,2.45f,6.2f);
            Catwalk(t,583,2.35f,7);
            foreach (float x in new[]{154f,192,250,334,393,460,540,635})
            {
                Block(t,"Vent",x,.36f,1,.72f);
                Rect(t,x,.73f,1.05f,.045f,Art.NeonPurple,4);
            }
            foreach (float x in new[]{198f, 265, 455, 523, 599})
                KineticPendulum.Spawn(game,t,x,6f,3.1f);
            for (int i=1; i<Course.Sectors.Length; i++)
            {
                float x = Course.Sectors[i];
                Billboard(t,x,0);
                WorldMeasureTag(t,x,3,Course.Titles[i],Art.NeonLavender);
                Rect(t,x-2,-1,.12f,9,Art.NeonPurple,-10);
            }
            for (int x=165; x<650; x+=22)
            {
                Block(t,"Tether truss",x,6.3f,22,.18f,Layers.Anchor);
                Rect(t,x,6.15f,22,.03f,Art.NeonPurple,-5);
                int area = Course.Area(x);
                if (area == 1)
                {
                    // Ironworks / Furnace: industrial slag stacks, overhead steel pipe & molten floor embers.
                    Rect(t,x,4.85f,22,.16f,Art.Ink,-17);
                    Rect(t,x,4.77f,22,.035f,new Color(1f,.42f,.14f,.72f),-16);
                    for (int j=0; j<4; j++)
                    {
                        float tx = x+j*3;
                        Rect(t,tx,1,1.6f,9,Art.Ink,-19);
                        Rect(t,tx,5.2f,1.7f,.1f,Art.Signal,-18);
                        Rect(t,tx,2,.06f,6,new Color(1f,.46f,.16f,.65f),-18);
                    }
                }
                else if (area == 2)
                {
                    // River Crossing: suspension piers, mist shimmer strips & cyan beacon arcs.
                    Art.Shape(t,art.oval,x,2,5,5,Art.Ink,-20);
                    Art.Shape(t,art.oval,x,2,3,3,new Color(.34f,.82f,.88f,.58f),-19);
                    Art.Shape(t,art.oval,x,2,2.7f,2.7f,Art.Ink,-18);
                    Rect(t,x,-1.55f,18,.12f,new Color(.34f,.82f,.88f,.24f),-17);
                    Cable(t,x,4,22,3,-16);
                }
                else
                {
                    Rect(t,x,area==3 ? 4 : 2,22,.45f,Art.Ink,-20);
                    Rect(t,x,0,.32f,8,Art.Ink,-20);
                    Rect(t,x,area==3 ? 4.25f : 2.25f,22,.05f,area==3 ? Art.NeonLavender : Art.Signal,-19);
                    if (area == 3)
                        Art.Shape(t,art.glow,x+8,4.25f,.9f,.9f,new Color(1f,.76f,.34f,.55f),-18);
                }
            }
        }

        BoxCollider2D Block(Transform t, string label, float x, float y, float w, float h, int layer = Layers.Ground, float thresholdKJ = 2.4f)
        {
            var r = Art.Shape(t, art.box, x, y, w, h, Color.black, 1);
            r.name = label;
            r.gameObject.layer = layer;
            var box = r.gameObject.AddComponent<BoxCollider2D>();
            box.sharedMaterial = roof;
            if (layer == Layers.Destructible)
            {
                var br = r.gameObject.AddComponent<Breakable>();
                br.game = game;
                br.shatterThresholdKJ = thresholdKJ;
                r.color = thresholdKJ >= 4.5f ? new Color(0.28f, 0.08f, 0.18f, 0.80f) : new Color(0.18f, 0.14f, 0.26f, 0.72f);
                Color coreStripe = thresholdKJ >= 4.5f ? new Color(1.0f, 0.28f, 0.44f, 0.88f) : new Color(0.82f, 0.44f, 1f, 0.82f);
                Rect(r.transform, 0, 0, 0.36f, 0.96f, coreStripe, 2);
            }
            return box;
        }

        void LateUpdate()
        {
            var c = game.view.transform.position;
            float ws = game && game.clock ? game.clock.WorldTimeScale : 1f;
            worldTime += Time.deltaTime * ws;
            AnimateLandmarks();
            UpdateAtmosphere(c.x);

            sky.position = new Vector3(c.x, c.y, 0);
            far.position = new Vector3(c.x - 21f * Mathf.Sin(c.x * .0043f), c.y * 0.82f, 0);
            near.position = new Vector3(c.x - 22f - 24f * Mathf.Sin(c.x * .012f - 1.16f), c.y * 0.62f, 0);
            mist.position = new Vector3(c.x - 19f * Mathf.Sin(c.x * .008f) + Mathf.Sin(worldTime * 0.18f), c.y * 0.65f, 0);
            playfieldMist.position = new Vector3(c.x, c.y * 0.45f, 0);
            front.position = new Vector3(c.x - Mathf.Repeat(c.x * 1.18f,120f) - 15f, -0.16f, 0);
            float railX = Mathf.Repeat(worldTime * 4f, 48f) - 12f;
            train.localPosition = new Vector3(railX, -1.75f + railX * 0.0524f, 0);
            train.localRotation = Quaternion.Euler(0, 0, 3);
            search.localRotation = Quaternion.Euler(0, 0, 28 + Mathf.Sin(worldTime * 0.47f) * 19f);

            rain.transform.position = new Vector3(c.x, c.y + 6f, 0);
            var main = rain.main;
            main.simulationSpeed = Mathf.Lerp(0.08f, 1f, ws);
            rainVeil.transform.position=new Vector3(c.x,c.y+5,0);
            var back=rainVeil.main;
            back.simulationSpeed=.68f*main.simulationSpeed;
            bool rainy=game.rain && !game.ReducedFX;
            bool nearRain=rainy && !game.Editing && !game.reflex.Live && !game.LessonPaused;
            if (rainy!=rainVeil.gameObject.activeSelf) rainVeil.gameObject.SetActive(rainy);
            rainy=nearRain;
            if (rainy != rain.gameObject.activeSelf) rain.gameObject.SetActive(rainy);
        }
    }
}
