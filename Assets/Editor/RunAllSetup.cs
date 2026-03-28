using UnityEngine;
using UnityEditor;

/// <summary>
/// Batch-mode entry point that runs all three setup steps in order.
/// Called via: Unity.exe -batchmode -executeMethod RunAllSetup.Execute
/// </summary>
public class RunAllSetup
{
    [MenuItem("Street Hoops/Run ALL Setup (Batch)")]
    public static void Execute()
    {
        Debug.Log("========== STEP 1/3: Project Setup ==========");
        ProjectSetup.Setup();

        Debug.Log("========== STEP 2/3: Main Court Setup ==========");
        MainCourtSetup.SetupMainCourt();

        Debug.Log("========== STEP 3/3: Full Game Setup ==========");
        // Run FullGameSetup without the dialog (batch mode has no UI)
        RunFullSetupBatch();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("========== ALL SETUP COMPLETE ==========");
    }

    static void RunFullSetupBatch()
    {
        // Same as FullGameSetup.RunFullSetup() but without the confirmation dialog
        var setupType = typeof(FullGameSetup);

        // Use reflection to call private static methods, or just inline the calls
        // Since FullGameSetup methods are private, we'll call via the public menu method path
        // But we need to skip the dialog. Let's just call the steps directly.

        // Step 1: Create player stat presets
        InvokePrivateStatic(setupType, "CreatePlayerStatPresets");

        // Step 2: Create trick definitions
        InvokePrivateStatic(setupType, "CreateTrickDefinitions");

        // Step 3: Create player prefab
        InvokePrivateStatic(setupType, "CreatePlayerPrefab");

        // Step 4: Create ball prefab
        InvokePrivateStatic(setupType, "CreateBallPrefab");

        // Step 5: Create trick popup prefab
        InvokePrivateStatic(setupType, "CreateTrickPopupPrefab");

        // Step 6: Setup main court scene with all systems
        InvokePrivateStatic(setupType, "SetupMainCourtScene");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static void InvokePrivateStatic(System.Type type, string methodName)
    {
        var method = type.GetMethod(methodName,
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        if (method != null)
        {
            Debug.Log($"Running: {type.Name}.{methodName}()");
            method.Invoke(null, null);
        }
        else
        {
            Debug.LogError($"Method not found: {type.Name}.{methodName}");
        }
    }
}
