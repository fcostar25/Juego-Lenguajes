using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JuegoLenguajes.Comun;
using UnityEngine;
using Random = UnityEngine.Random;

namespace JuegoLenguajes.Cueva
{
    /// <summary>
    /// Jefe final de la cueva. Flota, avisa cada ataque y deja una ventana para castigarlo.
    /// Con la mitad de la vida entra en furia: ataca más rápido y suma la lluvia de estalactitas.
    /// </summary>
    public class JefeVerdugo : EnemigoBase
    {
        [Header("Verdugo")]
        [SerializeField] float flotar = 0.25f;
        [SerializeField] float velocidadVuelo = 5.5f;
        [SerializeField] int golpesParaAturdir = 16;
        [SerializeField] Rect arena;
        [SerializeField] GameObject prefabAviso;
        [SerializeField] OndaGuadana prefabOnda;
        [SerializeField] EnemigoEspectro prefabEspectro;
        [SerializeField] Estalactita prefabEstalactita;
        [SerializeField] AudioClip sonidoRugido, sonidoCorte, sonidoAviso, sonidoExplosion, sonidoTele;

        readonly List<EnemigoEspectro> invocados = new List<EnemigoEspectro>();
        Func<IEnumerator> ultimoAtaque;
        bool furia, intangible;
        int golpesSeguidos;
        Coroutine pelea;
        GameObject circulo;

        float SueloY => arena.yMin + flotar;
        float Ritmo => furia ? 0.75f : 1f;

        protected override bool PuedeDanarPorContacto => !intangible && pelea != null;

        // El jefe no usa el "paso a paso" de los enemigos comunes: su pelea es una secuencia.
        // Aquí solo se asegura de que no se salga de la arena.
        protected override void Comportamiento()
        {
            float x = Mathf.Clamp(cuerpo.position.x, arena.xMin + 1.2f, arena.xMax - 1.2f);
            if (!Mathf.Approximately(x, cuerpo.position.x)) cuerpo.position = new Vector2(x, cuerpo.position.y);
        }

        public void IniciarPelea()
        {
            Dormido = false;
            pelea = StartCoroutine(Pelea());
        }

        public override bool RecibirDano(int cantidad, Vector2 origen)
        {
            if (intangible || !base.RecibirDano(cantidad, origen)) return false;
            if (Muerto) return true;
            golpesSeguidos++;
            if (!furia && Vida <= vidaMaxima / 2) CambiarSecuencia(EntrarEnFuria());
            else if (golpesSeguidos >= golpesParaAturdir) CambiarSecuencia(Aturdirse());
            return true;
        }

        void CambiarSecuencia(IEnumerator antes)
        {
            if (pelea != null) StopCoroutine(pelea);
            golpesSeguidos = 0;
            intangible = false;
            animador.speed = 1f;
            if (circulo != null) Destroy(circulo);
            visual.color = colorBase;
            cuerpo.linearVelocity = Vector2.zero;
            pelea = StartCoroutine(Encadenar(antes));
        }

        IEnumerator Encadenar(IEnumerator antes)
        {
            yield return antes;
            yield return Pelea();
        }

        IEnumerator Pelea()
        {
            yield return Esperar(0.5f);
            while (true)
            {
                if (!JugadorVivo) { Animar("Quieto"); yield return null; continue; }
                var ataque = ElegirAtaque();
                ultimoAtaque = ataque;
                yield return ataque();
                yield return Flotar(Random.Range(0.35f, 0.7f) * Ritmo);
            }
        }

        Func<IEnumerator> ElegirAtaque()
        {
            invocados.RemoveAll(e => e == null || e.Muerto);
            float distancia = Mathf.Abs(Jugador.transform.position.x - transform.position.x);

            // (ataque, peso): más peso = más probable. Nunca repite el anterior.
            var opciones = new List<(Func<IEnumerator> ataque, float peso)>
            {
                (Tajos, distancia < 8f ? 4f : 2f),
                (Explosion, 2.5f),
                (Ondas, distancia > 6f ? 3.5f : 1.5f),
            };
            if (invocados.Count == 0) opciones.Add((Invocar, 1.8f));
            if (furia) opciones.Add((Lluvia, 2.2f));

            var validas = opciones.Where(o => o.ataque != ultimoAtaque).ToList();
            float dado = Random.value * validas.Sum(o => o.peso);
            foreach (var (ataque, peso) in validas)
            {
                if (dado < peso) return ataque;
                dado -= peso;
            }
            return validas.Last().ataque;
        }

        // ---------- Ataques ----------

