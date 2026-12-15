using UnityEngine;

namespace JuegoLenguajes.Comun
{
    /// <summary>Reproduce efectos en 2D sin tener que poner un AudioSource en cada objeto.</summary>
    public static class Sonido
    {
        static AudioSource[] fuentes;
        static int siguiente;

        public static void Reproducir(AudioClip clip, float volumen = 1f, float variacionTono = 0f)
        {
            if (clip == null) return;
            if (fuentes == null || fuentes[0] == null) Crear();
            var fuente = fuentes[siguiente];
            siguiente = (siguiente + 1) % fuentes.Length;
            fuente.pitch = 1f + Random.Range(-variacionTono, variacionTono);
            fuente.PlayOneShot(clip, volumen);
        }

        static void Crear()
        {
            var objeto = new GameObject("Efectos de sonido");
            fuentes = new AudioSource[6];
            for (int i = 0; i < fuentes.Length; i++)
            {
                fuentes[i] = objeto.AddComponent<AudioSource>();
                fuentes[i].playOnAwake = false;
            }
        }
    }
}
