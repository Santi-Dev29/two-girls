using TwoGirls.Core;
using TwoGirls.UI;
using UnityEngine;

namespace TwoGirls.Interaction
{
    /// <summary>
    /// Busca qué hay en el centro de la pantalla. Si es un Interactable, muestra su texto
    /// y lo usa al apretar E.
    ///
    /// Para que el foco no "se pierda" con el cabeceo o con movimientos chicos del mouse:
    /// - Se usa un rayo grueso (sphere cast) en vez de un rayo fino, así los objetos chicos
    ///   como un post-it son fáciles de apuntar.
    /// - Se ignoran los colliders del propio jugador.
    /// - Una vez que algo tiene foco, se lo mantiene mientras siga cerca del centro
    ///   (un margen más generoso para soltarlo que para agarrarlo).
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] Camera rayCamera;
        [SerializeField] float range = 2.2f;
        [SerializeField] LayerMask mask = ~0;

        [Tooltip("Grosor del rayo para agarrar el foco.")]
        [SerializeField] float acquireRadius = 0.05f;

        [Tooltip("Grosor del rayo para mantener el foco (más generoso que para agarrarlo).")]
        [SerializeField] float keepRadius = 0.15f;

        [Tooltip("Distancia extra antes de soltar el foco.")]
        [SerializeField] float keepExtraRange = 0.4f;

        readonly RaycastHit[] hits = new RaycastHit[16];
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

            var target = Cast(acquireRadius, range);
            if (target != null) return target;

            // Nada justo en el centro: si ya teníamos algo con foco y sigue cerca, lo mantenemos.
            if (current != null && current.CanInteract && Cast(keepRadius, range + keepExtraRange) == current)
                return current;

            return null;
        }

        /// <summary>Devuelve el Interactable más cercano que no esté tapado por otra cosa.</summary>
        Interactable Cast(float radius, float distance)
        {
            var origin = rayCamera.transform.position;
            var dir = rayCamera.transform.forward;
            int count = Physics.SphereCastNonAlloc(origin, radius, dir, hits, distance, mask, QueryTriggerInteraction.Ignore);

            float bestDistance = float.MaxValue;
            Interactable best = null;
            float blockerDistance = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                var col = hit.collider;
                if (col == null || col.transform.IsChildOf(transform)) continue; // el propio jugador

                // Un sphere cast que arranca tocando algo devuelve distancia 0: lo tratamos como muy cerca.
                float d = hit.distance;
                var interactable = col.GetComponentInParent<Interactable>();

                if (interactable != null && interactable.CanInteract)
                {
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        best = interactable;
                    }
                }
                else if (d > 0f && d < blockerDistance)
                {
                    blockerDistance = d;
                }
            }

            // Si una pared o mueble está claramente adelante del objeto, no lo dejamos usar a través de ella.
            if (best != null && blockerDistance + 0.15f < bestDistance) return null;
            return best;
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
