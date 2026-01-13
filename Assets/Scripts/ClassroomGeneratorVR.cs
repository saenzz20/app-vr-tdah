using UnityEngine;
using UnityEngine.XR;
using Unity.XR.CoreUtils;

public class ClassroomGeneratorVR : MonoBehaviour
{
    [Header("Materiales")]
    public Material roomMaterial;


    [Header("Referencias")]
    public Transform menuPrincipal;

    [Header("NPC / Profesor")]
    public GameObject teacherPrefab;
    public bool showTeacher = true;


    [Header("Dimensiones del aula")]
    public float roomWidth = 8f;
    public float roomLength = 10f;
    public float roomHeight = 3f;

    [Header("Prefabs aula")]
    public GameObject doorPrefab;
    public GameObject boardPrefab;
    public GameObject chairPrefab;

    [Header("Desk y trabajo")]
    public GameObject deskPrefab;
    public GameObject screenPrefab;
    public GameObject laptopPrefab;
    public GameObject pcPrefab;
    public GameObject keyboardPrefab;
    public GameObject mousePrefab;
    public GameObject pencilBoxPrefab;
    public GameObject deskChairPrefab;

    [Header("Lockers / Racks")]
    public GameObject locker1Prefab;
    public GameObject locker2Prefab;
    public GameObject locker3Prefab;
    //public GameObject rackEmptyPrefab;
    public GameObject rackBooksPrefab;
    public GameObject boxPrefab;

    [Header("Ambiente / Seguridad")]
    public GameObject securityCameraPrefab;
    public GameObject fireExtinguisherPrefab;
    public GameObject exitSignPrefab;
    public GameObject projectorPrefab;
    public GameObject airVentPrefab;

    [Header("UX")]
    public int numberOfChairs = 6;

    void Start()
    {
        CreateTeacher();

        CreateRoom();
        CreateBoard();
        CreateDeskArea();
        CreateDoor();
        CreateStudentChairs();
        CreateStorage();
        CreateBoxesNearRacks();
        CreateSafetyElements();
        PositionPlayer();
    }
    // ===============================
    // TEACHER
    // ===============================

    void CreateTeacher()
    {
        if (!showTeacher || teacherPrefab == null)
        {
            Debug.LogWarning("Teacher no creado: faltan referencias");
            return;
        }

        Vector3 teacherPos = new Vector3(
            -1.36f,   // X
            0f,       // Y
            3.08f     // Z
        );

        Quaternion teacherRot = Quaternion.Euler(
            0f,
            -180f,
            0f
        );

        GameObject teacher = Instantiate(
            teacherPrefab,
            teacherPos,
            teacherRot
        );

        teacher.name = "TeacherNPC";
        teacher.transform.localScale = Vector3.one;

        // Reproducir animación Idle en loop
        Animator anim = teacher.GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.applyRootMotion = false;
            anim.Play(0);
        }

