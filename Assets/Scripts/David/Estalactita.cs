using System.Collections;
using JuegoLenguajes.Comun;
using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Tiembla cuando el jugador pasa debajo y luego cae. Reaparece con el nivel.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Estalactita : MonoBehaviour, IReiniciable
    {
        [SerializeField] float alcance = 10f;
        [SerializeField] float temblor = 0.45f;
        [SerializeField] SpriteRenderer visual;
        [SerializeField] LayerMask capaJugador, capaSuelo;
        [SerializeField] AudioClip sonidoRoca;
        [SerializeField] GameObject particulas;

        Rigidbody2D cuerpo;
        Vector3 inicio;
        bool activada, cayendo, temporal;

        void Awake()
        {
            cuerpo = GetComponent<Rigidbody2D>();
            inicio = transform.position;
        }

        void FixedUpdate()
        {
            if (!activada)
            {
                var zona = Physics2D.BoxCast(transform.position, new Vector2(1.6f, 0.2f), 0f, Vector2.down, alcance, capaJugador);
                if (zona && !Physics2D.Linecast((Vector2)transform.position + Vector2.down * 0.8f, zona.point, capaSuelo)) StartCoroutine(Caer());
                return;
            }
            if (!cayendo) return;

            foreach (var col in Physics2D.OverlapBoxAll(cuerpo.position + Vector2.down * 2.2f, new Vector2(0.9f, 2.4f), 0f))
            {
                if (col.gameObject == gameObject) continue;
                var victima = col.GetComponentInParent<IDanable>();
                // Al jugador le quita una vida; a los orcos que pillas debajo, bastante más.
                if (victima is JugadorVida) victima.RecibirDano(1, transform.position);
                else if (victima is EnemigoOrco) victima.RecibirDano(6, transform.position);
            }
            if (Physics2D.OverlapBox(cuerpo.position + Vector2.down * 3.2f, new Vector2(0.4f, 0.5f), 0f, capaSuelo)) Romperse();
        }

        public void CaerYDestruirse()
        {
            temporal = true;
            StartCoroutine(Caer());
        }

        IEnumerator Caer()
        {
            activada = true;
            Vector3 centro = visual.transform.localPosition;
            for (float t = 0; t < temblor; t += Time.deltaTime)
            {
                visual.transform.localPosition = centro + (Vector3)(Random.insideUnitCircle * 0.07f);
                yield return null;
            }
            visual.transform.localPosition = centro;
            cayendo = true;
            cuerpo.bodyType = RigidbodyType2D.Dynamic;
            cuerpo.gravityScale = 4.5f;
        }

        void Romperse()
        {
            Sonido.Reproducir(sonidoRoca, 0.7f, 0.15f);
            CamaraSeguimiento.Sacudir(0.12f, 0.15f);
            if (particulas != null) Instantiate(particulas, cuerpo.position + Vector2.down * 3f, Quaternion.identity);
            if (temporal) { Destroy(gameObject); return; }
            cayendo = false;
            visual.enabled = false;
            cuerpo.bodyType = RigidbodyType2D.Static;
        }

        public void Reiniciar()
        {
            if (temporal) { Destroy(gameObject); return; }
            StopAllCoroutines();
            activada = cayendo = false;
            cuerpo.bodyType = RigidbodyType2D.Static;
            transform.position = inicio;
            visual.enabled = true;
        }
    }
}
