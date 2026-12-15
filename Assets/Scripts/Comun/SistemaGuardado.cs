using System;
using System.IO;
using UnityEngine;

// Guarda y carga la partida en un archivo JSON, sin caerse si el archivo falta o esta danado. Autor: Fernando Costa.
public static class SistemaGuardado
{
    private const string NombreArchivo = "partida.json";

    private static string Ruta => Path.Combine(Application.persistentDataPath, NombreArchivo);

    public static bool ExistePartida => File.Exists(Ruta);

    public static void Guardar(DatosPartida datos)
    {
        try
        {
            string json = JsonUtility.ToJson(datos, true);
            File.WriteAllText(Ruta, json);
            Debug.Log($"Partida guardada en {Ruta}");
        }
        catch (Exception e)
        {
            Debug.LogError($"No se pudo guardar la partida: {e.Message}");
        }
    }

    // Devuelve null si no hay partida o si el archivo esta danado.
    public static DatosPartida Cargar()
    {
        try
        {
            string json = File.ReadAllText(Ruta);
            DatosPartida datos = JsonUtility.FromJson<DatosPartida>(json);
            if (datos == null) throw new ArgumentException("El archivo esta vacio");
            return datos;
        }
        catch (FileNotFoundException)
        {
            Debug.LogWarning("No hay partida guardada todavia.");
            return null;
        }
        catch (ArgumentException e)
        {
            Debug.LogWarning($"El archivo de guardado esta danado: {e.Message}");
            return null;
        }
        catch (IOException e)
        {
            Debug.LogError($"Error al leer la partida: {e.Message}");
            return null;
        }
    }

    public static void Borrar()
    {
        if (ExistePartida) File.Delete(Ruta);
    }
}
