using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>El portal del Nivel 1 por el que llega el jugador: gira un momento y se cierra.</summary>
    public class PortalEntrada : MonoBehaviour
    {
        [SerializeField] Sprite[] cuadros;
        [SerializeField] float espera = 2.2f, cierre = 0.7f;

        SpriteRenderer visual;
        float reloj;

        void Awake() => visual = GetComponent<SpriteRenderer>();

        void Update()
        {
            reloj += Time.deltaTime;
            visual.sprite = cuadros[Mathf.FloorToInt(reloj * 12f) % cuadros.Length];
            float k = Mathf.Clamp01((reloj - espera) / cierre);
            transform.localScale = new Vector3(1f - k, 1f - k * k, 1f);
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
