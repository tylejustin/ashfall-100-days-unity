using System.IO;
using Ashfall.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Ashfall.Editor
{
    public static class AshfallSceneBuilder
    {
        private const string ConfigFolder = "Assets/Ashfall/Config";
        private const string ConfigPath = "Assets/Ashfall/Config/AshfallVisualConfig.asset";
        private const string SceneFolder = "Assets/Ashfall/Scenes";
        private const string ScenePath = "Assets/Ashfall/Scenes/AshfallDistrict.unity";

        [MenuItem("Ashfall/Create Default Visual Config Asset")]
        public static AshfallVisualConfig CreateOrLoadVisualConfig()
        {
            EnsureFolder("Assets/Ashfall", "Config");
            AshfallVisualConfig cfg = AssetDatabase.LoadAssetAtPath<AshfallVisualConfig>(ConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<AshfallVisualConfig>();
                AssetDatabase.CreateAsset(cfg, ConfigPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[Ashfall] Created default Visual Config at " + ConfigPath);
            }
            return cfg;
        }

        [MenuItem("Ashfall/Build & Open Playable District")]
        public static void BuildAndOpenPlayableDistrict()
        {
            AshfallVisualConfig cfg = CreateOrLoadVisualConfig();
            EnsureFolder("Assets/Ashfall", "Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Orthographic Isometric Main Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.56f, 0.62f, 0.56f);
            camGo.AddComponent<AudioListener>();
            IsometricCameraRig rig = camGo.AddComponent<IsometricCameraRig>();
            rig.ApplyConfig(cfg);

            // 2. Directional Sun Light
            var lightGo = new GameObject("Directional Light");
            Light sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

            // 3. EventSystem (Unity 6 InputSystemUIInputModule with legacy fallback)
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esGo.AddComponent<InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif

            // 4. Ashfall Game + HUD Root
            var gameGo = new GameObject("AshfallGame");
            AshfallGameController ctrl = gameGo.AddComponent<AshfallGameController>();
            ctrl.visualConfig = cfg;
            ctrl.cameraRig = rig;
            ctrl.sunLight = sun;
            ctrl.initialScenarioId = "zombies";

            AshfallHudController hud = gameGo.AddComponent<AshfallHudController>();
            hud.gameController = ctrl;

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Register scene as index 0 in Build Settings
            var scenes = new EditorBuildSettingsScene[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorBuildSettings.scenes = scenes;

            AssetDatabase.SaveAssets();
            Debug.Log("[Ashfall] Playable District scene built and opened! Press Play to run.");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string combined = Path.Combine(parent, child).Replace("\\", "/");
            if (!AssetDatabase.IsValidFolder(combined))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
