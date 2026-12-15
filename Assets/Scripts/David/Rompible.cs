using JuegoLenguajes.Comun;
using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Barricada que se rompe a espadazos y esconde un secreto. No vuelve a aparecer.</summary>
    public class Rompible : MonoBehaviour, IDanable
    {
        [SerializeField] int resistencia = 3;
        [SerializeField] AudioClip sonidoRotura;
        [SerializeField] GameObject particulas;

        public bool RecibirDano(int cantidad, Vector2 origen)
        {
            if (resistencia <= 0) return false;
            resistencia--;
            CamaraSeguimiento.Sacudir(0.1f, 0.1f);
            if (particulas != null) Instantiate(particulas, GetComponent<Collider2D>().bounds.center, Quaternion.identity);
            if (resistencia == 0)
            {
                Sonido.Reproducir(sonidoRotura, 1f);
                Destroy(gameObject);
            }
            return true;
        }
    }
}
