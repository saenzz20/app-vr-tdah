using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.UI;

public class MenuPrincipalManager : MonoBehaviour
{
    [Header("Referencia XR")]
    public Transform xrCamera;

    [Header("Fases (GameObjects)")]
    public GameObject phase1ManagerGO;
    public GameObject phase2ManagerGO;
    public GameObject phase3ManagerGO;
    public GameObject phase4ManagerGO;
    public GameObject phase5ManagerGO;

    [Header("Audio Ambiente")]
    public AudioClip audioAmbiente;

    private AudioSource audioSource;
    private GameObject menuGO;

    [Header("Mini Menú Global")]
    private GameObject miniMenuGO;


    private GameObject confirmExitGO;
    private bool estabaEnJuego = false;

    private GameObject progresoGO;
    public enum EstadoFase
    {
        Incompleta,
        EnProgreso,
        Completada
    }

    void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 0.35f;
    }

    void Start()
    {
        AsegurarEventSystem();
        ApagarFases();
        CrearMenu();
        CrearMiniMenuGlobal();
        ReproducirAmbiente();
    }

    void ReproducirAmbiente()
    {
        if (audioAmbiente)
        {
            audioSource.clip = audioAmbiente;
            audioSource.volume = 0.1f; // ?? volumen reducido (0.0 – 1.0)
            audioSource.loop = true;   // opcional si es ambiente
            audioSource.Play();
        }
    }


    void ApagarFases()
    {
        if (phase1ManagerGO) phase1ManagerGO.SetActive(false);
        if (phase2ManagerGO) phase2ManagerGO.SetActive(false);
        if (phase3ManagerGO) phase3ManagerGO.SetActive(false);
        if (phase4ManagerGO) phase4ManagerGO.SetActive(false);
        if (phase5ManagerGO) phase5ManagerGO.SetActive(false);
    }

    void AsegurarEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null) return;

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<XRUIInputModule>();
    }

    // =====================================================
    // MENÚ PRINCIPAL
    void CrearMenu()
    {
        menuGO = new GameObject("Menu_TEDEQUEST");
        menuGO.transform.SetParent(xrCamera, false);
        menuGO.transform.localPosition = new Vector3(0f, -0.05f, 1.4f);
        menuGO.transform.localRotation = Quaternion.identity;

        Canvas canvas = menuGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = xrCamera.GetComponent<Camera>();

        menuGO.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform cRect = canvas.GetComponent<RectTransform>();
        cRect.sizeDelta = new Vector2(1200, 560);
        cRect.localScale = Vector3.one * 0.00125f;

        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(canvas.transform, false);

        Image panelImg = panel.AddComponent<Image>();
        panelImg.color = new Color(0.09f, 0.18f, 0.30f, 0.95f);

        Outline panelOutline = panel.AddComponent<Outline>();
        panelOutline.effectColor = new Color(1, 1, 1, 0.15f);
        panelOutline.effectDistance = new Vector2(5, -5);

        RectTransform pRect = panel.GetComponent<RectTransform>();
        pRect.anchorMin = new Vector2(0f, 0f);  // esquina inferior izquierda
        pRect.anchorMax = new Vector2(1f, 1f);  // mantiene tamaño relativo
        pRect.offsetMin = new Vector2(0f, 0f);  // margen inferior-izquierda
        pRect.offsetMax = new Vector2(-0f, -0f); // margen superior-derecha


        CrearTexto(panel.transform, "BIENVENIDO A TEDEQUEST", 56,
            new Vector2(0, 0.72f), new Vector2(1, 0.92f),
            FontStyle.Bold, new Color(0.35f, 0.75f, 1f));

        CrearTexto(panel.transform, "Juegos de Atención y Lógica", 24,
            new Vector2(0, 0.62f), new Vector2(1, 0.72f),
            FontStyle.Bold, Color.white);

        CrearTexto(panel.transform, "Elige una opción para comenzar", 20,
            new Vector2(0, 0.55f), new Vector2(1, 0.62f),
            FontStyle.Normal, new Color(0.85f, 0.85f, 0.85f));

        Transform fila = CrearFila(panel.transform,
            new Vector2(0, 0.18f), new Vector2(1, 0.45f));

        CrearBoton(fila, "JUGAR", new Color(0.15f, 0.75f, 0.45f), IniciarJuego);
        CrearBoton(fila, "PROGRESO", new Color(0.2f, 0.45f, 0.85f), MostrarProgreso);
        CrearBoton(fila, "SALIR", new Color(0.8f, 0.3f, 0.3f), Salir);
    }

    void IniciarJuego()
    {
        estabaEnJuego = true; // ?? CLAVE

        menuGO.SetActive(false);
        miniMenuGO.SetActive(true);

        TestTimerManager.Instance?.StartTimer();

        if (phase1ManagerGO)
        {
            phase1ManagerGO.SetActive(true);
            phase1ManagerGO.GetComponent<Phase1Manager>().IniciarFase1();
        }
    }

    void MostrarProgreso()
    {
        if (progresoGO != null)
        {
            progresoGO.SetActive(true);
            menuGO.SetActive(false);
            return;
        }

        progresoGO = new GameObject("Panel_Progreso");
        progresoGO.transform.SetParent(xrCamera, false);
        progresoGO.transform.localPosition = new Vector3(0f, -0.05f, 1.4f);
        progresoGO.transform.localRotation = Quaternion.identity;

        Canvas canvas = progresoGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = xrCamera.GetComponent<Camera>();

        progresoGO.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform cRect = canvas.GetComponent<RectTransform>();
        cRect.sizeDelta = new Vector2(1200, 560);
        cRect.localScale = Vector3.one * 0.00125f;

        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(canvas.transform, false);

        Image img = panel.AddComponent<Image>();
        img.color = new Color(0.07f, 0.12f, 0.22f, 0.95f);

        RectTransform pRect = panel.GetComponent<RectTransform>();
        pRect.anchorMin = Vector2.zero;
        pRect.anchorMax = Vector2.one;
        pRect.offsetMin = Vector2.zero;
        pRect.offsetMax = Vector2.zero;

        // TÍTULO
        CrearTexto(panel.transform,
            "PROGRESO DEL JUGADOR",
            40,
            new Vector2(0, 0.75f),
            new Vector2(1, 0.92f),
            FontStyle.Bold,
            Color.cyan
        );

        // INFO DE FASES
        CrearTexto(panel.transform,
            ObtenerTextoProgreso(),
            24,
            new Vector2(0.1f, 0.3f),
            new Vector2(0.9f, 0.7f),
            FontStyle.Normal,
            Color.white
        );

        // BOTÓN VOLVER
        Transform fila = CrearFila(panel.transform,
            new Vector2(0.3f, 0.08f),
            new Vector2(0.7f, 0.22f));

        CrearBoton(fila, "VOLVER", new Color(0.2f, 0.6f, 0.9f), CerrarProgreso);

        menuGO.SetActive(false);
    }
    string ObtenerEstadoTexto(GameObject phaseGO)
    {
        if (phaseGO == null) return "? Pendiente";

        var phase1 = phaseGO.GetComponent<Phase1Manager>();
        if (phase1 != null) return TraducirEstado(phase1.estado);

        var phase2 = phaseGO.GetComponent<Phase2Manager>();
        if (phase2 != null) return TraducirEstado(phase2.estado);

        var phase3 = phaseGO.GetComponent<Phase3Manager>();
        if (phase3 != null) return TraducirEstado(phase3.estado);

        var phase4 = phaseGO.GetComponent<Phase4Manager>();
        if (phase4 != null) return TraducirEstado(phase4.estado);

        var phase5 = phaseGO.GetComponent<Phase5Manager>();
        if (phase5 != null) return TraducirEstado(phase5.estado);

        return "? Incompleta";
    }
    string TraducirEstado(EstadoFase estado)
    {
        switch (estado)
        {
            case EstadoFase.EnProgreso:
                return "? En progreso";
            case EstadoFase.Completada:
                return "? Completada";
            default:
                return "? Incompleta";
        }
    }

    string ObtenerTextoProgreso()
    {
        string txt = "";

        txt += $"Fase 1: {ObtenerEstadoTexto(phase1ManagerGO)}\n";
        txt += $"Fase 2: {ObtenerEstadoTexto(phase2ManagerGO)}\n";
        txt += $"Fase 3: {ObtenerEstadoTexto(phase3ManagerGO)}\n";
        txt += $"Fase 4: {ObtenerEstadoTexto(phase4ManagerGO)}\n";
        txt += $"Fase 5: {ObtenerEstadoTexto(phase5ManagerGO)}\n\n";

        if (TestTimerManager.Instance != null)
            txt += $"Tiempo total: {TestTimerManager.Instance.GetFormattedTime()}";

        return txt;
    }

    void CerrarProgreso()
    {
        progresoGO.SetActive(false);
        Time.timeScale = 1f;

        if (estabaEnJuego)
        {
            miniMenuGO.SetActive(true);

            // ?? Reactivar SOLO la fase activa
            if (phase1ManagerGO && phase1ManagerGO.activeSelf)
                phase1ManagerGO.GetComponent<Phase1Manager>()?.MostrarPantalla();

            // Las demás fases NO necesitan forzar pantalla
        }
        else
        {
            menuGO.SetActive(true);
        }
    }

    void Salir()
    {
        #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }


    // =====================================================
    // MINI MENÚ GLOBAL (ESQUINA)
    void CrearMiniMenuGlobal()
    {
        miniMenuGO = new GameObject("MiniMenu_Global");
        miniMenuGO.transform.SetParent(xrCamera, false);

        // ?? esquina inferior derecha
        float posX = 0.95f;     // horizontal
        float posY = -0.45f;    // altura
        float posZ = 1.35f;     // distancia frente a la cámara

        miniMenuGO.transform.localPosition = new Vector3(posX, posY, posZ);
        miniMenuGO.transform.localRotation = Quaternion.identity;

        // CANVAS
        Canvas canvas = miniMenuGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = xrCamera.GetComponent<Camera>();

        miniMenuGO.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform cRect = canvas.GetComponent<RectTransform>();
        cRect.sizeDelta = new Vector2(260, 90);
        cRect.localScale = Vector3.one * 0.0011f;

        // PANEL PRINCIPAL
        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(canvas.transform, false);

        Image img = panel.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.3f); // más transparente

        RectTransform pRect = panel.GetComponent<RectTransform>();
        pRect.anchorMin = Vector2.zero;
        pRect.anchorMax = Vector2.one;
        pRect.offsetMin = Vector2.zero;
        pRect.offsetMax = Vector2.zero;

        // FILA DE BOTONES
        Transform fila = CrearFila(panel.transform,
            new Vector2(0.05f, 0.1f),
            new Vector2(0.95f, 0.9f));

        // BOTONES MODERNOS: circulares y transparentes
        CrearBotonCircular(fila, "MENÚ", new Color(0.2f, 0.45f, 0.85f, 0.6f), VolverMenuPrincipal);
        CrearBotonCircular(fila, "SALIR", new Color(0.8f, 0.3f, 0.3f, 0.6f), MostrarConfirmarSalir);

        miniMenuGO.SetActive(false);
    }

    // =====================================================
    // BOTÓN CIRCULAR MODERNO SIN SPRITE
    void CrearBotonCircular(Transform parent, string texto, Color baseColor, UnityEngine.Events.UnityAction accion)
    {
        GameObject btn = new GameObject(texto);
        btn.transform.SetParent(parent, false);

        // Imagen transparente
        Image img = btn.AddComponent<Image>();
        img.color = baseColor;  // el alpha controla transparencia
        img.raycastTarget = true;

        // Botón
        Button b = btn.AddComponent<Button>();
        b.onClick.AddListener(accion);

        ColorBlock cb = b.colors;
        cb.normalColor = baseColor;
        cb.highlightedColor = new Color(baseColor.r, baseColor.g, baseColor.b, 0.8f);
        cb.pressedColor = new Color(baseColor.r, baseColor.g, baseColor.b, 0.5f);
        cb.selectedColor = cb.highlightedColor;
        b.colors = cb;

        RectTransform r = btn.GetComponent<RectTransform>();
        r.sizeDelta = new Vector2(60, 60); // cuadrado, se ve como círculo si alpha + color

        // Texto del botón
        CrearTexto(btn.transform, texto, 16,
            Vector2.zero, Vector2.one,
            FontStyle.Bold, Color.white);
    }

    void VolverMenuPrincipal()
    {
        // ?? LIMPIAR PANTALLAS DE FASES
        if (phase1ManagerGO && phase1ManagerGO.activeSelf)
        {
            Phase1Manager p1 = phase1ManagerGO.GetComponent<Phase1Manager>();
            if (p1 != null) p1.ApagarPantalla();
        }

        if (phase2ManagerGO && phase2ManagerGO.activeSelf)
        {
            Phase2Manager p2 = phase2ManagerGO.GetComponent<Phase2Manager>();
            if (p2 != null) p2.ApagarPantalla();
        }

        if (phase3ManagerGO && phase3ManagerGO.activeSelf)
        {
            Phase3Manager p3 = phase3ManagerGO.GetComponent<Phase3Manager>();
            if (p3 != null) p3.ApagarPantalla();
        }

        if (phase4ManagerGO && phase4ManagerGO.activeSelf)
        {
            Phase4Manager p4 = phase4ManagerGO.GetComponent<Phase4Manager>();
            if (p4 != null) p4.ApagarPantalla();
        }

        if (phase5ManagerGO && phase5ManagerGO.activeSelf)
        {
            Phase5Manager p5 = phase5ManagerGO.GetComponent<Phase5Manager>();
            if (p5 != null) p5.ApagarPantalla();
        }

        // ?? APAGAR FASES
        ApagarFases();

        // ?? MOSTRAR MENÚ
        miniMenuGO.SetActive(false);
        menuGO.SetActive(true);

        TestTimerManager.Instance?.StopTimer();
    }
    void MostrarConfirmarSalir()
    {

        Time.timeScale = 0f;

        if (phase1ManagerGO && phase1ManagerGO.activeSelf)
        {
            Phase1Manager p1 = phase1ManagerGO.GetComponent<Phase1Manager>();
            if (p1 != null)
            {
                p1.PausarFase();
                p1.OcultarPantalla(); // ?? CLAVE
            }
        }

        miniMenuGO.SetActive(false);
        menuGO.SetActive(false);

        if (confirmExitGO != null)
        {
            confirmExitGO.SetActive(true);
            return;
        }

        confirmExitGO = new GameObject("ConfirmExitPanel");
        confirmExitGO.transform.SetParent(xrCamera, false);
        confirmExitGO.transform.localPosition = new Vector3(0f, -0.05f, 1.4f);
        confirmExitGO.transform.localRotation = Quaternion.identity;

        Canvas canvas = confirmExitGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = xrCamera.GetComponent<Camera>();

        confirmExitGO.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform cRect = canvas.GetComponent<RectTransform>();
        cRect.sizeDelta = new Vector2(1200, 560);
        cRect.localScale = Vector3.one * 0.00125f;


        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(canvas.transform, false);

        Image img = panel.AddComponent<Image>();
        img.color = new Color(0.05f, 0.08f, 0.15f, 0.95f);

        RectTransform pRect = panel.GetComponent<RectTransform>();
        pRect.anchorMin = Vector2.zero;
        pRect.anchorMax = Vector2.one;
        pRect.offsetMin = Vector2.zero;
        pRect.offsetMax = Vector2.zero;

        CrearTexto(panel.transform,
            "¿Deseas salir del juego?",
            26,
            new Vector2(0.05f, 0.55f),
            new Vector2(0.95f, 0.85f),
            FontStyle.Bold,
            Color.white
        );

        Transform fila = CrearFila(panel.transform,
            new Vector2(0.15f, 0.1f),
            new Vector2(0.85f, 0.45f));

        CrearBoton(fila, "CANCELAR", new Color(0.4f, 0.6f, 0.8f), CancelarSalir);
        CrearBoton(fila, "SALIR", new Color(0.85f, 0.3f, 0.3f), Salir);
    }


    void CancelarSalir()
    {
        Time.timeScale = 1f;

        if (phase1ManagerGO && phase1ManagerGO.activeSelf)
        {
            Phase1Manager p1 = phase1ManagerGO.GetComponent<Phase1Manager>();
            if (p1 != null)
            {
                p1.ReanudarFase();
                // ?? NO mostrar pantalla de instrucciones
            }
        }

        confirmExitGO.SetActive(false);
        miniMenuGO.SetActive(true);
    }


    // =====================================================
    // HELPERS
    void CrearBoton(Transform parent, string texto, Color baseColor, UnityEngine.Events.UnityAction accion)
    {
        GameObject btn = new GameObject(texto);
        btn.transform.SetParent(parent, false);

        Image img = btn.AddComponent<Image>();
        img.color = baseColor;

        Button b = btn.AddComponent<Button>();
        b.onClick.AddListener(accion);

        ColorBlock cb = b.colors;
        cb.highlightedColor = baseColor * 1.15f;
        cb.pressedColor = baseColor * 0.9f;
        cb.selectedColor = cb.highlightedColor;
        b.colors = cb;

        RectTransform r = btn.GetComponent<RectTransform>();
        r.sizeDelta = new Vector2(120, 36); // ?? más pequeños

        Outline o = btn.AddComponent<Outline>();
        o.effectColor = new Color(0, 0, 0, 0.25f);
        o.effectDistance = new Vector2(2, -2);

        CrearTexto(btn.transform, texto, 18,
            Vector2.zero, Vector2.one,
            FontStyle.Bold, Color.white);
    }

    Text CrearTexto(Transform parent, string txt, int size, Vector2 min, Vector2 max, FontStyle style, Color color)
    {
        GameObject go = new GameObject("Text");
        go.transform.SetParent(parent, false);

        Text t = go.AddComponent<Text>();
        t.text = txt;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = color;

        RectTransform r = t.rectTransform;
        r.anchorMin = min;
        r.anchorMax = max;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;

        return t;
    }

    Transform CrearFila(Transform parent, Vector2 min, Vector2 max)
    {
        GameObject row = new GameObject("Row");
        row.transform.SetParent(parent, false);

        RectTransform r = row.AddComponent<RectTransform>();
        r.anchorMin = min;
        r.anchorMax = max;

        HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 18;
        h.childAlignment = TextAnchor.MiddleCenter;

        return row.transform;
    }
}
