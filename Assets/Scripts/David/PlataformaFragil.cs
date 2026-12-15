using System.Collections;
using JuegoLenguajes.Comun;
using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Tablón viejo: cruje al pisarlo, se rompe y vuelve a aparecer.</summary>
    public class PlataformaFragil : MonoBehaviour, IReiniciable
    {
        [SerializeField] float aguante = 0.55f;
        [SerializeField] float regreso = 2.2f;
        [SerializeField] SpriteRenderer visual;
        [SerializeField] AudioClip sonidoRotura;
        [SerializeField] GameObject particulas;

        Collider2D colisionador;
        Vector3 centro;
        bool rompiendose;

        void Awake()
        {
            colisionador = GetComponent<Collider2D>();
            centro = visual.transform.localPosition;
        }

        void OnCollisionStay2D(Collision2D choque)
        {
            if (!rompiendose && choque.collider.CompareTag("Player") && choque.transform.position.y > transform.position.y - 0.15f)
                StartCoroutine(Romperse());
        }

        IEnumerator Romperse()
        {
            rompiendose = true;
            for (float t = 0; t < aguante; t += Time.deltaTime)
            {
                visual.transform.localPosition = centro + (Vector3)(Random.insideUnitCircle * 0.06f);
                yield return null;
            }
            visual.transform.localPosition = centro;
            Sonido.Reproducir(sonidoRotura, 0.6f, 0.15f);
            if (particulas != null) Instantiate(particulas, transform.position, Quaternion.identity);
            visual.enabled = colisionador.enabled = false;
            yield return new WaitForSeconds(regreso);
            Reiniciar();
        }

        public void Reiniciar()
        {
            StopAllCoroutines();
            rompiendose = false;
            visual.transform.localPosition = centro;
            visual.enabled = colisionador.enabled = true;
        }
    }
}
