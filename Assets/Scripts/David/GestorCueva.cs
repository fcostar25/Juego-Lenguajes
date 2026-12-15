using System;
using System.Collections;
using System.Linq;
using JuegoLenguajes.Comun;
using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Coordina el nivel: música, reinicio al morir y final. Avisa con OnNivelCompletado.</summary>
    public class GestorCueva : MonoBehaviour
    {
        static GestorCueva instancia;

        [SerializeField] string titulo = "CUEVA DE LOS LAMENTOS";
        [Tooltip("Escena a cargar al terminar. Vacío = se queda en la pantalla de victoria. Debe estar en Build Settings.")]
        [SerializeField] string siguienteEscena = "";
        [SerializeField] AudioSource musica;
        [SerializeField] AudioClip musicaNivel;
        [SerializeField] float volumenMusica = 0.45f;

        IReiniciable[] reiniciables;
        ArenaCombate[] arenas;
        Coroutine cambio;

        /// <summary>Para que el GameManager del grupo se entere de que el nivel terminó.</summary>
        public static event Action OnNivelCompletado;

        void Awake()
        {
            instancia = this;
            reiniciables = transform.root.GetComponentsInChildren<IReiniciable>(true);
            arenas = transform.root.GetComponentsInChildren<ArenaCombate>(true);
        }

        void Start()
        {
            JugadorVida.Actual.OnReaparecer += ReiniciarNivel;
            if (!TransicionNiveles.MostrandoTarjeta) InterfazCueva.Titulo(titulo);
            CambiarMusica(musicaNivel);
        }

        void OnDestroy()
        {
            if (JugadorVida.Actual != null) JugadorVida.Actual.OnReaparecer -= ReiniciarNivel;
        }

        void ReiniciarNivel()
        {
            foreach (var enemigo in EnemigoBase.Todos.ToArray())
                if (!arenas.Any(a => a.ProtegeDeRevivir(enemigo))) enemigo.Reiniciar();
            foreach (var objeto in reiniciables) objeto.Reiniciar();
            Camera.main.GetComponent<CamaraSeguimiento>().Centrar();
        }

        public static void MusicaDelNivel() => CambiarMusica(instancia.musicaNivel);

        public static void CambiarMusica(AudioClip clip)
        {
            if (instancia.musica.clip == clip && instancia.musica.isPlaying) return;
            if (instancia.cambio != null) instancia.StopCoroutine(instancia.cambio);
            instancia.cambio = instancia.StartCoroutine(instancia.Mezclar(clip));
        }

        IEnumerator Mezclar(AudioClip clip)
        {
            while (musica.isPlaying && musica.volume > 0.01f)
            {
                musica.volume -= Time.deltaTime * 0.9f;
                yield return null;
            }
            musica.Stop();
            musica.clip = clip;
            if (clip == null) yield break;
            musica.volume = volumenMusica;
            musica.Play();
        }

        public static void CompletarNivel()
        {
            OnNivelCompletado?.Invoke();
            instancia.StartCoroutine(instancia.Final());
        }

        IEnumerator Final()
        {
            InterfazCueva.Victoria();
            yield return new WaitForSeconds(2.8f);
            if (!string.IsNullOrEmpty(siguienteEscena)) TransicionNiveles.Ir(siguienteEscena);
        }
    }
}
