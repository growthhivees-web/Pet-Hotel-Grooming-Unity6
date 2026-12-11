using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace GameKit
{
    /// <summary>
    /// Code se UI banane ke helpers (Rickshaw Fleet Empire se nikale hue).
    /// Canvas 1080x1920 portrait, buttons, panels, popups, toast — sab ek line mein.
    /// </summary>
    public static class UIKit
    {
        public static Font DefaultFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Canvas CreateCanvas(string name = "GameCanvas", int order = 10)
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }
            var go = new GameObject(name);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1080f, 1920f);
            s.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static Text Text(Transform parent, string s, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, Font font = null)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font != null ? font : DefaultFont;
            t.text = s; t.fontSize = size; t.color = color; t.alignment = anchor;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Image Panel(Transform parent, Color color, string name = "Panel")
        {
            var img = new GameObject(name).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.color = color;
            return img;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Button Button(Transform parent, string label, Sprite icon, Color color, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick, Font font = null)
        {
            var img = Panel(parent, color, "Btn_" + label);
            Place(img.rectTransform, anchor, new Vector2(0.5f, 0.5f), pos, size);
            var btn = img.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            var sh = img.gameObject.AddComponent<Shadow>();
            sh.effectDistance = new Vector2(0f, -6f);
            sh.effectColor = new Color(0f, 0f, 0f, 0.25f);
            float left = 16f;
            if (icon != null)
            {
                var ic = Panel(img.transform, Color.white, "Icon");
                ic.sprite = icon; ic.preserveAspect = true; ic.raycastTarget = false;
                float s = size.y - 28f;
                Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(s, s));
                left = s + 22f;
            }
            var t = Text(img.transform, label, 40, Color.white, TextAnchor.MiddleCenter, font);
            Stretch(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(left, 0f);
            t.rectTransform.offsetMax = new Vector2(-10f, 0f);
            t.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.35f);
            return btn;
        }

        /// <summary>Kaala parda + beech mein card (popup). panel ko SetActive se dikhao/chhupao.</summary>
        public static RectTransform Modal(Transform root, string name, Vector2 size, Color cardColor, out GameObject panel)
        {
            var dim = Panel(root, new Color(0f, 0f, 0f, 0.6f), name);
            Stretch(dim.rectTransform);
            panel = dim.gameObject;
            var card = Panel(dim.transform, cardColor, "Card");
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return card.rectTransform;
        }

        /// <summary>Card ko chhoti / landscape screen mein fit karo (har frame ya resize par call karo).</summary>
        public static void FitCard(RectTransform card, Canvas canvas)
        {
            var cr = ((RectTransform)canvas.transform).rect;
            float k = Mathf.Min(1f, cr.height * 0.94f / card.sizeDelta.y, cr.width * 0.96f / card.sizeDelta.x);
            card.localScale = Vector3.one * k;
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
