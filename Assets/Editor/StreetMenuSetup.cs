using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Creates an NBA Street V3-style main menu scene.
/// Brown/gold header, dark panel, green selector, WASD navigation.
/// Only PLAY and PRACTICE options.
/// </summary>
public class StreetMenuSetup
{
    [MenuItem("Street Hoops/Build Street Menu Scene")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Camera
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.29f, 0.21f, 0.13f); // brown bg like V3
        }

        // Event System
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // Canvas
        var canvasObj = new GameObject("MenuCanvas");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasObj.AddComponent<GraphicRaycaster>();

        var menuScript = canvasObj.AddComponent<StreetMainMenu>();

        // ── Full background ──
        var bg = MakeImage(canvasObj.transform, "Background",
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            new Color(0.29f, 0.21f, 0.13f));
        bg.raycastTarget = false;

        // ── Title: STREET HOOPS ──
        var titleObj = new GameObject("TitleGroup");
        titleObj.transform.SetParent(canvasObj.transform, false);
        var titleRT = titleObj.AddComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0.5f, 1f);
        titleRT.anchorMax = new Vector2(0.5f, 1f);
        titleRT.anchoredPosition = new Vector2(0, -80);
        titleRT.sizeDelta = new Vector2(800, 150);

        MakeText(titleObj.transform, "Title1", "STREET",
            new Vector2(0.5f, 0.7f), 80, FontStyle.Bold, Color.white,
            new Color(0, 0, 0, 0.8f));

        MakeText(titleObj.transform, "Title2", "HOOPS",
            new Vector2(0.5f, 0.25f), 68, FontStyle.Bold,
            new Color(1f, 0.72f, 0f), // gold
            new Color(0, 0, 0, 0.8f));

        // ── Header bar (brown to gold gradient simulated) ──
        var headerBar = MakeImage(canvasObj.transform, "HeaderBar",
            new Vector2(0.02f, 0.52f), new Vector2(0.02f, 0.52f),
            Vector2.zero, new Vector2(500, 70),
            new Color(0.55f, 0.33f, 0.08f));
        headerBar.raycastTarget = false;
        menuScript.headerBar = headerBar;

        MakeText(headerBar.transform, "HeaderText", "MAIN MENU",
            new Vector2(0.5f, 0.5f), 42, FontStyle.Bold,
            new Color(0.29f, 0.15f, 0.07f),
            new Color(0, 0, 0, 0.2f));

        // ── Menu panel (dark semi-transparent) ──
        var panel = MakeImage(canvasObj.transform, "MenuPanel",
            new Vector2(0.02f, 0.2f), new Vector2(0.02f, 0.2f),
            Vector2.zero, new Vector2(500, 200),
            new Color(0, 0, 0, 0.85f));
        // Brown border
        var panelOutline = panel.gameObject.AddComponent<Outline>();
        panelOutline.effectColor = new Color(0.55f, 0.27f, 0.07f);
        panelOutline.effectDistance = new Vector2(3, -3);

        // ── Menu items ──
        Text[] labels = new Text[2];
        Image[] selectors = new Image[2];

        string[] itemNames = { "PLAY", "PRACTICE" };
        float startY = 50f;

        for (int i = 0; i < 2; i++)
        {
            float y = startY - i * 70f;

            var row = new GameObject($"MenuItem_{i}");
            row.transform.SetParent(panel.transform, false);
            var rowRT = row.AddComponent<RectTransform>();
            rowRT.anchorMin = new Vector2(0, 0.5f);
            rowRT.anchorMax = new Vector2(1, 0.5f);
            rowRT.anchoredPosition = new Vector2(0, y);
            rowRT.sizeDelta = new Vector2(0, 60);

            // Green "A" selector circle
            var selectorObj = new GameObject("Selector");
            selectorObj.transform.SetParent(row.transform, false);
            var selRT = selectorObj.AddComponent<RectTransform>();
            selRT.anchorMin = new Vector2(0, 0.5f);
            selRT.anchorMax = new Vector2(0, 0.5f);
            selRT.anchoredPosition = new Vector2(40, 0);
            selRT.sizeDelta = new Vector2(36, 36);

            var selImg = selectorObj.AddComponent<Image>();
            selImg.color = new Color(0.2f, 0.8f, 0.2f);
            // Make it round-ish
            selectors[i] = selImg;

            // "A" text inside circle
            var aText = new GameObject("A");
            aText.transform.SetParent(selectorObj.transform, false);
            var aRT = aText.AddComponent<RectTransform>();
            aRT.anchorMin = Vector2.zero;
            aRT.anchorMax = Vector2.one;
            aRT.offsetMin = Vector2.zero;
            aRT.offsetMax = Vector2.zero;
            var aTxt = aText.AddComponent<Text>();
            aTxt.text = "A";
            aTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            aTxt.fontSize = 20;
            aTxt.fontStyle = FontStyle.Bold;
            aTxt.color = Color.white;
            aTxt.alignment = TextAnchor.MiddleCenter;

            // Menu label
            var label = MakeText(row.transform, "Label", itemNames[i],
                new Vector2(0, 0.5f), 30, FontStyle.Bold, Color.white,
                new Color(0, 0, 0, 0.6f));
            var labelRT = label.GetComponent<RectTransform>();
            labelRT.anchorMin = new Vector2(0, 0);
            labelRT.anchorMax = new Vector2(1, 1);
            labelRT.offsetMin = new Vector2(80, 0);
            labelRT.offsetMax = new Vector2(-10, 0);
            label.alignment = TextAnchor.MiddleLeft;
            labels[i] = label;
        }

        menuScript.menuLabels = labels;
        menuScript.selectorIcons = selectors;

        // ── Bottom bar: controls hint ──
        var bottomBar = MakeImage(canvasObj.transform, "BottomBar",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0, 30), new Vector2(600, 50),
            new Color(0, 0, 0, 0.7f));

        // Select button hint
        var selectHint = new GameObject("SelectHint");
        selectHint.transform.SetParent(bottomBar.transform, false);
        var shRT = selectHint.AddComponent<RectTransform>();
        shRT.anchorMin = new Vector2(0.7f, 0);
        shRT.anchorMax = new Vector2(1f, 1f);
        shRT.offsetMin = Vector2.zero;
        shRT.offsetMax = Vector2.zero;

        // Green A circle
        var hintCircle = new GameObject("HintCircle");
        hintCircle.transform.SetParent(selectHint.transform, false);
        var hcRT = hintCircle.AddComponent<RectTransform>();
        hcRT.anchorMin = new Vector2(0.1f, 0.5f);
        hcRT.anchorMax = new Vector2(0.1f, 0.5f);
        hcRT.sizeDelta = new Vector2(28, 28);
        var hcImg = hintCircle.AddComponent<Image>();
        hcImg.color = new Color(0.2f, 0.8f, 0.2f);

        var hcA = new GameObject("A");
        hcA.transform.SetParent(hintCircle.transform, false);
        var hcART = hcA.AddComponent<RectTransform>();
        hcART.anchorMin = Vector2.zero;
        hcART.anchorMax = Vector2.one;
        hcART.offsetMin = Vector2.zero;
        hcART.offsetMax = Vector2.zero;
        var hcATxt = hcA.AddComponent<Text>();
        hcATxt.text = "A";
        hcATxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hcATxt.fontSize = 16;
        hcATxt.fontStyle = FontStyle.Bold;
        hcATxt.color = Color.white;
        hcATxt.alignment = TextAnchor.MiddleCenter;

        MakeText(selectHint.transform, "SelectText", "SELECT",
            new Vector2(0.55f, 0.5f), 18, FontStyle.Bold, Color.white, Color.clear);

        // Navigate hint
        MakeText(bottomBar.transform, "NavHint", "W / S   NAVIGATE",
            new Vector2(0.25f, 0.5f), 16, FontStyle.Normal,
            new Color(0.7f, 0.7f, 0.7f), Color.clear);

        // ── Save scene ──
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");

        // Update build settings — MainMenu as index 0
        var buildScenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/MainCourt.unity", true),
        };
        EditorBuildSettings.scenes = buildScenes;

        Debug.Log("=== Street Menu Scene Built ===");
    }

    static Image MakeImage(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        var rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        if (anchorMin != anchorMax && size == Vector2.zero)
        {
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
        var img = obj.AddComponent<Image>();
        img.color = color;
        return img;
    }

    static Text MakeText(Transform parent, string name, string content,
        Vector2 anchor, int fontSize, FontStyle style, Color color, Color outlineColor)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        var rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(500, fontSize + 20);
        var txt = obj.AddComponent<Text>();
        txt.text = content;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.raycastTarget = false;
        if (outlineColor.a > 0)
        {
            var outline = obj.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(2, -2);
        }
        return txt;
    }
}
