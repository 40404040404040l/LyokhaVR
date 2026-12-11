using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LyokhaVR
{
    /// <summary>The courtyard's ticket counter, shared by mouse and tracked hands.</summary>
    public sealed class TicketStand : MonoBehaviour
    {
        static readonly CultureInfo RubleFormat = CultureInfo.GetCultureInfo("ru-RU");
        public CourtyardSession Session;
        public Transform PanelMount;

        XRPokeInteractor[] hands = Array.Empty<XRPokeInteractor>();
        Action<XRPokeInteractor> press;
        TMP_FontAsset font;
        TMP_Text balance, status;
        UnityEngine.UI.Button buy;
        TradePushButton key;
        BoxCollider clickTarget;
        float nextHandScan;

        int Price => Mathf.Max(1, Session.Demo.Config.CashGoal);

        public bool CanUse
        {
            get
            {
                if (!Session || Session.Rules == null || Session.Rules.State.IsFinished || Session.MenuOpen) return false;
                var fromCounter = Session.PlayerRoot.position - PanelMount.position;
                return new Vector2(fromCounter.x, fromCounter.z).sqrMagnitude <= 1.8f * 1.8f
                    && Vector3.Dot(fromCounter, PanelMount.forward) < .1f;
            }
        }

        void Start()
        {
            font = SpatialUI.CreateFont();
            TactileGeometry.Part("Terminal bracket", PanelMount, new Vector3(0, -.22f, .186f), new Vector3(.051f, .434f, .04f), "TerminalMetal");
            TactileGeometry.Part("Terminal mounting arm", PanelMount, new Vector3(0, -.095f, .105f),
                new Vector3(.075f, .042f, .186f), "TerminalMetal");
            var screen = new GameObject("TicketTerminal", typeof(RectTransform), typeof(Canvas));
            var rect = (RectTransform)screen.transform;
            rect.SetParent(PanelMount, false);
            rect.sizeDelta = new Vector2(510, 300);
            rect.localScale = Vector3.one * .001f;
            var canvas = screen.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Session.View;

            SpatialUI.Box("Frame", rect, Vector2.zero, Vector2.one, new Color(.033f, .075f, .105f));
            SpatialUI.Box("RouteStripe", rect, new Vector2(0, .955f), Vector2.one, new Color(.19f, .73f, .97f));
            Label("Title", rect, "АВТОБУС ДОМОЙ", 38, .68f, .94f);
            balance = Label("Fare", rect, "", 26, .53f, .70f);
            status = Label("Status", rect, "", 25, .02f, .20f);
            buy = SpatialUI.Button("BuyBusTicket", rect, font, "КУПИТЬ БИЛЕТ", () => Session.BuyTicket(this),
                new Vector2(.055f, .21f), new Vector2(.945f, .52f));
            var caption = buy.GetComponentInChildren<TMP_Text>();
            caption.alignment = TextAlignmentOptions.Center;
            caption.fontSize = 34;
            Canvas.ForceUpdateCanvases();
            key = buy.gameObject.AddComponent<TradePushButton>();
            key.Build(buy);
            if (!Session.Demo.VRMode)
            {
                var size = ((RectTransform)buy.transform).rect.size;
                clickTarget = buy.gameObject.AddComponent<BoxCollider>();
                clickTarget.center = new Vector3(0, 0, -43);
                clickTarget.size = new Vector3(size.x, size.y, 5);
            }
            press = _ => Press();
            Refresh();
        }

        TMP_Text Label(string name, Transform parent, string value, float size, float bottom, float top)
        {
            var label = SpatialUI.Label(name, parent, font, value, size, new Vector2(.04f, bottom), new Vector2(.96f, top));
            label.alignment = TextAlignmentOptions.Center;
            return label;
        }

        void LateUpdate()
        {
            if (Session.Demo.VRMode && hands.Length < 2 && Time.unscaledTime >= nextHandScan)
            {
                hands = Session.PlayerRoot.GetComponentsInChildren<XRPokeInteractor>(true);
                nextHandScan = Time.unscaledTime + .5f;
            }
            Refresh();
            key.Tick(hands, press);
        }

        void Refresh()
        {
            int cash = Session.Rules.State.Cash;
            buy.interactable = CanUse && cash >= Price && !GameSceneFlow.IsTransitioning;
            string funds = $"Билет {Price.ToString("N0", RubleFormat)} руб.   •   У тебя {cash.ToString("N0", RubleFormat)} руб.";
            string hint = cash < Price ? $"Не хватает {(Price - cash).ToString("N0", RubleFormat)} руб."
                : !CanUse ? "Подойди к стойке" : Session.Demo.VRMode ? "Прожми кнопку рукой" : "Наведи прицел и нажми ЛКМ";
            if (balance.text != funds) balance.text = funds;
            if (status.text != hint) status.text = hint;
        }

        public bool TryDesktopClick(Collider target)
        {
            if (!clickTarget || clickTarget != target) return false;
            if (buy.interactable && CanUse)
            {
                key.AnimateMouseClick();
                Press();
            }
            return true;
        }

        void Press()
        {
            if (!CanUse || GameSceneFlow.IsTransitioning) return;
            buy.onClick.Invoke();
            if (GameSceneFlow.IsTransitioning) buy.interactable = false;
        }

        void OnDestroy() { if (font) Destroy(font); }
    }
}
