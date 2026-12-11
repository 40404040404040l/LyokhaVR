using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace LyokhaVR
{
    /// <summary>The ticket and run results sit in front of the passenger seat in world space.</summary>
    public sealed class VictoryResults : MonoBehaviour
    {
        static readonly CultureInfo RubleFormat = CultureInfo.GetCultureInfo("ru-RU");
        TMP_FontAsset font;

        public void Initialize(DetentionRoom room)
        {
            font = SpatialUI.CreateFont();
            var screen = new GameObject("BusResultsBoard", typeof(RectTransform), typeof(Canvas));
            var rect = (RectTransform)screen.transform;
            rect.SetParent(room.MenuAnchor, false);
            rect.sizeDelta = new Vector2(1040, 660);
            rect.localScale = Vector3.one * .001f;
            var canvas = screen.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = room.View;

            var events = FindAnyObjectByType<EventSystem>();
            if (!events) events = new GameObject("ResultsEventSystem").AddComponent<EventSystem>();
            if (room.VRMode)
            {
                var raycaster = screen.AddComponent<TrackedDeviceGraphicRaycaster>();
                raycaster.ignoreReversedGraphics = false;
                raycaster.checkFor3DOcclusion = true;
                raycaster.blockingMask = ~(1 << 2);
                if (!events.GetComponent<XRUIInputModule>()) events.gameObject.AddComponent<XRUIInputModule>();
            }
            else
            {
                screen.AddComponent<UnityEngine.UI.GraphicRaycaster>();
                if (!events.GetComponent<InputSystemUIInputModule>()) events.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            var paper = new Color(.92f, .87f, .74f);
            var ink = new Color(.11f, .18f, .17f);
            var strip = new Color(.82f, .77f, .65f);
            SpatialUI.Box("TicketPaper", rect, Vector2.zero, Vector2.one, paper);
            SpatialUI.Box("RouteStripe", rect, new Vector2(0, .69f), Vector2.one, new Color(.08f, .19f, .17f));
            Label("Title", rect, "ЛЁХА ЕДЕТ ДОМОЙ", 64, .79f, .97f, paper);
            Label("Congratulations", rect, "Поздравляем, ты прошёл игру!", 32, .70f, .81f, paper);

            if (GameSceneFlow.LastVictory is VictorySummary summary)
            {
                Label("ElapsedTime", rect, $"Время забега     {summary.Seconds / 60:00}:{summary.Seconds % 60:00}", 40, .54f, .67f, ink);
                Label("Earned", rect, $"Всего заработано     {summary.Earned.ToString("N0", RubleFormat)} руб.", 40, .42f, .55f, ink);
                Label("ItemsSold", rect, $"Находок продано     {summary.ItemsSold}", 36, .31f, .43f, ink);
                SpatialUI.Box("FareLine", rect, new Vector2(.025f, .20f), new Vector2(.975f, .31f), strip);
                Label("Expenses", rect, $"Расходы {summary.Spent.ToString("N0", RubleFormat)} руб.   •   Билет {summary.TicketPrice.ToString("N0", RubleFormat)} руб.   •   Осталось {summary.Remaining.ToString("N0", RubleFormat)} руб.",
                    30, .20f, .31f, ink);
            }
            else Label("NoRun", rect, "Итоги появятся после покупки билета во дворе.", 34, .41f, .60f, ink);

            Button("Restart", "Новая игра", room.Restart, rect, .045f, .49f);
            Button("Menu", "Главное меню", room.GoToMainMenu, rect, .51f, .955f);
        }

        void Button(string name, string text, System.Action action, Transform parent, float left, float right)
        {
            var button = SpatialUI.Button(name, parent, font, text, action, new Vector2(left, .045f), new Vector2(right, .16f));
            var caption = button.GetComponentInChildren<TMP_Text>();
            caption.fontSize = 34;
            caption.alignment = TextAlignmentOptions.Center;
        }

        void Label(string name, RectTransform rect, string value, float size, float bottom, float top, Color color)
        {
            var label = SpatialUI.Label(name, rect, font, value, size, new Vector2(.05f, bottom), new Vector2(.95f, top));
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
        }

        void OnDestroy() { if (font) Destroy(font); }
    }
}
