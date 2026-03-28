using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class AnimationHelper
{
    [MenuItem("Street Hoops/List FBX Animations")]
    public static void ListFBXAnimations()
    {
        Debug.Log("=== FBX Animation List ===");

        // First FBX file
        string firstFbxPath = "Assets/Models/Characters/PlayerAnimations.fbx";
        Debug.Log($"\n--- Animations from {firstFbxPath} ---");
        ListAnimationsFromFBX(firstFbxPath);

        // Second FBX file
        string secondFbxPath = "Assets/Models/Characters/PlayerModel.fbx";
        Debug.Log($"\n--- Animations from {secondFbxPath} ---");
        ListAnimationsFromFBX(secondFbxPath);

        Debug.Log("\n=== End of FBX Animation List ===");
    }

    private static void ListAnimationsFromFBX(string fbxPath)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);

        if (assets == null || assets.Length == 0)
        {
            Debug.LogWarning($"No assets found at path: {fbxPath}");
            return;
        }

        List<AnimationClip> animationClips = new List<AnimationClip>();

        // Collect all AnimationClips from the FBX
        foreach (Object asset in assets)
        {
            AnimationClip clip = asset as AnimationClip;
            if (clip != null)
            {
                animationClips.Add(clip);
            }
        }

        if (animationClips.Count == 0)
        {
            Debug.Log($"No AnimationClips found in {fbxPath}");
            return;
        }

        Debug.Log($"Found {animationClips.Count} AnimationClip(s) in {fbxPath}:");

        // Log details for each clip
        foreach (AnimationClip clip in animationClips)
        {
            string loopsInfo = clip.isLooping ? "Yes" : "No";
            Debug.Log($"  - Name: {clip.name}, Length: {clip.length:F3}s, Loops: {loopsInfo}");
        }
    }
}
