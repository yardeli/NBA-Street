using UnityEngine;
using UnityEditor;

/// <summary>
/// Measures the player model and sets the correct FBX import scale
/// so the player is 6 feet (1.83m) tall. Also adjusts the prefab.
/// </summary>
public class FixPlayerSize
{
    const float TARGET_HEIGHT = 1.83f; // 6 feet in meters

    [MenuItem("Street Hoops/Fix Player Size (6ft)")]
    public static void Fix()
    {
        string modelPath = "Assets/Models/Characters/PlayerModel.fbx";

        // Load the model to measure its current height
        GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (modelPrefab == null)
        {
            Debug.LogError("PlayerModel.fbx not found!");
            return;
        }

        // Instantiate temporarily to measure
        GameObject temp = Object.Instantiate(modelPrefab);
        Bounds bounds = new Bounds(temp.transform.position, Vector3.zero);
        foreach (var renderer in temp.GetComponentsInChildren<Renderer>())
            bounds.Encapsulate(renderer.bounds);
        float currentHeight = bounds.size.y;
        Object.DestroyImmediate(temp);

        Debug.Log($"Current model height: {currentHeight:F2}m");

        if (currentHeight < 0.01f)
        {
            Debug.LogError("Could not measure model height!");
            return;
        }

        // Calculate the scale factor needed
        float scaleFactor = TARGET_HEIGHT / currentHeight;
        Debug.Log($"Scale factor needed: {scaleFactor:F4} (to reach {TARGET_HEIGHT}m)");

        // Set the FBX import globalScale
        var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
        if (importer != null)
        {
            importer.globalScale = scaleFactor;
            importer.SaveAndReimport();
            Debug.Log($"Set PlayerModel.fbx globalScale to {scaleFactor:F4}");
        }

        // Also fix the PlayerAnimations.fbx to match
        var animImporter = AssetImporter.GetAtPath("Assets/Models/Characters/PlayerAnimations.fbx") as ModelImporter;
        if (animImporter != null)
        {
            animImporter.globalScale = scaleFactor;
            animImporter.SaveAndReimport();
            Debug.Log($"Set PlayerAnimations.fbx globalScale to {scaleFactor:F4}");
        }

        // Fix animation FBX files too
        FixAnimFBXScale("Assets/Animations/Clips/Dunk1.fbx", scaleFactor);
        FixAnimFBXScale("Assets/Animations/Clips/JumpShot.fbx", scaleFactor);

        // Update the Player prefab — reset playerScale to 1 since model is now correct size
        string prefabPath = "Assets/Prefabs/Characters/Player.prefab";
        var prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);

        // Adjust CharacterController to match new size
        var cc = prefabRoot.GetComponent<CharacterController>();
        if (cc != null)
        {
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0, 0.9f, 0);
        }

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);

        AssetDatabase.SaveAssets();
        Debug.Log($"=== Player Size Fix Complete — target height: {TARGET_HEIGHT}m (6ft) ===");
    }

    static void FixAnimFBXScale(string path, float scale)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer != null)
        {
            importer.globalScale = scale;
            importer.SaveAndReimport();
            Debug.Log($"Set {path} globalScale to {scale:F4}");
        }
    }
}
