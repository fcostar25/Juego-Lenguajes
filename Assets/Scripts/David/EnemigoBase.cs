using System;
using System.Collections;
using System.Collections.Generic;
using JuegoLenguajes.Comun;
using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>
    /// Lo común a todos los enemigos: vida, daño por contacto, empuje, muerte y reaparición.
    /// Cada enemigo hereda de aquí y solo programa su comportamiento.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public abstract class EnemigoBase : MonoBehaviour, IDanable
    {
        /// <summary>Enemigos vivos o muertos de la escena, para reiniciarlos cuando el jugador muere.</summary>
        public static readonly List<EnemigoBase> Todos = new List<EnemigoBase>();

        [Header("Enemigo")]
        [SerializeField] protected int vidaMaxima = 6;
        [SerializeField] protected int danoContacto = 1;
        [SerializeField] int puntos = 50;
        [SerializeField] protected float empujeRecibido = 5f;
        [SerializeField] protected Animator animador;
        [SerializeField] protected SpriteRenderer visual;
        [SerializeField] protected Collider2D cuerpoDanino;
        [SerializeField] protected LayerMask capaSuelo, capaJugador;
        [SerializeField] protected AudioClip sonidoMuerte;
        [SerializeField] protected GameObject particulasMuerte;

        protected Rigidbody2D cuerpo;
        protected Color colorBase;
        Vector3 posicionInicial;
        float finAturdido;
        string estado;
        bool puntosDados;

        public int Vida { get; protected set; }
        public int VidaMaxima => vidaMaxima;
        public bool Muerto { get; private set; }
        /// <summary>Dormido no actúa ni hace daño: lo despierta la arena.</summary>
        public bool Dormido { get; set; }
        /// <summary>Los invocados en mitad de una pelea se destruyen en vez de reaparecer.</summary>
        public bool Temporal { get; set; }

        protected bool Aturdido => Time.time < finAturdido;
        protected int Direccion { get; private set; } = 1;
        protected static JugadorVida Jugador => JugadorVida.Actual;
        protected bool JugadorVivo => Jugador != null && !Jugador.Muerto;

        public event Action<EnemigoBase> OnMorir;
        public event Action<int, int> OnVidaCambiada;

        protected virtual void Awake()
        {
            cuerpo = GetComponent<Rigidbody2D>();
            Vida = vidaMaxima;
            colorBase = visual.color;
            posicionInicial = transform.position;
            Todos.Add(this);
        }

        protected virtual void OnDestroy() => Todos.Remove(this);

        protected virtual void FixedUpdate()
        {
            if (Muerto || Dormido) return;
            if (danoContacto > 0 && PuedeDanarPorContacto) DanarEn(cuerpoDanino.bounds.center, cuerpoDanino.bounds.size * 0.85f, danoContacto);
            if (!Aturdido) Comportamiento();
        }

        protected virtual bool PuedeDanarPorContacto => true;

        /// <summary>Lo que hace el enemigo en cada paso de física mientras no está aturdido.</summary>
        protected abstract void Comportamiento();

        public virtual bool RecibirDano(int cantidad, Vector2 origen)
        {
            if (Muerto || Dormido) return false;
            Vida = Mathf.Max(0, Vida - cantidad);
            OnVidaCambiada?.Invoke(Vida, vidaMaxima);
            StartCoroutine(Destello());
            if (Vida == 0) { Morir(); return true; }
            if (empujeRecibido > 0f)
            {
                float lado = transform.position.x >= origen.x ? 1f : -1f;
                cuerpo.linearVelocity = new Vector2(lado * empujeRecibido, cuerpo.linearVelocity.y);
                finAturdido = Time.time + 0.18f;
            }
            return true;
        }

        IEnumerator Destello()
        {
            visual.color = new Color(1f, 0.35f, 0.3f, 1f);
            yield return new WaitForSeconds(0.09f);
            visual.color = colorBase;
        }

        protected virtual void Morir()
        {
            StopAllCoroutines();
            visual.color = colorBase;
            Muerto = true;
            cuerpo.linearVelocity = Vector2.zero;
            cuerpo.simulated = false;
            Animar("Muerte");
            Sonido.Reproducir(sonidoMuerte, 0.8f, 0.1f);
            if (particulasMuerte != null) Instantiate(particulasMuerte, cuerpoDanino.bounds.center, Quaternion.identity);
            // Solo la primera vez: al morir el jugador reviven y no deben dar puntos infinitos.
            if (!puntosDados && GameManager.Instancia != null) GameManager.Instancia.SumarPuntos(puntos);
            puntosDados = true;
            OnMorir?.Invoke(this);
            StartCoroutine(Desaparecer());
        }

        protected virtual IEnumerator Desaparecer()
        {
            yield return new WaitForSeconds(0.7f);
            visual.enabled = false;
            if (Temporal) Destroy(gameObject);
        }

        public virtual void Reiniciar()
        {
            if (Temporal) { Destroy(gameObject); return; }
            StopAllCoroutines();
            Muerto = false;
            Vida = vidaMaxima;
            visual.enabled = true;
            visual.color = colorBase;
            cuerpo.simulated = true;
            transform.position = posicionInicial;
            cuerpo.position = posicionInicial;
            cuerpo.linearVelocity = Vector2.zero;
            estado = null;
            Animar("Quieto");
            OnVidaCambiada?.Invoke(Vida, vidaMaxima);
        }

        protected void DanarEn(Vector2 centro, Vector2 tamano, int cantidad)
        {
            var golpe = Physics2D.OverlapBox(centro, tamano, 0f, capaJugador);
            if (golpe != null && golpe.TryGetComponent(out JugadorVida jugador)) jugador.RecibirDano(cantidad, transform.position);
        }

        protected void MirarA(float direccion)
        {
            if (direccion == 0f) return;
            Direccion = direccion > 0 ? 1 : -1;
            visual.flipX = Direccion < 0;
        }

        protected void MirarAlJugador() => MirarA(Jugador.transform.position.x - transform.position.x);

        protected void Animar(string nuevoEstado, bool reiniciar = false)
        {
            if (estado == nuevoEstado && !reiniciar) return;
            estado = nuevoEstado;
            animador.Play(nuevoEstado, 0, 0f);
        }
    }
}
