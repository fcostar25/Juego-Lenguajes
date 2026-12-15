using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace JuegoLenguajes.Comun
{
    /// <summary>
    /// Une los niveles: al entrar a uno muestra una tarjeta con su nombre sobre negro y luego aclara.
    /// Se crea sola y vive toda la partida; no hace falta ponerla en ninguna escena.
    /// Para cambiar de escena con fundido: TransicionNiveles.Ir("Nivel3").
    /// </summary>
    public class TransicionNiveles : MonoBehaviour
    {
        class Tarjeta
        {
            public string numero, titulo, frase;
            public Color color;
        }

        static readonly Dictionary<string, Tarjeta> tarjetas = new Dictionary<string, Tarjeta>
        {
            ["Nivel1"] = new Tarjeta { numero = "NIVEL 1", titulo = "Superficie", frase = "Solo llevas tu arco. El guardián cierra el paso.", color = new Color(0.62f, 0.9f, 0.55f) },
            ["Nivel2"] = new Tarjeta { numero = "NIVEL 2", titulo = "Cueva de los Lamentos", frase = "El portal te arroja bajo tierra. Algo brilla entre las rocas.", color = new Color(0.55f, 0.85f, 1f) },
            ["Nivel3"] = new Tarjeta { numero = "NIVEL 3", titulo = "Caverna de lava", frase = "J  espada     K  arco     L  dash", color = new Color(1f, 0.62f, 0.3f) },
        };

        static TransicionNiveles instancia;

        /// <summary>true mientras se ve la tarjeta de presentación de un nivel.</summary>
        public static bool MostrandoTarjeta => instancia != null && instancia.actual != null;

        Tarjeta actual;
        string escenaAnterior;
        float negro, textos;
        bool saliendo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Crear()
        {
            if (instancia != null) return;
            instancia = new GameObject("TransicionNiveles").AddComponent<TransicionNiveles>();
            DontDestroyOnLoad(instancia.gameObject);
        }

        void OnEnable() => SceneManager.sceneLoaded += AlCargar;
        void OnDisable() => SceneManager.sceneLoaded -= AlCargar;

        /// <summary>Funde a negro y carga la escena.</summary>
        public static void Ir(string escena)
        {
            if (instancia == null) { SceneManager.LoadScene(escena); return; }
            if (!instancia.saliendo) instancia.StartCoroutine(instancia.Salir(escena));
        }

        IEnumerator Salir(string escena)
        {
            saliendo = true;
            for (; negro < 1f; negro += Time.unscaledDeltaTime / 0.9f) yield return null;
            negro = 1f;
            SceneManager.LoadScene(escena);
        }

        void AlCargar(Scene escena, LoadSceneMode modo)
        {
            if (modo == LoadSceneMode.Additive) return;
            RepararSuelos();
            StopAllCoroutines();
            saliendo = false;
            textos = 0f;
            actual = null;
            MostrarHudPartida(false);

            // Si es la misma escena (reintento) solo aclara; si es un nivel nuevo, lo presenta.
            bool nueva = escena.name != escenaAnterior;
            escenaAnterior = escena.name;
            negro = 1f;
            if (nueva && tarjetas.TryGetValue(escena.name, out actual)) StartCoroutine(Presentar(escena.name));
            else StartCoroutine(Aclarar(0.5f, escena.name));
        }

        /// <summary>
        /// El Nivel 1 se guardó con el collider del suelo vacío y el jugador lo atravesaba.
        /// Si un tilemap compuesto llega sin geometría, se vuelve a generar al cargar.
        /// </summary>
        static void RepararSuelos()
        {
            foreach (var compuesto in FindObjectsByType<CompositeCollider2D>(FindObjectsInactive.Exclude))
            {
                if (compuesto.pathCount > 0 || !compuesto.TryGetComponent(out TilemapCollider2D mapa)) continue;
                mapa.enabled = false;
                mapa.enabled = true;
                mapa.ProcessTilemapChanges();
                compuesto.GenerateGeometry();
                if (compuesto.pathCount == 0) Debug.LogWarning($"{compuesto.name}: el suelo sigue sin collider.", compuesto);
            }
        }

        IEnumerator Presentar(string escena)
        {
            yield return null;                         // deja que el nivel termine de iniciar
            bool congelado = Time.timeScale > 0f;      // el Nivel 1 ya se pausa solo con su panel
            if (congelado) Time.timeScale = 0f;

            for (; textos < 1f; textos += Time.unscaledDeltaTime / 0.4f) yield return null;
            textos = 1f;
            yield return new WaitForSecondsRealtime(1.5f);
            for (; textos > 0f; textos -= Time.unscaledDeltaTime / 0.35f) yield return null;
            textos = 0f;
            actual = null;

            if (congelado && Time.timeScale == 0f) Time.timeScale = 1f;
            yield return Aclarar(0.8f, escena);
        }

        IEnumerator Aclarar(float duracion, string escena)
        {
            // Los niveles 1 y 2 tienen su propia barra de vida; el contador general solo hace falta en el 3.
            MostrarHudPartida(escena == "Nivel3");
            for (; negro > 0f; negro -= Mathf.Min(Time.unscaledDeltaTime, 0.05f) / duracion) yield return null;
            negro = 0f;
        }

        static void MostrarHudPartida(bool visible)
        {
            if (GameManager.Instancia != null && GameManager.Instancia.TryGetComponent(out HUDPartida hud)) hud.enabled = visible;
        }

        void OnGUI()
        {
            if (negro <= 0f) return;
            GUI.depth = -1000;                         // por encima de cualquier otro HUD
            GUI.color = new Color(0.02f, 0.015f, 0.03f, Mathf.SmoothStep(0f, 1f, negro));
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (actual == null || textos <= 0f) return;

            float u = Screen.height / 540f, medio = Screen.height * 0.5f;
            float ancho = Mathf.Lerp(60f, 260f, textos) * u;
            GUI.color = new Color(actual.color.r, actual.color.g, actual.color.b, textos * 0.8f);
            GUI.DrawTexture(new Rect((Screen.width - ancho) / 2f, medio + 24 * u, ancho, 1.5f * u), Texture2D.whiteTexture);
            GUI.color = Color.white;
            Texto(actual.numero, medio - 62 * u, 15 * u, actual.color);
            Texto(actual.titulo, medio - 38 * u, 40 * u, new Color(0.96f, 0.95f, 0.92f));
            Texto(actual.frase, medio + 38 * u, 16 * u, new Color(0.8f, 0.8f, 0.82f));
        }

        void Texto(string texto, float y, float tamano, Color color)
        {
            color.a = textos;
            var estilo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontSize = Mathf.Max(8, Mathf.RoundToInt(tamano)) };
            estilo.normal.textColor = estilo.hover.textColor = color;
            GUI.Label(new Rect(0, y, Screen.width, tamano * 1.8f), texto, estilo);
        }
    }
}
