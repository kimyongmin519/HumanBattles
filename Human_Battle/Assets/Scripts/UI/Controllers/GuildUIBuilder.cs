#if UNITY_EDITOR
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class GuildUIBuilder
    {
        private readonly TMP_FontAsset _font;
        private readonly ScrollRect _pager;

        public GuildUIBuilder(TMP_FontAsset font, ScrollRect pager)
        {
            _font = font;
            _pager = pager;
        }

        public RectTransform Root(Transform parent)
        {
            RectTransform root = Rect("GuildUI", parent);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = new Vector2(28, 24);
            root.offsetMax = new Vector2(-28, -24);
            var layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10;
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            root.gameObject.AddComponent<Image>().color = Color.white;
            return root;
        }

        public RectTransform Column(string name, Transform parent)
        {
            RectTransform rect = Rect(name, parent);
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            rect.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            return rect;
        }

        public RectTransform Row(string name, Transform parent, float height = 56)
        {
            RectTransform rect = Rect(name, parent);
            var layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;
            var size = rect.gameObject.AddComponent<LayoutElement>();
            size.preferredHeight = height;
            size.minHeight = height;
            size.flexibleHeight = 0;
            return rect;
        }

        public TextMeshProUGUI Label(string name, Transform parent, string text, float height = 42, int fontSize = 26)
        {
            RectTransform rect = Rect(name, parent);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = _font;
            label.fontSize = fontSize;
            label.color = new Color(0.2f, 0.2f, 0.2f);
            label.richText = false;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.text = text;
            label.raycastTarget = false;
            var size = rect.gameObject.AddComponent<LayoutElement>();
            size.preferredHeight = height;
            size.flexibleWidth = 1;
            size.flexibleHeight = 0;
            return label;
        }

        public Button Button(string name, Transform parent, string text, Action action = null, float width = 130)
        {
            RectTransform rect = Rect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = UnityEditor.AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            if (action != null) button.onClick.AddListener(() => action());
            var size = rect.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = width;
            size.minWidth = width;
            var label = Label("Label", rect, text, 48, 23);
            label.alignment = TextAlignmentOptions.Center;
            Stretch(label.rectTransform, 4);
            return button;
        }

        public TMP_InputField Input(string name, Transform parent, string placeholder, int limit)
        {
            RectTransform rect = Rect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = UnityEditor.AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd");
            image.type = Image.Type.Sliced;
            var field = rect.gameObject.AddComponent<TMP_InputField>();
            rect.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            RectTransform viewport = Rect("Viewport", rect);
            Stretch(viewport, 8);
            viewport.gameObject.AddComponent<RectMask2D>();
            var text = Label("Text", viewport, "", 48, 24);
            var hint = Label("Placeholder", viewport, placeholder, 48, 24);
            hint.color = new Color(0.5f, 0.5f, 0.5f);
            Stretch(text.rectTransform);
            Stretch(hint.rectTransform);
            field.textViewport = viewport;
            field.textComponent = text;
            field.placeholder = hint;
            field.characterLimit = limit;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.pointSize = 24;
            return field;
        }

        public RectTransform Scroll(string name, Transform parent, out ScrollRect scroll, float weight = 1)
        {
            RectTransform rect = Rect(name, parent);
            rect.gameObject.AddComponent<Image>().color = new Color(0.94f, 0.94f, 0.94f);
            var size = rect.gameObject.AddComponent<LayoutElement>();
            size.minHeight = 100;
            size.flexibleHeight = weight;
            var directionalScroll = rect.gameObject.AddComponent<DirectionalScrollRect>();
            directionalScroll.SetHorizontalPager(_pager);
            scroll = directionalScroll;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            RectTransform viewport = Rect("Viewport", rect);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            RectTransform content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6;
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect, float padding = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }
    }
}
#endif
