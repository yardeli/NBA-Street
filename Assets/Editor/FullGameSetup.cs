using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Complete game setup — creates all prefabs, ScriptableObjects, HUD, and wires
/// the MainCourt scene into a fully playable 3v3 game.
/// Run from: Street Hoops > Full Game Setup (after Project Setup + Main Court)
/// </summary>
public class FullGameSetup : EditorWindow
{
    [MenuItem("Street Hoops/Full Game Setup")]
    public static void RunFullSetup()
    {
        if (!EditorUtility.DisplayDialog("Full Game Setup",
            "This will create:\n- 6 Player stat presets\n- 15 Trick definitions\n- Player prefab (placeholder model)\n- Ball prefab\n- HUD Canvas + all UI\n- Wire GameManager in MainCourt scene\n\nContinue?", "Yes", "Cancel"))
            return;

        CreatePlayerStatPresets();
        CreateTrickDefinitions();
        CreatePlayerPrefab();
        CreateBallPrefab();
        CreateTrickPopupPrefab();
        SetupMainCourtScene();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("=== FULL GAME SETUP COMPLETE ===");
        Debug.Log("Press Play to test the game!");
    }

    // ─────────────────────────────────────────────
    // PLAYER STAT PRESETS (6 players for 2 teams)
    // ─────────────────────────────────────────────
    static void CreatePlayerStatPresets()
    {
        string dir = "Assets/ScriptableObjects/PlayerStats";
        EnsureDirectory(dir);

        // Team Blue (0) — balanced, shooter, big man
        CreatePlayerStat(dir, "Flash", 9, 8, 6, 8, 4, 7, 9, 1.85f, PlayerBuild.Light, 1,
            new Color(0.2f, 0.4f, 0.9f), new Color(0.1f, 0.2f, 0.5f));
        CreatePlayerStat(dir, "Sniper", 6, 7, 10, 4, 5, 5, 6, 1.93f, PlayerBuild.Medium, 3,
            new Color(0.2f, 0.4f, 0.9f), new Color(0.1f, 0.2f, 0.5f));
        CreatePlayerStat(dir, "Tank", 4, 5, 5, 9, 8, 4, 5, 2.08f, PlayerBuild.Heavy, 15,
            new Color(0.2f, 0.4f, 0.9f), new Color(0.1f, 0.2f, 0.5f));

        // Team Red (1) — all-around, trick master, defender
        CreatePlayerStat(dir, "Blaze", 7, 7, 7, 7, 7, 7, 7, 1.96f, PlayerBuild.Medium, 23,
            new Color(0.9f, 0.2f, 0.2f), new Color(0.5f, 0.1f, 0.1f));
        CreatePlayerStat(dir, "Jester", 8, 10, 5, 6, 3, 8, 10, 1.80f, PlayerBuild.Light, 7,
            new Color(0.9f, 0.2f, 0.2f), new Color(0.5f, 0.1f, 0.1f));
        CreatePlayerStat(dir, "Wall", 5, 4, 6, 7, 10, 9, 3, 2.05f, PlayerBuild.Heavy, 24,
            new Color(0.9f, 0.2f, 0.2f), new Color(0.5f, 0.1f, 0.1f));

        Debug.Log("Created 6 player stat presets");
    }

    static void CreatePlayerStat(string dir, string name, float spd, float hdl, float sht,
        float dnk, float blk, float stl, float trk, float height, PlayerBuild build, int jersey,
        Color primary, Color secondary)
    {
        string path = $"{dir}/{name}.asset";
        PlayerStats stats = AssetDatabase.LoadAssetAtPath<PlayerStats>(path);
        if (stats == null)
        {
            stats = ScriptableObject.CreateInstance<PlayerStats>();
            AssetDatabase.CreateAsset(stats, path);
        }

        stats.playerName = name;
        stats.jerseyNumber = jersey;
        stats.speed = spd;
        stats.handling = hdl;
        stats.shooting = sht;
        stats.dunking = dnk;
        stats.blocking = blk;
        stats.stealing = stl;
        stats.trickiness = trk;
        stats.playerHeight = height;
        stats.playerBuild = build;
        stats.primaryColor = primary;
        stats.secondaryColor = secondary;

        EditorUtility.SetDirty(stats);
    }

