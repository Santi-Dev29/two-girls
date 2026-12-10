using TwoGirls.Core;
using TwoGirls.Data;
using UnityEngine;
using UnityEngine.Events;

namespace TwoGirls.Interaction
{
    /// <summary>
    /// Base de todo lo que se puede usar con E. Para crear un objeto nuevo:
    /// heredar de esta clase e implementar OnInteract. El collider puede estar en este
    /// GameObject o en cualquier hijo.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        [Tooltip("Texto que aparece al apuntar. Ej: Leer, Abrir, Usar la computadora")]
        [SerializeField] protected string prompt = "Usar";

        [SerializeField] bool interactable = true;

        [Tooltip("Pista que se descubre al usarlo (opcional).")]
        [SerializeField] ClueData clueOnUse;

        [Tooltip("Para enganchar cosas desde el Inspector (sonidos, eventos de historia, etc.).")]
        [SerializeField] UnityEvent onUsed = new UnityEvent();

        public virtual string Prompt => prompt;

        public virtual bool CanInteract => isActiveAndEnabled && interactable;

        public UnityEvent OnUsed => onUsed;

        public void SetInteractable(bool value) => interactable = value;

        public void SetPrompt(string value) => prompt = value;

        public void SetClue(ClueData clue) => clueOnUse = clue;

        public void Interact(PlayerInteractor who)
        {
            if (!CanInteract) return;
            OnInteract(who);
            if (clueOnUse != null) ClueLog.Discover(clueOnUse);
            onUsed.Invoke();
        }

        protected abstract void OnInteract(PlayerInteractor who);

        /// <summary>Se llama cuando el jugador empieza o deja de apuntarle. Útil para resaltar.</summary>
        public virtual void OnFocusChanged(bool focused) { }
    }
}
