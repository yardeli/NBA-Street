using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

/// <summary>
/// Editor script that builds the entire MainCourt scene from scratch.
/// Run from the menu: Street Hoops > Setup Main Court
/// </summary>
public class MainCourtSetup : EditorWindow
{
    [MenuItem("Street Hoops/Setup Main Court")]
    public static void SetupMainCourt()
    {
        // Create a new scene
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Build everything
        CreateCourt();
        CreateHoops();
        CreateBoundaryWalls();
        CreateEnvironmentProps();
        SetupLighting();
        SetupCamera();

        // Save the scene
        string scenePath = "Assets/Scenes/MainCourt.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        Debug.Log("MainCourt scene created and saved to " + scenePath);
    }

    // ─────────────────────────────────────────────
    // COURT SURFACE
    // ─────────────────────────────────────────────
    static void CreateCourt()
    {
        // Main court floor — 28m x 15m
        GameObject court = GameObject.CreatePrimitive(PrimitiveType.Cube);
        court.name = "Court_Floor";
        court.transform.position = Vector3.zero;
        court.transform.localScale = new Vector3(28f, 0.1f, 15f);

        // Asphalt material
        Material courtMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        courtMat.color = new Color(0.25f, 0.25f, 0.27f); // dark asphalt
        courtMat.SetFloat("_Smoothness", 0.2f);
        SaveMaterial(courtMat, "Court_Asphalt");
        court.GetComponent<Renderer>().sharedMaterial = courtMat;

        // Court lines parent
        GameObject linesParent = new GameObject("Court_Lines");
        linesParent.transform.position = Vector3.zero;

        // Half court line
        CreateCourtLine(linesParent.transform, "HalfCourtLine",
            new Vector3(0f, 0.06f, 0f), new Vector3(0.08f, 0.01f, 14.8f));

        // Center circle
        CreateCourtCircle(linesParent.transform, "CenterCircle",
            new Vector3(0f, 0.06f, 0f), 1.8f);

        // 3-point arcs (simplified as semi-circles using line segments)
        CreateThreePointArc(linesParent.transform, "ThreePointArc_Left", -1);
        CreateThreePointArc(linesParent.transform, "ThreePointArc_Right", 1);

        // Free throw lanes
        CreateFreeThrowLane(linesParent.transform, "FTLane_Left", new Vector3(-10.5f, 0.06f, 0f));
        CreateFreeThrowLane(linesParent.transform, "FTLane_Right", new Vector3(10.5f, 0.06f, 0f));
    }

    static void CreateCourtLine(Transform parent, string name, Vector3 pos, Vector3 scale)
    {
        GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
        line.name = name;
        line.transform.parent = parent;
        line.transform.position = pos;
        line.transform.localScale = scale;

        Material lineMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        lineMat.color = new Color(0.9f, 0.9f, 0.85f, 0.7f); // faded white
        lineMat.SetFloat("_Smoothness", 0.1f);
        line.GetComponent<Renderer>().sharedMaterial = lineMat;

        // Lines don't need colliders
        Object.DestroyImmediate(line.GetComponent<Collider>());
    }

    static void CreateCourtCircle(Transform parent, string name, Vector3 center, float radius)
    {
        // Approximate circle with thin box segments
        int segments = 32;
        GameObject circleParent = new GameObject(name);
        circleParent.transform.parent = parent;
        circleParent.transform.position = center;

        Material lineMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        lineMat.color = new Color(0.9f, 0.9f, 0.85f, 0.7f);

        for (int i = 0; i < segments; i++)
        {
            float angle = (i / (float)segments) * Mathf.PI * 2f;
            float nextAngle = ((i + 1) / (float)segments) * Mathf.PI * 2f;

            Vector3 p1 = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            Vector3 p2 = new Vector3(Mathf.Cos(nextAngle) * radius, 0f, Mathf.Sin(nextAngle) * radius);
            Vector3 mid = (p1 + p2) / 2f;
            float length = Vector3.Distance(p1, p2);

            GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seg.name = "Seg_" + i;
            seg.transform.parent = circleParent.transform;
            seg.transform.localPosition = mid;
            seg.transform.localScale = new Vector3(length, 0.01f, 0.06f);
            seg.transform.LookAt(circleParent.transform.position + p2);

            seg.GetComponent<Renderer>().sharedMaterial = lineMat;
            Object.DestroyImmediate(seg.GetComponent<Collider>());
        }
    }

