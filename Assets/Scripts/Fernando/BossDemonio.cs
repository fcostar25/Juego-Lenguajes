using UnityEngine;
using UnityEngine.SceneManagement;

// Boss del Nivel 3: espera al jugador, se enfurece a media vida y al morir termina el nivel. Autor: Fernando Costa.
public class BossDemonio : Enemigo
{
    [SerializeField] private int danio = 2;
    [SerializeField] private float multiplicadorFuria = 1.5f;
    [SerializeField] private string escenaSiguiente = "EscenaFinal";

    private int vidaInicial;
    private bool enfurecido;

    private Collider2D cuerpo, objetivo;
    private CuadrosDemonio cuadros;
    private float inicioAtaque = -10f, inicioGolpe = -10f, inicioMuerte;

    protected override void Start()
    {
        base.Start();
        vidaInicial = Vida;
        cuerpo = GetComponent<Collider2D>();
        if (jugador != null) objetivo = jugador.GetComponent<Collider2D>();
        cuadros = Resources.Load<CuadrosDemonio>("CuadrosBoss");
        if (cuadros == null) Debug.LogError("Faltan los cuadros del jefe", this);
    }

    protected override float DistanciaAlJugador()
    {
        if (cuerpo == null || objetivo == null) return base.DistanciaAlJugador();
        return Mathf.Max(0f, cuerpo.Distance(objetivo).distance);
    }

    private void LateUpdate()
    {
        if (cuadros == null) return;
        // Los dibujos originales miran hacia la izquierda.
        if (!EstaMuerto && jugador != null && Time.time - inicioAtaque >= 0.75f)
            sprite.flipX = jugador.position.x > transform.position.x;

        if (EstaMuerto) Mostrar(cuadros.muerte, Time.time - inicioMuerte, 26f);
        else if (Time.time - inicioGolpe < 0.2f) Mostrar(cuadros.golpe, Time.time - inicioGolpe, 25f);
        else if (Time.time - inicioAtaque < 0.75f) Mostrar(cuadros.ataque, Time.time - inicioAtaque, 20f);
        else if (Mathf.Abs(rb.linearVelocity.x) > 0.01f) Mostrar(cuadros.caminar, Time.time, 14f, true);
        else Mostrar(cuadros.reposo, Time.time, 8f, true);
    }

    private void Mostrar(Sprite[] serie, float tiempo, float fps, bool repetir = false)
    {
        if (serie == null || serie.Length == 0) return;
        int indice = Mathf.FloorToInt(tiempo * fps);
        sprite.sprite = serie[repetir ? indice % serie.Length : Mathf.Min(indice, serie.Length - 1)];
    }

    // El boss no patrulla: se queda quieto hasta que ve al jugador.
    protected override void Patrullar()
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    protected override void Atacar()
    {
        inicioAtaque = Time.time;
        sprite.flipX = jugador.position.x > transform.position.x;
        Invoke(nameof(Impactar), 0.5f);
    }

    private void Impactar()
    {
        var partida = GameManager.Instancia;
        if (EstaMuerto || jugador == null || partida.Derrota || DistanciaAlJugador() > rangoAtaque) return;
        DaniarJugador(danio);
        if (partida.Derrota && jugador.TryGetComponent<Jugador>(out var heroe) && heroe.HayCorona)
            partida.GetComponent<HUDPartida>().MostrarPistaJefe(true);
    }

    public override void RecibirDanio(int cantidad)
    {
        if (EstaMuerto) return;
        // Si se quita la corona de la escena, el nivel sigue siendo jugable.
        if (jugador != null && jugador.TryGetComponent<Jugador>(out var heroe)
            && heroe.HayCorona && !GameManager.Instancia.VidasIlimitadas)
        {
            GameManager.Instancia.GetComponent<HUDPartida>().MostrarPistaJefe();
            return;
        }
        inicioGolpe = Time.time;
        base.RecibirDanio(cantidad);
        if (!enfurecido && Vida <= vidaInicial / 2)
        {
            enfurecido = true;
            velocidad *= multiplicadorFuria;
        }
    }

    protected override void Morir()
    {
        GameManager.Instancia.SumarPuntos(1000);
        inicioMuerte = Time.time;
        CancelInvoke(nameof(Impactar));
        base.Morir();
        Invoke(nameof(TerminarNivel), 0.9f);
    }

    private void TerminarNivel()
    {
        SceneManager.LoadScene(escenaSiguiente);
    }
}
