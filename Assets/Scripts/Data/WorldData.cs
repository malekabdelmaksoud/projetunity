using UnityEngine;

namespace ARAdventure
{
    public enum WorldType
    {
        Underwater,
        Swamp,
        Volcano,
        Racing,
        Cemetery,
        Forest
    }

    public enum ObjectiveType
    {
        Collect,
        Survive,
        Race,
        Discover
    }

    [CreateAssetMenu(fileName = "WorldData", menuName = "AR Adventure/World Data")]
    public class WorldData : ScriptableObject
    {
        [Header("Identity")]
        public string worldId;
        public string worldName;
        [TextArea(2, 4)]
        public string description;
        public WorldType worldType;
        public Color accentColor = new Color(0.2f, 0.7f, 1f);

        [Header("Assets")]
        public GameObject environmentPrefab;
        public Sprite previewSprite;
        public Vector3 environmentScale = Vector3.one;
        public Vector3 environmentOffset = new Vector3(0f, -0.06f, 0f);

        [Header("Atmosphere & Lighting")]
        public Color skyColor = new Color(0.12f, 0.18f, 0.28f);
        public Color fogColor = new Color(0.12f, 0.18f, 0.28f);
        public float fogDensity = 0.02f;
        public Color ambientLightColor = new Color(0.55f, 0.6f, 0.68f);
        public Color directionalLightColor = Color.white;
        public float lightIntensity = 1.15f;

        [Header("Gameplay & Objectives")]
        public ObjectiveType objectiveType = ObjectiveType.Collect;
        public string objectiveTitle = "Explore & Collect";
        [TextArea(1, 3)]
        public string objectiveDescription = "Collect glowing relics scattered across the world.";
        public int targetCollectibleCount = 5;
        public int totalLaps = 3;
        public float arenaRadius = 0.48f;
    }
}
