using System.Linq;
using JuegoLenguajes.Comun;
using JuegoLenguajes.Cueva;
using JuegoLenguajes.Cueva.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Adapta la escena Nivel3 hecha a mano: caballero comun, camara, enemigos, geiseres y guarida del jefe.
// Se puede ejecutar las veces que haga falta: todo lo que agrega vive bajo el objeto "Mejoras".
public static class ConstructorNivel3
{
    const string Escena = "Assets/Scenes/Nivel3.unity";
    const string Prefabs = "Assets/Prefabs/Fernando/";
    const string Lava = "Assets/Sprites/David/Lava/";
    const float Suelo = -2.1f;

    [MenuItem("Fernando/Adaptar Nivel3")]
    public static void Construir()
    {
        var escena = EditorSceneManager.OpenScene(Escena);
        ConstructorCueva.Preparar();

        // Los enemigos originales se conservan: salen de "Mejoras" antes de borrarla.
        GameObject Buscar(string nombre) => escena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
            .Where(t => t.name == nombre).Select(t => t.gameObject).FirstOrDefault();
        var demonio = Buscar("Demon_A_Idle_0");
        var blood = Buscar("Blood Monster_A_Idle_0");
        var jefe = Buscar("demon_idle_1");
        foreach (var g in new[] { demonio, blood, jefe }) g.transform.SetParent(null);
        foreach (var nombre in new[] { "Mejoras", "Jugador", "HUDJugador" })
        {
            var viejo = Buscar(nombre);
            if (viejo != null) Object.DestroyImmediate(viejo);
        }

        var raiz = new GameObject("Mejoras").transform;
        var geiser = CrearGeiser("Geiser", true);
        var geiserJefe = CrearGeiser("GeiserJefe", false);

        // ---------------- Jugador, HUD y camara
        var jugador = ConstructorCueva.Colocar("Jugador", null, -54f, Suelo);
        jugador.name = "Jugador";
        jugador.AddComponent<Jugador>();
        ConstructorCueva.Poner(jugador.GetComponent<JugadorMovimiento>(), "puedeDobleSalto", true);   // ya lo gano en la cueva
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Comun/HUDJugador.prefab"));
        var interfaz = ConstructorCueva.Colocar("InterfazCueva", raiz, 0f, 0f);
        foreach (var t in interfaz.GetComponentsInChildren<Text>(true))
        {
            if (t.text == "CUEVA SUPERADA") t.text = "EL DEMONIO HA CAÍDO";
            else if (t.text.StartsWith("Un calor")) t.text = "La lava se apaga y el reino respira";
        }

        var camara = Object.FindAnyObjectByType<Camera>();
        if (camara.TryGetComponent(out SeguirJugador vieja)) Object.DestroyImmediate(vieja);
        if (!camara.TryGetComponent(out CamaraSeguimiento seguir)) seguir = camara.gameObject.AddComponent<CamaraSeguimiento>();
        ConstructorCueva.Poner(seguir, "objetivo", jugador.transform, "limites", new Rect(-99f, -5.6f, 149.6f, 11.2f), "tamano", 5.6f);

        // ---------------- Musica y reinicio
        var gestor = new GameObject("Gestor");
        gestor.transform.SetParent(raiz);
        var fuente = gestor.AddComponent<AudioSource>();
        fuente.loop = true;
        fuente.playOnAwake = false;
        ConstructorCueva.Poner(gestor.AddComponent<GestorCueva>(), "titulo", "TIERRAS DE LAVA", "musica", fuente,
            "musicaNivel", ConstructorCueva.Aud("Assets/Audio/Comun/musica_lava"), "siguienteEscena", "EscenaFinal");

        // ---------------- Nadie sale del mapa
        Muro(raiz, "LimiteIzquierdo", -99.6f, 4f, 24f);
        Muro(raiz, "LimiteDerecho", 50.4f, 4f, 24f);

        // ---------------- Plataformas de piedra
        var piedra = Buscar("stepping-stone-10_0 (9)");
        foreach (var (x, y) in new[] { (-30.5f, 0.1f), (-25f, 0.2f), (-21.2f, 2.4f), (-4.8f, 0.2f), (-1.2f, 2.3f), (2.6f, 0.4f) })
        {
            var p = Object.Instantiate(piedra, raiz);
            p.name = "Piedra";
            p.transform.position = new Vector3(x, y, 0f);
        }

        var pie = Buscar("stepping-stone-10_0 (1)");
        var apoyo = Object.Instantiate(pie, raiz);
        apoyo.name = "Piedra";
        apoyo.transform.position = new Vector3(-63f, -2.5f, 0f);
        // Antes las piedras de la corona eran un pasillo continuo: ahora hay que saltar entre ellas.
        foreach (var n in new[] { "stepping-stone-10_0 (5)", "stepping-stone-10_0 (7)" }) Buscar(n).SetActive(false);
        Buscar("bones-55_0").transform.position = new Vector3(-11f, -1.55f, 0f);

        // ---------------- Enemigos: mismo tamano de pixel que el caballero
        Ajustar(demonio, raiz, -22f, 4, 1.8f);
        Ajustar(blood, raiz, -29f, 5, 2.4f);
        Ajustar(Object.Instantiate(demonio), raiz, -44f, 4, 1.8f);
        Ajustar(Object.Instantiate(blood), raiz, -1f, 5, 2.4f);
        Ajustar(Object.Instantiate(demonio), raiz, 4.5f, 4, 2f);
        foreach (var (x, y) in new[] { (-75f, 4f), (-18f, 4.2f), (-8f, 3.2f) })
        {
            var e = ConstructorCueva.Colocar("Espectro", raiz, x, y);
            e.GetComponentInChildren<SpriteRenderer>().color = new Color(1f, 0.6f, 0.45f);
        }

        // ---------------- Geiseres en los huecos de lava
        foreach (var (x, y, desfase) in new[]
        {
            (-37.9f, -5.3f, 0f), (-14.1f, -5.3f, 1.2f), (9.2f, -5.3f, 2.2f),
            (-65f, -5.3f, 0.6f), (-70.2f, -5.3f, 2f), (-81.7f, -3.6f, 0f), (-86.3f, -3.6f, 1.4f),
        })
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(geiser, raiz);
            g.transform.position = new Vector3(x, y, 0f);
            ConstructorCueva.Poner(g.GetComponent<Geiser>(), "desfase", desfase);
        }