        IEnumerator Tajos()
        {
            // Se acerca hasta tener al jugador a tiro.
            Animar("Quieto");
            for (float t = 0; t < 1.1f && JugadorVivo && Mathf.Abs(DistanciaX()) > 3.6f; t += Time.fixedDeltaTime)
            {
                MirarAlJugador();
                cuerpo.linearVelocity = new Vector2(Direccion * velocidadVuelo * 1.5f, AlturaHacia(SueloY));
                yield return new WaitForFixedUpdate();
            }
            MirarAlJugador();
            cuerpo.linearVelocity = Vector2.zero;
            Animar("AvisoTajo1", true);
            yield return Avisar(0.5f);
            yield return Corte("Tajo1", 11f, new Vector2(1.9f, 2.1f), new Vector2(4.2f, 4.6f));

            if (furia || Random.value < 0.55f)
            {
                MirarAlJugador();
                Animar("AvisoTajo2", true);
                yield return Avisar(0.42f);
                yield return Corte("Tajo2", 7f, new Vector2(0.4f, 1.3f), new Vector2(5.6f, 2.2f)); // barrido bajo por ambos lados
            }
            yield return Esperar(0.5f);
        }

        IEnumerator Corte(string animacion, float impulso, Vector2 centro, Vector2 tamano)
        {
            Animar(animacion, true);
            Sonido.Reproducir(sonidoCorte, 0.9f, 0.08f);
            cuerpo.linearVelocity = new Vector2(Direccion * impulso, 0f);
            for (float t = 0; t < 0.2f; t += Time.fixedDeltaTime)
            {
                DanarEn(cuerpo.position + new Vector2(centro.x * Direccion, centro.y), tamano, 1);
                cuerpo.linearVelocity *= 0.9f;
                yield return new WaitForFixedUpdate();
            }
            cuerpo.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.2f);
        }

        IEnumerator Explosion()
        {
            yield return Desvanecer(1f, 0f);
            float x = Mathf.Clamp(Jugador.transform.position.x, arena.xMin + 2f, arena.xMax - 2f);
            float y = Mathf.Clamp(Jugador.transform.position.y - 1f, SueloY, SueloY + 3f);
            Colocar(new Vector2(x, y));

            const float radio = 3.3f;
            Vector2 centro = new Vector2(x, y + 1.9f);
            circulo = Instantiate(prefabAviso, centro, Quaternion.identity);
            circulo.transform.localScale = Vector3.one * (radio * 2f / 4f);
            Sonido.Reproducir(sonidoAviso, 0.8f);
            yield return Esperar(0.35f * Ritmo);       // primero se ve el círculo, luego al jefe
            MirarAlJugador();
            Animar("AvisoExplosion", true);
            yield return Desvanecer(0f, 1f);
            yield return Esperar(0.35f * Ritmo);
            Destroy(circulo);

            Animar("Explosion", true);
            Sonido.Reproducir(sonidoExplosion, 1f);
            CamaraSeguimiento.Sacudir(0.35f, 0.3f);
            for (float t = 0; t < 0.22f; t += Time.fixedDeltaTime)
            {
                var golpe = Physics2D.OverlapCircle(centro, radio * 0.92f, capaJugador);
                if (golpe != null) Jugador.RecibirDano(1, transform.position);
                yield return new WaitForFixedUpdate();
            }
            yield return Esperar(0.7f);                // ventana para castigarlo
        }

        IEnumerator Ondas()
        {
            int cantidad = furia ? 3 : 2;
            for (int i = 0; i < cantidad; i++)
            {
                MirarAlJugador();
                Animar("AvisoTajo1", true);
                yield return Avisar(i == 0 ? 0.55f : 0.35f);
                Animar("Tajo1", true);
                Sonido.Reproducir(sonidoCorte, 0.9f, 0.08f);
                var onda = Instantiate(prefabOnda, new Vector2(transform.position.x + Direccion * 1.5f, arena.yMin + 0.9f), Quaternion.identity);
                onda.Lanzar(Direccion, furia ? 13f : 10.5f);
                yield return Esperar(0.3f);
            }
            yield return Esperar(0.5f);
        }

        IEnumerator Invocar()
        {
            MirarAlJugador();
            Animar("Invocar", true);
            Sonido.Reproducir(sonidoRugido, 0.5f, 0.1f);
            yield return Esperar(0.5f);
            for (int i = -1; i <= 1; i += 2)
            {
                float x = Mathf.Clamp(transform.position.x + i * 3f, arena.xMin + 1.5f, arena.xMax - 1.5f);
                var espectro = Instantiate(prefabEspectro, new Vector3(x, SueloY + 4.5f), Quaternion.identity);
                espectro.Temporal = true;
                invocados.Add(espectro);
            }
            yield return Esperar(0.7f);
        }

