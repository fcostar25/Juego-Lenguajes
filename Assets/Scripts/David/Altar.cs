using JuegoLenguajes.Comun;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Punto de guardado: cura por completo y fija dónde se reaparece.</summary>
    public class Altar : MonoBehaviour
    {
        [SerializeField] Light2D luz;
        [SerializeField] SpriteRenderer visual;
        [SerializeField] AudioClip sonido;
        [SerializeField] GameObject particulas;
        static Altar actual;

        void Awake() => Encender(false);

        void OnTriggerEnter2D(Collider2D otro)
        {
            if (!otro.TryGetComponent(out JugadorVida jugador) || jugador.Muerto) return;
            bool hacefalta = actual != this || jugador.Vida < jugador.VidaMaxima;
            if (!hacefalta) return;
            if (actual != null) actual.Encender(false);
            actual = this;
            Encender(true);
            jugador.PuntoReaparicion = transform.position;
            jugador.CurarTodo();
            Sonido.Reproducir(sonido, 0.8f);
            if (particulas != null) Instantiate(particulas, transform.position + Vector3.up * 0.6f, Quaternion.identity);
            InterfazCueva.Mensaje("Altar encendido: vida restaurada", 2f);
        }

        void Encender(bool si)
        {
            luz.intensity = si ? 1.5f : 0.45f;
            visual.color = si ? Color.white : new Color(0.55f, 0.6f, 0.7f);
        }
    }
}
