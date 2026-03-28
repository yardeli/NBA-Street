using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

/// <summary>
/// Switches all character FBX files to Humanoid animation type
/// so Unity can retarget animations between different skeletons.
/// </summary>
public class FixHumanoid
{
    [MenuItem("Street Hoops/Fix All Animations (Humanoid Retarget)")]
    public static void Fix()
    {
        // Step 1: Set PlayerModel to Humanoid (creates the source avatar)
        SetToHumanoid("Assets/Models/Characters/PlayerModel.fbx", null);
        Avatar modelAvatar = FindAvatar("Assets/Models/Characters/PlayerModel.fbx");
        Debug.Log($"PlayerModel avatar: {(modelAvatar != null ? modelAvatar.name : "NULL")} isHuman={modelAvatar?.isHuman}");

        // Step 2: Set PlayerAnimations to Humanoid with same avatar
        SetToHumanoid("Assets/Models/Characters/PlayerAnimations.fbx", modelAvatar);

        // Step 3: Set Dunk and JumpShot to Humanoid
        SetToHumanoid("Assets/Animations/Clips/Dunk1.fbx", null); // let it create its own since skeleton differs
        SetToHumanoid("Assets/Animations/Clips/JumpShot.fbx", null);

        // Step 4: Rebuild the Animator Controller with humanoid clips
        RebuildController();

        // Step 5: Fix Player prefab Animator
        FixPrefab();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("=== Humanoid Retarget Complete ===");
    }

