using UnityEngine;
using UnityEngine.UI;

namespace Superficie
{
    /// <summary>
    /// Panel que aparece al iniciar el nivel con las teclas de cada accion y lo que hace
    /// cada enemigo. El juego queda en pausa hasta que el jugador presiona una tecla.
    /// </summary>
    public class PanelControles : MonoBehaviour
    {
        public static PanelControles Instancia { get; private set; }

        public GameObject panel;
        public Text textoContinuar;
        [Tooltip("Tiempo minimo visible (evita cerrarlo sin querer).")]
        public float tiempoMinimo = 0.6f;

        public bool Visible => panel != null && panel.activeSelf;

        float abierto;

        void Awake() => Instancia = this;

        void Start() => Mostrar();

        public void Mostrar()
        {
            if (panel == null) return;
            panel.SetActive(true);
            abierto = Time.unscaledTime;
            Time.timeScale = 0f;
        }

        void Update()
        {
            if (!Visible) return;
            if (textoContinuar != null)
            {
                var c = textoContinuar.color;
                textoContinuar.color = new Color(c.r, c.g, c.b, 0.45f + 0.55f * Mathf.PingPong(Time.unscaledTime * 1.5f, 1f));
            }
            if (Time.unscaledTime - abierto >= tiempoMinimo && Controles.CualquierTecla) Cerrar();
        }

        public void Cerrar()
        {
            panel.SetActive(false);
            Time.timeScale = 1f;
            HUDNivel.Mensaje("¡Llega al final del bosque y derrota al guardián!", 3f);
        }
    }
}
