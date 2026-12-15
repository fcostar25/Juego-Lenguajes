using UnityEngine;

[DisallowMultipleComponent]
public class Corona : MonoBehaviour
{
    // Solo se busca una vez, al iniciar el nivel. El nombre del objeto puede cambiar.
    public static bool PrepararNivel()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Nivel3") return false;
        bool encontrada = false;
        foreach (var imagen in Object.FindObjectsByType<SpriteRenderer>())
        {
            if (imagen.gameObject.scene.name != "Nivel3" || imagen.sprite == null) continue;
            string nombre = imagen.sprite.name;
            if (nombre != "pickups-60" && !nombre.StartsWith("pickups-60_")
                && !nombre.StartsWith("pickups-60-") && !imagen.TryGetComponent<Corona>(out _)) continue;
            encontrada = true;
            if (!imagen.TryGetComponent<Corona>(out var corona))
                corona = imagen.gameObject.AddComponent<Corona>();
            corona.Configurar(imagen);
        }
        return encontrada;
    }

    private void Configurar(SpriteRenderer imagen)
    {
        if (GameManager.Instancia.VidasIlimitadas)
        {
            gameObject.SetActive(false);
            return;
        }
        if (!TryGetComponent<BoxCollider2D>(out var caja))
        {
            caja = gameObject.AddComponent<BoxCollider2D>();
            caja.size = imagen.sprite.bounds.size;
            caja.offset = imagen.sprite.bounds.center;
        }
        caja.enabled = true;
        caja.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (otro.GetComponentInParent<Jugador>() == null) return;
        var partida = GameManager.Instancia;
        if (partida == null || partida.Derrota) return;
        partida.RecogerCorona();
        gameObject.SetActive(false);
    }
}
