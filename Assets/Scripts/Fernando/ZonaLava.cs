using UnityEngine;
using UnityEngine.SceneManagement;

// Zona de lava del Nivel 3: si el jugador cae, pierde y el nivel se reinicia. Autor: Fernando Costa.
[RequireComponent(typeof(Collider2D))]
public class ZonaLava : MonoBehaviour
{
    [SerializeField] private float esperaAntesDeReiniciar = 0.5f;

    private bool activada;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (activada || !otro.CompareTag("Player")) return;
        Jugador jugador = otro.GetComponentInParent<Jugador>();
        if (jugador == null || !jugador.CaerEnLava()) return;
        activada = true;
        Debug.Log("El jugador cayo a la lava");
        Invoke(nameof(Reiniciar), esperaAntesDeReiniciar);
    }

    private void Reiniciar()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
