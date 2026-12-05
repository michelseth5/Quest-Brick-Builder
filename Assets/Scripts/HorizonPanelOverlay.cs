using System.Linq;
using System.Reflection;
using Oculus.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Puts a Meta Horizon OS UI Set backplate behind an existing MenuPanel and exposes its Canvas
/// as a parent for UI Set prefab controls. The mesh title, close button, handle and 3D content
/// stay on the existing MenuPanel path.
/// </summary>
public class HorizonPanelOverlay : MonoBehaviour
{
    public const float UnitsPerMeter = 2000f; // UI Set canvases use a 0.0005 world scale.

    public Canvas Canvas { get; private set; }
    public RectTransform Content { get; private set; }
    public HorizonCatalog Catalog { get; private set; }

    RectTransform _canvasRoot;
    RectTransform _backplate;
    MenuPanel _panel;
    TextMeshProUGUI _title;
    TextMeshProUGUI _subtitle;
    MeshFilter _opaqueBacking;
    static Material _backingMaterial;
    static Material _flatBackplateMaterial;

    public static HorizonPanelOverlay Attach(MenuPanel panel)
    {
        HorizonCatalog catalog = Resources.Load<HorizonCatalog>("HorizonCatalog");
        if (catalog == null || catalog.backplatePrefab == null)
        {
            Debug.LogWarning("HorizonPanelOverlay: Resources/HorizonCatalog is missing the UI Set prefabs.");
            return null;
        }

        var overlay = panel.gameObject.AddComponent<HorizonPanelOverlay>();
        overlay.Build(panel, panel.Size, catalog, chrome: true, opaqueBacking: true);
        return overlay;
    }

    /// <summary>
    /// Attaches the UI Set backplate/Canvas to a plain bar (the Instruction Book controls or
    /// chooser) without a MenuPanel title, close button, or mesh chrome.
    /// </summary>
    public static HorizonPanelOverlay AttachBar(GameObject host, Vector2 size)
    {
        HorizonCatalog catalog = Resources.Load<HorizonCatalog>("HorizonCatalog");
        if (catalog == null || catalog.backplatePrefab == null)
        {
            Debug.LogWarning("HorizonPanelOverlay: Resources/HorizonCatalog is missing the UI Set prefabs.");
            return null;
        }

        var overlay = host.AddComponent<HorizonPanelOverlay>();
        overlay.Build(null, size, catalog, chrome: false, opaqueBacking: true);
        return overlay;
    }

    public static Vector2 ToUnits(Vector2 meters) => meters * UnitsPerMeter;

    void Build(MenuPanel panel, Vector2 size, HorizonCatalog catalog, bool chrome, bool opaqueBacking)
    {
        _panel = panel;
        Catalog = catalog;

        GameObject backplate = Instantiate(catalog.backplatePrefab, transform, false);
        backplate.name = "Horizon Backplate";
        backplate.transform.localPosition = new Vector3(0f, 0f, 0.0015f);

        Transform canvasRoot = backplate.transform.Find("CanvasRoot");
        if (canvasRoot == null)
        {
            Debug.LogError("HorizonPanelOverlay: backplate has no CanvasRoot.");
            return;
        }

        _canvasRoot = canvasRoot.GetComponent<RectTransform>();
        Canvas = canvasRoot.GetComponent<Canvas>();
        if (Canvas != null)
        {
            // Keep the UI Set Canvas behind the existing mesh text and controls.
            // Transparent sorting by camera distance can otherwise let the backplate
            // cover the mesh title/subtitle when a panel is moved or angled.
            Canvas.sortingOrder = -1;
        }
        _backplate = backplate.GetComponentsInChildren<Image>(true)
            .FirstOrDefault(i => i.name == "UIBackplate")?.rectTransform;
        Content = _backplate != null ? _backplate : _canvasRoot;

        if (_canvasRoot != null)
        {
            foreach (LayoutGroup layout in _canvasRoot.GetComponents<LayoutGroup>())
                layout.enabled = false;
        }
        if (_backplate != null)
        {
            // The stock backplate uses a vertical layout group for sample content.
            // Our screen code places controls explicitly in metres, so turn it off.
            foreach (LayoutGroup layout in _backplate.GetComponents<LayoutGroup>())
                layout.enabled = false;
        }

        ApplyTheme(backplate);
        PrepareBackplate();
        if (opaqueBacking)
            CreateOpaqueBacking();
        if (chrome)
            CreateChrome();
        Resize(size);

        // The UI Set backplate replaces the mesh background and border. Disable both GameObjects
        // so the old panel surface collider does not sit in front of the Canvas buttons.
        if (panel != null)
        {
            foreach (string childName in new[] { "Background", "Border" })
            {
                Transform child = transform.Find(childName);
                if (child != null)
                    child.gameObject.SetActive(false);
            }
        }
    }

