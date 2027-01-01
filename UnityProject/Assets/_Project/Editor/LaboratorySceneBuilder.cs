using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.AI.Navigation;
using RedQueen.AI.HorrorDirector;
using RedQueen.AI.Perception;
using RedQueen.AI.SintyaAI;
using RedQueen.Characters;
using RedQueen.Gameplay.Environment;
using RedQueen.Gameplay.Experiments;
using RedQueen.Gameplay.Interaction;
using RedQueen.Gameplay.Inventory;
using RedQueen.Gameplay.Objectives;
using RedQueen.Gameplay.Player;
using RedQueen.Gameplay.Research;
using RedQueen.Systems.Audio;
using RedQueen.Systems.Camera;
using RedQueen.Systems.Dialogue;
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

        [MenuItem("RedQueen/2. Build All Phase 1-9 Scenes (Boot -> Ending)")]
        public static void BuildAllScenes()
        {
            foreach (string route in new[] { "Boot", "MainMenu", "Prologue", "Laboratory", "Basement", "Ending" })
            {
                Directory.CreateDirectory($"{ScenesDir}/{route}");
            }

            (AnimatorController jeeCtrl, AnimatorController sintyaCtrl) = UiAndAnimatorBuilder.BuildAnimatorControllers();
            var mats = UiAndAnimatorBuilder.BuildUrpMaterials();

            BuildBootScene();
            BuildMainMenuScene();
            BuildPrologueScene();
            BuildLaboratoryScene(jeeCtrl, sintyaCtrl, mats);
            BuildBasementScene(jeeCtrl, mats);
            BuildEndingScene();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{ScenesDir}/Boot/Boot.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/MainMenu/MainMenu.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/Prologue/Prologue.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/Laboratory/Laboratory.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/Basement/Basement.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/Ending/Ending.unity", true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[RedQueen] Built all 6 fully wired scenes, URP materials, UI canvases, and AnimatorControllers.");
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
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<MainMenuPresenter>();
            UiAndAnimatorBuilder.PopulateMainMenu(canvasGo);
            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/MainMenu/MainMenu.unity");
        }

        private static void BuildPrologueScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var mgr = new GameObject("PrologueDirector");
            mgr.AddComponent<DialogueRunner>();
            mgr.AddComponent<ObjectiveService>();
            mgr.AddComponent<PrologueSequenceController>();

            var ui = new GameObject("PrologueHud", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            ui.AddComponent<DialogueAndEndingPresenter>();
            UiAndAnimatorBuilder.PopulateStoryOrEndingHud(ui, showEndingRoot: false);

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Prologue/Prologue.unity");
        }

        private static void BuildLaboratoryScene(
            AnimatorController jeeCtrl,
            AnimatorController sintyaCtrl,
            (Material floorMat, Material wallMat, Material tileMat, Material metalMat) mats)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var envRoot = new GameObject("Laboratory_Complex");
            var navSurface = envRoot.AddComponent<NavMeshSurface>();
            var zoneRegistry = envRoot.AddComponent<LaboratoryZoneRegistry>();

            // Build enclosed 9-zone + Basement rooms with real ceilings, walls, doorways, and URP PBR materials
            CreateEnclosedRoom(envRoot.transform, "01_EntryAirlock", new Vector3(0f, 0f, -12f), new Vector3(6f, 3.6f, 6f), mats.floorMat, mats.wallMat);
            CreateEnclosedRoom(envRoot.transform, "02_MainResearchHall", new Vector3(0f, 0f, 0f), new Vector3(14f, 4.0f, 14f), mats.tileMat, mats.wallMat);
            CreateEnclosedRoom(envRoot.transform, "03_ExperimentBay", new Vector3(-13f, 0f, 0f), new Vector3(10f, 4.0f, 10f), mats.tileMat, mats.metalMat);
            CreateEnclosedRoom(envRoot.transform, "04_MaterialStorage", new Vector3(-13f, 0f, 12f), new Vector3(8f, 3.6f, 8f), mats.floorMat, mats.wallMat);
            CreateEnclosedRoom(envRoot.transform, "05_MedicalContainmentBay", new Vector3(13f, 0f, 0f), new Vector3(10f, 4.0f, 12f), mats.tileMat, mats.metalMat);
            CreateEnclosedRoom(envRoot.transform, "06_ObservationRoom", new Vector3(13f, 0f, -12f), new Vector3(8f, 3.6f, 6f), mats.floorMat, mats.wallMat);
            CreateEnclosedRoom(envRoot.transform, "07_ServerRedQueenCore", new Vector3(0f, 0f, 14f), new Vector3(10f, 4.2f, 10f), mats.metalMat, mats.metalMat);
            CreateEnclosedRoom(envRoot.transform, "08_ControlRoom", new Vector3(12f, 0f, 13f), new Vector3(8f, 3.6f, 8f), mats.tileMat, mats.wallMat);
            CreateEnclosedRoom(envRoot.transform, "09_SintyasSuite", new Vector3(23f, 0f, 0f), new Vector3(8f, 3.6f, 8f), mats.floorMat, mats.wallMat);
            CreateEnclosedRoom(envRoot.transform, "10_BasementStairwell", new Vector3(-12f, 0f, -12f), new Vector3(8f, 3.6f, 8f), mats.floorMat, mats.wallMat);

            // Real Poly Haven FBX props staged inside the lab
            TryAttachModelPrefab("Assets/ThirdParty/PolyHaven/Models/HangingIndustrialLamp/hanging_industrial_lamp_1k.fbx", envRoot.transform, new Vector3(0f, 3.3f, 0f));
            TryAttachModelPrefab("Assets/ThirdParty/PolyHaven/Models/DrawerCabinet/drawer_cabinet_1k.fbx", envRoot.transform, new Vector3(-11f, 0f, 10f));
            TryAttachModelPrefab("Assets/ThirdParty/PolyHaven/Models/DeskLampArm01/desk_lamp_arm_01_1k.fbx", envRoot.transform, new Vector3(2.2f, 1.0f, 1.5f));
            TryAttachModelPrefab("Assets/ThirdParty/PolyHaven/Models/BinderNotebook/binder_notebook_1k.fbx", envRoot.transform, new Vector3(1.8f, 1.0f, 1.5f));
            TryAttachModelPrefab("Assets/ThirdParty/PolyHaven/Models/BleachBottle/bleach_bottle_1k.fbx", envRoot.transform, new Vector3(-12f, 1.0f, 0.4f));

            var services = new GameObject("SceneServices");
            services.AddComponent<GameManager>();
            services.AddComponent<PlatformInputService>();
            services.AddComponent<AudioService>();
            services.AddComponent<InventoryHost>();
            services.AddComponent<DialogueRunner>();
            services.AddComponent<ObjectiveService>();
            var director = services.AddComponent<HorrorDirectorController>();

            GameObject player = SpawnPlayer(new Vector3(0f, 0.05f, -4f), jeeCtrl);
            var playerCtrl = player.GetComponent<FirstPersonPlayerController>();

            CreateStation<PowerPanelInteractable>("MainPowerPanel", new Vector3(-5.5f, 1.3f, -4f), mats.metalMat);
            CreateStation<WorkstationTerminalInteractable>("RedQueenTerminal", new Vector3(0f, 1.0f, 13f), mats.metalMat);
            CreateStation<ExperimentBenchInteractable>("CompoundingBench", new Vector3(-12f, 1.0f, 0f), mats.tileMat);
            CreateStation<InspectableDocumentInteractable>("ResearchNote_RQ4", new Vector3(2.2f, 0.5f, 1.5f), mats.wallMat);
            CreateStation<CollectibleItemInteractable>("NeuroSedative_Pickup", new Vector3(-11f, 0.5f, 10f), mats.tileMat);
            CreateStation<SceneTransitionTriggerInteractable>("BasementStairAccess", new Vector3(-12f, 1.0f, -12f), mats.metalMat);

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
            var sintyaCtrlComp = sintya.AddComponent<SintyaAgentController>();

            TryAttachModelPrefab("Assets/ThirdParty/Characters/Sintya_Michelle/Michelle.glb", sintya.transform, Vector3.zero, sintyaCtrl);
            TryAttachModelPrefab("Assets/ThirdParty/Characters/JeeMiko_ReadyPlayer/readyplayer.me.glb", player.transform, Vector3.zero, jeeCtrl);

            var hudCanvas = new GameObject("GameplayHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            hudCanvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            hudCanvas.AddComponent<HudPresenter>();
            hudCanvas.AddComponent<PauseMenuController>();
            hudCanvas.AddComponent<ResearchTerminalUI>();
            hudCanvas.AddComponent<DialogueAndEndingPresenter>();
            hudCanvas.AddComponent<MobileControlsOverlay>();
            UiAndAnimatorBuilder.PopulateGameplayHud(hudCanvas);
            UiAndAnimatorBuilder.BindSynthesizedAudio(playerCtrl, sintyaCtrlComp, director);

            navSurface.BuildNavMesh();
            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Laboratory/Laboratory.unity");
        }

        private static void BuildBasementScene(AnimatorController jeeCtrl, (Material floorMat, Material wallMat, Material tileMat, Material metalMat) mats)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var env = new GameObject("Basement_Complex");
            var nav = env.AddComponent<NavMeshSurface>();
            CreateEnclosedRoom(env.transform, "Basement_BackupGenerator", Vector3.zero, new Vector3(16f, 3.6f, 16f), mats.floorMat, mats.wallMat);
            SpawnPlayer(new Vector3(0f, 0.05f, -5f), jeeCtrl);
            CreateStation<PowerPanelInteractable>("BackupGeneratorPanel", new Vector3(-4f, 1.3f, 0f), mats.metalMat);
            CreateStation<SceneTransitionTriggerInteractable>("CoreShutdownConsole", new Vector3(0f, 1.0f, 6f), mats.metalMat);

            var hud = new GameObject("GameplayHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            hud.AddComponent<HudPresenter>();
            hud.AddComponent<PauseMenuController>();
            hud.AddComponent<ResearchTerminalUI>();
            hud.AddComponent<DialogueAndEndingPresenter>();
            hud.AddComponent<MobileControlsOverlay>();
            UiAndAnimatorBuilder.PopulateGameplayHud(hud);

            nav.BuildNavMesh();
            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Basement/Basement.unity");
        }

        private static void BuildEndingScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var canvas = new GameObject("EndingCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.AddComponent<DialogueAndEndingPresenter>();
            UiAndAnimatorBuilder.PopulateStoryOrEndingHud(canvas, showEndingRoot: true);
            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Ending/Ending.unity");
        }

        private static GameObject SpawnPlayer(Vector3 position, AnimatorController jeeCtrl)
        {
            var player = new GameObject("Player_JeeMiko");
            player.transform.position = position;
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
            return player;
        }

        private static void CreateEnclosedRoom(Transform parent, string roomName, Vector3 center, Vector3 size, Material floorMat, Material wallMat)
        {
            var room = new GameObject(roomName);
            room.transform.SetParent(parent, false);
            room.transform.position = center;

            CreateBox($"{roomName}_Floor", room.transform, new Vector3(0f, -0.1f, 0f), new Vector3(size.x, 0.2f, size.z), floorMat);
            CreateBox($"{roomName}_Ceiling", room.transform, new Vector3(0f, size.y, 0f), new Vector3(size.x, 0.2f, size.z), wallMat);

            // Split perimeter walls around 3.2m doorways on N/S/E/W so player & Sintya navigate cleanly between rooms
            float doorWidth = 3.2f;
            float sideX = Mathf.Max(0.5f, (size.x - doorWidth) * 0.5f);
            float sideZ = Mathf.Max(0.5f, (size.z - doorWidth) * 0.5f);
            float wallY = size.y * 0.5f;

            CreateBox($"{roomName}_WallN_L", room.transform, new Vector3(-size.x * 0.5f + sideX * 0.5f, wallY, size.z * 0.5f), new Vector3(sideX, size.y, 0.25f), wallMat);
            CreateBox($"{roomName}_WallN_R", room.transform, new Vector3(size.x * 0.5f - sideX * 0.5f, wallY, size.z * 0.5f), new Vector3(sideX, size.y, 0.25f), wallMat);
            CreateBox($"{roomName}_WallS_L", room.transform, new Vector3(-size.x * 0.5f + sideX * 0.5f, wallY, -size.z * 0.5f), new Vector3(sideX, size.y, 0.25f), wallMat);
            CreateBox($"{roomName}_WallS_R", room.transform, new Vector3(size.x * 0.5f - sideX * 0.5f, wallY, -size.z * 0.5f), new Vector3(sideX, size.y, 0.25f), wallMat);
            CreateBox($"{roomName}_WallW_L", room.transform, new Vector3(-size.x * 0.5f, wallY, -size.z * 0.5f + sideZ * 0.5f), new Vector3(0.25f, size.y, sideZ), wallMat);
            CreateBox($"{roomName}_WallW_R", room.transform, new Vector3(-size.x * 0.5f, wallY, size.z * 0.5f - sideZ * 0.5f), new Vector3(0.25f, size.y, sideZ), wallMat);
            CreateBox($"{roomName}_WallE_L", room.transform, new Vector3(size.x * 0.5f, wallY, -size.z * 0.5f + sideZ * 0.5f), new Vector3(0.25f, size.y, sideZ), wallMat);
            CreateBox($"{roomName}_WallE_R", room.transform, new Vector3(size.x * 0.5f, wallY, size.z * 0.5f - sideZ * 0.5f), new Vector3(0.25f, size.y, sideZ), wallMat);

            // Overhead zone light
            var lightGo = new GameObject($"{roomName}_Light");
            lightGo.transform.SetParent(room.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, size.y - 0.5f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = Mathf.Max(size.x, size.z) * 1.15f;
            light.intensity = 1.6f;
            light.color = new Color(0.84f, 0.90f, 0.96f);
        }

        private static void CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.isStatic = true;
            if (mat != null)
            {
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }
        }

        private static void CreateStation<T>(string name, Vector3 pos, Material mat) where T : Component
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.9f, 1.0f, 0.7f);
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            go.AddComponent<T>();
        }

        private static Transform CreateWaypoint(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go.transform;
        }

        private static void TryAttachModelPrefab(string assetPath, Transform parent, Vector3 localPos, AnimatorController ctrl = null)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (asset == null) return;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            instance.transform.localPosition = localPos;
            if (ctrl != null)
            {
                var anim = instance.GetComponentInChildren<Animator>();
                if (anim != null) anim.runtimeAnimatorController = ctrl;
            }
        }
    }
}
