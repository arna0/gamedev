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
    /// Authentic Vector/Limbo Animated Main Menu + 1-2 Implant Tactical Loadout + High-Speed Flow HUD:
    /// - Animates MainMenuKeyArt.jpg with live patrolling Tactical Enforcer NPC, cruising Sniper Drone + crimson
    ///   scanner beam, blinking tower/crane aviation beacons, gantry rain-splashes, diagonal rain, drifting mist,
    ///   gliding neon-purple monorail light, sweeping searchlight, and runner visor glint/embers (ZERO ghosted text!)
    /// - Enforces equipping ONLY 1 or 2 chosen cyberware implants (Slot 1 [SHIFT/1] & optional Slot 2 [E/2])
    /// - Clean HUD showing your 1-2 active implants, SI physics telemetry, Parkour Flow Chain, and high-speed wind lines!
    /// </summary>
    public sealed partial class UIManager : MonoBehaviour
    {
        public enum Page { Main, Intro, Film, Chapters, Sectors, Implants, Arsenal, Settings, Run, Pause, Result, Exit }
        public Page Current { get; private set; }
        public string result;

        EscapeGame game;
        int inspectImplant;
        RectTransform canvas, panel, cross, curvePanel;
        RectTransform introTopBar, introBotBar, introKeyArtRt, showcaseModelRt;
        CanvasGroup group, sandyOverlayGroup, introKeyArtGroup, speedLinesGroup;

        // Animated Main Menu live overlay elements (NPCs, Drone, Beacons, Splashes, Rain, Mist, Monorail)
        RectTransform keyArtRt, mistARt, mistBRt, monorailStreakRt, searchlightRt, runnerVisorRt;
        Image runnerVisorImg, menuNpcImg, menuDroneImg, menuDroneLaser;
        RectTransform menuNpcRt, menuDroneRt, menuDroneLaserRt;
        readonly Image[] menuBeacons = new Image[3];
        readonly RectTransform[] menuSplashes = new RectTransform[6];
        readonly float[] menuSplashPhase = new float[6];
        readonly RectTransform[] menuRain = new RectTransform[32];
        readonly float[] menuRainSpeed = new float[32];
        readonly Vector2[] menuRainPos = new Vector2[32];
        readonly RectTransform[] menuSparks = new RectTransform[10];
        readonly float[] menuSparkPhase = new float[10];
        TMP_Text menuStatusRight;

        // Gameplay HUD elements (1-2 Equipped Implant Slots + Flow + SI Physics Telemetry + Fall Advisory)
        TMP_Text angleCaption, peakCaption;
        TMP_Text speed, physicsReadout, health, loadout, gap, prompt, flowBadge, fallWarning, curveTitle, curveValues;
        TMP_Text curveAction, focusData, focusAction, bannerText;
        RectTransform focusPanel;
        Image meterFill, meterTarget;
        bool syncing;
        Button helpButton;
        int displayedWeapon = -1;
        Slider curveTimeSlider, curvePeakSlider;
        readonly Image[] curveDots = new Image[17];
        Image hudWeaponIcon;
        readonly Image[] slotCooldowns = new Image[2];
        readonly Image[] slotIcons = new Image[2];
        readonly TMP_Text[] slotNames = new TMP_Text[2];
        readonly RectTransform[] slotRoots = new RectTransform[2];
        Image energy;
        float transition, showcaseBaseY;
        bool hasAnimatedMenu;
        int lastFlowChain = -1;
        string lastFlowTrick = "";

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
        static Color PanelBg => new(0.025f, 0.025f, 0.038f, 0.94f);
        static Color CardBg => new(0.055f, 0.062f, 0.088f, 0.95f);
        static Color ShowcaseBg => new(0.032f, 0.024f, 0.052f, 0.94f);
        static Color Hairline => new(0.76f, 0.28f, 1.0f, 0.42f);

        public void Init(EscapeGame owner)
        {
            game = owner;
            inspectImplant = game.implantA;
            var go = new GameObject("Display", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = (RectTransform)go.transform;
            canvas.SetParent(transform, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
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

        void ActionButton(Transform parent, string caption, float x, float y, float w, float h, Color bgCol, Color borderCol, Action onClick)
        {
            var bg = Band(parent, x, y, w, h, bgCol);
            bg.raycastTarget = true;
            Band(parent, x, y, w, 2, borderCol);
            Band(parent, x, y + h - 2, w, 2, borderCol);
            var txt = CreatePanelLabel(parent, caption, x, y, w, h, 18, White, true);
            txt.alignment = TextAlignmentOptions.Midline;
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() =>
            {
                if (game && game.audioFx) game.audioFx.PlayUI();
                onClick();
            });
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
                Band(panel, xPos - 18f, y + 18f, 5f, 20f, Purple);
        }

        void DrawAnimatedKeyArtBackdrop(bool darkenForSubmenu)
        {
            hasAnimatedMenu = true;
            var v = game ? game.sprites : null;
            var art = game && game.fx ? game.fx.art : null;

            // 1. Subtle Ken-Burns animated MainMenuKeyArt.jpg
            if (v && v.mainMenuKeyArt)
            {
                Color grade = darkenForSubmenu
                    ? new Color(0.45f, 0.43f, 0.55f, 1f)
                    : new Color(0.92f, 0.89f, 0.98f, 1f);
                var img = SpriteImage(panel, "AnimatedKeyArt", v.mainMenuKeyArt, -32, -18, 1984, 1116, grade, false);
                keyArtRt = img.rectTransform;
                keyArtRt.pivot = new Vector2(0.5f, 0.5f);
                keyArtRt.anchorMin = keyArtRt.anchorMax = new Vector2(0.5f, 0.5f);
                keyArtRt.anchoredPosition = Vector2.zero;
            }

            // 2. Sweeping atmospheric searchlight over the distant skyscrapers
            if (art && art.beam)
            {
                var beam = SpriteImage(panel, "MenuSearchlight", art.beam, 1160, 140, 260, 760,
                    new Color(0.84f, 0.72f, 1f, darkenForSubmenu ? 0.05f : 0.14f), false);
                searchlightRt = beam.rectTransform;
                searchlightRt.pivot = new Vector2(0.5f, 0f);
            }

            // 3. Gliding glowing neon-purple monorail train streak right along the elevated rail track!
            var rail = Band(panel, 960, 480, 240, 7, new Color(0.84f, 0.44f, 1f, darkenForSubmenu ? 0.30f : 0.85f));
            monorailStreakRt = rail.rectTransform;
            monorailStreakRt.localRotation = Quaternion.Euler(0f, 0f, 10.8f);

            // 4. LIVE ANIMATED NPCs IN THE MAIN MENU SCENE!
            // 4A. Patrolling Tactical Enforcer silhouette sprinting across the distant mid-right rooftop!
            if (v && v.enforcerSprint != null && v.enforcerSprint.Length > 0)
            {
                menuNpcImg = SpriteImage(panel, "MenuPatrolNPC", v.enforcerSprint[0], 1190, 560, 62, 74,
                    new Color(0.05f, 0.06f, 0.09f, darkenForSubmenu ? 0.38f : 0.92f), true);
                menuNpcRt = menuNpcImg.rectTransform;
            }

            // 4B. Cruising Sniper Drone silhouette scanning the misty skyline with a red laser sight!
            if (v && v.sniperDrone != null && v.sniperDrone.Length > 0)
            {
                menuDroneLaser = Band(panel, 1280, 210, 4, 240, new Color(1f, 0.18f, 0.34f, darkenForSubmenu ? 0.16f : 0.46f));
                menuDroneLaserRt = menuDroneLaser.rectTransform;
                menuDroneLaserRt.pivot = new Vector2(0.5f, 1f);

                menuDroneImg = SpriteImage(panel, "MenuPatrolDrone", v.sniperDrone[0], 1250, 180, 78, 42,
                    new Color(0.06f, 0.06f, 0.10f, darkenForSubmenu ? 0.38f : 0.92f), true);
                menuDroneRt = menuDroneImg.rectTransform;
            }

            // 4C. Blinking crimson aviation warning beacons atop the skyline cranes & radio mast!
            Vector2[] beaconPos = { new(1734, 86), new(1266, 216), new(1774, 434) };
            for (int i = 0; i < menuBeacons.Length; i++)
            {
                menuBeacons[i] = art && art.glow
                    ? SpriteImage(panel, "MenuBeacon_" + i, art.glow, beaconPos[i].x, beaconPos[i].y, 26, 26, Art.Signal, false)
                    : Band(panel, beaconPos[i].x, beaconPos[i].y, 8, 8, Art.Signal);
            }

            // 5. Drifting volumetric mist layers & pulsing visor glint on the Hooded Runner
            if (art && art.glow)
            {
                mistARt = SpriteImage(panel, "MenuMistA", art.glow, 480, 420, 1280, 460,
                    new Color(0.76f, 0.72f, 0.86f, darkenForSubmenu ? 0.07f : 0.17f), false).rectTransform;
                mistBRt = SpriteImage(panel, "MenuMistB", art.glow, 900, 560, 1180, 420,
                    new Color(0.68f, 0.54f, 0.88f, darkenForSubmenu ? 0.06f : 0.14f), false).rectTransform;

                runnerVisorImg = SpriteImage(panel, "RunnerVisorGlint", art.glow, 756, 294, 24, 24,
                    new Color(0.84f, 0.34f, 1f, 0.85f), false);
                runnerVisorRt = runnerVisorImg.rectTransform;
            }

            // 6. Rain splash droplets popping right along the steel gantry platform beneath the runner's boots!
            for (int i = 0; i < menuSplashes.Length; i++)
            {
                var sp = Band(panel, 580 + i * 44, 472, 12, 3, new Color(0.88f, 0.82f, 1f, 0.55f));
                menuSplashes[i] = sp.rectTransform;
                menuSplashPhase[i] = i / (float)menuSplashes.Length;
            }

            // 7. Rising neon-purple embers drifting off the steel gantry
            for (int i = 0; i < menuSparks.Length; i++)
            {
                var sp = Band(panel, 680 + i * 16, 400, 4, 4, new Color(0.82f, 0.36f, 1f, 0.72f));
                menuSparks[i] = sp.rectTransform;
                menuSparkPhase[i] = i / (float)menuSparks.Length;
            }

            // 8. Live diagonal cyberpunk rain streaks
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

            // 9. Clean, sleek translucent UI chrome (artwork is now 100% text-free — zero solid matte boxes needed!)
            // Subtle dark left gradient behind menu typography so steel scaffolding & cables shine through cleanly!
            Band(panel, 0, 0, 420, 900, new Color(0.010f, 0.010f, 0.016f, 0.35f));

            // Sleek translucent top-right tactical HUD pill
            Band(panel, 1340, 24, 546, 52, new Color(0.024f, 0.026f, 0.042f, 0.78f));
            Band(panel, 1340, 24, 546, 2, Purple);
            menuStatusRight = Label("", 1350, 26, 522, 48, 17, White, true, TextAlignmentOptions.MidlineRight);

            // Subtle translucent dark-glass backdrop under the 4 bottom cards (lets lower city haze breathe through!)
            Band(panel, 0, 904, 1920, 176, new Color(0.012f, 0.012f, 0.020f, 0.72f));
        }

        void DrawBottomCard(float x, float w, string header, string body)
        {
            const float y = 922f, h = 132f;
            Band(panel, x, y, w, h, CardBg);
            Band(panel, x, y, w, 2, new Color(0.76f, 0.28f, 1f, 0.55f));
            Band(panel, x, y + h - 1, w, 1, new Color(0.55f, 0.56f, 0.65f, 0.28f));
            Band(panel, x, y, 1, h, new Color(0.55f, 0.56f, 0.65f, 0.28f));
            Band(panel, x + w - 1, y, 1, h, new Color(0.55f, 0.56f, 0.65f, 0.28f));

            Label(header, x + 22, y + 12, w - 44, 30, 19, White, true);
            WrappedLabel(panel, body, x + 22, y + 46, w - 44, 78, 15, Muted, false);
        }

        void DrawModelShowcase(Sprite modelSprite, string codeLabel, string title, string subtitle, string detailText, bool showImplantButtons = false)
        {
            const float bx = 640f, by = 122f, bw = 1190f, bh = 720f;
            Band(panel, bx, by, bw, bh, ShowcaseBg);
            Band(panel, bx, by, bw, 3, Purple);
            Band(panel, bx, by + bh - 2, bw, 2, Hairline);
            Band(panel, bx, by, 2, bh, Hairline);
            Band(panel, bx + bw - 2, by, 2, bh, Hairline);

            Label(codeLabel, bx + 48, by + 26, bw - 96, 32, 19, Purple, true);
            Label(title.ToUpperInvariant(), bx + 48, by + 62, bw - 96, 50, 38, White, true);
            Label(subtitle, bx + 48, by + 114, bw - 96, 28, 18, Muted);

            float artH = showImplantButtons ? 340f : 386f;
            Band(panel, bx + 48, by + 160, bw - 96, artH, new Color(0.015f, 0.012f, 0.028f, 0.88f));
            Band(panel, bx + 48, by + 160 + artH * 0.5f, bw - 96, 1, new Color(0.76f, 0.26f, 1f, 0.20f));
            Band(panel, bx + bw * 0.5f, by + 160, 1, artH, new Color(0.76f, 0.26f, 1f, 0.20f));

            if (modelSprite)
            {
                var holder = Rect(panel, "ModelFloat", bx + 110, by + 178, bw - 220, artH - 36f);
                showcaseModelRt = holder;
                showcaseBaseY = -(by + 178);
                SpriteImage(holder, "ModelGlow", modelSprite, 4, 4, bw - 228, artH - 44f, new Color(0.76f, 0.26f, 1f, 0.34f), true);
                SpriteImage(holder, "ModelArt", modelSprite, 0, 0, bw - 220, artH - 36f, White, true);
            }

            WrappedLabel(panel, detailText, bx + 48, by + 174 + artH, bw - 96, 98, 20, White, false);

            if (showImplantButtons)
            {
                float btnY = by + bh - 82f;
                bool isA = game.implantA == inspectImplant;
                bool isB = game.implantB == inspectImplant;
                ActionButton(panel, isA ? "EQUIPPED IN SLOT 1  [SHIFT / 1]" : "EQUIP TO SLOT 1  [SHIFT / 1]",
                    bx + 48, btnY, 520, 56,
                    isA ? new Color(0.32f, 0.10f, 0.46f, 0.95f) : new Color(0.08f, 0.06f, 0.14f, 0.95f),
                    isA ? Art.NeonLavender : Purple,
                    () => { game.EquipSlotA(inspectImplant); Show(Page.Implants); });

                string labelB = isB ? "UNEQUIP SLOT 2  (RUN 1 IMPLANT)" : isA ? "ALREADY IN SLOT 1" : "EQUIP TO SLOT 2  [E / 2]";
                ActionButton(panel, labelB,
                    bx + 592, btnY, 550, 56,
                    isB ? new Color(0.42f, 0.08f, 0.22f, 0.95f) : new Color(0.08f, 0.06f, 0.14f, 0.95f),
                    isB ? Art.Signal : Hairline,
                    () => { game.EquipSlotB(inspectImplant); Show(Page.Implants); });
            }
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
            if (introKeyArtGroup) introKeyArtGroup.alpha = Mathf.Clamp01(keyArtFade01);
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
            menuNpcRt = menuDroneRt = menuDroneLaserRt = null;
            menuNpcImg = menuDroneImg = menuDroneLaser = runnerVisorImg = null;
            showcaseModelRt = introTopBar = introBotBar = introKeyArtRt = null;
            sandyOverlayGroup = introKeyArtGroup = speedLinesGroup = null;
            menuStatusRight = flowBadge = fallWarning = null;

            Current = page;
            panel = Rect(canvas, page.ToString(), 0, 0, 1920, 1080);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            group = panel.gameObject.AddComponent<CanvasGroup>();
            transition = page == Page.Run || page == Page.Intro ? 1f : 0f;
            Cursor.visible = page != Page.Run && page != Page.Intro;

            if (page == Page.Film) { transition=1; Cursor.visible=false; return; }
            if (page == Page.Run) { displayedWeapon = lastFlowChain = -1; Hud(); return; }
            if (page == Page.Intro) { BuildIntroOverlay(); return; }

            bool useKeyArt = page == Page.Chapters || page == Page.Main || page == Page.Sectors || page == Page.Implants || page == Page.Arsenal || page == Page.Settings;
            if (useKeyArt) DrawAnimatedKeyArtBackdrop(page != Page.Main);
            else
            {
                Band(panel, 0, 0, 1920, 1080, new Color(0.012f, 0.012f, 0.020f, 0.74f));
                Band(panel, 0, 0, 560, 1080, PanelBg);
                Band(panel, 560, 0, 2, 1080, Hairline);
            }

            if (page == Page.Main)
            {
                Label("KINETIC", 62, 54, 410, 96, 92, White, true);
                Label("// STEAL THE SPINE. REWRITE MOTION.", 66, 146, 380, 34, 17, Muted, true);
                Band(panel, 66, 188, 96, 4, Purple);
                Band(panel, 168, 188, 38, 4, Art.Signal);

                Link(game.Unlocked==0 ? "STORY   /   BEGIN" : $"CONTINUE   /   0{game.Unlocked+1}",242,()=>game.StartMission(game.Unlocked),true,32);
                Link("CHAPTERS",308,()=>Show(Page.Chapters),false,28);
                Link("FULL RUN   /   640 m",374,()=>game.StartRun(false),false,28);
                Link("PRACTICE",440,()=>game.StartRun(true),false,28);
                Link("SECTORS & GRAVITY",506,()=>Show(Page.Sectors),false,28);
                Link("NEURAL IMPLANTS",572,()=>{ inspectImplant=game.implantA; Show(Page.Implants); },false,28);
                Link("ARSENAL",638,()=>Show(Page.Arsenal),false,28);
                Link("SETTINGS",704,()=>Show(Page.Settings),false,28);
                Link("REFLEX TRAINING",770,game.StartTraining,false,28);
                Link("QUIT",836,Quit,false,28);

                string impAName = game.runner.core.modules[game.implantA].Name.ToUpperInvariant();
                string impBName = game.implantB >= 0 ? game.runner.core.modules[game.implantB].Name.ToUpperInvariant() : "NONE (1-SLOT)";

                float cardW = 436f, gapX = 24f;
                DrawBottomCard(48f, cardW, "LOCATIONS //",
                    $"{shortDistricts[game.sector]}\nField {game.city.SectorGravityMs2:0.0} m/s²    /    Suit {game.city.SectorGravityMs2*KineticRunner.Gravity:0.0} m/s²");
                DrawBottomCard(48f + (cardW + gapX) * 1f, cardW, "EQUIPPED IMPLANTS (1-2) //",
                    $"SLOT 1 [SHIFT]: {impAName}\nSLOT 2 [E]: {impBName}");
                DrawBottomCard(48f + (cardW + gapX) * 2f, cardW, "WEAPONS //",
                    $"ACTIVE: {game.runner.combat.kit[game.weapon].Name.ToUpperInvariant()}\nRECOIL IMPULSE ({game.runner.combat.kit[game.weapon].RecoilMomentumNs:0} N·s)");
                DrawBottomCard(48f + (cardW + gapX) * 3f, cardW, "PARKOUR FLOW //",
                    "SPEED VAULT • SLIDE-LAUNCH • BREAK-FALL ROLL\nWALL-KICK • MANTLE • TAB CURVE EDITOR");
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
                case Page.Chapters:
                    ChapterList();
                    break;
                case Page.Sectors:
                    for (int i = 0; i < 3; i++)
                    {
                        int index = i;
                        Link(districts[i], 274 + i * 82, () => { game.sector = index; game.ResetStage(false); Show(Page.Sectors); }, index == game.sector, 24);
                    }
                    WrappedLabel(panel, "The suit multiplies field gravity by 3.1. Higher gravity shortens your flight at the same speed.\n\nSteal the spine and reach the beacon 640 m away.",
                        66, 560, 420, 240, 20, Muted);
                    break;

                case Page.Implants:
                    string slotSummary = $"SLOT 1 [SHIFT]: {game.runner.core.modules[game.implantA].Name}\n" +
                                         $"SLOT 2 [E]: {(game.implantB >= 0 ? game.runner.core.modules[game.implantB].Name : "EMPTY (Optional)")}";
                    WrappedLabel(panel, "Equip ONLY 1 or 2 implants for your run:\n" + slotSummary, 66, 194, 430, 88, 17, Purple, true);
                    for (int i = 0; i < 6; i++)
                    {
                        int index = i;
                        string tag = i == game.implantA ? " [1]" : (i == game.implantB ? " [2]" : "");
                        bool equipped = i == game.implantA || i == game.implantB;
                        Link(game.runner.core.modules[i].Name + tag, 306 + i * 74,
                            () => { inspectImplant = index; Show(page); }, i == inspectImplant || equipped, 25);
                    }
                    var mod = game.runner.core.modules[inspectImplant];
                    Sprite impSprite = (v && v.implants != null && inspectImplant < v.implants.Length) ? v.implants[inspectImplant] : null;
                    DrawModelShowcase(
                        impSprite,
                        $"HARDWARE MODULE // 0{inspectImplant + 1}",
                        mod.Name,
                        implantSubtitles[Mathf.Clamp(inspectImplant, 0, implantSubtitles.Length - 1)],
                        $"{mod.Hint}\nCOST: {mod.Cost:0}   //   COOLDOWN: {mod.Cooldown:0.0}s   //   DURATION: {mod.Duration:0.0}s",
                        true);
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
                        $"CADENCE: {weap.Recovery:0.00}s   //   IMPULSE p: {weap.RecoilMomentumNs:0} N·s   //   Δv (72 kg): {dvNormal:0.0} m/s\nFire behind you in midair to extend a jump.");
                    break;

                case Page.Settings:
                    PaceLink(page,565);
                    Link("Hints    " + (game.Guidance ? "ON" : "OFF"), 440, () => { game.Guidance = !game.Guidance; game.SaveComfort(); Show(page); }, game.Guidance, 28);
                    Link("Low FX    " + (game.ReducedFX ? "ON" : "OFF"), 502, () => { game.ReducedFX = !game.ReducedFX; game.ApplyQuality(); game.SaveComfort(); Show(page); }, game.ReducedFX, 28);
                    Link("Rain    " + (game.rain ? "ON" : "OFF"), 246, () => { game.rain = !game.rain; game.SaveComfort(); Show(page); }, game.rain, 28);
                    Link("Camera shake    " + (game.shake ? "ON" : "OFF"), 312, () => { game.shake = !game.shake; game.SaveComfort(); Show(page); }, game.shake, 28);
                    Link("Audio synth    " + (game.audioEnabled ? "ON" : "OFF"), 378, () => { game.SetAudioEnabled(!game.audioEnabled); game.SaveComfort(); Show(page); }, game.audioEnabled, 28);
                    WrappedLabel(panel,
                        "A / D           Move (manual physics forces)\n" +
                        "Space / W       Jump, rail kick, rebound on descent\n" +
                        "S / Down        Slide, hold to roll on landing\n" +
                        "C / Ctrl        Kinetic horizontal dash\n" +
                        "Shift / 1       Equipped Implant SLOT 1\n" +
                        "E / 2           Equipped Implant SLOT 2 (if equipped)\n" +
                        "Tab             Edit platform motion\n" +
                        "LMB / F / Q     Fire (recoil), Melee, Cycle weapon\n" +
                        "R   Retry    /    T   Physics    /    H   Assist    /    P   FPS",
                        66, 633, 548, 300, 18, White);
                    break;

                case Page.Pause:
                    PaceLink(page,470);
                    WrappedLabel(panel,game.Relaxed
                        ? "Relaxed gives you more time. F needs more momentum. Dodge or use G to store a bolt.\n\nPress T during play for detailed stats."
                        : "Classic uses full speed. F needs more momentum than the threat. G stores a bolt.\n\nPress T during play for detailed stats.",66,575,433,315,23,White);
                    Link("RESUME", 310, () => game.Pause(false), true, 32);
                    Link("RESTART", 390, () => game.ResetStage(true), false, 32);
                    break;

                case Page.Result:
                    if (game.Training) { TrainingResult(); break; }
                    if (game.Story && game.Won) { ChapterResult(); break; }
                    if (game.Won)
                    {
                        Label("SPINE DELIVERED    /    "+game.Rank,66,202,450,56,27,Art.SafeGreen,true);
                        string best = game.TimeResult;
                        WrappedLabel(panel,
                            $"{game.RunSeconds:0.00} sim s     /     {best}\n{game.Category}\nPeak speed     {game.PeakSpeed:0.0} m/s\nPeak energy    {game.PeakEnergy:0.0} kJ\nLongest flow    x{game.BestFlow}\nPrecision landings    {game.Precision} / 4\nAssisted launches    {game.Assisted}\nCounters    {game.reflex.Returns}\nHits    {game.Hits}     /     Retries    {game.Retries}",
                            66,288,454,440,25,White);
                        Link("RUN AGAIN [R]",760,()=>game.ResetStage(true),true,30);
                        break;
                    }
                    Label($"{Mathf.Clamp(game.Length-game.RemainingToRelay,0,game.Length):0} / {game.Length:0} m   •   {game.RunSeconds:0.00} s", 66, 220, 460, 50, 26, Purple, true);
                    WrappedLabel(panel, game.Won ? $"Spine delivered.\n{game.Retries} retries   /   Final flow x{game.runner.Chain}" : game.RetryTip,
                        66, 290, 420, 116, 24, White);
                    if (!game.Won)
                        Link($"RETRY [R]   /   {game.Checkpoint:0} m", 430, game.Retry, true, 30);
                    Link(game.Won ? "RUN AGAIN [R]" : "RESTART RUN", game.Won ? 430 : 508, () => game.ResetStage(true), game.Won, 30);
                    break;

                case Page.Exit:
                    Label("Session offline. You can close this tab.", 66, 300, 480, 60, 24, Muted);
                    break;
            }
            Link("BACK TO MENU", 954, () => game.ResetStage(false), false, 24);
        }

        void BuildIntroOverlay()
        {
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
            // High-speed wind / speed-lines framing the edges when sprinting fast or dashing!
            var windRoot = Rect(panel, "SpeedLines", 0, 0, 1920, 1080);
            speedLinesGroup = windRoot.gameObject.AddComponent<CanvasGroup>();
            speedLinesGroup.alpha = 0f;
            speedLinesGroup.blocksRaycasts = false;
            for (int i = 0; i < 8; i++)
            {
                float y = 135f + i * 108f;
                float len = 110f + (i % 3) * 65f;
                Band(windRoot, 0, y, len, 2, new Color(0.88f, 0.80f, 1f, 0.42f));
                Band(windRoot, 1920 - len, y + 36f, len, 2, new Color(0.88f, 0.80f, 1f, 0.42f));
            }

            // Full-screen pulsing Slipstream Neural Overlay Frame
            var sandyRoot = Rect(panel, "SlipstreamOverlay", 0, 0, 1920, 1080);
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
            var banner = CreatePanelLabel(sandyRoot, "// SLIPSTREAM   /   WORLD 0.12x //",
                560, 98, 800, 44, 21, Art.NeonLavender, true);
            banner.alignment = TextAlignmentOptions.Midline;

            // Top SI Physics Telemetry Bar
            Band(panel, 0, 0, 1920, 84, new Color(0.018f, 0.018f, 0.028f, 0.88f));
            Band(panel, 0, 84, 1920, 2, Hairline);

            speed = Label("", 36, 8, 236, 68, 29, White, true);
            physicsReadout = Label("", 276, 8, 608, 68, 23, White, true);
            health = Label("", 894, 8, 180, 68, 23, White, true);

            var v = game ? game.sprites : null;
            Sprite initWeapon = (v && v.weapons != null && game.weapon < v.weapons.Length) ? v.weapons[game.weapon] : null;
            hudWeaponIcon = SpriteImage(panel, "WeaponIcon", initWeapon, 1086, 17, 86, 48, Purple, true);
            loadout = Label("", 1184, 8, 380, 68, 22, White, true);
            gap = Label("", 1580, 8, 300, 68, 25, White, true, TextAlignmentOptions.MidlineRight);

            // Bottom Tactical Dock: ONLY the 1 or 2 Equipped Implants + Parkour Flow Chain!
            Band(panel, 0, 964, 1920, 116, new Color(0.018f, 0.018f, 0.028f, 0.90f));
            Band(panel, 0, 964, 1920, 2, Hairline);

            int[] slots = { game.implantA, game.implantB };
            string[] keyLabels = { "[SHIFT]", "[E]" };
            for (int s = 0; s < 2; s++)
            {
                float x = 48f + s * 350f;
                slotRoots[s] = Rect(panel, "ImplantSlot_" + s, x, 974, 326, 72);
                int idx = slots[s];
                if (idx >= 0 && idx < game.runner.core.modules.Length)
                {
                    Sprite ic = (v && v.implants != null && idx < v.implants.Length) ? v.implants[idx] : null;
                    slotIcons[s] = SpriteImage(slotRoots[s], "Icon", ic, 0, 2, 48, 58, Purple, true);
                    slotNames[s] = CreatePanelLabel(slotRoots[s], $"{keyLabels[s]}  {game.runner.core.modules[idx].Name.ToUpperInvariant()}",
                        58, 4, 266, 34, 19, White, true);
                    Band(slotRoots[s], 58, 46, 258, 8, new Color(0.16f, 0.14f, 0.22f, 0.9f));
                    slotCooldowns[s] = Band(slotRoots[s], 58, 46, 258, 8, Purple);
                }
                else
                {
                    slotIcons[s] = null;
                    slotCooldowns[s] = null;
                    slotRoots[s].gameObject.SetActive(false);
                }
            }

            energyTrack = Band(panel, 48, 1056, 676, 5, new Color(0.14f, 0.12f, 0.20f, 0.9f));
            energy = Band(panel, 48, 1056, 676, 5, Purple);

            flowBadge = Label("", 746, 982, 316, 74, 20, Purple, true, TextAlignmentOptions.Midline);
            prompt = Label("", 1062, 982, 822, 74, 24, White, true, TextAlignmentOptions.MidlineRight);
            fallWarning = Label("", 560, 892, 800, 46, 22, Art.Signal, true, TextAlignmentOptions.Midline);

            bannerText = Label("", 432, 162, 1056, 56, 26, Art.NeonLavender,true,TextAlignmentOptions.Midline);
            BuildCoaching();
            BuildGuide();
            rateLabel=Label("",36,98,450,51,22,White,true);
            rateLabel.enabled=false;
            focusPanel = Rect(panel,"Reflex",426,722,1068,200);
            Band(focusPanel,0,0,1068,200,PanelBg);
            focusStripe=Band(focusPanel,0,0,6,200,Art.Signal);
            focusAction = CreatePanelLabel(focusPanel,"",24,12,1020,62,34,White,true);
            focusData = CreatePanelLabel(focusPanel,"",24,133,1020,50,24,Muted,true);
            focusData.alignment = focusAction.alignment = TextAlignmentOptions.Midline;
            Band(focusPanel,64,96,940,10,Hairline);
            meterTarget = Band(focusPanel,64,96,940*ReflexWindow.Window/ReflexWindow.Horizon,10,Art.SafeGreen);
            meterFill = Band(focusPanel,64,85,8,32,White);
            focusPanel.gameObject.SetActive(false);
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
            curvePanel = Rect(panel, "CurveEditorOverlay", 46, 128, 440, 450);
            var bg = curvePanel.gameObject.AddComponent<Image>();
            bg.color = new Color(0.020f, 0.018f, 0.036f, 0.94f);
            Band(curvePanel, 0, 0, 440, 3, Purple);
            Band(curvePanel, 0, 448, 440, 2, Hairline);
            var assist = Band(curvePanel,18,384,404,46,CardBg);
            assist.raycastTarget = true;
            helpButton = assist.gameObject.AddComponent<Button>();
            helpButton.onClick.AddListener(game.Assist);
            var assistLabel = CreatePanelLabel(assist.transform, "H    /    ASSIST THIS LAUNCH",0,0,404,46,22,Art.NeonLavender,true);
            assistLabel.alignment = TextAlignmentOptions.Midline;
            var apply = Band(curvePanel, 18, 326, 404, 46, Purple);
            apply.raycastTarget = true;
            apply.gameObject.AddComponent<Button>().onClick.AddListener(game.ApplyCurve);
            curveAction = CreatePanelLabel(curvePanel, "", 18, 326, 404, 46, 23, White, true);
            curveAction.alignment = TextAlignmentOptions.Midline;

            curveTitle = CreatePanelLabel(curvePanel, "CURVE EDITOR // PLATFORM", 18, 12, 340, 32, 22, Purple, true);
            var closeTxt = CreatePanelLabel(curvePanel, "[X]", 375, 12, 50, 32, 18, Art.Signal, true);
            closeTxt.raycastTarget = true;
            var closeBtn = closeTxt.gameObject.AddComponent<Button>();
            closeBtn.onClick.AddListener(game.CloseCurve);

            Band(curvePanel, 18, 52, 404, 96, new Color(0.010f, 0.010f, 0.020f, 0.95f));
            for (int i = 0; i < curveDots.Length; i++)
                curveDots[i] = Band(curvePanel, 24 + i * 24f, 100, 8, 8, i == 8 ? Art.Signal : Purple);

            angleCaption=CreatePanelLabel(curvePanel, "Rise time    /    Left goes farther", 18, 158, 400, 26, 22, Muted, true);
            curveTimeSlider = CreateSlider(curvePanel, 18, 186, 404, 0.1f, 0.9f, 0.5f, val =>
            {
                if (game.selectedPlatform && !syncing)
                {
                    if(game.selectedPlatform.IsLauncher) game.selectedPlatform.SetAngle(val);
                    else game.selectedPlatform.SetMiddleKeyframe(val, curvePeakSlider.value);
                    RedrawCurvePreview(game.selectedPlatform);
                }
            });

            peakCaption=CreatePanelLabel(curvePanel, "Peak    /    Right goes higher", 18, 222, 400, 26, 22, Muted, true);
            curvePeakSlider = CreateSlider(curvePanel, 18, 250, 404, -0.4f, 1.5f, 0.9f, val =>
            {
                if (game.selectedPlatform && !syncing)
                {
                    game.selectedPlatform.SetMiddleKeyframe(curveTimeSlider.value, val);
                    RedrawCurvePreview(game.selectedPlatform);
                }
            });

            curveValues = CreatePanelLabel(curvePanel, "v_max: 0.0 m/s  |  a_max: 0.0 m/s²", 18, 286, 404, 30, 22, Art.NeonLavender, true);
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
            Band(root, 0, 0, w, 26, Color.clear).raycastTarget = true;
            Band(root, 0, 10, w, 6, new Color(0.18f, 0.14f, 0.28f, 1f));
            var handleArea = Rect(root, "HandleArea", 9, 0, w-18, 26);
            // Unity stretches the handle vertically when it binds a horizontal slider.
            var handleRt = Rect(handleArea, "Handle", 0, 0, 18, -4);
            handleRt.pivot = new Vector2(.5f,.5f);
            var handleImg = handleRt.gameObject.AddComponent<Image>();
            handleImg.color = Purple;
            handleImg.raycastTarget = true;

            var slider = root.gameObject.AddComponent<Slider>();
            // Keyboard adjustment belongs to the launcher, not the last clicked slider.
            slider.navigation=new Navigation { mode=Navigation.Mode.None };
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
            if (cross) cross.gameObject.SetActive(!show);
            if (!show) return;

            curveTitle.text = "CURVE // " + platform.label;
            syncing = true;
            bool launch=platform.IsLauncher;
            helpButton.gameObject.SetActive(launch && platform.FullPreview);
            curveTimeSlider.minValue = launch ? KineticCurvePlatform.MinAngle : .1f;
            curveTimeSlider.maxValue = launch ? KineticCurvePlatform.MaxAngle : .9f;
            curvePeakSlider.gameObject.SetActive(!launch);
            angleCaption.text=launch ? "Angle     /     Left or right" : "Rise time    /    Left goes farther";
            peakCaption.text=launch ? $"Entry {platform.EntryJ:0} J   +   Roll {platform.RecoveredJ:0} J" : "Peak    /    Right goes higher";
            curveTimeSlider.SetValueWithoutNotify(launch ? platform.Angle : platform.midTime);
            curvePeakSlider.SetValueWithoutNotify(platform.midValue);
            syncing = false;
            RedrawCurvePreview(platform);
        }

        void RedrawCurvePreview(KineticCurvePlatform platform)
        {
            if (!platform || platform.movementCurve == null) return;
            for (int i = 0; i < curveDots.Length; i++)
            {
                float t = i / (float)(curveDots.Length - 1);
                if(platform.IsLauncher)
                {
                    float a=platform.Angle*Mathf.Deg2Rad;
                    float d=t*77;
                    curveDots[i].color=platform.AimColor;
                    curveDots[i].rectTransform.anchoredPosition=new Vector2(157+d*Mathf.Cos(a),-137+d*Mathf.Sin(a));
                    continue;
                }
                curveDots[i].color=i==8 ? Art.Signal : Purple;
                float v = Mathf.Clamp(platform.movementCurve.Evaluate(t), -0.45f, 1.55f);
                float normY = Mathf.InverseLerp(-0.45f, 1.55f, v);
                float py = Mathf.Lerp(138f, 58f, normY);
                curveDots[i].rectTransform.anchoredPosition = new Vector2(24f + i * 24f, -py);
            }
            if (platform.IsLauncher)
            {
                string location=game.InFurnace ? "FURNACE" : "GAP";
                curveTitle.text=$"{location} {platform.Gap:0.#} m   /   {platform.Angle:0.0}°";
                curveValues.color=platform.AimColor;
                curveValues.text=platform.FullPreview ? $"Range {platform.Range:0.0} m    /    Gap {platform.Gap:0.#} m" :
                    $"v {platform.Speed:0.0} m/s    /    g {platform.CommittedGravity:0.00} m/s²";
                curveAction.text=platform.Wind==0 ? "Space    /    Launch" :
                    (platform.Wind>0 ? "Tailwind +1.65" : "Headwind -1.25")+" m/s²    /    Space";
            }
            else
            {
                curveAction.text = "SPACE    /    RESUME";
                curveValues.color = Art.NeonLavender;
                curveValues.text = $"Peak ~{platform.PeakVelocityMs:0.0} m/s    /    ~{platform.PeakAccelMs2:0.0} m/s²";
            }
        }

        void AnimateMainMenuScene(float t, float dt)
        {
            if (!hasAnimatedMenu) return;
            var v = game ? game.sprites : null;

            // 1. Subtle Ken-Burns camera breathe (locked cleanly so zero static text ever peeks out)
            if (keyArtRt)
            {
                float sc = 1.015f + Mathf.Sin(t * 0.38f) * 0.012f;
                keyArtRt.localScale = new Vector3(sc, sc, 1f);
                keyArtRt.anchoredPosition = new Vector2(-8f + Mathf.Sin(t * 0.28f) * 5f, Mathf.Cos(t * 0.22f) * 5f);
            }

            // 2. Sweeping skyline searchlight
            if (searchlightRt)
                searchlightRt.localRotation = Quaternion.Euler(0f, 0f, -18f + Mathf.Sin(t * 0.55f) * 26f);

            // 3. Gliding glowing neon-purple monorail light streak right along the elevated bridge
            if (monorailStreakRt)
            {
                float u = Mathf.Repeat(t * 0.22f, 1f);
                monorailStreakRt.anchoredPosition = new Vector2(Mathf.Lerp(820f, 1980f, u), -Mathf.Lerp(555f, 322f, u));
            }

            // 4. LIVE ANIMATED PATROLLING ENFORCER NPC sprinting back & forth on the distant right rooftop!
            if (menuNpcRt && menuNpcImg && v && v.enforcerSprint != null && v.enforcerSprint.Length > 0)
            {
                float cycle = Mathf.PingPong(t * 0.22f, 1f);
                float prevCycle = Mathf.PingPong((t - 0.02f) * 0.22f, 1f);
                float dir = cycle >= prevCycle ? 1f : -1f;
                float nx = Mathf.Lerp(1120f, 1525f, cycle);
                float ny = 562f + Mathf.Abs(Mathf.Sin(t * 9f)) * 4f;
                menuNpcRt.anchoredPosition = new Vector2(nx, -ny);
                menuNpcRt.localScale = new Vector3(dir, 1f, 1f);
                menuNpcImg.sprite = v.enforcerSprint[Mathf.FloorToInt(t * 10f) % v.enforcerSprint.Length];
            }

            // 5. LIVE CRUISING SNIPER DRONE patrolling the skyline with sweeping crimson scanner beam!
            if (menuDroneRt && menuDroneImg && v && v.sniperDrone != null && v.sniperDrone.Length > 0)
            {
                float u = Mathf.PingPong(t * 0.14f, 1f);
                float dx = Mathf.Lerp(940f, 1610f, u);
                float dy = 186f + Mathf.Sin(t * 1.9f) * 22f;
                menuDroneRt.anchoredPosition = new Vector2(dx, -dy);
                menuDroneRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.4f) * 5f);
                menuDroneImg.sprite = v.sniperDrone[Mathf.FloorToInt(t * 4f) % v.sniperDrone.Length];
                if (menuDroneLaserRt)
                {
                    menuDroneLaserRt.anchoredPosition = new Vector2(dx + 34f, -(dy + 34f));
                    menuDroneLaserRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.4f) * 24f);
                }
            }

            // 6. Blinking rooftop aviation beacons
            for (int i = 0; i < menuBeacons.Length; i++)
            {
                if (!menuBeacons[i]) continue;
                float blink = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 3.6f + i * 2.1f), 3f);
                menuBeacons[i].color = new Color(1f, 0.18f, 0.34f, 0.18f + blink * 0.82f);
            }

            // 7. Rain splash ripples popping along the steel gantry platform under the runner's boots
            for (int i = 0; i < menuSplashes.Length; i++)
            {
                var sp = menuSplashes[i];
                if (!sp) continue;
                sp.gameObject.SetActive(game.rain);
                if (!game.rain) continue;
                menuSplashPhase[i] = Mathf.Repeat(menuSplashPhase[i] + dt * 2.4f, 1f);
                float u = menuSplashPhase[i];
                sp.localScale = new Vector3(0.4f + u * 1.6f, 1f - u * 0.5f, 1f);
                var img = sp.GetComponent<Image>();
                if (img) img.color = new Color(0.88f, 0.84f, 1f, (1f - u) * 0.52f);
            }

            // 8. Drifting misty fog & pulsing runner visor glint
            if (mistARt) mistARt.anchoredPosition = new Vector2(420f + Mathf.Sin(t * 0.24f) * 120f, -420f);
            if (mistBRt) mistBRt.anchoredPosition = new Vector2(880f + Mathf.Cos(t * 0.19f) * 110f, -560f);
            if (runnerVisorImg)
            {
                float p = 0.45f + 0.55f * Mathf.Sin(t * 3.8f);
                runnerVisorImg.color = new Color(0.84f, 0.34f, 1f, p * 0.72f);
            }

            // 9. Rising purple sparks off the gantry
            for (int i = 0; i < menuSparks.Length; i++)
            {
                var sp = menuSparks[i];
                if (!sp) continue;
                menuSparkPhase[i] = Mathf.Repeat(menuSparkPhase[i] + dt * (0.24f + (i % 3) * 0.08f), 1f);
                float u = menuSparkPhase[i];
                sp.anchoredPosition = new Vector2(665f + u * 260f + Mathf.Sin(t * 4f + i) * 16f,
                    -(430f - u * 160f + Mathf.Cos(t * 3f + i) * 12f));
            }

            // 10. Diagonal falling rain streaks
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
                menuStatusRight.SetText("SECTOR 0{0:0} // 640 m // AUDIO: {1:0}%", (float)(game.sector + 1), game.audioEnabled ? 100f : 0f);
        }

        void Update()
        {
            if (!panel) return;
            float udt = EscapeGame.RealStep;
            float t = Time.unscaledTime;

            transition = Mathf.Clamp01(transition + udt * 5.2f);
            group.alpha = transition;
            if (Current != Page.Run && Current != Page.Intro && Current != Page.Main && Current != Page.Film)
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
            float gMs2 = -Physics2D.gravity.y * r.Body.gravityScale;

            speed.SetText("RUN {0:1} m/s", spd);
            speed.color = spd > 13f ? Art.Signal : spd > 8.5f ? Purple : White;

            float x = game.Distance;
            physicsReadout.color = game.ShowTelemetry ? White : Muted;
            if (game.clock.Slow || game.Editing || game.ShowTelemetry)
                physicsReadout.SetText("E {0:0} J   /   g_field {1:2} m/s²   /   p {2:0} N·s",ekKJ*1000,-Physics2D.gravity.y,pNs);
            else if (Mathf.Abs(x-game.GlassX)<6f || Mathf.Abs(x-91.5f)<5f || Mathf.Abs(x-123.5f)<5f)
            {
                float needed = x < 60 ? 2.4f : 5f;
                physicsReadout.SetText("IMPACT   {0:1} / {1:1} kJ", ekKJ, needed);
                physicsReadout.color = ekKJ >= needed ? Art.SafeGreen : Art.Signal;
            }
            else
            {
                physicsReadout.color = Muted;
                if (r.GetDashState()==DashState.Cooling) physicsReadout.SetText("Dash in {0:1} s",r.DashRemaining);
                else physicsReadout.text=r.DashHint;
            }

            if (fallWarning)
            {
                float fallKJ = r.FallImpactKJ;
                if (fallKJ >= 2.0f)
                    fallWarning.SetText("HOLD S TO ROLL   /   Recover {0:1} kJ", fallKJ * KineticRunner.RollEfficiency);
                else if (game.clock && game.clock.Slow)
                    fallWarning.SetText("RECOIL {0:1} m/s   /   GRAVITY {1:2} m/s²   /   FREE FLIGHT ESTIMATE",
                        r.combat.kit[game.weapon].RecoilMomentumNs / Mathf.Max(10f, massKg), gMs2);
                else
                    fallWarning.text = "";
                fallWarning.color = fallKJ >= 2.0f ? Art.Signal : Art.NeonLavender;
            }

            health.SetText("CORE {0} / 3", r.Integrity);
            health.color = r.Integrity <= 1 ? Art.Signal : White;
            if (game.Training) gap.SetText("MISSES   {0}",game.Misses);
            else if (game.Level==0 && game.InRoom) gap.SetText("BEDS   {0} / 3",game.WardLamps);
            else if (game.Level==3 && game.InRoom && game.Distance<EscapeGame.SignalX)
            {
                float lead=game.Distance-game.TrainX;
                gap.SetText(lead>=0 ? "LEAD   {0:1} m" : "BEHIND   {0:1} m",Mathf.Abs(lead));
            }
            else if (game.Level==4) gap.SetText("BLACKOUT   {0:1} m",Mathf.Max(0,game.SafetyMargin));
            else if (game.InRoom && game.Level!=4) gap.text=game.Room.Name.ToUpperInvariant();
            else if (game.Level==0) gap.text="TRAINING";
            else if (game.Practice) gap.text = "PRACTICE";
            else if (game.director.Inbound) gap.text = "INBOUND";
            else if (!game.Pursuit) gap.text = "UNDETECTED";
            else if (game.director.chaser.Dead) gap.text = "HUNTER DOWN";
            else gap.SetText("HUNTER {0:1} m", Mathf.Abs(game.director.Gap));
            gap.color = (game.Level==4 ? game.SafetyMargin<9f : game.director.Gap<4.5f) ? Art.Signal : White;
            if (displayedWeapon != game.weapon)
            {
                displayedWeapon = game.weapon;
                loadout.text = r.combat.kit[game.weapon].Name.ToUpperInvariant();
            }

            if (hudWeaponIcon && game.sprites && game.sprites.weapons != null && game.weapon < game.sprites.weapons.Length)
                hudWeaponIcon.sprite = game.sprites.weapons[game.weapon];

            if (speedLinesGroup && game.fx)
                speedLinesGroup.alpha = game.fx.SpeedLineAlpha * (0.75f + 0.25f * Mathf.Sin(t * 24f));

            if (sandyOverlayGroup)
            {
                float blend = game.fx ? game.fx.SlipstreamBlend : 0f;
                float pulse = 0.84f + 0.16f * Mathf.Sin(t * 12f);
                sandyOverlayGroup.alpha = blend * pulse;
            }

            if (flowBadge)
            {
                if (r.Chain != lastFlowChain || r.LastTrick != lastFlowTrick)
                {
                    lastFlowChain = r.Chain;
                    lastFlowTrick = r.LastTrick;
                    flowBadge.text = r.Chain > 0 ? $"FLOW x{r.Chain}  //  {r.LastTrick}" : "";
                }
                if (r.Chain > 0)
                    flowBadge.color = r.Chain >= 3 ? Art.Signal : Art.NeonLavender;
            }

            var focus = game.reflex;
            bool focusing = focus.Live && !game.Editing && !game.Ending;
            if (focusPanel.gameObject.activeSelf != focusing) focusPanel.gameObject.SetActive(focusing);
            if (focusing)
            {
                ShowFocus(focus);
                fallWarning.text = "";
            }
            bannerText.text = game.Ending ? (game.Story ? "RELAY ONLINE" : "SIGNAL SECURED    /    SPINE DELIVERED") :
                game.Editing || focusing ? "" : game.RecentCue ?? Course.Titles[game.Area];
            prompt.text=game.ResolveGuide().Text;
            for (int s = 0; s < 2; s++)
            {
                int idx = s == 0 ? game.implantA : game.implantB;
                if (idx < 0 || !slotCooldowns[s]) continue;
                bool live = r.core.Live(idx);
                slotCooldowns[s].rectTransform.localScale = new Vector3(r.core.Charge(idx), 1f, 1f);
                slotCooldowns[s].color = live ? Art.Signal : Purple;
                if (slotIcons[s]) slotIcons[s].color = live ? Art.Signal : (r.core.Charge(idx) >= 0.99f ? Art.NeonLavender : Muted);
            }
            energy.rectTransform.localScale = new Vector3(r.core.Energy / 100f, 1, 1);
            MissionHud(focusing);
            ReadableHud(focusing);
            DisplayFrameRate();
            if (Mouse.current != null) PlaceCrosshair(Mouse.current.position.ReadValue());
        }

        public void PlaceCrosshair(Vector2 screenPoint)
        {
            if (cross && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                panel, screenPoint, null, out var point)) cross.localPosition = point;
        }
    }
}