    static void CreateThreePointArc(Transform parent, string name, int side)
    {
        // side: -1 = left basket, +1 = right basket
        float basketX = side * 12.5f;
        float arcRadius = 6.75f;
        int segments = 20;

        GameObject arcParent = new GameObject(name);
        arcParent.transform.parent = parent;
        arcParent.transform.position = new Vector3(basketX, 0.06f, 0f);

        Material lineMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        lineMat.color = new Color(0.9f, 0.9f, 0.85f, 0.7f);

        // Arc from -90 to +90 degrees (half circle facing the court)
        float startAngle = -side * Mathf.PI / 2f - Mathf.PI / 2f;
        float endAngle = -side * Mathf.PI / 2f + Mathf.PI / 2f;

        for (int i = 0; i < segments; i++)
        {
            float t1 = (float)i / segments;
            float t2 = (float)(i + 1) / segments;
            float a1 = Mathf.Lerp(startAngle, endAngle, t1);
            float a2 = Mathf.Lerp(startAngle, endAngle, t2);

            Vector3 p1 = new Vector3(Mathf.Cos(a1) * arcRadius, 0f, Mathf.Sin(a1) * arcRadius);
            Vector3 p2 = new Vector3(Mathf.Cos(a2) * arcRadius, 0f, Mathf.Sin(a2) * arcRadius);
            Vector3 mid = (p1 + p2) / 2f;
            float length = Vector3.Distance(p1, p2);

            GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seg.name = "ArcSeg_" + i;
            seg.transform.parent = arcParent.transform;
            seg.transform.localPosition = mid;
            seg.transform.localScale = new Vector3(length, 0.01f, 0.06f);

            Vector3 dir = (p2 - p1).normalized;
            if (dir != Vector3.zero)
                seg.transform.rotation = Quaternion.LookRotation(dir);

            seg.GetComponent<Renderer>().sharedMaterial = lineMat;
            Object.DestroyImmediate(seg.GetComponent<Collider>());
        }
    }

    static void CreateFreeThrowLane(Transform parent, string name, Vector3 center)
    {
        GameObject lane = new GameObject(name);
        lane.transform.parent = parent;
        lane.transform.position = center;

        // Lane is ~5.8m x 3.6m rectangle
        float laneWidth = 3.6f;
        float laneDepth = 5.8f;

        // Four edges of the rectangle
        CreateCourtLine(lane.transform, "Top",
            new Vector3(0f, 0f, laneWidth / 2f), new Vector3(laneDepth, 0.01f, 0.06f));
        CreateCourtLine(lane.transform, "Bottom",
            new Vector3(0f, 0f, -laneWidth / 2f), new Vector3(laneDepth, 0.01f, 0.06f));
        // Only the front edge (away from basket)
        float sign = Mathf.Sign(center.x);
        CreateCourtLine(lane.transform, "Front",
            new Vector3(-sign * laneDepth / 2f, 0f, 0f), new Vector3(0.06f, 0.01f, laneWidth));
    }

    // ─────────────────────────────────────────────
    // BASKETBALL HOOPS
    // ─────────────────────────────────────────────
    static void CreateHoops()
    {
        CreateHoop("Hoop_Left", new Vector3(-13f, 0f, 0f), 1);
        CreateHoop("Hoop_Right", new Vector3(13f, 0f, 0f), -1);
    }

