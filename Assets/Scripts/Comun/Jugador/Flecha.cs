using System;
using UnityEngine;

namespace JuegoLenguajes.Comun
{
    /// <summary>Proyectil recto: daña lo primero que toca o se clava en la pared.</summary>
    public class Flecha : MonoBehaviour
    {
        [SerializeField] float velocidad = 22f;
        [SerializeField] float vidaUtil = 1.6f;
        [SerializeField] AudioClip sonidoImpacto;
        [SerializeField] GameObject particulas;

        int direccion = 1, dano = 1, mascara;
        Func<Collider2D, int, bool> golpear;

        /// <param name="alGolpear">Opcional: cómo dañar a enemigos que no usan IDanable. Devuelve true si el golpe entró.</param>
        public void Lanzar(int dir, int cantidadDano, int mascaraObjetivos, Func<Collider2D, int, bool> alGolpear = null)
        {
            golpear = alGolpear;
            direccion = dir;
            dano = cantidadDano;
            mascara = mascaraObjetivos;
            GetComponent<SpriteRenderer>().flipX = dir < 0;
            Destroy(gameObject, vidaUtil);
        }

        void Update()
        {
            float paso = velocidad * Time.deltaTime;
            foreach (var golpe in Physics2D.CircleCastAll(transform.position, 0.18f, Vector2.right * direccion, paso, mascara))
            {
                var objetivo = golpe.collider.GetComponentInParent<IDanable>();
                bool dio = golpear != null ? golpear(golpe.collider, dano) : objetivo != null && objetivo.RecibirDano(dano, transform.position);
                // Los triggers sin vida (zonas, altares) y las plataformas atravesables no la frenan.
                if (!dio && (golpe.collider.isTrigger || golpe.collider.usedByEffector)) continue;
                if (objetivo != null && !dio) continue;
                Sonido.Reproducir(sonidoImpacto, dio ? 0.8f : 0.35f, 0.1f);
                if (particulas != null) Instantiate(particulas, transform.position, Quaternion.identity);
                Destroy(gameObject);
                return;
            }
            transform.position += Vector3.right * (direccion * paso);
        }
    }
}