        IEnumerator Lluvia()
        {
            MirarAlJugador();
            Animar("Invocar", true);
            Sonido.Reproducir(sonidoRugido, 0.8f);
            CamaraSeguimiento.Sacudir(0.25f, 1f);
            yield return Esperar(0.4f);
            for (int i = 0; i < 6; i++)
            {
                // Alterna: una sobre el jugador, otra al azar.
                float x = i % 2 == 0 ? Jugador.transform.position.x : Random.Range(arena.xMin + 1f, arena.xMax - 1f);
                var piedra = Instantiate(prefabEstalactita, new Vector3(x, arena.yMax - 0.4f), Quaternion.identity);
                piedra.CaerYDestruirse();
                yield return Esperar(0.32f);
            }
            yield return Esperar(0.5f);
        }

        // ---------- Transiciones ----------

        IEnumerator EntrarEnFuria()
        {
            furia = true;
            colorBase = new Color(1f, 0.72f, 0.78f);
            visual.color = colorBase;
            Animar("Invocar", true);
            Sonido.Reproducir(sonidoRugido, 1f);
            CamaraSeguimiento.Sacudir(0.4f, 1f);
            yield return Esperar(1.3f);
        }

        IEnumerator Aturdirse()
        {
            Animar("Quieto");
            animador.speed = 0.3f;
            visual.color = new Color(0.65f, 0.75f, 1f);
            CamaraSeguimiento.Sacudir(0.25f, 0.25f);
            yield return Esperar(1.4f);
            animador.speed = 1f;
            visual.color = colorBase;
            golpesSeguidos = 0;
        }

        protected override void Morir()
        {
            animador.speed = 1f;
            if (circulo != null) Destroy(circulo);
            foreach (var e in invocados.Where(e => e != null && !e.Muerto)) e.RecibirDano(999, transform.position);
            base.Morir();
            pelea = null;
            Sonido.Reproducir(sonidoRugido, 1f);
            CamaraSeguimiento.PausaDeGolpe(0.35f);
            CamaraSeguimiento.Sacudir(0.5f, 1.4f);
        }

        protected override IEnumerator Desaparecer()
        {
            yield return new WaitForSeconds(2.2f);
            visual.enabled = false;
        }

        public override void Reiniciar()
        {
            furia = intangible = false;
            if (circulo != null) Destroy(circulo);
            animador.speed = 1f;
            colorBase = Color.white;
            golpesSeguidos = 0;
            ultimoAtaque = null;
            invocados.Clear();
            pelea = null;
            base.Reiniciar();
            Dormido = true;
        }

        // ---------- Ayudas ----------

        float DistanciaX() => Jugador.transform.position.x - transform.position.x;
        float AlturaHacia(float y) => Mathf.Clamp((y - cuerpo.position.y) * 6f, -8f, 8f);

        void Colocar(Vector2 donde)
        {
            cuerpo.position = donde;
            transform.position = donde;
            cuerpo.linearVelocity = Vector2.zero;
        }

        IEnumerator Avisar(float segundos)
        {
            Sonido.Reproducir(sonidoAviso, 0.45f);
            yield return Esperar(segundos * Ritmo);
        }

        static IEnumerator Esperar(float segundos) { yield return new WaitForSeconds(segundos); }

        /// <summary>Se desliza cerca del jugador entre ataque y ataque.</summary>
        IEnumerator Flotar(float segundos)
        {
            Animar("Quieto");
            for (float t = 0; t < segundos; t += Time.fixedDeltaTime)
            {
                if (JugadorVivo)
                {
                    MirarAlJugador();
                    float dx = DistanciaX();
                    float vx = Mathf.Abs(dx) > 5f ? Mathf.Sign(dx) * velocidadVuelo * 0.6f : 0f;
                    cuerpo.linearVelocity = new Vector2(vx, AlturaHacia(SueloY + 0.2f * Mathf.Sin(Time.time * 3f)));
                }
                yield return new WaitForFixedUpdate();
            }
            cuerpo.linearVelocity = Vector2.zero;
        }

        IEnumerator Desvanecer(float desde, float hasta)
        {
            intangible = true;
            if (hasta < desde) Sonido.Reproducir(sonidoTele, 0.7f);
            for (float t = 0; t < 0.22f; t += Time.deltaTime)
            {
                visual.color = new Color(colorBase.r, colorBase.g, colorBase.b, Mathf.Lerp(desde, hasta, t / 0.22f));
                yield return null;
            }
            visual.color = new Color(colorBase.r, colorBase.g, colorBase.b, hasta);
            intangible = hasta < 0.5f;
        }
    }
}
