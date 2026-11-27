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
        { "ImageTarget_BrainStem",    "MechDrone" },
        { "ImageTarget_Michelle",     "CyberpunkRobot" },
        { "ImageTarget_CesiumMan",    "LostRobot" },
        { "ImageTarget_Alien",        "Dragon" },
        { "ImageTarget_Stork",        "PhoenixBird" },
        { "ImageTarget_Flamingo",     "Crow" },
        { "ImageTarget_Fox",          "Wolf" },
        { "ImageTarget_Parrot",       "ToonCat" },
        { "ImageTarget_RiggedFigure", "Zombie" },
        { "ImageTarget_Horse",        "TRex" },
        { "ImageTarget_Knight",       "Crocodile" },
        { "ImageTarget_Robot",        "BlueWhale" },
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
            if (!File.Exists("Assets/Scenes/ARScene_Showcase.unity") && File.Exists("Assets/Characters/MechDrone/MechDrone.glb"))
            {
                SetupAll();
            }
            if (!File.Exists("Logs/targets_renamed.txt") && File.Exists("Assets/Scenes/ARScene_Showcase.unity"))
            {
                RenameImageTargetsInScenes();
            }
            if (!File.Exists("Logs/env_grid_v4.txt") && File.Exists("Assets/Audio/Wolf.wav"))
            {
                ApplyAudioEnvAndScale();
            }
        };
    }

    private const float TargetCharSize = 0.45f;

    [MenuItem("Tools/Characters/Apply Audio, Forest & Bigger Size")]
    public static void ApplyAudioEnvAndScale()
    {
        EnsureFolder("Assets/Environment/Materials");

        // Create shared environment materials
        Material grassMat   = GetOrCreateMat("Assets/Environment/Materials/Env_Grass.mat",   new Color(0.18f, 0.48f, 0.20f), 0f, 0.2f);
        Material lawnMat    = GetOrCreateMat("Assets/Environment/Materials/Env_Lawn.mat",    new Color(0.28f, 0.65f, 0.25f), 0f, 0.25f);
        Material trunkMat   = GetOrCreateMat("Assets/Environment/Materials/Env_Trunk.mat",   new Color(0.36f, 0.22f, 0.12f), 0f, 0.15f);
        Material leafMat    = GetOrCreateMat("Assets/Environment/Materials/Env_Leaves.mat",  new Color(0.12f, 0.40f, 0.15f), 0f, 0.25f);
        Material rockMat    = GetOrCreateMat("Assets/Environment/Materials/Env_Rock.mat",    new Color(0.45f, 0.46f, 0.48f), 0.1f, 0.3f);
        Material oceanMat   = GetOrCreateMat("Assets/Environment/Materials/Env_Ocean.mat",   new Color(0.06f, 0.32f, 0.62f), 0.2f, 0.85f);
        Material coralMat   = GetOrCreateMat("Assets/Environment/Materials/Env_Coral.mat",   new Color(0.95f, 0.38f, 0.45f), 0f, 0.4f);
        Material swampMat   = GetOrCreateMat("Assets/Environment/Materials/Env_Swamp.mat",   new Color(0.18f, 0.30f, 0.16f), 0.1f, 0.65f);
        Material sandMat    = GetOrCreateMat("Assets/Environment/Materials/Env_Sand.mat",    new Color(0.76f, 0.63f, 0.38f), 0f, 0.15f);
        Material darkSoil   = GetOrCreateMat("Assets/Environment/Materials/Env_DarkSoil.mat",new Color(0.16f, 0.15f, 0.17f), 0f, 0.1f);
        Material lavaMat    = GetOrCreateMat("Assets/Environment/Materials/Env_Lava.mat",    new Color(0.95f, 0.32f, 0.06f), 0f, 0.7f, new Color(0.95f, 0.28f, 0.04f) * 1.5f);
        Material padMat     = GetOrCreateMat("Assets/Environment/Materials/Env_SciFiPad.mat",new Color(0.14f, 0.17f, 0.22f), 0.7f, 0.65f);
        Material neonCyan   = GetOrCreateMat("Assets/Environment/Materials/Env_NeonCyan.mat",new Color(0.10f, 0.85f, 0.95f), 0.2f, 0.9f, new Color(0.1f, 0.8f, 0.95f) * 1.4f);
        Material neonPink   = GetOrCreateMat("Assets/Environment/Materials/Env_NeonPink.mat",new Color(0.95f, 0.15f, 0.75f), 0.2f, 0.9f, new Color(0.95f, 0.15f, 0.75f) * 1.4f);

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
                if (!root.name.StartsWith("ImageTarget_")) continue;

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

                    // Reset scale first to measure true mesh bounds accurately
                    arChar.transform.localScale = Vector3.one;
                    arChar.transform.localPosition = Vector3.zero;
                    arChar.transform.localRotation = Quaternion.identity;

                    Bounds b = ComputeMeshBoundsInRoot(arChar.gameObject);
                    float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    if (maxDim > 0.0001f)
                    {
                        float factor = TargetCharSize / maxDim;
                        arChar.transform.localScale = Vector3.one * factor;
                    }

                    // Re-seat on y=0 cleanly
                    b = ComputeMeshBoundsInRoot(arChar.gameObject);
                    arChar.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);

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

                // Build Character-Specific Virtual Environment
                string envChar = root.name.Replace("ImageTarget_", "");
                GameObject env = new GameObject("AR_Environment");
                env.transform.SetParent(root.transform, false);
                env.transform.localPosition = Vector3.zero;
                env.transform.localRotation = Quaternion.identity;
                env.transform.localScale = Vector3.one * 0.85f;

                BuildCharacterEnvironment(envChar, env.transform, grassMat, lawnMat, trunkMat, leafMat, rockMat, oceanMat, coralMat, swampMat, sandMat, darkSoil, lavaMat, padMat, neonCyan, neonPink);
                sb.AppendLine($"[{Path.GetFileName(scenePath)}] Updated {root.name} (CustomEnv={envChar})");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        EditorSceneManager.OpenScene("Assets/Scenes/ARCharacterWorld.unity", OpenSceneMode.Single);
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/env_grid_v4.txt", sb.ToString());
        Debug.Log("[SetupSketchfabCharacters] Applied Grid, Audio, Custom Environments & Clean Scale:\n" + sb.ToString());
    }

    private static Bounds ComputeMeshBoundsInRoot(GameObject go)
    {
        Bounds b = new Bounds(Vector3.zero, Vector3.zero);
        bool init = false;
        Matrix4x4 rootInv = go.transform.worldToLocalMatrix;

        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            Matrix4x4 m = rootInv * mf.transform.localToWorldMatrix;
            EncapsulateMeshBounds(ref b, ref init, mf.sharedMesh.bounds, m);
        }
        foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (smr.sharedMesh == null) continue;
            Matrix4x4 m = rootInv * smr.transform.localToWorldMatrix;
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
        Material lavaMat, Material padMat, Material neonCyan, Material neonPink)
    {
        switch (charName)
        {
            case "BlueWhale": // Deep Ocean
                CreatePrim(PrimitiveType.Cylinder, "OceanWater", parent, new Vector3(0f, -0.005f, 0f), new Vector3(0.95f, 0.005f, 0.95f), oceanMat);
                for (int i = 0; i < 7; i++)
                {
                    float a = i * Mathf.PI * 2f / 7f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 0.36f, 0.03f, Mathf.Sin(a) * 0.36f);
                    CreatePrim(PrimitiveType.Cylinder, $"Seaweed_{i}", parent, p, new Vector3(0.018f, 0.06f, 0.018f), leafMat);
                    CreatePrim(PrimitiveType.Sphere, $"Coral_{i}", parent, p + new Vector3(0.04f, -0.01f, 0f), new Vector3(0.05f, 0.04f, 0.05f), coralMat);
                }
                break;

            case "Crocodile": // Murky Swamp
                CreatePrim(PrimitiveType.Cylinder, "SwampWater", parent, new Vector3(0f, -0.005f, 0f), new Vector3(0.95f, 0.005f, 0.95f), swampMat);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI * 2f / 6f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 0.35f, 0.015f, Mathf.Sin(a) * 0.35f);
                    CreatePrim(PrimitiveType.Sphere, $"SwampRock_{i}", parent, p, new Vector3(0.07f, 0.03f, 0.06f), rockMat);
                    CreatePrim(PrimitiveType.Cylinder, $"Reed_{i}", parent, p + new Vector3(0.03f, 0.04f, 0f), new Vector3(0.01f, 0.05f, 0.01f), grassMat);
                }
                break;

            case "ToonCat": // Sunny Garden
                CreatePrim(PrimitiveType.Cylinder, "GardenLawn", parent, new Vector3(0f, -0.005f, 0f), new Vector3(0.95f, 0.005f, 0.95f), lawnMat);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * 2f / 8f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 0.36f, 0.025f, Mathf.Sin(a) * 0.36f);
                    CreatePrim(PrimitiveType.Sphere, $"Bush_{i}", parent, p, new Vector3(0.06f, 0.045f, 0.06f), leafMat);
                    CreatePrim(PrimitiveType.Sphere, $"Flower_{i}", parent, p + new Vector3(0f, 0.03f, 0f), new Vector3(0.022f, 0.022f, 0.022f), i % 2 == 0 ? coralMat : neonPink);
                }
                break;

            case "PhoenixBird": // Volcanic Fire Peak
            case "Dragon":      // Dragon Lava Lair
                CreatePrim(PrimitiveType.Cylinder, "VolcanoGround", parent, new Vector3(0f, -0.005f, 0f), new Vector3(0.95f, 0.005f, 0.95f), darkSoil);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI * 2f / 6f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 0.37f, 0.045f, Mathf.Sin(a) * 0.37f);
                    CreatePrim(PrimitiveType.Cube, $"LavaCrystal_{i}", parent, p, new Vector3(0.035f, 0.09f + (i % 2) * 0.04f, 0.035f), lavaMat);
                    CreatePrim(PrimitiveType.Sphere, $"Obsidian_{i}", parent, p + new Vector3(0.04f, -0.03f, 0f), new Vector3(0.06f, 0.035f, 0.05f), rockMat);
                }
                break;

            case "Zombie": // Spooky Graveyard
            case "Crow":   // Misty Dark Woods
                CreatePrim(PrimitiveType.Cylinder, "DarkGround", parent, new Vector3(0f, -0.005f, 0f), new Vector3(0.95f, 0.005f, 0.95f), darkSoil);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI * 2f / 6f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 0.36f, 0.04f, Mathf.Sin(a) * 0.36f);
                    CreatePrim(PrimitiveType.Cube, $"Tombstone_{i}", parent, p, new Vector3(0.045f, 0.08f, 0.018f), rockMat);
                    CreatePrim(PrimitiveType.Cylinder, $"DeadTree_{i}", parent, p + new Vector3(0.05f, 0.02f, 0f), new Vector3(0.014f, 0.06f, 0.014f), trunkMat);
                }
                break;

            case "CyberpunkRobot": // Neon Cyber Street
                CreatePrim(PrimitiveType.Cylinder, "CyberPad", parent, new Vector3(0f, -0.005f, 0f), new Vector3(0.95f, 0.005f, 0.95f), padMat);
                CreatePrim(PrimitiveType.Cylinder, "CyberRing", parent, new Vector3(0f, -0.004f, 0f), new Vector3(0.98f, 0.003f, 0.98f), neonPink);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI * 2f / 6f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 0.38f, 0.06f, Mathf.Sin(a) * 0.38f);
                    CreatePrim(PrimitiveType.Cube, $"NeonPillar_{i}", parent, p, new Vector3(0.03f, 0.12f, 0.03f), i % 2 == 0 ? neonPink : neonCyan);
                }
                break;

            case "LostRobot": // Ancient Desert Ruins
                CreatePrim(PrimitiveType.Cylinder, "DesertSand", parent, new Vector3(0f, -0.005f, 0f), new Vector3(0.95f, 0.005f, 0.95f), sandMat);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI * 2f / 6f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 0.37f, 0.045f, Mathf.Sin(a) * 0.37f);
                    CreatePrim(PrimitiveType.Cylinder, $"RuinPillar_{i}", parent, p, new Vector3(0.035f, 0.05f + (i % 3) * 0.025f, 0.035f), sandMat);
                    CreatePrim(PrimitiveType.Sphere, $"DesertRock_{i}", parent, p + new Vector3(0.04f, -0.03f, 0f), new Vector3(0.05f, 0.03f, 0.045f), rockMat);
                }
                break;

            case "MechDrone": // High-Tech Helipad
                BuildSciFiEnvironment(parent, padMat, neonCyan, rockMat);
                break;

            default: // Wolf, TRex, Showcase -> Forest / Jungle
                BuildForestEnvironment(parent, grassMat, trunkMat, leafMat, rockMat);
                break;
        }
    }

    private static void BuildForestEnvironment(Transform parent, Material grassMat, Material trunkMat, Material leafMat, Material rockMat)
    {
        // Grassy ground disc
        var ground = CreatePrim(PrimitiveType.Cylinder, "ForestGround", parent, new Vector3(0f, -0.005f, 0f), new Vector3(0.95f, 0.005f, 0.95f), grassMat);

        // Ring of stylized trees around the perimeter (keeping center clear for movement)
        int treeCount = 8;
        float radius = 0.38f;
        for (int i = 0; i < treeCount; i++)
        {
            float angle = (i * Mathf.PI * 2f) / treeCount + 0.25f;
            float r = radius + (i % 2 == 0 ? 0.03f : -0.02f);
            Vector3 pos = new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
            float hScale = 0.85f + (i % 3) * 0.2f;

            var tree = new GameObject($"Tree_{i}");
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = pos;

            // Trunk
            CreatePrim(PrimitiveType.Cylinder, "Trunk", tree.transform, new Vector3(0f, 0.045f * hScale, 0f), new Vector3(0.022f, 0.045f * hScale, 0.022f), trunkMat);
            // Lower & upper canopy
            CreatePrim(PrimitiveType.Sphere, "Canopy1", tree.transform, new Vector3(0f, 0.11f * hScale, 0f), new Vector3(0.11f, 0.09f * hScale, 0.11f), leafMat);
            CreatePrim(PrimitiveType.Sphere, "Canopy2", tree.transform, new Vector3(0f, 0.165f * hScale, 0f), new Vector3(0.075f, 0.075f * hScale, 0.075f), leafMat);
        }

        // Decorative rocks & bushes
        for (int i = 0; i < 6; i++)
        {
            float angle = (i * Mathf.PI * 2f) / 6f + 0.6f;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * 0.30f, 0.012f, Mathf.Sin(angle) * 0.30f);
            CreatePrim(PrimitiveType.Sphere, $"Rock_{i}", parent, pos, new Vector3(0.045f, 0.026f, 0.038f), rockMat);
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

    private static Material GetOrCreateMat(string path, Color color, float metallic, float smoothness, Color? emission = null)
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
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
        }
        EditorUtility.SetDirty(mat);
        return mat;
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
