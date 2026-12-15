using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JuegoLenguajes.Comun
{
    /// <summary>
    /// Espada (frente, arriba y abajo con rebote), arco y curación.
    /// Golpear con la espada da alma; el alma se gasta en flechas o en curarse.
    /// </summary>
    [RequireComponent(typeof(JugadorMovimiento), typeof(JugadorVida), typeof(EntradaJugador))]
    public class JugadorCombate : MonoBehaviour
    {
        public enum Accion { Ninguna, Espada1, Espada2, Arco, Curar }

        [Header("Armas disponibles en este nivel")]
        public bool tieneEspada = true;
        public bool tieneArco = true;

        [Header("Espada")]
        [SerializeField] int danoEspada = 2;
        [SerializeField] float esperaEspada = 0.32f;
        [SerializeField] GameObject prefabCorte;

        [Header("Arco")]
        [SerializeField] int danoFlecha = 2;
        [SerializeField] float esperaArco = 0.45f;
        [SerializeField] Flecha prefabFlecha;

        [Header("Alma")]
        [SerializeField] int almaMaxima = 6;
        [SerializeField] int costoFlecha = 1;
        [SerializeField] int costoCurar = 3;
        [SerializeField] float tiempoCurar = 0.9f;

        [Header("Efectos")]
        [SerializeField] AudioClip sonidoEspada, sonidoGolpe, sonidoArco, sonidoCurar;
        [SerializeField] GameObject particulasGolpe, particulasCurar;

        JugadorMovimiento movimiento;
        JugadorVida vida;
        EntradaJugador entrada;
        float siguienteAtaque, finAccion, relojCurar;
        bool segundoCorte;
        int mascaraObjetivos;
        readonly HashSet<IDanable> golpeados = new HashSet<IDanable>();

        public int Alma { get; private set; }
        public int AlmaMaxima => almaMaxima;
        public Accion AccionActual { get; private set; }
        /// <summary>Cambia con cada ataque: la animación sabe que debe reiniciarse.</summary>
        public int NumeroAccion { get; private set; }

        /// <summary>Flechas más rápidas y sin gastar alma (premio temporal).</summary>
        public bool ArcoPotenciado { get; set; }

        /// <summary>(alma actual, alma máxima)</summary>
        public event Action<int, int> OnAlmaCambiada;

        void Awake()
        {
            movimiento = GetComponent<JugadorMovimiento>();
            vida = GetComponent<JugadorVida>();
            entrada = GetComponent<EntradaJugador>();
            mascaraObjetivos = ~(1 << gameObject.layer);
            almaMaxima += ProgresoJugador.AlmaExtra;
            Alma = almaMaxima / 2;
        }

        void Start()
        {
            OnAlmaCambiada?.Invoke(Alma, almaMaxima);
            vida.OnMuerte += () => { StopAllCoroutines(); AccionActual = Accion.Ninguna; };
        }

        void Update()
        {
            if (vida.Muerto) return;
            if (AccionActual == Accion.Curar) { ContinuarCuracion(); return; }
            if (AccionActual != Accion.Ninguna && Time.time >= finAccion) AccionActual = Accion.Ninguna;
            if (movimiento.Inmovil || movimiento.EnDash) return;

            if (entrada.CurarMantenido && movimiento.EnSuelo && Alma >= costoCurar && vida.Vida < vida.VidaMaxima)
            {
                Empezar(Accion.Curar, 0f);
                relojCurar = 0f;
                movimiento.Inmovil = true;
            }
            else if (Time.time < siguienteAtaque) return;
            else if (entrada.EspadaPulsada && tieneEspada) StartCoroutine(AtacarConEspada());
            else if (entrada.ArcoPulsado && tieneArco && (ArcoPotenciado || Alma >= costoFlecha)) StartCoroutine(Disparar());
        }

        void Empezar(Accion accion, float duracion)
        {
            AccionActual = accion;
            NumeroAccion++;
            finAccion = Time.time + duracion;
        }

        IEnumerator AtacarConEspada()
        {
            siguienteAtaque = Time.time + esperaEspada;
            segundoCorte = !segundoCorte;
            Empezar(segundoCorte ? Accion.Espada1 : Accion.Espada2, 0.26f);
            Sonido.Reproducir(sonidoEspada, 0.7f, 0.12f);

            int dir = movimiento.Direccion;
            bool arriba = entrada.Vertical > 0;
            bool abajo = entrada.Vertical < 0 && !movimiento.EnSuelo;
            Vector2 centro, tamano;
            float angulo;
            if (arriba) { centro = new Vector2(0f, 2f); tamano = new Vector2(2f, 2.2f); angulo = 90f; }
            else if (abajo) { centro = new Vector2(0f, -0.7f); tamano = new Vector2(1.7f, 1.9f); angulo = -90f; }
            else { centro = new Vector2(1.35f * dir, 0.6f); tamano = new Vector2(2.4f, 1.7f); angulo = dir > 0 ? 0f : 180f; }

            var corte = Instantiate(prefabCorte, transform);
            corte.transform.localPosition = centro * (arriba || abajo ? 0.85f : 0.75f);
            corte.transform.rotation = Quaternion.Euler(0f, 0f, angulo);

            // La hoja "corta" durante unas décimas; cada objetivo se golpea una sola vez.
            golpeados.Clear();
            bool reboto = false;
            for (float t = 0f; t < 0.12f; t += Time.deltaTime)
            {
                Vector2 punto = (Vector2)transform.position + centro;
                foreach (var col in Physics2D.OverlapBoxAll(punto, tamano, 0f, mascaraObjetivos))
                {
                    var objetivo = col.GetComponentInParent<IDanable>();
                    bool dio = objetivo != null && golpeados.Add(objetivo) && objetivo.RecibirDano(danoEspada, transform.position);
                    if (dio)
                    {
                        GanarAlma(1);
                        Impacto(col.ClosestPoint(punto));
                        if (!abajo && !arriba && movimiento.EnSuelo) movimiento.Empujar(new Vector2(-dir * 4f, 0f), 0.06f);
                    }
                    if (abajo && !reboto && (dio || col.GetComponentInParent<IRebotable>() != null))
                    {
                        reboto = true;
                        movimiento.Rebotar();
                        if (!dio) Impacto(col.ClosestPoint(punto));
                    }
                }
                yield return null;
            }
        }

        IEnumerator Disparar()
        {
            siguienteAtaque = Time.time + (ArcoPotenciado ? esperaArco * 0.5f : esperaArco);
            if (!ArcoPotenciado) CambiarAlma(-costoFlecha);
            Empezar(Accion.Arco, 0.4f);
            int dir = movimiento.Direccion;
            yield return new WaitForSeconds(0.14f);
            Sonido.Reproducir(sonidoArco, 0.8f, 0.08f);
            var flecha = Instantiate(prefabFlecha, transform.position + new Vector3(0.6f * dir, 0.5f), Quaternion.identity);
            flecha.Lanzar(dir, danoFlecha, mascaraObjetivos);
        }

        void ContinuarCuracion()
        {
            relojCurar += Time.deltaTime;
            bool interrumpido = !entrada.CurarMantenido || Time.time < vida.FinAnimacionDano;
            if (!interrumpido && relojCurar < tiempoCurar) return;
            if (!interrumpido)
            {
                CambiarAlma(-costoCurar);
                vida.Curar(1);
                Sonido.Reproducir(sonidoCurar, 0.8f);
                if (particulasCurar != null) Instantiate(particulasCurar, transform.position + Vector3.up * 0.5f, Quaternion.identity);
            }
            AccionActual = Accion.Ninguna;
            movimiento.Inmovil = false;
        }

        void Impacto(Vector2 punto)
        {
            Sonido.Reproducir(sonidoGolpe, 0.8f, 0.1f);
            CamaraSeguimiento.PausaDeGolpe(0.05f);
            CamaraSeguimiento.Sacudir(0.12f, 0.1f);
            if (particulasGolpe != null) Instantiate(particulasGolpe, punto, Quaternion.identity);
        }

        public void GanarAlma(int cantidad) => CambiarAlma(cantidad);

        void CambiarAlma(int cambio)
        {
            Alma = Mathf.Clamp(Alma + cambio, 0, almaMaxima);
            OnAlmaCambiada?.Invoke(Alma, almaMaxima);
        }

        public void AumentarAlmaMaxima(int cantidad)
        {
            ProgresoJugador.AlmaExtra += cantidad;
            almaMaxima += cantidad;
            CambiarAlma(almaMaxima);
        }
    }
}
