using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Superficie.EditorNivel
{
    /// <summary>
    /// Construye el Nivel 1 (Superficie) de forma automatica:
    ///  1) Configura y corta los sprites (16 px = 1 unidad, filtro Point).
    ///  2) Crea los prefabs (jugador, flecha, enemigos, jefe...) en Prefabs/Jorge/Generados.
    ///  3) Arma la escena Assets/Scenes/Nivel1.unity a partir de MapaNivel1.
    /// Menu: Jorge > Construir Nivel Superficie (Nivel1)
    /// </summary>
    public static class ConstructorNivelSuperficie
    {
        const int PPU = 16;
        const string PACK_RPG = "Assets/Prefabs/Jorge/TinyRPG-SoldierOrc/Pack/";
        const string SOLDADO = PACK_RPG + "Characters(100x100 split)/Soldier/Soldier/";
        const string ORCO = PACK_RPG + "Characters(100x100 split)/Orc/Orc/";
        const string FLECHA = PACK_RPG + "Arrow(Projectile)/Arrow01(32x32).png";
        const string GOLEM = "Assets/Prefabs/Jorge/Mecha-stone Golem 0.1/Mecha-stone Golem 0.1/";
        const string BOSQUE = "Assets/Sprites/Jorge/Legacy-Fantasy - High Forest 2.0/Legacy-Fantasy - High Forest 2.3/";
        const string GEN = "Assets/Sprites/Jorge/Generados/";
        const string SALIDA = "Assets/Prefabs/Jorge/Generados/";
        const string ESCENA = "Assets/Scenes/Nivel1.unity";

        static readonly string GOLEM_HOJA = GOLEM + "PNG sheet/Character_sheet.png";
        static readonly string GOLEM_LASER = GOLEM + "weapon PNG/Laser_sheet.png";
        static readonly string GOLEM_BRAZO = GOLEM + "weapon PNG/arm_projectile_glowing.png";
        static readonly string TILES = BOSQUE + "Assets/Tiles.png";
        static readonly string CIELO = BOSQUE + "Background/Background.png";
        static readonly string ARBOLES = BOSQUE + "Trees/Background.png";
        static readonly string JABALI_IDLE = BOSQUE + "Mob/Boar/Idle/Idle-Sheet.png";
        static readonly string JABALI_CAMINAR = BOSQUE + "Mob/Boar/Walk/Walk-Base-Sheet.png";
        static readonly string JABALI_CORRER = BOSQUE + "Mob/Boar/Run/Run-Sheet.png";
        static readonly string JABALI_MORIR = BOSQUE + "Mob/Boar/Hit-Vanish/Hit-Sheet.png";
        static readonly string ABEJA_VOLAR = BOSQUE + "Mob/Small Bee/Fly/Fly-Sheet.png";
        static readonly string ABEJA_ATACAR = BOSQUE + "Mob/Small Bee/Attack/Attack-Sheet.png";
        static readonly string ABEJA_GOLPE = BOSQUE + "Mob/Small Bee/Hit/Hit-Sheet.png";
        static readonly string CARACOL_CAMINAR = BOSQUE + "Mob/Snail/walk-Sheet.png";
        static readonly string CARACOL_ESCONDER = BOSQUE + "Mob/Snail/Hide-Sheet.png";
        static readonly string CARACOL_MORIR = BOSQUE + "Mob/Snail/Dead-Sheet.png";

        // ------------------------------------------------------------------ menu
        [MenuItem("Jorge/Construir Nivel Superficie (Nivel1)")]
        public static void Construir()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                cache.Clear();
                EditorUtility.DisplayProgressBar("Nivel Superficie", "Importando sprites...", 0.1f);
                ImportarSprites();

                EditorUtility.DisplayProgressBar("Nivel Superficie", "Abriendo escena...", 0.4f);
                CrearCarpeta(SALIDA);
                CrearCarpeta(SALIDA + "Tiles");
                var escena = EditorSceneManager.OpenScene(ESCENA, OpenSceneMode.Single);
                foreach (var raiz in escena.GetRootGameObjects()) Object.DestroyImmediate(raiz);

                EditorUtility.DisplayProgressBar("Nivel Superficie", "Creando prefabs...", 0.5f);
                var prefabs = CrearPrefabs();

                EditorUtility.DisplayProgressBar("Nivel Superficie", "Construyendo nivel...", 0.7f);
                ConstruirEscena(prefabs);

                EditorSceneManager.MarkSceneDirty(escena);
                EditorSceneManager.SaveScene(escena);
                AssetDatabase.SaveAssets();
                Debug.Log("[Nivel Superficie] Nivel1 construido correctamente.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("Jorge/Solo importar sprites del nivel")]
        public static void ImportarSprites()
        {
            var pieSoldado = new Vector2(0.5f, 0.4f);
            foreach (var n in new[] { "Soldier_Idle", "Soldier_Walk", "Soldier_Attack03", "Soldier_Hurt", "Soldier_Death" })
                CortarRejilla(SOLDADO + n + ".png", 100, 100, pieSoldado);

            var pieOrco = new Vector2(0.55f, 0.42f);
            foreach (var n in new[] { "Orc_Walk", "Orc_Attack01", "Orc_Hurt", "Orc_Death" })
                CortarRejilla(ORCO + n + ".png", 100, 100, pieOrco);
            CortarRejilla(ORCO + "Orc_Idle.png", 100, 100, pieOrco,
                extras: new[] { Extra("Orc_Icono", new Rect(44, 43, 22, 15), new Vector2(0.5f, 0.5f)) });

            CortarRejilla(FLECHA, 32, 32, new Vector2(0.5f, 0.5f));
            CortarRejilla(GOLEM_HOJA, 100, 100, new Vector2(0.49f, 0.3f));
            CortarRejilla(GOLEM_LASER, 300, 100, new Vector2(53f / 300f, 0.67f));
            CortarRejilla(GOLEM_BRAZO, 100, 100, new Vector2(0.775f, 0.63f));

            var pieJabali = new Vector2(0.46f, 0f);
            CortarRejilla(JABALI_IDLE, 48, 32, pieJabali, extras: new[] { Extra("Jabali_Icono", new Rect(2, 0, 40, 27), new Vector2(0.5f, 0.5f)) });
            CortarRejilla(JABALI_CAMINAR, 48, 32, pieJabali);
            CortarRejilla(JABALI_CORRER, 48, 32, pieJabali);
            CortarRejilla(JABALI_MORIR, 48, 32, pieJabali);

            var centroAbeja = new Vector2(0.58f, 0.6f);
            CortarRejilla(ABEJA_VOLAR, 64, 64, centroAbeja, extras: new[] { Extra("Abeja_Icono", new Rect(21, 19, 20, 40), new Vector2(0.5f, 0.5f)) });
            CortarRejilla(ABEJA_ATACAR, 64, 64, centroAbeja);
            CortarRejilla(ABEJA_GOLPE, 64, 64, centroAbeja);

            var pieCaracol = new Vector2(0.45f, 0f);
            CortarRejilla(CARACOL_CAMINAR, 48, 32, pieCaracol, extras: new[] { Extra("Caracol_Icono", new Rect(11, 0, 27, 22), new Vector2(0.5f, 0.5f)) });
            CortarRejilla(CARACOL_ESCONDER, 48, 32, pieCaracol);
            CortarRejilla(CARACOL_MORIR, 48, 32, pieCaracol);

            // Tileset + piezas de decoracion (arbustos y rocas)
            var decor = new List<RectoExtra>();
            for (int k = 0; k < 5; k++)
                decor.Add(Extra("Arbusto_" + k, new Rect(272, 400 - (k + 1) * 48, 128, 48), new Vector2(0.5f, 0f)));
            for (int k = 0; k < 3; k++)
                decor.Add(Extra("Roca_" + k, new Rect(k * 80, 400 - 368, 80, 32), new Vector2(0.5f, 0f)));
            void Pieza(string n, int x, int yArriba, int w, int h) =>
                decor.Add(Extra(n, new Rect(x, 400 - yArriba - h, w, h), new Vector2(0.5f, 0f)));
            Pieza("Tronco", 160, 64, 32, 96);
            Pieza("TroncoCopa", 144, 0, 48, 64);
            Pieza("HongoGrande_0", 257, 247, 30, 25);
            Pieza("HongoGrande_1", 290, 240, 28, 32);
            Pieza("HongoChico_0", 241, 241, 13, 14);
            Pieza("HongoChico_1", 241, 256, 13, 14);
            Pieza("FlorAzul", 242, 272, 14, 32);
            Pieza("Lavanda", 273, 274, 16, 30);
            Pieza("Helecho", 320, 358, 32, 25);
            CortarRejilla(TILES, 16, 16, new Vector2(0.5f, 0.5f), extras: decor.ToArray());

            CortarRejilla(CIELO, 480, 272, new Vector2(0.5f, 0.5f));
            // La hoja trae el bosque en tres piezas separadas (izquierda, centro repetible, derecha)
            var bosque = new List<RectoExtra>();
            foreach (var (tono, x0) in new[] { ("Oscuros", 0), ("Claros", 352) })
            {
                bosque.Add(Extra($"Arboles_{tono}_Izq", new Rect(x0, 0, 96, 256), Vector2.zero));
                bosque.Add(Extra($"Arboles_{tono}_Centro", new Rect(x0 + 112, 0, 96, 256), Vector2.zero));
                bosque.Add(Extra($"Arboles_{tono}_Der", new Rect(x0 + 224, 0, 128, 256), Vector2.zero));
            }
            Cortar(ARBOLES, bosque);

            // Sprites dibujados para el nivel
            foreach (var n in new[] { "corazon_lleno", "corazon_medio", "corazon_vacio" })
                CortarRejilla(GEN + n + ".png", 16, 16, new Vector2(0.5f, 0.5f));
            CortarRejilla(GEN + "portal.png", 48, 64, new Vector2(0.5f, 0f));
            CortarRejilla(GEN + "bandera.png", 16, 32, new Vector2(0.25f, 0f));
            CortarRejilla(GEN + "pixel.png", 4, 4, new Vector2(0.5f, 0.5f));
            CortarRejilla(GEN + "panel.png", 16, 16, new Vector2(0.5f, 0.5f), new Vector4(5, 5, 5, 5));
            CortarRejilla(GEN + "tecla.png", 16, 16, new Vector2(0.5f, 0.5f), new Vector4(5, 5, 5, 5));
            CortarRejilla(GEN + "barra_marco.png", 16, 16, new Vector2(0.5f, 0.5f), new Vector4(4, 4, 4, 4));
            AssetDatabase.Refresh();
        }

        // ================================================================== corte de sprites
        struct RectoExtra
        {
            public string nombre;
            public Rect rect;
            public Vector2 pivote;
            public Vector4 borde;
        }

        static RectoExtra Extra(string nombre, Rect rect, Vector2 pivote, Vector4 borde = default) =>
            new RectoExtra { nombre = nombre, rect = rect, pivote = pivote, borde = borde };

        static string Prefijo(string ruta)
        {
            var n = Path.GetFileNameWithoutExtension(ruta);
            return new string(n.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
        }

        /// <summary>Corta una hoja en cuadros de fw x fh (de arriba-izquierda), saltando celdas vacias.</summary>
        static void CortarRejilla(string ruta, int fw, int fh, Vector2 pivote, Vector4 borde = default, RectoExtra[] extras = null)
        {
            if (!File.Exists(ruta)) { Debug.LogError("No se encontro el sprite: " + ruta); return; }
            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(ruta));
            int cols = tex.width / fw, filas = tex.height / fh;
            var pix = tex.GetPixels32();
            string pref = Prefijo(ruta);
            var lista = new List<RectoExtra>();
            for (int f = 0; f < filas; f++)
                for (int c = 0; c < cols; c++)
                {
                    int x0 = c * fw, y0 = tex.height - (f + 1) * fh;
                    if (CeldaVacia(pix, tex.width, x0, y0, fw, fh)) continue;
                    lista.Add(Extra($"{pref}_{f * cols + c}", new Rect(x0, y0, fw, fh), pivote, borde));
                }
            Object.DestroyImmediate(tex);
            if (extras != null) lista.AddRange(extras);
            Cortar(ruta, lista);
        }

        static bool CeldaVacia(Color32[] pix, int ancho, int x0, int y0, int w, int h)
        {
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                    if (pix[y * ancho + x].a > 8) return false;
            return true;
        }

        static void Cortar(string ruta, IEnumerable<RectoExtra> rectos)
        {
            var ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (ti == null) { Debug.LogError("No es una textura importable: " + ruta); return; }

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.spritePixelsPerUnit = PPU;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            var ajustes = new TextureImporterSettings();
            ti.ReadTextureSettings(ajustes);
            ajustes.spriteMeshType = SpriteMeshType.FullRect;
            ajustes.spriteGenerateFallbackPhysicsShape = false;
            ti.SetTextureSettings(ajustes);
            ti.SaveAndReimport();

            var fabrica = new SpriteDataProviderFactories();
            fabrica.Init();
            var dp = fabrica.GetSpriteEditorDataProviderFromObject(ti);
            dp.InitSpriteEditorDataProvider();

            // Conserva los IDs de los sprites existentes para no romper referencias
            var previos = new Dictionary<string, GUID>();
            foreach (var r in dp.GetSpriteRects())
                if (!previos.ContainsKey(r.name)) previos[r.name] = r.spriteID;

            var nuevos = rectos.Select(d => new SpriteRect
            {
                name = d.nombre,
                rect = d.rect,
                alignment = SpriteAlignment.Custom,
                pivot = d.pivote,
                border = d.borde,
                spriteID = previos.TryGetValue(d.nombre, out var id) ? id : GUID.Generate(),
            }).ToArray();

            dp.SetSpriteRects(nuevos);
            var nombres = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nombres?.SetNameFileIdPairs(nuevos.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
            dp.Apply();
            ti.SaveAndReimport();
        }

        static Dictionary<string, Dictionary<string, Sprite>> cache = new Dictionary<string, Dictionary<string, Sprite>>();

        static Sprite S(string ruta, string nombre)
        {
            if (!cache.TryGetValue(ruta, out var d))
            {
                d = new Dictionary<string, Sprite>();
                foreach (var s in AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>()) d[s.name] = s;
                cache[ruta] = d;
            }
            if (d.TryGetValue(nombre, out var sp)) return sp;
            Debug.LogError($"Falta el sprite '{nombre}' en {ruta}");
            return null;
        }

        /// <summary>Sprite por indice de cuadro (fila*columnas + columna).</summary>
        static Sprite Cuadro(string ruta, int indice) => S(ruta, Prefijo(ruta) + "_" + indice);

        static Sprite[] Cuadros(string ruta, int desde, int cantidad) =>
            Enumerable.Range(desde, cantidad).Select(i => Cuadro(ruta, i)).ToArray();

        static Sprite TileSpr(int fila, int col) => Cuadro(TILES, fila * 25 + col);

        // ================================================================== prefabs
        class Prefabs
        {
            public GameObject jugador, orco, caracol, abeja, jabali, golem, proyectil, portal, checkpoint;
            public PhysicsMaterial2D sinFriccion;
        }

        static AnimacionSprites A(string nombre, Sprite[] cuadros, float fps, bool bucle = true) =>
            new AnimacionSprites { nombre = nombre, cuadros = cuadros, fps = fps, bucle = bucle };

        static GameObject NuevoSprite(string nombre, Sprite sprite, int orden, Transform padre = null)
        {
            var go = new GameObject(nombre);
            if (padre != null) go.transform.SetParent(padre, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = orden;
            return go;
        }

        static AnimadorSprites Animador(GameObject go, string inicial, params AnimacionSprites[] anims)
        {
            var a = go.AddComponent<AnimadorSprites>();
            a.animacionInicial = inicial;
            a.animaciones = anims.ToList();
            if (anims.Length > 0 && anims[0].cuadros.Length > 0)
                go.GetComponent<SpriteRenderer>().sprite = (anims.FirstOrDefault(x => x.nombre == inicial) ?? anims[0]).cuadros[0];
            return a;
        }

        static GameObject Guardar(GameObject go, string nombre)
        {
            var p = PrefabUtility.SaveAsPrefabAsset(go, SALIDA + nombre + ".prefab");
            Object.DestroyImmediate(go);
            return p;
        }

        static Rigidbody2D Cuerpo(GameObject go, float gravedad, float masa = 1f)
        {
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = gravedad;
            rb.mass = masa;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            return rb;
        }

        static T Caja<T>(GameObject go, Vector2 tam, Vector2 offset, PhysicsMaterial2D mat, int excluir) where T : Collider2D
        {
            var c = go.AddComponent<T>();
            if (c is BoxCollider2D b) { b.size = tam; b.offset = offset; }
            if (c is CircleCollider2D ci) { ci.radius = tam.x * 0.5f; ci.offset = offset; }
            c.sharedMaterial = mat;
            c.excludeLayers = excluir;
            return c;
        }

        static Prefabs CrearPrefabs()
        {
            var p = new Prefabs();
            int capaJugador = LayerMask.NameToLayer("Player");
            int mascaraDefault = LayerMask.GetMask("Default");
            int mascaraEnemigoIgnora = LayerMask.GetMask("Default", "Player");

            // Material sin friccion (para no quedarse pegado a las paredes)
            string rutaMat = SALIDA + "SinFriccion.physicsMaterial2D";
            p.sinFriccion = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(rutaMat);
            if (p.sinFriccion == null)
            {
                p.sinFriccion = new PhysicsMaterial2D("SinFriccion") { friction = 0f, bounciness = 0f };
                AssetDatabase.CreateAsset(p.sinFriccion, rutaMat);
            }

            // ---------------- Jugador: el caballero comun + los puentes de este nivel
            JuegoLenguajes.Cueva.Editor.ConstructorCueva.Preparar();
            var j = new GameObject("Jugador");
            JuegoLenguajes.Cueva.Editor.ConstructorCueva.ArmarJugador(j);
            j.GetComponentInChildren<Light2D>().enabled = false;          // es de dia
            JuegoLenguajes.Cueva.Editor.ConstructorCueva.Poner(j.GetComponent<JuegoLenguajes.Comun.JugadorMovimiento>(), "puedeDash", false);
            JuegoLenguajes.Cueva.Editor.ConstructorCueva.Poner(j.GetComponent<JuegoLenguajes.Comun.JugadorCombate>(), "tieneEspada", false);
            j.AddComponent<EfectosEstado>();
            j.AddComponent<JugadorVida>();
            j.AddComponent<JugadorMovimiento>();
            j.AddComponent<JugadorArco>();
            p.jugador = Guardar(j, "Jugador");

            // ---------------- Orco
            var o = NuevoSprite("Orco", Cuadro(ORCO + "Orc_Idle.png", 0), 5);
            o.tag = "Enemy";
            Cuerpo(o, 3f);
            Caja<BoxCollider2D>(o, new Vector2(0.6f, 1.0f), new Vector2(0f, 0.5f), p.sinFriccion, mascaraEnemigoIgnora);
            Animador(o, "Idle",
                A("Idle", Cuadros(ORCO + "Orc_Idle.png", 0, 6), 8f),
                A("Caminar", Cuadros(ORCO + "Orc_Walk.png", 0, 8), 10f),
                A("Atacar", Cuadros(ORCO + "Orc_Attack01.png", 0, 6), 12f, false),
                A("Herido", Cuadros(ORCO + "Orc_Hurt.png", 0, 4), 14f, false),
                A("Morir", Cuadros(ORCO + "Orc_Death.png", 0, 4), 8f, false));
            var orco = o.AddComponent<Orco>();
            orco.vidaMaxima = 3;
            orco.puntos = 100;
            orco.spriteMiraDerecha = true;
            orco.tamanoContacto = new Vector2(0.6f, 0.9f);
            orco.offsetContacto = new Vector2(0f, 0.45f);
            p.orco = Guardar(o, "Orco");

            // ---------------- Caracol
            var c = NuevoSprite("Caracol", Cuadro(CARACOL_CAMINAR, 0), 5);
            c.tag = "Enemy";
            Cuerpo(c, 3f);
            Caja<BoxCollider2D>(c, new Vector2(1.2f, 1.0f), new Vector2(0f, 0.5f), p.sinFriccion, mascaraEnemigoIgnora);
            Animador(c, "Caminar",
                A("Caminar", Cuadros(CARACOL_CAMINAR, 0, 8), 8f),
                A("Esconderse", Cuadros(CARACOL_ESCONDER, 0, 8), 14f, false),
                A("Morir", Cuadros(CARACOL_MORIR, 0, 8), 10f, false));
            var caracol = c.AddComponent<Caracol>();
            caracol.vidaMaxima = 2;
            caracol.spriteMiraDerecha = false;
            // Mas chico que el dibujo original para que haya espacio de moverse y saltarlo
            c.transform.localScale = Vector3.one * 0.75f;
            caracol.tamanoContacto = new Vector2(0.7f, 0.6f);
            caracol.offsetContacto = new Vector2(0f, 0.32f);
            p.caracol = Guardar(c, "Caracol");

            // ---------------- Abeja
            var a = NuevoSprite("Abeja", Cuadro(ABEJA_VOLAR, 0), 7);
            a.tag = "Enemy";
            var rbA = Cuerpo(a, 0f);
            rbA.bodyType = RigidbodyType2D.Kinematic;
            Caja<CircleCollider2D>(a, new Vector2(1.0f, 1.0f), Vector2.zero, null, mascaraEnemigoIgnora);
            Animador(a, "Volar",
                A("Volar", Cuadros(ABEJA_VOLAR, 0, 4), 14f),
                A("Atacar", Cuadros(ABEJA_ATACAR, 0, 4), 12f),
                A("Herido", Cuadros(ABEJA_GOLPE, 0, 4), 14f, false),
                A("Morir", Cuadros(ABEJA_GOLPE, 0, 4), 10f, false));
            var abeja = a.AddComponent<Abeja>();
            abeja.vidaMaxima = 2;
            abeja.spriteMiraDerecha = false;
            a.transform.localScale = Vector3.one * 0.75f;
            abeja.tamanoContacto = new Vector2(0.55f, 0.55f);
            abeja.offsetContacto = Vector2.zero;
            p.abeja = Guardar(a, "Abeja");

            // ---------------- Jabali
            var b = NuevoSprite("Jabali", Cuadro(JABALI_IDLE, 0), 5);
            b.tag = "Enemy";
            Cuerpo(b, 3f, 2f);
            Caja<BoxCollider2D>(b, new Vector2(1.6f, 1.1f), new Vector2(0f, 0.55f), p.sinFriccion, mascaraEnemigoIgnora);
            Animador(b, "Caminar",
                A("Idle", Cuadros(JABALI_IDLE, 0, 4), 8f),
                A("Caminar", Cuadros(JABALI_CAMINAR, 0, 6), 10f),
                A("Correr", Cuadros(JABALI_CORRER, 0, 6), 14f),
                A("Morir", Cuadros(JABALI_MORIR, 0, 4), 8f, false));
            var jabali = b.AddComponent<Jabali>();
            jabali.vidaMaxima = 4;
            jabali.spriteMiraDerecha = false;
            jabali.puntos = 150;
            b.transform.localScale = Vector3.one * 0.75f;
            jabali.tamanoContacto = new Vector2(1f, 0.65f);
            jabali.offsetContacto = new Vector2(0f, 0.38f);
            p.jabali = Guardar(b, "Jabali");

            // ---------------- Proyectil del Golem
            var pr = NuevoSprite("ProyectilBrazo", Cuadro(GOLEM_BRAZO, 0), 15);
            Animador(pr, "Brillo", A("Brillo", Cuadros(GOLEM_BRAZO, 0, 6), 12f));
            pr.AddComponent<ProyectilBrazo>();
            p.proyectil = Guardar(pr, "ProyectilBrazo");

            // ---------------- Golem (jefe)
            var g = NuevoSprite("MechaStoneGolem", Cuadro(GOLEM_HOJA, 0), 6);
            g.tag = "Boss";
            Cuerpo(g, 3f, 50f);
            Caja<BoxCollider2D>(g, new Vector2(1.9f, 2.6f), new Vector2(0f, 1.3f), p.sinFriccion, mascaraEnemigoIgnora);
            var cubrirse = Cuadros(GOLEM_HOJA, 30, 8);
            Animador(g, "Idle",
                A("Idle", Cuadros(GOLEM_HOJA, 0, 4), 6f),
                A("Brillo", Cuadros(GOLEM_HOJA, 10, 8), 8f, false),
                A("Disparo", Cuadros(GOLEM_HOJA, 20, 9), 12f, false),
                A("Cubrirse", cubrirse, 14f, false),
                A("Descubrirse", cubrirse.Reverse().ToArray(), 14f, false),
                A("Golpe", Cuadros(GOLEM_HOJA, 40, 7), 14f, false),
                A("Laser", Cuadros(GOLEM_HOJA, 50, 7), 8f, false),
                A("Morir", Cuadros(GOLEM_HOJA, 70, 10).Concat(Cuadros(GOLEM_HOJA, 80, 4)).ToArray(), 9f, false));
            var golem = g.AddComponent<JefeGolem>();
            golem.prefabProyectil = p.proyectil.GetComponent<ProyectilBrazo>();
            p.golem = Guardar(g, "MechaStoneGolem");

            // ---------------- Portal
            var po = NuevoSprite("Portal", Cuadro(GEN + "portal.png", 0), 3);
            Animador(po, "Girar", A("Girar", Cuadros(GEN + "portal.png", 0, 8), 10f));
            po.AddComponent<Portal>().escenaDestino = "Nivel2";
            p.portal = Guardar(po, "Portal");

            // ---------------- Checkpoint
            var ch = NuevoSprite("Checkpoint", Cuadro(GEN + "bandera.png", 0), 2);
            Animador(ch, "Apagada",
                A("Apagada", Cuadros(GEN + "bandera.png", 0, 2), 3f),
                A("Activa", Cuadros(GEN + "bandera.png", 2, 2), 6f));
            ch.AddComponent<Checkpoint>();
            p.checkpoint = Guardar(ch, "Checkpoint");

            return p;
        }

        // ================================================================== escena
        static string[] mapa;   // mapa[y] con y=0 abajo
        static int W, H;

        static char Celda(int x, int y) => x < 0 || x >= W || y < 0 || y >= H ? ' ' : (x < mapa[y].Length ? mapa[y][x] : ' ');

        static bool Solido(int x, int y)
        {
            if (x < 0 || x >= W || y < 0) return true;
            if (y >= H) return false;
            return Celda(x, y) == '#';
        }

        static readonly Dictionary<string, TileBase> tiles = new Dictionary<string, TileBase>();

        static TileBase TileDe(Sprite s, bool colision)
        {
            string clave = s.name + (colision ? "" : "_deco");
            if (tiles.TryGetValue(clave, out var t)) return t;
            string ruta = SALIDA + "Tiles/" + clave + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(ruta);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, ruta);
            }
            tile.sprite = s;
            tile.colliderType = colision ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            tiles[clave] = tile;
            return tile;
        }

        static GameObject Instanciar(GameObject prefab, Vector3 pos, Transform padre)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
            go.transform.position = pos;
            return go;
        }

        static void ConstruirEscena(Prefabs pf)
        {
            tiles.Clear();
            cache.Clear();
            H = MapaNivel1.Filas.Length;
            W = MapaNivel1.Filas.Max(f => f.Length);
            mapa = new string[H];
            for (int i = 0; i < H; i++) mapa[H - 1 - i] = MapaNivel1.Filas[i].PadRight(W);

            int capaSuelo = LayerMask.NameToLayer("Ground");

            // ---------------- Luz global (URP 2D)
            var luz = new GameObject("Luz Global 2D");
            var l2d = luz.AddComponent<Light2D>();
            l2d.lightType = Light2D.LightType.Global;
            l2d.intensity = 1f;

            // ---------------- Tilemaps
            var grid = new GameObject("Mapa");
            grid.AddComponent<Grid>();
            var suelo = NuevoTilemap("Suelo", grid.transform, 0);
            suelo.gameObject.layer = capaSuelo;
            var rbS = suelo.gameObject.AddComponent<Rigidbody2D>();
            rbS.bodyType = RigidbodyType2D.Static;
            var tc = suelo.gameObject.AddComponent<TilemapCollider2D>();
            tc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var comp = suelo.gameObject.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            comp.sharedMaterial = pf.sinFriccion;
            var pasto = NuevoTilemap("Pasto", grid.transform, -5);
            var agua = NuevoTilemap("Agua", grid.transform, 20);

            var plataformasArena = new List<Collider2D>();
            var plataformas = new GameObject("Plataformas");
            var enemigos = new GameObject("Enemigos");
            var checkpoints = new GameObject("Checkpoints");

            Vector3 inicio = new Vector3(4.5f, 4f);
            Vector3 posGolem = Vector3.zero, posPortal = Vector3.zero;
            float xMuro = -1f, xActivacion = -1f, topePlataformaArena = -1f;

            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    char ch = Celda(x, y);
                    var celda = new Vector3Int(x, y, 0);
                    var pos = new Vector3(x + 0.5f, y, 0f);
                    switch (ch)
                    {
                        case '#':
                            suelo.SetTile(celda, TileDe(SpriteSuelo(x, y), true));
                            if (!Solido(x, y + 1) && y + 1 < H)
                                pasto.SetTile(new Vector3Int(x, y + 1, 0), TileDe(SpritePasto(x), false));
                            break;
                        case '~':
                            agua.SetTile(celda, TileDe(Celda(x, y + 1) == '~' ? TileSpr(20, 7) : TileSpr(19, 7), false));
                            break;
                        case '=':
                        case '_':
                            if (Celda(x - 1, y) != ch)
                            {
                                int fin = x;
                                while (Celda(fin + 1, y) == ch) fin++;
                                var col = CrearPlataforma(x, fin, y, ch == '_', plataformas.transform, capaSuelo);
                                if (ch == '_') { plataformasArena.Add(col); topePlataformaArena = y + 1f; }
                            }
                            break;
                        case 'P': inicio = pos; break;
                        case 'e':
                            JuegoLenguajes.Cueva.Editor.ConstructorCueva.PonerRecogible(new GameObject("Recogibles").transform, pos.x, pos.y,
                                JuegoLenguajes.Cueva.Recogible.Tipo.Espada, "espada_objeto");
                            break;
                        case 'o': Instanciar(pf.orco, pos, enemigos.transform); break;
                        case 'c': Instanciar(pf.caracol, pos, enemigos.transform); break;
                        case 'j': Instanciar(pf.jabali, pos, enemigos.transform); break;
                        case 'a': Instanciar(pf.abeja, pos + new Vector3(0f, 0.5f), enemigos.transform); break;
                        case 'k': Instanciar(pf.checkpoint, pos, checkpoints.transform); break;
                        case 'G': posGolem = pos; break;
                        case 'O': posPortal = pos; break;
                        case '|': xMuro = x + 0.5f; break;
                        case '>': xActivacion = x; break;
                    }
                }
            }

            Decorar();
            CrearFondo();

            // ---------------- Jugador
            var jugadorGO = Instanciar(pf.jugador, inicio, null);
            var jugador = jugadorGO.GetComponent<JugadorVida>();
            var puntoInicio = new GameObject("PuntoInicio").transform;
            puntoInicio.position = inicio;

            // ---------------- Camara
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.56f, 0.87f, 0.89f);
            camGO.AddComponent<AudioListener>();
            camGO.transform.position = new Vector3(inicio.x + 6f, 8f, -10f);
            var seguir = camGO.AddComponent<CamaraSeguimiento>();
            seguir.objetivo = jugadorGO.transform;
            seguir.minX = 0f;
            seguir.maxX = W;
            seguir.minY = 8f;
            seguir.maxY = 11f;
            var cielo = NuevoSprite("Cielo", Cuadro(CIELO, 0), -100, camGO.transform);
            cielo.transform.localPosition = new Vector3(0f, 0f, 20f);
            cielo.transform.localScale = Vector3.one * 1.1f;

            var musica = new GameObject("Musica").AddComponent<AudioSource>();
            musica.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Comun/musica_superficie.wav");
            musica.loop = true;
            musica.volume = 0.4f;

            // ---------------- Arena del jefe
            var arenaGO = new GameObject("ArenaJefe");
            var arena = arenaGO.AddComponent<ArenaJefe>();
            float sueloArena = 4f;
            int xDer = Mathf.CeilToInt(xMuro) + 1;
            while (xDer < W && !Solido(xDer, (int)sueloArena)) xDer++;
            arena.xIzquierda = xMuro + 0.5f;
            arena.xDerecha = xDer;
            arena.xActivacion = xActivacion;
            arena.sueloY = sueloArena;
            arena.alturaPlataforma = topePlataformaArena > 0f ? topePlataformaArena - sueloArena : 3f;
            arena.centroCamara = new Vector2((xMuro - 0.5f + xDer) * 0.5f, 8f);
            arena.plataformas = plataformasArena.ToArray();
            arena.muroEntrada = CrearMuro(xMuro, sueloArena, arenaGO.transform, capaSuelo);

            var golemGO = Instanciar(pf.golem, posGolem, arenaGO.transform);
            var golem = golemGO.GetComponent<JefeGolem>();
            arena.jefe = golem;

            var laserGO = NuevoSprite("Laser", Cuadro(GOLEM_LASER, 9), 16, arenaGO.transform);
            Animador(laserGO, "",
                A("Carga", Cuadros(GOLEM_LASER, 1, 8), 16f, false),
                A("Rayo", Cuadros(GOLEM_LASER, 9, 6), 14f));
            var laser = laserGO.AddComponent<LaserGolem>();
            var aviso = NuevoSprite("AvisoLaser", Cuadro(GEN + "pixel.png", 0), 14, arenaGO.transform);
            aviso.GetComponent<SpriteRenderer>().color = new Color(1f, 0.15f, 0.15f, 0.6f);
            aviso.GetComponent<SpriteRenderer>().enabled = false;
            laser.aviso = aviso.GetComponent<SpriteRenderer>();
            laser.largo = arena.xDerecha - arena.xIzquierda + 2f;
            laserGO.GetComponent<SpriteRenderer>().enabled = false;
            golem.laser = laser;
            EditorUtility.SetDirty(golem);

            var portalGO = Instanciar(pf.portal, posPortal, arenaGO.transform);
            arena.portal = portalGO.GetComponent<Portal>();

            // ---------------- Gestor + HUD
            var gestorGO = new GameObject("GestorNivel");
            var gestor = gestorGO.AddComponent<GestorNivel>();
            gestor.jugador = jugador;
            gestor.puntoInicio = puntoInicio;
            gestor.alturaCaida = 2.6f;

            ConstruirHUD();
        }

        static Tilemap NuevoTilemap(string nombre, Transform padre, int orden)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var tm = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = orden;
            return tm;
        }

        /// <summary>Elige el tile de suelo segun sus vecinos (borde, esquina o relleno).</summary>
        static Sprite SpriteSuelo(int x, int y)
        {
            bool arriba = Solido(x, y + 1), izq = Solido(x - 1, y), der = Solido(x + 1, y);
            if (!arriba)
            {
                int c = !izq ? 0 : !der ? 4 : 1 + (x % 3);
                return TileSpr(1, c);
            }
            int fila = 2 + ((x + y) % 2);
            int col = !izq ? 0 : !der ? 4 : 1 + ((x * 7 + y * 3) % 3);
            return TileSpr(fila, col);
        }

        static Sprite SpritePasto(int x)
        {
            bool izq = Solido(x - 1, 0) && SuperficieY(x - 1) == SuperficieY(x);
            bool der = Solido(x + 1, 0) && SuperficieY(x + 1) == SuperficieY(x);
            int c = !izq ? 0 : !der ? 4 : 1 + (x % 3);
            return TileSpr(0, c);
        }

        static int SuperficieY(int x)
        {
            int y = 0;
            while (y < H && Celda(x, y) == '#') y++;
            return y;
        }

        static Collider2D CrearPlataforma(int x0, int x1, int y, bool piedra, Transform padre, int capa)
        {
            int largo = x1 - x0 + 1;
            var go = new GameObject(piedra ? "PlataformaPiedra" : "PlataformaMadera");
            go.transform.SetParent(padre, false);
            go.transform.position = new Vector3(x0, y, 0f);
            go.layer = capa;
            for (int i = 0; i < largo; i++)
            {
                Sprite s;
                if (piedra) s = TileSpr(15, i == 0 ? 11 : i == largo - 1 ? 13 : 12);
                else s = TileSpr(6, i == 0 ? 5 : i == largo - 1 ? 7 : 6);
                var t = NuevoSprite("Tramo", s, 0, go.transform);
                t.transform.localPosition = new Vector3(i + 0.5f, 0.5f, 0f);
            }
            var col = go.AddComponent<BoxCollider2D>();
            float grosor = 0.45f;
            col.size = new Vector2(largo, grosor);
            col.offset = new Vector2(largo * 0.5f, 1f - grosor * 0.5f);
            col.usedByEffector = true;
            var ef = go.AddComponent<PlatformEffector2D>();
            ef.useOneWay = true;
            ef.surfaceArc = 160f;
            return col;
        }

        static GameObject CrearMuro(float x, float sueloY, Transform padre, int capa)
        {
            var go = new GameObject("MuroEntrada");
            go.transform.SetParent(padre, false);
            go.transform.position = new Vector3(x, sueloY, 0f);
            go.layer = capa;
            for (int i = 0; i < 12; i++)
            {
                var t = NuevoSprite("Piedra", TileSpr(12 + (i % 2), 10 + (i % 3)), 1, go.transform);
                t.transform.localPosition = new Vector3(0f, i + 0.5f, 0f);
            }
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 14f);
            col.offset = new Vector2(0f, 7f);
            return go;
        }

        static void Decorar()
        {
            var raiz = new GameObject("Decoracion").transform;
            var azar = new System.Random(7);
            int x = 3;
            while (x < W - 10)
            {
                int sup = SuperficieY(x);
                bool plano = sup > 0 && sup < 10;
                for (int k = -3; k <= 3 && plano; k++) plano = SuperficieY(x + k) == sup;
                if (plano)
                {
                    bool arbusto = azar.NextDouble() < 0.65;
                    var spr = arbusto
                        ? S(TILES, "Arbusto_" + azar.Next(0, 5))
                        : S(TILES, "Roca_" + azar.Next(0, 3));
                    var go = NuevoSprite(arbusto ? "Arbusto" : "Roca", spr, arbusto ? -20 : -19, raiz);
                    go.transform.position = new Vector3(x + 0.5f, sup - 0.15f, 0f);
                    if (arbusto) go.GetComponent<SpriteRenderer>().color = new Color(0.85f, 0.9f, 0.85f);
                    x += azar.Next(7, 13);
                }
                else x += 2;
            }

            // Arboles grandes al fondo y plantas pequenas sobre el pasto
            for (x = 7; x < W - 12; x += azar.Next(13, 22))
            {
                int sup = SuperficieY(x);
                if (sup <= 0 || sup >= 10 || SuperficieY(x - 1) != sup || SuperficieY(x + 1) != sup) continue;
                var tronco = NuevoSprite("Tronco", S(TILES, "Tronco"), -30, raiz);
                tronco.transform.position = new Vector3(x + 0.5f, sup - 0.2f, 0f);
                bool volteado = azar.Next(2) == 0;
                var copa = NuevoSprite("Copa", S(TILES, "TroncoCopa"), -30, tronco.transform);
                copa.transform.localPosition = new Vector3(volteado ? 0.5f : -0.5f, 6f, 0f);
                Object.Instantiate(copa, tronco.transform).transform.localPosition += Vector3.up * 4f;   // hasta salir de camara
                foreach (var r in tronco.GetComponentsInChildren<SpriteRenderer>())
                {
                    r.color = new Color(0.5f, 0.58f, 0.55f);
                    r.flipX = volteado;
                }
            }
            var plantas = new[] { "HongoGrande_0", "HongoGrande_1", "HongoChico_0", "HongoChico_1", "FlorAzul", "Lavanda", "Helecho", "Lavanda", "FlorAzul", "HongoChico_0" };
            for (x = 5; x < W - 9; x += azar.Next(3, 8))
            {
                int sup = SuperficieY(x);
                if (sup <= 0 || sup >= 10) continue;
                string cual = plantas[azar.Next(plantas.Length)];
                var planta = NuevoSprite(cual, S(TILES, cual), -6, raiz);
                planta.transform.position = new Vector3(x + 0.5f, sup - 0.1f, 0f);
                planta.GetComponent<SpriteRenderer>().flipX = azar.Next(2) == 0;
            }
        }

        static void CrearFondo()
        {
            var raiz = new GameObject("Fondo").transform;
            CapaArboles(raiz, "ArbolesLejanos", "Arboles_Claros", 0.82f, -90, 3.2f, new Color(0.85f, 0.95f, 0.95f));
            CapaArboles(raiz, "ArbolesCercanos", "Arboles_Oscuros", 0.62f, -80, 2.2f, Color.white);
        }

        static void CapaArboles(Transform padre, string nombre, string sprite, float factor, int orden, float y, Color color)
        {
            var capa = new GameObject(nombre);
            capa.transform.SetParent(padre, false);
            var par = capa.AddComponent<Parallax>();
            par.factorX = factor;
            par.factorY = factor;
            // izquierda + centro repetido + derecha, sin huecos entre piezas
            float alcance = W * (1f - factor) + 48f, x = -14f;
            void Pieza(string parte)
            {
                var s = S(ARBOLES, $"{sprite}_{parte}");
                var go = NuevoSprite(nombre + "_" + parte, s, orden, capa.transform);
                go.transform.localPosition = new Vector3(x, y, 0f);
                go.GetComponent<SpriteRenderer>().color = color;
                x += s.bounds.size.x - 0.02f;
            }
            for (int bosque = 0; x < alcance; bosque++)
            {
                Pieza("Izq");
                for (int i = 0; i < 2 + bosque % 3; i++) Pieza("Centro");
                Pieza("Der");
                x -= 5f + bosque % 2 * 2f;               // los bordes de un bosque se montan sobre el siguiente
            }
        }

        // ================================================================== HUD
        static Font fuente;

        static RectTransform Colocar(GameObject go, Vector2 ancla, Vector2 pos, Vector2 tam)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = ancla;
            rt.pivot = ancla;
            rt.anchoredPosition = pos;
            rt.sizeDelta = tam;
            return rt;
        }

        static GameObject UI(string nombre, Transform padre)
        {
            var go = new GameObject(nombre, typeof(RectTransform));
            go.transform.SetParent(padre, false);
            return go;
        }

        static Image Imagen(Transform padre, string nombre, Sprite s, Vector2 ancla, Vector2 pos, Vector2 tam, bool rebanada = false)
        {
            var go = UI(nombre, padre);
            Colocar(go, ancla, pos, tam);
            var img = go.AddComponent<Image>();
            img.sprite = s;
            img.raycastTarget = false;
            if (rebanada) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 3f; }
            else img.preserveAspect = true;
            return img;
        }

        static Text Texto(Transform padre, string nombre, string contenido, int tam, Color color, TextAnchor alineado, Vector2 ancla, Vector2 pos, Vector2 caja, bool sombra = true)
        {
            var go = UI(nombre, padre);
            Colocar(go, ancla, pos, caja);
            var t = go.AddComponent<Text>();
            t.font = fuente;
            t.text = contenido;
            t.fontSize = tam;
            t.color = color;
            t.alignment = alineado;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (sombra)
            {
                var o = go.AddComponent<Outline>();
                o.effectColor = new Color(0f, 0f, 0f, 0.85f);
                o.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        static void Tecla(Transform padre, string letra, Vector2 pos, float ancho = 42f)
        {
            var img = Imagen(padre, "Tecla_" + letra, S(GEN + "tecla.png", "tecla_0"), new Vector2(0f, 1f), pos, new Vector2(ancho, 42f), true);
            Texto(img.transform, "Letra", letra, 20, new Color(0.15f, 0.12f, 0.18f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(ancho, 40f), false).fontStyle = FontStyle.Bold;
        }

        static void ConstruirHUD()
        {
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var crema = new Color(0.96f, 0.92f, 0.8f);
            var dorado = new Color(1f, 0.82f, 0.35f);

            var canvasGO = new GameObject("HUD", typeof(RectTransform));
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var esc = canvasGO.AddComponent<CanvasScaler>();
            esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            esc.referenceResolution = new Vector2(1280f, 720f);
            esc.matchWidthOrHeight = 0.5f;
            var hud = canvasGO.AddComponent<HUDNivel>();
            var t = canvasGO.transform;
            var arriba = new Vector2(0f, 1f);

            // Corazones, alma y puntaje: HUD comun del juego
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Comun/HUDJugador.prefab"));

            // Efectos activos
            var fila = UI("Efectos", t);
            Colocar(fila, arriba, new Vector2(32f, -108f), new Vector2(480f, 40f));
            var hl = fila.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 8f;
            hl.childForceExpandWidth = false;
            hl.childControlWidth = false;
            hl.childControlHeight = false;
            var iconos = new[] { S(CARACOL_CAMINAR, "Caracol_Icono"), S(ABEJA_VOLAR, "Abeja_Icono"), Cuadro(FLECHA, 0) };
            var nombres = new[] { "Lento", "Salto -", "Flechas +" };
            var colores = new[] { new Color(0.45f, 0.65f, 1f), new Color(1f, 0.85f, 0.3f), new Color(1f, 0.55f, 0.25f) };
            for (int i = 0; i < 3; i++)
            {
                var slot = Imagen(fila.transform, "Efecto_" + nombres[i], S(GEN + "panel.png", "panel_0"), arriba, Vector2.zero, new Vector2(150f, 40f), true);
                slot.color = new Color(colores[i].r, colores[i].g, colores[i].b, 0.9f);
                Imagen(slot.transform, "Icono", iconos[i], new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(30f, 30f));
                Texto(slot.transform, "Nombre", nombres[i], 14, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(70f, 30f));
                hud.textosEfecto[i] = Texto(slot.transform, "Tiempo", "0s", 16, Color.white, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(40f, 30f));
                hud.slotsEfecto[i] = slot.gameObject;
                slot.gameObject.SetActive(false);
            }

            // Recordatorio de teclas (abajo a la izquierda)
            var pista = UI("Pista", t);
            hud.pistaTeclas = pista;
            Colocar(pista, Vector2.zero, new Vector2(20f, 16f), new Vector2(400f, 42f));
            float xp = 0f;
            foreach (var (tecla, accion, ancho) in new[] { ("J", "Espada", 42f), ("K", "Arco", 42f), ("Q", "Curar", 42f), ("ESC", "Pausa", 56f) })
            {
                Tecla(pista.transform, tecla, new Vector2(xp, 0f), ancho);
                Texto(pista.transform, accion, accion, 18, crema, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(xp + ancho + 8f, 0f), new Vector2(80f, 30f));
                xp += ancho + 82f;
            }

            // Barra del jefe
            var barra = UI("BarraJefe", t);
            Colocar(barra, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(660f, 70f));
            hud.nombreJefe = Texto(barra.transform, "Nombre", "MECHA-STONE GOLEM", 22, dorado, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(660f, 28f));
            var marco = Imagen(barra.transform, "Marco", S(GEN + "barra_marco.png", "barra_marco_0"), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(660f, 34f), true);
            var pixel = S(GEN + "pixel.png", "pixel_0");
            hud.rellenoJefeRetraso = Imagen(marco.transform, "Retraso", pixel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 18f));
            hud.rellenoJefeRetraso.preserveAspect = false;
            hud.rellenoJefeRetraso.type = Image.Type.Filled;
            hud.rellenoJefeRetraso.fillMethod = Image.FillMethod.Horizontal;
            hud.rellenoJefeRetraso.color = new Color(1f, 0.9f, 0.6f);
            hud.rellenoJefe = Imagen(marco.transform, "Vida", pixel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 18f));
            hud.rellenoJefe.preserveAspect = false;
            hud.rellenoJefe.type = Image.Type.Filled;
            hud.rellenoJefe.fillMethod = Image.FillMethod.Horizontal;
            hud.rellenoJefe.color = new Color(0.86f, 0.2f, 0.25f);
            hud.barraJefe = barra;

            // Mensajes
            hud.mensaje = Texto(t, "Mensaje", "", 28, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(900f, 40f));

            // Pausa
            var pausa = Imagen(t, "Pausa", S(GEN + "pixel.png", "pixel_0"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f));
            pausa.preserveAspect = false;
            pausa.color = new Color(0f, 0f, 0f, 0.6f);
            Texto(pausa.transform, "Texto", "PAUSA\n\n<size=22>ESC  —  Continuar\nR  —  Reiniciar nivel</size>", 48, crema, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 300f)).supportRichText = true;
            hud.panelPausa = pausa.gameObject;

            ConstruirPanelControles(t, crema, dorado);

            // Fundido (siempre encima)
            var fundido = Imagen(t, "Fundido", S(GEN + "pixel.png", "pixel_0"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f));
            fundido.preserveAspect = false;
            fundido.color = new Color(0f, 0f, 0f, 0f);
            hud.fundido = fundido;
        }

        static void ConstruirPanelControles(Transform t, Color crema, Color dorado)
        {
            var raiz = UI("PanelControles", t);
            Colocar(raiz, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
            var pc = raiz.AddComponent<PanelControles>();

            var oscuro = Imagen(raiz.transform, "Oscurecer", S(GEN + "pixel.png", "pixel_0"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f));
            oscuro.preserveAspect = false;
            oscuro.color = new Color(0f, 0f, 0f, 0.45f);

            var panel = Imagen(oscuro.transform, "Panel", S(GEN + "panel.png", "panel_0"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 650f), true);
            var p = panel.transform;
            var izq = new Vector2(0f, 1f);
            Texto(p, "Titulo", "NIVEL 1 — LA SUPERFICIE", 36, dorado, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(780f, 44f));
            Texto(p, "Sub", "CONTROLES", 20, crema, TextAnchor.MiddleLeft, izq, new Vector2(40f, -80f), new Vector2(300f, 30f));

            float y = -118f;
            Tecla(p, "A", new Vector2(40f, y)); Tecla(p, "D", new Vector2(88f, y));
            Texto(p, "o", "o", 18, crema, TextAnchor.MiddleCenter, izq, new Vector2(132f, y - 6f), new Vector2(30f, 30f));
            Tecla(p, "←", new Vector2(166f, y)); Tecla(p, "→", new Vector2(214f, y));
            Texto(p, "Mover", "Moverse", 22, Color.white, TextAnchor.MiddleLeft, izq, new Vector2(280f, y - 6f), new Vector2(460f, 30f));

            y -= 54f;
            Tecla(p, "ESPACIO", new Vector2(40f, y), 216f);
            Texto(p, "Saltar", "Saltar  <size=16><color=#c8c0b0>(mantén = más alto)</color></size>", 22, Color.white, TextAnchor.MiddleLeft, izq, new Vector2(280f, y - 6f), new Vector2(480f, 30f)).supportRichText = true;

            void Fila(string tecla, string texto)
            {
                y -= 50f;
                Tecla(p, tecla, new Vector2(40f, y));
                Texto(p, "Accion_" + tecla, texto, 22, Color.white, TextAnchor.MiddleLeft, izq, new Vector2(280f, y - 6f), new Vector2(480f, 30f)).supportRichText = true;
            }
            Fila("J", "<color=#ffd35a>ESPADA</color>  <size=16><color=#c8c0b0>(W + J arriba · S + J en el aire, abajo)</color></size>");
            Fila("K", "<color=#ffd35a>ARCO</color>  <size=16><color=#c8c0b0>(gasta alma; los espadazos la recuperan)</color></size>");
            Fila("Q", "Curarte  <size=16><color=#c8c0b0>(mantén quieto: 3 de alma = 1 corazón)</color></size>");

            y -= 54f;
            Tecla(p, "ESC", new Vector2(40f, y), 64f);
            Texto(p, "Pausa", "Pausa", 22, Color.white, TextAnchor.MiddleLeft, izq, new Vector2(280f, y - 6f), new Vector2(460f, 30f));

            // Enemigos
            y -= 62f;
            Texto(p, "SubEnemigos", "CUIDADO CON...", 20, crema, TextAnchor.MiddleLeft, izq, new Vector2(40f, y), new Vector2(300f, 30f));
            y -= 40f;
            var info = new[]
            {
                (S(ORCO + "Orc_Idle.png", "Orc_Icono"), "Orco", "quita ½ corazón"),
                (S(CARACOL_CAMINAR, "Caracol_Icono"), "Caracol", "te vuelve LENTO"),
                (S(ABEJA_VOLAR, "Abeja_Icono"), "Abeja", "saltas MENOS"),
                (S(JABALI_IDLE, "Jabali_Icono"), "Jabalí", "derrótalo: ¡flechas rápidas!"),
            };
            for (int i = 0; i < info.Length; i++)
            {
                float x = 40f + (i % 2) * 380f;
                float yy = y - (i / 2) * 56f;
                Imagen(p, "Icono_" + info[i].Item2, info[i].Item1, izq, new Vector2(x, yy), new Vector2(48f, 48f));
                Texto(p, "Info_" + info[i].Item2, $"<color=#ffd35a>{info[i].Item2}:</color> {info[i].Item3}", 19, Color.white, TextAnchor.MiddleLeft,
                    izq, new Vector2(x + 58f, yy - 10f), new Vector2(300f, 30f)).supportRichText = true;
            }

            pc.textoContinuar = Texto(p, "Continuar", "Presiona cualquier tecla para comenzar", 22, dorado, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(700f, 30f));
            pc.panel = oscuro.gameObject;
        }

        static void CrearCarpeta(string ruta)
        {
            ruta = ruta.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(ruta)) return;
            string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
            CrearCarpeta(padre);
            AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        }
    }
}
