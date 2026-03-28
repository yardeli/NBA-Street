using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Replaces primitive hoops with properly scaled FBX hoops from Court_Real.
/// Transfers score trigger colliders to the FBX hoops.
/// </summary>
public class HoopSetup
{
    [MenuItem("Street Hoops/Fix Hoops (Scale FBX + Remove Primitives)")]
    public static void FixHoops()
    {
        // Find Court_Real
        GameObject courtReal = GameObject.Find("Court_Real");
        if (courtReal == null)
        {
            Debug.LogError("Court_Real not found in scene!");
            return;
        }

        // Find FBX hoops inside Court_Real
        Transform fbxHoop1 = FindDeep(courtReal.transform, "BasketballHoop");
        Transform fbxHoop2 = FindDeep(courtReal.transform, "BasketballHoop_1");

        if (fbxHoop1 == null || fbxHoop2 == null)
        {
            Debug.LogError("Could not find BasketballHoop / BasketballHoop_1 in Court_Real!");
            return;
        }

        Debug.Log($"Found FBX hoops: {fbxHoop1.name} at {fbxHoop1.position}, {fbxHoop2.name} at {fbxHoop2.position}");
        Debug.Log($"FBX hoop lossy scale: {fbxHoop1.lossyScale}");

        // Scale down the FBX hoops — they need to be about 40% of current size
        // The hoops inherit Court_Real's scale (0.583). We scale them down locally.
        float scaleDown = 0.4f;
        fbxHoop1.localScale = Vector3.one * scaleDown;
        fbxHoop2.localScale = Vector3.one * scaleDown;
        Debug.Log($"Scaled FBX hoops to {scaleDown}x (lossy: {fbxHoop1.lossyScale})");

        // Find primitive hoops
        GameObject primHoopLeft = GameObject.Find("Hoop_Left");
        GameObject primHoopRight = GameObject.Find("Hoop_Right");

        // Before deleting primitives, transfer the score triggers to FBX hoops
        if (primHoopLeft != null)
        {
            TransferScoreTriggers(primHoopLeft, fbxHoop1, courtReal.transform);
            Debug.Log("Transferred score triggers from Hoop_Left to BasketballHoop");
        }
        if (primHoopRight != null)
        {
            TransferScoreTriggers(primHoopRight, fbxHoop2, courtReal.transform);
            Debug.Log("Transferred score triggers from Hoop_Right to BasketballHoop_1");
        }

        // Update GameManager references to point to FBX hoops
        GameManager gm = Object.FindAnyObjectByType<GameManager>();
        if (gm != null)
        {
            gm.leftBasket = fbxHoop1;
            gm.rightBasket = fbxHoop2;
            EditorUtility.SetDirty(gm);
            Debug.Log("Updated GameManager basket references");
        }

        ScoringManager sm = Object.FindAnyObjectByType<ScoringManager>();
        if (sm != null)
        {
            sm.leftBasket = fbxHoop1;
            sm.rightBasket = fbxHoop2;
            EditorUtility.SetDirty(sm);
            Debug.Log("Updated ScoringManager basket references");
        }

        // Delete primitive hoops
        if (primHoopLeft != null)
        {
            Object.DestroyImmediate(primHoopLeft);
            Debug.Log("Deleted primitive Hoop_Left");
        }
        if (primHoopRight != null)
        {
            Object.DestroyImmediate(primHoopRight);
            Debug.Log("Deleted primitive Hoop_Right");
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("=== Hoop Setup Complete ===");
    }

    static void TransferScoreTriggers(GameObject sourceHoop, Transform targetHoop, Transform courtParent)
    {
        // Find the score triggers on the primitive hoop
        Transform topTrigger = sourceHoop.transform.Find("ScoreTrigger_Top");
        Transform botTrigger = sourceHoop.transform.Find("ScoreTrigger_Bottom");

        if (topTrigger != null)
        {
            // Create new trigger at the FBX hoop position
            // The rim on FBX hoops is roughly at the top of the hoop
            // Find the rim/circle child of the FBX hoop for positioning
            Transform rimRef = FindDeep(targetHoop, "Hoop") ?? FindDeep(targetHoop, "Hoop_2") ?? FindDeep(targetHoop, "BasketballCircle") ?? FindDeep(targetHoop, "BasketballCircle_2");

            Vector3 rimPos = rimRef != null ? rimRef.position : targetHoop.position + Vector3.up * 3.05f;

            // Create top trigger
            GameObject newTop = new GameObject("ScoreTrigger_Top");
            newTop.transform.SetParent(targetHoop, false);
            newTop.transform.position = rimPos + Vector3.up * 0.1f;
            var topCol = newTop.AddComponent<SphereCollider>();
            topCol.radius = 0.3f;
            topCol.isTrigger = true;

            // Copy BasketTrigger component
            var srcBT = topTrigger.GetComponent<BasketTrigger>();
            if (srcBT != null)
            {
                var bt = newTop.AddComponent<BasketTrigger>();
                bt.triggerType = "ScoreTriggerTop";
            }
        }

        if (botTrigger != null)
        {
            Transform rimRef = FindDeep(targetHoop, "Hoop") ?? FindDeep(targetHoop, "Hoop_2") ?? FindDeep(targetHoop, "BasketballCircle") ?? FindDeep(targetHoop, "BasketballCircle_2");
            Vector3 rimPos = rimRef != null ? rimRef.position : targetHoop.position + Vector3.up * 3.05f;

            GameObject newBot = new GameObject("ScoreTrigger_Bottom");
            newBot.transform.SetParent(targetHoop, false);
            newBot.transform.position = rimPos - Vector3.up * 0.3f;
            var botCol = newBot.AddComponent<SphereCollider>();
            botCol.radius = 0.3f;
            botCol.isTrigger = true;

            var srcBT = botTrigger.GetComponent<BasketTrigger>();
            if (srcBT != null)
            {
                var bt = newBot.AddComponent<BasketTrigger>();
                bt.triggerType = "ScoreTriggerBottom";
            }
        }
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