    static void CreateHoop(string name, Vector3 position, int facing)
    {
        GameObject hoopRoot = new GameObject(name);
        hoopRoot.transform.position = position;

        // Pole
        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Pole";
        pole.transform.parent = hoopRoot.transform;
        pole.transform.localPosition = new Vector3(0f, 1.75f, 0f);
        pole.transform.localScale = new Vector3(0.15f, 1.75f, 0.15f);
        ApplyMetal(pole);

        // Backboard
        GameObject backboard = GameObject.CreatePrimitive(PrimitiveType.Cube);
        backboard.name = "Backboard";
        backboard.transform.parent = hoopRoot.transform;
        backboard.transform.localPosition = new Vector3(0f, 3.3f, 0f);
        backboard.transform.localScale = new Vector3(0.05f, 1.1f, 1.8f);

        Material bbMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        bbMat.color = new Color(0.9f, 0.9f, 0.95f, 0.8f);
        bbMat.SetFloat("_Smoothness", 0.7f);
        backboard.GetComponent<Renderer>().sharedMaterial = bbMat;

        // Rim — torus approximated with a flattened cylinder
        GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rim.name = "Rim";
        rim.transform.parent = hoopRoot.transform;
        rim.transform.localPosition = new Vector3(facing * 0.4f, 3.05f, 0f);
        rim.transform.localScale = new Vector3(0.45f, 0.02f, 0.45f);

        Material rimMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        rimMat.color = new Color(0.9f, 0.3f, 0.1f); // orange rim
        rimMat.SetFloat("_Metallic", 0.8f);
        rimMat.SetFloat("_Smoothness", 0.5f);
        rim.GetComponent<Renderer>().sharedMaterial = rimMat;

        // Scoring trigger — top (ball must pass through this first)
        GameObject topTrigger = new GameObject("ScoreTrigger_Top");
        topTrigger.transform.parent = hoopRoot.transform;
        topTrigger.transform.localPosition = new Vector3(facing * 0.4f, 3.05f, 0f);
        BoxCollider topCol = topTrigger.AddComponent<BoxCollider>();
        topCol.isTrigger = true;
        topCol.size = new Vector3(0.4f, 0.1f, 0.4f);
        topTrigger.tag = "ScoreTriggerTop";

        // Scoring trigger — bottom (ball must pass through this second)
        GameObject botTrigger = new GameObject("ScoreTrigger_Bottom");
        botTrigger.transform.parent = hoopRoot.transform;
        botTrigger.transform.localPosition = new Vector3(facing * 0.4f, 2.75f, 0f);
        BoxCollider botCol = botTrigger.AddComponent<BoxCollider>();
        botCol.isTrigger = true;
        botCol.size = new Vector3(0.35f, 0.3f, 0.35f);
        botTrigger.tag = "ScoreTriggerBottom";

        // Simple net — a tapered cylinder
        GameObject net = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        net.name = "Net";
        net.transform.parent = hoopRoot.transform;
        net.transform.localPosition = new Vector3(facing * 0.4f, 2.75f, 0f);
        net.transform.localScale = new Vector3(0.35f, 0.3f, 0.35f);

        Material netMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        netMat.color = Color.white;
        netMat.SetFloat("_Smoothness", 0f);
        net.GetComponent<Renderer>().sharedMaterial = netMat;
        // Net doesn't need physics
        Object.DestroyImmediate(net.GetComponent<Collider>());
    }

    static void ApplyMetal(GameObject obj)
    {
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = new Color(0.6f, 0.6f, 0.65f);
        mat.SetFloat("_Metallic", 0.9f);
        mat.SetFloat("_Smoothness", 0.4f);
        obj.GetComponent<Renderer>().sharedMaterial = mat;
    }

    // ─────────────────────────────────────────────
    // BOUNDARY WALLS (chain-link fence)
    // ─────────────────────────────────────────────
    static void CreateBoundaryWalls()
    {
        GameObject walls = new GameObject("Boundary_Walls");
        walls.transform.position = Vector3.zero;

        Material fenceMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        fenceMat.color = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        fenceMat.SetFloat("_Metallic", 0.7f);
        fenceMat.SetFloat("_Smoothness", 0.3f);
        SaveMaterial(fenceMat, "ChainLink_Fence");

        float courtHalfX = 15f;  // slightly beyond the 28m court
        float courtHalfZ = 8.5f; // slightly beyond the 15m court
        float wallHeight = 3.5f;
        float wallThickness = 0.1f;

        // North wall
        CreateWall(walls.transform, "Wall_North", fenceMat,
            new Vector3(0f, wallHeight / 2f, courtHalfZ),
            new Vector3(courtHalfX * 2f, wallHeight, wallThickness));

        // South wall
        CreateWall(walls.transform, "Wall_South", fenceMat,
            new Vector3(0f, wallHeight / 2f, -courtHalfZ),
            new Vector3(courtHalfX * 2f, wallHeight, wallThickness));

        // East wall
        CreateWall(walls.transform, "Wall_East", fenceMat,
            new Vector3(courtHalfX, wallHeight / 2f, 0f),
            new Vector3(wallThickness, wallHeight, courtHalfZ * 2f));

        // West wall
        CreateWall(walls.transform, "Wall_West", fenceMat,
            new Vector3(-courtHalfX, wallHeight / 2f, 0f),
            new Vector3(wallThickness, wallHeight, courtHalfZ * 2f));
    }

