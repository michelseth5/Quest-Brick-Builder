using Oculus.Interaction;
using UnityEngine;

/// <summary>
/// References to the Meta Horizon OS UI Set prefabs and theme we use at runtime.
/// Lives in Assets/Resources so the game can load it without scene references.
/// </summary>
public class HorizonCatalog : ScriptableObject
{
    [Header("Panel")]
    public GameObject backplatePrefab;

    [Header("Buttons")]
    public GameObject primaryButton;
    public GameObject secondaryButton;
    public GameObject destructiveButton;
    public GameObject borderlessButton;

    [Header("Theme")]
    public UITheme theme;
}
