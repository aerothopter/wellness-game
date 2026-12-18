using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Caravan.EditorTools
{
    // One-time setup for a project that started as plain files: URP asset, player settings, and the look-test
    // scene. Runs on the first editor load that finds no render pipeline; rerun from Caravan > Run project setup.
    [InitializeOnLoad]
    static class ProjectSetup
    {
        const string SettingsDir = "Assets/Settings";
        const string ScenePath = "Assets/Scenes/LookTest.unity";

        static ProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (GraphicsSettings.defaultRenderPipeline == null) Run();
            };
        }

        [MenuItem("Caravan/Run project setup")]
        static void Run()
        {
            Directory.CreateDirectory(SettingsDir);
            var rendererPath = SettingsDir + "/Caravan_Renderer.asset";
            var urpPath = SettingsDir + "/Caravan_URP.asset";

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(urpPath);
            if (urp == null)
            {
                urp = UniversalRenderPipelineAsset.Create(renderer);
                urp.supportsHDR = true; // bloom needs HDR for the lamp and fireflies
                urp.shadowDistance = 40f;
                AssetDatabase.CreateAsset(urp, urpPath);
            }

            GraphicsSettings.defaultRenderPipeline = urp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(current, false);

            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorSceneManager.OpenScene(ScenePath);

            AssetDatabase.SaveAssets();
            Debug.Log("Caravan: project setup done. Press Play in the LookTest scene.");
        }
    }
}
