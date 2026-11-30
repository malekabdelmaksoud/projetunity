using UnityEngine;

namespace ARAdventure
{
    public enum CharacterCategory
    {
        Animal,
        Vehicle,
        Mythical,
        Monster
    }

    [CreateAssetMenu(fileName = "CharacterData", menuName = "AR Adventure/Character Data")]
    public class CharacterData : ScriptableObject
    {
        [Header("Identity")]
        public string characterId;
        public string displayName;
        [TextArea(2, 3)]
        public string description;
        public CharacterCategory category = CharacterCategory.Animal;
        public WorldType defaultWorld = WorldType.Forest;

        [Header("Assets")]
        public GameObject modelPrefab;
        public RuntimeAnimatorController animatorController;
        public AudioClip characterAudio;
        public Sprite targetPreviewSprite;

        [Header("Vuforia Mapping")]
        public string vuforiaTargetName;
        public string printedTargetLabel;

        [Header("Transform & Orientation")]
        public float modelScale = 0.12f;
        public float modelYawOffset = 0f;
        public float childXRotation = 0f;
        public float spawnHeightOffset = 0.03f;

        [Header("Movement & Physics")]
        public ARCharacter.MovementStyle movementStyle = ARCharacter.MovementStyle.Walker;
        public float walkSpeed = 0.35f;
        public float runSpeed = 0.72f;
        public float acceleration = 3.0f;
        public float jumpHeight = 0.18f;
        public float gravity = -2.2f;
        public float rotationSpeed = 10f;
    }
}
