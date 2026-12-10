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
        static readonly HashSet<LayeredClueData> forged = new HashSet<LayeredClueData>();

        // Lo que la copia ya aprendió (temas), el enojo de cada una y sus marcas.
        static readonly HashSet<string> copyKnows = new HashSet<string>();
        static readonly Dictionary<SofiaId, int> anger = new Dictionary<SofiaId, int>();
        static readonly Dictionary<SofiaId, MarkData> marks = new Dictionary<SofiaId, MarkData>();
        static System.Random rng = new System.Random();

        /// <summary>Se dispara cuando cambia la marca de alguna (para que el modelo muestre la venda).</summary>
        public static event System.Action MarksChanged;

        public static IReadOnlyList<LayeredClueData> ActiveLayers => activeLayers;

        public static SofiaId Real => Copy == SofiaId.BuzoGris ? SofiaId.Manta : SofiaId.BuzoGris;

        public static bool IsFlipped(LayeredClueData layer) => flipped.Contains(layer);
        public static bool IsForged(LayeredClueData layer) => forged.Contains(layer);

        public static int AngerOf(SofiaId who) => anger.TryGetValue(who, out var a) ? a : 0;
        public static MarkData MarkOf(SofiaId who) => marks.TryGetValue(who, out var m) ? m : null;
        public static bool CopyKnows(string topic) => !string.IsNullOrEmpty(topic) && copyKnows.Contains(topic);

        // ───────────── Sorteo ─────────────

        public static void Setup(NightConfig config)
        {
            Config = config;
            activeLayers.Clear();
            flipped.Clear();
            forged.Clear();
            copyKnows.Clear();
            anger.Clear();
            marks.Clear();

            rng = config.seed != 0 ? new System.Random(config.seed) : new System.Random();

            Copy = config.randomCopy ? (rng.Next(2) == 0 ? SofiaId.BuzoGris : SofiaId.Manta) : config.forcedCopy;

            var pool = config.layerPool.Where(l => l != null).OrderBy(_ => rng.Next()).ToList();
            activeLayers.AddRange(pool.Take(Mathf.Max(0, config.layersPerNight)));
            foreach (var layer in activeLayers)
                if (layer.misleadingSourceAlt != null && rng.Next(2) == 0)
                    flipped.Add(layer);

            var secrets = config.secretPool.Where(s => s != null).ToList();
            Secret = secrets.Count > 0 ? secrets[rng.Next(secrets.Count)] : null;

            // La copia estuvo en la casa antes de que llegaras: puede haber cambiado UNA fuente buena.
            var forgeable = activeLayers.Where(l => l.forgeableSource != null && l.forgedSource != null).ToList();
            if (forgeable.Count > 0 && rng.NextDouble() < config.forgeChance)
                forged.Add(forgeable[rng.Next(forgeable.Count)]);

            // Cada una trae una marca distinta (no depende de quién es la copia).
            var markPool = config.markPool.Where(m => m != null).OrderBy(_ => rng.Next()).ToList();
            if (markPool.Count > 0) marks[SofiaId.BuzoGris] = markPool[0];
            if (markPool.Count > 1) marks[SofiaId.Manta] = markPool[1];

            IsActive = true;
            MarksChanged?.Invoke();

            Debug.Log($"[2 Girls] Copia: {Copy}. Secreto: {(Secret ? Secret.title : "ninguno")}. " +
                      $"Pistas: {string.Join(", ", activeLayers.Select(l => l.title + (IsFlipped(l) ? " (al revés)" : "") + (IsForged(l) ? " (tocada por la copia)" : "")))}. " +
                      $"Marcas: buzo={(MarkOf(SofiaId.BuzoGris) ? MarkOf(SofiaId.BuzoGris).id : "-")}, manta={(MarkOf(SofiaId.Manta) ? MarkOf(SofiaId.Manta).id : "-")}");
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
                if (clue == layer.forgedSource) return IsForged(layer);
                if (clue == layer.forgeableSource && layer.forgedSource != null) return !IsForged(layer);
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

        // ───────────── Pruebas ─────────────

        /// <summary>¿Esta Sofía todavía se deja probar? (Probar es acusar: con mucho enojo, no.)</summary>
        public static bool WillAcceptTests(SofiaId who) => Config == null || AngerOf(who) < Config.angerToRefuse;

        /// <summary>
        /// Cómo reacciona esta Sofía a una prueba. "timesBefore" = cuántas veces ya se la hiciste.
        /// Después de la prueba, ella se enoja un poco (o se calma, si es un pedido suyo) y la copia aprende el tema.
        /// </summary>
        public static string ReactionFor(TestData t, SofiaId who, int timesBefore)
        {
            string reaction = PickReaction(t, who, timesBefore);

            if (t.isRequest) AddAnger(who, -1);
            else AddAnger(who, t.offense);
            Learn(t.topic);
            return reaction;
        }

        static string PickReaction(TestData t, SofiaId who, int timesBefore)
        {
            var mark = MarkOf(who);
            if (Covers(mark, t.topic)) return mark.coveredLine;

            if (!t.isRequest && !WillAcceptTests(who) && Config.script != null) return Config.script.refusal;

            if (t.twoSteps && timesBefore == 0 && !string.IsNullOrEmpty(t.firstStepReaction))
                return t.firstStepReaction;

            if (who != Copy)
                return Nervous(who, t.realNervousReaction) ? t.realNervousReaction : t.realReaction;

            if (Learned(t.topic)) return string.IsNullOrEmpty(t.copyLearnedReaction) ? t.realReaction : t.copyLearnedReaction;
            if (t.layer != null && IsFlipped(t.layer) && !string.IsNullOrEmpty(t.copyReactionIfFlipped))
                return t.copyReactionIfFlipped;
            return string.IsNullOrEmpty(t.copyReaction) ? t.realReaction : t.copyReaction;
        }

        // ───────────── Respuestas ─────────────

        public static string AnswerFor(QuestionData q, SofiaId who)
        {
            string answer = PickAnswer(q, who);
            Learn(q.topic);
            return answer;
        }

        static string PickAnswer(QuestionData q, SofiaId who)
        {
            bool isCopy = who == Copy;

            var mark = MarkOf(who);
            if (Covers(mark, q.topic)) return mark.coveredLine;

            if (!isCopy && Secret != null)
            {
                var lie = Secret.lies.Find(l => l.question == q);
                if (lie != null && !string.IsNullOrEmpty(lie.answer)) return lie.answer;
            }

            string fixedAnswer = who == SofiaId.BuzoGris ? q.fixedAnswerBuzoGris : q.fixedAnswerManta;
            if (!string.IsNullOrEmpty(fixedAnswer)) return fixedAnswer;

            if (!isCopy) return Nervous(who, q.realNervousAnswer) ? q.realNervousAnswer : q.realAnswer;

            if (Learned(q.topic)) return string.IsNullOrEmpty(q.copyLearnedAnswer) ? q.realAnswer : q.copyLearnedAnswer;
            if (q.layer != null && IsFlipped(q.layer) && !string.IsNullOrEmpty(q.copyAnswerIfFlipped))
                return q.copyAnswerIfFlipped;
            return string.IsNullOrEmpty(q.copyAnswer) ? q.realAnswer : q.copyAnswer;
        }

        /// <summary>Lo que explica cada una sobre su marca. Las dos suenan creíbles.</summary>
        public static string MarkExplanation(SofiaId who)
        {
            var mark = MarkOf(who);
            if (mark == null) return null;
            string explanation = who == Copy && !string.IsNullOrEmpty(mark.explanationCopy) ? mark.explanationCopy : mark.explanationReal;
            return $"<i>{mark.description}</i>\n\n{explanation}";
        }

        // ───────────── Ayudas ─────────────

        static bool Covers(MarkData mark, string topic) =>
            mark != null && !string.IsNullOrEmpty(topic) && mark.hidesTopic == topic && !string.IsNullOrEmpty(mark.coveredLine);

        /// <summary>La copia escucha todo lo que pasa en la casa: lo que hablás con una, la otra lo aprende.</summary>
        static void Learn(string topic)
        {
            if (!string.IsNullOrEmpty(topic)) copyKnows.Add(topic);
        }

        static bool Learned(string topic) => CopyKnows(topic) && Config != null && rng.NextDouble() < Config.copyLearnChance;

        static bool Nervous(SofiaId who, string nervousText)
        {
            if (string.IsNullOrEmpty(nervousText) || Config == null) return false;
            double chance = Config.realNervousChance + Config.nervousPerAnger * AngerOf(who);
            return rng.NextDouble() < chance;
        }

        static void AddAnger(SofiaId who, int amount) => anger[who] = Mathf.Max(0, AngerOf(who) + amount);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IsActive = false;
            Config = null;
            Secret = null;
            activeLayers.Clear();
            flipped.Clear();
            forged.Clear();
            copyKnows.Clear();
            anger.Clear();
            marks.Clear();
            MarksChanged = null;
        }
    }
}
