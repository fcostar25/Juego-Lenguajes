using System;
using System.Collections;
using UnityEngine;

namespace JuegoLenguajes.Comun
{
    /// <summary>
    /// Vida del jugador, contada en MEDIOS corazones (5 corazones = 10).
    /// No conoce al HUD ni al GameManager: avisa con eventos y cada quien se suscribe.
    /// Al morir reaparece en el último punto guardado (altar) sin recargar la escena.
    /// </summary>
    [RequireComponent(typeof(JugadorMovimiento))]
    public class JugadorVida : MonoBehaviour, IDanable
    {
        /// <summary>El jugador de la escena actual (null si no hay).</summary>
        public static JugadorVida Actual { get; private set; }

        [SerializeField] int corazones = 5;
        [SerializeField] float tiempoInvulnerable = 1.2f;
        [SerializeField] SpriteRenderer visual;
        [SerializeField] AudioClip sonidoDano, sonidoMuerte;

        JugadorMovimiento movimiento;
        float finInvulnerable;

        /// <summary>En medios corazones.</summary>
        public int Vida { get; private set; }
        public int VidaMaxima { get; private set; }
        public bool Muerto { get; private set; }
        public Vector2 PuntoReaparicion { get; set; }
        public float FinAnimacionDano { get; private set; }
        public bool Invulnerable => Time.time < finInvulnerable;

        /// <summary>(vida actual, vida máxima), en medios corazones.</summary>
        public event Action<int, int> OnVidaCambiada;
        public event Action OnMuerte;
        public event Action OnReaparecer;
        /// <summary>Cayó en pinchos: se le devuelve a suelo firme.</summary>
        public event Action OnPeligro;

        void Awake()
        {
            Actual = this;
            movimiento = GetComponent<JugadorMovimiento>();
            Vida = VidaMaxima = (corazones + ProgresoJugador.CorazonesExtra) * 2;
            PuntoReaparicion = transform.position;
        }

        void Start() => OnVidaCambiada?.Invoke(Vida, VidaMaxima);

        void Update()
        {
            // Parpadeo mientras es invulnerable.
            bool tenue = !Muerto && Invulnerable && Mathf.Repeat(Time.time, 0.16f) < 0.08f;
            visual.color = new Color(1f, 1f, 1f, tenue ? 0.35f : 1f);
        }

        /// <param name="cantidad">Corazones enteros.</param>
        public bool RecibirDano(int cantidad, Vector2 origen) => RecibirMedios(cantidad * 2, origen);

        /// <summary>Daño fino: 1 = medio corazón.</summary>
        public bool RecibirMedios(int medios, Vector2 origen)
        {
            if (Muerto || Invulnerable) return false;
            if (!AplicarDano(medios)) return true;
            float lado = transform.position.x >= origen.x ? 1f : -1f;
            movimiento.Empujar(new Vector2(lado * 9f, 9f), 0.2f);
            return true;
        }

        public void HacerInvulnerable(float segundos) => finInvulnerable = Mathf.Max(finInvulnerable, Time.time + segundos);

        /// <summary>Pinchos y similares: resta corazones y devuelve al último suelo seguro.</summary>
        public void DanoDePeligro(int cantidad)
        {
            if (Muerto || movimiento.Inmovil && Invulnerable) return;
            if (AplicarDano(cantidad * 2)) StartCoroutine(VolverASueloSeguro());
        }

        // Devuelve false si el golpe lo mató.
        bool AplicarDano(int medios)
        {
            Vida = Mathf.Max(0, Vida - medios);
            finInvulnerable = Time.time + tiempoInvulnerable;
            FinAnimacionDano = Time.time + 0.3f;
            OnVidaCambiada?.Invoke(Vida, VidaMaxima);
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

        public void Curar(int corazonesCurados) => CurarMedios(corazonesCurados * 2);

        public void CurarMedios(int medios)
        {
            Vida = Mathf.Min(VidaMaxima, Vida + medios);
            OnVidaCambiada?.Invoke(Vida, VidaMaxima);
        }

        public void CurarTodo() => CurarMedios(VidaMaxima);

        public void AumentarVidaMaxima(int cantidad)
        {
            ProgresoJugador.CorazonesExtra += cantidad;
            VidaMaxima += cantidad * 2;
            CurarTodo();
        }
    }
}
