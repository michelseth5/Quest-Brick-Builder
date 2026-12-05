using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The Meta interaction rig ships with synthetic thumbstick locomotion. Ours must not move the player:
/// the thumbsticks turn whatever each hand is holding (BrickGrabInput / Sandbox.TurnHeldWithThumbsticks).
/// </summary>
/// <remarks>
/// Unchecking FirstPersonLocomotor is not enough: LocomotionEventsConnection calls its handlers directly
/// even when the handler component is disabled, so slide/turn events still move the player (and MRUK's
/// world lock then fights the moved rig). Disable every locomotion component whenever a scene loads.
/// RuntimeInitializeOnLoadMethod only runs for the first scene, so Start Over (which reloads the scene)
/// must re-run this through SceneManager.sceneLoaded.
/// </remarks>
public static class DisableLocomotion
{
    const string LocomotionNamespace = "Oculus.Interaction.Locomotion";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Initialize()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Disable();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Disable();

    static void Disable()
    {
        int disabled = 0;
        foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (behaviour == null || behaviour.GetType().Namespace != LocomotionNamespace)
                continue;

            // Set it even when it is already off: this scan must be idempotent, and
            // something may have re-enabled a component since the last scene load.
            if (behaviour.enabled)
                disabled++;
            behaviour.enabled = false;
        }

        Debug.Log($"[Locomotion] Turned off {disabled} locomotion components");
    }
}
