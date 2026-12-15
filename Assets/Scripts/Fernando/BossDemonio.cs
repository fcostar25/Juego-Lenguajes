using System.Collections;
using JuegoLenguajes.Comun;
using JuegoLenguajes.Cueva;
using UnityEngine;

// Boss del Nivel 3. Autor: Fernando Costa.
// Cada ataque se anuncia y deja un respiro para castigarlo: tajo de frente, geiseres de lava
// y, desde media vida, ademas olas de fuego.
public class BossDemonio : Enemigo
{
    [SerializeField] private int danio = 3;
    [SerializeField] private float multiplicadorFuria = 1.4f;
    [SerializeField] private Vector2 zonaTajo = new Vector2(4f, 2.6f);
    [SerializeField] private float alcanceTajo = 2.6f;
    [SerializeField] private Rect arena = new Rect(17f, -2.1f, 32f, 8f);
    [SerializeField] private Geiser prefabGeiser;
    [SerializeField] private OndaGuadana prefabOnda;
    [SerializeField] private AudioClip sonidoAviso, sonidoTajo, sonidoRugido;

    private enum Pose { Reposo, Caminar, Preparar, Golpear, Canalizar }

    public bool Despierto { get; private set; }
    public event System.Action AlMorir;

    private bool enfurecido;
    private int ataques;
    private float velocidadBase;
    private CuadrosDemonio cuadros;
    private Pose pose;
    private float inicioPose, duracionPose = 1f, inicioGolpe = -10f, inicioMuerte;

    protected override void Awake()
    {
        base.Awake();
        velocidadBase = velocidad;
    }

    protected override void Start()
    {
        base.Start();
        cuadros = Resources.Load<CuadrosDemonio>("CuadrosBoss");
        if (cuadros == null) Debug.LogError("Faltan los cuadros del jefe", this);
    }

    // No usa la maquina de estados de los enemigos comunes: su pelea es una corrutina.
    protected override void Update() { }
    protected override void Patrullar() { }
    protected override void Atacar() { }

    public void Despertar()
    {
        if (Despierto || EstaMuerto) return;
        Despierto = true;
        Sonido.Reproducir(sonidoRugido, 0.9f);
        CamaraSeguimiento.Sacudir(0.2f, 0.6f);
        StartCoroutine(Pelear());
    }

    public override void Reiniciar()
    {
        if (EstaMuerto) return;             // vencido se queda vencido
        base.Reiniciar();
        Despierto = enfurecido = false;
        velocidad = velocidadBase;
        ataques = 0;
        rb.linearVelocity = Vector2.zero;
        Poner(Pose.Reposo);
    }

    private IEnumerator Pelear()
    {
        yield return new WaitForSeconds(1.3f);
        while (true)
        {
            // Se acerca caminando; si no te alcanza en un rato, ataca a distancia.
            float limite = Time.time + (enfurecido ? 1.5f : 2.2f);
            while (Mathf.Abs(Separacion) > alcanceTajo && Time.time < limite)
            {
                MoverHacia(jugador.position.x);
                Poner(Pose.Caminar);
                yield return null;
            }
            rb.linearVelocity = Vector2.zero;

            ataques++;
            bool cerca = Mathf.Abs(Separacion) <= alcanceTajo + 0.4f;
            if (cerca && ataques % 4 != 0) yield return Tajo();
            else yield return Geiseres();

            Poner(Pose.Reposo);             // aqui es donde se le pega
            yield return new WaitForSeconds(enfurecido ? 0.75f : 1.1f);
        }
    }

    private float Separacion => jugador.position.x - transform.position.x;

    private IEnumerator Tajo()
    {
        float lado = Mathf.Sign(Separacion);
        Poner(Pose.Preparar, enfurecido ? 0.5f : 0.65f, lado);
        Sonido.Reproducir(sonidoAviso, 0.6f);
        yield return new WaitForSeconds(duracionPose);

        Poner(Pose.Golpear, 0.3f, lado);
        Sonido.Reproducir(sonidoTajo, 0.9f);
        CamaraSeguimiento.Sacudir(0.18f, 0.2f);
        Vector2 centro = new Vector2(transform.position.x + lado * (zonaTajo.x * 0.5f - 0.8f), arena.yMin + zonaTajo.y * 0.5f);
        if (Physics2D.OverlapBox(centro, zonaTajo, 0f, 1 << 7)) DaniarJugador(danio);
        if (enfurecido && prefabOnda != null)
        {
            var onda = Instantiate(prefabOnda, new Vector3(transform.position.x + lado * 2f, arena.yMin + 0.75f), Quaternion.identity);
            onda.GetComponent<SpriteRenderer>().color = new Color(1f, 0.55f, 0.25f);
            onda.Lanzar((int)lado, 9f);
        }
        yield return new WaitForSeconds(0.35f);
    }

