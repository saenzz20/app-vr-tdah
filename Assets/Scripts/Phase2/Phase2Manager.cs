using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using static MenuPrincipalManager;

public class Phase2Manager : MonoBehaviour
{

    public EstadoFase estado = EstadoFase.Incompleta;

    [Header("Audio general")]
    public AudioClip audioInstruccionInicial;
    public AudioClip audioCorrecto;
    public AudioClip audioIncorrecto;
    public AudioClip audioFinalFase2;

    [Header("Audio por color (opcional)")]
    public AudioClip audioAzul;
    public AudioClip audioRojo;
    public AudioClip audioVerde;
    public AudioClip audioAmarillo;

    private AudioSource audioSource;

    [Header("Referencia XR")]
    public Transform xrCamera;
    
    [Header("Zona Distractores (Aula)")]
    public Vector3 puntoInicioIzquierda = new Vector3(-3.5f, 0f, 0f);
    public Vector3 puntoInicioDerecha = new Vector3(3.5f, 0f, 0f);
    
    [Header("Distractor secundario")]
    public GameObject distractorSecundarioPrefab;
    public float tiempoEntreDistractorSecundario = 10f;

    private Coroutine distractorSecundarioCoroutine;


    // ================= DISTRACTORES =================
    [Header("Distractores (Superhéroes)")]
    public List<GameObject> distractorPrefabs;
    public int maxDistractores = 2;
    public float radioDistractor = 3.5f;
    public float alturaDistractor = 0f;
    public float tiempoEntreDistractores = 6f;

    private List<GameObject> distractoresActivos = new List<GameObject>();
    private List<GameObject> distractoresPrincipales = new List<GameObject>();

    private Coroutine distractorCoroutine;

    [Header("Movimiento del distractor")]
    public float velocidadDistractor = 0.2f;   // ?? más lento
    public float distanciaRecorrido = 18f;       // ?? más recorrido


    [Header("Animaciones")]
    public string animIdle = "Fire_Idle";
    public string animWalk = "Fire_Running";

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

    // Objetos
    private List<GameObject> objectsList = new List<GameObject>();
    private bool inputBloqueado = false;

    [Header("Configuración de objetos")]
    public Vector3 objectScale = Vector3.one * 0.25f;
    public int cubosPorColor = 8;

    [Header("Zona fija de cubos")]
    public Vector3 cubosCentroWorld = new Vector3(0f, 0.15f, 3.0f);

    [Header("Dificultad - Cambio de colores")]
    public bool activarCambioColores = true;
    public float tiempoCambioColor = 1.5f;
    [Range(0f, 1f)]
    public float probabilidadCambio = 0.3f;

    private Coroutine cambioColoresCoroutine;

    private List<Color> coloresSecuencia = new List<Color>()
    {
        Color.blue,
        Color.red,
        Color.green,
        Color.yellow
    };

    private int colorActualIndex = 0;
    private Color colorObjetivo;

    // ================= MEDICIÓN (NO AFECTA LÓGICA) =================
    private float tiempoInicioFase;
    private float tiempoInicioEstimulo;
    private int totalIntentos;
    private int aciertos;
    private int errores;
    private List<float> tiemposReaccion = new List<float>();
    private Material materialURP;

    // =====================================================
    void Start()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;

