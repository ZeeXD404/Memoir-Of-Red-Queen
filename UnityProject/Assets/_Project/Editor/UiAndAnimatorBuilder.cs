using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using RedQueen.AI.HorrorDirector;
using RedQueen.AI.SintyaAI;
using RedQueen.Gameplay.Player;
using RedQueen.UI;

namespace RedQueen.Editor
{
    public static class UiAndAnimatorBuilder
    {
        public static Font DefaultFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        public static (AnimatorController jee, AnimatorController sintya) BuildAnimatorControllers()
        {
            Directory.CreateDirectory("Assets/_Project/Characters/JeeMiko");
            Directory.CreateDirectory("Assets/_Project/Characters/Sintya");

            AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/Characters/Soldier_Fallback/Soldier.glb")
                .OfType<AnimationClip>().ToArray();
            AnimationClip idleClip = clips.FirstOrDefault(c => c.name.Contains("Idle"));
            AnimationClip walkClip = clips.FirstOrDefault(c => c.name.Contains("Walk"));
            AnimationClip runClip = clips.FirstOrDefault(c => c.name.Contains("Run"));

            var jeeCtrl = AnimatorController.CreateAnimatorControllerAtPath("Assets/_Project/Characters/JeeMiko/JeeMiko.controller");
            jeeCtrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            jeeCtrl.AddParameter("IsCrouching", AnimatorControllerParameterType.Bool);
            jeeCtrl.AddParameter("Interact", AnimatorControllerParameterType.Trigger);
            var jRoot = jeeCtrl.layers[0].stateMachine;
            var jIdle = jRoot.AddState("Idle");
            jIdle.motion = idleClip;
            var jWalk = jRoot.AddState("Walk");
            jWalk.motion = walkClip;
            var t1 = jIdle.AddTransition(jWalk);
            t1.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");
            var t2 = jWalk.AddTransition(jIdle);
            t2.AddCondition(AnimatorConditionMode.Less, 0.10f, "Speed");

            var sintyaCtrl = AnimatorController.CreateAnimatorControllerAtPath("Assets/_Project/Characters/Sintya/Sintya.controller");
            sintyaCtrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            sintyaCtrl.AddParameter("StateIndex", AnimatorControllerParameterType.Int);
            sintyaCtrl.AddParameter("Aggression", AnimatorControllerParameterType.Float);
            sintyaCtrl.AddParameter("Awaken", AnimatorControllerParameterType.Trigger);
            sintyaCtrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            var sRoot = sintyaCtrl.layers[0].stateMachine;
            var sIdle = sRoot.AddState("Dormant_Idle");
            sIdle.motion = idleClip;
            var sWalk = sRoot.AddState("Wandering");
            sWalk.motion = walkClip;
            var sPursue = sRoot.AddState("Pursuing");
            sPursue.motion = runClip != null ? runClip : walkClip;

            var st1 = sIdle.AddTransition(sWalk);
            st1.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");
            var st2 = sWalk.AddTransition(sPursue);
            st2.AddCondition(AnimatorConditionMode.Greater, 3.0f, "Speed");
            var st3 = sPursue.AddTransition(sIdle);
            st3.AddCondition(AnimatorConditionMode.Less, 0.15f, "Speed");

            AssetDatabase.SaveAssets();
            return (jeeCtrl, sintyaCtrl);
        }

