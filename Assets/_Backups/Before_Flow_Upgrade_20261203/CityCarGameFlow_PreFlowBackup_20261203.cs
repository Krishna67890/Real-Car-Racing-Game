#if false
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CityCarGameFlow : MonoBehaviour
{
    private enum ScreenMode { MainMenu, Garage, Settings, HowToPlay, Race, Pause, Results }
    private static readonly string[] CarNames = { "Fury", "Diesel", "Lagoon", "Zegato", "Megan", "Thunder", "Stranger", "Caravan" };
    private static readonly string[] Drivers = { "Krishna Patil", "Krutika Sonawne", "Girish Sonar", "Arti Shinde" };
    private static readonly float[] SpeedStats = { 95, 88, 90, 92, 75, 96, 89, 75 };
    private static readonly float[] AccelStats = { 91, 86, 89, 90, 75, 96, 88, 70 };
    private static readonly float[] HandlingStats = { 90, 85, 88, 91, 70, 87, 89, 72 };
    private static readonly float[] BrakeStats = { 85, 90, 88, 87, 95, 85, 89, 95 };

    private ScreenMode mode;
    private int selectedCar;
    private GameObject preview;
    private PlayerCarControler player;
    private Rigidbody playerBody;
    private CityRaceFinish finish;
    private Camera sceneCamera;
    private float previewZoom = 1f;
    private float lastMouseX;
    private ScreenMode modeBeforeSettings = ScreenMode.MainMenu;

    private float masterVolume = 0.8f;
    private float nextRankUpdate;
    private float courseProgress;
    private int currentPosition = 1;
    private GUIStyle titleStyle, headingStyle, bodyStyle, buttonStyle, smallStyle;
    private readonly List<Vector3[]> paths = new List<Vector3[]>();

    private bool IsRaceScene => SceneManager.GetActiveScene().name != "Garage";

    private void Awake()
    {
        selectedCar = Mathf.Clamp(PlayerPrefs.GetInt("SelectedCarIndex", 0), 0, CarNames.Length - 1);
        masterVolume = PlayerPrefs.GetFloat("MasterVolume", 0.8f);
        AudioListener.volume = masterVolume;;
        sceneCamera = GetComponent<Camera>();
        if (sceneCamera == null) sceneCamera = Camera.main;
        if (IsRaceScene)
        {
            mode = ScreenMode.Race;
            SetupRaceScene();
        }
        else
        {
            mode = PlayerPrefs.GetInt("OpenGarageOnLoad", 0) == 1 ? ScreenMode.Garage : ScreenMode.MainMenu;
            PlayerPrefs.SetInt("OpenGarageOnLoad", 0);
            SetupGaragePreview();
        }
    }

    private void Start()
    {
        if (IsRaceScene) return;
        PlayerPrefs.SetInt("OpenGarageOnLoad", 0);
    }

private void Update()
    {
        if (preview != null && mode == ScreenMode.Garage)
        {
            if (Input.GetMouseButtonDown(0)) lastMouseX = Input.mousePosition.x;
            if (Input.GetMouseButton(0))
            {
                float delta = Input.mousePosition.x - lastMouseX;
                preview.transform.Rotate(Vector3.up, delta * 0.55f, Space.World);
                lastMouseX = Input.mousePosition.x;
            }
            else preview.transform.Rotate(Vector3.up, 10f * Time.unscaledDeltaTime, Space.World);

            if (Input.mouseScrollDelta.y != 0f)
            {
                previewZoom = Mathf.Clamp(previewZoom - Input.mouseScrollDelta.y * 0.08f, 0.7f, 1.6f);
                preview.transform.localScale = Vector3.one * (1.25f * previewZoom);
            }
        }

        if (mode == ScreenMode.Settings && modeBeforeSettings == ScreenMode.Pause)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) mode = ScreenMode.Pause;
            return;
        }
        if (mode != ScreenMode.Race && mode != ScreenMode.Pause) return;

        if (finish == null) finish = FindFirstObjectByType<CityRaceFinish>();
        if (finish != null && finish.RaceFinished)
        {
            mode = ScreenMode.Results;
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (mode == ScreenMode.Pause) ResumeRace();
            else PauseRace();
        }

        if (Time.unscaledTime >= nextRankUpdate)
        {
            nextRankUpdate = Time.unscaledTime + 0.2f;
            UpdateRacePosition();
        }
    }

    private void SetupGaragePreview()
    {
        GameObject prefab = Resources.Load<GameObject>("CityCars/" + CarNames[selectedCar]);
        if (prefab == null) return;
        Vector3 position = sceneCamera != null ? sceneCamera.transform.position + sceneCamera.transform.forward * 9f : new Vector3(0f, 0f, 2f);
        position.y = 0f;
        preview = Instantiate(prefab, position, Quaternion.identity);
        preview.name = "GaragePreview_" + CarNames[selectedCar];
        preview.transform.localScale *= 1.25f;
        previewZoom = 1f;
    }

    private void SelectCar(int step)
    {
        selectedCar = (selectedCar + step + CarNames.Length) % CarNames.Length;
        PlayerPrefs.SetInt("SelectedCarIndex", selectedCar);
        PlayerPrefs.Save();
        if (preview != null) Destroy(preview);
        SetupGaragePreview();
    }

    private void StartTrialRace()
    {
        PlayerPrefs.SetInt("SelectedCarIndex", selectedCar);
        PlayerPrefs.SetInt("OpenGarageOnLoad", 0);
        PlayerPrefs.Save();
        Time.timeScale = 1f;
        SceneManager.LoadScene("scene_day");
    }

