using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

/// <summary>
/// Creates an Animator Controller with Idle/Jog/Sprint/Jump states
/// using clips from PlayerAnimations.fbx, and configures the player prefab.
/// </summary>
public class AnimatorSetup
{
    [MenuItem("Street Hoops/Setup Player Animator")]
    public static void SetupAnimator()
    {
        // Step 1: Configure FBX import to extract clips properly
        ConfigureFBXImport();

        // Step 2: Create Animator Controller
        var controller = CreateAnimatorController();

        // Step 3: Wire up the Player prefab
        WireUpPrefab(controller);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("=== Player Animator Setup Complete ===");
    }

    static void ConfigureFBXImport()
    {
        string fbxPath = "Assets/Models/Characters/PlayerAnimations.fbx";
        var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null)
        {
            Debug.LogWarning("PlayerAnimations.fbx not found at " + fbxPath);
            return;
        }

        // Set to Generic animation type
        importer.animationType = ModelImporterAnimationType.Generic;

        // Define clip ranges with loop settings
        var clips = new ModelImporterClipAnimation[]
        {
            MakeClip("Idle", 0, 46, true),     // Idle_5 ~0.77s at 60fps
            MakeClip("Jog", 0, 28, true),      // Walking ~0.47s
            MakeClip("Sprint", 0, 112, true),   // RunFast ~1.87s
            MakeClip("Jump", 0, 62, false),     // Jump
        };

        // Only set clips if not already configured
        if (importer.clipAnimations == null || importer.clipAnimations.Length == 0)
        {
            // Don't override existing clips - the FBX already has auto-detected takes
        }

