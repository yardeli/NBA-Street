using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Creates MainMenu and TeamSelect scenes with full UI, and fixes court materials.
/// Run from: Street Hoops > Setup Menu Scenes
/// </summary>
public class MenuSceneSetup
{
    [MenuItem("Street Hoops/Setup Menu Scenes")]
    public static void RunMenuSetup()
    {
        CreateMainMenuScene();
        CreateTeamSelectScene();
        AddScenesToBuildSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("=== MENU SCENE SETUP COMPLETE ===");
    }

    [MenuItem("Street Hoops/Fix Court Materials Only")]
    public static void FixCourtMaterialsMenu()
    {
        FixCourtMaterials();
        Debug.Log("Court materials fixed!");
    }

    // ─────────────────────────────────────────────
    // FIX COURT MATERIALS
    // ─────────────────────────────────────────────
    static void FixCourtMaterials()
    {
        // Find Court_Real in the current scene
        GameObject courtReal = GameObject.Find("Court_Real");
        if (courtReal == null)
        {
            // Try to open MainCourt scene first
            string scenePath = "Assets/Scenes/MainCourt.unity";
            if (System.IO.File.Exists(scenePath))
            {
                EditorSceneManager.OpenScene(scenePath);
                courtReal = GameObject.Find("Court_Real");
            }
        }

        if (courtReal == null)
        {
            Debug.LogWarning("Court_Real not found in scene. Skipping material fix.");
            return;
        }

        // Create replacement materials
        string matDir = "Assets/Materials";
        EnsureDirectory(matDir);

        // Court floor material - dark asphalt with slight warmth
        Material courtFloorMat = CreateOrLoadMaterial(matDir, "Court_Floor_Fixed",
            new Color(0.22f, 0.22f, 0.24f), 0.6f, 0f);

        // Court lines material - faded white
        Material courtLinesMat = CreateOrLoadMaterial(matDir, "Court_Lines",
            new Color(0.85f, 0.85f, 0.8f), 0.3f, 0f);

        // Building/environment material - dark concrete
        Material envMat = CreateOrLoadMaterial(matDir, "Environment_Concrete",
            new Color(0.35f, 0.33f, 0.3f), 0.7f, 0f);

        // Metal material - for poles, fences, hoops
        Material metalMat = CreateOrLoadMaterial(matDir, "Court_Metal",
            new Color(0.5f, 0.5f, 0.52f), 0.25f, 0.7f);

        // Dark material - for shadows, dark areas
        Material darkMat = CreateOrLoadMaterial(matDir, "Court_Dark",
            new Color(0.1f, 0.1f, 0.12f), 0.8f, 0f);

        // Glass/transparent material
        Material glassMat = CreateOrLoadMaterial(matDir, "Court_Glass",
            new Color(0.4f, 0.5f, 0.55f, 0.5f), 0.1f, 0.3f);

        // Green for vegetation
        Material greenMat = CreateOrLoadMaterial(matDir, "Court_Green",
            new Color(0.15f, 0.35f, 0.12f), 0.8f, 0f);

        // Red accent - brick
        Material brickMat = CreateOrLoadMaterial(matDir, "Court_Brick",
            new Color(0.45f, 0.2f, 0.15f), 0.85f, 0f);

        // Sky/light material
        Material skyMat = CreateOrLoadMaterial(matDir, "Court_Sky",
            new Color(0.5f, 0.7f, 0.9f), 0.3f, 0f);

        // Now replace all yellow/bright materials on renderers in Court_Real
        Renderer[] renderers = courtReal.GetComponentsInChildren<Renderer>(true);
        int fixedCount = 0;

        foreach (Renderer rend in renderers)
        {
            Material[] mats = rend.sharedMaterials;
            bool changed = false;

            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;

                string matName = mats[i].name.ToLower();
                Color baseColor = Color.gray;

                // Try to get the base color from the material
                if (mats[i].HasProperty("_BaseColor"))
                    baseColor = mats[i].GetColor("_BaseColor");
                else if (mats[i].HasProperty("_Color"))
                    baseColor = mats[i].GetColor("_Color");

                // Check if material is too bright/yellow (the problem)
                bool isTooYellow = (baseColor.r > 0.6f && baseColor.g > 0.5f && baseColor.b < 0.4f);
                bool isTooBright = (baseColor.r + baseColor.g + baseColor.b) / 3f > 0.7f
                    && !matName.Contains("sky") && !matName.Contains("cloud") && !matName.Contains("light");
                bool isDefaultLit = mats[i].shader.name.Contains("Lit") || mats[i].shader.name.Contains("Standard");

                // Classify by name or color and replace
                if (matName.Contains("floor") || matName.Contains("ground") || matName.Contains("court")
                    || matName.Contains("asphalt") || matName.Contains("concrete_floor"))
                {
                    mats[i] = courtFloorMat;
                    changed = true;
                }
                else if (matName.Contains("line") || matName.Contains("marking") || matName.Contains("paint_white"))
                {
                    mats[i] = courtLinesMat;
                    changed = true;
                }
                else if (matName.Contains("metal") || matName.Contains("steel") || matName.Contains("iron")
                    || matName.Contains("pole") || matName.Contains("fence") || matName.Contains("chain"))
                {
                    mats[i] = metalMat;
                    changed = true;
                }
                else if (matName.Contains("glass") || matName.Contains("window"))
                {
                    mats[i] = glassMat;
                    changed = true;
                }
                else if (matName.Contains("green") || matName.Contains("tree") || matName.Contains("leaf")
                    || matName.Contains("grass") || matName.Contains("plant") || matName.Contains("bush"))
                {
                    mats[i] = greenMat;
                    changed = true;
                }
                else if (matName.Contains("brick") || matName.Contains("red_wall"))
                {
                    mats[i] = brickMat;
                    changed = true;
                }
                else if (matName.Contains("sky") || matName.Contains("cloud"))
                {
                    mats[i] = skyMat;
                    changed = true;
                }
                else if (matName.Contains("dark") || matName.Contains("shadow") || matName.Contains("black"))
                {
                    mats[i] = darkMat;
                    changed = true;
                }
                else if (isTooYellow || isTooBright)
                {
                    // Default: replace bright/yellow materials with environment concrete
                    mats[i] = envMat;
                    changed = true;
                }
            }

            if (changed)
            {
                rend.sharedMaterials = mats;
                fixedCount++;
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log($"Fixed materials on {fixedCount} renderers in Court_Real");
    }

    static Material CreateOrLoadMaterial(string dir, string name, Color color, float smoothness, float metallic)
    {
        string path = $"{dir}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", color);
        mat.SetColor("_Color", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // ─────────────────────────────────────────────
    // MAIN MENU SCENE
    // ─────────────────────────────────────────────
    static void CreateMainMenuScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        string scenePath = "Assets/Scenes/MainMenu.unity";

        // Set camera background
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.08f);
        }

