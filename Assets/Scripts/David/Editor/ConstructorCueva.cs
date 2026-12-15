using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using JuegoLenguajes.Comun;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace JuegoLenguajes.Cueva.Editor
{
    /// <summary>
    /// Arma desde cero los sprites, animaciones, prefabs y la escena de la cueva.
    /// Menú: Cueva > Reconstruir nivel. OJO: sobrescribe los cambios hechos a mano en la escena y los prefabs.
    /// </summary>
    public static class ConstructorCueva
    {
        const string RutaEscena = "Assets/Scenes/Nivel2.unity";
        const string SprComun = "Assets/Sprites/Comun/Caballero/", SprDavid = "Assets/Sprites/David/";
        const string AniComun = "Assets/Animaciones/Comun/Caballero/", AniDavid = "Assets/Animaciones/David/Cueva/";
        const string PreComun = "Assets/Prefabs/Comun/", PreDavid = "Assets/Prefabs/David/";
        const string AudComun = "Assets/Audio/Comun/", AudDavid = "Assets/Audio/David/";
        const int CapaSuelo = 6, CapaJugador = 7;

        [Serializable] class Plano { public int ancho, alto; public int[] solido, borde, pared; }

        static Material lit, unlit;
        static Transform raiz;
        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

        [MenuItem("Cueva/Reconstruir nivel")]
        static void Menu()
        {
            if (File.Exists(RutaEscena) && !EditorUtility.DisplayDialog("Reconstruir la cueva",
                "Se volverán a generar la escena Nivel2 (la cueva) y sus prefabs. Los cambios hechos a mano en ellos se perderán.", "Reconstruir", "Cancelar")) return;
            Construir();
        }

        public static void Construir()
        {
            foreach (var c in new[] { AniComun, AniDavid, PreComun, PreComun + "Resources/", PreDavid }) Directory.CreateDirectory(c);
            AssetDatabase.Refresh();
            Preparar();

            var plano = JsonUtility.FromJson<Plano>(File.ReadAllText(SprDavid + "Cueva/nivel_cueva.json"));
            ImportarSprites(plano);
            CrearPrefabs();
            CrearEscena(plano);
            AssetDatabase.SaveAssets();
            Debug.Log("CUEVA: nivel construido");
        }

        /// <summary>Carga materiales y prefabs ya creados (también lo usan los constructores de los otros niveles).</summary>
        public static void Preparar()
        {
            const string mat = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/";
            lit = AssetDatabase.LoadAssetAtPath<Material>(mat + "Sprite-Lit-Default.mat");
            unlit = AssetDatabase.LoadAssetAtPath<Material>(mat + "Sprite-Unlit-Default.mat");
            prefabs.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Comun", "Assets/Prefabs/David" }))
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                prefabs[p.name] = p;
            }
        }

        // ------------------------------------------------------------------ Sprites

        static void ImportarSprites(Plano plano)
        {
            foreach (var ruta in Directory.GetFiles(SprComun, "*.png").Concat(Directory.GetFiles(SprDavid, "*.png", SearchOption.AllDirectories)))
            {
                string p = ruta.Replace('\\', '/'), n = Path.GetFileNameWithoutExtension(p);
                var tam = TamanoPng(p);
                if (n == "cueva_tiles") ImportarTiles(p, plano);
                else if (n.StartsWith("caballero_")) Tira(p, tam, 64, 40, new Vector2(0.445f, 0.2f));
                else if (n.StartsWith("orco_")) Tira(p, tam, 64, 45, new Vector2(0.53f, 13f / 45f));
                else if (n.StartsWith("verdugo_")) Tira(p, tam, 100, 100, new Vector2(0.475f, 0.17f));
                else if (n.StartsWith("espectro_")) Tira(p, tam, 34, 34, new Vector2(0.47f, 0.41f));
                else if (n == "geiser") Tira(p, tam, 32, 96, new Vector2(0.5f, 0f));
                else if (n == "corte") Tira(p, tam, 44, 40, new Vector2(0.5f, 0.5f));
                else
                {
                    var pivote = new Vector2(0.5f, 0.5f);
                    if (n.StartsWith("techo") || n == "estalactita" || n.StartsWith("viga") || n == "elevador") pivote.y = 1f;
                    if (n.StartsWith("roca") || n.StartsWith("arb") || n == "ruina" || n == "puerta" || n == "cristales" || n == "soporte" || n == "barricada" || n == "reja" || n == "espada_objeto" || n == "brillo") pivote.y = 0f;
                    Configurar(p, SpriteImportMode.Single, pivote, 16f);
                }
            }
        }

        static Vector2Int TamanoPng(string ruta)
        {
            var b = new byte[24];
            using (var f = File.OpenRead(ruta)) f.Read(b, 0, 24);
            return new Vector2Int(b[16] << 24 | b[17] << 16 | b[18] << 8 | b[19], b[20] << 24 | b[21] << 16 | b[22] << 8 | b[23]);
        }

        static TextureImporter Configurar(string ruta, SpriteImportMode modo, Vector2 pivote, float ppu)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = modo;
            imp.spritePixelsPerUnit = ppu;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.maxTextureSize = 4096;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivote;
            s.spriteGenerateFallbackPhysicsShape = false;
            imp.SetTextureSettings(s);
            imp.SaveAndReimport();
            return imp;
        }

        static void Tira(string ruta, Vector2Int tam, int ancho, int alto, Vector2 pivote)
        {
            string n = Path.GetFileNameWithoutExtension(ruta);
            var cortes = Enumerable.Range(0, tam.x / ancho).Select(i => ($"{n}_{i}", new Rect(i * ancho, 0, ancho, alto)));
            Cortar(ruta, cortes, pivote, 16f);
        }

        static void ImportarTiles(string ruta, Plano plano)
        {
            var usados = new HashSet<(int, int)>();
            foreach (var lista in new[] { plano.solido, plano.borde, plano.pared })
                for (int i = 0; i < lista.Length; i += 4) usados.Add((lista[i + 2], lista[i + 3]));
            // 15.97 px por unidad: cada tile mide un pelo más que su celda y no se ven rendijas.
            Cortar(ruta, usados.OrderBy(u => u).Select(u => ($"t_{u.Item1}_{u.Item2}", new Rect(u.Item1 * 16, 1024 - (u.Item2 + 1) * 16, 16, 16))), new Vector2(0.5f, 0.5f), 15.97f);
        }

        static void Cortar(string ruta, IEnumerable<(string nombre, Rect rect)> cortes, Vector2 pivote, float ppu)
        {
            var imp = Configurar(ruta, SpriteImportMode.Multiple, pivote, ppu);
            var fabrica = new SpriteDataProviderFactories();
            fabrica.Init();
            var datos = fabrica.GetSpriteEditorDataProviderFromObject(imp);
            datos.InitSpriteEditorDataProvider();
            // Se conservan los identificadores previos para no romper referencias al reconstruir.
            var previos = datos.GetSpriteRects().GroupBy(r => r.name).ToDictionary(g => g.Key, g => g.First().spriteID);
            var rects = cortes.Select(c => new SpriteRect
            {
                name = c.nombre, rect = c.rect, pivot = pivote, alignment = SpriteAlignment.Custom,
                spriteID = previos.TryGetValue(c.nombre, out var id) ? id : GUID.Generate()
            }).ToArray();
            datos.SetSpriteRects(rects);
            var nombres = datos.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nombres?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            datos.Apply();
            imp.SaveAndReimport();
        }

        public static Sprite Spr(string ruta)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(ruta + ".png");
            if (s == null) Debug.LogError("CUEVA: falta el sprite " + ruta);
            return s;
        }

        static Sprite Cueva(string n) => Spr(SprDavid + "Cueva/" + n);

        public static Sprite[] Cuadros(string ruta, params int[] indices)
        {
            string n = Path.GetFileName(ruta);
            var todos = AssetDatabase.LoadAllAssetsAtPath(ruta + ".png").OfType<Sprite>().ToDictionary(s => s.name);
            if (indices.Length == 0) indices = Enumerable.Range(0, todos.Count).ToArray();
            return indices.Select(i => todos[$"{n}_{i}"]).ToArray();
        }

        public static AudioClip Aud(string ruta)
        {
            var a = AssetDatabase.LoadAssetAtPath<AudioClip>(ruta + ".wav");
            if (a == null) Debug.LogError("CUEVA: falta el audio " + ruta);
            return a;
        }

        // ------------------------------------------------------------------ Animaciones

        class Estado
        {
            public string nombre; public Sprite[] cuadros; public float[] tiempos; public bool bucle;
            public Estado(string n, Sprite[] c, bool b, params float[] t) { nombre = n; cuadros = c; bucle = b; tiempos = t; }
        }

        static AnimatorController Controlador(string carpeta, string nombre, params Estado[] estados)
        {
            string ruta = carpeta + nombre + ".controller";
            // Se reutilizan los archivos existentes: otros niveles apuntan a ellos.
            var control = AssetDatabase.LoadAssetAtPath<AnimatorController>(ruta);
            if (control == null) control = AnimatorController.CreateAnimatorControllerAtPath(ruta);
            var maquina = control.layers[0].stateMachine;
            foreach (var viejo in maquina.states) maquina.RemoveState(viejo.state);
            foreach (var e in estados)
            {
                string rutaClip = $"{carpeta}{nombre}_{e.nombre}.anim";
                var clip = new AnimationClip { frameRate = 60 };
                var claves = new List<ObjectReferenceKeyframe>();
                float t = 0f;
                for (int i = 0; i < e.cuadros.Length; i++)
                {
                    claves.Add(new ObjectReferenceKeyframe { time = t, value = e.cuadros[i] });
                    t += e.tiempos[Mathf.Min(i, e.tiempos.Length - 1)];
                }
                claves.Add(new ObjectReferenceKeyframe { time = t, value = e.cuadros.Last() });
                AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), claves.ToArray());
                var ajustes = AnimationUtility.GetAnimationClipSettings(clip);
                ajustes.loopTime = e.bucle;
                AnimationUtility.SetAnimationClipSettings(clip, ajustes);
                clip.name = $"{nombre}_{e.nombre}";
                var previo = AssetDatabase.LoadAssetAtPath<AnimationClip>(rutaClip);
                if (previo == null) AssetDatabase.CreateAsset(clip, rutaClip);
                else { EditorUtility.CopySerialized(clip, previo); clip = previo; }
                var estado = maquina.AddState(e.nombre);
                estado.motion = clip;
                estado.writeDefaultValues = false;
            }
            return control;
        }

        // ------------------------------------------------------------------ Ayudas

        /// <summary>Rellena los campos [SerializeField] de un componente: Poner(c, "campo", valor, ...).</summary>
        public static T Poner<T>(T componente, params object[] pares) where T : Component
        {
            var so = new SerializedObject(componente);
            for (int i = 0; i < pares.Length; i += 2)
            {
                string campo = (string)pares[i];
                var p = so.FindProperty(campo);
                if (p == null) { Debug.LogError($"CUEVA: {typeof(T).Name} no tiene el campo {campo}"); continue; }
                Asignar(p, pares[i + 1]);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return componente;
        }

        static void Asignar(SerializedProperty p, object v)
        {
            switch (v)
            {
                case null: p.objectReferenceValue = null; break;
                case bool b: p.boolValue = b; break;
                case Enum e: p.enumValueIndex = Convert.ToInt32(e); break;
                case int n: if (p.propertyType == SerializedPropertyType.Float) p.floatValue = n; else p.intValue = n; break;
                case float f: p.floatValue = f; break;
                case string s: p.stringValue = s; break;
                case Vector2 v2: p.vector2Value = v2; break;
                case Rect r: p.rectValue = r; break;
                case Array lista:
                    p.arraySize = lista.Length;
                    for (int i = 0; i < lista.Length; i++) Asignar(p.GetArrayElementAtIndex(i), lista.GetValue(i));
                    break;
                case UnityEngine.Object o: p.objectReferenceValue = o; break;
                default: Debug.LogError("CUEVA: tipo no soportado " + v.GetType()); break;
            }
        }

        public static GameObject Nuevo(string nombre, Transform padre = null, float x = 0, float y = 0)
        {
            var g = new GameObject(nombre);
            if (padre != null) g.transform.SetParent(padre, false);
            g.transform.localPosition = new Vector3(x, y);
            return g;
        }

        public static SpriteRenderer Dibujo(GameObject g, Sprite s, int orden, Material m = null)
        {
            var r = g.AddComponent<SpriteRenderer>();
            r.sprite = s;
            r.sortingOrder = orden;
            r.sharedMaterial = m ?? lit;
            return r;
        }

        public static Light2D Luz(Transform padre, float x, float y, Color color, float intensidad, float radio)
        {
            var l = Nuevo("Luz", padre, x, y).AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = color;
            l.intensity = intensidad;
            l.pointLightInnerRadius = 0f;
            l.pointLightOuterRadius = radio;
            l.falloffIntensity = 0.6f;
            return l;
        }

        static BoxCollider2D Caja(GameObject g, Vector2 centro, Vector2 tam, bool trigger)
        {
            var c = g.AddComponent<BoxCollider2D>();
            c.offset = centro;
            c.size = tam;
            c.isTrigger = trigger;
            return c;
        }

        static GameObject Guardar(GameObject g, string carpeta)
        {
            var p = PrefabUtility.SaveAsPrefabAsset(g, carpeta + g.name + ".prefab");
            UnityEngine.Object.DestroyImmediate(g);
            return prefabs[p.name] = p;
        }

        public static GameObject Colocar(string prefab, Transform padre, float x, float y)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[prefab], padre);
            g.transform.localPosition = new Vector3(x, y);
            return g;
        }

        static GameObject Particulas(string nombre, Color a, Color b, int cantidad, float rapidez, float gravedad, float vida, float tamano, string carpeta)
        {
            var g = Nuevo(nombre);
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.duration = 0.3f; m.loop = false;
            m.startLifetime = new ParticleSystem.MinMaxCurve(vida * 0.5f, vida);
            m.startSpeed = new ParticleSystem.MinMaxCurve(rapidez * 0.3f, rapidez);
            m.startSize = new ParticleSystem.MinMaxCurve(tamano * 0.5f, tamano);
            m.startColor = new ParticleSystem.MinMaxGradient(a, b);
            m.gravityModifier = gravedad;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.stopAction = ParticleSystemStopAction.Destroy;
            var e = ps.emission;
            e.rateOverTime = 0f;
            e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)cantidad) });
            var f = ps.shape;
            f.shapeType = ParticleSystemShapeType.Circle;
            f.radius = 0.25f;
            var t = ps.sizeOverLifetime;
            t.enabled = true;
            t.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = unlit;
            r.sortingOrder = 20;
            return Guardar(g, carpeta);
        }

        /// <summary>Brasas que suben sin parar: anuncian la lava del siguiente nivel.</summary>
        static void Brasas(Transform padre)
        {
            var g = Nuevo("Brasas", padre, 0f, 0.2f);
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.3f), new Color(1f, 0.35f, 0.15f));
            m.gravityModifier = -0.06f;
            var e = ps.emission;
            e.rateOverTime = 16f;
            var f = ps.shape;
            f.shapeType = ParticleSystemShapeType.Box;
            f.scale = new Vector3(2.6f, 0.2f, 0.1f);
            f.rotation = new Vector3(-90f, 0f, 0f);
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = unlit;
            r.sortingOrder = 6;
        }

        // ------------------------------------------------------------------ Prefabs

        static void CrearPrefabs()
        {
            LayerMask suelo = 1 << CapaSuelo, jugador = 1 << CapaJugador;
            Rigidbody2D rb;
            SpriteRenderer dib;
            Animator ani;
            var chispas = Particulas("FX_Golpe", Color.white, new Color(1f, 0.85f, 0.5f), 10, 9f, 1f, 0.35f, 0.22f, PreComun);
            var polvo = Particulas("FX_Polvo", new Color(0.75f, 0.85f, 0.9f, 0.8f), new Color(0.5f, 0.6f, 0.7f, 0.6f), 8, 3f, 0.2f, 0.45f, 0.25f, PreComun);
            var curar = Particulas("FX_Alma", new Color(0.6f, 1f, 1f), new Color(0.2f, 0.7f, 0.9f), 24, 4f, -0.5f, 0.9f, 0.25f, PreComun);
            var sombra = Particulas("FX_Muerte", new Color(0.5f, 0.9f, 0.95f), new Color(0.3f, 0.25f, 0.5f), 26, 8f, 0.4f, 0.8f, 0.35f, PreDavid);
            var piedras = Particulas("FX_Piedras", new Color(0.5f, 0.38f, 0.33f), new Color(0.25f, 0.18f, 0.17f), 16, 7f, 2.5f, 0.7f, 0.35f, PreDavid);
            var astillas = Particulas("FX_Astillas", new Color(0.65f, 0.42f, 0.25f), new Color(0.35f, 0.2f, 0.12f), 14, 6f, 2f, 0.6f, 0.3f, PreDavid);

            // --- Comun: corte, flecha y jugador
            var g = Nuevo("Corte");
            g.transform.localScale = Vector3.one * 0.85f;
            var cuadrosCorte = Cuadros(SprComun + "corte");
            Dibujo(g, cuadrosCorte[0], 14, unlit);
            Poner(g.AddComponent<EfectoTemporal>(), "cuadros", cuadrosCorte);
            var corte = Guardar(g, PreComun);

            g = Nuevo("Flecha");
            Dibujo(g, Spr(SprComun + "flecha"), 13, unlit);
            Poner(g.AddComponent<Flecha>(), "sonidoImpacto", Aud(AudComun + "golpe"), "particulas", chispas);
            var flecha = Guardar(g, PreComun);

            string c = SprComun + "caballero_";
            Controlador(AniComun, "Caballero",
                new Estado("Quieto", Cuadros(c + "quieto"), true, 0.12f),
                new Estado("Caminar", Cuadros(c + "caminar"), true, 0.07f),
                new Estado("Saltar", Cuadros(c + "caminar", 1), true, 0.2f),
                new Estado("Caer", Cuadros(c + "caminar", 3), true, 0.2f),
                new Estado("Dash", Cuadros(c + "caminar", 5), true, 0.2f),
                new Estado("Espada1", Cuadros(c + "espada1", 1, 2, 3, 4), false, 0.03f, 0.07f, 0.07f, 0.1f),
                new Estado("Espada2", Cuadros(c + "espada2", 1, 2, 3, 4), false, 0.03f, 0.07f, 0.07f, 0.1f),
                new Estado("Arco", Cuadros(c + "arco", 1, 3, 4, 6, 7), false, 0.04f, 0.05f, 0.05f, 0.1f, 0.16f),
                new Estado("Curar", Cuadros(c + "muerte", 1, 1), true, 0.2f),
                new Estado("Dano", Cuadros(c + "dano"), false, 0.1f),
                new Estado("Muerte", Cuadros(c + "muerte"), false, 0.14f));

            g = Nuevo("Jugador");
            ArmarJugador(g);
            Guardar(g, PreComun);
            CrearHUD();
            CrearInterfaz();

            // --- Enemigos
            c = SprDavid + "Orco/orco_";
            var animOrco = Controlador(AniDavid, "Orco",
                new Estado("Quieto", Cuadros(c + "quieto"), true, 0.13f),
                new Estado("Caminar", Cuadros(c + "caminar"), true, 0.09f),
                new Estado("Ataque1", Cuadros(c + "ataque1"), false, 0.14f, 0.28f, 0.07f, 0.07f, 0.2f),
                new Estado("Ataque2", Cuadros(c + "ataque2"), false, 0.14f, 0.28f, 0.07f, 0.07f, 0.2f),
                new Estado("Dano", Cuadros(c + "dano"), false, 0.15f),
                new Estado("Muerte", Cuadros(c + "muerte"), false, 0.14f));
            for (int i = 0; i < 2; i++)
            {
                bool elite = i == 1;
                g = Enemigo(elite ? "OrcoElite" : "Orco", Cuadros(c + "quieto")[0], animOrco, 4f, new Vector2(0f, 0.5f), new Vector2(0.9f, 1f), false, out dib, out ani, out var col);
                if (elite) { g.transform.localScale = Vector3.one * 1.8f; dib.color = new Color(1f, 0.72f, 0.62f); }
                Poner(g.AddComponent<EnemigoOrco>(), "animador", ani, "visual", dib, "cuerpoDanino", col, "puntos", elite ? 300 : 100, "capaSuelo", (int)suelo, "capaJugador", (int)jugador,
                    "sonidoMuerte", Aud(AudDavid + "enemigo_muere"), "particulasMuerte", sombra, "sonidoAtaque", Aud(AudDavid + "orco"),
                    "vidaMaxima", elite ? 22 : 6, "empujeRecibido", elite ? 0f : 5f, "elite", elite, "vision", elite ? 25f : 7f,
                    "velocidadPersecucion", elite ? 3.4f : 4.2f);
                Guardar(g, PreDavid);
            }

            c = SprDavid + "Verdugo/espectro_";
            var animEspectro = Controlador(AniDavid, "Espectro",
                new Estado("Quieto", Cuadros(c + "quieto"), true, 0.12f),
                new Estado("Aparecer", Cuadros(c + "aparecer"), false, 0.08f),
                new Estado("Muerte", Cuadros(c + "muerte"), false, 0.08f));
            g = Enemigo("Espectro", Cuadros(c + "quieto")[0], animEspectro, 0f, Vector2.zero, new Vector2(0.7f, 1f), true, out dib, out ani, out var colE);
            dib.sharedMaterial = unlit;
            g.transform.localScale = Vector3.one * 1.25f;
            Luz(g.transform, 0f, 0f, new Color(0.4f, 0.95f, 1f), 0.9f, 3.2f);
            Poner(g.AddComponent<EnemigoEspectro>(), "animador", ani, "visual", dib, "cuerpoDanino", colE, "capaSuelo", (int)suelo, "capaJugador", (int)jugador,
                "sonidoMuerte", Aud(AudDavid + "enemigo_muere"), "particulasMuerte", curar, "vidaMaxima", 2, "empujeRecibido", 7f);
            var espectro = Guardar(g, PreDavid);

            // --- Estalactita, onda y aviso (los usa el jefe)
            g = Nuevo("Estalactita");
            rb = g.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            rb.freezeRotation = true;
            dib = Dibujo(Nuevo("Visual", g.transform), Cueva("estalactita"), -1);
            Poner(g.AddComponent<Estalactita>(), "visual", dib, "capaJugador", (int)jugador, "capaSuelo", (int)suelo,
                "sonidoRoca", Aud(AudDavid + "roca"), "particulas", piedras);
            var estalactita = Guardar(g, PreDavid);

            g = Nuevo("OndaGuadana");
            Dibujo(g, Spr(SprDavid + "Verdugo/onda"), 11, unlit).color = new Color(0.85f, 0.72f, 1f);
            g.transform.localScale = new Vector3(0.7f, 0.75f, 1f);
            Luz(g.transform, 0f, 0f, new Color(0.7f, 0.5f, 1f), 1f, 4f);
            Poner(g.AddComponent<OndaGuadana>(), "capaJugador", (int)jugador, "capaSuelo", (int)suelo);
            var onda = Guardar(g, PreDavid);

            g = Nuevo("AvisoExplosion");
            Dibujo(g, Spr(SprDavid + "Verdugo/aviso"), 5, unlit).color = new Color(1f, 0.3f, 0.45f, 0.55f);
            var aviso = Guardar(g, PreDavid);

            // --- Jefe
            c = SprDavid + "Verdugo/verdugo_";
            var animJefe = Controlador(AniDavid, "Verdugo",
                new Estado("Quieto", Cuadros(c + "quieto"), true, 0.12f),
                new Estado("AvisoTajo1", Cuadros(c + "tajo1", 0, 1), false, 0.08f, 1f),
                new Estado("Tajo1", Cuadros(c + "tajo1", 2, 3, 4, 5), false, 0.1f, 0.1f, 0.12f, 0.2f),
                new Estado("AvisoTajo2", Cuadros(c + "tajo2", 0, 1, 2), false, 0.07f, 0.07f, 1f),
                new Estado("Tajo2", Cuadros(c + "tajo2", 3, 4, 5, 6), false, 0.1f, 0.1f, 0.12f, 0.2f),
                new Estado("AvisoExplosion", Cuadros(c + "explosion", 2, 4), false, 0.1f, 1f),
                new Estado("Explosion", Cuadros(c + "explosion", 5, 6, 7, 8, 9, 10, 11), false, 0.03f, 0.04f, 0.16f, 0.07f, 0.07f, 0.1f, 0.2f),
                new Estado("Invocar", Cuadros(c + "invocar"), false, 0.1f, 0.12f, 0.15f, 0.4f, 0.2f),
                new Estado("Muerte", Cuadros(c + "muerte"), false, 0.13f));
            g = Enemigo("JefeVerdugo", Cuadros(c + "quieto")[0], animJefe, 0f, new Vector2(0f, 2f), new Vector2(1.5f, 3.6f), true, out dib, out ani, out var colJ);
            Luz(g.transform, 0f, 2f, new Color(0.65f, 0.5f, 1f), 1.1f, 7f);
            Poner(g.AddComponent<JefeVerdugo>(), "animador", ani, "visual", dib, "cuerpoDanino", colJ, "capaSuelo", (int)suelo, "capaJugador", (int)jugador,
                "sonidoMuerte", Aud(AudDavid + "enemigo_muere"), "particulasMuerte", sombra, "vidaMaxima", 96, "puntos", 1000, "empujeRecibido", 0f,
                "prefabAviso", aviso, "prefabOnda", onda.GetComponent<OndaGuadana>(), "prefabEspectro", espectro.GetComponent<EnemigoEspectro>(),
                "prefabEstalactita", estalactita.GetComponent<Estalactita>(), "sonidoRugido", Aud(AudDavid + "jefe_rugido"), "sonidoCorte", Aud(AudDavid + "jefe_corte"),
                "sonidoAviso", Aud(AudDavid + "jefe_aviso"), "sonidoExplosion", Aud(AudDavid + "jefe_explosion"), "sonidoTele", Aud(AudDavid + "jefe_tele"));
            Guardar(g, PreDavid);

            // --- Piezas del nivel
            g = Plataforma("Viga", "viga", 4f);
            Guardar(g, PreDavid);

            g = Plataforma("PlataformaFragil", "viga_corta", 3f);
            dib = g.GetComponentInChildren<SpriteRenderer>();
            dib.color = new Color(1f, 0.8f, 0.7f);
            Poner(g.AddComponent<PlataformaFragil>(), "visual", dib, "sonidoRotura", Aud(AudDavid + "reja"), "particulas", astillas);
            Guardar(g, PreDavid);

            g = Plataforma("PlataformaMovil", "elevador", 3f);
            rb = g.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            g.AddComponent<PlataformaMovil>();
            Guardar(g, PreDavid);

            g = Nuevo("Cristales");
            Dibujo(Nuevo("Visual", g.transform, 0f, -0.1f), Cueva("cristales"), 4, unlit);
            Caja(g, new Vector2(0f, 0.35f), new Vector2(1.4f, 0.6f), true);
            g.AddComponent<Pinchos>();
            Guardar(g, PreDavid);

            g = Nuevo("Barricada");
            g.layer = CapaSuelo;
            Dibujo(g, Cueva("barricada"), 3);
            Caja(g, new Vector2(0f, 1.5f), new Vector2(3f, 3f), false);
            Poner(g.AddComponent<Rompible>(), "sonidoRotura", Aud(AudDavid + "roca"), "particulas", astillas);
            Guardar(g, PreDavid);

            g = Nuevo("Altar");
            Caja(g, new Vector2(0f, 1f), new Vector2(2.5f, 2f), true);
            dib = Dibujo(Nuevo("Visual", g.transform, 0f, -0.1f), Cueva("roca5"), -2);
            var velas = Dibujo(Nuevo("Cristal", g.transform, -0.35f, 1.9f), Cueva("cristales"), -1, unlit);
            var luzAltar = Luz(g.transform, 0f, 2.2f, new Color(0.55f, 1f, 0.9f), 0.45f, 6f);
            Poner(g.AddComponent<Altar>(), "luz", luzAltar, "visual", velas, "sonido", Aud(AudDavid + "altar"), "particulas", curar);
            Guardar(g, PreDavid);

            g = Nuevo("Reja");
            g.layer = CapaSuelo;
            var bloqueo = Caja(g, new Vector2(0f, 2f), new Vector2(1f, 4f), false);
            var hoja = Nuevo("Hoja", g.transform);
            dib = Dibujo(hoja, Cueva("reja"), -1);
            dib.drawMode = SpriteDrawMode.Tiled;
            dib.size = new Vector2(1f, 4f);
            Poner(g.AddComponent<PuertaReja>(), "hoja", hoja.transform, "bloqueo", bloqueo, "sonido", Aud(AudDavid + "reja"));
            Guardar(g, PreDavid);

            g = Nuevo("Recogible");
            Caja(g, new Vector2(0f, 0.9f), new Vector2(1.4f, 1.6f), true);
            var flotante = Nuevo("Visual", g.transform, 0f, 0.7f);
            flotante.transform.localScale = Vector3.one * 1.4f;
            Dibujo(flotante, Spr(SprComun + "hud_alma"), 8, unlit);
            Luz(flotante.transform, 0f, 0f, new Color(0.6f, 1f, 1f), 1.6f, 5f);
            Poner(g.AddComponent<Recogible>(), "visual", flotante.transform, "sonido", Aud(AudDavid + "habilidad"), "particulas", curar);
            Guardar(g, PreDavid);

            g = Nuevo("Cartel");
            Caja(g, new Vector2(0f, 2.5f), new Vector2(1.5f, 5f), true);
            g.AddComponent<Cartel>();
            Guardar(g, PreDavid);

            g = Nuevo("PortalSalida");
            Dibujo(g, Cueva("puerta"), -3);
            Caja(g, new Vector2(0f, 1.4f), new Vector2(1f, 2.6f), true);
            Luz(g.transform, 0f, 1.8f, new Color(1f, 0.5f, 0.22f), 2.4f, 7f);
            g.AddComponent<PortalSalida>();
            Brasas(g.transform);
            Guardar(g, PreDavid);
        }

        /// <summary>Convierte un objeto vacío en el caballero común. Lo usan los tres niveles.</summary>
        public static void ArmarJugador(GameObject g)
        {
            g.tag = "Player";
            g.layer = CapaJugador;
            var rb = g.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;                      // la gravedad la calcula JugadorMovimiento
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            const string rutaFisica = PreComun + "SinFriccion.physicsMaterial2D";
            var fisica = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(rutaFisica);
            if (fisica == null)
            {
                fisica = new PhysicsMaterial2D("SinFriccion") { friction = 0f, bounciness = 0f };
                AssetDatabase.CreateAsset(fisica, rutaFisica);
            }
            var capsula = g.AddComponent<CapsuleCollider2D>();
            capsula.size = new Vector2(0.72f, 1.1f);
            capsula.offset = new Vector2(0f, 0.56f);
            capsula.sharedMaterial = fisica;
            var v = Nuevo("Visual", g.transform);
            var dib = Dibujo(v, Cuadros(SprComun + "caballero_quieto")[0], 12);
            var ani = v.AddComponent<Animator>();
            ani.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AniComun + "Caballero.controller");
            Luz(g.transform, 0f, 0.8f, new Color(1f, 0.93f, 0.8f), 0.85f, 7.5f);
            g.AddComponent<EntradaJugador>();
            Poner(g.AddComponent<JugadorMovimiento>(), "capaSuelo", 1 << CapaSuelo, "sonidoSalto", Aud(AudComun + "salto"),
                "sonidoDobleSalto", Aud(AudComun + "doble_salto"), "sonidoDash", Aud(AudComun + "dash"), "particulasPolvo", prefabs["FX_Polvo"]);
            Poner(g.AddComponent<JugadorVida>(), "visual", dib, "sonidoDano", Aud(AudComun + "dano"), "sonidoMuerte", Aud(AudComun + "muerte"));
            Poner(g.AddComponent<JugadorCombate>(), "prefabCorte", prefabs["Corte"], "prefabFlecha", prefabs["Flecha"].GetComponent<Flecha>(),
                "sonidoEspada", Aud(AudComun + "espada"), "sonidoGolpe", Aud(AudComun + "golpe"), "sonidoArco", Aud(AudComun + "arco"),
                "sonidoCurar", Aud(AudComun + "curar"), "particulasGolpe", prefabs["FX_Golpe"], "particulasCurar", prefabs["FX_Alma"]);
            Poner(g.AddComponent<JugadorAnimacion>(), "animador", ani, "visual", dib);
        }

        static GameObject Enemigo(string nombre, Sprite s, RuntimeAnimatorController control, float gravedad, Vector2 centro, Vector2 tam, bool trigger,
            out SpriteRenderer dib, out Animator ani, out BoxCollider2D col)
        {
            var g = Nuevo(nombre);
            g.tag = nombre.StartsWith("Jefe") ? "Boss" : "Enemy";
            var rb = g.AddComponent<Rigidbody2D>();
            rb.gravityScale = gravedad;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.excludeLayers = ~(1 << CapaSuelo);      // solo choca con el suelo: no empuja al jugador ni a otros enemigos
            col = Caja(g, centro, tam, trigger);
            var v = Nuevo("Visual", g.transform);
            dib = Dibujo(v, s, 10);
            ani = v.AddComponent<Animator>();
            ani.runtimeAnimatorController = control;
            return g;
        }

        static GameObject Plataforma(string nombre, string sprite, float ancho)
        {
            var g = Nuevo(nombre);
            g.layer = CapaSuelo;
            Dibujo(Nuevo("Visual", g.transform, 0f, 0.05f), Cueva(sprite), 3);
            var c = Caja(g, new Vector2(0f, -0.2f), new Vector2(ancho, 0.4f), false);
            c.usedByEffector = true;
            var e = g.AddComponent<PlatformEffector2D>();
            e.surfaceArc = 160f;
            e.useOneWay = true;
            return g;
        }

        // ------------------------------------------------------------------ Interfaz

        static Canvas Lienzo(string nombre, int orden)
        {
            var g = new GameObject(nombre, typeof(Canvas), typeof(CanvasScaler));
            var c = g.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = orden;
            var s = g.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            return c;
        }

        static RectTransform Marco(string nombre, Transform padre, Vector2 min, Vector2 max, Vector2 pivote, Vector2 pos, Vector2 tam)
        {
            var r = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(padre, false);
            r.anchorMin = min; r.anchorMax = max; r.pivot = pivote; r.anchoredPosition = pos; r.sizeDelta = tam;
            return r;
        }

        static Text Texto(RectTransform r, int tam, Color color, string texto = "")
        {
            var t = r.gameObject.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = tam;
            t.color = color;
            t.text = texto;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var s = r.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, 0.9f);
            s.effectDistance = new Vector2(3, -3);
            return t;
        }

        static RectTransform Fila(string nombre, Transform padre, float y, Vector2 celda)
        {
            var r = Marco(nombre, padre, Vector2.up, Vector2.up, Vector2.up, new Vector2(48, y), new Vector2(900, celda.y));
            var l = r.gameObject.AddComponent<GridLayoutGroup>();
            l.cellSize = celda;
            l.spacing = new Vector2(8, 0);
            l.constraint = GridLayoutGroup.Constraint.FixedRowCount;
            l.constraintCount = 1;
            return r;
        }

        /// <summary>Corazones dibujados por Jorge para el Nivel 1, ahora comunes a todo el juego.</summary>
        static Sprite Corazon(string cual) =>
            AssetDatabase.LoadAllAssetsAtPath($"Assets/Sprites/Jorge/Generados/corazon_{cual}.png").OfType<Sprite>().First();

        static void CrearHUD()
        {
            var lienzo = Lienzo("HUDJugador", 10);
            var vida = Fila("Vida", lienzo.transform, -40, new Vector2(55, 55));
            var alma = Fila("Alma", lienzo.transform, -108, new Vector2(28, 40));
            var puntos = Texto(Marco("Puntos", lienzo.transform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-48, -40), new Vector2(400, 50)), 30, new Color(1f, 0.91f, 0.72f));
            puntos.alignment = TextAnchor.MiddleRight;
            var negro = Marco("Fundido", lienzo.transform, Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            negro.color = Color.clear;
            negro.raycastTarget = false;
            Poner(lienzo.gameObject.AddComponent<HUDJugador>(), "filaVida", vida, "filaAlma", alma, "fundido", negro,
                "vidaLlena", Corazon("lleno"), "vidaMedia", Corazon("medio"), "vidaVacia", Corazon("vacio"), "puntos", puntos,
                "almaLlena", Spr(SprComun + "hud_alma"), "almaVacia", Spr(SprComun + "hud_alma_vacia"));
            Guardar(lienzo.gameObject, PreComun);
        }

        static void CrearInterfaz()
        {
            var lienzo = Lienzo("InterfazCueva", 5);
            Vector2 medio = Vector2.one * 0.5f;
            var titulo = Texto(Marco("Titulo", lienzo.transform, medio, medio, medio, new Vector2(0, 190), new Vector2(1600, 120)), 76, new Color(0.92f, 0.95f, 1f));
            var mensaje = Texto(Marco("Mensaje", lienzo.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(1500, 120)), 38, new Color(0.85f, 0.97f, 1f));

            var panel = Marco("Jefe", lienzo.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 46), new Vector2(1000, 22));
            panel.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.04f, 0.08f, 0.85f);
            var barra = Marco("Barra", panel, Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, -6));
            barra.gameObject.AddComponent<Image>().color = new Color(0.62f, 0.2f, 0.36f);
            var nombre = Texto(Marco("Nombre", panel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(1000, 40)), 30, new Color(0.9f, 0.85f, 1f));

            var victoria = Marco("Victoria", lienzo.transform, Vector2.zero, Vector2.one, medio, Vector2.zero, Vector2.zero);
            victoria.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.04f, 0.88f);
            var grupo = victoria.gameObject.AddComponent<CanvasGroup>();
            grupo.blocksRaycasts = false;
            Texto(Marco("Texto", victoria, medio, medio, medio, new Vector2(0, 40), new Vector2(1600, 200)), 84, new Color(0.95f, 0.9f, 0.7f), "CUEVA SUPERADA");
            Texto(Marco("Detalle", victoria, medio, medio, medio, new Vector2(0, -60), new Vector2(1600, 80)), 36, new Color(0.8f, 0.85f, 0.95f), "Un calor sube desde lo profundo...");

            Poner(lienzo.gameObject.AddComponent<InterfazCueva>(), "titulo", titulo, "mensaje", mensaje, "nombreJefe", nombre,
                "panelJefe", panel.gameObject, "barraJefe", barra, "panelVictoria", grupo);
            Guardar(lienzo.gameObject, PreDavid);
        }

        // ------------------------------------------------------------------ Escena

        static void CrearEscena(Plano plano)
        {
            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            raiz = Nuevo("NivelCueva").transform;

            var jugador = Colocar("Jugador", null, 6f, 30f);
            Poner(jugador.GetComponent<JugadorMovimiento>(), "puedeDash", false);   // el impulso se consigue aquí
            CrearCamara(jugador.transform, plano);
            PrefabUtility.InstantiatePrefab(prefabs["HUDJugador"]);
            Colocar("InterfazCueva", raiz, 0f, 0f);
            CrearFondo();
            CrearTerreno(plano);
            CrearDecoracion();

            var gestor = Nuevo("Gestor", raiz);
            var fuente = gestor.AddComponent<AudioSource>();
            fuente.loop = true;
            fuente.playOnAwake = false;
            Poner(gestor.AddComponent<GestorCueva>(), "musica", fuente, "musicaNivel", Aud(AudDavid + "musica_cueva"), "siguienteEscena", "Nivel3");

            PoblarNivel();
            EditorSceneManager.SaveScene(escena, RutaEscena);
        }

        static void CrearCamara(Transform objetivo, Plano plano)
        {
            var g = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            g.tag = "MainCamera";
            g.transform.position = new Vector3(objetivo.position.x, objetivo.position.y + 1.6f, -10f);
            var cam = g.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.063f, 0.067f);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            Poner(g.AddComponent<CamaraSeguimiento>(), "objetivo", objetivo, "limites", new Rect(1, 1, plano.ancho - 2, plano.alto - 2));

            var luz = Nuevo("Luz global", raiz).AddComponent<Light2D>();
            luz.lightType = Light2D.LightType.Global;
            luz.color = new Color(0.72f, 0.84f, 1f);
            luz.intensity = 0.9f;

            const string ruta = AniDavid + "PostProceso.asset";
            AssetDatabase.DeleteAsset(ruta);
            var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(perfil, ruta);
            var brillo = perfil.Add<Bloom>(true);
            brillo.threshold.value = 0.85f;
            brillo.intensity.value = 0.7f;
            brillo.scatter.value = 0.6f;
            var vineta = perfil.Add<Vignette>(true);
            vineta.intensity.value = 0.26f;
            vineta.smoothness.value = 0.5f;
            foreach (var comp in perfil.components) AssetDatabase.AddObjectToAsset(comp, perfil);
            var vol = Nuevo("PostProceso", raiz).AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = perfil;
        }

        static void CrearFondo()
        {
            var padre = Nuevo("Fondo", raiz).transform;
            var capas = new[]
            {
                ("fondo_1", 0.05f, 0.05f, new Color(0.85f, 0.95f, 1f)),
                ("fondo_2", 0.15f, 0.1f, Color.white),
                ("fondo_3", 0.28f, 0.16f, Color.white),
                ("fondo_4a", 0.45f, 0.22f, new Color(0.5f, 0.56f, 0.62f)),
            };
            for (int i = 0; i < capas.Length; i++)
            {
                var (nombre, vx, vy, color) = capas[i];
                var g = Nuevo(nombre, padre);
                var d = Dibujo(g, Cueva(nombre), -100 + i);
                d.drawMode = SpriteDrawMode.Tiled;
                d.size = new Vector2(180f, 30f);
                d.color = color;
                Poner(g.AddComponent<FondoParallax>(), "velocidad", new Vector2(vx, vy));
            }
        }

        static void CrearTerreno(Plano plano)
        {
            var grid = Nuevo("Terreno", raiz);
            grid.AddComponent<Grid>();
            string carpeta = SprDavid + "Cueva/Tiles/";
            Directory.CreateDirectory(carpeta);
            var sprites = AssetDatabase.LoadAllAssetsAtPath(SprDavid + "Cueva/cueva_tiles.png").OfType<Sprite>().ToDictionary(s => s.name);
            var tiles = new Dictionary<string, Tile>();

            Tile Obtener(int c, int f, bool solido)
            {
                string n = $"{(solido ? "solido" : "borde")}_{c}_{f}";
                if (tiles.TryGetValue(n, out var t)) return t;
                string ruta = carpeta + n + ".asset";
                t = AssetDatabase.LoadAssetAtPath<Tile>(ruta);
                if (t == null) { t = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(t, ruta); }
                t.sprite = sprites[$"t_{c}_{f}"];
                t.colliderType = solido ? Tile.ColliderType.Grid : Tile.ColliderType.None;
                EditorUtility.SetDirty(t);
                return tiles[n] = t;
            }

            void Pintar(string nombre, int[] datos, int orden, bool solido)
            {
                var g = Nuevo(nombre, grid.transform);
                var mapa = g.AddComponent<Tilemap>();
                var r = g.AddComponent<TilemapRenderer>();
                r.sortingOrder = orden;
                r.sharedMaterial = lit;
                for (int i = 0; i < datos.Length; i += 4)
                    mapa.SetTile(new Vector3Int(datos[i], datos[i + 1], 0), Obtener(datos[i + 2], datos[i + 3], solido));
                if (!solido) return;
                g.layer = CapaSuelo;
                var rb = g.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Static;
                var comp = g.AddComponent<CompositeCollider2D>();
                comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
                g.AddComponent<TilemapCollider2D>().compositeOperation = Collider2D.CompositeOperation.Merge;
                comp.GenerateGeometry();
            }

            Pintar("Roca", plano.solido, 0, true);
            Pintar("Paredes", plano.pared, 1, false);
            Pintar("Bordes", plano.borde, 2, false);
        }

        static void CrearDecoracion()
        {
            var padre = Nuevo("Decoracion", raiz).transform;
            var piezas = new (string s, float x, float y, float tono, bool espejo)[]
            {
                ("ruina", 9f, 26.5f, 0.6f, false), ("arbusto1", 5.5f, 29.8f, 0.8f, false), ("arbusto2", 18.8f, 29.8f, 0.7f, true),
                ("roca6", 27f, 29.8f, 0.55f, false), ("arbol", 31f, 29.8f, 0.6f, false), ("techo2", 40f, 44f, 0.55f, false), ("techo4", 31f, 42.1f, 0.5f, false),
                ("soporte", 37f, 10f, 0.8f, false), ("roca3", 43f, 9.8f, 0.55f, true), ("techo3", 45.8f, 18.2f, 0.5f, false),
                ("roca2", 51f, 9.8f, 0.45f, false), ("roca6", 55.5f, 9.8f, 0.6f, true), ("roca1", 61f, 4.8f, 0.55f, false), ("roca1", 68.5f, 4.8f, 0.45f, true),
                ("techo1", 62f, 21.2f, 0.5f, false), ("techo4", 76f, 22.2f, 0.5f, true), ("roca3", 82f, 9.8f, 0.5f, false), ("roca5", 74f, 9.8f, 0.7f, false),
                ("roca2", 91f, 9.8f, 0.42f, true), ("roca1", 100f, 9.8f, 0.42f, false), ("techo2", 95f, 21.2f, 0.5f, false), ("arbusto2", 103f, 9.9f, 0.5f, false),
                ("roca6", 112f, 9.8f, 0.6f, false), ("techo4", 109.5f, 42.1f, 0.5f, false), ("techo3", 115f, 41.1f, 0.55f, false),
                ("roca6", 121f, 28.8f, 0.5f, false), ("roca3", 126f, 28.8f, 0.5f, true), ("techo2", 124f, 43.2f, 0.5f, true), ("arbusto1", 133.5f, 33.9f, 0.6f, false),
                ("roca1", 141f, 33.8f, 0.4f, false), ("roca2", 149f, 33.8f, 0.36f, false), ("roca1", 161f, 33.8f, 0.4f, true),
                ("techo1", 144f, 47.2f, 0.42f, false), ("techo2", 151f, 47.2f, 0.4f, true), ("techo1", 158f, 47.2f, 0.42f, true),
            };
            foreach (var (s, x, y, tono, espejo) in piezas)
            {
                var d = Dibujo(Nuevo(s, padre, x, y), Cueva(s), s == "ruina" ? -31 : s.StartsWith("arb") ? -25 : -30);
                d.color = new Color(tono, tono, tono * 1.06f);
                d.flipX = espejo;
            }
            var luces = new (float x, float y, Color c, float i, float r)[]
            {
                (9f, 35f, new Color(0.6f, 0.85f, 1f), 0.7f, 9f), (40f, 37f, new Color(0.5f, 0.9f, 1f), 0.8f, 11f), (40f, 14f, new Color(0.4f, 0.7f, 1f), 0.7f, 9f),
                (52f, 15f, new Color(0.5f, 0.8f, 1f), 0.6f, 8f), (64f, 9f, new Color(1f, 0.95f, 0.6f), 0.8f, 10f), (78f, 18f, new Color(0.5f, 0.9f, 1f), 0.7f, 7f),
                (95f, 15f, new Color(1f, 0.6f, 0.4f), 0.8f, 13f), (110f, 22f, new Color(0.4f, 0.8f, 1f), 0.7f, 10f), (123f, 33f, new Color(1f, 0.95f, 0.6f), 0.7f, 9f),
                (144f, 40f, new Color(0.65f, 0.45f, 1f), 1f, 12f), (157f, 40f, new Color(0.65f, 0.45f, 1f), 1f, 12f),
            };
            foreach (var (x, y, c, i, r) in luces) Luz(padre, x, y, c, i, r);
        }

        static void PoblarNivel()
        {
            var piezas = Nuevo("Piezas", raiz).transform;
            var enemigos = Nuevo("Enemigos", raiz).transform;

            // Carteles
            void Letrero(float x, float y, string texto, float s = 4.5f) => Poner(Colocar("Cartel", piezas, x, y).GetComponent<Cartel>(), "texto", texto, "duracion", s);
            Letrero(24f, 30f, "Mantén  Q  en el suelo para curarte (cuesta 3 de alma)", 5f);
            Letrero(35.5f, 30f, "En el aire:  S + J  golpea hacia abajo y rebota\nS + ESPACIO  baja de los tablones", 6f);

            // Llegada por el portal del Nivel 1 y el impulso en el camino
            var portalSprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Jorge/Generados/portal.png").OfType<Sprite>()
                .OrderBy(s => s.rect.x).ToArray();
            if (portalSprites.Length > 0)
            {
                var entrada = Nuevo("PortalEntrada", piezas, 6f, 30f);
                Dibujo(entrada, portalSprites[0], 5, unlit);
                Luz(entrada.transform, 0f, 1.5f, new Color(0.7f, 0.45f, 1f), 1.6f, 6f);
                Poner(entrada.AddComponent<PortalEntrada>(), "cuadros", portalSprites);
            }
            PonerRecogible(piezas, 9f, 30f, Recogible.Tipo.Dash, "impulso");

            // Cristales
            void Hilera(float desde, float hasta, float y) { for (float x = desde + 0.75f; x < hasta - 0.4f; x += 1.5f) Colocar("Cristales", piezas, x, y); }
            Hilera(21f, 25f, 26f);
            Hilera(57f, 72f, 5f);
            Hilera(117f, 129f, 29f);

            // Encrucijada: bajada en tablones
            // Regla del nivel: ningún escalón obligatorio supera 3.2 unidades (un salto llega a 4).
            foreach (var (x, y) in new[] { (42f, 12.9f), (39f, 15.8f), (42f, 18.7f), (39f, 21.6f), (41f, 24.5f), (37f, 27.4f) }) Colocar("Viga", piezas, x, y);
            Colocar("Altar", piezas, 31.5f, 30f);

            // Secreto tras la barricada
            Colocar("Barricada", piezas, 33.5f, 10f);
            Poner(Colocar("Recogible", piezas, 29f, 10f).GetComponent<Recogible>(), "tipo", Recogible.Tipo.AlmaMaxima);

            // Corredor
            foreach (var (x, y) in new[] { (48.8f, 20.1f), (52.5f, 20.1f), (54.5f, 20.1f), (80f, 22.1f), (83f, 18.2f) }) Colocar("Estalactita", piezas, x, y);
            void Movil(float x, float y, Vector2 d, float v) => Poner(Colocar("PlataformaMovil", piezas, x, y).GetComponent<PlataformaMovil>(), "desplazamiento", d, "velocidad", v);
            Movil(58.7f, 10f, new Vector2(4.2f, 0f), 2.4f);
            Colocar("Viga", piezas, 66.6f, 10.6f);
            Movil(70.2f, 8.4f, new Vector2(0f, 1.9f), 1.6f);
            var vidaExtra = Colocar("Recogible", piezas, 78f, 15f);
            Poner(vidaExtra.GetComponent<Recogible>(), "tipo", Recogible.Tipo.VidaMaxima);
            var dibujoVida = vidaExtra.GetComponentInChildren<SpriteRenderer>();
            dibujoVida.sprite = Spr(SprComun + "hud_vida");

            // Pozo del doble salto
            // Solo el primer tablón exige el doble salto (para estrenarlo); el resto sube de salto en salto.
            Letrero(107f, 10f, "Salta y pulsa  ESPACIO  otra vez en el aire", 4f);
            foreach (var (x, y) in new[] { (108.2f, 14.8f), (111.8f, 18f), (108.2f, 21.2f), (111.8f, 24.4f), (108.2f, 27.6f), (111.5f, 30.8f) }) Colocar("Viga", piezas, x, y);

            // Galería alta
            Colocar("PlataformaFragil", piezas, 119.4f, 34f);
            Colocar("PlataformaFragil", piezas, 123f, 34.6f);
            Colocar("PlataformaFragil", piezas, 126.7f, 34.2f);
            Colocar("Altar", piezas, 131.5f, 34f);

            // Enemigos sueltos
            foreach (var (x, y) in new[] { (14.5f, 32f), (28f, 30f), (51f, 10f), (77f, 10f) }) Colocar("Orco", enemigos, x, y);
            foreach (var (x, y) in new[] { (40f, 22.8f), (64.5f, 14f), (83f, 14f), (110f, 23f), (123f, 38.5f) }) Colocar("Espectro", enemigos, x, y);

            // Arena del orco élite
            var premio = Colocar("Recogible", piezas, 96f, 10f);
            Poner(premio.GetComponent<Recogible>(), "tipo", Recogible.Tipo.DobleSalto);
            var guardianes = Arena("Arena Orco", 90f, 10f, new[] { "OrcoElite", "Espectro" }, new[] { new Vector2(99f, 10f), new Vector2(101f, 15f) },
                new[] { Reja(piezas, 85.5f, 10f, 5f), Reja(piezas, 105f, 10f, 4f) }, new[] { premio }, new Rect(84f, 8f, 22.5f, 13.5f), 6.2f, null, "");
            Poner((EnemigoEspectro)guardianes[1], "vision", 30f);   // encerrado con el jugador: siempre lo persigue

            // Arena del jefe
            var portal = Colocar("PortalSalida", piezas, 160f, 34f);
            Colocar("Viga", piezas, 143.5f, 37f);
            Colocar("Viga", piezas, 154f, 37f);
            var jefes = Arena("Arena Jefe", 142f, 34f, new[] { "JefeVerdugo" }, new[] { new Vector2(154f, 34.25f) },
                new[] { Reja(piezas, 136.5f, 34f, 4f) }, new[] { portal }, new Rect(137f, 32.2f, 27f, 15.5f), 7.4f, Aud(AudDavid + "musica_jefe"), "EL VERDUGO DE HUESO");
            Poner((JefeVerdugo)jefes[0], "arena", new Rect(138f, 34f, 25f, 13f));
        }

        /// <summary>Mejora imposible de saltarse: su zona es tan alta como el pasillo.</summary>
        public static GameObject PonerRecogible(Transform padre, float x, float y, Recogible.Tipo tipo, string dibujo)
        {
            var g = Colocar("Recogible", padre, x, y);
            Poner(g.GetComponent<Recogible>(), "tipo", tipo);
            g.GetComponentInChildren<SpriteRenderer>().sprite = Cueva(dibujo);
            var zona = g.GetComponent<BoxCollider2D>();
            zona.offset = new Vector2(0f, 3f);
            zona.size = new Vector2(1.4f, 6f);
            return g;
        }

        public static PuertaReja Reja(Transform padre, float x, float y, float alto)
        {
            var g = Colocar("Reja", padre, x, y);
            var caja = g.GetComponent<BoxCollider2D>();
            caja.offset = new Vector2(0f, alto / 2f);
            caja.size = new Vector2(1f, alto);
            g.GetComponentInChildren<SpriteRenderer>().size = new Vector2(1f, alto);
            return Poner(g.GetComponent<PuertaReja>(), "altura", alto);
        }

        static EnemigoBase[] Arena(string nombre, float x, float y, string[] quienes, Vector2[] donde, PuertaReja[] rejas, GameObject[] premios,
            Rect zona, float tam, AudioClip musica, string jefe)
        {
            var g = Nuevo(nombre, raiz, x, y);
            Caja(g, new Vector2(0f, 4f), new Vector2(2f, 8f), true);
            var lista = quienes.Select((q, i) => Colocar(q, g.transform, donde[i].x - x, donde[i].y - y).GetComponent<EnemigoBase>()).ToArray();
            Poner(g.AddComponent<ArenaCombate>(), "enemigos", lista, "rejas", rejas, "recompensas", premios,
                "zonaCamara", zona, "tamanoCamara", tam, "musica", musica, "nombreJefe", jefe);
            return lista;
        }
    }
}
