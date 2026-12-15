using System.Collections;
using JuegoLenguajes.Comun;
using JuegoLenguajes.Cueva;
using UnityEngine;

// La pelea final del Nivel 3: la reja se abre con la corona, se cierra al entrar y
// al vencer al jefe se pasa a la escena final sin dejar que el jugador salga del mapa.
public class GuaridaDemonio : MonoBehaviour, IReiniciable
{
    [SerializeField] private BossDemonio jefe;
    [SerializeField] private PuertaReja reja;
    [SerializeField] private Rect zonaCamara;
    [SerializeField] private float tamanoCamara = 5.6f;
    [SerializeField] private AudioClip musicaJefe;

    private CamaraSeguimiento camara;
    private bool enCurso, vencido;

    private void Start()
    {
        camara = Camera.main.GetComponent<CamaraSeguimiento>();
        jefe.AlMorir += JefeVencido;
        Corona.AlRecoger += AbrirReja;
        if (GameManager.Instancia.VidasIlimitadas) AbrirReja();      // partida continuada con la corona
    }

    private void OnDestroy() => Corona.AlRecoger -= AbrirReja;

    private void AbrirReja() => reja.Abrir();

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (enCurso || vencido || !otro.TryGetComponent(out JugadorVida vida) || vida.Muerto) return;
        enCurso = true;
        reja.Cerrar();
        camara.FijarZona(zonaCamara, tamanoCamara);
        InterfazCueva.MostrarJefe("EL DEMONIO DE LA LAVA", () => (float)jefe.Vida / jefe.VidaMaxima);
        GestorCueva.CambiarMusica(musicaJefe);
        jefe.Despertar();
    }

    public void Reiniciar()
    {
        if (vencido || !enCurso) return;
        enCurso = false;
        reja.Abrir();
        InterfazCueva.OcultarJefe();
        camara.LiberarZona();
        GestorCueva.MusicaDelNivel();
    }

    private void JefeVencido()
    {
        vencido = true;
        foreach (var geiser in FindObjectsByType<Geiser>()) if (geiser.transform.parent == null) Destroy(geiser.gameObject);
        foreach (var onda in FindObjectsByType<OndaGuadana>()) Destroy(onda.gameObject);
        GestorCueva.CambiarMusica(null);
        StartCoroutine(Terminar());
    }

    private IEnumerator Terminar()
    {
        JugadorVida.Actual.HacerInvulnerable(30f);
        yield return new WaitForSeconds(1.6f);
        InterfazCueva.OcultarJefe();
        JugadorVida.Actual.GetComponent<JugadorMovimiento>().Inmovil = true;
        GestorCueva.CompletarNivel();
    }
}