    private IEnumerator Geiseres()
    {
        Poner(Pose.Canalizar, 0.6f);
        Sonido.Reproducir(sonidoRugido, 0.6f);
        int cuantos = enfurecido ? 5 : 3;
        // El primero sale bajo tus pies y los demas dejan huecos a los lados.
        float centro = jugador.position.x;
        for (int i = 0; i < cuantos; i++)
        {
            float x = centro + (i + 1) / 2 * (i % 2 == 0 ? 1 : -1) * 3.4f;
            if (x > arena.xMin + 0.6f && x < arena.xMax - 0.6f)
                Instantiate(prefabGeiser, new Vector3(x, arena.yMin), Quaternion.identity);
            yield return new WaitForSeconds(0.12f);
        }
        yield return new WaitForSeconds(0.7f);
    }

    public override void RecibirDanio(int cantidad)
    {
        if (EstaMuerto || !Despierto) return;
        inicioGolpe = Time.time;
        base.RecibirDanio(cantidad);
        if (enfurecido || EstaMuerto || Vida > VidaMaxima / 2) return;
        enfurecido = true;
        velocidad = velocidadBase * multiplicadorFuria;
        Sonido.Reproducir(sonidoRugido, 1f);
        CamaraSeguimiento.Sacudir(0.3f, 0.5f);
    }

    protected override void Morir()
    {
        StopAllCoroutines();
        sprite.color = Color.white;
        GameManager.Instancia.SumarPuntos(1000);
        inicioMuerte = Time.time;
        base.Morir();
        AlMorir?.Invoke();
    }

    private void Poner(Pose nueva, float duracion = 1f, float lado = 0f)
    {
        if (pose != nueva) inicioPose = Time.time;
        pose = nueva;
        duracionPose = duracion;
        // Los dibujos originales miran hacia la izquierda.
        float mirar = lado != 0f ? lado : jugador != null ? Separacion : -1f;
        sprite.flipX = mirar > 0f;
    }

    private void LateUpdate()
    {
        if (cuadros == null) return;
        float t = Time.time - inicioPose;
        if (EstaMuerto) { Mostrar(cuadros.muerte, (Time.time - inicioMuerte) * 24f); return; }
        if (pose == Pose.Caminar && Despierto) sprite.flipX = rb.linearVelocity.x > 0f;
        switch (pose)
        {
            case Pose.Caminar: Mostrar(cuadros.caminar, Time.time * 14f, true); break;
            case Pose.Preparar: Mostrar(cuadros.ataque, Mathf.Min(8.5f, t / duracionPose * 9f)); break;
            case Pose.Golpear: Mostrar(cuadros.ataque, 9f + t * 18f); break;
            case Pose.Canalizar: Mostrar(cuadros.golpe, t * 10f, true); break;
            default: Mostrar(cuadros.reposo, Time.time * 8f, true); break;
        }
        // Blanco al recibir, naranja al preparar el golpe, rojizo cuando esta furioso.
        Color color = enfurecido ? new Color(1f, 0.78f, 0.72f) : Color.white;
        if (pose == Pose.Preparar) color = Color.Lerp(color, new Color(1f, 0.55f, 0.2f), Mathf.PingPong(t * 6f, 1f));
        if (Time.time - inicioGolpe < 0.1f) color = new Color(1f, 0.35f, 0.35f);
        sprite.color = color;
    }

    private void Mostrar(Sprite[] serie, float cuadro, bool repetir = false)
    {
        if (serie == null || serie.Length == 0) return;
        int indice = Mathf.FloorToInt(cuadro);
        sprite.sprite = serie[repetir ? indice % serie.Length : Mathf.Min(indice, serie.Length - 1)];
    }
}
