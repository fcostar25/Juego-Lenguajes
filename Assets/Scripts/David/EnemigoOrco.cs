using System.Collections;
using JuegoLenguajes.Comun;
using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Patrulla, persigue y golpea con hacha. La versión élite además embiste.</summary>
    public class EnemigoOrco : EnemigoBase
    {
        [Header("Orco")]
        [SerializeField] float velocidadPatrulla = 1.8f;
        [SerializeField] float radioPatrulla = 5f;
        [SerializeField] float velocidadPersecucion = 4.2f;
        [SerializeField] float vision = 7f;
        [SerializeField] float alcance = 1.9f;
        [SerializeField] float aviso = 0.42f;
        [SerializeField] int danoHacha = 1;
        [SerializeField] bool elite;
        [SerializeField] float velocidadEmbestida = 13f;
        [SerializeField] AudioClip sonidoAtaque;

        int sentido = 1;
        bool ocupado;
        float siguienteAtaque, siguienteEmbestida, origenX;

        float Escala => transform.localScale.y;

        protected override void Awake()
        {
            base.Awake();
            origenX = transform.position.x;
        }

        protected override void Comportamiento()
        {
            if (ocupado) return;
            Vector2 hacia = JugadorVivo ? (Vector2)(Jugador.transform.position - transform.position) : Vector2.positiveInfinity;
            bool loVe = Mathf.Abs(hacia.x) < vision && Mathf.Abs(hacia.y) < 2.5f * Escala && !HayPared(hacia);

            if (!loVe) { Patrullar(); return; }

            MirarA(hacia.x);
            sentido = Direccion;
            if (Mathf.Abs(hacia.x) < alcance * Escala)
            {
                Mover(0f);
                if (Time.time >= siguienteAtaque) StartCoroutine(Hachazo());
            }
            else if (elite && Time.time >= siguienteEmbestida) StartCoroutine(Embestida());
            else Mover(HayCamino(Direccion) ? Direccion * velocidadPersecucion : 0f);
        }

        void Patrullar()
        {
            float desvio = transform.position.x - origenX;
            if (Mathf.Abs(desvio) > radioPatrulla) sentido = desvio > 0 ? -1 : 1;
            else if (!HayCamino(sentido)) sentido = -sentido;
            MirarA(sentido);
            Mover(sentido * velocidadPatrulla);
        }

        void Mover(float vx)
        {
            cuerpo.linearVelocity = new Vector2(vx, cuerpo.linearVelocity.y);
            Animar(Mathf.Abs(vx) > 0.1f ? "Caminar" : "Quieto");
        }

        bool HayPared(Vector2 hacia) =>
            Physics2D.Raycast((Vector2)transform.position + Vector2.up * 0.5f, hacia.normalized, hacia.magnitude, capaSuelo);

        // Hay suelo delante y ninguna pared: así no se tira por los huecos.
        bool HayCamino(int dir)
        {
            Vector2 pie = transform.position;
            bool suelo = Physics2D.Raycast(pie + new Vector2(dir * 0.7f * Escala, 0.4f), Vector2.down, 1f, capaSuelo);
            bool pared = Physics2D.Raycast(pie + Vector2.up * 0.5f, Vector2.right * dir, 0.8f * Escala, capaSuelo);
            return suelo && !pared;
        }

        IEnumerator Hachazo()
        {
            ocupado = true;
            bool segundo = Random.value < 0.5f;
            Animar(segundo ? "Ataque2" : "Ataque1", true);
            yield return new WaitForSeconds(aviso);
            Sonido.Reproducir(sonidoAtaque, 0.5f, 0.15f);
            for (float t = 0; t < 0.12f; t += Time.fixedDeltaTime)
            {
                DanarEn((Vector2)transform.position + new Vector2(Direccion * 0.95f, 0.6f) * Escala, new Vector2(1.7f, 1.5f) * Escala, danoHacha);
                yield return new WaitForFixedUpdate();
            }
            yield return new WaitForSeconds(0.45f);
            siguienteAtaque = Time.time + 0.45f;
            ocupado = false;
        }

        IEnumerator Embestida()
        {
            ocupado = true;
            cuerpo.linearVelocity = Vector2.zero;
            Animar("Dano", true);                    // se sacude antes de salir: ese es el aviso
            Sonido.Reproducir(sonidoAtaque, 0.9f, 0.05f);
            yield return new WaitForSeconds(0.6f);
            Animar("Caminar", true);
            for (float t = 0; t < 1.1f && HayCamino(Direccion); t += Time.fixedDeltaTime)
            {
                cuerpo.linearVelocity = new Vector2(Direccion * velocidadEmbestida, cuerpo.linearVelocity.y);
                yield return new WaitForFixedUpdate();
            }
            cuerpo.linearVelocity = Vector2.zero;
            CamaraSeguimiento.Sacudir(0.2f, 0.2f);
            Animar("Quieto");
            yield return new WaitForSeconds(0.9f);   // ventana para contraatacar
            siguienteEmbestida = Time.time + 3f;
            ocupado = false;
        }

        public override void Reiniciar()
        {
            base.Reiniciar();
            ocupado = false;
            siguienteAtaque = siguienteEmbestida = 0f;
        }
    }
}
