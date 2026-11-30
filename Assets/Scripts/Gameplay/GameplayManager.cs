using System.Collections.Generic;
using UnityEngine;

namespace ARAdventure
{
    public class GameplayManager : MonoBehaviour
    {
        public WorldData ActiveWorld { get; private set; }
        public CharacterData ActiveCharacter { get; private set; }

        public int Score { get; private set; }
        public int CollectedCount { get; private set; }
        public int TargetCount { get; private set; }
        public int CurrentLap { get; private set; } = 1;
        public int TotalLaps { get; private set; } = 3;
        public int CurrentCheckpoint { get; private set; }
        public int TotalCheckpoints { get; private set; } = 6;
        public float ElapsedTime { get; private set; }
        public int Health { get; private set; } = 3;
        public bool IsCompleted { get; private set; }

        private Transform _arenaRoot;
        private Transform _playerTransform;
        private CharacterController3D _charCtrl;
        private VehicleController _vehCtrl;

        private readonly List<GameObject> _collectibles = new List<GameObject>();
        private readonly List<GameObject> _hazards = new List<GameObject>();
        private readonly List<GameObject> _checkpoints = new List<GameObject>();

        private const float PickupRadius = 0.095f;
        private const float HazardRadius = 0.085f;
        private const float CheckpointRadius = 0.14f;

        public void Initialize(WorldData world, CharacterData character, Transform arenaRoot, Transform playerTransform)
        {
            ActiveWorld = world;
            ActiveCharacter = character;
            _arenaRoot = arenaRoot;
            _playerTransform = playerTransform;
            _charCtrl = playerTransform != null ? playerTransform.GetComponent<CharacterController3D>() : null;
            _vehCtrl = playerTransform != null ? playerTransform.GetComponent<VehicleController>() : null;

            Score = 0;
            CollectedCount = 0;
            CurrentLap = 1;
            CurrentCheckpoint = 0;
            ElapsedTime = 0f;
            Health = 3;
            IsCompleted = false;

            ClearDynamicObjects();

            if (world == null || arenaRoot == null) return;

            TargetCount = Mathf.Max(3, world.targetCollectibleCount);
            TotalLaps = Mathf.Max(1, world.totalLaps);

            SpawnEnvironmentParticles(world);

            if (world.worldType == WorldType.Racing)
            {
                SpawnRacingTrack(world.arenaRadius);
            }
            else
            {
                SpawnCollectibles(world);
                if (world.worldType == WorldType.Volcano || world.worldType == WorldType.Swamp || world.worldType == WorldType.Cemetery)
                {
                    SpawnHazards(world);
                }
            }
        }

        private void ClearDynamicObjects()
        {
            foreach (var g in _collectibles) if (g != null) Destroy(g);
            foreach (var g in _hazards) if (g != null) Destroy(g);
            foreach (var g in _checkpoints) if (g != null) Destroy(g);
            _collectibles.Clear();
            _hazards.Clear();
            _checkpoints.Clear();
        }

        private void SpawnCollectibles(WorldData world)
        {
            float r = world.arenaRadius * 0.72f;
            Color col = world.accentColor;
            for (int i = 0; i < TargetCount; i++)
            {
                float angle = (i / (float)TargetCount) * Mathf.PI * 2f + 0.35f;
                float dist = r * (0.55f + 0.4f * ((i % 2) == 0 ? 1f : 0.65f));
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0.055f, Mathf.Sin(angle) * dist);

                var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                orb.name = $"Relic_{i + 1}";
                orb.transform.SetParent(_arenaRoot, false);
                orb.transform.localPosition = pos;
                orb.transform.localScale = Vector3.one * 0.045f;

                var colComp = orb.GetComponent<Collider>();
                if (colComp != null) colComp.isTrigger = true;

                var rend = orb.GetComponent<Renderer>();
                if (rend != null)
                {
                    var mat = new Material(Shader.Find("Standard"));
                    mat.color = col;
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", col * 1.8f);
                    rend.material = mat;
                }

                _collectibles.Add(orb);
            }
        }

