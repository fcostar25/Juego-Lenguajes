using System;
using System.Collections;
using UnityEngine;

namespace JuegoLenguajes.Comun
{
    /// <summary>Correr, saltar (con salto variable), doble salto, dash y plataformas móviles.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(EntradaJugador))]
    public class JugadorMovimiento : MonoBehaviour
    {
        [Header("Habilidades (cada nivel decide cuáles empiezan activas)")]
        public bool puedeDash = true;
        public bool puedeDobleSalto = false;

        [Header("Correr")]
        [SerializeField] float velocidad = 7f;
        [SerializeField] float aceleracion = 90f;

        [Header("Salto")]
        [SerializeField] float alturaSalto = 4.2f;
        [SerializeField] float tiempoHastaCima = 0.41f;
        [SerializeField] float multiplicadorCaida = 1.5f;
        [SerializeField] float caidaMaxima = 19f;
        [Tooltip("Margen para saltar justo después de dejar el borde.")]
        [SerializeField] float tiempoCoyote = 0.1f;
        [Tooltip("Margen para pulsar salto justo antes de tocar el suelo.")]
        [SerializeField] float memoriaSalto = 0.12f;

        [Header("Dash")]
        [SerializeField] float velocidadDash = 18f;
        [SerializeField] float duracionDash = 0.17f;
        [SerializeField] float esperaDash = 0.55f;

        [Header("Referencias")]
        [SerializeField] LayerMask capaSuelo;
        [SerializeField] AudioClip sonidoSalto, sonidoDobleSalto, sonidoDash;
        [SerializeField] GameObject particulasPolvo;

        Rigidbody2D cuerpo;
        Collider2D colisionador;
        EntradaJugador entrada;
        ContactFilter2D filtroSuelo;
        readonly ContactPoint2D[] contactos = new ContactPoint2D[8];

        float gravedad, velocidadSalto;
        float relojCoyote, relojMemoria, relojDash, relojEmpuje, relojSeguro;
        bool dobleSaltoUsado, dashUsado, saltoCortable;

        public bool EnSuelo { get; private set; }
        public bool EnDash { get; private set; }
        /// <summary>1 = mira a la derecha, -1 = a la izquierda.</summary>
        public int Direccion { get; private set; } = 1;
        public Vector2 Velocidad => cuerpo.linearVelocity;
        /// <summary>Último punto firme pisado; ahí se vuelve al caer en pinchos.</summary>
        public Vector2 PosicionSegura { get; private set; }
        /// <summary>Otros scripts lo activan para dejar quieto al personaje (curarse, morir).</summary>
        public bool Inmovil { get; set; }

        /// <summary>Efectos temporales del nivel (1 = normal).</summary>
        public float MultiplicadorVelocidad { get; set; } = 1f;
        public float MultiplicadorSalto { get; set; } = 1f;

        public event Action OnAterrizar;

        void Awake()
        {
            cuerpo = GetComponent<Rigidbody2D>();
            colisionador = GetComponent<Collider2D>();
            entrada = GetComponent<EntradaJugador>();
            filtroSuelo = new ContactFilter2D();
            filtroSuelo.SetLayerMask(capaSuelo);
            filtroSuelo.SetNormalAngle(50f, 130f);
            // Se diseña con "altura" y "tiempo" y de ahí salen gravedad y velocidad inicial.
            gravedad = 2f * alturaSalto / (tiempoHastaCima * tiempoHastaCima);
            velocidadSalto = gravedad * tiempoHastaCima;
            PosicionSegura = transform.position;
        }

        void Update()
        {
            relojMemoria -= Time.deltaTime;
            if (Inmovil) return;

            if (entrada.SaltarPulsado)
            {
                if (entrada.Vertical < 0 && BajarDePlataforma()) return;
                relojMemoria = memoriaSalto;
            }
            if (entrada.DashPulsado && puedeDash && !EnDash && !dashUsado && Time.time >= relojDash)
                StartCoroutine(Dash());
        }

        void FixedUpdate()
        {
            var plataforma = ComprobarSuelo();
            if (EnDash) return;

            Vector2 v = cuerpo.linearVelocity;
            relojEmpuje -= Time.fixedDeltaTime;

            // Horizontal: se suma la velocidad de la plataforma para viajar encima de ella.
            float h = Inmovil ? 0f : entrada.Horizontal;
            if (relojEmpuje <= 0f)
            {
                v.x = Mathf.MoveTowards(v.x, h * velocidad * MultiplicadorVelocidad + plataforma.x, aceleracion * Time.fixedDeltaTime);
                if (h != 0) Direccion = (int)h;
            }

            if (!Inmovil) v.y = ProcesarSalto(v.y);

            // Gravedad propia: más fuerte al caer, y salto corto si se suelta el botón.
            float g = v.y < 0 ? gravedad * multiplicadorCaida : gravedad;
            if (saltoCortable && v.y > 0 && !entrada.SaltarMantenido) { v.y *= 0.45f; saltoCortable = false; }
            if (EnSuelo && v.y <= 0.01f) v.y = Mathf.Min(plataforma.y, 0f) - 1f;
            else v.y = Mathf.Max(v.y - g * Time.fixedDeltaTime, -caidaMaxima);

            cuerpo.linearVelocity = v;
        }

