using System;
using System.Collections;
using UnityEngine;

namespace Superficie
{
    /// <summary>
    /// Vida del jugador en MEDIOS corazones: 5 corazones = 10 medios.
    /// Enemigo pequeno = 1 medio, jefe = 2 medios (un corazon entero).
    /// </summary>
    public class JugadorVida : MonoBehaviour, IDaniable
    {
        public static JugadorVida Instancia { get; private set; }

        public int corazones = 5;
        public float tiempoInvulnerable = 1.1f;
        public float tiempoHerido = 0.3f;
        public Vector2 empuje = new Vector2(7f, 8f);

        public int MaxMedios => corazones * 2;
        public int Medios { get; private set; }
        public bool Muerto { get; private set; }
        public bool Herido => Time.time < finHerido;
        public bool Invulnerable => Muerto || Time.time < finInvulnerable;
        public bool EstaVivo => !Muerto;

        /// <summary>(medios actuales, medios maximos)</summary>
        public event Action<int, int> AlCambiarVida;
        public event Action AlMorir;

        JugadorMovimiento movimiento;
        SpriteRenderer render;
        float finInvulnerable, finHerido;
        Coroutine parpadeo;

        void Awake()
        {
            Instancia = this;
            movimiento = GetComponent<JugadorMovimiento>();
            render = GetComponent<SpriteRenderer>();
            Medios = MaxMedios;
        }

        void Start() => AlCambiarVida?.Invoke(Medios, MaxMedios);

        public void RecibirDanio(int cantidad, Vector2 origen) => Golpear(cantidad, origen);

        /// <summary>Aplica dano. Devuelve true si el golpe entro (no estaba invulnerable).</summary>
        public bool Golpear(int medios, Vector2 origen, bool ignorarInvulnerable = false, bool conEmpuje = true)
        {
            if (Muerto || (Invulnerable && !ignorarInvulnerable)) return false;

            Medios = Mathf.Max(0, Medios - medios);
            AlCambiarVida?.Invoke(Medios, MaxMedios);
            finInvulnerable = Time.time + tiempoInvulnerable;
            finHerido = Time.time + tiempoHerido;
            CamaraSeguimiento.Temblar(0.15f, medios >= 2 ? 0.25f : 0.12f);

            if (Medios <= 0)
            {
                Morir();
                return true;
            }

            if (conEmpuje && movimiento != null)
            {
                float lado = Mathf.Sign(transform.position.x - origen.x);
                if (lado == 0f) lado = 1f;
                movimiento.Empujar(new Vector2(lado * empuje.x, empuje.y), 0.2f);
            }
            if (parpadeo != null) StopCoroutine(parpadeo);
            parpadeo = StartCoroutine(Parpadear());
            return true;
        }

        public void Curar(int medios)
        {
            if (Muerto) return;
            Medios = Mathf.Min(MaxMedios, Medios + medios);
            AlCambiarVida?.Invoke(Medios, MaxMedios);
        }

        void Morir()
        {
            Muerto = true;
            if (movimiento != null) movimiento.Detener();
            AlMorir?.Invoke();
            if (GestorNivel.Instancia != null) GestorNivel.Instancia.JugadorMurio();
        }

        /// <summary>Lo llama el GestorNivel al reaparecer en el checkpoint.</summary>
        public void Revivir(Vector3 posicion)
        {
            Muerto = false;
            Medios = MaxMedios;
            transform.position = posicion;
            if (movimiento != null) movimiento.Detener();
            finInvulnerable = Time.time + 1.5f;
            finHerido = 0f;
            AlCambiarVida?.Invoke(Medios, MaxMedios);
            if (parpadeo != null) StopCoroutine(parpadeo);
            parpadeo = StartCoroutine(Parpadear());
        }

        public void HacerInvulnerable(float segundos) =>
            finInvulnerable = Mathf.Max(finInvulnerable, Time.time + segundos);

        IEnumerator Parpadear()
        {
            while (Time.time < finInvulnerable && !Muerto)
            {
                render.enabled = !render.enabled;
                yield return new WaitForSeconds(0.07f);
            }
            render.enabled = true;
            parpadeo = null;
        }
    }
}
