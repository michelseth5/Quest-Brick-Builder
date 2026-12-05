using UnityEngine;

/// <summary>
/// The two parts-picker settings shared by the free-build panel and the Build It Yourself bin:
/// preview scale and panel size. Both are saved between sessions.
/// </summary>
public static class PartPickerSettings
{
    const string PreviewKey = "PartPreviewScale"; // 0 = 80%, 1 = 60%
    const string PanelKey = "PartPanelSize";       // 0 = Standard, 1 = Large

    public const float StandardWidth = 0.55f, StandardHeight = 0.65f;
    public const float LargeWidth = 0.68f, LargeHeight = 0.82f;
    public const float LabelBandHeight = 0.028f;
    public const float Margin = 0.01f;
    public const float PanelPadding = 0.02f;

    public static bool SmallerPreviews => PlayerPrefs.GetInt(PreviewKey, 0) == 1;
    public static bool LargePanel => PlayerPrefs.GetInt(PanelKey, 0) == 1;

    public static float PreviewScale => SmallerPreviews ? 0.6f : 0.8f;
    public static float BaseWidth => LargePanel ? LargeWidth : StandardWidth;
    public static float BaseHeight => LargePanel ? LargeHeight : StandardHeight;

    public static int Columns => LargePanel
        ? (SmallerPreviews ? 8 : 6)
        : (SmallerPreviews ? 7 : 5);

    public static int Rows => LargePanel
        ? (SmallerPreviews ? 6 : 5)
        : (SmallerPreviews ? 5 : 4);

    public static void SetPreviewScale(bool smaller)
    {
        PlayerPrefs.SetInt(PreviewKey, smaller ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void SetPanelSize(bool large)
    {
        PlayerPrefs.SetInt(PanelKey, large ? 1 : 0);
        PlayerPrefs.Save();
    }
}
