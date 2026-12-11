#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace KineticShadow.EditorTools
{
    /// <summary>
    /// Standalone Editor setup utility for REFF45B007.png (1024x576):
    /// 1. Configures TextureImporter (Sprite Multiple, PPU=100, FilterMode.Point, Uncompressed RGBA).
    /// 2. Slices all 5 animation tracks through ISpriteEditorDataProvider with capability checks
    ///    and ISpriteNameFileIdDataProvider registration.
    /// 3. Builds the full AnimatorController asset with all required parameters, Blend Tree,
    ///    and state transitions for KINETIC SHADOW.
    /// </summary>
    public static class KineticShadowSpriteSheetSetup
    {
        private const int SheetHeight = 576;

        private readonly struct SliceSpec
        {
            public readonly string Name;
            public readonly int X;
            public readonly int YTop;
            public readonly int Width;
            public readonly int Height;
            public readonly SpriteAlignment Alignment;

            public SliceSpec(string name, int x, int yTop, int width, int height, SpriteAlignment alignment = SpriteAlignment.BottomCenter)
            {
                Name = name;
                X = x;
                YTop = yTop;
                Width = width;
                Height = height;
                Alignment = alignment;
            }

            public Rect ToUnityRect()
            {
                // Convert image top-left Y into Unity's bottom-left Y coordinate space.
                int unityY = SheetHeight - (YTop + Height);
                return new Rect(X, unityY, Width, Height);
            }

            public Vector2 ToPivot()
            {
                return Alignment == SpriteAlignment.Center
                    ? new Vector2(0.5f, 0.5f)
                    : new Vector2(0.5f, 0.0f);
            }
        }

        private static readonly SliceSpec[] AllSlices =
        {
            // Row 1: Hooded Runner Parkour Core
            new SliceSpec("Idle", 22, 60, 36, 57),
            new SliceSpec("Run_01", 82, 65, 45, 52),
            new SliceSpec("Run_02", 130, 62, 41, 55),
            new SliceSpec("Run_03", 172, 62, 41, 55),
            new SliceSpec("Run_04", 218, 60, 41, 57),
            new SliceSpec("Run_05", 260, 60, 41, 57),
            new SliceSpec("Run_06", 302, 60, 41, 57),
            new SliceSpec("Jump_01", 364, 65, 38, 52),
            new SliceSpec("Jump_02", 409, 57, 34, 57),
            new SliceSpec("Jump_03", 451, 51, 32, 52),
            new SliceSpec("Vault_01", 504, 64, 37, 53),
            new SliceSpec("Vault_02", 548, 54, 42, 63),
            new SliceSpec("Vault_03", 591, 54, 42, 63),
            new SliceSpec("Vault_04", 642, 68, 33, 49),
            new SliceSpec("Slide_01", 691, 81, 70, 36),
            new SliceSpec("Slide_02", 768, 84, 62, 33),
            new SliceSpec("Slide_03", 768, 84, 62, 33),
            new SliceSpec("Roll_01", 845, 79, 45, 38),
            new SliceSpec("Roll_02", 891, 77, 35, 40),
            new SliceSpec("Roll_03", 926, 77, 34, 40),
            new SliceSpec("Roll_04", 964, 61, 41, 56),

            // Row 2: Hooded Runner Combat / Kinetics
            new SliceSpec("LedgeClimb_01", 19, 184, 37, 56),
            new SliceSpec("LedgeClimb_02", 70, 181, 52, 59),
            new SliceSpec("LedgeClimb_03", 130, 174, 50, 66),
            new SliceSpec("LedgeClimb_04", 130, 174, 50, 66),
            new SliceSpec("RunShoot_01", 201, 184, 45, 56),
            new SliceSpec("RunShoot_02", 252, 183, 60, 57),
            new SliceSpec("RunShoot_03", 314, 183, 62, 57),
            new SliceSpec("RecoilFire_01", 395, 183, 41, 57),
            new SliceSpec("RecoilFire_02", 448, 183, 40, 57),
            new SliceSpec("RecoilFire_03", 500, 183, 45, 57),
            new SliceSpec("GrappleSwing_01", 568, 174, 58, 66),
            new SliceSpec("GrappleSwing_02", 628, 174, 58, 66),
            new SliceSpec("GrappleSwing_03", 688, 174, 61, 66),
            new SliceSpec("GrappleSwing_04", 688, 174, 61, 66),
            new SliceSpec("DensityDrop_01", 771, 180, 27, 43),
            new SliceSpec("DensityDrop_02", 805, 174, 34, 66),
            new SliceSpec("DensityDrop_03", 846, 189, 38, 51),
            new SliceSpec("WallKick_01", 908, 184, 42, 56),
            new SliceSpec("WallKick_02", 955, 176, 50, 64),

            // Row 3: Tactical Enforcer Chaser
            new SliceSpec("Patrol_Idle", 24, 300, 42, 64),
            new SliceSpec("ChaseSprint_01", 99, 305, 45, 58),
            new SliceSpec("ChaseSprint_02", 151, 304, 46, 59),
            new SliceSpec("ChaseSprint_03", 200, 306, 53, 58),
            new SliceSpec("ChaseSprint_04", 261, 304, 46, 59),
            new SliceSpec("ChaseSprint_05", 309, 306, 53, 58),
            new SliceSpec("Shoot_01", 391, 316, 49, 48),
            new SliceSpec("Shoot_02", 447, 301, 47, 63),
            new SliceSpec("Shoot_03", 501, 301, 64, 63),
            new SliceSpec("BatonStrike_01", 586, 299, 44, 65),
            new SliceSpec("BatonStrike_02", 641, 299, 42, 65),
            new SliceSpec("BatonStrike_03", 685, 303, 50, 61),
            new SliceSpec("BatonStrike_04", 743, 299, 39, 65),
            new SliceSpec("Knockback_01", 811, 305, 48, 59),
            new SliceSpec("Knockback_02", 860, 304, 56, 60),

            // Row 4: Static Equipment Sprites
            new SliceSpec("Carbine", 37, 408, 67, 28, SpriteAlignment.Center),
            new SliceSpec("Handcannon", 175, 408, 51, 28, SpriteAlignment.Center),
            new SliceSpec("Harpoon", 293, 409, 90, 27, SpriteAlignment.Center),
            new SliceSpec("ShockBaton", 425, 417, 79, 9, SpriteAlignment.Center),
            new SliceSpec("Charge", 565, 411, 42, 21, SpriteAlignment.Center),

            // Row 5: Kinetic Objects
            new SliceSpec("Lift_Idle", 19, 519, 59, 42),
            new SliceSpec("Lift_Mid", 90, 512, 59, 49),
            new SliceSpec("Lift_Up", 161, 494, 59, 67),
            new SliceSpec("Catapult_Reset", 255, 531, 70, 30),
            new SliceSpec("Catapult_Mid", 326, 520, 59, 41),
            new SliceSpec("Catapult_Launch", 393, 504, 76, 57),
            new SliceSpec("Wall_Intact", 499, 498, 66, 63, SpriteAlignment.Center),
            new SliceSpec("Wall_Shatter", 572, 498, 126, 63, SpriteAlignment.Center),
            new SliceSpec("Rail", 728, 498, 148, 63, SpriteAlignment.Center)
        };

        /// <summary>
        /// Imports and slices REFF45B007.png using ISpriteEditorDataProvider with capability verification.
        /// </summary>
        public static void ConfigureAndSliceSpriteSheet(string assetPath = "Assets/Art/Sprites/REFF45B007.png")
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"TextureImporter not found at path: {assetPath}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();

            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
            {
                Debug.LogError("ISpriteEditorDataProvider unavailable for REFF45B007.png.");
                return;
            }

            dataProvider.InitSpriteEditorDataProvider();

            if (dataProvider.HasDataProvider(typeof(ISpriteFrameEditCapability)))
            {
                ISpriteFrameEditCapability capProvider = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
                EditCapability cap = capProvider.GetEditCapability();
                if (!cap.HasCapability(EEditCapability.CreateAndDeleteSprite))
                {
                    Debug.LogError("Importer does not support CreateAndDeleteSprite capability.");
                    return;
                }
            }

            List<SpriteRect> rects = new List<SpriteRect>(AllSlices.Length);
            List<SpriteNameFileIdPair> nameFileIdPairs = new List<SpriteNameFileIdPair>(AllSlices.Length);

            for (int i = 0; i < AllSlices.Length; i++)
            {
                SliceSpec spec = AllSlices[i];
                GUID id = GUID.Generate();

                SpriteRect sr = new SpriteRect
                {
                    name = spec.Name,
                    spriteID = id,
                    rect = spec.ToUnityRect(),
                    alignment = spec.Alignment,
                    pivot = spec.ToPivot(),
                    border = Vector4.zero
                };

                rects.Add(sr);
                nameFileIdPairs.Add(new SpriteNameFileIdPair(spec.Name, id));
            }

            dataProvider.SetSpriteRects(rects.ToArray());

            if (dataProvider.HasDataProvider(typeof(ISpriteNameFileIdDataProvider)))
            {
                ISpriteNameFileIdDataProvider nameIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
                nameIdProvider.SetNameFileIdPairs(nameFileIdPairs);
            }

            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        /// <summary>
        /// Generates the complete Hooded Runner AnimatorController with all required parameters,
        /// Idle/Run Blend Tree, and kinetic/combat transitions.
        /// </summary>
        public static AnimatorController CreatePlayerAnimatorController(
            string controllerPath = "Assets/Art/Animations/PlayerRunner.controller")
        {
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

            // Parameters
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("VerticalVelocity", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsWallSliding", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsSliding", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsClimbing", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsGrappling", AnimatorControllerParameterType.Bool);

            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Vault", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Roll", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Fire", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("DensityDrop", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("WallKick", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            // Base Locomotion BlendTree (Idle <-> Run driven by Speed)
            AnimatorState locomotionState = controller.CreateBlendTreeInController("Locomotion", out BlendTree blendTree, 0);
            blendTree.blendParameter = "Speed";
            blendTree.blendType = BlendTreeType.Simple1D;
            sm.defaultState = locomotionState;

            AnimatorState jumpFallState = sm.AddState("JumpFall");
            AnimatorState vaultState = sm.AddState("Vault");
            AnimatorState slideState = sm.AddState("Slide");
            AnimatorState rollState = sm.AddState("Roll");
            AnimatorState climbState = sm.AddState("LedgeClimb");
            AnimatorState wallSlideState = sm.AddState("WallSlide");
            AnimatorState wallKickState = sm.AddState("WallKick");
            AnimatorState grappleState = sm.AddState("GrappleSwing");
            AnimatorState densityDropState = sm.AddState("DensityDrop");
            AnimatorState fireState = sm.AddState("CombatFire");
            AnimatorState hurtState = sm.AddState("Hurt");

            // Grounded -> Jump/Fall
            AnimatorStateTransition toJump = locomotionState.AddTransition(jumpFallState);
            toJump.hasExitTime = false;
            toJump.duration = 0.04f;
            toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

            AnimatorStateTransition toFall = locomotionState.AddTransition(jumpFallState);
            toFall.hasExitTime = false;
            toFall.duration = 0.05f;
            toFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
            toFall.AddCondition(AnimatorConditionMode.Less, -0.1f, "VerticalVelocity");

            AnimatorStateTransition landToLocomotion = jumpFallState.AddTransition(locomotionState);
            landToLocomotion.hasExitTime = false;
            landToLocomotion.duration = 0.05f;
            landToLocomotion.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

            // Roll on high-fall landing
            AnimatorStateTransition landToRoll = jumpFallState.AddTransition(rollState);
            landToRoll.hasExitTime = false;
            landToRoll.duration = 0.03f;
            landToRoll.AddCondition(AnimatorConditionMode.If, 0f, "Roll");

            AnimatorStateTransition rollDone = rollState.AddTransition(locomotionState);
            rollDone.hasExitTime = true;
            rollDone.exitTime = 0.92f;
            rollDone.duration = 0.06f;

            // Vault intercept -> returns to Locomotion
            AnimatorStateTransition anyToVault = sm.AddAnyStateTransition(vaultState);
            anyToVault.hasExitTime = false;
            anyToVault.duration = 0.03f;
            anyToVault.AddCondition(AnimatorConditionMode.If, 0f, "Vault");

            AnimatorStateTransition vaultDone = vaultState.AddTransition(locomotionState);
            vaultDone.hasExitTime = true;
            vaultDone.exitTime = 0.95f;
            vaultDone.duration = 0.05f;

            // Slide
            AnimatorStateTransition toSlide = locomotionState.AddTransition(slideState);
            toSlide.hasExitTime = false;
            toSlide.duration = 0.04f;
            toSlide.AddCondition(AnimatorConditionMode.If, 0f, "IsSliding");

            AnimatorStateTransition slideDone = slideState.AddTransition(locomotionState);
            slideDone.hasExitTime = false;
            slideDone.duration = 0.06f;
            slideDone.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSliding");

            // Ledge Climb
            AnimatorStateTransition anyToClimb = sm.AddAnyStateTransition(climbState);
            anyToClimb.hasExitTime = false;
            anyToClimb.duration = 0.04f;
            anyToClimb.AddCondition(AnimatorConditionMode.If, 0f, "IsClimbing");

            AnimatorStateTransition climbDone = climbState.AddTransition(locomotionState);
            climbDone.hasExitTime = false;
            climbDone.duration = 0.05f;
            climbDone.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsClimbing");

            // Wall Slide & Wall Kick
            AnimatorStateTransition toWallSlide = jumpFallState.AddTransition(wallSlideState);
            toWallSlide.hasExitTime = false;
            toWallSlide.duration = 0.04f;
            toWallSlide.AddCondition(AnimatorConditionMode.If, 0f, "IsWallSliding");

            AnimatorStateTransition wallSlideToKick = wallSlideState.AddTransition(wallKickState);
            wallSlideToKick.hasExitTime = false;
            wallSlideToKick.duration = 0.02f;
            wallSlideToKick.AddCondition(AnimatorConditionMode.If, 0f, "WallKick");

            AnimatorStateTransition wallKickToAir = wallKickState.AddTransition(jumpFallState);
            wallKickToAir.hasExitTime = true;
            wallKickToAir.exitTime = 0.9f;
            wallKickToAir.duration = 0.05f;

            // Grapple Swing
            AnimatorStateTransition anyToGrapple = sm.AddAnyStateTransition(grappleState);
            anyToGrapple.hasExitTime = false;
            anyToGrapple.duration = 0.04f;
            anyToGrapple.AddCondition(AnimatorConditionMode.If, 0f, "IsGrappling");

            AnimatorStateTransition grappleExit = grappleState.AddTransition(jumpFallState);
            grappleExit.hasExitTime = false;
            grappleExit.duration = 0.05f;
            grappleExit.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrappling");

            // Density Drop
            AnimatorStateTransition anyToDrop = sm.AddAnyStateTransition(densityDropState);
            anyToDrop.hasExitTime = false;
            anyToDrop.duration = 0.03f;
            anyToDrop.AddCondition(AnimatorConditionMode.If, 0f, "DensityDrop");

            AnimatorStateTransition dropLanded = densityDropState.AddTransition(locomotionState);
            dropLanded.hasExitTime = false;
            dropLanded.duration = 0.06f;
            dropLanded.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

            // Fire & Hurt override triggers
            AnimatorStateTransition anyToFire = sm.AddAnyStateTransition(fireState);
            anyToFire.hasExitTime = false;
            anyToFire.duration = 0.02f;
            anyToFire.AddCondition(AnimatorConditionMode.If, 0f, "Fire");

            AnimatorStateTransition fireDone = fireState.AddTransition(locomotionState);
            fireDone.hasExitTime = true;
            fireDone.exitTime = 0.88f;
            fireDone.duration = 0.05f;

            AnimatorStateTransition anyToHurt = sm.AddAnyStateTransition(hurtState);
            anyToHurt.hasExitTime = false;
            anyToHurt.duration = 0.02f;
            anyToHurt.AddCondition(AnimatorConditionMode.If, 0f, "Hurt");

            AnimatorStateTransition hurtDone = hurtState.AddTransition(locomotionState);
            hurtDone.hasExitTime = true;
            hurtDone.exitTime = 0.9f;
            hurtDone.duration = 0.06f;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }
    }
}
#endif
