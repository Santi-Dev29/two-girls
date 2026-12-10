using System;
using System.Collections.Generic;
using TwoGirls.Data;
using UnityEngine;

namespace TwoGirls.Core
{
    /// <summary>
    /// La libreta del novio: guarda las respuestas de cada Sofía (lado a lado) y qué datos
    /// marcó el jugador como "dudosos". Los datos encontrados en sí están en ClueLog.
    /// </summary>
    public static class Notebook
    {
        public class Row
        {
            public QuestionData question;
            public string answerBuzoGris;
            public string answerManta;
        }

        static readonly List<Row> rows = new List<Row>();
        static readonly HashSet<ClueData> doubtful = new HashSet<ClueData>();

        public static IReadOnlyList<Row> Rows => rows;

        public static event Action Changed;

        public static void RecordAnswer(QuestionData question, SofiaId who, string answer)
        {
            var row = rows.Find(r => r.question == question);
            if (row == null)
            {
                row = new Row { question = question };
                rows.Add(row);
            }
            if (who == SofiaId.BuzoGris) row.answerBuzoGris = answer;
            else row.answerManta = answer;
            Changed?.Invoke();
        }

        public static bool HasAsked(QuestionData question, SofiaId who)
        {
            var row = rows.Find(r => r.question == question);
            if (row == null) return false;
            return who == SofiaId.BuzoGris ? row.answerBuzoGris != null : row.answerManta != null;
        }

        public static string GetAnswer(QuestionData question, SofiaId who)
        {
            var row = rows.Find(r => r.question == question);
            if (row == null) return null;
            return who == SofiaId.BuzoGris ? row.answerBuzoGris : row.answerManta;
        }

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
