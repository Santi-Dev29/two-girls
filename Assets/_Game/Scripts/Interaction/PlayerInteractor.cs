using TwoGirls.Core;
using TwoGirls.UI;
using UnityEngine;

namespace TwoGirls.Interaction
{
    /// <summary>
    /// Tira un rayo desde el centro de la cámara. Si choca con un Interactable,
    /// muestra su texto y lo usa al apretar E.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] Camera rayCamera;
        [SerializeField] float range = 2.2f;
        [SerializeField] LayerMask mask = ~0;

        Interactable current;

        public Interactable Current => current;

        public void Configure(Camera cam) => rayCamera = cam;

        void Awake()
        {
            if (rayCamera == null) rayCamera = GetComponentInChildren<Camera>();
        }

        void Update()
        {
            // Si una UI está abierta, o se acaba de cerrar en este mismo frame, no interactuamos.
            if (PlayerControlLock.IsLocked || PlayerControlLock.LastChangeFrame == Time.frameCount)
            {
                SetCurrent(null);
                return;
            }

            SetCurrent(FindTarget());

            var prompt = InteractionPromptUI.Instance;
            if (prompt != null)
            {
                if (current != null) prompt.Show(current.Prompt);
                else prompt.Hide();
            }

            if (current != null && GameInput.InteractPressed)
                current.Interact(this);
        }

        Interactable FindTarget()
        {
            if (rayCamera == null) return null;
            var ray = new Ray(rayCamera.transform.position, rayCamera.transform.forward);
            if (!Physics.Raycast(ray, out RaycastHit hit, range, mask, QueryTriggerInteraction.Ignore))
                return null;

            var target = hit.collider.GetComponentInParent<Interactable>();
            return target != null && target.CanInteract ? target : null;
        }

        void SetCurrent(Interactable next)
        {
            if (next == current) return;
            if (current != null) current.OnFocusChanged(false);
            current = next;
            if (current != null) current.OnFocusChanged(true);
            if (current == null && InteractionPromptUI.Instance != null) InteractionPromptUI.Instance.Hide();
        }
    }
}
