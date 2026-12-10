using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TwoGirls.Core;
using TwoGirls.Data;
using TwoGirls.Night;
using UnityEngine;
using UnityEngine.UI;

namespace TwoGirls.UI
{
    /// <summary>
    /// Dos modos:
    /// - Líneas guionadas (PlayLines): una caja abajo con quién habla y el texto, Espacio/E para seguir.
    /// - Preguntas (OpenQuestions): el menú para preguntarle cosas a una Sofía. Cada pregunta nueva gasta una acción.
    /// La UI se arma por código en BuildLayout (más adelante se puede pasar a un prefab).
    /// </summary>
    public class DialogueScreen : MonoBehaviour
    {
        public static DialogueScreen Instance { get; private set; }

        [SerializeField] float charactersPerSecond = 45f;

        // Caja de líneas
        UIPanelAnimator linesPanel;
        Text speakerText;
        Text lineText;

        // Menú de preguntas
        UIPanelAnimator questionsPanel;
        Text headerText;
        Text actionsText;
        RectTransform questionList;
        Text answerSpeaker;
        Text answerText;

        SofiaId currentSofia;
        bool questionsOpen;
        int openedFrame;
        Coroutine typeRoutine;

        public bool IsOpen { get; private set; }

        static readonly Color PaperDark = new Color(0.08f, 0.08f, 0.1f, 0.95f);
        static readonly Color TextLight = new Color(0.95f, 0.93f, 0.88f);

        void Awake()
        {
            Instance = this;
            BuildLayout();
            linesPanel.HideImmediate();
            questionsPanel.HideImmediate();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            PlayerControlLock.Unlock(this);
        }

        static NightScript Script => NightRun.Config != null ? NightRun.Config.script : null;

        static string NameOf(Speaker s) => Script != null ? Script.NameOf(s) : s.ToString();

        static string NameOf(SofiaId id) => Script != null ? Script.NameOf(id) : id.ToString();

        static Color ColorOf(Speaker s)
        {
            switch (s)
            {
                case Speaker.Vos: return new Color(0.6f, 0.8f, 1f);
                case Speaker.SofiaBuzoGris: return new Color(0.8f, 0.8f, 0.82f);
                case Speaker.SofiaManta: return new Color(1f, 0.62f, 0.55f);
                default: return new Color(1f, 1f, 1f, 0.7f);
            }
        }

        // ───────────── Líneas guionadas ─────────────

        /// <summary>Muestra una lista de líneas, una por una. Usar con yield return desde una corrutina.</summary>
        public IEnumerator PlayLines(IList<DialogueLine> lines)
        {
            if (lines == null || lines.Count == 0) yield break;

            IsOpen = true;
            PlayerControlLock.Lock(this, showCursor: false);
            linesPanel.Show();

            foreach (var line in lines)
            {
                speakerText.text = NameOf(line.speaker);
                speakerText.color = ColorOf(line.speaker);
                lineText.fontStyle = line.speaker == Speaker.Narrador ? FontStyle.Italic : FontStyle.Normal;
                yield return TypeText(lineText, line.text);
                yield return WaitForContinue();
            }

            linesPanel.Hide();
            IsOpen = false;
            PlayerControlLock.Unlock(this);
        }

        IEnumerator WaitForContinue()
        {
            yield return null; // que la misma tecla que terminó de escribir no cuente
            while (!GameInput.ContinuePressed && !GameInput.ClickPressed) yield return null;
        }

        IEnumerator TypeText(Text target, string text)
        {
            text = text ?? "";
            target.text = "";
            float shown = 0f;
            yield return null;
            while (shown < text.Length)
            {
                if (GameInput.ContinuePressed || GameInput.ClickPressed) break; // apurar
                shown += Time.unscaledDeltaTime * charactersPerSecond;
                target.text = text.Substring(0, Mathf.Min(text.Length, (int)shown));
                yield return null;
            }
            target.text = text;
        }

        // ───────────── Preguntas ─────────────

