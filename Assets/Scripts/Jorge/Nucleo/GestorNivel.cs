using System;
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
        [Tooltip("Corazones que quita caer al agua.")]
        public int danioCaida = 1;
        public string escenaMenu = "MenuPrincipal";

        /// <summary>Se dispara cuando el jugador reaparece tras morir (reinicia al jefe).</summary>
        public event Action AlReaparecer;

        public bool Pausado { get; private set; }

        bool saliendo;

        void Awake()
        {
            Instancia = this;
            Time.timeScale = 1f;
        }

        void Start()
        {
            CamaraSeguimiento.Instancia?.Saltar();
            if (jugador == null) return;
            if (puntoInicio != null) jugador.Comun.PuntoReaparicion = puntoInicio.position;
            jugador.Comun.OnMuerte += AvisarMuerte;
            jugador.Comun.OnReaparecer += Reaparecer;
        }

        void OnDestroy()
        {
            if (jugador == null) return;
            jugador.Comun.OnMuerte -= AvisarMuerte;
            jugador.Comun.OnReaparecer -= Reaparecer;
        }

        void AvisarMuerte() => HUDNivel.Mensaje("Has caído...", 2f);

        // La muerte, el fundido y la curacion los hace el caballero comun; aqui solo se reinicia el nivel.
        void Reaparecer()
        {
            AlReaparecer?.Invoke();
            jugador.GetComponent<EfectosEstado>()?.Limpiar();
            CamaraSeguimiento.Instancia?.Saltar();
        }

        void Update()
        {
            if (jugador == null) return;

            // Cae al agua: pierde vida y vuelve al ultimo suelo firme (igual que los pinchos de la cueva)
            if (!saliendo && !jugador.Muerto && jugador.transform.position.y < alturaCaida)
                jugador.Comun.DanoDePeligro(danioCaida);

            if (Controles.PausaPresionada && !saliendo && !(PanelControles.Instancia != null && PanelControles.Instancia.Visible))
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
            jugador.Comun.PuntoReaparicion = posicion;
            jugador.Curar(jugador.MaxMedios); // descansar en el checkpoint recupera la vida
            HUDNivel.Mensaje("Punto de control — vida recuperada");
        }

        public void CargarEscena(string nombre)
        {
            if (saliendo) return;
            saliendo = true;
            JuegoLenguajes.Comun.TransicionNiveles.Ir(nombre);
        }
    }
}
