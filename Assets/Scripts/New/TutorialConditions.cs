using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System; 

/// <summary>
/// Turns things the player does into QuestFlags, which tutorial tips use as show/hide conditions.
/// Covers: moving, talking to NPCs, entering trigger volumes, and picking up specific items.
/// Put one of these in the scene and fill in the lists in the Inspector.
/// </summary>
public class TutorialConditions : MonoBehaviour
{
    // ---------------------------------------------------------------- Player

    [Header("Player")]
    [Tooltip("The rig/avatar root that moves when the player walks or teleports (not the head camera).")]
    [SerializeField] Transform character;

    [Header("Player moved")]
    [SerializeField] string movedFlag = "player_moved";
    [SerializeField] float moveThreshold = 0.5f;

    [Tooltip("Optional tag for detecting the player in trigger volumes. Leave empty to detect by hierarchy " +
             "(any collider under 'character'). If set, the tag must exist in Project Settings.")]
    [SerializeField] string playerTag = "";

    // ------------------------------------------------------------------- NPCs

    [Serializable]
    public class NpcCondition
    {
        public NPCDialogue npc;
        [Tooltip("Set when the player starts talking to this NPC.")]
        public string flagOnInteract;
        [Tooltip("Set when the player reaches the end of a conversation with this NPC.")]
        public string flagOnFinish;
    }

    [Header("NPC interaction")]
    [Tooltip("Set when the player starts talking to ANY NPC.")]
    [SerializeField] string anyNpcInteractFlag = "";
    [SerializeField] NpcCondition[] npcs;

    // --------------------------------------------------------------- Triggers

    [Serializable]
    public class TriggerCondition
    {
        [Tooltip("A collider set to Is Trigger. A relay is added to it automatically.")]
        public Collider trigger;
        public string flagOnEnter;
        [Tooltip("Clear the flag again when the player leaves.")]
        public bool clearOnExit;
    }

    [Header("Trigger volumes")]
    [SerializeField] TriggerCondition[] triggers;

    // ------------------------------------------------------------------ Items

    [Serializable]
    public class ItemCondition
    {
        public Transform item;
        public string flag;
        [Tooltip("Counts as picked up once the item has moved this far (meters) from where it started.")]
        public float moveThreshold = 0.15f;

        [NonSerialized] public Vector3 startPos;
        [NonSerialized] public bool done;
    }

    [Header("Item pickup")]
    [SerializeField] ItemCondition[] items;

    // ------------------------------------------------------------------ State

    Vector3 startPos;
    bool moved;
    DialogueManager dialogueManager;

    void Start()
    {
        if (character) startPos = character.position;

        SetUpNpcs();
        SetUpTriggers();

        if (items != null)
            foreach (var i in items)
                if (i.item) i.startPos = i.item.position;
    }

    void OnDestroy()
    {
        if (dialogueManager) dialogueManager.Started -= OnDialogueStarted;
    }

    void Update()
    {
        CheckMoved();
        CheckItems();
    }

    // ------------------------------------------------------------------ Moved

    void CheckMoved()
    {
        if (moved || !character) return;

        if (Vector3.Distance(character.position, startPos) > moveThreshold)
        {
            moved = true;
            QuestFlags.Set(movedFlag);
        }
    }

    // ------------------------------------------------------------------- NPCs

    void SetUpNpcs()
    {
        dialogueManager = DialogueManager.Instance;
        if (dialogueManager) dialogueManager.Started += OnDialogueStarted;

        if (npcs == null) return;
        foreach (var c in npcs)
        {
            if (!c.npc || string.IsNullOrEmpty(c.flagOnFinish)) continue;
            string flag = c.flagOnFinish;
            c.npc.onDialogueFinished.AddListener(_ => QuestFlags.Set(flag));
        }
    }

    void OnDialogueStarted(NPCDialogue npc)
    {
        if (!string.IsNullOrEmpty(anyNpcInteractFlag)) QuestFlags.Set(anyNpcInteractFlag);

        if (npcs == null) return;
        foreach (var c in npcs)
            if (c.npc == npc && !string.IsNullOrEmpty(c.flagOnInteract))
                QuestFlags.Set(c.flagOnInteract);
    }

    // --------------------------------------------------------------- Triggers

    void SetUpTriggers()
    {
        if (triggers == null) return;

        foreach (var c in triggers)
        {
            if (!c.trigger) continue;

            if (!c.trigger.isTrigger)
                Debug.LogWarning($"TutorialConditions: '{c.trigger.name}' is not set to Is Trigger.", c.trigger);

            var relay = c.trigger.GetComponent<TutorialTriggerRelay>();
            if (!relay) relay = c.trigger.gameObject.AddComponent<TutorialTriggerRelay>();

            var cond = c;
            relay.Entered += other =>
            {
                if (IsPlayer(other)) QuestFlags.Set(cond.flagOnEnter);
            };
            relay.Exited += other =>
            {
                if (cond.clearOnExit && IsPlayer(other)) QuestFlags.Clear(cond.flagOnEnter);
            };
        }
    }

    bool IsPlayer(Collider other)
    {
        if (!string.IsNullOrEmpty(playerTag)) return other.CompareTag(playerTag);
        return character && other.transform.IsChildOf(character);
    }

    // ------------------------------------------------------------------ Items

    void CheckItems()
    {
        if (items == null) return;

        foreach (var i in items)
        {
            if (i.done || !i.item) continue;

            if (Vector3.Distance(i.item.position, i.startPos) > i.moveThreshold)
                ReportItemPickedUp(i);
        }
    }

    void ReportItemPickedUp(ItemCondition i)
    {
        i.done = true;
        QuestFlags.Set(i.flag);
    }

    /// <summary>
    /// Hook for your grab system. Call this from the item's real "grabbed" event (or a UnityEvent) with
    /// the flag name, and the polling check above becomes just a fallback.
    /// </summary>
    public void NotifyItemPickedUp(string flag)
    {
        QuestFlags.Set(flag);
    }
}

/// <summary>Forwards trigger events from a collider to TutorialConditions. Added automatically at runtime.</summary>
public class TutorialTriggerRelay : MonoBehaviour
{
    public event Action<Collider> Entered;
    public event Action<Collider> Exited;

    void OnTriggerEnter(Collider other) => Entered?.Invoke(other);
    void OnTriggerExit(Collider other) => Exited?.Invoke(other);
}