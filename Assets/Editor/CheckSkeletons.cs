using UnityEngine;
using UnityEditor;

public class CheckSkeletons
{
    [MenuItem("Street Hoops/Check Skeleton Compatibility")]
    public static void Check()
    {
        // Get bones from PlayerModel
        string modelPath = "Assets/Models/Characters/PlayerModel.fbx";
        string dunkPath = "Assets/Animations/Clips/Dunk1.fbx";
        string shotPath = "Assets/Animations/Clips/JumpShot.fbx";
        string animPath = "Assets/Models/Characters/PlayerAnimations.fbx";

        Debug.Log("=== PlayerModel.fbx bones ===");
        ListBones(modelPath);

        Debug.Log("=== PlayerAnimations.fbx bones ===");
        ListBones(animPath);

        Debug.Log("=== Dunk1.fbx animation curves ===");
        ListAnimCurves(dunkPath);

        Debug.Log("=== JumpShot.fbx animation curves ===");
        ListAnimCurves(shotPath);
    }

    static void ListBones(string fbxPath)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (prefab == null) { Debug.Log($"  Not found: {fbxPath}"); return; }

        var transforms = prefab.GetComponentsInChildren<Transform>();
        foreach (var t in transforms)
        {
            if (t == prefab.transform) continue;
            Debug.Log($"  Bone: {t.name}");
        }
        Debug.Log($"  Total: {transforms.Length - 1} bones");
    }

    static void ListAnimCurves(string fbxPath)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        foreach (var asset in assets)
        {
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                var bindings = AnimationUtility.GetCurveBindings(clip);
                Debug.Log($"  Clip: {clip.name}, curves: {bindings.Length}");
                // Show first 5 unique paths
                var paths = new System.Collections.Generic.HashSet<string>();
                foreach (var b in bindings)
                {
                    paths.Add(b.path);
                    if (paths.Count >= 8) break;
                }
                foreach (var p in paths)
                    Debug.Log($"    Path: {p}");
                if (bindings.Length > 8)
                    Debug.Log($"    ... and {bindings.Length - 8} more curves");
            }
        }
    }
}
