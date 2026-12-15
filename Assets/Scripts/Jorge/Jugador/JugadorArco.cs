using System.Collections;
using UnityEngine;

namespace Superficie
{
    /// <summary>
    /// Unico ataque del jugador: disparar flechas con la tecla K.
    /// Manteniendo K dispara de forma continua respetando la cadencia.
    /// </summary>
    public class JugadorArco : MonoBehaviour
    {
        public Flecha prefabFlecha;
        public int danio = 1;
        public float velocidadFlecha = 17f;
        [Tooltip("Segundos entre disparos (se divide por el multiplicador del jabali).")]
        public float cadencia = 0.42f;
        [Tooltip("Tiempo desde que empieza la animacion hasta que sale la flecha.")]
        public float retrasoDisparo = 0.15f;
        public Vector2 puntoSalida = new Vector2(0.55f, 0.62f);

        public bool Disparando { get; private set; }
        public bool Habilitado { get; set; } = true;

        JugadorMovimiento movimiento;
        JugadorVida vida;
        EfectosEstado efectos;
        AnimadorSprites anim;
        float proximoDisparo;

        void Awake()
        {
            movimiento = GetComponent<JugadorMovimiento>();
            vida = GetComponent<JugadorVida>();
            efectos = GetComponent<EfectosEstado>();
            anim = GetComponent<AnimadorSprites>();
        }

        void Update()
        {
            if (!Habilitado || Disparando || (vida != null && (vida.Muerto || vida.Herido))) return;
            if (movimiento != null && movimiento.Bloqueado) return;
            if (Controles.DisparoMantenido && Time.time >= proximoDisparo)
                StartCoroutine(Disparar());
        }

        IEnumerator Disparar()
        {
            float mult = efectos != null ? efectos.MultCadencia : 1f;
            Disparando = true;
            proximoDisparo = Time.time + cadencia / mult;

            float duracionAnim = anim != null ? anim.Duracion("Disparar") : 0.3f;
            anim?.Reproducir("Disparar", true, mult);

            yield return new WaitForSeconds(retrasoDisparo / mult);
            if (vida != null && vida.Muerto) { Disparando = false; yield break; }

            bool derecha = movimiento == null || movimiento.MirandoDerecha;
            Vector2 dir = derecha ? Vector2.right : Vector2.left;
            Vector2 pos = (Vector2)transform.position + new Vector2(derecha ? puntoSalida.x : -puntoSalida.x, puntoSalida.y);
            if (prefabFlecha != null)
            {
                var f = Instantiate(prefabFlecha, pos, Quaternion.identity);
                f.Lanzar(dir, danio, velocidadFlecha);
            }

            float resto = Mathf.Max(0f, duracionAnim - retrasoDisparo) / mult;
            yield return new WaitForSeconds(Mathf.Min(resto, 0.2f / mult));
            Disparando = false;
        }

        void OnDisable() => Disparando = false;
    }
}
