using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TwoGirls.UI
{
    /// <summary>
    /// Ayudas para armar UI por código (uGUI). Las usa el constructor de la escena y
    /// la computadora para generar íconos y listas. Más adelante se puede pasar a prefabs y TextMeshPro.
    /// </summary>
    public static class UIFactory
    {
        public const int UILayer = 5;

        static Font defaultFont;

        public static Font DefaultFont
        {
            get
            {
                if (defaultFont == null) defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return defaultFont;
            }
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = UILayer;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Estira el rect a todo el padre, con márgenes (izq, abajo, der, arriba).</summary>
        public static RectTransform Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Ubica el rect con un ancla puntual (0..1) y un tamaño fijo.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 position)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            return rt;
        }

        public static Image Image(string name, Transform parent, Color color)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Text(string name, Transform parent, string content, int size, Color color,
            TextAnchor alignment = TextAnchor.UpperLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = alignment;
            t.fontStyle = style;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.lineSpacing = 1.15f;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(string name, Transform parent, string label, Color background, Color textColor,
            int fontSize, UnityAction onClick = null, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var img = Image(name, parent, background);
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.85f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;

            var text = Text("Texto", img.transform, label, fontSize, textColor, alignment);
            Stretch(text.rectTransform, 14, 4, 14, 4);

            if (onClick != null) button.onClick.AddListener(onClick);
            return button;
        }

        public static CanvasGroup Group(GameObject go)
        {
            var g = go.GetComponent<CanvasGroup>();
            return g != null ? g : go.AddComponent<CanvasGroup>();
        }
            /// <summary>
        /// Lista con scroll vertical. Devuelve el "content", donde se agregan los elementos
        /// (se apilan solos con un VerticalLayoutGroup y la altura se ajusta al contenido).
        /// </summary>
        public static RectTransform ScrollList(string name, Transform parent, float spacing = 8f, int padding = 10)
        {
            var root = Rect(name, parent);
            var scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            var viewport = Stretch(Rect("Viewport", root));
            viewport.gameObject.AddComponent<RectMask2D>();
            // Una imagen transparente para que la rueda del mouse funcione sobre toda el área.
            viewport.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        /// <summary>Panel de pantalla completa con fondo oscuro, CanvasGroup y animación de entrada.</summary>
        public static UIPanelAnimator FullScreenPanel(string name, Transform parent, Color background, out RectTransform content,
            Vector2 contentSize)
        {
            var panel = Stretch(Rect(name, parent));
            Group(panel.gameObject);
            var dim = Image("Fondo", panel, background);
            Stretch(dim.rectTransform);

            content = Rect("Contenido", panel);
            Place(content, new Vector2(0.5f, 0.5f), contentSize, Vector2.zero);

            var anim = panel.gameObject.AddComponent<UIPanelAnimator>();
            anim.Configure(content, new Vector2(0f, -40f), 0.96f, 0f, 0.3f);
            return anim;
        }

        /// <summary>Limpia todos los hijos de un contenedor.</summary>
        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false); // para que el layout no lo cuente este frame
                Object.Destroy(child);
            }
        }

        /// <summary>Un texto que se acomoda dentro de una lista (su alto depende del contenido).</summary>
        public static Text ListText(Transform parent, string content, int size, Color color, FontStyle style = FontStyle.Normal)
        {
            var t = Text("Texto", parent, content, size, color, TextAnchor.UpperLeft, style);
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
            /// <summary>
        /// Hace que un botón de una lista crezca según su texto (para textos de varias líneas).
        /// </summary>
        public static void FitButtonToText(Button button, int padding = 10, float minHeight = 50f)
        {
            var layout = button.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding + 6, padding + 6, padding, padding);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var text = button.GetComponentInChildren<Text>();
            if (text != null) text.verticalOverflow = VerticalWrapMode.Overflow;

            button.gameObject.AddComponent<LayoutElement>().minHeight = minHeight;
        }
    }
}
