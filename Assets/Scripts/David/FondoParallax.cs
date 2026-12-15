using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Capa de fondo que se mueve más despacio que la cámara y se repite sin cortes.</summary>
    [DefaultExecutionOrder(100)]
    public class FondoParallax : MonoBehaviour
    {
        [Tooltip("0 = pegado a la cámara (muy lejos), 1 = se mueve como el nivel.")]
        [SerializeField] Vector2 velocidad = new Vector2(0.3f, 0.2f);
        [SerializeField] float anchoImagen = 60f;
        [SerializeField] float alturaReferencia = 26f;

        Transform camara;

        void Awake() => camara = Camera.main.transform;

        void LateUpdate()
        {
            float x = camara.position.x - Mathf.Repeat(camara.position.x * velocidad.x, anchoImagen) + anchoImagen * 0.5f;
            float y = camara.position.y - (camara.position.y - alturaReferencia) * velocidad.y;
            transform.position = new Vector3(x, y, 0f);
        }
    }
}