    void CreateOpaqueBacking()
    {
        var go = new GameObject("Opaque Backing");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, 0.0025f); // behind the Canvas backplate
        _opaqueBacking = go.AddComponent<MeshFilter>();
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = OpaqueBackingMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    static Material FlatBackplateMaterial(Material source)
    {
        if (_flatBackplateMaterial != null)
            return _flatBackplateMaterial;

        if (source == null)
        {
            Shader shader = Shader.Find("UI/Default");
            if (shader == null)
                return null;
            _flatBackplateMaterial = new Material(shader) { name = "Flat UI Backplate" };
            _flatBackplateMaterial.color = MenuStyle.Panel;
            return _flatBackplateMaterial;
        }

        // Keep the UI Set rounded-box shader (and its border/rounding) but flatten the
        // gradient fill. The theme manager is disabled after this, so it stays flat.
        _flatBackplateMaterial = new Material(source) { name = "Flat UI Backplate" };
        foreach (string property in new[] { "_ColorA", "_ColorB", "_FillColorA", "_FillColorB" })
        {
            if (_flatBackplateMaterial.HasProperty(property))
                _flatBackplateMaterial.SetColor(property, MenuStyle.Panel);
        }
        return _flatBackplateMaterial;
    }

    static Material OpaqueBackingMaterial()
    {
        if (_backingMaterial != null)
            return _backingMaterial;

        Material source = MenuStyle.Material;
        if (source != null)
        {
            _backingMaterial = new Material(source) { name = "Opaque Panel Backing" };
            if (_backingMaterial.HasProperty("_BaseColor"))
                _backingMaterial.SetColor("_BaseColor", MenuStyle.Panel);
            if (_backingMaterial.HasProperty("_Color"))
                _backingMaterial.color = MenuStyle.Panel;
            if (_backingMaterial.HasProperty("_Smoothness"))
                _backingMaterial.SetFloat("_Smoothness", 0f);
            if (_backingMaterial.HasProperty("_SpecularHighlights"))
                _backingMaterial.SetFloat("_SpecularHighlights", 0f);
            if (_backingMaterial.HasProperty("_EnvironmentReflections"))
                _backingMaterial.SetFloat("_EnvironmentReflections", 0f);
            if (_backingMaterial.HasProperty("_ReceiveShadows"))
                _backingMaterial.SetFloat("_ReceiveShadows", 0f);
        }
        else
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");
            _backingMaterial = new Material(shader) { name = "Opaque Panel Backing" };
            _backingMaterial.color = MenuStyle.Panel;
        }

