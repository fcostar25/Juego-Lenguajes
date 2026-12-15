using JuegoLenguajes.Comun;
using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Media luna que recorre el suelo de la arena: hay que saltarla o atravesarla en el aire.</summary>
    public class OndaGuadana : MonoBehaviour
    {
        [SerializeField] LayerMask capaJugador, capaSuelo;
        [SerializeField] Vector2 tamano = new Vector2(0.8f, 1.5f);
        int direccion = 1;
        float velocidad;

        public void Lanzar(int dir, float rapidez)
        {
            direccion = dir;
            velocidad = rapidez;
            GetComponent<SpriteRenderer>().flipX = dir < 0;
            Destroy(gameObject, 4f);
        }

        void FixedUpdate()
        {
            transform.position += Vector3.right * (direccion * velocidad * Time.fixedDeltaTime);
            var golpe = Physics2D.OverlapBox(transform.position, tamano, 0f, capaJugador);
            if (golpe != null && golpe.TryGetComponent(out JugadorVida jugador)) jugador.RecibirDano(1, transform.position);
            if (Physics2D.Raycast(transform.position, Vector2.right * direccion, 0.6f, capaSuelo)) Destroy(gameObject);
        }
    }
}
