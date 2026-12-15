using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using IDanableComun = JuegoLenguajes.Comun.IDanable;
using Random = UnityEngine.Random;

namespace Superficie
{
    /// <summary>
    /// Jefe final: Mecha-stone Golem. Pelea sobre todo a DISTANCIA:
    ///  - Brazo-cohete (alto o bajo: saltar o quedarse en el suelo).
    ///  - Laser horizontal con aviso (bajo: subir a la plataforma; alto: quedarse abajo).
    ///  - Si el jugador se acerca: golpe cercano rapido y dificil de esquivar.
    ///  - De vez en cuando se cubre (inmune), se mueve o salta hacia el jugador.
    /// Cada golpe del jefe quita un corazon entero (2 medios).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class JefeGolem : MonoBehaviour, IDaniable, IDanableComun
    {
        [Header("Vida")]
        public int vidaMaxima = 40;
        [Range(0.1f, 0.9f)] public float umbralFase2 = 0.5f;

        [Header("Dano al jugador (medios corazones)")]
        public int danio = 2;
        public Vector2 tamanoContacto = new Vector2(1.7f, 2.3f);
        public Vector2 offsetContacto = new Vector2(0f, 1.2f);

        [Header("Brazo-cohete")]
        public ProyectilBrazo prefabProyectil;
        public float velocidadProyectil = 9f;
        public float alturaBrazoBajo = 0.7f;
        public float alturaBrazoAlto = 2.35f;

        [Header("Laser")]
        public LaserGolem laser;
        public float alturaLaserBajo = 0.55f;
        public float alturaLaserAlto = 2.1f;
        public float tiempoAvisoLaser = 1.0f;
        public float duracionLaser = 0.9f;

        [Header("Golpe cercano")]
        public float rangoCerca = 2.9f;
        public Vector2 tamanoGolpe = new Vector2(2.4f, 2.4f);

        [Header("Movimiento")]
        public float velocidadMover = 2.6f;
        public float tiempoVueloSalto = 1.0f;
        public float radioOndaSalto = 2.6f;

        [Header("Arena (lo asigna ArenaJefe)")]
        public float limiteIzquierdo;
        public float limiteDerecho;
        public float sueloY;
        public float alturaPlataforma = 3f;

        public event Action AlMorir;
        public event Action<int, int> AlCambiarVida;

        public bool EstaVivo => !muerto;
        public bool Activo { get; private set; }
        public bool Cubierto { get; private set; }
        public Collider2D Cuerpo => cuerpo;

        Rigidbody2D rb;
        AnimadorSprites anim;
        SpriteRenderer render;
        Collider2D cuerpo;

        int vida;
        bool muerto, enFase2, quiereCubrirse;
        float direccion = -1f, proximoGolpe;
        Color colorBase = Color.white;
        Vector3 posicionInicial;
        string ultimaAccion = "";
        readonly Queue<float> golpesRecibidos = new Queue<float>();

        JugadorVida Jugador => JugadorVida.Instancia;
        float Mult => enFase2 ? 1.35f : 1f;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            anim = GetComponent<AnimadorSprites>();
            render = GetComponent<SpriteRenderer>();
            cuerpo = GetComponent<Collider2D>();
            vida = vidaMaxima;
            posicionInicial = transform.position;
        }

        void Start() => AlCambiarVida?.Invoke(vida, vidaMaxima);

        // ================================================================ ciclo de pelea
        public void Despertar()
        {
            if (Activo || muerto) return;
            Activo = true;
            StartCoroutine(Cerebro());
        }

        IEnumerator Cerebro()
        {
            // Presentacion
            MirarJugador();
            anim.Reproducir("Brillo", true);
            CamaraSeguimiento.Temblar(0.8f, 0.2f);
            yield return new WaitForSeconds(1.2f);

            while (!muerto)
            {
                MirarJugador();
                if (JugadorCerca() && Time.time >= proximoGolpe)
                {
                    yield return GolpeCercano();
                    continue;
                }

                string accion = quiereCubrirse ? "Cubrirse" : ElegirAccion();
                quiereCubrirse = false;
                ultimaAccion = accion;
                switch (accion)
                {
                    case "Brazo": yield return DisparoBrazo(); break;
                    case "Laser": yield return Laser(); break;
                    case "Mover": yield return Mover(); break;
                    case "Salto": yield return Salto(); break;
                    case "Cubrirse": yield return Cubrirse(); break;
                }
                yield return Pausa(enFase2 ? 0.5f : 0.9f);
            }
        }