        importer.SaveAndReimport();
        Debug.Log("FBX import configured");
    }

    static ModelImporterClipAnimation MakeClip(string name, int start, int end, bool loop)
    {
        return new ModelImporterClipAnimation
        {
            name = name,
            takeName = "mixamo.com", // common default take name
            firstFrame = start,
            lastFrame = end,
            loopTime = loop,
            loopPose = loop,
            lockRootRotation = true,
            lockRootHeightY = true,
            keepOriginalPositionY = true,
        };
    }

    static AnimatorController CreateAnimatorController()
    {
        string controllerPath = "Assets/Animations/Controllers/PlayerAnimator.controller";
        EnsureDirectory("Assets/Animations/Controllers");

        // Check if already exists
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (existing != null)
        {
            Debug.Log("Animator Controller already exists, updating...");
            return existing;
        }

        var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        // Add parameters
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsSprinting", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsJumping", AnimatorControllerParameterType.Bool);

        // Get the root state machine
        var rootStateMachine = controller.layers[0].stateMachine;

        // Load animation clips from FBX
        string animFBX = "Assets/Models/Characters/PlayerAnimations.fbx";
        AnimationClip idleClip = FindClip(animFBX, "Idle_5");
        AnimationClip jogClip = FindClip(animFBX, "Walking");
        AnimationClip sprintClip = FindClip(animFBX, "RunFast");
        AnimationClip jumpClip = FindClip(animFBX, "Jump");

        // Fallback: try alternate names
        if (jogClip == null) jogClip = FindClip(animFBX, "Walking_frame_rate_60");
        if (sprintClip == null) sprintClip = FindClip(animFBX, "RunFast_frame_rate_60");
        if (idleClip == null) idleClip = FindClip(animFBX, "Idle_5_frame_rate_60");
        if (jumpClip == null) jumpClip = FindClip(animFBX, "Jump_with_Arms_Open_frame_rate_60");

        // Create states
        var idleState = rootStateMachine.AddState("Idle", new Vector3(200, 0, 0));
        var jogState = rootStateMachine.AddState("Jog", new Vector3(450, 0, 0));
        var sprintState = rootStateMachine.AddState("Sprint", new Vector3(450, -80, 0));
        var jumpState = rootStateMachine.AddState("Jump", new Vector3(200, -160, 0));

        if (idleClip != null) idleState.motion = idleClip;
        if (jogClip != null) jogState.motion = jogClip;
        if (sprintClip != null) sprintState.motion = sprintClip;
        if (jumpClip != null) jumpState.motion = jumpClip;

        // Set default state
        rootStateMachine.defaultState = idleState;

        // === TRANSITIONS ===

        // Idle -> Jog (when moving, not sprinting)
        var idleToJog = idleState.AddTransition(jogState);
        idleToJog.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        idleToJog.AddCondition(AnimatorConditionMode.IfNot, 0, "IsSprinting");
        idleToJog.hasExitTime = false;
        idleToJog.duration = 0.15f;

        // Idle -> Sprint (when moving + sprinting)
        var idleToSprint = idleState.AddTransition(sprintState);
        idleToSprint.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        idleToSprint.AddCondition(AnimatorConditionMode.If, 0, "IsSprinting");
        idleToSprint.hasExitTime = false;
        idleToSprint.duration = 0.15f;

        // Jog -> Idle (when stopped)
        var jogToIdle = jogState.AddTransition(idleState);
        jogToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        jogToIdle.hasExitTime = false;
        jogToIdle.duration = 0.2f;

        // Jog -> Sprint (when K pressed while jogging)
        var jogToSprint = jogState.AddTransition(sprintState);
        jogToSprint.AddCondition(AnimatorConditionMode.If, 0, "IsSprinting");
        jogToSprint.hasExitTime = false;
        jogToSprint.duration = 0.1f;  // fast transition for responsive feel

        // Sprint -> Jog (when K released while moving)
        var sprintToJog = sprintState.AddTransition(jogState);
        sprintToJog.AddCondition(AnimatorConditionMode.IfNot, 0, "IsSprinting");
        sprintToJog.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        sprintToJog.hasExitTime = false;
        sprintToJog.duration = 0.15f;

        // Sprint -> Idle (when stopped)
        var sprintToIdle = sprintState.AddTransition(idleState);
        sprintToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        sprintToIdle.hasExitTime = false;
        sprintToIdle.duration = 0.2f;

        // Any State -> Jump (when jumping)
        var anyToJump = rootStateMachine.AddAnyStateTransition(jumpState);
        anyToJump.AddCondition(AnimatorConditionMode.If, 0, "IsJumping");
        anyToJump.hasExitTime = false;
        anyToJump.duration = 0.05f;  // snappy jump start
        anyToJump.canTransitionToSelf = false;

        // Jump -> Idle (when grounded again)
        var jumpToIdle = jumpState.AddTransition(idleState);
        jumpToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsJumping");
        jumpToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        jumpToIdle.hasExitTime = false;
        jumpToIdle.duration = 0.15f;

        // Jump -> Jog (when landing while moving)
        var jumpToJog = jumpState.AddTransition(jogState);
        jumpToJog.AddCondition(AnimatorConditionMode.IfNot, 0, "IsJumping");
        jumpToJog.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        jumpToJog.hasExitTime = false;
        jumpToJog.duration = 0.15f;

        Debug.Log($"Animator Controller created with clips: Idle={idleClip != null}, Jog={jogClip != null}, Sprint={sprintClip != null}, Jump={jumpClip != null}");
        return controller;
    }

    static AnimationClip FindClip(string fbxPath, string nameContains)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        foreach (var asset in assets)
        {
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                if (clip.name.Contains(nameContains))
                    return clip;
            }
        }
        return null;
    }

    static void WireUpPrefab(AnimatorController controller)
    {
        string prefabPath = "Assets/Prefabs/Characters/Player.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("Player prefab not found at " + prefabPath);
            return;
        }

        // Open prefab for editing
        var prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);

        // Add Animator on the prefab root (not ModelRoot — it's a primitive placeholder)
        Animator animator = prefabRoot.GetComponent<Animator>();
        if (animator == null)
            animator = prefabRoot.AddComponent<Animator>();

        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false; // we handle movement in code

        // Save prefab
        PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);

        Debug.Log("Player prefab wired with Animator Controller");
    }

    static void EnsureDirectory(string path)
    {
        if (!System.IO.Directory.Exists(path))
            System.IO.Directory.CreateDirectory(path);
    }
}
