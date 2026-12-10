using System;
using System.Collections;
using UnityEngine;

namespace TwoGirls.UI
{
    /// <summary>
    /// Anima la entrada y salida de un panel: fundido + desplazamiento + escala + leve giro.
    /// Va en la raíz del panel (con CanvasGroup). "content" es la parte que se mueve (la hoja, el monitor).
    /// Usa tiempo sin escala, así funciona aunque después se pause el juego.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIPanelAnimator : MonoBehaviour
    {
        [SerializeField] RectTransform content;
        [SerializeField] float duration = 0.35f;
        [SerializeField] Vector2 fromOffset = new Vector2(0f, -80f);
        [SerializeField] float fromScale = 0.92f;
        [SerializeField] float fromRotation = 0f;

        CanvasGroup group;
        Vector2 restPosition;
        bool cached;
        float progress;
        Coroutine routine;

        public bool IsVisible => gameObject.activeSelf && progress > 0f;

        public void Configure(RectTransform movingContent, Vector2 offset, float scale, float rotation, float seconds)
        {
            content = movingContent;
            fromOffset = offset;
            fromScale = scale;
            fromRotation = rotation;
            duration = seconds;
        }

        void Cache()
        {
            if (cached) return;
            group = GetComponent<CanvasGroup>();
            if (content != null) restPosition = content.anchoredPosition;
            cached = true;
        }

        public void Show()
        {
            Cache();
            gameObject.SetActive(true);
            Play(true, null);
        }

        public void Hide(Action onHidden = null)
        {
            Cache();
            if (!gameObject.activeInHierarchy)
            {
                onHidden?.Invoke();
                return;
            }
            Play(false, onHidden);
        }

        public void HideImmediate()
        {
            Cache();
            if (routine != null) StopCoroutine(routine);
            routine = null;
            progress = 0f;
            Apply(0f);
            group.blocksRaycasts = false;
            group.interactable = false;
            gameObject.SetActive(false);
        }

        void Play(bool show, Action done)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Animate(show, done));
        }

        IEnumerator Animate(bool show, Action done)
        {
            group.blocksRaycasts = show;
            group.interactable = show;

            float target = show ? 1f : 0f;
            float seconds = Mathf.Max(0.01f, show ? duration : duration * 0.7f);

            while (!Mathf.Approximately(progress, target))
            {
                progress = Mathf.MoveTowards(progress, target, Time.unscaledDeltaTime / seconds);
                Apply(EaseOutCubic(progress));
                yield return null;
            }

            progress = target;
            Apply(target);
            routine = null;
            if (!show) gameObject.SetActive(false);
            done?.Invoke();
        }

        static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

        void Apply(float t)
        {
            group.alpha = t;
            if (content == null) return;
            content.anchoredPosition = restPosition + fromOffset * (1f - t);
            content.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, 1f, t);
            content.localRotation = Quaternion.Euler(0f, 0f, fromRotation * (1f - t));
        }
    }
}
