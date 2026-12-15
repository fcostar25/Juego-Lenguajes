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

    private void Update()
    {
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