        float ProcesarSalto(float vy)
        {
            if (relojMemoria <= 0f) return vy;
            if (relojCoyote > 0f)
            {
                Sonido.Reproducir(sonidoSalto, 0.5f);
            }
            else if (puedeDobleSalto && !dobleSaltoUsado)
            {
                dobleSaltoUsado = true;
                Sonido.Reproducir(sonidoDobleSalto, 0.6f);
                Polvo();
            }
            else return vy;

            relojMemoria = relojCoyote = 0f;
            saltoCortable = true;
            EnSuelo = false;
            return velocidadSalto * Mathf.Sqrt(MultiplicadorSalto);   // la raíz hace que el factor sea sobre la altura
        }

        Vector2 ComprobarSuelo()
        {
            bool antes = EnSuelo;
            int n = cuerpo.GetContacts(filtroSuelo, contactos);
            EnSuelo = false;
            Vector2 plataforma = Vector2.zero;
            bool firme = false;
            for (int i = 0; i < n; i++)
            {
                var otro = contactos[i].collider == colisionador ? contactos[i].otherCollider : contactos[i].collider;
                var rb = otro.attachedRigidbody;
                Vector2 vel = rb != null && rb.bodyType == RigidbodyType2D.Kinematic ? rb.linearVelocity : Vector2.zero;
                if (cuerpo.linearVelocity.y > vel.y + 0.1f) continue; // está subiendo, no apoyado
                EnSuelo = true;
                plataforma = vel;
                firme = rb == null || rb.bodyType == RigidbodyType2D.Static;
                if (otro.GetComponent<PlatformEffector2D>() != null) firme = false; // tablones: pueden romperse o moverse
            }

            if (EnSuelo)
            {
                relojCoyote = tiempoCoyote;
                dobleSaltoUsado = dashUsado = false;
                if (!antes) { relojSeguro = 0f; OnAterrizar?.Invoke(); }
                relojSeguro += Time.fixedDeltaTime;
                if (firme && !Inmovil && relojSeguro > 0.12f && HaySuelo(-0.8f) && HaySuelo(0.8f)) PosicionSegura = cuerpo.position;
            }
            else relojCoyote -= Time.fixedDeltaTime;
            return plataforma;
        }

        bool HaySuelo(float dx) =>
            Physics2D.Raycast(cuerpo.position + new Vector2(dx, 0.4f), Vector2.down, 0.8f, capaSuelo);

        IEnumerator Dash()
        {
            EnDash = true;
            dashUsado = true;
            relojDash = Time.time + esperaDash;
            if (entrada.Horizontal != 0) Direccion = (int)entrada.Horizontal;
            Sonido.Reproducir(sonidoDash, 0.6f);
            Polvo();
            for (float t = 0; t < duracionDash && EnDash; t += Time.fixedDeltaTime)
            {
                cuerpo.linearVelocity = new Vector2(Direccion * velocidadDash, 0f);
                yield return new WaitForFixedUpdate();
            }
            if (EnDash) cuerpo.linearVelocity = new Vector2(Direccion * velocidad, 0f);
            EnDash = false;
        }

        bool BajarDePlataforma()
        {
            int n = cuerpo.GetContacts(filtroSuelo, contactos);
            for (int i = 0; i < n; i++)
            {
                var otro = contactos[i].collider == colisionador ? contactos[i].otherCollider : contactos[i].collider;
                if (otro.GetComponent<PlatformEffector2D>() == null) continue;
                StartCoroutine(Atravesar(otro));
                return true;
            }
            return false;
        }

        IEnumerator Atravesar(Collider2D plataforma)
        {
            Physics2D.IgnoreCollision(colisionador, plataforma, true);
            yield return new WaitForSeconds(0.35f);
            if (plataforma != null) Physics2D.IgnoreCollision(colisionador, plataforma, false);
        }

        /// <summary>Impulso externo (golpe recibido). Quita el control un instante.</summary>
        public void Empujar(Vector2 velocidadEmpuje, float duracion)
        {
            EnDash = false;
            saltoCortable = false;
            relojEmpuje = duracion;
            cuerpo.linearVelocity = velocidadEmpuje;
        }

        /// <summary>Rebote al golpear hacia abajo: recupera el dash y el doble salto.</summary>
        public void Rebotar()
        {
            EnDash = false;
            saltoCortable = false;
            dobleSaltoUsado = dashUsado = false;
            cuerpo.linearVelocity = new Vector2(cuerpo.linearVelocity.x, velocidadSalto * 0.82f);
        }

        public void Teletransportar(Vector2 destino)
        {
            EnDash = EnSuelo = false;
            cuerpo.position = destino;
            transform.position = destino;
            cuerpo.linearVelocity = Vector2.zero;
        }

        void Polvo()
        {
            if (particulasPolvo != null) Instantiate(particulasPolvo, transform.position, Quaternion.identity);
        }
    }
}