        public static (Material floorMat, Material wallMat, Material tileMat, Material metalMat) BuildUrpMaterials()
        {
            Directory.CreateDirectory("Assets/_Project/Art/Materials");
            Material floor = CreateLitMaterial("Mat_ConcreteFloor02",
                "Assets/ThirdParty/PolyHaven/Textures/ConcreteFloor02/concrete_floor_02_diff_1k.jpg",
                "Assets/ThirdParty/PolyHaven/Textures/ConcreteFloor02/concrete_floor_02_nor_gl_1k.jpg",
                "Assets/ThirdParty/PolyHaven/Textures/ConcreteFloor02/concrete_floor_02_ao_1k.jpg", 0.05f, 0.42f);
            Material wall = CreateLitMaterial("Mat_BrushedConcrete",
                "Assets/ThirdParty/PolyHaven/Textures/BrushedConcrete/brushed_concrete_diff_1k.jpg",
                "Assets/ThirdParty/PolyHaven/Textures/BrushedConcrete/brushed_concrete_nor_gl_1k.jpg",
                "Assets/ThirdParty/PolyHaven/Textures/BrushedConcrete/brushed_concrete_ao_1k.jpg", 0.02f, 0.35f);
            Material tile = CreateLitMaterial("Mat_AntiSkidTiles",
                "Assets/ThirdParty/PolyHaven/Textures/AntiSkidTiles/anti_skid_tiles_diff_1k.jpg",
                "Assets/ThirdParty/PolyHaven/Textures/AntiSkidTiles/anti_skid_tiles_nor_gl_1k.jpg",
                "Assets/ThirdParty/PolyHaven/Textures/AntiSkidTiles/anti_skid_tiles_ao_1k.jpg", 0.05f, 0.58f);
            Material metal = CreateLitMaterial("Mat_BlueMetalPlate",
                "Assets/ThirdParty/PolyHaven/Textures/BlueMetalPlate/blue_metal_plate_diff_1k.jpg",
                "Assets/ThirdParty/PolyHaven/Textures/BlueMetalPlate/blue_metal_plate_nor_gl_1k.jpg",
                "Assets/ThirdParty/PolyHaven/Textures/BlueMetalPlate/blue_metal_plate_ao_1k.jpg", 0.72f, 0.55f);
            AssetDatabase.SaveAssets();
            return (floor, wall, tile, metal);
        }

