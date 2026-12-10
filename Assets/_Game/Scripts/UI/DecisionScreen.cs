using System;
using TwoGirls.Core;
using TwoGirls.Data;
using TwoGirls.Night;
using UnityEngine;
using UnityEngine.UI;

namespace TwoGirls.UI
{
    public enum DawnChoice
    {
        EcharBuzoGris,
        EcharManta,
        EcharAmbas,
        NoEcharANinguna
    }

    /// <summary>Al amanecer: elegir a quién dejar afuera. Se puede abrir la libreta antes de decidir.</summary>
    public class DecisionScreen : MonoBehaviour
    {
        public static DecisionScreen Instance { get; private set; }

        UIPanelAnimator panel;
        Text optionA;
        Text optionB;
        Action<DawnChoice> onChosen;

        public bool IsOpen { get; private set; }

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

        public void Open(Action<DawnChoice> chosen)
        {
            onChosen = chosen;
            var script = NightRun.Config != null ? NightRun.Config.script : null;
            optionA.text = "Echar a " + (script != null ? script.NameOf(SofiaId.BuzoGris) : "la del buzo gris");
            optionB.text = "Echar a " + (script != null ? script.NameOf(SofiaId.Manta) : "la de la manta");
            IsOpen = true;
            PlayerControlLock.Lock(this, showCursor: true);
            panel.Show();
        }

        void Choose(DawnChoice choice)
        {
            if (!IsOpen) return;
            IsOpen = false;
            panel.Hide();
            PlayerControlLock.Unlock(this);
            onChosen?.Invoke(choice);
        }

        void OpenNotebook()
        {
            if (NotebookUI.Instance == null) return;
            NotebookUI.Instance.Open(false); // se abre encima; al cerrarla se vuelve a esta pantalla
        }

        void BuildLayout()
        {
            var light = new Color(0.95f, 0.93f, 0.88f);
            panel = UIFactory.FullScreenPanel("Decision", transform, new Color(0f, 0f, 0f, 0.8f),
                out var content, new Vector2(900f, 720f));

            var title = UIFactory.Text("Titulo", content, "Está amaneciendo.\n¿A quién dejás afuera?", 40, light,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(900f, 140f), Vector2.zero);

            var a = UIFactory.Button("EcharA", content, "", new Color(0.25f, 0.25f, 0.28f), light, 28, () => Choose(DawnChoice.EcharBuzoGris));
            UIFactory.Place((RectTransform)a.transform, new Vector2(0.5f, 1f), new Vector2(700f, 70f), new Vector2(0f, -170f));
            optionA = a.GetComponentInChildren<Text>();

            var b = UIFactory.Button("EcharB", content, "", new Color(0.4f, 0.2f, 0.18f), light, 28, () => Choose(DawnChoice.EcharManta));
            UIFactory.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(700f, 70f), new Vector2(0f, -260f));
            optionB = b.GetComponentInChildren<Text>();

            var both = UIFactory.Button("EcharAmbas", content, "Echar a las dos", new Color(0.15f, 0.15f, 0.15f), light, 26,
                () => Choose(DawnChoice.EcharAmbas));
            UIFactory.Place((RectTransform)both.transform, new Vector2(0.5f, 1f), new Vector2(700f, 64f), new Vector2(0f, -350f));

            var none = UIFactory.Button("Ninguna", content, "No echar a ninguna", new Color(0.15f, 0.15f, 0.15f), light, 26,
                () => Choose(DawnChoice.NoEcharANinguna));
            UIFactory.Place((RectTransform)none.transform, new Vector2(0.5f, 1f), new Vector2(700f, 64f), new Vector2(0f, -434f));

            var notebook = UIFactory.Button("Libreta", content, "Revisar la libreta", new Color(0.93f, 0.91f, 0.85f),
                new Color(0.15f, 0.13f, 0.12f), 24, OpenNotebook);
            UIFactory.Place((RectTransform)notebook.transform, new Vector2(0.5f, 0f), new Vector2(400f, 60f), new Vector2(0f, 40f));
        }
    }
}
