using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Image = UnityEngine.UI.Image;
using Vuforia;

namespace ARAdventure.Editor
{
    public static class BuildARAdventureGame
    {
        private const string DataRoot = "Assets/Resources/Data";
        private const string WorldsFolder = DataRoot + "/Worlds";
        private const string CharsFolder = DataRoot + "/Characters";
        private const string PreviewsFolder = "Assets/Resources/Previews";

        [MenuItem("Tools/AR Adventure/Build Complete Game")]
        public static void BuildAll()
        {
            EnsureFolders();
            GenerateWorldPreviewSprites();
            var worlds = CreateWorldAssets();
            var chars = CreateCharacterAssets();
            var db = CreateDatabaseAsset(worlds, chars);

            BuildMainMenuScene(db);
            BuildGameplayScene();
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ARAdventure] Complete game build finished successfully!");
        }

        private static void EnsureFolders()
        {
            CreateFolderIfMissing("Assets", "Resources");
            CreateFolderIfMissing("Assets/Resources", "Data");
            CreateFolderIfMissing(DataRoot, "Worlds");
            CreateFolderIfMissing(DataRoot, "Characters");
            CreateFolderIfMissing("Assets/Resources", "Previews");
        }

        private static void CreateFolderIfMissing(string parent, string child)
        {
            string full = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static void GenerateWorldPreviewSprites()
        {
            CreateGradientPreview("Preview_Underwater", new Color(0.03f, 0.22f, 0.45f), new Color(0.12f, 0.68f, 0.88f), new Color(0.55f, 0.95f, 1f));
            CreateGradientPreview("Preview_Swamp", new Color(0.08f, 0.16f, 0.09f), new Color(0.22f, 0.38f, 0.16f), new Color(0.6f, 0.92f, 0.35f));
            CreateGradientPreview("Preview_Volcano", new Color(0.18f, 0.05f, 0.04f), new Color(0.65f, 0.16f, 0.04f), new Color(1f, 0.62f, 0.15f));
            CreateGradientPreview("Preview_Racing", new Color(0.09f, 0.11f, 0.18f), new Color(0.22f, 0.28f, 0.42f), new Color(0.25f, 0.85f, 1f));
            CreateGradientPreview("Preview_Cemetery", new Color(0.06f, 0.05f, 0.12f), new Color(0.18f, 0.14f, 0.30f), new Color(0.72f, 0.52f, 1f));
            CreateGradientPreview("Preview_Forest", new Color(0.07f, 0.19f, 0.12f), new Color(0.18f, 0.45f, 0.22f), new Color(0.82f, 0.95f, 0.45f));
        }

        private static void CreateGradientPreview(string name, Color bottom, Color top, Color accent)
        {
            string path = $"{PreviewsFolder}/{name}.png";
            int w = 512, h = 288;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float ty = (float)y / h;
                Color row = Color.Lerp(bottom, top, ty);
                for (int x = 0; x < w; x++)
                {
                    float tx = (float)x / w;
                    float wave = Mathf.Sin(tx * 10f + ty * 4f) * 0.06f;
                    float glow = Mathf.Exp(-Mathf.Pow((tx - 0.5f) * 2.2f, 2f) - Mathf.Pow((ty - 0.55f) * 2.4f, 2f));
                    Color c = Color.Lerp(row, accent, glow * 0.45f) + new Color(wave, wave, wave, 0f);
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.SaveAndReimport();
            }
        }

        private static List<WorldData> CreateWorldAssets()
        {
            var list = new List<WorldData>();

            list.Add(SaveWorld("Underwater", "UNDERWATER WORLD",
                "Dive into the deep ocean reef, swim through bubbles, and collect glowing sea pearls.",
                WorldType.Underwater, "Assets/Environment/Sketchfab/Real_Ocean.glb", "Preview_Underwater",
                new Color(0.15f, 0.78f, 1f), new Color(0.04f, 0.16f, 0.30f), 0.03f,
                ObjectiveType.Collect, "Collect Ocean Pearls", 5, 3, 0.48f));

            list.Add(SaveWorld("Swamp", "SWAMP WORLD",
                "Explore the misty marshlands, dodge toxic pools, and recover lost swamp relics.",
                WorldType.Swamp, "Assets/Environment/UserEnvs/swamp/source/Swamp.fbx", "Preview_Swamp",
                new Color(0.45f, 0.88f, 0.32f), new Color(0.09f, 0.14f, 0.09f), 0.035f,
                ObjectiveType.Collect, "Collect Swamp Relics", 5, 3, 0.48f));

            list.Add(SaveWorld("Volcano", "VOLCANO WORLD",
                "Survive the erupting caldera, leap over magma hazards, and gather fire crystals.",
                WorldType.Volcano, "Assets/Environment/UserEnvs/erupting_volcano.glb", "Preview_Volcano",
                new Color(1f, 0.45f, 0.12f), new Color(0.18f, 0.06f, 0.04f), 0.025f,
                ObjectiveType.Survive, "Gather Fire Crystals", 5, 3, 0.48f));

            list.Add(SaveWorld("Racing", "RACING WORLD",
                "Hit the asphalt circuit! Accelerate, drift through checkpoints, and complete 3 laps.",
                WorldType.Racing, "Assets/Environment/UserEnvs/racetrack/source/rainier.fbx", "Preview_Racing",
                new Color(0.22f, 0.78f, 1f), new Color(0.08f, 0.10f, 0.16f), 0.01f,
                ObjectiveType.Race, "Complete 3 Laps", 6, 3, 0.56f));

            list.Add(SaveWorld("Cemetery", "CEMETERY / DARK WORLD",
                "Venture through haunted tombstones and eerie fog to discover spectral lanterns.",
                WorldType.Cemetery, "Assets/Environment/UserEnvs/graveyard/source/graveyard3.fbx", "Preview_Cemetery",
                new Color(0.72f, 0.48f, 1f), new Color(0.06f, 0.05f, 0.11f), 0.04f,
                ObjectiveType.Discover, "Discover Spectral Lanterns", 5, 3, 0.48f));

            list.Add(SaveWorld("Forest", "FOREST WORLD",
                "Roam the ancient woodland among tall pines and collect emerald forest gems.",
                WorldType.Forest, "Assets/Environment/Sketchfab/Real_Forest.glb", "Preview_Forest",
                new Color(0.32f, 0.85f, 0.45f), new Color(0.08f, 0.15f, 0.10f), 0.02f,
                ObjectiveType.Collect, "Collect Forest Gems", 5, 3, 0.48f));

            return list;
        }

        private static WorldData SaveWorld(
            string id, string displayName, string desc, WorldType type,
            string envPath, string previewName, Color accent, Color sky, float fogDensity,
            ObjectiveType objType, string objTitle, int targetCount, int laps, float radius)
        {
            string assetPath = $"{WorldsFolder}/World_{id}.asset";
            var w = AssetDatabase.LoadAssetAtPath<WorldData>(assetPath);
            if (w == null)
            {
                w = ScriptableObject.CreateInstance<WorldData>();
                AssetDatabase.CreateAsset(w, assetPath);
            }

            w.worldId = id;
            w.worldName = displayName;
            w.description = desc;
            w.worldType = type;
            w.accentColor = accent;
            w.environmentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(envPath);
            w.previewSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PreviewsFolder}/{previewName}.png");
            w.environmentScale = Vector3.one;
            w.environmentOffset = new Vector3(0f, -0.02f, 0f);
            w.skyColor = sky;
            w.fogColor = sky;
            w.fogDensity = fogDensity;
            w.ambientLightColor = new Color(0.65f, 0.68f, 0.72f);
            w.directionalLightColor = Color.white;
            w.lightIntensity = 1.25f;
            w.objectiveType = objType;
            w.objectiveTitle = objTitle;
            w.objectiveDescription = desc;
            w.targetCollectibleCount = targetCount;
            w.totalLaps = laps;
            w.arenaRadius = radius;

            EditorUtility.SetDirty(w);
            return w;
        }

