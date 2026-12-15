using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Superficie
{
    /// <summary>
    /// Reglas generales del nivel: checkpoints, caidas al vacio, muerte y reaparicion,
    /// pausa y paso al siguiente nivel.
    /// </summary>
    public class GestorNivel : MonoBehaviour
    {
        public static GestorNivel Instancia { get; private set; }

        public JugadorVida jugador;
        public Transform puntoInicio;
        [Tooltip("Si el jugador cae por debajo de esta altura, perdio por caida.")]
        public float alturaCaida = 1f;
        [Tooltip("Dano por caer al vacio, en medios corazones (2 = 1 corazon).")]
        public int danioCaida = 2;
        public string escenaMenu = "MenuPrincipal";

        /// <summary>Se dispara cuando el jugador reaparece tras morir (reinicia al jefe).</summary>
        public event Action AlReaparecer;

        public bool Pausado { get; private set; }

        Vector3 puntoReaparicion;
        bool ocupado;

        void Awake()
        {
            Instancia = this;
            Time.timeScale = 1f;
            puntoReaparicion = puntoInicio != null ? puntoInicio.position : Vector3.zero;
        }

        void Start() => CamaraSeguimiento.Instancia?.Saltar();

        void Update()
        {
            if (jugador == null) return;

            if (!ocupado && !jugador.Muerto && jugador.transform.position.y < alturaCaida)
                StartCoroutine(CaidaAlVacio());

            if (Controles.PausaPresionada && !ocupado && !(PanelControles.Instancia != null && PanelControles.Instancia.Visible))
                AlternarPausa();
            if (Pausado && Controles.TeclaReiniciar)
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }

        public void AlternarPausa()
        {
            Pausado = !Pausado;
            Time.timeScale = Pausado ? 0f : 1f;
            HUDNivel.Instancia?.MostrarPausa(Pausado);
        }

        public void ActivarCheckpoint(Vector3 posicion)
        {
            puntoReaparicion = posicion;
            jugador.Curar(jugador.MaxMedios); // descansar en el checkpoint recupera la vida
            HUDNivel.Mensaje("Punto de control — vida recuperada");
        }

        IEnumerator CaidaAlVacio()
        {
            ocupado = true;
            jugador.Golpear(danioCaida, jugador.transform.position, true, false);
            if (jugador.Muerto) yield break; // la muerte la maneja RutinaMuerte
            HUDNivel.Mensaje("¡Cuidado con los precipicios!");
            yield return Fundido(1f, 0.25f);
            jugador.transform.position = puntoReaparicion;
            jugador.GetComponent<JugadorMovimiento>()?.Detener();
            jugador.HacerInvulnerable(1.2f);
            CamaraSeguimiento.Instancia?.Saltar();
            yield return Fundido(0f, 0.25f);
            ocupado = false;
        }

        public void JugadorMurio() => StartCoroutine(RutinaMuerte());

        IEnumerator RutinaMuerte()
        {
            ocupado = true;
            HUDNivel.Mensaje("Has caído...", 2f);
            yield return new WaitForSeconds(1.3f);
            yield return Fundido(1f, 0.5f);
            AlReaparecer?.Invoke();
            jugador.GetComponent<EfectosEstado>()?.Limpiar();
            jugador.Revivir(puntoReaparicion);
            CamaraSeguimiento.Instancia?.Saltar();
            yield return new WaitForSeconds(0.2f);
            yield return Fundido(0f, 0.5f);
            ocupado = false;
        }

        public void CargarEscena(string nombre) => StartCoroutine(RutinaCargar(nombre));

        IEnumerator RutinaCargar(string nombre)
        {
            ocupado = true;
            yield return Fundido(1f, 0.8f);
            if (Application.CanStreamedLevelBeLoaded(nombre)) SceneManager.LoadScene(nombre);
            else
            {
                Debug.LogWarning($"La escena '{nombre}' no esta en Build Settings. Se reinicia el nivel.");
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }

        IEnumerator Fundido(float alfaFinal, float duracion)
        {
            var hud = HUDNivel.Instancia;
            if (hud == null) yield break;
            float inicio = hud.AlfaFundido;
            float t = 0f;
            while (t < duracion)
            {
                t += Time.unscaledDeltaTime;
                hud.AlfaFundido = Mathf.Lerp(inicio, alfaFinal, t / duracion);
                yield return null;
            }
            hud.AlfaFundido = alfaFinal;
        }
    }
}
