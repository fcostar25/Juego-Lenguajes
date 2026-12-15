using UnityEngine;
using UnityEngine.SceneManagement;

namespace JuegoLenguajes.Comun
{
    /// <summary>Mejoras que el jugador conserva al pasar de nivel. Se borran al volver al menú o al Nivel 1.</summary>
    public static class ProgresoJugador
    {
        public static int CorazonesExtra { get; set; }
        public static int AlmaExtra { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Iniciar()
        {
            Borrar();
            SceneManager.sceneUnloaded -= AlSalir;
            SceneManager.sceneUnloaded += AlSalir;
        }

        static void AlSalir(Scene escena)
        {
            if (escena.name == "MenuPrincipal" || escena.name == "EscenaFinal") Borrar();
        }

        static void Borrar() => CorazonesExtra = AlmaExtra = 0;
    }
}
