using UnityEngine;
using UnityEditor;

/// <summary>
/// One-time project setup: creates tags, layers, and physics materials.
/// Run from menu: Street Hoops > Project Setup (Run First!)
/// </summary>
public class ProjectSetup
{
    [MenuItem("Street Hoops/Project Setup (Run First!)")]
    public static void Setup()
    {
        SetupTags();
        SetupLayers();
        CreatePhysicsMaterials();
        SetupPhysicsCollisionMatrix();
        Debug.Log("Project setup complete! Tags, layers, and physics materials created.");
    }

    static void SetupTags()
    {
        string[] tags = {
            "ScoreTriggerTop",
            "ScoreTriggerBottom",
            "Ball",
            "Player",
            "Court",
            "Fence"
        };

        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");

        foreach (string tag in tags)
        {
            bool found = false;
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
                {
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
                tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
                Debug.Log("Added tag: " + tag);
            }
        }

        tagManager.ApplyModifiedProperties();
    }

    static void SetupLayers()
    {
        // Unity reserves layers 0-7. We use 8+ for custom layers.
        string[] layerNames = {
            "Players",    // layer 8
            "Ball",       // layer 9
            "Court",      // layer 10
            "Walls",      // layer 11
        };

        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layersProp = tagManager.FindProperty("layers");

        for (int i = 0; i < layerNames.Length; i++)
        {
            int layerIndex = 8 + i;
            SerializedProperty layer = layersProp.GetArrayElementAtIndex(layerIndex);
            if (string.IsNullOrEmpty(layer.stringValue))
            {
                layer.stringValue = layerNames[i];
                Debug.Log("Set layer " + layerIndex + " to: " + layerNames[i]);
            }
        }

        tagManager.ApplyModifiedProperties();
    }

    static void CreatePhysicsMaterials()
    {
        string dir = "Assets/Materials";
        if (!System.IO.Directory.Exists(dir))
            System.IO.Directory.CreateDirectory(dir);

        // Rim — high bounciness, some friction
        CreatePhysicMaterial("Rim_Bounce", 0.75f, 0.3f, PhysicsMaterialCombine.Maximum);

        // Backboard — medium bounciness
        CreatePhysicMaterial("Backboard_Bounce", 0.5f, 0.4f, PhysicsMaterialCombine.Average);

        // Court/Ground — low bounciness
        CreatePhysicMaterial("Court_Ground", 0.4f, 0.6f, PhysicsMaterialCombine.Average);

        // Fence/Walls — low bounciness, ball stays in play
        CreatePhysicMaterial("Fence_Bounce", 0.3f, 0.5f, PhysicsMaterialCombine.Average);

        // Ball — the ball's own physics material
        CreatePhysicMaterial("Ball_Physics", 0.6f, 0.5f, PhysicsMaterialCombine.Average);

        AssetDatabase.Refresh();
    }

    static void CreatePhysicMaterial(string name, float bounciness, float friction, PhysicsMaterialCombine combine)
    {
        string path = "Assets/Materials/" + name + ".physicMaterial";
        if (AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path) != null)
            return; // already exists

        PhysicsMaterial mat = new PhysicsMaterial(name);
        mat.bounciness = bounciness;
        mat.dynamicFriction = friction;
        mat.staticFriction = friction;
        mat.bounceCombine = combine;
        mat.frictionCombine = PhysicsMaterialCombine.Average;

        AssetDatabase.CreateAsset(mat, path);
        Debug.Log("Created physics material: " + name);
    }

    static void SetupPhysicsCollisionMatrix()
    {
        // Ball (9) collides with everything
        // Players (8) collide with Court (10), Walls (11), and Ball (9) but not other players aggressively
        // This can be fine-tuned later
        Debug.Log("Physics collision matrix: configure manually in Edit > Project Settings > Physics if needed.");
    }
}