        private static Material CreateLitMaterial(string matName, string diffPath, string nrmPath, string aoPath, float metallic, float smoothness)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(urpLit);
            var diff = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
            var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
            var ao = AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath);
            if (diff != null) mat.SetTexture("_BaseMap", diff);
            if (nrm != null) mat.SetTexture("_BumpMap", nrm);
            if (ao != null) mat.SetTexture("_OcclusionMap", ao);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, $"Assets/_Project/Art/Materials/{matName}.mat");
            return mat;
        }

        public static void PopulateMainMenu(GameObject canvasGo)
        {
            EnsureEventSystem();
            var presenter = canvasGo.GetComponent<MainMenuPresenter>();
            var bg = CreatePanel(canvasGo.transform, "Backdrop", new Color(0.05f, 0.06f, 0.08f, 1f));
            StretchFull(bg.GetComponent<RectTransform>());

            CreateText(bg.transform, "Title", "MEMOIR OF RED QUEEN", 44, new Vector2(0f, 180f), new Vector2(720f, 70f), TextAnchor.MiddleCenter);
            Text status = CreateText(bg.transform, "StatusText", "Research Session", 18, new Vector2(0f, 120f), new Vector2(520f, 36f), TextAnchor.MiddleCenter);

            Button btnNew = CreateButton(bg.transform, "Btn_NewGame", "NEW RESEARCH", new Vector2(0f, 40f), new Vector2(280f, 48f));
            Button btnCont = CreateButton(bg.transform, "Btn_Continue", "CONTINUE", new Vector2(0f, -20f), new Vector2(280f, 48f));
            Button btnSet = CreateButton(bg.transform, "Btn_Settings", "SETTINGS", new Vector2(0f, -80f), new Vector2(280f, 48f));
            Button btnQuit = CreateButton(bg.transform, "Btn_Quit", "EXIT", new Vector2(0f, -140f), new Vector2(280f, 48f));

            GameObject settingsPanel = BuildSettingsPanel(canvasGo.transform);
            settingsPanel.SetActive(false);

            var so = new SerializedObject(presenter);
            so.FindProperty("newGameButton").objectReferenceValue = btnNew;
            so.FindProperty("continueButton").objectReferenceValue = btnCont;
            so.FindProperty("settingsButton").objectReferenceValue = btnSet;
            so.FindProperty("quitButton").objectReferenceValue = btnQuit;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            so.FindProperty("subtitleStatusText").objectReferenceValue = status;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void PopulateGameplayHud(GameObject canvasGo)
        {
            EnsureEventSystem();
            var hud = canvasGo.GetComponent<HudPresenter>();
            var pause = canvasGo.GetComponent<PauseMenuController>();
            var terminal = canvasGo.GetComponent<ResearchTerminalUI>();
            var storyUi = canvasGo.GetComponent<DialogueAndEndingPresenter>();
            var mobile = canvasGo.GetComponent<MobileControlsOverlay>();

            // Crosshair
            GameObject cross = CreatePanel(canvasGo.transform, "Crosshair", new Color(0.95f, 0.95f, 0.95f, 0.85f));
            var crossRt = cross.GetComponent<RectTransform>();
            crossRt.sizeDelta = new Vector2(6f, 6f);

            // Top Objective + Sintya Telemetry
            Text objText = CreateText(canvasGo.transform, "ObjectiveText", "OBJECTIVE: Explore Laboratory", 18, new Vector2(0f, 380f), new Vector2(820f, 36f), TextAnchor.MiddleCenter);
            Text badgeText = CreateText(canvasGo.transform, "SintyaBadge", "Subject: Dormant | Stability: 72%", 15, new Vector2(0f, 348f), new Vector2(520f, 28f), TextAnchor.MiddleCenter);
            Text notifText = CreateText(canvasGo.transform, "NotificationText", "", 18, new Vector2(0f, 240f), new Vector2(760f, 40f), TextAnchor.MiddleCenter);

            // Interaction Prompt
            GameObject promptRoot = CreatePanel(canvasGo.transform, "PromptRoot", new Color(0f, 0f, 0f, 0.65f));
            promptRoot.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -90f);
            promptRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(440f, 44f);
            Text promptLbl = CreateText(promptRoot.transform, "PromptLabel", "[E] Interact", 18, Vector2.zero, new Vector2(420f, 38f), TextAnchor.MiddleCenter);

            // Subtitle Root
            GameObject subRoot = CreatePanel(canvasGo.transform, "SubtitleRoot", new Color(0f, 0f, 0f, 0.72f));
            subRoot.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -290f);
            subRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(820f, 84f);
            Text subSpk = CreateText(subRoot.transform, "Speaker", "", 16, new Vector2(0f, 20f), new Vector2(780f, 26f), TextAnchor.MiddleCenter);
            Text subBody = CreateText(subRoot.transform, "Subtitle", "", 17, new Vector2(0f, -14f), new Vector2(780f, 44f), TextAnchor.MiddleCenter);

            // Document Modal
            GameObject docRoot = CreatePanel(canvasGo.transform, "DocumentModal", new Color(0.08f, 0.09f, 0.11f, 0.95f));
            docRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(640f, 420f);
            Text docTitle = CreateText(docRoot.transform, "DocTitle", "Document", 24, new Vector2(0f, 160f), new Vector2(580f, 40f), TextAnchor.MiddleCenter);
            Text docBody = CreateText(docRoot.transform, "DocBody", "", 17, new Vector2(0f, 10f), new Vector2(580f, 230f), TextAnchor.UpperLeft);
            Button docClose = CreateButton(docRoot.transform, "Btn_CloseDoc", "CLOSE", new Vector2(0f, -160f), new Vector2(180f, 42f));

            // Pause & GameOver
            GameObject pauseRoot = CreatePanel(canvasGo.transform, "PauseRoot", new Color(0.04f, 0.05f, 0.07f, 0.92f));
            StretchFull(pauseRoot.GetComponent<RectTransform>());
            CreateText(pauseRoot.transform, "PauseTitle", "PAUSED", 34, new Vector2(0f, 170f), new Vector2(360f, 50f), TextAnchor.MiddleCenter);
            Button bResume = CreateButton(pauseRoot.transform, "Btn_Resume", "RESUME", new Vector2(0f, 90f), new Vector2(260f, 44f));
            Button bSave = CreateButton(pauseRoot.transform, "Btn_Save", "SAVE SLOT 0", new Vector2(0f, 35f), new Vector2(260f, 44f));
            Button bLoad = CreateButton(pauseRoot.transform, "Btn_Load", "LOAD SLOT 0", new Vector2(0f, -20f), new Vector2(260f, 44f));
            Button bSet = CreateButton(pauseRoot.transform, "Btn_Settings", "SETTINGS", new Vector2(0f, -75f), new Vector2(260f, 44f));
            Button bMenu = CreateButton(pauseRoot.transform, "Btn_MainMenu", "MAIN MENU", new Vector2(0f, -130f), new Vector2(260f, 44f));
            Text saveStatus = CreateText(pauseRoot.transform, "SaveStatus", "", 16, new Vector2(0f, -185f), new Vector2(500f, 32f), TextAnchor.MiddleCenter);
            GameObject settingsPanel = BuildSettingsPanel(pauseRoot.transform);
            settingsPanel.SetActive(false);

            GameObject gameOverRoot = CreatePanel(canvasGo.transform, "GameOverRoot", new Color(0.20f, 0.02f, 0.02f, 0.94f));
            StretchFull(gameOverRoot.GetComponent<RectTransform>());
            CreateText(gameOverRoot.transform, "GameOverTitle", "CONTAINMENT LOST", 42, new Vector2(0f, 60f), new Vector2(600f, 60f), TextAnchor.MiddleCenter);

            // Research Terminal UI
            GameObject termRoot = CreatePanel(canvasGo.transform, "ResearchTerminalRoot", new Color(0.03f, 0.08f, 0.09f, 0.95f));
            termRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(680f, 460f);
            CreateText(termRoot.transform, "TermHeader", "RED QUEEN NEURAL TERMINAL", 24, new Vector2(0f, 190f), new Vector2(600f, 40f), TextAnchor.MiddleCenter);
            Text termSubj = CreateText(termRoot.transform, "SubjectReadout", "SUBJECT: SINTYA", 16, new Vector2(0f, 145f), new Vector2(620f, 32f), TextAnchor.MiddleCenter);
            Slider syncSlider = CreateSlider(termRoot.transform, "NeuralSyncSlider", new Vector2(0f, 80f), 0.1f, 1f, 0.65f);
            Slider dampSlider = CreateSlider(termRoot.transform, "DampingSlider", new Vector2(0f, 20f), 0.05f, 1f, 0.75f);
            Button btnRunIter = CreateButton(termRoot.transform, "Btn_RunIteration", "RUN NEURAL ITERATION", new Vector2(-135f, -55f), new Vector2(240f, 44f));
            Button btnAdmin = CreateButton(termRoot.transform, "Btn_AdminRQ4", "ADMINISTER RQ-4", new Vector2(135f, -55f), new Vector2(240f, 44f));
            Text termLog = CreateText(termRoot.transform, "TelemetryLog", "Ready.", 15, new Vector2(0f, -125f), new Vector2(620f, 64f), TextAnchor.MiddleCenter);
            Button btnTermClose = CreateButton(termRoot.transform, "Btn_CloseTerm", "CLOSE", new Vector2(0f, -190f), new Vector2(180f, 40f));

            // Mobile Overlay
            GameObject mobSafe = CreatePanel(canvasGo.transform, "MobileSafeArea", new Color(0f, 0f, 0f, 0f));
            StretchFull(mobSafe.GetComponent<RectTransform>());
            GameObject joyOuter = CreatePanel(mobSafe.transform, "JoystickOuter", new Color(1f, 1f, 1f, 0.15f));
            joyOuter.GetComponent<RectTransform>().anchoredPosition = new Vector2(-420f, -220f);
            joyOuter.GetComponent<RectTransform>().sizeDelta = new Vector2(160f, 160f);
            GameObject joyInner = CreatePanel(joyOuter.transform, "JoystickHandle", new Color(1f, 1f, 1f, 0.45f));
            joyInner.GetComponent<RectTransform>().sizeDelta = new Vector2(64f, 64f);
            Button mInteract = CreateButton(mobSafe.transform, "Mob_Interact", "USE", new Vector2(440f, -150f), new Vector2(110f, 56f));
            Button mSprint = CreateButton(mobSafe.transform, "Mob_Sprint", "RUN", new Vector2(320f, -230f), new Vector2(96f, 48f));
            Button mCrouch = CreateButton(mobSafe.transform, "Mob_Crouch", "DUCK", new Vector2(440f, -230f), new Vector2(96f, 48f));
            Button mLight = CreateButton(mobSafe.transform, "Mob_Light", "LAMP", new Vector2(320f, -150f), new Vector2(96f, 48f));
            Button mPause = CreateButton(mobSafe.transform, "Mob_Pause", "||", new Vector2(540f, 340f), new Vector2(64f, 48f));

            // Bind SerializedObject references cleanly
            var soHud = new SerializedObject(hud);
            soHud.FindProperty("promptRoot").objectReferenceValue = promptRoot;
            soHud.FindProperty("promptLabel").objectReferenceValue = promptLbl;
            soHud.FindProperty("documentModalRoot").objectReferenceValue = docRoot;
            soHud.FindProperty("documentTitleText").objectReferenceValue = docTitle;
            soHud.FindProperty("documentBodyText").objectReferenceValue = docBody;
            soHud.FindProperty("closeDocumentButton").objectReferenceValue = docClose;
            soHud.FindProperty("notificationText").objectReferenceValue = notifText;
            soHud.FindProperty("sintyaTelemetryBadge").objectReferenceValue = badgeText;
            soHud.ApplyModifiedPropertiesWithoutUndo();

            var soPause = new SerializedObject(pause);
            soPause.FindProperty("pauseRoot").objectReferenceValue = pauseRoot;
            soPause.FindProperty("gameOverRoot").objectReferenceValue = gameOverRoot;
            soPause.FindProperty("resumeButton").objectReferenceValue = bResume;
            soPause.FindProperty("saveButton").objectReferenceValue = bSave;
            soPause.FindProperty("loadButton").objectReferenceValue = bLoad;
            soPause.FindProperty("settingsButton").objectReferenceValue = bSet;
            soPause.FindProperty("mainMenuButton").objectReferenceValue = bMenu;
            soPause.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            soPause.FindProperty("statusFeedbackText").objectReferenceValue = saveStatus;
            soPause.ApplyModifiedPropertiesWithoutUndo();

            var soTerm = new SerializedObject(terminal);
            soTerm.FindProperty("terminalRoot").objectReferenceValue = termRoot;
            soTerm.FindProperty("neuralSyncSlider").objectReferenceValue = syncSlider;
            soTerm.FindProperty("dampingFilterSlider").objectReferenceValue = dampSlider;
            soTerm.FindProperty("runIterationButton").objectReferenceValue = btnRunIter;
            soTerm.FindProperty("injectStabilizerButton").objectReferenceValue = btnAdmin;
            soTerm.FindProperty("closeButton").objectReferenceValue = btnTermClose;
            soTerm.FindProperty("telemetryOutputText").objectReferenceValue = termLog;
            soTerm.FindProperty("subjectStatusText").objectReferenceValue = termSubj;
            soTerm.ApplyModifiedPropertiesWithoutUndo();

            var soStory = new SerializedObject(storyUi);
            soStory.FindProperty("activeObjectiveText").objectReferenceValue = objText;
            soStory.FindProperty("subtitleRoot").objectReferenceValue = subRoot;
            soStory.FindProperty("subtitleSpeakerText").objectReferenceValue = subSpk;
            soStory.FindProperty("subtitleBodyText").objectReferenceValue = subBody;
            soStory.ApplyModifiedPropertiesWithoutUndo();

            var soMob = new SerializedObject(mobile);
            soMob.FindProperty("safeAreaRoot").objectReferenceValue = mobSafe.GetComponent<RectTransform>();
            soMob.FindProperty("joystickOuter").objectReferenceValue = joyOuter.GetComponent<RectTransform>();
            soMob.FindProperty("joystickHandle").objectReferenceValue = joyInner.GetComponent<RectTransform>();
            soMob.FindProperty("sprintButton").objectReferenceValue = mSprint;
            soMob.FindProperty("crouchButton").objectReferenceValue = mCrouch;
            soMob.FindProperty("interactButton").objectReferenceValue = mInteract;
            soMob.FindProperty("flashlightButton").objectReferenceValue = mLight;
            soMob.FindProperty("pauseButton").objectReferenceValue = mPause;
            soMob.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void PopulateStoryOrEndingHud(GameObject canvasGo, bool showEndingRoot)
        {
            EnsureEventSystem();
            var presenter = canvasGo.GetComponent<DialogueAndEndingPresenter>();
            GameObject subRoot = CreatePanel(canvasGo.transform, "SubtitleRoot", new Color(0f, 0f, 0f, 0.78f));
            subRoot.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -260f);
            subRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(840f, 96f);
            Text spk = CreateText(subRoot.transform, "Speaker", "", 18, new Vector2(0f, 22f), new Vector2(800f, 28f), TextAnchor.MiddleCenter);
            Text body = CreateText(subRoot.transform, "Line", "", 19, new Vector2(0f, -14f), new Vector2(800f, 48f), TextAnchor.MiddleCenter);

            GameObject endRoot = CreatePanel(canvasGo.transform, "EndingRoot", new Color(0.03f, 0.04f, 0.06f, 0.96f));
            StretchFull(endRoot.GetComponent<RectTransform>());
            Text eTitle = CreateText(endRoot.transform, "EndingTitle", "MEMOIR OF RED QUEEN", 36, new Vector2(0f, 90f), new Vector2(760f, 54f), TextAnchor.MiddleCenter);
            Text eSummary = CreateText(endRoot.transform, "EndingSummary", "Research session concluded.", 20, new Vector2(0f, -10f), new Vector2(760f, 120f), TextAnchor.MiddleCenter);
            Button btnRet = CreateButton(endRoot.transform, "Btn_ReturnMenu", "RETURN TO MAIN MENU", new Vector2(0f, -140f), new Vector2(280f, 48f));
            endRoot.SetActive(showEndingRoot);

            var so = new SerializedObject(presenter);
            so.FindProperty("subtitleRoot").objectReferenceValue = subRoot;
            so.FindProperty("subtitleSpeakerText").objectReferenceValue = spk;
            so.FindProperty("subtitleBodyText").objectReferenceValue = body;
            so.FindProperty("endingRoot").objectReferenceValue = endRoot;
            so.FindProperty("endingTitleText").objectReferenceValue = eTitle;
            so.FindProperty("endingSummaryText").objectReferenceValue = eSummary;
            so.FindProperty("returnToMenuButton").objectReferenceValue = btnRet;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void BindSynthesizedAudio(FirstPersonPlayerController player, SintyaAgentController sintya, HorrorDirectorController director)
        {
            AudioClip concrete = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/footstep_concrete.wav");
            AudioClip tile = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/footstep_tile.wav");
            AudioClip metal = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/footstep_metal.wav");
            AudioClip lampClick = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/flashlight_click.wav");
            AudioClip laugh = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Voice/sintya_laugh_echo.wav");
            AudioClip breath = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Voice/sintya_aggressive_breath.wav");
            AudioClip doorCreak = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/door_creak.wav");

            if (player != null)
            {
                var soP = new SerializedObject(player);
                SetClipArray(soP.FindProperty("concreteFootsteps"), concrete);
                SetClipArray(soP.FindProperty("tileFootsteps"), tile);
                SetClipArray(soP.FindProperty("metalFootsteps"), metal);
                soP.FindProperty("flashlightToggleClip").objectReferenceValue = lampClick;
                soP.ApplyModifiedPropertiesWithoutUndo();
            }

            if (sintya != null)
            {
                var soS = new SerializedObject(sintya);
                SetClipArray(soS.FindProperty("laughterClips"), laugh);
                SetClipArray(soS.FindProperty("aggressiveVocalClips"), breath);
                soS.ApplyModifiedPropertiesWithoutUndo();
            }

            if (director != null)
            {
                var soD = new SerializedObject(director);
                SetClipArray(soD.FindProperty("distantAnomalyClips"), doorCreak);
                SetClipArray(soD.FindProperty("laughterEchoClips"), laugh);
                soD.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetClipArray(SerializedProperty prop, AudioClip clip)
        {
            if (prop == null || clip == null) return;
            prop.arraySize = 1;
            prop.GetArrayElementAtIndex(0).objectReferenceValue = clip;
        }

        private static GameObject BuildSettingsPanel(Transform parent)
        {
            GameObject panel = CreatePanel(parent, "SettingsPanel", new Color(0.06f, 0.07f, 0.09f, 0.96f));
            panel.GetComponent<RectTransform>().sizeDelta = new Vector2(520f, 380f);
            var ctrl = panel.AddComponent<SettingsController>();
            CreateText(panel.transform, "SettingsHeader", "SETTINGS", 26, new Vector2(0f, 150f), new Vector2(400f, 40f), TextAnchor.MiddleCenter);
            Slider mVol = CreateSlider(panel.transform, "MasterVol", new Vector2(0f, 80f), 0f, 1f, 0.85f);
            Slider aVol = CreateSlider(panel.transform, "AmbienceVol", new Vector2(0f, 25f), 0f, 1f, 0.85f);
            Slider sVol = CreateSlider(panel.transform, "SfxVol", new Vector2(0f, -30f), 0f, 1f, 0.85f);
            Slider sens = CreateSlider(panel.transform, "Sensitivity", new Vector2(0f, -85f), 0.25f, 2.5f, 1.0f);

            var so = new SerializedObject(ctrl);
            so.FindProperty("masterVolumeSlider").objectReferenceValue = mVol;
            so.FindProperty("ambienceVolumeSlider").objectReferenceValue = aVol;
            so.FindProperty("sfxVolumeSlider").objectReferenceValue = sVol;
            so.FindProperty("sensitivitySlider").objectReferenceValue = sens;
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize, Vector2 pos, Vector2 size, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var txt = go.GetComponent<Text>();
            txt.font = DefaultFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = new Color(0.92f, 0.94f, 0.96f, 1f);
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size)
        {
            GameObject go = CreatePanel(parent, name, new Color(0.16f, 0.20f, 0.25f, 1f));
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var btn = go.AddComponent<Button>();
            CreateText(go.transform, "Label", label, 18, Vector2.zero, size, TextAnchor.MiddleCenter);
            return btn;
        }

        private static Slider CreateSlider(Transform parent, string name, Vector2 pos, float min, float max, float val)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().anchoredPosition = pos;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 24f);
            GameObject bg = CreatePanel(go.transform, "Bg", new Color(0.2f, 0.22f, 0.25f, 1f));
            StretchFull(bg.GetComponent<RectTransform>());
            GameObject handle = CreatePanel(go.transform, "Handle", new Color(0.85f, 0.25f, 0.25f, 1f));
            handle.GetComponent<RectTransform>().sizeDelta = new Vector2(18f, 28f);
            var s = go.GetComponent<Slider>();
            s.targetGraphic = handle.GetComponent<Image>();
            s.handleRect = handle.GetComponent<RectTransform>();
            s.minValue = min;
            s.maxValue = max;
            s.value = val;
            return s;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
