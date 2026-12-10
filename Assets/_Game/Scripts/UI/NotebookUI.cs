using TwoGirls.Core;
using TwoGirls.Data;
using TwoGirls.Night;
using UnityEngine;
using UnityEngine.UI;

namespace TwoGirls.UI
{
    /// <summary>
    /// La libreta (Tab). A la izquierda, lo que encontraste en la casa (clic para marcarlo como dudoso).
    /// A la derecha, las respuestas de cada Sofía lado a lado. Nunca dice qué es sospechoso: juzga el jugador.
    /// Al final de la partida se abre en modo "revelación", marcando cuál era la copia y qué fuentes mentían.
    /// </summary>
    public class NotebookUI : MonoBehaviour
    {
        public static NotebookUI Instance { get; private set; }

        UIPanelAnimator panel;
        RectTransform clueList;
        RectTransform answerList;
        Text titleText;

        bool reveal;
        int openedFrame;

        public bool IsOpen { get; private set; }

        static readonly Color Ink = new Color(0.15f, 0.13f, 0.12f);
        static readonly Color InkSoft = new Color(0.15f, 0.13f, 0.12f, 0.55f);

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

        void Update()
        {
            if (IsOpen)
            {
                if (Time.frameCount != openedFrame && (GameInput.NotebookPressed || GameInput.CancelPressed)) Close();
            }
            else if (!PlayerControlLock.IsLocked && PlayerControlLock.LastChangeFrame != Time.frameCount && GameInput.NotebookPressed)
            {
                Open(false);
            }
        }

        public void Open(bool revealMode)
        {
            if (IsOpen) return;
            reveal = revealMode;
            IsOpen = true;
            openedFrame = Time.frameCount;
            PlayerControlLock.Lock(this, showCursor: true);
            Rebuild();
            panel.Show();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            panel.Hide();
            PlayerControlLock.Unlock(this);
        }

        static NightScript Script => NightRun.Config != null ? NightRun.Config.script : null;

        string ColumnName(SofiaId id)
        {
            string name = Script != null ? Script.NameOf(id) : id.ToString();
            if (reveal && NightRun.IsActive && NightRun.Copy == id) name += "  <color=#8B0000>← LA COPIA</color>";
            return name;
        }

        void Rebuild()
        {
            titleText.text = reveal ? "Libreta (revelación)" : "Libreta";

            // Lo que encontré
            UIFactory.Clear(clueList);
            if (ClueLog.Found.Count == 0)
                UIFactory.ListText(clueList, "<i>Todavía no encontraste nada.</i>", 24, InkSoft);

            foreach (var clue in ClueLog.Found)
            {
                var captured = clue;
                bool doubt = Notebook.IsDoubtful(clue);
                string label = $"<b>{clue.title}</b>\n{clue.description}";
                if (doubt) label = "<color=#8B4513>(dudoso)</color> " + label;
                if (reveal && !clue.reliable) label += "\n<color=#8B0000><i>Esta fuente estaba mal.</i></color>";

                var button = UIFactory.Button("Dato", clueList, label, new Color(0f, 0f, 0f, doubt ? 0.08f : 0.03f),
                    doubt ? InkSoft : Ink, 22, () => { Notebook.ToggleDoubtful(captured); Rebuild(); }, TextAnchor.UpperLeft);
                UIFactory.FitButtonToText(button, 8, 56f);
            }

            UIFactory.ListText(clueList, "<i>Clic en un dato para marcarlo como dudoso.</i>", 18, InkSoft);

            // Respuestas lado a lado
            UIFactory.Clear(answerList);
            AddRow(answerList, "<b>Pregunta</b>", "<b>" + ColumnName(SofiaId.BuzoGris) + "</b>",
                "<b>" + ColumnName(SofiaId.Manta) + "</b>");

            if (Notebook.Rows.Count == 0)
                UIFactory.ListText(answerList, "<i>Todavía no le preguntaste nada a ninguna.</i>", 24, InkSoft);

            foreach (var row in Notebook.Rows)
                AddRow(answerList, row.label, row.buzoGris?.text ?? "—", row.manta?.text ?? "—");

            if (reveal) AddRevealSummary();
        }

