using System.Collections;
using System.Linq;
using TwoGirls.Audio;
using TwoGirls.Core;
using TwoGirls.Data;
using TwoGirls.Night;
using UnityEngine;
using UnityEngine.UI;

namespace TwoGirls.UI
{
    /// <summary>
    /// Pantalla provisoria de la computadora: escritorio con íconos de apps, ventana con lista
    /// de entradas y texto. Se genera a partir de un ComputerData. Esc cierra la ventana o apaga.
    /// Más adelante: chats con burbujas, búsqueda por palabra, carpetas con contraseña.
    /// </summary>
    public class ComputerScreen : MonoBehaviour
    {
        public static ComputerScreen Instance { get; private set; }

        [SerializeField] UIPanelAnimator panel;
        [SerializeField] Text headerText;
        [SerializeField] Text clockText;
        [SerializeField] Button powerButton;
        [SerializeField] RectTransform iconContainer;

        [Header("Ventana de app")]
        [SerializeField] GameObject window;
        [SerializeField] Text windowTitle;
        [SerializeField] Button windowCloseButton;
        [SerializeField] RectTransform entryList;
        [SerializeField] Text entryBody;
        [SerializeField] RawImage entryImage;
        [SerializeField] float imageHeight = 330f;

        [Header("Arranque")]
        [SerializeField] CanvasGroup bootOverlay;
        [SerializeField] float bootSeconds = 0.6f;

        ComputerData current;
        int openedFrame;
        Coroutine bootRoutine;

        public bool IsOpen { get; private set; }

        public void Configure(UIPanelAnimator panelAnimator, Text header, Text clock, Button power, RectTransform icons,
            GameObject appWindow, Text appTitle, Button appClose, RectTransform entries, Text body, CanvasGroup boot,
            RawImage image)
        {
            entryImage = image;
            panel = panelAnimator;
            headerText = header;
            clockText = clock;
            powerButton = power;
            iconContainer = icons;
            window = appWindow;
            windowTitle = appTitle;
            windowCloseButton = appClose;
            entryList = entries;
            entryBody = body;
            bootOverlay = boot;
        }

        void Awake()
        {
            Instance = this;
            if (powerButton != null) powerButton.onClick.AddListener(Close);
            if (windowCloseButton != null) windowCloseButton.onClick.AddListener(CloseWindow);
            if (panel != null) panel.HideImmediate();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            PlayerControlLock.Unlock(this);
        }

        public void Open(ComputerData data)
        {
            if (IsOpen || data == null || panel == null) return;

            current = data;
            headerText.text = data.desktopTitle;
            clockText.text = data.clock;
            BuildIcons();
            window.SetActive(false);

            IsOpen = true;
            openedFrame = Time.frameCount;
            PlayerControlLock.Lock(this, showCursor: true);
            panel.Show();

            if (bootRoutine != null) StopCoroutine(bootRoutine);
            bootRoutine = StartCoroutine(Boot());
            SoundManager.Play(SoundId.ComputerBoot, 0.7f);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            panel.Hide();
            PlayerControlLock.Unlock(this);
        }

        void Update()
        {
            if (!IsOpen || Time.frameCount == openedFrame) return;
            if (GameInput.CancelPressed)
            {
                if (window.activeSelf) CloseWindow();
                else Close();
            }
        }

        IEnumerator Boot()
        {
            if (bootOverlay == null) yield break;
            bootOverlay.gameObject.SetActive(true);
            bootOverlay.alpha = 1f;
            bootOverlay.blocksRaycasts = true;
            yield return new WaitForSecondsRealtime(bootSeconds);
            while (bootOverlay.alpha > 0f)
            {
                bootOverlay.alpha = Mathf.MoveTowards(bootOverlay.alpha, 0f, Time.unscaledDeltaTime * 2.5f);
                yield return null;
            }
            bootOverlay.blocksRaycasts = false;
            bootOverlay.gameObject.SetActive(false);
            bootRoutine = null;
        }

        void BuildIcons()
        {
            Clear(iconContainer);
            foreach (var app in current.apps)
            {
                var captured = app;
                UIFactory.Button("App_" + app.name, iconContainer, app.name, app.color, Color.white, 24,
                    () => OpenApp(captured));
            }
        }

        void OpenApp(ComputerApp app)
        {
            SoundManager.Play(SoundId.Click);
            window.SetActive(true);
            windowTitle.text = app.name;
            Clear(entryList);

            // Solo las entradas cuyo dato está en juego en esta partida (ver NightRun).
            var entries = app.entries.Where(e => NightRun.IsClueAvailable(e.clue)).ToList();
            if (entries.Count == 0)
            {
                entryBody.text = "<i>No hay nada acá.</i>";
                return;
            }

            foreach (var entry in entries)
            {
                var captured = entry;
                var button = UIFactory.Button("Entrada", entryList, entry.title, new Color(0.97f, 0.97f, 0.95f),
                    new Color(0.1f, 0.1f, 0.12f), 22, () => ShowEntry(captured), TextAnchor.MiddleLeft);
                var layout = button.gameObject.AddComponent<LayoutElement>();
                layout.preferredHeight = 52f;
            }

            ShowEntry(entries[0]);
        }

        float bodyTopOffset = float.NaN;

        void ShowEntry(ComputerEntry entry)
        {
            SoundManager.Play(SoundId.Click, 0.5f, 1.2f);
            // Si la entrada tiene foto, la mostramos arriba y bajamos el texto.
            if (float.IsNaN(bodyTopOffset)) bodyTopOffset = entryBody.rectTransform.offsetMax.y;
            bool hasImage = entry.image != null && entryImage != null;
            if (entryImage != null)
            {
                entryImage.gameObject.SetActive(hasImage);
                if (hasImage)
                {
                    entryImage.texture = entry.image;
                    float aspect = (float)entry.image.width / entry.image.height;
                    entryImage.rectTransform.sizeDelta = new Vector2(imageHeight * aspect, imageHeight);
                }
            }
            var max = entryBody.rectTransform.offsetMax;
            entryBody.rectTransform.offsetMax = new Vector2(max.x, bodyTopOffset - (hasImage ? imageHeight + 20f : 0f));

            entryBody.text = $"<b>{entry.title}</b>\n\n{entry.body}";
            if (entry.clue != null) ClueLog.Discover(entry.clue);
        }

        void CloseWindow() => window.SetActive(false);

        static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);
        }
    }
}
