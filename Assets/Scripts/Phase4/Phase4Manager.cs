using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;

public class Phase4Manager : MonoBehaviour
{
    public MenuPrincipalManager.EstadoFase estado =
        MenuPrincipalManager.EstadoFase.Incompleta;


    public Phase5Manager phase5Manager;

    [Header("Audios de Instrucción")]
    public AudioClip audioCasa;
    public AudioClip audioElectronicos;
    public AudioClip audioNoPeligrosos;
    public AudioClip audioTrabajo;

    [Header("Audios Feedback")]
    public AudioClip audioCorrecto;
    public AudioClip audioIncorrecto;

    private AudioSource audioSource;
    public Transform xrCamera;

    [Header("Tareas")]
    public List<GameObject> correctosCasa;
    public List<GameObject> distractoresCasa;

    public List<GameObject> correctosElectronicos;
    public List<GameObject> distractoresElectronicos;

    public List<GameObject> correctosNoPeligrosos;
    public List<GameObject> distractoresPeligrosos;

    public List<GameObject> correctosTrabajo;
    public List<GameObject> distractoresTrabajo;
    
    // ================= MÉTRICAS CLÍNICAS =================
    private bool faseRegistrada = false;
    private const string PHASE_NAME = "Fase 4";

    private int tareaActual = 0;    
    private int objetosCorrectosRestantes;
    private bool bloqueado = false;

    private List<GameObject> objetosEnEscena = new();
    private Text instructionText;
    private GameObject screenGO;
    private CanvasGroup canvasGroup;

    // =====================================================
    // ?? MÉTRICAS PROFESIONALES (NO AFECTAN LA LÓGICA)
    private float tiempoInicioFase;
    private float tiempoInicioTarea;

