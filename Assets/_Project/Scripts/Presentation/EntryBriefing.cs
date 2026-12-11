using TMPro;
using UnityEngine;

namespace LyokhaVR
{
    /// <summary>The protagonist's taped poster in the starting room.</summary>
    public sealed class EntryBriefing : MonoBehaviour
    {
        public CourtyardSession Session;
        TMP_FontAsset font;
        static readonly Color Ink = new Color(.16f, .13f, .084f);

        void Start()
        {
            font = SpatialUI.CreateFont();
            var page = new GameObject("Entry Poster Canvas", typeof(RectTransform), typeof(Canvas));
            page.transform.SetParent(transform, false);
            var rect = (RectTransform)page.transform;
            rect.sizeDelta = new Vector2(640, 490);
            rect.localScale = Vector3.one * .00092f;
            var canvas = page.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Session.View;

            SpatialUI.Box("Paper shadow", rect, new Vector2(.01f, -.012f), new Vector2(1.015f, .995f),
                new Color(.13f, .095f, .052f, .77f));
            SpatialUI.Box("Paper", rect, Vector2.zero, Vector2.one, new Color(.91f, .80f, .61f));
            Tape(rect, new Vector2(-.04f, .91f), new Vector2(.14f, 1.035f), 12);
            Tape(rect, new Vector2(.87f, .91f), new Vector2(1.049f, 1.04f), -12);

            Lettering("Greeting", "МЕНЯ ЗОВУТ", 51, .799f, .95f, rect);
            var name = Lettering("Name", "ЛЁХА", 96, .53f, .811f, rect);
            name.rectTransform.localRotation = Quaternion.Euler(0, 0, -2f);
            var underline = SpatialUI.Box("Marker underline", rect, new Vector2(.084f, .532f), new Vector2(.55f, .544f),
                new Color(.56f, .20f, .13f, .86f));
            underline.localRotation = Quaternion.Euler(0, 0, -1.6f);

            Lettering("Fare", "Коплю на билет\nобратно домой.", 44, .237f, .505f, rect);
            Lettering("Request", "Помогите чем можете.", 39, .061f, .217f, rect);
        }

        TMP_Text Lettering(string label, string value, float size, float bottom, float top, RectTransform rect)
        {
            var text = SpatialUI.Label(label, rect, font, value, size,
                new Vector2(.078f, bottom), new Vector2(.93f, top));
            text.color = Ink;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            return text;
        }

        static void Tape(RectTransform rect, Vector2 min, Vector2 max, float angle)
        {
            var strip = SpatialUI.Box("Tape", rect, min, max, new Color(.67f, .54f, .35f, .84f));
            strip.localRotation = Quaternion.Euler(0, 0, angle);
        }

        void OnDestroy() { if (font) Destroy(font); }
    }
}