        private static List<CharacterData> CreateCharacterAssets()
        {
            var list = new List<CharacterData>();

            list.Add(SaveCharacter("BlueWhale", "Blue Whale", "Giant ocean swimmer that glides through underwater reefs.", CharacterCategory.Animal, WorldType.Underwater, ARCharacter.MovementStyle.Swimmer, "BrainStem", "Target_01_BlueWhale", 0.12f, 0f, 0f, 0.05f, 0.36f, 0.70f));
            list.Add(SaveCharacter("Crocodile", "Crocodile", "Armored swamp predator built for murky waters.", CharacterCategory.Animal, WorldType.Swamp, ARCharacter.MovementStyle.Walker, "Michelle", "Target_02_Crocodile", 0.12f, 0f, 0f, 0.02f, 0.32f, 0.64f));
            list.Add(SaveCharacter("Dragon", "Fire Dragon", "Mythical winged beast soaring above volcanic peaks.", CharacterCategory.Mythical, WorldType.Volcano, ARCharacter.MovementStyle.Flyer, "CesiumMan", "Target_03_Dragon", 0.12f, 0f, 0f, 0.18f, 0.42f, 0.85f));
            list.Add(SaveCharacter("CartoonCar", "Williams FW16 F1", "Classic Formula 1 racer engineered for tight cornering.", CharacterCategory.Vehicle, WorldType.Racing, ARCharacter.MovementStyle.Vehicle, "Alien", "Target_04_CartoonCar", 0.12f, 0f, 0f, 0.02f, 0.55f, 0.95f));
            list.Add(SaveCharacter("Wolf", "Timber Wolf", "Agile forest hunter with fast sprints and high leaps.", CharacterCategory.Animal, WorldType.Forest, ARCharacter.MovementStyle.Walker, "Fox", "Target_05_Wolf", 0.12f, 0f, 90f, 0.04f, 0.42f, 0.88f));
            list.Add(SaveCharacter("HoverCar", "Phoenix 455 '71", "Muscle race car tuned for high-speed circuit runs.", CharacterCategory.Vehicle, WorldType.Racing, ARCharacter.MovementStyle.HoverVehicle, "Knight", "Target_06_HoverCar", 0.12f, 0f, -90f, 0.025f, 0.52f, 0.92f));
            list.Add(SaveCharacter("SportCar", "McLaren F1 1993", "Legendary supercar with blistering acceleration.", CharacterCategory.Vehicle, WorldType.Racing, ARCharacter.MovementStyle.Vehicle, "Robot", "Target_07_SportCar", 0.12f, 0f, 0f, 0.02f, 0.58f, 1.05f));
            list.Add(SaveCharacter("Zombie", "Undead Walker", "Creepy graveyard dweller roaming the dark cemetery.", CharacterCategory.Monster, WorldType.Cemetery, ARCharacter.MovementStyle.Walker, "RiggedFigure", "Target_08_Zombie", 0.12f, 0f, 0f, 0.02f, 0.28f, 0.55f));
            list.Add(SaveCharacter("TRex", "T-Rex", "Prehistoric apex predator shaking the forest floor.", CharacterCategory.Animal, WorldType.Forest, ARCharacter.MovementStyle.Walker, "Horse", "Target_09_TRex", 0.12f, 0f, 0f, 0.02f, 0.36f, 0.72f));
            list.Add(SaveCharacter("Crow", "Shadow Crow", "Swift nocturnal bird circling haunted gravestones.", CharacterCategory.Animal, WorldType.Cemetery, ARCharacter.MovementStyle.Flyer, "Parrot", "Target_10_Crow", 0.12f, 0f, 0f, 0.16f, 0.42f, 0.84f));
            list.Add(SaveCharacter("ToonCat", "Toon Cat", "Playful agile cat with nimble jumps and quick dashes.", CharacterCategory.Animal, WorldType.Forest, ARCharacter.MovementStyle.Walker, "Flamingo", "Target_11_ToonCat", 0.12f, 0f, 0f, 0.02f, 0.38f, 0.78f));
            list.Add(SaveCharacter("PhoenixBird", "Phoenix Bird", "Radiant mythical firebird born from volcano flames.", CharacterCategory.Mythical, WorldType.Volcano, ARCharacter.MovementStyle.Flyer, "Stork", "Target_12_PhoenixBird", 0.12f, 0f, 0f, 0.18f, 0.44f, 0.88f));

            return list;
        }