        private void SpawnHazards(WorldData world)
        {
            int count = world.worldType == WorldType.Volcano ? 4 : 3;
            float r = world.arenaRadius * 0.58f;
            Color hazCol = world.worldType == WorldType.Volcano
                ? new Color(1f, 0.28f, 0.05f)
                : (world.worldType == WorldType.Swamp ? new Color(0.45f, 0.9f, 0.15f) : new Color(0.65f, 0.25f, 0.9f));

            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f + 0.9f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * r, 0.015f, Mathf.Sin(angle) * r);

                var haz = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                haz.name = $"Hazard_{i + 1}";
                haz.transform.SetParent(_arenaRoot, false);
                haz.transform.localPosition = pos;
                haz.transform.localScale = new Vector3(0.09f, 0.008f, 0.09f);

                var colComp = haz.GetComponent<Collider>();
                if (colComp != null) colComp.isTrigger = true;

                var rend = haz.GetComponent<Renderer>();
                if (rend != null)
                {
                    var mat = new Material(Shader.Find("Standard"));
                    mat.color = hazCol;
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", hazCol * 1.4f);
                    rend.material = mat;
                }
                _hazards.Add(haz);
            }
        }

        private void SpawnRacingTrack(float arenaRadius)
        {
            TotalCheckpoints = 6;
            float rX = arenaRadius * 0.78f;
            float rZ = arenaRadius * 0.62f;

            for (int i = 0; i < TotalCheckpoints; i++)
            {
                float angle = (i / (float)TotalCheckpoints) * Mathf.PI * 2f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * rX, 0.045f, Mathf.Sin(angle) * rZ);

                var gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                gate.name = i == 0 ? "FinishGate" : $"Checkpoint_{i}";
                gate.transform.SetParent(_arenaRoot, false);
                gate.transform.localPosition = pos;
                gate.transform.localScale = new Vector3(0.11f, 0.07f, 0.02f);
                gate.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);

                var colComp = gate.GetComponent<Collider>();
                if (colComp != null) colComp.isTrigger = true;

                _checkpoints.Add(gate);
            }

            if (_playerTransform != null && _checkpoints.Count > 0)
            {
                _playerTransform.localPosition = new Vector3(rX, _playerTransform.localPosition.y, -0.06f);
            }
            UpdateCheckpointVisuals();
        }

        private void UpdateCheckpointVisuals()
        {
            for (int i = 0; i < _checkpoints.Count; i++)
            {
                if (_checkpoints[i] == null) continue;
                var rend = _checkpoints[i].GetComponent<Renderer>();
                if (rend == null) continue;

                bool isNext = i == CurrentCheckpoint;
                Color c = isNext ? new Color(0.15f, 1f, 0.45f, 0.85f) : new Color(0.25f, 0.45f, 0.75f, 0.35f);
                var mat = rend.material;
                mat.color = c;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", isNext ? c * 1.8f : c * 0.3f);
            }
        }

        private void SpawnEnvironmentParticles(WorldData world)
        {
            var psGo = new GameObject("WorldAtmosphereVFX");
            psGo.transform.SetParent(_arenaRoot, false);
            psGo.transform.localPosition = new Vector3(0f, 0.05f, 0f);

            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 2.6f;
            main.startSize = 0.016f;
            main.maxParticles = 45;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = ps.emission;
            emission.rateOverTime = 14f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = world.arenaRadius * 0.8f;

            switch (world.worldType)
            {
                case WorldType.Underwater:
                    main.startColor = new Color(0.55f, 0.92f, 1f, 0.75f);
                    main.startSpeed = 0.12f;
                    main.gravityModifier = -0.08f;
                    break;
                case WorldType.Volcano:
                    main.startColor = new Color(1f, 0.42f, 0.08f, 0.85f);
                    main.startSpeed = 0.18f;
                    main.gravityModifier = -0.1f;
                    break;
                case WorldType.Swamp:
                    main.startColor = new Color(0.62f, 1f, 0.35f, 0.7f);
                    main.startSpeed = 0.04f;
                    break;
                case WorldType.Cemetery:
                    main.startColor = new Color(0.68f, 0.58f, 0.95f, 0.55f);
                    main.startSpeed = 0.03f;
                    break;
                default:
                    main.startColor = new Color(0.95f, 0.95f, 0.65f, 0.65f);
                    main.startSpeed = 0.05f;
                    break;
            }
        }

        private void Update()
        {
            if (IsCompleted || GameManager.Instance.IsPaused || _playerTransform == null || ActiveWorld == null)
                return;

            ElapsedTime += Time.deltaTime;
            Vector3 pPos = _playerTransform.localPosition;

            // Animate & check collectibles
            for (int i = _collectibles.Count - 1; i >= 0; i--)
            {
                var orb = _collectibles[i];
                if (orb == null) continue;
                orb.transform.Rotate(Vector3.up, 90f * Time.deltaTime, Space.Self);
                float bob = 0.055f + Mathf.Sin(Time.time * 3f + i) * 0.012f;
                Vector3 op = orb.transform.localPosition;
                orb.transform.localPosition = new Vector3(op.x, bob, op.z);

                if (Vector2.Distance(new Vector2(pPos.x, pPos.z), new Vector2(op.x, op.z)) < PickupRadius)
                {
                    Destroy(orb);
                    _collectibles.RemoveAt(i);
                    CollectedCount++;
                    Score += 100;
                    if (AudioManager.HasInstance) AudioManager.Instance.PlayPickup();

                    if (CollectedCount >= TargetCount)
                    {
                        CompleteMission();
                    }
                }
            }

            // Check hazards
            foreach (var haz in _hazards)
            {
                if (haz == null) continue;
                Vector3 hp = haz.transform.localPosition;
                bool lowEnough = _charCtrl == null || _charCtrl.IsGrounded || pPos.y < 0.09f;
                if (lowEnough && Vector2.Distance(new Vector2(pPos.x, pPos.z), new Vector2(hp.x, hp.z)) < HazardRadius)
                {
                    if (_charCtrl == null || _charCtrl.CanTakeHazardHit())
                    {
                        Health = Mathf.Max(0, Health - 1);
                        Score = Mathf.Max(0, Score - 25);
                        if (AudioManager.HasInstance) AudioManager.Instance.PlayHazard();
                        if (Health <= 0)
                        {
                            Health = 3;
                            _playerTransform.localPosition = new Vector3(0f, _playerTransform.localPosition.y, 0f);
                        }
                    }
                }
            }

            // Check racing checkpoints
            if (ActiveWorld.worldType == WorldType.Racing && _checkpoints.Count > 0 && CurrentCheckpoint < _checkpoints.Count)
            {
                var cp = _checkpoints[CurrentCheckpoint];
                if (cp != null)
                {
                    Vector3 cpPos = cp.transform.localPosition;
                    if (Vector2.Distance(new Vector2(pPos.x, pPos.z), new Vector2(cpPos.x, cpPos.z)) < CheckpointRadius)
                    {
                        CurrentCheckpoint++;
                        Score += 50;
                        if (AudioManager.HasInstance) AudioManager.Instance.PlayCheckpoint();

                        if (CurrentCheckpoint >= TotalCheckpoints)
                        {
                            CurrentCheckpoint = 0;
                            if (CurrentLap >= TotalLaps)
                            {
                                Score += 500;
                                CompleteMission();
                            }
                            else
                            {
                                CurrentLap++;
                            }
                        }
                        UpdateCheckpointVisuals();
                    }
                }
            }
        }

        private void CompleteMission()
        {
            IsCompleted = true;
            if (AudioManager.HasInstance) AudioManager.Instance.PlayVictory();
        }
    }

}
