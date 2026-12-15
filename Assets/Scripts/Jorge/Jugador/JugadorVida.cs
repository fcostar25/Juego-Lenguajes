using System;
using UnityEngine;
using VidaComun = JuegoLenguajes.Comun.JugadorVida;

namespace Superficie
{
    /// <summary>
    /// Puente entre el Nivel 1 y el caballero comun del juego (Scripts/Comun/Jugador).
    /// La vida real vive en JuegoLenguajes.Comun.JugadorVida; aqui solo se traduce para que
    /// los enemigos, el jefe y el HUD de este nivel sigan funcionando igual.
    /// Todo se cuenta en MEDIOS corazones: enemigo pequeno = 1, jefe = 2.
    /// </summary>
    [RequireComponent(typeof(VidaComun))]
    public class JugadorVida : MonoBehaviour, IDaniable
    {
        public static JugadorVida Instancia { get; private set; }

        VidaComun comun;
        public VidaComun Comun => comun != null ? comun : comun = GetComponent<VidaComun>();

        public int MaxMedios => Comun.VidaMaxima;
        public int Medios => Comun.Vida;
        public bool Muerto => Comun.Muerto;
        public bool Herido => Time.time < Comun.FinAnimacionDano;
        public bool Invulnerable => Comun.Muerto || Comun.Invulnerable;
        public bool EstaVivo => !Comun.Muerto;

        void Awake() => Instancia = this;

        public void RecibirDanio(int cantidad, Vector2 origen) => Golpear(cantidad, origen);

        /// <summary>Aplica dano. Devuelve true si el golpe entro (no estaba invulnerable).</summary>
        public bool Golpear(int medios, Vector2 origen) => Comun.RecibirMedios(medios, origen);

        public void Curar(int medios) => Comun.CurarMedios(medios);

        public void HacerInvulnerable(float segundos) => Comun.HacerInvulnerable(segundos);
    }
}
