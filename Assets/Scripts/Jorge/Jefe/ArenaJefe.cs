using UnityEngine;

namespace Superficie
{
    /// <summary>
    /// Zona del jefe: cuando el jugador cruza xActivacion la camara se queda fija,
    /// se cierra la pared y el Golem despierta. Al ganar aparece el portal.
    /// Si el jugador muere, la pelea se reinicia.
    /// </summary>
    public class ArenaJefe : MonoBehaviour
    {
        public JefeGolem jefe;
        public Portal portal;
        public GameObject muroEntrada;
        public Collider2D[] plataformas;

        [Header("Limites de la arena (mundo)")]
        public float xActivacion;
        public float xIzquierda;
        public float xDerecha;
        public float sueloY;
        public float alturaPlataforma = 3f;
        public Vector2 centroCamara;

        public string nombreJefe = "MECHA-STONE GOLEM";

        bool activa, terminada;

        void Start()
        {
            if (jefe != null)
            {
                jefe.limiteIzquierdo = xIzquierda;
                jefe.limiteDerecho = xDerecha;
                jefe.sueloY = sueloY;
                jefe.alturaPlataforma = alturaPlataforma;
                jefe.AlMorir += JefeDerrotado;
                jefe.AlCambiarVida += (v, m) => HUDNivel.Instancia?.ActualizarBarraJefe(v, m);
                // El jefe no se sube a las plataformas pequenas: solo el jugador las usa
                if (jefe.Cuerpo != null)
                    foreach (var p in plataformas)
                        if (p != null) Physics2D.IgnoreCollision(jefe.Cuerpo, p);
            }
            if (portal != null) portal.gameObject.SetActive(false);
            if (muroEntrada != null) muroEntrada.SetActive(false);
            if (GestorNivel.Instancia != null) GestorNivel.Instancia.AlReaparecer += Reiniciar;
        }

        void OnDestroy()
        {
            if (GestorNivel.Instancia != null) GestorNivel.Instancia.AlReaparecer -= Reiniciar;
        }

        void Update()
        {
            if (activa || terminada) return;
            var j = JugadorVida.Instancia;
            if (j != null && !j.Muerto && j.transform.position.x > xActivacion) Activar();
        }

        void Activar()
        {
            activa = true;
            if (muroEntrada != null) muroEntrada.SetActive(true);
            CamaraSeguimiento.Instancia?.Bloquear(centroCamara);
            HUDNivel.Instancia?.MostrarBarraJefe(nombreJefe);
            if (jefe != null)
            {
                HUDNivel.Instancia?.ActualizarBarraJefe(jefe.vidaMaxima, jefe.vidaMaxima);
                jefe.Despertar();
            }
        }

        void JefeDerrotado()
        {
            terminada = true;
            HUDNivel.Instancia?.OcultarBarraJefe();
            HUDNivel.Mensaje("¡Victoria! Entra al portal", 4f);
            if (portal != null) portal.Aparecer();
        }

        void Reiniciar()
        {
            if (!activa || terminada) return;
            activa = false;
            if (muroEntrada != null) muroEntrada.SetActive(false);
            CamaraSeguimiento.Instancia?.Desbloquear();
            HUDNivel.Instancia?.OcultarBarraJefe();
            if (jefe != null) jefe.Reiniciar();
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(new Vector3(xActivacion, sueloY), new Vector3(xActivacion, sueloY + 8f));
            Gizmos.color = Color.red;
            Gizmos.DrawLine(new Vector3(xIzquierda, sueloY), new Vector3(xDerecha, sueloY));
        }
    }
}
