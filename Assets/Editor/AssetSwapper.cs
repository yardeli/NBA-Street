using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Swaps placeholder primitives with real 3D models (basketball, court, player).
/// Sizes models correctly for gameplay.
/// Run from: Street Hoops > Swap In Real Assets
/// </summary>
public class AssetSwapper
{
    // Asset paths
    const string BASKETBALL_FBX = "Assets/Models/Environment/basketball.fbx";
    const string COURT_FBX = "Assets/Models/Environment/BasketballCourt.fbx";
    const string PLAYER_FBX = "Assets/Models/Characters/PlayerModel.fbx";
    const string PLAYER_ANIMS_FBX = "Assets/Models/Characters/PlayerAnimations.fbx";
    const string PLAYER_NORMAL = "Assets/Models/Characters/PlayerNormalMap.png";

    [MenuItem("Street Hoops/Swap In Real Assets")]
    public static void SwapAssets()
    {
        // Open MainCourt scene
        string scenePath = "Assets/Scenes/MainCourt.unity";
        if (System.IO.File.Exists(scenePath))
            EditorSceneManager.OpenScene(scenePath);

        // Step 1: Measure imported models to determine correct scale
        Debug.Log("=== ASSET SWAP: Starting ===");

        SwapCourt();
        SwapBasketball();
        SwapPlayerPrefab();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("=== ASSET SWAP: Complete! ===");
    }

    // ─────────────────────────────────────────────
    // COURT — replace the Court_Floor primitive with the real court model
    // ─────────────────────────────────────────────
    static void SwapCourt()
    {
        GameObject courtFbx = AssetDatabase.LoadAssetAtPath<GameObject>(COURT_FBX);
        if (courtFbx == null)
        {
            Debug.LogError("Court FBX not found at " + COURT_FBX);
            return;
        }

        // Measure the court model's bounds
        Bounds bounds = GetModelBounds(courtFbx);
        Debug.Log($"Court model bounds: size={bounds.size}, center={bounds.center}");

        // Our court should be 28m x 15m. Calculate scale needed.
        // The FBX may be in cm, inches, or arbitrary units.
        float targetLength = 28f; // x-axis (length of court)
        float targetWidth = 15f;  // z-axis (width of court)

        // Determine which axis is longest in the model (that's the court length)
        float modelLength = Mathf.Max(bounds.size.x, bounds.size.z);
        float modelWidth = Mathf.Min(bounds.size.x, bounds.size.z);

        // If model is extremely large or small, it's probably in different units
        float scale;
        if (modelLength > 100f)
        {
            // Likely in centimeters — convert to meters
            scale = targetLength / modelLength;
        }
        else if (modelLength < 1f)
        {
            // Likely in some small unit
            scale = targetLength / modelLength;
        }
        else
        {
            // Assume already roughly in meters
            scale = targetLength / modelLength;
        }

        Debug.Log($"Court scale factor: {scale} (model length: {modelLength}, target: {targetLength})");

        // Remove old court floor and court lines
        DestroyByName("Court_Floor");
        DestroyByName("Court_Lines");

        // Instantiate the real court
        GameObject courtInstance = (GameObject)PrefabUtility.InstantiatePrefab(courtFbx);
        courtInstance.name = "Court_Real";
        courtInstance.transform.position = Vector3.zero;
        courtInstance.transform.localScale = Vector3.one * scale;

        // Center it: the model's center might not be at origin
        // Recalculate bounds after scaling
        Bounds scaledBounds = GetWorldBounds(courtInstance);
        Vector3 offset = -scaledBounds.center;
        offset.y = -scaledBounds.min.y; // sit on ground plane
        courtInstance.transform.position = offset;

        // Make it static for batching
        SetStaticRecursive(courtInstance);

        // Add a box collider for the floor if there isn't one
        if (courtInstance.GetComponentInChildren<Collider>() == null)
        {
            // Add a flat box collider at floor level
            GameObject floorCollider = new GameObject("CourtFloorCollider");
            floorCollider.transform.SetParent(courtInstance.transform, false);
            BoxCollider bc = floorCollider.AddComponent<BoxCollider>();
            Bounds wb = GetWorldBounds(courtInstance);
            bc.center = courtInstance.transform.InverseTransformPoint(wb.center);
            bc.center = new Vector3(bc.center.x, wb.min.y, bc.center.z);
            bc.size = new Vector3(wb.size.x / scale, 0.1f, wb.size.z / scale);
        }

        Debug.Log("Court swapped successfully");
    }

