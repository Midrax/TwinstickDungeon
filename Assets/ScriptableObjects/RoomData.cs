using UnityEngine;

namespace ScriptableObjects
{
    public enum RoomType { Standard, Boss, Treasure }

    [System.Serializable]
    public class RoomData
    {
        [Tooltip("The prefab for this room.")]
        public GameObject roomPrefab;
        [Tooltip("The type of this room (e.g., standard, boss).")]
        public RoomType roomType;
    }
}