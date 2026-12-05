using Oculus.Interaction;
using Oculus.Interaction.Input;
using UnityEngine;

/// <summary>
/// The controller pointer/cue-ball location: the left controller's visible pointer ball and its mirrored
/// position on the right. Used by the unlock cue ball and by ray-taken bricks held in front of the hand.
/// </summary>
public static class ControllerPointer
{
    // The visible pointer ball sits this far from the controller grab location (x is mirrored per hand).
    const float BallRight = 0.009f;
    const float BallForward = 0.0005f;

    /// <summary>The anchor transform and local offset of that hand's pointer ball.</summary>
    public static Transform Anchor(int hand, out Vector3 offset)
    {
        offset = new Vector3(0f, 0f, 0.04f); // fallback: hand tracking, 4 cm ahead of the wrist
        Handedness wanted = hand == 1 ? Handedness.Right : Handedness.Left;
        float side = hand == 0 ? 1f : -1f;

        foreach (GrabInteractor grab in Object.FindObjectsByType<GrabInteractor>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            ControllerRef controller = grab.GetComponentInParent<ControllerRef>();
            if (controller == null || controller.Handedness != wanted || !controller.IsConnected)
                continue;
            Transform location = FindChild(grab.transform, "ControllerGrabLocation");
            if (location == null || !location.gameObject.activeInHierarchy)
                continue;
            offset = new Vector3(BallRight * side, 0f, BallForward);
            return location;
        }

        return WristInventory.HandTransform(hand);
    }

    /// <summary>A point just in front of the pointer ball, and the rotation to hold something there.</summary>
    public static bool TryForward(int hand, float forward, out Vector3 position, out Quaternion rotation)
    {
        Transform anchor = Anchor(hand, out Vector3 offset);
        if (anchor == null)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            return false;
        }
        position = anchor.TransformPoint(offset + Vector3.forward * forward);
        rotation = anchor.rotation;
        return true;
    }

    static Transform FindChild(Transform root, string name)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == name)
                return child;
        }
        return null;
    }
}
