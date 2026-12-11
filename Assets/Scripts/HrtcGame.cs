using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class HrtcGame : MonoBehaviour
{
    private const float RoadHalfWidth = 5f;
    private const float RoadCurveAmount = 48f;
    private static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();

    private readonly List<GameObject> scenery = new List<GameObject>();
    private readonly List<Vector3> sceneryStartPositions = new List<Vector3>();
    private readonly Color forest = new Color(0.13f, 0.32f, 0.21f);
    private readonly Color asphalt = new Color(0.20f, 0.22f, 0.23f);
    private HimachalRoute activeRoute;
    private int activeRouteIndex;
    private float distance;
    private float lateralOffset;
    private float speed;
    private float timeOffRoad;
    private bool driving;
    private bool routeFinished;
    private Transform bus;
    private Transform followCamera;
    private Text hudText;
    private Text noticeText;
    private GameObject menuPanel;
    private GameObject finishPanel;
    private HoldButton accelerate;
    private HoldButton brake;
    private HoldButton steerLeft;
    private HoldButton steerRight;

    private void Start()
    {
        Application.targetFrameRate = 60;
        BuildLighting();
        BuildWorld();
        BuildInterface();
        ShowCareerMenu();
    }

    private void Update()
    {
        if (!driving || routeFinished)
        {
            return;
        }

        float acceleration = accelerate != null && accelerate.IsHeld ? 1f : 0f;
        float braking = brake != null && brake.IsHeld ? 1f : 0f;
        if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W))
        {
            acceleration = 1f;
        }
        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S))
        {
            braking = 1f;
        }

        float steering = 0f;
        if ((steerLeft != null && steerLeft.IsHeld) || Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A))
        {
            steering -= 1f;
        }
        if ((steerRight != null && steerRight.IsHeld) || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D))
        {
            steering += 1f;
        }

        float maximumSpeed = 23f / activeRoute.Difficulty;
        float targetSpeed = acceleration > 0f ? maximumSpeed : 4f;
        if (braking > 0f)
        {
            targetSpeed = 0f;
        }

        speed = Mathf.MoveTowards(speed, targetSpeed, (braking > 0f ? 12f : 5f) * Time.deltaTime);
        lateralOffset = Mathf.Clamp(lateralOffset + steering * (3f + speed * 0.16f) * Time.deltaTime, -8f, 8f);
        distance = Mathf.Min(distance + speed * Time.deltaTime, activeRoute.LengthMetres);

        float roadX = RoadCenter(distance, 0f);
        bus.position = new Vector3(roadX + lateralOffset, 0.25f, distance);
        float bend = RoadCenter(distance + 2f, 0f) - RoadCenter(distance - 2f, 0f);
        bus.rotation = Quaternion.Euler(0f, Mathf.Atan2(bend, 4f) * Mathf.Rad2Deg, 0f);

        bool onRoad = Mathf.Abs(lateralOffset) <= RoadHalfWidth - 0.5f;
        timeOffRoad = onRoad ? Mathf.Max(0f, timeOffRoad - Time.deltaTime) : timeOffRoad + Time.deltaTime;
        UpdateScenery(distance);
        UpdateCamera();

        if (hudText != null)
        {
            hudText.text = $"{activeRoute.From}  →  {activeRoute.To}    {distance:0} / {activeRoute.LengthMetres:0} m\n" +
                           $"Speed  {speed * 3.6f:0} km/h     Credits  {CareerProgress.Credits}     " +
                           $"Reputation  {CareerProgress.Reputation}";
        }

        if (noticeText != null)
        {
            noticeText.text = onRoad ? string.Empty : "SLOW DOWN — edge of the road";
            noticeText.color = new Color(1f, 0.72f, 0.31f);
        }

        if (distance >= activeRoute.LengthMetres)
        {
            FinishRoute();
        }
    }

    private void BuildLighting()
    {
        RenderSettings.ambientLight = new Color(0.63f, 0.70f, 0.78f);
        var lightObject = new GameObject("Mountain daylight");
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
        light.transform.rotation = Quaternion.Euler(42f, -32f, 0f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.68f, 0.76f, 0.81f);
        RenderSettings.fogDensity = 0.0025f;
    }

    private void BuildWorld()
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Himachal valley";
        ground.transform.position = new Vector3(0f, -0.15f, 1500f);
        ground.transform.localScale = new Vector3(75f, 1f, 320f);
        SetColor(ground, forest);
        Destroy(ground.GetComponent<Collider>());

        var roadObject = new GameObject("Winding mountain road");
        var roadMesh = roadObject.AddComponent<MeshFilter>();
        roadObject.AddComponent<MeshRenderer>().sharedMaterial = MakeMaterial(asphalt);
        roadMesh.mesh = CreateRoadMesh(4200f, 8f);

        var centerLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
        centerLine.name = "Road center markers";
        centerLine.transform.localScale = new Vector3(0.12f, 0.03f, 1.5f);
        SetColor(centerLine, new Color(0.95f, 0.86f, 0.46f));
        Destroy(centerLine.GetComponent<Collider>());
        for (float z = 4f; z < 4200f; z += 13f)
        {
            var marker = Instantiate(centerLine, new Vector3(RoadCenter(z, 0f), 0.025f, z), Quaternion.identity);
            marker.name = "Center line";
            scenery.Add(marker);
        }
        Destroy(centerLine);

        for (int i = 0; i < 80; i++)
        {
            float z = 18f + i * 48f;
            float side = i % 2 == 0 ? -1f : 1f;
            float x = RoadCenter(z, 0f) + side * (11f + (i % 5) * 2.4f);
            CreatePine(new Vector3(x, 0f, z), 4f + (i % 4) * 1.1f);
        }

        for (int i = 0; i < 18; i++)
        {
            float z = 80f + i * 235f;
            float side = i % 2 == 0 ? -1f : 1f;
            var mountain = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mountain.name = "Distant Himalayan slope";
            mountain.transform.position = new Vector3(RoadCenter(z, 0f) + side * 72f, 13f, z);
            mountain.transform.localScale = new Vector3(52f, 30f + (i % 4) * 8f, 80f);
            SetColor(mountain, new Color(0.35f, 0.43f, 0.47f));
            Destroy(mountain.GetComponent<Collider>());
            scenery.Add(mountain);
        }

        bus = CreateBus();
        var cameraObject = new GameObject("Driver follow camera");
        followCamera = cameraObject.transform;
        cameraObject.AddComponent<Camera>().fieldOfView = 65f;
        cameraObject.AddComponent<AudioListener>();
        for (int i = 0; i < scenery.Count; i++)
        {
            sceneryStartPositions.Add(scenery[i].transform.position);
        }
        UpdateCamera();
    }

    private void BuildInterface()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        var canvasObject = new GameObject("Game UI");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObject.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920f, 1080f);
        canvasObject.GetComponent<CanvasScaler>().matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        hudText = CreateText(canvas.transform, "Route HUD", 24, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(30f, -28f),
            new Vector2(-60f, 120f), Color.white);
        noticeText = CreateText(canvas.transform, "Driving notice", 28, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(700f, 60f), Color.white);

        menuPanel = CreatePanel(canvas.transform, "Career menu", new Color(0.035f, 0.08f, 0.10f, 0.94f));
        finishPanel = CreatePanel(canvas.transform, "Route complete", new Color(0.035f, 0.08f, 0.10f, 0.94f));

        steerLeft = CreateHoldControl(canvas.transform, "◀", new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(130f, 120f), new Vector2(150f, 150f));
        steerRight = CreateHoldControl(canvas.transform, "▶", new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(310f, 120f), new Vector2(150f, 150f));
        brake = CreateHoldControl(canvas.transform, "BRAKE", new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-300f, 125f), new Vector2(190f, 130f));
        accelerate = CreateHoldControl(canvas.transform, "ACCELERATE", new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-100f, 130f), new Vector2(190f, 150f));
        SetDrivingControls(false);
    }

    private void ShowCareerMenu()
    {
        driving = false;
        menuPanel.SetActive(true);
        finishPanel.SetActive(false);
        SetDrivingControls(false);
        ClearChildren(menuPanel.transform);

        CreateText(menuPanel.transform, "Title", 48, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.89f), new Vector2(0.5f, 0.89f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(1200f, 85f), Color.white).text = "HIMACHAL HIGHWAYS";
        CreateText(menuPanel.transform, "Subtitle", 24, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.81f), new Vector2(0.5f, 0.81f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(1200f, 55f), new Color(0.70f, 0.82f, 0.82f)).text =
            $"Unofficial HRTC-inspired bus career  •  {CareerProgress.Credits} credits  •  {CareerProgress.Reputation} reputation";

        for (int i = 0; i < HimachalRoute.All.Length; i++)
        {
            int routeIndex = i;
            HimachalRoute route = HimachalRoute.All[i];
            bool unlocked = CareerProgress.IsUnlocked(i);
            string label = unlocked
                ? $"{route.From}  →  {route.To}     {route.Name}\n{route.Scenery}  •  {route.LengthMetres:0} m  •  Difficulty {route.Difficulty:0.0}"
                : $"🔒  {route.From}  →  {route.To}     Complete the previous route to unlock";
            CreateButton(menuPanel.transform, $"Route {route.Name}", label,
                new Vector2(0.5f, 0.67f - i * 0.16f), new Vector2(900f, 120f),
                unlocked ? new Color(0.08f, 0.25f, 0.26f) : new Color(0.12f, 0.14f, 0.16f),
                unlocked ? (UnityEngine.Events.UnityAction)(() => StartRoute(routeIndex)) : null);
        }

        CreateText(menuPanel.transform, "Controls help", 21, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(1200f, 80f), Color.white).text =
            "Hold ACCELERATE to drive • steer with ◀ / ▶ • brake before tight bends\nKeyboard: WASD or arrow keys";
    }

    private void StartRoute(int routeIndex)
    {
        activeRouteIndex = routeIndex;
        activeRoute = HimachalRoute.All[routeIndex];
        distance = 0f;
        speed = 0f;
        lateralOffset = 0f;
        timeOffRoad = 0f;
        routeFinished = false;
        for (int i = 0; i < scenery.Count; i++)
        {
            scenery[i].transform.position = sceneryStartPositions[i];
        }
        bus.position = new Vector3(RoadCenter(0f, 0f), 0.25f, 0f);
        menuPanel.SetActive(false);
        finishPanel.SetActive(false);
        hudText.gameObject.SetActive(true);
        driving = true;
        SetDrivingControls(true);
        UpdateScenery(0f);
        UpdateCamera();
    }

    private void FinishRoute()
    {
        routeFinished = true;
        driving = false;
        int safeBonus = timeOffRoad < 3f ? 100 : 0;
        int reward = CareerProgress.CompleteRoute(activeRouteIndex, safeBonus);
        SetDrivingControls(false);
        finishPanel.SetActive(true);
        ClearChildren(finishPanel.transform);
        CreateText(finishPanel.transform, "Trip complete title", 48, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(1200f, 90f), Color.white).text = "TRIP COMPLETE";
        CreateText(finishPanel.transform, "Trip reward", 28, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(1200f, 100f), new Color(0.77f, 0.91f, 0.80f)).text =
            $"{activeRoute.From} → {activeRoute.To}\n+{reward} credits  •  +1 reputation" +
            (safeBonus > 0 ? "\nSafe-driving bonus earned" : "\nStay on the road for the safe-driving bonus");
        CreateButton(finishPanel.transform, "Continue career", "CONTINUE CAREER",
            new Vector2(0.5f, 0.35f), new Vector2(420f, 95f), new Color(0.10f, 0.40f, 0.33f),
            ShowCareerMenu);
    }

    private Mesh CreateRoadMesh(float length, float step)
    {
        int count = Mathf.CeilToInt(length / step) + 1;
        var vertices = new Vector3[count * 2];
        var triangles = new int[(count - 1) * 6];
        for (int i = 0; i < count; i++)
        {
            float z = i * step;
            float x = RoadCenter(z, 0f);
            vertices[i * 2] = new Vector3(x - RoadHalfWidth, 0f, z);
            vertices[i * 2 + 1] = new Vector3(x + RoadHalfWidth, 0f, z);
            if (i == count - 1)
            {
                continue;
            }

            int t = i * 6;
            int v = i * 2;
            triangles[t] = v;
            triangles[t + 1] = v + 2;
            triangles[t + 2] = v + 1;
            triangles[t + 3] = v + 1;
            triangles[t + 4] = v + 2;
            triangles[t + 5] = v + 3;
        }

        var mesh = new Mesh { name = "Curved highway mesh" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        return mesh;
    }

    private Transform CreateBus()
    {
        var root = new GameObject("HRTC-style hill bus").transform;
        CreatePart(root, PrimitiveType.Cube, new Vector3(0f, 1.65f, 0f), new Vector3(2.5f, 2.7f, 6.5f),
            new Color(0.77f, 0.16f, 0.10f), "Bus body");
        CreatePart(root, PrimitiveType.Cube, new Vector3(0f, 2.65f, 0.25f), new Vector3(2.3f, 0.9f, 3.6f),
            new Color(0.55f, 0.80f, 0.86f), "Passenger windows");
        CreatePart(root, PrimitiveType.Cube, new Vector3(0f, 3.02f, -2.65f), new Vector3(2.35f, 0.12f, 0.5f),
            new Color(0.94f, 0.86f, 0.25f), "Destination board");
        for (int side = -1; side <= 1; side += 2)
        {
            for (int axle = -1; axle <= 1; axle += 2)
            {
                var wheel = CreatePart(root, PrimitiveType.Cylinder,
                    new Vector3(side * 1.18f, 0.68f, axle * 2.1f), new Vector3(0.62f, 0.22f, 0.62f),
                    new Color(0.10f, 0.11f, 0.12f), "Wheel");
                wheel.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }
        foreach (var collider in root.GetComponentsInChildren<Collider>())
        {
            Destroy(collider);
        }
        return root;
    }

    private void CreatePine(Vector3 position, float height)
    {
        var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.transform.position = position + Vector3.up * (height * 0.18f);
        trunk.transform.localScale = new Vector3(0.45f, height * 0.2f, 0.45f);
        SetColor(trunk, new Color(0.31f, 0.22f, 0.16f));
        Destroy(trunk.GetComponent<Collider>());
        var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crown.transform.position = position + Vector3.up * (height * 0.55f);
        crown.transform.localScale = new Vector3(height * 0.52f, height, height * 0.52f);
        SetColor(crown, new Color(0.12f, 0.27f, 0.18f));
        Destroy(crown.GetComponent<Collider>());
        scenery.Add(trunk);
        scenery.Add(crown);
    }

    private void UpdateScenery(float currentDistance)
    {
        for (int i = 0; i < scenery.Count; i++)
        {
            GameObject item = scenery[i];
            if (item == null)
            {
                continue;
            }
            float z = item.transform.position.z;
            if (z < currentDistance - 70f)
            {
                item.transform.position = new Vector3(item.transform.position.x, item.transform.position.y, z + 4200f);
            }
        }
    }

    private void UpdateCamera()
    {
        if (bus == null || followCamera == null)
        {
            return;
        }

        Vector3 target = bus.position + new Vector3(0f, 7f, -12f);
        followCamera.position = Vector3.Lerp(followCamera.position, target, 8f * Time.deltaTime);
        followCamera.LookAt(bus.position + new Vector3(0f, 1.4f, 10f));
    }

    private static float RoadCenter(float z, float phase)
    {
        return Mathf.Sin(z * 0.0016f + phase) * RoadCurveAmount +
               Mathf.Sin(z * 0.0043f + phase * 0.7f) * 13f;
    }

    private GameObject CreatePanel(Transform parent, string name, Color color)
    {
        var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    private HoldButton CreateHoldControl(Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 position, Vector2 size)
    {
        var button = CreateButton(parent, label, label, anchorMin, size,
            new Color(0.03f, 0.07f, 0.09f, 0.82f), null);
        var rect = button.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.anchoredPosition = position;
        var hold = button.gameObject.AddComponent<HoldButton>();
        return hold;
    }

    private Button CreateButton(Transform parent, string name, string label, Vector2 anchor,
        Vector2 size, Color color, UnityEngine.Events.UnityAction action)
    {
        var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        var rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
        buttonObject.GetComponent<Image>().color = color;
        var button = buttonObject.GetComponent<Button>();
        if (action != null)
        {
            button.onClick.AddListener(action);
        }
        CreateText(buttonObject.transform, "Label", 22, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
        buttonObject.GetComponentInChildren<Text>().text = label;
        return button;
    }

    private Text CreateText(Transform parent, string name, int fontSize, TextAnchor alignment,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, Color color)
    {
        var textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        var rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Destroy(parent.GetChild(i).gameObject);
        }
    }

    private void SetDrivingControls(bool enabled)
    {
        if (steerLeft != null) steerLeft.gameObject.SetActive(enabled);
        if (steerRight != null) steerRight.gameObject.SetActive(enabled);
        if (brake != null) brake.gameObject.SetActive(enabled);
        if (accelerate != null) accelerate.gameObject.SetActive(enabled);
        if (hudText != null) hudText.gameObject.SetActive(enabled);
        if (noticeText != null) noticeText.gameObject.SetActive(enabled);
    }

    private static Transform CreatePart(Transform parent, PrimitiveType primitive, Vector3 position,
        Vector3 scale, Color color, string name)
    {
        var part = GameObject.CreatePrimitive(primitive);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        SetColor(part, color);
        return part.transform;
    }

    private static void SetColor(GameObject target, Color color)
    {
        target.GetComponent<Renderer>().sharedMaterial = MakeMaterial(color);
    }

    private static Material MakeMaterial(Color color)
    {
        if (Materials.TryGetValue(color, out Material cached))
        {
            return cached;
        }

        var shader = Shader.Find("Standard");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Lit");
        }
        var material = new Material(shader);
        material.color = color;
        Materials.Add(color, material);
        return material;
    }
}
