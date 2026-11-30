using System.Collections.Generic;
using UnityEngine;
using Vuforia;

namespace ARAdventure
{
    public class ARGameManager : MonoBehaviour
    {
        [Header("Scene References")]
        public Camera arCamera;
        public Camera desktopCamera;
        public Light mainDirectionalLight;
        public Transform desktopStageRoot;
        public DesktopSimulationManager desktopSimManager;
        public GameplayManager gameplayManager;
        public UIManager uiManager;
        public List<VuforiaTargetController> vuforiaTargets = new List<VuforiaTargetController>();

        public bool IsTargetTracked { get; private set; }
        public bool IsAnchored { get; private set; }
        public string ActiveTargetLabel { get; private set; }
        public WorldData ActiveWorld { get; private set; }
        public CharacterData ActiveCharacter { get; private set; }
        public CharacterController3D PlayerController { get; private set; }
        public VehicleController VehicleController { get; private set; }

        private GameObject _arenaRoot;
        private GameObject _worldInstance;
        private GameObject _playerRoot;
        private VuforiaTargetController _currentTarget;

        private void Start()
        {
            var gm = GameManager.Instance;
            ActiveWorld = gm.SelectedWorld ?? (gm.database != null && gm.database.worlds.Count > 0 ? gm.database.worlds[0] : null);
            ActiveCharacter = gm.SelectedCharacter ?? (gm.database != null && gm.database.characters.Count > 0 ? gm.database.characters[0] : null);

            if (ActiveWorld != null && AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayWorldMusic(ActiveWorld.worldType);
            }
            else if (ActiveWorld != null)
            {
                AudioManager.Instance.PlayWorldMusic(ActiveWorld.worldType);
            }

            ApplyAtmosphere(ActiveWorld);
            BuildArenaAndPlayer();

            if (gm.CurrentPlayMode == GamePlayMode.ARMode)
            {
                SetupARMode();
            }
            else
            {
                SetupDesktopMode();
            }

            if (uiManager != null)
            {
                uiManager.Initialize(this, gameplayManager);
            }
        }

        private void ApplyAtmosphere(WorldData world)
        {
            if (world == null) return;
            RenderSettings.ambientLight = world.ambientLightColor;
            RenderSettings.fog = world.fogDensity > 0.001f;
            RenderSettings.fogColor = world.fogColor;
            RenderSettings.fogDensity = world.fogDensity;

            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = world.directionalLightColor;
                mainDirectionalLight.intensity = world.lightIntensity;
            }
            if (desktopCamera != null)
            {
                desktopCamera.backgroundColor = world.skyColor;
                desktopCamera.clearFlags = CameraClearFlags.SolidColor;
            }
        }

