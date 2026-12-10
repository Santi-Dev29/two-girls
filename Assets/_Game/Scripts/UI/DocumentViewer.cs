using TwoGirls.Audio;
using TwoGirls.Core;
using TwoGirls.Data;
using UnityEngine;
using UnityEngine.UI;

namespace TwoGirls.UI
{
    /// <summary>
    /// Muestra una hoja o un post-it en pantalla con animación. Se cierra con E o Esc.
    /// Este script va en un objeto siempre activo; el panel animado es un hijo.
    /// </summary>
    public class DocumentViewer : MonoBehaviour
    {
        public static DocumentViewer Instance { get; private set; }

        [SerializeField] UIPanelAnimator panel;
        [SerializeField] Image paper;
        [SerializeField] Text titleText;
        [SerializeField] Text bodyText;

        [Header("Estilos de papel")]
        [SerializeField] Color sheetColor = new Color(0.93f, 0.91f, 0.85f);
        [SerializeField] Vector2 sheetSize = new Vector2(760f, 940f);
        [SerializeField] Color postItColor = new Color(0.98f, 0.89f, 0.36f);
        [SerializeField] Vector2 postItSize = new Vector2(560f, 560f);

        int openedFrame;

        public bool IsOpen { get; private set; }

        public void Configure(UIPanelAnimator panelAnimator, Image paperImage, Text title, Text body)
        {
            panel = panelAnimator;
            paper = paperImage;
            titleText = title;
            bodyText = body;
        }

        void Awake()
        {
            Instance = this;
            if (panel != null) panel.HideImmediate();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            PlayerControlLock.Unlock(this);
        }

        public void Open(DocumentData doc)
        {
            if (doc == null) return;
            Open(doc.title, doc.body, doc.style);
            if (doc.clue != null) ClueLog.Discover(doc.clue);
        }

        public void Open(string title, string body, PaperStyle style = PaperStyle.Hoja)
        {
            if (IsOpen || panel == null) return;

            titleText.text = title;
            bodyText.text = body;
            bool postIt = style == PaperStyle.PostIt;
            paper.color = postIt ? postItColor : sheetColor;
            paper.rectTransform.sizeDelta = postIt ? postItSize : sheetSize;

            IsOpen = true;
            openedFrame = Time.frameCount;
            PlayerControlLock.Lock(this, showCursor: false);
            panel.Show();
            SoundManager.Play(SoundId.Paper);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            panel.Hide();
            SoundManager.Play(SoundId.Paper, 0.6f, 1.15f);
            PlayerControlLock.Unlock(this);
        }

        void Update()
        {
            if (!IsOpen || Time.frameCount == openedFrame) return;
            if (GameInput.InteractPressed || GameInput.CancelPressed) Close();
        }
    }
}
