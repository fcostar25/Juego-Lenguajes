using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;

public class PantallaFinal : MonoBehaviour
{
    private ArteFinal arte;
    private bool menu, creditos;
    private string tiempo, objetos, puntaje;
    private static readonly Color oro = new Color(1f, .76f, .32f);
    private static readonly Color crema = new Color(1f, .93f, .79f);
    private static readonly Color panel = new Color(.09f, .045f, .075f, .96f);

    private void Start()
    {
        menu = gameObject.scene.name == "MenuPrincipal";
        arte = Resources.Load<ArteFinal>("ArteFinal");
        var partida = GameManager.Instancia;
        int segundos = Mathf.FloorToInt(partida.TiempoJugado);
        tiempo = $"{segundos / 60:00}:{segundos % 60:00}";
        puntaje = partida.Puntaje.ToString();
        objetos = partida.Objetos == null ? "" : string.Join(" · ", partida.Objetos
            .Where(x => !string.IsNullOrWhiteSpace(x)).Distinct()
            .Select(x => x == "corona_nivel3" ? "Corona de la caverna" : x.Replace('_', ' ')));
        if (objetos.Length == 0) objetos = "Ninguno";
    }

    private static void Fondo(Rect zona, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(zona, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private static void Texto(Rect zona, string texto, int tam, Color color, bool negrita = false)
    {
        var estilo = new GUIStyle(GUI.skin.label) {
            alignment = TextAnchor.MiddleCenter, fontSize = tam, wordWrap = true,
            fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal
        };
        estilo.normal.textColor = estilo.hover.textColor = color;
        GUI.Label(zona, texto, estilo);
    }

    private static bool Boton(Rect zona, string nombre, bool principal = false)
    {
        bool encima = zona.Contains(Event.current.mousePosition);
        Fondo(zona, encima ? crema : oro);
        if (!principal) Fondo(new Rect(zona.x+2,zona.y+2,zona.width-4,zona.height-4),panel);
        Texto(zona,nombre,19,principal ? panel : (encima ? crema : oro),true);
        return GUI.Button(zona,GUIContent.none,GUIStyle.none);
    }

    private void OnGUI()
    {
        var pantalla = new Rect(0,0,Screen.width,Screen.height);
        Fondo(pantalla,panel);
        if (arte != null)
            foreach (var capa in new [] {arte.fondo, arte.lava, arte.roca})
                if (capa != null) GUI.DrawTexture(pantalla,capa,ScaleMode.ScaleAndCrop);
        Fondo(pantalla,new Color(.04f,.01f,.05f,.48f));
        Matrix4x4 anterior = GUI.matrix;
        float escala = Mathf.Min(Screen.width/880f,Screen.height/600f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-880*escala)/2,
            (Screen.height-600*escala)/2,0),Quaternion.identity,new Vector3(escala,escala,1));
        Fondo(new Rect(91,30,698,540),panel);
        Fondo(new Rect(91,30,698,3),oro);
        Fondo(new Rect(91,567,698,3),oro);
        if (creditos) Creditos();
        else
        {
            if (arte != null && arte.corona != null)
                GUI.DrawTexture(new Rect(400,47,80,80),arte.corona,ScaleMode.ScaleToFit);
            Texto(new Rect(100,132,680,60),menu ? "Menú principal" : "¡Victoria!",49,crema,true);
            if (menu)
            {
                if (Boton(new Rect(250,240,380,60),"Jugar",true))
                {
                    GameManager.Instancia.NuevaPartida();
                    SceneManager.LoadScene("Nivel1");
                }
                if (Boton(new Rect(250,318,380,60),"Créditos")) creditos = true;
                if (Boton(new Rect(250,396,380,60),"Salir")) Application.Quit();
            }
            else
            {
                Texto(new Rect(100,195,680,34),"Has derrotado al demonio de la caverna",21,oro);
                Fondo(new Rect(155,249,570,1),oro);
                Texto(new Rect(155,266,285,30),"PUNTAJE",16,oro,true);
                Texto(new Rect(440,266,285,30),"TIEMPO DE JUEGO",16,oro,true);
                Texto(new Rect(155,295,285,55),puntaje,37,crema,true);
                Texto(new Rect(440,295,285,55),tiempo,37,crema,true);
                Texto(new Rect(155,365,570,26),"OBJETOS RECOGIDOS",16,oro,true);
                Texto(new Rect(130,391,620,56),objetos,21,crema);
                if (Boton(new Rect(155,478,278,56),"Volver al menú",true))
                    SceneManager.LoadScene("MenuPrincipal");
                if (Boton(new Rect(447,478,278,56),"Créditos")) creditos = true;
            }
        }
        GUI.matrix = anterior;
    }

    private void Creditos()
    {
        Texto(new Rect(100,60,680,62),"Créditos",42,crema,true);
        Texto(new Rect(100,143,680,28),"EQUIPO",16,oro,true);
        Texto(new Rect(100,175,680,40),"David Motoche   ·   Jorge Medina   ·   Fernando Costa",22,crema,true);
        Fondo(new Rect(155,238,570,1),oro);
        Texto(new Rect(100,254,680,28),"ARTE Y ANIMACIÓN",16,oro,true);
        string[] obras = { "Tiny RPG Character Asset Pack 01 y 02   ·   Zerie",
            "Boss: Demon Slime   ·   chierit", "Pyrereach — Free Demo   ·   PixLog",
            "Lava Cave Backgrounds   ·   Myaumya" };
        for (int i=0;i<obras.Length;i++) Texto(new Rect(110,295+38*i,660,36),obras[i],20,crema);
        if (Boton(new Rect(250,478,380,56), menu ? "Volver al menú" : "Volver al resumen",true))
            creditos = false;
    }
}
