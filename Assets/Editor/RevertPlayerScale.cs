using UnityEngine;
using UnityEditor;

public class RevertPlayerScale
{
    [MenuItem("Street Hoops/Revert Player Model Scale")]
    public static void Revert()
    {
        // Reset all FBX files back to globalScale 1
        string[] paths = {
            "Assets/Models/Characters/PlayerModel.fbx",
            "Assets/Models/Characters/PlayerAnimations.fbx",
            "Assets/Animations/Clips/Dunk1.fbx",
            "Assets/Animations/Clips/JumpShot.fbx"
        };

        foreach (string path in paths)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer != null)
            {
                importer.globalScale = 1f;
                importer.SaveAndReimport();
                Debug.Log($"Reset {path} globalScale to 1");
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log("=== Player Model Scale Reverted to Original ===");
    }
}
