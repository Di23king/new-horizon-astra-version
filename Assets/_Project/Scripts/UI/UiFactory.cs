using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NewHorizon.UI
{
    /// <summary>
    /// Минималистичная палитра и фабрика UGUI-элементов для меню и HUD.
    /// Всё строится в коде — никаких дефолтных Unity UI-примитивов.
    /// Стиль: тёмный океанский, акцентный бирюзовый, чистая типографика.
    /// </summary>
    // NoAutoStaticsCleanup: статика фабрики — кэш шрифта движка и неизменяемые константы цвета.
    // Это «cached UI resources» по классификации Unity 6.7: безопасно переиспользовать между
    // сессиями Play Mode, сбрасывать не нужно (поведение фабрики не меняется).
    // Для NoAuto partial не требуется (в отличие от AutoStaticsCleanup).
    [NoAutoStaticsCleanup]
    public static class UiFactory
    {
        // Палитра NEW HORIZON
        public static readonly Color BackgroundDeep = Hex(0x0B1622);   // глубокий тёмно-синий
        public static readonly Color PanelDark = Hex(0x0E1B29, 0.94f); // карточки
        public static readonly Color PanelRow = Hex(0x16283A);          // кнопки/строки
        public static readonly Color PanelRowHover = Hex(0x1E3A52);     // наведение
        public static readonly Color PanelRowPressed = Hex(0x0E1D2E);   // нажатие
        public static readonly Color Accent = Hex(0x3FA9BF);            // океанский бирюзовый
        public static readonly Color TextPrimary = Hex(0xEAF2F8);
        public static readonly Color TextSecondary = Hex(0x8FA8BC);
        public static readonly Color TextMuted = Hex(0x5E748A);
        public static readonly Color Danger = Hex(0xC96A5B);

        static Font _font;

        /// <summary>
        /// Шрифт меню: встроенный LegacyRuntime (латиница), иначе — шрифт ОС.
        /// Кириллица для HUD/сюжета: на Этапе 3 добавим OFL-шрифт в UI/Fonts.
        /// </summary>
        public static Font DefaultFont
        {
            get
            {
                if (_font != null) return _font;

                try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { /* fallback ниже */ }
                if (_font == null)
                {
                    try { _font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { /* fallback ниже */ }
                }
                if (_font == null)
                {
                    try { _font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "DejaVu Sans" }, 16); }
                    catch { /* последний шанс — вернёт null, текст просто не отрисуется */ }
                }

                return _font;
            }
        }

        static Color Hex(long rgb, float a = 1f)
        {
            var c = new Color32((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), 255);
            return new Color(c.r / 255f, c.g / 255f, c.b / 255f, a);
        }

        public static Canvas CreateCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;
        }

        /// <summary>
        /// Единообразный доступ к RectTransform из любого UI-компонента
        /// (у Button/Selectable нет свойства rectTransform — в отличие от Graphic: Text, Image).
        /// Безопасно: компонент резолвится в RectTransform через GetComponent.
        /// </summary>
        public static void SetRect(Component owner, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            if (owner == null)
            {
                Debug.LogError("[UiFactory] SetRect: объект не задан.");
                return;
            }

            var rt = owner.GetComponent<RectTransform>();
            if (rt == null)
            {
                Debug.LogError($"[UiFactory] SetRect: у '{owner.name}' нет RectTransform.");
                return;
            }

            SetRect(rt, anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);
        }

        public static Image CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text CreateText(Transform parent, string name, string content, int fontSize, Color color, TextAnchor alignment, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.text = content;
            text.font = DefaultFont;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Button CreateButton(Transform parent, string name, string label, UnityAction onClick, int fontSize = 20)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var image = go.AddComponent<Image>();
            image.color = PanelRow;

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;

            var colors = button.colors;
            colors.normalColor = PanelRow;
            colors.highlightedColor = PanelRowHover;
            colors.pressedColor = PanelRowPressed;
            colors.selectedColor = PanelRowHover;
            colors.disabledColor = new Color(0.09f, 0.14f, 0.19f, 0.6f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            if (onClick != null) button.onClick.AddListener(onClick);

            var text = CreateText(go.transform, "Label", label, fontSize, TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetRect(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            return button;
        }

        /// <summary>Кнопка-переключатель (ON/OFF) без Toggle-примитива — надёжнее в коде.</summary>
        public static Button CreateToggleSwitch(Transform parent, string name, bool initialState, UnityAction<bool> onValueChanged, out Text stateLabel)
        {
            var button = CreateButton(parent, name, string.Empty, null, 16);
            stateLabel = button.GetComponentInChildren<Text>();
            Text label = stateLabel; // локальная копия для замыкания (out-параметр нельзя захватывать)

            bool state = initialState;

            void Refresh()
            {
                label.text = state ? "ON" : "OFF";
                label.color = state ? Accent : TextMuted;
            }

            Refresh();

            button.onClick.AddListener(() =>
            {
                state = !state;
                Refresh();
                onValueChanged?.Invoke(state);
            });

            return button;
        }

        /// <summary>Сегментированный выбор (например, Low | Medium | High).</summary>
        public static Button[] CreateSegmentedControl(Transform parent, string name, string[] options, int selected, UnityAction<int> onSelect)
        {
            var result = new Button[options.Length];
            var labels = new Text[options.Length];

            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                var b = CreateButton(parent, $"{name}_{options[i]}", options[i], () =>
                {
                    selected = index;
                    Refresh();
                    onSelect?.Invoke(index);
                }, 14);
                result[i] = b;
                labels[i] = b.GetComponentInChildren<Text>();
            }

            void Refresh()
            {
                for (int i = 0; i < result.Length; i++)
                {
                    bool active = i == selected;
                    var img = result[i].GetComponent<Image>();
                    img.color = active ? Accent : PanelRow;
                    labels[i].color = active ? BackgroundDeep : TextSecondary;
                }
            }

            Refresh();
            return result;
        }
    }
}
