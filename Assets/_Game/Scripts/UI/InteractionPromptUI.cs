using TwoGirls.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TwoGirls.UI
{
    /// <summary>Punto de mira y el texto "E  Leer" que aparece al apuntar a algo usable.</summary>
    public class InteractionPromptUI : MonoBehaviour
    {
        public static InteractionPromptUI Instance { get; private set; }

        [SerializeField] RectTransform crosshair;
        [SerializeField] Text label;
        [SerializeField] CanvasGroup labelGroup;
        [SerializeField] float crosshairIdleSize = 6f;
        [SerializeField] float crosshairFocusSize = 12f;

        bool visible;
        float alpha;

        public void Configure(RectTransform crosshairRect, Text labelText, CanvasGroup group)
        {
            crosshair = crosshairRect;
            label = labelText;
            labelGroup = group;
        }

        void Awake()
        {
            Instance = this;
            if (labelGroup != null) labelGroup.alpha = 0f;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Show(string prompt)
        {
            visible = true;
            if (label != null) label.text = $"<b>E</b>    {prompt}";
        }

        public void Hide() => visible = false;

        void Update()
        {
            alpha = Mathf.MoveTowards(alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            if (labelGroup != null) labelGroup.alpha = alpha;

            if (crosshair != null)
            {
                crosshair.gameObject.SetActive(!PlayerControlLock.IsLocked);
                float size = Mathf.Lerp(crosshairIdleSize, crosshairFocusSize, alpha);
                crosshair.sizeDelta = new Vector2(size, size);
            }
        }
    }
}
