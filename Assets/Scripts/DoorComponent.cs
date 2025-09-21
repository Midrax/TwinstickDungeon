using UnityEngine;

public enum ExitDirection { North, East, South, West }

[RequireComponent(typeof(Collider))]
public class DoorComponent : MonoBehaviour
{
    [Tooltip("The exit direction of this door.")]
    public ExitDirection exitDirection;
    [HideInInspector]
    [Tooltip("The door this one teleports to. Set automatically by the DungeonGenerator.")]
    public DoorComponent targetDoor;
    
    public void TeleportPlayer(GameObject player)
    {
        if (targetDoor != null)
        {
            player.transform.position = targetDoor.transform.position + targetDoor.transform.forward * 1.5f;
            Debug.Log("Teleporting player to new room.");
        }
        else
        {
            Debug.LogWarning("No target door found for teleportation.");
        }
    }
    
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            TeleportPlayer(other.gameObject);
        }
    }
}
