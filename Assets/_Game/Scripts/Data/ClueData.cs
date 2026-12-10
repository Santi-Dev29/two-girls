using UnityEngine;

namespace TwoGirls.Data
{
    /// <summary>
    /// Un dato que el jugador puede descubrir (un indicio, un recuerdo, algo de Lucía).
    /// Más adelante cada pista va a desbloquear preguntas y se va a anotar en la libreta.
    /// </summary>
    [CreateAssetMenu(menuName = "2 Girls/Pista", fileName = "Clue_Nueva")]
    public class ClueData : ScriptableObject
    {
        [Tooltip("Identificador único, sin espacios. Ej: odia_cafe")]
        public string id;

        [Tooltip("Cómo se ve en la libreta.")]
        public string title;

        [TextArea(2, 6)]
        public string description;
    }
}
