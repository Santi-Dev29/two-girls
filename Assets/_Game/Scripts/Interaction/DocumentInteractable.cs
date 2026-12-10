using TwoGirls.Data;
using TwoGirls.UI;
using UnityEngine;

namespace TwoGirls.Interaction
{
    /// <summary>Un papel que se abre en pantalla con animación (hoja, post-it, carta).</summary>
    public class DocumentInteractable : Interactable
    {
        [SerializeField] DocumentData document;

        public void Configure(DocumentData doc, string promptText)
        {
            document = doc;
            prompt = promptText;
        }

        protected override void OnInteract(PlayerInteractor who)
        {
            if (document == null)
            {
                Debug.LogWarning($"{name}: no tiene DocumentData asignado.", this);
                return;
            }
            if (DocumentViewer.Instance != null) DocumentViewer.Instance.Open(document);
        }
    }
}
