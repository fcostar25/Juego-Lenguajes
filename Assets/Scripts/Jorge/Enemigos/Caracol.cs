using System.Collections;
using UnityEngine;

namespace Superficie
{
    /// <summary>Caracol: lento, y si toca al jugador lo deja LENTO unos segundos.</summary>
    public class Caracol : EnemigoBase
    {
        public float velocidad = 0.8f;
        public float duracionLentitud = 4f;

        bool escondido;

        protected override void Update()
        {
            base.Update();
            if (muerto) return;
            if (escondido || Aturdido) { rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y); return; }

            if (!HaySueloAdelante(direccion, 0.6f) || HayParedAdelante(direccion, 0.7f)) Mirar(-direccion);
            rb.linearVelocity = new Vector2(direccion * velocidad, rb.linearVelocity.y);
            anim.Reproducir("Caminar");
        }

        protected override void AlGolpearJugador(JugadorVida jugador)
        {
            var efectos = jugador.GetComponent<EfectosEstado>();
            if (efectos != null) efectos.Aplicar(TipoEfecto.Lento, duracionLentitud);
            HUDNivel.Mensaje("¡El caracol te hizo LENTO!");
        }

        protected override void AlRecibirGolpe(Vector2 origen)
        {
            base.AlRecibirGolpe(origen);
            if (!escondido) StartCoroutine(Esconderse());
        }

        IEnumerator Esconderse()
        {
            escondido = true;
            anim.Reproducir("Esconderse", true);
            yield return new WaitForSeconds(0.9f);
            escondido = false;
        }
    }
}
