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
    /// Darker Cyberpunk Limbo/Vector UI Manager integrating MainMenuKeyArt.jpg and
    /// all sliced Cyberware Implant (01-06) & Weapon (01-05) models from fb1226-5-extra.png.
    /// Preserves all menu pages, selections, controls, and HUD logic.
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        public enum Page { Main, Sectors, Implants, Arsenal, Settings, Run, Pause, Result, Exit }
        public Page Current { get; private set; }
        public string result;

        EscapeGame game;
        RectTransform canvas, panel, cross, curvePanel;
        CanvasGroup group;
        TMP_Text speed, gap, health, loadout, prompt, curveTitle, curveValues;
        Slider curveTimeSlider, curvePeakSlider;
        readonly Image[] curveDots = new Image[17];
        Image hudWeaponIcon;
        readonly Image[] cooldowns = new Image[6];
        readonly Image[] implantIcons = new Image[6];
        Image energy;
        float transition;

        public bool PointerOverCurvePanel => curvePanel && curvePanel.gameObject.activeSelf &&
            Mouse.current != null && RectTransformUtility.RectangleContainsScreenPoint(curvePanel, Mouse.current.position.ReadValue(), null);

        readonly string[] districts = { "01   The Floodline", "02   Civic Heights", "03   Furnace District" };
        readonly string[] implantSubtitles =
        {
            "SEGMENTED SPINE NEURAL CORE",
            "SHOULDER CAPACITOR COIL",
            "FOREARM KINETIC TURBINE",
            "HEAVY HYDRAULIC LEG-BRACE",
            "WRIST-MOUNTED MAGNETIC GRAPPLE",
            "PALM-MOUNTED DIRECTIONAL SHOCK EMITTER"
        };
        readonly string[] weaponSubtitles =
        {
            "3-ROUND HIGH-VELOCITY SIDEARM",
            "HIGH-RECOIL KINETIC SCATTERGUN",
            "ARMOR-PIERCING RAIL CARBINE",
            "DISARMING MONOMOLECULAR LASH",
            "SHOCKWAVE BREACH DETONATOR"
        };

        static Color White => new(0.96f, 0.94f, 1.0f, 1f);
        static Color Muted => new(0.68f, 0.60f, 0.78f, 0.92f);
        static Color Purple => Art.NeonPurple;
        static Color PanelBg => new(0.024f, 0.015f, 0.044f, 0.97f);
        static Color ShowcaseBg => new(0.036f, 0.020f, 0.068f, 0.92f);
        static Color Hairline => new(0.76f, 0.26f, 1.0f, 0.36f);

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
            label.raycastTarget = false;
            return label;
        }

        void Link(string caption, float y, Action onClick, bool selected = false, int size = 34)
        {
            var text = Label(caption, 86, y, 545, 64, size, selected ? White : Muted, true);
            text.gameObject.name = caption;
            text.raycastTarget = true;
            var button = text.gameObject.AddComponent<Button>();
            button.targetGraphic = text;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => onClick());
            text.gameObject.AddComponent<MenuHover>().Bind(text);
            if (selected)
            {
                Band(panel, 58, y + 19, 6, 26, Purple);
            }
        }

        void DrawMenuBackdrop(bool darkenMore)
        {
            var v = game ? game.sprites : null;
            if (v && v.mainMenuKeyArt)
            {
                // Full-bleed rooftop runner silhouette key art graded into darker neon-purple cyberpunk night tone
                Color grade = darkenMore
                    ? new Color(0.38f, 0.28f, 0.52f, 1f)
                    : new Color(0.68f, 0.54f, 0.86f, 1f);
                SpriteImage(panel, "KeyArtBackdrop", v.mainMenuKeyArt, 0, 0, 1920, 1080, grade, false);
                // Solid obsidian bottom bar (completely hides baked-in jpg bottom cards)
                Band(panel, 0, 908, 1920, 172, new Color(0.020f, 0.012f, 0.038f, 1f));
                Band(panel, 0, 908, 1920, 2, Hairline);
            }
            // Solid obsidian left column (completely hides baked-in jpg left text) + neon purple hairline
            Band(panel, 0, 0, 648, 1080, new Color(0.020f, 0.012f, 0.038f, 0.995f));
            Band(panel, 648, 0, 2, 1080, Hairline);
        }

        void DrawModelShowcase(Sprite modelSprite, string codeLabel, string title, string subtitle, string detailText)
        {
            const float bx = 780f, by = 180f, bw = 1020f, bh = 660f;
            Band(panel, bx, by, bw, bh, ShowcaseBg);
            Band(panel, bx, by, bw, 2, Purple);
            Band(panel, bx, by + bh - 2, bw, 2, Hairline);
            Band(panel, bx, by, 2, bh, Hairline);
            Band(panel, bx + bw - 2, by, 2, bh, Hairline);

            Label(codeLabel, bx + 48, by + 34, bw - 96, 36, 20, Purple, true);
            Label(title.ToUpperInvariant(), bx + 48, by + 74, bw - 96, 56, 42, White, true);
            Label(subtitle, bx + 48, by + 132, bw - 96, 32, 19, Muted);

            Band(panel, bx + 48, by + 184, bw - 96, 356, new Color(0.016f, 0.010f, 0.032f, 0.86f));
            Band(panel, bx + 48, by + 362, bw - 96, 1, new Color(0.76f, 0.26f, 1f, 0.22f));
            Band(panel, bx + bw * 0.5f, by + 184, 1, 356, new Color(0.76f, 0.26f, 1f, 0.22f));

            if (modelSprite)
            {
                SpriteImage(panel, "ModelGlow", modelSprite, bx + 114, by + 206, bw - 228, 312, new Color(0.76f, 0.26f, 1f, 0.36f), true);
                SpriteImage(panel, "ModelArt", modelSprite, bx + 110, by + 202, bw - 220, 320, White, true);
            }

            Label(detailText, bx + 48, by + 562, bw - 96, 72, 23, White);
        }

        public void Show(Page page)
        {
            if (panel) { panel.gameObject.SetActive(false); Destroy(panel.gameObject); }
            Current = page;
            panel = Rect(canvas, page.ToString(), 0, 0, 1920, 1080);
            group = panel.gameObject.AddComponent<CanvasGroup>();
            transition = page == Page.Run ? 1 : 0;
            Cursor.visible = page != Page.Run;
            if (page == Page.Run) { Hud(); return; }

            bool useKeyArt = page == Page.Main || page == Page.Sectors || page == Page.Implants || page == Page.Arsenal || page == Page.Settings;
            if (useKeyArt)
            {
                DrawMenuBackdrop(page != Page.Main);
            }
            else
            {
                Band(panel, 0, 0, 1920, 1080, new Color(0.01f, 0.016f, 0.026f, 0.72f));
                Band(panel, 0, 0, 648, 1080, PanelBg);
                Band(panel, 648, 0, 2, 1080, Hairline);
            }

            if (page == Page.Main)
            {
                Label("KINETIC", 76, 92, 540, 114, 110, White, true);
                Label("SHADOW", 76, 196, 540, 114, 110, White, true);
                Band(panel, 86, 336, 92, 5, Purple);
                Band(panel, 186, 336, 44, 5, Art.Signal);
                Link("START RUN", 412, () => game.ResetStage(true), true, 40);
                Link("SECTORS", 492, () => Show(Page.Sectors));
                Link("IMPLANTS", 564, () => Show(Page.Implants));
                Link("ARSENAL", 636, () => Show(Page.Arsenal));
                Link("SETTINGS", 708, () => Show(Page.Settings));
                Link("QUIT", 780, Quit);
                Label(districts[game.sector], 86, 968, 520, 48, 24, Purple, true);
                Label("ACTIVE WEAPON // " + game.runner.combat.kit[game.weapon].Name.ToUpperInvariant(),
                    720, 968, 620, 48, 20, Muted);
                Label("ACTIVE IMPLANT // " + game.runner.core.modules[game.implant].Name.ToUpperInvariant(),
                    1360, 968, 520, 48, 20, Muted);
                return;
            }

            string title = page switch
            {
                Page.Pause => "PAUSED",
                Page.Exit => "OFFLINE",
                Page.Result => result,
                _ => page.ToString().ToUpperInvariant()
            };
            Label(title, 80, 94, 540, 150, page == Page.Result ? 48 : 72, White, true);
            Band(panel, 86, 276, 86, 5, Purple);
            Band(panel, 180, 276, 42, 5, Art.Signal);

            var v = game ? game.sprites : null;
            switch (page)
            {
                case Page.Sectors:
                    for (int i = 0; i < 3; i++)
                    {
                        int index = i;
                        Link(districts[i], 360 + i * 86, () => { game.sector = index; game.ResetStage(false); Show(Page.Sectors); }, index == game.sector);
                    }
                    Label("Reach the extraction point 108 m away.\nEach sector shifts skyline atmosphere, gaps, and patrol cadence.",
                        86, 680, 520, 128, 24, Muted);
                    break;

                case Page.Implants:
                    Label("Select primary implant bound to E (1-6 trigger all).", 86, 308, 520, 46, 22, Muted);
                    for (int i = 0; i < 6; i++)
                    {
                        int index = i;
                        Link((i + 1) + "   " + game.runner.core.modules[i].Name, 376 + i * 72,
                            () => { game.implant = index; Show(page); }, i == game.implant, 28);
                    }
                    var mod = game.runner.core.modules[game.implant];
                    Sprite impSprite = (v && v.implants != null && game.implant < v.implants.Length) ? v.implants[game.implant] : null;
                    DrawModelShowcase(
                        impSprite,
                        $"HARDWARE MODULE // 0{game.implant + 1}",
                        mod.Name,
                        implantSubtitles[Mathf.Clamp(game.implant, 0, implantSubtitles.Length - 1)],
                        $"{mod.Hint}\nENERGY COST: {mod.Cost:0}   //   COOLDOWN: {mod.Cooldown:0.0}s   //   DURATION: {mod.Duration:0.0}s");
                    break;

                case Page.Arsenal:
                    Label("Select starting weapon (Q cycles during run).", 86, 308, 520, 46, 22, Muted);
                    for (int i = 0; i < 5; i++)
                    {
                        int index = i;
                        Link((i + 1) + "   " + game.runner.combat.kit[i].Name, 382 + i * 80,
                            () => { game.weapon = index; Show(page); }, i == game.weapon, 28);
                    }
                    var weap = game.runner.combat.kit[game.weapon];
                    Sprite wSprite = (v && v.weapons != null && game.weapon < v.weapons.Length) ? v.weapons[game.weapon] : null;
                    DrawModelShowcase(
                        wSprite,
                        $"ARSENAL UNIT // 0{game.weapon + 1}",
                        weap.Name,
                        weaponSubtitles[Mathf.Clamp(game.weapon, 0, weaponSubtitles.Length - 1)],
                        $"FIRE CADENCE: {weap.Recovery:0.00}s   //   KINETIC RECOIL: {weap.Recoil:0.0} N*s\nAim opposite your path to launch with physical recoil.");
                    break;

                case Page.Settings:
                    Link("Rain    " + (game.rain ? "ON" : "OFF"), 340, () => { game.rain = !game.rain; Show(page); }, game.rain);
                    Link("Camera shake    " + (game.shake ? "ON" : "OFF"), 416, () => { game.shake = !game.shake; Show(page); }, game.shake);
                    Label("A / D    Move left & right (physics momentum)\nSpace / W    Jump, vault, or wall-kick\nS / Down    Crouch, power-slide, or break-fall roll\nC / Ctrl    Kinetic horizontal dash\nShift / 1    SANDEVISTAN (slow time + hyper-speed + trajectories)\n2-6    Other implants  |  Tab    Live Curve Editor\nLeft Click    Fire (recoil launch)  |  F / RMB    Melee  |  Q    Weapon",
                        86, 512, 545, 390, 22, White);
                    break;

                case Page.Pause:
                    Link("RESUME", 386, () => game.Pause(false), true);
                    Link("RESTART", 472, () => game.ResetStage(true));
                    break;

                case Page.Result:
                    Label($"{Mathf.Max(0, game.Distance):0} m   /   {game.runner.Chain} moves chained", 86, 344, 530, 56, 28, Purple, true);
                    Link("RUN AGAIN", 472, () => game.ResetStage(true), true);
                    break;

                case Page.Exit:
                    Label("Session offline. You can close this tab.", 86, 364, 520, 80, 28, Muted);
                    break;
            }
            Link("BACK TO MENU", 960, () => game.ResetStage(false), false, 26);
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
            // Sleek dark violet-obsidian top bar with subtle 1px neon-purple hairline
            Band(panel, 0, 0, 1920, 82, new Color(0.020f, 0.012f, 0.038f, 0.86f));
            Band(panel, 0, 82, 1920, 2, Hairline);
            speed = Label("", 48, 10, 320, 62, 30, White, true);
            health = Label("", 380, 10, 300, 62, 26, White, true);

            var v = game ? game.sprites : null;
            Sprite initWeapon = (v && v.weapons != null && game.weapon < v.weapons.Length) ? v.weapons[game.weapon] : null;
            hudWeaponIcon = SpriteImage(panel, "WeaponIcon", initWeapon, 710, 16, 92, 50, Purple, true);
            loadout = Label("", 816, 10, 560, 62, 24, White, true);
            gap = Label("", 1460, 10, 412, 62, 27, White, true, TextAlignmentOptions.MidlineRight);

            // Sleek dark obsidian bottom bar with real mini Implant icons
            Band(panel, 0, 964, 1920, 116, new Color(0.020f, 0.012f, 0.038f, 0.88f));
            Band(panel, 0, 964, 1920, 2, Hairline);

            string[] shortNames = { "Sandy", "Phase", "Siphon", "Anchor", "Tether", "Repel" };
            for (int i = 0; i < 6; i++)
            {
                float x = 48 + i * 176;
                Sprite ic = (v && v.implants != null && i < v.implants.Length) ? v.implants[i] : null;
                implantIcons[i] = SpriteImage(panel, "ImpIcon_" + i, ic, x, 976, 36, 46, Muted, true);
                Label((i + 1) + " " + shortNames[i], x + 44, 980, 126, 38, 22, White, true);
                Band(panel, x, 1034, 154, 6, new Color(0.16f, 0.10f, 0.26f, 0.9f));
                cooldowns[i] = Band(panel, x, 1034, 154, 6, Purple);
            }

            Band(panel, 48, 1054, 1034, 5, new Color(0.14f, 0.08f, 0.22f, 0.9f));
            energy = Band(panel, 48, 1054, 1034, 5, Purple);
            prompt = Label("", 1120, 982, 752, 74, 21, White, true, TextAlignmentOptions.MidlineRight);

            BuildCurveEditorOverlay();

            // Razor-sharp tactical neon-purple crosshair
            cross = Rect(panel, "Aim", 0, 0, 0, 0);
            Band(cross, -14, -1.5f, 9, 3, Purple);
            Band(cross, 5, -1.5f, 9, 3, Purple);
            Band(cross, -1.5f, -14, 3, 9, Purple);
            Band(cross, -1.5f, 5, 3, 9, Purple);
            Band(cross, -2, -2, 4, 4, Art.Signal);
        }

        void BuildCurveEditorOverlay()
        {
            curvePanel = Rect(panel, "CurveEditorOverlay", 1450, 102, 430, 310);
            var bg = curvePanel.gameObject.AddComponent<Image>();
            bg.color = new Color(0.025f, 0.015f, 0.052f, 0.93f);
            Band(curvePanel, 0, 0, 430, 3, Purple);
            Band(curvePanel, 0, 307, 430, 2, Hairline);

            curveTitle = CreatePanelLabel(curvePanel, "CURVE EDITOR // PLATFORM", 18, 12, 310, 32, 18, Purple, true);
            var closeTxt = CreatePanelLabel(curvePanel, "[X]", 365, 12, 50, 32, 18, Art.Signal, true);
            closeTxt.raycastTarget = true;
            var closeBtn = closeTxt.gameObject.AddComponent<Button>();
            closeBtn.onClick.AddListener(() => game.SelectCurvePlatform(null));

            // Mini live AnimationCurve plot box
            Band(curvePanel, 18, 52, 394, 96, new Color(0.012f, 0.008f, 0.026f, 0.95f));
            for (int i = 0; i < curveDots.Length; i++)
            {
                curveDots[i] = Band(curvePanel, 24 + i * 23.5f, 100, 8, 8, i == 8 ? Art.Signal : Purple);
            }

            CreatePanelLabel(curvePanel, "KEY TIME (0.1 - 0.9)", 18, 158, 220, 26, 15, Muted, true);
            curveTimeSlider = CreateSlider(curvePanel, 18, 186, 394, 0.1f, 0.9f, 0.5f, val =>
            {
                if (game.selectedPlatform)
                {
                    game.selectedPlatform.SetMiddleKeyframe(val, curvePeakSlider.value);
                    RedrawCurvePreview(game.selectedPlatform);
                }
            });

            CreatePanelLabel(curvePanel, "KINETIC PEAK (-0.4 - 1.5)", 18, 222, 260, 26, 15, Muted, true);
            curvePeakSlider = CreateSlider(curvePanel, 18, 250, 394, -0.4f, 1.5f, 0.9f, val =>
            {
                if (game.selectedPlatform)
                {
                    game.selectedPlatform.SetMiddleKeyframe(curveTimeSlider.value, val);
                    RedrawCurvePreview(game.selectedPlatform);
                }
            });

            curveValues = CreatePanelLabel(curvePanel, "TAB cycles platforms  //  ESC closes", 18, 282, 394, 24, 14, Muted, false);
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
            Band(root, 0, 10, w, 6, new Color(0.18f, 0.11f, 0.30f, 1f));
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
                curveDots[i].rectTransform.anchoredPosition = new Vector2(24f + i * 23.5f, -py);
            }
            if (curveValues)
                curveValues.text = $"MID KEY: T={platform.midTime:0.00}  V={platform.midValue:0.00}  //  TAB next";
        }

        void Update()
        {
            if (!panel) return;
            transition = Mathf.Clamp01(transition + Time.unscaledDeltaTime * 5);
            group.alpha = transition;
            panel.anchoredPosition = Vector2.left * (64 * Mathf.Pow(1 - transition, 3));
            if (Current != Page.Run) return;

            var r = game.runner;
            float spd = r.Body.linearVelocity.magnitude;
            speed.SetText("VEL: {0:1} m/s", spd);
            speed.color = spd > 13f ? Art.Signal : spd > 8.5f ? Purple : White;
            health.SetText("CORE  {0} / 3", r.Integrity);
            health.color = r.Integrity <= 1 ? Art.Signal : White;
            gap.SetText("CHASER  {0:1} m", Mathf.Max(0, game.director.Gap));
            gap.color = game.director.Gap < 4 ? Art.Signal : White;
            loadout.text = r.combat.kit[game.weapon].Name.ToUpperInvariant();

            if (hudWeaponIcon && game.sprites && game.sprites.weapons != null && game.weapon < game.sprites.weapons.Length)
            {
                hudWeaponIcon.sprite = game.sprites.weapons[game.weapon];
            }

            float x = game.Distance;
            bool inSandy = game.clock && game.clock.Slow;
            prompt.text = inSandy
                ? "SANDEVISTAN ACTIVE  //  Aim recoil arc or click Purple Platform"
                : x < 8 ? "A/D Move  |  Space Jump  |  C Dash  |  Shift Sandevistan"
                : x < 16 ? "TAB Curve Catapult  |  S Slide  |  F Melee"
                : x < 34 ? "Shoot barrels  |  2 Phase glass  |  5 Tether"
                : x < 48 ? "Ride Magnetic Rail  |  4 Anchor explosive derail"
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
