using System;
using Oculus.Interaction;
using Oculus.Interaction.Surfaces;
using UnityEngine;

/// <summary>
/// Marks the invisible ray surface on a menu panel's background, so the ray can stay alive
/// over gaps and labels without making the panel itself clickable.
/// </summary>
public class MenuPanelSurface : MonoBehaviour
{
    /// <summary>
    /// Adds a trigger collider, surface and ray target to a panel background. Call while the
    /// background is inactive (or let this switch it off briefly) so the Interaction SDK pieces
    /// are wired up before they are enabled.
    /// </summary>
    public static BoxCollider AddTo(GameObject background, float width, float height, float depth)
    {
        bool wasActive = background.activeSelf;
        background.SetActive(false);

        var collider = background.AddComponent<BoxCollider>();
        collider.size = new Vector3(width, height, depth);
        collider.isTrigger = true; // only for pointing at; shouldn't block bricks

        var surface = background.AddComponent<ColliderSurface>();
        surface.InjectAllColliderSurface(collider);
        var ray = background.AddComponent<RayInteractable>();
        ray.InjectAllRayInteractable(surface);

        background.AddComponent<MenuPanelSurface>();
        background.SetActive(wasActive);
        return collider;
    }
}

/// <summary>
/// Startup configuration for the menu/pointer ray: how long it draws, and the look of its line
/// and cursor dot. Values match the Interaction SDK prefab's look (the prefab itself lives in the
/// package cache, so it is not edited).
/// </summary>
public static class MenuRay
{
    public const float LineWidth = 0.0012f; // meters
    public const float Feather = 4f;        // 4 makes the line fade to alpha 0 at both tips
    public const float EndOffset = 0f;      // the faded tip meets the cursor dot

    public static readonly Color LineHover = Color.white;
    public static readonly Color LineSelect = new Color(0f, 0.121568635f, 0.47058827f, 1f);

    public static readonly Color CursorHover = new Color(1f, 1f, 1f, 0.6313726f);
    public static readonly Color CursorSelect = new Color(1f, 1f, 1f, 0.9098039f);
    public static readonly Color CursorOutline = new Color(0.18823531f, 0.2392157f, 0.3254902f, 0.8745098f);
    public const float CursorHoverSize = 0.48f;
    public const float CursorSelectSize = 0.4f;
    public const float CursorOffset = 0.005f;
    public const float CursorDotSize = 0.017f;

    /// <summary>Applies the menu ray look and wiring to every ray interactor in the scene.</summary>
    public static void Configure()
    {
        foreach (RayInteractorRayVisual visual in
                 UnityEngine.Object.FindObjectsByType<RayInteractorRayVisual>(FindObjectsInactive.Include,
                                                                             FindObjectsSortMode.None))
        {
            RayInteractor interactor = visual.GetComponentInParent<RayInteractor>();
            if (interactor == null)
                continue;

            // Only the controller/hand pointer rays have a cursor dot. Leave teleport and gaze rays alone.
            RayInteractorCursorVisual cursor = interactor.GetComponentInChildren<RayInteractorCursorVisual>(true);
            if (cursor == null)
                continue;

            // Draw all the way to the real hit point, so the cursor never floats past the line.
            visual.MaxRayVisualLength = interactor.MaxRayLength;
            visual.RayVisualEndOffset = EndOffset;
            visual.HoverColor = LineHover;
            visual.SelectColor = LineSelect;

            Vector3 scale = visual.transform.localScale;
            visual.transform.localScale = new Vector3(LineWidth, LineWidth, scale.z);

            // Changing the material's fade length needs an instance: don't edit the package's shared asset.
            foreach (Renderer line in visual.GetComponentsInChildren<Renderer>(true))
                line.material.SetFloat("_Feather", Feather);

            cursor.HoverColor = CursorHover;
            cursor.SelectColor = CursorSelect;
            cursor.OutlineColor = CursorOutline;
            cursor.HoverSize = CursorHoverSize;
            cursor.SelectSize = CursorSelectSize;
            cursor.OffsetAlongNormal = CursorOffset;

            Renderer dot = cursor.GetComponentInChildren<Renderer>(true);
            if (dot != null)
                dot.transform.localScale = Vector3.one * CursorDotSize;

            if (interactor.GetComponent<MenuRayPointer>() == null)
                interactor.gameObject.AddComponent<MenuRayPointer>();
        }
    }
}

/// <summary>
/// Lets the ray drag a menu handle: point at it, hold the trigger, and the handle follows the
/// ray; release to leave it. Direct grabbing with the grab sphere still works.
/// </summary>
public class MenuHandleRayDrag : MonoBehaviour
{
    public static void AddTo(GameObject handle, bool faceUser = true)
    {
        BoxCollider box = handle.GetComponent<BoxCollider>();
        if (box == null)
            return;

        bool wasActive = handle.activeSelf;
        handle.SetActive(false);

        var surface = handle.AddComponent<ColliderSurface>();
        surface.InjectAllColliderSurface(box);
        var ray = handle.AddComponent<RayInteractable>();
        ray.InjectAllRayInteractable(surface);
        var drag = handle.AddComponent<MenuHandleRayDrag>();
        drag._faceUser = faceUser;

        handle.SetActive(wasActive);
    }