        private void BuildArenaAndPlayer()
        {
            if (_arenaRoot != null) Destroy(_arenaRoot);
            _arenaRoot = new GameObject("ARAdventure_ArenaRoot");

            // 1. Spawn Environment
            if (ActiveWorld != null && ActiveWorld.environmentPrefab != null)
            {
                _worldInstance = Instantiate(ActiveWorld.environmentPrefab, _arenaRoot.transform, false);
                _worldInstance.name = $"World_{ActiveWorld.worldId}";
                StripEmbeddedCamerasAndLights(_worldInstance);
                FitEnvironmentToArena(_worldInstance, ActiveWorld);
            }
            else
            {
                // Fallback ground disc only if prefab is missing
                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.transform.SetParent(_arenaRoot.transform, false);
                disc.transform.localScale = new Vector3(1.1f, 0.01f, 1.1f);
                disc.transform.localPosition = new Vector3(0f, -0.01f, 0f);
            }

            // 2. Spawn Selected Character
            _playerRoot = new GameObject($"Player_{ActiveCharacter?.characterId ?? "Hero"}");
            _playerRoot.transform.SetParent(_arenaRoot.transform, false);

            GameObject visualModel = null;
            if (ActiveCharacter != null && ActiveCharacter.modelPrefab != null)
            {
                visualModel = Instantiate(ActiveCharacter.modelPrefab, _playerRoot.transform, false);
                visualModel.name = "VisualModel";
                StripEmbeddedCamerasAndLights(visualModel);
                FilterShadowPlanes(visualModel);

                // ── FIX ORIENTATION ──────────────────────────────────────────
                // glTFast already converts mesh vertices to Unity Y-up. The node
                // transforms from the FBX→glTF pipeline are redundant. Clear them.
                visualModel.transform.localRotation = Quaternion.identity;
                if (visualModel.transform.childCount > 0)
                {
                    visualModel.transform.GetChild(0).localRotation = Quaternion.identity;
                }

                // Normalize character size cleanly for the arena
                Bounds b = CalculateBounds(visualModel);
                float extent = Mathf.Max(b.size.x, b.size.y, b.size.z, 0.01f);
                float targetSize = ActiveCharacter.movementStyle == ARCharacter.MovementStyle.Vehicle ||
                                   ActiveCharacter.movementStyle == ARCharacter.MovementStyle.HoverVehicle
                    ? 0.14f
                    : 0.13f;
                visualModel.transform.localScale = Vector3.one * (targetSize / extent);
                b = CalculateBounds(visualModel);
                visualModel.transform.localPosition = new Vector3(0f, _playerRoot.transform.position.y - b.min.y, 0f);
            }

            bool isRacingWorldOrVehicle = ActiveCharacter != null &&
                                          (ActiveCharacter.movementStyle == ARCharacter.MovementStyle.Vehicle ||
                                           ActiveCharacter.movementStyle == ARCharacter.MovementStyle.HoverVehicle);

            float radius = ActiveWorld != null ? ActiveWorld.arenaRadius : 0.48f;
            if (isRacingWorldOrVehicle)
            {
                VehicleController = _playerRoot.AddComponent<VehicleController>();
                VehicleController.Initialize(ActiveCharacter, radius, visualModel);
            }
            else
            {
                PlayerController = _playerRoot.AddComponent<CharacterController3D>();
                PlayerController.Initialize(ActiveCharacter, _arenaRoot.transform, radius, visualModel);
            }

            // 3. Initialize GameplayManager
            if (gameplayManager != null)
            {
                gameplayManager.Initialize(ActiveWorld, ActiveCharacter, _arenaRoot.transform, _playerRoot.transform);
            }
        }

        private void FitEnvironmentToArena(GameObject env, WorldData world)
        {
            Bounds b = CalculateBounds(env);
            float maxXZ = Mathf.Max(b.size.x, b.size.z, 0.01f);
            float desiredDiameter = world.arenaRadius * 2.25f;
            float normScale = desiredDiameter / maxXZ;
            env.transform.localScale = Vector3.Scale(Vector3.one * normScale, world.environmentScale);

            b = CalculateBounds(env);
            Vector3 centerOffset = new Vector3(-b.center.x, -b.max.y + 0.005f, -b.center.z);
            env.transform.localPosition = centerOffset + world.environmentOffset;
        }

        private static void StripEmbeddedCamerasAndLights(GameObject root)
        {
            foreach (var cam in root.GetComponentsInChildren<Camera>(true)) Destroy(cam);
            foreach (var lgt in root.GetComponentsInChildren<Light>(true)) Destroy(lgt);
            foreach (var al in root.GetComponentsInChildren<AudioListener>(true)) Destroy(al);
        }

