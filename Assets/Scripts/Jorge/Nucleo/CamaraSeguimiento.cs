using UnityEngine;

namespace Superficie
{
    /// <summary>
    /// Camara que sigue al jugador dentro de los limites del nivel. En la pelea con el
    /// jefe se bloquea (mapa estatico). Tambien hace temblar la pantalla.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CamaraSeguimiento : MonoBehaviour
    {
        public static CamaraSeguimiento Instancia { get; private set; }

        public Transform objetivo;
        public Vector2 desplazamiento = new Vector2(2f, 1.5f);
        public float suavizado = 0.18f;
        [Header("Limites del nivel (bordes del mundo visibles)")]
        public float minX = 0f;
        public float maxX = 200f;
        public float minY = 7f;
        public float maxY = 12f;

        Camera cam;
        Vector3 posBase, velocidad;
        bool bloqueada;
        Vector2 centroBloqueo;
        float finTemblor, intensidad, adelanto;

        void Awake()
        {
            Instancia = this;
            cam = GetComponent<Camera>();
            posBase = transform.position;
            JuegoLenguajes.Comun.CamaraSeguimiento.AlSacudir += SacudirComun;
        }

        void OnDestroy() => JuegoLenguajes.Comun.CamaraSeguimiento.AlSacudir -= SacudirComun;

        // Golpes de espada y dano del caballero comun
        static void SacudirComun(float fuerza, float duracion) => Temblar(duracion, fuerza);

        void LateUpdate()
        {
            if (objetivo != null)
            {
                Vector3 destino;
                if (bloqueada)
                {
                    destino = new Vector3(centroBloqueo.x, centroBloqueo.y, posBase.z);
                }
                else
                {
                    var mov = objetivo.GetComponent<JugadorMovimiento>();
                    float lado = mov == null || mov.MirandoDerecha ? 1f : -1f;
                    adelanto = Mathf.MoveTowards(adelanto, lado * desplazamiento.x, 6f * Time.deltaTime);
                    destino = new Vector3(objetivo.position.x + adelanto, objetivo.position.y + desplazamiento.y, posBase.z);
                    float medioAncho = cam.orthographicSize * cam.aspect;
                    destino.x = Mathf.Clamp(destino.x, minX + medioAncho, Mathf.Max(minX + medioAncho, maxX - medioAncho));
                    destino.y = Mathf.Clamp(destino.y, minY, maxY);
                }
                posBase = Vector3.SmoothDamp(posBase, destino, ref velocidad, suavizado);
            }

            Vector3 temblor = Vector3.zero;
            if (Time.time < finTemblor) temblor = (Vector3)(Random.insideUnitCircle * intensidad);
            else intensidad = 0f;
            transform.position = posBase + temblor;
        }

        /// <summary>Coloca la camara de golpe en el objetivo (al iniciar o reaparecer).</summary>
        public void Saltar()
        {
            if (objetivo == null) return;
            posBase = new Vector3(objetivo.position.x, objetivo.position.y + desplazamiento.y, posBase.z);
            velocidad = Vector3.zero;
        }

        public void Bloquear(Vector2 centro)
        {
            bloqueada = true;
            centroBloqueo = centro;
        }

        public void Desbloquear() => bloqueada = false;

        /// <summary>Hace temblar la camara (golpes, laser, aterrizaje del jefe).</summary>
        public static void Temblar(float duracion, float fuerza)
        {
            var c = Instancia;
            if (c == null) return;
            c.intensidad = Time.time < c.finTemblor ? Mathf.Max(c.intensidad, fuerza) : fuerza;
            c.finTemblor = Mathf.Max(c.finTemblor, Time.time + duracion);
        }
    }
}
