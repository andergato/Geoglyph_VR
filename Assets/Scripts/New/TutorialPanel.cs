using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One tutorial box layout. Put this on the root of a World Space canvas (the root also needs a CanvasGroup).
/// Every field is optional, so a layout only needs the pieces it actually has: a diagram-only box can skip
/// the body text, a compact hint can skip the image, and so on.
/// Make as many of these as you like (as prefabs) and assign them to tips via TutorialTip.panelPrefab.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class TutorialPanel : MonoBehaviour
{
    [SerializeField] TMP_Text titleText;
    [SerializeField] TMP_Text bodyText;

    [Tooltip("Large picture area (diagram, screenshot). Hidden if the tip has no image.")]
    [SerializeField] Image imageDisplay;

    [Tooltip("Small icon (e.g. a controller button). Hidden if the tip has no icon.")]
    [SerializeField] Image iconDisplay;

    [Tooltip("Anything that should be tinted with the tip's accent color (borders, title, header bar...).")]
    [SerializeField] Graphic[] accentGraphics;

    [SerializeField] Button dismissButton;

    CanvasGroup group;
    public CanvasGroup Group => group ? group : (group = GetComponent<CanvasGroup>());

    void Awake()
    {
        if (dismissButton)
            dismissButton.onClick.AddListener(() =>
            {
                if (TutorialManager.Instance) TutorialManager.Instance.Dismiss();
            });
    }

    /// <summary>Fills this layout from a tip asset.</summary>
    public void Populate(TutorialTip tip)
    {
        if (titleText)
        {
            titleText.text = tip.title;
            titleText.gameObject.SetActive(!string.IsNullOrEmpty(tip.title));
        }

        if (bodyText)
        {
            bodyText.text = tip.body;
            bodyText.gameObject.SetActive(!string.IsNullOrEmpty(tip.body));
        }

        SetSprite(imageDisplay, tip.image);
        SetSprite(iconDisplay, tip.icon);

        foreach (var g in accentGraphics)
            if (g) g.color = tip.accentColor;
    }

    static void SetSprite(Image display, Sprite sprite)
    {
        if (!display) return;
        display.gameObject.SetActive(sprite != null);
        if (sprite) display.sprite = sprite;
    }
}
