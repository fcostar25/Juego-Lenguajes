using UnityEngine;

namespace JuegoLenguajes.Comun
{
    /// <summary>Elige el estado del Animator según lo que está haciendo el personaje.</summary>
    public class JugadorAnimacion : MonoBehaviour
    {
        [SerializeField] Animator animador;
        [SerializeField] SpriteRenderer visual;

        JugadorMovimiento movimiento;
        JugadorVida vida;
        JugadorCombate combate;
        string estadoActual;
        int accionMostrada;

        void Awake()
        {
            movimiento = GetComponent<JugadorMovimiento>();
            vida = GetComponent<JugadorVida>();
            combate = GetComponent<JugadorCombate>();
        }

        void LateUpdate()
        {
            visual.flipX = movimiento.Direccion < 0;
            string nuevo = ElegirEstado();
            bool ataqueNuevo = combate.AccionActual != JugadorCombate.Accion.Ninguna && combate.NumeroAccion != accionMostrada;
            if (nuevo == estadoActual && !ataqueNuevo) return;
            accionMostrada = combate.NumeroAccion;
            estadoActual = nuevo;
            animador.Play(nuevo, 0, 0f);
        }

        string ElegirEstado()
        {
            if (vida.Muerto) return "Muerte";
            if (Time.time < vida.FinAnimacionDano) return "Dano";
            switch (combate.AccionActual)
            {
                case JugadorCombate.Accion.Espada1: return "Espada1";
                case JugadorCombate.Accion.Espada2: return "Espada2";
                case JugadorCombate.Accion.Arco: return "Arco";
                case JugadorCombate.Accion.Curar: return "Curar";
            }
            if (movimiento.EnDash) return "Dash";
            if (!movimiento.EnSuelo) return movimiento.Velocidad.y > 0 ? "Saltar" : "Caer";
            return Mathf.Abs(movimiento.Velocidad.x) > 1f ? "Caminar" : "Quieto";
        }
    }
}
