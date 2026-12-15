using UnityEngine;

// Enemigo comun del Nivel 3: patrulla de lado a lado y golpea cuerpo a cuerpo. Autor: Fernando Costa.
public class Demonio : Enemigo
{
    [SerializeField] private float distanciaPatrulla = 3f;
    [SerializeField] private int danio = 1;

    private float origenX;
    private int sentido = 1;

    private CuadrosDemonio cuadros;
    private Collider2D cuerpo, objetivo;
    private float inicioAtaque = -1f, inicioGolpe = -1f, inicioMuerte;
    private bool alterno, esBlood;
    private const float DuracionAtaque = 0.7f;

    protected override void Start()
    {
        base.Start();
        origenX = transform.position.x;
        cuerpo = GetComponent<Collider2D>();
        if (jugador != null) objetivo = jugador.GetComponent<Collider2D>();
        // El sprite de la escena identifica la variante antes de animarla.
        Sprite inicial = sprite.sprite;
        string identidad = inicial != null ? inicial.name : gameObject.name;
        esBlood = identidad.IndexOf("Blood", System.StringComparison.OrdinalIgnoreCase) >= 0;
        string recurso = "CuadrosDemonioNormal";
        if (esBlood)
            recurso = inicial != null && inicial.pixelsPerUnit > 64f
                ? "CuadrosBloodSinSombra" : "CuadrosBlood";
        cuadros = Resources.Load<CuadrosDemonio>(recurso);
        if (cuadros == null) Debug.LogError("Faltan los cuadros del demonio", this);
    }

    protected override float DistanciaAlJugador()
    {
        if (cuerpo == null || objetivo == null) return base.DistanciaAlJugador();
        return Mathf.Max(0f, cuerpo.Distance(objetivo).distance);
    }

    protected override void Patrullar()
    {
        float limite = origenX + distanciaPatrulla * sentido;
        MoverHacia(limite);
        if (Mathf.Abs(transform.position.x - limite) < 0.1f || !HaySuelo(sentido)) sentido *= -1;
    }

    protected override void Atacar()
    {
        if (jugador == null || DistanciaAlJugador() > rangoAtaque) return;
        inicioAtaque = Time.time;
        alterno = !alterno;
        sprite.flipX = jugador.position.x < transform.position.x;
        // Cada ataque hace contacto en un cuadro distinto.
        float contacto = esBlood ? (alterno ? 0.46f : 0.37f) : (alterno ? 0.32f : 0.42f);
        Invoke(nameof(Impactar), contacto);
    }

    private void Impactar()
    {
        if (!EstaMuerto && jugador != null && DistanciaAlJugador() <= rangoAtaque)
            DaniarJugador(danio);
    }

    public override void RecibirDanio(int cantidad)
    {
        if (EstaMuerto) return;
        inicioGolpe = Time.time;
        CancelInvoke(nameof(Impactar));
        inicioAtaque = -1f;
        base.RecibirDanio(cantidad);
    }

    protected override void Morir()
    {
        GameManager.Instancia.SumarPuntos(100);
        inicioMuerte = Time.time;
        CancelInvoke(nameof(Impactar));
        base.Morir();
    }

    public override void Reiniciar()
    {
        base.Reiniciar();
        inicioAtaque = inicioGolpe = -1f;
    }

    private void LateUpdate()
    {
        if (cuadros == null) return;
        if (EstaMuerto) Mostrar(cuadros.muerte, Time.time - inicioMuerte, 0.85f);
        else if (Time.time - inicioGolpe < 0.25f)
            Mostrar(cuadros.golpe, Time.time - inicioGolpe, 0.25f);
        else if (Time.time - inicioAtaque < DuracionAtaque)
            Mostrar(alterno ? cuadros.ataqueAlterno : cuadros.ataque, Time.time - inicioAtaque, DuracionAtaque);
        else if (Mathf.Abs(rb.linearVelocity.x) > 0.01f)
            Mostrar(cuadros.caminar, Time.time % 0.64f, 0.64f);
        else Mostrar(cuadros.reposo, Time.time % 0.75f, 0.75f);
    }

    private void Mostrar(Sprite[] serie, float tiempo, float duracion)
    {
        if (serie == null || serie.Length == 0) return;
        int indice = Mathf.FloorToInt(tiempo * serie.Length / duracion);
        sprite.sprite = serie[Mathf.Clamp(indice, 0, serie.Length - 1)];
    }
}
