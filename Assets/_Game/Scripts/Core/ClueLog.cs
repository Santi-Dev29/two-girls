using System;
using System.Collections.Generic;
using TwoGirls.Data;
using UnityEngine;

namespace TwoGirls.Core
{
    /// <summary>
    /// Registro de todo lo que el jugador descubrió en la partida.
    /// La libreta, el desbloqueo de preguntas y el gestor de pistas se van a colgar de acá
    /// escuchando el evento Discovered.
    /// </summary>
    public static class ClueLog
    {
        static readonly List<ClueData> found = new List<ClueData>();

        public static IReadOnlyList<ClueData> Found => found;

        public static event Action<ClueData> Discovered;

        public static bool Has(ClueData clue) => clue != null && found.Contains(clue);

        /// <summary>Devuelve true si la pista es nueva.</summary>
        public static bool Discover(ClueData clue)
        {
            if (clue == null || found.Contains(clue)) return false;
            found.Add(clue);
            Discovered?.Invoke(clue);
            return true;
        }

        /// <summary>Empieza una partida nueva (se llama al cargar la noche).</summary>
        public static void Clear() => found.Clear();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            found.Clear();
            Discovered = null;
        }
    }
}
