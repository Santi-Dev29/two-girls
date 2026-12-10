using System.Collections;
using UnityEngine;

namespace TwoGirls.UI
{
    /// <summary>Fundido a negro de pantalla completa. Uso: yield return ScreenFader.Instance.FadeOut(1f);</summary>
    public class ScreenFader : MonoBehaviour
    {
        public static ScreenFader Instance { get; private set; }

        CanvasGroup group;

        void Awake()
        {
            Instance = this;
            BuildLayout();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void BuildLayout()
        {
            var black = UIFactory.Image("Negro", transform, Color.black);
            UIFactory.Stretch(black.rectTransform);
            black.raycastTarget = false;
            group = UIFactory.Group(gameObject);
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }

        public IEnumerator FadeOut(float seconds) => FadeTo(1f, seconds);

        public IEnumerator FadeIn(float seconds) => FadeTo(0f, seconds);

        public void SetBlack(bool black) => group.alpha = black ? 1f : 0f;

        IEnumerator FadeTo(float target, float seconds)
        {
            float speed = 1f / Mathf.Max(0.01f, seconds);
            while (!Mathf.Approximately(group.alpha, target))
            {
                group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * speed);
                yield return null;
            }
        }
    }
}