    // ─────────────────────────────────────────────
    // TRICK DEFINITIONS (15 tricks)
    // ─────────────────────────────────────────────
    static void CreateTrickDefinitions()
    {
        string dir = "Assets/ScriptableObjects/TrickDefinitions";
        EnsureDirectory(dir);

        // Basic (TapTrick)
        CreateTrick(dir, "BasicCrossover", "Crossover", TrickType.Dribble, TrickInput.TapTrick, 500, 0.4f, 0.3f, true, 0.3f, 1f, "CROSSOVER", Color.white);
        CreateTrick(dir, "Hesitation", "Hesitation", TrickType.Dribble, TrickInput.TapTrick, 600, 0.35f, 0.3f, true, 0.3f, 2f, "HESITATION", Color.white);

        // Advanced (TurboTrick)
        CreateTrick(dir, "BehindTheBack", "Behind The Back", TrickType.Dribble, TrickInput.TurboTrick, 2000, 0.5f, 0.4f, true, 0.25f, 4f, "BEHIND THE BACK", Color.yellow);
        CreateTrick(dir, "ThroughTheLegs", "Through The Legs", TrickType.Dribble, TrickInput.TurboTrick, 2000, 0.5f, 0.4f, true, 0.25f, 4f, "THROUGH THE LEGS", Color.yellow);

        // Signature (TurboTrick + direction)
        CreateTrick(dir, "SpinMove", "Spin Move", TrickType.Dribble, TrickInput.TurboTrickLeft, 5000, 0.6f, 0.5f, true, 0.2f, 6f, "SPIN MOVE", new Color(1f, 0.6f, 0f));
        CreateTrick(dir, "Shamgod", "Shamgod", TrickType.Dribble, TrickInput.TurboTrickRight, 5000, 0.6f, 0.5f, true, 0.2f, 7f, "SHAMGOD", new Color(1f, 0.6f, 0f));
        CreateTrick(dir, "KillerCrossover", "Killer Crossover", TrickType.Dribble, TrickInput.TurboTrickBack, 5000, 0.55f, 0.5f, true, 0.2f, 5f, "KILLER CROSSOVER", new Color(1f, 0.6f, 0f));
        CreateTrick(dir, "StutterStep", "Stutter Step", TrickType.Dribble, TrickInput.TurboTrickForward, 3000, 0.45f, 0.4f, true, 0.25f, 3f, "STUTTER STEP", Color.yellow);

        // Dunk tricks
        CreateTrick(dir, "WindmillDunk", "Windmill Dunk", TrickType.Dunk, TrickInput.TurboTrickLeft, 8000, 1.2f, 0.8f, true, 0.15f, 7f, "WINDMILL!", new Color(1f, 0.3f, 0f));
        CreateTrick(dir, "TomahawkDunk", "Tomahawk Dunk", TrickType.Dunk, TrickInput.TurboTrickRight, 8000, 1.1f, 0.8f, true, 0.15f, 6f, "TOMAHAWK!", new Color(1f, 0.3f, 0f));
        CreateTrick(dir, "ReverseDunk", "Reverse Dunk", TrickType.Dunk, TrickInput.TurboTrickBack, 7000, 1.0f, 0.8f, true, 0.2f, 5f, "REVERSE!", new Color(1f, 0.3f, 0f));
        CreateTrick(dir, "360Dunk", "360 Dunk", TrickType.Dunk, TrickInput.TurboTrick, 10000, 1.3f, 1f, true, 0.1f, 8f, "360!!!", new Color(1f, 0.2f, 0f));

        // Special
        CreateTrick(dir, "OffTheHeezay", "Off The Heezay", TrickType.Special, TrickInput.SpecialInput, 10000, 0.8f, 1f, false, 0f, 5f, "OFF THE HEEZAY!", new Color(1f, 0f, 0.5f));
        CreateTrick(dir, "AlleyOopDunk", "Alley-Oop", TrickType.Pass, TrickInput.SpecialInput, 8000, 1.2f, 0.8f, true, 0.2f, 4f, "ALLEY-OOP!", new Color(0f, 1f, 0.5f));
        CreateTrick(dir, "NoLookPass", "No-Look Pass", TrickType.Pass, TrickInput.TurboTrick, 1500, 0.4f, 0.3f, false, 0f, 5f, "NO-LOOK PASS", Color.cyan);

        Debug.Log("Created 15 trick definitions");
    }

    static void CreateTrick(string dir, string fileName, string trickName, TrickType type,
        TrickInput input, int points, float duration, float cooldown, bool canCounter,
        float counterWindow, float minHandling, string displayName, Color color)
    {
        string path = $"{dir}/{fileName}.asset";
        TrickDefinition trick = AssetDatabase.LoadAssetAtPath<TrickDefinition>(path);
        if (trick == null)
        {
            trick = ScriptableObject.CreateInstance<TrickDefinition>();
            AssetDatabase.CreateAsset(trick, path);
        }

        trick.trickName = trickName;
        trick.trickType = type;
        trick.inputCombo = input;
        trick.trickPoints = points;
        trick.duration = duration;
        trick.cooldownTime = cooldown;
        trick.canBeCountered = canCounter;
        trick.counterWindow = counterWindow;
        trick.minHandlingRequired = minHandling;
        trick.displayName = displayName;
        trick.displayColor = color;

        EditorUtility.SetDirty(trick);
    }

