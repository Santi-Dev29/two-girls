using TwoGirls.Data;
using TwoGirls.UI;
using UnityEngine;

namespace TwoGirls.Interaction
{
    /// <summary>Abre la pantalla de la computadora con el contenido de un ComputerData.</summary>
    public class ComputerInteractable : Interactable
    {
        [SerializeField] ComputerData data;

        public void Configure(ComputerData computer, string promptText)
        {
            data = computer;
            prompt = promptText;
        }

        protected override void OnInteract(PlayerInteractor who)
        {
            if (data == null)
            {
                Debug.LogWarning($"{name}: no tiene ComputerData asignado.", this);
                return;
            }
            if (ComputerScreen.Instance != null) ComputerScreen.Instance.Open(data);
        }
    }
}
