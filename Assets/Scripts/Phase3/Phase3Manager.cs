using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.UI;

public class Phase3Manager : MonoBehaviour
{
    public MenuPrincipalManager.EstadoFase estado =
        MenuPrincipalManager.EstadoFase.Incompleta;


    public Phase4Manager phase4Manager;

    [Header("Audio")]
    public AudioClip audioInstruccionInicial;
    public AudioClip audioCorrecto;
    public AudioClip audioIncorrecto;
    public AudioClip audioFinalFase3;

    [Header("Audio Distractor")]
    public AudioClip audioDistractorSalon;
    [Range(0f, 1f)] public float volumenDistractor = 0.35f;

    [Header("Distractor Visual")]
    public GameObject distractorPrefab;
    public Vector3 offsetLateral = new Vector3(0.9f, -0.6f, 0f);

    private float tiempoUltimaPregunta;

    private GameObject distractorInstancia;
    
    // ================= MOVIMIENTO CONEJO =================
    private Vector3 posicionInicialConejo;
    private float tiempoMovimiento;
    private Quaternion rotacionFijaConejo;

    [Header("Movimiento Conejo")]
    public float flotacionAltura = 0.06f;
    public float flotacionVelocidad = 1.2f;
    public float balanceoAngulo = 6f;
    public float balanceoVelocidad = 1f;


    private AudioSource audioDistractorSource;


    private AudioSource audioSource;

    [Header("Referencias")]
    public Transform xrCamera;

    private GameObject screenGO;
    private Text instructionText;
    private Transform sequenceRow;
    private Transform optionsRow;

    [Header("Configuración")]
    public int totalSecuencias = 12;

    private int secuenciaActual = 0;
    private bool inputBloqueado = false;
    private int ultimoTipo = -1;

    // =====================================================
    // ?? MÉTRICAS (NO ALTERAN LÓGICA)
    private float tiempoInicioFase;
    private int totalIntentos = 0;
    private int totalAciertos = 0;
    private int totalErrores = 0;   
    public void ApagarPantalla()
    {
        if (screenGO != null)
        {
            Destroy(screenGO);
            screenGO = null;
        }
    }

    // =====================================================
    void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        // ?? Audio distractor
        audioDistractorSource = gameObject.AddComponent<AudioSource>();
        audioDistractorSource.playOnAwake = false;
        audioDistractorSource.loop = true;
        audioDistractorSource.volume = volumenDistractor;

