using UnityEngine;

namespace Superficie
{
    /// <summary>Flecha del jugador: viaja recto y dana al primer IDaniable que toca.</summary>
    public class Flecha : MonoBehaviour
    {
        public float radio = 0.12f;
        public float vidaMaxima = 1.6f;

        Vector2 direccion = Vector2.right;
        float velocidad = 17f;
        int danio = 1;
        float nacimiento;
        SpriteRenderer render;

        void Awake()
        {
            render = GetComponent<SpriteRenderer>();
            nacimiento = Time.time;
        }

        public void Lanzar(Vector2 dir, int cantidadDanio, float vel)
        {
            direccion = dir.normalized;
            danio = cantidadDanio;
            velocidad = vel;
            if (render != null) render.flipX = direccion.x < 0f;
        }

        void Update()
        {
            if (Time.time - nacimiento > vidaMaxima) { Destroy(gameObject); return; }

            float paso = velocidad * Time.deltaTime;
            int mascara = Capas.MascaraSuelo | Capas.MascaraEnemigos;
            var golpes = Physics2D.CircleCastAll(transform.position, radio, direccion, paso, mascara);
            System.Array.Sort(golpes, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var g in golpes)
            {
                if (g.collider.isTrigger || g.collider.usedByEffector) continue; // atraviesa plataformas de un sentido
                var objetivo = g.collider.GetComponentInParent<IDaniable>();
                if (objetivo != null)
                {
                    if (!objetivo.EstaVivo) continue;
                    objetivo.RecibirDanio(danio, transform.position);
                    Destroy(gameObject);
                    return;
                }
                if (g.collider.gameObject.layer == Capas.Suelo)
                {
                    Destroy(gameObject);
                    return;
                }
            }
            transform.position += (Vector3)(direccion * paso);
        }
    }
}