private void SetupRaceScene()
    {
        player = FindFirstObjectByType<PlayerCarControler>();
        if (player != null)
        {
            playerBody = player.GetComponent<Rigidbody>();
            GameObject prefab = Resources.Load<GameObject>("CityCars/" + CarNames[selectedCar]);
            if (prefab != null)
            {
                Transform body = player.transform.Find("Body");
                Transform parent = body != null ? body : player.transform;
                if (body != null)
                    foreach (Renderer renderer in body.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
                GameObject visual = Instantiate(prefab, parent);
                visual.name = "SelectedCarVisual_" + CarNames[selectedCar];
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one;
            }

            player.accelerationForce = Mathf.Lerp(240f, 390f, AccelStats[selectedCar] / 100f);
            player.wheelsTorque = Mathf.Lerp(24f, 38f, HandlingStats[selectedCar] / 100f);
        }

        finish = FindFirstObjectByType<CityRaceFinish>();
        Timer timer = FindFirstObjectByType<Timer>();
        if (timer != null && player != null) timer.playerCarController = player;

        OpponentCarWaypoints[] racers = FindObjectsOfType<OpponentCarWaypoints>(true);
        foreach (OpponentCarWaypoints racer in racers)
        {
            Waypoint start = racer.currentWaypoint;
            if (start == null) continue;
            while (start.previousWaypoint != null) start = start.previousWaypoint;
            var points = new List<Vector3>();
            Waypoint node = start;
            int guard = 0;
            while (node != null && guard++ < 512)
            {
                points.Add(node.transform.position);
                node = node.nextWaypoint;
            }
            if (points.Count >= 2) paths.Add(points.ToArray());
        }
    }

    private void UpdateRacePosition()
    {
        if (player == null) return;
        courseProgress = Progress(player.transform.position);
        currentPosition = 1;
        foreach (OpponentCarWaypoints racer in FindObjectsOfType<OpponentCarWaypoints>(true))
        {
            if (racer == null || racer.OpponentCar == null) continue;
            if (Progress(racer.OpponentCar.transform.position) > courseProgress + 0.005f) currentPosition++;
        }
        currentPosition = Mathf.Clamp(currentPosition, 1, 4);
    }

    private float Progress(Vector3 position)
    {
        float best = 0f;
        float bestDistance = float.MaxValue;
        foreach (Vector3[] path in paths)
        {
            float total = 0f;
            for (int i = 1; i < path.Length; i++) total += Vector3.Distance(path[i - 1], path[i]);
            if (total <= 0.001f) continue;

            float walked = 0f;
            for (int i = 1; i < path.Length; i++)
            {
                Vector3 a = path[i - 1];
                Vector3 segment = path[i] - a;
                float length = segment.magnitude;
                if (length <= 0.001f) continue;
                float t = Mathf.Clamp01(Vector3.Dot(position - a, segment) / (length * length));
                float distance = Vector3.Distance(position, a + segment * t);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = (walked + length * t) / total;
                }
                walked += length;
            }
        }
        return best;
    }

    private void OpenSettings()
    {
        modeBeforeSettings = mode;
        mode = ScreenMode.Settings;
    }

    private void CloseSettings()
    {
        mode = modeBeforeSettings;
    }

    private void PauseRace()
    {
        mode = ScreenMode.Pause;
        Time.timeScale = 0f;
    }

    private void ResumeRace()
    {
        Time.timeScale = 1f;
        mode = ScreenMode.Race;
    }

    private void RestartRace()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void GoToGarage()
    {
        Time.timeScale = 1f;
        PlayerPrefs.SetInt("OpenGarageOnLoad", 1);
        SceneManager.LoadScene("Garage");
    }

    private void GoToMainMenu()
    {
        Time.timeScale = 1f;
        PlayerPrefs.SetInt("OpenGarageOnLoad", 0);
        SceneManager.LoadScene("Garage");
    }

    private void OnGUI()
    {
        EnsureStyles();
        if (mode == ScreenMode.Race) DrawRaceHud();
        else if (mode == ScreenMode.Pause) DrawPause();
        else if (mode == ScreenMode.Results) DrawResults();
        else DrawMenu();
    }

    private void DrawMenu()
    {
        GUI.color = new Color(0.035f, 0.055f, 0.075f, 0.90f);
        GUI.Box(new Rect(24, 24, Mathf.Min(520, Screen.width * 0.44f), Screen.height - 48), GUIContent.none);
        GUI.color = Color.white;
        GUILayout.BeginArea(new Rect(54, 50, Mathf.Min(460, Screen.width * 0.39f), Screen.height - 100));
        GUILayout.Label("CITY CAR", titleStyle);
        GUILayout.Label("RACING", headingStyle);
        GUILayout.Space(12);
        GUILayout.Label("TRIAL SERIES  /  CITY CIRCUIT", smallStyle);
        GUILayout.Space(24);

        if (mode == ScreenMode.MainMenu)
        {
            if (MenuButton("PLAY", true)) mode = ScreenMode.Garage;
            if (MenuButton("GARAGE", false)) mode = ScreenMode.Garage;
                        if (MenuButton("SETTINGS", false)) OpenSettings();;
            if (MenuButton("HOW TO PLAY", false)) mode = ScreenMode.HowToPlay;
            if (MenuButton("QUIT", false)) Application.Quit();
        }
        else if (mode == ScreenMode.Garage)
        {
            GUILayout.Label("SELECT YOUR CAR", headingStyle);
            GUILayout.Label(CarNames[selectedCar].ToUpperInvariant() + "   /   " + (selectedCar + 1) + " OF " + CarNames.Length, bodyStyle);
            GUILayout.BeginHorizontal();
            if (MenuButton("PREVIOUS", false)) SelectCar(-1);
            if (MenuButton("NEXT", false)) SelectCar(1);
            GUILayout.EndHorizontal();
            GUILayout.Space(8);
            GUILayout.Label("TOP SPEED     " + SpeedStats[selectedCar] + " km/h", bodyStyle);
            GUILayout.Label("ACCELERATION  " + AccelStats[selectedCar] + " / 100", bodyStyle);
            GUILayout.Label("HANDLING      " + HandlingStats[selectedCar] + " / 100", bodyStyle);
            GUILayout.Label("BRAKING       " + BrakeStats[selectedCar] + " / 100", bodyStyle);
            GUILayout.Label("DRIVER        " + Drivers[0], smallStyle);
;
            GUILayout.Space(16);
            if (MenuButton("START TRIAL RACE", true)) StartTrialRace();
            GUILayout.BeginHorizontal();
            if (MenuButton("MAIN MENU", false)) mode = ScreenMode.MainMenu;
                        if (MenuButton("SETTINGS", false)) OpenSettings();;
            GUILayout.EndHorizontal();
        }
        else if (mode == ScreenMode.Settings)
        {
            GUILayout.Label("SETTINGS", headingStyle);
            GUILayout.Space(12);
            GUILayout.Label("MASTER VOLUME", bodyStyle);
            masterVolume = GUILayout.HorizontalSlider(masterVolume, 0f, 1f, GUILayout.Height(28));
            AudioListener.volume = masterVolume;
            GUILayout.Label(Mathf.RoundToInt(masterVolume * 100f) + "%", smallStyle);
            GUILayout.Space(14);
            if (MenuButton("BACK", true)) CloseSettings();;
        }
        else if (mode == ScreenMode.HowToPlay)
        {
            GUILayout.Label("HOW TO PLAY", headingStyle);
            GUILayout.Space(12);
            GUILayout.Label("W / UP ARROW     Accelerate", bodyStyle);
            GUILayout.Label("S / DOWN ARROW   Brake / reverse", bodyStyle);
            GUILayout.Label("A D / LEFT RIGHT Steer", bodyStyle);
            GUILayout.Label("SPACE            Handbrake", bodyStyle);
            GUILayout.Label("ESC              Pause / resume", bodyStyle);
            GUILayout.Space(16);
            if (MenuButton("BACK", true)) mode = ScreenMode.MainMenu;
        }
        GUILayout.EndArea();
    }

    private bool MenuButton(string label, bool primary)
    {
        GUI.backgroundColor = primary ? new Color(0.94f, 0.30f, 0.08f, 1f) : new Color(0.13f, 0.20f, 0.26f, 1f);
        bool clicked = GUILayout.Button(label, buttonStyle, GUILayout.Height(42), GUILayout.ExpandWidth(true));
        GUI.backgroundColor = Color.white;
        GUILayout.Space(5);
        return clicked;
    }

