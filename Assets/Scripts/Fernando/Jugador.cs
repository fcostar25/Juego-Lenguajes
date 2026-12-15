using JuegoLenguajes.Comun;
using UnityEngine;

// Puente entre el Nivel 3 y el caballero comun (Scripts/Comun/Jugador), que es quien se mueve,
// ataca y lleva la vida. Los enemigos de este nivel le hablan a traves de este componente.
[RequireComponent(typeof(JugadorVida))]
public class Jugador : MonoBehaviour
{
    private JugadorVida vida;

    // True si el nivel tiene corona: sin ella la guarida del jefe sigue cerrada.
    public bool HayCorona { get; private set; }

    private void Awake() => vida = GetComponent<JugadorVida>();
    private void Start() => HayCorona = Corona.PrepararNivel();

    // El dano se cuenta en medios corazones (2 = un corazon).
    public void RecibirGolpe(int danio, Vector2 origen) => vida.RecibirMedios(danio, origen);

    public void CaerEnLava() => vida.DanoDePeligro(1);
}
