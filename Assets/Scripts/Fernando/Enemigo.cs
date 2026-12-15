using System.Collections;
using System.Linq;
using JuegoLenguajes.Comun;
using JuegoLenguajes.Cueva;
using UnityEngine;

// Clase base de los enemigos del Nivel 3: vida, maquina de estados y parpadeo de dano. Autor: Fernando Costa.
[RequireComponent(typeof(Rigidbody2D))]
public abstract class Enemigo : MonoBehaviour, IDanable, IReiniciable
{
    protected enum Estado { Patrullar, Perseguir, Atacar, Muerto }

    [SerializeField] private int vidaMaxima = 3;
    [SerializeField] protected float velocidad = 2f;
    [SerializeField] protected float rangoVision = 5f;
    [SerializeField] protected float rangoAtaque = 1f;
    [SerializeField] private float tiempoEntreAtaques = 1f;

    protected Rigidbody2D rb;
    protected SpriteRenderer sprite;
    protected Animator animator;
    protected Transform jugador;
    protected Estado estado = Estado.Patrullar;

    private int vida;
    private float proximoAtaque;
    private Vector3 posicionInicial;

    public int VidaMaxima => vidaMaxima;

    // Propiedad validada: la vida siempre queda entre 0 y vidaMaxima.
    public int Vida
    {
        get => vida;
        private set => vida = Mathf.Clamp(value, 0, vidaMaxima);
    }

    public bool EstaMuerto => estado == Estado.Muerto;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        Vida = vidaMaxima;
        posicionInicial = transform.position;
    }

    // Entrada comun: la espada y las flechas del caballero (dano 2) quitan 1 punto por golpe.
    bool IDanable.RecibirDano(int cantidad, Vector2 origen)
    {
        if (EstaMuerto) return false;
        RecibirDanio(Mathf.Max(1, cantidad / 2));
        return true;
    }

    // Cuando el jugador muere y vuelve al altar, los enemigos tambien vuelven.
    public virtual void Reiniciar()
    {
        CancelInvoke();
        StopAllCoroutines();
        gameObject.SetActive(true);
        transform.position = posicionInicial;
        sprite.color = Color.white;
        estado = Estado.Patrullar;
        Vida = vidaMaxima;
    }

    protected virtual void Start()
    {
        GameObject objeto = GameObject.FindGameObjectWithTag("Player");
        if (objeto != null) jugador = objeto.transform;
    }

    protected virtual void Update()
    {
        if (EstaMuerto || jugador == null) return;

        float distancia = DistanciaAlJugador();

        switch (estado)
        {
            case Estado.Patrullar:
                Patrullar();
                if (distancia < rangoVision) estado = Estado.Perseguir;
                break;

            case Estado.Perseguir:
                MoverHacia(jugador.position.x);
                if (distancia <= rangoAtaque) estado = Estado.Atacar;
                else if (distancia > rangoVision * 1.5f) estado = Estado.Patrullar;
                break;

            case Estado.Atacar:
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (Time.time >= proximoAtaque)
                {
                    proximoAtaque = Time.time + tiempoEntreAtaques;
                    ActivarAnimacion("Atacar");
                    Atacar();
                }
                if (distancia > rangoAtaque) estado = Estado.Perseguir;
                break;
        }

        if (TieneParametro("Velocidad"))
            animator.SetFloat("Velocidad", Mathf.Abs(rb.linearVelocity.x));
    }

    protected virtual float DistanciaAlJugador()
    {
        return Vector2.Distance(transform.position, jugador.position);
    }

    // Cada subclase decide como patrulla y como ataca.
    protected abstract void Patrullar();
    protected abstract void Atacar();

    protected void MoverHacia(float destinoX)
    {
        float direccion = Mathf.Sign(destinoX - transform.position.x);
        rb.linearVelocity = new Vector2(HaySuelo(direccion) ? direccion * velocidad : 0f, rb.linearVelocity.y);
        sprite.flipX = direccion < 0f;
    }

    // No camina hacia la lava.
    protected bool HaySuelo(float direccion)
    {
        Vector2 pie = (Vector2)transform.position + Vector2.right * direccion * 0.7f;
        return Physics2D.Raycast(pie, Vector2.down, 4f, 1 << 6);
    }

    protected void DaniarJugador(int danio)
    {
        Jugador objetivo = jugador.GetComponent<Jugador>();
        if (objetivo != null) objetivo.RecibirGolpe(danio, transform.position);
    }

    public virtual void RecibirDanio(int cantidad)
    {
        if (EstaMuerto) return;
        Vida -= cantidad;
        StartCoroutine(Parpadear());
        if (Vida == 0) Morir();
    }

    protected virtual void Morir()
    {
        estado = Estado.Muerto;
        rb.linearVelocity = Vector2.zero;
        ActivarAnimacion("Morir");
        Invoke(nameof(Ocultar), 1f);
    }

    private void Ocultar() => gameObject.SetActive(false);

    private IEnumerator Parpadear()
    {
        for (int i = 0; i < 3; i++)
        {
            sprite.color = Color.red;
            yield return new WaitForSeconds(0.1f);
            sprite.color = Color.white;
            yield return new WaitForSeconds(0.1f);
        }
    }

    protected void ActivarAnimacion(string trigger)
    {
        if (TieneParametro(trigger)) animator.SetTrigger(trigger);
    }

    private bool TieneParametro(string nombre)
    {
        return animator != null && animator.parameters.Any(p => p.name == nombre);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, rangoVision);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, rangoAtaque);
    }
}
