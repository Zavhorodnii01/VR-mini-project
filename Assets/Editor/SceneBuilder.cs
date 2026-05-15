// ============================================================
//  SceneBuilder.cs  –  Editor-only auto-setup script
//  Place this file in:  Assets/Editor/SceneBuilder.cs
//  Then use menu:  OrbitalCargo > Build All Scenes
// ============================================================
#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;
using TMPro;

public static class SceneBuilder
{
    // ── Menu entry ──────────────────────────────────────────────────────────
    [MenuItem("OrbitalCargo/Build All Scenes")]
    public static void BuildAllScenes()
    {
        // Make sure the Scenes folder exists
        if (!Directory.Exists("Assets/Scenes"))
            Directory.CreateDirectory("Assets/Scenes");

        BuildMainMenuScene();
        BuildGameScene();

        // Add scenes to Build Settings
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity",  true),
            new EditorBuildSettingsScene("Assets/Scenes/GameScene.unity", true),
        };

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[SceneBuilder] Both scenes built and registered. Ready to play!");
    }

    // ══════════════════════════════════════════════════════════════════════
    //  MAIN MENU SCENE
    // ══════════════════════════════════════════════════════════════════════
    static void BuildMainMenuScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ── Camera ──────────────────────────────────────────────────────────
        var camGO = new GameObject("Main Camera");
        var cam   = camGO.AddComponent<Camera>();
        cam.clearFlags       = CameraClearFlags.SolidColor;
        cam.backgroundColor  = new Color(0.02f, 0.02f, 0.08f);
        cam.transform.position = new Vector3(0, 0, -10);
        camGO.AddComponent<AudioListener>();

        // ── Directional light ────────────────────────────────────────────────
        var lightGO = new GameObject("Directional Light");
        var lt      = lightGO.AddComponent<Light>();
        lt.type      = LightType.Directional;
        lt.intensity = 0.6f;
        lightGO.transform.rotation = Quaternion.Euler(45, -30, 0);

        // ── Rotating "space station" background (simple sphere) ───────────────
        var station = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        station.name = "BackgroundStation";
        station.transform.position   = new Vector3(0, 0, 5);
        station.transform.localScale = new Vector3(4, 4, 4);
        // Give it a dark metallic look
        var mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.15f, 0.2f, 0.3f);
        mat.SetFloat("_Metallic",   0.8f);
        mat.SetFloat("_Glossiness", 0.6f);
        station.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(station.GetComponent<Collider>());
        station.AddComponent<MenuRotator>();

        // ── Canvas ───────────────────────────────────────────────────────────
        var canvasGO = new GameObject("Canvas");
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasGO.AddComponent<GraphicRaycaster>();

        // Title
        var titleGO = MakeTMPText(canvasGO.transform, "TitleText",
            "ORBITAL CARGO\nOPERATOR",
            new Vector2(0, 120), new Vector2(600, 150), 48, Color.cyan);

        // Start button
        var startBtn  = MakeButton(canvasGO.transform, "StartButton", "START GAME",
                                   new Vector2(0, 0));
        // Quit button
        var quitBtn   = MakeButton(canvasGO.transform, "QuitButton",  "QUIT",
                                   new Vector2(0, -70));

        // Wire MainMenu script
        var menuScript        = canvasGO.AddComponent<MainMenu>();
        menuScript.startButton = startBtn;
        menuScript.quitButton  = quitBtn;

        // ── EventSystem ──────────────────────────────────────────────────────
        var es = new GameObject("EventSystem");
        es.AddComponent<UnityEngine.EventSystems.EventSystem>();
        es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
        Debug.Log("[SceneBuilder] MainMenu scene saved.");
    }

    // ══════════════════════════════════════════════════════════════════════
    //  GAME SCENE
    // ══════════════════════════════════════════════════════════════════════
    static void BuildGameScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ── Lighting ─────────────────────────────────────────────────────────
        var lightGO = new GameObject("Directional Light");
        var lt      = lightGO.AddComponent<Light>();
        lt.type      = LightType.Directional;
        lt.intensity = 0.5f;
        lightGO.transform.rotation = Quaternion.Euler(50, -30, 0);

        // Ambient light (space feel)
        RenderSettings.ambientLight = new Color(0.05f, 0.05f, 0.15f);

        // ── Camera ───────────────────────────────────────────────────────────
        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        var cam   = camGO.AddComponent<Camera>();
        cam.clearFlags      = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.01f, 0.01f, 0.05f);
        cam.transform.position = new Vector3(0, 2, -8);
        camGO.AddComponent<AudioListener>();
        var follow = camGO.AddComponent<CameraFollow>();

        // ── GameManager ───────────────────────────────────────────────────────
        var gmGO = new GameObject("GameManager");
        var gm   = gmGO.AddComponent<GameManager>();
        gm.totalCrates = 3;
        gm.missionTime = 120f;

        // ── Create crate layer ───────────────────────────────────────────────
        // (Unity doesn't let us add layers at runtime, but we can remind the user)
        // Crates use tag "Crate"

        // ── Cargo Bay Walls (simple box colliders, invisible bounds) ──────────
        BuildWalls();

        // ── Drone ────────────────────────────────────────────────────────────
        var droneGO = CreateDrone();
        follow.target = droneGO.transform;

        // ── Crates ───────────────────────────────────────────────────────────
        Color[] crateColors = { new Color(1f, 0.4f, 0.1f), new Color(0.1f, 0.6f, 1f), new Color(0.3f, 1f, 0.3f) };
        float[] crateMasses = { 1f, 2f, 3f };
        Vector3[] cratePositions =
        {
            new Vector3(-4f,  0f,  3f),
            new Vector3( 0f,  2f,  5f),
            new Vector3( 4f, -1f,  4f),
        };

        var crates = new GameObject[3];
        for (int i = 0; i < 3; i++)
            crates[i] = CreateCrate($"Crate_{i+1}", cratePositions[i], crateColors[i], crateMasses[i]);

        // ── Docking Zones ─────────────────────────────────────────────────────
        Vector3[] zonePositions =
        {
            new Vector3(-5f, 0f, 8f),
            new Vector3( 0f, 0f, 9f),
            new Vector3( 5f, 0f, 8f),
        };
        for (int i = 0; i < 3; i++)
        {
            var zone = CreateDockingZone($"DockingZone_{i+1}", zonePositions[i], crates[i]);
            var dz   = zone.GetComponent<DockingZone>();
            gm.totalCrates = 3; // confirm
        }

        // ── HUD Canvas ────────────────────────────────────────────────────────
        BuildHUD(gmGO);

        // ── EventSystem ──────────────────────────────────────────────────────
        var es = new GameObject("EventSystem");
        es.AddComponent<UnityEngine.EventSystems.EventSystem>();
        es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/GameScene.unity");
        Debug.Log("[SceneBuilder] GameScene saved.");
    }

    // ── Drone ─────────────────────────────────────────────────────────────
    static GameObject CreateDrone()
    {
        // Body
        var drone = GameObject.CreatePrimitive(PrimitiveType.Cube);
        drone.name = "Drone";
        drone.transform.position   = new Vector3(0, 0, 0);
        drone.transform.localScale = new Vector3(0.8f, 0.3f, 1.2f);
        var droneMat = new Material(Shader.Find("Standard"));
        droneMat.color = new Color(0.2f, 0.8f, 1f);
        droneMat.SetFloat("_Metallic", 0.9f);
        drone.GetComponent<Renderer>().sharedMaterial = droneMat;

        // Arm 1 (left)
        var arm1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        arm1.name = "Arm_L"; arm1.transform.parent = drone.transform;
        arm1.transform.localPosition = new Vector3(-0.9f, 0f, 0f);
        arm1.transform.localScale    = new Vector3(0.8f, 0.2f, 0.3f);
        arm1.GetComponent<Renderer>().sharedMaterial = droneMat;
        Object.DestroyImmediate(arm1.GetComponent<Collider>());

        // Arm 2 (right)
        var arm2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        arm2.name = "Arm_R"; arm2.transform.parent = drone.transform;
        arm2.transform.localPosition = new Vector3(0.9f, 0f, 0f);
        arm2.transform.localScale    = new Vector3(0.8f, 0.2f, 0.3f);
        arm2.GetComponent<Renderer>().sharedMaterial = droneMat;
        Object.DestroyImmediate(arm2.GetComponent<Collider>());

        // Rigidbody
        var rb = drone.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.mass       = 1f;
        rb.drag        = 0f;
        rb.angularDrag = 0f;

        // DroneController script
        var dc = drone.AddComponent<DroneController>();

        return drone;
    }

    // ── Crate ─────────────────────────────────────────────────────────────
    static GameObject CreateCrate(string name, Vector3 pos, Color color, float mass)
    {
        var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        crate.name = name;
        crate.transform.position   = pos;
        crate.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
        crate.tag = "Crate";

        var mat = new Material(Shader.Find("Standard"));
        mat.color = color;
        mat.SetFloat("_Metallic",   0.3f);
        mat.SetFloat("_Glossiness", 0.5f);
        crate.GetComponent<Renderer>().sharedMaterial = mat;

        // Physics material – slight bounciness
        var physMat = new PhysicMaterial($"{name}_PhysMat")
        {
            bounciness        = 0.3f,
            dynamicFriction   = 0.1f,
            staticFriction    = 0.1f,
            frictionCombine   = PhysicMaterialCombine.Minimum,
            bounceCombine     = PhysicMaterialCombine.Maximum,
        };
        crate.GetComponent<Collider>().sharedMaterial = physMat;

        var rb = crate.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.mass       = mass;
        rb.drag        = 0.5f;
        rb.angularDrag = 0.5f;

        return crate;
    }

    // ── Docking Zone ──────────────────────────────────────────────────────
    static GameObject CreateDockingZone(string name, Vector3 pos, GameObject targetCrate)
    {
        var zone = GameObject.CreatePrimitive(PrimitiveType.Cube);
        zone.name = name;
        zone.transform.position   = pos;
        zone.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);

        // Make it a transparent trigger
        var col = zone.GetComponent<BoxCollider>();
        col.isTrigger = true;
        Object.DestroyImmediate(zone.GetComponent<MeshRenderer>());  // start invisible; DockingZone adds color via its own renderer

        // Re-add renderer for zone color
        var rend = zone.AddComponent<MeshRenderer>();
        var mat  = new Material(Shader.Find("Standard"));
        mat.SetFloat("_Mode", 3); // Transparent
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = 3000;
        mat.color = new Color(0.2f, 0.6f, 1f, 0.35f);
        rend.sharedMaterial = mat;

        var dz = zone.AddComponent<DockingZone>();
        dz.targetCrate = targetCrate;

        // Label
        var labelGO = new GameObject("ZoneLabel");
        labelGO.transform.parent        = zone.transform;
        labelGO.transform.localPosition = new Vector3(0, 1.2f, 0);
        labelGO.transform.localScale    = new Vector3(0.5f, 0.5f, 0.5f);
        var tmp = labelGO.AddComponent<TextMeshPro>();
        tmp.text      = targetCrate.name.Replace("_", " ");
        tmp.fontSize  = 4;
        tmp.color     = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;

        return zone;
    }

    // ── Walls (cargo bay) ─────────────────────────────────────────────────
    static void BuildWalls()
    {
        Color wallColor = new Color(0.12f, 0.16f, 0.22f);
        var wallMat = new Material(Shader.Find("Standard"));
        wallMat.color = wallColor;
        wallMat.SetFloat("_Metallic", 0.6f);

        // Floor, Ceiling, Left, Right, Back, Front (open)
        (Vector3 pos, Vector3 scale, string lbl)[] walls =
        {
            (new Vector3(0, -6, 5),  new Vector3(20, 0.5f, 20),  "Floor"),
            (new Vector3(0,  6, 5),  new Vector3(20, 0.5f, 20),  "Ceiling"),
            (new Vector3(-10, 0, 5), new Vector3(0.5f, 12, 20),  "WallLeft"),
            (new Vector3( 10, 0, 5), new Vector3(0.5f, 12, 20),  "WallRight"),
            (new Vector3(0,  0, 15), new Vector3(20, 12, 0.5f),  "WallBack"),
            (new Vector3(0,  0,-5),  new Vector3(20, 12, 0.5f),  "WallFront"),
        };

        foreach (var (pos, scale, lbl) in walls)
        {
            var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = lbl;
            w.transform.position   = pos;
            w.transform.localScale = scale;
            w.GetComponent<Renderer>().sharedMaterial = wallMat;

            // Physics material – bouncy walls
            var physMat = new PhysicMaterial("WallMat")
            {
                bounciness      = 0.4f,
                dynamicFriction = 0.1f,
                staticFriction  = 0.1f,
                bounceCombine   = PhysicMaterialCombine.Maximum,
            };
            w.GetComponent<Collider>().sharedMaterial = physMat;
        }
    }

    // ── HUD Canvas ─────────────────────────────────────────────────────────
    static void BuildHUD(GameObject gmGO)
    {
        var canvasGO = new GameObject("HUD_Canvas");
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        // ── Fuel label ────────────────────────────────────────────────────────
        MakeTMPText(canvasGO.transform, "FuelLabel", "FUEL",
            new Vector2(-800, 500), new Vector2(120, 40), 18, Color.white);

        // ── Fuel Slider ───────────────────────────────────────────────────────
        var fuelSlider = MakeSlider(canvasGO.transform, "FuelSlider",
            new Vector2(-720, 500), new Vector2(250, 25), Color.cyan);

        // ── Timer ─────────────────────────────────────────────────────────────
        var timerText = MakeTMPText(canvasGO.transform, "TimerText", "02:00",
            new Vector2(0, 490), new Vector2(200, 60), 36, Color.white);

        // ── Crate count ───────────────────────────────────────────────────────
        var crateText = MakeTMPText(canvasGO.transform, "CrateCountText", "Cargo: 0 / 3",
            new Vector2(750, 490), new Vector2(280, 50), 22, Color.white);

        // ── Win Panel ──────────────────────────────────────────────────────────
        var winPanel  = MakeEndPanel(canvasGO.transform, "WinPanel",
            "MISSION COMPLETE!", new Color(0f, 0.8f, 0.3f, 0.92f),
            out Button winRestart, out Button winMenu);

        // ── Lose Panel ─────────────────────────────────────────────────────────
        var losePanel = MakeEndPanel(canvasGO.transform, "LosePanel",
            "MISSION FAILED", new Color(0.8f, 0.1f, 0.1f, 0.92f),
            out Button loseRestart, out Button loseMenu);

        // ── Wire UIManager ────────────────────────────────────────────────────
        var uiGO = new GameObject("UIManager");
        var ui   = uiGO.AddComponent<UIManager>();
        ui.fuelSlider    = fuelSlider;
        ui.timerText     = timerText;
        ui.crateCountText = crateText;
        ui.winPanel       = winPanel;
        ui.losePanel      = losePanel;
        ui.winRestartButton  = winRestart;
        ui.winMenuButton     = winMenu;
        ui.loseRestartButton = loseRestart;
        ui.loseMenuButton    = loseMenu;
    }

    // ══════════════════════════════════════════════════════════════════════
    //  UI Helpers
    // ══════════════════════════════════════════════════════════════════════
    static TextMeshProUGUI MakeTMPText(Transform parent, string name, string text,
        Vector2 anchoredPos, Vector2 size, float fontSize, Color color)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt  = go.AddComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta        = size;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = fontSize;
        tmp.color     = color;
        tmp.alignment = TextAlignmentOptions.Center;
        return tmp;
    }

    static Button MakeButton(Transform parent, string name, string label, Vector2 pos)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt  = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta        = new Vector2(260, 55);

        var img = go.AddComponent<Image>();
        img.color = new Color(0.1f, 0.3f, 0.6f, 0.85f);

        var btn = go.AddComponent<Button>();

        // Label child
        var txtGO = new GameObject("Label");
        txtGO.transform.SetParent(go.transform, false);
        var trt = txtGO.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;
        var tmp = txtGO.AddComponent<TextMeshProUGUI>();
        tmp.text      = label;
        tmp.fontSize  = 22;
        tmp.color     = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;

        return btn;
    }

    static Slider MakeSlider(Transform parent, string name, Vector2 pos, Vector2 size, Color fillColor)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var slider = go.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value    = 1f;

        // Background
        var bg = new GameObject("Background");
        bg.transform.SetParent(go.transform, false);
        var bgRt = bg.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
        var bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.15f, 0.15f, 0.15f, 0.8f);

        // Fill area
        var fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(go.transform, false);
        var faRt = fillArea.AddComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0, 0.1f);
        faRt.anchorMax = new Vector2(1, 0.9f);
        faRt.offsetMin = faRt.offsetMax = Vector2.zero;

        var fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        var fillRt = fill.AddComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
        var fillImg = fill.AddComponent<Image>();
        fillImg.color = fillColor;

        slider.fillRect = fillRt;
        return slider;
    }

    static GameObject MakeEndPanel(Transform parent, string name, string title, Color bgColor,
        out Button restartBtn, out Button menuBtn)
    {
        var panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        var rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.3f, 0.3f);
        rt.anchorMax = new Vector2(0.7f, 0.7f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        var img = panel.AddComponent<Image>();
        img.color = bgColor;

        // Title
        MakeTMPText(panel.transform, "Title", title,
            new Vector2(0, 70), new Vector2(500, 80), 38, Color.white);

        // Buttons
        restartBtn = MakeButton(panel.transform, "RestartButton", "PLAY AGAIN", new Vector2(-90, -20));
        menuBtn    = MakeButton(panel.transform, "MenuButton",    "MAIN MENU",  new Vector2( 90, -20));

        panel.SetActive(false);
        return panel;
    }
}
#endif
