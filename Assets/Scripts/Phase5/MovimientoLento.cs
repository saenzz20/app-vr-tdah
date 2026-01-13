using UnityEngine;

public class MovimientoLento : MonoBehaviour
{
    [Header("Movimiento Suave (VR Friendly)")]
    public float amplitud = 0.08f;
    public float velocidad = 1.2f;

    private Vector3 posicionInicial;

    void Start()
    {
        posicionInicial = transform.position;
    }

    void Update()
    {
        float offset = Mathf.Sin(Time.time * velocidad) * amplitud;
        transform.position = posicionInicial + new Vector3(offset, 0, 0);
    }
}
