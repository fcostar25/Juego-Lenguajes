using UnityEngine;

namespace Superficie
{
    /// <summary>
    /// Capa de fondo que se mueve mas lento que la camara (efecto de profundidad).
    /// La posicion se calcula respecto a una posicion de camara fija, asi el resultado
    /// no depende del orden en que se ejecutan los Start (la camara se reubica al iniciar).
    /// </summary>
    [DefaultExecutionOrder(100)] // despues de que la camara se mueva en su LateUpdate
    public class Parallax : MonoBehaviour
    {
        [Tooltip("0 = fijo en el mundo, 1 = se mueve igual que la camara.")]
        [Range(0f, 1f)] public float factorX = 0.5f;
        [Range(0f, 1f)] public float factorY = 0.3f;
        [Tooltip("Posicion de camara para la cual la capa esta en su posicion original.")]
        public Vector2 camaraReferencia = new Vector2(0f, 8f);

        Transform cam;
        Vector3 inicio;

        void Awake() => inicio = transform.position;

        void Start() => cam = Camera.main != null ? Camera.main.transform : null;

        void LateUpdate()
        {
            if (cam == null) return;
            Vector2 d = (Vector2)cam.position - camaraReferencia;
            transform.position = inicio + new Vector3(d.x * factorX, d.y * factorY, 0f);
        }
    }
}
