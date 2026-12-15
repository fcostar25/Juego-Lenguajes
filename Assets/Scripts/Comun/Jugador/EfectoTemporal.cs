using UnityEngine;

namespace JuegoLenguajes.Comun
{
    /// <summary>Pasa unos sprites una vez y se destruye (cortes, destellos).</summary>
    public class EfectoTemporal : MonoBehaviour
    {
        [SerializeField] Sprite[] cuadros;
        [SerializeField] float duracionCuadro = 0.045f;

        SpriteRenderer visual;
        float reloj;

        void Awake() => visual = GetComponent<SpriteRenderer>();

        void Update()
        {
            reloj += Time.deltaTime;
            int i = Mathf.FloorToInt(reloj / duracionCuadro);
            if (i >= cuadros.Length) Destroy(gameObject);
            else visual.sprite = cuadros[i];
        }
    }
}