    RayInteractable _ray;
    Transform _head;
    Vector3 _localHit;
    float _distance;
    bool _dragging;
    bool _faceUser;

    void Awake() => _ray = GetComponent<RayInteractable>();

    void Start() => _head = Camera.main != null ? Camera.main.transform : null;

    void OnEnable()
    {
        if (_ray != null)
            _ray.WhenPointerEventRaised += OnPointerEvent;
    }

    void OnDisable()
    {
        if (_ray != null)
            _ray.WhenPointerEventRaised -= OnPointerEvent;
        _dragging = false;
    }

    static bool TryGetInteractor(PointerEvent evt, out RayInteractor interactor) =>
        UniqueIdentifier.TryGetInstanceFromIdentifier(Context.Global.GetInstance(), evt.Identifier,
                                                      out interactor);

    void OnPointerEvent(PointerEvent evt)
    {
        switch (evt.Type)
        {
            case PointerEventType.Select:
                if (TryGetInteractor(evt, out RayInteractor selected))
                {
                    // Attach the grabbed point to the ray at its current distance. The handle then
                    // follows the ray smoothly and moves in depth as the controller moves.
                    _distance = Vector3.Distance(selected.Origin, evt.Pose.position);
                    _localHit = transform.InverseTransformPoint(evt.Pose.position);
                    _dragging = true;
                }
                break;
            case PointerEventType.Move:
                // Only a selected ray drags the handle; hover Move events are ignored.
                if (_dragging &&
                    TryGetInteractor(evt, out RayInteractor interactor) &&
                    interactor.State == InteractorState.Select &&
                    interactor.Interactable == _ray)
                {
                    Vector3 anchor = interactor.Origin + interactor.Forward * _distance;
                    if (_faceUser && _head != null)
                    {
                        Vector3 away = Vector3.ProjectOnPlane(anchor - _head.position, Vector3.up);
                        if (away.sqrMagnitude > 1e-4f)
                            transform.rotation = Quaternion.LookRotation(away, Vector3.up);
                    }
                    transform.position = anchor - transform.TransformVector(_localHit);
                }
                break;
            case PointerEventType.Unselect:
            case PointerEventType.Cancel:
                _dragging = false;
                break;
        }
    }
}

/// <summary>
/// Hides the ray when a brick is in front of the menu surface it is pointing at, and stops the
/// panel surface behind objects from taking the trigger. Each ray interactor gets one.
/// </summary>
public class MenuRayPointer : MonoBehaviour
{
    static readonly RaycastHit[] Hits = new RaycastHit[16];
    static readonly Func<bool> NeverSelect = () => false;

    RayInteractor _interactor;
    Renderer _line;
    Renderer _cursor;
    bool _suppressed;

    void Awake()
    {
        _interactor = GetComponent<RayInteractor>();
        if (_interactor == null)
            _interactor = GetComponentInParent<RayInteractor>();

        RayInteractorRayVisual visual = GetComponentInChildren<RayInteractorRayVisual>(true);
        if (visual != null)
            _line = visual.GetComponentInChildren<Renderer>(true);

        RayInteractorCursorVisual cursor = GetComponentInChildren<RayInteractorCursorVisual>(true);
        if (cursor != null)
            _cursor = cursor.GetComponentInChildren<Renderer>(true);
    }

    void OnDisable() => ClearSuppression();

    void LateUpdate()
    {
        if (_interactor == null || !_interactor.isActiveAndEnabled ||
            _interactor.State == InteractorState.Disabled || _interactor.Interactable == null)
        {
            ClearSuppression();
            return;
        }

        bool overPart = _interactor.Interactable.GetComponent<PartPreviewSlot>() != null;
        bool overBrick = !overPart && BrickBeforeSurface();
        bool overPanel = _interactor.Interactable.GetComponent<MenuPanelSurface>() != null;
        bool suppress = overBrick || overPanel;

        if (suppress && !_suppressed)
        {
            _interactor.SetComputeShouldSelectOverride(NeverSelect, false);
            _suppressed = true;
        }
        else if (!suppress && _suppressed)
        {
            ClearSuppression();
        }

        if (overBrick)
        {
            if (_line != null)
                _line.enabled = false;
            if (_cursor != null)
                _cursor.enabled = false;
        }
    }

    // Is a brick between the controller and the surface the ray is pointing at?
    bool BrickBeforeSurface()
    {
        float distance = (_interactor.End - _interactor.Origin).magnitude;
        if (distance <= 0f)
            return false;

        int count = Physics.RaycastNonAlloc(_interactor.Ray, Hits, distance, Physics.AllLayers,
                                            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider hit = Hits[i].collider;
            if (hit != null && hit.GetComponentInParent<Brick>() != null)
                return true;
        }
        return false;
    }

    void ClearSuppression()
    {
        if (!_suppressed)
            return;
        _suppressed = false;
        if (_interactor != null)
            _interactor.ClearComputeShouldSelectOverride();
    }
}
