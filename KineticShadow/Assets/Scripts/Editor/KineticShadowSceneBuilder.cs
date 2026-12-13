#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using KineticShadow.Animation;
using KineticShadow.Combat;
using KineticShadow.Core;
using KineticShadow.Cyberware;
using KineticShadow.FluidPhysics;
using KineticShadow.UI;
using KineticShadow.World;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace KineticShadow.EditorTools
{
    /// <summary>
    /// Complete one-click project & scene builder for KINETIC SHADOW (Unity 6 URP 2D).
    /// Creates sprites, AnimatorControllers, Biome ScriptableObjects, Prefabs, URP Post-Processing Volume,
    /// full playable silhouette level, and 1920x1080 Main Menu + GameHUD Canvas.
    /// </summary>
    public static class KineticShadowSceneBuilder
    {
        private const string SheetPath = "Assets/Art/Sprites/REFF45B007.png";
        private const string BackdropPath = "Assets/Art/UI/MainMenuBackdrop.jpg";
        private const string SolidSquarePath = "Assets/Art/Sprites/SolidWhiteSquare.png";
        private const string ScenePath = "Assets/Scenes/KineticShadow_Main.unity";

        [MenuItem("Kinetic Shadow/Setup/2. Build Complete Project & Main Scene")]
        public static string BuildEverything()
        {
            EnsureFolder("Assets/Art/Sprites");
            EnsureFolder("Assets/Art/UI");
            EnsureFolder("Assets/Art/Animations");
            EnsureFolder("Assets/Prefabs");
            EnsureFolder("Assets/Settings/Biomes");
            EnsureFolder("Assets/Scenes");

            // 1. Ensure solid white square sprite & backdrop sprite
            Sprite squareSprite = EnsureSolidSquareSprite();
            Sprite backdropSprite = ConfigureBackdropSprite();

            // 2. Slice sprite sheet and generate AnimatorControllers + .anim clips
            KineticShadowSpriteSheetSetup.ConfigureAndSliceSpriteSheet(SheetPath);
            AnimatorController playerControllerAsset = KineticShadowSpriteSheetSetup.CreatePlayerAnimatorController(
                SheetPath, "Assets/Art/Animations/PlayerRunner.controller");
            AnimatorController enforcerControllerAsset = KineticShadowSpriteSheetSetup.CreateEnforcerAnimatorController(
                SheetPath, "Assets/Art/Animations/EnforcerChaser.controller");
            Dictionary<string, Sprite> sprites = KineticShadowSpriteSheetSetup.LoadSpriteMap(SheetPath);

            // 3. Create 3 BiomeLocationData ScriptableObjects
            BiomeLocationData[] biomes = CreateBiomeAssets();

            // 4. Create Prefabs (Projectile, GlassShard, FootstepDust)
            Projectile projectilePrefab = CreateProjectilePrefab(squareSprite);
            Rigidbody2D glassShardPrefab = CreateGlassShardPrefab(squareSprite);
            GameObject dustPrefab = CreateFootstepDustPrefab(squareSprite);

            // 5. Create URP Post-Processing Profile (Bloom + Vignette)
            VolumeProfile postProfile = CreatePostProcessProfile();

            // 6. Build the main playable URP 2D scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 6a. Main Camera + URP Post-Processing + CameraFollow2D
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(1.5f, 1.8f, -10f);
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.055f, 0.067f, 0.086f, 1f);
            camObj.AddComponent<AudioListener>();

            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.renderType = CameraRenderType.Base;
            camData.volumeLayerMask = ~0;

            CameraFollow2D camFollow = camObj.AddComponent<CameraFollow2D>();

            // 6b. Global Volume
            GameObject volObj = new GameObject("Global Post-Process Volume");
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = postProfile;

            // 6c. Core Systems (TimeController + LocationManager)
            GameObject systemsObj = new GameObject("Systems");
            systemsObj.AddComponent<TimeController>();
            LocationManager locationManager = systemsObj.AddComponent<LocationManager>();
            SetSerializedObject(locationManager, so =>
            {
                SerializedProperty locProp = so.FindProperty("locations");
                if (locProp != null)
                {
                    locProp.arraySize = biomes.Length;
                    for (int i = 0; i < biomes.Length; i++)
                    {
                        locProp.GetArrayElementAtIndex(i).objectReferenceValue = biomes[i];
                    }
                }
                SetObjProp(so, "targetCamera", cam);
            });

            // 6d. Player (KineticRunner)
            GameObject playerObj = BuildPlayerRig(
                sprites,
                playerControllerAsset,
                projectilePrefab,
                dustPrefab,
                cam);
            playerObj.transform.position = new Vector3(-6f, 1.5f, 0f);

            Rigidbody2D playerRb = playerObj.GetComponent<Rigidbody2D>();
            PlayerController playerCtrl = playerObj.GetComponent<PlayerController>();
            WeaponController weaponCtrl = playerObj.GetComponent<WeaponController>();
            ImplantManager implantMgr = playerObj.GetComponent<ImplantManager>();

            SetSerializedObject(camFollow, so =>
            {
                SetObjProp(so, "target", playerObj.transform);
                SetObjProp(so, "targetRigidbody", playerRb);
            });

            // Also save FluidPhysics alternative Player prefab
            CreateFluidPlayerPrefab(sprites, playerControllerAsset, projectilePrefab, cam);

            // 6e. Monochrome Silhouette Level + Interactive Objects + Enforcers
            BuildLevelGeometry(
                squareSprite,
                sprites,
                enforcerControllerAsset,
                projectilePrefab,
                glassShardPrefab,
                playerObj.transform);

            // 6f. Minimalist 1920x1080 Canvas (Main Menu + Loadout + Locations + Settings + GameHUD)
            BuildUserInterface(
                backdropSprite,
                squareSprite,
                playerRb,
                playerCtrl,
                weaponCtrl,
                implantMgr,
                locationManager);

            // 6g. Save scene & configure Build Settings
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string summary = $"Built KINETIC SHADOW scene at {ScenePath} with {sprites.Count} sliced sprites, 3 biomes, prefabs, URP Bloom Volume, Player, Enforcers, and 1920x1080 UI.";
            Debug.Log("[KineticShadow] " + summary);
            return summary;
        }

        private static GameObject BuildPlayerRig(
            Dictionary<string, Sprite> sprites,
            AnimatorController controllerAsset,
            Projectile projectilePrefab,
            GameObject dustPrefab,
            Camera mainCam)
        {
            GameObject player = new GameObject("Player_KineticRunner");
            player.tag = "Player";

            Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.mass = 1.5f;
            rb.gravityScale = 3.2f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            BoxCollider2D col = player.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.55f, 1.05f);
            col.offset = new Vector2(0f, 0.525f);

            SpriteRenderer sr = player.AddComponent<SpriteRenderer>();
            if (sprites.TryGetValue("Idle", out Sprite idleSprite))
            {
                sr.sprite = idleSprite;
            }
            sr.color = Color.black;
            sr.sortingOrder = 10;

            player.transform.localScale = new Vector3(1.9f, 1.9f, 1f);

            Animator anim = player.AddComponent<Animator>();
            anim.runtimeAnimatorController = controllerAsset;

            // Weapon pivot & muzzle child
            GameObject weaponPivot = new GameObject("WeaponPivot");
            weaponPivot.transform.SetParent(player.transform, false);
            weaponPivot.transform.localPosition = new Vector3(0.08f, 0.34f, 0f);

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(weaponPivot.transform, false);
            muzzle.transform.localPosition = new Vector3(0.45f, 0f, 0f);

            GameObject feet = new GameObject("FeetAnchor");
            feet.transform.SetParent(player.transform, false);
            feet.transform.localPosition = new Vector3(0f, 0.02f, 0f);

            // Core traversal + dash
            PlayerController pc = player.AddComponent<PlayerController>();
            player.AddComponent<DashAbility>();

            // Weapons
            Handcannon handcannon = player.AddComponent<Handcannon>();
            SetSerializedObject(handcannon, so => SetObjProp(so, "projectilePrefab", projectilePrefab));

            GravRifle gravRifle = player.AddComponent<GravRifle>();
            SetSerializedObject(gravRifle, so => SetObjProp(so, "projectilePrefab", projectilePrefab));

            WeaponController wc = player.AddComponent<WeaponController>();
            SetSerializedObject(wc, so =>
            {
                SetObjProp(so, "aimCamera", mainCam);
                SetObjProp(so, "weaponPivot", weaponPivot.transform);
                SetObjProp(so, "muzzleTransform", muzzle.transform);
                SerializedProperty weaponsProp = so.FindProperty("weaponComponents");
                if (weaponsProp != null)
                {
                    weaponsProp.arraySize = 2;
                    weaponsProp.GetArrayElementAtIndex(0).objectReferenceValue = handcannon;
                    weaponsProp.GetArrayElementAtIndex(1).objectReferenceValue = gravRifle;
                }
            });

            // Implants
            DensityAnchor densityAnchor = player.AddComponent<DensityAnchor>();
            MomentumCapacitor momentumCapacitor = player.AddComponent<MomentumCapacitor>();
            FrictionlessChassis frictionlessChassis = player.AddComponent<FrictionlessChassis>();
            ImplantManager implantMgr = player.AddComponent<ImplantManager>();
            SetSerializedObject(implantMgr, so =>
            {
                SerializedProperty listProp = so.FindProperty("startingImplants");
                if (listProp != null)
                {
                    listProp.arraySize = 3;
                    listProp.GetArrayElementAtIndex(0).objectReferenceValue = densityAnchor;
                    listProp.GetArrayElementAtIndex(1).objectReferenceValue = momentumCapacitor;
                    listProp.GetArrayElementAtIndex(2).objectReferenceValue = frictionlessChassis;
                }
            });

            // Unified Animation Controller
            PlayerAnimationController pac = player.AddComponent<PlayerAnimationController>();
            SetSerializedObject(pac, so =>
            {
                SetObjProp(so, "playerController", pc);
                SetObjProp(so, "weaponController", wc);
                SetObjProp(so, "implantManager", implantMgr);
                SetObjProp(so, "weaponPivot", weaponPivot.transform);
                SetObjProp(so, "footstepDustPrefab", dustPrefab);
                SetObjProp(so, "feetAnchor", feet.transform);
            });

            return player;
        }

        private static void CreateFluidPlayerPrefab(
            Dictionary<string, Sprite> sprites,
            AnimatorController controllerAsset,
            Projectile projectilePrefab,
            Camera mainCam)
        {
            GameObject go = new GameObject("PlayerFluidRig");
            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.mass = 1.5f;
            rb.gravityScale = 3.2f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.55f, 1.05f);
            col.offset = new Vector2(0f, 0.525f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (sprites.TryGetValue("Idle", out Sprite idleSprite)) sr.sprite = idleSprite;
            sr.color = Color.black;
            sr.sortingOrder = 10;

            Animator anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = controllerAsset;

            PlayerKineticBody body = go.AddComponent<PlayerKineticBody>();
            PlayerFluidAnimator fluidAnim = go.AddComponent<PlayerFluidAnimator>();
            KineticWeapon kineticWeapon = go.AddComponent<KineticWeapon>();

            SetSerializedObject(fluidAnim, so => SetObjProp(so, "kineticBody", body));
            SetSerializedObject(kineticWeapon, so =>
            {
                SetObjProp(so, "playerBody", body);
                SetObjProp(so, "fluidAnimator", fluidAnim);
                SetObjProp(so, "projectilePrefab", projectilePrefab);
            });

            PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/PlayerFluidRig.prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }

        private static void BuildLevelGeometry(
            Sprite squareSprite,
            Dictionary<string, Sprite> sprites,
            AnimatorController enforcerController,
            Projectile projectilePrefab,
            Rigidbody2D glassShardPrefab,
            Transform playerTransform)
        {
            GameObject envRoot = new GameObject("Environment_Sector01");

            // Background Brutalist Skyline Silhouettes (non-colliding depth layers)
            GameObject bgRoot = new GameObject("Background_Skyline");
            bgRoot.transform.SetParent(envRoot.transform);
            Color farColor = new Color(0.11f, 0.13f, 0.17f, 1f);
            Color midColor = new Color(0.08f, 0.095f, 0.125f, 1f);

            CreateSilhouetteBlock(bgRoot.transform, "Spire_01", squareSprite, new Vector3(-12f, 4f, 0f), new Vector2(6f, 22f), farColor, -30, false);
            CreateSilhouetteBlock(bgRoot.transform, "Spire_02", squareSprite, new Vector3(-2f, 7f, 0f), new Vector2(8f, 28f), farColor, -30, false);
            CreateSilhouetteBlock(bgRoot.transform, "Spire_03", squareSprite, new Vector3(12f, 5f, 0f), new Vector2(7f, 24f), farColor, -30, false);
            CreateSilhouetteBlock(bgRoot.transform, "Spire_04", squareSprite, new Vector3(26f, 8f, 0f), new Vector2(9f, 30f), farColor, -30, false);
            CreateSilhouetteBlock(bgRoot.transform, "Bridge_Mid", squareSprite, new Vector3(8f, 3.5f, 0f), new Vector2(46f, 1.2f), midColor, -20, false);

            // Solid Black (#000000) Foreground Platforms & Wall-Jump Shaft
            GameObject fgRoot = new GameObject("Foreground_Platforms");
            fgRoot.transform.SetParent(envRoot.transform);

            CreateSilhouetteBlock(fgRoot.transform, "Rooftop_Start", squareSprite, new Vector3(-4f, -1.5f, 0f), new Vector2(18f, 3f), Color.black, 0, true);
            CreateSilhouetteBlock(fgRoot.transform, "Rooftop_Mid", squareSprite, new Vector3(14f, -1.5f, 0f), new Vector2(14f, 3f), Color.black, 0, true);
            CreateSilhouetteBlock(fgRoot.transform, "Rooftop_End", squareSprite, new Vector3(33f, -1.5f, 0f), new Vector2(18f, 3f), Color.black, 0, true);

            // Stepped parkour platforms
            CreateSilhouetteBlock(fgRoot.transform, "Platform_Step1", squareSprite, new Vector3(1.5f, 2.2f, 0f), new Vector2(4.5f, 0.6f), Color.black, 0, true);
            CreateSilhouetteBlock(fgRoot.transform, "Platform_High", squareSprite, new Vector3(12f, 5.2f, 0f), new Vector2(6.5f, 0.6f), Color.black, 0, true);

            // Wall-Jump Shaft
            CreateSilhouetteBlock(fgRoot.transform, "WallShaft_Left", squareSprite, new Vector3(-13.5f, 4.5f, 0f), new Vector2(1.4f, 12f), Color.black, 0, true);
            CreateSilhouetteBlock(fgRoot.transform, "WallShaft_Right", squareSprite, new Vector3(-8.5f, 6.0f, 0f), new Vector2(1.1f, 8.5f), Color.black, 0, true);

            // Magnetic Rail
            GameObject railObj = new GameObject("MagneticRail_Overhead");
            railObj.transform.SetParent(envRoot.transform);
            railObj.transform.position = new Vector3(19f, 5.2f, 0f);
            SpriteRenderer railSr = railObj.AddComponent<SpriteRenderer>();
            railSr.sprite = sprites.TryGetValue("Rail", out Sprite railSprite) ? railSprite : squareSprite;
            railSr.color = Color.black;
            railSr.sortingOrder = 2;
            railObj.transform.localScale = new Vector3(4.5f, 1.5f, 1f);

            BoxCollider2D railCol = railObj.AddComponent<BoxCollider2D>();
            railCol.isTrigger = true;
            railObj.AddComponent<MagneticRail>();

            // Cyan neon accent line along the magnetic rail
            CreateSilhouetteBlock(railObj.transform, "Rail_CyanAccent", squareSprite, new Vector3(0f, 0.08f, 0f), new Vector2(1.45f, 0.04f), new Color(0f, 0.941f, 1f, 1f), 3, false);

            // Breakable Glass Walls (2)
            CreateBreakableGlass(envRoot.transform, "BreakableGlass_01", sprites, squareSprite, new Vector3(8.5f, 1.6f, 0f), glassShardPrefab);
            CreateBreakableGlass(envRoot.transform, "BreakableGlass_02", sprites, squareSprite, new Vector3(26.5f, 1.6f, 0f), glassShardPrefab);

            // Kinetic Lift & Kinetic Catapult
            CreateKineticObject(envRoot.transform, "KineticLift_01", sprites, "Lift_Idle", new Vector3(5.2f, 0.45f, 0f), KineticObjectKind.KineticLift);
            CreateKineticObject(envRoot.transform, "KineticCatapult_01", sprites, "Catapult_Reset", new Vector3(21.5f, 0.25f, 0f), KineticObjectKind.KineticCatapult);

            // Dynamic Physics Crates
            CreateDynamicCrate(envRoot.transform, "Crate_01", squareSprite, new Vector3(11.5f, 0.6f, 0f));
            CreateDynamicCrate(envRoot.transform, "Crate_02", squareSprite, new Vector3(12.8f, 0.6f, 0f));
            CreateDynamicCrate(envRoot.transform, "Crate_03", squareSprite, new Vector3(28.5f, 0.6f, 0f));

            // 2 Tactical Enforcer Chasers
            CreateEnforcer(envRoot.transform, "Enforcer_Chaser_01", sprites, enforcerController, projectilePrefab, playerTransform, new Vector3(15.5f, 0.5f, 0f));
            CreateEnforcer(envRoot.transform, "Enforcer_Chaser_02", sprites, enforcerController, projectilePrefab, playerTransform, new Vector3(31.5f, 0.5f, 0f));
        }

        private static void CreateBreakableGlass(
            Transform parent,
            string name,
            Dictionary<string, Sprite> sprites,
            Sprite fallbackSquare,
            Vector3 position,
            Rigidbody2D shardPrefab)
        {
            GameObject glass = new GameObject(name);
            glass.transform.SetParent(parent);
            glass.transform.position = position;
            glass.transform.localScale = new Vector3(1.1f, 2.8f, 1f);

            SpriteRenderer sr = glass.AddComponent<SpriteRenderer>();
            sr.sprite = sprites.TryGetValue("Wall_Intact", out Sprite wallSprite) ? wallSprite : fallbackSquare;
            sr.color = new Color(0.75f, 0.94f, 1f, 0.65f);
            sr.sortingOrder = 4;

            glass.AddComponent<BoxCollider2D>();
            BreakableGlass bg = glass.AddComponent<BreakableGlass>();
            SetSerializedObject(bg, so => SetObjProp(so, "shardPrefab", shardPrefab));
        }

        private static void CreateKineticObject(
            Transform parent,
            string name,
            Dictionary<string, Sprite> sprites,
            string spriteKey,
            Vector3 position,
            KineticObjectKind kind)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = position;
            go.transform.localScale = new Vector3(2.2f, 2.2f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (sprites.TryGetValue(spriteKey, out Sprite sp)) sr.sprite = sp;
            sr.color = Color.black;
            sr.sortingOrder = 5;

            go.AddComponent<BoxCollider2D>();
            KineticObjectAnimator koa = go.AddComponent<KineticObjectAnimator>();
            SetSerializedObject(koa, so =>
            {
                SerializedProperty kindProp = so.FindProperty("objectKind");
                if (kindProp != null) kindProp.enumValueIndex = (int)kind;
            });
        }

        private static void CreateDynamicCrate(Transform parent, string name, Sprite squareSprite, Vector3 position)
        {
            GameObject crate = new GameObject(name);
            crate.transform.SetParent(parent);
            crate.transform.position = position;
            crate.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

            SpriteRenderer sr = crate.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = Color.black;
            sr.sortingOrder = 6;

            crate.AddComponent<BoxCollider2D>();
            Rigidbody2D rb = crate.AddComponent<Rigidbody2D>();
            rb.mass = 2.0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private static void CreateEnforcer(
            Transform parent,
            string name,
            Dictionary<string, Sprite> sprites,
            AnimatorController controller,
            Projectile projectilePrefab,
            Transform playerTransform,
            Vector3 position)
        {
            GameObject enemy = new GameObject(name);
            enemy.transform.SetParent(parent);
            enemy.transform.position = position;
            enemy.transform.localScale = new Vector3(1.9f, 1.9f, 1f);

            Rigidbody2D rb = enemy.AddComponent<Rigidbody2D>();
            rb.mass = 2.0f;
            rb.gravityScale = 3.0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            BoxCollider2D col = enemy.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.55f, 1.05f);
            col.offset = new Vector2(0f, 0.525f);

            SpriteRenderer sr = enemy.AddComponent<SpriteRenderer>();
            if (sprites.TryGetValue("Patrol_Idle", out Sprite patrolSprite)) sr.sprite = patrolSprite;
            sr.color = Color.black;
            sr.sortingOrder = 9;

            Animator anim = enemy.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(enemy.transform, false);
            muzzle.transform.localPosition = new Vector3(0.4f, 0.35f, 0f);

            EnforcerAnimationController eac = enemy.AddComponent<EnforcerAnimationController>();
            SetSerializedObject(eac, so =>
            {
                SetObjProp(so, "playerTarget", playerTransform);
                SetObjProp(so, "enemyProjectilePrefab", projectilePrefab);
                SetObjProp(so, "muzzlePoint", muzzle.transform);
            });
        }

        private static void BuildUserInterface(
            Sprite backdropSprite,
            Sprite squareSprite,
            Rigidbody2D playerRb,
            PlayerController playerCtrl,
            WeaponController weaponCtrl,
            ImplantManager implantMgr,
            LocationManager locationManager)
        {
            // EventSystem
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esObj.AddComponent<InputSystemUIInputModule>();
#else
            esObj.AddComponent<StandaloneInputModule>();
#endif

            // 1920x1080 Screen Space Overlay Canvas
            GameObject canvasObj = new GameObject("KineticShadow_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Main Menu Root
            GameObject menuRoot = CreateStretchPanel(canvasObj.transform, "MainMenuRoot");

            // Full-bleed rooftop backdrop
            GameObject bgObj = CreateStretchPanel(menuRoot.transform, "MenuBackdrop");
            // Frame the skyline between the reference artwork's printed header and footer.
            RectTransform backdrop = bgObj.GetComponent<RectTransform>();
            backdrop.anchorMin = new Vector2(-0.0575f, -0.225f);
            backdrop.anchorMax = new Vector2(1.2825f, 1.115f);
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.sprite = backdropSprite;
            bgImg.preserveAspect = false;
            bgImg.color = Color.white;

            // Cover the printed menu so only the interactive buttons are visible.
            GameObject scrim = new GameObject("LeftScrim", typeof(RectTransform));
            scrim.transform.SetParent(menuRoot.transform, false);
            RectTransform scrimRt = scrim.GetComponent<RectTransform>();
            scrimRt.anchorMin = new Vector2(0f, 0f);
            scrimRt.anchorMax = new Vector2(0f, 1f);
            scrimRt.pivot = new Vector2(0f, 0.5f);
            scrimRt.sizeDelta = new Vector2(620f, 0f);
            scrimRt.anchoredPosition = Vector2.zero;
            Image scrimImg = scrim.AddComponent<Image>();
            scrimImg.color = new Color(0.02f, 0.025f, 0.035f, 1f);

            // Title block
            CreateLabel(menuRoot.transform, "Title_KINETIC", "KINETIC SHADOW", 50f, FontStyles.Bold, new Vector2(72f, -110f), new Vector2(520f, 80f), Color.white);
            CreateLabel(menuRoot.transform, "Subtitle", "// TACTICAL PHYSICS ACTION-PLATFORMER", 18f, FontStyles.Normal, new Vector2(74f, -172f), new Vector2(520f, 34f), new Color(0.6f, 0.68f, 0.76f, 0.85f));

            // Left-anchored Sliding Panels
            RectTransform mainPanel = CreateLeftPanel(menuRoot.transform, "MainMenuPanel", 520f);
            RectTransform loadoutPanel = CreateLeftPanel(menuRoot.transform, "LoadoutPanel", 520f);
            RectTransform locationsPanel = CreateLeftPanel(menuRoot.transform, "LocationsPanel", 520f);
            RectTransform settingsPanel = CreateLeftPanel(menuRoot.transform, "SettingsPanel", 520f);

            Button playBtn = CreateRawTextButton(mainPanel, "Btn_Play", "PLAY", -320f);
            Button loadoutBtn = CreateRawTextButton(mainPanel, "Btn_Loadout", "LOADOUT", -395f);
            Button locationsBtn = CreateRawTextButton(mainPanel, "Btn_Locations", "LOCATIONS", -470f);
            Button settingsBtn = CreateRawTextButton(mainPanel, "Btn_Settings", "SETTINGS", -545f);
            Button quitBtn = CreateRawTextButton(mainPanel, "Btn_Quit", "QUIT", -620f);

            // Loadout Panel (1 Weapon + 2 Implants)
            CreateLabel(loadoutPanel, "Header_Loadout", "LOADOUT // 1 WEAPON + 2 IMPLANTS", 24f, FontStyles.Bold, new Vector2(72f, -260f), new Vector2(440f, 40f), new Color(0f, 0.941f, 1f, 1f));
            Button wHandcannon = CreateRawTextButton(loadoutPanel, "Btn_Weapon_Handcannon", "[WEAPON] KINETIC HANDCANNON", -330f);
            Button wGravRifle = CreateRawTextButton(loadoutPanel, "Btn_Weapon_GravRifle", "[WEAPON] GRAV-TETHER RIFLE", -390f);
            Button iDensity = CreateRawTextButton(loadoutPanel, "Btn_Implant_Density", "[IMPLANT] DENSITY ANCHOR", -470f);
            Button iMomentum = CreateRawTextButton(loadoutPanel, "Btn_Implant_Momentum", "[IMPLANT] MOMENTUM CAPACITOR", -530f);
            Button iChassis = CreateRawTextButton(loadoutPanel, "Btn_Implant_Chassis", "[IMPLANT] FRICTIONLESS CHASSIS", -590f);
            TMP_Text summaryTmp = CreateLabel(loadoutPanel, "LoadoutSummary", "WEAPON: KINETIC HANDCANNON // IMPLANTS: DENSITY ANCHOR + MOMENTUM CAPACITOR", 15f, FontStyles.Normal, new Vector2(72f, -660f), new Vector2(440f, 48f), new Color(0.8f, 0.92f, 0.98f, 0.9f));
            Button confirmLoadoutBtn = CreateRawTextButton(loadoutPanel, "Btn_ConfirmLoadout", "> CONFIRM LOADOUT", -725f);
            Button loadoutBackBtn = CreateRawTextButton(loadoutPanel, "Btn_LoadoutBack", "< BACK", -795f);

            // Locations Panel (3 Biomes)
            CreateLabel(locationsPanel, "Header_Locations", "LOCATIONS // SELECT SECTOR", 24f, FontStyles.Bold, new Vector2(72f, -260f), new Vector2(440f, 40f), new Color(0f, 0.941f, 1f, 1f));
            Button sec1Btn = CreateRawTextButton(locationsPanel, "Btn_Sector01", "SECTOR 01: SLUMS (1.00G)", -340f);
            Button sec2Btn = CreateRawTextButton(locationsPanel, "Btn_Sector02", "SECTOR 02: CORPORATE SPIRES (0.82G)", -415f);
            Button sec3Btn = CreateRawTextButton(locationsPanel, "Btn_Sector03", "SECTOR 03: UNDERGROUND NEXUS (1.22G)", -490f);
            Button locationsBackBtn = CreateRawTextButton(locationsPanel, "Btn_LocationsBack", "< BACK", -620f);

            // Settings Panel
            CreateLabel(settingsPanel, "Header_Settings", "SETTINGS // CONTROLS", 24f, FontStyles.Bold, new Vector2(72f, -260f), new Vector2(440f, 40f), new Color(0f, 0.941f, 1f, 1f));
            CreateLabel(settingsPanel, "Controls_List", "A/D : MOVE   |   W/UP : JUMP\nE / Q : DASH   |   SPACE : TACTICAL PAUSE (5%)\nLMB : FIRE (RECOIL)   |   1/2 : SWAP WEAPON\nSHIFT (AIR) : DENSITY ANCHOR   |   F : FRICTIONLESS\nESC : MENU", 18f, FontStyles.Normal, new Vector2(72f, -340f), new Vector2(440f, 220f), new Color(0.85f, 0.9f, 0.95f, 0.9f));
            Button settingsBackBtn = CreateRawTextButton(settingsPanel, "Btn_SettingsBack", "< BACK", -620f);

            // Wire MainMenuManager
            MainMenuManager menuMgr = menuRoot.AddComponent<MainMenuManager>();
            SetSerializedObject(menuMgr, so =>
            {
                SetObjProp(so, "mainMenuPanel", mainPanel);
                SetObjProp(so, "loadoutPanel", loadoutPanel);
                SetObjProp(so, "locationsPanel", locationsPanel);
                SetObjProp(so, "settingsPanel", settingsPanel);
                SetObjProp(so, "playButton", playBtn);
                SetObjProp(so, "loadoutButton", loadoutBtn);
                SetObjProp(so, "locationsButton", locationsBtn);
                SetObjProp(so, "settingsButton", settingsBtn);
                SetObjProp(so, "quitButton", quitBtn);
                SetObjProp(so, "loadoutBackButton", loadoutBackBtn);
                SetObjProp(so, "locationsBackButton", locationsBackBtn);
                SetObjProp(so, "settingsBackButton", settingsBackBtn);
            });

            // Wire LoadoutUI
            LoadoutUI loadoutUI = loadoutPanel.gameObject.AddComponent<LoadoutUI>();
            SetSerializedObject(loadoutUI, so =>
            {
                SerializedProperty wProp = so.FindProperty("weaponOptions");
                if (wProp != null)
                {
                    wProp.arraySize = 2;
                    SetBinding(wProp.GetArrayElementAtIndex(0), "weaponId", (int)WeaponSelectionId.KineticHandcannon, "KINETIC HANDCANNON", wHandcannon);
                    SetBinding(wProp.GetArrayElementAtIndex(1), "weaponId", (int)WeaponSelectionId.GravTetherRifle, "GRAV-TETHER RIFLE", wGravRifle);
                }

                SerializedProperty iProp = so.FindProperty("implantOptions");
                if (iProp != null)
                {
                    iProp.arraySize = 3;
                    SetBinding(iProp.GetArrayElementAtIndex(0), "implantId", (int)ImplantSelectionId.DensityAnchor, "DENSITY ANCHOR", iDensity);
                    SetBinding(iProp.GetArrayElementAtIndex(1), "implantId", (int)ImplantSelectionId.MomentumCapacitor, "MOMENTUM CAPACITOR", iMomentum);
                    SetBinding(iProp.GetArrayElementAtIndex(2), "implantId", (int)ImplantSelectionId.FrictionlessChassis, "FRICTIONLESS CHASSIS", iChassis);
                }

                SetObjProp(so, "confirmLoadoutButton", confirmLoadoutBtn);
                SetObjProp(so, "selectionSummaryText", summaryTmp);
            });

            // GameHUD Root (Crosshair + Bottom-Left Velocity Readout)
            GameObject hudRoot = CreateStretchPanel(canvasObj.transform, "GameHUDRoot");

            GameObject crosshairObj = new GameObject("Crosshair", typeof(RectTransform));
            crosshairObj.transform.SetParent(hudRoot.transform, false);
            RectTransform chRt = crosshairObj.GetComponent<RectTransform>();
            chRt.sizeDelta = new Vector2(24f, 24f);
            Image chImg = crosshairObj.AddComponent<Image>();
            chImg.sprite = squareSprite;
            chImg.color = new Color(0f, 0.941f, 1f, 0.9f);
            chImg.raycastTarget = false;

            GameObject velObj = new GameObject("VelocityMeter", typeof(RectTransform));
            velObj.transform.SetParent(hudRoot.transform, false);
            RectTransform velRt = velObj.GetComponent<RectTransform>();
            velRt.anchorMin = new Vector2(0f, 0f);
            velRt.anchorMax = new Vector2(0f, 0f);
            velRt.pivot = new Vector2(0f, 0f);
            velRt.anchoredPosition = new Vector2(42f, 36f);
            velRt.sizeDelta = new Vector2(360f, 48f);
            TextMeshProUGUI velText = velObj.AddComponent<TextMeshProUGUI>();
            velText.text = "VEL: 0.0 m/s";
            velText.fontSize = 30f;
            velText.fontStyle = FontStyles.Bold;
            velText.color = Color.white;
            velText.alignment = TextAlignmentOptions.BottomLeft;
            velText.raycastTarget = false;

            GameHUD hud = hudRoot.AddComponent<GameHUD>();
            SetSerializedObject(hud, so =>
            {
                SetObjProp(so, "playerRigidbody", playerRb);
                SetObjProp(so, "hudCanvas", canvas);
                SetObjProp(so, "crosshairRect", chRt);
                SetObjProp(so, "velocityText", velText);
            });

            // GameSessionController connecting Menu <-> Live Play <-> Sectors
            GameSessionController session = canvasObj.AddComponent<GameSessionController>();
            SetSerializedObject(session, so =>
            {
                SetObjProp(so, "mainMenuRoot", menuRoot);
                SetObjProp(so, "gameHudRoot", hudRoot);
                SetObjProp(so, "mainMenuManager", menuMgr);
                SetObjProp(so, "loadoutUI", loadoutUI);
                SetObjProp(so, "locationManager", locationManager);
                SetObjProp(so, "weaponController", weaponCtrl);
                SetObjProp(so, "implantManager", implantMgr);
                SetObjProp(so, "playerController", playerCtrl);
            });

            // Persistent sector button hooks
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(sec1Btn.onClick, session.SelectSector, 0);
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(sec2Btn.onClick, session.SelectSector, 1);
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(sec3Btn.onClick, session.SelectSector, 2);
        }

        private static BiomeLocationData[] CreateBiomeAssets()
        {
            BiomeLocationData s1 = SaveBiomeAsset("Assets/Settings/Biomes/Sector01_Slums.asset",
                BiomeSectorId.Sector01_Slums, "SECTOR 01: SLUMS", 1.0f,
                new Color(0.055f, 0.067f, 0.086f, 1f), new Color(0.11f, 0.13f, 0.16f, 1f), new Color(0.18f, 0.21f, 0.25f, 1f),
                0.045f, new Color(0.14f, 0.16f, 0.19f, 1f), new Color(0f, 0.941f, 1f, 1f));

            BiomeLocationData s2 = SaveBiomeAsset("Assets/Settings/Biomes/Sector02_CorporateSpires.asset",
                BiomeSectorId.Sector02_CorporateSpires, "SECTOR 02: CORPORATE SPIRES", 0.82f,
                new Color(0.04f, 0.055f, 0.075f, 1f), new Color(0.08f, 0.12f, 0.17f, 1f), new Color(0.14f, 0.20f, 0.27f, 1f),
                0.032f, new Color(0.10f, 0.15f, 0.22f, 1f), new Color(0.22f, 0.74f, 0.97f, 1f));

            BiomeLocationData s3 = SaveBiomeAsset("Assets/Settings/Biomes/Sector03_UndergroundNexus.asset",
                BiomeSectorId.Sector03_UndergroundNexus, "SECTOR 03: UNDERGROUND NEXUS", 1.22f,
                new Color(0.05f, 0.03f, 0.035f, 1f), new Color(0.11f, 0.055f, 0.06f, 1f), new Color(0.16f, 0.075f, 0.08f, 1f),
                0.068f, new Color(0.18f, 0.08f, 0.09f, 1f), new Color(1f, 0.18f, 0.25f, 1f));

            return new[] { s1, s2, s3 };
        }

        private static BiomeLocationData SaveBiomeAsset(
            string path, BiomeSectorId id, string title, float gravityMod,
            Color top, Color mid, Color bottom, float fog, Color fogTint, Color accent)
        {
            BiomeLocationData existing = AssetDatabase.LoadAssetAtPath<BiomeLocationData>(path);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            BiomeLocationData asset = BiomeLocationData.CreateRuntimePreset(id, title, gravityMod, top, mid, bottom, fog, fogTint, accent);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static VolumeProfile CreatePostProcessProfile()
        {
            const string path = "Assets/Settings/KineticShadowPostProcessProfile.asset";
            VolumeProfile existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.name = "Bloom";
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.85f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.65f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;
            AssetDatabase.AddObjectToAsset(bloom, profile);

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.name = "Vignette";
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.28f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.45f;
            AssetDatabase.AddObjectToAsset(vignette, profile);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static Projectile CreateProjectilePrefab(Sprite squareSprite)
        {
            GameObject go = new GameObject("KineticProjectile");
            go.transform.localScale = new Vector3(0.32f, 0.12f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = new Color(1f, 0.18f, 0.25f, 1f);
            sr.sortingOrder = 15;

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.mass = 2.0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            go.AddComponent<CircleCollider2D>().radius = 0.45f;
            TrailRenderer tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.16f;
            tr.startWidth = 0.12f;
            tr.endWidth = 0.01f;
            tr.startColor = new Color(1f, 0.2f, 0.25f, 1f);
            tr.endColor = new Color(1f, 0.2f, 0.25f, 0f);
            tr.material = new Material(Shader.Find("Sprites/Default"));

            go.AddComponent<Projectile>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/KineticProjectile.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<Projectile>();
        }

        private static Rigidbody2D CreateGlassShardPrefab(Sprite squareSprite)
        {
            GameObject go = new GameObject("GlassShard");
            go.transform.localScale = new Vector3(0.22f, 0.14f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = new Color(0.8f, 0.95f, 1f, 0.85f);
            sr.sortingOrder = 12;

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.mass = 0.15f;
            go.AddComponent<BoxCollider2D>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/GlassShard.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<Rigidbody2D>();
        }

        private static GameObject CreateFootstepDustPrefab(Sprite squareSprite)
        {
            GameObject go = new GameObject("FootstepDust");
            go.transform.localScale = new Vector3(0.18f, 0.08f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = new Color(0.15f, 0.18f, 0.22f, 0.55f);
            sr.sortingOrder = 8;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/FootstepDust.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static Sprite EnsureSolidSquareSprite()
        {
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), SolidSquarePath);
            if (!File.Exists(fullPath))
            {
                Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                Color32[] pixels = new Color32[32 * 32];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(SolidSquarePath, ImportAssetOptions.ForceSynchronousImport);
            }

            TextureImporter imp = AssetImporter.GetAtPath(SolidSquarePath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 32f;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(SolidSquarePath);
        }

        private static Sprite ConfigureBackdropSprite()
        {
            TextureImporter imp = AssetImporter.GetAtPath(BackdropPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 100f;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(BackdropPath);
        }

        private static void CreateSilhouetteBlock(
            Transform parent, string name, Sprite sprite, Vector3 pos, Vector2 size, Color color, int sortingOrder, bool addCollider)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            if (addCollider)
            {
                go.AddComponent<BoxCollider2D>();
            }
        }

        private static GameObject CreateStretchPanel(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static RectTransform CreateLeftPanel(Transform parent, string name, float width)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(width, 0f);
            rt.anchoredPosition = Vector2.zero;
            go.AddComponent<CanvasGroup>();
            return rt;
        }

        private static TMP_Text CreateLabel(
            Transform parent, string name, string text, float fontSize, FontStyles style, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateRawTextButton(Transform parent, string name, string labelText, float posY)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(72f, posY);
            rt.sizeDelta = new Vector2(420f, 52f);

            Image img = go.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = true;

            Button btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;

            GameObject txtObj = new GameObject("Label", typeof(RectTransform));
            txtObj.transform.SetParent(go.transform, false);
            RectTransform trt = txtObj.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = labelText;
            tmp.fontSize = 26f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = new Color(0.973f, 0.98f, 0.988f, 0.78f);
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget = false;

            return btn;
        }

        private static void SetBinding(SerializedProperty elem, string idField, int enumVal, string displayLabel, Button btn)
        {
            SerializedProperty idProp = elem.FindPropertyRelative(idField);
            if (idProp != null) idProp.enumValueIndex = enumVal;

            SerializedProperty dispProp = elem.FindPropertyRelative("displayLabel");
            if (dispProp != null) dispProp.stringValue = displayLabel;

            SerializedProperty btnProp = elem.FindPropertyRelative("button");
            if (btnProp != null) btnProp.objectReferenceValue = btn;

            SerializedProperty labelProp = elem.FindPropertyRelative("labelText");
            if (labelProp != null && btn != null) labelProp.objectReferenceValue = btn.GetComponentInChildren<TMP_Text>();
        }

        private static void SetSerializedObject(UnityEngine.Object target, Action<SerializedObject> mutator)
        {
            SerializedObject so = new SerializedObject(target);
            mutator(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void SetObjProp(SerializedObject so, string propName, UnityEngine.Object val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.objectReferenceValue = val;
        }

        private static void EnsureFolder(string assetDir)
        {
            string normalized = assetDir.Replace("\\", "/");
            if (AssetDatabase.IsValidFolder(normalized)) return;

            string[] parts = normalized.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif
