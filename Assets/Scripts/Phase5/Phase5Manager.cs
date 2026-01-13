using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;

public class Phase5Manager : MonoBehaviour
{
    public MenuPrincipalManager.EstadoFase estado =
        MenuPrincipalManager.EstadoFase.Incompleta;

    [Header("Audios de Instrucción")]
    public AudioClip audioRojas;
    public AudioClip audioPequenas;
    public AudioClip audioNoMovimiento;
    public AudioClip audioSoloDos;

    [Header("Audios Feedback")]
    public AudioClip audioCorrecto;
    public AudioClip audioIncorrecto;
    public AudioClip audioFinal;

    private AudioSource audioSource;

    [Header("XR")]
    public Transform xrCamera;

    [Header("Frutas (Prefabs)")]
    public List<GameObject> frutasRojas;
    public List<GameObject> frutasPequenas;
    public List<GameObject> frutasGrandes;
    public List<GameObject> frutasMoviles;

    [Header("Escala VR")]
    [Range(0.5f, 5f)]
    public float escalaFruta = 2.5f;

    private int tareaActual = 0;
    private int correctosRestantes;
    private int seleccionadosEnRegla = 0;
    private bool bloqueado = false;

    private List<GameObject> objetosEnEscena = new();

    public void ApagarPantalla()
    {
        if (screenGO != null)
        {
            Destroy(screenGO);
            screenGO = null;
        }
    }
    // UI
    private GameObject screenGO;
    private Text instructionText;
    private CanvasGroup canvasGroup;

    // =====================================================
    // ?? MÉTRICAS PROFESIONALES
    private float tiempoInicioFase;
    private float tiempoInicioTarea;

    private int totalSeleccionados = 0;
    private int totalCorrectos = 0;
    private int totalIncorrectos = 0;
    private int erroresEnTarea = 0;
    // =====================================================

    void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        AsegurarEventSystem();
    }

    public void IniciarFase5()
    {
        EvaluationResultsManager.Instance?.StartPhase("Fase 5 - Selección por reglas");

        estado = MenuPrincipalManager.EstadoFase.EnProgreso;
        tiempoInicioFase = Time.time;
        
        CrearPantalla();
        StartCoroutine(IniciarTarea());
    }

    IEnumerator IniciarTarea()
    {
        LimpiarEscena();
        bloqueado = true;
        seleccionadosEnRegla = 0;
        erroresEnTarea = 0;
        tiempoInicioTarea = Time.time;

        MostrarPantalla();

        AudioClip clip = null;

        switch (tareaActual)
        {
            case 0:
                instructionText.text = "SELECCIONA SOLO LAS FRUTAS ROJAS";
                clip = audioRojas;
                break;

            case 1:
                instructionText.text = "SELECCIONA SOLO LAS FRUTAS PEQUEÑAS";
                clip = audioPequenas;
                break;

            case 2:
                instructionText.text = "NO SELECCIONES FRUTAS QUE SE MUEVEN";
                clip = audioNoMovimiento;
                break;

            case 3:
                instructionText.text = "SELECCIONA SOLO DOS FRUTAS";
                clip = audioSoloDos;
                break;

            default:
                FinalizarFase5();
                yield break;
        }

        audioSource.PlayOneShot(clip);
        yield return new WaitForSeconds(clip.length);
        yield return StartCoroutine(FadeOutPantalla());

        GenerarFrutas();
        bloqueado = false;
    }

    void GenerarFrutas()
    {
        List<GameObject> correctos = new();
        List<GameObject> distractores = new();

        switch (tareaActual)
        {
            case 0:
                correctos = frutasRojas;
                distractores = frutasPequenas;
                break;

            case 1:
                correctos = frutasPequenas;
                distractores = frutasGrandes;
                break;

            case 2:
                correctos = frutasPequenas;
                distractores = frutasMoviles;
                break;

            case 3:
                correctos = frutasRojas;
                distractores = frutasGrandes;
                break;
        }

        correctosRestantes = (tareaActual == 3) ? 2 : correctos.Count;

        foreach (var f in correctos)
            CrearFruta(f, true);

        foreach (var f in distractores)
            CrearFruta(f, false);
    }

    void CrearFruta(GameObject prefab, bool correcta)
    {
        Vector3 pos = PosicionAleatoria();
        GameObject obj = Instantiate(prefab, pos, Quaternion.identity);
        obj.transform.localScale = prefab.transform.localScale * escalaFruta;

        objetosEnEscena.Add(obj);

        if (!obj.GetComponent<Collider>())
            obj.AddComponent<BoxCollider>();

        XRGrabInteractable grab = obj.AddComponent<XRGrabInteractable>();
        grab.selectEntered.AddListener(_ => ProcesarSeleccion(obj, correcta));

        if (tareaActual == 2 && !correcta)
            obj.AddComponent<MovimientoLento>();
    }

    void ProcesarSeleccion(GameObject obj, bool correcta)
    {
        if (bloqueado) return;

        totalSeleccionados++;

        if (!correcta)
        {
            totalIncorrectos++;
            erroresEnTarea++;
            EvaluationResultsManager.Instance?.RegisterAttempt(
                "Fase 5 - Selección por reglas",
                correcto: false,
                impulsivo: true
            );
            audioSource.PlayOneShot(audioIncorrecto);
            MostrarTexto(obj.transform.position, false);
            return;
        }

        if (tareaActual == 3)
        {
            seleccionadosEnRegla++;
            if (seleccionadosEnRegla > 2)
            {
                totalIncorrectos++;
                erroresEnTarea++;

                EvaluationResultsManager.Instance?.RegisterAttempt(
                    "Fase 5 - Selección por reglas",
                    correcto: false,
                    impulsivo: true
                );

                audioSource.PlayOneShot(audioIncorrecto);
                return;
            }

        }

        totalCorrectos++;
        EvaluationResultsManager.Instance?.RegisterAttempt(
            "Fase 5 - Selección por reglas",
            correcto: true,
            impulsivo: false
        );
        audioSource.PlayOneShot(audioCorrecto);
        MostrarTexto(obj.transform.position, true);

        correctosRestantes--;
        Destroy(obj, 0.1f);

        if (correctosRestantes <= 0)
            StartCoroutine(PasarSiguienteTarea());
    }

    IEnumerator PasarSiguienteTarea()
    {
        bloqueado = true;

        float tiempoTarea = Time.time - tiempoInicioTarea;

        Debug.Log(
            $"[PHASE 5] Tarea {tareaActual + 1} | " +
            $"Tiempo: {tiempoTarea:F2}s | " +
            $"Errores: {erroresEnTarea}"
        );

        yield return new WaitForSeconds(1f);
        tareaActual++;

        if (tareaActual > 3)
        {
            FinalizarFase5();
            yield break;
        }

        StartCoroutine(IniciarTarea());

    }

    void FinalizarFase5()
    {
        StartCoroutine(FinalizarConAudio());
    }

    IEnumerator FinalizarConAudio()
    {
        estado = MenuPrincipalManager.EstadoFase.Completada;

        LimpiarEscena();
        if (screenGO) Destroy(screenGO);
        
        TestTimerManager.Instance?.StopTimer();

        audioSource.PlayOneShot(audioFinal);
        yield return new WaitForSeconds(audioFinal.length);

        float tiempoTotal = Time.time - tiempoInicioFase;

        EvaluationResultsManager.Instance?.EndPhase(
            "Fase 5",
            tiempoTotal
        );


        float precision = totalSeleccionados > 0
            ? (float)totalCorrectos / totalSeleccionados * 100f
            : 0f;

        Debug.Log(
            $"[PHASE 5 FINAL]\n" +
            $"Tiempo total: {tiempoTotal:F2}s\n" +
            $"Seleccionados: {totalSeleccionados}\n" +
            $"Correctos: {totalCorrectos}\n" +
            $"Incorrectos: {totalIncorrectos}\n" +
            $"Precisión: {precision:F1}%"
        );
        // ?? GENERAR REPORTE CLÍNICO FINAL

        // === GENERAR JSON FINAL CON TODAS LAS FASES ===
        if (EvaluationResultsManager.Instance != null)
        {
            EvaluationResultsManager.Instance.GenerateFinalClinicalReport();
            Debug.Log("?? JSON clínico final generado con todas las fases");
        }

        gameObject.SetActive(false);

    }

    // ================= FEEDBACK =================

    void MostrarTexto(Vector3 pos, bool correcto)
    {
        GameObject go = new("FeedbackText");
        go.transform.position = pos + Vector3.up * 0.25f;
        go.transform.LookAt(xrCamera);
        go.transform.Rotate(0, 180f, 0);

        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = correcto ? "Correcto" : "Incorrecto";
        tm.fontSize = 60;
        tm.characterSize = 0.02f;
        tm.color = correcto ? Color.green : Color.red;
        tm.alignment = TextAlignment.Center;

        Destroy(go, 1.2f);
    }

    // ================= UI =================

    void CrearPantalla()
    {
        screenGO = new GameObject("Phase5Screen");

        // ?? HIJA DE LA CÁMARA XR (FIJA)
        screenGO.transform.SetParent(xrCamera, false);
        screenGO.transform.localPosition = new Vector3(0f, -0.05f, 1.3f);
        screenGO.transform.localRotation = Quaternion.identity;

        Canvas canvas = screenGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = xrCamera.GetComponent<Camera>();

        screenGO.AddComponent<TrackedDeviceGraphicRaycaster>();
        canvasGroup = screenGO.AddComponent<CanvasGroup>();

        // ?? MISMO TAMAÑO Y ESCALA QUE PHASE4
        RectTransform rect = canvas.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(900, 250);
        rect.localScale = Vector3.one * 0.0014f;

        // ================= PANEL =================
        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(canvas.transform, false);

        Image img = panel.AddComponent<Image>();
        img.color = new Color(0.1f, 0.14f, 0.2f, 0.95f);

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        // ================= TEXTO =================
        instructionText = CrearTexto(panel.transform);
    }


    IEnumerator FadeOutPantalla()
    {
        float t = 0;
        while (t < 1)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(1, 0, t);
            yield return null;
        }
        screenGO.SetActive(false);
    }

    void MostrarPantalla()
    {
        canvasGroup.alpha = 1;
        screenGO.SetActive(true);
    }

    Text CrearTexto(Transform parent)
    {
        GameObject go = new("InstructionText");
        go.transform.SetParent(parent, false);

        Text t = go.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 32;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        t.rectTransform.sizeDelta = new Vector2(850, 200);

        return t;
    }

    Vector3 PosicionAleatoria()
    {
        Vector3 basePos = xrCamera.position + xrCamera.forward * 2f;
        return basePos + new Vector3(
            Random.Range(-1.2f, 1.2f),
            Random.Range(-0.3f, 0.3f),
            Random.Range(0.6f, 1.2f)
        );
    }

    void LimpiarEscena()
    {
        foreach (var g in objetosEnEscena)
            if (g) Destroy(g);
        objetosEnEscena.Clear();
    }

    void AsegurarEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null) return;

        GameObject es = new("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<XRUIInputModule>();
    }
    void OnDisable()
    {
        if (estado == MenuPrincipalManager.EstadoFase.EnProgreso)
            estado = MenuPrincipalManager.EstadoFase.Incompleta;
    }

}
