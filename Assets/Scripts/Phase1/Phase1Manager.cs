using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Phase1Manager : MonoBehaviour
{
    public MenuPrincipalManager.EstadoFase estado =
        MenuPrincipalManager.EstadoFase.EnProgreso;

    [Header("Audio (asignar en Inspector)")]
    public AudioClip audioBienvenida;
    public AudioClip audioPosicion;
    public AudioClip audioInicio;

    private AudioSource audioSource;

    [Header("Referencia a la cámara XR")]
    public Transform xrCamera;

    // UI
    private GameObject screenGO;
    private Text instructionText;
    public void ApagarPantalla()
    {
        if (screenGO != null)
        {
            Destroy(screenGO);
            screenGO = null;
        }
    }

    private bool pausado = false;
    private Coroutine secuenciaCoroutine;

    public void PausarFase()
    {
        pausado = true;

        if (audioSource.isPlaying)
            audioSource.Pause();
    }

    public void ReanudarFase()
    {
        pausado = false;

        if (audioSource.clip != null)
            audioSource.UnPause();
    }
    public void OcultarPantalla()
    {
        if (screenGO != null)
            screenGO.SetActive(false);
    }

    public void MostrarPantalla()
    {
        if (screenGO != null)
            screenGO.SetActive(true);
    }


    void Update()
    {
        if (pausado) return;
    }

    void Awake()

    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 1f;
    }

    public void IniciarFase1()
    {
        if (xrCamera == null)
        {
            Debug.LogError("XR Camera no asignada en Phase1Manager");
            return;
        }

        estado = MenuPrincipalManager.EstadoFase.EnProgreso;

        CrearPantalla();
        secuenciaCoroutine = StartCoroutine(SecuenciaInicial());
    }

    // =====================================================
    // PANTALLA FIJA FRENTE AL NIÑO
    void CrearPantalla()
    {
        screenGO = new GameObject("VR_InstructionScreen");

        // ?? HACER HIJA DE LA CÁMARA XR
        screenGO.transform.SetParent(xrCamera, false);

        // ?? POSICIÓN FIJA FRENTE AL NIÑO
        screenGO.transform.localPosition = new Vector3(0f, -0.05f, 1.3f);

        // ?? ROTACIÓN FIJA (NO LookRotation)
        screenGO.transform.localRotation = Quaternion.identity;

        Canvas canvas = screenGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = xrCamera.GetComponent<Camera>();

        screenGO.AddComponent<GraphicRaycaster>();

        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(800, 450);
        canvasRect.localScale = Vector3.one * 0.001f;

        // ================= PANEL =================
        GameObject panelGO = new GameObject("Panel");
        panelGO.transform.SetParent(canvas.transform, false);

        Image panelImage = panelGO.AddComponent<Image>();
        panelImage.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);

        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        // ================= TEXTO =================
        GameObject textGO = new GameObject("InstructionText");
        textGO.transform.SetParent(panelGO.transform, false);

        instructionText = textGO.AddComponent<Text>();
        instructionText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        instructionText.fontSize = 30;
        instructionText.alignment = TextAnchor.MiddleCenter;
        instructionText.color = Color.white;

        RectTransform textRect = instructionText.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(60, 40);
        textRect.offsetMax = new Vector2(-60, -40);
    }

    IEnumerator SecuenciaInicial()
    {
        yield return MostrarMensaje("Observa la pantalla", audioBienvenida);
        yield return MostrarMensaje("Mantén la atención en las instrucciones", audioPosicion);
        yield return MostrarMensaje("La actividad comenzará", audioInicio);


        // ? NO AVANZAR SI ESTÁ PAUSADO
        while (pausado)
            yield return null;

        screenGO.SetActive(false);
        audioSource.Stop();

        // ? Phase1 se completa automáticamente
        estado = MenuPrincipalManager.EstadoFase.Completada;


        Phase2Manager phase2 = FindObjectOfType<Phase2Manager>(true);
        if (phase2 != null)
        {
            phase2.gameObject.SetActive(true);
            phase2.IniciarFase2();
        }
        else
        {
            Debug.LogError("Phase2Manager no encontrado en la escena");
        }
    }

    IEnumerator MostrarMensaje(string texto, AudioClip clip)
    {
        instructionText.text = texto;

        if (clip != null)
        {
            audioSource.clip = clip;
            audioSource.Play();

            float t = 0f;
            while (t < clip.length + 0.4f)
            {
                if (!pausado)
                    t += Time.unscaledDeltaTime;

                yield return null;
            }
        }
        else
        {
            float t = 0f;
            while (t < 2f)
            {
                if (!pausado)
                    t += Time.unscaledDeltaTime;

                yield return null;
            }
        }
    }
    void OnDisable()
    {
        if (estado == MenuPrincipalManager.EstadoFase.EnProgreso)
            estado = MenuPrincipalManager.EstadoFase.Incompleta;
    }

}