    static void CreateWall(Transform parent, string name, Material mat, Vector3 pos, Vector3 scale)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.parent = parent;
        wall.transform.position = pos;
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().sharedMaterial = mat;
        wall.layer = LayerMask.NameToLayer("Default"); // will set to Wall layer later
    }

    // ─────────────────────────────────────────────
    // ENVIRONMENT PROPS
    // ─────────────────────────────────────────────
    static void CreateEnvironmentProps()
    {
        GameObject props = new GameObject("Environment_Props");
        props.transform.position = Vector3.zero;

        // Park benches (outside fence)
        CreateBench(props.transform, new Vector3(-10f, 0f, 10f));
        CreateBench(props.transform, new Vector3(5f, 0f, 10f));

        // Trash cans
        CreateTrashCan(props.transform, new Vector3(-7f, 0f, 10f));
        CreateTrashCan(props.transform, new Vector3(12f, 0f, -10f));

        // Boom box
        CreateBoomBox(props.transform, new Vector3(8f, 0f, 10f));

        // Graffiti walls
        CreateGraffitiWall(props.transform, new Vector3(0f, 0f, 12f));
        CreateGraffitiWall(props.transform, new Vector3(-12f, 0f, -12f));

        // Ground plane beyond the court (concrete surroundings)
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Surrounding_Ground";
        ground.transform.parent = props.transform;
        ground.transform.position = new Vector3(0f, -0.1f, 0f);
        ground.transform.localScale = new Vector3(60f, 0.1f, 40f);

        Material groundMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        groundMat.color = new Color(0.35f, 0.35f, 0.32f);
        groundMat.SetFloat("_Smoothness", 0.1f);
        ground.GetComponent<Renderer>().sharedMaterial = groundMat;
    }

    static void CreateBench(Transform parent, Vector3 pos)
    {
        GameObject bench = new GameObject("Bench");
        bench.transform.parent = parent;
        bench.transform.position = pos;

        // Seat
        GameObject seat = GameObject.CreatePrimitive(PrimitiveType.Cube);
        seat.name = "Seat";
        seat.transform.parent = bench.transform;
        seat.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        seat.transform.localScale = new Vector3(2f, 0.08f, 0.5f);
        ApplyWood(seat);

        // Legs
        for (int i = -1; i <= 1; i += 2)
        {
            GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leg.name = "Leg";
            leg.transform.parent = bench.transform;
            leg.transform.localPosition = new Vector3(i * 0.8f, 0.22f, 0f);
            leg.transform.localScale = new Vector3(0.08f, 0.45f, 0.4f);
            ApplyMetal(leg);
        }

        // Backrest
        GameObject back = GameObject.CreatePrimitive(PrimitiveType.Cube);
        back.name = "Backrest";
        back.transform.parent = bench.transform;
        back.transform.localPosition = new Vector3(0f, 0.75f, -0.22f);
        back.transform.localScale = new Vector3(2f, 0.5f, 0.05f);
        ApplyWood(back);
    }

    static void CreateTrashCan(Transform parent, Vector3 pos)
    {
        GameObject can = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        can.name = "TrashCan";
        can.transform.parent = parent;
        can.transform.position = pos + new Vector3(0f, 0.4f, 0f);
        can.transform.localScale = new Vector3(0.5f, 0.4f, 0.5f);

        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = new Color(0.3f, 0.35f, 0.3f);
        mat.SetFloat("_Metallic", 0.6f);
        can.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static void CreateBoomBox(Transform parent, Vector3 pos)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = "BoomBox";
        box.transform.parent = parent;
        box.transform.position = pos + new Vector3(0f, 0.15f, 0f);
        box.transform.localScale = new Vector3(0.6f, 0.3f, 0.25f);

        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = new Color(0.15f, 0.15f, 0.15f);
        mat.SetFloat("_Metallic", 0.5f);
        mat.SetFloat("_Smoothness", 0.6f);
        box.GetComponent<Renderer>().sharedMaterial = mat;

        // Speaker cones (two spheres)
        for (int i = -1; i <= 1; i += 2)
        {
            GameObject speaker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            speaker.name = "Speaker";
            speaker.transform.parent = box.transform;
            speaker.transform.localPosition = new Vector3(i * 0.3f, 0f, 0.51f);
            speaker.transform.localScale = new Vector3(0.3f, 0.3f, 0.1f);
            Object.DestroyImmediate(speaker.GetComponent<Collider>());

            Material spkMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            spkMat.color = new Color(0.2f, 0.2f, 0.2f);
            speaker.GetComponent<Renderer>().sharedMaterial = spkMat;
        }
    }

    static void CreateGraffitiWall(Transform parent, Vector3 pos)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "GraffitiWall";
        wall.transform.parent = parent;
        wall.transform.position = pos + new Vector3(0f, 1.5f, 0f);
        wall.transform.localScale = new Vector3(6f, 3f, 0.3f);

        // Colorful material to suggest graffiti
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = new Color(0.7f, 0.35f, 0.2f); // brick-ish
        mat.SetFloat("_Smoothness", 0.15f);
        wall.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static void ApplyWood(GameObject obj)
    {
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = new Color(0.45f, 0.3f, 0.15f);
        mat.SetFloat("_Smoothness", 0.2f);
        obj.GetComponent<Renderer>().sharedMaterial = mat;
    }

    // ─────────────────────────────────────────────
    // LIGHTING
    // ─────────────────────────────────────────────
    static void SetupLighting()
    {
        // Find existing directional light (created by default scene)
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        Light sun = null;
        foreach (var l in lights)
        {
            if (l.type == LightType.Directional)
            {
                sun = l;
                break;
            }
        }

        if (sun == null)
        {
            GameObject sunObj = new GameObject("Directional Light");
            sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
        }

        // Golden-hour angle and warm color
        sun.transform.rotation = Quaternion.Euler(35f, -30f, 0f);
        sun.color = new Color(1f, 0.92f, 0.75f); // warm sunlight
        sun.intensity = 1.2f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.7f;
        sun.gameObject.name = "Sun_GoldenHour";

        // Set ambient light to warm tones
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.6f, 0.55f, 0.45f);

        // Skybox tint — use default skybox but warm it up
        RenderSettings.fogColor = new Color(0.85f, 0.75f, 0.6f);
        RenderSettings.fog = false; // off for now
    }

    // ─────────────────────────────────────────────
    // CAMERA
    // ─────────────────────────────────────────────
    static void SetupCamera()
    {
        // Find the main camera
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            mainCam = camObj.AddComponent<Camera>();
            camObj.tag = "MainCamera";
        }

        // Position for a good initial view of the court
        mainCam.transform.position = new Vector3(0f, 8f, -12f);
        mainCam.transform.rotation = Quaternion.Euler(30f, 0f, 0f);

        // Attach the StreetCamera script
        if (mainCam.GetComponent<StreetCamera>() == null)
            mainCam.gameObject.AddComponent<StreetCamera>();
    }

    // ─────────────────────────────────────────────
    // HELPERS
    // ─────────────────────────────────────────────
    static void SaveMaterial(Material mat, string name)
    {
        string path = "Assets/Materials/" + name + ".mat";
        // Ensure directory exists
        if (!System.IO.Directory.Exists("Assets/Materials"))
            System.IO.Directory.CreateDirectory("Assets/Materials");
        AssetDatabase.CreateAsset(mat, path);
    }
}
