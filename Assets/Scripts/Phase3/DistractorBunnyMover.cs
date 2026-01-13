using UnityEngine;

public class DistractorBunnyMover : MonoBehaviour
{
    public float amplitud = 0.03f;
    public float frecuencia = 1f;

    private Vector3 posicionBase;

    void Start()
    {
        posicionBase = transform.position;
    }

    void Update()
    {
        // Movimiento sutil vertical (respiración)
        float y = Mathf.Abs(Mathf.Sin(Time.time * frecuencia)) * amplitud;
        transform.position = posicionBase + new Vector3(0, y, 0);
    }
}
