using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

/// <summary>
/// Fixes the Animator on the Player prefab:
/// - Configures the FBX model import to generate an Avatar
/// - Assigns the Avatar to the Animator
/// - Ensures Animator is correctly placed in the hierarchy
/// </summary>
public class FixAnimator
{
    [MenuItem("Street Hoops/Fix Player Animations")]
    public static void Fix()
    {
        // Step 1: Configure both FBX files to create avatars
        ConfigureFBX("Assets/Models/Characters/PlayerModel.fbx", true);
        ConfigureFBX("Assets/Models/Characters/PlayerAnimations.fbx", false);

        // Step 2: Load the avatar from PlayerModel
        Avatar avatar = FindAvatar("Assets/Models/Characters/PlayerModel.fbx");
        if (avatar == null)
        {
            // Try PlayerAnimations
            avatar = FindAvatar("Assets/Models/Characters/PlayerAnimations.fbx");
        }
        Debug.Log($"Avatar found: {avatar != null} ({(avatar != null ? avatar.name : "none")})");

        // Step 3: Load the Animator Controller
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Animations/Controllers/PlayerAnimator.controller");
        Debug.Log($"Controller found: {controller != null}");

        // Step 4: Fix the Player prefab
        string prefabPath = "Assets/Prefabs/Characters/Player.prefab";
        var prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);

        // Find or add Animator - should be on the object that has the skeleton
        // Check if ModelRoot has a skeleton (child bones)
        Transform modelRoot = prefabRoot.transform.Find("ModelRoot");
        Animator animator = null;

        // Check if any child has bones/skeleton
        Transform skeletonRoot = FindSkeletonRoot(prefabRoot.transform);
        if (skeletonRoot != null)
        {
            Debug.Log($"Found skeleton root: {skeletonRoot.name}");
            animator = skeletonRoot.GetComponent<Animator>();
            if (animator == null)
                animator = skeletonRoot.gameObject.AddComponent<Animator>();

            // Remove Animator from prefab root if it's there (wrong place)
            Animator rootAnimator = prefabRoot.GetComponent<Animator>();
            if (rootAnimator != null && rootAnimator != animator)
                Object.DestroyImmediate(rootAnimator);
        }
        else
        {
            // No skeleton found - put Animator on root
            Debug.Log("No skeleton found, using Animator on root");
            animator = prefabRoot.GetComponent<Animator>();
            if (animator == null)
                animator = prefabRoot.AddComponent<Animator>();
        }

        // Assign avatar and controller
        if (avatar != null)
            animator.avatar = avatar;
        if (controller != null)
            animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        // Log the final setup
        Debug.Log($"Animator on: {animator.gameObject.name}, Avatar: {animator.avatar != null}, Controller: {animator.runtimeAnimatorController != null}");

        // List all children to help debug hierarchy
        Debug.Log("=== Player prefab hierarchy ===");
        LogHierarchy(prefabRoot.transform, 0);

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);

        Debug.Log("=== Fix Player Animations Complete ===");
    }

    static void ConfigureFBX(string path, bool createAvatar)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) return;

        bool changed = false;

        // Ensure animation type is Generic
        if (importer.animationType != ModelImporterAnimationType.Generic)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            changed = true;
        }

        // Create avatar from this model
        if (createAvatar && importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            changed = true;
        }

        // For animation FBX, copy avatar from model FBX
        if (!createAvatar)
        {
            Avatar srcAvatar = FindAvatar("Assets/Models/Characters/PlayerModel.fbx");
            if (srcAvatar != null && importer.avatarSetup != ModelImporterAvatarSetup.CopyFromOther)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = srcAvatar;
                changed = true;
            }
        }

        // Enable animation import
        if (!importer.importAnimation)
        {
            importer.importAnimation = true;
            changed = true;
        }

        if (changed)
        {
            importer.SaveAndReimport();
            Debug.Log($"Configured FBX: {path} (createAvatar={createAvatar})");
        }
    }

    static Avatar FindAvatar(string fbxPath)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        foreach (var asset in assets)
        {
            if (asset is Avatar a)
                return a;
        }
        return null;
    }

    static Transform FindSkeletonRoot(Transform root)
    {
        // Look for common skeleton root names
        string[] boneNames = { "Armature", "Root", "Hips", "Skeleton", "root", "mixamorig" };
        foreach (string name in boneNames)
        {
            Transform found = FindDeep(root, name);
            if (found != null) return found.parent ?? found; // return parent of bone root
        }

        // Check for any child with many sub-children (likely a skeleton)
        foreach (Transform child in root)
        {
            if (CountDescendants(child) > 10)
                return child;
        }

        return null;
    }

    static Transform FindDeep(Transform parent, string nameContains)
    {
        if (parent.name.Contains(nameContains)) return parent;
        foreach (Transform child in parent)
        {
            Transform found = FindDeep(child, nameContains);
            if (found != null) return found;
        }
        return null;
    }

    static int CountDescendants(Transform t)
    {
        int count = t.childCount;
        foreach (Transform child in t)
            count += CountDescendants(child);
        return count;
    }

    static void LogHierarchy(Transform t, int depth)
    {
        string indent = new string(' ', depth * 2);
        int childCount = CountDescendants(t);
        string components = "";
        var comps = t.GetComponents<Component>();
        foreach (var c in comps)
        {
            if (c != null && !(c is Transform))
                components += c.GetType().Name + ", ";
        }
        Debug.Log($"{indent}{t.name} [{childCount} descendants] {components}");

        // Only log first 2 levels deep to avoid spam
        if (depth < 2)
        {
            foreach (Transform child in t)
                LogHierarchy(child, depth + 1);
        }
    }
}
