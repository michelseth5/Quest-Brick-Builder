using Oculus.Interaction;
using UnityEditor;
using UnityEngine;

public static class HorizonCatalogBuilder
{
    const string Root = "Packages/com.meta.xr.sdk.interaction/Runtime/Sample/Objects/UISet/";
    const string Output = "Assets/Resources/HorizonCatalog.asset";

    public static void CreateCatalog()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<HorizonCatalog>(Output);
        bool isNew = catalog == null;
        if (isNew)
            catalog = ScriptableObject.CreateInstance<HorizonCatalog>();

        catalog.backplatePrefab = Load("Prefabs/Backplate/EmptyUIBackplateWithCanvas.prefab");
        catalog.primaryButton = Load("Prefabs/Button/UnityUIButtonBased/PrimaryButton_IconAndLabel_UnityUIButton.prefab");
        catalog.secondaryButton = Load("Prefabs/Button/UnityUIButtonBased/SecondaryButton_IconAndLabel_UnityUIButton.prefab");
        catalog.destructiveButton = Load("Prefabs/Button/UnityUIButtonBased/DestructiveButton_IconAndLabel_UnityUIButton.prefab");
        catalog.borderlessButton = Load("Prefabs/Button/UnityUIButtonBased/BorderlessButton_IconAndLabel_UnityUIButton.prefab");
        catalog.theme = AssetDatabase.LoadAssetAtPath<UITheme>(Root + "Themes/UIThemeQuest_Dark.asset");

        if (isNew)
            AssetDatabase.CreateAsset(catalog, Output);
        else
            EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("HorizonCatalogBuilder: wrote " + Output);
    }

    static GameObject Load(string relative)
    {
        string path = Root + relative;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
            Debug.LogError("HorizonCatalogBuilder: missing " + path);
        return prefab;
    }
}