    // ─────────────────────────────────────────────
    // BASKETBALL — update the ball prefab to use the real model
    // ─────────────────────────────────────────────
    static void SwapBasketball()
    {
        GameObject ballFbx = AssetDatabase.LoadAssetAtPath<GameObject>(BASKETBALL_FBX);
        if (ballFbx == null)
        {
            Debug.LogError("Basketball FBX not found at " + BASKETBALL_FBX);
            return;
        }

        Bounds bounds = GetModelBounds(ballFbx);
        Debug.Log($"Basketball model bounds: size={bounds.size}");

        // A real basketball is ~0.24m diameter
        float targetDiameter = 0.24f;
        float modelDiameter = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        float scale = targetDiameter / modelDiameter;

        Debug.Log($"Basketball scale factor: {scale} (model diameter: {modelDiameter}, target: {targetDiameter})");

        // Update the Basketball prefab
        string prefabPath = "Assets/Prefabs/Characters/Basketball.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogError("Basketball prefab not found");
            return;
        }

        // Open prefab for editing
        string assetPath = AssetDatabase.GetAssetPath(prefab);
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(assetPath);

        // Remove the old sphere mesh renderer (keep collider and scripts)
        MeshFilter oldMF = prefabRoot.GetComponent<MeshFilter>();
        MeshRenderer oldMR = prefabRoot.GetComponent<MeshRenderer>();
        if (oldMF != null) Object.DestroyImmediate(oldMF);
        if (oldMR != null) Object.DestroyImmediate(oldMR);

        // Add the real model as a child
        GameObject ballVisual = (GameObject)PrefabUtility.InstantiatePrefab(ballFbx);
        ballVisual.name = "BallModel";
        ballVisual.transform.SetParent(prefabRoot.transform, false);
        ballVisual.transform.localPosition = Vector3.zero;
        ballVisual.transform.localScale = Vector3.one * scale;

        // Center the model on the collider
        Bounds visualBounds = GetLocalBounds(ballVisual);
        ballVisual.transform.localPosition = -visualBounds.center * scale;

        // Update the sphere collider to match
        SphereCollider sc = prefabRoot.GetComponent<SphereCollider>();
        if (sc != null)
        {
            sc.radius = targetDiameter / 2f;
            sc.center = Vector3.zero;
        }

