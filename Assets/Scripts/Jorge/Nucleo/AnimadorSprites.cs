using System;
using System.Collections.Generic;
using UnityEngine;

namespace Superficie
{
    /// <summary>Una animacion cuadro a cuadro (lista de sprites + velocidad).</summary>
    [Serializable]
    public class AnimacionSprites
    {
        public string nombre;
        public Sprite[] cuadros;
        public float fps = 10f;
        public bool bucle = true;

        public float Duracion => cuadros == null || cuadros.Length == 0 ? 0f : cuadros.Length / fps;
    }

    /// <summary>
    /// Animador sencillo por sprites. Se usa en lugar del Animator de Unity para que
    /// el nivel pueda generarse por codigo y cada animacion se vea en el Inspector.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class AnimadorSprites : MonoBehaviour
    {
        public List<AnimacionSprites> animaciones = new List<AnimacionSprites>();
        public string animacionInicial = "Idle";

        SpriteRenderer render;
        AnimacionSprites actual;
        float tiempo;
        float velocidad = 1f;
        int cuadro;

        public string Actual => actual != null ? actual.nombre : null;
        public int Cuadro => cuadro;
        public bool Terminada { get; private set; }
        public SpriteRenderer Render => render != null ? render : (render = GetComponent<SpriteRenderer>());

        void Awake()
        {
            render = GetComponent<SpriteRenderer>();
            if (!string.IsNullOrEmpty(animacionInicial)) Reproducir(animacionInicial, true);
        }

        public AnimacionSprites Buscar(string nombre)
        {
            for (int i = 0; i < animaciones.Count; i++)
                if (animaciones[i].nombre == nombre) return animaciones[i];
            return null;
        }

        public float Duracion(string nombre)
        {
            var a = Buscar(nombre);
            return a == null ? 0f : a.Duracion;
        }

        /// <summary>Cambia de animacion. Si ya se esta reproduciendo no la reinicia (salvo reiniciar=true).</summary>
        public void Reproducir(string nombre, bool reiniciar = false, float multiplicadorVelocidad = 1f)
        {
            velocidad = multiplicadorVelocidad;
            if (!reiniciar && actual != null && actual.nombre == nombre) return;
            var a = Buscar(nombre);
            if (a == null || a.cuadros == null || a.cuadros.Length == 0) return;
            actual = a;
            tiempo = 0f;
            cuadro = 0;
            Terminada = false;
            Render.sprite = a.cuadros[0];
        }

        void Update()
        {
            if (actual == null || Terminada) return;
            tiempo += Time.deltaTime * velocidad;
            int total = actual.cuadros.Length;
            int c = Mathf.FloorToInt(tiempo * actual.fps);
            if (c >= total)
            {
                if (actual.bucle) c %= total;
                else { c = total - 1; Terminada = true; }
            }
            if (c != cuadro)
            {
                cuadro = c;
                Render.sprite = actual.cuadros[c];
            }
        }
    }
}
