using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Scene-level tutorial controller. Polls the tips' conditions, shows one tip at a time,
/// and hides it when a hide-condition is met, it times out, or the player dismisses it.
/// Knows nothing about UI; TutorialUI listens to its events.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    [SerializeField] List<TutorialTip> tips = new List<TutorialTip>();
    [Tooltip("How often conditions are checked, in seconds.")]
    [SerializeField] float checkInterval = 0.25f;

    public event Action<TutorialTip> TipShown;
    public event Action<TutorialTip> TipHidden;

    const string PrefPrefix = "tutorial_done_";

    readonly HashSet<string> completed = new HashSet<string>();
    readonly Dictionary<TutorialTip, float> metSince = new Dictionary<TutorialTip, float>();

    TutorialTip active;
    float shownAt;
    float nextCheck;

    public TutorialTip ActiveTip => active;
    public bool IsShowing => active != null;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        foreach (var tip in tips)
            if (tip && tip.persistCompletion && PlayerPrefs.GetInt(PrefPrefix + tip.Id, 0) == 1)
                completed.Add(tip.Id);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (Time.time < nextCheck) return;
        nextCheck = Time.time + checkInterval;
        Tick();
    }

    void Tick()
    {
        if (active != null)
        {
            bool timedOut = active.autoHideAfter > 0f && Time.time - shownAt >= active.autoHideAfter;
            if (active.ShouldHide() || timedOut) Hide();
            return;
        }

        TutorialTip best = null;
        foreach (var tip in tips)
        {
            if (!tip || completed.Contains(tip.Id)) continue;

            // Don't show a tip whose "done" condition is already true.
            if (tip.ShouldHide() || !tip.ShouldShow())
            {
                metSince.Remove(tip);
                continue;
            }

            if (!metSince.TryGetValue(tip, out float since))
            {
                since = Time.time;
                metSince[tip] = since;
            }
            if (Time.time - since < tip.showDelay) continue;

            if (best == null || tip.priority > best.priority) best = tip;
        }

        if (best != null) Show(best);
    }

    void Show(TutorialTip tip)
    {
        active = tip;
        shownAt = Time.time;
        TipShown?.Invoke(tip);
    }

    void Hide()
    {
        var tip = active;
        active = null;
        metSince.Remove(tip);

        if (tip.showOnce) MarkCompleted(tip);

        TipHidden?.Invoke(tip);
    }

    void MarkCompleted(TutorialTip tip)
    {
        completed.Add(tip.Id);
        if (tip.persistCompletion) PlayerPrefs.SetInt(PrefPrefix + tip.Id, 1);
    }

    /// <summary>Called by the dismiss button. Counts as "got it", so the tip won't come back this session.</summary>
    public void Dismiss()
    {
        if (active == null) return;
        var tip = active;
        MarkCompleted(tip);
        active = null;
        metSince.Remove(tip);
        TipHidden?.Invoke(tip);
    }

    /// <summary>Show a tip right now, ignoring its conditions (replaces whatever is showing).</summary>
    public void ForceShow(TutorialTip tip)
    {
        if (!tip) return;
        if (active != null) Hide();
        Show(tip);
    }

    /// <summary>For testing: forget everything that's been completed.</summary>
    public void ResetAll()
    {
        completed.Clear();
        metSince.Clear();
        foreach (var tip in tips)
            if (tip) PlayerPrefs.DeleteKey(PrefPrefix + tip.Id);
    }
}
