using System.Collections;
using System.Linq;
using JuegoLenguajes.Comun;
using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>
    /// Al entrar: cierra las rejas, fija la cámara y despierta a los enemigos.
    /// Al derrotarlos a todos: abre y activa la recompensa.
    /// </summary>
    public class ArenaCombate : MonoBehaviour, IReiniciable
    {
        [SerializeField] EnemigoBase[] enemigos;
        [SerializeField] PuertaReja[] rejas;
        [SerializeField] GameObject[] recompensas;
        [SerializeField] Rect zonaCamara;
        [SerializeField] float tamanoCamara = 6.2f;
        [SerializeField] AudioClip musica;
        [Tooltip("Si tiene texto, se muestra la barra de jefe con ese nombre.")]
        [SerializeField] string nombreJefe;

        CamaraSeguimiento camara;
        bool enCurso, superada;

        void Awake()
        {
            camara = Camera.main.GetComponent<CamaraSeguimiento>();
            foreach (var recompensa in recompensas) recompensa.SetActive(false);
            foreach (var enemigo in enemigos)
            {
                enemigo.Dormido = true;
                enemigo.OnMorir += _ => { if (enCurso && enemigos.All(e => e.Muerto)) StartCoroutine(Superar()); };
            }
        }

        void OnTriggerEnter2D(Collider2D otro)
        {
            if (enCurso || superada || !otro.TryGetComponent(out JugadorVida jugador) || jugador.Muerto) return;
            StartCoroutine(Empezar());
        }

        IEnumerator Empezar()
        {
            enCurso = true;
            foreach (var reja in rejas) reja.Cerrar();
            camara.FijarZona(zonaCamara, tamanoCamara);
            if (!string.IsNullOrEmpty(nombreJefe)) InterfazCueva.MostrarJefe(nombreJefe, () => (float)enemigos[0].Vida / enemigos[0].VidaMaxima);
            if (musica != null) GestorCueva.CambiarMusica(musica);
            yield return new WaitForSeconds(string.IsNullOrEmpty(nombreJefe) ? 0.5f : 1.4f);
            foreach (var enemigo in enemigos)
            {
                if (enemigo is JefeVerdugo jefe) jefe.IniciarPelea();
                else enemigo.Dormido = false;
            }
        }

        IEnumerator Superar()
        {
            superada = true;
            enCurso = false;
            GestorCueva.CambiarMusica(null);
            yield return new WaitForSeconds(string.IsNullOrEmpty(nombreJefe) ? 0.8f : 2.6f);
            InterfazCueva.OcultarJefe();
            foreach (var reja in rejas) reja.Abrir();
            foreach (var recompensa in recompensas) recompensa.SetActive(true);
            camara.LiberarZona();
            GestorCueva.MusicaDelNivel();
        }

        public void Reiniciar()
        {
            if (superada) return;
            StopAllCoroutines();
            enCurso = false;
            foreach (var reja in rejas) reja.VolverAlInicio();
            foreach (var enemigo in enemigos) enemigo.Dormido = true;
            InterfazCueva.OcultarJefe();
            camara.LiberarZona();
            GestorCueva.MusicaDelNivel();
        }

        /// <summary>Los enemigos de una arena ya ganada no deben revivir.</summary>
        public bool ProtegeDeRevivir(EnemigoBase enemigo) => superada && enemigos.Contains(enemigo);

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(zonaCamara.center, zonaCamara.size);
        }
    }
}
