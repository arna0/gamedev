using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using TMPro;

namespace KineticShadow.Escape
{
    public static class EscapeSetup
    {
        const string Folder="Assets/_Project/";
        public const string Scene=Folder+"Extraction.unity";
        const string Pipeline="Packages/com.unity.render-pipelines.universal/Runtime/";

        [MenuItem("Kinetic Shadow/Apply jury tuning")]
        public static void TuneShowcase()
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene=EditorSceneManager.OpenScene(Scene);
            var inspector=new SerializedObject(Object.FindAnyObjectByType<EscapeGame>());
            inspector.FindProperty("hospitalGap").floatValue=16f;
            inspector.FindProperty("furnaceGap").floatValue=18f;
            inspector.FindProperty("furnaceGravity").floatValue=12.26f;
            inspector.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException(Scene);
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Standalone,ManagedStrippingLevel.Medium);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Kinetic Shadow/Rebuild Extraction scene")]
        public static void Generate()
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if(!Application.isBatchMode && !EditorUtility.DisplayDialog("Rebuild Extraction",
                "Replace Extraction.unity with the generated scene and set it as the build scene?","Rebuild","Cancel")) return;
            var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var names=tags.FindProperty("layers");
            string[] reserved={"Runner","Ground","Destructible","Projectile","Squad","Anchor","Debris"};
            for(int i=0;i<reserved.Length;i++)
            {
                var field=names.GetArrayElementAtIndex(8+i);
                if(field.stringValue.Length>0 && field.stringValue!=reserved[i])
                    throw new System.InvalidOperationException("Layer in use: "+field.stringValue);
                field.stringValue=reserved[i];
            }
            tags.ApplyModifiedPropertiesWithoutUndo();
            string path=Folder+"RooftopRenderer.asset";
            var renderer=AssetDatabase.LoadAssetAtPath<Renderer2DData>(path);
            if(!renderer)
            {
                renderer=ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(renderer,path);
            }
            var data=new SerializedObject(renderer);
            data.FindProperty("m_PostProcessData").objectReferenceValue=
                AssetDatabase.LoadAssetAtPath<PostProcessData>(Pipeline+"Data/PostProcessData.asset");
            data.ApplyModifiedPropertiesWithoutUndo();
            foreach(string tier in new[]{"Mobile","PC"})
            {
                var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/"+tier+"_RPAsset.asset");
                var serialized=new SerializedObject(pipeline);
                var list=serialized.FindProperty("m_RendererDataList");
                if(list.arraySize<2) list.arraySize=2;
                list.GetArrayElementAtIndex(1).objectReferenceValue=renderer;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Rooftop Camera").AddComponent<Camera>();
            camera.tag="MainCamera";
            camera.orthographic=true;
            camera.orthographicSize=3.05f;
            camera.transform.position=new Vector3(-1.35f,1.35f,-10);
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.allowHDR=true;
            var settings=camera.GetUniversalAdditionalCameraData();
            settings.SetRenderer(1);
            settings.renderPostProcessing=true;
            var game=new GameObject("Kinetic Shadow").AddComponent<EscapeGame>();
            game.view=camera;
            game.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            game.lit=MaterialFor("Lit");
            game.unlit=MaterialFor("Unlit");
            game.sprites=AssetDatabase.LoadAssetAtPath<KineticSpriteVault>("Assets/_Project/SpriteVault.asset");
            if(!game.font || !game.lit || !game.unlit || renderer.lightBlendStyles.Length==0)
                throw new System.InvalidOperationException("Missing rendering resources");
            if(!EditorSceneManager.SaveScene(scene,Scene)) throw new System.IO.IOException(Scene);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
            AssetDatabase.SaveAssets();
            Debug.Log("EXTRACTION SETUP OK");
        }

        /// <summary>
        /// Non-interactive helper to bind SpriteVault onto EscapeGame in Extraction.unity without modal dialogs.
        /// </summary>
        public static string BindSpriteVaultInExtractionScene()
        {
            var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
            var game = Object.FindFirstObjectByType<EscapeGame>();
            var vault = AssetDatabase.LoadAssetAtPath<KineticSpriteVault>("Assets/_Project/SpriteVault.asset");
            if (!game || !vault)
                throw new System.InvalidOperationException($"Missing EscapeGame ({game != null}) or SpriteVault ({vault != null}).");
            game.sprites = vault;
            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            AssetDatabase.SaveAssets();
            return $"Bound SpriteVault ({vault.runnerSprint?.Length ?? 0} sprint, {vault.implants?.Length ?? 0} implants, {vault.weapons?.Length ?? 0} weapons, keyArt={vault.mainMenuKeyArt != null}) to EscapeGame in {Scene}.";
        }

        static Material MaterialFor(string name)
        {
            string path=Folder+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat)
            {
                mat=new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-"+name+"-Default"));
                AssetDatabase.CreateAsset(mat,path);
            }
            return mat;
        }
    }
}