        Debug.Log("Teacher creado en posición fija correcta");
    }


    // ===============================
    // AULA BASE
    // ===============================
    void CreateRoom()
    {
        CreateCube("Floor", new Vector3(0, 0, 0), new Vector3(roomWidth, 0.1f, roomLength));
        CreateCube("Ceiling", new Vector3(0, roomHeight, 0), new Vector3(roomWidth, 0.1f, roomLength));

        CreateCube("Wall_Front", new Vector3(0, roomHeight / 2, roomLength / 2),
            new Vector3(roomWidth, roomHeight, 0.1f));
        CreateCube("Wall_Back", new Vector3(0, roomHeight / 2, -roomLength / 2),
            new Vector3(roomWidth, roomHeight, 0.1f));
        CreateCube("Wall_Left", new Vector3(-roomWidth / 2, roomHeight / 2, 0),
            new Vector3(0.1f, roomHeight, roomLength));
        CreateCube("Wall_Right", new Vector3(roomWidth / 2, roomHeight / 2, 0),
            new Vector3(0.1f, roomHeight, roomLength));
    }

    void CreateCube(string name, Vector3 pos, Vector3 scale)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;

        Renderer rend = go.GetComponent<Renderer>();
        if (rend != null && roomMaterial != null)
        {
            rend.material = roomMaterial;
        }
    }


    // ===============================
    // PIZARRA
    // ===============================
    void CreateBoard()
    {
        Instantiate(
            boardPrefab,
            new Vector3(0, 1.1f, roomLength / 2 - 0.10f),
            Quaternion.Euler(0f, 180f, 0f) // ?? gira la pizarra
        );
    }


    // ===============================
    // DESK COMPLETO
    // ===============================
    void CreateDeskArea()
    {
        Vector3 deskPos = new Vector3(-1.6f, 0, roomLength / 2 - 1.7f);
        GameObject desk = Instantiate(deskPrefab, deskPos, Quaternion.identity);

        Renderer deskRenderer = desk.GetComponentInChildren<Renderer>();
        Bounds deskBounds = deskRenderer.bounds;

        float deskTopY = deskBounds.max.y;
        float cx = deskBounds.center.x;
        float cz = deskBounds.center.z;

        float flatOffset = 0.01f;
        float baseOffset = 0.02f;

        // KEYBOARD
        Instantiate(keyboardPrefab,
            new Vector3(cx - 0.05f, deskTopY + flatOffset, cz + 0.22f),
            Quaternion.identity);

        // MOUSE (A LA DERECHA)
        Instantiate(mousePrefab,
            new Vector3(cx + 0.30f, deskTopY + flatOffset, cz + 0.22f),
            Quaternion.identity);

        // MONITOR CENTRAL
        Instantiate(screenPrefab,
            new Vector3(cx, deskTopY + baseOffset, cz - 0.28f),
            Quaternion.identity);

        // MONITOR SECUNDARIO (DERECHA)
        Instantiate(screenPrefab,
            new Vector3(cx + 0.45f, deskTopY + baseOffset, cz - 0.28f),
            Quaternion.identity);

        // PANTALLA ADICIONAL (IZQUIERDA)
        Instantiate(screenPrefab,
            new Vector3(cx - 0.45f, deskTopY + baseOffset, cz - 0.28f),
            Quaternion.identity);

        // LAPTOP
        Instantiate(laptopPrefab,
            new Vector3(cx - 0.35f, deskTopY + flatOffset, cz + 0.05f),
            Quaternion.identity);

        // CPU
        Instantiate(pcPrefab,
            new Vector3(cx + 0.55f, deskTopY + baseOffset, cz - 0.10f),
            Quaternion.identity);

        // PENCIL BOX (ESQUINA)
        Instantiate(pencilBoxPrefab,
            new Vector3(cx - 0.50f, deskTopY + flatOffset, cz + 0.30f),
            Quaternion.identity);

        // SILLA DEL DESK
        Instantiate(deskChairPrefab,
            new Vector3(cx, 0, cz + 0.90f),
            Quaternion.Euler(0, 360, 0));
    }

    // ===============================
    // PUERTA
    // ===============================
    void CreateDoor()
    {
        Vector3 doorPos = new Vector3(-roomWidth / 2 + 0.05f, 0, -roomLength / 2 + 1.5f);
        Instantiate(doorPrefab, doorPos, Quaternion.Euler(0, 90, 0));
        Instantiate(exitSignPrefab, doorPos + new Vector3(0, 2.2f, 0), Quaternion.Euler(0, 90, 0));
    }

    // ===============================
    // SILLAS ESTUDIANTES
    // ===============================
    void CreateStudentChairs()
    {
        float startZ = -roomLength / 4;

        float spacingX = 1.6f; // separación lateral
        float spacingZ = 1.8f; // separación entre filas

        for (int i = 0; i < numberOfChairs; i++)
        {
            int column = i % 3;   // 3 sillas por fila
            int row = i / 3;

            float x = (column - 1) * spacingX;
            float z = startZ - row * spacingZ;

            Instantiate(
                chairPrefab,
                new Vector3(x, 0, z),
                Quaternion.identity
            );
        }
    }


    // ===============================
    // LOCKERS + RACKS
    // ===============================
    void CreateStorage()
    {
        float z = -roomLength / 4;

        // LOCKERS DE PIE (YA EXISTENTES)
        Instantiate(locker1Prefab, new Vector3(roomWidth / 2 - 0.6f, 0, z), Quaternion.identity);
        Instantiate(locker2Prefab, new Vector3(roomWidth / 2 - 0.6f, 0, z + 1.3f), Quaternion.identity);
        Instantiate(locker3Prefab, new Vector3(roomWidth / 2 - 0.6f, 0, z + 2.6f), Quaternion.identity);

        // ?? LOCKERS COLGADOS (NUEVOS)
        float wallX = -roomWidth / 2 + 0.12f; // pared izquierda
        float hangY = 1.6f;                  // altura colgado
        float spacingZ = 1.4f;

        GameObject[] hangingLockers =
        {
        locker1Prefab,
        locker2Prefab,
        locker3Prefab,
        locker1Prefab // reutilizamos para completar 4
    };

        for (int i = 0; i < hangingLockers.Length; i++)
        {
            GameObject locker = Instantiate(
                hangingLockers[i],
                new Vector3(wallX, hangY, z + i * spacingZ),
                Quaternion.Euler(0, 90, 0)
            );

            // ?? Para que no "caiga" visualmente
            locker.transform.position += Vector3.up * 0.01f;
        }

    }


    // ===============================
    // BOXES AL LADO DE RACKS
    // ===============================
    void CreateBoxesNearRacks()
    {
        Vector3 basePos = new Vector3(
            -roomWidth / 2 + 1.6f,   // X (pared izquierda)
            0f,                     // Y (suelo)
            roomLength / 4           // Z inicial
        );

        float spacing = 1.5f; // ?? MÁS distancia entre lockers

        for (int i = 0; i < 3; i++)
        {
            Instantiate(
                boxPrefab,
                basePos + new Vector3(0, 0, i * spacing),
                Quaternion.Euler(0, 180f, 0) // ?? giro 180°
            );
        }
    }

    // ===============================
    // SEGURIDAD / AMBIENTE
    // ===============================
    void CreateSafetyElements()
    {
        Instantiate(securityCameraPrefab,
            new Vector3(roomWidth / 2 - 0.2f, roomHeight - 0.3f, roomLength / 2 - 0.2f),
            Quaternion.Euler(0, -135, 0));

        Instantiate(fireExtinguisherPrefab,
            new Vector3(-roomWidth / 2 + 0.2f, 0, -roomLength / 2 + 2.5f),
            Quaternion.identity);

        // ?? PROYECTORES (3 EN LÍNEA)
        float projY = roomHeight - 0.25f;
        float projZ = roomLength / 4;
        float projSpacing = 1.6f;

        Instantiate(projectorPrefab,
            new Vector3(0, projY, projZ),
            Quaternion.identity);

        Instantiate(projectorPrefab,
            new Vector3(-projSpacing, projY, projZ),
            Quaternion.identity);

        Instantiate(projectorPrefab,
            new Vector3(projSpacing, projY, projZ),
            Quaternion.identity);

        Instantiate(airVentPrefab,
            new Vector3(0, roomHeight - 0.05f, -roomLength / 4),
            Quaternion.identity);
    }


    // ===============================
    // VR PLAYER
    // ===============================
    void PositionPlayer()
    {
        XROrigin xrOrigin = FindObjectOfType<XROrigin>();
        if (!xrOrigin) return;
        xrOrigin.transform.position = new Vector3(0, 0, -roomLength / 2 + 2f);
    }
}