        // ---------------- Altares y carteles
        ConstructorCueva.Colocar("Altar", raiz, -57.5f, Suelo);
        ConstructorCueva.Colocar("Altar", raiz, 12.8f, Suelo - 0.12f);
        Letrero(raiz, -52f, "ESTE: la guarida del Demonio, sellada\nOESTE: la CORONA que la abre, cruzando la lava", 7f);
        Letrero(raiz, 14.6f, "La reja solo cede ante la CORONA\nEstá al oeste, al final de las piedras", 5f);

        // ---------------- Guarida del jefe
        var reja = ConstructorCueva.Reja(raiz, 16.5f, Suelo, 5f);
        ConstructorCueva.Poner(reja, "empiezaCerrada", true);
        Muro(raiz, "SobreLaReja", 16.5f, 8.9f, 12f);

        const float escala = 1.3f;
        jefe.transform.SetParent(raiz);
        jefe.transform.localScale = Vector3.one * escala;
        jefe.transform.position = new Vector3(37f, Suelo + 2.505f * escala, 0f);
        NoEstorba(jefe);
        ConstructorCueva.Poner(jefe.GetComponent<BossDemonio>(), "vidaMaxima", 40, "velocidad", 2.6f, "danio", 3, "multiplicadorFuria", 1.4f,
            "zonaTajo", new Vector2(4.2f, 2.6f), "alcanceTajo", 2.5f, "arena", new Rect(17.2f, Suelo, 32.6f, 8f),
            "prefabGeiser", geiserJefe.GetComponent<Geiser>(),
            "prefabOnda", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/David/OndaGuadana.prefab").GetComponent<OndaGuadana>(),
            "sonidoAviso", ConstructorCueva.Aud("Assets/Audio/David/jefe_aviso"), "sonidoTajo", ConstructorCueva.Aud("Assets/Audio/David/jefe_corte"),
            "sonidoRugido", ConstructorCueva.Aud("Assets/Audio/David/jefe_rugido"));

