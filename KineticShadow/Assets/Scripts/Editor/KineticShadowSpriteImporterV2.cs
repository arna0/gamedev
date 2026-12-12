#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using KineticShadow.Escape;

namespace KineticShadow.EditorTools
{
    /// <summary>
    /// Slices d8f1fe-2-new_version.png (Parkour/Combat/Enemies) and fb1226-5-extra.png (Implants/Weapons)
    /// using Unity's ISpriteEditorDataProvider, generates PlayerAnimator.controller with BlendTree & clips,
    /// and populates Assets/_Project/SpriteVault.asset.
    /// </summary>
    public static class KineticShadowSpriteImporterV2
    {
        private const int SheetHeight = 576;
        public const string AnimSheetPath = "Assets/Sprites/d8f1fe-2-new_version.png";
        public const string GearSheetPath = "Assets/Sprites/fb1226-5-extra.png";
        public const string MenuArtPath = "Assets/Sprites/MainMenuKeyArt.jpg";
        public const string VaultPath = "Assets/_Project/SpriteVault.asset";
        public const string AnimatorPath = "Assets/Sprites/PlayerAnimator.controller";

        private readonly struct SliceSpec
        {
            public readonly string Name;
            public readonly int X;
            public readonly int YTop;
            public readonly int W;
            public readonly int H;
            public readonly Vector2 Pivot;

            public SliceSpec(string name, int x, int yTop, int w, int h, float pivotX, float pivotY)
            {
                Name = name;
                X = x;
                YTop = yTop;
                W = w;
                H = h;
                Pivot = new Vector2(pivotX, pivotY);
            }

            public Rect ToUnityRect() => new Rect(X, SheetHeight - (YTop + H), W, H);
        }

        private static readonly SliceSpec[] AnimSlices =
        {
            // Row 1: Hooded Runner 8-Frame Ultra-Smooth Sprint Cycle (Pivot: Bottom feet center)
            new SliceSpec("Runner_Sprint_01", 40, 76, 76, 83, 0.50f, 0.0f),
            new SliceSpec("Runner_Sprint_02", 166, 77, 75, 82, 0.50f, 0.0f),
            new SliceSpec("Runner_Sprint_03", 284, 74, 83, 85, 0.50f, 0.0f),
            new SliceSpec("Runner_Sprint_04", 412, 73, 76, 85, 0.50f, 0.0f),
            new SliceSpec("Runner_Sprint_05", 531, 78, 79, 81, 0.50f, 0.0f),
            new SliceSpec("Runner_Sprint_06", 654, 77, 83, 82, 0.50f, 0.0f),
            new SliceSpec("Runner_Sprint_07", 778, 82, 83, 77, 0.50f, 0.0f),
            new SliceSpec("Runner_Sprint_08", 903, 76, 81, 83, 0.50f, 0.0f),

            // Row 2A: Wall-Run & Wall-Kick (01-04 cropped clean of drawn wall bar; 05-06 air launch)
            new SliceSpec("Runner_Wall_01", 22, 205, 58, 81, 0.85f, 0.0f),
            new SliceSpec("Runner_Wall_02", 119, 205, 48, 81, 0.85f, 0.0f),
            new SliceSpec("Runner_Wall_03", 206, 205, 47, 81, 0.85f, 0.0f),
            new SliceSpec("Runner_Wall_04", 283, 205, 64, 81, 0.85f, 0.0f),
            new SliceSpec("Runner_Wall_05", 376, 212, 72, 64, 0.50f, 0.0f),
            new SliceSpec("Runner_Wall_06", 471, 209, 52, 74, 0.50f, 0.0f),

            // Row 2B: Break-Fall Roll (01-05, Pivot: Center-Bottom)
            new SliceSpec("Runner_Roll_01", 561, 237, 89, 51, 0.50f, 0.0f),
            new SliceSpec("Runner_Roll_02", 675, 234, 45, 52, 0.50f, 0.0f),
            new SliceSpec("Runner_Roll_03", 750, 228, 69, 58, 0.50f, 0.0f),
            new SliceSpec("Runner_Roll_04", 839, 243, 73, 43, 0.50f, 0.0f),
            new SliceSpec("Runner_Roll_05", 931, 216, 67, 70, 0.50f, 0.0f),

            // Row 3: 6-Frame Fist-to-Fist Melee Combat Combo (Pivot: Center-Bottom)
            new SliceSpec("Runner_Melee_01", 50, 332, 78, 103, 0.50f, 0.0f),
            new SliceSpec("Runner_Melee_02", 196, 371, 129, 64, 0.50f, 0.0f),
            new SliceSpec("Runner_Melee_03", 362, 347, 131, 68, 0.50f, 0.0f),
            new SliceSpec("Runner_Melee_04", 553, 337, 85, 99, 0.50f, 0.0f),
            new SliceSpec("Runner_Melee_05", 709, 337, 108, 98, 0.42f, 0.0f),
            new SliceSpec("Runner_Melee_06", 874, 332, 108, 104, 0.45f, 0.0f),

            // Row 4: Cyberpunk Enemy Silhouettes & Defenses
            new SliceSpec("ShieldEnforcer_01", 29, 495, 52, 67, 0.50f, 0.0f),
            new SliceSpec("ShieldEnforcer_02", 95, 492, 56, 70, 0.50f, 0.0f),
            new SliceSpec("ShieldEnforcer_03", 169, 492, 78, 69, 0.50f, 0.0f),

            new SliceSpec("SniperDrone_01", 272, 504, 75, 39, 0.50f, 0.50f),
            new SliceSpec("SniperDrone_02", 348, 504, 65, 39, 0.50f, 0.50f),
            new SliceSpec("SniperDrone_03", 423, 505, 86, 36, 0.45f, 0.50f),

            new SliceSpec("CyberInterceptor_01", 529, 505, 65, 56, 0.50f, 0.0f),
            new SliceSpec("CyberInterceptor_02", 609, 488, 57, 74, 0.50f, 0.0f),
            new SliceSpec("CyberInterceptor_03", 677, 509, 81, 54, 0.50f, 0.0f),

            new SliceSpec("AutoTurret_01", 786, 508, 64, 53, 0.50f, 0.50f),
            new SliceSpec("AutoTurret_02", 862, 513, 49, 49, 0.50f, 0.50f),
            new SliceSpec("AutoTurret_03", 931, 513, 80, 48, 0.40f, 0.50f)
        };

