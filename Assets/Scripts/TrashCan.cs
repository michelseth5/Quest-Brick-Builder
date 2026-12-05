using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// An open-topped bin. Any brick (or group) let go of inside it is deleted.
/// Turns red while a held brick is over it. Pivot is at the bottom center.
/// </summary>
[DefaultExecutionOrder(1000)] // after Brick's grab/remote-hold update
public class TrashCan : MonoBehaviour
{
    static readonly List<TrashCan> All = new List<TrashCan>();
    static readonly Color Normal = MenuStyle.Handle;
    static readonly Color Warning = new Color(0.80f, 0.15f, 0.15f);

    MeshRenderer _renderer;
    Bounds _bounds;
    Quaternion _uprightYaw = Quaternion.identity;
    bool _warning;

    public static bool Contains(Vector3 worldPoint)
    {
        foreach (TrashCan trash in All)
        {
            if (trash.IsInside(worldPoint))
                return true;
        }
        return false;
    }

    bool IsInside(Vector3 worldPoint)
    {
        Vector3 local = transform.InverseTransformPoint(worldPoint);
        float above = _bounds.size.y * 0.3f;
        return local.x > _bounds.min.x && local.x < _bounds.max.x
               && local.z > _bounds.min.z && local.z < _bounds.max.z
               && local.y > _bounds.min.y && local.y < _bounds.max.y + above;
    }

    void Awake()
    {
        _renderer = GetComponent<MeshRenderer>();
        _bounds = _renderer != null ? _renderer.localBounds : new Bounds(Vector3.zero, Vector3.one * 0.1f);
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        if (forward.sqrMagnitude > 1e-4f)
            _uprightYaw = Quaternion.LookRotation(forward.normalized, Vector3.up);
    }

    void OnEnable()
    {
        All.Add(this);
        _warning = true; // force a color refresh
    }

    void OnDisable() => All.Remove(this);

    void Update()
    {
        bool warning = false;
        foreach (Brick brick in Brick.Held)
        {
            if (IsInside(brick.transform.TransformPoint(brick.BodyBounds.center)))
                warning = true;
        }

        if (warning != _warning && _renderer != null)
        {
            _warning = warning;
            MenuStyle.Tint(_renderer, warning ? Warning : Normal);
        }
    }

    void LateUpdate()
    {
        // Grabs can tilt it; a rubbish bin should always land and stay upright. Keep its yaw.
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        if (forward.sqrMagnitude > 1e-4f)
            _uprightYaw = Quaternion.LookRotation(forward.normalized, Vector3.up);
        transform.rotation = _uprightYaw;
    }
}
