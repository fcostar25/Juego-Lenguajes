using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Textos del nivel y barra de vida del jefe.</summary>
    public class InterfazCueva : MonoBehaviour
    {
        static InterfazCueva instancia;

        [SerializeField] Text titulo, mensaje, nombreJefe, puntos;
        [SerializeField] GameObject panelJefe;
        [SerializeField] RectTransform barraJefe;
        [SerializeField] CanvasGroup panelVictoria;

        EnemigoBase jefe;
        Coroutine rutinaMensaje;
        float proporcion = 1f;

        void Awake()
        {
            instancia = this;
            Alfa(titulo, 0f);
            Alfa(mensaje, 0f);
            panelJefe.SetActive(false);
            panelVictoria.alpha = 0f;
        }

        void Start()
        {
            if (GameManager.Instancia == null) return;
            GameManager.Instancia.EstadoCambiado += PintarPuntos;
            PintarPuntos(0, GameManager.Instancia.Puntaje);
        }

        void OnDestroy()
        {
            if (GameManager.Instancia != null) GameManager.Instancia.EstadoCambiado -= PintarPuntos;
        }

        void PintarPuntos(int vidas, int total) => puntos.text = $"PUNTOS  {total}";

        void Update()
        {
            if (jefe == null) return;
            proporcion = Mathf.MoveTowards(proporcion, (float)jefe.Vida / jefe.VidaMaxima, Time.deltaTime * 0.8f);
            barraJefe.anchorMax = new Vector2(proporcion, 1f);
        }

        public static void Titulo(string texto)
        {
            instancia.titulo.text = texto;
            instancia.StartCoroutine(instancia.Mostrar(instancia.titulo, 0.8f, 2.2f));
        }

        public static void Mensaje(string texto, float duracion)
        {
            if (instancia.rutinaMensaje != null) instancia.StopCoroutine(instancia.rutinaMensaje);
            instancia.mensaje.text = texto;
            instancia.rutinaMensaje = instancia.StartCoroutine(instancia.Mostrar(instancia.mensaje, 0.2f, duracion));
        }

        public static void MostrarJefe(string nombre, EnemigoBase enemigo)
        {
            instancia.jefe = enemigo;
            instancia.nombreJefe.text = nombre;
            instancia.proporcion = 0f;       // la barra se llena al presentarlo
            instancia.panelJefe.SetActive(true);
        }

        public static void OcultarJefe()
        {
            instancia.jefe = null;
            instancia.panelJefe.SetActive(false);
        }

        public static void Victoria() => instancia.StartCoroutine(instancia.MostrarVictoria());

        IEnumerator MostrarVictoria()
        {
            while (panelVictoria.alpha < 1f) { panelVictoria.alpha += Time.deltaTime; yield return null; }
        }

        IEnumerator Mostrar(Text texto, float entrada, float duracion)
        {
            for (float t = 0; t < entrada; t += Time.deltaTime) { Alfa(texto, t / entrada); yield return null; }
            Alfa(texto, 1f);
            yield return new WaitForSeconds(duracion);
            for (float t = 0; t < 0.6f; t += Time.deltaTime) { Alfa(texto, 1f - t / 0.6f); yield return null; }
            Alfa(texto, 0f);
        }

        static void Alfa(Text texto, float a)
        {
            var c = texto.color;
            c.a = a;
            texto.color = c;
        }
    }
}
