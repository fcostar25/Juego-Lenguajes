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

    protected override void Start()
    {
        base.Start();
        vidaInicial = Vida;
    }

    // El boss no patrulla: se queda quieto hasta que ve al jugador.
    protected override void Patrullar()
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    protected override void Atacar()
    {
        DaniarJugador(danio);
    }

    public override void RecibirDanio(int cantidad)
    {
        base.RecibirDanio(cantidad);
        if (!enfurecido && Vida <= vidaInicial / 2)
        {
            enfurecido = true;
            velocidad *= multiplicadorFuria;
        }
    }

    protected override void Morir()
    {
        base.Morir();
        Invoke(nameof(TerminarNivel), 0.9f);
    }

    private void TerminarNivel()
    {
        SceneManager.LoadScene(escenaSiguiente);
    }
}
