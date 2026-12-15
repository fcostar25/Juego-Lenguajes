using System.Collections;
using UnityEngine;

namespace Superficie
{
    /// <summary>
    /// Jabali: patrulla y, si ve al jugador de frente, embiste a toda velocidad.
    /// Si el jugador lo mata, gana FLECHAS RAPIDAS (mas velocidad de ataque) un tiempo.
    /// </summary>
    public class Jabali : EnemigoBase
    {
        public float velocidadPatrulla = 1.3f;
        public float velocidadEmbestida = 8f;
        public float rangoVision = 7f;
        public float duracionEmbestida = 1.4f;
        public float aturdidoTrasEmbestir = 0.9f;
        [Tooltip("Segundos que dura el bonus de flechas rapidas.")]
        public float duracionArcoRapido = 25f;

        bool embistiendo;
        float proximaEmbestida;

        protected override void Update()
        {
            base.Update();
            if (muerto || embistiendo) return;
            if (Aturdido) { rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y); anim.Reproducir("Idle"); return; }

            float dist = DistanciaJugador(out Vector2 delta);
            bool deFrente = Mathf.Sign(delta.x) == direccion || Mathf.Abs(delta.x) < 1f;
            if (dist < rangoVision && Mathf.Abs(delta.y) < 1.2f && deFrente && Time.time >= proximaEmbestida)
            {
                StartCoroutine(Embestir(Mathf.Sign(delta.x)));
                return;
            }

            if (!HaySueloAdelante(direccion, 0.7f) || HayParedAdelante(direccion, 0.9f)) Mirar(-direccion);
            rb.linearVelocity = new Vector2(direccion * velocidadPatrulla, rb.linearVelocity.y);
            anim.Reproducir("Caminar");
        }

        IEnumerator Embestir(float lado)
        {
            embistiendo = true;
            Mirar(lado);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            anim.Reproducir("Idle", true);

            // Aviso: rasca el suelo
            float t = 0f;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                render.color = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.55f), Mathf.PingPong(t * 8f, 1f));
                yield return null;
            }
            render.color = Color.white;

            anim.Reproducir("Correr", true);
            t = 0f;
            while (t < duracionEmbestida)
            {
                t += Time.deltaTime;
                if (!HaySueloAdelante(direccion, 0.7f) || HayParedAdelante(direccion, 0.9f)) break;
                rb.linearVelocity = new Vector2(direccion * velocidadEmbestida, rb.linearVelocity.y);
                yield return null;
            }
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            finAturdido = Time.time + aturdidoTrasEmbestir;
            proximaEmbestida = Time.time + aturdidoTrasEmbestir + 1f;
            embistiendo = false;
        }

        protected override void AlRecibirGolpe(Vector2 origen)
        {
            if (embistiendo) return; // no lo frenas mientras embiste
            base.AlRecibirGolpe(origen);
            Mirar(origen.x - transform.position.x);
        }

        protected override void AlMorir()
        {
            if (Jugador == null) return;
            var efectos = Jugador.GetComponent<EfectosEstado>();
            if (efectos != null) efectos.Aplicar(TipoEfecto.ArcoRapido, duracionArcoRapido);
            HUDNivel.Mensaje("¡Jabalí derrotado! FLECHAS RÁPIDAS");
        }
    }
}
