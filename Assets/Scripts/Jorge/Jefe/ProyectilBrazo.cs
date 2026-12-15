using System.Collections.Generic;
using UnityEngine;

namespace Superficie
{
    /// <summary>Brazo-cohete que lanza el Golem. Viaja recto; se esquiva saltando o agachandose bajo el.</summary>
    public class ProyectilBrazo : MonoBehaviour
    {
        static readonly List<ProyectilBrazo> activos = new List<ProyectilBrazo>();

        public Vector2 tamanoGolpe = new Vector2(1.5f, 0.55f);
        public float vidaMaxima = 5f;

        Vector2 direccion = Vector2.left;
        float velocidad = 9f;
        int danio = 2;
        float nacimiento;

        void OnEnable()
        {
            activos.Add(this);
            nacimiento = Time.time;
        }

        void OnDisable() => activos.Remove(this);

        public void Lanzar(Vector2 dir, float vel, int medios)
        {
            direccion = dir.normalized;
            velocidad = vel;
            danio = medios;
            var r = GetComponent<SpriteRenderer>();
            if (r != null) r.flipX = direccion.x < 0f;
        }

        void Update()
        {
            transform.position += (Vector3)(direccion * velocidad * Time.deltaTime);

            var jugador = JugadorVida.Instancia;
            if (jugador != null && !jugador.Invulnerable &&
                Physics2D.OverlapBox(transform.position, tamanoGolpe, 0f, Capas.MascaraJugador) != null)
            {
                jugador.Golpear(danio, transform.position);
                Destroy(gameObject);
                return;
            }

            // Choca contra las paredes de la arena
            var pared = Physics2D.OverlapPoint((Vector2)transform.position + direccion * 0.8f, Capas.MascaraSuelo);
            if ((pared != null && !pared.usedByEffector) || Time.time - nacimiento > vidaMaxima)
            {
                CamaraSeguimiento.Temblar(0.1f, 0.08f);
                Destroy(gameObject);
            }
        }

        public static void DestruirTodos()
        {
            for (int i = activos.Count - 1; i >= 0; i--)
                if (activos[i] != null) Destroy(activos[i].gameObject);
            activos.Clear();
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireCube(transform.position, tamanoGolpe);
        }
    }
}