    private int totalObjetosSeleccionados = 0;
    private int totalCorrectos = 0;
    private int totalIncorrectos = 0;
    private int erroresEnTarea = 0;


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
        AsegurarEventSystem();
    }

    public void IniciarFase4()
    {

        estado = MenuPrincipalManager.EstadoFase.EnProgreso;

        if (!faseRegistrada && EvaluationResultsManager.Instance != null)
        {
            EvaluationResultsManager.Instance.StartPhase(PHASE_NAME);
            faseRegistrada = true;
        }

        tiempoInicioFase = Time.time;
        CrearPantalla();
        StartCoroutine(IniciarTarea());
    }

    IEnumerator IniciarTarea()
    {
        LimpiarEscena();
        bloqueado = true;
        MostrarPantalla();

        tiempoInicioTarea = Time.time;
        erroresEnTarea = 0;

        AudioClip clip = null;

        switch (tareaActual)
        {
            case 0:
                instructionText.text = "SELECCIONA SOLO LOS OBJETOS QUE USAN EN CASA";
                clip = audioCasa;
                break;

            case 1:
                instructionText.text = "SELECCIONA SOLO LOS OBJETOS ELECTRONICOS";
                clip = audioElectronicos;
                break;

            case 2:
                instructionText.text = "NO SELECCIONES OBJETOS PELIGROSOS";
                clip = audioNoPeligrosos;
                break;

            case 3:
                instructionText.text = "SELECCIONA SOLO OBJETOS PARA TRABAJAR";
                clip = audioTrabajo;
                break;

            default:
                FinalizarPhase4();
                yield break;
        }

        if (clip != null)
        {
            audioSource.PlayOneShot(clip);
            yield return new WaitForSeconds(clip.length);
        }

        yield return StartCoroutine(FadeOutPantalla());

        GenerarObjetosSegunTarea();
        bloqueado = false;
    }

    void GenerarObjetosSegunTarea()
    {
        switch (tareaActual)
        {
            case 0: GenerarObjetos(correctosCasa, distractoresCasa); break;
            case 1: GenerarObjetos(correctosElectronicos, distractoresElectronicos); break;
            case 2: GenerarObjetos(correctosNoPeligrosos, distractoresPeligrosos); break;
            case 3: GenerarObjetos(correctosTrabajo, distractoresTrabajo); break;
        }
    }

    void GenerarObjetos(List<GameObject> correctos, List<GameObject> distractores)
    {
        objetosCorrectosRestantes = 0;

        foreach (var g in correctos)
        {
            if (g == null)
            {
                Debug.LogWarning("Prefab correcto NULL");
                continue;
            }
            objetosCorrectosRestantes++;
            CrearObjeto(g, true);
        }

        foreach (var g in distractores)
        {
            if (g == null)
            {
                Debug.LogWarning("Prefab distractor NULL");
                continue;
            }
            CrearObjeto(g, false);
        }
    }


    void CrearObjeto(GameObject prefab, bool correcto)
    {
        Vector3 pos = PosicionAleatoria();
        GameObject obj = Instantiate(prefab, pos, Quaternion.identity);
        objetosEnEscena.Add(obj);

        if (!obj.GetComponent<Collider>())
            obj.AddComponent<BoxCollider>();

        XRGrabInteractable grab = obj.AddComponent<XRGrabInteractable>();
        grab.selectEntered.AddListener(_ => ProcesarSeleccion(obj, correcto));
    }

    void ProcesarSeleccion(GameObject obj, bool correcto)
    {
        if (bloqueado) return;

        totalObjetosSeleccionados++;

        if (correcto)
            totalCorrectos++;
        else
        {
            totalIncorrectos++;
            erroresEnTarea++;
        }

        MostrarTexto(obj.transform.position, correcto);
        audioSource.PlayOneShot(correcto ? audioCorrecto : audioIncorrecto);

        if (correcto)
            objetosCorrectosRestantes--;

        Destroy(obj, 0.1f);

        if (objetosCorrectosRestantes <= 0)
            StartCoroutine(PasarSiguienteTarea());
        EvaluationResultsManager.Instance?.RegisterAttempt(
            PHASE_NAME,
            correcto,
            impulsivo: !correcto && erroresEnTarea > 0
        );

    }

    IEnumerator PasarSiguienteTarea()
    {
        bloqueado = true;

        float tiempoTarea = Time.time - tiempoInicioTarea;

        Debug.Log(
            $"[PHASE 4] Tarea {tareaActual + 1} | " +
            $"Tiempo: {tiempoTarea:F2}s | " +
            $"Errores: {erroresEnTarea}"
        );

        yield return new WaitForSeconds(1f);
        tareaActual++;
        StartCoroutine(IniciarTarea());
    }

    void FinalizarPhase4()
    {
        estado = MenuPrincipalManager.EstadoFase.Completada;

        float tiempoTotal = Time.time - tiempoInicioFase;
        
        if (EvaluationResultsManager.Instance != null)
        {
            EvaluationResultsManager.Instance.EndPhase(PHASE_NAME, tiempoTotal);
        }

        float precision =
            totalObjetosSeleccionados > 0
            ? (float)totalCorrectos / totalObjetosSeleccionados * 100f
            : 0f;

        Debug.Log(
            $"[PHASE 4 FINAL]\n" +
            $"Tiempo total: {tiempoTotal:F2}s\n" +
            $"Objetos seleccionados: {totalObjetosSeleccionados}\n" +
            $"Correctos: {totalCorrectos}\n" +
            $"Incorrectos: {totalIncorrectos}\n" +
            $"Precisión: {precision:F1}%"
        );

        LimpiarEscena();

        if (screenGO != null)
            Destroy(screenGO);

        if (phase5Manager != null)
        {
            phase5Manager.gameObject.SetActive(true);
            phase5Manager.IniciarFase5();
        }

        gameObject.SetActive(false);
    }

    // =====================================================
    // UI & FEEDBACK
    void MostrarTexto(Vector3 pos, bool correcto)
    {
        GameObject go = new("Feedback");
        go.transform.position = pos + Vector3.up * 0.25f;
        go.transform.LookAt(xrCamera);
        go.transform.Rotate(0, 180f, 0);

        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = correcto ? "Correcto" : "Incorrecto";
        tm.fontSize = 60;
        tm.characterSize = 0.02f;
        tm.color = correcto ? Color.green : Color.red;

        Destroy(go, 1f);
    }

    Vector3 PosicionAleatoria()
    {
        Vector3 basePos = xrCamera.position + xrCamera.forward * 2f;
        return basePos + new Vector3(
            Random.Range(-1.2f, 1.2f),
            Random.Range(-0.4f, 0.4f),
            Random.Range(0.6f, 1.3f)
        );
    }

    void CrearPantalla()
    {
        screenGO = new GameObject("VR_InstructionScreen");

        // HIJA DE LA CÁMARA (se mantiene fija)
        screenGO.transform.SetParent(xrCamera, false);
        screenGO.transform.localPosition = new Vector3(0f, -0.05f, 1.3f);
        screenGO.transform.localRotation = Quaternion.identity;

        Canvas canvas = screenGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = xrCamera.GetComponent<Camera>();

        screenGO.AddComponent<TrackedDeviceGraphicRaycaster>();
        canvasGroup = screenGO.AddComponent<CanvasGroup>();

        // ===== TAMAÑO Y ESCALA (IGUAL A PHASE4) =====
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


    void MostrarPantalla()
    {
        canvasGroup.alpha = 1;
        screenGO.SetActive(true);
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
