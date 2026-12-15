using JuegoLenguajes.Comun;
using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Mejoras permanentes: espada, dash, doble salto, vida máxima o alma máxima.</summary>
    public class Recogible : MonoBehaviour
    {
        public enum Tipo { DobleSalto, VidaMaxima, AlmaMaxima, Espada, Dash }

        [SerializeField] Tipo tipo;
        [SerializeField] Transform visual;
        [SerializeField] AudioClip sonido;
        [SerializeField] GameObject particulas;

        void Update() => visual.localPosition = Vector3.up * (0.7f + Mathf.Sin(Time.time * 2.5f) * 0.15f);

        void OnTriggerEnter2D(Collider2D otro)
        {
            if (!otro.TryGetComponent(out JugadorVida vida) || vida.Muerto) return;
            switch (tipo)
            {
                case Tipo.DobleSalto:
                    vida.GetComponent<JugadorMovimiento>().puedeDobleSalto = true;
                    InterfazCueva.Mensaje("DOBLE SALTO\nPulsa ESPACIO otra vez en el aire", 4.5f);
                    break;
                case Tipo.Espada:
                    vida.GetComponent<JugadorCombate>().tieneEspada = true;
                    InterfazCueva.Mensaje("ESPADA:  J para atacar. Cada golpe recupera alma", 5f);
                    break;
                case Tipo.Dash:
                    vida.GetComponent<JugadorMovimiento>().puedeDash = true;
                    InterfazCueva.Mensaje("IMPULSO\nL para salir disparado, también en el aire", 4.5f);
                    break;
                case Tipo.VidaMaxima:
                    vida.AumentarVidaMaxima(1);
                    InterfazCueva.Mensaje("Vida máxima aumentada", 3f);
                    break;
                case Tipo.AlmaMaxima:
                    vida.GetComponent<JugadorCombate>().AumentarAlmaMaxima(2);
                    InterfazCueva.Mensaje("Alma máxima aumentada", 3f);
                    break;
            }
            Sonido.Reproducir(sonido, 0.9f);
            if (particulas != null) Instantiate(particulas, visual.position, Quaternion.identity);
            Destroy(gameObject);
        }
    }
}
