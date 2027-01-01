using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.AI.Navigation;
using RedQueen.AI.Perception;
using RedQueen.AI.SintyaAI;
using RedQueen.Characters;
using RedQueen.Gameplay.Environment;
using RedQueen.Gameplay.Experiments;
using RedQueen.Gameplay.Interaction;
using RedQueen.Gameplay.Inventory;
using RedQueen.Gameplay.Player;
using RedQueen.Gameplay.Research;
using RedQueen.Systems.Audio;
using RedQueen.Systems.Camera;
using RedQueen.Systems.Core;
using RedQueen.Systems.GameManager;
using RedQueen.Systems.Input;
using RedQueen.UI;

namespace RedQueen.Editor
{
    public static class LaboratorySceneBuilder
    {
        private const string ScenesDir = "Assets/Scenes";
        private const string SettingsDir = "Assets/_Project/Settings";

        [MenuItem("RedQueen/1. Create Balanced URP Profiles (PC & Android)")]
        public static void CreateUrpProfiles()
        {
            Directory.CreateDirectory(Path.Combine(SettingsDir, "PC"));
            Directory.CreateDirectory(Path.Combine(SettingsDir, "Android"));

            var pcAsset = UniversalRenderPipelineAsset.Create(ScriptableObject.CreateInstance<UniversalRendererData>());
            pcAsset.renderScale = 1.0f;
            pcAsset.supportsHDR = true;
            pcAsset.msaaSampleCount = 2;
            pcAsset.shadowDistance = 35f;
            pcAsset.shadowCascadeCount = 2;
            AssetDatabase.CreateAsset(pcAsset, $"{SettingsDir}/PC/URP_Windows_Balanced.asset");

            var androidAsset = UniversalRenderPipelineAsset.Create(ScriptableObject.CreateInstance<UniversalRendererData>());
            androidAsset.renderScale = 0.85f;
            androidAsset.supportsHDR = true;
            androidAsset.msaaSampleCount = 2;
            androidAsset.shadowDistance = 18f;
            androidAsset.shadowCascadeCount = 1;
            AssetDatabase.CreateAsset(androidAsset, $"{SettingsDir}/Android/URP_Android_Balanced.asset");

            GraphicsSettings.defaultRenderPipeline = pcAsset;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[RedQueen] Created URP_Windows_Balanced and URP_Android_Balanced profiles.");
        }

        [MenuItem("RedQueen/2. Build Phase 1-5 Scenes & Lab Layout")]
        public static void BuildAllScenes()
        {
            Directory.CreateDirectory($"{ScenesDir}/Boot");
            Directory.CreateDirectory($"{ScenesDir}/MainMenu");
            Directory.CreateDirectory($"{ScenesDir}/Laboratory");
            Directory.CreateDirectory($"{ScenesDir}/Basement");

            BuildBootScene();
            BuildMainMenuScene();
            BuildLaboratoryScene();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{ScenesDir}/Boot/Boot.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/MainMenu/MainMenu.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/Laboratory/Laboratory.unity", true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[RedQueen] Built Boot, MainMenu, and 9-Zone Laboratory scenes with NavMesh.");
        }

