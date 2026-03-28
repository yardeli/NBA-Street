using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

/// <summary>
/// Rebuilds the Player prefab from scratch using the PlayerModel.fbx.
/// Adds all required components and sets up the Animator.
/// </summary>
public class RebuildPlayerPrefab
{
    [MenuItem("Street Hoops/Rebuild Player Prefab")]
    public static void Rebuild()
    {
        string modelPath = "Assets/Models/Characters/PlayerModel.fbx";
        string prefabPath = "Assets/Prefabs/Characters/Player.prefab";
        string controllerPath = "Assets/Animations/Controllers/PlayerAnimator.controller";

        // Load the model
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (modelAsset == null)
        {
            Debug.LogError($"PlayerModel.fbx not found at {modelPath}!");
            return;
        }
        Debug.Log($"Model loaded: {modelAsset.name}, children: {modelAsset.transform.childCount}");

        // Load existing prefab to preserve references if possible
        GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        // Create the player root
        GameObject playerRoot = new GameObject("Player");

        // Add CharacterController
        var cc = playerRoot.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.5f;
        cc.center = new Vector3(0, 1f, 0);

        // Add PlayerController
        var pc = playerRoot.AddComponent<PlayerController>();

        // Add PlayerAnimator
        var pa = playerRoot.AddComponent<PlayerAnimator>();

        // Add AIController (will be removed for human player at runtime)
        playerRoot.AddComponent<AIController>();

        // Create ModelRoot container
        GameObject modelRoot = new GameObject("ModelRoot");
        modelRoot.transform.SetParent(playerRoot.transform, false);
        pa.modelRoot = modelRoot.transform;

        // Instantiate the character model as child of ModelRoot
        GameObject characterModel = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        characterModel.name = "CharacterModel";
        characterModel.transform.SetParent(modelRoot.transform, false);
        // Measure model bounds to find the correct Y offset so feet are at ground level
        GameObject tempModel = Object.Instantiate(modelAsset);
        Bounds bounds = new Bounds(tempModel.transform.position, Vector3.zero);
        foreach (var r in tempModel.GetComponentsInChildren<Renderer>())
            bounds.Encapsulate(r.bounds);
        float modelBottomY = bounds.min.y - tempModel.transform.position.y;
        Object.DestroyImmediate(tempModel);
        Debug.Log($"Model bottom offset: {modelBottomY:F2}, height: {bounds.size.y:F2}");

        // Offset model up so feet sit at y=0
        characterModel.transform.localPosition = new Vector3(0, -modelBottomY, 0);
        characterModel.transform.localRotation = Quaternion.identity;
        characterModel.transform.localScale = Vector3.one;

        // Set up Animator on CharacterModel
        Animator animator = characterModel.GetComponent<Animator>();
        if (animator == null)
            animator = characterModel.AddComponent<Animator>();

        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
        if (controller != null)
            animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        // Try to find and assign bones for PlayerAnimator
        AssignBones(pa, characterModel.transform);

        // Create BallHoldPoint
        GameObject ballHold = new GameObject("BallHoldPoint");
        ballHold.transform.SetParent(playerRoot.transform, false);
        ballHold.transform.localPosition = new Vector3(0.4f, 0.8f, 0.3f);
        pc.ballHoldPoint = ballHold.transform;

        // Create ShootPoint
        GameObject shootPoint = new GameObject("ShootPoint");
        shootPoint.transform.SetParent(playerRoot.transform, false);
        shootPoint.transform.localPosition = new Vector3(0.3f, 2.0f, 0.3f);
        pc.shootPoint = shootPoint.transform;

        // Create BallPickupTrigger
        GameObject pickupTrigger = new GameObject("BallPickupTrigger");
        pickupTrigger.transform.SetParent(playerRoot.transform, false);
        var trigCol = pickupTrigger.AddComponent<SphereCollider>();
        trigCol.isTrigger = true;
        trigCol.radius = 1.5f;
        trigCol.center = new Vector3(0, 1f, 0);

        // Create PlayerIndicator
        GameObject indicator = GameObject.CreatePrimitive(PrimitiveType.Quad);
        indicator.name = "PlayerIndicator";
        indicator.transform.SetParent(playerRoot.transform, false);
        indicator.transform.localPosition = new Vector3(0, 0.05f, 0);
        indicator.transform.localRotation = Quaternion.Euler(90, 0, 0);
        indicator.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
        var indCollider = indicator.GetComponent<Collider>();
        if (indCollider != null) Object.DestroyImmediate(indCollider);

        // Set references
        pc.modelRoot = modelRoot.transform;
        pa.modelRoot = modelRoot.transform;

        // Save as prefab
        PrefabUtility.SaveAsPrefabAsset(playerRoot, prefabPath);
        Object.DestroyImmediate(playerRoot);

        Debug.Log("=== Player Prefab Rebuilt Successfully ===");
        Debug.Log("Model, Animator, CharacterController, and all components set up.");
    }

    static void AssignBones(PlayerAnimator pa, Transform modelRoot)
    {
        // Try to find common bone names
        string[] headNames = { "Head", "head", "head_JNT" };
        string[] spineNames = { "Spine", "spine", "Spine01", "spine_JNT" };
        string[] lArmNames = { "LeftArm", "l_arm", "LeftForeArm", "l_arm_JNT" };
        string[] rArmNames = { "RightArm", "r_arm", "RightForeArm", "r_arm_JNT" };
        string[] lLegNames = { "LeftLeg", "l_leg", "LeftUpLeg", "l_leg_JNT" };
        string[] rLegNames = { "RightLeg", "r_leg", "RightUpLeg", "r_leg_JNT" };

        pa.headTransform = FindBone(modelRoot, headNames);
        pa.bodyTransform = FindBone(modelRoot, spineNames);
        pa.leftArm = FindBone(modelRoot, lArmNames);
        pa.rightArm = FindBone(modelRoot, rArmNames);
        pa.leftLeg = FindBone(modelRoot, lLegNames);
        pa.rightLeg = FindBone(modelRoot, rLegNames);

        Debug.Log($"Bones found - Head:{pa.headTransform != null} Body:{pa.bodyTransform != null} LArm:{pa.leftArm != null} RArm:{pa.rightArm != null} LLeg:{pa.leftLeg != null} RLeg:{pa.rightLeg != null}");
    }

    static Transform FindBone(Transform root, string[] names)
    {
        foreach (string name in names)
        {
            Transform found = FindDeep(root, name);
            if (found != null) return found;
        }
        return null;
    }

    static Transform FindDeep(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform child in parent)
        {
            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
