using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SetupSketchfabCharacters
{
    private static readonly Dictionary<string, string> TargetToCharacter = new Dictionary<string, string>
    {
        { "ImageTarget_MechDrone",      "SportCar" },
        { "ImageTarget_SportCar",       "SportCar" },
        { "ImageTarget_CyberpunkRobot", "CartoonCar" },
        { "ImageTarget_CartoonCar",     "CartoonCar" },
        { "ImageTarget_LostRobot",      "HoverCar" },
        { "ImageTarget_HoverCar",       "HoverCar" },
        { "ImageTarget_Dragon",         "Dragon" },
        { "ImageTarget_PhoenixBird",    "PhoenixBird" },
        { "ImageTarget_Crow",           "Crow" },
        { "ImageTarget_Wolf",           "Wolf" },
        { "ImageTarget_ToonCat",        "ToonCat" },
        { "ImageTarget_Zombie",         "Zombie" },
        { "ImageTarget_TRex",           "TRex" },
        { "ImageTarget_Crocodile",      "Crocodile" },
        { "ImageTarget_BlueWhale",      "BlueWhale" },
    };

    private static readonly string[] AllTwelveCharacters =
    {
        "SportCar", "CartoonCar", "HoverCar",
        "Dragon", "PhoenixBird", "Crow",
        "Wolf", "ToonCat", "Zombie",
        "TRex", "Crocodile", "BlueWhale"
    };

    private static readonly HashSet<string> AnimalTargets = new HashSet<string>
    {
        "ImageTarget_Fox", "ImageTarget_Parrot", "ImageTarget_Knight",
        "ImageTarget_Robot", "ImageTarget_Stork", "ImageTarget_Flamingo"
    };

    private static readonly HashSet<string> SciFiTargets = new HashSet<string>
    {
        "ImageTarget_BrainStem", "ImageTarget_Michelle", "ImageTarget_CesiumMan",
        "ImageTarget_Alien", "ImageTarget_RiggedFigure", "ImageTarget_Horse"
    };

    static SetupSketchfabCharacters()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists("Logs/full_audit_v20.txt") && File.Exists("Assets/Environment/UserEnvs/racetrack/source/rainier.fbx"))
            {
                ReplaceRobotsWithCars();
            }
        };
    }

    [MenuItem("Tools/Characters/Replace Robots With 3 Cars")]
    public static void ReplaceRobotsWithCars()
    {
        EnsureFolder("Assets/Animations");
        var controllers = new Dictionary<string, AnimatorController>();
        var prefabs = new Dictionary<string, GameObject>();

        foreach (var charName in AllTwelveCharacters)
        {
            string glbPath = $"Assets/Characters/{charName}/{charName}.glb";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (prefab == null) continue;
            prefabs[charName] = prefab;

            string ctrlPath = $"Assets/Animations/{charName}_Ctrl.controller";
            var existingCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (existingCtrl != null)
            {
                controllers[charName] = existingCtrl;
                continue;
            }

            var clips = new List<AnimationClip>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(glbPath))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    clips.Add(clip);
            }

            if (clips.Count > 0)
            {
                string animPath = $"Assets/Animations/{charName}_Anim.anim";
                AnimationClip newClip = UnityEngine.Object.Instantiate(clips[0]);
                newClip.name = $"{charName}_Anim";
                newClip.legacy = false;
                newClip.wrapMode = WrapMode.Loop;
                var settings = AnimationUtility.GetAnimationClipSettings(newClip);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(newClip, settings);
                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath) != null) AssetDatabase.DeleteAsset(animPath);
                AssetDatabase.CreateAsset(newClip, animPath);

                var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
                var sm = ctrl.layers[0].stateMachine;
                var state = sm.AddState("Action");
                state.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath);
                sm.defaultState = state;
                EditorUtility.SetDirty(ctrl);
                controllers[charName] = ctrl;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string[] targetScenes =
        {
            "Assets/Scenes/ARCharacterWorld.unity",
            "Assets/Scenes/ARScene_SciFi.unity"
        };

        foreach (string scenePath in targetScenes)
        {
            if (!File.Exists(scenePath)) continue;
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
            {
                if (TargetToCharacter.TryGetValue(root.name, out string newChar))
                {
                    bool wasRenamed = (root.name != "ImageTarget_" + newChar);
                    root.name = "ImageTarget_" + newChar;
                    var existingChar = root.GetComponentInChildren<ARCharacter>(true);
                    if (wasRenamed || existingChar == null)
                    {
                        for (int i = root.transform.childCount - 1; i >= 0; i--)
                            UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

                        if (prefabs.TryGetValue(newChar, out var prefab))
                            InstantiateCharacterOnTarget(prefab, newChar, root.transform, controllers.TryGetValue(newChar, out var c) ? c : null);
                    }
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // Rebuild Showcase scene with the 12 current characters
        if (File.Exists("Assets/Scenes/ARScene_Showcase.unity"))
        {
            var showScene = EditorSceneManager.OpenScene("Assets/Scenes/ARScene_Showcase.unity", OpenSceneMode.Single);
            foreach (var root in showScene.GetRootGameObjects())
            {
                if (root.name == "ImageTarget_Showcase")
                {
                    for (int i = root.transform.childCount - 1; i >= 0; i--)
                        UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

                    int idx = 0;
                    foreach (var charName in AllTwelveCharacters)
                    {
                        if (prefabs.TryGetValue(charName, out var prefab))
                        {
                            var inst = InstantiateCharacterOnTarget(prefab, charName, root.transform, controllers.TryGetValue(charName, out var c) ? c : null);
                            inst.SetActive(idx == 0);
                            idx++;
                        }
                    }
                }
            }
            EditorSceneManager.MarkSceneDirty(showScene);
            EditorSceneManager.SaveScene(showScene);
        }

        // Re-apply audio, custom environments, and fixed positions/scales across all 4 scenes
        ApplyAudioEnvAndScale();
    }

    private const float TargetCharSize = 0.45f;

    [MenuItem("Tools/Characters/Apply Audio, Forest & Bigger Size")]
    public static void ApplyAudioEnvAndScale()
    {
        EnsureFolder("Assets/Environment/Materials");
        EnsureFolder("Assets/Environment/Textures");
        EnsureFolder("Assets/Environment/Meshes");

        // Generate procedural PBR Albedo + Normal textures for realistic environments
        var (grassTex, grassNrm)     = CreateEnvTextures("Grass",   256, EnvTexType.Grass);
        var (asphaltTex, asphaltNrm) = CreateEnvTextures("Asphalt", 256, EnvTexType.Asphalt);
        var (oceanTex, oceanNrm)     = CreateEnvTextures("Ocean",   256, EnvTexType.Water);
        var (sandTex, sandNrm)       = CreateEnvTextures("Sand",    256, EnvTexType.Sand);
        var (volcanoTex, volcanoNrm) = CreateEnvTextures("Volcano", 256, EnvTexType.Volcano);
        var (stoneTex, stoneNrm)     = CreateEnvTextures("Stone",   256, EnvTexType.Stone);
        var (barkTex, barkNrm)       = CreateEnvTextures("Bark",    256, EnvTexType.Bark);
        var (leafTex, leafNrm)       = CreateEnvTextures("Leaf",    256, EnvTexType.Grass);

        // Create shared PBR environment materials
        Material grassMat   = GetOrCreateMat("Assets/Environment/Materials/Env_Grass.mat",   new Color(0.85f, 0.95f, 0.85f), 0f, 0.22f, null, grassTex, grassNrm, 4f);
        Material lawnMat    = GetOrCreateMat("Assets/Environment/Materials/Env_Lawn.mat",    new Color(0.95f, 1.0f, 0.88f),  0f, 0.25f, null, grassTex, grassNrm, 5f);
        Material trunkMat   = GetOrCreateMat("Assets/Environment/Materials/Env_Trunk.mat",   Color.white, 0f, 0.15f, null, barkTex, barkNrm, 2f);
        Material leafMat    = GetOrCreateMat("Assets/Environment/Materials/Env_Leaves.mat",  new Color(0.55f, 0.78f, 0.52f), 0f, 0.25f, null, leafTex, leafNrm, 3f);
        Material rockMat    = GetOrCreateMat("Assets/Environment/Materials/Env_Rock.mat",    Color.white, 0.05f, 0.35f, null, stoneTex, stoneNrm, 2f);
        Material oceanMat   = GetOrCreateMat("Assets/Environment/Materials/Env_Ocean.mat",   Color.white, 0.25f, 0.88f, null, oceanTex, oceanNrm, 4f);
        Material coralMat   = GetOrCreateMat("Assets/Environment/Materials/Env_Coral.mat",   new Color(0.95f, 0.42f, 0.48f), 0f, 0.4f, null, stoneTex, stoneNrm, 2f);
        Material swampMat   = GetOrCreateMat("Assets/Environment/Materials/Env_Swamp.mat",   new Color(0.55f, 0.72f, 0.52f), 0.1f, 0.70f, null, oceanTex, oceanNrm, 4f);
        Material sandMat    = GetOrCreateMat("Assets/Environment/Materials/Env_Sand.mat",    Color.white, 0f, 0.18f, null, sandTex, sandNrm, 4f);
        Material darkSoil   = GetOrCreateMat("Assets/Environment/Materials/Env_DarkSoil.mat",new Color(0.45f, 0.42f, 0.48f), 0f, 0.15f, null, stoneTex, stoneNrm, 3f);
        Material lavaMat    = GetOrCreateMat("Assets/Environment/Materials/Env_Lava.mat",    Color.white, 0.1f, 0.65f, new Color(0.95f, 0.32f, 0.05f) * 1.3f, volcanoTex, volcanoNrm, 3f);
        Material padMat     = GetOrCreateMat("Assets/Environment/Materials/Env_SciFiPad.mat",Color.white, 0.15f, 0.35f, null, asphaltTex, asphaltNrm, 5f);
        Material neonCyan   = GetOrCreateMat("Assets/Environment/Materials/Env_NeonCyan.mat",new Color(0.95f, 0.95f, 0.95f), 0.1f, 0.5f);
        Material neonPink   = GetOrCreateMat("Assets/Environment/Materials/Env_NeonPink.mat",new Color(0.85f, 0.16f, 0.16f), 0.1f, 0.5f);

        Mesh coneMesh = GetOrCreateConeMesh("Assets/Environment/Meshes/PineCone.asset");
        Mesh rockMesh = GetOrCreateRockMesh("Assets/Environment/Meshes/SculptedRock.asset");

        string[] scenePaths =
        {
            "Assets/Scenes/ARCharacterWorld.unity",
            "Assets/Scenes/ARScene_Animals.unity",
            "Assets/Scenes/ARScene_SciFi.unity",
            "Assets/Scenes/ARScene_Showcase.unity"
        };

        var sb = new StringBuilder();
        foreach (string scenePath in scenePaths)
        {
            if (!File.Exists(scenePath)) continue;
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int targetIdx = 0;

            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "ARCamera")
                {
                    root.transform.position = new Vector3(0f, 0.55f, -1.35f);
                    root.transform.rotation = Quaternion.Euler(15f, 0f, 0f);
                }
                if (root.name == "Directional Light")
                {
                    var dl = root.GetComponent<Light>();
                    if (dl != null)
                    {
                        dl.shadows = LightShadows.Soft;
                        dl.shadowStrength = 0.65f;
                        dl.intensity = 1.35f;
                    }
                }
                if (!root.name.StartsWith("ImageTarget_")) continue;

                // Set Vuforia StatusFilter to Tracked only so scene disappears immediately when target is removed
                var handler = root.GetComponent<DefaultObserverEventHandler>();
                if (handler != null)
                {
                    handler.StatusFilter = DefaultObserverEventHandler.TrackingStatusFilter.Tracked;
                }

                // Arrange ImageTargets in a clean grid in Edit Mode so environments never overlap
                if (!scenePath.Contains("Showcase"))
                {
                    int col = targetIdx % 4;
                    int row = targetIdx / 4;
                    root.transform.position = new Vector3((col - 1.5f) * 1.15f, 0f, row * 1.15f);
                    targetIdx++;
                }

                // Remove old AR_Environment if re-running
                Transform oldEnv = root.transform.Find("AR_Environment");
                if (oldEnv != null) UnityEngine.Object.DestroyImmediate(oldEnv.gameObject);

                // Scale & attach AudioSource to each ARCharacter child
                foreach (var arChar in root.GetComponentsInChildren<ARCharacter>(true))
                {
                    bool wasActive = arChar.gameObject.activeSelf;
                    arChar.gameObject.SetActive(true);

                    // Disable unwanted Sketchfab shadow/ground planes BEFORE measuring bounds
                    foreach (var r in arChar.GetComponentsInChildren<Renderer>(true))
                    {
                        string gn = r.gameObject.name.ToLowerInvariant();
                        bool isPlane = gn.Contains("plane_unnamed") || gn == "plane_0" || gn == "plane";
                        if (!isPlane)
                        {
                            foreach (var m in r.sharedMaterials)
                            {
                                if (m != null && (m.name.ToLowerInvariant().Contains("unnamed") || m.name.ToLowerInvariant().Contains("ground_sg")))
                                    isPlane = true;
                            }
                        }
                        if (isPlane)
                        {
                            r.enabled = false;
                            r.gameObject.SetActive(false);
                        }
                    }

                    // Reset scale & position first to measure true mesh bounds in parent space
                    arChar.transform.localScale = Vector3.one;
                    arChar.transform.localPosition = Vector3.zero;
                    arChar.transform.localRotation = Quaternion.identity;

                    if (arChar.characterName == "HoverCar" && arChar.transform.childCount > 0)
                    {
                        arChar.transform.GetChild(0).localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    }

                    Bounds b = ComputeMeshBoundsInSpace(arChar.gameObject, root.transform.worldToLocalMatrix);
                    float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    if (maxDim > 0.0001f)
                    {
                        float factor = TargetCharSize / maxDim;
                        arChar.transform.localScale = Vector3.one * factor;
                    }

                    // Re-seat cleanly on top of environment (Dragon & PhoenixBird fly above the volcano crater!)
                    b = ComputeMeshBoundsInSpace(arChar.gameObject, root.transform.worldToLocalMatrix);
                    float extraY = (arChar.characterName == "Dragon" || arChar.characterName == "PhoenixBird") ? 0.36f : 0.03f;
                    arChar.transform.localPosition = new Vector3(-b.center.x, -b.min.y + extraY, -b.center.z - 0.04f);

                    foreach (var smr in arChar.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        smr.updateWhenOffscreen = true;
                    }

                    // Attach AudioSource + WAV clip
                    var audioSrc = arChar.GetComponent<AudioSource>();
                    if (audioSrc == null) audioSrc = arChar.gameObject.AddComponent<AudioSource>();
                    audioSrc.playOnAwake = false;
                    audioSrc.spatialBlend = 0f;
                    audioSrc.volume = 0.85f;
                    string clipPath = $"Assets/Audio/{arChar.characterName}.wav";
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
                    if (clip != null) audioSrc.clip = clip;

                    arChar.gameObject.SetActive(wasActive);
                }

                // Build Character-Specific Real Sketchfab 3D Environment
                string envChar = root.name.Replace("ImageTarget_", "");
                GameObject env = new GameObject("AR_Environment");
                env.transform.SetParent(root.transform, false);
                env.transform.localPosition = Vector3.zero;
                env.transform.localRotation = Quaternion.identity;
                env.transform.localScale = Vector3.one;

                BuildRealSketchfabEnvironment(envChar, env.transform);
                sb.AppendLine($"[{Path.GetFileName(scenePath)}] Updated {root.name} (RealEnv={envChar})");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        EditorSceneManager.OpenScene("Assets/Scenes/ARCharacterWorld.unity", OpenSceneMode.Single);
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/full_audit_v20.txt", sb.ToString());
        Debug.Log("[SetupSketchfabCharacters] Applied Full Texture & Scene Audit:\n" + sb.ToString());
    }

    private static void BuildRealSketchfabEnvironment(string charName, Transform parent)
    {
        // Ensure FBX user environments have their textures linked cleanly
        EnsureFbxEnvTextures("Assets/Environment/UserEnvs/graveyard/source/graveyard3.fbx", "Assets/Environment/UserEnvs/graveyard/textures");
        EnsureFbxEnvTextures("Assets/Environment/UserEnvs/swamp/source/Swamp.fbx", "Assets/Environment/UserEnvs/swamp/textures");
        EnsureFbxEnvTextures("Assets/Environment/UserEnvs/racetrack/source/rainier.fbx", "Assets/Environment/UserEnvs/racetrack/textures");

        string modelPath;
        switch (charName)
        {
            case "BlueWhale":
                modelPath = "Assets/Environment/Sketchfab/Real_Ocean.glb";
                break;
            case "Crocodile":
                modelPath = "Assets/Environment/UserEnvs/swamp/source/Swamp.fbx";
                break;
            case "PhoenixBird":
            case "Dragon":
                modelPath = "Assets/Environment/UserEnvs/erupting_volcano.glb";
                break;
            case "Zombie":
            case "Crow":
                modelPath = "Assets/Environment/UserEnvs/graveyard/source/graveyard3.fbx";
                break;
            case "SportCar":
            case "CartoonCar":
            case "HoverCar":
                modelPath = "Assets/Environment/UserEnvs/racetrack/source/rainier.fbx";
                break;
            default:
                modelPath = "Assets/Environment/Sketchfab/Real_Forest.glb";
                break;
        }

        // Place environment slightly lower and behind so character stands clearly ON TOP and IN FRONT
        PlaceSketchfabProp(modelPath, parent, new Vector3(0f, -0.06f, 0.14f), 0.90f, 0f);
    }

    private static void EnsureFbxEnvTextures(string fbxPath, string texFolder)
    {
        var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null) return;

        string matDir = Path.GetDirectoryName(fbxPath).Replace("\\", "/") + "/Materials";
        EnsureFolder(matDir);

        var texFiles = Directory.Exists(texFolder) ? Directory.GetFiles(texFolder, "*.png") : Array.Empty<string>();
        bool changed = false;

        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            if (!(asset is Material srcMat)) continue;
            string safe = SanitizeFileName(srcMat.name);
            string matPath = $"{matDir}/{safe}.mat";
            Material extMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (extMat == null)
            {
                extMat = new Material(Shader.Find("Standard"));
                extMat.color = srcMat.HasProperty("_Color") ? srcMat.GetColor("_Color") : Color.white;
                AssetDatabase.CreateAsset(extMat, matPath);
            }

            // Strip numeric suffixes like .001 and _mat / _geo
            string key = System.Text.RegularExpressions.Regex.Replace(safe.ToLowerInvariant(), @"\.\d+$", "");
            key = key.Replace("_mat", "").Replace("_geo", "");

            foreach (string tf in texFiles)
            {
                string fn = Path.GetFileNameWithoutExtension(tf).ToLowerInvariant();
                string cleanFn = fn.Replace("af_nighttrack_", "").Replace("nighttrack_", "").Replace("nightrack_", "");

                bool matched = false;
                if (key == "dead_leaf" && fn.Contains("deadleaves")) matched = true;
                else if (key == "leaf" && fn == "leaves") matched = true;
                else if (cleanFn.Contains(key) || key.Contains(cleanFn.Split('_')[0])) matched = true;

                if (!matched) continue;

                string assetTexPath = tf.Replace("\\", "/");
                if (fn.Contains("base_color") || fn.Contains("basecolor") || fn.EndsWith("_base") || fn == "leaves" ||
                    (!fn.Contains("normal") && !fn.Contains("roughness") && !fn.Contains("metallic") && !fn.Contains("emissive")))
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetTexPath);
                    if (tex != null) extMat.SetTexture("_MainTex", tex);

                    // Enable Alpha Cutout for foliage, leaves, fences, and alpha-mapped textures (prevents white squares!)
                    if (fn.Contains("leaf") || fn.Contains("leaves") || fn.Contains("deadleaves") || fn.Contains("bush") || fn.Contains("alpha") || fn.Contains("fence") || fn.Contains("railing") || key.Contains("alpha"))
                    {
                        extMat.SetFloat("_Mode", 1f);
                        extMat.SetFloat("_Cutoff", 0.4f);
                        extMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                        extMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                        extMat.SetInt("_ZWrite", 1);
                        extMat.EnableKeyword("_ALPHATEST_ON");
                        extMat.DisableKeyword("_ALPHABLEND_ON");
                        extMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                        extMat.renderQueue = 2450;
                    }
                }
                else if (fn.Contains("normal"))
                {
                    var ti = AssetImporter.GetAtPath(assetTexPath) as TextureImporter;
                    if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        ti.SaveAndReimport();
                    }
                    var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(assetTexPath);
                    if (nrm != null) { extMat.SetTexture("_BumpMap", nrm); extMat.EnableKeyword("_NORMALMAP"); }
                }
                else if (fn.Contains("emissive"))
                {
                    var em = AssetDatabase.LoadAssetAtPath<Texture2D>(assetTexPath);
                    if (em != null) { extMat.SetTexture("_EmissionMap", em); extMat.EnableKeyword("_EMISSION"); extMat.SetColor("_EmissionColor", Color.white); }
                }
            }

            EditorUtility.SetDirty(extMat);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), srcMat.name), extMat);
            changed = true;
        }

        if (changed) importer.SaveAndReimport();
    }

    private static string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name;
    }

    private static Bounds ComputeMeshBoundsInSpace(GameObject go, Matrix4x4 targetWorldToLocal)
    {
        Bounds b = new Bounds(Vector3.zero, Vector3.zero);
        bool init = false;

        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf.gameObject.activeInHierarchy || mf.sharedMesh == null) continue;
            Matrix4x4 m = targetWorldToLocal * mf.transform.localToWorldMatrix;
            EncapsulateMeshBounds(ref b, ref init, mf.sharedMesh.bounds, m);
        }
        foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (!smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
            Matrix4x4 m = targetWorldToLocal * smr.transform.localToWorldMatrix;
            EncapsulateMeshBounds(ref b, ref init, smr.sharedMesh.bounds, m);
        }

        return init ? b : new Bounds(Vector3.zero, Vector3.one * 0.2f);
    }

    private static void EncapsulateMeshBounds(ref Bounds b, ref bool init, Bounds localBounds, Matrix4x4 m)
    {
        Vector3 c = localBounds.center;
        Vector3 e = localBounds.extents;
        for (int ix = -1; ix <= 1; ix += 2)
        for (int iy = -1; iy <= 1; iy += 2)
        for (int iz = -1; iz <= 1; iz += 2)
        {
            Vector3 pt = m.MultiplyPoint3x4(c + new Vector3(e.x * ix, e.y * iy, e.z * iz));
            if (!init) { b = new Bounds(pt, Vector3.zero); init = true; }
            else b.Encapsulate(pt);
        }
    }

    private static void BuildCharacterEnvironment(
        string charName, Transform parent,
        Material grassMat, Material lawnMat, Material trunkMat, Material leafMat, Material rockMat,
        Material oceanMat, Material coralMat, Material swampMat, Material sandMat, Material darkSoil,
        Material lavaMat, Material padMat, Material neonCyan, Material neonPink,
        Mesh coneMesh, Mesh rockMesh)
    {
        switch (charName)
        {
            case "BlueWhale": // Deep Ocean
                CreatePrim(PrimitiveType.Cylinder, "OceanWater", parent, new Vector3(0f, -0.005f, 0f), new Vector3(1.0f, 0.005f, 1.0f), oceanMat);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * 2f / 8f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 0.38f, 0.025f, Mathf.Sin(a) * 0.38f);
                    CreateMeshObj($"CoralRock_{i}", parent, rockMesh, p, new Vector3(0.06f, 0.04f, 0.06f), i % 2 == 0 ? coralMat : rockMat);
                    CreateMeshObj($"Kelp_{i}", parent, coneMesh, p + new Vector3(0.03f, 0.03f, 0f), new Vector3(0.025f, 0.07f, 0.025f), leafMat);
                }
                break;

            case "Crocodile": // Murky Swamp
                CreatePrim(PrimitiveType.Cylinder, "SwampWater", parent, new Vector3(0f, -0.005f, 0f), new Vector3(1.0f, 0.005f, 1.0f), swampMat);
                for (int i = 0; i < 7; i++)
                {
                    float a = i * Mathf.PI * 2f / 7f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 0.37f, 0.015f, Mathf.Sin(a) * 0.37f);
                    CreateMeshObj($"SwampRock_{i}", parent, rockMesh, p, new Vector3(0.075f, 0.035f, 0.065f), rockMat);
                    CreateMeshObj($"Reed_{i}", parent, coneMesh, p + new Vector3(0.02f, 0.03f, 0f), new Vector3(0.015f, 0.06f, 0.015f), grassMat);
                }
                break;

            case "ToonCat": // Sunny Garden + Sketchfab Forest Pack
                CreatePrim(PrimitiveType.Cylinder, "GardenLawn", parent, new Vector3(0f, -0.005f, 0f), new Vector3(1.0f, 0.005f, 1.0f), lawnMat);
                PlaceSketchfabProp("Assets/Environment/Sketchfab/Env_ForestPack.glb", parent, new Vector3(0f, 0f, 0.34f), 0.65f, 0f);
                break;

            case "PhoenixBird": // Volcanic Fire Peak + Sketchfab Volcano Island
            case "Dragon":      // Dragon Lava Lair + Sketchfab Volcano Island
                CreatePrim(PrimitiveType.Cylinder, "VolcanoGround", parent, new Vector3(0f, -0.005f, 0f), new Vector3(1.0f, 0.005f, 1.0f), lavaMat);
                PlaceSketchfabProp("Assets/Environment/Sketchfab/Env_VolcanoIsland.glb", parent, new Vector3(0f, 0f, 0.32f), 0.60f, 0f);
                break;

            case "Zombie": // Spooky Graveyard + Sketchfab SpookyTree & Gravestones
            case "Crow":   // Misty Dark Woods + Sketchfab SpookyTree & Gravestones
                CreatePrim(PrimitiveType.Cylinder, "DarkGround", parent, new Vector3(0f, -0.005f, 0f), new Vector3(1.0f, 0.005f, 1.0f), darkSoil);
                PlaceSketchfabProp("Assets/Environment/Sketchfab/Env_SpookyTree.glb", parent, new Vector3(-0.30f, 0f, 0.25f), 0.48f, 20f);
                PlaceSketchfabProp("Assets/Environment/Sketchfab/Env_Gravestones.glb", parent, new Vector3(0.28f, 0f, 0.22f), 0.42f, -15f);
                break;

            case "CartoonCar": // Race Track + Sketchfab Starting Line
            case "HoverCar":   // Race Track + Sketchfab Starting Line
            case "SportCar":   // Race Track + Sketchfab Starting Line
                BuildRaceTrackEnvironment(parent, padMat, grassMat, neonPink, neonCyan, rockMat);
                PlaceSketchfabProp("Assets/Environment/Sketchfab/Env_StartLine.glb", parent, new Vector3(0f, 0f, 0.30f), 0.65f, 0f);
                break;

            default: // Wolf, TRex, Showcase -> Forest + Sketchfab Forest Pack
                BuildForestEnvironment(parent, grassMat, trunkMat, leafMat, rockMat, coneMesh, rockMesh);
                PlaceSketchfabProp("Assets/Environment/Sketchfab/Env_ForestPack.glb", parent, new Vector3(0f, 0f, 0.34f), 0.68f, 0f);
                break;
        }
    }

    private static void BuildRaceTrackEnvironment(Transform parent, Material asphaltMat, Material grassMat, Material redMat, Material whiteMat, Material barrierMat)
    {
        // Asphalt race track surface + green infield
        CreatePrim(PrimitiveType.Cylinder, "TrackAsphalt", parent, new Vector3(0f, -0.006f, 0f), new Vector3(1.05f, 0.005f, 1.05f), asphaltMat);
        CreatePrim(PrimitiveType.Cylinder, "TrackInfield", parent, new Vector3(0f, -0.004f, 0f), new Vector3(0.42f, 0.005f, 0.42f), grassMat);

        // Red & white racing curbs around the outer edge
        int segments = 16;
        float curbRadius = 0.48f;
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * curbRadius, 0.006f, Mathf.Sin(angle) * curbRadius);
            var curb = CreatePrim(PrimitiveType.Cube, $"Curb_{i}", parent, pos, new Vector3(0.11f, 0.015f, 0.04f), i % 2 == 0 ? redMat : whiteMat);
            curb.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + 90f, 0f);
        }

        // Start/Finish line strips
        for (int i = 0; i < 4; i++)
        {
            CreatePrim(PrimitiveType.Cube, $"StartLine_{i}", parent, new Vector3(0f, 0.002f, -0.34f + i * 0.045f), new Vector3(0.03f, 0.004f, 0.03f), i % 2 == 0 ? whiteMat : barrierMat);
        }
    }

    private static void BuildForestEnvironment(Transform parent, Material grassMat, Material trunkMat, Material leafMat, Material rockMat, Mesh coneMesh, Mesh rockMesh)
    {
        CreatePrim(PrimitiveType.Cylinder, "ForestGround", parent, new Vector3(0f, -0.005f, 0f), new Vector3(1.0f, 0.005f, 1.0f), grassMat);

        // Multi-tiered realistic pine trees around the perimeter
        int treeCount = 8;
        float radius = 0.39f;
        for (int i = 0; i < treeCount; i++)
        {
            float angle = (i * Mathf.PI * 2f) / treeCount + 0.25f;
            float r = radius + (i % 2 == 0 ? 0.03f : -0.02f);
            Vector3 pos = new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
            float hScale = 0.85f + (i % 3) * 0.2f;

            var tree = new GameObject($"PineTree_{i}");
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = pos;

            CreatePrim(PrimitiveType.Cylinder, "Trunk", tree.transform, new Vector3(0f, 0.04f * hScale, 0f), new Vector3(0.020f, 0.04f * hScale, 0.020f), trunkMat);
            CreateMeshObj("PineLayer1", tree.transform, coneMesh, new Vector3(0f, 0.095f * hScale, 0f), new Vector3(0.11f, 0.085f * hScale, 0.11f), leafMat);
            CreateMeshObj("PineLayer2", tree.transform, coneMesh, new Vector3(0f, 0.145f * hScale, 0f), new Vector3(0.085f, 0.075f * hScale, 0.085f), leafMat);
            CreateMeshObj("PineLayer3", tree.transform, coneMesh, new Vector3(0f, 0.19f * hScale, 0f), new Vector3(0.055f, 0.065f * hScale, 0.055f), leafMat);
        }

        // Sculpted rocks around the border
        for (int i = 0; i < 6; i++)
        {
            float angle = (i * Mathf.PI * 2f) / 6f + 0.6f;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * 0.31f, 0.012f, Mathf.Sin(angle) * 0.31f);
            CreateMeshObj($"Rock_{i}", parent, rockMesh, pos, new Vector3(0.05f, 0.032f, 0.045f), rockMat);
        }
    }

    private static void BuildSciFiEnvironment(Transform parent, Material padMat, Material neonMat, Material metalMat)
    {
        // Tech landing pad
        CreatePrim(PrimitiveType.Cylinder, "SciFiPad", parent, new Vector3(0f, -0.005f, 0f), new Vector3(0.95f, 0.005f, 0.95f), padMat);
        CreatePrim(PrimitiveType.Cylinder, "NeonRing", parent, new Vector3(0f, -0.004f, 0f), new Vector3(0.98f, 0.003f, 0.98f), neonMat);

        // 6 glowing energy pylons around perimeter
        for (int i = 0; i < 6; i++)
        {
            float angle = (i * Mathf.PI * 2f) / 6f;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * 0.38f, 0f, Mathf.Sin(angle) * 0.38f);

            var pylon = new GameObject($"Pylon_{i}");
            pylon.transform.SetParent(parent, false);
            pylon.transform.localPosition = pos;

            CreatePrim(PrimitiveType.Cube, "Base", pylon.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.04f, 0.08f, 0.04f), metalMat);
            CreatePrim(PrimitiveType.Cube, "Core", pylon.transform, new Vector3(0f, 0.10f, 0f), new Vector3(0.025f, 0.05f, 0.025f), neonMat);
        }
    }

    private static GameObject CreatePrim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        var col = go.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);
        var r = go.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
        return go;
    }

    private static Material GetOrCreateMat(string path, Color color, float metallic, float smoothness, Color? emission = null, Texture2D albedo = null, Texture2D normal = null, float tiling = 1f)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_Color", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Glossiness", smoothness);
        if (albedo != null)
        {
            mat.SetTexture("_MainTex", albedo);
            mat.SetTextureScale("_MainTex", new Vector2(tiling, tiling));
        }
        if (normal != null)
        {
            mat.SetTexture("_BumpMap", normal);
            mat.SetTextureScale("_BumpMap", new Vector2(tiling, tiling));
            mat.EnableKeyword("_NORMALMAP");
        }
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void PlaceSketchfabProp(string glbPath, Transform parent, Vector3 localPos, float targetSize, float yaw)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
        if (prefab == null) return;

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        inst.transform.localScale = Vector3.one;

        // Strip any embedded Cameras, Lights, AudioListeners, or Animators from Sketchfab environment GLBs
        foreach (var cam in inst.GetComponentsInChildren<Camera>(true)) UnityEngine.Object.DestroyImmediate(cam);
        foreach (var lgt in inst.GetComponentsInChildren<Light>(true)) UnityEngine.Object.DestroyImmediate(lgt);
        foreach (var al in inst.GetComponentsInChildren<AudioListener>(true)) UnityEngine.Object.DestroyImmediate(al);
        foreach (var anim in inst.GetComponentsInChildren<Animation>(true)) UnityEngine.Object.DestroyImmediate(anim);
        foreach (var anim in inst.GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(anim);
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            string rn = r.gameObject.name.ToLowerInvariant();
            if (rn.Contains("sky") || rn.Contains("panorama") || rn.Contains("star"))
                r.gameObject.SetActive(false);
        }

        Bounds b = ComputeMeshBoundsInSpace(inst, parent.worldToLocalMatrix);
        float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (maxDim > 0.0001f)
        {
            inst.transform.localScale = Vector3.one * (targetSize / maxDim);
        }

        b = ComputeMeshBoundsInSpace(inst, parent.worldToLocalMatrix);
        inst.transform.localPosition = localPos + new Vector3(-b.center.x, -b.min.y, -b.center.z);
    }

    private static GameObject CreateMeshObj(string name, Transform parent, Mesh mesh, Vector3 localPos, Vector3 localScale, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        return go;
    }

    private static Mesh GetOrCreateConeMesh(string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;

        int segs = 12;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        verts.Add(new Vector3(0f, 0.5f, 0f)); // apex
        uvs.Add(new Vector2(0.5f, 1f));
        for (int i = 0; i <= segs; i++)
        {
            float a = (i / (float)segs) * Mathf.PI * 2f;
            verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, -0.5f, Mathf.Sin(a) * 0.5f));
            uvs.Add(new Vector2(i / (float)segs, 0f));
        }
        for (int i = 1; i <= segs; i++)
        {
            tris.Add(0); tris.Add(i + 1); tris.Add(i);
        }

        var mesh = new Mesh { name = "PineCone" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private static Mesh GetOrCreateRockMesh(string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;

        var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var src = temp.GetComponent<MeshFilter>().sharedMesh;
        var mesh = UnityEngine.Object.Instantiate(src);
        mesh.name = "SculptedRock";
        UnityEngine.Object.DestroyImmediate(temp);

        var verts = mesh.vertices;
        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 v = verts[i];
            float n = 0.85f + 0.25f * Mathf.Sin(v.x * 9f + v.y * 7f) * Mathf.Cos(v.z * 8f);
            verts[i] = v * n;
        }
        mesh.vertices = verts;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private enum EnvTexType { Grass, Asphalt, Water, Sand, Volcano, Stone, Bark }

    private static (Texture2D albedo, Texture2D normal) CreateEnvTextures(string name, int size, EnvTexType type)
    {
        string aPath = $"Assets/Environment/Textures/Env_{name}_Albedo.png";
        string nPath = $"Assets/Environment/Textures/Env_{name}_Normal.png";

        Color[] col = new Color[size * size];
        float[] h = new float[size * size];

        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float n = Mathf.PerlinNoise(u * 12f, v * 12f) * 0.6f + Mathf.PerlinNoise(u * 32f, v * 32f) * 0.4f;
                float hv = n;
                Color c = Color.white;

                switch (type)
                {
                    case EnvTexType.Grass:
                        c = Color.Lerp(new Color(0.14f, 0.36f, 0.14f), new Color(0.28f, 0.56f, 0.22f), n);
                        break;
                    case EnvTexType.Asphalt:
                        float grit = Mathf.PerlinNoise(u * 48f, v * 48f);
                        c = Color.Lerp(new Color(0.12f, 0.13f, 0.15f), new Color(0.22f, 0.23f, 0.26f), grit);
                        hv = grit;
                        break;
                    case EnvTexType.Water:
                        float wave = Mathf.Sin(u * Mathf.PI * 8f + n * 4f) * 0.5f + 0.5f;
                        c = Color.Lerp(new Color(0.05f, 0.26f, 0.54f), new Color(0.14f, 0.48f, 0.78f), wave);
                        hv = wave;
                        break;
                    case EnvTexType.Sand:
                        float ripple = Mathf.Sin(v * Mathf.PI * 12f + n * 2.5f) * 0.5f + 0.5f;
                        c = Color.Lerp(new Color(0.68f, 0.54f, 0.32f), new Color(0.84f, 0.72f, 0.46f), ripple);
                        hv = ripple;
                        break;
                    case EnvTexType.Volcano:
                        bool crack = n > 0.64f;
                        c = crack ? new Color(0.95f, 0.32f, 0.05f) : Color.Lerp(new Color(0.12f, 0.10f, 0.11f), new Color(0.22f, 0.18f, 0.18f), n);
                        hv = crack ? 0.1f : 0.7f + n * 0.3f;
                        break;
                    case EnvTexType.Stone:
                        c = Color.Lerp(new Color(0.32f, 0.33f, 0.35f), new Color(0.56f, 0.57f, 0.58f), n);
                        break;
                    case EnvTexType.Bark:
                        float groove = Mathf.PerlinNoise(u * 28f, v * 5f);
                        c = Color.Lerp(new Color(0.22f, 0.13f, 0.07f), new Color(0.42f, 0.26f, 0.14f), groove);
                        hv = groove;
                        break;
                }
                c.a = 1f;
                col[y * size + x] = c;
                h[y * size + x] = hv;
            }
        }

        var ta = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ta.SetPixels(col);
        ta.Apply();
        File.WriteAllBytes(aPath, ta.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(ta);

        Color[] nrm = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            int ym = (y - 1 + size) % size, yp = (y + 1) % size;
            for (int x = 0; x < size; x++)
            {
                int xm = (x - 1 + size) % size, xp = (x + 1) % size;
                float dx = (h[y * size + xp] - h[y * size + xm]) * 2.5f;
                float dy = (h[yp * size + x] - h[ym * size + x]) * 2.5f;
                Vector3 nv = new Vector3(-dx, -dy, 1f).normalized;
                nrm[y * size + x] = new Color(nv.x * 0.5f + 0.5f, nv.y * 0.5f + 0.5f, nv.z * 0.5f + 0.5f, 1f);
            }
        }
        var tn = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tn.SetPixels(nrm);
        tn.Apply();
        File.WriteAllBytes(nPath, tn.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tn);

        AssetDatabase.ImportAsset(aPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(nPath, ImportAssetOptions.ForceUpdate);
        var ti = AssetImporter.GetAtPath(nPath) as TextureImporter;
        if (ti != null && ti.textureType != TextureImporterType.NormalMap)
        {
            ti.textureType = TextureImporterType.NormalMap;
            ti.SaveAndReimport();
        }
        return (AssetDatabase.LoadAssetAtPath<Texture2D>(aPath), AssetDatabase.LoadAssetAtPath<Texture2D>(nPath));
    }

    [MenuItem("Tools/Characters/Rename ImageTargets In All Scenes")]
    public static void RenameImageTargetsInScenes()
    {
        string[] scenePaths =
        {
            "Assets/Scenes/ARCharacterWorld.unity",
            "Assets/Scenes/ARScene_Animals.unity",
            "Assets/Scenes/ARScene_SciFi.unity"
        };

        var sb = new StringBuilder();
        foreach (string path in scenePaths)
        {
            if (!File.Exists(path)) continue;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
            {
                if (TargetToCharacter.TryGetValue(root.name, out string newCharName))
                {
                    string oldName = root.name;
                    root.name = "ImageTarget_" + newCharName;
                    sb.AppendLine($"[{Path.GetFileName(path)}] {oldName} -> {root.name}");
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        EditorSceneManager.OpenScene("Assets/Scenes/ARCharacterWorld.unity", OpenSceneMode.Single);
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/targets_renamed.txt", sb.ToString());
        Debug.Log("[SetupSketchfabCharacters] Renamed ImageTargets:\n" + sb.ToString());
    }

    [MenuItem("Tools/Characters/Setup Sketchfab Characters & 3 AR Scenes")]
    public static void SetupAll()
    {
        EnsureFolder("Assets/Animations");
        EnsureFolder("Assets/Scenes");
        var report = new StringBuilder();

        // 1. Create AnimatorControllers for all 12 GLB characters
        var controllers = new Dictionary<string, AnimatorController>();
        var prefabs = new Dictionary<string, GameObject>();

        foreach (var charName in TargetToCharacter.Values)
        {
            string glbPath = $"Assets/Characters/{charName}/{charName}.glb";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (prefab == null)
            {
                report.AppendLine($"[ERROR] Missing GLB prefab at {glbPath}");
                continue;
            }
            prefabs[charName] = prefab;

            var allAssets = AssetDatabase.LoadAllAssetsAtPath(glbPath);
            int texCount = 0;
            int matCount = 0;
            var clips = new List<AnimationClip>();

            foreach (var asset in allAssets)
            {
                if (asset is Texture2D) texCount++;
                else if (asset is Material) matCount++;
                else if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    clips.Add(clip);
            }

            AnimatorController ctrl = null;
            if (clips.Count > 0)
            {
                AnimationClip srcClip = clips[0];
                string animPath = $"Assets/Animations/{charName}_Anim.anim";
                AnimationClip newClip = UnityEngine.Object.Instantiate(srcClip);
                newClip.name = $"{charName}_Anim";
                newClip.legacy = false;
                newClip.wrapMode = WrapMode.Loop;

                var settings = AnimationUtility.GetAnimationClipSettings(newClip);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(newClip, settings);

                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath) != null)
                    AssetDatabase.DeleteAsset(animPath);
                AssetDatabase.CreateAsset(newClip, animPath);

                string ctrlPath = $"Assets/Animations/{charName}_Ctrl.controller";
                if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
                    AssetDatabase.DeleteAsset(ctrlPath);
                ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
                var rootStateMachine = ctrl.layers[0].stateMachine;
                var state = rootStateMachine.AddState("Action");
                state.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath);
                rootStateMachine.defaultState = state;
                EditorUtility.SetDirty(ctrl);
            }

            controllers[charName] = ctrl;
            report.AppendLine($"[OK] {charName}: textures={texCount}, materials={matCount}, clips={clips.Count}");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // 2. Update main ARCharacterWorld.unity scene
        string mainScenePath = "Assets/Scenes/ARCharacterWorld.unity";
        var mainScene = EditorSceneManager.OpenScene(mainScenePath, OpenSceneMode.Single);

        foreach (var root in mainScene.GetRootGameObjects())
        {
            if (root.name == "ARManager")
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);
                if (root.GetComponent<ARInputAndUI>() == null)
                    root.AddComponent<ARInputAndUI>();
            }

            if (TargetToCharacter.TryGetValue(root.name, out string charName))
            {
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

                if (prefabs.TryGetValue(charName, out var prefab) && prefab != null)
                {
                    InstantiateCharacterOnTarget(prefab, charName, root.transform, controllers.TryGetValue(charName, out var ctrl) ? ctrl : null);
                    report.AppendLine($"[SCENE] Placed {charName} under {root.name}");
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(mainScene);
        EditorSceneManager.SaveScene(mainScene);

        // 3. Create 3 additional AR scenes by duplicating ARCharacterWorld.unity
        string animalsPath = "Assets/Scenes/ARScene_Animals.unity";
        string scifiPath   = "Assets/Scenes/ARScene_SciFi.unity";
        string showPath    = "Assets/Scenes/ARScene_Showcase.unity";

        AssetDatabase.CopyAsset(mainScenePath, animalsPath);
        AssetDatabase.CopyAsset(mainScenePath, scifiPath);
        AssetDatabase.CopyAsset(mainScenePath, showPath);
        AssetDatabase.Refresh();

        // Filter ARScene_Animals
        FilterSceneTargets(animalsPath, targetName => AnimalTargets.Contains(targetName));
        report.AppendLine("[SCENE] Created ARScene_Animals.unity (6 animal characters)");

        // Filter ARScene_SciFi
        FilterSceneTargets(scifiPath, targetName => SciFiTargets.Contains(targetName));
        report.AppendLine("[SCENE] Created ARScene_SciFi.unity (6 sci-fi/monster characters)");

        // Build ARScene_Showcase (single ImageTarget_Showcase with all 12 switchable characters)
        BuildShowcaseScene(showPath, prefabs, controllers);
        report.AppendLine("[SCENE] Created ARScene_Showcase.unity (all 12 characters on 1 target)");

        // 4. Register all 4 scenes in Build Settings
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(mainScenePath, true),
            new EditorBuildSettingsScene(animalsPath, true),
            new EditorBuildSettingsScene(scifiPath, true),
            new EditorBuildSettingsScene(showPath, true),
        };

        // Re-open main scene
        EditorSceneManager.OpenScene(mainScenePath, OpenSceneMode.Single);

        string outPath = Path.Combine(Application.dataPath, "..", "Logs", "sketchfab_setup.txt");
        File.WriteAllText(outPath, report.ToString());
        Debug.Log("[SetupSketchfabCharacters] Done:\n" + report.ToString());
    }

    private static void FilterSceneTargets(string scenePath, Func<string, bool> keepTarget)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name.StartsWith("ImageTarget_") && !keepTarget(root.name))
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void BuildShowcaseScene(string scenePath, Dictionary<string, GameObject> prefabs, Dictionary<string, AnimatorController> controllers)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        GameObject showcaseTarget = null;

        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "ImageTarget_BrainStem")
            {
                showcaseTarget = root;
                showcaseTarget.name = "ImageTarget_Showcase";
                for (int i = showcaseTarget.transform.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(showcaseTarget.transform.GetChild(i).gameObject);
            }
            else if (root.name.StartsWith("ImageTarget_"))
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        if (showcaseTarget != null)
        {
            int idx = 0;
            foreach (var charName in TargetToCharacter.Values)
            {
                if (prefabs.TryGetValue(charName, out var prefab) && prefab != null)
                {
                    var inst = InstantiateCharacterOnTarget(prefab, charName, showcaseTarget.transform, controllers.TryGetValue(charName, out var ctrl) ? ctrl : null);
                    inst.SetActive(idx == 0);
                    idx++;
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static GameObject InstantiateCharacterOnTarget(GameObject prefab, string charName, Transform parent, AnimatorController ctrl)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = charName;
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        foreach (var legacyAnim in instance.GetComponentsInChildren<Animation>(true))
            UnityEngine.Object.DestroyImmediate(legacyAnim);

        Bounds b = ComputeBounds(instance);
        float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        float scale = maxDim > 0.0001f ? (TargetCharSize / maxDim) : 0.15f;
        instance.transform.localScale = Vector3.one * scale;

        b = ComputeBounds(instance);
        Vector3 targetCenter = parent.position;
        instance.transform.position += new Vector3(targetCenter.x - b.center.x, targetCenter.y - b.min.y, targetCenter.z - b.center.z);

        Animator anim = instance.GetComponent<Animator>();
        if (anim == null) anim = instance.AddComponent<Animator>();
        if (ctrl != null) anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;

        var arChar = instance.GetComponent<ARCharacter>();
        if (arChar == null) arChar = instance.AddComponent<ARCharacter>();
        arChar.characterName = charName;

        return instance;
    }

    private static Bounds ComputeBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.1f);
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);
        return b;
    }

    private static void EnsureFolder(string assetPath)
    {
        string[] parts = assetPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
