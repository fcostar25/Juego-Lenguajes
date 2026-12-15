using System.Collections;
using UnityEngine;

namespace Superficie
{
    /// <summary>Portal que aparece al derrotar al jefe y lleva al siguiente nivel.</summary>
    public class Portal : MonoBehaviour
    {
        [Tooltip("Nombre de la escena del siguiente nivel (debe estar en Build Settings).")]
        public string escenaDestino = "Nivel2";
        public Vector2 tamanoEntrada = new Vector2(1.4f, 2.6f);
        public Vector2 offsetEntrada = new Vector2(0f, 1.8f);

        bool usado;

        public void Aparecer()
        {
            gameObject.SetActive(true);
            StartCoroutine(Crecer());
        }

        IEnumerator Crecer()
        {
            Vector3 escalaFinal = Vector3.one;
            float t = 0f;
            while (t < 0.6f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / 0.6f);
                transform.localScale = new Vector3(escalaFinal.x * k, escalaFinal.y * k, 1f);
                yield return null;
            }
            transform.localScale = escalaFinal;
        }

        void Update()
        {
            if (usado) return;
            Vector2 centro = (Vector2)transform.position + offsetEntrada;
            if (Physics2D.OverlapBox(centro, tamanoEntrada, 0f, Capas.MascaraJugador) != null)
                StartCoroutine(Entrar());
        }

        IEnumerator Entrar()
        {
            usado = true;
            var jugador = JugadorVida.Instancia;
            if (jugador != null)
            {
                jugador.HacerInvulnerable(10f);
                var mov = jugador.GetComponent<JugadorMovimiento>();
                if (mov != null) { mov.Bloqueado = true; mov.Detener(); mov.Cuerpo.simulated = false; }
                var arco = jugador.GetComponent<JugadorArco>();
                if (arco != null) arco.Habilitado = false;

                // El jugador es absorbido por el portal
                Vector3 inicio = jugador.transform.position;
                Vector3 destino = transform.position + (Vector3)offsetEntrada + Vector3.down * 0.6f;
                float t = 0f;
                while (t < 0.9f)
                {
                    t += Time.deltaTime;
                    float k = t / 0.9f;
                    jugador.transform.position = Vector3.Lerp(inicio, destino, k);
                    jugador.transform.localScale = Vector3.one * (1f - k);
                    jugador.transform.Rotate(0f, 0f, 540f * Time.deltaTime);
                    yield return null;
                }
                jugador.gameObject.SetActive(false);
            }
            if (GestorNivel.Instancia != null) GestorNivel.Instancia.CargarEscena(escenaDestino);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.6f, 0.3f, 1f);
            Gizmos.DrawWireCube(transform.position + (Vector3)offsetEntrada, tamanoEntrada);
        }
    }
}
