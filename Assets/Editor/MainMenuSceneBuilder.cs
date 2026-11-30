#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ARAdventure;

/// <summary>
/// Editor tool — Tools > AR Adventure > Rebuild Main Menu Visual Scene
/// Rebuilds the Main Menu scene with professional lighting, animated platform,
/// and correctly-oriented character preview.
/// </summary>
public static class MainMenuSceneBuilder
{
    [MenuItem("Tools/AR Adventure/Rebuild Main Menu Visual Scene")]
    public static void RebuildMainMenuScene()
    {
        // ── 1. RENDER SETTINGS ───────────────────────────────────────────────
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor    = new Color(0.08f, 0.12f, 0.25f);
        RenderSettings.ambientEquatorColor = new Color(0.05f, 0.09f, 0.18f);
        RenderSettings.ambientGroundColor  = new Color(0.02f, 0.03f, 0.08f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.025f;
        RenderSettings.fogColor = new Color(0.05f, 0.07f, 0.18f, 1f);

        // ── 2. DIRECTIONAL LIGHT (sun/moon) ──────────────────────────────────
        var dirObj = GameObject.Find("Directional Light") ?? new GameObject("Directional Light");
        var dirLight = dirObj.GetComponent<Light>() ?? dirObj.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.color = new Color(0.72f, 0.75f, 1.0f);
        dirLight.intensity = 1.4f;
        dirLight.shadows = LightShadows.Soft;
        dirLight.shadowStrength = 0.65f;
        dirObj.transform.rotation = Quaternion.Euler(45f, -30f, 0f);

        // ── 3. STAGE ROOT ─────────────────────────────────────────────────────
        const string STAGE_NAME = "MenuBgStage";
        var stageGo = GameObject.Find(STAGE_NAME) ?? new GameObject(STAGE_NAME);
        stageGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        stageGo.transform.localScale = Vector3.one;

        // ── 3a. Platform disc ─────────────────────────────────────────────────
        BuildPlatform(stageGo.transform);

        // ── 3b. Rim lights ────────────────────────────────────────────────────
        AddRimLight(stageGo.transform, "RimLight_Blue",
                    new Color(0.1f, 0.3f, 1.0f), 3.5f,
                    new Vector3(-1.8f, 1.5f, -1.5f));
        AddRimLight(stageGo.transform, "RimLight_Orange",
                    new Color(1.0f, 0.45f, 0.1f), 2.0f,
                    new Vector3(2.0f, 1.0f, -1.2f));
        AddRimLight(stageGo.transform, "RimLight_Fill",
                    new Color(0.4f, 0.5f, 0.8f), 1.0f,
                    new Vector3(0f, 2.5f, 2.5f));

        // ── 3c. Floating star particles (simple sphere swarm) ─────────────────
        BuildStarField(stageGo.transform);

        // ── 4. MENU CAMERA ────────────────────────────────────────────────────
        const string CAM_NAME = "MenuBgCamera";
        var camGo = GameObject.Find(CAM_NAME) ?? new GameObject(CAM_NAME);
        camGo.transform.position = new Vector3(0f, 1.4f, -4.5f);
        camGo.transform.LookAt(new Vector3(0f, 0.8f, 0f));
        var cam = camGo.GetComponent<Camera>() ?? camGo.AddComponent<Camera>();
        cam.fieldOfView = 42f;
        cam.farClipPlane = 60f;
        cam.nearClipPlane = 0.08f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.04f, 0.14f, 1f);

        EditorUtility.SetDirty(stageGo);
        EditorUtility.SetDirty(dirObj);
        EditorUtility.SetDirty(camGo);
        Debug.Log("[MainMenuSceneBuilder] ✓ Main Menu visual scene rebuilt successfully!");
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static void BuildPlatform(Transform parent)
    {
        const string NAME = "Platform";
        var existing = parent.Find(NAME);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        // Base disc
        var platform = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        platform.name = NAME;
        platform.transform.SetParent(parent, false);
        platform.transform.localPosition = new Vector3(0f, -0.05f, 0f);
        platform.transform.localScale = new Vector3(2.4f, 0.06f, 2.4f);
        Object.DestroyImmediate(platform.GetComponent<CapsuleCollider>());

        // Glossy glowing material
        var mat = new Material(Shader.Find("Standard"));
        mat.SetFloat("_Metallic", 0.9f);
        mat.SetFloat("_Glossiness", 0.98f);
        mat.color = new Color(0.08f, 0.12f, 0.28f);
        mat.SetColor("_EmissionColor", new Color(0.0f, 0.08f, 0.35f) * 1.5f);
        mat.EnableKeyword("_EMISSION");
        platform.GetComponent<Renderer>().sharedMaterial = mat;

        // Inner glowing ring
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "Platform_Ring";
        ring.transform.SetParent(parent, false);
        ring.transform.localPosition = new Vector3(0f, 0.0f, 0f);
        ring.transform.localScale = new Vector3(1.6f, 0.015f, 1.6f);
        Object.DestroyImmediate(ring.GetComponent<CapsuleCollider>());
        var ringMat = new Material(Shader.Find("Standard"));
        ringMat.SetFloat("_Metallic", 1.0f);
        ringMat.SetFloat("_Glossiness", 1.0f);
        ringMat.color = new Color(0.1f, 0.4f, 1f);
        ringMat.SetColor("_EmissionColor", new Color(0.1f, 0.5f, 1f) * 3f);
        ringMat.EnableKeyword("_EMISSION");
        ring.GetComponent<Renderer>().sharedMaterial = ringMat;

        // Point light on platform centre
        var lightGo = new GameObject("Platform_GlowLight");
        lightGo.transform.SetParent(parent, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        var pl = lightGo.AddComponent<Light>();
        pl.type = LightType.Point;
        pl.color = new Color(0.3f, 0.5f, 1f);
        pl.intensity = 2.5f;
        pl.range = 3.0f;
        pl.shadows = LightShadows.None;
    }

    private static void AddRimLight(Transform parent, string name, Color color, float intensity, Vector3 pos)
    {
        var existing = parent.Find(name);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = 6.0f;
        l.shadows = LightShadows.None;
    }

    private static void BuildStarField(Transform parent)
    {
        const string NAME = "StarField";
        var existing = parent.Find(NAME);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var root = new GameObject(NAME);
        root.transform.SetParent(parent, false);

        var starMat = new Material(Shader.Find("Standard"));
        starMat.color = Color.white;
        starMat.SetColor("_EmissionColor", Color.white * 2.5f);
        starMat.EnableKeyword("_EMISSION");
        starMat.SetFloat("_Metallic", 0f);
        starMat.SetFloat("_Glossiness", 0f);

        Random.InitState(42);
        for (int i = 0; i < 60; i++)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            s.name = $"Star_{i}";
            s.transform.SetParent(root.transform, false);
            Object.DestroyImmediate(s.GetComponent<SphereCollider>());

            float radius = Random.Range(3.5f, 8f);
            float theta  = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float phi    = Random.Range(-60f, 30f) * Mathf.Deg2Rad;
            s.transform.localPosition = new Vector3(
                radius * Mathf.Cos(phi) * Mathf.Cos(theta),
                radius * Mathf.Sin(phi),
                radius * Mathf.Cos(phi) * Mathf.Sin(theta));
            float sz = Random.Range(0.02f, 0.08f);
            s.transform.localScale = Vector3.one * sz;
            s.GetComponent<Renderer>().sharedMaterial = starMat;
        }
    }
}
#endif