        public void OpenQuestions(SofiaId who)
        {
            if (questionsOpen) return;
            currentSofia = who;
            questionsOpen = true;
            IsOpen = true;
            openedFrame = Time.frameCount;
            PlayerControlLock.Lock(this, showCursor: true);

            UpdateHeader();
            answerSpeaker.text = "";
            answerText.text = "<i>¿Qué le preguntás?</i>";
            RebuildQuestionList();
            UpdateActions();
            questionsPanel.Show();
        }

        public void CloseQuestions()
        {
            if (!questionsOpen) return;
            if (typeRoutine != null) StopCoroutine(typeRoutine);
            typeRoutine = null;
            questionsOpen = false;
            IsOpen = false;
            questionsPanel.Hide();
            PlayerControlLock.Unlock(this);
            if (NightDirector.Instance != null) NightDirector.Instance.OnConversationClosed();
        }

        void Update()
        {
            if (questionsOpen && Time.frameCount != openedFrame && GameInput.CancelPressed) CloseQuestions();
        }

        NightPhase CurrentPhase => NightDirector.Instance != null ? NightDirector.Instance.Phase : NightPhase.Recordar;

        void Ask(QuestionData q)
        {
            string answer;
            var previous = Notebook.Get(q, currentSofia);
            if (previous != null)
            {
                // Volver a leer una respuesta no cuesta nada.
                answer = previous.text;
            }
            else
            {
                if (!SpendAction()) return;
                answer = NightRun.AnswerFor(q, currentSofia);
                Notebook.Record(q, q.text, currentSofia, answer, CurrentPhase);
            }

            ShowResult($"<b>Vos:</b> {q.text}", answer);
        }

        void Try(TestData t)
        {
            var previous = Notebook.Get(t, currentSofia);
            int times = previous != null ? previous.times : 0;

            if (!CanTryAgain(t, previous))
            {
                ShowResult($"<b>Vos:</b> {t.text}", previous != null ? previous.text : "");
                return;
            }

            // Probar es acusar: si ya está muy enojada, no se deja (y no gastás la acción).
            if (!t.isRequest && !NightRun.WillAcceptTests(currentSofia))
            {
                ShowResult($"<i>{t.text}</i>", NightRun.Config.script != null ? NightRun.Config.script.refusal : "No se deja.");
                return;
            }

            if (!SpendAction()) return;
            string reaction = NightRun.ReactionFor(t, currentSofia, times);
            Notebook.Record(t, "Prueba: " + t.text, currentSofia, reaction, CurrentPhase);
            if (t.isRequest && NightDirector.Instance != null) NightDirector.Instance.ClearRequest(currentSofia, t);

            if (t.isRequest && NightRun.Config.script != null) reaction += $"\n\n<i>{NightRun.Config.script.calmedDown}</i>";
            ShowResult($"<i>{t.text}</i>", reaction);
        }

        /// <summary>Mirarla de cerca: ves su marca y te la explica. No cuesta acción.</summary>
        void LookCloser()
        {
            string text = NightRun.MarkExplanation(currentSofia);
            if (string.IsNullOrEmpty(text)) return;
            // Las marcas de las dos van en la misma fila de la libreta; usamos la config como "fuente" de esa fila.
            if (!Notebook.HasDone(NightRun.Config, currentSofia))
                Notebook.Record(NightRun.Config, "Su marca", currentSofia, text, CurrentPhase);
            ShowResult("<i>La mirás de cerca.</i>", text);
        }

        void UpdateHeader()
        {
            string state = "";
            var script = NightRun.Config != null ? NightRun.Config.script : null;
            if (script != null && script.angerStates.Count > 0)
            {
                int anger = Mathf.Clamp(NightRun.AngerOf(currentSofia), 0, script.angerStates.Count - 1);
                state = $"  <size=24><color=#B0A090>— {script.angerStates[anger]}</color></size>";
            }
            headerText.text = NameOf(currentSofia) + state;
        }

        /// <summary>Una prueba se hace una vez, salvo las de dos pasos, que se repiten en una ronda posterior.</summary>
        bool CanTryAgain(TestData t, Notebook.Entry previous)
        {
            if (previous == null) return true;
            return t.twoSteps && previous.times == 1 && previous.lastPhase != CurrentPhase;
        }