        string ElegirAccion()
        {
            bool jugadorEnAlto = Jugador != null && Jugador.transform.position.y > sueloY + 1.5f;
            float dist = Jugador != null ? Mathf.Abs(Jugador.transform.position.x - transform.position.x) : 10f;

            var pesos = new Dictionary<string, float>
            {
                { "Brazo", 34f },
                { "Laser", 28f },
                { "Mover", 14f },
                { "Salto", jugadorEnAlto ? 26f : 10f },
                { "Cubrirse", 10f },
            };
            if (dist > 9f) pesos["Mover"] += 10f; // si el jugador se aleja mucho, se reposiciona
            if (pesos.ContainsKey(ultimaAccion)) pesos[ultimaAccion] *= 0.3f; // evita repetir

            float total = pesos.Values.Sum();
            float r = Random.value * total;
            foreach (var p in pesos)
            {
                if (r < p.Value) return p.Key;
                r -= p.Value;
            }
            return "Brazo";
        }

        /// <summary>Espera entre ataques; si el jugador se acerca, la interrumpe para golpearlo.</summary>
        IEnumerator Pausa(float segundos)
        {
            anim.Reproducir("Idle");
            float t = 0f;
            while (t < segundos)
            {
                if ((JugadorCerca() && Time.time >= proximoGolpe) || quiereCubrirse) yield break;
                t += Time.deltaTime;
                MirarJugador();
                yield return null;
            }
        }

        // ================================================================ ataques
        IEnumerator DisparoBrazo()
        {
            int disparos = enFase2 ? Random.Range(2, 4) : Random.Range(1, 3);
            bool alto = Random.value < 0.5f;
            for (int i = 0; i < disparos && !muerto; i++)
            {
                MirarJugador();
                anim.Reproducir("Disparo", true, Mult);
                yield return Destellar(new Color(0.55f, 1f, 1f), 0.5f / Mult); // aviso: brilla

                Vector2 salida = (Vector2)transform.position + new Vector2(direccion * 1.5f, alto ? alturaBrazoAlto : alturaBrazoBajo);
                if (prefabProyectil != null)
                {
                    var p = Instantiate(prefabProyectil, salida, Quaternion.identity);
                    p.Lanzar(new Vector2(direccion, 0f), velocidadProyectil * (enFase2 ? 1.15f : 1f), danio);
                }
                alto = !alto; // alterna alto/bajo
                yield return new WaitForSeconds(0.35f / Mult);
            }
        }

        IEnumerator Laser()
        {
            int rafagas = enFase2 ? 2 : 1;
            bool bajo = Random.value < 0.55f;
            for (int i = 0; i < rafagas && !muerto; i++)
            {
                MirarJugador();
                float altura = bajo ? alturaLaserBajo : alturaLaserAlto;
                // Si el jugador se esconde en la plataforma, a veces le dispara ahi
                if (Jugador != null && Jugador.transform.position.y > sueloY + alturaPlataforma - 0.5f && Random.value < 0.6f)
                    altura = alturaPlataforma + 0.6f;

                anim.Reproducir("Laser", true);
                Vector2 origen = (Vector2)transform.position + new Vector2(direccion * 1.1f, altura);
                if (laser != null)
                    yield return laser.Disparar(origen, direccion, tiempoAvisoLaser / Mult, duracionLaser, danio);
                bajo = !bajo;
            }
            anim.Reproducir("Idle");
        }