        materialURP = new Material(
        Shader.Find("Universal Render Pipeline/Lit")
        );
    }

    // =====================================================
    public void IniciarFase2()
    {

        estado = EstadoFase.EnProgreso; // ? CLAVE

        // MEDICIÓN
        tiempoInicioFase = Time.time;
        totalIntentos = 0;
        aciertos = 0;
        errores = 0;
        tiemposReaccion.Clear();

        EvaluationResultsManager.Instance.StartPhase("Fase 2");

        CrearPantalla();
        StartCoroutine(SecuenciaInicial());
        StartCoroutine(CicloDistractorSecundario());

        if (distractorCoroutine != null)
            StopCoroutine(distractorCoroutine);

        distractorCoroutine = StartCoroutine(CicloDistractores());

    }

    // =====================================================
    void CrearPantalla()
    {
        screenGO = new GameObject("VR_InstructionScreen");

        // HACER HIJA DE LA CÁMARA XR
        screenGO.transform.SetParent(xrCamera, false);

        // POSICIÓN FIJA FRENTE AL NIÑO
        screenGO.transform.localPosition = new Vector3(0f, -0.05f, 1.3f);

        // ROTACIÓN FIJA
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


    // =====================================================
    IEnumerator SecuenciaInicial()
    {
        instructionText.text =
            "Escucha la instrucción y selecciona los cubos del color indicado";

        audioSource.PlayOneShot(audioInstruccionInicial);
        yield return new WaitForSeconds(audioInstruccionInicial.length + 1f);

        screenGO.SetActive(false);

        CrearCubosPorColor();
        IniciarNuevoColor();
    }

    // =====================================================
    void CrearCubosPorColor()
    {
        objectsList.Clear();

        foreach (Color color in coloresSecuencia)
            for (int i = 0; i < cubosPorColor; i++)
                CrearCubo(color);
    }

    void CrearCubo(Color color)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.localScale = objectScale;

        cube.transform.position = cubosCentroWorld + new Vector3(
            Random.Range(-0.6f, 0.6f),
            0.1f,
            Random.Range(1.8f, 2.6f)
        );

        Renderer r = cube.GetComponent<Renderer>();
        r.material = new Material(materialURP); // ?? CLAVE
        r.material.color = color;

        XRGrabInteractable grab = cube.AddComponent<XRGrabInteractable>();
        grab.trackPosition = false;
        grab.trackRotation = false;
        grab.throwOnDetach = false;

        grab.selectEntered.AddListener(_ => OnCuboSeleccionado(cube));

        objectsList.Add(cube);
    }

    void CrearDistractor()
    {
        if (distractorPrefabs.Count == 0) return;
        if (distractoresActivos.Count >= maxDistractores) return;

        GameObject prefab = distractorPrefabs[
            Random.Range(0, distractorPrefabs.Count)
        ];

        bool desdeIzquierda = Random.value > 0.5f;

        Vector3 pos = desdeIzquierda
            ? puntoInicioIzquierda
            : puntoInicioDerecha;

        // Ajuste Z al centro del aula
        float offsetZ = Random.Range(-1.2f, 1.2f);
        pos.z = offsetZ;
        pos.y = -0.05f;


        GameObject distractor = Instantiate(prefab, pos, Quaternion.identity);

        // ? ESCALA CORRECTA (MUY IMPORTANTE)
        distractor.transform.localScale = Vector3.one * 0.9f;

        // ? SIN INTERACCIÓN
        Destroy(distractor.GetComponent<Collider>());
        Destroy(distractor.GetComponent<XRGrabInteractable>());

        // ?? MOVIMIENTO
        DistractorMover mover = distractor.AddComponent<DistractorMover>();
        mover.Init(
            xrCamera,
            velocidadDistractor,
            distanciaRecorrido,
            animWalk,
            desdeIzquierda
        );

        distractoresActivos.Add(distractor);
        distractoresPrincipales.Add(distractor);
    }

    void CrearDistractorSecundarioEnPiso()
    {
        if (distractorSecundarioPrefab == null) return;

        bool desdeIzquierda = Random.value > 0.5f;

        // Base izquierda o derecha
        Vector3 pos = desdeIzquierda ? puntoInicioIzquierda : puntoInicioDerecha;

        // ?? Ajuste de posición: más atrás y algo de variación lateral
        pos.z = Random.Range(-0.5f, 0.5f);   // ?? más atrás que antes (-1.2 a 1.2)
        pos.x += Random.Range(-0.5f, 0.5f);  // ?? un poco de desplazamiento lateral
        pos.y = -0.05f;                       // ?? en el piso

        GameObject distractor = Instantiate(
            distractorSecundarioPrefab,
            pos,
            Quaternion.identity
        );

        distractor.transform.SetParent(this.transform);

        Destroy(distractor.GetComponent<Collider>());
        Destroy(distractor.GetComponent<XRGrabInteractable>());

        DistractorMover mover = distractor.AddComponent<DistractorMover>();
        mover.Init(
            xrCamera,
            velocidadDistractor,
            distanciaRecorrido,
            animWalk,
            desdeIzquierda
        );

        distractoresActivos.Add(distractor);
    }


    IEnumerator CicloDistractores()
    {
        // ? Primer distractor rápido
        yield return new WaitForSeconds(3f);
        CrearDistractor();

        while (true)
        {
            // ? Tiempo variable para el segundo
            float espera = Random.Range(
                tiempoEntreDistractores * 1.2f,
                tiempoEntreDistractores * 2.2f
            );

            yield return new WaitForSeconds(espera);

            if (!inputBloqueado && distractoresPrincipales.Count < maxDistractores)
                CrearDistractor();
        }
    }
    IEnumerator CicloDistractorSecundario()
    {
        while (true)
        {
            yield return new WaitForSeconds(tiempoEntreDistractorSecundario);

            // ? Limitar cantidad de secundarios en escena
            int secundariosActivos = 0;
            foreach (var d in distractoresActivos)
                if (d != null && d.name.Contains(distractorSecundarioPrefab.name))
                    secundariosActivos++;

            if (secundariosActivos >= 1) continue; // ya hay uno, espera

            CrearDistractorSecundarioEnPiso();
        }
    }


    // =====================================================
    void IniciarNuevoColor()
    {
        if (colorActualIndex >= coloresSecuencia.Count)
        {
            FinalizarFase();
            return;
        }

        colorObjetivo = coloresSecuencia[colorActualIndex];

        // MEDICIÓN: inicio de estímulo
        tiempoInicioEstimulo = Time.time;

        screenGO.SetActive(true);
        instructionText.text =
            $"Ahora selecciona los cubos de color\n\n{NombreColor(colorObjetivo)}";

        ReproducirAudioColor(colorObjetivo);
        StartCoroutine(OcultarPantalla());

        if (activarCambioColores)
        {
            if (cambioColoresCoroutine != null)
                StopCoroutine(cambioColoresCoroutine);

            cambioColoresCoroutine = StartCoroutine(CambiarColoresAleatoriamente());
        }
    }
    // =====================================================
    IEnumerator CambiarColoresAleatoriamente()
    {
        while (true)
        {
            yield return new WaitForSeconds(tiempoCambioColor);

            foreach (GameObject cube in objectsList)
            {
                if (cube == null) continue;

                if (Random.value < probabilidadCambio)
                {
                    Color nuevoColor = coloresSecuencia[
                        Random.Range(0, coloresSecuencia.Count)
                    ];

                    cube.GetComponent<Renderer>().material.color = nuevoColor;
                }
            }
        }
    }

    IEnumerator OcultarPantalla()
    {
        yield return new WaitForSeconds(3.5f);
        screenGO.SetActive(false);
    }

    // =====================================================
    void OnCuboSeleccionado(GameObject cube)
    {
        if (inputBloqueado) return;

        inputBloqueado = true;
        StartCoroutine(DesbloquearInput());

        // MEDICIÓN
        totalIntentos++;
        float tiempoReaccion = Time.time - tiempoInicioEstimulo;
        tiemposReaccion.Add(tiempoReaccion);
       
        bool correcto = cube.GetComponent<Renderer>().material.color == colorObjetivo;
        bool impulsivo = false;

        if (!correcto && tiempoReaccion < 1.2f)
            impulsivo = true;

        // EVALUACION 
        EvaluationResultsManager.Instance.RegisterAttempt(
            "Fase 2",
            correcto,
            impulsivo
        );
        
        if (cube.GetComponent<Renderer>().material.color == colorObjetivo)
        {
            aciertos++;
            audioSource.PlayOneShot(audioCorrecto);
            objectsList.Remove(cube);
            Destroy(cube);

            if (!QuedanCubosDelColor())
            {
                colorActualIndex++;
                IniciarNuevoColor();
            }
        }
        else
        {
            errores++;
            audioSource.PlayOneShot(audioIncorrecto);
        }
    }

    IEnumerator DesbloquearInput()
    {
        yield return new WaitForSeconds(0.25f);
        inputBloqueado = false;
    }

    bool QuedanCubosDelColor()
    {
        foreach (GameObject obj in objectsList)
            if (obj != null &&
                obj.GetComponent<Renderer>().material.color == colorObjetivo)
                return true;
        return false;
    }

    void ReproducirAudioColor(Color color)
    {
        if (color == Color.blue) audioSource.PlayOneShot(audioAzul);
        else if (color == Color.red) audioSource.PlayOneShot(audioRojo);
        else if (color == Color.green) audioSource.PlayOneShot(audioVerde);
        else if (color == Color.yellow) audioSource.PlayOneShot(audioAmarillo);
    }

    // =====================================================
    void FinalizarFase()
    {

        estado = EstadoFase.Completada; // ? SOLO AQUÍ

        if (distractorSecundarioCoroutine != null)
            StopCoroutine(distractorSecundarioCoroutine);

        if (distractorCoroutine != null)
            StopCoroutine(distractorCoroutine);

        for (int i = distractoresActivos.Count - 1; i >= 0; i--)
        {
            if (distractoresActivos[i] != null)
                Destroy(distractoresActivos[i]);
        }

        distractoresActivos.Clear();
        distractoresPrincipales.Clear();

        inputBloqueado = true;

        if (cambioColoresCoroutine != null)
            StopCoroutine(cambioColoresCoroutine);

        float tiempoTotal = Time.time - tiempoInicioFase;

        EvaluationResultsManager.Instance.EndPhase("Fase 2", tiempoTotal);


        // RESULTADOS (aquí luego irá Phase6 / ResultsManager)
        Debug.Log("PHASE 2 RESULTADOS");
        Debug.Log("Tiempo total: " + tiempoTotal);
        Debug.Log("Intentos: " + totalIntentos);
        Debug.Log("Aciertos: " + aciertos);
        Debug.Log("Errores: " + errores);

        screenGO.SetActive(true);
        instructionText.text = "Muy bien, terminaste esta actividad";

        audioSource.PlayOneShot(audioFinalFase2);
        StartCoroutine(IrAFase3());
    }

    IEnumerator IrAFase3()
    {
        float espera = audioFinalFase2 != null ? audioFinalFase2.length + 0.5f : 2f;
        yield return new WaitForSeconds(espera);

        screenGO.SetActive(false);

        // ?? APAGAR PHASE 2 COMPLETAMENTE
        gameObject.SetActive(false);

        Phase3Manager phase3 = FindObjectOfType<Phase3Manager>(true);
        if (phase3 != null)
        {
            phase3.gameObject.SetActive(true);
            phase3.IniciarFase3();
        }
    }

    string NombreColor(Color c)
    {
        if (c == Color.blue) return "AZUL";
        if (c == Color.red) return "ROJO";
        if (c == Color.green) return "VERDE";
        if (c == Color.yellow) return "AMARILLO";
        return "OBJETIVO";
    }
        void OnDisable()
    {
        StopAllCoroutines();

        foreach (var d in distractoresActivos)
            if (d != null) Destroy(d);

        distractoresActivos.Clear();
        distractoresPrincipales.Clear();
        
        // ??? Si se apagó sin terminar, vuelve a INCOMPLETA
        if (estado != EstadoFase.Completada)
            estado = EstadoFase.Incompleta;
    }

    class DistractorMover : MonoBehaviour
    {
        private float velocidad;
        private float distancia;
        private Vector3 inicio;
        private Vector3 direccion;
        private float zigzagOffset;

        private Animator animator;
        private Transform xrCamera;

        // Estados
        private enum Estado { Caminar, Pausa, Animar, Sprint }
        private Estado estadoActual = Estado.Caminar;

        private float timerEstado;
        private float duracionEstado;

        // Animaciones (deben existir en el Animator)
        private string animWalk = "Fire_Running";
        private string animIdle = "Fire_Idle";
        private string animJump = "Fire_Jump";
        private string animAttack = "Attack";
        private string animSprint = null;

        public void Init(
            Transform camera,
            float vel,
            float dist,
            string animCaminar,
            bool desdeIzquierda
        )
        {
            xrCamera = camera;
            velocidad = vel;
            distancia = dist;
            animWalk = animCaminar;

            inicio = transform.position;
            direccion = desdeIzquierda ? Vector3.right : Vector3.left;

            Vector3 lookDir = direccion;
            lookDir.y = 0;
            transform.rotation = Quaternion.LookRotation(lookDir);

            animator = GetComponentInChildren<Animator>();

            CambiarEstado(Estado.Caminar, Random.Range(2f, 4f));
        }

        void Update()
        {
            timerEstado += Time.deltaTime;

            switch (estadoActual)
            {
                case Estado.Caminar:
                    MovimientoCaminar();
                    break;

                case Estado.Pausa:
                    MirarAlNiño();
                    break;

                case Estado.Animar:
                    MirarAlNiño();
                    break;

                case Estado.Sprint:
                    MovimientoSprint();
                    break;
            }

            if (timerEstado >= duracionEstado)
                ElegirNuevoEstado();

            if (Vector3.Distance(inicio, transform.position) > distancia)
                Destroy(gameObject);
        }

        // ================= MOVIMIENTOS =================

        void MovimientoCaminar()
        {
            zigzagOffset += Time.deltaTime * 2f;
            Vector3 zigzag = transform.right * Mathf.Sin(zigzagOffset) * 0.002f;

            transform.position +=
                (direccion * velocidad * Time.deltaTime) + zigzag;
        }

        void MovimientoSprint()
        {
            transform.position +=
                direccion * velocidad * 2.2f * Time.deltaTime;
        }

        void MirarAlNiño()
        {
            Vector3 look = xrCamera.position - transform.position;
            look.y = 0;

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(look),
                Time.deltaTime * 3f
            );
        }

        // ================= ESTADOS =================

        void CambiarEstado(Estado nuevo, float duracion)
        {
            estadoActual = nuevo;
            timerEstado = 0f;
            duracionEstado = duracion;

            if (animator == null || animator.runtimeAnimatorController == null)
                return;

            void PlaySafe(string anim)
            {
                if (string.IsNullOrEmpty(anim)) return;

                int hash = Animator.StringToHash(anim);
                if (animator.HasState(0, hash))
                    animator.Play(hash);
            }


            switch (estadoActual)
            {
                case Estado.Caminar:
                    PlaySafe(animWalk);
                    break;

                case Estado.Pausa:
                    PlaySafe(animIdle);
                    break;

                case Estado.Animar:
                    if (Random.value > 0.5f)
                        PlaySafe(animJump);
                    else
                        PlaySafe(animAttack);
                    break;

                case Estado.Sprint:
                    PlaySafe(animSprint);
                    break;
            }
        }


        void ElegirNuevoEstado()
        {
            float r = Random.value;

            if (r < 0.35f)
                CambiarEstado(Estado.Caminar, Random.Range(2f, 4f));
            else if (r < 0.55f)
                CambiarEstado(Estado.Pausa, Random.Range(1f, 2f));
            else if (r < 0.8f)
                CambiarEstado(Estado.Animar, Random.Range(1f, 1.8f));
            else
                CambiarEstado(Estado.Sprint, Random.Range(1f, 2f));
        }
    }
}