        var guarida = new GameObject("Guarida");
        guarida.transform.SetParent(raiz);
        guarida.transform.position = new Vector3(20f, 3f, 0f);
        var zona = guarida.AddComponent<BoxCollider2D>();
        zona.isTrigger = true;
        zona.size = new Vector2(2f, 12f);
        ConstructorCueva.Poner(guarida.AddComponent<GuaridaDemonio>(), "jefe", jefe.GetComponent<BossDemonio>(), "reja", reja,
            "zonaCamara", new Rect(15.6f, -5.6f, 35f, 11.2f), "tamanoCamara", 5.6f, "musicaJefe", ConstructorCueva.Aud("Assets/Audio/David/musica_jefe"));

        // El fondo de este nivel usa las capas 0 a 4: lo que viene de la cueva va por delante.
        foreach (var s in raiz.GetComponentsInChildren<SpriteRenderer>(true))
            if (s.sortingOrder < 4) s.sortingOrder += 7;

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("NIVEL3: escena adaptada");
    }

    static GameObject CrearGeiser(string nombre, bool periodico)
    {
        var unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        var g = new GameObject(nombre);
        SpriteRenderer Hijo(string n, Sprite s, int orden)
        {
            var h = new GameObject(n).AddComponent<SpriteRenderer>();
            h.transform.SetParent(g.transform, false);
            h.sprite = s;
            h.sortingOrder = orden;
            h.sharedMaterial = unlit;
            h.enabled = false;
            return h;
        }
        var cuadros = ConstructorCueva.Cuadros(Lava + "geiser");
        var columna = Hijo("Columna", cuadros[0], periodico ? 4 : 9);
        var aviso = Hijo("Aviso", ConstructorCueva.Spr(Lava + "brillo"), 10);
        // Sobre los huecos el aviso se ve en la superficie de la lava.
        aviso.transform.localPosition = new Vector3(0f, periodico ? 2.4f : 0f, 0f);
        ConstructorCueva.Poner(g.AddComponent<Geiser>(), "columna", columna, "aviso", aviso, "cuadros", cuadros,
            "sonido", ConstructorCueva.Aud("Assets/Audio/Comun/geiser"), "esPeligro", periodico, "unaSolaVez", !periodico,
            "espera", periodico ? 1.7f : 0f, "avisar", 0.8f, "activo", periodico ? 1.1f : 0.7f);
        var prefab = PrefabUtility.SaveAsPrefabAsset(g, Prefabs + nombre + ".prefab");
        Object.DestroyImmediate(g);
        return prefab;
    }

    static void Ajustar(GameObject g, Transform padre, float x, int vida, float velocidad)
    {
        g.name = g.name.Replace("(Clone)", "");
        g.transform.SetParent(padre);
        g.transform.localScale = Vector3.one * 2f;
        var caja = g.GetComponent<BoxCollider2D>();
        float pies = caja != null ? (caja.offset.y - caja.size.y * 0.5f) * 2f : -0.5f;
        g.transform.position = new Vector3(x, Suelo - pies + 0.02f, 0f);
        NoEstorba(g);
        // dano 2 = un corazon
        ConstructorCueva.Poner(g.GetComponent<Demonio>(), "vidaMaxima", vida, "velocidad", velocidad, "rangoVision", 6f,
            "rangoAtaque", 0.5f, "tiempoEntreAtaques", 1.3f, "distanciaPatrulla", 2.5f, "danio", 2);
    }

    // El caballero puede atravesarlos: solo hacen dano sus ataques, no su cuerpo.
    static void NoEstorba(GameObject g)
    {
        foreach (var c in g.GetComponents<Collider2D>()) c.excludeLayers = 1 << 7;
        g.GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    static void Muro(Transform padre, string nombre, float x, float y, float alto)
    {
        var g = new GameObject(nombre) { layer = 6 };
        g.transform.SetParent(padre);
        g.transform.position = new Vector3(x, y, 0f);
        g.AddComponent<BoxCollider2D>().size = new Vector2(1f, alto);
    }

    static void Letrero(Transform padre, float x, string texto, float duracion) =>
        ConstructorCueva.Poner(ConstructorCueva.Colocar("Cartel", padre, x, Suelo).GetComponent<Cartel>(), "texto", texto, "duracion", duracion);
}
