using System.Collections;
using UnityEngine;

namespace Superficie
{
    /// <summary>Orco: patrulla, persigue al jugador si lo ve y ataca con el hacha (medio corazon).</summary>
    public class Orco : EnemigoBase
    {
        public float velocidadPatrulla = 1.4f;
        public float velocidadPersecucion = 2.6f;
        public float rangoVision = 6f;
        public float rangoAtaque = 1.1f;
        public float enfriamientoAtaque = 1.1f;
        public Vector2 tamanoHachazo = new Vector2(1.1f, 1.0f);
        [Tooltip("Impulso para subir escalones de 1 bloque mientras persigue.")]
        public float impulsoSalto = 9.5f;

        bool atacando;
        float proximoAtaque;

        protected override void Update()
        {
            base.Update();
            if (muerto || atacando) return;

            float dist = DistanciaJugador(out Vector2 delta);
            bool loVe = dist < rangoVision && Mathf.Abs(delta.y) < 1.6f;

            if (loVe && Mathf.Abs(delta.x) < rangoAtaque && Time.time >= proximoAtaque)
            {
                StartCoroutine(Atacar(Mathf.Sign(delta.x)));
                return;
            }

            if (Aturdido) { anim.Reproducir("Herido"); return; }

            float vel;
            if (loVe && Mathf.Abs(delta.x) > 0.4f)
            {
                Mirar(delta.x);
                vel = HaySueloAdelante(direccion) || HayBajadaCorta(direccion) ? velocidadPersecucion : 0f;
                // Escalon bajo delante (pared a los pies pero no a la altura de la cabeza): lo salta
                if (HayParedAdelante(direccion) && !HayParedAdelante(direccion, 0.5f, 1.5f) && EnSuelo())
                {
                    vel = velocidadPersecucion;
                    rb.linearVelocity = new Vector2(direccion * vel, impulsoSalto);
                }
            }
            else
            {
                if (!HaySueloAdelante(direccion) || HayParedAdelante(direccion)) Mirar(-direccion);
                vel = velocidadPatrulla;
            }
            rb.linearVelocity = new Vector2(direccion * vel, rb.linearVelocity.y);
            anim.Reproducir(vel > 0f ? "Caminar" : "Idle");
        }

        /// <summary>Hay suelo poco mas abajo (escalon de bajada de hasta ~2 bloques): puede dejarse caer.</summary>
        bool HayBajadaCorta(float dir)
        {
            Vector2 origen = (Vector2)transform.position + new Vector2(dir * 0.6f, 0.2f);
            return Physics2D.Raycast(origen, Vector2.down, 2.4f, Capas.MascaraSuelo).collider != null;
        }

        bool EnSuelo()
        {
            if (rb.linearVelocity.y > 0.1f) return false;
            Vector2 origen = (Vector2)transform.position + new Vector2(0f, 0.1f);
            return Physics2D.BoxCast(origen, new Vector2(0.5f, 0.1f), 0f, Vector2.down, 0.15f, Capas.MascaraSuelo).collider != null;
        }

        IEnumerator Atacar(float lado)
        {
            atacando = true;
            Mirar(lado);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            anim.Reproducir("Atacar", true);

            yield return new WaitForSeconds(0.3f); // levanta el hacha (aviso)
            Vector2 centro = (Vector2)transform.position + new Vector2(direccion * 0.6f, 0.5f);
            GolpearEnArea(centro, tamanoHachazo, danioContacto);

            yield return new WaitForSeconds(Mathf.Max(0.1f, anim.Duracion("Atacar") - 0.3f));
            proximoAtaque = Time.time + enfriamientoAtaque;
            atacando = false;
        }

        protected override void AlRecibirGolpe(Vector2 origen)
        {
            if (atacando) return; // no se interrumpe el ataque
            base.AlRecibirGolpe(origen);
            Mirar(origen.x - transform.position.x); // se voltea hacia quien le disparo
        }
    }
}