        IEnumerator GolpeCercano()
        {
            MirarJugador();
            anim.Reproducir("Golpe", true, 1.2f * Mult);
            yield return new WaitForSeconds(0.2f / Mult); // aviso muy corto

            bool golpeo = false;
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.deltaTime;
                rb.linearVelocity = new Vector2(direccion * 5f, rb.linearVelocity.y); // embestida corta
                Vector2 centro = (Vector2)transform.position + new Vector2(direccion * 1.3f, 1.2f);
                if (!golpeo) golpeo = GolpearEnArea(centro, tamanoGolpe);
                yield return null;
            }
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            yield return new WaitForSeconds(0.35f);
            proximoGolpe = Time.time + 0.9f / Mult;
        }

        IEnumerator Cubrirse()
        {
            anim.Reproducir("Cubrirse", true);
            yield return new WaitForSeconds(0.25f);
            Cubierto = true;
            yield return new WaitForSeconds(enFase2 ? 1.6f : 2.3f);
            anim.Reproducir("Descubrirse", true);
            yield return new WaitForSeconds(anim.Duracion("Descubrirse") * 0.6f);
            Cubierto = false;
            golpesRecibidos.Clear();
        }

        IEnumerator Mover()
        {
            float objetivo = Random.Range(limiteIzquierdo + 2f, limiteDerecho - 2f);
            if (Jugador != null && Mathf.Abs(objetivo - Jugador.transform.position.x) < rangoCerca + 1f)
                objetivo = Mathf.Clamp(Jugador.transform.position.x + (objetivo < Jugador.transform.position.x ? -5f : 5f),
                    limiteIzquierdo + 2f, limiteDerecho - 2f);

            anim.Reproducir("Idle", true, 1.8f);
            float t = 0f;
            while (t < 2f && Mathf.Abs(objetivo - transform.position.x) > 0.2f)
            {
                t += Time.deltaTime;
                float dir = Mathf.Sign(objetivo - transform.position.x);
                rb.linearVelocity = new Vector2(dir * velocidadMover * Mult, rb.linearVelocity.y);
                if (JugadorCerca() && Time.time >= proximoGolpe) break;
                yield return null;
            }
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            MirarJugador();
        }

        IEnumerator Salto()
        {
            MirarJugador();
            anim.Reproducir("Golpe", true, 0.6f);
            yield return Destellar(new Color(1f, 0.85f, 0.5f), 0.4f); // aviso

            float destinoX = Jugador != null ? Jugador.transform.position.x : transform.position.x;
            destinoX = Mathf.Clamp(destinoX, limiteIzquierdo + 1.5f, limiteDerecho - 1.5f);
            float g = Mathf.Abs(Physics2D.gravity.y * rb.gravityScale);
            float vuelo = tiempoVueloSalto / (enFase2 ? 1.15f : 1f);
            rb.linearVelocity = new Vector2((destinoX - transform.position.x) / vuelo, g * vuelo * 0.5f);
            anim.Reproducir("Idle");

            yield return new WaitForSeconds(0.2f);
            float t = 0f;
            while (!EnSuelo() && t < 2.5f) { t += Time.deltaTime; yield return null; }
            rb.linearVelocity = Vector2.zero;

            // Aterrizaje: onda de choque en el suelo
            CamaraSeguimiento.Temblar(0.35f, 0.35f);
            var j = Jugador;
            if (j != null && !j.Invulnerable && j.GetComponent<JugadorMovimiento>().EnSuelo &&
                Mathf.Abs(j.transform.position.x - transform.position.x) < radioOndaSalto &&
                j.transform.position.y < sueloY + 0.6f)
                j.Golpear(danio, transform.position);
            yield return new WaitForSeconds(0.4f);
        }

        // ================================================================ dano
        /// <summary>Entrada comun: asi la espada y las flechas del caballero (dano 2) los golpean. Aqui 1 golpe = 1 punto.</summary>
        bool IDanableComun.RecibirDano(int cantidad, Vector2 origen)
        {
            if (muerto || !Activo) return false;
            bool entra = !Cubierto;                 // cubierto no da alma ni chispas
            RecibirDanio(Mathf.Max(1, cantidad / 2), origen);
            return entra;
        }

        public void RecibirDanio(int cantidad, Vector2 origen)
        {
            if (muerto || !Activo) return;
            if (Cubierto)
            {
                StartCoroutine(Destellar(new Color(0.6f, 0.7f, 1f), 0.08f)); // "clink": no le hace nada
                return;
            }

            vida = Mathf.Max(0, vida - cantidad);
            AlCambiarVida?.Invoke(vida, vidaMaxima);
            StartCoroutine(Destellar(new Color(1f, 0.45f, 0.45f), 0.08f));

            // Si le pegan muchas veces seguidas, se cubre
            golpesRecibidos.Enqueue(Time.time);
            while (golpesRecibidos.Count > 0 && Time.time - golpesRecibidos.Peek() > 2.5f) golpesRecibidos.Dequeue();
            if (golpesRecibidos.Count >= 6) { quiereCubrirse = true; golpesRecibidos.Clear(); }

            if (!enFase2 && vida <= vidaMaxima * umbralFase2)
            {
                enFase2 = true;
                colorBase = new Color(1f, 0.82f, 0.82f);
                render.color = colorBase;
                HUDNivel.Mensaje("¡El Golem se enfurece!");
            }
            if (vida <= 0) Morir();
        }

        void Morir()
        {
            muerto = true;
            if (GameManager.Instancia != null) GameManager.Instancia.SumarPuntos(1000);
            Activo = false;
            Cubierto = false;
            StopAllCoroutines();
            if (laser != null) laser.Ocultar();
            ProyectilBrazo.DestruirTodos();
            rb.linearVelocity = Vector2.zero;
            render.color = Color.white;
            anim.Reproducir("Morir", true);
            CamaraSeguimiento.Temblar(1.4f, 0.15f);
            StartCoroutine(FinMuerte());
        }

        IEnumerator FinMuerte()
        {
            yield return new WaitForSeconds(anim.Duracion("Morir") + 0.3f);
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = Vector2.zero;
            AlMorir?.Invoke();
        }

        /// <summary>Vuelve al estado inicial (cuando el jugador muere durante la pelea).</summary>
        public void Reiniciar()
        {
            if (muerto) return;
            StopAllCoroutines();
            if (laser != null) laser.Ocultar();
            ProyectilBrazo.DestruirTodos();
            Activo = false;
            Cubierto = false;
            enFase2 = false;
            quiereCubrirse = false;
            golpesRecibidos.Clear();
            vida = vidaMaxima;
            colorBase = Color.white;
            render.color = colorBase;
            transform.position = posicionInicial;
            rb.linearVelocity = Vector2.zero;
            anim.Reproducir("Idle", true);
            AlCambiarVida?.Invoke(vida, vidaMaxima);
        }

        // ================================================================ utilidades
        void Update()
        {
            if (!Activo || muerto || Jugador == null || Jugador.Invulnerable) return;
            Vector2 centro = (Vector2)transform.position + offsetContacto;
            if (Physics2D.OverlapBox(centro, tamanoContacto, 0f, Capas.MascaraJugador) != null)
                Jugador.Golpear(danio, transform.position);
        }

        bool GolpearEnArea(Vector2 centro, Vector2 tamano)
        {
            if (Jugador == null || Jugador.Invulnerable) return false;
            if (Physics2D.OverlapBox(centro, tamano, 0f, Capas.MascaraJugador) == null) return false;
            return Jugador.Golpear(danio, transform.position);
        }

        bool JugadorCerca()
        {
            if (Jugador == null || Jugador.Muerto) return false;
            Vector2 d = Jugador.transform.position - transform.position;
            return Mathf.Abs(d.x) < rangoCerca && d.y < 2.5f;
        }

        bool EnSuelo()
        {
            if (rb.linearVelocity.y > 0.1f) return false;
            var golpes = Physics2D.RaycastAll((Vector2)transform.position + Vector2.up * 0.1f, Vector2.down, 0.25f, Capas.MascaraSuelo);
            foreach (var g in golpes)
                if (!g.collider.usedByEffector) return true;
            return false;
        }

        void MirarJugador()
        {
            if (Jugador == null) return;
            float dx = Jugador.transform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.1f) direccion = Mathf.Sign(dx);
            render.flipX = direccion < 0f; // el sprite original mira a la derecha
        }

        IEnumerator Destellar(Color color, float segundos)
        {
            render.color = color;
            yield return new WaitForSeconds(segundos);
            if (!muerto) render.color = colorBase;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.position + (Vector3)offsetContacto, tamanoContacto);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position + new Vector3(direccion * 1.3f, 1.2f), tamanoGolpe);
        }
    }
}