        bool SpendAction()
        {
            var director = NightDirector.Instance;
            if (director != null && !director.TrySpendAction())
            {
                answerSpeaker.text = "";
                answerText.text = "<i>No queda tiempo.</i>";
                return false;
            }
            return true;
        }

        void ShowResult(string prompt, string text)
        {
            answerSpeaker.text = $"{prompt}\n\n<b>{NameOf(currentSofia)}:</b>";
            if (typeRoutine != null) StopCoroutine(typeRoutine);
            typeRoutine = StartCoroutine(TypeText(answerText, text));
            RebuildQuestionList();
            UpdateActions();
            UpdateHeader();
        }

        void UpdateActions()
        {
            var director = NightDirector.Instance;
            int left = director != null ? director.ActionsLeft : -1;
            actionsText.text = left < 0 ? "" : (left == 1 ? "Queda 1 acción" : $"Quedan {left} acciones");
        }

        static string CategoryName(QuestionCategory c)
        {
            switch (c)
            {
                case QuestionCategory.Hoy: return "Hoy";
                case QuestionCategory.Nosotros: return "Nosotros";
                case QuestionCategory.LaCasa: return "La casa";
                default: return "Lo que encontré";
            }
        }

        void RebuildQuestionList()
        {
            UIFactory.Clear(questionList);
            var config = NightRun.Config;
            if (config == null) return;

            // Mirarla de cerca (gratis)
            if (NightRun.MarkOf(currentSofia) != null)
            {
                bool looked = Notebook.HasDone(config, currentSofia);
                var look = UIFactory.Button("Mirar", questionList,
                    looked ? "<color=#999999>Mirarla de cerca  (ya la miraste)</color>" : "Mirarla de cerca  <color=#B0A090>(no gasta acción)</color>",
                    new Color(0.4f, 0.5f, 0.6f, 0.2f), TextLight, 24, LookCloser, TextAnchor.MiddleLeft);
                UIFactory.FitButtonToText(look, 10, 56f);
            }

            // Pruebas (y pedidos de esta Sofía)
            var director = NightDirector.Instance;
            var tests = config.tests.Where(t => NightRun.IsTestUnlocked(t) &&
                (!t.isRequest || (director != null && director.HasRequest(currentSofia, t)))).ToList();
            if (tests.Count > 0)
            {
                UIFactory.ListText(questionList, "PROBAR", 20, new Color(1f, 1f, 1f, 0.5f), FontStyle.Bold);
                foreach (var t in tests)
                {
                    var captured = t;
                    var previous = Notebook.Get(t, currentSofia);
                    bool canTry = CanTryAgain(t, previous);
                    string label = t.isRequest ? $"{t.text}  <color=#E0B060>(te lo pidió)</color>" : t.text;
                    if (canTry && !t.isRequest && !NightRun.WillAcceptTests(currentSofia))
                    {
                        canTry = false;
                        label = $"<color=#999999>{t.text}  (no se deja)</color>";
                    }
                    else if (!canTry)
                        label = t.twoSteps && previous.times == 1
                            ? $"<color=#999999>{t.text}  (repetila en otra ronda)</color>"
                            : $"<color=#999999>{t.text}  (ya lo hiciste)</color>";
                    else if (previous != null)
                        label = $"{t.text}  <color=#E0B060>(otra vez)</color>";
                    var button = UIFactory.Button("Prueba", questionList, label,
                        new Color(0.6f, 0.5f, 0.3f, canTry ? 0.25f : 0.06f), TextLight, 24, () => Try(captured), TextAnchor.MiddleLeft);
                    UIFactory.FitButtonToText(button, 10, 56f);
                }
            }

            var available = config.questions.Where(NightRun.IsQuestionAvailable).ToList();
            if (available.Count == 0 && tests.Count == 0)
            {
                UIFactory.ListText(questionList, "<i>No se te ocurre qué preguntar. Revisá la casa.</i>", 24, TextLight);
                return;
            }

            foreach (var group in available.GroupBy(q => q.category).OrderBy(g => g.Key))
            {
                UIFactory.ListText(questionList, CategoryName(group.Key).ToUpperInvariant(), 20,
                    new Color(1f, 1f, 1f, 0.5f), FontStyle.Bold);

                foreach (var q in group)
                {
                    var captured = q;
                    bool asked = Notebook.HasDone(q, currentSofia);
                    string label = asked ? $"<color=#999999>{q.text}  (ya se lo preguntaste)</color>" : q.text;
                    var button = UIFactory.Button("Pregunta", questionList, label,
                        new Color(1f, 1f, 1f, asked ? 0.04f : 0.1f), TextLight, 24, () => Ask(captured), TextAnchor.MiddleLeft);
                    UIFactory.FitButtonToText(button, 10, 56f);
                }
            }
        }

