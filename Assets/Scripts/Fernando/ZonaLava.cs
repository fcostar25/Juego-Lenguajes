using UnityEngine;

// Zona de lava del Nivel 3: quita un corazon y devuelve al jugador al ultimo suelo firme. Autor: Fernando Costa.
[RequireComponent(typeof(Collider2D))]
public class ZonaLava : MonoBehaviour
{
    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (otro.TryGetComponent<Jugador>(out var jugador)) jugador.CaerEnLava();
    }
}
