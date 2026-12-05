using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum HorizonButtonStyle
{
    Primary,
    Secondary,
    Destructive,
    Borderless,
}

/// <summary>
/// A UI Set prefab button with the same surface API the existing menu code uses.
/// Positions and sizes are given in metres and converted into the backplate Canvas units.
/// </summary>
public class HorizonButton : MonoBehaviour, IMenuButtonView
{
    public TMP_Text Label { get; private set; }
    public event Action Clicked;
    public event Action<bool> HoverChanged;

    Button _button;
    Image _background;
    Color _baseColor;
    Color _baseLabelColor;
    bool _selected;
    bool _staticSelection;
    bool _hovered;

    public static HorizonButton Create(Transform parent, HorizonPanelOverlay overlay, HorizonButtonStyle style,
                                       string name, Vector3 localPosition, Vector2 size, string label)
    {
        GameObject prefab = PrefabFor(overlay.Catalog, style);
        if (prefab == null)
        {
            Debug.LogError("HorizonButton: no prefab for style " + style);
            return null;
        }

        GameObject go = Instantiate(prefab, parent, false);
        go.name = name;

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = HorizonPanelOverlay.ToUnits(new Vector2(localPosition.x, localPosition.y));
        rect.sizeDelta = HorizonPanelOverlay.ToUnits(size);

        var button = go.AddComponent<HorizonButton>();
        button.Initialize(go, label, size.y, style, overlay.Catalog.theme);
        button.AddHoverEvents(go);
        return button;
    }

    static GameObject PrefabFor(HorizonCatalog catalog, HorizonButtonStyle style)
    {
        switch (style)
        {
            case HorizonButtonStyle.Primary: return catalog.primaryButton;
            case HorizonButtonStyle.Destructive: return catalog.destructiveButton;
            case HorizonButtonStyle.Borderless: return catalog.borderlessButton;
            default: return catalog.secondaryButton;
        }
    }

    void Initialize(GameObject root, string text, float heightMeters, HorizonButtonStyle style, Oculus.Interaction.UITheme theme)
    {
        _button = GetComponent<Button>();
        if (_button == null)
            _button = GetComponentInChildren<Button>();
        if (_button != null)
            _button.onClick.AddListener(() => Clicked?.Invoke());

        var texts = GetComponentsInChildren<TextMeshProUGUI>(true).ToList();
        Label = texts.FirstOrDefault(t => t.name == "Label") ?? texts.FirstOrDefault();
        if (Label != null)
        {
            if (theme != null)
            {
                Label.font = style == HorizonButtonStyle.Primary ? theme.textFontBold : theme.textFontMedium;
                if (Label.font == null)
                    Label.font = theme.textFontMedium;
                Label.color = style == HorizonButtonStyle.Primary
                    ? theme.textPrimaryInvertedColor
                    : theme.textPrimaryColor;
            }
            Label.text = text;
            Label.enableAutoSizing = true;
            Label.fontSizeMin = 8f;
            Label.fontSizeMax = Mathf.Clamp(heightMeters * HorizonPanelOverlay.UnitsPerMeter * 0.5f, 18f, 32f);
            Label.textWrappingMode = TextWrappingModes.NoWrap;
            Label.overflowMode = TextOverflowModes.Ellipsis;
            Label.alignment = TextAlignmentOptions.Center;
            Label.raycastTarget = false;
        }

        Transform icon = GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Icon");
        if (icon != null)
            icon.gameObject.SetActive(false);

        _background = GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.name == "Background")
                      ?? GetComponent<Image>();
        if (_background != null && theme != null)
        {
            _background.color = style == HorizonButtonStyle.Primary ? theme.primaryButton.normal
                : style == HorizonButtonStyle.Destructive ? theme.destructiveButton.normal
                : style == HorizonButtonStyle.Borderless ? theme.borderlessButton.normal
                : theme.secondaryButton.normal;
        }
        _baseColor = _background != null ? _background.color : Color.white;
        _baseLabelColor = Label != null ? Label.color : Color.white;

        // The stock button relies on nested layout groups for its sample label sizes.
        // We resize the button root freely, so let the label fill the button instead.
        foreach (LayoutGroup layout in GetComponentsInChildren<LayoutGroup>(true))
            layout.enabled = false;

        StretchChild(root, "Background");
        StretchChild(root, "Content");
        StretchChild(root, "Elements");
        StretchChild(root, "Text", 6f);
        if (Label != null)
        {
            StretchRect(Label.rectTransform, 6f);
            Label.transform.SetAsLastSibling();
            Label.ForceMeshUpdate();
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(root.GetComponent<RectTransform>());
    }

    void AddHoverEvents(GameObject root)
    {
        var trigger = root.GetComponent<EventTrigger>();
        if (trigger == null)
            trigger = root.AddComponent<EventTrigger>();

        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            _hovered = true;
            HoverChanged?.Invoke(true);
            ApplySelection();
        });
        trigger.triggers.Add(enter);

        var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ =>
        {
            _hovered = false;
            HoverChanged?.Invoke(false);
            ApplySelection();
        });
        trigger.triggers.Add(exit);
    }

    static void StretchChild(GameObject root, string name, float horizontalPadding = 0f)
    {
        var rect = root.GetComponentsInChildren<RectTransform>(true)
            .FirstOrDefault(r => r.name == name);
        if (rect != null)
            StretchRect(rect, horizontalPadding);
    }

    static void StretchRect(RectTransform rect, float horizontalPadding)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(horizontalPadding, 0f);
        rect.offsetMax = new Vector2(-horizontalPadding, 0f);
    }

    public void SetColor(Color color)
    {
        _baseColor = color;
        if (_background != null)
            _background.color = color;
    }

    public void SetSelected(bool active)
    {
        _selected = active;
        ApplySelection();
    }

    void ApplySelection()
    {
        if (_background == null)
            return;
        Color background = _selected
            ? new Color(0.314f, 0.824f, 1f, 0.55f)
            : _baseColor;
        Color label = _selected ? Color.white : _baseLabelColor;
        if (_staticSelection && _hovered)
        {
            background = Color.Lerp(background, Color.white, 0.22f);
            label = Color.white;
        }
        _background.color = background;
        if (Label != null)
            Label.color = label;
    }

    /// <summary>Used by segmented toggles: manual selection colour must not be overwritten by
    /// the prefab's normal/hover animator.</summary>
    public void SetStaticSelection(bool staticSelection)
    {
        _staticSelection = staticSelection;
        var animator = GetComponent<Animator>();
        if (animator != null)
            animator.enabled = !staticSelection;
        ApplySelection();
    }

    public void SetLabelLeftPadding(float units)
    {
        if (Label == null)
            return;
        var rect = Label.rectTransform;
        rect.offsetMin = new Vector2(units, rect.offsetMin.y);
    }

    void LateUpdate()
    {
        // The first theme application can land after the toggle is created; keep
        // the selected state authoritative for these static segmented controls.
        if (_staticSelection)
            ApplySelection();
    }
}
