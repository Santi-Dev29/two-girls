using System.Collections;
using TwoGirls.Core;
using TwoGirls.Data;
using UnityEngine;
using UnityEngine.UI;

namespace TwoGirls.UI
{
    /// <summary>
    /// Texto corto abajo de la pantalla (pensamientos, "está cerrada", "anotado en la libreta").
    /// </summary>
    public class ScreenMessage : MonoBehaviour
    {
        public static ScreenMessage Instance { get; private set; }

        [SerializeField] Text label;
        [SerializeField] CanvasGroup group;

        Coroutine routine;

        public void Configure(Text text, CanvasGroup canvasGroup)
        {
            label = text;
            group = canvasGroup;
        }

        void Awake()
        {
            Instance = this;
            if (group != null) group.alpha = 0f;
        }

        void OnEnable() => ClueLog.Discovered += OnClueDiscovered;

        void OnDisable() => ClueLog.Discovered -= OnClueDiscovered;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void OnClueDiscovered(ClueData clue) => Show($"<i>Anotado en la libreta:</i>  {clue.title}", 3f);

        public void Show(string text, float seconds = 3f)
        {
            if (label == null || group == null) return;
            label.text = text;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Run(seconds));
        }

        IEnumerator Run(float seconds)
        {
            while (group.alpha < 1f)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime * 5f);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(seconds);
            while (group.alpha > 0f)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime * 2f);
                yield return null;
            }
            routine = null;
        }
    }
}
