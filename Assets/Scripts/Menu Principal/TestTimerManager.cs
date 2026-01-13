using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

public class TestTimerManager : MonoBehaviour
{
    public static TestTimerManager Instance;

    private Text timerText;
    private float elapsedTime;
    private bool running;

    [Header("Referencia XR")]
    public Transform xrCamera;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            CrearPizarraTimer();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        if (!running) return;

        elapsedTime += Time.deltaTime;
        ActualizarUI();
    }

    public void StartTimer()
    {
        elapsedTime = 0f;
        running = true;
        ActualizarUI();
    }

    public void StopTimer()
    {
        running = false;
    }

    public float GetElapsedTime()
    {
        return elapsedTime;
    }
    public string GetFormattedTime()
    {
        int min = Mathf.FloorToInt(elapsedTime / 60f);
        int sec = Mathf.FloorToInt(elapsedTime % 60f);
        return $"{min:00}:{sec:00}";
    }

    // ================= UI =================
    void CrearPizarraTimer()
    {
        GameObject screenGO = new GameObject("TimerScreen");

        // POSICIÓN: de frente, arriba
        Vector3 offset =
            xrCamera.forward * 2.4f + // frente
            Vector3.up * 1.3f;        // altura

        screenGO.transform.position = xrCamera.position + offset;

        // ROTACIÓN: perfectamente de frente al niño
        screenGO.transform.rotation =
            Quaternion.LookRotation(screenGO.transform.position - xrCamera.position);

        Canvas canvas = screenGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = xrCamera.GetComponent<Camera>();
        screenGO.AddComponent<TrackedDeviceGraphicRaycaster>();

        //  MÁS GRANDE
        RectTransform rect = canvas.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(520, 160);   // más ancho y alto
        rect.localScale = Vector3.one * 0.0015f;  // más grande

        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(canvas.transform, false);

        Image img = panel.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.65f);

        RectTransform pRect = panel.GetComponent<RectTransform>();
        pRect.anchorMin = Vector2.zero;
        pRect.anchorMax = Vector2.one;
        pRect.offsetMin = Vector2.zero;
        pRect.offsetMax = Vector2.zero;

        GameObject textGO = new GameObject("TimerText");
        textGO.transform.SetParent(panel.transform, false);

        timerText = textGO.AddComponent<Text>();
        timerText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        timerText.fontSize = 42; // ?? MÁS GRANDE
        timerText.alignment = TextAnchor.MiddleCenter;
        timerText.color = Color.white;
        timerText.text = "00:00";

        RectTransform tRect = timerText.rectTransform;
        tRect.anchorMin = Vector2.zero;
        tRect.anchorMax = Vector2.one;
        tRect.offsetMin = Vector2.zero;
        tRect.offsetMax = Vector2.zero;
    }

    void ActualizarUI()
    {
        if (!timerText) return;

        int min = Mathf.FloorToInt(elapsedTime / 60);
        int sec = Mathf.FloorToInt(elapsedTime % 60);
        timerText.text = $" {min:00}:{sec:00}";
    }
}
