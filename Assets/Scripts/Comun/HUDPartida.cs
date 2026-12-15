using UnityEngine;
using UnityEngine.SceneManagement;

public class HUDPartida : MonoBehaviour
{
    private GameManager partida;
    private string contador;

    private void OnEnable()
    {
        partida = GetComponent<GameManager>();
        partida.EstadoCambiado += Mostrar;
        Mostrar(partida.Vidas, partida.Puntaje);
    }

    private void OnDisable()
    {
        if (partida != null) partida.EstadoCambiado -= Mostrar;
    }

    private void Mostrar(int vidas, int puntos)
    {
        string total = partida.VidasIlimitadas ? "∞" : vidas.ToString();
        if (!partida.Derrota) derrotaPorJefe = false;
        pistaHasta = 0f;
        contador = $"VIDAS   {total}     |     PUNTOS   {puntos}";
    }

    private float pistaHasta;
    private bool derrotaPorJefe;

    public void MostrarPistaJefe(bool derrota = false)
    {
        derrotaPorJefe = derrota;
        pistaHasta = Time.unscaledTime + 1f;
    }

    private void OnGUI()
    {
        if (!SceneManager.GetActiveScene().name.StartsWith("Nivel")) return;
        float escala = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        int fuente = Mathf.Max(10, Mathf.RoundToInt(18 * escala));
        var estilo = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.MiddleCenter, fontSize = fuente, fontStyle = FontStyle.Bold
        };
        estilo.normal.textColor = new Color(1f, 0.91f, 0.72f);
        GUI.Box(new Rect(12*escala, 12*escala, 16*fuente, 2.3f*fuente), contador, estilo);
        bool pista = !partida.VidasIlimitadas && SceneManager.GetActiveScene().name == "Nivel3"
            && (partida.Derrota ? derrotaPorJefe : Time.unscaledTime < pistaHasta);
        if (!partida.Derrota && !pista) return;
        if (partida.Derrota)
        {
            GUI.color = new Color(0, 0, 0, 0.7f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        if (pista)
        {
            estilo.fontSize = Mathf.RoundToInt(fuente * 1.65f);
            estilo.wordWrap = true;
            estilo.normal.textColor = new Color(1f, 0.83f, 0.36f);
            GUI.Box(new Rect(0, Screen.height/2f - 2*fuente, Screen.width, 4*fuente),
                    "El poder que buscas quedó atrás", estilo);
            if (partida.Derrota)
            {
                estilo.fontSize = fuente;
                GUI.Box(new Rect(0, Screen.height/2f + 2*fuente, Screen.width, 2*fuente),
                    "SIN VIDAS    ·    Pulsa R para reintentar", estilo);
            }
            return;
        }
        GUI.Box(new Rect(0, Screen.height/2f - 2*fuente, Screen.width, 4*fuente),
                "SIN VIDAS\nPulsa R para reintentar", estilo);
    }
}
