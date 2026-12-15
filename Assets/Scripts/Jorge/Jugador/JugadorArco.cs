using JuegoLenguajes.Comun;
using UnityEngine;

namespace Superficie
{
    /// <summary>
    /// Puente hacia el combate comun (espada + arco). Las flechas gastan alma como en el resto del juego,
    /// salvo mientras dura el premio del jabali: ahi son mas rapidas y gratis.
    /// </summary>
    [RequireComponent(typeof(JugadorCombate), typeof(EntradaJugador))]
    public class JugadorArco : MonoBehaviour
    {
        JugadorCombate combate;
        EfectosEstado efectos;

        public bool Habilitado
        {
            get => GetComponent<EntradaJugador>().Habilitada;
            set => GetComponent<EntradaJugador>().Habilitada = value;
        }

        void Awake()
        {
            combate = GetComponent<JugadorCombate>();
            efectos = GetComponent<EfectosEstado>();
        }

        void Update() => combate.ArcoPotenciado = efectos != null && efectos.Activo(TipoEfecto.ArcoRapido);
    }
}
