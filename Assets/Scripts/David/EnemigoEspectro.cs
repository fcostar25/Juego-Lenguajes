using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Alma errante: flota en su sitio, atraviesa la roca y persigue al jugador cuando se acerca.</summary>
    public class EnemigoEspectro : EnemigoBase
    {
        [Header("Espectro")]
        [SerializeField] float velocidad = 3.6f;
        [SerializeField] float aceleracion = 7f;
        [SerializeField] float vision = 8f;

        Vector2 centro;
        float fase, finAparicion;
        bool persiguiendo;

        protected override void Awake()
        {
            base.Awake();
            centro = transform.position;
            fase = Random.value * 6f;
            finAparicion = Time.time + 0.5f;
        }

        // Al ser invocado se forma primero; no debe dañar por sorpresa.
        protected override bool PuedeDanarPorContacto => Time.time > finAparicion;

        protected override void Comportamiento()
        {
            if (Time.time < finAparicion) { if (Temporal) Animar("Aparecer"); return; }
            Animar("Quieto");
            Vector2 meta = centro;
            if (JugadorVivo)
            {
                Vector2 pecho = (Vector2)Jugador.transform.position + Vector2.up * 0.6f;
                bool loVe = Vector2.Distance(pecho, cuerpo.position) < vision && (persiguiendo || !Physics2D.Linecast(cuerpo.position, pecho, capaSuelo));
                persiguiendo = Temporal || loVe;
                if (persiguiendo) meta = pecho;
            }
            Vector2 hacia = meta - cuerpo.position;
            Vector2 deseada = Vector2.ClampMagnitude(hacia * 2f, velocidad);
            deseada.y += Mathf.Sin(Time.time * 3f + fase) * 1.1f;
            cuerpo.linearVelocity = Vector2.MoveTowards(cuerpo.linearVelocity, deseada, aceleracion * Time.fixedDeltaTime);
            MirarA(hacia.x);
        }
    }
}
