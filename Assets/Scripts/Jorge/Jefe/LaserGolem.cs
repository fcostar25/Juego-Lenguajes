using System.Collections;
using UnityEngine;

namespace Superficie
{
    /// <summary>
    /// Laser horizontal del Golem. Primero aparece una linea roja de aviso a la altura
    /// del disparo; despues el rayo cruza toda la arena.
    /// </summary>
    public class LaserGolem : MonoBehaviour
    {
        [Tooltip("Linea de aviso (sprite de 1 pixel escalado).")]
        public SpriteRenderer aviso;
        public float largo = 24f;
        public float grosorDanio = 0.7f;
        [Tooltip("Largo del rayo en el sprite original (unidades) para poder estirarlo.")]
        public float largoSprite = 15.4f;
        public float escalaY = 1.6f;

        AnimadorSprites anim;
        SpriteRenderer render;

        void Awake()
        {
            anim = GetComponent<AnimadorSprites>();
            render = GetComponent<SpriteRenderer>();
            Ocultar();
        }

        public void Ocultar()
        {
            if (render == null) render = GetComponent<SpriteRenderer>();
            render.enabled = false;
            if (aviso != null) aviso.enabled = false;
        }

        /// <param name="origen">Punto donde nace el rayo.</param>
        /// <param name="dir">+1 derecha, -1 izquierda.</param>
        public IEnumerator Disparar(Vector2 origen, float dir, float tiempoAviso, float duracion, int danio)
        {
            transform.position = origen;
            transform.localScale = new Vector3(dir * largo / largoSprite, escalaY, 1f);

            // 1) Aviso
            Vector2 centro = origen + new Vector2(dir * largo * 0.5f, 0f);
            if (aviso != null)
            {
                aviso.transform.position = centro;
                Vector2 tamSprite = aviso.sprite != null ? (Vector2)aviso.sprite.bounds.size : Vector2.one;
                aviso.transform.localScale = new Vector3(largo / tamSprite.x, 0.12f / tamSprite.y, 1f);
                aviso.enabled = true;
            }
            render.enabled = true;
            anim.Reproducir("Carga", true);
            float t = 0f;
            while (t < tiempoAviso)
            {
                t += Time.deltaTime;
                if (aviso != null) aviso.color = new Color(1f, 0.15f, 0.15f, 0.25f + 0.55f * Mathf.PingPong(t * 6f, 1f));
                yield return null;
            }
            if (aviso != null) aviso.enabled = false;

            // 2) Rayo
            anim.Reproducir("Rayo", true);
            CamaraSeguimiento.Temblar(duracion, 0.07f);
            Vector2 tamDanio = new Vector2(largo, grosorDanio);
            t = 0f;
            while (t < duracion)
            {
                t += Time.deltaTime;
                var jugador = JugadorVida.Instancia;
                if (jugador != null && !jugador.Invulnerable &&
                    Physics2D.OverlapBox(centro, tamDanio, 0f, Capas.MascaraJugador) != null)
                    jugador.Golpear(danio, origen);
                yield return null;
            }
            Ocultar();
        }
    }
}
