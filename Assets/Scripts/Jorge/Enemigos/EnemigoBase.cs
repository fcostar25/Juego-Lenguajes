using System.Collections;
using UnityEngine;
using IDanableComun = JuegoLenguajes.Comun.IDanable;

namespace Superficie
{
    /// <summary>
    /// Base de los enemigos pequenos: vida, destello al recibir golpe, muerte
    /// y dano por contacto (medio corazon). Cada enemigo concreto define su IA.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public abstract class EnemigoBase : MonoBehaviour, IDaniable, IDanableComun
    {
        [Header("Vida y dano")]
        public int vidaMaxima = 3;
        [Tooltip("Dano al tocar al jugador, en medios corazones.")]
        public int danioContacto = 1;
        [Tooltip("Puntaje que da al morir.")]
        public int puntos = 50;
        public Vector2 tamanoContacto = new Vector2(0.7f, 0.9f);
        public Vector2 offsetContacto = new Vector2(0f, 0.45f);

        [Header("Sprite")]
        [Tooltip("Marcar si el sprite original mira hacia la derecha.")]
        public bool spriteMiraDerecha = true;
        public string animacionMuerte = "Morir";

        protected Rigidbody2D rb;
        protected AnimadorSprites anim;
        protected SpriteRenderer render;
        protected Collider2D cuerpo;
        protected int vida;
        protected bool muerto;
        protected float finAturdido;
        protected float direccion = -1f;

        public bool EstaVivo => !muerto;
        protected bool Aturdido => Time.time < finAturdido;

        protected JugadorVida Jugador => JugadorVida.Instancia;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            anim = GetComponent<AnimadorSprites>();
            render = GetComponent<SpriteRenderer>();
            cuerpo = GetComponent<Collider2D>();
            vida = vidaMaxima;
        }

        protected virtual void Update()
        {
            if (muerto) return;
            RevisarContacto();
        }

        // ------------------------------------------------------------------ dano
        /// <summary>Entrada comun: asi la espada y las flechas del caballero (dano 2) los golpean. Aqui 1 golpe = 1 punto.</summary>
        bool IDanableComun.RecibirDano(int cantidad, Vector2 origen)
        {
            if (muerto) return false;
            RecibirDanio(Mathf.Max(1, cantidad / 2), origen);
            return true;
        }

        public virtual void RecibirDanio(int cantidad, Vector2 origen)
        {
            if (muerto) return;
            vida -= cantidad;
            StartCoroutine(Destello());
            if (vida <= 0) Morir();
            else AlRecibirGolpe(origen);
        }

        protected virtual void AlRecibirGolpe(Vector2 origen)
        {
            finAturdido = Time.time + 0.18f;
            float lado = Mathf.Sign(transform.position.x - origen.x);
            if (rb.bodyType == RigidbodyType2D.Dynamic)
                rb.linearVelocity = new Vector2(lado * 2.5f, rb.linearVelocity.y);
        }

        protected virtual void Morir()
        {
            muerto = true;
            StopAllCoroutines();
            render.color = Color.white;
            rb.linearVelocity = Vector2.zero;
            if (anim != null) anim.Reproducir(animacionMuerte, true);
            if (GameManager.Instancia != null) GameManager.Instancia.SumarPuntos(puntos);
            AlMorir();
            StartCoroutine(Desvanecer(anim != null ? anim.Duracion(animacionMuerte) : 0.3f));
        }

        /// <summary>Efecto especial al morir (ej. el jabali da flechas rapidas).</summary>
        protected virtual void AlMorir() { }

        /// <summary>Efecto especial cuando el golpe por contacto entra (ej. el caracol ralentiza).</summary>
        protected virtual void AlGolpearJugador(JugadorVida jugador) { }

        protected void RevisarContacto()
        {
            if (Jugador == null || Jugador.Invulnerable) return;
            Vector2 centro = (Vector2)transform.position + offsetContacto;
            if (Physics2D.OverlapBox(centro, tamanoContacto, 0f, Capas.MascaraJugador) == null) return;
            if (Jugador.Golpear(danioContacto, transform.position)) AlGolpearJugador(Jugador);
        }

        /// <summary>Ataque con area (ej. hachazo del orco). Devuelve true si golpeo.</summary>
        protected bool GolpearEnArea(Vector2 centro, Vector2 tamano, int medios)
        {
            if (Jugador == null || Jugador.Invulnerable) return false;
            if (Physics2D.OverlapBox(centro, tamano, 0f, Capas.MascaraJugador) == null) return false;
            bool entro = Jugador.Golpear(medios, transform.position);
            if (entro) AlGolpearJugador(Jugador);
            return entro;
        }

        // ------------------------------------------------------------------ utilidades
        protected void Mirar(float dirX)
        {
            if (Mathf.Abs(dirX) < 0.01f) return;
            direccion = Mathf.Sign(dirX);
            render.flipX = spriteMiraDerecha ? direccion < 0f : direccion > 0f;
        }

        protected bool HaySueloAdelante(float dir, float distancia = 0.45f)
        {
            Vector2 origen = (Vector2)transform.position + new Vector2(dir * distancia, 0.2f);
            return Physics2D.Raycast(origen, Vector2.down, 0.6f, Capas.MascaraSuelo).collider != null;
        }

        protected bool HayParedAdelante(float dir, float distancia = 0.5f, float altura = 0.4f)
        {
            Vector2 origen = (Vector2)transform.position + new Vector2(0f, altura);
            var golpes = Physics2D.RaycastAll(origen, new Vector2(dir, 0f), distancia, Capas.MascaraSuelo);
            foreach (var g in golpes)
                if (!g.collider.usedByEffector) return true;
            return false;
        }

        protected float DistanciaJugador(out Vector2 delta)
        {
            if (Jugador == null || Jugador.Muerto) { delta = Vector2.zero; return float.MaxValue; }
            delta = Jugador.transform.position - transform.position;
            return delta.magnitude;
        }

        IEnumerator Destello()
        {
            render.color = new Color(1f, 0.45f, 0.45f);
            yield return new WaitForSeconds(0.1f);
            if (!muerto) render.color = Color.white;
        }

        IEnumerator Desvanecer(float espera)
        {
            yield return new WaitForSeconds(espera + 0.25f);
            if (cuerpo != null) cuerpo.enabled = false;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = Vector2.zero;
            float t = 0f;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                render.color = new Color(1f, 1f, 1f, 1f - t / 0.5f);
                yield return null;
            }
            Destroy(gameObject);
        }

        protected virtual void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.position + (Vector3)offsetContacto, tamanoContacto);
        }
    }
}
