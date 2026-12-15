using JuegoLenguajes.Comun;
using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Cristales: quitan vida y devuelven a suelo firme. Con la espada hacia abajo se rebota en ellos.</summary>
    public class Pinchos : MonoBehaviour, IRebotable
    {
        [SerializeField] int dano = 1;

        void OnTriggerStay2D(Collider2D otro)
        {
            if (otro.TryGetComponent(out JugadorVida jugador)) jugador.DanoDePeligro(dano);
        }
    }
}
