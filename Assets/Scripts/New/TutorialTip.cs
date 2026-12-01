using UnityEngine;

/// <summary>
/// One tutorial box. Reuses DialogueCondition / FlagCondition / QuestFlags from the dialogue system,
/// so "player grabbed an object" is just a flag your gameplay code sets.
/// </summary>
[CreateAssetMenu(menuName = "Tutorial/Tip")]
public class TutorialTip : ScriptableObject
{
    [Tooltip("Unique id used to remember that this tip was completed. Defaults to the asset name.")]
    public string tipId;

    public string title;
    [TextArea(2, 6)] public string body;

    [Header("When to show")]
    [Tooltip("ALL must be met for the tip to appear. Empty = show as soon as nothing else is showing.")]
    public DialogueCondition[] showConditions;

    [Tooltip("Seconds the show-conditions must stay met before the tip appears.")]
    public float showDelay = 0f;

    [Tooltip("If several tips are ready at once, the highest priority goes first.")]
    public int priority = 0;

    [Header("When to hide")]
    [Tooltip("ANY of these being met hides the tip. Empty = only hides via timeout or the dismiss button.")]
    public DialogueCondition[] hideConditions;

    [Tooltip("Hide automatically after this many seconds. 0 = never.")]
    public float autoHideAfter = 0f;

    [Header("Repeating")]
    [Tooltip("If true, the tip never shows again once hidden.")]
    public bool showOnce = true;

    [Tooltip("Remember completion across play sessions (PlayerPrefs).")]
    public bool persistCompletion = false;

    [Header("Appearance")]
    [Tooltip("Optional custom layout (a prefab with TutorialPanel on its root). Empty = the default panel in TutorialUI.")]
    public TutorialPanel panelPrefab;

    [Tooltip("Large picture shown if the layout has an image area.")]
    public Sprite image;

    [Tooltip("Small icon shown if the layout has an icon slot.")]
    public Sprite icon;

    [Tooltip("Tints the layout's accent graphics (borders, header bars...).")]
    public Color accentColor = Color.white;

    public string Id => string.IsNullOrEmpty(tipId) ? name : tipId;

    public bool ShouldShow()
    {
        if (showConditions == null) return true;
        foreach (var c in showConditions)
            if (c != null && !c.IsMet()) return false;
        return true;
    }

    public bool ShouldHide()
    {
        if (hideConditions == null) return false;
        foreach (var c in hideConditions)
            if (c != null && c.IsMet()) return true;
        return false;
    }
}
