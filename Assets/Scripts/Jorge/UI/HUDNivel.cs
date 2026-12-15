using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Superficie
{
    /// <summary>
    /// HUD propio del nivel: efectos activos, barra de vida del jefe, mensajes y pausa.
    /// Corazones, alma y puntaje los dibuja el HUDJugador comun.
    /// </summary>
    public class HUDNivel : MonoBehaviour
    {
        public static HUDNivel Instancia { get; private set; }

        [Header("Efectos (Lento, SaltoDebil, ArcoRapido)")]
        public GameObject[] slotsEfecto = new GameObject[3];
        public Text[] textosEfecto = new Text[3];

        [Header("Jefe")]
        public GameObject barraJefe;
        [Tooltip("Recordatorio de teclas: se oculta mientras se ve la barra del jefe.")]
        public GameObject pistaTeclas;
        public Image rellenoJefe;
        public Image rellenoJefeRetraso;
        public Text nombreJefe;

        [Header("Otros")]
        public Text mensaje;
        public Image fundido;
        public GameObject panelPausa;

        JugadorVida jugador;
        EfectosEstado efectos;
        float finMensaje, objetivoJefe = 1f;

        public float AlfaFundido
        {
            get => fundido != null ? fundido.color.a : 0f;
            set { if (fundido != null) fundido.color = new Color(0f, 0f, 0f, value); }
        }

        void Awake()
        {
            Instancia = this;
            if (barraJefe != null) barraJefe.SetActive(false);
            if (panelPausa != null) panelPausa.SetActive(false);
            if (mensaje != null) mensaje.text = "";
        }

        void Start()
        {
            jugador = JugadorVida.Instancia;
            if (jugador != null)
            {
                efectos = jugador.GetComponent<EfectosEstado>();
            }
            AlfaFundido = 0f;   // el fundido de entrada lo hace TransicionNiveles
            JuegoLenguajes.Cueva.InterfazCueva.OnMensaje += Mensaje;
        }

        void OnDestroy()
        {
            JuegoLenguajes.Cueva.InterfazCueva.OnMensaje -= Mensaje;
        }

        void Update()
        {
            RefrescarEfectos();

            if (mensaje != null)
            {
                float a = Mathf.Clamp01((finMensaje - Time.unscaledTime) / 0.4f);
                mensaje.color = new Color(mensaje.color.r, mensaje.color.g, mensaje.color.b, a);
            }

            if (rellenoJefeRetraso != null)
                rellenoJefeRetraso.fillAmount = Mathf.MoveTowards(rellenoJefeRetraso.fillAmount, objetivoJefe, 0.4f * Time.deltaTime);
        }

        void RefrescarEfectos()
        {
            if (efectos == null) return;
            var activos = efectos.Activos.ToDictionary(p => p.Key, p => p.Value);
            for (int i = 0; i < slotsEfecto.Length; i++)
            {
                if (slotsEfecto[i] == null) continue;
                var tipo = (TipoEfecto)i;
                bool activo = activos.TryGetValue(tipo, out float restante);
                slotsEfecto[i].SetActive(activo);
                if (activo && textosEfecto[i] != null) textosEfecto[i].text = Mathf.CeilToInt(restante) + "s";
            }
        }

        // ------------------------------------------------------------------ jefe
        public void MostrarBarraJefe(string nombre)
        {
            if (barraJefe == null) return;
            barraJefe.SetActive(true);
            if (pistaTeclas != null) pistaTeclas.SetActive(false);
            if (nombreJefe != null) nombreJefe.text = nombre;
            objetivoJefe = 1f;
            if (rellenoJefe != null) rellenoJefe.fillAmount = 1f;
            if (rellenoJefeRetraso != null) rellenoJefeRetraso.fillAmount = 1f;
        }

        public void ActualizarBarraJefe(int vida, int vidaMaxima)
        {
            objetivoJefe = vidaMaxima > 0 ? (float)vida / vidaMaxima : 0f;
            if (rellenoJefe != null) rellenoJefe.fillAmount = objetivoJefe;
        }

        public void OcultarBarraJefe()
        {
            if (barraJefe != null) barraJefe.SetActive(false);
            if (pistaTeclas != null) pistaTeclas.SetActive(true);
        }

        // ------------------------------------------------------------------ mensajes y pausa
        public static void Mensaje(string texto) => Mensaje(texto, 2.2f);

        public static void Mensaje(string texto, float duracion)
        {
            var h = Instancia;
            if (h == null || h.mensaje == null) return;
            h.mensaje.text = texto;
            h.finMensaje = Time.unscaledTime + duracion;
        }

        public void MostrarPausa(bool visible)
        {
            if (panelPausa != null) panelPausa.SetActive(visible);
        }
    }
}
