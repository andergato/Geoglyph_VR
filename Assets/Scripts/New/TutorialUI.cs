using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shows whichever TutorialPanel layout the current tip asks for (or the default one), and floats it in front
/// of the player with a bit of lag (fully head-locked UI is uncomfortable in VR). Fades in and out.
///
/// Setup: put this on an object that is NOT any of the panels. Assign a default TutorialPanel that lives in the
/// scene. Tips with their own panelPrefab get an instance created the first time they're needed and reused after.
/// </summary>
public class TutorialUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] TutorialManager manager;   // falls back to TutorialManager.Instance
    [SerializeField] TutorialPanel defaultPanel;
    [Tooltip("Defaults to Camera.main.")]
    [SerializeField] Transform head;

    [Header("Placement")]
    [SerializeField] float distance = 1.5f;
    [SerializeField] float heightOffset = -0.15f;
    [Tooltip("Positive = to the player's right.")]
    [SerializeField] float sideOffset = 0f;
    [Tooltip("Lower = lazier follow. 0 = stays where it appeared.")]
    [SerializeField] float followSpeed = 3f;

    [Header("Fade")]
    [SerializeField] float fadeSpeed = 4f;

    readonly Dictionary<TutorialPanel, TutorialPanel> instances = new Dictionary<TutorialPanel, TutorialPanel>();
    TutorialPanel current;
    float targetAlpha;

    void Start()
    {
        if (!manager) manager = TutorialManager.Instance;
        if (!manager)
        {
            Debug.LogError("TutorialUI: no TutorialManager found in scene.", this);
            enabled = false;
            return;
        }

        manager.TipShown += OnShown;
        manager.TipHidden += OnHidden;

        if (defaultPanel)
        {
            defaultPanel.Group.alpha = 0f;
            defaultPanel.gameObject.SetActive(false);
        }
        Debug.Log("[TutorialUI] subscribed to " + manager.name, manager);
    }

    void OnDestroy()
    {
        if (!manager) return;
        manager.TipShown -= OnShown;
        manager.TipHidden -= OnHidden;
    }

    void OnShown(TutorialTip tip)
    {
        TutorialPanel next = ResolvePanel(tip);
        if (!next)
        {
            Debug.LogWarning($"TutorialUI: tip '{tip.Id}' has no panelPrefab and no default panel is assigned.", this);
            return;
        }

        // If a different layout was still on screen (or fading), get it out of the way immediately.
        if (current && current != next) HideImmediate(current);

        current = next;
        current.gameObject.SetActive(true);
        current.Populate(tip);
        SnapToView();
        targetAlpha = 1f;
    }

    void OnHidden(TutorialTip tip)
    {
        Debug.Log("[TutorialUI] OnHidden, current = " + (current ? current.name : "null"), current);
        targetAlpha = 0f;
    }

    TutorialPanel ResolvePanel(TutorialTip tip)
    {
        if (!tip.panelPrefab) return defaultPanel;

        if (!instances.TryGetValue(tip.panelPrefab, out TutorialPanel instance) || !instance)
        {
            instance = Instantiate(tip.panelPrefab);
            instance.Group.alpha = 0f;
            instance.gameObject.SetActive(false);
            instances[tip.panelPrefab] = instance;
        }
        return instance;
    }

    static void HideImmediate(TutorialPanel panel)
    {
        panel.Group.alpha = 0f;
        panel.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (!current || !current.gameObject.activeSelf) return;

        var group = current.Group;
        group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, fadeSpeed * Time.unscaledDeltaTime);
        if (targetAlpha == 0f && group.alpha <= 0f)
        {
            current.gameObject.SetActive(false);
            return;
        }

        Transform h = GetHead();
        if (!h) return;

        Vector3 target = DesiredPosition(h);
        float t = followSpeed <= 0f ? 0f : 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);
        current.transform.position = Vector3.Lerp(current.transform.position, target, t);
        FaceHead(h);
    }

    void SnapToView()
    {
        Transform h = GetHead();
        if (!h) return;
        current.transform.position = DesiredPosition(h);
        FaceHead(h);
    }

    Vector3 DesiredPosition(Transform h)
    {
        // Flatten the forward direction so looking up/down doesn't fling the panel around.
        Vector3 fwd = h.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
        fwd.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, fwd);

        return h.position + fwd * distance + right * sideOffset + Vector3.up * heightOffset;
    }

    void FaceHead(Transform h)
    {
        Vector3 dir = current.transform.position - h.position;
        if (dir.sqrMagnitude > 0.0001f)
            current.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
    }

    Transform GetHead()
    {
        if (!head && Camera.main) head = Camera.main.transform;
        return head;
    }
}
