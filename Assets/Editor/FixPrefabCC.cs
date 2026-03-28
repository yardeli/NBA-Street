using UnityEngine;
using UnityEditor;

public class FixPrefabCC
{
    [MenuItem("Street Hoops/Fix Player Prefab (Revert CC)")]
    public static void Fix()
    {
        string prefabPath = "Assets/Prefabs/Characters/Player.prefab";
        var root = PrefabUtility.LoadPrefabContents(prefabPath);

        // Revert CharacterController to original values
        var cc = root.GetComponent<CharacterController>();
        if (cc != null)
        {
            cc.height = 2f;
            cc.radius = 0.5f;
            cc.center = new Vector3(0, 1f, 0);
            Debug.Log("CharacterController reverted to original values");
        }

        // Make sure the prefab has all required components
        Debug.Log($"Prefab root: {root.name}");
        var components = root.GetComponents<Component>();
        foreach (var c in components)
        {
            if (c != null)
                Debug.Log($"  Component: {c.GetType().Name}");
            else
                Debug.Log("  NULL component (missing script)");
        }

        // Check children
        foreach (Transform child in root.transform)
        {
            Debug.Log($"  Child: {child.name} (active={child.gameObject.activeSelf})");
        }

        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("=== Player Prefab Fixed ===");
    }
}