        // Update the prefab scale (it was 0.24 for the primitive sphere)
        prefabRoot.transform.localScale = Vector3.one;

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, assetPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);

        Debug.Log("Basketball prefab updated with real model");
    }

    // ─────────────────────────────────────────────
    // PLAYER — update the player prefab's ModelRoot with the real character
    // ─────────────────────────────────────────────
    static void SwapPlayerPrefab()
    {
        GameObject playerFbx = AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_FBX);
        if (playerFbx == null)
        {
            Debug.LogError("Player FBX not found at " + PLAYER_FBX);
            return;
        }

        Bounds bounds = GetModelBounds(playerFbx);
        Debug.Log($"Player model bounds: size={bounds.size}, center={bounds.center}");

        // Target player height ~1.9m (average baller)
        float targetHeight = 1.9f;
        float modelHeight = bounds.size.y;
        float scale = targetHeight / modelHeight;

        Debug.Log($"Player scale factor: {scale} (model height: {modelHeight}, target: {targetHeight})");

        // Update the Player prefab
        string prefabPath = "Assets/Prefabs/Characters/Player.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogError("Player prefab not found");
            return;
        }

        string assetPath = AssetDatabase.GetAssetPath(prefab);
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(assetPath);

        // Find ModelRoot and remove all old placeholder children
        Transform modelRoot = prefabRoot.transform.Find("ModelRoot");
        if (modelRoot == null)
        {
            Debug.LogError("ModelRoot not found in Player prefab");
            PrefabUtility.UnloadPrefabContents(prefabRoot);
            return;
        }

        // Destroy all old primitive children (Body, Head, Arms, Legs, Shorts)
        for (int i = modelRoot.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(modelRoot.GetChild(i).gameObject);
        }

        // Add the real player model as child of ModelRoot
        GameObject playerVisual = (GameObject)PrefabUtility.InstantiatePrefab(playerFbx);
        playerVisual.name = "CharacterModel";
        playerVisual.transform.SetParent(modelRoot, false);
        playerVisual.transform.localScale = Vector3.one * scale;

        // Measure world bounds AFTER parenting and scaling to get accurate feet position
        GameObject tempInstance = Object.Instantiate(playerFbx);
        tempInstance.transform.localScale = Vector3.one * scale;
        Bounds worldBounds = GetWorldBounds(tempInstance);
        Object.DestroyImmediate(tempInstance);

        // Offset so the model's lowest point sits at y=0 (feet on ground)
        float feetOffset = -worldBounds.min.y;
        playerVisual.transform.localPosition = new Vector3(0, feetOffset, 0);
        Debug.Log($"Player feet offset: {feetOffset} (bounds min.y={worldBounds.min.y}, max.y={worldBounds.max.y})");

        // Update PlayerAnimator references (clear old ones since primitives are gone)
        PlayerAnimator pa = prefabRoot.GetComponent<PlayerAnimator>();
        if (pa != null)
        {
            pa.modelRoot = modelRoot;
            // Clear old primitive references — the procedural anims won't apply to the real model
            // but the script won't error since it null-checks
            pa.bodyTransform = null;
            pa.headTransform = null;
            pa.leftArm = null;
            pa.rightArm = null;
            pa.leftLeg = null;
            pa.rightLeg = null;

            // Try to find bones in the imported model for animation
            // Common bone names in humanoid rigs
            Transform[] allTransforms = playerVisual.GetComponentsInChildren<Transform>();
            foreach (var t in allTransforms)
            {
                string name = t.name.ToLower();
                if (name.Contains("head") && pa.headTransform == null)
                    pa.headTransform = t;
                else if ((name.Contains("spine") || name.Contains("chest")) && pa.bodyTransform == null)
                    pa.bodyTransform = t;
                else if (name.Contains("left") && (name.Contains("arm") || name.Contains("shoulder") || name.Contains("upperarm")) && pa.leftArm == null)
                    pa.leftArm = t;
                else if (name.Contains("right") && (name.Contains("arm") || name.Contains("shoulder") || name.Contains("upperarm")) && pa.rightArm == null)
                    pa.rightArm = t;
                else if (name.Contains("left") && (name.Contains("leg") || name.Contains("thigh") || name.Contains("upleg")) && pa.leftLeg == null)
                    pa.leftLeg = t;
                else if (name.Contains("right") && (name.Contains("leg") || name.Contains("thigh") || name.Contains("upleg")) && pa.rightLeg == null)
                    pa.rightLeg = t;
            }

            Debug.Log($"Bone mapping: head={pa.headTransform?.name}, body={pa.bodyTransform?.name}, " +
                      $"lArm={pa.leftArm?.name}, rArm={pa.rightArm?.name}, lLeg={pa.leftLeg?.name}, rLeg={pa.rightLeg?.name}");
        }

        // Update CharacterController to match new model
        CharacterController cc = prefabRoot.GetComponent<CharacterController>();
        if (cc != null)
        {
            float actualHeight = worldBounds.size.y;
            cc.height = actualHeight;
            cc.center = new Vector3(0, actualHeight / 2f + feetOffset, 0);
            cc.radius = Mathf.Min(0.3f, actualHeight * 0.15f);
            cc.skinWidth = 0.02f;
            Debug.Log($"CharacterController: height={cc.height}, center={cc.center}, radius={cc.radius}");
        }

        // Update ball hold point position relative to new model
        Transform holdPoint = prefabRoot.transform.Find("BallHoldPoint");
        if (holdPoint != null)
            holdPoint.localPosition = new Vector3(0.45f, 0.8f, 0.3f);

        Transform shootPoint = prefabRoot.transform.Find("ShootPoint");
        if (shootPoint != null)
            shootPoint.localPosition = new Vector3(0.2f, targetHeight + 0.1f, 0.3f);

        // Apply normal map texture if available
        Texture2D normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(PLAYER_NORMAL);
        if (normalMap != null)
        {
            // Set texture import settings for normal map
            TextureImporter importer = AssetImporter.GetAtPath(PLAYER_NORMAL) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }

            // Apply to all renderers on the model
            Renderer[] renderers = playerVisual.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                foreach (var mat in r.sharedMaterials)
                {
                    if (mat != null && mat.HasProperty("_BumpMap"))
                    {
                        mat.SetTexture("_BumpMap", normalMap);
                        mat.EnableKeyword("_NORMALMAP");
                    }
                }
            }
        }

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, assetPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);

        Debug.Log("Player prefab updated with real character model");
    }

    // ─── UTILITY METHODS ───

    /// <summary>
    /// Get bounds of a model prefab/FBX in its local space before instantiation.
    /// </summary>
    static Bounds GetModelBounds(GameObject model)
    {
        // Temporarily instantiate to measure
        GameObject temp = Object.Instantiate(model);
        temp.transform.position = Vector3.zero;
        temp.transform.rotation = Quaternion.identity;
        temp.transform.localScale = Vector3.one;

        Bounds bounds = GetWorldBounds(temp);
        Object.DestroyImmediate(temp);
        return bounds;
    }

    /// <summary>
    /// Get world-space bounds encompassing all renderers in a hierarchy.
    /// </summary>
    static Bounds GetWorldBounds(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            MeshFilter[] filters = obj.GetComponentsInChildren<MeshFilter>();
            if (filters.Length > 0 && filters[0].sharedMesh != null)
                return filters[0].sharedMesh.bounds;
            return new Bounds(obj.transform.position, Vector3.one);
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return bounds;
    }

    /// <summary>
    /// Get local-space bounds of a model.
    /// </summary>
    static Bounds GetLocalBounds(GameObject obj)
    {
        MeshFilter[] filters = obj.GetComponentsInChildren<MeshFilter>();
        SkinnedMeshRenderer[] skinned = obj.GetComponentsInChildren<SkinnedMeshRenderer>();

        Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
        bool initialized = false;

        foreach (var mf in filters)
        {
            if (mf.sharedMesh == null) continue;
            if (!initialized) { bounds = mf.sharedMesh.bounds; initialized = true; }
            else bounds.Encapsulate(mf.sharedMesh.bounds);
        }

        foreach (var smr in skinned)
        {
            if (smr.sharedMesh == null) continue;
            if (!initialized) { bounds = smr.sharedMesh.bounds; initialized = true; }
            else bounds.Encapsulate(smr.sharedMesh.bounds);
        }

        return bounds;
    }

    static void DestroyByName(string name)
    {
        GameObject obj = GameObject.Find(name);
        if (obj != null)
        {
            Debug.Log($"Removing old: {name}");
            Object.DestroyImmediate(obj);
        }
    }

    static void SetStaticRecursive(GameObject obj)
    {
        obj.isStatic = true;
        foreach (Transform child in obj.transform)
            SetStaticRecursive(child.gameObject);
    }
}