    // ─────────────────────────────────────────────
    // PLAYER PREFAB (placeholder primitive-based model)
    // ─────────────────────────────────────────────
    static void CreatePlayerPrefab()
    {
        string prefabPath = "Assets/Prefabs/Characters/Player.prefab";

        // Root GameObject — all scripts go here
        GameObject root = new GameObject("Player");

        // CharacterController
        CharacterController cc = root.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0, 0.9f, 0);

        // PlayerController
        PlayerController pc = root.AddComponent<PlayerController>();

        // PlayerAnimator
        PlayerAnimator pa = root.AddComponent<PlayerAnimator>();

        // AIController (default — removed for human player at runtime)
        AIController ai = root.AddComponent<AIController>();

        // ── Visual Model (child that can be swapped) ──
        GameObject modelRoot = new GameObject("ModelRoot");
        modelRoot.transform.SetParent(root.transform);
        modelRoot.transform.localPosition = Vector3.zero;
        pc.modelRoot = modelRoot.transform;
        pa.modelRoot = modelRoot.transform;

        Material playerMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        playerMat.color = Color.gray;

        // Body (capsule)
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.transform.SetParent(modelRoot.transform);
        body.transform.localPosition = new Vector3(0, 0.9f, 0);
        body.transform.localScale = new Vector3(0.4f, 0.45f, 0.25f);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.GetComponent<Renderer>().sharedMaterial = playerMat;
        pa.bodyTransform = body.transform;

        // Head (sphere)
        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.SetParent(modelRoot.transform);
        head.transform.localPosition = new Vector3(0, 1.6f, 0);
        head.transform.localScale = new Vector3(0.28f, 0.28f, 0.28f);
        Object.DestroyImmediate(head.GetComponent<Collider>());

        Material skinMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        skinMat.color = new Color(0.7f, 0.5f, 0.35f);
        head.GetComponent<Renderer>().sharedMaterial = skinMat;
        pa.headTransform = head.transform;

        // Left Arm
        GameObject leftArm = GameObject.CreatePrimitive(PrimitiveType.Cube);
        leftArm.name = "LeftArm";
        leftArm.transform.SetParent(modelRoot.transform);
        leftArm.transform.localPosition = new Vector3(-0.35f, 1.15f, 0);
        leftArm.transform.localScale = new Vector3(0.12f, 0.55f, 0.12f);
        Object.DestroyImmediate(leftArm.GetComponent<Collider>());
        leftArm.GetComponent<Renderer>().sharedMaterial = skinMat;
        pa.leftArm = leftArm.transform;

        // Right Arm
        GameObject rightArm = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rightArm.name = "RightArm";
        rightArm.transform.SetParent(modelRoot.transform);
        rightArm.transform.localPosition = new Vector3(0.35f, 1.15f, 0);
        rightArm.transform.localScale = new Vector3(0.12f, 0.55f, 0.12f);
        Object.DestroyImmediate(rightArm.GetComponent<Collider>());
        rightArm.GetComponent<Renderer>().sharedMaterial = skinMat;
        pa.rightArm = rightArm.transform;

        // Left Leg
        GameObject leftLeg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        leftLeg.name = "LeftLeg";
        leftLeg.transform.SetParent(modelRoot.transform);
        leftLeg.transform.localPosition = new Vector3(-0.12f, 0.35f, 0);
        leftLeg.transform.localScale = new Vector3(0.14f, 0.7f, 0.14f);
        Object.DestroyImmediate(leftLeg.GetComponent<Collider>());
        leftLeg.GetComponent<Renderer>().sharedMaterial = playerMat;
        pa.leftLeg = leftLeg.transform;

        // Right Leg
        GameObject rightLeg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rightLeg.name = "RightLeg";
        rightLeg.transform.SetParent(modelRoot.transform);
        rightLeg.transform.localPosition = new Vector3(0.12f, 0.35f, 0);
        rightLeg.transform.localScale = new Vector3(0.14f, 0.7f, 0.14f);
        Object.DestroyImmediate(rightLeg.GetComponent<Collider>());
        rightLeg.GetComponent<Renderer>().sharedMaterial = playerMat;
        pa.rightLeg = rightLeg.transform;