        private static readonly SliceSpec[] GearSlices =
        {
            // Cyberware Implants (01-06, Pivot: Center)
            new SliceSpec("Implant_01_SynapticOverclock", 40, 103, 113, 207, 0.50f, 0.50f),
            new SliceSpec("Implant_02_PhaseShiftCapacitor", 190, 120, 144, 168, 0.50f, 0.50f),
            new SliceSpec("Implant_03_MomentumSiphon", 359, 139, 142, 148, 0.50f, 0.50f),
            new SliceSpec("Implant_04_DensityAnchor", 549, 102, 94, 209, 0.50f, 0.50f),
            new SliceSpec("Implant_05_GravTether", 693, 124, 134, 162, 0.50f, 0.50f),
            new SliceSpec("Implant_06_KineticRepulsor", 872, 102, 110, 206, 0.50f, 0.50f),

            // Weapons (01-05, Pivot: Handle/Trigger grip)
            new SliceSpec("Weapon_01_PneumaticBurstPistol", 41, 435, 118, 80, 0.36f, 0.30f),
            new SliceSpec("Weapon_02_ArcShotgun", 197, 434, 211, 77, 0.38f, 0.36f),
            new SliceSpec("Weapon_03_RailSlugCarbine", 432, 430, 234, 86, 0.36f, 0.36f),
            new SliceSpec("Weapon_04_MonowireWhip", 696, 425, 123, 95, 0.22f, 0.28f),
            new SliceSpec("Weapon_05_KineticDisruptorCharge", 879, 426, 89, 94, 0.50f, 0.50f)
        };

        [MenuItem("Kinetic Shadow/Setup/3. Import V2 Sprite Sheets & Build SpriteVault")]
        public static string ImportAllV2SpritesAndBuildVault()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            SliceSheet(AnimSheetPath, AnimSlices);
            SliceSheet(GearSheetPath, GearSlices);
            ConfigureSingleSprite(MenuArtPath);

            Dictionary<string, Sprite> animMap = LoadMap(AnimSheetPath);
            Dictionary<string, Sprite> gearMap = LoadMap(GearSheetPath);
            Sprite menuSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MenuArtPath);

            KineticSpriteVault vault = AssetDatabase.LoadAssetAtPath<KineticSpriteVault>(VaultPath);
            bool isNew = vault == null;
            if (isNew)
            {
                vault = ScriptableObject.CreateInstance<KineticSpriteVault>();
            }

            vault.runnerSprint = Pick(animMap, "Runner_Sprint_", 8);
            vault.runnerWall = Pick(animMap, "Runner_Wall_", 6);
            vault.runnerRoll = Pick(animMap, "Runner_Roll_", 5);
            vault.runnerMelee = Pick(animMap, "Runner_Melee_", 6);

            vault.shieldEnforcer = Pick(animMap, "ShieldEnforcer_", 3);
            vault.sniperDrone = Pick(animMap, "SniperDrone_", 3);
            vault.cyberInterceptor = Pick(animMap, "CyberInterceptor_", 3);
            vault.autoTurret = Pick(animMap, "AutoTurret_", 3);

