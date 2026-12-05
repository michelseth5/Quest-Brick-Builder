using System;
using Oculus.Interaction;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// One cell of a parts picker: a scaled preview brick, a ray target, and the animated 100% focus.
/// The Brick itself keeps scale 1; the holding transform provides the 80/60 preview scale and the
/// lift toward the player. A physical grab still takes the preview Brick through the normal ISDK path.
/// </summary>
public class PartPreviewSlot : MonoBehaviour
{
    public event Action<PartPreviewSlot, bool> HoverChanged;
    public event Action<PartPreviewSlot, bool, PointerEvent> Selected;

    const float FocusLift = 0.05f;
    const float FocusSpeed = 9f;

    public object Data;
    public Brick Preview { get; private set; }
    public Vector2 SlotSize { get; private set; }
    public Vector3 BaseLocalPosition { get; private set; }
    public float BaseScale { get; private set; }
    public bool RayHover { get; private set; }
    public bool HandFocus { get; private set; }
    public bool Focused => RayHover || HandFocus;
    public float FocusAmount { get; private set; }
    public Vector3 FocusPosition => _holder != null ? _holder.position : transform.position;

    Pointable _pointable;
    Transform _holder;
    Vector3 _baseHolderPosition;

    public static PartPreviewSlot Create(Transform parent, string name, Vector3 localPosition,
                                         Vector2 slotSize, float previewZ, Brick preview, float previewScale)
    {
        var go = new GameObject(name);
        go.SetActive(false);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;

        var collider = go.AddComponent<BoxCollider>();
        collider.size = new Vector3(slotSize.x, slotSize.y, 0.004f);
        collider.isTrigger = true; // ray only; shouldn't block a physical grab
        Pointable pointable = Pointable.Add(go, collider);

        var slot = go.AddComponent<PartPreviewSlot>();
        slot._pointable = pointable;
        slot.Preview = preview;
        slot.SlotSize = slotSize;
        slot.BaseLocalPosition = localPosition;
        slot.BaseScale = previewScale;

        var holder = new GameObject("Preview Holder").transform;
        holder.SetParent(go.transform, false);
        holder.localRotation = Quaternion.Euler(-25f, 0f, 0f);
        holder.localPosition = new Vector3(0f, 0f, -previewZ);
        holder.localScale = Vector3.one * previewScale;
        slot._holder = holder;
        slot._baseHolderPosition = holder.localPosition;

        preview.IsPreview = true;
        MeshRenderer previewRenderer = preview.GetComponent<MeshRenderer>();
        if (previewRenderer != null)
        {
            previewRenderer.shadowCastingMode = ShadowCastingMode.Off;
            previewRenderer.receiveShadows = false;
        }
        preview.transform.SetParent(holder, false);
        preview.transform.localRotation = Quaternion.identity;
        preview.transform.localPosition = -(holder.localRotation * preview.BodyBounds.center);

        pointable.Pointed += slot.OnPointed;
        go.SetActive(true);
        return slot;
    }

    public void SetRayHover(bool hover) => RayHover = hover;

    public void SetHandFocus(bool focus) => HandFocus = focus;

    void OnPointed(PointerEvent evt)
    {
        switch (evt.Type)
        {
            case PointerEventType.Hover:
                RayHover = true;
                HoverChanged?.Invoke(this, true);
                break;
            case PointerEventType.Unhover:
                RayHover = false;
                HoverChanged?.Invoke(this, false);
                break;
            case PointerEventType.Select:
                bool whole = BrickGrabInput.IsWholeGroupGrab(evt);
                if (!whole)
                {
                    int hand = WristInventory.ClosestHand(evt.Pose.position);
                    if (hand == 0)
                        whole = OVRInput.Get(OVRInput.RawButton.LHandTrigger);
                    else if (hand == 1)
                        whole = OVRInput.Get(OVRInput.RawButton.RHandTrigger);
                }
                Selected?.Invoke(this, whole, evt);
                break;
        }
    }

    void Update()
    {
        if (_holder == null)
            return;

        float target = Focused ? 1f : 0f;
        FocusAmount = Mathf.MoveTowards(FocusAmount, target, Time.deltaTime * FocusSpeed);
        float eased = FocusAmount * FocusAmount * (3f - 2f * FocusAmount);

        _holder.localScale = Vector3.one * Mathf.Lerp(BaseScale, 1f, eased);
        _holder.localPosition = _baseHolderPosition + Vector3.back * (FocusLift * eased);
    }

    void OnDestroy()
    {
        if (_pointable != null)
            _pointable.Pointed -= OnPointed;
    }
}