    static void SetToHumanoid(string path, Avatar sourceAvatar)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) { Debug.LogWarning($"Not found: {path}"); return; }

        importer.animationType = ModelImporterAnimationType.Human;
        importer.importAnimation = true;

        if (sourceAvatar != null)
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = sourceAvatar;
        }
        else
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }

        importer.SaveAndReimport();
        Debug.Log($"Set {path} to Humanoid");
    }

    static void RebuildController()
    {
        string controllerPath = "Assets/Animations/Controllers/PlayerAnimator.controller";

        // Delete existing and recreate
        if (System.IO.File.Exists(controllerPath))
            AssetDatabase.DeleteAsset(controllerPath);

        var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        // Parameters
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsSprinting", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsJumping", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsDunking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsShooting", AnimatorControllerParameterType.Bool);

        var sm = controller.layers[0].stateMachine;

        // Load clips
        var idleClip = FindClip("Assets/Models/Characters/PlayerAnimations.fbx", "Idle");
        var jogClip = FindClip("Assets/Models/Characters/PlayerAnimations.fbx", "Walking");
        var sprintClip = FindClip("Assets/Models/Characters/PlayerAnimations.fbx", "RunFast");
        var jumpClip = FindClip("Assets/Models/Characters/PlayerAnimations.fbx", "Jump");
        var dunkClip = FindClip("Assets/Animations/Clips/Dunk1.fbx", null);
        var shotClip = FindClip("Assets/Animations/Clips/JumpShot.fbx", null);

        Debug.Log($"Clips: Idle={idleClip!=null} Jog={jogClip!=null} Sprint={sprintClip!=null} Jump={jumpClip!=null} Dunk={dunkClip!=null} Shot={shotClip!=null}");

        // States
        var idleState = sm.AddState("Idle", new Vector3(200, 0, 0));
        var jogState = sm.AddState("Jog", new Vector3(450, 0, 0));
        var sprintState = sm.AddState("Sprint", new Vector3(450, -80, 0));
        var jumpState = sm.AddState("Jump", new Vector3(200, -160, 0));
        var dunkState = sm.AddState("Dunk", new Vector3(450, -160, 0));
        var shotState = sm.AddState("JumpShot", new Vector3(650, -80, 0));

        if (idleClip != null) idleState.motion = idleClip;
        if (jogClip != null) jogState.motion = jogClip;
        if (sprintClip != null) sprintState.motion = sprintClip;
        if (jumpClip != null) jumpState.motion = jumpClip;
        if (dunkClip != null) dunkState.motion = dunkClip;
        if (shotClip != null) shotState.motion = shotClip;

        sm.defaultState = idleState;

        // === TRANSITIONS ===

        // Idle -> Jog
        var t = idleState.AddTransition(jogState);
        t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "IsSprinting");
        t.hasExitTime = false; t.duration = 0.15f;

        // Idle -> Sprint
        t = idleState.AddTransition(sprintState);
        t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        t.AddCondition(AnimatorConditionMode.If, 0, "IsSprinting");
        t.hasExitTime = false; t.duration = 0.15f;

        // Jog -> Idle
        t = jogState.AddTransition(idleState);
        t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        t.hasExitTime = false; t.duration = 0.2f;

        // Jog -> Sprint
        t = jogState.AddTransition(sprintState);
        t.AddCondition(AnimatorConditionMode.If, 0, "IsSprinting");
        t.hasExitTime = false; t.duration = 0.1f;

        // Sprint -> Jog
        t = sprintState.AddTransition(jogState);
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "IsSprinting");
        t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        t.hasExitTime = false; t.duration = 0.15f;

        // Sprint -> Idle
        t = sprintState.AddTransition(idleState);
        t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        t.hasExitTime = false; t.duration = 0.2f;

        // Any -> Jump
        var at = sm.AddAnyStateTransition(jumpState);
        at.AddCondition(AnimatorConditionMode.If, 0, "IsJumping");
        at.hasExitTime = false; at.duration = 0.05f; at.canTransitionToSelf = false;

        // Jump -> Idle
        t = jumpState.AddTransition(idleState);
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "IsJumping");
        t.hasExitTime = false; t.duration = 0.15f;

        // Any -> Dunk
        at = sm.AddAnyStateTransition(dunkState);
        at.AddCondition(AnimatorConditionMode.If, 0, "IsDunking");
        at.hasExitTime = false; at.duration = 0.1f; at.canTransitionToSelf = false;

        // Dunk -> Idle (after playing)
        t = dunkState.AddTransition(idleState);
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDunking");
        t.hasExitTime = true; t.exitTime = 0.85f; t.duration = 0.15f;

        // Any -> JumpShot
        at = sm.AddAnyStateTransition(shotState);
        at.AddCondition(AnimatorConditionMode.If, 0, "IsShooting");
        at.hasExitTime = false; at.duration = 0.1f; at.canTransitionToSelf = false;

        // JumpShot -> Idle
        t = shotState.AddTransition(idleState);
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "IsShooting");
        t.hasExitTime = true; t.exitTime = 0.9f; t.duration = 0.1f;

        EditorUtility.SetDirty(controller);
        Debug.Log("Animator Controller rebuilt with all states");
    }

    static void FixPrefab()
    {
        string prefabPath = "Assets/Prefabs/Characters/Player.prefab";
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Animations/Controllers/PlayerAnimator.controller");
        Avatar avatar = FindAvatar("Assets/Models/Characters/PlayerModel.fbx");

        var root = PrefabUtility.LoadPrefabContents(prefabPath);

        // Find animator on CharacterModel or wherever it is
        Animator animator = root.GetComponentInChildren<Animator>(true);
        if (animator == null)
            animator = root.AddComponent<Animator>();

        if (controller != null) animator.runtimeAnimatorController = controller;
        if (avatar != null) animator.avatar = avatar;
        animator.applyRootMotion = false;

        Debug.Log($"Prefab Animator on '{animator.gameObject.name}': avatar={avatar?.name} isHuman={avatar?.isHuman}");

        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        PrefabUtility.UnloadPrefabContents(root);
    }

    static Avatar FindAvatar(string path)
    {
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            if (asset is Avatar a) return a;
        return null;
    }

    static AnimationClip FindClip(string path, string nameContains)
    {
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                if (nameContains == null || clip.name.Contains(nameContains))
                    return clip;
            }
        }
        return null;
    }
}
