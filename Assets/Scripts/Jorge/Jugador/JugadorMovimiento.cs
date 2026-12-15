using UnityEngine;
using MovimientoComun = JuegoLenguajes.Comun.JugadorMovimiento;

namespace Superficie
{
    /// <summary>
    /// Puente hacia el movimiento comun. Aplica los efectos de este nivel:
    /// LENTO (caracol) y SALTO DEBIL (abeja).
    /// </summary>
    [RequireComponent(typeof(MovimientoComun))]
    public class JugadorMovimiento : MonoBehaviour
    {
        MovimientoComun comun;
        EfectosEstado efectos;
        Rigidbody2D rb;

        MovimientoComun Comun => comun != null ? comun : comun = GetComponent<MovimientoComun>();

        public bool MirandoDerecha => Comun.Direccion > 0;
        public bool EnSuelo => Comun.EnSuelo;
        public bool Bloqueado { get => Comun.Inmovil; set => Comun.Inmovil = value; }
        public Rigidbody2D Cuerpo => rb != null ? rb : rb = GetComponent<Rigidbody2D>();

        void Awake() => efectos = GetComponent<EfectosEstado>();

        void Update()
        {
            if (efectos == null) return;
            Comun.MultiplicadorVelocidad = efectos.MultVelocidad;
            Comun.MultiplicadorSalto = efectos.MultSalto;
        }

        public void Detener() => Cuerpo.linearVelocity = Vector2.zero;
    }
}
