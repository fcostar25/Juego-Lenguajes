using UnityEngine;

namespace Superficie
{
    /// <summary>Todo lo que puede recibir dano (jugador, enemigos y jefe).</summary>
    public interface IDaniable
    {
        bool EstaVivo { get; }

        /// <param name="cantidad">Para el jugador son medios corazones; para enemigos, puntos de vida.</param>
        /// <param name="origen">Posicion desde donde viene el golpe (para el empuje).</param>
        void RecibirDanio(int cantidad, Vector2 origen);
    }

    /// <summary>Capas que usa el nivel (ya existen en el proyecto: Ground y Player).</summary>
    public static class Capas
    {
        public static int Suelo => LayerMask.NameToLayer("Ground");
        public static int Jugador => LayerMask.NameToLayer("Player");
        public static int MascaraSuelo => LayerMask.GetMask("Ground");
        public static int MascaraJugador => LayerMask.GetMask("Player");
        public static int MascaraEnemigos => LayerMask.GetMask("Default");
    }
}