private void DrawRaceHud()
    {
        GUI.color = new Color(0.02f, 0.04f, 0.055f, 0.84f);
        GUI.Box(new Rect(18, 18, 310, 132), GUIContent.none);
        GUI.color = Color.white;
        GUILayout.BeginArea(new Rect(34, 28, 278, 118));
        GUILayout.Label("TRIAL RACE   /   CITY CIRCUIT", smallStyle);
        GUILayout.BeginHorizontal();
        float speed = playerBody != null ? playerBody.linearVelocity.magnitude * 3.6f : 0f;
        GUILayout.Label(Mathf.RoundToInt(speed).ToString("000") + " <size=16>KM/H</size>", headingStyle);
        GUILayout.Label(currentPosition + " / 4", titleStyle);
        GUILayout.EndHorizontal();
        GUILayout.Label("TIME   " + FormatTime(CurrentRaceTime()), smallStyle);
        GUILayout.Label("PROGRESS   " + Mathf.RoundToInt(courseProgress * 100f) + "%", smallStyle);
        GUILayout.EndArea();

        GUI.backgroundColor = new Color(0.94f, 0.30f, 0.08f, 1f);
        if (GUI.Button(new Rect(Screen.width - 132, 22, 112, 42), "PAUSE", buttonStyle)) PauseRace();
        GUI.backgroundColor = Color.white;
        DrawDriverNameplates();
    }

    private void DrawDriverNameplates()
    {
        if (sceneCamera == null) return;
        if (player != null) DrawDriverNameplate(player.transform, Drivers[0]);
        OpponentCarWaypoints[] racers = FindObjectsOfType<OpponentCarWaypoints>(true);
        foreach (OpponentCarWaypoints racer in racers)
        {
            if (racer == null || racer.OpponentCar == null) continue;
            string objectName = racer.OpponentCar.name.ToLowerInvariant();
            string driver = objectName.Contains("opponentcar2") ? Drivers[3] :
                            objectName.Contains("opponentcar1") ? Drivers[2] : Drivers[1];
            DrawDriverNameplate(racer.OpponentCar.transform, driver);
        }
    }

    private void DrawDriverNameplate(Transform target, string driver)
    {
        Vector3 screen = sceneCamera.WorldToScreenPoint(target.position + Vector3.up * 2.2f);
        if (screen.z <= 0f) return;
        Rect label = new Rect(screen.x - 90f, Screen.height - screen.y - 18f, 180f, 24f);
        GUI.color = new Color(0.02f, 0.04f, 0.055f, 0.9f);
        GUI.Box(label, GUIContent.none);
        GUI.color = Color.white;
        GUI.Label(label, driver, smallStyle);
    }