        // Event System
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();
        }

        // ── Canvas ──
        GameObject canvasObj = new GameObject("MainMenuCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasObj.AddComponent<GraphicRaycaster>();

        MainMenuUI menuUI = canvasObj.AddComponent<MainMenuUI>();

        // ── Full-screen dark background ──
        GameObject bgPanel = CreateUIPanel(canvasObj.transform, "Background",
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.05f, 0.08f));
        RectTransform bgRT = bgPanel.GetComponent<RectTransform>();
        bgRT.offsetMin = Vector2.zero;
        bgRT.offsetMax = Vector2.zero;

        // ── Decorative side stripes ──
        CreateUIPanel(canvasObj.transform, "StripeLeft",
            new Vector2(0, 0), new Vector2(0.02f, 1), Vector2.zero, Vector2.zero,
            new Color(1f, 0.5f, 0f, 0.8f));
        var stripeLeftRT = GameObject.Find("StripeLeft").GetComponent<RectTransform>();
        stripeLeftRT.offsetMin = Vector2.zero;
        stripeLeftRT.offsetMax = Vector2.zero;

        CreateUIPanel(canvasObj.transform, "StripeRight",
            new Vector2(0.98f, 0), Vector2.one, Vector2.zero, Vector2.zero,
            new Color(1f, 0.5f, 0f, 0.8f));
        var stripeRightRT = GameObject.Find("StripeRight").GetComponent<RectTransform>();
        stripeRightRT.offsetMin = Vector2.zero;
        stripeRightRT.offsetMax = Vector2.zero;

        // ── Title: STREET HOOPS ──
        CreateUIText(canvasObj.transform, "TitleText", "STREET",
            new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.88f), Vector2.zero,
            new Vector2(800, 100), 90, FontStyle.Bold, new Color(1f, 0.5f, 0f));

        CreateUIText(canvasObj.transform, "TitleText2", "HOOPS",
            new Vector2(0.5f, 0.76f), new Vector2(0.5f, 0.76f), Vector2.zero,
            new Vector2(800, 100), 90, FontStyle.Bold, Color.white);

        // Subtitle
        CreateUIText(canvasObj.transform, "Subtitle", "3 v 3   A R C A D E   S T R E E T B A L L",
            new Vector2(0.5f, 0.67f), new Vector2(0.5f, 0.67f), Vector2.zero,
            new Vector2(600, 30), 16, FontStyle.Normal, new Color(0.7f, 0.7f, 0.7f));

        // ── Decorative line under title ──
        CreateUIPanel(canvasObj.transform, "TitleLine",
            new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), Vector2.zero,
            new Vector2(400, 3), new Color(1f, 0.5f, 0f, 0.6f));

        // ── Menu Buttons ──
        float btnY = 0.50f;
        float btnSpacing = 0.10f;
        Vector2 btnSize = new Vector2(350, 60);

        // PLAY button
        Button playBtn = CreateMenuButton(canvasObj.transform, "PlayButton", "PLAY GAME",
            new Vector2(0.5f, btnY), btnSize, new Color(1f, 0.5f, 0f));
        menuUI.playButton = playBtn;

        // TEAM SELECT button (goes to team select scene instead of directly to game)
        Button teamSelectBtn = CreateMenuButton(canvasObj.transform, "TeamSelectButton", "TEAM SELECT",
            new Vector2(0.5f, btnY - btnSpacing), btnSize, new Color(0.2f, 0.6f, 0.9f));
        // We'll wire this to load TeamSelect scene
        TeamSelectNavigation nav = canvasObj.AddComponent<TeamSelectNavigation>();
        nav.teamSelectButton = teamSelectBtn;

        // SETTINGS button
        Button settingsBtn = CreateMenuButton(canvasObj.transform, "SettingsButton", "SETTINGS",
            new Vector2(0.5f, btnY - btnSpacing * 2), btnSize, new Color(0.4f, 0.4f, 0.45f));
        menuUI.settingsButton = settingsBtn;

        // QUIT button
        Button quitBtn = CreateMenuButton(canvasObj.transform, "QuitButton", "QUIT",
            new Vector2(0.5f, btnY - btnSpacing * 3), btnSize, new Color(0.6f, 0.15f, 0.15f));
        menuUI.quitButton = quitBtn;

        // ── Settings Panel (hidden) ──
        GameObject settingsPanel = CreateUIPanel(canvasObj.transform, "SettingsPanel",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(500, 350), new Color(0.08f, 0.08f, 0.12f, 0.95f));
        settingsPanel.SetActive(false);
        menuUI.settingsPanel = settingsPanel;

        // Settings title
        CreateUIText(settingsPanel.transform, "SettingsTitle", "SETTINGS",
            new Vector2(0.5f, 0.9f), new Vector2(0.5f, 0.9f), Vector2.zero,
            new Vector2(300, 50), 32, FontStyle.Bold, new Color(1f, 0.5f, 0f));

        // Difficulty label
        CreateUIText(settingsPanel.transform, "DiffLabel", "DIFFICULTY",
            new Vector2(0.5f, 0.7f), new Vector2(0.5f, 0.7f), Vector2.zero,
            new Vector2(200, 30), 18, FontStyle.Bold, Color.white);

        // Difficulty slider
        Slider diffSlider = CreateHorizontalSlider(settingsPanel.transform, "DifficultySlider",
            new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), Vector2.zero,
            new Vector2(300, 25), new Color(1f, 0.5f, 0f));
        diffSlider.interactable = true;
        menuUI.difficultySlider = diffSlider;

        // Difficulty value text
        Text diffLabel = CreateUIText(settingsPanel.transform, "DifficultyValue", "MEDIUM",
            new Vector2(0.5f, 0.43f), new Vector2(0.5f, 0.43f), Vector2.zero,
            new Vector2(200, 30), 22, FontStyle.Bold, new Color(1f, 0.85f, 0f));
        menuUI.difficultyLabel = diffLabel;

        // Close settings button
        Button closeSettings = CreateMenuButton(settingsPanel.transform, "CloseSettings", "CLOSE",
            new Vector2(0.5f, 0.15f), new Vector2(200, 45), new Color(0.5f, 0.2f, 0.2f));
        // The settings button already toggles, but let's add a close button too
        TeamSelectNavigation navComp = canvasObj.GetComponent<TeamSelectNavigation>();
        if (navComp != null) navComp.closeSettingsButton = closeSettings;

        // ── Bottom credits ──
        CreateUIText(canvasObj.transform, "Credits", "BUILT WITH UNITY 6 + CLAUDE CODE",
            new Vector2(0.5f, 0.03f), new Vector2(0.5f, 0.03f), Vector2.zero,
            new Vector2(500, 20), 12, FontStyle.Normal, new Color(0.4f, 0.4f, 0.4f));

        // ── Version text ──
        CreateUIText(canvasObj.transform, "Version", "v0.1 ALPHA",
            new Vector2(0.95f, 0.03f), new Vector2(0.95f, 0.03f), Vector2.zero,
            new Vector2(150, 20), 12, FontStyle.Normal, new Color(0.4f, 0.4f, 0.4f));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
        Debug.Log("MainMenu scene created and saved");
    }

    // ─────────────────────────────────────────────
    // TEAM SELECT SCENE
    // ─────────────────────────────────────────────
    static void CreateTeamSelectScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        string scenePath = "Assets/Scenes/TeamSelect.unity";

        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.08f);
        }

        // Event System
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();
        }

        // ── Canvas ──
        GameObject canvasObj = new GameObject("TeamSelectCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasObj.AddComponent<GraphicRaycaster>();

        TeamSelectUI tsUI = canvasObj.AddComponent<TeamSelectUI>();

        // ── Background ──
        CreateUIPanel(canvasObj.transform, "Background",
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.05f, 0.08f));
        var tsBgRT = GameObject.Find("Background").GetComponent<RectTransform>();
        tsBgRT.offsetMin = Vector2.zero;
        tsBgRT.offsetMax = Vector2.zero;

        // ── Title ──
        CreateUIText(canvasObj.transform, "Title", "SELECT YOUR SQUAD",
            new Vector2(0.5f, 0.95f), new Vector2(0.5f, 0.95f), Vector2.zero,
            new Vector2(700, 60), 42, FontStyle.Bold, new Color(1f, 0.5f, 0f));

        // ── Instructions ──
        CreateUIText(canvasObj.transform, "Instructions", "Pick 3 players for TEAM BLUE, then 3 for TEAM RED",
            new Vector2(0.5f, 0.89f), new Vector2(0.5f, 0.89f), Vector2.zero,
            new Vector2(700, 25), 16, FontStyle.Normal, new Color(0.7f, 0.7f, 0.7f));

        // ── Left panel: Team Blue roster ──
        GameObject team0Panel = CreateUIPanel(canvasObj.transform, "Team0Panel",
            new Vector2(0.02f, 0.25f), new Vector2(0.23f, 0.85f), Vector2.zero, Vector2.zero,
            new Color(0.1f, 0.15f, 0.3f, 0.8f));
        var t0PanelRT = team0Panel.GetComponent<RectTransform>();
        t0PanelRT.offsetMin = Vector2.zero;
        t0PanelRT.offsetMax = Vector2.zero;

        CreateUIText(team0Panel.transform, "Team0Header", "TEAM BLUE",
            new Vector2(0.5f, 0.95f), new Vector2(0.5f, 0.95f), Vector2.zero,
            new Vector2(200, 35), 22, FontStyle.Bold, new Color(0.3f, 0.5f, 1f));

        Text t0Names = CreateUIText(team0Panel.transform, "Team0Names", "TEAM BLUE:\n(pick 3)",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(200, 300), 18, FontStyle.Normal, new Color(0.7f, 0.8f, 1f));
        t0Names.alignment = TextAnchor.UpperCenter;
        tsUI.team0NamesText = t0Names;

        // ── Right panel: Team Red roster ──
        GameObject team1Panel = CreateUIPanel(canvasObj.transform, "Team1Panel",
            new Vector2(0.77f, 0.25f), new Vector2(0.98f, 0.85f), Vector2.zero, Vector2.zero,
            new Color(0.3f, 0.1f, 0.1f, 0.8f));
        var t1PanelRT = team1Panel.GetComponent<RectTransform>();
        t1PanelRT.offsetMin = Vector2.zero;
        t1PanelRT.offsetMax = Vector2.zero;

        CreateUIText(team1Panel.transform, "Team1Header", "TEAM RED",
            new Vector2(0.5f, 0.95f), new Vector2(0.5f, 0.95f), Vector2.zero,
            new Vector2(200, 35), 22, FontStyle.Bold, new Color(1f, 0.3f, 0.3f));

        Text t1Names = CreateUIText(team1Panel.transform, "Team1Names", "TEAM RED:\n(pick 3)",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(200, 300), 18, FontStyle.Normal, new Color(1f, 0.7f, 0.7f));
        t1Names.alignment = TextAnchor.UpperCenter;
        tsUI.team1NamesText = t1Names;

        // ── Center: Player list (scrollable) ──
        GameObject playerListPanel = CreateUIPanel(canvasObj.transform, "PlayerListPanel",
            new Vector2(0.25f, 0.25f), new Vector2(0.52f, 0.85f), Vector2.zero, Vector2.zero,
            new Color(0.08f, 0.08f, 0.1f, 0.9f));
        var plRT = playerListPanel.GetComponent<RectTransform>();
        plRT.offsetMin = Vector2.zero;
        plRT.offsetMax = Vector2.zero;

        CreateUIText(playerListPanel.transform, "RosterHeader", "AVAILABLE PLAYERS",
            new Vector2(0.5f, 0.95f), new Vector2(0.5f, 0.95f), Vector2.zero,
            new Vector2(280, 30), 18, FontStyle.Bold, new Color(1f, 0.85f, 0f));

        // Scroll view for player list
        GameObject scrollObj = new GameObject("PlayerScroll");
        scrollObj.transform.SetParent(playerListPanel.transform, false);
        RectTransform scrollRT = scrollObj.AddComponent<RectTransform>();
        scrollRT.anchorMin = new Vector2(0.05f, 0.05f);
        scrollRT.anchorMax = new Vector2(0.95f, 0.88f);
        scrollRT.offsetMin = Vector2.zero;
        scrollRT.offsetMax = Vector2.zero;

        // Content container for player cards
        GameObject contentObj = new GameObject("Content");
        contentObj.transform.SetParent(scrollObj.transform, false);
        RectTransform contentRT = contentObj.AddComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0, 1);
        contentRT.anchorMax = new Vector2(1, 1);
        contentRT.pivot = new Vector2(0.5f, 1);
        contentRT.anchoredPosition = Vector2.zero;
        contentRT.sizeDelta = new Vector2(0, 500);

        VerticalLayoutGroup vlg = contentObj.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 8;
        vlg.padding = new RectOffset(5, 5, 5, 5);
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.childControlHeight = false;
        vlg.childControlWidth = true;

        ContentSizeFitter csf = contentObj.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = scrollObj.AddComponent<ScrollRect>();
        scroll.content = contentRT;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        Image scrollBg = scrollObj.AddComponent<Image>();
        scrollBg.color = new Color(0, 0, 0, 0.01f); // nearly invisible but needed for scroll
        scroll.viewport = scrollRT;

        tsUI.playerListContainer = contentObj.transform;

        // ── Create player card prefab ──
        GameObject cardPrefab = CreatePlayerCardPrefab();
        tsUI.playerCardPrefab = cardPrefab;

        // ── Right-center: Stat display panel ──
        GameObject statPanel = CreateUIPanel(canvasObj.transform, "StatPanel",
            new Vector2(0.54f, 0.25f), new Vector2(0.75f, 0.85f), Vector2.zero, Vector2.zero,
            new Color(0.08f, 0.08f, 0.12f, 0.9f));
        var spRT = statPanel.GetComponent<RectTransform>();
        spRT.offsetMin = Vector2.zero;
        spRT.offsetMax = Vector2.zero;

        // Selected player name
        Text selectedName = CreateUIText(statPanel.transform, "SelectedName", "SELECT A PLAYER",
            new Vector2(0.5f, 0.93f), new Vector2(0.5f, 0.93f), Vector2.zero,
            new Vector2(280, 35), 24, FontStyle.Bold, new Color(1f, 0.85f, 0f));
        tsUI.selectedNameText = selectedName;

        // Overall rating
        Text overallText = CreateUIText(statPanel.transform, "OverallText", "OVR: --",
            new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f), Vector2.zero,
            new Vector2(150, 30), 20, FontStyle.Bold, Color.white);
        tsUI.overallText = overallText;

        // Stat bars
        float statY = 0.75f;
        float statSpacing = 0.09f;
        string[] statNames = { "SPEED", "HANDLING", "SHOOTING", "DUNKING", "BLOCKING", "STEALING", "TRICKINESS" };
        Slider[] statSliders = new Slider[7];

        for (int i = 0; i < statNames.Length; i++)
        {
            float y = statY - i * statSpacing;

            CreateUIText(statPanel.transform, $"Stat_{statNames[i]}_Label", statNames[i],
                new Vector2(0.15f, y + 0.03f), new Vector2(0.15f, y + 0.03f), Vector2.zero,
                new Vector2(120, 18), 12, FontStyle.Bold, new Color(0.7f, 0.7f, 0.7f));

            Slider bar = CreateHorizontalSlider(statPanel.transform, $"Stat_{statNames[i]}",
                new Vector2(0.6f, y), new Vector2(0.6f, y), Vector2.zero,
                new Vector2(150, 14), new Color(1f, 0.5f, 0f));
            bar.maxValue = 10;
            bar.value = 0;
            bar.interactable = false;
            statSliders[i] = bar;
        }

        tsUI.speedBar = statSliders[0];
        tsUI.handlingBar = statSliders[1];
        tsUI.shootingBar = statSliders[2];
        tsUI.dunkingBar = statSliders[3];
        tsUI.blockingBar = statSliders[4];
        tsUI.stealingBar = statSliders[5];
        tsUI.trickinessBar = statSliders[6];

        // ── Bottom buttons ──
        Button startBtn = CreateMenuButton(canvasObj.transform, "StartGameButton", "START GAME",
            new Vector2(0.65f, 0.08f), new Vector2(250, 55), new Color(0.1f, 0.6f, 0.1f));
        startBtn.interactable = false;
        tsUI.startGameButton = startBtn;

        Button backBtn = CreateMenuButton(canvasObj.transform, "BackButton", "BACK",
            new Vector2(0.35f, 0.08f), new Vector2(250, 55), new Color(0.5f, 0.2f, 0.2f));
        tsUI.backButton = backBtn;

        // ── Load available players into the UI ──
        string statsDir = "Assets/ScriptableObjects/PlayerStats";
        string[] guids = AssetDatabase.FindAssets("t:PlayerStats", new[] { statsDir });
        tsUI.availablePlayers = new List<PlayerStats>();
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            PlayerStats ps = AssetDatabase.LoadAssetAtPath<PlayerStats>(path);
            if (ps != null) tsUI.availablePlayers.Add(ps);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
        Debug.Log($"TeamSelect scene created with {tsUI.availablePlayers.Count} players");
    }

    static GameObject CreatePlayerCardPrefab()
    {
        string prefabPath = "Assets/Prefabs/PlayerCard.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (existing != null) return existing;

        EnsureDirectory("Assets/Prefabs");

        GameObject card = new GameObject("PlayerCard");
        RectTransform cardRT = card.AddComponent<RectTransform>();
        cardRT.sizeDelta = new Vector2(0, 50);

        Image cardBg = card.AddComponent<Image>();
        cardBg.color = new Color(0.15f, 0.15f, 0.2f, 0.9f);

        Button cardBtn = card.AddComponent<Button>();
        ColorBlock cb = cardBtn.colors;
        cb.normalColor = new Color(0.15f, 0.15f, 0.2f);
        cb.highlightedColor = new Color(0.25f, 0.25f, 0.35f);
        cb.pressedColor = new Color(1f, 0.5f, 0f, 0.5f);
        cb.selectedColor = new Color(0.2f, 0.2f, 0.3f);
        cardBtn.colors = cb;

        // Player name text
        Text nameText = CreateUIText(card.transform, "PlayerName", "Player",
            new Vector2(0.05f, 0), new Vector2(0.95f, 1), Vector2.zero, Vector2.zero,
            20, FontStyle.Bold, Color.white);
        nameText.alignment = TextAnchor.MiddleLeft;
        RectTransform nameRT = nameText.GetComponent<RectTransform>();
        nameRT.offsetMin = new Vector2(10, 0);
        nameRT.offsetMax = new Vector2(-10, 0);

        // Save as prefab
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(card, prefabPath);
        Object.DestroyImmediate(card);
        return prefab;
    }

    // ─────────────────────────────────────────────
    // BUILD SETTINGS
    // ─────────────────────────────────────────────
    static void AddScenesToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();

        string[] scenePaths = {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/TeamSelect.unity",
            "Assets/Scenes/MainCourt.unity"
        };

        foreach (string path in scenePaths)
        {
            if (System.IO.File.Exists(path))
                scenes.Add(new EditorBuildSettingsScene(path, true));
        }

        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log($"Added {scenes.Count} scenes to Build Settings (MainMenu is index 0)");
    }

    // ─── UI HELPERS (same pattern as FullGameSetup) ───

    static Button CreateMenuButton(Transform parent, string name, string label,
        Vector2 anchor, Vector2 size, Color bgColor)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;

        Button btn = btnObj.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = bgColor;
        cb.highlightedColor = new Color(
            Mathf.Min(bgColor.r * 1.3f, 1f),
            Mathf.Min(bgColor.g * 1.3f, 1f),
            Mathf.Min(bgColor.b * 1.3f, 1f), 1f);
        cb.pressedColor = bgColor * 0.7f;
        cb.selectedColor = bgColor;
        btn.colors = cb;

        // Button label
        CreateUIText(btnObj.transform, "Label", label,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            24, FontStyle.Bold, Color.white);
        var labelRT = btnObj.transform.Find("Label").GetComponent<RectTransform>();
        labelRT.offsetMin = Vector2.zero;
        labelRT.offsetMax = Vector2.zero;

        return btn;
    }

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

        Outline outline = textObj.AddComponent<Outline>();
        outline.effectColor = new Color(0, 0, 0, 0.8f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        return text;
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

        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(sliderObj.transform, false);
        RectTransform bgRT = bg.AddComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = Vector2.zero;
        bgRT.offsetMax = Vector2.zero;
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.12f, 0.12f, 0.15f, 0.9f);

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform faRT = fillArea.AddComponent<RectTransform>();
        faRT.anchorMin = Vector2.zero;
        faRT.anchorMax = Vector2.one;
        faRT.offsetMin = new Vector2(2, 2);
        faRT.offsetMax = new Vector2(-2, -2);

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform fillRT = fill.AddComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero;
        fillRT.anchorMax = Vector2.one;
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

    static void EnsureDirectory(string path)
    {
        if (!System.IO.Directory.Exists(path))
            System.IO.Directory.CreateDirectory(path);
    }
}
