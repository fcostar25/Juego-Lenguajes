using UnityEngine;

// Enemigo comun del Nivel 3: patrulla de lado a lado y golpea cuerpo a cuerpo. Autor: Fernando Costa.
public class Demonio : Enemigo
{
    [SerializeField] private float distanciaPatrulla = 3f;
    [SerializeField] private int danio = 1;

    private float origenX;
    private int sentido = 1;

    protected override void Start()
    {
        base.Start();
        origenX = transform.position.x;
    }

    protected override void Patrullar()
    {
        float limite = origenX + distanciaPatrulla * sentido;
        MoverHacia(limite);
        if (Mathf.Abs(transform.position.x - limite) < 0.1f) sentido *= -1;
    }

    protected override void Atacar()
    {
        DaniarJugador(danio);
    }
}