            vault.implants = new[]
            {
                Get(gearMap, "Implant_01_SynapticOverclock"),
                Get(gearMap, "Implant_02_PhaseShiftCapacitor"),
                Get(gearMap, "Implant_03_MomentumSiphon"),
                Get(gearMap, "Implant_04_DensityAnchor"),
                Get(gearMap, "Implant_05_GravTether"),
                Get(gearMap, "Implant_06_KineticRepulsor")
            };

            vault.weapons = new[]
            {
                Get(gearMap, "Weapon_01_PneumaticBurstPistol"),
                Get(gearMap, "Weapon_02_ArcShotgun"),
                Get(gearMap, "Weapon_03_RailSlugCarbine"),
                Get(gearMap, "Weapon_04_MonowireWhip"),
                Get(gearMap, "Weapon_05_KineticDisruptorCharge")
            };

            vault.mainMenuKeyArt = menuSprite;

            if (isNew) AssetDatabase.CreateAsset(vault, VaultPath);
            else EditorUtility.SetDirty(vault);

            BuildPlayerAnimator(animMap);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"Imported V2 sheets: {animMap.Count} anim sprites, {gearMap.Count} hardware/weapon sprites, MenuArt={(menuSprite != null)}, Vault={VaultPath}, Animator={AnimatorPath}";
        }

        private static void SliceSheet(string assetPath, SliceSpec[] slices)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) throw new FileNotFoundException("TextureImporter not found: " + assetPath);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            if (dataProvider.HasDataProvider(typeof(ISpriteFrameEditCapability)))
            {
                EditCapability cap = dataProvider.GetDataProvider<ISpriteFrameEditCapability>().GetEditCapability();
                if (!cap.HasCapability(EEditCapability.CreateAndDeleteSprite))
                    throw new InvalidOperationException("CreateAndDeleteSprite capability missing for " + assetPath);
            }

            List<SpriteRect> rects = new List<SpriteRect>(slices.Length);
            List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>(slices.Length);

            foreach (SliceSpec s in slices)
            {
                GUID id = GUID.Generate();
                rects.Add(new SpriteRect
                {
                    name = s.Name,
                    spriteID = id,
                    rect = s.ToUnityRect(),
                    alignment = SpriteAlignment.Custom,
                    pivot = s.Pivot,
                    border = Vector4.zero
                });
                pairs.Add(new SpriteNameFileIdPair(s.Name, id));
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            if (dataProvider.HasDataProvider(typeof(ISpriteNameFileIdDataProvider)))
            {
                dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
            }

            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static void ConfigureSingleSprite(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        private static void BuildPlayerAnimator(Dictionary<string, Sprite> sprites)
        {
            const string clipsDir = "Assets/Sprites/Clips";
            EnsureFolder(clipsDir);

            AnimationClip idleClip = MakeClip(clipsDir + "/Player_Idle.anim", sprites, new[] { "Runner_Sprint_01" }, 6f, true);
            AnimationClip sprintClip = MakeClip(clipsDir + "/Player_Sprint.anim", sprites,
                new[] { "Runner_Sprint_01", "Runner_Sprint_02", "Runner_Sprint_03", "Runner_Sprint_04", "Runner_Sprint_05", "Runner_Sprint_06", "Runner_Sprint_07", "Runner_Sprint_08" }, 15f, true);
            AnimationClip wallRunClip = MakeClip(clipsDir + "/Player_WallRun.anim", sprites,
                new[] { "Runner_Wall_01", "Runner_Wall_02", "Runner_Wall_03" }, 12f, true);
            AnimationClip wallKickClip = MakeClip(clipsDir + "/Player_WallKick.anim", sprites,
                new[] { "Runner_Wall_04", "Runner_Wall_05", "Runner_Wall_06" }, 14f, false);
            AnimationClip rollClip = MakeClip(clipsDir + "/Player_BreakFallRoll.anim", sprites,
                new[] { "Runner_Roll_01", "Runner_Roll_02", "Runner_Roll_03", "Runner_Roll_04", "Runner_Roll_05" }, 15f, false);
            AnimationClip slideClip = MakeClip(clipsDir + "/Player_Slide.anim", sprites,
                new[] { "Runner_Melee_02" }, 10f, true);
            AnimationClip meleeClip = MakeClip(clipsDir + "/Player_MeleeCombo.anim", sprites,
                new[] { "Runner_Melee_01", "Runner_Melee_02", "Runner_Melee_03", "Runner_Melee_04", "Runner_Melee_05", "Runner_Melee_06" }, 16f, false);
            AnimationClip jumpClip = MakeClip(clipsDir + "/Player_Jump.anim", sprites,
                new[] { "Runner_Wall_05", "Runner_Wall_06" }, 10f, false);

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorPath) != null)
                AssetDatabase.DeleteAsset(AnimatorPath);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(AnimatorPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("MotionDamp", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsSliding", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsWallSliding", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsClimbing", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsGrappling", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Vault", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Roll", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("MeleeStrike", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("FireWeapon", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("DensityDrop", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState loco = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree bt, 0);
            bt.blendParameter = "Speed";
            bt.blendType = BlendTreeType.Simple1D;
            bt.useAutomaticThresholds = false;
            bt.AddChild(idleClip, 0f);
            bt.AddChild(sprintClip, 0.25f);
            bt.AddChild(sprintClip, 1.0f);
            sm.defaultState = loco;

            AnimatorState jumpState = sm.AddState("Jump"); jumpState.motion = jumpClip;
            AnimatorState wallRunState = sm.AddState("WallRun"); wallRunState.motion = wallRunClip;
            AnimatorState wallKickState = sm.AddState("WallKick"); wallKickState.motion = wallKickClip;
            AnimatorState rollState = sm.AddState("BreakFallRoll"); rollState.motion = rollClip;
            AnimatorState slideState = sm.AddState("Slide"); slideState.motion = slideClip;
            AnimatorState meleeState = sm.AddState("MeleeCombo"); meleeState.motion = meleeClip;

            AddCondTransition(loco, jumpState, "Jump", AnimatorConditionMode.If, 0f);
            AddCondTransition(jumpState, loco, "IsGrounded", AnimatorConditionMode.If, 0f);
            AddCondTransition(loco, slideState, "IsSliding", AnimatorConditionMode.If, 0f);
            AddCondTransition(slideState, loco, "IsSliding", AnimatorConditionMode.IfNot, 0f);
            AddCondTransition(sm.AddAnyStateTransition(wallRunState), "IsWallSliding", AnimatorConditionMode.If, 0f);
            AddCondTransition(wallRunState, wallKickState, "Jump", AnimatorConditionMode.If, 0f);
            AddExitTransition(wallKickState, loco);
            AddCondTransition(sm.AddAnyStateTransition(rollState), "Roll", AnimatorConditionMode.If, 0f);
            AddExitTransition(rollState, loco);
            AddCondTransition(sm.AddAnyStateTransition(meleeState), "MeleeStrike", AnimatorConditionMode.If, 0f);
            AddExitTransition(meleeState, loco);

            EditorUtility.SetDirty(ctrl);
        }

        private static void AddCondTransition(AnimatorState from, AnimatorState to, string param, AnimatorConditionMode mode, float threshold)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = 0.04f;
            t.AddCondition(mode, threshold, param);
        }

        private static void AddCondTransition(AnimatorStateTransition t, string param, AnimatorConditionMode mode, float threshold)
        {
            t.hasExitTime = false;
            t.duration = 0.03f;
            t.AddCondition(mode, threshold, param);
        }

        private static void AddExitTransition(AnimatorState from, AnimatorState to)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = true;
            t.exitTime = 0.92f;
            t.duration = 0.05f;
        }

        private static AnimationClip MakeClip(string path, Dictionary<string, Sprite> sprites, string[] names, float fps, bool loop)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool isNew = clip == null;
            if (isNew) clip = new AnimationClip();
            clip.frameRate = fps;

            List<ObjectReferenceKeyframe> keys = new List<ObjectReferenceKeyframe>();
            float dt = 1f / Mathf.Max(1f, fps);
            for (int i = 0; i < names.Length; i++)
            {
                if (sprites.TryGetValue(names[i], out Sprite sp) && sp != null)
                {
                    keys.Add(new ObjectReferenceKeyframe { time = i * dt, value = sp });
                }
            }

            if (keys.Count > 0)
            {
                EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
            }

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (isNew) AssetDatabase.CreateAsset(clip, path);
            else EditorUtility.SetDirty(clip);
            return clip;
        }

        private static Dictionary<string, Sprite> LoadMap(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .GroupBy(s => s.name)
                .ToDictionary(g => g.Key, g => g.First());

        private static Sprite[] Pick(Dictionary<string, Sprite> map, string prefix, int count)
        {
            Sprite[] arr = new Sprite[count];
            for (int i = 0; i < count; i++)
                arr[i] = Get(map, $"{prefix}{(i + 1):D2}");
            return arr;
        }

        private static Sprite Get(Dictionary<string, Sprite> map, string key) =>
            map.TryGetValue(key, out Sprite s) ? s : null;

        private static void EnsureFolder(string assetDir)
        {
            string normalized = assetDir.Replace("\\", "/");
            if (AssetDatabase.IsValidFolder(normalized)) return;
            string[] parts = normalized.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
