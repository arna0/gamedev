using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Darker Neon-Purple Cyberpunk Limbo/Vector atmosphere with dedicated backlit playfield mist
    /// so pure #000000 foreground characters and obstacles pop with razor-sharp contrast at all times.
    /// Preserves 100% of original route coordinates, gaps, colliders, and destructibles.
    /// </summary>
    public sealed class ParallaxController : MonoBehaviour
    {
        EscapeGame game;
        Art art;
        Transform far, near, sky, train, search, mist, playfieldMist, front;
        ParticleSystem rain;
        SpriteRenderer sun, horizonGlow, corridorGlow;

        public void Init(EscapeGame owner)
        {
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

            // Luminous smoky violet-purple sky horizon glow + atmospheric cyber moon
            horizonGlow = Art.Shape(sky, art.glow, 1.5f, 0.2f, 42f, 20f, new Color(0.46f, 0.22f, 0.68f, 0.78f), -95);
            sun = Art.Shape(sky, art.oval, 2.8f, 2.4f, 2.7f, 2.7f, new Color(0.84f, 0.66f, 1.0f, 0.42f), -92);
            Art.Shape(sky, art.glow, 2.8f, 2.4f, 11.0f, 11.0f, new Color(0.58f, 0.24f, 0.90f, 0.40f), -93);

            // Brutalist megastructure skyline tiers with neon purple & crimson accents
            for (int tier = 0; tier < 2; tier++)
            {
                var group = tier == 0 ? far : near;
                for (float x = -16; x < (tier == 0 ? 30 : 54);)
                {
                    float w = Rand(0.9f, 3.6f);
                    float h = Rand(-1.6f, 5.8f);
                    if (Mathf.Abs(x) < 3.6f) h -= tier == 0 ? 2.2f : 4.2f;
                    if (tier == 1 && x > 0 && x < 6) h -= 1.6f;

                    int z = tier == 0 ? -80 : -53;
                    // Distinct atmospheric depth value separation (lighter plum-slate far, deep violet-charcoal near)
                    Color ink = tier == 0
                        ? new Color(Rand(0.14f, 0.20f), Rand(0.10f, 0.14f), Rand(0.24f, 0.34f), 1f)
                        : new Color(Rand(0.07f, 0.11f), Rand(0.05f, 0.08f), Rand(0.13f, 0.20f), 1f);

                    Rect(group, x, h - 6, w, 12, ink, z);
                    Rect(group, x - w * 0.22f, h + 0.2f, w * 0.44f, 0.42f, ink, z);
                    Rect(group, x - w * 0.38f, h + 0.65f, 0.032f, 1.3f, ink, z);
                    Rect(group, x + w * 0.32f, h - 6, w * 0.23f, 11.96f, Color.Lerp(ink, Color.black, 0.25f), z + 1);

                    if (tier == 1)
                    {
                        for (int j = 0; j < 8; j++)
                        {
                            float line = h - 0.26f - j * 0.38f;
                            Rect(group, x, line, w * 0.92f, 0.045f, new Color(0.04f, 0.025f, 0.07f, 0.92f), z + 2);
                            if (random.Next(3) == 0)
                            {
                                bool purpleWin = random.Next(4) != 0;
                                Color winCol = purpleWin
                                    ? new Color(0.76f, 0.34f, 1.0f, 0.64f)
                                    : new Color(1.0f, 0.22f, 0.42f, 0.56f);
                                Rect(group, x - w * Rand(-0.22f, 0.22f), line, w * 0.28f, 0.042f, winCol, z + 3);
                            }
                        }

                        // Vertical neon purple & crimson skyscraper light strips
                        if (random.Next(2) == 0)
                        {
                            bool isPurple = random.Next(3) != 0;
                            Color neon = isPurple
                                ? new Color(0.78f, 0.26f, 1f, 0.78f)
                                : new Color(1f, 0.18f, 0.38f, 0.68f);
                            float barH = Rand(1.2f, 3.0f);
                            float edgeX = x + (random.Next(2) == 0 ? -w * 0.44f : w * 0.44f);
                            Rect(group, edgeX, h - barH * 0.6f, 0.065f, barH, neon, z + 3);
                            Art.Shape(group, art.glow, edgeX, h - barH * 0.6f, 1.5f, barH * 1.5f,
                                new Color(neon.r, neon.g, neon.b, 0.22f), z + 2);
                        }

                        // Aviation beacon atop spire antenna
                        Rect(group, x - w * 0.38f, h + 1.32f, 0.07f, 0.07f, Art.Signal, z + 3);
                        Art.Shape(group, art.glow, x - w * 0.38f, h + 1.32f, 0.60f, 0.60f,
                            new Color(1f, 0.18f, 0.36f, 0.34f), z + 2);
                    }
                    x += w + Rand(0.2f, 1.55f);
                }
            }

            // Towering industrial cranes in mid-depth violet shadow
            for (int i = 0; i < 9; i++)
            {
                float x = -10 + i * 7;
                var crane = Art.Node(near, "Crane", x, 2.1f + Rand(-1, 2));
                Color c = new Color(0.06f, 0.04f, 0.10f, 1f);
                Rect(crane, 0, -3, 0.16f, 6, c, -45);
                Rect(crane, 1, 0, 4.7f, 0.085f, c, -45);
                Rect(crane, 0, 0.27f, 0.056f, 0.7f, c, -45);
                Rect(crane, 1.42f, 0.31f, 2.92f, 0.026f, c, -45, -12);
                Rect(crane, 2.94f, -0.6f, 0.021f, 1.25f, c, -45);
                Rect(crane, 2.94f, -1.23f, 0.13f, 0.18f, c, -45);
                Rect(crane, -0.94f, -0.1f, 0.5f, 0.22f, c, -45);
                Rect(crane, 0, 0.62f, 0.065f, 0.065f, Art.NeonPurple, -44);
            }

            // Mid-depth atmospheric smoky lavender-violet mist banks
            for (int i = 0; i < 16; i++)
            {
                Color fogCol = i % 2 == 0
                    ? new Color(0.46f, 0.28f, 0.66f, 0.34f)
                    : new Color(0.32f, 0.18f, 0.48f, 0.36f);
                Art.Shape(mist, art.glow, -18 + i * 4, Rand(-2.2f, 2.2f), Rand(16, 30), Rand(4.0f, 9.0f),
                    fogCol, i % 2 == 0 ? -65 : -39);
            }

            // CRITICAL LIMBO/VECTOR SILHOUETTE BACKLIGHT LAYER (sortingOrder = -8, between background and #000000 playfield)
            // Keeps the #000000 Hooded Runner & enemies 100% crisp and unmistakably readable across the entire rooftop!
            corridorGlow = Art.Shape(playfieldMist, art.glow, 0f, 1.1f, 34f, 9.5f,
                new Color(0.56f, 0.36f, 0.78f, 0.48f), -8);
            Art.Shape(playfieldMist, art.glow, -4f, 0.6f, 24f, 5.8f,
                new Color(0.76f, 0.56f, 0.96f, 0.24f), -7);
            Art.Shape(playfieldMist, art.glow, 5f, 0.8f, 24f, 6.2f,
                new Color(0.64f, 0.34f, 0.88f, 0.26f), -7);

            // Dark elevated transit monorail with glowing electric-purple cabin windows
            Rect(near, 15, -1.16f, 72, 0.19f, new Color(0.05f, 0.035f, 0.09f, 1f), -35, 3);
            train = Art.Node(near, "Monorail");
            for (int i = 0; i < 4; i++)
            {
                Rect(train, i * 1.7f, 0, 1.65f, 0.32f, new Color(0.03f, 0.02f, 0.06f, 1f), -34);
                Rect(train, i * 1.7f, 0.036f, 1.48f, 0.070f, new Color(0.84f, 0.46f, 1f, 0.92f), -32);
            }

            // Volumetric neon-lavender sweeping searchlight beam
            search = Art.Node(sky, "Searchlight", 4, -4);
            Art.Shape(search, art.beam, 0, 6, 2.4f, 13.5f, new Color(0.76f, 0.44f, 1f, 0.17f), -38);

            // Foreground silhouette poles & sagging cables
            for (int i = 0; i < 11; i++)
            {
                float x = i * 15 - 5;
                Rect(front, x, -3, 0.28f, 6, Color.black, 20, 5);
                Cable(front, x, -1.75f, 15, 2.4f, 20);
            }
            for (int i = 0; i < 3; i++) Cable(near, -6, 4.3f + i * 0.17f, 11, 1.12f + i * 0.16f, -24);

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
            main.maxParticles = 1050;
            main.startColor = new Color(0.86f, 0.72f, 1f, 0.34f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var shape = rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(32, 14, 0.01f);
            var emission = rain.emission;
            emission.rateOverTime = 740;
            var velocity = rain.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = -4.6f;
            velocity.y = -15.5f;
            velocity.z = 0;
            var renderer = rain.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.02f;
            renderer.lengthScale = 2.1f;
            renderer.sharedMaterial = art.streak;
            renderer.sortingOrder = 15;
            rain.Play();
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

        public void BuildRoute(Transform t, int district)
        {
            // Darker Cyberpunk Neon-Purple atmospheric palettes per district (with clear Limbo silhouette contrast)
            game.view.backgroundColor = district switch
            {
                1 => new Color(0.085f, 0.055f, 0.165f, 1f),  // Civic Heights: deep electric-violet night
                2 => new Color(0.135f, 0.045f, 0.105f, 1f),  // Furnace District: dark magenta-crimson smog
                _ => new Color(0.075f, 0.052f, 0.138f, 1f)   // The Floodline: deep rainstorm obsidian-violet
            };
            if (sun)
            {
                sun.color = district switch
                {
                    1 => new Color(0.76f, 0.56f, 1.0f, 0.46f),
                    2 => new Color(1.0f, 0.36f, 0.54f, 0.42f),
                    _ => new Color(0.84f, 0.66f, 1.0f, 0.44f)
                };
            }
            if (horizonGlow)
            {
                horizonGlow.color = district switch
                {
                    1 => new Color(0.46f, 0.24f, 0.80f, 0.80f),
                    2 => new Color(0.56f, 0.16f, 0.34f, 0.78f),
                    _ => new Color(0.46f, 0.24f, 0.70f, 0.80f)
                };
            }
            if (corridorGlow)
            {
                corridorGlow.color = district switch
                {
                    1 => new Color(0.56f, 0.34f, 0.88f, 0.50f),
                    2 => new Color(0.68f, 0.28f, 0.48f, 0.48f),
                    _ => new Color(0.58f, 0.38f, 0.80f, 0.50f)
                };
            }

            float shift = district * 1.25f;
            float start = -17;
            foreach (float end in new[] { 24 + shift, 59 + shift, 86 + shift, 120 })
            {
                float width = end - start;
                Block(t, "Roof", (end + start) / 2, -2, width, 4);
                // Crisp glowing wet-lavender rooftop surface rim so foot placement reads unmistakably
                Rect(t, (end + start) / 2, -0.02f, width, 0.04f, new Color(0.62f, 0.38f, 0.88f, 0.68f), 2);
                Rect(t, (end + start) / 2, -0.27f, width, 0.035f, new Color(0.11f, 0.07f, 0.18f, 1f), 2);
                for (float j = start + 0.5f; j < end; j += 1.7f)
                {
                    Rect(t, j, -0.12f, 0.05f, 0.05f, new Color(0.32f, 0.20f, 0.48f, 0.85f), 3);
                    Rect(t, j, -1.65f, 0.04f, 2.6f, new Color(0.05f, 0.03f, 0.09f, 1f), 2);
                }
                if (end < 110)
                {
                    float gap = 2.15f + district * 0.35f;
                    Cable(t, end - 0.3f, -0.45f, gap + 0.6f, 1.1f, 2);
                    start = end + gap;
                }
            }

            // Suspended trusses with glowing neon purple tether rail
            for (int i = 0; i < 5; i++)
            {
                float x = i * 24 + 8;
                Block(t, "Tether truss", x, 5.75f, 24, 0.18f, Layers.Anchor);
                Rect(t, x, 6.12f, 24, 0.1f, Color.black, 2);
                Rect(t, x, 5.64f, 24, 0.036f, new Color(0.78f, 0.30f, 1f, 0.68f), 3);
                for (int j = -12; j < 12; j++)
                    Rect(t, x + j, 5.94f, 0.68f, 0.062f, Color.black, 2, j % 2 == 0 ? 35 : -35);
            }

            foreach (float x in new[] { 6f, 36f, 68f, 101f })
            {
                Block(t, "Vent", x + shift, 0.38f, 1.05f, 0.76f);
                Rect(t, x + shift, 0.75f, 1.19f, 0.095f, Color.black, 3);
                Rect(t, x + shift, 0.79f, 1.15f, 0.025f, new Color(0.72f, 0.42f, 1f, 0.55f), 4);
                for (int j = 0; j < 4; j++) Rect(t, x + shift, 0.2f + 0.11f * j, 0.66f, 0.03f, new Color(0.24f, 0.14f, 0.38f, 0.9f), 4);
            }

            foreach (float x in new[] { 13f, 49f, 78f })
            {
                Block(t, "Slide gate", x, 3.32f, 1.34f, 4.55f);
                // Subtle purple-rim outline along slide gate bottom edge + glowing red warning chevrons
                Rect(t, x, 1.05f, 1.34f, 0.035f, new Color(0.76f, 0.26f, 1f, 0.7f), 3);
                for (int i = 0; i < 4; i++) Rect(t, x - 0.46f + i * 0.3f, 1.22f, 0.1f, 0.24f, Art.Signal, 3, -28);
            }

            Block(t, "Glass", 32 + shift, 1.35f, 0.15f, 2.7f, Layers.Destructible);
            Block(t, "Glass", 91, 1.35f, 0.15f, 2.7f, Layers.Destructible);
            Block(t, "Service wall", 64, 1.35f, 2.3f, 2.7f);
            Block(t, "Weak mezzanine", 73, 1.9f, 4, 0.19f, Layers.Destructible);
            Block(t, "Mount", 55, 4.6f, 0.43f, 2.5f);

            // Atmospheric neon-purple lit transit gallery
            for (int i = 0; i < 10; i++)
            {
                float x = 40 + i * 2.1f;
                Rect(t, x, 2.8f, 2.06f, 5.6f, new Color(0.14f, 0.08f, 0.24f, 0.50f), -16);
                Rect(t, x - 1, 2.8f, 0.13f, 5.6f, new Color(0.03f, 0.02f, 0.06f, 1f), -15);
                Rect(t, x, 4.7f, 2.12f, 0.08f, new Color(0.05f, 0.03f, 0.09f, 1f), -13);
                Rect(t, x, 5.15f, 1.45f, 0.048f, new Color(0.84f, 0.46f, 1f, 0.85f), -12);
                Rect(t, x, 0.85f, 1.55f, 0.13f, new Color(0.05f, 0.03f, 0.10f, 1f), -12);
                Rect(t, x - 0.6f, 0.38f, 0.085f, 0.82f, new Color(0.05f, 0.03f, 0.10f, 1f), -12);
            }

            // Extraction Beacon at 108m
            Rect(t, 108, 2, 0.15f, 4, Art.NeonPurple, 2);
            Rect(t, 109.1f, 4, 2.36f, 0.15f, Art.NeonPurple, 2);
            Art.Shape(t, art.glow, 108.5f, 2.5f, 4.4f, 7.0f, new Color(0.76f, 0.26f, 1f, 0.34f), 0);

            // === HACKATHON CORE PHYSICS ELEMENTS ===
            game.curvePlatforms.Clear();
            // 1. AnimationCurve-driven Kinematic Rigidbody2D.MovePosition platforms (bendable live via Tab or click in Sandevistan!)
            game.curvePlatforms.Add(KineticCurvePlatform.Spawn(
                game, t, "CURVE CATAPULT 01",
                new Vector2(9.2f, 0.30f), new Vector2(9.2f, 3.65f), new Vector2(2.4f, 0.34f),
                2.2f, 0.32f, 1.15f));
            game.curvePlatforms.Add(KineticCurvePlatform.Spawn(
                game, t, "CURVE SHUTTLE 02",
                new Vector2(23.5f + shift, 0.55f), new Vector2(28.0f + shift, 2.65f), new Vector2(2.6f, 0.34f),
                2.4f, 0.45f, 0.95f));
            game.curvePlatforms.Add(KineticCurvePlatform.Spawn(
                game, t, "CURVE ELEVATOR 03",
                new Vector2(61.0f, 0.35f), new Vector2(61.0f, 3.90f), new Vector2(2.4f, 0.34f),
                2.1f, 0.28f, 1.25f));

            // 2. High-Speed Magnetic Accelerator Rails (Density Anchor '4' on rail triggers explosive derail!)
            MagneticAcceleratorRail.Spawn(game, t, 37.5f + shift, 1.45f, 7.2f);
            MagneticAcceleratorRail.Spawn(game, t, 81.5f, 1.45f, 6.8f);

            // 3. Dynamic Physics Crates & Explosive Kinetic Barrels (shoot/kick/slam into enemies & glass!)
            KineticProp.Spawn(game, t, new Vector2(4.4f, 0.55f), new Vector2(0.85f, 0.85f), 1.4f, false);
            KineticProp.Spawn(game, t, new Vector2(17.5f, 0.65f), new Vector2(0.72f, 1.05f), 1.6f, true);
            KineticProp.Spawn(game, t, new Vector2(29.8f + shift, 0.65f), new Vector2(0.72f, 1.05f), 1.5f, true);
            KineticProp.Spawn(game, t, new Vector2(40.5f, 0.55f), new Vector2(0.88f, 0.88f), 1.6f, false);
            KineticProp.Spawn(game, t, new Vector2(68.2f, 0.65f), new Vector2(0.72f, 1.05f), 1.5f, true);
            KineticProp.Spawn(game, t, new Vector2(93.5f, 0.65f), new Vector2(0.72f, 1.05f), 1.5f, true);

            // 4. Hanging HingeJoint2D Wrecking Pendulums under overhead trusses
            KineticPendulum.Spawn(game, t, 18.8f, 5.65f, 3.2f);
            KineticPendulum.Spawn(game, t, 46.2f, 5.65f, 3.1f);
        }

        void Block(Transform t, string label, float x, float y, float w, float h, int layer = Layers.Ground)
        {
            var r = Art.Shape(t, art.box, x, y, w, h, Color.black, 1);
            r.name = label;
            r.gameObject.layer = layer;
            r.gameObject.AddComponent<BoxCollider2D>();
            if (layer == Layers.Destructible)
            {
                r.gameObject.AddComponent<Breakable>().game = game;
                r.color = new Color(0.16f, 0.06f, 0.28f, 0.72f);
                Rect(r.transform, 0, 0, 0.40f, 0.96f, new Color(0.82f, 0.42f, 1f, 0.82f), 2);
            }
        }

        void LateUpdate()
        {
            var c = game.view.transform.position;
            float t = Time.time;
            sky.position = new Vector3(c.x, c.y, 0);
            far.position = new Vector3(c.x * 0.91f, c.y * 0.82f, 0);
            near.position = new Vector3(c.x * 0.71f, c.y * 0.62f, 0);
            mist.position = new Vector3(c.x * 0.85f + Mathf.Sin(t * 0.18f), c.y * 0.65f, 0);
            // Keep playfield silhouette backlight locked smoothly behind the camera's gameplay corridor
            playfieldMist.position = new Vector3(c.x, c.y * 0.45f, 0);
            front.position = new Vector3(-c.x * 0.18f, -0.16f, 0);
            float railX = Mathf.Repeat(t * 4, 48) - 12;
            train.localPosition = new Vector3(railX, -1.75f + railX * 0.0524f, 0);
            train.localRotation = Quaternion.Euler(0, 0, 3);
            search.localRotation = Quaternion.Euler(0, 0, 28 + Mathf.Sin(t * 0.47f) * 19);
            rain.transform.position = new Vector3(c.x, c.y + 6, 0);
            if (game.rain != rain.gameObject.activeSelf) rain.gameObject.SetActive(game.rain);
        }
    }
}
