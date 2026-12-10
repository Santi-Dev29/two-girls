using System.Collections.Generic;
using System.Linq;
using TwoGirls.Core;
using TwoGirls.Data;
using UnityEngine;

namespace TwoGirls.Night
{
    /// <summary>
    /// El sorteo de la partida y las reglas para responder. Es estático para que cualquier
    /// sistema lo pueda consultar (la computadora, la libreta, el diálogo).
    /// Si no hay NightDirector en la escena, IsActive es false y todo el contenido aparece.
    /// </summary>
    public static class NightRun
    {
        public static bool IsActive { get; private set; }
        public static NightConfig Config { get; private set; }
        public static SofiaId Copy { get; private set; }
        public static SecretData Secret { get; private set; }

        static readonly List<LayeredClueData> activeLayers = new List<LayeredClueData>();
        static readonly HashSet<LayeredClueData> flipped = new HashSet<LayeredClueData>();

        public static IReadOnlyList<LayeredClueData> ActiveLayers => activeLayers;

        public static SofiaId Real => Copy == SofiaId.BuzoGris ? SofiaId.Manta : SofiaId.BuzoGris;

        public static bool IsFlipped(LayeredClueData layer) => flipped.Contains(layer);

        // ───────────── Sorteo ─────────────

        public static void Setup(NightConfig config)
        {
            Config = config;
            activeLayers.Clear();
            flipped.Clear();

            var rng = config.seed != 0 ? new System.Random(config.seed) : new System.Random();

            Copy = config.randomCopy ? (rng.Next(2) == 0 ? SofiaId.BuzoGris : SofiaId.Manta) : config.forcedCopy;

            var pool = config.layerPool.Where(l => l != null).OrderBy(_ => rng.Next()).ToList();
            activeLayers.AddRange(pool.Take(Mathf.Max(0, config.layersPerNight)));
            foreach (var layer in activeLayers)
                if (layer.misleadingSourceAlt != null && rng.Next(2) == 0)
                    flipped.Add(layer);

            var secrets = config.secretPool.Where(s => s != null).ToList();
            Secret = secrets.Count > 0 ? secrets[rng.Next(secrets.Count)] : null;

            IsActive = true;

            Debug.Log($"[2 Girls] Copia: {Copy}. Secreto: {(Secret ? Secret.title : "ninguno")}. " +
                      $"Pistas: {string.Join(", ", activeLayers.Select(l => l.title + (IsFlipped(l) ? " (al revés)" : "")))}");
        }

        // ───────────── Qué aparece en la casa ─────────────

        /// <summary>¿Este dato existe en esta partida? Los datos que no son de ninguna pista ni secreto siempre existen.</summary>
        public static bool IsClueAvailable(ClueData clue)
        {
            if (clue == null || !IsActive) return true;

            bool belongsToSomething = false;

            foreach (var layer in Config.layerPool)
            {
                if (layer == null || !layer.AllClues().Contains(clue)) continue;
                belongsToSomething = true;
                if (!activeLayers.Contains(layer)) continue;

                if (clue == layer.misleadingSource) return !IsFlipped(layer);
                if (clue == layer.misleadingSourceAlt) return IsFlipped(layer);
                return true;
            }

            foreach (var secret in Config.secretPool)
            {
                if (secret == null || !secret.evidence.Contains(clue)) continue;
                belongsToSomething = true;
                if (secret == Secret) return true;
            }

            return !belongsToSomething;
        }

        /// <summary>¿El jugador puede hacer esta pregunta ahora?</summary>
        public static bool IsQuestionAvailable(QuestionData q)
        {
            if (q == null) return false;
            if (q.layer != null && IsActive && !activeLayers.Contains(q.layer)) return false;
            if (q.unlockedBy == null || q.unlockedBy.Count == 0) return true;
            return q.unlockedBy.Any(ClueLog.Has);
        }

        /// <summary>¿Se puede hacer esta prueba? (Los pedidos además necesitan que esa Sofía lo haya pedido.)</summary>
        public static bool IsTestUnlocked(TestData t)
        {
            if (t == null) return false;
            if (t.layer != null && IsActive && !activeLayers.Contains(t.layer)) return false;
            if (t.unlockedBy == null || t.unlockedBy.Count == 0) return true;
            return t.unlockedBy.Any(ClueLog.Has);
        }

        /// <summary>Cómo reacciona esta Sofía a una prueba. "timesBefore" = cuántas veces ya se la hiciste.</summary>
        public static string ReactionFor(TestData t, SofiaId who, int timesBefore)
        {
            if (t.twoSteps && timesBefore == 0 && !string.IsNullOrEmpty(t.firstStepReaction))
                return t.firstStepReaction;

            if (who != Copy) return t.realReaction;

            if (t.layer != null && IsFlipped(t.layer) && !string.IsNullOrEmpty(t.copyReactionIfFlipped))
                return t.copyReactionIfFlipped;
            return string.IsNullOrEmpty(t.copyReaction) ? t.realReaction : t.copyReaction;
        }

        // ───────────── Respuestas ─────────────

        public static string AnswerFor(QuestionData q, SofiaId who)
        {
            bool isCopy = who == Copy;

            if (!isCopy && Secret != null)
            {
                var lie = Secret.lies.Find(l => l.question == q);
                if (lie != null && !string.IsNullOrEmpty(lie.answer)) return lie.answer;
            }

            string fixedAnswer = who == SofiaId.BuzoGris ? q.fixedAnswerBuzoGris : q.fixedAnswerManta;
            if (!string.IsNullOrEmpty(fixedAnswer)) return fixedAnswer;

            if (!isCopy) return q.realAnswer;

            if (q.layer != null && IsFlipped(q.layer) && !string.IsNullOrEmpty(q.copyAnswerIfFlipped))
                return q.copyAnswerIfFlipped;
            return string.IsNullOrEmpty(q.copyAnswer) ? q.realAnswer : q.copyAnswer;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IsActive = false;
            Config = null;
            Secret = null;
            activeLayers.Clear();
            flipped.Clear();
        }
    }
}
