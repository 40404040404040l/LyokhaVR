using System;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace LyokhaVR
{
    /// <summary>Shared, depth-tested spatial panels; no head-following or input ownership.</summary>
    public static class SpatialUI
    {
        public static readonly Color Background = new Color(.035f, .055f, .052f, .99f);
        public static readonly Color Control = new Color(.12f, .20f, .18f);
        public static readonly Color Selection = new Color(.25f, .37f, .25f);
        public static readonly Color Accent = new Color(.72f, .84f, .56f);

        public static TMP_FontAsset CreateFont() => TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("LyokhaLiberationSans"),
            64, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);

        public static RectTransform Box(string name, Transform parent, Vector2 min, Vector2 max, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<UnityEngine.UI.Image>(); image.color = color; image.raycastTarget = false;
            return rect;
        }

        public static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, string text, float size, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var tmp = go.GetComponent<TextMeshProUGUI>(); tmp.font = font; tmp.text = text; tmp.fontSize = size; tmp.color = Color.white;
            tmp.raycastTarget = false; tmp.textWrappingMode = TextWrappingModes.Normal; tmp.overflowMode = TextOverflowModes.Ellipsis;
            return tmp;
        }

        public static UnityEngine.UI.Button Button(string name, Transform parent, TMP_FontAsset font, string text, Action action, Vector2 min, Vector2 max)
        {
            var rect = Box(name, parent, min, max, Control);
            var image = rect.GetComponent<UnityEngine.UI.Image>(); image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(1.45f, 1.55f, 1.25f); colors.pressedColor = new Color(.7f, .85f, .65f);
            colors.selectedColor = colors.highlightedColor; colors.disabledColor = new Color(.65f, .65f, .65f, .5f); colors.fadeDuration = .12f;
            button.colors = colors; button.onClick.AddListener(() => action());
            var label = Label("Label", rect, font, text, 26, new Vector2(.06f, .08f), new Vector2(.94f, .92f));
            label.alignment = TextAlignmentOptions.MidlineLeft;
            return button;
        }
    }
}
