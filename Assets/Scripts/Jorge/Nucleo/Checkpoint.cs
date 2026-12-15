using UnityEngine;

namespace Superficie
{
    /// <summary>Bandera de punto de control: al tocarla se guarda la reaparicion y se recupera la vida.</summary>
    public class Checkpoint : MonoBehaviour
    {
        public Vector2 tamano = new Vector2(1.2f, 3f);

        bool activo;
        AnimadorSprites anim;

        void Awake() => anim = GetComponent<AnimadorSprites>();

        void Update()
        {
            if (activo || GestorNivel.Instancia == null) return;
            Vector2 centro = (Vector2)transform.position + new Vector2(0f, tamano.y * 0.5f);
            if (Physics2D.OverlapBox(centro, tamano, 0f, Capas.MascaraJugador) == null) return;
            if (JugadorVida.Instancia != null && JugadorVida.Instancia.Muerto) return;

            activo = true;
            if (anim != null) anim.Reproducir("Activa", true);
            GestorNivel.Instancia.ActivarCheckpoint(transform.position + Vector3.up * 0.1f);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position + new Vector3(0f, tamano.y * 0.5f), tamano);
        }
    }
}