private void DrawPause()
    {
        DrawCenterPanel("RACE PAUSED", () =>
        {
            if (MenuButton("RESUME", true)) ResumeRace();
            if (MenuButton("RESTART", false)) RestartRace();
            if (MenuButton("SETTINGS", false)) OpenSettings();
            if (MenuButton("EXIT TO GARAGE", false)) GoToGarage();
            if (MenuButton("MAIN MENU", false)) GoToMainMenu();
        });
    }

    private void DrawResults()
    {
        int place = finish != null ? finish.PlayerPosition : PlayerPrefs.GetInt("LastRacePosition", 4);
        float time = finish != null ? finish.FinishTime : PlayerPrefs.GetFloat("LastRaceTime", CurrentRaceTime());
        string winner = finish != null ? finish.WinnerName : PlayerPrefs.GetString("LastRaceWinner", "Krishna Patil");
        int reward = place == 1 ? 1000 : place == 2 ? 500 : place == 3 ? 250 : 100;

        GUI.color = new Color(0.02f, 0.04f, 0.055f, 0.94f);
        GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none);
        GUI.color = Color.white;
        DrawCenterPanel(place == 1 ? "YOU WIN" : "RACE FINISHED", () =>
        {
            GUILayout.Label(place == 1 ? "TRIAL RACE CHAMPION" : "BETTER LUCK NEXT TIME", bodyStyle);
            GUILayout.Space(10);
            GUILayout.Label("FINAL POSITION     " + place + " / 4", bodyStyle);
            GUILayout.Label("RACE TIME          " + FormatTime(time), bodyStyle);
            GUILayout.Label("WINNER             " + winner, bodyStyle);
            GUILayout.Label("REWARD             " + reward + " CREDITS", bodyStyle);
            GUILayout.Space(14);
            if (MenuButton("REPLAY", true)) RestartRace();
            if (MenuButton("GARAGE", false)) GoToGarage();
            if (MenuButton("MAIN MENU", false)) GoToMainMenu();
        });
    }

    private void DrawCenterPanel(string title, System.Action content)
    {
        float width = Mathf.Min(480, Screen.width - 40);
        float height = Mathf.Min(430, Screen.height - 40);
        float x = (Screen.width - width) * 0.5f;
        float y = (Screen.height - height) * 0.5f;
        GUI.color = new Color(0.035f, 0.055f, 0.075f, 0.96f);
        GUI.Box(new Rect(x, y, width, height), GUIContent.none);
        GUI.color = Color.white;
        GUILayout.BeginArea(new Rect(x + 32, y + 24, width - 64, height - 48));
        GUILayout.Label(title, titleStyle);
        GUILayout.Space(18);
        content();
        GUILayout.EndArea();
    }

private float CurrentRaceTime()
    {
        if (finish != null && finish.FinishTime > 0f) return finish.FinishTime;
        Timer timer = FindFirstObjectByType<Timer>();
        return timer != null ? timer.RaceElapsedTime : 0f;
    }

private static string FormatTime(float seconds)
    {
        int minutes = Mathf.FloorToInt(seconds / 60f);
        float remainder = seconds - minutes * 60f;
        return minutes.ToString("00") + ":" + remainder.ToString("00.00");
    }

    private void EnsureStyles()
    {
        if (titleStyle != null) return;
        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, richText = true };
        headingStyle = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, richText = true };
        bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleLeft, richText = true, wordWrap = true };
        smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, richText = true };
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
    }
}

#endif