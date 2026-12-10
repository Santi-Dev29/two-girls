using UnityEngine;
using UnityEngine.EventSystems;

namespace TwoGirls.UI
{
    /// <summary>
    /// Va en el Canvas principal. Se asegura de que exista un EventSystem con el
    /// módulo de input correcto (Input System nuevo o viejo) para que los botones funcionen.
    /// </summary>
    public class UIRoot : MonoBehaviour
    {
        void Awake()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;

            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }
    }
}
