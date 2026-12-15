using JuegoLenguajes.Comun;
using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Zona invisible que enseña un control la primera vez que se pasa por ella.</summary>
    public class Cartel : MonoBehaviour
    {
        [SerializeField, TextArea] string texto;
        [SerializeField] float duracion = 4f;

        void OnTriggerEnter2D(Collider2D otro)
        {
            if (!otro.TryGetComponent(out JugadorVida _)) return;
            InterfazCueva.Mensaje(texto, duracion);
            Destroy(gameObject);
        }
    }
}
