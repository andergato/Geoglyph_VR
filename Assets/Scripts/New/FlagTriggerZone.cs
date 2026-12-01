using UnityEngine;

/// <summary>
/// Sets a QuestFlags flag while the player is inside this trigger volume.
/// Handy for tutorial conditions like "player is in the workshop".
/// Note: the player (or a child collider) needs a Rigidbody or CharacterController and the tag below,
/// and the tag must exist in Project Settings > Tags and Layers, or CompareTag will log an error.
/// </summary>
[RequireComponent(typeof(Collider))]
public class FlagTriggerZone : MonoBehaviour
{
    [SerializeField] string flagId;
    [SerializeField] string playerTag = "Player";
    [Tooltip("Clear the flag when the player leaves.")]
    [SerializeField] bool clearOnExit = true;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag)) QuestFlags.Set(flagId);
    }

    void OnTriggerExit(Collider other)
    {
        if (clearOnExit && other.CompareTag(playerTag)) QuestFlags.Clear(flagId);
    }
}
