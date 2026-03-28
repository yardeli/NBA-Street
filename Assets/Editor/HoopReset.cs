using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Hides all FBX hoops in Court_Real and recreates original primitive hoops.
/// Only 2 baskets on the court.
/// </summary>
public class HoopReset
{
    [MenuItem("Street Hoops/Reset Hoops (Original Style)")]
    public static void ResetHoops()
    {
        // Step 1: Disable ALL FBX hoops inside Court_Real
        GameObject courtReal = GameObject.Find("Court_Real");
        if (courtReal != null)
        {
            DisableAllHoops(courtReal.transform);
        }

        // Step 2: Delete any existing primitive hoops
        DestroyIfExists("Hoop_Left");
        DestroyIfExists("Hoop_Right");

        // Step 3: Recreate primitive hoops
        GameObject hoopLeft = CreatePrimitiveHoop("Hoop_Left", new Vector3(-13f, 0f, 0f), true);
        GameObject hoopRight = CreatePrimitiveHoop("Hoop_Right", new Vector3(13f, 0f, 0f), false);

        // Step 4: Wire up GameManager and ScoringManager
        GameManager gm = Object.FindAnyObjectByType<GameManager>();
        if (gm != null)
        {
            gm.leftBasket = hoopLeft.transform;
            gm.rightBasket = hoopRight.transform;
            EditorUtility.SetDirty(gm);
        }

        ScoringManager sm = Object.FindAnyObjectByType<ScoringManager>();
        if (sm != null)
        {
            sm.leftBasket = hoopLeft.transform;
            sm.rightBasket = hoopRight.transform;
            EditorUtility.SetDirty(sm);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("=== Hoops Reset Complete — 2 primitive hoops, FBX hoops hidden ===");
    }

    static void DisableAllHoops(Transform root)
    {
        int disabled = 0;
        DisableHoopsRecursive(root, ref disabled);
        Debug.Log($"Disabled {disabled} FBX hoop objects in Court_Real");
    }

    static void DisableHoopsRecursive(Transform t, ref int count)
    {
        string n = t.name.ToLower();
        if (n.Contains("basketballhoop") || n.Contains("basketball_hoop") ||
            n.Contains("basketballcircle") || n.Contains("basketballpart") ||
            n.Contains("basketballhoopbody") || n.Contains("hoop_2") ||
            (n == "hoop" && t.parent != null && t.parent.name.ToLower().Contains("basketball")))
        {
            t.gameObject.SetActive(false);
            count++;
            return; // don't recurse into disabled children
        }

        foreach (Transform child in t)
            DisableHoopsRecursive(child, ref count);
    }

    static void DestroyIfExists(string name)
    {
        GameObject obj = GameObject.Find(name);
        if (obj != null)
        {
            Object.DestroyImmediate(obj);
            Debug.Log($"Deleted existing {name}");
        }
    }

    static GameObject CreatePrimitiveHoop(string name, Vector3 position, bool facingRight)
    {
        GameObject hoop = new GameObject(name);
        hoop.transform.position = position;

        float rimHeight = 3.05f;
        float poleHeight = rimHeight;
        float facing = facingRight ? 1f : -1f;

        // Pole
        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Pole";
        pole.transform.SetParent(hoop.transform);
        pole.transform.localPosition = new Vector3(0f, poleHeight / 2f, 0f);
        pole.transform.localScale = new Vector3(0.15f, poleHeight / 2f, 0.15f);
        SetColor(pole, new Color(0.4f, 0.4f, 0.42f));

        // Backboard
        GameObject backboard = GameObject.CreatePrimitive(PrimitiveType.Cube);
        backboard.name = "Backboard";
        backboard.transform.SetParent(hoop.transform);
        backboard.transform.localPosition = new Vector3(facing * 0.05f, rimHeight + 0.4f, 0f);
        backboard.transform.localScale = new Vector3(0.08f, 0.9f, 1.2f);
        SetColor(backboard, new Color(0.9f, 0.9f, 0.9f));

        // Rim
        GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rim.name = "Rim";
        rim.transform.SetParent(hoop.transform);
        rim.transform.localPosition = new Vector3(facing * 0.5f, rimHeight, 0f);
        rim.transform.localScale = new Vector3(0.45f, 0.02f, 0.45f);
        rim.transform.localRotation = Quaternion.identity;
        SetColor(rim, new Color(0.9f, 0.3f, 0.1f)); // orange rim

        // Add physics material to rim
        var rimCollider = rim.GetComponent<Collider>();
        if (rimCollider != null)
        {
            var rimPhysMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/Materials/Rim_Bounce.physicMaterial");
            if (rimPhysMat != null) rimCollider.sharedMaterial = rimPhysMat;
        }

        // Net (simple cylinder, thin)
        GameObject net = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        net.name = "Net";
        net.transform.SetParent(hoop.transform);
        net.transform.localPosition = new Vector3(facing * 0.5f, rimHeight - 0.3f, 0f);
        net.transform.localScale = new Vector3(0.35f, 0.3f, 0.35f);
        SetColor(net, new Color(0.95f, 0.95f, 0.9f, 0.7f));
        // Remove collider from net
        var netCollider = net.GetComponent<Collider>();
        if (netCollider != null) Object.DestroyImmediate(netCollider);

        // Score trigger - top (just above rim)
        GameObject trigTop = new GameObject("ScoreTrigger_Top");
        trigTop.transform.SetParent(hoop.transform);
        trigTop.transform.localPosition = new Vector3(facing * 0.5f, rimHeight + 0.05f, 0f);
        var topCol = trigTop.AddComponent<SphereCollider>();
        topCol.radius = 0.2f;
        topCol.isTrigger = true;
        var topBT = trigTop.AddComponent<BasketTrigger>();
        topBT.triggerType = "ScoreTriggerTop";

        // Score trigger - bottom (below net)
        GameObject trigBot = new GameObject("ScoreTrigger_Bottom");
        trigBot.transform.SetParent(hoop.transform);
        trigBot.transform.localPosition = new Vector3(facing * 0.5f, rimHeight - 0.4f, 0f);
        var botCol = trigBot.AddComponent<SphereCollider>();
        botCol.radius = 0.2f;
        botCol.isTrigger = true;
        var botBT = trigBot.AddComponent<BasketTrigger>();
        botBT.triggerType = "ScoreTriggerBottom";

        Debug.Log($"Created {name} at {position}");
        return hoop;
    }

    static void SetColor(GameObject obj, Color color)
    {
        var renderer = obj.GetComponent<Renderer>();
        if (renderer != null)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.SetColor("_Color", color);
            renderer.sharedMaterial = mat;
        }
    }
}
