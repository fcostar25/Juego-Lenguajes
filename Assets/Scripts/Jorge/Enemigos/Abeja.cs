using System.Collections;
using UnityEngine;

namespace Superficie
{
    /// <summary>
    /// Abeja: vuela alrededor de su punto de inicio; si el jugador se acerca, se lanza
    /// en picada. Su picadura hace que el jugador SALTE MENOS unos segundos.
    /// </summary>
    public class Abeja : EnemigoBase
    {
        public float amplitudVuelo = 1.5f;
        public float rangoDeteccion = 5.5f;
        public float velocidadPicada = 9f;
        public float velocidadRegreso = 3f;
        public float enfriamiento = 1.6f;
        public float duracionSaltoDebil = 5f;

        Vector2 origen;
        bool atacando;
        float proximoAtaque, fase;

        protected override void Awake()
        {
            base.Awake();
            origen = transform.position;
            fase = Random.value * 10f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        protected override void Update()
        {
            base.Update();
            if (muerto || atacando) return;

            fase += Time.deltaTime;
            Vector2 objetivo = origen + new Vector2(Mathf.Sin(fase * 1.2f) * amplitudVuelo, Mathf.Sin(fase * 2.4f) * 0.35f);
            Vector2 pos = Vector2.MoveTowards(transform.position, objetivo, velocidadRegreso * Time.deltaTime);
            Mirar(pos.x - transform.position.x);
            transform.position = pos;
            anim.Reproducir("Volar");

            float dist = DistanciaJugador(out Vector2 delta);
            if (dist < rangoDeteccion && Time.time >= proximoAtaque && !Aturdido)
                StartCoroutine(Picada());
        }

        IEnumerator Picada()
        {
            atacando = true;
            Mirar(Jugador.transform.position.x - transform.position.x);
            anim.Reproducir("Atacar", true);

            // Aviso: tiembla un momento antes de lanzarse
            Vector3 inicio = transform.position;
            float t = 0f;
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                transform.position = inicio + (Vector3)(Random.insideUnitCircle * 0.05f);
                yield return null;
            }
            transform.position = inicio;

            Vector2 destino = (Vector2)Jugador.transform.position + new Vector2(0f, 0.6f);
            Vector2 dir = (destino - (Vector2)transform.position).normalized;
            t = 0f;
            while (t < 0.65f && !Aturdido)
            {
                t += Time.deltaTime;
                transform.position += (Vector3)(dir * velocidadPicada * Time.deltaTime);
                yield return null;
            }
            proximoAtaque = Time.time + enfriamiento;
            atacando = false;
        }

        protected override void AlRecibirGolpe(Vector2 origenGolpe)
        {
            finAturdido = Time.time + 0.3f;
            anim.Reproducir("Herido", true);
        }

        protected override void AlGolpearJugador(JugadorVida jugador)
        {
            var efectos = jugador.GetComponent<EfectosEstado>();
            if (efectos != null) efectos.Aplicar(TipoEfecto.SaltoDebil, duracionSaltoDebil);
            HUDNivel.Mensaje("¡La abeja te picó! Saltas MENOS");
        }

        protected override void Morir()
        {
            base.Morir();
            StartCoroutine(Caer());
        }

        IEnumerator Caer()
        {
            float v = 0f;
            while (this != null && render.color.a > 0.01f)
            {
                v += 12f * Time.deltaTime;
                transform.position += Vector3.down * v * Time.deltaTime;
                yield return null;
            }
        }
    }
}
