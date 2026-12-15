using UnityEngine;

namespace Superficie
{
    /// <summary>
    /// Movimiento horizontal y salto del jugador (estilo plataformas):
    /// coyote time, buffer de salto y salto variable (soltar el boton corta el salto).
    /// Tambien decide que animacion mostrar.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class JugadorMovimiento : MonoBehaviour
    {
        [Header("Movimiento")]
        public float velocidad = 6.5f;
        public float aceleracion = 70f;
        public float desaceleracion = 90f;

        [Header("Salto")]
        public float fuerzaSalto = 15.5f;
        public float coyoteTime = 0.1f;
        public float bufferSalto = 0.12f;
        [Range(0f, 1f)] public float corteSalto = 0.45f;
        public float velocidadMaxCaida = 20f;

        [Header("Deteccion de suelo")]
        public Vector2 tamanoPies = new Vector2(0.5f, 0.12f);

        public bool MirandoDerecha { get; private set; } = true;
        public bool EnSuelo { get; private set; }
        public bool Bloqueado { get; set; }
        public Rigidbody2D Cuerpo => rb;

        Rigidbody2D rb;
        AnimadorSprites anim;
        SpriteRenderer render;
        JugadorVida vida;
        JugadorArco arco;
        EfectosEstado efectos;

        float ultimoSuelo = -10f, ultimoSaltoPresionado = -10f, finEmpuje;
        bool saltando;
        float entrada;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            anim = GetComponent<AnimadorSprites>();
            render = GetComponent<SpriteRenderer>();
            vida = GetComponent<JugadorVida>();
            arco = GetComponent<JugadorArco>();
            efectos = GetComponent<EfectosEstado>();
        }

        bool PuedeControlar => !Bloqueado && (vida == null || !vida.Muerto) && Time.time >= finEmpuje;

        void Update()
        {
            entrada = PuedeControlar ? Controles.Horizontal : 0f;

            if (PuedeControlar && Controles.SaltoPresionado) ultimoSaltoPresionado = Time.time;

            // Salto variable: si suelta el boton mientras sube, se corta el salto.
            if (saltando && rb.linearVelocity.y > 0f && !Controles.SaltoMantenido)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * corteSalto);
                saltando = false;
            }

            if (entrada != 0f) MirandoDerecha = entrada > 0f;
            render.flipX = !MirandoDerecha;

            ActualizarAnimacion();
        }

        void FixedUpdate()
        {
            RevisarSuelo();

            float multVel = efectos != null ? efectos.MultVelocidad : 1f;
            Vector2 v = rb.linearVelocity;

            if (Time.time >= finEmpuje)
            {
                float objetivo = entrada * velocidad * multVel;
                float acel = Mathf.Abs(objetivo) > 0.01f ? aceleracion : desaceleracion;
                v.x = Mathf.MoveTowards(v.x, objetivo, acel * Time.fixedDeltaTime);
            }

            // Salto (con coyote time y buffer)
            bool puedeSaltar = Time.time - ultimoSuelo <= coyoteTime;
            if (PuedeControlar && puedeSaltar && Time.time - ultimoSaltoPresionado <= bufferSalto)
            {
                float multSalto = efectos != null ? efectos.MultSalto : 1f;
                v.y = fuerzaSalto * Mathf.Sqrt(multSalto); // altura proporcional a multSalto
                ultimoSuelo = -10f;
                ultimoSaltoPresionado = -10f;
                saltando = true;
                EnSuelo = false;
            }

            if (v.y < -velocidadMaxCaida) v.y = -velocidadMaxCaida;
            rb.linearVelocity = v;
        }

        void RevisarSuelo()
        {
            EnSuelo = false;
            if (rb.linearVelocity.y <= 0.05f)
            {
                Vector2 centro = (Vector2)transform.position + new Vector2(0f, -0.02f);
                EnSuelo = Physics2D.OverlapBox(centro, tamanoPies, 0f, Capas.MascaraSuelo) != null;
            }
            if (EnSuelo)
            {
                ultimoSuelo = Time.time;
                saltando = false;
            }
        }

        /// <summary>Empuje por recibir un golpe: quita el control un momento.</summary>
        public void Empujar(Vector2 impulso, float duracion)
        {
            rb.linearVelocity = impulso;
            finEmpuje = Time.time + duracion;
            saltando = false;
        }

        public void Detener()
        {
            rb.linearVelocity = Vector2.zero;
            entrada = 0f;
            saltando = false;
        }

        void ActualizarAnimacion()
        {
            if (anim == null) return;
            if (vida != null && vida.Muerto) { anim.Reproducir("Morir"); return; }
            if (vida != null && vida.Herido) { anim.Reproducir("Herido"); return; }
            if (arco != null && arco.Disparando) return; // el arco controla su animacion
            if (!EnSuelo) { anim.Reproducir("Aire"); return; }
            anim.Reproducir(Mathf.Abs(rb.linearVelocity.x) > 0.3f ? "Caminar" : "Idle");
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(transform.position + new Vector3(0f, -0.02f), tamanoPies);
        }
    }
}