        private static CharacterData SaveCharacter(
            string id, string displayName, string desc, CharacterCategory cat, WorldType defaultWorld,
            ARCharacter.MovementStyle style, string vuforiaTarget, string targetImgName,
            float scale, float yawOffset, float childXRot, float spawnY, float walkSpd, float runSpd)
        {
            string assetPath = $"{CharsFolder}/Char_{id}.asset";
            var c = AssetDatabase.LoadAssetAtPath<CharacterData>(assetPath);
            if (c == null)
            {
                c = ScriptableObject.CreateInstance<CharacterData>();
                AssetDatabase.CreateAsset(c, assetPath);
            }

            c.characterId = id;
            c.displayName = displayName;
            c.description = desc;
            c.category = cat;
            c.defaultWorld = defaultWorld;
            c.movementStyle = style;
            c.modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Characters/{id}/{id}.glb");
            c.animatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"Assets/Animations/{id}_Ctrl.controller");
            c.characterAudio = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/{id}.wav");
            c.targetPreviewSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Images/{targetImgName}.png");
            c.vuforiaTargetName = vuforiaTarget;
            c.printedTargetLabel = targetImgName;
            c.modelScale = scale;
            c.modelYawOffset = yawOffset;
            c.childXRotation = childXRot;
            c.spawnHeightOffset = spawnY;
            c.walkSpeed = walkSpd;
            c.runSpeed = runSpd;
            c.acceleration = 3.2f;
            c.jumpHeight = 0.18f;
            c.gravity = -2.2f;
            c.rotationSpeed = 10f;

