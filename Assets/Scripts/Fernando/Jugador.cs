using UnityEngine;
using UnityEngine.InputSystem;

// Movimiento y salto del soldado en el Nivel 3 (lava). Autor: Fernando Costa.
[RequireComponent(typeof(Rigidbody2D))]
public class Jugador : MonoBehaviour
{
    [SerializeField] private float velocidad = 5f;
    [SerializeField] private float fuerzaSalto = 10f;
    [SerializeField] private Transform detectorSuelo;
    [SerializeField] private float radioDetector = 0.2f;
    [SerializeField] private LayerMask capaSuelo;
    [SerializeField] private float alcanceAtaque = 1f;
    [SerializeField] private int danioAtaque = 1;
    [SerializeField] private float fuerzaRetroceso = 6f;

    private Rigidbody2D rb;
    private SpriteRenderer sprite;
    private Animator animator;
    private float direccion;

    // Propiedad con validacion: la velocidad nunca puede ser negativa.
    public float Velocidad
    {
        get => velocidad;
        set => velocidad = Mathf.Max(0f, value);
    }

    public bool EnSuelo { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
    }

    public bool HayCorona { get; private set; }

    private void Start()
    {
        HayCorona = Corona.PrepararNivel();
    }

    private void Update()
    {
        if (enLava || GameManager.Instancia.Derrota) return;
        var teclado = Keyboard.current;
        if (teclado == null) return;

        direccion = 0f;
        if (teclado.aKey.isPressed || teclado.leftArrowKey.isPressed) direccion = -1f;
        if (teclado.dKey.isPressed || teclado.rightArrowKey.isPressed) direccion = 1f;

        if (direccion != 0f) sprite.flipX = direccion < 0f;

        EnSuelo = Physics2D.OverlapCircle(detectorSuelo.position, radioDetector, capaSuelo);

        if (teclado.spaceKey.wasPressedThisFrame && EnSuelo)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, fuerzaSalto);

        animator.SetFloat("Velocidad", Mathf.Abs(rb.linearVelocity.x));

        if (teclado.jKey.wasPressedThisFrame) Atacar();
    }

    private void Atacar()
    {
        Vector2 frente = (Vector2)transform.position + (sprite.flipX ? Vector2.left : Vector2.right) * alcanceAtaque;
        foreach (Collider2D golpeado in Physics2D.OverlapCircleAll(frente, alcanceAtaque * 0.5f))
        {
            Enemigo enemigo = golpeado.GetComponent<Enemigo>();
            if (enemigo != null) enemigo.RecibirDanio(danioAtaque);
        }
    }

    private float inmuneHasta;
    private bool enLava;

    public bool CaerEnLava()
    {
        if (enLava || GameManager.Instancia.Derrota) return false;
        enLava = true;
        GameManager.Instancia.PerderVidas(1);
        return !GameManager.Instancia.Derrota;
    }

    public void RecibirGolpe(int danio, Vector2 origen)
    {
        if (enLava || GameManager.Instancia.Derrota || Time.time < inmuneHasta || danio <= 0) return;
        inmuneHasta = Time.time + 1f;
        GameManager.Instancia.PerderVidas(danio);
        float lado = Mathf.Sign(transform.position.x - origen.x);
        rb.linearVelocity = new Vector2(lado * fuerzaRetroceso, fuerzaRetroceso * 0.5f);
        Debug.Log($"Jugador recibio {danio} de danio");
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(direccion * velocidad, rb.linearVelocity.y);
    }

    private void OnDrawGizmosSelected()
    {
        if (detectorSuelo == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(detectorSuelo.position, radioDetector);
    }
}
