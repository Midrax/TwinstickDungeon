using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using ScriptableObjects;

public class DungeonGenerator : MonoBehaviour
{
    [Header("Generation Settings")]
    [Tooltip("The database containing all available room prefabs.")]
    public RoomDatabase roomDatabase;
    [Tooltip("The total number of rooms to generate.")]
    public int totalRooms = 15;
    [Tooltip("The minimum distance from the start to place the boss room.")]
    public int bossRoomDistance = 10;
    [Tooltip("The approximate size of each room, used for placement calculations.")]
    public float roomSize = 25.0f;
    [Tooltip("An alphanumeric seed to generate a consistent dungeon.")]
    public string seedString;

    private Dictionary<Vector2, GameObject> dungeonMap = new Dictionary<Vector2, GameObject>();
    private List<GameObject> generatedRooms = new List<GameObject>();
    private Stack<Vector2> generationStack = new Stack<Vector2>();

    private System.Random randomGenerator;
    private GameObject playerInstance;
    
    private void Start()
    {
        GenerateDungeon();
    }
    
    private void GenerateDungeon()
    {
        if (roomDatabase == null || roomDatabase.rooms.Count == 0)
        {
            Debug.LogError("Room Database is not assigned or is empty!");
            return;
        }

        // Use the hash code of the seed string for consistent generation.
        int seed = seedString.GetHashCode();
        randomGenerator = new System.Random(seed);

        Vector2 startPosition = Vector2.zero;
        
        // Place the starting room.
        RoomData startRoomData = GetRandomRoom(RoomType.Standard);
        GameObject startRoom = Instantiate(startRoomData.roomPrefab, Vector3.zero, Quaternion.identity, transform);
        dungeonMap[startPosition] = startRoom;
        generationStack.Push(startPosition);
        
        generatedRooms.Add(startRoom);
        
        int roomsGenerated = 1;
        bool bossRoomPlaced = false;

        while (generationStack.Count > 0 && roomsGenerated < totalRooms)
        {
            Vector2 currentPos = generationStack.Peek();
            
            List<Vector2> neighbors = GetValidNeighbors(currentPos);
            
            if (neighbors.Count > 0)
            {
                Vector2 nextPos = neighbors[randomGenerator.Next(0, neighbors.Count)];
                
                RoomType roomType = RoomType.Standard;
                if (roomsGenerated >= bossRoomDistance && !bossRoomPlaced)
                {
                    roomType = RoomType.Boss;
                    bossRoomPlaced = true;
                }

                RoomData newRoomData = GetRandomRoom(roomType);
                GameObject newRoom = Instantiate(newRoomData.roomPrefab, new Vector3(nextPos.x * roomSize, 0, nextPos.y * roomSize), Quaternion.identity, transform);
                dungeonMap[nextPos] = newRoom;
                generationStack.Push(nextPos);
                
                ConnectRooms(dungeonMap[currentPos], newRoom, currentPos, nextPos);
                generatedRooms.Add(newRoom);
                roomsGenerated++;
            }
            else
            {
                generationStack.Pop();
            }
        }

        DisableUnusedDoors();
        Debug.Log("Dungeon generation complete with " + roomsGenerated + " rooms.");
    }
    
    private List<Vector2> GetValidNeighbors(Vector2 currentPos)
    {
        List<Vector2> neighbors = new List<Vector2>();
        
        Vector2 north = currentPos + Vector2.up;
        Vector2 east = currentPos + Vector2.right;
        Vector2 south = currentPos + Vector2.down;
        Vector2 west = currentPos + Vector2.left;
        
        if (!dungeonMap.ContainsKey(north)) neighbors.Add(north);
        if (!dungeonMap.ContainsKey(east)) neighbors.Add(east);
        if (!dungeonMap.ContainsKey(south)) neighbors.Add(south);
        if (!dungeonMap.ContainsKey(west)) neighbors.Add(west);
        
        return neighbors;
    }
    
    private void ConnectRooms(GameObject roomA, GameObject roomB, Vector2 posA, Vector2 posB)
    {
        ExitDirection dirA = ExitDirection.North;
        ExitDirection dirB = ExitDirection.South;

        if (posB.y > posA.y)
        {
            dirA = ExitDirection.North;
            dirB = ExitDirection.South;
        }
        else if (posB.x > posA.x)
        {
            dirA = ExitDirection.East;
            dirB = ExitDirection.West;
        }
        else if (posB.y < posA.y)
        {
            dirA = ExitDirection.South;
            dirB = ExitDirection.North;
        }
        else if (posB.x < posA.x)
        {
            dirA = ExitDirection.West;
            dirB = ExitDirection.East;
        }

        DoorComponent doorA = FindDoorByDirection(roomA, dirA);
        DoorComponent doorB = FindDoorByDirection(roomB, dirB);
        
        if (doorA != null && doorB != null)
        {
            doorA.targetDoor = doorB;
            doorB.targetDoor = doorA;
        }
    }
    
    private DoorComponent FindDoorByDirection(GameObject room, ExitDirection direction)
    {
        return room.GetComponentsInChildren<DoorComponent>().FirstOrDefault(d => d.exitDirection == direction);
    }
    
    private RoomData GetRandomRoom(RoomType type)
    {
        var roomsOfType = roomDatabase.rooms.Where(r => r.roomType == type).ToList();
        if (roomsOfType.Count == 0)
        {
            Debug.LogError("No rooms of type " + type + " found in the database!");
            return null;
        }
        return roomsOfType[randomGenerator.Next(0, roomsOfType.Count)];
    }
    
    private void DisableUnusedDoors()
    {
        foreach (var room in generatedRooms)
        {
            var doors = room.GetComponentsInChildren<DoorComponent>();
            foreach (var door in doors)
            {
                if (door.targetDoor == null)
                {
                    door.gameObject.SetActive(false);
                }
            }
        }
    }
}
