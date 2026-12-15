using System;
using System.Collections.Generic;

// Datos de la partida que se guardan en JSON entre sesiones. Autor: Fernando Costa.
[Serializable]
public class DatosPartida
{
    public int vidas = 3;
    public int puntaje;
    public float tiempoJugado;
    public string escenaActual = "Nivel1";
    public List<string> objetos = new List<string>();
}
