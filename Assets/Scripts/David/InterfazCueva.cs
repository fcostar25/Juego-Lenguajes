using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Textos de cualquier nivel y barra de vida del jefe.</summary>
    public class InterfazCueva : MonoBehaviour
    {
        static InterfazCueva instancia;

        [SerializeField] Text titulo, mensaje, nombreJefe;
        [SerializeField] GameObject panelJefe;
        [SerializeField] RectTransform barraJefe;
        [SerializeField] CanvasGroup panelVictoria;

        Func<float> vidaJefe;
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

        void Update()
        {
            if (vidaJefe == null) return;
            proporcion = Mathf.MoveTowards(proporcion, vidaJefe(), Time.deltaTime * 0.8f);
            barraJefe.anchorMax = new Vector2(proporcion, 1f);
        }

        /// <summary>Para niveles con su propio HUD: reciben aquí los mensajes (texto, duración).</summary>
        public static event Action<string, float> OnMensaje;

        public static void Titulo(string texto)
        {
            if (instancia == null) return;
            instancia.titulo.text = texto;
            instancia.StartCoroutine(instancia.Mostrar(instancia.titulo, 0.8f, 2.2f));
        }

        public static void Mensaje(string texto, float duracion)
        {
            OnMensaje?.Invoke(texto, duracion);
            if (instancia == null) return;
            if (instancia.rutinaMensaje != null) instancia.StopCoroutine(instancia.rutinaMensaje);
            instancia.mensaje.text = texto;
            instancia.rutinaMensaje = instancia.StartCoroutine(instancia.Mostrar(instancia.mensaje, 0.2f, duracion));
        }

        /// <param name="vida">Vida del jefe entre 0 y 1.</param>
        public static void MostrarJefe(string nombre, Func<float> vida)
        {
            if (instancia == null) return;
            instancia.vidaJefe = vida;
            instancia.nombreJefe.text = nombre;
            instancia.proporcion = 0f;       // la barra se llena al presentarlo
            instancia.panelJefe.SetActive(true);
        }

        public static void OcultarJefe()
        {
            if (instancia == null) return;
            instancia.vidaJefe = null;
            instancia.panelJefe.SetActive(false);
        }

        public static void Victoria()
        {
            if (instancia != null) instancia.StartCoroutine(instancia.MostrarVictoria());
        }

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
