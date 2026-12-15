using UnityEngine;

[DisallowMultipleComponent]
public class SeguirJugador : MonoBehaviour
{
    [SerializeField] private Transform jugador;
    private float distanciaX;
    private Camera camara;
    private float bordeFondo;
    private float inicioX;

    private void Start()
    {
        if (jugador == null)
        {
            GameObject objetivo = GameObject.FindWithTag("Player");
            if (objetivo == null)
            {
                Debug.LogWarning("La cámara no encontró al jugador.", this);
                enabled = false;
                return;
            }
            jugador = objetivo.transform;
        }

        // Conserva el encuadre elegido en la escena.
        inicioX = transform.position.x;
        distanciaX = inicioX - jugador.position.x;
        camara = GetComponent<Camera>();
        bordeFondo = float.PositiveInfinity;
        foreach (var fondo in Object.FindObjectsByType<SpriteRenderer>())
        {
            if (fondo.enabled && fondo.sprite != null && fondo.gameObject.scene == gameObject.scene
                && fondo.name.StartsWith("00_bg"))
                bordeFondo = Mathf.Min(bordeFondo, fondo.bounds.min.x);
        }
    }

    private void LateUpdate()
    {
        if (jugador == null) return;
        Vector3 posicion = transform.position;
        // Mantiene el borde visible dentro del fondo aunque cambie la ventana.
        float limiteIzquierdo = inicioX;
        if (camara != null && camara.orthographic && !float.IsInfinity(bordeFondo))
            limiteIzquierdo = bordeFondo + camara.orthographicSize * camara.aspect;
        posicion.x = Mathf.Max(limiteIzquierdo, jugador.position.x + distanciaX);
        transform.position = posicion;
    }
}
