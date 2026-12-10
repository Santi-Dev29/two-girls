using UnityEngine;

namespace TwoGirls.Data
{
    /// <summary>
    /// Un dato que el jugador encuentra en la casa (un chat, un post-it, una foto, el ticket).
    /// Ojo: las fuentes de la casa pueden estar mal (el post-it del novio, una selfie espejada).
    /// Eso se marca con "reliable", pero el jugador nunca lo ve: lo tiene que deducir.
    /// </summary>
    [CreateAssetMenu(menuName = "2 Girls/Pista (dato de la casa)", fileName = "Clue_Nueva")]
    public class ClueData : ScriptableObject
    {
        [Tooltip("Identificador único, sin espacios. Ej: cafe_postit")]
        public string id;

        [Tooltip("Cómo se ve en la libreta.")]
        public string title;

        [TextArea(2, 6)]
        public string description;

        [Tooltip("¿La fuente dice la verdad? Solo se usa en la revelación final.")]
        public bool reliable = true;
    }
}
