using UnityEngine;

namespace JuegoLenguajes.Cueva
{
    /// <summary>Va y viene entre su posición inicial y un desplazamiento, con una pausa en cada extremo.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlataformaMovil : MonoBehaviour
    {
        [SerializeField] Vector2 desplazamiento = new Vector2(5f, 0f);
        [SerializeField] float velocidad = 2.6f;
        [SerializeField] float pausa = 0.6f;

        Rigidbody2D cuerpo;
        Vector2 a, b;
        bool haciaB = true;
        float espera;

        void Awake()
        {
            cuerpo = GetComponent<Rigidbody2D>();
            a = transform.position;
            b = a + desplazamiento;
        }

        void FixedUpdate()
        {
            espera -= Time.fixedDeltaTime;
            Vector2 resto = (haciaB ? b : a) - cuerpo.position;
            float paso = velocidad * Time.fixedDeltaTime;
            if (espera > 0f) cuerpo.linearVelocity = Vector2.zero;
            else if (resto.magnitude <= paso)
            {
                cuerpo.linearVelocity = Vector2.zero;
                haciaB = !haciaB;
                espera = pausa;
            }
            else cuerpo.linearVelocity = resto.normalized * velocidad;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Vector3 desde = Application.isPlaying ? (Vector3)a : transform.position;
            Gizmos.DrawLine(desde, desde + (Vector3)desplazamiento);
            Gizmos.DrawWireCube(desde + (Vector3)desplazamiento, new Vector3(3f, 0.5f));
        }
    }
}
