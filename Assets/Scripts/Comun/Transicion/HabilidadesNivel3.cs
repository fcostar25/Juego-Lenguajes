using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace JuegoLenguajes.Comun
{
    /// <summary>
    /// Conserva en el Nivel 3 lo que el caballero ya sabía hacer: arco (K) y dash (L), y dibuja el corte de la espada (J).
    /// Se engancha solo al Jugador de ese nivel, sin modificar su escena ni su script.
    /// Para quitarlo basta borrar Prefabs/Comun/Resources/HabilidadesNivel3.prefab.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class HabilidadesNivel3 : MonoBehaviour
    {
        [Header("Arco")]
        [SerializeField] Flecha prefabFlecha;
        [SerializeField] int danoFlecha = 1;
        [SerializeField] float esperaArco = 0.6f;

        [Header("Dash")]
        [SerializeField] float velocidadDash = 14f;
        [SerializeField] float duracionDash = 0.16f;
        [SerializeField] float esperaDash = 0.8f;

        [Header("Efectos")]
        [SerializeField] GameObject prefabCorte;
        [SerializeField] AudioClip sonidoEspada, sonidoArco, sonidoDash;

        Jugador jugador;
        Rigidbody2D cuerpo;
        SpriteRenderer visual;
        float siguienteFlecha, siguienteDash, finDash, siguienteCorte;
        bool dashEnAire;
        int direccionDash;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AlCargar;
            SceneManager.sceneLoaded += AlCargar;
        }

        static void AlCargar(Scene escena, LoadSceneMode modo)
        {
            if (escena.name != "Nivel3") return;
            var jugador = FindAnyObjectByType<Jugador>();
            var prefab = Resources.Load<HabilidadesNivel3>("HabilidadesNivel3");
            if (jugador != null && prefab != null) Instantiate(prefab).Usar(jugador);
        }

        void Usar(Jugador quien)
        {
            jugador = quien;
            cuerpo = quien.GetComponent<Rigidbody2D>();
            visual = quien.GetComponent<SpriteRenderer>();
        }

        int Direccion => visual.flipX ? -1 : 1;

        void Update()
        {
            var teclado = Keyboard.current;
            if (jugador == null || teclado == null || Time.timeScale == 0f || GameManager.Instancia.Derrota) return;
            if (jugador.EnSuelo) dashEnAire = false;

            if (teclado.jKey.wasPressedThisFrame && Time.time >= siguienteCorte)
            {
                siguienteCorte = Time.time + 0.15f;
                Sonido.Reproducir(sonidoEspada, 0.7f, 0.12f);
                var corte = Instantiate(prefabCorte, jugador.transform.position + Vector3.right * (Direccion * 0.9f), Quaternion.Euler(0f, 0f, Direccion > 0 ? 0f : 180f));
                corte.transform.localScale = Vector3.one * 0.6f;
            }

            if (teclado.kKey.wasPressedThisFrame && Time.time >= siguienteFlecha)
            {
                siguienteFlecha = Time.time + esperaArco;
                Sonido.Reproducir(sonidoArco, 0.8f, 0.08f);
                var flecha = Instantiate(prefabFlecha, jugador.transform.position + Vector3.right * (Direccion * 0.7f), Quaternion.identity);
                flecha.transform.localScale = Vector3.one * 1.3f;
                flecha.Lanzar(Direccion, danoFlecha, ~(1 << jugador.gameObject.layer), GolpearEnemigo);
            }

            bool pideDash = teclado.lKey.wasPressedThisFrame || teclado.leftShiftKey.wasPressedThisFrame;
            if (pideDash && Time.time >= siguienteDash && !dashEnAire)
            {
                siguienteDash = Time.time + esperaDash;
                finDash = Time.time + duracionDash;
                direccionDash = Direccion;
                dashEnAire = !jugador.EnSuelo;
                Sonido.Reproducir(sonidoDash, 0.6f);
            }
        }

        // Corre después del FixedUpdate del jugador, por eso su velocidad normal no pisa el dash.
        void FixedUpdate()
        {
            if (jugador != null && Time.time < finDash) cuerpo.linearVelocity = new Vector2(direccionDash * velocidadDash, 0f);
        }

        static bool GolpearEnemigo(Collider2D col, int dano)
        {
            var enemigo = col.GetComponentInParent<Enemigo>();
            if (enemigo == null || enemigo.EstaMuerto) return false;
            enemigo.RecibirDanio(dano);
            return true;
        }
    }
}
