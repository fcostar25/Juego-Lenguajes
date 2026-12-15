using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoLenguajes.Comun
{
    /// <summary>Dibuja corazones, alma y puntaje, y funde a negro al morir. Solo escucha los eventos del jugador.</summary>
    public class HUDJugador : MonoBehaviour
    {
        [SerializeField] RectTransform filaVida, filaAlma;
        [SerializeField] Sprite vidaLlena, vidaMedia, vidaVacia, almaLlena, almaVacia;
        [SerializeField] Image fundido;
        [SerializeField] Text puntos;

        readonly List<Image> iconosVida = new List<Image>(), iconosAlma = new List<Image>();
        JugadorVida vida;
        JugadorCombate combate;
        Coroutine rutinaFundido;

        void Start()
        {
            vida = JugadorVida.Actual;
            if (vida == null) { Debug.LogWarning("HUDJugador: no hay un Jugador en la escena."); return; }
            combate = vida.GetComponent<JugadorCombate>();
            vida.OnVidaCambiada += PintarVida;
            vida.OnMuerte += AlMorir;
            vida.OnReaparecer += Aclarar;
            vida.OnPeligro += Parpadear;
            combate.OnAlmaCambiada += PintarAlma;
            PintarVida(vida.Vida, vida.VidaMaxima);
            PintarAlma(combate.Alma, combate.AlmaMaxima);
            Fundir(1f, 0f, 0f, 0.8f);

            if (GameManager.Instancia == null) return;
            GameManager.Instancia.EstadoCambiado += PintarPuntos;
            PintarPuntos(0, GameManager.Instancia.Puntaje);
        }

        void PintarPuntos(int vidas, int total) => puntos.text = $"PUNTOS  {total}";

        void OnDestroy()
        {
            if (GameManager.Instancia != null) GameManager.Instancia.EstadoCambiado -= PintarPuntos;
            if (vida == null) return;
            vida.OnVidaCambiada -= PintarVida;
            vida.OnMuerte -= AlMorir;
            vida.OnReaparecer -= Aclarar;
            vida.OnPeligro -= Parpadear;
            combate.OnAlmaCambiada -= PintarAlma;
        }

        void PintarVida(int actual, int maxima) => Pintar(iconosVida, filaVida, actual, maxima, 2, vidaLlena, vidaMedia, vidaVacia);
        void PintarAlma(int actual, int maxima) => Pintar(iconosAlma, filaAlma, actual, maxima, 1, almaLlena, almaLlena, almaVacia);

        static void Pintar(List<Image> iconos, RectTransform fila, int actual, int maxima, int porIcono, Sprite lleno, Sprite medio, Sprite vacio)
        {
            int total = maxima / porIcono;
            while (iconos.Count < total)
            {
                var imagen = new GameObject("Icono", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                imagen.transform.SetParent(fila, false);
                imagen.raycastTarget = false;
                imagen.preserveAspect = true;
                iconos.Add(imagen);
            }
            for (int i = 0; i < iconos.Count; i++)
            {
                iconos[i].gameObject.SetActive(i < total);
                int resto = actual - i * porIcono;
                iconos[i].sprite = resto >= porIcono ? lleno : resto > 0 ? medio : vacio;
            }
        }

        void AlMorir() => Fundir(0f, 1f, 1f, 0.7f);
        void Aclarar() => Fundir(1f, 0f, 0.1f, 0.6f);
        void Parpadear() => StartCoroutine(Parpadeo());

        IEnumerator Parpadeo()
        {
            Fundir(0f, 1f, 0.1f, 0.2f);
            yield return new WaitForSeconds(0.45f);
            if (!vida.Muerto) Fundir(1f, 0f, 0f, 0.3f);
        }

        void Fundir(float desde, float hasta, float espera, float duracion)
        {
            if (rutinaFundido != null) StopCoroutine(rutinaFundido);
            rutinaFundido = StartCoroutine(RutinaFundido(desde, hasta, espera, duracion));
        }

        IEnumerator RutinaFundido(float desde, float hasta, float espera, float duracion)
        {
            fundido.color = new Color(0, 0, 0, desde);
            yield return new WaitForSeconds(espera);
            for (float t = 0; t < duracion; t += Time.deltaTime)
            {
                fundido.color = new Color(0, 0, 0, Mathf.Lerp(desde, hasta, t / duracion));
                yield return null;
            }
            fundido.color = new Color(0, 0, 0, hasta);
        }
    }
}
