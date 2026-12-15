using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

// Una sola partida para los tres niveles, incluso al iniciar Play en Nivel3.
public class GameManager : MonoBehaviour
{
    public static GameManager Instancia { get; private set; }
    private DatosPartida datos = new DatosPartida();
    public float TiempoJugado => datos.tiempoJugado;
    public System.Collections.Generic.IReadOnlyList<string> Objetos => datos.objetos;
    public int Vidas => datos.vidas;
    public int Puntaje => datos.puntaje;
    private const string CoronaFinal = "corona_nivel3";
    public bool VidasIlimitadas => SceneManager.GetActiveScene().name == "Nivel3"
        && datos.objetos != null && datos.objetos.Contains(CoronaFinal);
    public bool Derrota => Vidas == 0 && !VidasIlimitadas;

    public void RecogerCorona()
    {
        if (Derrota || VidasIlimitadas || SceneManager.GetActiveScene().name != "Nivel3") return;
        datos.objetos ??= new System.Collections.Generic.List<string>();
        datos.objetos.Add(CoronaFinal);
        SumarPuntos(250);
    }
    public event Action<int, int> EstadoCambiado;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Crear()
    {
        if (Instancia == null) new GameObject("GameManager").AddComponent<GameManager>();
    }

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += AlCargar;
        gameObject.AddComponent<HUDPartida>();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargar;
        if (Instancia == this) Instancia = null;
    }

    private void AlCargar(Scene escena, LoadSceneMode modo)
    {
        if (modo == LoadSceneMode.Additive) return;
        if (escena.name == "MenuPrincipal") NuevaPartida();
        if (escena.name == "EscenaFinal" ||
            (escena.name == "MenuPrincipal" && escena.rootCount <= 2))
        {
            var panel = new GameObject("Resumen y créditos");
            SceneManager.MoveGameObjectToScene(panel, escena);
            panel.AddComponent<PantallaFinal>();
        }
        if (escena.name.StartsWith("Nivel")) datos.escenaActual = escena.name;
        Actualizar();
    }

    private void Actualizar() => EstadoCambiado?.Invoke(Vidas, Puntaje);

    public void PerderVidas(int cantidad)
    {
        if (cantidad <= 0 || Derrota || VidasIlimitadas) return;
        datos.vidas = Mathf.Max(0, Vidas - cantidad);
        Actualizar();
        if (Derrota) Time.timeScale = 0f;
    }

    public void SumarPuntos(int cantidad)
    {
        if (cantidad <= 0 || Derrota) return;
        datos.puntaje += cantidad;
        Actualizar();
    }

    public void NuevaPartida()
    {
        datos = new DatosPartida();
        Time.timeScale = 1f;
        Actualizar();
    }

    public void Guardar()
    {
        if (!Derrota) SistemaGuardado.Guardar(datos);
    }

    public bool Continuar()
    {
        var guardada = SistemaGuardado.Cargar();
        if (guardada == null || guardada.vidas <= 0 ||
            string.IsNullOrEmpty(guardada.escenaActual) ||
            !Application.CanStreamedLevelBeLoaded(guardada.escenaActual)) return false;
        datos = guardada;
        Time.timeScale = 1f;
        Actualizar();
        SceneManager.LoadScene(datos.escenaActual);
        return true;
    }

    private void Update()
    {
        if (Derrota)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                datos.vidas = new DatosPartida().vidas;
                Time.timeScale = 1f;
                Actualizar();
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            return;
        }
        if (SceneManager.GetActiveScene().name.StartsWith("Nivel"))
            datos.tiempoJugado += Time.deltaTime;
    }
}
