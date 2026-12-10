using TwoGirls.Core;
using TwoGirls.Data;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TwoGirls.UI
{
    /// <summary>
    /// El epílogo (provisorio, solo texto) y los botones para ver la libreta revelada o jugar de nuevo.
    /// Más adelante cada final puede ser una cinemática con Timeline.
    /// </summary>
    public class EndingScreen : MonoBehaviour
    {
        public static EndingScreen Instance { get; private set; }

        UIPanelAnimator panel;
        Text titleText;
        Text bodyText;

        void Awake()
        {
            Instance = this;
            BuildLayout();
            panel.HideImmediate();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            PlayerControlLock.Unlock(this);
        }

        public void Show(EndingText ending)
        {
            titleText.text = ending != null ? ending.title : "Fin";
            bodyText.text = ending != null ? ending.text : "";
            PlayerControlLock.Lock(this, showCursor: true);
            panel.Show();
        }

        void ShowNotebook()
        {
            if (NotebookUI.Instance == null) return;
            NotebookUI.Instance.Open(true); // se abre encima; al cerrarla se vuelve a esta pantalla
        }

        void Restart()
        {
            PlayerControlLock.Unlock(this);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void BuildLayout()
        {
            var light = new Color(0.92f, 0.9f, 0.86f);
            panel = UIFactory.FullScreenPanel("Final", transform, Color.black, out var content, new Vector2(1200f, 800f));

            titleText = UIFactory.Text("Titulo", content, "", 60, light, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(1200f, 120f), Vector2.zero);

            bodyText = UIFactory.Text("Texto", content, "", 32, light, TextAnchor.UpperCenter, FontStyle.Italic);
            UIFactory.Stretch(bodyText.rectTransform, 60f, 160f, 60f, 160f);

            var notebook = UIFactory.Button("VerLibreta", content, "Ver la libreta (qué se te pasó)", new Color(0.93f, 0.91f, 0.85f),
                new Color(0.15f, 0.13f, 0.12f), 24, ShowNotebook);
            UIFactory.Place((RectTransform)notebook.transform, new Vector2(0.5f, 0f), new Vector2(460f, 60f), new Vector2(-250f, 40f));

            var again = UIFactory.Button("JugarDeNuevo", content, "Jugar de nuevo", new Color(0.3f, 0.3f, 0.32f), light, 24, Restart);
            UIFactory.Place((RectTransform)again.transform, new Vector2(0.5f, 0f), new Vector2(320f, 60f), new Vector2(260f, 40f));
        }
    }
}
