using System.Collections.Generic;
using UnityEngine;

namespace ARAdventure
{
    [CreateAssetMenu(fileName = "GameDatabase", menuName = "AR Adventure/Game Database")]
    public class GameDatabase : ScriptableObject
    {
        public List<WorldData> worlds = new List<WorldData>();
        public List<CharacterData> characters = new List<CharacterData>();

        public WorldData GetWorld(string worldId)
        {
            foreach (var w in worlds)
            {
                if (w != null && w.worldId == worldId) return w;
            }
            return worlds.Count > 0 ? worlds[0] : null;
        }

        public WorldData GetWorldByType(WorldType type)
        {
            foreach (var w in worlds)
            {
                if (w != null && w.worldType == type) return w;
            }
            return worlds.Count > 0 ? worlds[0] : null;
        }

        public CharacterData GetCharacter(string characterId)
        {
            foreach (var c in characters)
            {
                if (c != null && c.characterId == characterId) return c;
            }
            return characters.Count > 0 ? characters[0] : null;
        }
    }
}
