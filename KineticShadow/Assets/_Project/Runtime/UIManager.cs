using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Authentic Vector/Limbo Animated Main Menu (bringing MainMenuKeyArt.jpg to life with real-time rain,
    /// drifting atmospheric mist, gliding neon-purple monorail light, sweeping searchlight, visor/spark pulses,
    /// Ken-Burns camera motion, and exact clean 4-card bottom layout) + Cinematic Intro + SI Physics HUD!
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        public enum Page { Main, Intro, Sectors, Implants, Arsenal, Settings, Run, Pause, Result, Exit }
        public Page Current { get; private set; }
        public string result;

        EscapeGame game;
        RectTransform canvas, panel, cross, curvePanel;
        RectTransform introTopBar, introBotBar, introKeyArtRt, showcaseModelRt;
        CanvasGroup group, sandyOverlayGroup, introKeyArtGroup;

        // Animated Main Menu live overlay elements
        RectTransform keyArtRt, mistARt, mistBRt, monorailStreakRt, searchlightRt, runnerVisorRt;
        Image runnerVisorImg;
        readonly RectTransform[] menuRain = new RectTransform[32];
        readonly float[] menuRainSpeed = new float[32];
        readonly Vector2[] menuRainPos = new Vector2[32];
        readonly RectTransform[] menuSparks = new RectTransform[10];
        readonly float[] menuSparkPhase = new float[10];
        TMP_Text menuStatusRight;

        // HUD elements
        TMP_Text speed, physicsReadout, health, loadout, gap, prompt, curveTitle, curveValues;
        Slider curveTimeSlider, curvePeakSlider;
        readonly Image[] curveDots = new Image[17];
        Image hudWeaponIcon;
        readonly Image[] cooldowns = new Image[6];
        readonly Image[] implantIcons = new Image[6];
        Image energy;
        float transition, showcaseBaseY;
        bool hasAnimatedMenu;

        public bool PointerOverCurvePanel => curvePanel && curvePanel.gameObject.activeSelf &&
            Mouse.current != null && RectTransformUtility.RectangleContainsScreenPoint(curvePanel, Mouse.current.position.ReadValue(), null);

        readonly string[] districts =
        {
            "01   The Floodline   (g = 9.81 m/s²)",
            "02   Civic Heights   (g = 7.85 m/s²)",
            "03   Furnace District   (g = 12.26 m/s²)"
        };
        readonly string[] shortDistricts = { "SECTOR 01: SLUM ROOFTOPS", "SECTOR 02: CIVIC HEIGHTS", "SECTOR 03: FURNACE CORE" };
        readonly string[] implantSubtitles =
        {
            "DUAL-TIME NEURAL SPINE // 0.12x WORLD / 100% SELF",
            "SHOULDER CAPACITOR COIL // PHASE-THROUGH",
            "FOREARM KINETIC TURBINE // IMPULSE SIPHON",
            "HEAVY HYDRAULIC LEG-BRACE // 720 kg MASS OVERRIDE",
            "WRIST-MOUNTED MAGNETIC GRAPPLE // SPRING JOINT",
            "PALM-MOUNTED DIRECTIONAL SHOCK EMITTER // REFLECT"
        };
        readonly string[] weaponSubtitles =
        {
            "3-ROUND HIGH-VELOCITY SIDEARM // p = 160 N·s",
            "HIGH-RECOIL KINETIC SCATTERGUN // p = 840 N·s",
            "ARMOR-PIERCING RAIL CARBINE // p = 460 N·s",
            "DISARMING MONOMOLECULAR LASH // p = 90 N·s",
            "SHOCKWAVE BREACH DETONATOR // p = 135 N·s"
        };

        static Color White => new(0.96f, 0.96f, 0.98f, 1f);
        static Color Muted => new(0.72f, 0.72f, 0.78f, 0.92f);
        static Color Purple => Art.NeonPurple;
        static Color PanelBg => new(0.025f, 0.025f, 0.038f, 0.92f);
        static Color CardBg => new(0.055f, 0.062f, 0.088f, 0.94f);
        static Color ShowcaseBg => new(0.032f, 0.024f, 0.052f, 0.93f);
        static Color Hairline => new(0.76f, 0.28f, 1.0f, 0.42f);

        public void Init(EscapeGame owner)
        {
            game = owner;
            var go = new GameObject("Display", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = (RectTransform)go.transform;
            canvas.SetParent(transform, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var events = Art.Node(transform, "EventSystem").gameObject;
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();
        }

        RectTransform Rect(Transform parent, string label, float x, float y, float width, float height)
        {
            var rt = (RectTransform)new GameObject(label, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.up;
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        Image Band(Transform parent, float x, float y, float w, float h, Color tint)
        {
            var image = Rect(parent, "Bar", x, y, w, h).gameObject.AddComponent<Image>();
            image.color = tint;
            image.raycastTarget = false;
            return image;
        }

        Image SpriteImage(Transform parent, string label, Sprite sprite, float x, float y, float w, float h, Color tint, bool preserveAspect = true)
        {
            var image = Rect(parent, label, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = tint;
            image.preserveAspect = preserveAspect;
            image.raycastTarget = false;
            return image;
        }

        TMP_Text Label(string text, float x, float y, float w, float h, int size, Color color, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var label = Rect(panel, "Text", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = game.font;
            label.fontSize = size;
            label.color = color;
            label.text = text;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.alignment = align;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }

        TMP_Text WrappedLabel(Transform parent, string text, float x, float y, float w, float h, int size, Color color, bool bold = false)
        {
            var label = Rect(parent, "WrapText", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = game.font;
            label.fontSize = size;
            label.color = color;
            label.text = text;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }

        void Link(string caption, float y, Action onClick, bool selected = false, int size = 32, float xPos = 74f)
        {
            string display = "•  " + caption;
            var text = Label(display, xPos, y, 470, 56, size, selected ? White : Muted, selected);
            text.gameObject.name = caption;
            text.raycastTarget = true;
            var button = text.gameObject.AddComponent<Button>();
            button.targetGraphic = text;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                if (game && game.audioFx) game.audioFx.PlayUI();
                onClick();
            });
            text.gameObject.AddComponent<MenuHover>().Bind(text);
            if (selected)
            {
                Band(panel, xPos - 18f, y + 18f, 5f, 20f, Purple);
            }
        }

        void DrawAnimatedKeyArtBackdrop(bool darkenForSubmenu)
        {
            hasAnimatedMenu = true;
            var v = game ? game.sprites : null;
            var art = game && game.fx ? game.fx.art : null;

            // 1. Live Ken-Burns animated MainMenuKeyArt.jpg (exact reference artwork!)
            if (v && v.mainMenuKeyArt)
            {
                Color grade = darkenForSubmenu
                    ? new Color(0.46f, 0.44f, 0.56f, 1f)
                    : new Color(0.92f, 0.89f, 0.98f, 1f);
                var img = SpriteImage(panel, "AnimatedKeyArt", v.mainMenuKeyArt, -32, -18, 1984, 1116, grade, false);
                keyArtRt = img.rectTransform;
                keyArtRt.pivot = new Vector2(0.5f, 0.5f);
                keyArtRt.anchorMin = keyArtRt.anchorMax = new Vector2(0.5f, 0.5f);
                keyArtRt.anchoredPosition = Vector2.zero;
            }

            // 2. Live sweeping atmospheric searchlight beam over the misty skyscrapers
            if (art && art.beam)
            {
                var beam = SpriteImage(panel, "MenuSearchlight", art.beam, 1160, 140, 260, 760,
                    new Color(0.84f, 0.72f, 1f, darkenForSubmenu ? 0.06f : 0.14f), false);
                searchlightRt = beam.rectTransform;
                searchlightRt.pivot = new Vector2(0.5f, 0f);
            }

            // 3. Live gliding neon-purple monorail light streak right along the elevated rail track!
            var rail = Band(panel, 960, 480, 240, 7, new Color(0.84f, 0.44f, 1f, darkenForSubmenu ? 0.35f : 0.85f));
            monorailStreakRt = rail.rectTransform;
            monorailStreakRt.localRotation = Quaternion.Euler(0f, 0f, 11.5f);

            // 4. Live drifting volumetric mist banks over the city chasm
            if (art && art.glow)
            {
                mistARt = SpriteImage(panel, "MenuMistA", art.glow, 480, 420, 1280, 460,
                    new Color(0.76f, 0.72f, 0.86f, darkenForSubmenu ? 0.08f : 0.17f), false).rectTransform;
                mistBRt = SpriteImage(panel, "MenuMistB", art.glow, 900, 560, 1180, 420,
                    new Color(0.68f, 0.54f, 0.88f, darkenForSubmenu ? 0.07f : 0.14f), false).rectTransform;

                // Subtle neon-purple visor glint positioned dead-center on the Hooded Runner's hood!
                runnerVisorImg = SpriteImage(panel, "RunnerVisorGlint", art.glow, 756, 294, 26, 26,
                    new Color(0.84f, 0.34f, 1f, 0.85f), false);
                runnerVisorRt = runnerVisorImg.rectTransform;
            }

            // 5. Rising purple cyber-embers drifting off the runner gantry in the wind
            for (int i = 0; i < menuSparks.Length; i++)
            {
                var sp = Band(panel, 680 + i * 16, 400, 4, 4, new Color(0.82f, 0.36f, 1f, 0.72f));
                menuSparks[i] = sp.rectTransform;
                menuSparkPhase[i] = i / (float)menuSparks.Length;
            }

            // 6. Live falling diagonal cyberpunk rain streaks across the whole animated menu!
            var rng = new System.Random(404);
            for (int i = 0; i < menuRain.Length; i++)
            {
                float x = (float)rng.NextDouble() * 1920f;
                float y = (float)rng.NextDouble() * 1080f;
                float len = Mathf.Lerp(42f, 118f, (float)rng.NextDouble());
                float alpha = Mathf.Lerp(0.14f, 0.36f, (float)rng.NextDouble()) * (darkenForSubmenu ? 0.6f : 1f);
                var drop = Band(panel, x, y, 2f, len, new Color(0.86f, 0.84f, 0.96f, alpha));
                drop.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -15f);
                menuRain[i] = drop.rectTransform;
                menuRainPos[i] = new Vector2(x, y);
                menuRainSpeed[i] = Mathf.Lerp(950f, 1650f, (float)rng.NextDouble());
            }

            // 7. Clean matte masks covering ONLY the static baked-in JPG text (keeping 100% of the runner & gantry visible!)
            // Left column mask (covers 0..455 cleanly so the steel scaffolding & Hooded Runner at X~660..840 stay 100% open!)
            Band(panel, 0, 0, 456, 902, new Color(0.015f, 0.015f, 0.022f, 0.985f));
            // Smooth feather fade from X=456..512
            Band(panel, 456, 0, 26, 902, new Color(0.015f, 0.015f, 0.022f, 0.55f));
            Band(panel, 482, 0, 26, 902, new Color(0.015f, 0.015f, 0.022f, 0.22f));

            // Top-right tactical HUD pill (cleanly replaces static JPG build text with LIVE status!)
            Band(panel, 1348, 30, 536, 52, new Color(0.045f, 0.050f, 0.072f, 0.90f));
            Band(panel, 1348, 30, 536, 2, Purple);
            menuStatusRight = Label("", 1356, 32, 514, 48, 17, White, true, TextAlignmentOptions.MidlineRight);

            // Bottom strip (replaces static JPG bottom cards with our 4 crisp LIVE interactive cards!)
            Band(panel, 0, 902, 1920, 178, new Color(0.015f, 0.015f, 0.022f, 0.99f));
        }

        void DrawBottomCard(float x, float w, string header, string body)
        {
            const float y = 924f, h = 128f;
            Band(panel, x, y, w, h, CardBg);
            Band(panel, x, y, w, 2, new Color(0.76f, 0.28f, 1f, 0.52f));
            Band(panel, x, y + h - 1, w, 1, new Color(0.55f, 0.56f, 0.65f, 0.28f));
            Band(panel, x, y, 1, h, new Color(0.55f, 0.56f, 0.65f, 0.28f));
            Band(panel, x + w - 1, y, 1, h, new Color(0.55f, 0.56f, 0.65f, 0.28f));

            Label(header, x + 22, y + 12, w - 44, 30, 19, White, true);
            WrappedLabel(panel, body, x + 22, y + 46, w - 44, 74, 15, Muted, false);
        }

        void DrawModelShowcase(Sprite modelSprite, string codeLabel, string title, string subtitle, string detailText)
        {
            const float bx = 660f, by = 136f, bw = 1170f, bh = 700f;
            Band(panel, bx, by, bw, bh, ShowcaseBg);
            Band(panel, bx, by, bw, 3, Purple);
            Band(panel, bx, by + bh - 2, bw, 2, Hairline);
            Band(panel, bx, by, 2, bh, Hairline);
            Band(panel, bx + bw - 2, by, 2, bh, Hairline);

            Label(codeLabel, bx + 48, by + 30, bw - 96, 34, 19, Purple, true);
            Label(title.ToUpperInvariant(), bx + 48, by + 68, bw - 96, 52, 40, White, true);
            Label(subtitle, bx + 48, by + 124, bw - 96, 30, 18, Muted);

            Band(panel, bx + 48, by + 174, bw - 96, 386, new Color(0.015f, 0.012f, 0.028f, 0.88f));
            Band(panel, bx + 48, by + 367, bw - 96, 1, new Color(0.76f, 0.26f, 1f, 0.20f));
            Band(panel, bx + bw * 0.5f, by + 174, 1, 386, new Color(0.76f, 0.26f, 1f, 0.20f));

            if (modelSprite)
            {
                var holder = Rect(panel, "ModelFloat", bx + 110, by + 196, bw - 220, 342);
                showcaseModelRt = holder;
                showcaseBaseY = -(by + 196);
                SpriteImage(holder, "ModelGlow", modelSprite, 4, 4, bw - 228, 334, new Color(0.76f, 0.26f, 1f, 0.34f), true);
                SpriteImage(holder, "ModelArt", modelSprite, 0, 0, bw - 220, 342, White, true);
            }

            WrappedLabel(panel, detailText, bx + 48, by + 580, bw - 96, 98, 21, White, false);
        }

        public void SetIntroProgress(float letterbox01, float keyArtFade01)
        {
            if (introTopBar && introBotBar)
            {
                float h = Mathf.Lerp(0f, 124f, Mathf.Clamp01(letterbox01));
                introTopBar.sizeDelta = new Vector2(1920f, h);
                introBotBar.sizeDelta = new Vector2(1920f, h);
                introBotBar.anchoredPosition = new Vector2(0f, -(1080f - h));
            }
            if (introKeyArtGroup)
            {
                introKeyArtGroup.alpha = Mathf.Clamp01(keyArtFade01);
            }
            if (introKeyArtRt)
            {
                float sc = Mathf.Lerp(1.22f, 1.02f, Mathf.Clamp01(keyArtFade01));
                introKeyArtRt.localScale = new Vector3(sc, sc, 1f);
            }
        }

        public void Show(Page page)
        {
            if (panel) { panel.gameObject.SetActive(false); Destroy(panel.gameObject); }
            hasAnimatedMenu = false;
            keyArtRt = mistARt = mistBRt = monorailStreakRt = searchlightRt = runnerVisorRt = null;
            showcaseModelRt = introTopBar = introBotBar = introKeyArtRt = null;
            sandyOverlayGroup = introKeyArtGroup = null;
            menuStatusRight = null;

            Current = page;
            panel = Rect(canvas, page.ToString(), 0, 0, 1920, 1080);
            group = panel.gameObject.AddComponent<CanvasGroup>();
            transition = page == Page.Run || page == Page.Intro ? 1f : 0f;
            Cursor.visible = page != Page.Run && page != Page.Intro;

            if (page == Page.Run) { Hud(); return; }
            if (page == Page.Intro) { BuildIntroOverlay(); return; }

            bool useKeyArt = page == Page.Main || page == Page.Sectors || page == Page.Implants || page == Page.Arsenal || page == Page.Settings;
            if (useKeyArt)
            {
                DrawAnimatedKeyArtBackdrop(page != Page.Main);
            }
            else
            {
                Band(panel, 0, 0, 1920, 1080, new Color(0.012f, 0.012f, 0.020f, 0.74f));
                Band(panel, 0, 0, 560, 1080, PanelBg);
                Band(panel, 560, 0, 2, 1080, Hairline);
            }

            if (page == Page.Main)
            {
                // Exact clean MainMenuKeyArt.jpg typography & hierarchy — ZERO text overlap!
                Label("KINETIC", 62, 54, 410, 96, 92, White, true);
                Label("// CYBERPUNK PARKOUR ACTION", 66, 146, 380, 34, 17, Muted, true);
                Band(panel, 66, 188, 96, 4, Purple);
                Band(panel, 168, 188, 38, 4, Art.Signal);

                Link("START RUN", 354, () => game.ResetStage(true), true, 34);
                Link("SECTORS & LOCATIONS", 422, () => Show(Page.Sectors), false, 29);
                Link("NEURAL IMPLANTS", 490, () => Show(Page.Implants), false, 29);
                Link("ARSENAL", 558, () => Show(Page.Arsenal), false, 29);
                Link("SETTINGS", 626, () => Show(Page.Settings), false, 29);
                Link("QUIT", 694, Quit, false, 29);

                // Exact 4 sleek bottom cards matching MainMenuKeyArt.jpg!
                float cardW = 436f, gapX = 24f;
                DrawBottomCard(48f, cardW, "LOCATIONS //",
                    $"{shortDistricts[game.sector]}\nGRAVITY: {game.city.SectorGravityMs2:0.00} m/s²  •  108 m EXTRACTION");
                DrawBottomCard(48f + (cardW + gapX) * 1f, cardW, "IMPLANTS //",
                    $"ACTIVE: {game.runner.core.modules[game.implant].Name.ToUpperInvariant()}\nSANDEVISTAN 0.12x • PHASE • 720 kg ANCHOR");
                DrawBottomCard(48f + (cardW + gapX) * 2f, cardW, "WEAPONS //",
                    $"ACTIVE: {game.runner.combat.kit[game.weapon].Name.ToUpperInvariant()}\nEXACT MOMENTUM RECOIL ({game.runner.combat.kit[game.weapon].RecoilMomentumNs:0} N·s)");
                DrawBottomCard(48f + (cardW + gapX) * 3f, cardW, "ABILITIES //",
                    "WALL-RUN • SLIDE-DASH • VAULT-LAUNCH\nBREAK-FALL ROLL • TAB CURVE EDITOR");
                return;
            }

            string title = page switch
            {
                Page.Pause => "PAUSED",
                Page.Exit => "OFFLINE",
                Page.Result => result,
                _ => page.ToString().ToUpperInvariant()
            };
            Label(title, 62, 66, 520, 90, page == Page.Result ? 42 : 58, White, true);
            Band(panel, 66, 168, 86, 4, Purple);
            Band(panel, 160, 168, 38, 4, Art.Signal);

            var v = game ? game.sprites : null;
            switch (page)
            {
                case Page.Sectors:
                    for (int i = 0; i < 3; i++)
                    {
                        int index = i;
                        Link(districts[i], 274 + i * 82, () => { game.sector = index; game.ResetStage(false); Show(Page.Sectors); }, index == game.sector, 24);
                    }
                    WrappedLabel(panel, "Each sector alters real SI gravity (Physics2D.gravity), break-fall impact energy, ballistic recoil arcs, and rooftop layout.\n\nReach the extraction beacon 108 m ahead.",
                        66, 560, 420, 220, 20, Muted);
                    break;

                case Page.Implants:
                    Label("Primary implant (E) • Shift = Sandevistan", 66, 206, 460, 36, 18, Muted);
                    for (int i = 0; i < 6; i++)
                    {
                        int index = i;
                        Link((i + 1) + "  " + game.runner.core.modules[i].Name, 266 + i * 74,
                            () => { game.implant = index; Show(page); }, i == game.implant, 26);
                    }
                    var mod = game.runner.core.modules[game.implant];
                    Sprite impSprite = (v && v.implants != null && game.implant < v.implants.Length) ? v.implants[game.implant] : null;
                    DrawModelShowcase(
                        impSprite,
                        $"HARDWARE MODULE // 0{game.implant + 1}",
                        mod.Name,
                        implantSubtitles[Mathf.Clamp(game.implant, 0, implantSubtitles.Length - 1)],
                        $"{mod.Hint}\nCOST: {mod.Cost:0}   //   COOLDOWN: {mod.Cooldown:0.0}s   //   DURATION: {mod.Duration:0.0}s");
                    break;

                case Page.Arsenal:
                    Label("Starting weapon (Q cycles during run)", 66, 206, 460, 36, 18, Muted);
                    for (int i = 0; i < 5; i++)
                    {
                        int index = i;
                        Link((i + 1) + "  " + game.runner.combat.kit[i].Name, 274 + i * 82,
                            () => { game.weapon = index; Show(page); }, i == game.weapon, 25);
                    }
                    var weap = game.runner.combat.kit[game.weapon];
                    Sprite wSprite = (v && v.weapons != null && game.weapon < v.weapons.Length) ? v.weapons[game.weapon] : null;
                    float dvNormal = weap.RecoilMomentumNs / 72f;
                    DrawModelShowcase(
                        wSprite,
                        $"ARSENAL UNIT // 0{game.weapon + 1}",
                        weap.Name,
                        weaponSubtitles[Mathf.Clamp(game.weapon, 0, weaponSubtitles.Length - 1)],
                        $"CADENCE: {weap.Recovery:0.00}s   //   IMPULSE p: {weap.RecoilMomentumNs:0} N·s   //   Δv (72 kg): {dvNormal:0.1} m/s\nExact Conservation of Momentum: fire downward to recoil-launch!");
                    break;

                case Page.Settings:
                    Link("Rain    " + (game.rain ? "ON" : "OFF"), 246, () => { game.rain = !game.rain; Show(page); }, game.rain, 28);
                    Link("Camera shake    " + (game.shake ? "ON" : "OFF"), 312, () => { game.shake = !game.shake; Show(page); }, game.shake, 28);
                    Link("Audio synth    " + (game.audioEnabled ? "ON" : "OFF"), 378, () => { game.SetAudioEnabled(!game.audioEnabled); Show(page); }, game.audioEnabled, 28);
                    WrappedLabel(panel,
                        "A / D           Move (manual physics forces)\n" +
                        "Space / W       Jump, vault, mantle, wall-kick\n" +
                        "S / Down        Crouch, slide, break-fall roll\n" +
                        "C / Ctrl        Kinetic horizontal dash\n" +
                        "Shift / 1       SANDEVISTAN (0.12x world, 100%+ YOU)\n" +
                        "2 - 6           Phase, Siphon, 720 kg Anchor, Tether, Repel\n" +
                        "Tab             Live Curve Editor (v_max / a_max)\n" +
                        "LMB / F / Q     Fire (recoil), Melee, Cycle weapon",
                        66, 466, 560, 380, 19, White);
                    break;

                case Page.Pause:
                    Link("RESUME", 310, () => game.Pause(false), true, 32);
                    Link("RESTART", 390, () => game.ResetStage(true), false, 32);
                    break;

                case Page.Result:
                    Label($"{Mathf.Max(0, game.Distance):0} m   /   {game.runner.Chain} parkour chains", 66, 260, 480, 50, 24, Purple, true);
                    Link("RUN AGAIN", 360, () => game.ResetStage(true), true, 32);
                    break;

                case Page.Exit:
                    Label("Session offline. You can close this tab.", 66, 300, 480, 60, 24, Muted);
                    break;
            }
            Link("BACK TO MENU", 954, () => game.ResetStage(false), false, 24);
        }

        void BuildIntroOverlay()
        {
            // Cross-fading key-art zoom-out directly into the live rooftop!
            var v = game ? game.sprites : null;
            if (v && v.mainMenuKeyArt)
            {
                var img = SpriteImage(panel, "IntroKeyArtFade", v.mainMenuKeyArt, 0, 0, 1920, 1080, White, false);
                introKeyArtRt = img.rectTransform;
                introKeyArtRt.pivot = new Vector2(0.5f, 0.5f);
                introKeyArtRt.anchorMin = introKeyArtRt.anchorMax = new Vector2(0.5f, 0.5f);
                introKeyArtRt.anchoredPosition = Vector2.zero;
                introKeyArtGroup = img.gameObject.AddComponent<CanvasGroup>();
                introKeyArtGroup.alpha = 1f;
            }

            introTopBar = Rect(panel, "IntroTopBar", 0, 0, 1920, 0);
            introTopBar.gameObject.AddComponent<Image>().color = Color.black;
            introBotBar = Rect(panel, "IntroBotBar", 0, 1080, 1920, 0);
            introBotBar.gameObject.AddComponent<Image>().color = Color.black;
            Label($"// NEURAL LINK ONLINE   —   {districts[game.sector].ToUpperInvariant()}",
                80, 994, 1760, 48, 21, Purple, true, TextAlignmentOptions.Midline);
        }

        void Quit()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            Show(Page.Exit);
#else
            Application.Quit();
#endif
        }

        void Hud()
        {
            // Full-screen pulsing Sandevistan Neural Overlay Frame
            var sandyRoot = Rect(panel, "SandevistanOverlay", 0, 0, 1920, 1080);
            sandyOverlayGroup = sandyRoot.gameObject.AddComponent<CanvasGroup>();
            sandyOverlayGroup.alpha = 0f;
            sandyOverlayGroup.blocksRaycasts = false;
            sandyOverlayGroup.interactable = false;

            Band(sandyRoot, 0, 84, 1920, 8, Purple);
            Band(sandyRoot, 0, 956, 1920, 8, Purple);
            Band(sandyRoot, 0, 84, 10, 880, Purple);
            Band(sandyRoot, 1910, 84, 10, 880, Purple);
            Band(sandyRoot, 560, 98, 800, 44, new Color(0.16f, 0.03f, 0.28f, 0.88f));
            Band(sandyRoot, 560, 98, 800, 3, Art.NeonLavender);
            var banner = CreatePanelLabel(sandyRoot, "// SANDEVISTAN ENGAGED   •   WORLD 0.12x   •   YOU 100% //",
                560, 98, 800, 44, 21, Art.NeonLavender, true);
            banner.alignment = TextAlignmentOptions.Midline;

            // Top SI Physics Telemetry Bar
            Band(panel, 0, 0, 1920, 84, new Color(0.018f, 0.018f, 0.028f, 0.88f));
            Band(panel, 0, 84, 1920, 2, Hairline);

            speed = Label("", 40, 8, 250, 68, 30, White, true);
            physicsReadout = Label("", 296, 8, 560, 68, 20, Muted, true);
            health = Label("", 870, 8, 200, 68, 24, White, true);

            var v = game ? game.sprites : null;
            Sprite initWeapon = (v && v.weapons != null && game.weapon < v.weapons.Length) ? v.weapons[game.weapon] : null;
            hudWeaponIcon = SpriteImage(panel, "WeaponIcon", initWeapon, 1086, 17, 86, 48, Purple, true);
            loadout = Label("", 1184, 8, 380, 68, 22, White, true);
            gap = Label("", 1580, 8, 300, 68, 25, White, true, TextAlignmentOptions.MidlineRight);

            // Bottom tactical implant dock
            Band(panel, 0, 964, 1920, 116, new Color(0.018f, 0.018f, 0.028f, 0.90f));
            Band(panel, 0, 964, 1920, 2, Hairline);

            string[] shortNames = { "Sandy", "Phase", "Siphon", "Anchor", "Tether", "Repel" };
            for (int i = 0; i < 6; i++)
            {
                float x = 48 + i * 176;
                Sprite ic = (v && v.implants != null && i < v.implants.Length) ? v.implants[i] : null;
                implantIcons[i] = SpriteImage(panel, "ImpIcon_" + i, ic, x, 976, 36, 46, Muted, true);
                Label((i + 1) + " " + shortNames[i], x + 44, 980, 126, 38, 22, White, true);
                Band(panel, x, 1034, 154, 6, new Color(0.16f, 0.14f, 0.22f, 0.9f));
                cooldowns[i] = Band(panel, x, 1034, 154, 6, Purple);
            }

            Band(panel, 48, 1054, 1034, 5, new Color(0.14f, 0.12f, 0.20f, 0.9f));
            energy = Band(panel, 48, 1054, 1034, 5, Purple);
            prompt = Label("", 1110, 982, 764, 74, 20, White, true, TextAlignmentOptions.MidlineRight);

            BuildCurveEditorOverlay();

            cross = Rect(panel, "Aim", 0, 0, 0, 0);
            Band(cross, -14, -1.5f, 9, 3, Purple);
            Band(cross, 5, -1.5f, 9, 3, Purple);
            Band(cross, -1.5f, -14, 3, 9, Purple);
            Band(cross, -1.5f, 5, 3, 9, Purple);
            Band(cross, -2, -2, 4, 4, Art.Signal);
        }

        void BuildCurveEditorOverlay()
        {
            curvePanel = Rect(panel, "CurveEditorOverlay", 1440, 104, 440, 326);
            var bg = curvePanel.gameObject.AddComponent<Image>();
            bg.color = new Color(0.020f, 0.018f, 0.036f, 0.94f);
            Band(curvePanel, 0, 0, 440, 3, Purple);
            Band(curvePanel, 0, 323, 440, 2, Hairline);

            curveTitle = CreatePanelLabel(curvePanel, "CURVE EDITOR // PLATFORM", 18, 12, 340, 32, 18, Purple, true);
            var closeTxt = CreatePanelLabel(curvePanel, "[X]", 375, 12, 50, 32, 18, Art.Signal, true);
            closeTxt.raycastTarget = true;
            var closeBtn = closeTxt.gameObject.AddComponent<Button>();
            closeBtn.onClick.AddListener(() => game.SelectCurvePlatform(null));

            Band(curvePanel, 18, 52, 404, 96, new Color(0.010f, 0.010f, 0.020f, 0.95f));
            for (int i = 0; i < curveDots.Length; i++)
                curveDots[i] = Band(curvePanel, 24 + i * 24f, 100, 8, 8, i == 8 ? Art.Signal : Purple);

            CreatePanelLabel(curvePanel, "KEY TIME (0.1 - 0.9)", 18, 158, 220, 26, 15, Muted, true);
            curveTimeSlider = CreateSlider(curvePanel, 18, 186, 404, 0.1f, 0.9f, 0.5f, val =>
            {
                if (game.selectedPlatform)
                {
                    game.selectedPlatform.SetMiddleKeyframe(val, curvePeakSlider.value);
                    RedrawCurvePreview(game.selectedPlatform);
                }
            });

            CreatePanelLabel(curvePanel, "KINETIC PEAK (-0.4 - 1.5)", 18, 222, 260, 26, 15, Muted, true);
            curvePeakSlider = CreateSlider(curvePanel, 18, 250, 404, -0.4f, 1.5f, 0.9f, val =>
            {
                if (game.selectedPlatform)
                {
                    game.selectedPlatform.SetMiddleKeyframe(curveTimeSlider.value, val);
                    RedrawCurvePreview(game.selectedPlatform);
                }
            });

            curveValues = CreatePanelLabel(curvePanel, "v_max: 0.0 m/s  |  a_max: 0.0 m/s²", 18, 286, 404, 30, 15, Art.NeonLavender, true);
            curvePanel.gameObject.SetActive(false);
        }

        TMP_Text CreatePanelLabel(Transform parent, string text, float x, float y, float w, float h, int size, Color color, bool bold)
        {
            var label = Rect(parent, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = game.font;
            label.fontSize = size;
            label.color = color;
            label.text = text;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.raycastTarget = false;
            return label;
        }

        Slider CreateSlider(Transform parent, float x, float y, float w, float min, float max, float val, Action<float> onChange)
        {
            var root = Rect(parent, "Slider", x, y, w, 26);
            Band(root, 0, 10, w, 6, new Color(0.18f, 0.14f, 0.28f, 1f));
            var handleArea = Rect(root, "HandleArea", 0, 0, w, 26);
            var handleRt = Rect(handleArea, "Handle", 0, 3, 18, 20);
            var handleImg = handleRt.gameObject.AddComponent<Image>();
            handleImg.color = Purple;
            handleImg.raycastTarget = true;

            var slider = root.gameObject.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = val;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.onValueChanged.AddListener(v => onChange(v));
            return slider;
        }

        public void SyncCurveEditor(KineticCurvePlatform platform)
        {
            if (!curvePanel) return;
            bool show = platform != null && Current == Page.Run;
            curvePanel.gameObject.SetActive(show);
            Cursor.visible = show || Current != Page.Run;
            if (!show) return;

            curveTitle.text = "CURVE // " + platform.label;
            curveTimeSlider.SetValueWithoutNotify(platform.midTime);
            curvePeakSlider.SetValueWithoutNotify(platform.midValue);
            RedrawCurvePreview(platform);
        }

        void RedrawCurvePreview(KineticCurvePlatform platform)
        {
            if (!platform || platform.movementCurve == null) return;
            for (int i = 0; i < curveDots.Length; i++)
            {
                float t = i / (float)(curveDots.Length - 1);
                float v = Mathf.Clamp(platform.movementCurve.Evaluate(t), -0.45f, 1.55f);
                float normY = Mathf.InverseLerp(-0.45f, 1.55f, v);
                float py = Mathf.Lerp(138f, 58f, normY);
                curveDots[i].rectTransform.anchoredPosition = new Vector2(24f + i * 24f, -py);
            }
            if (curveValues)
                curveValues.text = $"v_max: {platform.PeakVelocityMs:0.1} m/s  |  a_max: {platform.PeakAccelMs2:0.1} m/s²  |  TAB next";
        }

        void AnimateMainMenuScene(float t, float dt)
        {
            if (!hasAnimatedMenu) return;

            // 1. Slow cinematic Ken-Burns breathe & parallax on MainMenuKeyArt.jpg (never reveals masked left text)
            if (keyArtRt)
            {
                float sc = 1.016f + Mathf.Sin(t * 0.40f) * 0.014f;
                keyArtRt.localScale = new Vector3(sc, sc, 1f);
                keyArtRt.anchoredPosition = new Vector2(-6f + Mathf.Sin(t * 0.31f) * 6f, Mathf.Cos(t * 0.25f) * 6f);
            }

            // 2. Sweeping skyline searchlight
            if (searchlightRt)
            {
                searchlightRt.localRotation = Quaternion.Euler(0f, 0f, -18f + Mathf.Sin(t * 0.55f) * 26f);
            }

            // 3. Gliding glowing neon-purple monorail light streak right along the rail bridge
            if (monorailStreakRt)
            {
                float u = Mathf.Repeat(t * 0.22f, 1f);
                float mx = Mathf.Lerp(820f, 1980f, u);
                float my = Mathf.Lerp(555f, 322f, u);
                monorailStreakRt.anchoredPosition = new Vector2(mx, -my);
            }

            // 4. Drifting misty fog layers
            if (mistARt) mistARt.anchoredPosition = new Vector2(420f + Mathf.Sin(t * 0.24f) * 120f, -420f);
            if (mistBRt) mistBRt.anchoredPosition = new Vector2(880f + Mathf.Cos(t * 0.19f) * 110f, -560f);

            // 5. Pulsing neon-purple visor glint on the Hooded Runner on the gantry
            if (runnerVisorImg)
            {
                float p = 0.45f + 0.55f * Mathf.Sin(t * 3.8f);
                runnerVisorImg.color = new Color(0.84f, 0.34f, 1f, p * 0.72f);
            }

            // 6. Drifting purple wind sparks off the gantry
            for (int i = 0; i < menuSparks.Length; i++)
            {
                var sp = menuSparks[i];
                if (!sp) continue;
                menuSparkPhase[i] = Mathf.Repeat(menuSparkPhase[i] + dt * (0.24f + (i % 3) * 0.08f), 1f);
                float u = menuSparkPhase[i];
                float sx = 665f + u * 260f + Mathf.Sin(t * 4f + i) * 16f;
                float sy = 430f - u * 160f + Mathf.Cos(t * 3f + i) * 12f;
                sp.anchoredPosition = new Vector2(sx, -sy);
            }

            // 7. Live falling diagonal cyberpunk rain across the entire artwork!
            for (int i = 0; i < menuRain.Length; i++)
            {
                var r = menuRain[i];
                if (!r) continue;
                r.gameObject.SetActive(game.rain);
                if (!game.rain) continue;
                float spd = menuRainSpeed[i];
                menuRainPos[i].x -= spd * 0.27f * dt;
                menuRainPos[i].y += spd * dt;
                if (menuRainPos[i].y > 1120f || menuRainPos[i].x < -60f)
                {
                    menuRainPos[i].y = -80f;
                    menuRainPos[i].x = Mathf.Repeat(menuRainPos[i].x + 2140f + i * 37f, 2060f);
                }
                r.anchoredPosition = new Vector2(menuRainPos[i].x, -menuRainPos[i].y);
            }

            if (menuStatusRight)
            {
                menuStatusRight.SetText("BUILD 2.0 // SECTOR 0{0:0} // 60 FPS // AUDIO: {1:0}%", (float)(game.sector + 1), game.audioEnabled ? 100f : 0f);
            }
        }

        void Update()
        {
            if (!panel) return;
            float udt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;

            transition = Mathf.Clamp01(transition + udt * 5.2f);
            group.alpha = transition;
            if (Current != Page.Run && Current != Page.Intro && Current != Page.Main)
                panel.anchoredPosition = Vector2.left * (44f * Mathf.Pow(1f - transition, 3f));

            AnimateMainMenuScene(t, udt);

            if (showcaseModelRt)
            {
                float bob = Mathf.Sin(t * 2.2f) * 8f;
                showcaseModelRt.anchoredPosition = new Vector2(showcaseModelRt.anchoredPosition.x, showcaseBaseY + bob);
            }

            if (Current != Page.Run) return;

            var r = game.runner;
            float spd = r.SpeedMs;
            float massKg = r.MassKg;
            float pNs = r.MomentumNs;
            float ekKJ = r.KineticEnergyKJ;
            float gMs2 = game.city ? game.city.SectorGravityMs2 : 9.81f;

            speed.SetText("VEL {0:1} m/s", spd);
            speed.color = spd > 13f ? Art.Signal : spd > 8.5f ? Purple : White;

            physicsReadout.SetText("m {0:0} kg   |   p {1:0} N·s   |   Ek {2:1} kJ   |   g {3:2}", massKg, pNs, ekKJ, gMs2);
            physicsReadout.color = r.core.Anchored ? Art.Signal : (ekKJ >= 2.4f ? Art.NeonLavender : Muted);

            health.SetText("CORE {0} / 3", r.Integrity);
            health.color = r.Integrity <= 1 ? Art.Signal : White;
            gap.SetText("CHASER {0:1} m", Mathf.Max(0, game.director.Gap));
            gap.color = game.director.Gap < 4 ? Art.Signal : White;
            loadout.text = r.combat.kit[game.weapon].Name.ToUpperInvariant();

            if (hudWeaponIcon && game.sprites && game.sprites.weapons != null && game.weapon < game.sprites.weapons.Length)
                hudWeaponIcon.sprite = game.sprites.weapons[game.weapon];

            if (sandyOverlayGroup)
            {
                float blend = game.fx ? game.fx.SandevistanBlend : 0f;
                float pulse = 0.84f + 0.16f * Mathf.Sin(t * 12f);
                sandyOverlayGroup.alpha = blend * pulse;
            }

            float x = game.Distance;
            bool inSandy = game.clock && game.clock.Slow;
            prompt.text = inSandy
                ? "SANDEVISTAN 0.12x WORLD  //  You move 100%+  |  Click Purple Platform"
                : x < 8 ? "A/D Move  |  Space Jump  |  C Dash  |  Shift Sandevistan"
                : x < 16 ? "TAB Curve Catapult (v_max / a_max)  |  S Slide  |  F Melee"
                : x < 34 ? "Glass needs Ek >= 2.4 kJ  |  Shoot barrels  |  5 Tether"
                : x < 48 ? "Ride Magnetic Rail  |  4 Anchor (720 kg) explosive derail"
                : x < 72 ? "TAB bend Curve Elevator  |  Wall-run & Wall-kick"
                : "Reach extraction at 108 m";

            for (int i = 0; i < 6; i++)
            {
                bool live = r.core.Live(i);
                cooldowns[i].rectTransform.localScale = new Vector3(r.core.Charge(i), 1, 1);
                cooldowns[i].color = live ? Art.Signal : i == game.implant ? Purple : White;
                if (implantIcons[i])
                    implantIcons[i].color = live ? Art.Signal : i == game.implant ? Purple : Muted;
            }
            energy.rectTransform.localScale = new Vector3(r.core.Energy / 100f, 1, 1);
            if (Mouse.current != null) PlaceCrosshair(Mouse.current.position.ReadValue());
        }

        public void PlaceCrosshair(Vector2 screenPoint)
        {
            if (cross && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                panel, screenPoint, null, out var point)) cross.localPosition = point;
        }
    }
}
