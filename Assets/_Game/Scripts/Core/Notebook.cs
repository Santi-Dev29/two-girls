using System;
using System.Collections.Generic;
using TwoGirls.Data;
using UnityEngine;

namespace TwoGirls.Core
{
    /// <summary>
    /// La libreta del novio: guarda lo que respondió o cómo reaccionó cada Sofía (lado a lado)
    /// y qué datos marcó el jugador como "dudosos". Los datos encontrados en sí están en ClueLog.
    /// Una fila puede venir de una pregunta (QuestionData) o de una prueba (TestData).
    /// </summary>
    public static class Notebook
    {
        public class Entry
        {
            public string text;
            public int times;          // cuántas veces se hizo (para las pruebas en dos pasos)
            public NightPhase lastPhase;
        }

        public class Row
        {
            public ScriptableObject source;
            public string label;
            public Entry buzoGris;
            public Entry manta;

            public Entry Get(SofiaId who) => who == SofiaId.BuzoGris ? buzoGris : manta;
        }

        static readonly List<Row> rows = new List<Row>();
        static readonly HashSet<ClueData> doubtful = new HashSet<ClueData>();

        public static IReadOnlyList<Row> Rows => rows;

        public static event Action Changed;

        public static void Record(ScriptableObject source, string label, SofiaId who, string text, NightPhase phase)
        {
            var row = rows.Find(r => r.source == source);
            if (row == null)
            {
                row = new Row { source = source, label = label };
                rows.Add(row);
            }

            var entry = row.Get(who);
            if (entry == null)
            {
                entry = new Entry { text = text };
                if (who == SofiaId.BuzoGris) row.buzoGris = entry;
                else row.manta = entry;
            }
            else
            {
                entry.text += "\n— Después: " + text; // segunda vez (pruebas en dos pasos)
            }
            entry.times++;
            entry.lastPhase = phase;
            Changed?.Invoke();
        }

        public static Entry Get(ScriptableObject source, SofiaId who)
        {
            var row = rows.Find(r => r.source == source);
            return row?.Get(who);
        }

        public static bool HasDone(ScriptableObject source, SofiaId who) => Get(source, who) != null;

        public static bool IsDoubtful(ClueData clue) => doubtful.Contains(clue);

        public static void ToggleDoubtful(ClueData clue)
        {
            if (!doubtful.Remove(clue)) doubtful.Add(clue);
            Changed?.Invoke();
        }

        /// <summary>Empieza una partida nueva (se llama al cargar la noche).</summary>
        public static void Clear()
        {
            rows.Clear();
            doubtful.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            rows.Clear();
            doubtful.Clear();
            Changed = null;
        }
    }
}