        // Shorts (slightly wider box around waist)
        GameObject shorts = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shorts.name = "Shorts";
        shorts.transform.SetParent(modelRoot.transform);
        shorts.transform.localPosition = new Vector3(0, 0.65f, 0);
        shorts.transform.localScale = new Vector3(0.35f, 0.25f, 0.22f);
        Object.DestroyImmediate(shorts.GetComponent<Collider>());
        shorts.GetComponent<Renderer>().sharedMaterial = playerMat;

        // Ball hold point (right hand area)
        GameObject holdPoint = new GameObject("BallHoldPoint");
        holdPoint.transform.SetParent(root.transform);
        holdPoint.transform.localPosition = new Vector3(0.45f, 0.8f, 0.3f);
        pc.ballHoldPoint = holdPoint.transform;

        // Shoot point (above head)
        GameObject shootPoint = new GameObject("ShootPoint");
        shootPoint.transform.SetParent(root.transform);
        shootPoint.transform.localPosition = new Vector3(0.2f, 2f, 0.3f);
        pc.shootPoint = shootPoint.transform;

        // Ball pickup trigger
        GameObject pickupTrigger = new GameObject("BallPickupTrigger");
        pickupTrigger.transform.SetParent(root.transform);
        pickupTrigger.transform.localPosition = new Vector3(0, 0.5f, 0);
        SphereCollider pickupCol = pickupTrigger.AddComponent<SphereCollider>();
        pickupCol.isTrigger = true;
        pickupCol.radius = 0.8f;

        // Player indicator (small circle under feet)
        GameObject indicator = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        indicator.name = "PlayerIndicator";
        indicator.transform.SetParent(root.transform);
        indicator.transform.localPosition = new Vector3(0, 0.01f, 0);
        indicator.transform.localScale = new Vector3(0.6f, 0.01f, 0.6f);
        Object.DestroyImmediate(indicator.GetComponent<Collider>());
        Material indicatorMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        indicatorMat.color = new Color(0, 1, 0, 0.5f);
        indicator.GetComponent<Renderer>().sharedMaterial = indicatorMat;

