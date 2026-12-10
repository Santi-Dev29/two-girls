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

        [Header("Respuestas")]
        [TextArea(2, 6)] public string realAnswer;
        [TextArea(2, 6)] public string copyAnswer;

        [TextArea(2, 6)]
        [Tooltip("Respuesta de la copia si la fuente engañosa salió en su versión alternativa.")]
        public string copyAnswerIfFlipped;

        [Header("Respuestas fijas por Sofía (opcional)")]
        [TextArea(2, 6)] public string fixedAnswerBuzoGris;
        [TextArea(2, 6)] public string fixedAnswerManta;
    }
}