        AsegurarEventSystem();
    }

    public void IniciarFase3()
    {
        estado = MenuPrincipalManager.EstadoFase.EnProgreso;

        tiempoInicioFase = Time.time;

        EvaluationResultsManager.Instance.StartPhase("Fase 3");

        CrearPantalla();
        StartCoroutine(SecuenciaInicial());
    }

    // =====================================================
    // ?? PANTALLA UNIFICADA (IGUAL A PHASE 1 Y 2)
    void CrearPantalla()
    {
        screenGO = new GameObject("Phase3Screen");

        screenGO.transform.position =
            xrCamera.position +
            xrCamera.forward * 1.6f +
            Vector3.up * 0.2f;

        screenGO.transform.rotation =
            Quaternion.LookRotation(screenGO.transform.position - xrCamera.position);

        // ================= CANVAS =================
        Canvas canvas = screenGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = xrCamera.GetComponent<Camera>();

        CanvasScaler scaler = screenGO.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10;

        screenGO.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform cRect = canvas.GetComponent<RectTransform>();
        cRect.sizeDelta = new Vector2(1100, 650);
        cRect.localScale = Vector3.one * 0.00135f;

        // ================= PANEL PRINCIPAL =================
        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(canvas.transform, false);

        Image panelImg = panel.AddComponent<Image>();
        panelImg.color = new Color(0.10f, 0.13f, 0.18f, 0.97f); // azul oscuro moderno

        RectTransform pRect = panel.GetComponent<RectTransform>();
        pRect.anchorMin = Vector2.zero;
        pRect.anchorMax = Vector2.one;
        pRect.offsetMin = Vector2.zero;
        pRect.offsetMax = Vector2.zero;

        // Redondeado (simulado)
        panel.AddComponent<Mask>().showMaskGraphic = true;

        // Sombra suave
        Shadow shadow = panel.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, 0.6f);
        shadow.effectDistance = new Vector2(8, -8);

        // ================= HEADER SUPERIOR =================
        GameObject header = new GameObject("Header");
        header.transform.SetParent(panel.transform, false);

        Image headerImg = header.AddComponent<Image>();
        headerImg.color = new Color(0.15f, 0.45f, 0.85f, 0.95f); // color acento profesional

        RectTransform hRect = header.GetComponent<RectTransform>();
        hRect.anchorMin = new Vector2(0, 0.88f);
        hRect.anchorMax = new Vector2(1, 1);
        hRect.offsetMin = Vector2.zero;
        hRect.offsetMax = Vector2.zero;

        Text headerText = CrearTexto(header.transform, "FASE 3", 26);
        headerText.alignment = TextAnchor.MiddleCenter;
        headerText.color = Color.white;

        // ================= TEXTO INSTRUCCIÓN =================
        instructionText = CrearTexto(panel.transform, "", 32);
        instructionText.alignment = TextAnchor.MiddleCenter;
        instructionText.color = Color.white;

        instructionText.rectTransform.anchorMin = new Vector2(0.06f, 0.72f);
        instructionText.rectTransform.anchorMax = new Vector2(0.94f, 0.86f);

        // ================= FILA SECUENCIA =================
        sequenceRow = CrearFila(
            panel.transform,
            new Vector2(0.06f, 0.42f),
            new Vector2(0.94f, 0.68f)
        );

        // ================= FILA OPCIONES =================
        optionsRow = CrearFila(
            panel.transform,
            new Vector2(0.06f, 0.08f),
            new Vector2(0.94f, 0.36f)
        );

        if (instructionText == null)
            Debug.LogError("instructionText no fue creado correctamente en Phase3");
    }


    // =====================================================
    void AsegurarEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null) return;

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<XRUIInputModule>();
    }

    IEnumerator SecuenciaInicial()
    {
        instructionText.text = "Observa la secuencia y elige la respuesta correcta";

        if (audioInstruccionInicial != null)
            audioSource.PlayOneShot(audioInstruccionInicial);

        yield return new WaitForSeconds(audioInstruccionInicial.length + 0.5f);

        // INICIAR AUDIO DISTRACTOR
        if (audioDistractorSalon != null)
        {
            audioDistractorSource.clip = audioDistractorSalon;
            audioDistractorSource.Play();
        }
        CrearDistractorVisual();
        NuevaSecuencia();
    }

    void CrearDistractorVisual()
    {
        if (distractorPrefab == null || xrCamera == null || screenGO == null) return;

        // ?? CONTENEDOR (pivot estable)
        GameObject contenedor = new GameObject("BunnyPivot");

        // ?? Posición base al costado de la pantalla
        Vector3 basePantalla = screenGO.transform.position;
        Vector3 derechaPantalla = screenGO.transform.right;

        Vector3 posicionFinal =
            basePantalla +
            derechaPantalla * 0.9f +
            Vector3.down * 0.9f;

        contenedor.transform.position = posicionFinal;

        // ?? El PADRE mira al niño (UNA SOLA VEZ)
        Vector3 direccion = xrCamera.position - contenedor.transform.position;
        direccion.y = 0f;
        contenedor.transform.rotation = Quaternion.LookRotation(direccion);

        // ?? Instanciar conejo como hijo
        distractorInstancia = Instantiate(distractorPrefab, contenedor.transform);

        // ?? Ajustes LOCALES DEL MODELO
        distractorInstancia.transform.localPosition = Vector3.zero;
        distractorInstancia.transform.localScale = Vector3.one * 0.4f;

        // ?? Corrección fija del modelo (ÚNICA VEZ)
        distractorInstancia.transform.localRotation = Quaternion.Euler(0, 180f, 0);

        // ?? Guardar posición del PADRE
        posicionInicialConejo = contenedor.transform.position;
        tiempoMovimiento = Random.Range(0f, 10f);
    }



    void Update()
    {
        if (distractorInstancia == null) return;

        tiempoMovimiento += Time.deltaTime;

        // ?? Flotación vertical
        float offsetY = Mathf.Sin(tiempoMovimiento * flotacionVelocidad) * flotacionAltura;

        // ?? Balanceo lateral
        float offsetX = Mathf.Sin(tiempoMovimiento * 0.8f) * 0.03f;

        Transform pivot = distractorInstancia.transform.parent;

        pivot.position =
            posicionInicialConejo + new Vector3(offsetX, offsetY, 0f);

        // ?? Mantener rotación fija
        distractorInstancia.transform.rotation = rotacionFijaConejo;
    }

    // =====================================================
    void NuevaSecuencia()
    {
        if (secuenciaActual >= totalSecuencias)
        {
            FinalizarFase();
            return;
        }

        LimpiarFilas();
        instructionText.text = "¿Cuál continúa?";

        int tipo;
        do
        {
            tipo = Random.Range(0, 6);
        } while (tipo == ultimoTipo);

        ultimoTipo = tipo;

        switch (tipo)
        {
            case 0: SecuenciaNumeros(); break;
            case 1: SecuenciaSuma(); break;
            case 2: SecuenciaColores(); break;
            case 3: SecuenciaPuntos(); break;
            case 4: SecuenciaAbecedario(); break;
            case 5: SecuenciaLados(); break;
        }

        secuenciaActual++;
        tiempoUltimaPregunta = Time.time;

    }

    // ================= SECUENCIAS =================

    void SecuenciaNumeros()
    {
        int inicio = Random.Range(1, 6);
        int paso = Random.Range(1, 3);
        int correcto = inicio + paso * 3;

        for (int i = 0; i < 3; i++)
            CrearTexto(sequenceRow, (inicio + paso * i).ToString(), 60);

        CrearTexto(sequenceRow, "?", 60);
        CrearOpcionesNumericas(correcto);
    }

    void SecuenciaSuma()
    {
        int a = Random.Range(2, 6);
        int b = Random.Range(1, 4);
        int correcto = a + b;

        CrearTexto(sequenceRow, a.ToString(), 60);
        CrearTexto(sequenceRow, "+", 60);
        CrearTexto(sequenceRow, b.ToString(), 60);
        CrearTexto(sequenceRow, "?", 60);

        CrearOpcionesNumericas(correcto);
    }

    void SecuenciaColores()
    {
        Color[] colores = { Color.red, Color.blue, Color.green };
        Color actual = colores[Random.Range(0, colores.Length)];

        for (int i = 0; i < 3; i++)
        {
            CrearFigura(sequenceRow, actual);
            actual = colores[(System.Array.IndexOf(colores, actual) + 1) % colores.Length];
        }

        CrearTexto(sequenceRow, "?", 60);
        CrearOpcionesColor(actual);
    }

    void SecuenciaPuntos()
    {
        int inicio = Random.Range(1, 3);

        for (int i = 0; i < 3; i++)
            CrearTexto(sequenceRow, new string('.', inicio + i), 60);

        CrearTexto(sequenceRow, "?", 60);
        CrearOpcionesNumericas(inicio + 3);
    }

    void SecuenciaAbecedario()
    {
        int start = Random.Range(0, 20);
        char a = (char)('A' + start);

        CrearTexto(sequenceRow, a.ToString(), 60);
        CrearTexto(sequenceRow, ((char)(a + 1)).ToString(), 60);
        CrearTexto(sequenceRow, ((char)(a + 2)).ToString(), 60);
        CrearTexto(sequenceRow, "?", 60);

        CrearBotonTexto(optionsRow, ((char)(a + 3)).ToString(), true);
        CrearBotonTexto(optionsRow, ((char)(a + 4)).ToString(), false);
        CrearBotonTexto(optionsRow, ((char)(a + 5)).ToString(), false);
    }

    void SecuenciaLados()
    {
        string[] figs = { "3", "4", "5" };

        CrearTexto(sequenceRow, figs[0], 60);
        CrearTexto(sequenceRow, figs[1], 60);
        CrearTexto(sequenceRow, figs[0], 60);
        CrearTexto(sequenceRow, "?", 60);

        CrearBotonTexto(optionsRow, figs[1], true);
        CrearBotonTexto(optionsRow, figs[2], false);
        CrearBotonTexto(optionsRow, figs[0], false);
    }

    // ================= RESPUESTA =================

    void ProcesarRespuesta(bool correcta, Image img)
    {
        if (inputBloqueado) return;   // ?? evita doble click
        inputBloqueado = true;        // ?? bloquea input

        totalIntentos++;

        float tiempoReaccion = Time.time - tiempoUltimaPregunta;

        // ?? criterio clínico de impulsividad
        bool impulsivo = (!correcta && tiempoReaccion < 1.3f);

        // ? REGISTRO CLÍNICO
        EvaluationResultsManager.Instance.RegisterAttempt(
            "Fase 3",
            correcta,
            impulsivo
        );

        if (correcta)
        {
            totalAciertos++;
            img.color = Color.green;
            audioSource.PlayOneShot(audioCorrecto);
            Invoke(nameof(Avanzar), 0.9f);
        }
        else
        {
            totalErrores++;
            img.color = Color.red;
            audioSource.PlayOneShot(audioIncorrecto);
            Invoke(nameof(Avanzar), 0.6f);
        }
    }

    void Avanzar()
    {
        inputBloqueado = false;
        NuevaSecuencia();
    }

    // ================= FINAL =================

    void FinalizarFase()
    {
        estado = MenuPrincipalManager.EstadoFase.Completada;

        float tiempoTotal = Time.time - tiempoInicioFase;

        EvaluationResultsManager.Instance.EndPhase("Fase 3", tiempoTotal);

        Debug.Log($"[PHASE 3] Tiempo: {tiempoTotal}s | Intentos: {totalIntentos} | Aciertos: {totalAciertos} | Errores: {totalErrores}");
        
        // ?? Detener distractor
        if (audioDistractorSource.isPlaying)
            audioDistractorSource.Stop();
        
        if (screenGO != null)
            screenGO.SetActive(false);

        if (audioFinalFase3 != null)
            audioSource.PlayOneShot(audioFinalFase3);

        Invoke(nameof(IniciarPhase4), audioFinalFase3.length);

        // ?? Eliminar distractor visual
        if (distractorInstancia != null)
            Destroy(distractorInstancia);

    }

    void IniciarPhase4()
    {
        // ? Asegúrate de que Phase4Manager esté activo
        if (!phase4Manager.gameObject.activeSelf)
            phase4Manager.gameObject.SetActive(true);

        phase4Manager.IniciarFase4();
    }

    // ================= HELPERS =================

    void LimpiarFilas()
    {
        foreach (Transform t in sequenceRow) Destroy(t.gameObject);
        foreach (Transform t in optionsRow) Destroy(t.gameObject);
    }

    void CrearOpcionesNumericas(int correcto)
    {
        List<int> ops = new List<int>
        {
            correcto,
            correcto + Random.Range(1, 3),
            correcto - Random.Range(1, 3)
        };

        ops.Shuffle();

        foreach (int n in ops)
            CrearBotonTexto(optionsRow, n.ToString(), n == correcto);
    }

    void CrearOpcionesColor(Color correcto)
    {
        List<Color> ops = new List<Color> { correcto, Color.magenta, Color.yellow };
        ops.Shuffle();

        foreach (Color c in ops)
            CrearFigura(optionsRow, c, c == correcto);
    }

    Text CrearTexto(Transform parent, string txt, int size)
    {
        GameObject go = new GameObject("Text");
        go.transform.SetParent(parent, false);

        Text t = go.AddComponent<Text>();
        t.text = txt;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = Color.white;

        t.rectTransform.sizeDelta = new Vector2(100, 100);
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
        h.spacing = 40;
        h.childAlignment = TextAnchor.MiddleCenter;

        return row.transform;
    }

    void CrearBotonTexto(Transform parent, string txt, bool correcta)
    {
        GameObject btn = new GameObject("Option");
        btn.transform.SetParent(parent, false);

        Image img = btn.AddComponent<Image>();
        img.color = Color.white;

        Button b = btn.AddComponent<Button>();
        b.onClick.AddListener(() => ProcesarRespuesta(correcta, img));

        Text t = CrearTexto(btn.transform, txt, 48);
        t.color = Color.black;
    }

    void CrearFigura(Transform parent, Color color, bool correcta = false)
    {
        GameObject fig = new GameObject("Figure");
        fig.transform.SetParent(parent, false);

        Image img = fig.AddComponent<Image>();
        img.color = color;

        Button b = fig.AddComponent<Button>();
        b.onClick.AddListener(() => ProcesarRespuesta(correcta, img));

        fig.GetComponent<RectTransform>().sizeDelta = new Vector2(80, 120);
    }
    void OnDisable()
    {
        if (estado == MenuPrincipalManager.EstadoFase.EnProgreso)
            estado = MenuPrincipalManager.EstadoFase.Incompleta;
    }

}

// ================= SHUFFLE =================
public static class ListExtensions
{
    public static void Shuffle<T>(this IList<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int rnd = Random.Range(i, list.Count);
            (list[i], list[rnd]) = (list[rnd], list[i]);
        }
    }
}