        // ───────────── Armado de la UI ─────────────

        void BuildLayout()
        {
            // Caja de líneas (abajo)
            var box = UIFactory.Image("Lineas", transform, PaperDark);
            UIFactory.Place(box.rectTransform, new Vector2(0.5f, 0f), new Vector2(1400f, 250f), new Vector2(0f, 40f));
            UIFactory.Group(box.gameObject);
            linesPanel = box.gameObject.AddComponent<UIPanelAnimator>();
            linesPanel.Configure(box.rectTransform, new Vector2(0f, -40f), 1f, 0f, 0.25f);

            speakerText = UIFactory.Text("Quien", box.transform, "", 28, TextLight, TextAnchor.UpperLeft, FontStyle.Bold);
            UIFactory.Stretch(speakerText.rectTransform, 40f, 190f, 40f, 20f);
            lineText = UIFactory.Text("Linea", box.transform, "", 30, TextLight);
            UIFactory.Stretch(lineText.rectTransform, 40f, 40f, 40f, 70f);
            var hint = UIFactory.Text("Ayuda", box.transform, "Espacio / E", 18, new Color(1f, 1f, 1f, 0.4f), TextAnchor.LowerRight);
            UIFactory.Stretch(hint.rectTransform, 40f, 12f, 24f, 200f);

            // Menú de preguntas
            questionsPanel = UIFactory.FullScreenPanel("Preguntas", transform, new Color(0f, 0f, 0f, 0.6f),
                out var content, new Vector2(1560f, 880f));
            var bg = UIFactory.Image("Papel", content, PaperDark);
            UIFactory.Stretch(bg.rectTransform);

            headerText = UIFactory.Text("Nombre", content, "", 36, TextLight, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Stretch(headerText.rectTransform, 40f, 800f, 600f, 20f);
            actionsText = UIFactory.Text("Acciones", content, "", 24, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleRight);
            UIFactory.Stretch(actionsText.rectTransform, 900f, 800f, 40f, 20f);

            questionList = UIFactory.ScrollList("Lista", content, 6f, 4);
            UIFactory.Stretch((RectTransform)questionList.parent.parent, 30f, 100f, 830f, 100f);

            var answerBg = UIFactory.Image("Respuesta", content, new Color(1f, 1f, 1f, 0.05f));
            UIFactory.Stretch(answerBg.rectTransform, 760f, 100f, 30f, 100f);
            answerSpeaker = UIFactory.Text("Quien", answerBg.transform, "", 26, new Color(0.75f, 0.75f, 0.78f));
            UIFactory.Stretch(answerSpeaker.rectTransform, 30f, 400f, 30f, 30f);
            answerText = UIFactory.Text("Texto", answerBg.transform, "", 30, TextLight);
            UIFactory.Stretch(answerText.rectTransform, 30f, 30f, 30f, 290f);

            var leave = UIFactory.Button("Irse", content, "Irse (Esc)", new Color(0.4f, 0.12f, 0.12f), Color.white, 24, CloseQuestions);
            UIFactory.Place((RectTransform)leave.transform, new Vector2(1f, 0f), new Vector2(220f, 56f), new Vector2(-30f, 24f));
        }
    }
}
