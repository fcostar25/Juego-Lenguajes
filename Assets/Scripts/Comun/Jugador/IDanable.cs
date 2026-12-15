using UnityEngine;

namespace JuegoLenguajes.Comun
{
    /// <summary>Todo lo que puede recibir daño: jugador, enemigos, jefes, barricadas...</summary>
    public interface IDanable
    {
        /// <param name="origen">Desde dónde vino el golpe (sirve para el empuje).</param>
        /// <returns>true si el golpe entró; false si lo ignoró (invulnerable o muerto).</returns>
        bool RecibirDano(int cantidad, Vector2 origen);
    }

    /// <summary>Marca lo que hace rebotar al jugador cuando lo golpea con la espada hacia abajo.</summary>
    public interface IRebotable { }
}
