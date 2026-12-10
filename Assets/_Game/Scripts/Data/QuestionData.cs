using System.Collections.Generic;
using UnityEngine;

namespace TwoGirls.Data
{
    public enum QuestionCategory
    {
        Hoy,
        Nosotros,
        LaCasa,
        LoQueEncontre
    }

    /// <summary>
    /// Una pregunta para hacerle a una Sofía. La respuesta se elige así (ver NightRun.AnswerFor):
    /// 1. Si es la verdadera y su secreto la hace mentir en esta pregunta, dice la mentira.
    /// 2. Si hay una respuesta fija para esa Sofía (por ejemplo, cómo llegó), dice esa.
    /// 3. Si no, la verdadera dice realAnswer y la copia copyAnswer (o copyAnswerIfFlipped
    ///    si en esta partida la fuente engañosa apunta para el otro lado).
    /// Pero nada es seguro: la copia APRENDE (si ya tocaste el tema con cualquiera de las dos,
    /// usa copyLearnedAnswer) y la verdadera, nerviosa, a veces responde raro (realNervousAnswer).
    /// </summary>
    [CreateAssetMenu(menuName = "2 Girls/Pregunta", fileName = "Q_Nueva")]
    public class QuestionData : ScriptableObject
    {
        public string id;

        [TextArea(1, 3)]
        public string text;

        public QuestionCategory category;

        [Tooltip("Aparece cuando encontrás CUALQUIERA de estos datos. Vacío = disponible desde el principio.")]
        public List<ClueData> unlockedBy = new List<ClueData>();

        [Tooltip("Si pertenece a una pista en capas, solo aparece en las partidas donde esa pista está en juego.")]
        public LayeredClueData layer;

        [Tooltip("Tema (ej: mano, cafe). La copia aprende por tema, y las marcas tapan temas.")]
        public string topic;

        [Header("Respuestas")]
        [TextArea(2, 6)] public string realAnswer;
        [TextArea(2, 6)] public string copyAnswer;

        [TextArea(2, 6)]
        [Tooltip("Respuesta de la copia si la fuente engañosa salió en su versión alternativa.")]
        public string copyAnswerIfFlipped;

        [TextArea(2, 6)]
        [Tooltip("Lo que dice la copia cuando ya aprendió el tema (escuchó a la otra o ya se lo preguntaste). Vacío = igual que la verdadera.")]
        public string copyLearnedAnswer;

        [TextArea(2, 6)]
        [Tooltip("Lo que dice la verdadera cuando está nerviosa u ofendida. Suena sospechoso. Vacío = siempre realAnswer.")]
        public string realNervousAnswer;

        [Header("Respuestas fijas por Sofía (opcional)")]
        [TextArea(2, 6)] public string fixedAnswerBuzoGris;
        [TextArea(2, 6)] public string fixedAnswerManta;
    }
}
