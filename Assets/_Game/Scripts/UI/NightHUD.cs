using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TwoGirls.UI
{
    /// <summary>
    /// Reloj y acciones restantes arriba a la derecha, y el cartel con el nombre de cada escena.
    /// Provisorio: el diseño pide una interfaz mínima, así que esto se puede achicar o sacar después.
    /// </summary>
    public class NightHUD : MonoBehaviour
    {
        public static NightHUD Instance { get; private set; }

        Text clockText;
        Text actionsText;
        Text titleText;
        Text subtitleText;
        CanvasGroup titleGroup;
        Coroutine titleRoutine;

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
            var light = new Color(0.95f, 0.93f, 0.88f);

            clockText = UIFactory.Text("Reloj", transform, "", 30, light, TextAnchor.UpperRight);
            UIFactory.Place(clockText.rectTransform, new Vector2(1f, 1f), new Vector2(400f, 44f), new Vector2(-30f, -24f));
            clockText.gameObject.AddComponent<Shadow>();

            actionsText = UIFactory.Text("Acciones", transform, "", 24, new Color(light.r, light.g, light.b, 0.8f), TextAnchor.UpperRight);
            UIFactory.Place(actionsText.rectTransform, new Vector2(1f, 1f), new Vector2(400f, 36f), new Vector2(-30f, -66f));
            actionsText.gameObject.AddComponent<Shadow>();

            var title = UIFactory.Rect("Cartel", transform);
            UIFactory.Place(title, new Vector2(0.5f, 0.5f), new Vector2(1200f, 200f), new Vector2(0f, 160f));
            titleGroup = UIFactory.Group(title.gameObject);
            titleGroup.alpha = 0f;
            titleGroup.blocksRaycasts = false;

            titleText = UIFactory.Text("Titulo", title, "", 54, light, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(1200f, 90f), Vector2.zero);
            titleText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3f, -3f);

            subtitleText = UIFactory.Text("Subtitulo", title, "", 28, light, TextAnchor.MiddleCenter, FontStyle.Italic);
            UIFactory.Place(subtitleText.rectTransform, new Vector2(0.5f, 0f), new Vector2(1200f, 90f), Vector2.zero);
            subtitleText.gameObject.AddComponent<Shadow>();
        }

        public void SetClock(string time) => clockText.text = time;

        /// <summary>Pasar -1 para esconder el contador.</summary>
        public void SetActions(int actions) =>
            actionsText.text = actions < 0 ? "" : (actions == 1 ? "Queda 1 acción" : $"Quedan {actions} acciones");

        public void ShowTitle(string title, string subtitle, float seconds = 3f)
        {
            titleText.text = title;
            subtitleText.text = subtitle;
            if (titleRoutine != null) StopCoroutine(titleRoutine);
            titleRoutine = StartCoroutine(TitleRoutine(seconds));
        }

        IEnumerator TitleRoutine(float seconds)
        {
            while (titleGroup.alpha < 1f)
            {
                titleGroup.alpha = Mathf.MoveTowards(titleGroup.alpha, 1f, Time.unscaledDeltaTime * 2f);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(seconds);
            while (titleGroup.alpha > 0f)
            {
                titleGroup.alpha = Mathf.MoveTowards(titleGroup.alpha, 0f, Time.unscaledDeltaTime * 1.5f);
                yield return null;
            }
            titleRoutine = null;
        }
    }
}
