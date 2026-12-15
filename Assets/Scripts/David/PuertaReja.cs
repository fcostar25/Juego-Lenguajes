using System.Collections;
using JuegoLenguajes.Comun;
using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Reja que baja para encerrar al jugador y sube al ganar el combate.</summary>
    public class PuertaReja : MonoBehaviour
    {
        [SerializeField] Transform hoja;
        [SerializeField] Collider2D bloqueo;
        [SerializeField] float altura = 4f;
        [SerializeField] bool empiezaCerrada;
        [SerializeField] AudioClip sonido;

        public bool Cerrada { get; private set; }

        void Awake() => Poner(empiezaCerrada);

        void Poner(bool cerrada)
        {
            Cerrada = cerrada;
            bloqueo.enabled = cerrada;
            hoja.localPosition = cerrada ? Vector3.zero : Vector3.up * altura;
        }

        public void Cerrar() => Mover(true, 0.18f);
        public void Abrir() => Mover(false, 0.8f);
        public void VolverAlInicio() { StopAllCoroutines(); Poner(empiezaCerrada); }

        void Mover(bool cerrar, float duracion)
        {
            if (cerrar == Cerrada) return;
            Cerrada = cerrar;
            StopAllCoroutines();
            StartCoroutine(Deslizar(cerrar, duracion));
        }

        IEnumerator Deslizar(bool cerrar, float duracion)
        {
            if (cerrar) bloqueo.enabled = true;
            Vector3 desde = hoja.localPosition, hasta = cerrar ? Vector3.zero : Vector3.up * altura;
            for (float t = 0; t < duracion; t += Time.deltaTime)
            {
                hoja.localPosition = Vector3.Lerp(desde, hasta, t / duracion);
                yield return null;
            }
            hoja.localPosition = hasta;
            bloqueo.enabled = cerrar;
            Sonido.Reproducir(sonido, 0.8f);
            CamaraSeguimiento.Sacudir(0.15f, 0.15f);
        }
    }
}
