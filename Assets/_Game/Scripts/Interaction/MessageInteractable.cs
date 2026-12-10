using TwoGirls.UI;
using UnityEngine;

namespace TwoGirls.Interaction
{
    /// <summary>Mirar algo y que aparezca un texto corto abajo. Ej: "El termo todavía está tibio."</summary>
    public class MessageInteractable : Interactable
    {
        [TextArea(2, 5)]
        [SerializeField] string message = "...";
        [SerializeField] float duration = 3.5f;

        public void Configure(string promptText, string text)
        {
            prompt = promptText;
            message = text;
        }

        protected override void OnInteract(PlayerInteractor who)
        {
            if (ScreenMessage.Instance != null) ScreenMessage.Instance.Show(message, duration);
        }
    }
}
