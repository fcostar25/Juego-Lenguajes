using JuegoLenguajes.Comun;
using JuegoLenguajes.Cueva;
using UnityEngine;

// Columna de lava: avisa con un burbujeo, sube y quema. Sirve suelta (periodica) o lanzada por el jefe.
public class Geiser : MonoBehaviour
{
    [SerializeField] private SpriteRenderer columna, aviso;
    [SerializeField] private Sprite[] cuadros;
    [SerializeField] private AudioClip sonido;
    [SerializeField] private float espera = 1.7f, avisar = 0.8f, activo = 1.1f, desfase;
    [Tooltip("Sobre la lava: quemarse devuelve al ultimo suelo firme.")]
    [SerializeField] private bool esPeligro = true;
    [SerializeField] private bool unaSolaVez;

    private const float Subida = 0.16f;
    private float inicio;
    private int vuelta = -1;

    private void Awake() => inicio = Time.time - desfase;

    private void Update()
    {
        float ciclo = espera + avisar + activo, total = Time.time - inicio;
        if (unaSolaVez && total >= ciclo) { Destroy(gameObject); return; }
        float t = total % ciclo;

        bool avisando = t >= espera && t < espera + avisar;
        aviso.enabled = avisando;
        if (avisando)
        {
            float p = (t - espera) / avisar;
            aviso.color = new Color(1f, 0.5f + 0.4f * p, 0.2f, 0.35f + 0.5f * Mathf.PingPong(t * 7f, 1f));
            aviso.transform.localScale = new Vector3(2f, 0.25f + 0.45f * p, 1f);
        }

        float a = t - espera - avisar;
        float altura = a < 0f ? 0f : Mathf.Clamp01(Mathf.Min(a / Subida, (activo - a) / Subida));
        columna.enabled = altura > 0f;
        columna.transform.localScale = new Vector3(0.75f + 0.25f * altura, altura, 1f);
        columna.sprite = cuadros[(int)(Time.time * 14f) % cuadros.Length];
        if (a < 0f) return;

        int actual = (int)(total / ciclo);
        if (actual != vuelta)
        {
            vuelta = actual;
            if (Cerca()) Sonido.Reproducir(sonido, 0.5f);
        }
        if (altura > 0.6f) Quemar();
    }

    private bool Cerca() => JugadorVida.Actual != null && Mathf.Abs(JugadorVida.Actual.transform.position.x - transform.position.x) < 11f;

    private void Quemar()
    {
        Vector2 centro = columna.transform.position + Vector3.up * 3f;
        var golpe = Physics2D.OverlapBox(centro, new Vector2(1.2f, 5.8f), 0f, 1 << 7);
        if (golpe == null || !golpe.TryGetComponent(out JugadorVida vida) || vida.Invulnerable) return;
        if (esPeligro) vida.DanoDePeligro(1);
        else vida.RecibirDano(1, transform.position);
    }
}
