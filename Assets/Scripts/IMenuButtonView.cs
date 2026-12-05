using System;
using TMPro;
using UnityEngine;

/// <summary>Shared API for mesh buttons and UI Set prefab buttons.</summary>
public interface IMenuButtonView
{
    TMP_Text Label { get; }
    event Action Clicked;
    event Action<bool> HoverChanged;
    void SetColor(Color color);
    void SetSelected(bool active);
    Transform transform { get; }
}