            EditorUtility.SetDirty(c);
            return c;
        }

        private static GameDatabase CreateDatabaseAsset(List<WorldData> worlds, List<CharacterData> chars)
        {
            string path = "Assets/Resources/GameDatabase.asset";
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(path);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<GameDatabase>();
                AssetDatabase.CreateAsset(db, path);
            }
            db.worlds = worlds;
            db.characters = chars;
            EditorUtility.SetDirty(db);
            return db;
        }

        private static void BuildMainMenuScene(GameDatabase db)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.96f, 0.9f);
            lightGo.transform.rotation = Quaternion.Euler(40f, -35f, 0f);

            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.08f, 0.14f, 1f);
            cam.fieldOfView = 45f;
            camGo.transform.position = new Vector3(0f, 1.35f, -4.6f);
            camGo.transform.LookAt(new Vector3(0f, 0.8f, 0f));
            camGo.AddComponent<AudioListener>();

            // Managers
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.database = db;
            new GameObject("AudioManager").AddComponent<AudioManager>();

            // 3D Stage
            var bgStage = new GameObject("MenuBgStage");
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "TurntablePedestal";
            pedestal.transform.SetParent(bgStage.transform, false);
            pedestal.transform.position = new Vector3(1.6f, 0.08f, 0f);
            pedestal.transform.localScale = new Vector3(2.2f, 0.12f, 2.2f);
            var pedMat = new Material(Shader.Find("Standard"));
            pedMat.color = new Color(0.10f, 0.16f, 0.25f);
            pedMat.SetFloat("_Metallic", 0.6f);
            pedMat.SetFloat("_Glossiness", 0.75f);
            pedestal.GetComponent<Renderer>().sharedMaterial = pedMat;

            var charPreviewStage = new GameObject("CharacterPreviewStage");
            charPreviewStage.transform.position = new Vector3(-0.35f, 0.18f, -0.5f);

            // EventSystem
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            // Canvas
            var canvasGo = CreateUICanvas("MainMenuCanvas");
            var ctrl = canvasGo.AddComponent<MainMenuController>();
            ctrl.menuBgCamera = camGo.transform;
            ctrl.menuBgStage = bgStage.transform;

            // Header Summary
            var summaryTxt = CreateTMP(canvasGo.transform, "HeaderSummary", "ACTIVE WORLD: ...", 18, TextAlignmentOptions.MidlineRight, new Color(0.85f, 0.92f, 1f));
            SetRect(summaryTxt.rectTransform, new Vector2(0.35f, 0.92f), new Vector2(0.97f, 0.98f));
            ctrl.currentSelectionSummary = summaryTxt;

            // 1. HOME PANEL
            var homePanel = CreatePanel(canvasGo.transform, "HomePanel", Color.clear);
            ctrl.homePanel = homePanel;

            var title = CreateTMP(homePanel.transform, "GameTitle", "AR ADVENTURE WORLD", 54, TextAlignmentOptions.MidlineLeft, Color.white);
            title.fontStyle = FontStyles.Bold;
            SetRect(title.rectTransform, new Vector2(0.06f, 0.78f), new Vector2(0.65f, 0.90f));

            var sub = CreateTMP(homePanel.transform, "Subtitle", "AUGMENTED REALITY & 3D EXPLORATION GAME", 20, TextAlignmentOptions.MidlineLeft, new Color(0.35f, 0.85f, 0.98f));
            SetRect(sub.rectTransform, new Vector2(0.06f, 0.72f), new Vector2(0.60f, 0.78f));

            var btnCol = new GameObject("MenuButtons", typeof(RectTransform), typeof(VerticalLayoutGroup));
            btnCol.transform.SetParent(homePanel.transform, false);
            var bcRect = btnCol.GetComponent<RectTransform>();
            SetRect(bcRect, new Vector2(0.06f, 0.14f), new Vector2(0.36f, 0.67f));
            var vlg = btnCol.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 14;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = true;
            vlg.childForceExpandWidth = true;

            CreateStyledButton(btnCol.transform, "PLAY", new Color(0.14f, 0.72f, 0.45f), SimpleButtonAction.ActionType.OpenPlayModeModal);
            CreateStyledButton(btnCol.transform, "SELECT WORLD", new Color(0.16f, 0.48f, 0.84f), SimpleButtonAction.ActionType.OpenWorldSelect);
            CreateStyledButton(btnCol.transform, "SELECT CHARACTER", new Color(0.16f, 0.48f, 0.84f), SimpleButtonAction.ActionType.OpenCharacterSelect);
            CreateStyledButton(btnCol.transform, "HOW TO PLAY", new Color(0.22f, 0.28f, 0.40f), SimpleButtonAction.ActionType.OpenHowToPlay);
            CreateStyledButton(btnCol.transform, "SETTINGS", new Color(0.22f, 0.28f, 0.40f), SimpleButtonAction.ActionType.OpenSettings);
            CreateStyledButton(btnCol.transform, "EXIT", new Color(0.68f, 0.20f, 0.24f), SimpleButtonAction.ActionType.ExitGame);

            // 2. PLAY MODE MODAL
            var playModal = CreatePanel(canvasGo.transform, "PlayModeModal", new Color(0.03f, 0.05f, 0.09f, 0.86f));
            ctrl.playModeModal = playModal;
            var modalCard = CreatePanel(playModal.transform, "ModalCard", new Color(0.10f, 0.13f, 0.20f, 0.98f));
            SetRect(modalCard.GetComponent<RectTransform>(), new Vector2(0.24f, 0.22f), new Vector2(0.76f, 0.78f));

            var mTitle = CreateTMP(modalCard.transform, "Title", "CHOOSE PLAY MODE", 34, TextAlignmentOptions.Center, Color.white);
            mTitle.fontStyle = FontStyles.Bold;
            SetRect(mTitle.rectTransform, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.93f));

            var arBtn = CreateStyledButton(modalCard.transform, "AR MODE (WEBCAM + VUFORIA)\n<size=15>Use your webcam & printed Image Target</size>", new Color(0.14f, 0.68f, 0.48f), SimpleButtonAction.ActionType.LaunchARMode);
            SetRect(arBtn.GetComponent<RectTransform>(), new Vector2(0.10f, 0.50f), new Vector2(0.90f, 0.73f));

            var deskBtn = CreateStyledButton(modalCard.transform, "DESKTOP SIMULATION MODE\n<size=15>Play & test directly on PC without webcam</size>", new Color(0.18f, 0.52f, 0.88f), SimpleButtonAction.ActionType.LaunchDesktopSimulation);
            SetRect(deskBtn.GetComponent<RectTransform>(), new Vector2(0.10f, 0.23f), new Vector2(0.90f, 0.46f));

            var cancelBtn = CreateStyledButton(modalCard.transform, "CANCEL", new Color(0.32f, 0.35f, 0.42f), SimpleButtonAction.ActionType.ClosePlayModeModal);
            SetRect(cancelBtn.GetComponent<RectTransform>(), new Vector2(0.32f, 0.06f), new Vector2(0.68f, 0.17f));

            // 3. WORLD SELECT PANEL
            var worldPanel = CreatePanel(canvasGo.transform, "WorldSelectPanel", new Color(0.05f, 0.08f, 0.14f, 0.96f));
            ctrl.worldSelectPanel = worldPanel;
            var wMgr = worldPanel.AddComponent<WorldSelectionManager>();
            wMgr.menuController = ctrl;
            ctrl.worldSelectionManager = wMgr;

            var wHeader = CreateTMP(worldPanel.transform, "Title", "SELECT YOUR WORLD", 36, TextAlignmentOptions.MidlineLeft, Color.white);
            wHeader.fontStyle = FontStyles.Bold;
            SetRect(wHeader.rectTransform, new Vector2(0.04f, 0.89f), new Vector2(0.55f, 0.97f));

            var wSummary = CreateTMP(worldPanel.transform, "SelectedWorldSummary", "", 18, TextAlignmentOptions.MidlineLeft, new Color(0.45f, 0.92f, 0.78f));
            SetRect(wSummary.rectTransform, new Vector2(0.04f, 0.83f), new Vector2(0.75f, 0.89f));
            wMgr.selectedSummaryText = wSummary;

            var wGridGo = new GameObject("WorldsGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            wGridGo.transform.SetParent(worldPanel.transform, false);
            SetRect(wGridGo.GetComponent<RectTransform>(), new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.82f));
            var grid = wGridGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(540, 310);
            grid.spacing = new Vector2(24, 20);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperCenter;
            wMgr.cardsContainer = wGridGo.transform;

            var wBack = CreateStyledButton(worldPanel.transform, "BACK TO MENU", new Color(0.25f, 0.30f, 0.40f), SimpleButtonAction.ActionType.ShowHome);
            SetRect(wBack.GetComponent<RectTransform>(), new Vector2(0.04f, 0.03f), new Vector2(0.22f, 0.10f));

            // 4. CHARACTER SELECT PANEL
            var charPanel = CreatePanel(canvasGo.transform, "CharacterSelectPanel", new Color(0.04f, 0.06f, 0.11f, 0.45f));
            ctrl.characterSelectPanel = charPanel;
            var cMgr = charPanel.AddComponent<CharacterSelectionManager>();
            cMgr.menuController = ctrl;
            cMgr.previewStageRoot = charPreviewStage.transform;
            ctrl.characterSelectionManager = cMgr;

            var cHeader = CreateTMP(charPanel.transform, "Title", "SELECT CHARACTER (12 HEROES)", 32, TextAlignmentOptions.MidlineLeft, Color.white);
            cHeader.fontStyle = FontStyles.Bold;
            SetRect(cHeader.rectTransform, new Vector2(0.03f, 0.90f), new Vector2(0.55f, 0.98f));

            // Left Scroll List
            var listBg = CreatePanel(charPanel.transform, "CharListBg", new Color(0.07f, 0.09f, 0.15f, 0.90f));
            SetRect(listBg.GetComponent<RectTransform>(), new Vector2(0.03f, 0.12f), new Vector2(0.29f, 0.88f));
            var scroll = listBg.AddComponent<ScrollRect>();
            var viewport = CreatePanel(listBg.transform, "Viewport", new Color(0, 0, 0, 0.01f));
            viewport.AddComponent<Mask>().showMaskGraphic = false;
            SetRect(viewport.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            var cRect = content.GetComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0, 1);
            cRect.anchorMax = new Vector2(1, 1);
            cRect.pivot = new Vector2(0.5f, 1f);
            cRect.sizeDelta = new Vector2(0, 600);
            var cvlg = content.GetComponent<VerticalLayoutGroup>();
            cvlg.spacing = 6;
            cvlg.padding = new RectOffset(8, 8, 8, 8);
            cvlg.childControlWidth = true;
            cvlg.childForceExpandWidth = true;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = cRect;
            scroll.vertical = true;
            scroll.horizontal = false;
            cMgr.characterListContainer = content.transform;

            // Right Info Panel
            var infoCard = CreatePanel(charPanel.transform, "CharInfoCard", new Color(0.07f, 0.09f, 0.15f, 0.92f));
            SetRect(infoCard.GetComponent<RectTransform>(), new Vector2(0.68f, 0.12f), new Vector2(0.97f, 0.88f));

            cMgr.charNameText = CreateTMP(infoCard.transform, "CharName", "CHARACTER", 28, TextAlignmentOptions.TopLeft, Color.white);
            cMgr.charNameText.fontStyle = FontStyles.Bold;
            SetRect(cMgr.charNameText.rectTransform, new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.95f));

            cMgr.charMetaText = CreateTMP(infoCard.transform, "CharMeta", "", 15, TextAlignmentOptions.TopLeft, new Color(0.45f, 0.85f, 0.98f));
            SetRect(cMgr.charMetaText.rectTransform, new Vector2(0.06f, 0.77f), new Vector2(0.94f, 0.86f));

            cMgr.charDescText = CreateTMP(infoCard.transform, "CharDesc", "", 17, TextAlignmentOptions.TopLeft, new Color(0.84f, 0.88f, 0.94f));
            SetRect(cMgr.charDescText.rectTransform, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.76f));

            cMgr.charTargetText = CreateTMP(infoCard.transform, "TargetLabel", "", 15, TextAlignmentOptions.MidlineLeft, new Color(0.95f, 0.85f, 0.45f));
            SetRect(cMgr.charTargetText.rectTransform, new Vector2(0.06f, 0.48f), new Vector2(0.94f, 0.55f));

            var tPreviewGo = new GameObject("TargetPreview", typeof(RectTransform), typeof(Image));
            tPreviewGo.transform.SetParent(infoCard.transform, false);
            SetRect(tPreviewGo.GetComponent<RectTransform>(), new Vector2(0.25f, 0.18f), new Vector2(0.75f, 0.47f));
            cMgr.charTargetPreviewImage = tPreviewGo.GetComponent<Image>();
            cMgr.charTargetPreviewImage.preserveAspect = true;

            var selCharBtn = CreateStyledButton(infoCard.transform, "SELECT CHARACTER", new Color(0.16f, 0.52f, 0.88f), SimpleButtonAction.ActionType.SelectCurrentCharacter);
            SetRect(selCharBtn.GetComponent<RectTransform>(), new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.15f));
            cMgr.selectCharacterButton = selCharBtn;
            cMgr.selectButtonText = selCharBtn.GetComponentInChildren<TMP_Text>();

            // Bottom Preview Controls (Rotate + Anim)
            var animRow = new GameObject("AnimControls", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            animRow.transform.SetParent(charPanel.transform, false);
            SetRect(animRow.GetComponent<RectTransform>(), new Vector2(0.31f, 0.03f), new Vector2(0.66f, 0.10f));
            var ahlg = animRow.GetComponent<HorizontalLayoutGroup>();
            ahlg.spacing = 6;
            ahlg.childControlWidth = true;
            ahlg.childControlHeight = true;
            ahlg.childForceExpandWidth = true;
            ahlg.childForceExpandHeight = true;

            CreateStyledButton(animRow.transform, "< ROT", new Color(0.2f, 0.25f, 0.35f), SimpleButtonAction.ActionType.RotatePreviewLeft);
            CreateStyledButton(animRow.transform, "ROT >", new Color(0.2f, 0.25f, 0.35f), SimpleButtonAction.ActionType.RotatePreviewRight);
            CreateStyledButton(animRow.transform, "IDLE", new Color(0.18f, 0.42f, 0.65f), SimpleButtonAction.ActionType.PreviewIdle);
            CreateStyledButton(animRow.transform, "WALK", new Color(0.18f, 0.42f, 0.65f), SimpleButtonAction.ActionType.PreviewWalk);
            CreateStyledButton(animRow.transform, "RUN", new Color(0.18f, 0.42f, 0.65f), SimpleButtonAction.ActionType.PreviewRun);
            CreateStyledButton(animRow.transform, "JUMP", new Color(0.18f, 0.42f, 0.65f), SimpleButtonAction.ActionType.PreviewJump);

            var cBack = CreateStyledButton(charPanel.transform, "BACK TO MENU", new Color(0.25f, 0.30f, 0.40f), SimpleButtonAction.ActionType.ShowHome);
            SetRect(cBack.GetComponent<RectTransform>(), new Vector2(0.03f, 0.03f), new Vector2(0.22f, 0.10f));

            // 5. HOW TO PLAY PANEL
            var htpPanel = CreatePanel(canvasGo.transform, "HowToPlayPanel", new Color(0.05f, 0.08f, 0.14f, 0.96f));
            ctrl.howToPlayPanel = htpPanel;
            var hTitle = CreateTMP(htpPanel.transform, "Title", "HOW TO PLAY", 36, TextAlignmentOptions.MidlineLeft, Color.white);
            hTitle.fontStyle = FontStyles.Bold;
            SetRect(hTitle.rectTransform, new Vector2(0.06f, 0.87f), new Vector2(0.55f, 0.96f));

            string htpBody =
                "<b>1. SELECT WORLD & CHARACTER</b>\n" +
                "Choose one of the Worlds (Underwater, Swamp, Volcano, Racing, Cemetery, Forest) and any of the 12 3D Characters.\n\n" +
                "<b>2. CHOOSE YOUR PLAY MODE</b>\n" +
                "• <b>AR MODE (Webcam + Vuforia):</b> Activates your PC webcam. Show a printed Image Target (Assets/Images/Target_XX_...) to spawn your chosen World & Character in Augmented Reality! Press <b>F</b> to anchor it in place.\n" +
                "• <b>DESKTOP SIMULATION MODE:</b> Test and play directly on your PC without a webcam.\n\n" +
                "<b>3. CONTROLS</b>\n" +
                "• <b>WASD / Arrow Keys:</b> Move / Drive & Steer\n" +
                "• <b>Shift:</b> Run / Nitro Boost\n" +
                "• <b>Space:</b> Jump / Brake\n" +
                "• <b>Right-Click Drag + Scroll:</b> Orbit & Zoom Camera (Desktop Mode)\n" +
                "• <b>Esc:</b> Pause Menu";
            var hText = CreateTMP(htpPanel.transform, "Body", htpBody, 22, TextAlignmentOptions.TopLeft, new Color(0.88f, 0.92f, 0.98f));
            SetRect(hText.rectTransform, new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.83f));

            var hBack = CreateStyledButton(htpPanel.transform, "BACK TO MENU", new Color(0.25f, 0.30f, 0.40f), SimpleButtonAction.ActionType.ShowHome);
            SetRect(hBack.GetComponent<RectTransform>(), new Vector2(0.06f, 0.04f), new Vector2(0.24f, 0.11f));

            // 6. SETTINGS PANEL
            var setPanel = CreatePanel(canvasGo.transform, "SettingsPanel", new Color(0.05f, 0.08f, 0.14f, 0.96f));
            ctrl.settingsPanel = setPanel;
            var sTitle = CreateTMP(setPanel.transform, "Title", "SETTINGS", 36, TextAlignmentOptions.MidlineLeft, Color.white);
            sTitle.fontStyle = FontStyles.Bold;
            SetRect(sTitle.rectTransform, new Vector2(0.06f, 0.87f), new Vector2(0.55f, 0.96f));

            ctrl.masterVolumeSlider = CreateLabeledSlider(setPanel.transform, "Master Volume", 0.72f);
            ctrl.musicVolumeSlider = CreateLabeledSlider(setPanel.transform, "Music Volume", 0.60f);
            ctrl.sfxVolumeSlider = CreateLabeledSlider(setPanel.transform, "SFX Volume", 0.48f);
            ctrl.muteToggle = CreateLabeledToggle(setPanel.transform, "Mute All Audio", 0.36f);
            ctrl.anyTargetToggle = CreateLabeledToggle(setPanel.transform, "AR: Allow Any Printed Target (Recommended)", 0.27f);

            var sBack = CreateStyledButton(setPanel.transform, "BACK TO MENU", new Color(0.25f, 0.30f, 0.40f), SimpleButtonAction.ActionType.ShowHome);
            SetRect(sBack.GetComponent<RectTransform>(), new Vector2(0.06f, 0.04f), new Vector2(0.24f, 0.11f));

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
        }

        private static void BuildGameplayScene()
        {
            // Open existing ARCharacterWorld.unity to preserve the exact Vuforia ARCamera & 12 ImageTargets!
            var baseScene = EditorSceneManager.OpenScene("Assets/Scenes/ARCharacterWorld.unity", OpenSceneMode.Single);
            EditorSceneManager.SaveScene(baseScene, "Assets/Scenes/ARAdventurePlay.unity");
            var playScene = EditorSceneManager.OpenScene("Assets/Scenes/ARAdventurePlay.unity", OpenSceneMode.Single);

            // Clean old static ARInputAndUI / ARCharacter children from targets in this new gameplay scene
            var oldUI = UnityEngine.Object.FindObjectOfType<ARInputAndUI>();
            if (oldUI != null) UnityEngine.Object.DestroyImmediate(oldUI.gameObject);

            var targets = new List<VuforiaTargetController>();
            foreach (var obs in UnityEngine.Object.FindObjectsOfType<ImageTargetBehaviour>(true))
            {
                // Remove old baked character/env children so ARGameManager spawns the player's selected World+Character cleanly
                for (int i = obs.transform.childCount - 1; i >= 0; i--)
                {
                    UnityEngine.Object.DestroyImmediate(obs.transform.GetChild(i).gameObject);
                }
                var vtc = obs.GetComponent<VuforiaTargetController>();
                if (vtc == null) vtc = obs.gameObject.AddComponent<VuforiaTargetController>();
                vtc.trackableName = obs.TargetName;
                targets.Add(vtc);
            }

            Camera arCam = null;
            var arCamObj = GameObject.Find("ARCamera");
            if (arCamObj != null) arCam = arCamObj.GetComponent<Camera>();

            Light dirLight = UnityEngine.Object.FindObjectOfType<Light>();

            // Desktop Camera + Stage
            var deskCamGo = new GameObject("DesktopCamera");
            var deskCam = deskCamGo.AddComponent<Camera>();
            deskCam.clearFlags = CameraClearFlags.SolidColor;
            deskCam.backgroundColor = new Color(0.08f, 0.12f, 0.18f);
            deskCam.nearClipPlane = 0.02f;
            deskCam.farClipPlane = 100f;
            deskCamGo.transform.position = new Vector3(0f, 0.55f, -0.95f);
            deskCamGo.transform.LookAt(Vector3.zero);
            var deskSim = deskCamGo.AddComponent<DesktopSimulationManager>();
            deskSim.desktopCamera = deskCam;

            var stageRoot = new GameObject("DesktopStageRoot");

            // GameplayManager + ARGameManager
            var gmGo = new GameObject("ARAdventureController");
            var gameplayMgr = gmGo.AddComponent<GameplayManager>();
            var arGameMgr = gmGo.AddComponent<ARGameManager>();
            arGameMgr.arCamera = arCam;
            arGameMgr.desktopCamera = deskCam;
            arGameMgr.mainDirectionalLight = dirLight;
            arGameMgr.desktopStageRoot = stageRoot.transform;
            arGameMgr.desktopSimManager = deskSim;
            arGameMgr.gameplayManager = gameplayMgr;
            arGameMgr.vuforiaTargets = targets;

            // EventSystem if missing
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
            }

            // Gameplay HUD Canvas
            var canvasGo = CreateUICanvas("GameplayHUDCanvas");
            var uiMgr = canvasGo.AddComponent<UIManager>();
            arGameMgr.uiManager = uiMgr;

            // Top HUD Bar
            var topBar = CreatePanel(canvasGo.transform, "TopBar", new Color(0.05f, 0.08f, 0.13f, 0.85f));
            SetRect(topBar.GetComponent<RectTransform>(), new Vector2(0.01f, 0.89f), new Vector2(0.99f, 0.99f));

            uiMgr.worldNameText = CreateTMP(topBar.transform, "WorldName", "WORLD", 22, TextAlignmentOptions.MidlineLeft, new Color(0.35f, 0.90f, 0.78f));
            uiMgr.worldNameText.fontStyle = FontStyles.Bold;
            SetRect(uiMgr.worldNameText.rectTransform, new Vector2(0.015f, 0.45f), new Vector2(0.28f, 0.92f));

            uiMgr.characterNameText = CreateTMP(topBar.transform, "CharacterName", "CHARACTER", 17, TextAlignmentOptions.MidlineLeft, Color.white);
            SetRect(uiMgr.characterNameText.rectTransform, new Vector2(0.015f, 0.05f), new Vector2(0.28f, 0.48f));

            uiMgr.objectiveText = CreateTMP(topBar.transform, "Objective", "Objective", 20, TextAlignmentOptions.Center, new Color(1f, 0.90f, 0.45f));
            uiMgr.objectiveText.fontStyle = FontStyles.Bold;
            SetRect(uiMgr.objectiveText.rectTransform, new Vector2(0.29f, 0.45f), new Vector2(0.70f, 0.92f));

            uiMgr.scoreText = CreateTMP(topBar.transform, "Score", "SCORE: 0", 17, TextAlignmentOptions.Center, Color.white);
            SetRect(uiMgr.scoreText.rectTransform, new Vector2(0.29f, 0.05f), new Vector2(0.70f, 0.48f));

            uiMgr.modeBadgeText = CreateTMP(topBar.transform, "ModeBadge", "MODE", 14, TextAlignmentOptions.MidlineRight, new Color(0.65f, 0.85f, 1f));
            SetRect(uiMgr.modeBadgeText.rectTransform, new Vector2(0.71f, 0.55f), new Vector2(0.89f, 0.92f));

            var pauseBtn = CreateStyledButton(topBar.transform, "PAUSE", new Color(0.22f, 0.30f, 0.44f), SimpleButtonAction.ActionType.PauseGame);
            SetRect(pauseBtn.GetComponent<RectTransform>(), new Vector2(0.90f, 0.14f), new Vector2(0.985f, 0.86f));

            // Racing HUD
            var racePanel = CreatePanel(canvasGo.transform, "RacingHUD", new Color(0.05f, 0.08f, 0.13f, 0.82f));
            SetRect(racePanel.GetComponent<RectTransform>(), new Vector2(0.01f, 0.74f), new Vector2(0.25f, 0.88f));
            uiMgr.racingPanel = racePanel;

            uiMgr.speedText = CreateTMP(racePanel.transform, "Speed", "0 km/h", 24, TextAlignmentOptions.MidlineLeft, new Color(0.35f, 0.92f, 1f));
            uiMgr.speedText.fontStyle = FontStyles.Bold;
            SetRect(uiMgr.speedText.rectTransform, new Vector2(0.06f, 0.50f), new Vector2(0.55f, 0.92f));

            uiMgr.lapText = CreateTMP(racePanel.transform, "Lap", "LAP 1/3", 19, TextAlignmentOptions.MidlineRight, Color.white);
            SetRect(uiMgr.lapText.rectTransform, new Vector2(0.55f, 0.50f), new Vector2(0.94f, 0.92f));

            uiMgr.checkpointText = CreateTMP(racePanel.transform, "CP", "CP 0/6", 16, TextAlignmentOptions.MidlineLeft, new Color(0.45f, 0.95f, 0.55f));
            SetRect(uiMgr.checkpointText.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.50f, 0.48f));

            uiMgr.timerText = CreateTMP(racePanel.transform, "Timer", "00:00.0", 16, TextAlignmentOptions.MidlineRight, Color.white);
            SetRect(uiMgr.timerText.rectTransform, new Vector2(0.50f, 0.08f), new Vector2(0.94f, 0.48f));

            // AR Tracking Banner
            var arBanner = CreatePanel(canvasGo.transform, "ARTrackingBanner", new Color(0.04f, 0.07f, 0.12f, 0.88f));
            SetRect(arBanner.GetComponent<RectTransform>(), new Vector2(0.22f, 0.40f), new Vector2(0.78f, 0.60f));
            uiMgr.arTrackingBanner = arBanner;
            uiMgr.arTrackingText = CreateTMP(arBanner.transform, "Text", "POINT WEBCAM AT IMAGE TARGET", 24, TextAlignmentOptions.Center, Color.white);
            SetRect(uiMgr.arTrackingText.rectTransform, new Vector2(0.05f, 0.1f), new Vector2(0.95f, 0.9f));

            // Controls Guide Footer
            var footer = CreatePanel(canvasGo.transform, "ControlsFooter", new Color(0.05f, 0.08f, 0.13f, 0.78f));
            SetRect(footer.GetComponent<RectTransform>(), new Vector2(0.08f, 0.01f), new Vector2(0.92f, 0.065f));
            uiMgr.controlsGuideText = CreateTMP(footer.transform, "Guide", "", 16, TextAlignmentOptions.Center, new Color(0.86f, 0.92f, 0.98f));
            SetRect(uiMgr.controlsGuideText.rectTransform, Vector2.zero, Vector2.one);

            // Pause Modal
            var pauseModal = CreatePanel(canvasGo.transform, "PauseModal", new Color(0.03f, 0.05f, 0.09f, 0.86f));
            uiMgr.pausePanel = pauseModal;
            var pCard = CreatePanel(pauseModal.transform, "PauseCard", new Color(0.10f, 0.13f, 0.20f, 0.98f));
            SetRect(pCard.GetComponent<RectTransform>(), new Vector2(0.34f, 0.20f), new Vector2(0.66f, 0.80f));

            var pTitle = CreateTMP(pCard.transform, "Title", "GAME PAUSED", 32, TextAlignmentOptions.Center, Color.white);
            pTitle.fontStyle = FontStyles.Bold;
            SetRect(pTitle.rectTransform, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.94f));

            var pCol = new GameObject("Buttons", typeof(RectTransform), typeof(VerticalLayoutGroup));
            pCol.transform.SetParent(pCard.transform, false);
            SetRect(pCol.GetComponent<RectTransform>(), new Vector2(0.12f, 0.08f), new Vector2(0.88f, 0.76f));
            var pvlg = pCol.GetComponent<VerticalLayoutGroup>();
            pvlg.spacing = 12;
            pvlg.childControlHeight = true;
            pvlg.childControlWidth = true;
            pvlg.childForceExpandHeight = true;
            pvlg.childForceExpandWidth = true;

            CreateStyledButton(pCol.transform, "RESUME", new Color(0.14f, 0.72f, 0.45f), SimpleButtonAction.ActionType.ResumeGame);
            CreateStyledButton(pCol.transform, "RESTART", new Color(0.18f, 0.52f, 0.88f), SimpleButtonAction.ActionType.RestartGame);
            var muteBtn = CreateStyledButton(pCol.transform, "SOUND: ON", new Color(0.25f, 0.34f, 0.48f), SimpleButtonAction.ActionType.ToggleMute);
            uiMgr.muteButtonText = muteBtn.GetComponentInChildren<TMP_Text>();
            CreateStyledButton(pCol.transform, "MAIN MENU", new Color(0.68f, 0.22f, 0.26f), SimpleButtonAction.ActionType.ReturnToMainMenu);

            // Victory Modal
            var vicModal = CreatePanel(canvasGo.transform, "VictoryModal", new Color(0.03f, 0.06f, 0.10f, 0.88f));
            uiMgr.victoryPanel = vicModal;
            var vCard = CreatePanel(vicModal.transform, "VictoryCard", new Color(0.10f, 0.16f, 0.24f, 0.98f));
            SetRect(vCard.GetComponent<RectTransform>(), new Vector2(0.28f, 0.22f), new Vector2(0.72f, 0.78f));

            var vTitle = CreateTMP(vCard.transform, "Title", "MISSION COMPLETE!", 36, TextAlignmentOptions.Center, new Color(0.35f, 0.95f, 0.65f));
            vTitle.fontStyle = FontStyles.Bold;
            SetRect(vTitle.rectTransform, new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.92f));

            uiMgr.victorySummaryText = CreateTMP(vCard.transform, "Summary", "", 22, TextAlignmentOptions.Center, Color.white);
            SetRect(uiMgr.victorySummaryText.rectTransform, new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.74f));

            var vPlayAgain = CreateStyledButton(vCard.transform, "PLAY AGAIN", new Color(0.14f, 0.72f, 0.45f), SimpleButtonAction.ActionType.RestartGame);
            SetRect(vPlayAgain.GetComponent<RectTransform>(), new Vector2(0.10f, 0.12f), new Vector2(0.48f, 0.28f));

            var vMenu = CreateStyledButton(vCard.transform, "MAIN MENU", new Color(0.18f, 0.52f, 0.88f), SimpleButtonAction.ActionType.ReturnToMainMenu);
            SetRect(vMenu.GetComponent<RectTransform>(), new Vector2(0.52f, 0.12f), new Vector2(0.90f, 0.28f));

            EditorSceneManager.SaveScene(playScene, "Assets/Scenes/ARAdventurePlay.unity");
        }

        private static void UpdateBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/ARAdventurePlay.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/ARCharacterWorld.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/ARScene_Animals.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/ARScene_SciFi.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/ARScene_Showcase.unity", true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static GameObject CreateUICanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = color.a > 0.01f;
            SetRect(go.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            return go;
        }

        private static TMP_Text CreateTMP(Transform parent, string name, string text, int fontSize, TextAlignmentOptions align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateStyledButton(Transform parent, string label, Color bgColor, SimpleButtonAction.ActionType actionType)
        {
            var go = new GameObject("Btn_" + label.Split('\n')[0], typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonEffects), typeof(SimpleButtonAction));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = bgColor;
            var btn = go.GetComponent<Button>();
            var sba = go.GetComponent<SimpleButtonAction>();
            sba.action = actionType;

            var txt = CreateTMP(go.transform, "Text", label, 20, TextAlignmentOptions.Center, Color.white);
            txt.fontStyle = FontStyles.Bold;
            SetRect(txt.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
            return btn;
        }

        private static Slider CreateLabeledSlider(Transform parent, string label, float anchorY)
        {
            var row = CreatePanel(parent, "Row_" + label, new Color(0.10f, 0.14f, 0.22f, 0.85f));
            SetRect(row.GetComponent<RectTransform>(), new Vector2(0.08f, anchorY), new Vector2(0.65f, anchorY + 0.09f));

            var txt = CreateTMP(row.transform, "Label", label, 20, TextAlignmentOptions.MidlineLeft, Color.white);
            SetRect(txt.rectTransform, new Vector2(0.04f, 0.1f), new Vector2(0.42f, 0.9f));

            var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(row.transform, false);
            SetRect(sliderGo.GetComponent<RectTransform>(), new Vector2(0.45f, 0.3f), new Vector2(0.95f, 0.7f));

            var bg = CreatePanel(sliderGo.transform, "Bg", new Color(0.2f, 0.25f, 0.35f, 1f));
            var fillArea = CreatePanel(sliderGo.transform, "FillArea", Color.clear);
            var fill = CreatePanel(fillArea.transform, "Fill", new Color(0.18f, 0.72f, 0.95f, 1f));
            var handle = CreatePanel(sliderGo.transform, "Handle", Color.white);
            handle.GetComponent<RectTransform>().sizeDelta = new Vector2(20, 28);

            var slider = sliderGo.GetComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            return slider;
        }

        private static Toggle CreateLabeledToggle(Transform parent, string label, float anchorY)
        {
            var row = CreatePanel(parent, "Row_" + label, new Color(0.10f, 0.14f, 0.22f, 0.85f));
            SetRect(row.GetComponent<RectTransform>(), new Vector2(0.08f, anchorY), new Vector2(0.65f, anchorY + 0.075f));

            var togGo = new GameObject("Toggle", typeof(RectTransform), typeof(Toggle));
            togGo.transform.SetParent(row.transform, false);
            SetRect(togGo.GetComponent<RectTransform>(), new Vector2(0.03f, 0.15f), new Vector2(0.95f, 0.85f));

            var box = CreatePanel(togGo.transform, "Box", new Color(0.22f, 0.28f, 0.38f, 1f));
            SetRect(box.GetComponent<RectTransform>(), new Vector2(0f, 0.1f), new Vector2(0.06f, 0.9f));
            var check = CreatePanel(box.transform, "Check", new Color(0.2f, 0.85f, 0.55f, 1f));
            SetRect(check.GetComponent<RectTransform>(), new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f));

            var txt = CreateTMP(togGo.transform, "Label", label, 20, TextAlignmentOptions.MidlineLeft, Color.white);
            SetRect(txt.rectTransform, new Vector2(0.09f, 0f), new Vector2(1f, 1f));

            var tog = togGo.GetComponent<Toggle>();
            tog.targetGraphic = box.GetComponent<Image>();
            tog.graphic = check.GetComponent<Image>();
            return tog;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