        void AddRow(Transform parent, string question, string a, string b)
        {
            var row = UIFactory.Rect("Fila", parent);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 16f;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;

            AddCell(row, question, 0.8f);
            AddCell(row, a, 1f);
            AddCell(row, b, 1f);
        }

        static void AddCell(Transform row, string content, float weight)
        {
            var t = UIFactory.ListText(row, content, 21, Ink);
            var le = t.gameObject.AddComponent<LayoutElement>();
            // Ancho proporcional al peso: preferido 0 y el espacio sobrante se reparte por "flexibleWidth".
            le.minWidth = 0f;
            le.preferredWidth = 0f;
            le.flexibleWidth = weight;
        }

        void AddRevealSummary()
        {
            if (!NightRun.IsActive) return;
            var sb = new System.Text.StringBuilder();
            sb.Append("\n<b>Lo que se sorteó en esta partida</b>\n");
            foreach (var layer in NightRun.ActiveLayers)
            {
                sb.Append($"• <b>{layer.title}</b>");
                if (!string.IsNullOrEmpty(layer.whyNotEnough)) sb.Append($": {layer.whyNotEnough}");
                if (NightRun.IsForged(layer) && layer.forgedSource != null)
                    sb.Append($" <color=#8B0000>La copia había cambiado \"{layer.forgedSource.title}\" antes de que llegaras.</color>");
                sb.Append('\n');
            }
            foreach (var who in new[] { SofiaId.BuzoGris, SofiaId.Manta })
            {
                var mark = NightRun.MarkOf(who);
                if (mark == null) continue;
                string role = NightRun.Copy == who ? "la copia" : "la verdadera";
                sb.Append($"• <b>La marca de {role}:</b> {mark.description}\n");
            }
            if (NightRun.Secret != null)
                sb.Append($"• <b>El secreto de la verdadera:</b> {NightRun.Secret.title}. {NightRun.Secret.explanation}\n");
            UIFactory.ListText(answerList, sb.ToString(), 21, Ink);
        }

        void BuildLayout()
        {
            panel = UIFactory.FullScreenPanel("Libreta", transform, new Color(0f, 0f, 0f, 0.65f),
                out var content, new Vector2(1700f, 940f));

            var paper = UIFactory.Image("Papel", content, new Color(0.93f, 0.91f, 0.85f));
            UIFactory.Stretch(paper.rectTransform);
            paper.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(8f, -8f);

            titleText = UIFactory.Text("Titulo", content, "Libreta", 40, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Stretch(titleText.rectTransform, 40f, 870f, 400f, 10f);
            var hint = UIFactory.Text("Ayuda", content, "Tab / Esc para cerrar", 20, InkSoft, TextAnchor.MiddleRight);
            UIFactory.Stretch(hint.rectTransform, 1000f, 870f, 40f, 10f);

            var leftTitle = UIFactory.Text("TituloIzq", content, "Lo que encontré", 26, Ink, TextAnchor.MiddleLeft, FontStyle.Italic);
            UIFactory.Stretch(leftTitle.rectTransform, 40f, 820f, 1140f, 70f);
            clueList = UIFactory.ScrollList("Datos", content, 8f, 6);
            UIFactory.Stretch((RectTransform)clueList.parent.parent, 30f, 30f, 1150f, 120f);

            var line = UIFactory.Image("Linea", content, InkSoft);
            UIFactory.Place(line.rectTransform, new Vector2(0f, 0.5f), new Vector2(2f, 800f), new Vector2(565f, -30f));

            var rightTitle = UIFactory.Text("TituloDer", content, "Lo que respondieron", 26, Ink, TextAnchor.MiddleLeft, FontStyle.Italic);
            UIFactory.Stretch(rightTitle.rectTransform, 590f, 820f, 40f, 70f);
            answerList = UIFactory.ScrollList("Respuestas", content, 14f, 6);
            UIFactory.Stretch((RectTransform)answerList.parent.parent, 580f, 30f, 30f, 120f);
        }
    }
}