        private static void FilterShadowPlanes(GameObject root)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("plane_unnamed") || n.Contains("ground_sg") || n == "plane_0" || n.Contains("shadow_plane"))
                {
                    r.enabled = false;
                    r.gameObject.SetActive(false);
                }
            }
        }

        private static Bounds CalculateBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(false);
            Bounds b = new Bounds(root.transform.position, Vector3.one * 0.1f);
            bool init = false;
            foreach (var r in renderers)
            {
                if (!r.enabled) continue;
                if (!init) { b = r.bounds; init = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private void SetupARMode()
        {
            if (desktopCamera != null) desktopCamera.enabled = false;
            if (arCamera != null)
            {
                arCamera.gameObject.SetActive(true);
                arCamera.enabled = true;
                var vb = arCamera.GetComponent<VuforiaBehaviour>();
                if (vb != null) vb.enabled = true;
            }

            foreach (var t in vuforiaTargets)
            {
                if (t != null)
                {
                    t.arGameManager = this;
                    t.gameObject.SetActive(true);
                }
            }

            // Hide arena until Vuforia tracks the target
            if (_arenaRoot != null) _arenaRoot.SetActive(false);
            ActiveTargetLabel = ActiveCharacter != null ? ActiveCharacter.printedTargetLabel : "Image Target";
        }

        private void SetupDesktopMode()
        {
            if (arCamera != null)
            {
                var vb = arCamera.GetComponent<VuforiaBehaviour>();
                if (vb != null) vb.enabled = false;
                arCamera.enabled = false;
            }
            foreach (var t in vuforiaTargets)
            {
                if (t != null) t.gameObject.SetActive(false);
            }

            if (desktopCamera != null)
            {
                desktopCamera.gameObject.SetActive(true);
                desktopCamera.enabled = true;
            }

            if (_arenaRoot != null)
            {
                _arenaRoot.transform.SetParent(desktopStageRoot, false);
                _arenaRoot.transform.localPosition = Vector3.zero;
                _arenaRoot.transform.localRotation = Quaternion.identity;
                _arenaRoot.SetActive(true);
            }

            if (desktopSimManager != null)
            {
                desktopSimManager.desktopCamera = desktopCamera;
                desktopSimManager.SetTarget(_playerRoot != null ? _playerRoot.transform : _arenaRoot.transform);
            }

            IsTargetTracked = true;
        }

        public void OnTargetFound(VuforiaTargetController target)
        {
            if (GameManager.Instance.CurrentPlayMode != GamePlayMode.ARMode) return;
            if (IsAnchored) return;

            bool allowAny = GameManager.Instance.AllowAnyVuforiaTarget;
            string required = ActiveCharacter != null ? ActiveCharacter.vuforiaTargetName : "";
            if (!allowAny && !string.IsNullOrEmpty(required) && target.trackableName != required)
            {
                return;
            }

            _currentTarget = target;
            IsTargetTracked = true;
            if (_arenaRoot != null)
            {
                _arenaRoot.transform.SetParent(target.transform, false);
                _arenaRoot.transform.localPosition = Vector3.zero;
                _arenaRoot.transform.localRotation = Quaternion.identity;
                _arenaRoot.SetActive(true);
            }
        }

        public void OnTargetLost(VuforiaTargetController target)
        {
            if (GameManager.Instance.CurrentPlayMode != GamePlayMode.ARMode) return;
            if (IsAnchored) return;
            if (_currentTarget != target) return;

            IsTargetTracked = false;
            _currentTarget = null;
            if (_arenaRoot != null) _arenaRoot.SetActive(false);
        }

        public void ToggleAnchor()
        {
            if (GameManager.Instance.CurrentPlayMode != GamePlayMode.ARMode) return;
            if (!IsAnchored && IsTargetTracked && _arenaRoot != null)
            {
                IsAnchored = true;
                _arenaRoot.transform.SetParent(null, true);
            }
            else if (IsAnchored)
            {
                IsAnchored = false;
                if (_currentTarget != null && _arenaRoot != null)
                {
                    _arenaRoot.transform.SetParent(_currentTarget.transform, false);
                    _arenaRoot.transform.localPosition = Vector3.zero;
                    _arenaRoot.transform.localRotation = Quaternion.identity;
                }
                else if (_arenaRoot != null)
                {
                    IsTargetTracked = false;
                    _arenaRoot.SetActive(false);
                }
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F))
            {
                ToggleAnchor();
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                GameManager.Instance.SetPaused(!GameManager.Instance.IsPaused);
            }
        }
    }
}