        private static void BuildBootScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("RedQueen_Bootstrap");
            root.AddComponent<GameManager>();
            root.AddComponent<SceneLoader>();
            root.AddComponent<PlatformInputService>();
            root.AddComponent<AudioService>();

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Boot/Boot.unity");
        }

        private static void BuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var canvasGo = new GameObject("MainMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<MainMenuPresenter>();
            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/MainMenu/MainMenu.unity");
        }

        private static void BuildLaboratoryScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var envRoot = new GameObject("Laboratory_Complex");
            var navSurface = envRoot.AddComponent<NavMeshSurface>();
            var zoneRegistry = envRoot.AddComponent<LaboratoryZoneRegistry>();

            // Build interconnected 9-zone + Basement greybox layout with >= 3.0m doorways
            CreateRoom(envRoot.transform, "01_EntryAirlock", new Vector3(0f, 0f, -12f), new Vector3(6f, 3.6f, 6f));
            CreateRoom(envRoot.transform, "02_MainResearchHall", new Vector3(0f, 0f, 0f), new Vector3(14f, 4.0f, 14f));
            CreateRoom(envRoot.transform, "03_ExperimentBay", new Vector3(-13f, 0f, 0f), new Vector3(10f, 4.0f, 10f));
            CreateRoom(envRoot.transform, "04_MaterialStorage", new Vector3(-13f, 0f, 12f), new Vector3(8f, 3.6f, 8f));
            CreateRoom(envRoot.transform, "05_MedicalContainmentBay", new Vector3(13f, 0f, 0f), new Vector3(10f, 4.0f, 12f));
            CreateRoom(envRoot.transform, "06_ObservationRoom", new Vector3(13f, 0f, -12f), new Vector3(8f, 3.6f, 6f));
            CreateRoom(envRoot.transform, "07_ServerRedQueenCore", new Vector3(0f, 0f, 14f), new Vector3(10f, 4.2f, 10f));
            CreateRoom(envRoot.transform, "08_ControlRoom", new Vector3(12f, 0f, 13f), new Vector3(8f, 3.6f, 8f));
            CreateRoom(envRoot.transform, "09_SintyasSuite", new Vector3(23f, 0f, 0f), new Vector3(8f, 3.6f, 8f));
            CreateRoom(envRoot.transform, "10_BasementAccess", new Vector3(-12f, -4f, -12f), new Vector3(10f, 3.6f, 10f));

            // Core Services for standalone Laboratory playtesting
            var services = new GameObject("SceneServices");
            services.AddComponent<GameManager>();
            services.AddComponent<PlatformInputService>();
            services.AddComponent<AudioService>();
            services.AddComponent<InventoryHost>();

            // Player rig spawned in open Research Hall facing clear forward corridor
            var player = new GameObject("Player_JeeMiko");
            player.transform.position = new Vector3(0f, 0.05f, -4f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.radius = 0.35f;
            player.AddComponent<FirstPersonPlayerController>();
            player.AddComponent<JeeMikoAnimatorBridge>();

            var camGo = new GameObject("PlayerCamera");
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<FirstPersonCameraController>();
            camGo.AddComponent<InteractionDetector>();

            // Key Interactive Stations
            CreateStation<PowerPanelInteractable>("MainPowerPanel", new Vector3(-5.5f, 1.3f, -4f));
            CreateStation<WorkstationTerminalInteractable>("RedQueenTerminal", new Vector3(0f, 1.0f, 13f));
            CreateStation<ExperimentBenchInteractable>("CompoundingBench", new Vector3(-12f, 1.0f, 0f));
            CreateStation<InspectableDocumentInteractable>("ResearchNote_RQ4", new Vector3(2.2f, 1.0f, 1.5f));
            CreateStation<CollectibleItemInteractable>("NeuroSedative_Pickup", new Vector3(-11f, 1.0f, 10f));

            // Sintya AI in Containment Bay
            var wpRoot = new GameObject("SintyaWaypoints");
            var wp1 = CreateWaypoint(wpRoot.transform, "WP_Containment", new Vector3(13f, 0f, 0f));
            var wp2 = CreateWaypoint(wpRoot.transform, "WP_Hall", new Vector3(0f, 0f, 4f));
            var wp3 = CreateWaypoint(wpRoot.transform, "WP_Core", new Vector3(0f, 0f, 12f));
            zoneRegistry.SetWaypoints(new[] { wp1, wp2, wp3 });

            var sintya = new GameObject("Sintya_Subject");
            sintya.transform.position = new Vector3(13f, 0.05f, 2f);
            sintya.AddComponent<NavMeshAgent>();
            sintya.AddComponent<SintyaPerceptionSystem>();
            sintya.AddComponent<SintyaAnimatorBridge>();
            sintya.AddComponent<SintyaFacialExpressionDriver>();
            sintya.AddComponent<SintyaAgentController>();

            // Try instantiating staged character GLBs if glTFast already imported them
            TryAttachModelPrefab("Assets/ThirdParty/Characters/Sintya_Michelle/Michelle.glb", sintya.transform);
            TryAttachModelPrefab("Assets/ThirdParty/Characters/JeeMiko_ReadyPlayer/readyplayer.me.glb", player.transform);

            navSurface.BuildNavMesh();
            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Laboratory/Laboratory.unity");
        }

        private static void CreateRoom(Transform parent, string roomName, Vector3 center, Vector3 size)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = $"{roomName}_Floor";
            floor.transform.SetParent(parent, false);
            floor.transform.position = center + new Vector3(0f, -0.1f, 0f);
            floor.transform.localScale = new Vector3(size.x, 0.2f, size.z);
            floor.isStatic = true;
        }

        private static void CreateStation<T>(string name, Vector3 pos) where T : Component
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.9f, 1.0f, 0.7f);
            go.AddComponent<T>();
        }

        private static Transform CreateWaypoint(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go.transform;
        }

        private static void TryAttachModelPrefab(string assetPath, Transform parent)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (asset != null)
            {
                PrefabUtility.InstantiatePrefab(asset, parent);
            }
        }
    }
}
