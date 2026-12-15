using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Superficie
{
    public enum TipoEfecto
    {
        Lento,       // golpe del caracol: camina mas lento
        SaltoDebil,  // picadura de abeja: salta menos
        ArcoRapido   // recompensa por matar al jabali: dispara mas rapido
    }

    /// <summary>Efectos temporales que los enemigos pequenos aplican al jugador.</summary>
    public class EfectosEstado : MonoBehaviour
    {
        [Header("Multiplicadores")]
        [Range(0.1f, 1f)] public float multiplicadorLento = 0.5f;
        [Range(0.1f, 1f)] public float multiplicadorSaltoDebil = 0.62f;
        [Range(1f, 3f)] public float multiplicadorArcoRapido = 1.8f;

        readonly Dictionary<TipoEfecto, float> finEfecto = new Dictionary<TipoEfecto, float>();

        /// <summary>Se dispara cuando se aplica un efecto (tipo, duracion).</summary>
        public event Action<TipoEfecto, float> AlAplicar;

        public void Aplicar(TipoEfecto tipo, float duracion)
        {
            float fin = Time.time + duracion;
            finEfecto[tipo] = Mathf.Max(fin, finEfecto.TryGetValue(tipo, out var f) ? f : 0f);
            AlAplicar?.Invoke(tipo, duracion);
        }

        public float Restante(TipoEfecto tipo) =>
            finEfecto.TryGetValue(tipo, out var fin) ? Mathf.Max(0f, fin - Time.time) : 0f;

        public bool Activo(TipoEfecto tipo) => Restante(tipo) > 0f;

        /// <summary>Efectos activos ordenados por el tiempo que les queda.</summary>
        public IEnumerable<KeyValuePair<TipoEfecto, float>> Activos =>
            finEfecto.Keys
                .Select(t => new KeyValuePair<TipoEfecto, float>(t, Restante(t)))
                .Where(p => p.Value > 0f)
                .OrderBy(p => p.Value);

        public float MultVelocidad => Activo(TipoEfecto.Lento) ? multiplicadorLento : 1f;
        public float MultSalto => Activo(TipoEfecto.SaltoDebil) ? multiplicadorSaltoDebil : 1f;
        public float MultCadencia => Activo(TipoEfecto.ArcoRapido) ? multiplicadorArcoRapido : 1f;

        public void Limpiar() => finEfecto.Clear();
    }
}
