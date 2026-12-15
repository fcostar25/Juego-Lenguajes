using JuegoLenguajes.Comun;
using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Puerta que aparece al vencer al jefe. Al cruzarla termina el nivel.</summary>
    public class PortalSalida : MonoBehaviour
    {
        bool usado;

        void OnTriggerEnter2D(Collider2D otro)
        {
            if (usado || !otro.TryGetComponent(out JugadorVida jugador) || jugador.Muerto) return;
            usado = true;
            jugador.GetComponent<JugadorMovimiento>().Inmovil = true;
            GestorCueva.CompletarNivel();
        }
    }
}