        // Save as prefab
        EnsureDirectory("Assets/Prefabs/Characters");
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);

        Debug.Log("Created Player prefab at " + prefabPath);
    }

    // ─────────────────────────────────────────────
    // BALL PREFAB
    // ─────────────────────────────────────────────
    static void CreateBallPrefab()
    {
        string prefabPath = "Assets/Prefabs/Characters/Basketball.prefab";

        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Basketball";
        ball.transform.localScale = new Vector3(0.24f, 0.24f, 0.24f); // regulation size ~24cm

        // Material
        Material ballMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        ballMat.color = new Color(0.85f, 0.45f, 0.1f); // orange basketball
        ballMat.SetFloat("_Smoothness", 0.6f);
        ball.GetComponent<Renderer>().sharedMaterial = ballMat;

        // Rigidbody
        Rigidbody rb = ball.AddComponent<Rigidbody>();
        rb.mass = 0.62f; // regulation basketball ~620g
        rb.linearDamping = 0.2f;
        rb.angularDamping = 0.5f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        // Apply ball physics material if it exists
        PhysicsMaterial ballPhys = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/Materials/Ball_Physics.physicMaterial");
        if (ballPhys != null)
        {
            ball.GetComponent<SphereCollider>().material = ballPhys;
        }

        // BallController script
        ball.AddComponent<BallController>();

        // Trail Renderer
        GameObject trailObj = new GameObject("Trail");
        trailObj.transform.SetParent(ball.transform);
        trailObj.transform.localPosition = Vector3.zero;
        TrailRenderer trail = trailObj.AddComponent<TrailRenderer>();
        trail.time = 0.3f;
        trail.startWidth = 0.1f;
        trail.endWidth = 0f;
        trail.material = new Material(Shader.Find("Particles/Standard Unlit"));
        trail.startColor = new Color(1f, 0.6f, 0f, 0.5f);
        trail.endColor = new Color(1f, 0.6f, 0f, 0f);
        trail.emitting = false;

        ball.tag = "Ball";
        ball.layer = 9; // Ball layer

        // Save
        EnsureDirectory("Assets/Prefabs/Characters");
        PrefabUtility.SaveAsPrefabAsset(ball, prefabPath);
        Object.DestroyImmediate(ball);

        Debug.Log("Created Basketball prefab at " + prefabPath);
    }

    // ─────────────────────────────────────────────
    // TRICK POPUP PREFAB
    // ─────────────────────────────────────────────
    static void CreateTrickPopupPrefab()
    {
        string prefabPath = "Assets/Prefabs/TrickPopup.prefab";

        GameObject popup = new GameObject("TrickPopup");
        RectTransform rt = popup.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(400, 60);

        Text text = popup.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 28;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.yellow;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.raycastTarget = false;

        Outline outline = popup.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2, -2);

        popup.AddComponent<TrickPopup>();

        EnsureDirectory("Assets/Prefabs");
        PrefabUtility.SaveAsPrefabAsset(popup, prefabPath);
        Object.DestroyImmediate(popup);

        Debug.Log("Created TrickPopup prefab");
    }

    // ─────────────────────────────────────────────
    // SETUP MAIN COURT SCENE WITH ALL SYSTEMS
    // ─────────────────────────────────────────────
    static void SetupMainCourtScene()
    {
        // Open or create the MainCourt scene
        string scenePath = "Assets/Scenes/MainCourt.unity";
        if (System.IO.File.Exists(scenePath))
        {
            EditorSceneManager.OpenScene(scenePath);
        }
        else
        {
            // Run court setup first
            MainCourtSetup.SetupMainCourt();
        }

        // ── Game Manager ──
        GameObject gmObj = GameObject.Find("GameManager");
        if (gmObj == null)
        {
            gmObj = new GameObject("GameManager");
        }

        // Add all manager components
        GameManager gm = GetOrAdd<GameManager>(gmObj);
        ScoringManager sm = GetOrAdd<ScoringManager>(gmObj);
        TrickSystem ts = GetOrAdd<TrickSystem>(gmObj);
        GamebreakerMeter gbm = GetOrAdd<GamebreakerMeter>(gmObj);
        VFXManager vfx = GetOrAdd<VFXManager>(gmObj);

        // Audio Manager (separate so it persists via DontDestroyOnLoad)
        GameObject audioObj = GameObject.Find("AudioManager");
        if (audioObj == null)
        {
            audioObj = new GameObject("AudioManager");
            audioObj.AddComponent<AudioManager>();
        }

        // ── Load presets ──
        // Player stats
        PlayerStats flash = AssetDatabase.LoadAssetAtPath<PlayerStats>("Assets/ScriptableObjects/PlayerStats/Flash.asset");
        PlayerStats sniper = AssetDatabase.LoadAssetAtPath<PlayerStats>("Assets/ScriptableObjects/PlayerStats/Sniper.asset");
        PlayerStats tank = AssetDatabase.LoadAssetAtPath<PlayerStats>("Assets/ScriptableObjects/PlayerStats/Tank.asset");
        PlayerStats blaze = AssetDatabase.LoadAssetAtPath<PlayerStats>("Assets/ScriptableObjects/PlayerStats/Blaze.asset");
        PlayerStats jester = AssetDatabase.LoadAssetAtPath<PlayerStats>("Assets/ScriptableObjects/PlayerStats/Jester.asset");
        PlayerStats wall = AssetDatabase.LoadAssetAtPath<PlayerStats>("Assets/ScriptableObjects/PlayerStats/Wall.asset");

        gm.team0Roster = new List<PlayerStats> { flash, sniper, tank };
        gm.team1Roster = new List<PlayerStats> { blaze, jester, wall };

        // Player prefab
        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Player.prefab");
        gm.playerPrefab = playerPrefab;

        // Ball prefab
        GameObject ballPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Basketball.prefab");
        gm.ballPrefab = ballPrefab;

        // Load trick definitions into TrickSystem
        string trickDir = "Assets/ScriptableObjects/TrickDefinitions";
        string[] trickGuids = AssetDatabase.FindAssets("t:TrickDefinition", new[] { trickDir });
        ts.allTricks = new List<TrickDefinition>();
        foreach (string guid in trickGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TrickDefinition td = AssetDatabase.LoadAssetAtPath<TrickDefinition>(path);
            if (td != null) ts.allTricks.Add(td);
        }

        // ── Spawn Points ──
        GameObject spawnParent = new GameObject("SpawnPoints");

        // Team 0 spawns (left side of half court)
        Transform[] t0Spawns = new Transform[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject sp = new GameObject($"Team0_Spawn_{i}");
            sp.transform.parent = spawnParent.transform;
            sp.transform.position = new Vector3(-3f + i * 3f, 0f, -3f);
            t0Spawns[i] = sp.transform;
        }
        gm.team0SpawnPoints = t0Spawns;

        // Team 1 spawns (right side of half court)
        Transform[] t1Spawns = new Transform[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject sp = new GameObject($"Team1_Spawn_{i}");
            sp.transform.parent = spawnParent.transform;
            sp.transform.position = new Vector3(-3f + i * 3f, 0f, 3f);
            t1Spawns[i] = sp.transform;
        }
        gm.team1SpawnPoints = t1Spawns;

        // Half court point
        GameObject halfCourt = new GameObject("HalfCourtPoint");
        halfCourt.transform.parent = spawnParent.transform;
        halfCourt.transform.position = new Vector3(0f, 0.5f, 0f);
        gm.halfCourtPoint = halfCourt.transform;

        // Basket references
        GameObject leftHoop = GameObject.Find("Hoop_Left");
        GameObject rightHoop = GameObject.Find("Hoop_Right");
        if (leftHoop != null) gm.leftBasket = leftHoop.transform;
        if (rightHoop != null) gm.rightBasket = rightHoop.transform;

        // Also set on ScoringManager
        sm.leftBasket = gm.leftBasket;
        sm.rightBasket = gm.rightBasket;

        // ── Add BasketTrigger scripts to hoop triggers ──
        SetupBasketTriggers(leftHoop);
        SetupBasketTriggers(rightHoop);

        // ── HUD Canvas ──
        CreateHUDCanvas(gmObj);

        // ── Mark scene dirty and save ──
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), scenePath);

        Debug.Log("MainCourt scene fully wired and saved");
    }

    static void SetupBasketTriggers(GameObject hoop)
    {
        if (hoop == null) return;

        Transform topTrigger = hoop.transform.Find("ScoreTrigger_Top");
        if (topTrigger != null)
        {
            BasketTrigger bt = GetOrAdd<BasketTrigger>(topTrigger.gameObject);
            bt.triggerType = "ScoreTriggerTop";
        }

        Transform botTrigger = hoop.transform.Find("ScoreTrigger_Bottom");
        if (botTrigger != null)
        {
            BasketTrigger bt = GetOrAdd<BasketTrigger>(botTrigger.gameObject);
            bt.triggerType = "ScoreTriggerBottom";
        }
    }

    // ─────────────────────────────────────────────
    // HUD CANVAS (scoreboard, shot clock, meters, etc.)
    // ─────────────────────────────────────────────
    static void CreateHUDCanvas(GameObject gmObj)
    {
        // Delete existing HUD
        GameObject existingHUD = GameObject.Find("HUD_Canvas");
        if (existingHUD != null) Object.DestroyImmediate(existingHUD);

        // Screen-space Canvas
        GameObject canvasObj = new GameObject("HUD_Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasObj.AddComponent<GraphicRaycaster>();

        GameHUD hud = canvasObj.AddComponent<GameHUD>();

        // ── Scoreboard (top center) ──
        GameObject scorePanel = CreateUIPanel(canvasObj.transform, "ScorePanel",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -10),
            new Vector2(500, 80), new Color(0, 0, 0, 0.7f));

        // Team 0 score
        Text t0Score = CreateUIText(scorePanel.transform, "Team0Score", "0",
            new Vector2(0.2f, 0.5f), new Vector2(0.2f, 0.5f), Vector2.zero,
            new Vector2(100, 60), 48, FontStyle.Bold, new Color(0.3f, 0.5f, 1f));
        hud.team0ScoreText = t0Score;

        // Dash
        CreateUIText(scorePanel.transform, "Dash", "-",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(40, 60), 36, FontStyle.Bold, Color.white);

        // Team 1 score
        Text t1Score = CreateUIText(scorePanel.transform, "Team1Score", "0",
            new Vector2(0.8f, 0.5f), new Vector2(0.8f, 0.5f), Vector2.zero,
            new Vector2(100, 60), 48, FontStyle.Bold, new Color(1f, 0.3f, 0.3f));
        hud.team1ScoreText = t1Score;

        // "First to 21"
        Text gameInfo = CreateUIText(scorePanel.transform, "GameInfo", "FIRST TO 21",
            new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.1f), Vector2.zero,
            new Vector2(200, 25), 14, FontStyle.Normal, new Color(0.8f, 0.8f, 0.8f));
        hud.gameInfoText = gameInfo;

        // ── Shot Clock (below score) ──
        Text shotClock = CreateUIText(canvasObj.transform, "ShotClock", "24",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -100),
            new Vector2(60, 40), 28, FontStyle.Bold, Color.white);
        hud.shotClockText = shotClock;

        // ── Gamebreaker Meters ──
        // Team 0 (left side)
        Slider t0GB = CreateVerticalSlider(canvasObj.transform, "Team0_GB",
            new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0),
            new Vector2(30, 200), new Color(0.3f, 0.5f, 1f));
        hud.team0GBSlider = t0GB;
        hud.team0GBFill = t0GB.fillRect.GetComponent<Image>();

        Text t0GBLabel = CreateUIText(canvasObj.transform, "Team0_GB_Label", "GB",
            new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, -120),
            new Vector2(50, 25), 14, FontStyle.Bold, new Color(0.3f, 0.5f, 1f));
        hud.team0GBLabel = t0GBLabel;

        // Team 1 (right side)
        Slider t1GB = CreateVerticalSlider(canvasObj.transform, "Team1_GB",
            new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-40, 0),
            new Vector2(30, 200), new Color(1f, 0.3f, 0.3f));
        hud.team1GBSlider = t1GB;
        hud.team1GBFill = t1GB.fillRect.GetComponent<Image>();

        Text t1GBLabel = CreateUIText(canvasObj.transform, "Team1_GB_Label", "GB",
            new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-40, -120),
            new Vector2(50, 25), 14, FontStyle.Bold, new Color(1f, 0.3f, 0.3f));
        hud.team1GBLabel = t1GBLabel;

        // ── Turbo Meter (bottom center) ──
        Slider turbo = CreateHorizontalSlider(canvasObj.transform, "TurboMeter",
            new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30),
            new Vector2(200, 15), new Color(0f, 0.9f, 0.4f));
        hud.turboSlider = turbo;
        hud.turboFill = turbo.fillRect.GetComponent<Image>();

        CreateUIText(canvasObj.transform, "TurboLabel", "TURBO",
            new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50),
            new Vector2(100, 20), 12, FontStyle.Bold, new Color(0f, 0.9f, 0.4f));

        // ── World-space canvas for trick popups ──
        GameObject worldCanvasObj = new GameObject("WorldCanvas");
        Canvas worldCanvas = worldCanvasObj.AddComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        worldCanvas.sortingOrder = 20;
        worldCanvasObj.AddComponent<CanvasScaler>();

        hud.worldCanvas = worldCanvas;

        // Set trick popup prefab reference
        GameObject popupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/TrickPopup.prefab");
        hud.trickPopupPrefab = popupPrefab;

        // ── Game Over Panel (hidden by default) ──
        GameObject goPanel = CreateUIPanel(canvasObj.transform, "GameOverPanel",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(600, 400), new Color(0, 0, 0, 0.85f));
        goPanel.SetActive(false);
        hud.gameOverPanel = goPanel;

        Text winText = CreateUIText(goPanel.transform, "WinnerText", "TEAM WINS!",
            new Vector2(0.5f, 0.75f), new Vector2(0.5f, 0.75f), Vector2.zero,
            new Vector2(500, 60), 48, FontStyle.Bold, new Color(1f, 0.85f, 0f));
        hud.winnerText = winText;

        Text finalScore = CreateUIText(goPanel.transform, "FinalScore", "0 - 0",
            new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), Vector2.zero,
            new Vector2(200, 40), 32, FontStyle.Bold, Color.white);
        hud.finalScoreText = finalScore;

        Button restartBtn = CreateUIButton(goPanel.transform, "RestartButton", "PLAY AGAIN",
            new Vector2(0.35f, 0.25f), new Vector2(0.35f, 0.25f), Vector2.zero,
            new Vector2(180, 50), new Color(0.2f, 0.7f, 0.2f));
        hud.restartButton = restartBtn;

        Button menuBtn = CreateUIButton(goPanel.transform, "MenuButton", "MENU",
            new Vector2(0.65f, 0.25f), new Vector2(0.65f, 0.25f), Vector2.zero,
            new Vector2(180, 50), new Color(0.7f, 0.2f, 0.2f));
        hud.menuButton = menuBtn;

        // ── Pause Panel (hidden by default) ──
        GameObject pausePanel = CreateUIPanel(canvasObj.transform, "PausePanel",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(400, 350), new Color(0, 0, 0, 0.85f));
        pausePanel.SetActive(false);
        hud.pausePanel = pausePanel;

        CreateUIText(pausePanel.transform, "PauseTitle", "PAUSED",
            new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f), Vector2.zero,
            new Vector2(300, 50), 40, FontStyle.Bold, Color.white);

        Button resumeBtn = CreateUIButton(pausePanel.transform, "ResumeButton", "RESUME",
            new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), Vector2.zero,
            new Vector2(250, 45), new Color(0.2f, 0.7f, 0.2f));
        hud.resumeButton = resumeBtn;

        Button pRestartBtn = CreateUIButton(pausePanel.transform, "PauseRestartButton", "RESTART",
            new Vector2(0.5f, 0.4f), new Vector2(0.5f, 0.4f), Vector2.zero,
            new Vector2(250, 45), new Color(0.7f, 0.5f, 0f));
        hud.pauseRestartButton = pRestartBtn;

        Button pMenuBtn = CreateUIButton(pausePanel.transform, "PauseMenuButton", "QUIT TO MENU",
            new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.2f), Vector2.zero,
            new Vector2(250, 45), new Color(0.7f, 0.2f, 0.2f));
        hud.pauseMenuButton = pMenuBtn;

        // ── Controls hint (bottom left) ──
        CreateUIText(canvasObj.transform, "ControlsHint",
            "WASD: Move | SPACE: Shoot/Block | Q: Trick/Steal | E: Pass | SHIFT: Turbo | TAB: Switch | R: Gamebreaker | ESC: Pause",
            new Vector2(0, 0), new Vector2(0, 0), new Vector2(10, 10),
            new Vector2(900, 20), 11, FontStyle.Normal, new Color(0.7f, 0.7f, 0.7f, 0.6f));
    }

    // ─── UI HELPERS ───

    static GameObject CreateUIPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 anchoredPos, Vector2 size, Color color)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        RectTransform rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image img = panel.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;

        return panel;
    }

    static Text CreateUIText(Transform parent, string name, string content,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos,
        Vector2 size, int fontSize, FontStyle style, Color color)
    {
        GameObject textObj = new GameObject(name);
        textObj.transform.SetParent(parent, false);
        RectTransform rt = textObj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Text text = textObj.AddComponent<Text>();
        text.text = content;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;

        // Add outline for street art feel
        Outline outline = textObj.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(1, -1);

        return text;
    }

    static Button CreateUIButton(Transform parent, string name, string label,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos,
        Vector2 size, Color bgColor)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;

        Button btn = btnObj.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.highlightedColor = bgColor * 1.2f;
        cb.pressedColor = bgColor * 0.8f;
        btn.colors = cb;

        // Button label
        CreateUIText(btnObj.transform, "Label", label,
            new Vector2(0, 0), new Vector2(1, 1), Vector2.zero,
            Vector2.zero, 20, FontStyle.Bold, Color.white);

        return btn;
    }

    static Slider CreateVerticalSlider(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos,
        Vector2 size, Color fillColor)
    {
        GameObject sliderObj = new GameObject(name);
        sliderObj.transform.SetParent(parent, false);
        RectTransform rt = sliderObj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        // Background
        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(sliderObj.transform, false);
        RectTransform bgRT = bg.AddComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = Vector2.zero;
        bgRT.offsetMax = Vector2.zero;
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.15f, 0.15f, 0.15f, 0.8f);

        // Fill area
        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform faRT = fillArea.AddComponent<RectTransform>();
        faRT.anchorMin = Vector2.zero;
        faRT.anchorMax = Vector2.one;
        faRT.offsetMin = new Vector2(2, 2);
        faRT.offsetMax = new Vector2(-2, -2);

        // Fill
        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform fillRT = fill.AddComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero;
        fillRT.anchorMax = new Vector2(1, 1);
        fillRT.offsetMin = Vector2.zero;
        fillRT.offsetMax = Vector2.zero;
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = fillColor;

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.direction = Slider.Direction.BottomToTop;
        slider.fillRect = fillRT;
        slider.minValue = 0;
        slider.maxValue = 2;
        slider.value = 0;
        slider.interactable = false;

        return slider;
    }

    static Slider CreateHorizontalSlider(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos,
        Vector2 size, Color fillColor)
    {
        GameObject sliderObj = new GameObject(name);
        sliderObj.transform.SetParent(parent, false);
        RectTransform rt = sliderObj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        // Background
        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(sliderObj.transform, false);
        RectTransform bgRT = bg.AddComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = Vector2.zero;
        bgRT.offsetMax = Vector2.zero;
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.15f, 0.15f, 0.15f, 0.8f);

        // Fill area
        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform faRT = fillArea.AddComponent<RectTransform>();
        faRT.anchorMin = Vector2.zero;
        faRT.anchorMax = Vector2.one;
        faRT.offsetMin = new Vector2(2, 2);
        faRT.offsetMax = new Vector2(-2, -2);

        // Fill
        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform fillRT = fill.AddComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero;
        fillRT.anchorMax = new Vector2(1, 1);
        fillRT.offsetMin = Vector2.zero;
        fillRT.offsetMax = Vector2.zero;
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = fillColor;

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.fillRect = fillRT;
        slider.minValue = 0;
        slider.maxValue = 1;
        slider.value = 1;
        slider.interactable = false;

        return slider;
    }

    // ─── UTILITY ───

    static T GetOrAdd<T>(GameObject obj) where T : Component
    {
        T comp = obj.GetComponent<T>();
        if (comp == null) comp = obj.AddComponent<T>();
        return comp;
    }

    static void EnsureDirectory(string path)
    {
        if (!System.IO.Directory.Exists(path))
            System.IO.Directory.CreateDirectory(path);
    }
}
