using System;
using System.Collections;
using UnityEngine;

namespace JuegoLenguajes.Comun
{
    /// <summary>
    /// Vida del jugador. No conoce al HUD ni al GameManager: avisa con eventos y cada quien se suscribe.
    /// Al morir reaparece en el último punto guardado (altar) sin recargar la escena.
    /// </summary>
    [RequireComponent(typeof(JugadorMovimiento))]
    public class JugadorVida : MonoBehaviour, IDanable
    {
        /// <summary>El jugador de la escena actual (null si no hay).</summary>
        public static JugadorVida Actual { get; private set; }

        [SerializeField] int vidaMaxima = 5;
        [SerializeField] float tiempoInvulnerable = 1.2f;
        [SerializeField] SpriteRenderer visual;
        [SerializeField] AudioClip sonidoDano, sonidoMuerte;

        JugadorMovimiento movimiento;
        float finInvulnerable;

        public int Vida { get; private set; }
        public int VidaMaxima => vidaMaxima;
        public bool Muerto { get; private set; }
        public Vector2 PuntoReaparicion { get; set; }
        public float FinAnimacionDano { get; private set; }
        public bool Invulnerable => Time.time < finInvulnerable;

        /// <summary>(vida actual, vida máxima)</summary>
        public event Action<int, int> OnVidaCambiada;
        public event Action OnMuerte;
        public event Action OnReaparecer;
        /// <summary>Cayó en pinchos: se le devuelve a suelo firme.</summary>
        public event Action OnPeligro;

        void Awake()
        {
            Actual = this;
            movimiento = GetComponent<JugadorMovimiento>();
            Vida = vidaMaxima;
            PuntoReaparicion = transform.position;
        }

        void Start() => OnVidaCambiada?.Invoke(Vida, vidaMaxima);

        void Update()
        {
            // Parpadeo mientras es invulnerable.
            bool tenue = !Muerto && Invulnerable && Mathf.Repeat(Time.time, 0.16f) < 0.08f;
            visual.color = new Color(1f, 1f, 1f, tenue ? 0.35f : 1f);
        }

        public bool RecibirDano(int cantidad, Vector2 origen)
        {
            if (Muerto || Invulnerable) return false;
            if (!AplicarDano(cantidad)) return true;
            float lado = transform.position.x >= origen.x ? 1f : -1f;
            movimiento.Empujar(new Vector2(lado * 9f, 9f), 0.2f);
            return true;
        }

        /// <summary>Pinchos y similares: resta vida y devuelve al último suelo seguro.</summary>
        public void DanoDePeligro(int cantidad)
        {
            if (Muerto || movimiento.Inmovil && Invulnerable) return;
            if (AplicarDano(cantidad)) StartCoroutine(VolverASueloSeguro());
        }

        // Devuelve false si el golpe lo mató.
        bool AplicarDano(int cantidad)
        {
            Vida = Mathf.Max(0, Vida - cantidad);
            finInvulnerable = Time.time + tiempoInvulnerable;
            FinAnimacionDano = Time.time + 0.3f;
            OnVidaCambiada?.Invoke(Vida, vidaMaxima);
            CamaraSeguimiento.Sacudir(0.35f, 0.25f);
            CamaraSeguimiento.PausaDeGolpe(0.1f);
            Sonido.Reproducir(sonidoDano, 0.9f);
            if (Vida > 0) return true;
            StartCoroutine(Morir());
            return false;
        }

        IEnumerator VolverASueloSeguro()
        {
            movimiento.Inmovil = true;
            OnPeligro?.Invoke();
            yield return new WaitForSeconds(0.35f);
            movimiento.Teletransportar(movimiento.PosicionSegura);
            yield return new WaitForSeconds(0.15f);
            movimiento.Inmovil = false;
        }

        IEnumerator Morir()
        {
            Muerto = true;
            movimiento.Inmovil = true;
            movimiento.Empujar(Vector2.zero, 0f);
            Sonido.Reproducir(sonidoMuerte, 1f);
            OnMuerte?.Invoke();
            yield return new WaitForSeconds(1.8f);
            movimiento.Teletransportar(PuntoReaparicion);
            Muerto = false;
            movimiento.Inmovil = false;
            finInvulnerable = Time.time + 1f;
            CurarTodo();
            OnReaparecer?.Invoke();
        }

        public void Curar(int cantidad)
        {
            Vida = Mathf.Min(vidaMaxima, Vida + cantidad);
            OnVidaCambiada?.Invoke(Vida, vidaMaxima);
        }

        public void CurarTodo() => Curar(vidaMaxima);

        public void AumentarVidaMaxima(int cantidad)
        {
            vidaMaxima += cantidad;
            CurarTodo();
        }
    }
}
