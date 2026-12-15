using System.Collections;
using UnityEngine;

namespace JuegoLenguajes.Comun
{
    /// <summary>Sigue al jugador con suavidad, respeta límites, puede encerrarse en una arena y temblar.</summary>
    [RequireComponent(typeof(Camera))]
    public class CamaraSeguimiento : MonoBehaviour
    {
        static CamaraSeguimiento instancia;

        [SerializeField] Transform objetivo;
        [SerializeField] Rect limites = new Rect(0, 0, 100, 40);
        [SerializeField] float tamano = 6.2f;
        [SerializeField] float suavizado = 0.16f;
        [SerializeField] float adelanto = 1.6f;

        Camera camara;
        JugadorMovimiento jugador;
        Rect? zona;
        float tamanoZona, adelantoActual, fuerza, finTemblor, duracionTemblor;
        Vector3 velocidad, posicion;
        Coroutine pausa;

        void Awake()
        {
            instancia = this;
            camara = GetComponent<Camera>();
            posicion = transform.position;
            if (objetivo != null) jugador = objetivo.GetComponent<JugadorMovimiento>();
        }

        void Start() => Centrar();

        void OnDestroy() { if (pausa != null) Time.timeScale = 1f; }

        public void FijarZona(Rect nuevaZona, float nuevoTamano) { zona = nuevaZona; tamanoZona = nuevoTamano; }
        public void LiberarZona() => zona = null;

        public void Centrar()
        {
            if (objetivo == null) return;
            camara.orthographicSize = zona.HasValue ? tamanoZona : tamano;
            posicion = Destino();
            velocidad = Vector3.zero;
            transform.position = posicion;
        }

        void LateUpdate()
        {
            if (objetivo == null) return;
            float meta = zona.HasValue ? tamanoZona : tamano;
            camara.orthographicSize = Mathf.Lerp(camara.orthographicSize, meta, 1f - Mathf.Exp(-4f * Time.deltaTime));
            if (jugador != null)
                adelantoActual = Mathf.MoveTowards(adelantoActual, jugador.Direccion * adelanto, 3.5f * Time.deltaTime);

            posicion = Vector3.SmoothDamp(posicion, Destino(), ref velocidad, zona.HasValue ? 0.3f : suavizado);

            Vector3 temblor = Vector3.zero;
            if (Time.unscaledTime < finTemblor)
            {
                float resto = (finTemblor - Time.unscaledTime) / duracionTemblor;
                temblor = Random.insideUnitCircle * (fuerza * resto);
            }
            transform.position = posicion + temblor;
        }

        Vector3 Destino()
        {
            Rect r = zona ?? limites;
            float alto = camara.orthographicSize, ancho = alto * camara.aspect;
            float x = objetivo.position.x + (zona.HasValue ? 0f : adelantoActual);
            float y = objetivo.position.y + 1.6f;
            x = r.width <= ancho * 2f ? r.center.x : Mathf.Clamp(x, r.xMin + ancho, r.xMax - ancho);
            y = r.height <= alto * 2f ? r.center.y : Mathf.Clamp(y, r.yMin + alto, r.yMax - alto);
            return new Vector3(x, y, -10f);
        }

        public static void Sacudir(float cuanto, float duracion)
        {
            if (instancia == null) return;
            instancia.fuerza = cuanto;
            instancia.duracionTemblor = duracion;
            instancia.finTemblor = Time.unscaledTime + duracion;
        }

        /// <summary>Congela el juego un instante: es lo que hace que los golpes "pesen".</summary>
        public static void PausaDeGolpe(float duracion)
        {
            if (instancia == null || Time.timeScale == 0f) return;
            if (instancia.pausa != null) instancia.StopCoroutine(instancia.pausa);
            instancia.pausa = instancia.StartCoroutine(instancia.Congelar(duracion));
        }

        IEnumerator Congelar(float duracion)
        {
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(duracion);
            Time.timeScale = 1f;
            pausa = null;
        }
    }
}
