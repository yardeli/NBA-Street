using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

/// <summary>
/// Imports Dunk and JumpShot animations, configures them, and adds states
/// to the PlayerAnimator controller.
/// Dunk: sprint + shoot near basket
/// JumpShot: shoot from range
/// </summary>
public class DunkAnimSetup
{
    [MenuItem("Street Hoops/Setup Dunk and JumpShot Animations")]
    public static void Setup()
    {
        // Load avatar
        Avatar srcAvatar = FindAvatar("Assets/Models/Characters/PlayerModel.fbx");

        // Configure and load both FBX clips
        AnimationClip dunkClip = ConfigureAndLoadClip("Assets/Animations/Clips/Dunk1.fbx", srcAvatar, false);
        AnimationClip jumpShotClip = ConfigureAndLoadClip("Assets/Animations/Clips/JumpShot.fbx", srcAvatar, false);

        if (dunkClip != null)
            Debug.Log($"Dunk clip: {dunkClip.name}, length: {dunkClip.length}s");
        else
            Debug.LogWarning("No dunk clip found!");

        if (jumpShotClip != null)
            Debug.Log($"JumpShot clip: {jumpShotClip.name}, length: {jumpShotClip.length}s");
        else
            Debug.LogWarning("No jumpshot clip found!");

        // Load Animator Controller
        string controllerPath = "Assets/Animations/Controllers/PlayerAnimator.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
        {
            Debug.LogError("PlayerAnimator.controller not found!");
            return;
        }

        var rootSM = controller.layers[0].stateMachine;

        // Add parameters if missing
        AddParamIfMissing(controller, "IsDunking", AnimatorControllerParameterType.Bool);
        AddParamIfMissing(controller, "IsShooting", AnimatorControllerParameterType.Bool);

        // === DUNK STATE ===
        if (dunkClip != null)
        {
            AnimatorState dunkState = FindOrCreateState(rootSM, "Dunk", new Vector3(450, -160, 0), dunkClip);

            // Clear existing transitions to this state from AnyState
            // (we'll recreate them)
            RemoveAnyStateTransitionsTo(rootSM, dunkState);

            // AnyState -> Dunk
            var anyToDunk = rootSM.AddAnyStateTransition(dunkState);
            anyToDunk.AddCondition(AnimatorConditionMode.If, 0, "IsDunking");
            anyToDunk.hasExitTime = false;
            anyToDunk.duration = 0.1f;
            anyToDunk.canTransitionToSelf = false;

            // Dunk -> Idle (after animation plays)
            if (!HasTransitionTo(dunkState, "Idle"))
            {
                var idle = FindState(rootSM, "Idle");
                if (idle != null)
                {
                    var dunkToIdle = dunkState.AddTransition(idle);
                    dunkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDunking");
                    dunkToIdle.hasExitTime = true;
                    dunkToIdle.exitTime = 0.85f;
                    dunkToIdle.duration = 0.15f;
                }
            }

            Debug.Log("Dunk state configured");
        }

        // === JUMPSHOT STATE ===
        if (jumpShotClip != null)
        {
            AnimatorState shotState = FindOrCreateState(rootSM, "JumpShot", new Vector3(650, -80, 0), jumpShotClip);

            RemoveAnyStateTransitionsTo(rootSM, shotState);

            // AnyState -> JumpShot
            var anyToShot = rootSM.AddAnyStateTransition(shotState);
            anyToShot.AddCondition(AnimatorConditionMode.If, 0, "IsShooting");
            anyToShot.hasExitTime = false;
            anyToShot.duration = 0.1f;
            anyToShot.canTransitionToSelf = false;

            // JumpShot -> Idle
            if (!HasTransitionTo(shotState, "Idle"))
            {
                var idle = FindState(rootSM, "Idle");
                if (idle != null)
                {
                    var shotToIdle = shotState.AddTransition(idle);
                    shotToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsShooting");
                    shotToIdle.hasExitTime = true;
                    shotToIdle.exitTime = 0.9f;
                    shotToIdle.duration = 0.1f;
                }
            }

            Debug.Log("JumpShot state configured");
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("=== Dunk & JumpShot Animation Setup Complete ===");
    }

    static AnimationClip ConfigureAndLoadClip(string fbxPath, Avatar srcAvatar, bool loop)
    {
        var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null) return null;

        bool changed = false;
        if (importer.animationType != ModelImporterAnimationType.Generic)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            changed = true;
        }
        if (srcAvatar != null && importer.avatarSetup != ModelImporterAvatarSetup.CopyFromOther)
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = srcAvatar;
            changed = true;
        }
        if (!importer.importAnimation)
        {
            importer.importAnimation = true;
            changed = true;
        }
        if (changed)
            importer.SaveAndReimport();

        // Find the clip
        var assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        foreach (var asset in assets)
        {
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                // Set loop
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                if (settings.loopTime != loop)
                {
                    settings.loopTime = loop;
                    AnimationUtility.SetAnimationClipSettings(clip, settings);
                }
                return clip;
            }
        }
        return null;
    }

    static void AddParamIfMissing(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        foreach (var param in controller.parameters)
        {
            if (param.name == name) return;
        }
        controller.AddParameter(name, type);
    }

    static AnimatorState FindOrCreateState(AnimatorStateMachine sm, string name, Vector3 position, AnimationClip clip)
    {
        foreach (var s in sm.states)
        {
            if (s.state.name == name)
            {
                s.state.motion = clip;
                return s.state;
            }
        }
        var state = sm.AddState(name, position);
        state.motion = clip;
        return state;
    }

    static AnimatorState FindState(AnimatorStateMachine sm, string name)
    {
        foreach (var s in sm.states)
        {
            if (s.state.name == name) return s.state;
        }
        return sm.defaultState;
    }

    static bool HasTransitionTo(AnimatorState fromState, string targetName)
    {
        foreach (var t in fromState.transitions)
        {
            if (t.destinationState != null && t.destinationState.name == targetName) return true;
        }
        return false;
    }

    static void RemoveAnyStateTransitionsTo(AnimatorStateMachine sm, AnimatorState target)
    {
        var transitions = sm.anyStateTransitions;
        var keep = new System.Collections.Generic.List<AnimatorStateTransition>();
        foreach (var t in transitions)
        {
            if (t.destinationState != target)
                keep.Add(t);
        }
        sm.anyStateTransitions = keep.ToArray();
    }

    static Avatar FindAvatar(string fbxPath)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        foreach (var asset in assets)
        {
            if (asset is Avatar a) return a;
        }
        return null;
    }
}