        return _backingMaterial;
    }

    void CreateChrome()
    {
        _title = AddCanvasText("Title", 38f, TextAlignmentOptions.Center, Catalog.theme?.textPrimaryColor ?? Color.white);
        _subtitle = AddCanvasText("Subtitle", 18f, TextAlignmentOptions.Center, Catalog.theme?.textSecondaryColor ?? Color.white);
    }

    TextMeshProUGUI AddCanvasText(string name, float fontSize, TextAlignmentOptions alignment, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(_canvasRoot, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        var text = go.GetComponent<TextMeshProUGUI>();
        text.font = Catalog.theme != null ? Catalog.theme.textFontMedium : TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        return text;
    }

    public void SetTitle(string title)
    {
        if (_title != null)
            _title.text = title;
    }

    public void SetSubtitle(string subtitle)
    {
        if (_subtitle != null)
            _subtitle.text = subtitle;
    }

    public TextMeshProUGUI AddText(string name, string text, Vector2 positionMeters, Vector2 sizeMeters,
                                   float fontSize, TextAlignmentOptions alignment, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(Content != null ? Content : _canvasRoot, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = ToUnits(positionMeters);
        rect.sizeDelta = ToUnits(sizeMeters);

        var label = go.GetComponent<TextMeshProUGUI>();
        label.font = Catalog.theme != null ? Catalog.theme.textFontMedium : TMP_Settings.defaultFontAsset;
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.raycastTarget = false;
        return label;
    }

    void ApplyTheme(GameObject backplate)
    {
        if (Catalog.theme == null)
            return;

        var manager = backplate.GetComponent<UIThemeManager>();
        if (manager == null)
            return;

        BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(UIThemeManager).GetField("_themes", flags)?.SetValue(manager, new[] { Catalog.theme });
        typeof(UIThemeManager).GetField("_currentThemeIndex", flags)?.SetValue(manager, 0);
        manager.ApplyCurrentTheme();

        // We apply the theme ourselves; leaving the manager enabled lets it re-apply the
        // UI Set gradient material after PrepareBackplate() has flattened the panel.
        manager.enabled = false;
    }

    void PrepareBackplate()
    {
        if (_backplate == null)
            return;

        var image = _backplate.GetComponent<Image>();
        if (image != null)
        {
            // The stock UI Set prefab uses QDSUIBackplateGradient for the backplate.
            // We keep the flat opaque panel look used by the rest of the menus instead.
            Material flat = FlatBackplateMaterial(image.material);
            if (flat != null)
                image.material = flat;
            image.color = Color.white;
        }

        // Content already fits inside the panel; clipping is not needed and the
        // stencil mask can make labels disappear at steep viewing angles.
        foreach (Mask mask in _backplate.GetComponents<Mask>())
            mask.enabled = false;
    }

    public void Resize(Vector2 size)
    {
        if (_canvasRoot == null)
            return;

        Vector2 units = ToUnits(size);
        _canvasRoot.anchorMin = _canvasRoot.anchorMax = new Vector2(0.5f, 0.5f);
        _canvasRoot.pivot = new Vector2(0.5f, 0.5f);
        _canvasRoot.anchoredPosition = Vector2.zero;
        _canvasRoot.sizeDelta = units;
        _canvasRoot.localScale = Vector3.one * 0.0005f;

        if (_backplate != null)
        {
            _backplate.anchorMin = _backplate.anchorMax = new Vector2(0.5f, 0.5f);
            _backplate.pivot = new Vector2(0.5f, 0.5f);
            _backplate.anchoredPosition = Vector2.zero;
            _backplate.sizeDelta = units;
        }

        if (_opaqueBacking != null)
            _opaqueBacking.sharedMesh = MeshBuilder.RoundedSlab(size.x, size.y, 0.0015f, 0.012f);

        if (_title != null)
        {
            _title.rectTransform.sizeDelta = new Vector2(Mathf.Max(100f, units.x - 140f), 50f);
            _title.rectTransform.anchoredPosition = new Vector2(0f, units.y * 0.5f - 36f);
        }
        if (_subtitle != null)
        {
            _subtitle.rectTransform.sizeDelta = new Vector2(Mathf.Max(100f, units.x - 100f), 30f);
            _subtitle.rectTransform.anchoredPosition = new Vector2(0f, units.y * 0.5f - 86f);
        }
    }
}
